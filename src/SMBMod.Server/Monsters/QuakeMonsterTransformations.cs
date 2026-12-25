using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.Monsters.Scripts;
using SMBMod.Server.Triggers;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;

namespace SMBMod.Server.Monsters;

/// <summary>
/// Players who turn into a monster for a while: Floyd, who shoots lasers and flies on a jet, and the kiwi, who can do
/// nothing at all. A map asks for it with <c>target_transform</c>, and Kirby gets there by eating one.
///
/// The champions module has these two as champions among its others. When it is loaded, this class leaves them to it.
/// </summary>
public sealed class QuakeMonsterTransformations
{
    private const string ChampionsModule = "QuakeChampionsModule";
    private const string FloydModel = "progs/floyd.mdl", KiwiModel = "progs/player_kiwi.mdl";
    private const float StarSeconds = 20f, FloydHealth = 200f, KiwiHealth = 120f;
    private const float FullTank = 100f, FuelPerSecond = 15f, JetUp = 200f, JetSide = 150f, JetAccelSide = 200f, JetAccelUp = 500f, JetAntigrav = 0.5f;

    /// <summary>The attack button among the keys the host records; the state of the weapon has it only while the weapon runs.</summary>
    private const int AttackKey = 1 << 6;

    private sealed class Form(Player player, bool floyd)
    {
        public readonly Player Player = player;
        public readonly bool Floyd = floyd;
        public float Until, Health, Armor, MaxHealth, Speed, Jump;
        public QuakeArmorType ArmorType;
        public string Model = "";
        public float NextShot, Fuel = FullTank;
        public int ShotsLeft;
        public float ShotAt;
        public bool Flies;
    }

    private readonly Dictionary<Entity, Form> _forms = new(ReferenceEqualityComparer.Instance);
    private readonly SmbQuakeMod _mod;
    private readonly Action<Entity, ChampionRequest> _onRequest;

    internal QuakeMonsterTransformations(SmbQuakeMod mod, IServerModContext context)
    {
        _mod = mod;
        _onRequest = OnRequest;
        mod.World.ChampionRequested += _onRequest;
        context.AddHook<GameHooks.PlayerDamageArgs>(GameHooks.PlayerDamageSplitHealthArmor, OnDamage, HookOrder.Last);
        context.AddHook(GameHooks.PlayerDeath, (ref GameHooks.PlayerDeathArgs args) =>
        {
            Drop(args.Victim);
            return false;
        });
        context.AddHook(GameHooks.PlayerSpawn, (ref GameHooks.PlayerSpawnArgs args) =>
        {
            Drop(args.Player);
            return false;
        });
        context.AddHook(GameHooks.ClientDisconnected, (ref GameHooks.ClientArgs args) =>
        {
            Drop(args.Player);
            return false;
        });
    }

    /// <summary>The champions module takes care of all forms.</summary>
    private bool StepsAside => _mod.Modules.Any(static module => module.GetType().Name == ChampionsModule);

    /// <summary>What a player is now: <c>floyd</c>, <c>kiwi</c> or nothing.</summary>
    public string? FormOf(Entity player) => _forms.TryGetValue(player, out Form? form) ? form.Floyd ? "floyd" : "kiwi" : null;

    /// <summary>The jet's fuel, 0 to 100.</summary>
    public float FuelOf(Entity player) => _forms.TryGetValue(player, out Form? form) && form.Floyd ? form.Fuel : 0f;

