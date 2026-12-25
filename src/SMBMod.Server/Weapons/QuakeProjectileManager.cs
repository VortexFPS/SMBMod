using System.Numerics;
using SMBMod.Server.StatusEffects;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Weapons;

/// <summary>How to launch a projectile. Only the owner, weapon, origin and velocity are always needed.</summary>
public sealed record Shot(Entity Owner, QuakeWeaponId Weapon, Vector3 Origin, Vector3 Velocity)
{
    public string ClassName { get; init; } = "missile";
    public QuakeProjectileId Look { get; init; }
    /// <summary>Model path, for projectiles without an entry in the projectile catalog.</summary>
    public string Model { get; init; } = "";
    public MoveType Move { get; init; } = MoveType.FlyMissile;
    public Solid Solid { get; init; } = Solid.BBox;
    public float HalfSize { get; init; }
    public float Gravity { get; init; } = 1f;
    public float Life { get; init; } = 5f;
    public Vector3 Spin { get; init; }
    public string DeathType { get; init; } = "";
    public float Damage { get; init; }
    /// <summary>Touched something that is not the owner, a trigger or the sky.</summary>
    public Action<Entity, Entity>? Touch { get; init; }
    /// <summary>Its time is up; the default removes it.</summary>
    public Action<Entity>? Expire { get; init; }
}

/// <summary>
/// Every kind of projectile Quake weapons fire: spikes, nails, bullets, rockets, grenades, lasers, plasma, fire, musical
/// notes, and the catalog driven bouncing and piercing projectiles of common/weapons/projectiles.qc.
/// </summary>
public static class QuakeProjectileManager
{
    /// <summary>The projectiles in flight, oldest first. Removed ones drop out on the next launch.</summary>
    public static IReadOnlyList<Entity> Live
    {
        get
        {
            Flying.RemoveAll(static e => e.IsFreed || !e.Smb().IsProjectile);
            return Flying;
        }
    }

    private static readonly List<Entity> Flying = [];

    public static void Reset() => Flying.Clear();

    public static Entity Launch(Shot shot)
    {
        Entity p = Qc.Spawn(shot.ClassName, shot.Origin, shot.Owner);
        SmbState s = p.Smb();
        s.Weapon = shot.Weapon;
        s.Look = shot.Look;
        s.DeathType = shot.DeathType.Length != 0 ? shot.DeathType : Qc.DeathTypeOf(shot.Weapon);
        s.ClipGroup = shot.Owner.Smb().ClipGroup;
        s.Dmg = shot.Damage;
        s.Speed = shot.Velocity.Length();
        s.IsProjectile = true;
        s.Wait = Qc.Time + shot.Life;
        string model = shot.Look != QuakeProjectileId.None ? QuakeModels.PathOf(QuakeProjectiles.Get(shot.Look).Model) : shot.Model;
        if (model.Length != 0) Api.Entities.SetModel(p, model);
        Vector3 half = new(shot.HalfSize);
        Api.Entities.SetSize(p, -half, half);
        p.Solid = shot.Solid;
        p.MoveType = shot.Move;
        p.Gravity = shot.Gravity;
        p.Velocity = shot.Velocity;
        p.AVelocity = shot.Spin;
        p.Angles = QMath.VecToAngles(shot.Velocity);
        // A projectile that is only a trigger passes through bodies and stops at walls.
        p.DpHitContentsMask = shot.Solid == Solid.Trigger ? Qc.ContentsSolid : Qc.ContentsSolid | Qc.ContentsBody | Qc.ContentsCorpse;
        Api.Entities.SetOrigin(p, ClearStart(p, shot));
        Action<Entity, Entity>? touch = shot.Touch;
        p.Touch = (self, other) => Touched(self, other, touch);
        Qc.ThinkIn(p, shot.Life, shot.Expire ?? Qc.Remove);
        Flying.RemoveAll(static e => e.IsFreed || !e.Smb().IsProjectile);
        Flying.Add(p);
        return p;
    }

