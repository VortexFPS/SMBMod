using System.Numerics;
using SMBMod.Server.StatusEffects;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Weapons;

/// <summary>grenade_launcher.qc.</summary>
[Weapon]
public sealed class GrenadeLauncher : QuakeWeaponBase
{
    public GrenadeLauncher() : base(QuakeWeaponId.GrenadeLauncher)
    {
        Damage = 120f;
        Refire = 0.6f;
        AmmoCost = 1f;
        Speed = 600f;
        Kick = -2f;
        FireSound = "weapons/grenade.wav";
    }

    protected override void Fire(WeaponContext c)
        => QuakeProjectileManager.Grenade(c.Actor, Id, c.ShotOrigin(c.View), Toss(c), Damage);

    /// <summary>The usual throw: 600 forward, 200 up, a little scatter.</summary>
    internal static Vector3 Toss(WeaponContext c, float forward = 600f, float up = 200f, float scatter = 10f)
    {
        Axes v = c.View;
        // With a level view the throw follows the aim instead, as in the original.
        if (Qc.ViewAngles(c.Actor).X == 0f && forward == 600f) return Qc.Aim(c.Actor, v, c.ShotOrigin(v), 10000f) * forward + new Vector3(0f, 0f, up);
        return v.F * forward + v.U * up + v.R * (Qc.Crandom() * scatter) + v.U * (Qc.Crandom() * scatter);
    }
}

/// <summary>multi_grenade.qc: bursts into five small grenades after a second.</summary>
[Weapon]
public sealed class MultiGrenade : QuakeWeaponBase
{
    public const int Cluster = 5;

    public MultiGrenade() : base(QuakeWeaponId.MultiGrenade)
    {
        Damage = 120f;
        Splash = 90f;
        Refire = 0.6f;
        AmmoCost = 1f;
        Speed = 600f;
        Kick = -2f;
        FireSound = "weapons/grenade.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Entity parent = QuakeProjectileManager.Grenade(c.Actor, Id, c.ShotOrigin(c.View), GrenadeLauncher.Toss(c), Damage, 1f,
            QuakeProjectileId.None, "progs/mervup.mdl");
        parent.ClassName = "multi_grenade";
        Qc.ThinkIn(parent, 1f, Split);
    }

    private void Split(Entity parent)
    {
        if (parent.Owner is not { } owner) { Qc.Remove(parent); return; }
        Vector3 org = parent.Origin;
        for (int i = 0; i < Cluster; i++)
        {
            Axes v = Axes.From(new Vector3(0f, i * 72f, 0f));
            Vector3 velocity = v.F * (100f - 30f + Qc.Random() * 60f) + v.U * (400f - 30f + Qc.Random() * 60f) + v.R * (-20f + Qc.Random() * 40f);
            Entity mini = QuakeProjectileManager.Grenade(owner, Id, org, velocity, Qc.IsPlayer(owner) ? Splash : 60f, 1f + Qc.Crandom() * 0.5f,
                QuakeProjectileId.None, "progs/mervup.mdl");
            mini.ClassName = "mini_grenade";
        }
        Qc.SoundAt(org, "weapons/grenade.wav");
        Qc.Remove(parent);
    }
}

/// <summary>multi_rocket.qc: four rockets side by side.</summary>
[Weapon]
public sealed class MultiRocket : QuakeWeaponBase
{
    public static readonly float[] Fan = [-6.6f, -3.3f, 3.3f, 6.6f];

    public MultiRocket() : base(QuakeWeaponId.MultiRocket)
    {
        QuakeProjectileDef def = QuakeProjectiles.Get(QuakeProjectileId.MultiRocket);
        Damage = def.Damage;
        Speed = def.Speed;
        Refire = 0.8f;
        AmmoCost = 1f;
        Kick = -2f;
        FireSound = "weapons/sgun1.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v);
        Vector3 aim = QMath.VecToAngles(Qc.Aim(c.Actor, v, org, Speed));
        // Direction angles have the pitch turned the other way round from view angles.
        foreach (float yaw in Fan)
            QuakeProjectileManager.FromCatalog(c.Actor, Id, QuakeProjectileId.MultiRocket, org, Axes.From(new Vector3(-aim.X, aim.Y + yaw, 0f)).F);
    }
}