    /// <summary>Turns a player into a monster. False when they cannot be one now.</summary>
    /// <param name="name"><c>floyd</c> or <c>kiwi</c>.</param>
    /// <param name="seconds">How long it lasts; 0 for no limit.</param>
    /// <param name="health">Health of the form; the player's own comes back afterwards. 0 leaves it as it is.</param>
    public bool Become(Entity entity, string name, float seconds, float health)
    {
        bool floyd = name.Equals("floyd", StringComparison.OrdinalIgnoreCase);
        if (!floyd && !name.Equals("kiwi", StringComparison.OrdinalIgnoreCase)) return false;
        if (entity is not Player player || !QuakeGame.IsAlive(player) || _forms.ContainsKey(player) || StepsAside) return false;
        QuakePlayerState state = _mod.Game.Players.Of(player);
        if (state.Slide.Active || state.Skate.Active || SmbRules.Dodgeball || _mod.Game.Mode == QuakeGameMode.JumpsDoneWell) return false;

        var form = new Form(player, floyd)
        {
            Until = seconds > 0f ? QuakeGame.Now + seconds : float.PositiveInfinity,
            Health = health > 0f ? player.Health : 0f,
            MaxHealth = player.MaxHealth,
            Armor = player.ArmorValue,
            ArmorType = state.ArmorType,
            Model = player.Model,
            Speed = state.SpeedFactor,
            Jump = state.JumpFactor,
        };
        _forms[player] = form;
        if (health > 0f)
        {
            player.MaxHealth = MathF.Max(player.MaxHealth, health);
            player.SetResourceExplicit(ResourceType.Health, health);
        }
        player.SetResourceExplicit(ResourceType.Armor, 0f);
        state.ArmorType = QuakeArmorType.None;
        state.SpeedFactor = floyd ? 0.5f : 0.8f;
        state.JumpFactor = floyd ? 0.5f : 1f;
        SetModel(player, floyd ? FloydModel : KiwiModel);
        Ent.Of(player).MChampion = floyd ? "FloydChamp" : "KiwiChamp";
        Block(player, 0.5f);
        QuakeGame.Sound(player, floyd ? "floyd/sight.wav" : "kiwi/kiwi.wav", channel: SoundChannel.VoiceAuto);
        _mod.Game.CenterPrint(player, "You are transformed!");
        return true;
    }

    /// <summary>Kirby has swallowed one and uses its power.</summary>
    internal void BecomeByStar(Entity actor, string name)
    {
        actor.Smb().Kirby.Ability = "";
        if (!Become(actor, name, StarSeconds, name == "floyd" ? FloydHealth : KiwiHealth) && StepsAside)
            _mod.World.RequestChampion(actor, new ChampionRequest(name, false, StarSeconds, name == "floyd" ? FloydHealth : KiwiHealth));
    }

    /// <summary>Turns a player back into themselves, with the health and armor of before.</summary>
    public void End(Entity player)
    {
        if (!_forms.TryGetValue(player, out Form? form)) return;
        Drop(player);
        player.MaxHealth = form.MaxHealth;
        if (form.Health > 0f) player.SetResourceExplicit(ResourceType.Health, MathF.Max(1f, MathF.Round(form.Health)));
        player.SetResourceExplicit(ResourceType.Armor, form.Armor);
        _mod.Game.Players.Of(form.Player).ArmorType = form.ArmorType;
        Block(player, 1f);
    }

    /// <summary>Takes the form away and gives nothing back.</summary>
    private void Drop(Entity player)
    {
        if (!_forms.Remove(player, out Form? form)) return;
        if (_mod.Game.Players.Find(player) is { } state)
        {
            state.SpeedFactor = form.Speed;
            state.JumpFactor = form.Jump;
        }
        if (form.Model.Length != 0) SetModel(player, form.Model);
        Ent.Of(player).MChampion = null;
    }

    internal void Update(float dt)
    {
        if (_forms.Count == 0) return;
        float now = QuakeGame.Now;
        foreach (Form form in _forms.Values.ToArray())
        {
            Player player = form.Player;
            if (player.IsFreed || player.IsObserver) Drop(player);
            else if (now >= form.Until) End(player);
            else
            {
                Block(player, 0.2f);
                bool held = (player.PressedKeys & AttackKey) != 0;
                if (form.Floyd) UpdateFloyd(form, held, now, dt);
                else if (held && now > form.NextShot)
                {
                    form.NextShot = now + 1f;
                    QuakeGame.Sound(player, "kiwi/kiwi.wav", channel: SoundChannel.PlayerAuto);
                }
            }
        }
    }

