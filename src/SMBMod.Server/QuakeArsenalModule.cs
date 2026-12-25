using SMBMod.Server.Items;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;

namespace SMBMod.Server;

/// <summary>
/// Connects the weapons, items and status effects to a running server. The plugin's main class creates one, calls
/// <see cref="Install"/> while the server loads and <see cref="Uninstall"/> when it stops, and passes client messages to
/// <see cref="HandlePacket"/>.
/// </summary>
public sealed class QuakeArsenalModule
{
    /// <summary>What the host's weapon commands send.</summary>
    private const int KeyNext = 10, KeyLast = 11, KeyPrevious = 12, KeyBest = 13, KeyDrop = 17;

    private const float SyncInterval = 1f;

    private readonly Dictionary<Player, (int Version, float Time)> _synced = [];
    private readonly HashSet<Player> _shopShown = [];
    private IServerModContext? _context;
    private bool _shopWasOpen;

    /// <summary>Let effects and passives change speed, gravity and jumps through the host's own player movement. Turn it off
    /// when the plugin moves players itself and reads <see cref="StatusEffectManager.Modifiers"/> there.</summary>
    public bool ChangeMovement { get; init; } = true;
    /// <summary>Give fresh players Quake's axe, shotgun and 25 shells.</summary>
    public bool StartingWeapons { get; init; } = true;
    /// <summary>Only while true does the module touch players; for servers that also run the host's own modes.</summary>
    public Func<bool> Enabled { get; init; } = static () => true;

    /// <summary>When integrated, the core handles map damage, health decay and boot collisions.</summary>
    public bool UseCoreRules { get; init; }

    public GameBoyServerSync? GameBoy { get; private set; }

    public void Install(IServerModContext context)
    {
        if (_context is not null) return;
        _context = context;
        QuakeDamageRules.Install(UseCoreRules);
        GameBoy = new GameBoyServerSync(context.Channel, context.PeerIdOf, Everyone);

        foreach (string name in QuakeItemManager.ClassNames) context.RegisterMapEntitySpawner(name, map => Enabled() && QuakeItemManager.SpawnFromMap(map));
        foreach (string name in MapItems.ClassNames) context.RegisterMapEntitySpawner(name, map => Enabled() && MapItems.SpawnFromMap(map));
        context.RegisterMapEntitySpawner("cannon", map =>
        {
            if (!Enabled()) return false;
            Entity e = map.Entity ??= Qc.Spawn(map.ClassName, map.Origin);
            SmbStates.Forget(e);
            e.Smb().Dmg = map.GetFloat("dmg");
            e.Smb().Speed = map.GetFloat("speed");
            Api.Entities.SetModel(e, "progs/cannon.mdl");
            Cannon.Place(e, 0f);
            return true;
        });

        foreach (string name in GameBoyServerSync.Commands)
            context.RegisterClientCommand(name, c => GameBoy.Command(c.Player, name));
        context.RegisterClientCommand("shop", c =>
        {
            if (c.Args.Count == 1) QuakeShopkeeper.Buy(c.Player, c.Args[0], c.Reply);
            else c.Reply(QuakeShopkeeper.Usage);
            return true;
        }, "Buy something from the shopkeeper");

        context.AddHook(GameHooks.ServerTick, OnTick);
        context.AddHook(GameHooks.PlayerPreThink, OnPreThink);
        context.AddHook(GameHooks.PlayerPostThink, OnPostThink);
        context.AddHook(GameHooks.PlayerSpawn, OnSpawn);
        context.AddHook(GameHooks.PlayerDeath, OnDeath);
        context.AddHook(GameHooks.PlayerImpulse, OnImpulse, HookOrder.First);
        context.AddHook(GameHooks.ClientDisconnected, OnDisconnected);
        context.AddHook(GameHooks.PlayerPhysicsModify, OnPhysics);
        context.AddHook(MutatorHooks.PlayerJump, OnJump);
    }

    /// <summary>Undoes what the context does not undo by itself.</summary>
    public void Uninstall()
    {
        if (_context is null) return;
        QuakeDamageRules.Uninstall();
        QuakeProjectileManager.Reset();
        QuakeShopkeeper.Reset();
        _synced.Clear();
        _shopShown.Clear();
        GameBoy = null;
        _context = null;
    }