/// <summary>proximity_gun.qc: mines that stick, arm themselves and go off when something comes near.</summary>
[Weapon]
public sealed class ProximityGun : QuakeWeaponBase
{
    public const string MineClass = "proximity_grenade";
    public const int MaxMines = 15;
    public const float TriggerRange = 140f;

    public ProximityGun() : base(QuakeWeaponId.ProximityGun)
    {
        Damage = 95f;
        Refire = 0.6f;
        AmmoCost = 1f;
        Speed = 600f;
        Kick = -2f;
        FireSound = "hipweap/proxbomb.wav";
    }

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        if (alt && !fire && c.Ready)
        {
            c.Prepare(Refire);
            foreach (Entity mine in Mines(c.Actor))
                if (mine.MoveType == MoveType.None) Trip(mine);
            return;
        }
        base.Think(c, fire, alt);
    }

    public static List<Entity> Mines(Entity owner)
        => [.. QuakeProjectileManager.Live.Where(m => !m.IsFreed && m.ClassName == MineClass && m.Owner == owner)];

    protected override void Fire(WeaponContext c)
    {
        Entity mine = QuakeProjectileManager.Launch(new Shot(c.Actor, Id, c.ShotOrigin(c.View), GrenadeLauncher.Toss(c))
        {
            ClassName = MineClass, Model = "progs/proxbomb.mdl", Move = MoveType.Toss, HalfSize = 1f, Damage = Damage, Life = 1000f,
            Spin = new Vector3(100f, 600f, 100f), Touch = Stick,
        });
        mine.Smb().Delay = Qc.Time + 15f + 10f * Qc.Random();
        Qc.ThinkIn(mine, 2f, Watch);
    }

    private static void Stick(Entity mine, Entity other)
    {
        if (other.ClassName == MineClass || mine.MoveType == MoveType.None) return;
        if (other.TakeDamage == DamageMode.Aim || Qc.IsPlayer(other) || Qc.IsMonster(other) || other.Velocity.LengthSquared() > 0f) { Blow(mine); return; }
        Qc.HitSound(mine, "weapons/bounce.wav");
        mine.MoveType = MoveType.None;
        mine.Velocity = mine.AVelocity = Vector3.Zero;
        mine.GroundEntity = other;
        Api.Entities.SetSize(mine, new Vector3(-8f), new Vector3(8f));
    }

    private static void Watch(Entity mine)
    {
        SmbState s = mine.Smb();
        Entity? owner = mine.Owner;
        if (owner is null || owner.IsFreed || Qc.Time > s.Delay || Mines(owner).Count > MaxMines
            || mine.GroundEntity is { } floor && floor.Velocity.LengthSquared() > 0f)
        {
            Blow(mine);
            return;
        }
        // From here on it can be shot.
        if (mine.TakeDamage == DamageMode.No)
        {
            mine.TakeDamage = DamageMode.Yes;
            mine.SetResource(ResourceType.Health, 5f);
            mine.GtEventDamage = Shot;
        }
        foreach (Entity it in Qc.InRadius(mine.Origin, TriggerRange))
        {
            if (it == owner || it == mine || !(Qc.IsPlayer(it) || Qc.IsMonster(it)) || !Qc.IsAlive(it) || !Qc.ValidTarget(it, owner)) continue;
            if (!Qc.CanDamage(it, mine.Origin, mine)) continue;
            Trip(mine);
            return;
        }
        Qc.ThinkIn(mine, 0.25f, Watch);
    }

    /// <summary>The warning, then the blast half a second later.</summary>
    private static void Trip(Entity mine)
    {
        if (mine.Smb().Cnt != 0f) return;
        mine.Smb().Cnt = 1f;
        Qc.HitSound(mine, "hipweap/proxwarn.wav");
        Qc.ThinkIn(mine, 0.5f, Blow);
    }

    private static void Shot(Entity mine, Entity? inflictor, Entity? attacker, string deathType, float damage, Vector3 at, Vector3 force)
    {
        float left = Qc.Health(mine) - damage;
        mine.SetResourceExplicit(ResourceType.Health, MathF.Max(0f, left));
        if (left > 0f) return;
        mine.TakeDamage = DamageMode.No;
        Qc.ThinkIn(mine, 0.1f, Blow);
    }

    private static void Blow(Entity mine)
    {
        mine.TakeDamage = DamageMode.No;
        QuakeProjectileManager.Explode(mine, mine.Smb().Dmg);
    }
}