    /// <summary>
    /// A missile is 15 units fatter against monsters, so one fired at a monster within arm's reach would start inside it,
    /// and the engine reports no hit for that. Starts such a missile further back, inside whoever fired it.
    /// </summary>
    private static Vector3 ClearStart(Entity p, Shot shot)
    {
        if (shot.Move != MoveType.FlyMissile || shot.Solid == Solid.Trigger || shot.Velocity == Vector3.Zero) return shot.Origin;
        const float Fat = 15f, Step = 4f, Most = 48f;
        Vector3 dir = QMath.Normalize(shot.Velocity);
        List<Entity> near = [];
        for (float back = 0f; back <= Most; back += Step)
        {
            Vector3 org = shot.Origin - dir * back;
            Api.Entities.FindInBox(org + p.Mins - new Vector3(Fat + 1f), org + p.Maxs + new Vector3(Fat + 1f), near);
            if (!near.Exists(it => it != p && it != shot.Owner && it.Owner != shot.Owner && it.Solid >= Solid.BBox && it.Solid != Solid.Bsp
                && Qc.IsMonster(it) && Vector3.Dot(Qc.Center(it) - org, dir) > 0f)) return org;
        }
        return shot.Origin;
    }

    private static void Touched(Entity self, Entity other, Action<Entity, Entity>? touch)
    {
        if (self.IsFreed || other == self.Owner || other.Owner is not null && other.Owner == self.Owner && other.Smb().IsProjectile) return;
        if (other.Solid == Solid.Trigger && !Qc.Damageable(other)) return;
        object? group = self.Smb().ClipGroup;
        if (group is not null && other.Smb().ClipGroup == group) return;
        if (Qc.InSky(self.Origin)) { Qc.Remove(self); return; }
        touch?.Invoke(self, other);
    }

    /// <summary>Direct damage of a projectile to what it touched, with the monster's ammunition resistance.</summary>
    public static float HitDirect(Entity p, Entity target, float damage, QuakeAmmo kind = QuakeAmmo.None)
    {
        if (kind != QuakeAmmo.None) damage = Qc.Resist(target, kind, damage);
        return Qc.Damage(target, p, p.Owner, damage, p.Smb().DeathType);
    }

    /// <summary>Splash damage and an explosion where the projectile is, then it is gone.</summary>
    public static void Explode(Entity p, float damage, Entity? ignore = null, float radius = 0f, bool show = true)
    {
        if (p.IsFreed) return;
        p.Touch = null;
        p.Smb().IsProjectile = false;
        if (damage > 0f) Qc.RadiusDamage(p, p.Owner, damage, p.Smb().DeathType, ignore, radius);
        if (show) Qc.Explosion(p.Origin - QMath.Normalize(p.Velocity) * 8f);
        Qc.Remove(p);
    }

    /// <summary><c>BecomeCartoonExplosion</c>: the puff musical projectiles end in.</summary>
    public static void CartoonBurst(Entity p)
    {
        p.Touch = null;
        p.Smb().IsProjectile = false;
        p.Velocity = p.AVelocity = Vector3.Zero;
        p.MoveType = MoveType.None;
        p.Solid = Solid.Not;
        Api.Entities.SetModel(p, "progs/x9_burst.mdl");
        p.Frame = 0f;
        Qc.ThinkIn(p, 0.025f, NextBurstFrame);
    }

    private static void NextBurstFrame(Entity p)
    {
        p.Frame += 2f;
        if (p.Frame > 6f) Qc.Remove(p);
        else Qc.ThinkIn(p, 0.025f, NextBurstFrame);
    }

    // ---- nails and bullets --------------------------------------------------------------------------------------------

    /// <summary><c>launch_spike</c> with <c>spike_touch</c>: 1000 units a second, six seconds.</summary>
    public static Entity Spike(Entity owner, QuakeWeaponId weapon, Vector3 org, Vector3 dir, float damage = 9f, float speed = 1000f,
        string className = "spike", QuakeProjectileId look = QuakeProjectileId.None, string model = "progs/spike.mdl", float life = 6f)
        => Launch(new Shot(owner, weapon, org, dir * speed)
        {
            ClassName = className, Look = look, Model = model, Damage = damage, Life = life, Touch = SpikeTouch,
        });

