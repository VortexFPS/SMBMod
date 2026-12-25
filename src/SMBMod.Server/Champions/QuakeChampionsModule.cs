using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Triggers;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Math;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Gameplay.Damage;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;

namespace SMBMod.Server.Champions;

/// <summary>
/// The playable champions (<c>common/champions</c>): choosing one, its stats and weapons, its passive and its ability, the forms
/// some of them change into, and the champion part of the HUD.
/// </summary>
public sealed class QuakeChampionsModule : ISmbServerModule
{
    private const float SyncInterval = 0.1f, SpawnAbilityDelay = 0.5f;

    /// <summary>Damage that no champion can reduce or survive.</summary>
    private static readonly HashSet<string> Forced = new(StringComparer.Ordinal)
    {
        QuakeDeath.HostName(QuakeDeathType.Void), QuakeDeath.HostName(QuakeDeathType.HurtTrigger), QuakeDeath.HostName(QuakeDeathType.Kill),
        QuakeDeath.HostName(QuakeDeathType.Generic), QuakeDeath.HostName(QuakeDeathType.Lava), QuakeDeath.HostName(QuakeDeathType.Checkpoint),
    };

    private readonly Dictionary<Player, ChampionPlayer> _players = [];
    private readonly Dictionary<Player, (int Key, float Time)> _sent = [];
    private readonly Dictionary<Player, HashSet<QuakeChampionId>> _unlocked = [];
    private readonly List<Entity> _things = [];

    /// <summary>Items Dusk has already brought back early on this map; each one works once.</summary>
    internal HashSet<Entity> ReapedItems { get; } = [];
    private IServerModContext? _context;
    private QuakeTriggerWorld? _world;

    public QuakeGame Game { get; private set; } = null!;
    public IReadOnlyCollection<ChampionPlayer> Players => _players.Values;

    /// <summary>A game rule that turns champions off for now, such as the BONK challenge.</summary>
    public Func<bool> Suspended { get; set; } = static () => Shop.QuakeChallenges.Active(Shop.QuakeChallenge.Bonk);

    public static bool IsForced(string? deathType) => deathType is not null && Forced.Contains(DeathTypes.BaseOf(deathType));

    public void OnLoad(SmbQuakeMod mod, IServerModContext context)
    {
        _context = context;
        Game = mod.Game;
        _world = mod.World;
        ChampionCvars.Register(context);
        KirbyAbilities.Install(this);

        mod.RegisterMessage(SmbNetEvents.C2S_SelectChampion, (player, payload) =>
        {
            if (SmbClientMessages.TryReadByte(payload, out int id)) Select(player, (QuakeChampionId)id, text => Tell(player, text));
        });
        mod.RegisterMessage(SmbNetEvents.C2S_ChampionAbility, (player, payload) =>
        {
            if (SmbClientMessages.TryReadByte(payload, out _)) PressAbility(player);
        });
        context.RegisterClientCommand("champion", Command, "Show the champions, or play as one: champion <name>");

        context.AddHook(GameHooks.PlayerSpawn, OnSpawn, HookOrder.Last);
        context.AddHook(GameHooks.PlayerDeath, OnPlayerDeath);
        context.AddHook(GameHooks.PlayerPostThink, OnPostThink);
        context.AddHook(GameHooks.PlayerPhysicsModify, OnPhysics);
        context.AddHook(GameHooks.ClientDisconnected, OnDisconnected);
        context.AddHook(GameHooks.PlayerDamageSplitHealthArmor, OnSplit, HookOrder.Last);
        context.AddHook(MutatorHooks.PlayerJump, OnJump);
        context.AddHook(MutatorHooks.DamageCalculate, OnDamage);
        context.AddHook(Combat.Death, OnKill);
        QuakeDamageRules.Modify += Scale;
        _world.ChampionRequested += OnRequested;
    }

    public void OnMapStart(string mapName)
    {
        RemoveThings();
        ReapedItems.Clear();
        foreach (ChampionPlayer c in _players.Values)
        {
            c.EndForm(restore: false);
            c.ClearWork();
        }
        _sent.Clear();
    }