/// <summary>driller.qc: a rocket that bores through what it hits, slowing down each time.</summary>
public sealed class Driller : QuakeWeaponBase
{
    public Driller() : base(QuakeWeaponId.Driller)
    {
        QuakeProjectileDef def = QuakeProjectiles.Get(QuakeProjectileId.Drill);
        Damage = def.Damage;
        Splash = def.Radius;
        Speed = def.Speed > 0f ? def.Speed : 1000f;
        Refire = 1.25f;
        AmmoCost = 1f;
        Kick = -2f;
        FireSound = "weapons/drill_shot.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v) - v.U * 4f;
        Vector3 dir = Qc.Aim(c.Actor, v, org, Speed);
        Dictionary<Entity, float> again = [];
        float slowUntil = 0f;
        Entity drill = QuakeProjectileManager.Launch(new Shot(c.Actor, Id, org, dir * Speed)
        {
            ClassName = "drill", Look = QuakeProjectileId.Drill, Solid = Solid.Trigger, Damage = Damage, Life = 6f,
            Touch = (p, other) =>
            {
                if (other.Solid == Solid.Bsp && !Qc.Damageable(other)) QuakeProjectileManager.Explode(p, Splash);
            },
            Expire = p => QuakeProjectileManager.Explode(p, Splash),
        });
        Qc.Sound(drill, SoundChannel.Item, "weapons/drill_loop.wav", 1f, 1f, true);
        QuakeProjectileManager.Every(drill, 0.001f, p =>
        {
            foreach (Entity it in Qc.InRadius(p.Origin, 8f))
            {
                if (it == p.Owner || it.Smb().IsProjectile || again.TryGetValue(it, out float at) && Qc.Time < at) continue;
                again[it] = Qc.Time + 0.1f;
                slowUntil = Qc.Time + 0.1f;
                Qc.Effect(QuakeEffectId.DrillTouch, p.Origin);
                QuakeProjectileManager.HitDirect(p, it, Damage, QuakeAmmo.Rockets);
                if (p.IsFreed) return;
            }
            p.Velocity = dir * (Qc.Time < slowUntil ? 20f : Speed);
        }, p => QuakeProjectileManager.Explode(p, Splash), 0.001f);
    }
}

/// <summary>goldy.qc: a tossed goldfish that confuses whoever it hits.</summary>
public sealed class Goldy : QuakeWeaponBase
{
    public Goldy() : base(QuakeWeaponId.Goldy)
    {
        Damage = 100f;
        Splash = 120f;
        Refire = 0.7f;
        AmmoCost = 1f;
        Speed = 1000f;
        Kick = -2f;
    }

    protected override void Fire(WeaponContext c)
    {
        Qc.FireSound(c.Actor, $"weapons/goldy_fire{1 + Qc.RandomInt(3)}.wav");
        QuakeProjectileManager.Launch(new Shot(c.Actor, Id, c.ShotOrigin(c.View), GrenadeLauncher.Toss(c, 1000f))
        {
            ClassName = "goldy", Look = QuakeProjectileId.Goldy, Move = MoveType.Toss, HalfSize = 8f, Damage = Damage,
            Touch = (p, other) =>
            {
                if (Qc.Damageable(other))
                {
                    float direct = Damage + Qc.Random() * 20f;
                    if (Qc.ResistsExplosions(other)) direct *= 0.5f;
                    QuakeProjectileManager.HitDirect(p, other, direct, QuakeAmmo.Rockets);
                    Confuse(other, p.Owner);
                }
                Qc.SoundAt(p.Origin, $"weapons/goldy_impact{1 + Qc.RandomInt(3)}.wav");
                Qc.Effect(QuakeEffectId.ExplosionSmall, p.Origin);
                QuakeProjectileManager.Explode(p, Splash, other, 0f, false);
            },
        });
    }