    private static void SpikeTouch(Entity p, Entity other)
    {
        SmbState s = p.Smb();
        bool bio = p.ClassName == "bio";
        if (Qc.Damageable(other))
        {
            HitDirect(p, other, s.Dmg, p.ClassName is "bullet" ? QuakeAmmo.Shells : QuakeAmmo.Nails);
            Qc.Blood(other, p.Origin, p.Velocity, s.Dmg);
        }
        else if (p.ClassName is "bullet" or "smg_bolt") Qc.Gunshot(p.Origin);
        else if (!bio) Qc.Effect(p.ClassName == "superspike" ? QuakeEffectId.TeSuperspike : QuakeEffectId.TeSpike, p.Origin);
        if (bio)
        {
            Qc.RadiusDamage(p, p.Owner, 40f, s.DeathType, other);
            Qc.Effect(QuakeEffectId.TeExplosion, p.Origin);
            Qc.SoundAt(p.Origin, "weapons/resist_rocket.wav", 0.8f);
        }
        Qc.Remove(p);
    }

    /// <summary>
    /// <c>FireBullets</c>: Quake shotgun pellets as very fast projectiles. <paramref name="spread"/> is sideways and up.
    /// </summary>
    public static void Bullets(WeaponContext c, QuakeWeaponId weapon, int count, float damage, Vector3 org, Vector3 dir, float spreadX, float spreadY)
    {
        Axes v = c.View;
        Bullets(c.Actor, weapon, count, damage, org, dir, v, spreadX, spreadY);
    }

    public static void Bullets(Entity owner, QuakeWeaponId weapon, int count, float damage, Vector3 org, Vector3 dir, in Axes v, float spreadX, float spreadY)
    {
        org = Qc.Trace(org, org + v.F, owner).EndPos;
        for (int i = 0; i < count; i++)
        {
            Vector3 way = dir + v.R * (Qc.Crandom() * spreadX) + v.U * (Qc.Crandom() * spreadY);
            Spike(owner, weapon, org, way, damage, 2000f + Qc.Crandom() * 10f, "bullet", QuakeProjectileId.Bullet);
        }
    }

    // ---- rockets and grenades -----------------------------------------------------------------------------------------

    /// <summary>A rocket: <c>T_MissileTouch</c> on contact.</summary>
    public static Entity Rocket(Entity owner, QuakeWeaponId weapon, Vector3 org, Vector3 dir, float speed = 1000f, float damage = 100f,
        QuakeProjectileId look = QuakeProjectileId.Rocket, float life = 5f, string model = "progs/missile.mdl", float halfSize = 0f)
        => Launch(new Shot(owner, weapon, org, dir * speed)
        {
            Look = look, Model = model, Damage = damage, Life = life, HalfSize = halfSize, Touch = MissileTouch,
        });

    /// <summary>
    /// <c>T_MissileTouch</c>: 100 to 120 % direct damage, then 120 % splash that leaves the direct hit alone.
    /// </summary>
    public static void MissileTouch(Entity p, Entity other)
    {
        SmbState s = p.Smb();
        float damage = s.Dmg > 0f ? s.Dmg : 100f;
        if (Qc.Damageable(other))
        {
            float direct = damage + Qc.Random() * damage * 0.2f;
            if (Qc.ResistsExplosions(other)) direct *= 0.5f;
            HitDirect(p, other, direct, QuakeAmmo.Rockets);
        }
        Explode(p, damage * 1.2f, other);
    }

    /// <summary>A bouncing grenade: explodes on anything that can be hurt, or when the fuse runs out.</summary>
    public static Entity Grenade(Entity owner, QuakeWeaponId weapon, Vector3 org, Vector3 velocity, float damage = 100f, float fuse = 2.5f,
        QuakeProjectileId look = QuakeProjectileId.Grenade, string model = "progs/grenade.mdl", string bounceSound = "weapons/bounce.wav",
        Action<Entity>? explode = null)
    {
        explode ??= p => Explode(p, p.Smb().Dmg);
        return Launch(new Shot(owner, weapon, org, velocity)
        {
            ClassName = "grenade", Look = look, Model = model, Move = MoveType.Bounce, Damage = damage, Life = fuse,
            Spin = new Vector3(300f, 300f, 300f), Expire = explode,
            Touch = (p, other) =>
            {
                if (other.TakeDamage == DamageMode.Aim || Qc.IsPlayer(other) || Qc.IsMonster(other)) { explode(p); return; }
                Qc.HitSound(p, bounceSound);
                if (p.Velocity == Vector3.Zero) p.AVelocity = Vector3.Zero;
            },
        });
    }

