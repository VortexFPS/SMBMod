using System.Numerics;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;

namespace SMBMod.Server.Weapons;

/// <summary>
/// gameboy.qc: a handheld console that is also a weapon. Lowered, fire throws an explosive cartridge; the other button
/// raises it to play. While it is raised every button belongs to the game on its screen.
/// </summary>
[Weapon]
public sealed class GameBoyWeapon : QuakeWeaponBase
{
    public const string CartClass = "gameboy_cart";

    public GameBoyWeapon() : base(QuakeWeaponId.Gameboy)
    {
        Damage = 48f;
        Splash = 42f;
        Refire = 0.45f;
        Speed = 920f;
        Kick = -2f;
        FireSound = "weapons/gameboy_cart_launch.wav";
    }

    protected internal override void Raised(WeaponContext c)
    {
        GameBoy.Of(c.Actor).Button2Held = true; // the press that chose the weapon does not raise the screen
        GameBoy.Of(c.Actor).Changed = true;
    }

    protected internal override void Lowered(WeaponContext c)
    {
        GameBoy.ForceLower(c.Actor);
        GameBoy.Of(c.Actor).Changed = true;
    }

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        GameBoyState state = GameBoy.Of(c.Actor);
        if (state.Active) return;
        if (!alt) state.Button2Held = false;
        else if (!state.Button2Held && Qc.Time >= state.RaiseCooldown)
        {
            state.Button2Held = true;
            GameBoy.Raise(c.Actor);
            return;
        }
        base.Think(c, fire, false);
    }

    protected override void Fire(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 velocity = v.F * Speed + v.U * 130f + v.R * (Qc.Crandom() * 14f);
        Entity cart = QuakeProjectileManager.Launch(new Shot(c.Actor, Id, c.ShotOrigin(v), velocity)
        {
            ClassName = CartClass, Model = "progs/p_gameboy_cart.mdl", Move = MoveType.Toss, HalfSize = 4f, Damage = Damage, Life = 4.5f,
            Spin = new Vector3(360f, 720f, 240f), Touch = Hit, Expire = p => Burst(p, null),
        });
        QuakeProjectileManager.Every(cart, 0.05f, static p =>
        {
            if (!Qc.InLiquid(p.Origin)) Qc.Effect(QuakeEffectId.EfFlame, p.Origin, p.Velocity * -0.1f);
        }, p => Burst(p, null), 0.04f);
    }

    private void Hit(Entity cart, Entity other)
    {
        if (!Qc.Damageable(other)) { Burst(cart, null); return; }
        float direct = Damage + 12f * Qc.Random();
        if (Qc.ResistsExplosions(other)) direct *= 0.5f;
        QuakeProjectileManager.HitDirect(cart, other, direct);
        if ((other.TakeDamage == DamageMode.Aim || Qc.IsPlayer(other)) && Qc.IsAlive(other)
            && (other.Smb().Traits & (TargetTraits.Metal | TargetTraits.ExplosionResistant)) == 0)
            QuakeProjectileManager.InternalFire(cart.Owner, Id, other);
        Burst(cart, other);
    }

    private void Burst(Entity cart, Entity? direct)
    {
        Qc.SoundAt(cart.Origin, "weapons/gameboy_cart_hit.wav");
        for (int i = 0; i < 2; i++) QuakeProjectileManager.FireSpark(cart, cart.Owner, Id);
        QuakeProjectileManager.Explode(cart, Splash, direct);
    }
}

/// <summary>What the server knows about one player's Game Boy.</summary>
public sealed class GameBoyState
{
    /// <summary>The screen is up and takes the buttons.</summary>
    public bool Active;
    public bool Button2Held;
    public float RaiseCooldown;
    /// <summary>Something spectators or the owner need to hear about.</summary>
    public bool Changed;
    /// <summary>Name of the cartridge that is running; empty in the menu.</summary>
    public string Cart = "";
    public byte Buttons1, Buttons2, Session;
    public bool Menu, Muted, Watched;
    public byte? LastShot;
    public Shared.GameBoy.GameBoyScreenRelay? Relay;
    public float NextFrame, NextState;
    /// <summary>The player whose screen this spectator was last sent.</summary>
    public Entity? Watching;
}

/// <summary>Raising and lowering the console (<c>Gameboy_ForceLower</c>).</summary>
public static class GameBoy
{
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Entity, GameBoyState> States = new();

    public static GameBoyState Of(Entity player) => States.GetValue(player, static _ => new GameBoyState());
    public static bool Holding(Entity player) => player.Smb().Selected == QuakeWeaponId.Gameboy;
    public static void Forget(Entity player) => States.Remove(player);

    public static void Raise(Entity player)
    {
        GameBoyState s = Of(player);
        if (s.Active) return;
        s.Active = s.Changed = s.Button2Held = true;
        s.RaiseCooldown = Qc.Time + 0.35f;
        Qc.Sound(player, VortexArena.Common.Services.SoundChannel.WeaponAuto, "weapons/gameboy_poweron.wav", 0.9f);
    }

    public static void ForceLower(Entity player)
    {
        if (!States.TryGetValue(player, out GameBoyState? s) || !s.Active) return;
        s.Active = s.Menu = false;
        s.Relay = null;
        s.Changed = true;
        s.Buttons1 = s.Buttons2 = 0;
        s.RaiseCooldown = Qc.Time + 0.45f;
        s.Button2Held = true;
        if (player is Player { IsObserver: true }) return;
        WeaponContext c = QuakeWeaponRegistry.Context(player, 0);
        c.AttackFinished = MathF.Max(c.AttackFinished, Qc.Time + 0.45f);
    }
}