    /// <summary>What a confusing projectile does on top of its damage: players outside deathmatch, and monsters.</summary>
    private static void Confuse(Entity target, Entity? attacker)
    {
        if (target == attacker || !Qc.IsAlive(target) || !(Qc.IsMonster(target) || Qc.IsPlayer(target) && SmbRules.Deathmatch == 0)) return;
        float seconds = MathF.Floor(SmbRules.Skill + 3f + 2f * Qc.Random());
        if (StatusEffectManager.Remaining(target, QuakeStatusEffectId.Confused) < seconds)
            StatusEffectManager.Apply(target, QuakeStatusEffectId.Confused, seconds);
    }
}

/// <summary>loosecannon.qc: hold to shorten the fuse; the bomb hits hardest once it glows.</summary>
public sealed class LooseCannon : QuakeWeaponBase
{
    private const int Fuse = 40, HotFrom = 25;
    private const float Frame = 0.025f;

    public LooseCannon() : base(QuakeWeaponId.Loosecannon)
    {
        Damage = 160f;
        Splash = 80f;
        AmmoCost = 1f;
        Speed = 600f;
        Kick = -2f;
    }

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        if (!c.Flag)
        {
            if (!fire || !c.Ready || !CanFire(c)) return;
            c.Flag = true;
            c.Time1 = Qc.Time;
            Qc.FireSound(c.Actor, "pirate/loose_cannon_charge.wav");
            return;
        }
        int frame = Math.Min(Fuse, (int)((Qc.Time - c.Time1) / Frame + 0.01f));
        if (fire && frame < Fuse) return;
        c.Flag = false;
        Pay(c);
        c.AttackFinished = Qc.Time + Refire;
        Qc.FireSound(c.Actor, "weapons/grenade.wav");
        Qc.Sound(c.Actor, SoundChannel.WeaponAuto, "pirate/loose_cannon_fire.wav");
        Qc.Punch(c.Actor, Kick);
        Shoot(c, frame);
    }

    private void Shoot(WeaponContext c, int charge)
    {
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v);
        float forward = 200f * MathF.Max(1f, charge / (float)Fuse * 3f) * 3f;
        int start = charge >= HotFrom ? HotFrom : 1;
        float hotAt = Qc.Time + (HotFrom - start) * Frame;
        Entity ball = QuakeProjectileManager.Launch(new Shot(c.Actor, Id, org, v.F * forward + v.U * (200f + Qc.Crandom() * 10f) + v.R * (Qc.Crandom() * 10f))
        {
            ClassName = "grenade", Model = "progs/donk_ball.mdl", Move = MoveType.Bounce, Damage = Damage, Life = (Fuse - start) * Frame,
            Spin = new Vector3(300f), Expire = p => QuakeProjectileManager.Explode(p, Splash),
            Touch = (p, other) =>
            {
                if (!Qc.Damageable(other)) { Qc.HitSound(p, "weapons/bounce.wav"); return; }
                bool hot = Qc.Time >= hotAt;
                QuakeProjectileManager.HitDirect(p, other, hot ? Damage : 90f, QuakeAmmo.Rockets);
                if (hot) Qc.SoundAt(p.Origin, "pirate/double_donk.wav");
                QuakeProjectileManager.Explode(p, hot ? 140f : Splash, hot ? null : other);
            },
        });
        if (charge >= Fuse) QuakeProjectileManager.Explode(ball, Splash);
    }
}

/// <summary>multi_missile_launcher.qc: seven missiles in a burst for four rockets.</summary>
public sealed class MultiMissileLauncher : QuakeWeaponBase
{
    /// <summary>Right, up and ammunition of each missile of a burst.</summary>
    private static readonly (float Right, float Up, int Cost)[] Tubes =
        [(-2f, -8f, 1), (2f, -8f, 0), (6f, -8f, 1), (-6f, -12f, 0), (-2f, -12f, 1), (2f, -12f, 0), (6f, -12f, 1)];

    public MultiMissileLauncher() : base(QuakeWeaponId.Mmml)
    {
        Damage = 50f;
        Splash = 60f;
        Refire = 1.6f;
        Speed = 1000f;
    }