    // ---- energy -------------------------------------------------------------------------------------------------------

    /// <summary>
    /// <c>HIP_LaunchLaser</c>: bounces off walls up to three times, losing a tenth of its damage each time, and can hurt
    /// whoever fired it once it has bounced.
    /// </summary>
    public static Entity RicochetLaser(Entity owner, QuakeWeaponId weapon, Vector3 org, Vector3 dir, float damage = 18f, float speed = 1000f)
    {
        Entity laser = Launch(new Shot(owner, weapon, org, QMath.Normalize(dir) * speed)
        {
            ClassName = "hiplaser", Look = QuakeProjectileId.HipLaser, Move = MoveType.BounceMissile, Damage = damage, Life = 5f,
        });
        laser.Touch = (p, other) =>
        {
            SmbState s = p.Smb();
            if (p.IsFreed || other.Solid == Solid.Trigger && !Qc.Damageable(other) || other == owner && s.Cnt == 0f) return;
            if (other.Smb().IsProjectile && other.Owner == owner) return;
            s.Cnt++;
            if (Qc.InSky(p.Origin)) { Qc.Remove(p); return; }
            if (Qc.Damageable(other))
            {
                Qc.Blood(other, p.Origin, p.Velocity, s.Dmg);
                Qc.Damage(other, p, p.Owner, other == p.Owner ? s.Dmg * 0.5f : Qc.Resist(other, QuakeAmmo.Cells, s.Dmg), s.DeathType);
            }
            else if (s.Cnt < 3f && Qc.Random() >= 0.15f)
            {
                s.Dmg *= 0.9f;
                float r = Qc.Random();
                Qc.HitSound(p, r < 0.33f ? "hipweap/laserric.wav" : r < 0.66f ? "weapons/ric2.wav" : "weapons/ric3.wav");
                return;
            }
            else Qc.Gunshot(p.Origin);
            Qc.SoundAt(p.Origin, "enforcer/enfstop.wav");
            Qc.Remove(p);
        };
        return laser;
    }

    // ---- fire ---------------------------------------------------------------------------------------------------------

    /// <summary><c>Launch_Fireball</c>: a bouncing fireball that bursts on whatever can be hurt, or on a floor.</summary>
    public static Entity Fireball(Entity owner, QuakeWeaponId weapon, Vector3 org, Vector3 dir, float speed)
        => Launch(new Shot(owner, weapon, org, dir * speed)
        {
            ClassName = "fireball", Look = QuakeProjectileId.PassiveFireball, Move = MoveType.Bounce, HalfSize = 4f, Life = 10f,
            Expire = static p => Explode(p, 70f),
            Touch = static (p, other) =>
            {
                bool floor = Qc.IsPlayer(p.Owner) && Qc.Trace(p.Origin, p.Origin - new Vector3(0f, 0f, 12f), p).PlaneNormal.Z > 0.7f;
                if (floor || Qc.Damageable(other)) Explode(p, 70f);
            },
        });

    /// <summary><c>SpawnFireSpark</c>: a burning scrap that flies off and may leave a small flame on the ground.</summary>
    public static Entity FireSpark(Entity from, Entity? owner, QuakeWeaponId weapon)
    {
        Vector3 velocity = new(100f * Qc.Crandom(), 100f * Qc.Crandom(), 200f + 100f * Qc.Random());
        velocity.Z += 100f + 50f * Qc.Random();
        return Launch(new Shot(owner ?? from, weapon, from.Origin, velocity)
        {
            ClassName = "flame", Model = "progs/firesprk.mdl", Move = MoveType.Bounce, Life = 10f,
            Touch = static (p, other) =>
            {
                if (Qc.Damageable(other)) HitDirect(p, other, 16f);
                if (Qc.Damageable(other) || other.MoveType != MoveType.Push && other.Solid != Solid.Bsp) { Explode(p, 0f); return; }
                p.Touch = null;
                p.Smb().IsProjectile = false;
                p.MoveType = MoveType.None;
                p.Solid = Solid.Not;
                p.Velocity = Vector3.Zero;
                Api.Entities.SetModel(p, Qc.Random() < 0.5f ? "progs/flameo2.mdl" : "progs/flameo.mdl");
                Qc.ThinkIn(p, 0.1f, FloorFlame);
            },
        });
    }