    /// <summary>A message from a client's mod. False when it is not for this module.</summary>
    public bool HandlePacket(Player player, ReadOnlySpan<byte> payload)
    {
        if (_context is null || payload.IsEmpty) return false;
        switch (payload[0])
        {
            case SmbNetEvents.C2S_ShopPurchase when SmbClientMessages.TryReadShopPurchase(payload[1..], out int item):
                QuakeShopkeeper.HandlePurchase(player, item, text => MapMover.Centerprint(player, text));
                SendShop(player, show: true);
                return true;
            case SmbNetEvents.C2S_ShopClose:
                return true;
            default:
                return GameBoy?.HandlePacket(player, payload) == true;
        }
    }

    private static IEnumerable<Player> Players() => Everyone().Where(static p => !p.IsObserver);
    /// <summary>Spectators too: they watch other players' Game Boys and can raise one of their own.</summary>
    private static IEnumerable<Player> Everyone() => Qc.Players().OfType<Player>().Where(static p => !p.IsFreed);

    // ---- hooks --------------------------------------------------------------------------------------------------------

    private bool OnTick(ref GameHooks.ServerTickArgs args)
    {
        if (!Enabled()) return false;
        foreach (Entity e in (Api.Entities.All ?? []).ToArray())
            if (!e.IsFreed && Qc.IsMonster(e)) StatusEffectManager.Tick(e);
        Player[] players = [.. Players()];
        foreach (Player player in players) StatusEffectManager.Tick(player);
        SmbRules.PlayerCount = players.Length;
        foreach (Player player in players)
        {
            if (Qc.IsAlive(player))
            {
                Weapons.QuakePassives.Tick(player);
                QuakeItemManager.RegenerateMana(player);
                if (!UseCoreRules) QuakeItemManager.RotHealth(player);
                Cannon.Fly(player);
            }
            SyncEffects(player);
        }
        GameBoy?.Tick();
        bool open = QuakeShopkeeper.IsOpen;
        if (open != _shopWasOpen)
        {
            _shopWasOpen = open;
            foreach (Player player in players) SendShop(player, show: false);
        }
        return false;
    }

    /// <summary>The full list whenever it changes, and once a second while there is one, in case a message was lost.</summary>
    private void SyncEffects(Player player)
    {
        if (player.IsBot || _context is not { } context) return;
        StatusEffectSet effects = player.Smb().Effects;
        _synced.TryGetValue(player, out (int Version, float Time) last);
        if (last.Version == effects.Version && (effects.Count == 0 || Qc.Time >= last.Time && Qc.Time < last.Time + SyncInterval)) return;
        if (context.Channel.SendToClient(context.PeerIdOf(player), SmbNetEvents.StatusEffectsSync, StatusEffectManager.Serialize(player)))
            _synced[player] = (effects.Version, Qc.Time);
    }

    private void SendShop(Player player, bool show)
    {
        if (player.IsBot || QuakeShopkeeper.SyncedByModule || _context is not { } context) return;
        foreach (byte[] message in QuakeShopkeeper.Encode(player, show))
            context.Channel.SendToClient(context.PeerIdOf(player), SmbNetEvents.ShopState, message);
    }

    private bool OnSpawn(ref GameHooks.PlayerSpawnArgs args)
    {
        if (!Enabled()) return false;
        Player player = args.Player;
        StatusEffectManager.RemoveAll(player);
        QuakeWeaponRegistry.Clear(player);
        GameBoyServerSync.PlayerReset(player);
        player.Smb().ResetPlayer();
        if (!StartingWeapons) return false;
        player.OwnedWeaponSet.Clear();
        foreach (QuakeAmmo kind in Enum.GetValues<QuakeAmmo>())
            if (kind != QuakeAmmo.None) Qc.SetAmmo(player, kind, kind == QuakeAmmo.Shells ? 25f : 0f);
        QuakeWeaponRegistry.Give(player, QuakeWeaponId.Axe, ammo: false);
        QuakeWeaponRegistry.Give(player, QuakeWeaponId.Shotgun, ammo: false);
        // Handed out at the start, not found: the map may still give the first one it places.
        player.Smb().Collected.Clear();
        QuakeWeaponRegistry.Select(player, QuakeWeaponId.Shotgun);
        return false;
    }