    public static int BurstCost => Tubes.Sum(static t => t.Cost);

    public override bool HasAmmo(WeaponContext c) => !Qc.IsPlayer(c.Actor) || Qc.Ammo(c.Actor, QuakeAmmo.Rockets) >= BurstCost;

    protected override void Fire(WeaponContext c)
    {
        for (int i = 0; i < Tubes.Length; i++)
        {
            (float right, float up, int cost) = Tubes[i];
            c.After(0.1f + i * 0.1f, () => Missile(c, right, up, cost));
        }
        c.After(0.7f, () => Qc.Sound(c.Actor, SoundChannel.WeaponAuto, "mmml/silo_clunk.wav"));
        c.After(1.1f, () => Qc.Sound(c.Actor, SoundChannel.WeaponAuto, "mmml/silo_load.wav"));
    }

    private void Missile(WeaponContext c, float right, float up, int cost)
    {
        if (cost > 0) Qc.TakeAmmo(c.Actor, QuakeAmmo.Rockets, cost);
        Qc.FireSound(c.Actor, $"mmml/fire{1 + Qc.RandomInt(4)}.wav");
        Qc.Punch(c.Actor, -2f);
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v) + v.R * right + v.U * up;
        QuakeProjectileManager.Launch(new Shot(c.Actor, Id, org, Qc.Aim(c.Actor, v, org, Speed) * Speed)
        {
            Look = QuakeProjectileId.Missile, Damage = Damage,
            Touch = (p, other) =>
            {
                if (Qc.Damageable(other))
                {
                    float direct = Damage + Qc.Random() * 10f;
                    if (Qc.ResistsExplosions(other)) direct *= 0.5f;
                    QuakeProjectileManager.HitDirect(p, other, direct, QuakeAmmo.Rockets);
                }
                QuakeProjectileManager.Explode(p, Splash, other);
            },
        });
    }
}

/// <summary>napalm_gun.qc: bombs that set their victim alight; three shots, then a reload.</summary>
[Weapon]
public sealed class NapalmGun : QuakeWeaponBase
{
    public NapalmGun() : base(QuakeWeaponId.Napalm)
    {
        Damage = 110f;
        Refire = 0.6f;
        AmmoCost = 1f;
        Speed = 800f;
        Kick = -2f;
        FireSound = "weapons/grenade.wav";
    }

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        if (c.Count >= 3 && c.Ready)
        {
            c.Count = 0;
            Qc.FireSound(c.Actor, "weapons/pkup.wav");
            c.AttackFinished = Qc.Time + 0.9f;
            return;
        }
        base.Think(c, fire, alt);
    }

    protected override void Fire(WeaponContext c)
    {
        c.Count++;
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v);
        Vector3 velocity = Qc.ViewAngles(c.Actor).X == 0f
            ? Qc.Aim(c.Actor, v, org, 1000f) * 600f + new Vector3(0f, 0f, 200f)
            : GrenadeLauncher.Toss(c, 800f, 250f);
        QuakeProjectileManager.Launch(new Shot(c.Actor, Id, org, velocity)
        {
            ClassName = "flame", Model = "progs/nbomb.mdl", Move = MoveType.Bounce, Damage = Damage, Spin = new Vector3(300f), Touch = Burst,
        });
    }

    private void Burst(Entity p, Entity other)
    {
        if (Qc.Damageable(other) && other.TakeDamage == DamageMode.Aim | Qc.IsPlayer(other) | Qc.IsMonster(other)
            && (other.Smb().Traits & TargetTraits.Metal) == 0 && !Qc.ResistsExplosions(other))
        {
            if (Qc.IsUndead(other)) QuakeProjectileManager.HitDirect(p, other, Damage);
            else QuakeProjectileManager.InternalFire(p.Owner, Id, other);
        }
        Api.Entities.SetOrigin(p, p.Origin - QMath.Normalize(p.Velocity) * 8f);
        for (int i = 0; i < 3; i++) QuakeProjectileManager.FireSpark(p, p.Owner, Id);
        QuakeProjectileManager.Explode(p, 0f);
    }
}