    /// <summary><c>NapalmFlameThink</c>: a flame on the ground burns everything within 55 units for three to five seconds.</summary>
    private static void FloorFlame(Entity p)
    {
        SmbState s = p.Smb();
        if (Qc.InLiquid(p.Origin)) { Explode(p, 0f); return; }
        foreach (Entity it in Qc.InRadius(p.Origin, 55f)) HitDirect(p, it, 2f + Qc.Random() * 4f);
        if (++s.Cnt >= 10f + Qc.Random() * 5f) Explode(p, 0f);
        else Qc.ThinkIn(p, 0.35f, FloorFlame);
    }

    /// <summary>
    /// <c>SpawnInternalFire</c>: sets a target alight from the inside. Four ticks a second of 7 to 11 damage for four and a
    /// half seconds; a target about to die goes out in one blast.
    /// </summary>
    public static Entity InternalFire(Entity? owner, QuakeWeaponId weapon, Entity target)
    {
        Entity fire = Qc.Spawn("flame", target.Origin, owner);
        fire.Enemy = target;
        fire.Smb().DeathType = Qc.DeathTypeOf(weapon);
        Api.Entities.SetModel(fire, Qc.Random() < 0.5f ? "progs/flameo2.mdl" : "progs/flameo.mdl");
        Qc.ThinkIn(fire, 0.3f, InternalFireThink);
        return fire;
    }

    private static void InternalFireThink(Entity fire)
    {
        Entity? target = fire.Enemy;
        SmbState s = fire.Smb();
        if (target is null || !Qc.IsAlive(target) || !Qc.Damageable(target) || !Qc.ValidTarget(target, fire.Owner)
            || Qc.InLiquid(target.Origin)
            || (target.Smb().Traits & (TargetTraits.Metal | TargetTraits.Boss | TargetTraits.ExplosionResistant)) != 0 && Qc.Random() < 0.7f)
        {
            Explode(fire, 0f);
            return;
        }
        float health = Qc.Health(target);
        if (!Qc.IsUndead(target) && health <= (Qc.HasEffect(fire.Owner, QuakeStatusEffectId.Quad) ? 48f : 8f))
        {
            Qc.Damage(target, fire, fire.Owner, 65f + Qc.Random() * 75f, s.DeathType);
            Qc.SoundAt(target.Origin, "enviro/physics/bonexpl.wav");
            Explode(fire, 0f);
            return;
        }
        Qc.Damage(target, fire, fire.Owner, 7f + Qc.Random() * 4f, s.DeathType);
        if (Qc.IsPlayer(target) && Qc.Health(target) is > 0f and <= 5f) target.SetResourceExplicit(ResourceType.Health, 6f);
        if (++s.Cnt >= 18f) { Explode(fire, 0f); return; }
        Api.Entities.SetOrigin(fire, target.Origin);
        Qc.ThinkIn(fire, 0.25f, InternalFireThink);
    }

    // ---- music --------------------------------------------------------------------------------------------------------

    /// <summary>
    /// A musical note: direct damage with up to a fifth more, splash of 120 % that leaves the direct hit alone, and a cartoon
    /// burst. Notes never touch their own side's notes.
    /// </summary>
    public static Entity Note(Entity owner, QuakeWeaponId weapon, Vector3 org, Vector3 velocity, float damage, float life = 5f,
        QuakeProjectileId look = QuakeProjectileId.BanjoMusic, MoveType move = MoveType.FlyMissile, float splash = -1f,
        QuakeAmmo resistedAs = QuakeAmmo.Shells, float randomShare = 0.2f)
        => Launch(new Shot(owner, weapon, org, velocity)
        {
            ClassName = "tubanote", Look = look, Move = move, Damage = damage, Life = life, Solid = Solid.Corpse,
            DeathType = VortexArena.Common.Gameplay.Damage.DeathTypes.WithHitType(Qc.DeathTypeOf(weapon), "sound"),
            Expire = CartoonBurst,
            Touch = (p, other) =>
            {
                float d = p.Smb().Dmg;
                if (Qc.Damageable(other)) HitDirect(p, other, d + Qc.Random() * d * randomShare, resistedAs);
                float around = splash < 0f ? d * 1.2f : splash;
                if (around > 0f) Qc.RadiusDamage(p, p.Owner, around, p.Smb().DeathType, other);
                Api.Entities.SetOrigin(p, Qc.BetterLocation(p.Origin, 8f));
                CartoonBurst(p);
            },
        });