    private bool OnDeath(ref GameHooks.PlayerDeathArgs args)
    {
        if (!Enabled()) return false;
        Player player = args.Victim;
        if (SmbRules.Deathmatch != 0 || SmbRules.Coop) Backpack.Drop(player);
        StatusEffectManager.RemoveAll(player, EffectRemoval.Normal);
        QuakeWeaponRegistry.Clear(player);
        return false;
    }

    private bool OnDisconnected(ref GameHooks.ClientArgs args)
    {
        _synced.Remove(args.Player);
        _shopShown.Remove(args.Player);
        GameBoyServerSync.PlayerReset(args.Player, gone: true);
        SmbStates.Forget(args.Player);
        return false;
    }

    private bool OnImpulse(ref GameHooks.PlayerImpulseArgs args)
    {
        if (!Enabled() || !Qc.IsAlive(args.Player)) return false;
        Player player = args.Player;
        if (player.Smb().Owned.Count == 0) return false;
        if (GravityGun.MoveHeld(player, args.Impulse)) return args.Handled = true;
        switch (args.Impulse)
        {
            case KeyNext: QuakeWeaponRegistry.Cycle(player, 1); break;
            case KeyPrevious: QuakeWeaponRegistry.Cycle(player, -1); break;
            case KeyLast: QuakeWeaponRegistry.SwitchToLast(player); break;
            case KeyBest: QuakeWeaponRegistry.SwitchToBest(player); break;
            case KeyDrop: QuakeWeaponRegistry.Drop(player); break;
            case >= 1 and <= 9: QuakeWeaponRegistry.SelectImpulse(player, args.Impulse); break;
            default: return false;
        }
        return args.Handled = true;
    }

    // ---- movement -----------------------------------------------------------------------------------------------------

    private bool OnPreThink(ref GameHooks.PlayerThinkArgs args)
    {
        if (!Enabled() || !ChangeMovement) return false;
        Player player = args.Player;
        SmbState s = player.Smb();
        if (player.OnGround) s.DoubleJumped = false;
        // Both kinds of boots jump again and again while the key is held.
        if (player.OnGround && (Qc.HasEffect(player, QuakeStatusEffectId.JumpBoots) || Qc.HasPassive(player, QuakePassive.BunnyBoots)))
            player.Flags |= EntFlags.JumpReleased;
        return false;
    }

    private bool OnPostThink(ref GameHooks.PlayerThinkArgs args)
    {
        if (!UseCoreRules && Enabled() && Qc.IsAlive(args.Player) && Qc.HasEffect(args.Player, QuakeStatusEffectId.JumpBoots)) Boots.Stomp(args.Player);
        return false;
    }

    private bool OnPhysics(ref GameHooks.PlayerPhysicsModifyArgs args)
    {
        if (!Enabled() || !ChangeMovement) return false;
        StatusModifiers modifiers = StatusEffectManager.Modifiers(args.Player);
        args.MaxSpeedMultiplier *= modifiers.MoveSpeed * (Qc.HasPassive(args.Player, QuakePassive.HermesBoots) ? 1.5f : 1f);
        args.GravityMultiplier *= modifiers.Gravity;
        return false;
    }

    private bool OnJump(ref MutatorHooks.PlayerJumpArgs args)
    {
        if (!Enabled() || !ChangeMovement) return false;
        Entity player = args.Player;
        SmbState s = player.Smb();
        args.JumpHeight *= StatusEffectManager.Modifiers(player).JumpHeight;
        if (!player.OnGround && !args.Multijump && !s.DoubleJumped && (player.Flags & EntFlags.JumpReleased) != 0
            && Qc.HasEffect(player, QuakeStatusEffectId.DoubleJumpBoots))
        {
            s.DoubleJumped = true;
            args.Multijump = true;
            args.JumpHeight *= 1.5f;
        }
        return false;
    }
}