/// <summary>fish.qc: hold to wind up, let go to throw. A long wind-up throws a fish that goes through people or blows up.</summary>
public sealed class Fish : QuakeWeaponBase
{
    public Fish() : base(QuakeWeaponId.Fish)
    {
        Damage = 50f;
        Splash = 300f;
        Refire = 1f;
        AmmoCost = 1f;
        Speed = 450f;
    }

    /// <summary>Throws everything loose away from a point, less the farther it is. No damage.</summary>
    private static void Shove(Entity p, Vector3 from, float radius, float strength)
    {
        foreach (Entity it in Qc.InRadius(from, radius))
        {
            if (it.MoveType is MoveType.None or MoveType.Push || it != p.Owner && p.Smb().ClipGroup is { } g && it.Smb().ClipGroup == g) continue;
            Vector3 away = it.Origin - from;
            if (away.Length() >= radius) continue;
            Qc.LeaveGround(it);
            it.Velocity += QMath.Normalize(away) * (strength - strength / radius * away.Length());
        }
    }

    /// <summary>The wind-up counter after its original rounding: 0 to 4, or 7.1 for a super fish.</summary>
    public static float Rounded(float charge) => charge >= 7.1f ? 7.1f : charge > 4f ? 4f : charge;

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        if (c.Flag) return;
        if (c.Charge <= 0f)
        {
            if (!fire || !c.Ready || !CanFire(c)) return;
            Qc.FireSound(c.Actor, "weapons/ax1.wav");
            c.Time1 = Qc.Time;
            c.Charge = 0.1f;
            return;
        }
        float held = Qc.Time - c.Time1;
        if (fire || held < 0.3f)
        {
            // Seconds, counted from the fourth step of the wind-up, up to 10.1.
            c.Charge = Math.Clamp(held - 0.2f, 0.1f, 10.1f);
            c.AttackFinished = Qc.Time + Refire;
            return;
        }
        float charge = Rounded(c.Charge);
        c.Flag = true;
        c.AttackFinished = Qc.Time + Refire;
        c.After(0.5f, () =>
        {
            c.Flag = false;
            c.Charge = 0f;
            Pay(c);
            Throw(c, charge);
        });
    }

    private void Throw(WeaponContext c, float charge)
    {
        Entity actor = c.Actor;
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v);
        bool super = charge >= 7.1f, pierces = charge > 2.4f && !super, bounced = false;
        Dictionary<Entity, float> again = [];
        Qc.FireSound(actor, super && SmbRules.Deathmatch == 0 ? "weapons/mega.wav" : "weapons/whush.wav");
        QuakeProjectileManager.Launch(new Shot(actor, Id, org, Qc.Aim(actor, v, org, 1000f) * (Speed + 250f * charge))
        {
            ClassName = "fish", Model = "progs/feesh.mdl", Life = 10f, Spin = new Vector3(-400f - 200f * charge, 0f, 0f),
            Solid = pierces ? Solid.Trigger : Solid.BBox, Damage = Damage * ((pierces ? 1.4f : 1f) + charge),
            Touch = (p, other) =>
            {
                bool body = Qc.Damageable(other);
                if (super && SmbRules.Deathmatch == 0)
                {
                    if (body) QuakeProjectileManager.HitDirect(p, other, Splash);
                    Qc.SoundAt(p.Origin, "weapons/boom.wav");
                    Shove(p, p.Origin - new Vector3(0f, 0f, 30f), 500f, 2000f);
                    QuakeProjectileManager.Explode(p, Splash, other);
                    return;
                }
                if (body)
                {
                    if (again.TryGetValue(other, out float at) && Qc.Time < at) return;
                    again[other] = Qc.Time + 0.2f;
                    Qc.Blood(other, p.Origin, p.Velocity, 20f);
                    QuakeProjectileManager.HitDirect(p, other, bounced ? 10f * (1f + charge) : p.Smb().Dmg);
                    if (pierces) return;
                }
                else if (pierces)
                {
                    Qc.HitSound(p, "weapons/shink.wav");
                    p.Velocity = p.AVelocity = Vector3.Zero;
                    p.MoveType = MoveType.None;
                    p.Touch = null;
                    Qc.RemoveAfter(p, 60f);
                    return;
                }
                Qc.HitSound(p, bounced ? "weapons/hit1.wav" : "weapons/hit2.wav", bounced ? 0.8f : 1f);
                if (bounced) return;
                bounced = true;
                p.MoveType = MoveType.Bounce;
                p.Gravity = 1f;
                p.AVelocity += new Vector3(Qc.Crandom(), Qc.Crandom(), Qc.Crandom()) * 200f;
            },
        });
    }
}

