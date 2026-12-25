using System.Numerics;
using SMBMod.Server.StatusEffects;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;

namespace SMBMod.Server.Weapons;

/// <summary>
/// A Quake weapon inside Vortex Arena. The host sees an ordinary <see cref="Weapon"/>; the port of the QuakeC
/// <c>wr_think</c> is <see cref="Think"/>, or just <see cref="Fire"/> for the many weapons that do one thing per trigger pull.
///
/// Vortex Arena's own refire gate, clips and balance cvars are not used: Quake weapons keep time in
/// <see cref="WeaponContext"/> and take ammunition themselves, so mission pack ammunition and mana work the same way.
/// </summary>
public abstract class QuakeWeaponBase : Weapon
{
    protected QuakeWeaponBase(QuakeWeaponId id)
    {
        Id = id;
        Def = QuakeWeapons.Get(id);
        NetName = QuakeWeaponRegistry.HostName(id);
        DisplayName = Def.DisplayName;
        Impulse = Def.Impulse;
        Color = new Vector3(Def.ColorR, Def.ColorG, Def.ColorB);
        MenuRegistered = false;
        AmmoType = Def.Ammo switch
        {
            QuakeAmmo.Shells => ResourceType.Shells,
            QuakeAmmo.Nails or QuakeAmmo.LavaNails => ResourceType.Bullets,
            QuakeAmmo.Rockets or QuakeAmmo.MultiRockets or QuakeAmmo.Drills => ResourceType.Rockets,
            QuakeAmmo.Cells or QuakeAmmo.Plasma => ResourceType.Cells,
            _ => ResourceType.None,
        };
        ViewModel = Def.ViewModel;
        WorldModel = ItemModel = Def.WorldModel;
    }

    public QuakeWeaponId Id { get; }
    public QuakeWeaponDef Def { get; }

    /// <summary>Damage of one hit (one pellet, one nail, one swing) before any modifier; 0 for weapons that do not hurt.</summary>
    public float Damage { get; protected init; }
    /// <summary>Seconds between attacks.</summary>
    public float Refire { get; protected init; } = 0.5f;
    /// <summary>Ammunition per attack.</summary>
    public float AmmoCost { get; protected init; }
    public float ManaCost { get; protected init; }
    /// <summary>Projectile speed; 0 for weapons that hit at once.</summary>
    public float Speed { get; protected init; }
    /// <summary>Splash damage, when it differs from a direct hit.</summary>
    public float Splash { get; protected init; }
    /// <summary>Reach of a melee weapon.</summary>
    public float Reach { get; protected init; }
    public string FireSound { get; protected init; } = "";
    /// <summary>Random pitch, as all instruments have.</summary>
    protected bool RandomPitch { get; init; }
    protected float Kick { get; init; }

    public string DeathType => Qc.DeathTypeOf(Id);

    public override string? Crosshair => Def.Crosshair.Length == 0 ? null : Def.Crosshair;
    public override float CrosshairSize => Def.CrosshairSize;
    public override float RefireFor(FireMode fire) => Refire;
    public override float AnimtimeFor(FireMode fire) => Refire;
    public override float BotAimShotSpeed(float defaultSpeed) => Speed > 0f ? Speed : defaultSpeed;

    public sealed override void WrThink(Entity actor, WeaponSlot slot, FireMode fire)
    {
        // The host calls Primary every tick and Secondary on top while its button is down; both buttons are read here.
        if (fire != FireMode.Primary) return;
        WeaponSlotState state = actor.WeaponState(slot);
        QuakeWeaponRegistry.Drive(this, actor, state.ButtonAttack, state.ButtonAttack2);
    }

    public sealed override void WrSetup(Entity actor, WeaponSlot slot) => QuakeWeaponRegistry.Raise(actor, Id);
    public sealed override void WrGoneThink(Entity actor, WeaponSlot slot) => QuakeWeaponRegistry.Lower(actor);
    public sealed override void WrPlayerDeath(Entity actor, WeaponSlot slot) => QuakeWeaponRegistry.Lower(actor);
    public sealed override void WrResetPlayer(Entity actor, WeaponSlot slot) { }
    public sealed override void WrReload(Entity actor, WeaponSlot slot) { }

    public sealed override bool WrCheckAmmo(Entity actor, WeaponSlot slot, bool secondary)
        => HasAmmo(QuakeWeaponRegistry.Context(actor, slot.Index));

    /// <summary><c>wr_checkammo1</c>.</summary>
    public virtual bool HasAmmo(WeaponContext c)
    {
        if (!Qc.IsPlayer(c.Actor)) return true;
        if (Def.Ammo != QuakeAmmo.None && Qc.Ammo(c.Actor, Def.Ammo) < MathF.Max(1f, AmmoCost)) return false;
        return true;
    }

    /// <summary>
    /// Whether switching to this weapon makes sense. Mana weapons count as usable even when empty, because mana comes back.
    /// </summary>
    public virtual bool Usable(Entity player) => HasAmmo(QuakeWeaponRegistry.Context(player, 0));

    protected virtual bool HasMana(WeaponContext c, float cost) => !Qc.IsPlayer(c.Actor) || c.Actor.Smb().Mana >= cost;

    /// <summary>Called every tick while the weapon is up (<c>wr_think</c>).</summary>
    protected internal virtual void Think(WeaponContext c, bool fire, bool alt)
    {
        if (fire && c.Ready) TryFire(c);
    }

    /// <summary>One attack if ammunition and mana allow: pay, play the sound, kick the view, fire, wait.</summary>
    protected bool TryFire(WeaponContext c)
    {
        if (!CanFire(c)) return false;
        Pay(c);
        if (FireSound.Length != 0) Qc.FireSound(c.Actor, FireSound, 1f, RandomPitch ? MusicPitch() : 1f);
        if (Kick != 0f) Qc.Punch(c.Actor, Kick);
        c.Prepare(Refire);
        Fire(c);
        return true;
    }

    protected bool CanFire(WeaponContext c)
    {
        if (!HasAmmo(c))
        {
            QuakeWeaponRegistry.SwitchToBest(c.Actor);
            return false;
        }
        return HasMana(c, ManaCost);
    }

    protected void Pay(WeaponContext c)
    {
        if (AmmoCost > 0f) Qc.TakeAmmo(c.Actor, Def.Ammo, AmmoCost);
        if (ManaCost > 0f) Qc.TakeMana(c.Actor, ManaCost);
    }

    /// <summary>What one trigger pull does.</summary>
    protected virtual void Fire(WeaponContext c) { }

    /// <summary>The weapon came up or is about to go away.</summary>
    protected internal virtual void Raised(WeaponContext c) { }
    protected internal virtual void Lowered(WeaponContext c) { }

    /// <summary><c>W_Music_PitchFromAngles</c> with its default random mode.</summary>
    protected static float MusicPitch() => 1f / QMathBound(0.8f, Qc.Random() * 2f, 1.3f);

    private static float QMathBound(float low, float value, float high) => MathF.Min(high, MathF.Max(low, value));
}