    private static void UpdateFloyd(Form form, bool held, float now, float dt)
    {
        Player player = form.Player;
        if (held && now > form.NextShot)
        {
            form.NextShot = now + 1.5f;
            form.ShotsLeft = 3;
            form.ShotAt = now;
        }
        if (form.ShotsLeft > 0 && now >= form.ShotAt)
        {
            Fire(player, (form.ShotsLeft - 2) * 6f);
            form.ShotsLeft--;
            form.ShotAt += 0.3f;
        }

        form.Flies = player.ButtonCrouch && form.Fuel > 0f;
        if (form.Flies) Fly(form, dt);
        else if (QuakeGame.OnGround(player)) form.Fuel = FullTank;
    }

    /// <summary>One of the three lasers of a volley, from the right gun to the left one.</summary>
    private static void Fire(Player player, float right)
    {
        Axes view = Qc.View(player);
        QuakeGame.Sound(player, "floyd/fire.wav", channel: SoundChannel.WeaponAuto);
        FloydScript.FLaunchLaser(Ent.Of(player), player.Origin + view.F * 30f + new Vector3(0f, 0f, 28f) + view.R * right, view.F);
    }

    /// <summary>The jet: a steered push to the side, or straight up without a direction.</summary>
    private static void Fly(Form form, float dt)
    {
        Player player = form.Player;
        Axes view = Qc.View(player);
        Vector3 wish = view.F * player.MovementForward + view.R * player.MovementRight;
        float length = wish.Length(), airSpeed = MathF.Max(1f, QuakeCvars.MaxAirSpeed.Value);
        if (length > 0f) wish *= MathF.Min(1f, length / airSpeed) / length;
        wish.Z = 0f;
        wish.Z = MathF.Sqrt(MathF.Max(0f, 1f - wish.LengthSquared()));

        float gravity = QuakeCvars.Gravity.Value, lift = JetAntigrav * gravity;
        var push = new Vector3(wish.X * JetAccelSide, wish.Y * JetAccelSide, wish.Z * JetAccelUp + lift);
        float best = MathF.Max(JetAccelUp + lift, MathF.Abs(JetAccelUp - lift));
        var flat = new Vector3(push.X, push.Y, 0f);
        float side = flat == Vector3.Zero ? 1f : Math.Clamp(1f - Vector3.Dot(player.Velocity, Vector3.Normalize(flat)) / JetSide, 0f, 1f);
        float up = Math.Clamp(push.Z > gravity ? 1f - player.Velocity.Z / JetUp : 1f + player.Velocity.Z / JetUp, 0f, 1f);
        push = new Vector3(push.X * side, push.Y * side, (push.Z - gravity) * up + gravity);

        player.Velocity += push * dt;
        QuakeGame.ClearOnGround(player);
        form.Fuel = MathF.Max(0f, form.Fuel - FuelPerSecond * dt * MathF.Min(1f, push.Length() / best));
    }

    internal void Clear()
    {
        foreach (Entity player in _forms.Keys.ToArray()) End(player);
        _mod.World.ChampionRequested -= _onRequest;
    }

    private void OnRequest(Entity player, ChampionRequest request)
    {
        if (StepsAside) return;
        bool changed = _forms.ContainsKey(player);
        if (request.Name.Length == 0 || changed && request.Toggles) End(player);
        else if (!changed) Become(player, request.Name, request.Seconds, request.Health);
    }

    /// <summary>What would kill the monster only ends it.</summary>
    private bool OnDamage(ref GameHooks.PlayerDamageArgs args)
    {
        if (!_forms.TryGetValue(args.Target, out Form? form) || form.Health <= 0f || args.DamageTake < args.Target.Health) return false;
        End(args.Target);
        args.DamageTake = args.DamageSave = 0f;
        return false;
    }

    private static void SetModel(Entity player, string model)
    {
        Vector3 mins = player.Mins, maxs = player.Maxs;
        Api.Entities.SetModel(player, model);
        Api.Entities.SetSize(player, mins, maxs);
    }

    private static void Block(Entity player, float seconds)
    {
        WeaponContext hand = QuakeWeaponRegistry.Context(player, 0);
        hand.AttackFinished = MathF.Max(hand.AttackFinished, QuakeGame.Now + seconds);
    }
}