/// <summary>
/// impaler.qc: a spear that pins its victim. Light creatures die at once and the spear flies on; armour and machines throw
/// it back; in a wall it digs in and explodes.
/// </summary>
[Weapon]
public sealed class Impaler : QuakeWeaponBase
{
    private const string SoundDirectory = "weapons/impaler/";

    public Impaler() : base(QuakeWeaponId.Spear)
    {
        Damage = 50f;
        Splash = 60f;
        Refire = 1.5f;
        AmmoCost = 1f;
        Speed = 2000f;
    }

    protected override void Fire(WeaponContext c)
    {
        c.After(0.1f, () => Qc.FireSound(c.Actor, SoundDirectory + "impfire.wav"));
        c.After(0.3f, () => Shoot(c));
        c.After(0.6f, () => Qc.Sound(c.Actor, SoundChannel.WeaponAuto, SoundDirectory + "impload.wav"));
    }

    private void Shoot(WeaponContext c)
    {
        Entity actor = c.Actor;
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v) + v.F * 8f;
        Qc.Punch(actor, -10f);
        Launch(actor, org, Qc.Aim(actor, v, org, Speed) * Speed, "progs/impaler.mdl", 5f);
        actor.Velocity -= v.F * MathF.Max(0f, 600f - actor.GetResource(ResourceType.Armor));
        actor.Velocity.Z += 50f;
        Qc.LeaveGround(actor);
    }

    private Entity Launch(Entity owner, Vector3 org, Vector3 velocity, string model, float life)
        => QuakeProjectileManager.Launch(new Shot(owner, Id, org, velocity)
        {
            ClassName = "spear", Model = model, Damage = Damage, Life = life, Spin = new Vector3(0f, 0f, Qc.Crandom() * 500f), Touch = Pierce,
        });

    private void Pierce(Entity p, Entity other)
    {
        Entity owner = p.Owner ?? p;
        Vector3 dir = QMath.Normalize(p.Velocity);
        if (Qc.Damageable(other))
        {
            TargetTraits traits = other.Smb().Traits;
            bool creature = Qc.IsPlayer(other) || Qc.IsMonster(other);
            float armor = Qc.IsPlayer(other) ? other.GetResource(ResourceType.Armor) : 0f;
            if (creature && (traits & TargetTraits.Boss) == 0)
            {
                float push = Qc.IsPlayer(other) ? 400f - 3f * armor : MathF.Max(50f, 300f - (other.Maxs - other.Mins).Length());
                if (push > 10f)
                {
                    other.Velocity += dir * push + new Vector3(0f, 0f, push * 0.5f);
                    Qc.LeaveGround(other);
                }
            }
            if ((traits & (TargetTraits.Metal | TargetTraits.Boss | TargetTraits.ExplosionResistant)) != 0 || armor > 1f)
            {
                QuakeProjectileManager.HitDirect(p, other, Damage);
                if (Qc.IsAlive(other)) QuakeProjectileManager.HitDirect(p, other, Damage);
                Qc.HitSound(p, $"{SoundDirectory}impdef{1 + Qc.RandomInt(3)}.wav", 0.7f);
                Deflect(p, -0.35f);
                return;
            }
            float max = other.MaxHealth > 0f ? other.MaxHealth : creature ? Qc.Health(other) : 0f;
            if (max > 0f && (max <= 20f || max <= 80f && Qc.Random() < 0.5f))
            {
                Vector3 onward = p.Velocity, at = p.Origin;
                QuakeProjectileManager.HitDirect(p, other, 5000f);
                Entity next = Launch(owner, at, onward, "progs/impstuck.mdl", 4f);
                next.Smb().ClipGroup = other.Smb().ClipGroup ??= new object();
                Qc.Remove(p);
                return;
            }
            if (creature)
            {
                Impale(p, other, max);
                return;
            }
            QuakeProjectileManager.HitDirect(p, other, Damage);
            Deflect(p, -0.05f);
            return;
        }
        Qc.HitSound(p, SoundDirectory + "impwall.wav");
        if (other.Velocity.LengthSquared() > 0f) { Deflect(p, -0.35f); return; }
        Api.Entities.SetModel(p, "progs/impwall.mdl");
        Api.Entities.SetOrigin(p, p.Origin - dir * 4f);
        Settle(p);
        DigIn(p, 0.1f, Qc.Random(), Qc.Random(), Qc.Random() + 1f);
    }

    private static void Settle(Entity p)
    {
        p.Touch = null;
        p.Solid = Solid.Not;
        p.MoveType = MoveType.None;
        p.Velocity = p.AVelocity = Vector3.Zero;
    }

    /// <summary>The shaft's three stages before it blows up.</summary>
    private void DigIn(Entity p, float first, params float[] next)
    {
        int stage = 0;
        void Stage(Entity self)
        {
            if (stage == next.Length)
            {
                Qc.SoundAt(self.Origin, SoundDirectory + "impex.wav");
                QuakeProjectileManager.Explode(self, Splash);
                return;
            }
            Qc.HitSound(self, $"{SoundDirectory}shaft{stage + 1}.wav");
            Qc.ThinkIn(self, next[stage++], Stage);
        }
        Qc.ThinkIn(p, first, Stage);
    }

    private static void Deflect(Entity p, float bounce)
    {
        Api.Entities.SetModel(p, "progs/impdef.mdl");
        p.Touch = null;
        p.Smb().IsProjectile = false;
        p.Solid = Solid.Not;
        p.MoveType = MoveType.Bounce;
        p.Velocity *= bounce;
        p.AVelocity = new Vector3(300f);
        Qc.RemoveAfter(p, 3f);
    }

    private void Impale(Entity p, Entity victim, float max)
    {
        Qc.HitSound(victim, SoundDirectory + "impale.wav");
        Vector3 dir = QMath.Normalize(p.Velocity), offset = p.Origin - victim.Origin;
        offset = new Vector3(offset.X * 0.05f, offset.Y * 0.05f, offset.Z * 0.1f + 10f);
        Settle(p);
        Api.Entities.SetModel(p, "progs/impstuck.mdl");
        if (Qc.IsPlayer(victim)) QuakeProjectileManager.HitDirect(p, victim, 25f);
        if (max > 80f) QuakeProjectileManager.HitDirect(p, victim, 25f);
        else if (max > 0f) QuakeProjectileManager.HitDirect(p, victim, 5000f);
        int count = 0;
        bool landed = false;
        float health = Qc.Health(victim);

        void Hold(Entity self)
        {
            if (victim.IsFreed || !Qc.IsAlive(victim) || Qc.Health(victim) > health + 1f || Qc.Random() < 0.01f)
            {
                Deflect(self, 0f);
                return;
            }
            Api.Entities.SetOrigin(self, victim.Origin + offset);
            if (Qc.IsPlayer(victim) && Qc.Trace(victim.Origin + dir * 20f, victim.Origin, victim, MoveFilter.WorldOnly).StartSolid)
            {
                victim.SetResourceExplicit(ResourceType.Health, 1f);
                QuakeProjectileManager.HitDirect(self, victim, 15f);
                DigIn(self, 0.1f, 1f + Qc.Random(), 1f + Qc.Random(), 1f + Qc.Random());
                return;
            }
            if (!landed && victim.OnGround)
            {
                landed = true;
                QuakeProjectileManager.HitDirect(self, victim, 37f);
            }
            count++;
            if (Qc.Random() * 10f < count)
            {
                QuakeProjectileManager.HitDirect(self, victim, count * 0.5f + (Qc.IsPlayer(victim) && Qc.Health(victim) <= 5f ? 5f : 0f));
                count = 0;
            }
            health = Qc.Health(victim);
            Qc.ThinkIn(self, 0.1f, Hold);
        }
        Qc.ThinkIn(p, 0.1f, Hold);
    }
}