    public void OnUnload()
    {
        QuakeDamageRules.Modify -= Scale;
        if (_world is not null) _world.ChampionRequested -= OnRequested;
        foreach (ChampionPlayer c in _players.Values) c.Behavior.Clear(c);
        KirbyAbilities.Uninstall();
        RemoveThings();
        _players.Clear();
        _sent.Clear();
        _unlocked.Clear();
        _context = null;
    }

    public void OnTick(float dt) => _things.RemoveAll(static e => e.IsFreed);

    // ---- players -------------------------------------------------------------------------------------------------------------

    public ChampionPlayer Of(Player player)
    {
        if (!_players.TryGetValue(player, out ChampionPlayer? c)) _players[player] = c = new ChampionPlayer(this, player, Game.Players.Of(player));
        return c;
    }

    public ChampionPlayer? Find(Entity? entity) => entity is Player player && _players.TryGetValue(player, out ChampionPlayer? c) ? c : null;

    /// <summary>Anything spawned here is removed when the map or the plugin ends.</summary>
    internal void Track(Entity thing) => _things.Add(thing);

    private void RemoveThings()
    {
        JesterBehavior.EndSlowMotion();
        foreach (Entity thing in _things)
            if (!thing.IsFreed) Qc.Remove(thing);
        _things.Clear();
    }

    public void Tell(Entity player, string text) => Game.CenterPrint(player, text);

    // ---- choosing --------------------------------------------------------------------------------------------------------------

    /// <summary>Some game modes have characters of their own.</summary>
    public bool Allowed() => ChampionCvars.Enabled.Bool && Game.Mode == QuakeGameMode.None && !SmbRules.Dodgeball && !Suspended();

    /// <summary>Why this player may not be this champion, or null when they may.</summary>
    public string? Refusal(Player player, QuakeChampionId id)
    {
        QuakeChampionDef def = QuakeChampions.Get(id);
        if (id == QuakeChampionId.None || def.Id != id) return "There is no such champion";
        if (def.Has(QuakeChampionFlags.NotSelectable)) return $"{def.DisplayName} is a form, not a champion you can choose";
        if (def.Has(QuakeChampionFlags.Listed) && !IsListed(player, id)) return $"You are not on the list for {def.DisplayName}";
        if (!IsUnlocked(player, id)) return $"Unlock {def.DisplayName} at the shopkeeper first";
        return null;
    }