    // ---- homing -------------------------------------------------------------------------------------------------------

    /// <summary>Calls <paramref name="step"/> every <paramref name="every"/> seconds until the projectile's life is over.</summary>
    public static void Every(Entity p, float every, Action<Entity> step, Action<Entity>? expire = null, float first = -1f)
    {
        void Tick(Entity self)
        {
            if (Qc.Time >= self.Smb().Wait) { (expire ?? Qc.Remove)(self); return; }
            step(self);
            if (!self.IsFreed && self.Smb().IsProjectile) Qc.ThinkIn(self, every, Tick);
        }
        Qc.ThinkIn(p, first >= 0f ? first : every, Tick);
    }

    /// <summary>
    /// A blade, star or spinning scythe that goes through everything: each tick it hurts everyone within
    /// <paramref name="radius"/>, the same victim again only after <paramref name="again"/> seconds and at most
    /// <paramref name="most"/> times in all.
    /// </summary>
    public static Entity Reaper(Shot shot, float radius, float again, float undead = -1f, int most = int.MaxValue,
        Action<Entity, Entity>? hit = null, Action<Entity>? step = null)
    {
        Entity p = Launch(shot with { Solid = Solid.Trigger });
        int ticks = 0;
        Every(p, 0.001f, self =>
        {
            step?.Invoke(self);
            if (self.IsFreed) return;
            bool any = false;
            foreach (Entity it in Qc.InRadius(self.Origin, radius))
            {
                if (it == self || it == self.Owner || !Qc.Damageable(it) || it.Smb().IsProjectile) continue;
                SmbState s = it.Smb();
                object? group = self.Smb().ClipGroup;
                if (group is not null && s.ClipGroup == group) continue;
                if (s.NextHit.TryGetValue(shot.Weapon, out float next) && Qc.Time < next) continue;
                s.NextHit[shot.Weapon] = Qc.Time + again;
                Qc.Blood(it, self.Origin, self.Velocity, self.Smb().Dmg);
                HitDirect(self, it, undead >= 0f && Qc.IsUndead(it) ? undead : self.Smb().Dmg);
                hit?.Invoke(self, it);
                any = true;
                if (self.IsFreed) return;
            }
            if (any && ++ticks >= most) (shot.Expire ?? Qc.Remove)(self);
        }, shot.Expire, 0.001f);
        return p;
    }

    /// <summary>Lightning from a projectile to everyone it can see within reach, nearest or not, up to a number.</summary>
    public static int Arc(Entity p, float range, float damage, int most = int.MaxValue, bool beings = false, bool sight = false, string sound = "")
    {
        int hits = 0;
        foreach (Entity it in Qc.InRadius(p.Origin, range))
        {
            if (hits >= most) break;
            if (it == p || it == p.Owner || !Qc.Damageable(it) || !Qc.ValidTarget(it, p.Owner)) continue;
            if (beings && !Qc.IsPlayer(it) && !Qc.IsMonster(it)) continue;
            if (sight && Qc.Hit(Qc.Trace(p.Origin, Qc.Center(it), p, MoveFilter.WorldOnly))) continue;
            Qc.Lightning(p.Origin, Qc.Center(it));
            if (sound.Length != 0) Qc.HitSound(p, sound);
            HitDirect(p, it, damage);
            hits++;
        }
        return hits;
    }

    /// <summary>Turns a projectile toward a target, keeping its speed. <paramref name="turn"/> 1 = at once.</summary>
    public static void Steer(Entity p, Entity target, float turn = 1f)
    {
        Vector3 to = QMath.Normalize(Qc.Center(target) - p.Origin);
        float speed = p.Smb().Speed;
        p.Velocity = turn >= 1f ? to * speed : QMath.Normalize(QMath.Normalize(p.Velocity) * (1f - turn) + to * turn) * speed;
        p.Angles = QMath.VecToAngles(p.Velocity);
    }

    // ---- the catalog projectile system ----------------------------------------------------------------------------------

    /// <summary>
    /// <c>Projectile_Create</c>: a projectile that flies by its catalog entry: bounces, pierces, falls and explodes as many
    /// times and as strongly as <see cref="QuakeProjectileDef"/> says. <paramref name="homeRange"/> above 0 makes it seek.
    /// </summary>
    public static Entity FromCatalog(Entity owner, QuakeWeaponId weapon, QuakeProjectileId id, Vector3 org, Vector3 dir,
        float damage = 0f, float speed = 0f, float homeRange = 0f)
    {
        QuakeProjectileDef def = QuakeProjectiles.Get(id);
        if (def.Spread > 0f) dir = QMath.Normalize(dir + Qc.RandomVec() * def.Spread);
        Entity p = Launch(new Shot(owner, weapon, org, dir * (speed > 0f ? speed : def.Speed))
        {
            Look = id, HalfSize = def.HalfSize, Life = def.Lifetime, Damage = damage > 0f ? damage : def.Damage, Solid = Solid.Trigger,
            Move = def.Bounces != 0 ? def.Gravity == 0f ? MoveType.BounceMissile : MoveType.Bounce
                : def.Gravity != 0f ? MoveType.Toss : MoveType.Fly,
            Gravity = def.Gravity == 0f ? 1f : def.Gravity,
        });
        if (def.BounceFactor > 0f) p.BounceFactor = def.BounceFactor;
        if (def.BounceStop > 0f) p.BounceStop = def.BounceStop;
        int bounced = 0, pierced = 0;
        float seekAt = 0f;
        Dictionary<Entity, float> hitAgain = [];

        void Burst(Entity self, Entity? direct)
        {
            if (def.ExplodeEffect != QuakeEffectId.None) Qc.Effect(def.ExplodeEffect, self.Origin);
            if (def.ExplodeEffect == QuakeEffectId.Explosion) Qc.SoundAt(self.Origin, "weapons/r_exp3.wav");
            Explode(self, def.Radius > 0f ? self.Smb().Dmg : 0f, direct, def.Radius > 0f ? def.Radius + 40f : 0f, false);
        }

        p.Touch = (self, other) =>
        {
            if (self.IsFreed || other.Solid is not Solid.Bsp || Qc.Damageable(other)) return;
            if (Qc.InSky(self.Origin)) { Qc.Remove(self); return; }
            if (def.ImpactEffect != QuakeEffectId.None) Qc.Effect(def.ImpactEffect, self.Origin);
            if (def.Bounces >= 0 && ++bounced > def.Bounces) Burst(self, null);
            else if (def.BounceEffect != QuakeEffectId.None) Qc.Effect(def.BounceEffect, self.Origin);
        };
        List<Entity> near = [];
        Every(p, 0.001f, self =>
        {
            if (homeRange > 0f && Qc.Time >= seekAt)
            {
                seekAt = Qc.Time + 0.1f;
                if (Qc.NearbyTarget(self, owner, homeRange) is { } prey) Steer(self, prey, 0.5f);
            }
            Vector3 one = Vector3.One;
            // Fast projectiles cross a target between two ticks, so the box covers the whole step.
            Vector3 ahead = self.Velocity * Qc.FrameTime;
            Api.Entities.FindInBox(Vector3.Min(self.AbsMin, self.AbsMin - ahead) - one, Vector3.Max(self.AbsMax, self.AbsMax - ahead) + one, near);
            foreach (Entity it in near)
            {
                if (it == self || it == self.Owner || it.Solid is Solid.Trigger or Solid.Not || it.Smb().IsProjectile || !Qc.Damageable(it)) continue;
                object? group = self.Smb().ClipGroup;
                if (group is not null && it.Smb().ClipGroup == group || !Qc.ValidTarget(it, self.Owner)) continue;
                if (hitAgain.TryGetValue(it, out float again) && Qc.Time < again) continue;
                hitAgain[it] = Qc.Time + 0.1f;
                HitDirect(self, it, self.Smb().Dmg);
                if (def.PierceEffect != QuakeEffectId.None) Qc.Effect(def.PierceEffect, self.Origin);
                if (def.Pierces >= 0 && ++pierced > def.Pierces) { Burst(self, it); return; }
            }
        }, self => Burst(self, null), 0.001f);
        return p;
    }
}