    private static bool IsListed(Player player, QuakeChampionId id)
    {
        QuakeCvar list = id switch
        {
            QuakeChampionId.Dingus => ChampionCvars.Dinguses,
            QuakeChampionId.Goat => ChampionCvars.Goats,
            QuakeChampionId.Mime => ChampionCvars.Mimes,
            _ => ChampionCvars.Specials,
        };
        return list.Text.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries).Contains(player.NetName, StringComparer.OrdinalIgnoreCase);
    }

    public bool IsUnlocked(Player player, QuakeChampionId id)
        => !ChampionCvars.Unlocks.Bool || id is QuakeChampionId.Ranger or QuakeChampionId.Katria
            || _unlocked.TryGetValue(player, out HashSet<QuakeChampionId>? owned) && owned.Contains(id);

    /// <summary>False when the player already had it.</summary>
    public bool Unlock(Player player, QuakeChampionId id)
    {
        if (!_unlocked.TryGetValue(player, out HashSet<QuakeChampionId>? owned)) _unlocked[player] = owned = [];
        return owned.Add(id);
    }

    /// <summary>Chooses a champion. A living player becomes it at once, a dead one on the next spawn.</summary>
    public bool Select(Player player, QuakeChampionId id, Action<string>? reply = null)
    {
        if (Refusal(player, id) is { } reason)
        {
            reply?.Invoke(reason);
            return false;
        }
        ChampionPlayer c = Of(player);
        QuakeChampionDef def = QuakeChampions.Get(id);
        c.Chosen = id;
        if (!Allowed())
        {
            reply?.Invoke($"You will be {def.DisplayName} when this game mode allows champions");
            return true;
        }
        if (Qc.IsAlive(player) && c.Base != id) Become(c);
        reply?.Invoke(def.Description.Split('\n')[0]);
        return true;
    }

    private QuakeChampionId Resolve(ChampionPlayer c)
    {
        if (!Allowed()) return QuakeChampionId.Ranger;
        if (Api.Cvars.GetFloat("g_instagib") > 0f) return QuakeChampionId.V1;
        return Refusal(c.Player, c.Chosen) is null ? c.Chosen : QuakeChampionId.Ranger;
    }

    private void Become(ChampionPlayer c)
    {
        bool wasLocked = c.Base != QuakeChampionId.None && c.Def.Has(QuakeChampionFlags.LockedWeapon);
        c.EndForm();
        c.Behavior.Clear(c);
        c.ClearWork();
        c.Base = Resolve(c);
        if (wasLocked)
        {
            QuakeWeaponRegistry.Give(c.Player, QuakeWeaponId.Axe, ammo: false);
            QuakeWeaponRegistry.Give(c.Player, QuakeWeaponId.Shotgun, ammo: false);
        }
        Dress(c);
        c.Health = MathF.Min(c.Health, MathF.Max(c.Player.MaxHealth, 1f));
        c.AbilityMax = SpawnAbilityDelay;
        c.AbilityTime = c.Now + SpawnAbilityDelay;
        ChampionVoices.Start(c);
        c.Behavior.Activate(c);
    }

    private bool Command(ClientCommandContext args)
    {
        if (args.Args.Count == 0)
        {
            string names = string.Join(' ', QuakeChampions.All
                .Where(d => !d.Has(QuakeChampionFlags.Hidden) && !d.Has(QuakeChampionFlags.NotSelectable)).Select(static d => d.NetName));
            args.Reply($"You are {Of(args.Player).Def.DisplayName}. Champions: {names}");
            return true;
        }
        string name = string.Join(' ', args.Args);
        if (QuakeChampions.Find(name) is { } def) Select(args.Player, def.Id, args.Reply);
        else args.Reply($"There is no champion called \"{name}\"");
        return true;
    }

    /// <summary>A map trigger changes someone into another form for a while.</summary>
    private void OnRequested(Entity target, ChampionRequest request)
    {
        if (target is not Player player || !Qc.IsAlive(player) || QuakeChampions.Find(request.Name) is not { } def) return;
        ChampionPlayer c = Of(player);
        if (c.Form == def.Id)
        {
            if (request.Toggles) c.EndForm();
            return;
        }
        c.Transform(def.Id, request.Seconds, request.Health > 0f ? request.Health : def.BaseHealth);
    }

    // ---- stats and looks ---------------------------------------------------------------------------------------------------------

    /// <summary>Gives the player the numbers, body and weapons of the champion they are now.</summary>
    internal void Dress(ChampionPlayer c, bool giveWeapons = true)
    {
        QuakeChampionDef def = c.Def;
        Player player = c.Player;
        SmbState s = player.Smb();
        s.ManaCost = def.ManaCost;
        s.AttackInterval = def.AttackInterval;
        s.MeleeInterval = def.MeleeRate;
        s.MeleeReach = def.MeleeRange;
        s.AmmoSaveChance = def.Id == QuakeChampionId.Doom ? DoomBehavior.FreeShots : 0f;
        c.State.RegenInterval = def.RegenInterval;
        c.State.RotMax = def.RotMax;
        c.State.Champion = (byte)def.Id;
        Monsters.Ent.Of(player).MChampion = def.Id switch
        {
            QuakeChampionId.Floyd => "FloydChamp",
            QuakeChampionId.Kiwi => "KiwiChamp",
            _ => def.Id.ToString(),
        };
        player.MaxHealth = def.MaxHealth + (c.Form == QuakeChampionId.None ? c.HealthUpgrades * 25f : 0f);
        if (ChampionCvars.Models.Bool) Api.Entities.SetModel(player, def.Model);
        Shape(c);
        if (giveWeapons) Arm(c);
    }

    private static void Shape(ChampionPlayer c)
    {
        QuakeChampionDef def = c.Def;
        Player player = c.Player;
        if (def.HullMins != Vector3.Zero && def.HullMaxs.Z < 32f && player.Maxs != def.HullMaxs)
            Api.Entities.SetSize(player, def.HullMins, def.HullMaxs);
        if (def.ViewHeight != 22f && player.ViewOfs.Z != def.ViewHeight) player.ViewOfs = new Vector3(0f, 0f, def.ViewHeight);
    }

    /// <summary>Signature weapons belong to their champion only.</summary>
    private static void Arm(ChampionPlayer c)
    {
        Player player = c.Player;
        SmbState s = player.Smb();
        QuakeChampionDef def = c.Def;
        bool idle = s.Selected is QuakeWeaponId.None or QuakeWeaponId.Shotgun or QuakeWeaponId.Axe;
        foreach (QuakeWeaponId id in def.StartingWeapons) QuakeWeaponRegistry.Give(player, id, ammo: false);
        foreach (QuakeWeaponId id in s.Owned.ToArray())
            if (!MayHold(def, id)) QuakeWeaponRegistry.Take(player, id);
        if (def.StartingWeapons.Count == 0) return;
        if (def.Id == QuakeChampionId.Valkyrie) s.Dual.Add(QuakeWeaponId.Smg);
        if (idle || def.Has(QuakeChampionFlags.LockedWeapon)) QuakeWeaponRegistry.Select(player, def.StartingWeapons[^1], force: true);
    }

    private static bool MayHold(QuakeChampionDef def, QuakeWeaponId id)
    {
        if (def.StartingWeapons.Contains(id)) return true;
        if (def.Id == QuakeChampionId.Corrupted && id == QuakeWeaponId.Bladeofgrass) return true;
        return !def.Has(QuakeChampionFlags.LockedWeapon) && !QuakeWeapons.Get(id).Has(QuakeWeaponFlags.Champion);
    }

    // ---- hooks -----------------------------------------------------------------------------------------------------------------------

    private bool OnSpawn(ref GameHooks.PlayerSpawnArgs args)
    {
        ChampionPlayer c = Of(args.Player);
        c.EndForm(restore: false);
        c.ClearWork();
        c.Base = Resolve(c);
        Dress(c);
        if (Allowed()) c.Health = c.Def.BaseHealth + c.HealthUpgrades * 25f;
        if (c.Def.BaseArmor > 0f) args.Player.SetResource(ResourceType.Armor, c.Def.BaseArmor);
        c.AbilityMax = SpawnAbilityDelay;
        c.AbilityTime = c.Now + SpawnAbilityDelay;
        c.PulseUntil = 0f;
        c.Corruption = 0f;
        c.Behavior.Activate(c);
        DuskBehavior.JoinDusk(this, args.Player);
        return false;
    }

    private bool OnPlayerDeath(ref GameHooks.PlayerDeathArgs args)
    {
        if (Find(args.Victim) is not { } c) return false;
        c.Behavior.Clear(c);
        c.EndForm(restore: false);
        c.ClearWork();
        c.State.SpeedFactor = c.State.JumpFactor = 1f;
        return false;
    }

    private bool OnDisconnected(ref GameHooks.ClientArgs args)
    {
        if (_players.Remove(args.Player, out ChampionPlayer? c))
        {
            c.Behavior.Clear(c);
            c.ClearWork();
        }
        _sent.Remove(args.Player);
        _unlocked.Remove(args.Player);
        return false;
    }

    /// <summary>The ability button, for clients that have it on a key of its own.</summary>
    public void PressAbility(Player player) => Of(player).PulseUntil = Qc.Time + 0.15f;

    private bool OnPostThink(ref GameHooks.PlayerThinkArgs args)
    {
        if (Find(args.Player) is not { } c || c.Base == QuakeChampionId.None || !Qc.IsAlive(args.Player)) return false;
        float now = c.Now, dt = Qc.FrameTime;
        QuakeChampionId wanted = Resolve(c);
        if (c.Base != wanted && c.Form == QuakeChampionId.None) Become(c);
        if (c.FormUntil > 0f && now >= c.FormUntil) c.EndForm();

        c.AbilityHeld = args.Player.ButtonCrouch || now < c.PulseUntil;
        if (c.AbilityHeld && !c.Def.Has(QuakeChampionFlags.HoldAbility) && CanCast(c)) c.Behavior.Ability(c);
        c.RunSteps();
        if (!Qc.IsAlive(args.Player)) return false;
        c.Behavior.Think(c, dt);

        QuakeChampionDef def = c.Def;
        Shape(c);
        c.State.SpeedFactor = def.SpeedScale * c.Behavior.SpeedScale(c) * (args.Player.WaterLevel >= 2 ? def.SwimScale : 1f);
        c.State.JumpFactor = c.Behavior.JumpScale(c);
        if (def.Has(QuakeChampionFlags.NoDrown)) c.State.AirFinished = now + QuakeHazards.AirSupply;
        else if (def.BreathScale != 1f && args.Player.WaterLevel >= 3) c.State.AirFinished += dt * (1f - 1f / def.BreathScale);
        if (def.Has(QuakeChampionFlags.NoWeapons))
        {
            WeaponContext hands = QuakeWeaponRegistry.Context(args.Player, 0);
            hands.AttackFinished = MathF.Max(hands.AttackFinished, now + 0.2f);
        }
        if (def.Has(QuakeChampionFlags.LockedWeapon) && args.Player.Smb().Owned.Any(id => !MayHold(def, id))) Arm(c);

        float armor = args.Player.GetResource(ResourceType.Armor);
        if (armor > c.LastArmor) c.Behavior.GotArmor(c, c.LastArmor);
        c.LastArmor = args.Player.GetResource(ResourceType.Armor);
        Sync(c, now);
        return false;
    }

    private static bool CanCast(ChampionPlayer c)
        => c.Now >= c.AbilityTime && c.Smb.Cannon is null && c.Smb.Selected != QuakeWeaponId.Spellbook && c.State.FrozenUntil <= c.Now
            && c.State.PausedUntil <= c.Now && !c.State.GameBoyActive;

    private bool OnPhysics(ref GameHooks.PlayerPhysicsModifyArgs args)
    {
        if (args.Predicted || Find(args.Player) is not { } c || c.Base == QuakeChampionId.None || !Qc.IsAlive(args.Player)) return false;
        if (!c.JumpSeen) c.JumpHeld = false;
        c.JumpSeen = false;
        c.LastVelocity = args.Player.Velocity;
        if (args.CustomStepHandled) return false;
        args.GravityMultiplier *= c.Def.GravityScale;
        args.AirAccelMultiplier *= c.Def.AirControl;
        c.Behavior.Physics(c, ref args);
        return false;
    }

    private bool OnJump(ref MutatorHooks.PlayerJumpArgs args)
    {
        if (args.Predicted || Find(args.Player) is not { } c || c.Base == QuakeChampionId.None || !Qc.IsAlive(args.Player)) return false;
        bool fresh = !c.JumpHeld;
        c.JumpHeld = c.JumpSeen = true;
        if (c.Def.Has(QuakeChampionFlags.AutoHop))
        {
            args.Player.Flags |= EntFlags.JumpReleased;
            c.State.JumpConsumed = false;
        }
        c.Behavior.Jump(c, ref args, fresh);
        return false;
    }

    // ---- damage -------------------------------------------------------------------------------------------------------------------------

    /// <summary>Weapon damage comes through <see cref="QuakeDamageRules.Modify"/>, everything else through this hook.</summary>
    private bool OnDamage(ref MutatorHooks.DamageCalculateArgs args)
    {
        if (!QuakeDamageRules.Handles(args.DeathType)) args.Damage = Scale(args.Target, args.Inflictor, args.Attacker, args.Damage, args.DeathType);
        return false;
    }

    private float Scale(Entity target, Entity? inflictor, Entity? attacker, float damage, string type)
    {
        if (IsForced(type)) return damage;
        if (Find(target) is { } hurt && hurt.Base != QuakeChampionId.None)
        {
            QuakeChampionDef def = hurt.Def;
            damage *= def.DamageTaken;
            string cause = DeathTypes.BaseOf(type);
            if (cause == DeathTypes.Fall) damage *= def.FallDamage;
            else if (cause == DeathTypes.Slime && attacker is null) damage *= def.SlimeDamage;
            damage = hurt.Behavior.Taken(hurt, inflictor, attacker, damage, type);
        }
        if (Find(attacker) is { } hitter && hitter.Base != QuakeChampionId.None && target != attacker)
            damage = hitter.Behavior.Dealt(hitter, target, damage, type, QuakeWeapons.Get(Qc.WeaponOf(type)));
        return damage;
    }

    private bool OnSplit(ref GameHooks.PlayerDamageArgs args)
    {
        if (Find(args.Target) is not { } c || c.Base == QuakeChampionId.None || args.DamageTake <= 0f) return false;
        if (args.DamageTake < c.Health)
        {
            c.Behavior.Hurt(c, args.FragAttacker, args.DamageTake);
            return false;
        }
        if (c.Form != QuakeChampionId.None && !c.SharesHealth) c.EndForm();
        else if (IsForced(args.FragDeathType) || !c.Behavior.Survive(c, args.FragAttacker)) return false;
        args.DamageTake = 0f;
        return false;
    }

    private bool OnKill(ref DeathEvent args)
    {
        if (args.Victim is not Player) DuskBehavior.LeaveWisp(this, args.Victim);
        if (args.Attacker != args.Victim && Find(args.Attacker) is { } c && c.Base != QuakeChampionId.None && Qc.IsAlive(c.Player))
            c.Behavior.Killed(c, args.Victim);
        return false;
    }

    // ---- HUD ---------------------------------------------------------------------------------------------------------------------------------

    public static ChampionStateMessage StateOf(ChampionPlayer c)
    {
        QuakeChampionDef def = c.Def;
        var message = new ChampionStateMessage
        {
            ChampionId = (int)def.Id,
            AbilityActive = c.Now < c.ActiveUntil,
            Charges = Math.Clamp(c.Behavior.Charges(c), 0, 255),
            AbilityCooldown = MathF.Max(0f, c.AbilityTime - c.Now),
            AbilityCooldownMax = c.AbilityMax,
            // While in a form that ends by itself, this bar shows how long it still lasts.
            PassiveCooldown = MathF.Max(0f, (c.FormUntil > 0f ? c.FormUntil : c.PassiveTime) - c.Now),
            PassiveCooldownMax = c.FormUntil > 0f ? MathF.Max(def.ActiveDuration, c.FormUntil - c.Now) : c.PassiveMax,
        };
        message.Name.Set(def.DisplayName);
        message.AbilityName.Set(def.ActiveAbilityName);
        message.PassiveName.Set(def.PassiveName);
        message.FacePrefix.Set(def.FacePrefix);
        return message;
    }

    public static byte[] Encode(ChampionPlayer c)
    {
        PacketWriter w = new(stackalloc byte[SmbPackets.MaxServerPayload]);
        StateOf(c).Write(ref w);
        return w.Written.ToArray();
    }

    /// <summary>The client counts the bars down itself, so only changes are sent.</summary>
    private void Sync(ChampionPlayer c, float now)
    {
        if (c.Player.IsBot || _context is not { } context) return;
        int key = HashCode.Combine(c.Id, now < c.ActiveUntil, c.Behavior.Charges(c), c.AbilityTime, c.PassiveTime, c.FormUntil);
        bool known = _sent.TryGetValue(c.Player, out (int Key, float Time) last);
        if (known && (last.Key == key || now < last.Time + SyncInterval)) return;
        int peer = context.PeerIdOf(c.Player);
        if (peer < 0) return;
        _sent[c.Player] = (key, now);
        context.Channel.SendToClient(peer, SmbNetEvents.ChampionState, Encode(c));
    }
}
