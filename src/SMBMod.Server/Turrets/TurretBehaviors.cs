using System.Numerics;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Physics;
using VortexArena.Common.Services;

namespace SMBMod.Server.Turrets;

/// <summary>What one kind of turret does on top of <see cref="QuakeTurret"/> (the <c>tr_*</c> methods).</summary>
internal sealed record TurretBehavior
{
    /// <summary><c>tr_setup</c>: view height and which of the shared rules apply.</summary>
    public Action<QuakeTurret>? Setup { get; init; }
    /// <summary><c>tr_attack</c>: one shot.</summary>
    public Action<QuakeTurret>? Fire { get; init; }
    /// <summary><c>tr_think</c>: every frame, after aiming and firing.</summary>
    public Action<QuakeTurret>? Think { get; init; }
    public Action<QuakeTurret>? Death { get; init; }
}

/// <summary>The 54 turrets of common/turrets/turret, one entry each.</summary>
internal static class TurretBehaviors
{
    /// <summary>The death type of everything a turret does (<c>DEATH_TRAP</c>).</summary>
    public const string DeathType = "turret";
    /// <summary>Wear and tear that no enemy caused.</summary>
    public const string WearType = "turret_wear";

    private const TurretSelect Open = TurretSelect.Monsters | TurretSelect.RangeLimits;
    private const TurretSelect OpenAhead = Open | TurretSelect.AngleLimits;
    private const float HealthLimit = 250f;

    private static readonly TurretBehavior Nothing = new();

    public static TurretBehavior Of(QuakeTurretId id) => Table.GetValueOrDefault(id, Nothing);

    /// <summary>Every kind that has rules here; the tests compare it with the catalog.</summary>
    public static IReadOnlyCollection<QuakeTurretId> Known => Table.Keys;

    private static readonly Dictionary<QuakeTurretId, TurretBehavior> Table = new()
    {
        // ----- Chief -----
        [QuakeTurretId.PlasmaCannon] = new() { Setup = t => Eye(t, 38f, OpenAhead), Fire = FirePlasma },
        [QuakeTurretId.Gauss] = new()
        {
            Setup = t => Eye(t, 38f, OpenAhead),
            Fire = t =>
            {
                Say(t, Qc.Pick("turrets/gauss_fire{0}.wav", 4));
                Bolt(t, QuakeProjectileId.Drill, 4000f, t.Damage, origin: t.ShotOrigin + Right(t) * 8f);
            },
        },
        [QuakeTurretId.Heliblade] = new()
        {
            Setup = t => Eye(t, 48f, Open),
            Fire = t => { Rattle(t, "weapons/rocket1i.wav"); Bolt(t, QuakeProjectileId.Bullet, 1000f, t.Damage); },
            Think = HelibladeRockets,
        },

        // ----- Clippy -----
        [QuakeTurretId.RecycleBin] = new()
        {
            Setup = t => Eye(t, 12f, OpenAhead),
            Fire = t => { Say(t, "turrets/recyclebin_fire.wav"); Lob(t, QuakeProjectileId.Recyclebin, SpikeTouch); },
        },

        // ----- Crazy Dave -----
        [QuakeTurretId.Sunflower] = new()
        {
            Setup = t => { Passive(t, 24f); t.Attack2Finished = Qc.Time + 3f; },
            Think = t =>
            {
                if (Qc.Time < t.Attack2Finished) return;
                t.Attack2Finished = Qc.Time + 5f;
                Say(t, "turrets/sunflower_fire.wav");
                t.System.Fuel.Drop(Qc.Center(t.Edict), TurretFuelType.Sun, (int)MathF.Round(10f * t.Power(1f)), Axes.From(t.Edict.Angles).F, t.Edict);
            },
        },
        [QuakeTurretId.Peashooter] = new()
        {
            Setup = t => t.ViewHeight = 32f,
            Fire = t =>
            {
                Animate(t);
                Say(t, "turrets/peashooter_fire.wav");
                Bolt(t, QuakeProjectileId.Pea, 1000f, t.Damage, noise: "turrets/peashooter_impact.wav");
            },
            Think = Rest,
        },
        [QuakeTurretId.Walnut] = new() { Setup = t => Passive(t, 16f) },
        [QuakeTurretId.SnowPea] = new()
        {
            Setup = t => t.ViewHeight = 32f,
            Fire = t =>
            {
                Animate(t);
                Say(t, "turrets/peashooter_fire.wav");
                Bolt(t, QuakeProjectileId.Snowpea, 1000f, t.Damage, SnowTouch, noise: "turrets/snowpea_impact.wav");
            },
            Think = Rest,
        },
        [QuakeTurretId.PotatoMine] = new() { Setup = t => { Passive(t, 4f); WalkThrough(t); }, Think = PotatoMine },

        // ----- Doom -----
        [QuakeTurretId.ConcreteBarrier] = new() { Setup = t => Passive(t) },
        [QuakeTurretId.AutoMachinegun] = new()
        {
            Setup = t => t.ViewHeight = 27f,
            Fire = t =>
            {
                Rattle(t, "weapons/spike2.wav");
                for (int i = 0; i < 4; i++) Bolt(t, QuakeProjectileId.Bullet, 800f + Qc.Crandom() * 10f, t.Damage / 4f, direction: Scatter(t));
            },
        },
        [QuakeTurretId.Phaser] = new()
        {
            Setup = t => t.ViewHeight = 32f,
            Fire = t =>
            {
                Say(t, "hipweap/laserg.wav", 0.5f);
                for (int i = 0; i < 3; i++)
                    Bolt(t, QuakeProjectileId.Laser, 600f, t.Damage / 3f, LaserTouch, t.ShotDirection + Right(t) * (((i + 0.5f) / 3f * 2f - 1f) * 0.08f));
            },
        },
        [QuakeTurretId.Coil] = new()
        {
            Setup = t => { t.ViewHeight = 20f; t.Aim = TurretAim.Simple; },
            Fire = t =>
            {
                t.BusyUntil = Qc.Time + 0.2f;
                Rattle(t, "weapons/lhit.wav", 0.6f);
                Vector3 end = Qc.Trace(t.ShotOrigin, t.AimPoint, t.Edict).EndPos;
                Qc.Lightning(t.ShotOrigin, end);
                Qc.LightningDamage(t.ShotOrigin, end + QMath.Normalize(end - t.ShotOrigin), t.Edict, t.Edict, t.Damage, DeathType);
            },
        },

        // ----- Dryad -----
        [QuakeTurretId.WorldTree] = new() { Setup = t => Passive(t, 24f), Think = WorldTree },
        [QuakeTurretId.HornetsNest] = new()
        {
            Fire = t =>
            {
                if (t.Enemy is not { } enemy) return;
                Entity hornet = Homing(t, QuakeProjectileId.MossHornet, "moss_hornet", t.ShotOrigin, QMath.Normalize(Qc.Center(enemy) - t.ShotOrigin) * 400f, enemy);
                Qc.Sound(hornet, SoundChannel.ShotsAuto, "turrets/hornetsnest_swarm.wav");
            },
        },
        [QuakeTurretId.HarpyPerch] = new()
        {
            Setup = t => t.ViewHeight = 48f,
            Fire = t =>
            {
                t.BusyUntil = Qc.Time + 0.3f;
                Animate(t, 0.3f);
                Say(t, "turrets/harpyperch_fire.wav");
                Bolt(t, QuakeProjectileId.Feather, 1000f, t.Damage);
            },
            Think = Rest,
        },
        [QuakeTurretId.SlimePit] = new()
        {
            Setup = t => { Eye(t, 4f, Open); WalkThrough(t); t.TracksPitch = false; },
            Fire = t => { Say(t, Qc.Pick("turrets/slimepit_fire{0}.wav", 3)); Lob(t, QuakeProjectileId.Slime, SlimeTouch); },
        },
        [QuakeTurretId.AngryNimbus] = new()
        {
            Setup = t => t.AttackFinished = Qc.Time + 1f,
            Fire = t =>
            {
                t.BusyUntil = Qc.Time + 2f;
                Animate(t);
                if (t.Enemy is { } enemy) Nimbus(t, enemy);
            },
            Think = Rest,
        },

        // ----- Duck -----
        [QuakeTurretId.Ducky] = new()
        {
            Fire = t =>
            {
                t.BusyUntil = Qc.Time + 0.7f;
                Animate(t, 0.7f);
                Say(t, "turrets/ducky_fire.wav");
                Bolt(t, QuakeProjectileId.Grape, 500f, t.Damage, noise: "weapons/grape_impact.wav", life: 7f);
            },
            Think = Rest,
        },

        // ----- Duke -----
        [QuakeTurretId.FlakCannon] = new()
        {
            Setup = t => t.ShakesHead = true,
            Fire = t =>
            {
                Say(t, "turrets/flakcannon_fire.wav");
                Bolt(t, QuakeProjectileId.FlakCannon, 1200f, t.Damage, BlastTouch, noise: "turrets/flakcannon_explode.wav");
            },
        },
        [QuakeTurretId.TwinGun] = new()
        {
            Setup = t => t.ShakesHead = true,
            Fire = t => { Rattle(t, "weapons/rocket1i.wav"); Bolt(t, QuakeProjectileId.Bullet, 1000f, t.Damage); SwapBarrels(t); },
        },
        [QuakeTurretId.RocketLauncher] = new()
        {
            Setup = t => { t.ShakesHead = true; t.Shoot = TurretShoot.WholeVolley; },
            Fire = t =>
            {
                Say(t, "turrets/rocketlauncher_fire.wav");
                Bolt(t, QuakeProjectileId.MultiRocket, 1000f, t.Damage, QuakeProjectileManager.MissileTouch);
            },
            Think = t => { if (t.Head is { } head) head.Frame = Math.Clamp(8 - t.VolleyLeft, 0, 7); },
        },

        // ----- Galena -----
        [QuakeTurretId.Totem] = new()
        {
            Setup = t =>
            {
                WalkThrough(t);
                t.Shoot = TurretShoot.EveryTarget;
                t.Aim = TurretAim.None;
                t.TracksPitch = t.TracksYaw = false;
                t.Checks = TurretCheck.Alive | TurretCheck.Distances;
            },
            Fire = t =>
            {
                if (t.Enemy is not { } enemy) return;
                float strength = t.Def.WeaknessStrength * t.Power(0.2f);
                if (StatusEffectManager.IsActive(enemy, QuakeStatusEffectId.Weakness) && strength <= t.System.WeaknessOf(enemy)) return;
                StatusEffectManager.Apply(enemy, QuakeStatusEffectId.Weakness, 1f, strength);
                t.System.SetWeakness(enemy, strength);
                t.Count++;
            },
            Think = t =>
            {
                if (t.Count == 0 || Qc.Time < t.Attack2Finished) return;
                t.Attack2Finished = Qc.Time + 0.25f;
                t.Count = 0;
                t.System.Wear(t, 1f);
            },
        },
        [QuakeTurretId.AngelStatue] = new() { Setup = t => Passive(t, 48f), Think = AngelStatue },

        // ----- Goat -----
        [QuakeTurretId.JumpingCastle] = new() { Setup = t => { Passive(t); WalkThrough(t); }, Think = JumpingCastle },
        [QuakeTurretId.Swings] = new() { Setup = t => { Passive(t); WalkThrough(t); }, Think = Swings },

        // ----- Jester -----
        [QuakeTurretId.SmallPresent] = new() { Setup = t => Passive(t), Think = PresentWaits, Death = OpenPresent },
        [QuakeTurretId.DeluxePresent] = new() { Setup = t => Passive(t), Think = PresentWaits, Death = OpenPresent },
        [QuakeTurretId.ExtravagantPresent] = new() { Setup = t => Passive(t), Think = PresentWaits, Death = OpenPresent },
        [QuakeTurretId.JackBox] = new()
        {
            Setup = t => { t.ViewHeight = 16f; Fixed(t); },
            Fire = t =>
            {
                t.BusyUntil = Qc.Time + 1.5f;
                Animate(t, 1.5f);
                Say(t, "enviro/pinhead/pinfire.wav");
                if (t.Enemy is not { } enemy) return;
                Shove(t, enemy, t.Force, 125f);
                Qc.HitSound(enemy, "turrets/jackbox_hit.wav");
                t.System.Hurt(t, enemy, t.Damage);
            },
            Think = Rest,
        },
        [QuakeTurretId.PartyPopper] = new() { Setup = t => t.ViewHeight = 64f, Fire = PartyPopper, Think = Rest },

        // ----- Keen -----
        [QuakeTurretId.Dopefish] = new()
        {
            Setup = t => { t.ViewHeight = 16f; t.Aim = TurretAim.Lead; },
            Fire = t =>
            {
                Rattle(t, "turrets/dopefish_fire.wav");
                for (int i = 0; i < 4; i++)
                    Bolt(t, QuakeProjectileId.MermaidBubble, 300f + Qc.Crandom() * 10f, t.Damage / 4f, direction: Scatter(t),
                        noise: "weapons/bubble_impact.wav", life: 1f, expire: p =>
                        {
                            Qc.Effect(QuakeEffectId.TeWizspike, p.Origin);
                            Qc.SoundAt(p.Origin, "weapons/bubble_impact.wav");
                            Qc.Remove(p);
                        });
            },
        },
        [QuakeTurretId.AlienSniper] = new()
        {
            Setup = t => t.ViewHeight = 30f,
            Fire = t =>
            {
                if (Qc.Random() < 0.1f && Qc.Time >= t.SpamTime)
                {
                    t.SpamTime = Qc.Time + 3f;
                    Qc.Sound(t.Edict, SoundChannel.Voice, "turrets/aliensniper_laugh.wav");
                }
                Say(t, Qc.Pick("turrets/aliensniper_fire{0}.wav", 3), 0.5f);
                Bolt(t, QuakeProjectileId.AlienSniper, 1800f, t.Damage, LaserTouch);
            },
        },
        [QuakeTurretId.Ufo] = new() { Setup = t => Passive(t), Think = Ufo },

        // ----- Keyleth -----
        [QuakeTurretId.Swarmer] = new()
        {
            Setup = t => t.ViewHeight = 8f,
            Fire = t =>
            {
                Animate(t);
                if (t.Enemy is { } enemy) Homing(t, QuakeProjectileId.Swarm, "swarm", Qc.Center(t.Edict) + new Vector3(0f, 0f, 8f), t.ShotDirection * 400f, enemy);
            },
            Think = Rest,
        },
        [QuakeTurretId.Frog] = new()
        {
            Setup = t => t.ViewHeight = 4f,
            Fire = t =>
            {
                Animate(t);
                Say(t, Qc.Pick("turrets/frog_attack{0}.wav", 2));
                Bolt(t, QuakeProjectileId.FrogSpit, 600f, 0f, FrogTouch);
            },
            Think = Rest,
        },
        [QuakeTurretId.FlyTrap] = new() { Setup = t => { Passive(t, 24f); WalkThrough(t); }, Think = FlyTrap },

        // ----- Mario -----
        [QuakeTurretId.BillBlaster] = new()
        {
            Setup = t => t.ViewHeight = 48f,
            Fire = t => { Say(t, "turrets/billblaster_fire.wav"); Bolt(t, QuakeProjectileId.BulletBill, 700f, t.Damage, QuakeProjectileManager.MissileTouch); },
        },
        [QuakeTurretId.BullseyeBlaster] = new()
        {
            Setup = t => { t.ViewHeight = 48f; t.Aim = TurretAim.Splash; },
            Fire = t => Chase(Bolt(t, QuakeProjectileId.BullseyeBill, 700f, t.Damage, QuakeProjectileManager.MissileTouch, life: 10f), t.Enemy, 400f),
        },

        // ----- Mime -----
        [QuakeTurretId.MimeJr] = new()
        {
            Setup = t => t.ViewHeight = 24f,
            Fire = t =>
            {
                Animate(t);
                Say(t, "turrets/mimejr.wav");
                Entity ball = Bolt(t, QuakeProjectileId.MimejrBall, 400f, t.Damage, MimeBallTouch, life: 7f, move: MoveType.Bounce);
                ball.BounceFactor = 1f;
                ball.BounceStop = 0.1f;
            },
            Think = Rest,
        },

        // ----- Pepsiman -----
        [QuakeTurretId.VendingMachine] = new() { Setup = t => { t.ViewHeight = 6f; t.TracksPitch = false; }, Fire = RollCan },

        // ----- Poop -----
        [QuakeTurretId.Potty] = new()
        {
            Setup = t => t.ViewHeight = 16f,
            Fire = t =>
            {
                Animate(t);
                Say(t, Qc.Pick("turrets/potty_poop{0}.wav", 6));
                Entity spit = Bolt(t, QuakeProjectileId.None, 400f, t.Damage, SpikeTouch, Scatter(t), move: MoveType.Toss, model: "progs/s_sorspit.mdl");
                spit.Velocity.Z += 100f;
                spit.AVelocity = new Vector3(300f);
                spit.Smb().ColorMod = new Vector3(0.54f, 0.27f, 0.07f);
            },
            Think = Rest,
        },

        // ----- Ranger -----
        [QuakeTurretId.Barricade] = new()
        {
            Setup = t => Passive(t),
            Think = t => Around(t, 16f, it =>
            {
                if (t.System.IsInvincible(it) || !t.System.MayHit(t, it, 0.5f)) return;
                Shove(t, it, 200f, 75f);
                Qc.HitSound(it, "enviro/physics/trcut.wav");
                t.System.Hurt(t, it, t.Damage);
            }),
        },
        [QuakeTurretId.Nailer] = new()
        {
            Setup = t => t.ShakesHead = true,
            Fire = t => { Rattle(t, "weapons/rocket1i.wav"); Bolt(t, QuakeProjectileId.Bullet, t.ShotSpeed, t.Damage, direction: Scatter(t)); SwapBarrels(t); },
        },
        [QuakeTurretId.Mortar] = new()
        {
            Setup = t => { t.TracksPitch = false; t.Select = OpenAhead; },
            Fire = t => { Say(t, "weapons/grenade.wav"); Lob(t, QuakeProjectileId.Mortar, QuakeProjectileManager.MissileTouch); },
        },
        [QuakeTurretId.Laser] = new()
        {
            Setup = t => { t.ShakesHead = true; t.Select = OpenAhead; },
            Fire = t =>
            {
                Say(t, "hipweap/laserg.wav");
                Vector3 right = Right(t) * 12f;
                Bolt(t, QuakeProjectileId.Laser, 600f, t.Damage * 0.5f, LaserTouch, Scatter(t), t.ShotOrigin + right);
                Bolt(t, QuakeProjectileId.Laser, 600f, t.Damage * 0.5f, LaserTouch, Scatter(t), t.ShotOrigin - right);
            },
        },

        // ----- Squire -----
        [QuakeTurretId.SpikeBlockade] = new()
        {
            Setup = t => Passive(t),
            Think = t =>
            {
                Vector3 forward = Axes.From(t.Edict.Angles).F, middle = Qc.Center(t.Edict);
                Around(t, 16f, it =>
                {
                    if (Vector3.Dot(QMath.Normalize(Qc.Center(it) - middle), forward) < 0.3f || !t.System.MayHit(t, it, 0.5f)) return;
                    Shove(t, it, 150f, 50f);
                    Qc.HitSound(it, "enviro/physics/trcut.wav");
                    t.System.Hurt(t, it, t.Damage);
                });
            },
        },
        [QuakeTurretId.Bouncer] = new()
        {
            Setup = t => { Fixed(t); t.Shoot = TurretShoot.ClearTarget; t.ViewHeight = 16f; },
            Fire = t =>
            {
                Animate(t);
                Say(t, Qc.Pick("turrets/bouncer_fire{0}.wav", 2));
                InBox(t, t.Edict.AbsMin - new Vector3(64f, 64f, 8f), t.Edict.AbsMax + new Vector3(64f, 64f, 8f), it =>
                {
                    if (!t.System.MayHit(t, it, 0.5f)) return;
                    Shove(t, it, 350f, 125f);
                    Qc.HitSound(it, "enviro/physics/trcut.wav");
                    t.System.Hurt(t, it, t.Damage);
                });
            },
            Think = Rest,
        },
        [QuakeTurretId.Harpoon] = new() { Setup = t => { t.ViewHeight = 32f; t.ShakesHead = true; }, Fire = Harpoon },
        [QuakeTurretId.SliceNDice] = new() { Setup = t => { Fixed(t); t.Checks = TurretCheck.None; t.ViewHeight = 38f; }, Think = SliceNDice },
        [QuakeTurretId.BowlingBall] = new()
        {
            Setup = t => t.ViewHeight = 42f,
            Fire = t =>
            {
                Animate(t);
                Say(t, Qc.Pick("turrets/bowlingball_fire{0}.wav", 3));
                Entity ball = Bolt(t, QuakeProjectileId.BowlingBall, 200f, t.Damage, BowlingTouch, life: 6f, move: MoveType.Bounce, expire: p =>
                {
                    Qc.SoundAt(p.Origin, Qc.Pick("turrets/bowlingball_break{0}.wav", 3));
                    Qc.Effect(QuakeEffectId.TeExplosion, p.Origin);
                    Qc.Remove(p);
                });
                ball.BounceFactor = 0.99f;
                ball.BounceStop = 0.01f;
            },
            Think = Rest,
        },

        // ----- V1 -----
        [QuakeTurretId.LaserWall] = new()
        {
            Setup = t => { Passive(t, 16f); WalkThrough(t); },
            Think = t =>
            {
                int hits = 0;
                Around(t, 1f, it =>
                {
                    if (t.System.IsInvincible(it) || !t.System.MayHit(t, it, 0.25f)) return;
                    Qc.HitSound(it, "misc/spark.wav");
                    Vector3 at = Qc.Center(it);
                    Qc.Effect(QuakeEffectId.V1Slide, at, QMath.Normalize(at - t.Edict.Origin) * -96f);
                    t.System.Hurt(t, it, t.Damage);
                    hits++;
                });
                if (hits > 0) t.System.Wear(t, 2f * hits);
            },
        },
        [QuakeTurretId.Robot] = new()
        {
            Setup = t => t.ViewHeight = 52f,
            Fire = t =>
            {
                t.Count ^= 1;
                Rattle(t, "weapons/spike2.wav");
                Bolt(t, QuakeProjectileId.Bullet, 1000f, t.Damage, origin: t.ShotOrigin + Right(t) * (t.Count == 1 ? -20f : 20f));
            },
        },
        [QuakeTurretId.Rail] = new() { Setup = t => { t.ViewHeight = 38f; t.ShakesHead = true; t.Aim = TurretAim.Simple; }, Fire = Rail },
    };

    // ----- setup -----

    private static void Eye(QuakeTurret t, float height, TurretSelect select)
    {
        t.ViewHeight = height;
        t.Select = select;
    }

    private static void Passive(QuakeTurret t, float height = 0f)
    {
        t.MakePassive();
        t.ViewHeight = height;
    }

    /// <summary>It neither aims nor turns.</summary>
    private static void Fixed(QuakeTurret t)
    {
        t.Aim = TurretAim.None;
        t.TracksPitch = t.TracksYaw = false;
    }

    /// <summary>Everyone walks over or through it, and monsters leave it alone.</summary>
    private static void WalkThrough(QuakeTurret t)
    {
        t.Edict.Solid = Solid.Trigger;
        t.Edict.Flags |= EntFlags.NoTarget;
    }

    // ----- shots -----

    private static Vector3 Right(QuakeTurret t) => Axes.From(new Vector3(0f, t.Edict.Angles.Y + t.HeadAngles.Y, 0f)).R;

    private static Vector3 Scatter(QuakeTurret t) => QMath.Normalize(t.ShotDirection + Qc.RandomVec() * t.Spread);

    private static void Say(QuakeTurret t, string sample, float volume = 1f) => Qc.FireSound(t.Edict, sample, volume);

    /// <summary>The sound of a fast gun, not started again for every bullet.</summary>
    private static void Rattle(QuakeTurret t, string sample, float every = 0.1f)
    {
        if (Qc.Time < t.SpamTime) return;
        t.SpamTime = Qc.Time + every;
        Say(t, sample, 0.5f);
    }

    /// <summary>Shows the attack frame; <see cref="Rest"/> goes back.</summary>
    private static void Animate(QuakeTurret t, float seconds = 1f)
    {
        t.Edict.Frame = 1f;
        t.IdleFinished = Qc.Time + seconds;
    }

    private static void Rest(QuakeTurret t)
    {
        if (Qc.Time >= t.IdleFinished) t.Edict.Frame = 0f;
    }

    private static void SwapBarrels(QuakeTurret t)
    {
        if (t.Head is { } head) head.Frame = head.Frame == 0f ? 1f : 0f;
    }

    private static Entity Bolt(QuakeTurret t, QuakeProjectileId look, float speed, float damage, Action<Entity, Entity>? touch = null,
        Vector3? direction = null, Vector3? origin = null, string noise = "", float life = 5f, MoveType move = MoveType.FlyMissile,
        Action<Entity>? expire = null, string model = "")
    {
        Entity p = QuakeProjectileManager.Launch(new Shot(t.Edict, QuakeWeaponId.None, origin ?? t.ShotOrigin, (direction ?? t.ShotDirection) * speed)
        {
            ClassName = "turret_shot", Look = look, Model = model, Damage = damage, DeathType = DeathType, Life = life, Move = move,
            Touch = touch ?? SpikeTouch, Expire = expire,
        });
        p.Smb().Noise = noise;
        return p;
    }

    /// <summary>A shot in a high arc that comes down on the target.</summary>
    private static void Lob(QuakeTurret t, QuakeProjectileId look, Action<Entity, Entity> touch)
        => Bolt(t, look, 1f, t.Damage, touch, ArcVelocity(t.ShotOrigin, t.AimPoint, t.Edict), move: MoveType.Toss, life: 10f);

    /// <summary><c>tuba_calc_arc</c>: as high as three quarters of the room above or of the distance, whichever is less.</summary>
    internal static Vector3 ArcVelocity(Vector3 from, Vector3 to, Entity? ignore)
    {
        float headroom = 0.75f * (Qc.Trace(from, from + new Vector3(0f, 0f, 65535f), ignore, MoveFilter.WorldOnly).EndPos - from).Length();
        float height = MathF.Max(1f, MathF.Min(headroom, 0.75f * (to - from).Length()));
        float gravity = Deployed.Gravity, rise = to.Z - from.Z;
        Vector3 flat = (to - from) with { Z = 0f };
        if (rise > 0f) height += rise;
        float up = MathF.Sqrt(2f * gravity * height);
        // The later moment at which it passes the target's height.
        float time = (up + MathF.Sqrt(MathF.Max(0f, up * up - 2f * gravity * rise))) / gravity;
        return flat / MathF.Max(time, 0.01f) + new Vector3(0f, 0f, up);
    }

    private static void End(Entity p, QuakeEffectId effect)
    {
        if (p.Smb().Noise is { Length: > 0 } noise) Qc.SoundAt(p.Origin, noise);
        Qc.Effect(effect, p.Origin);
        Qc.Remove(p);
    }

    /// <summary><c>spike_touch</c>.</summary>
    private static void SpikeTouch(Entity p, Entity other)
    {
        if (Qc.Damageable(other))
        {
            Qc.Blood(other, p.Origin, p.Velocity, p.Smb().Dmg);
            QuakeProjectileManager.HitDirect(p, other, p.Smb().Dmg, QuakeAmmo.Nails);
        }
        End(p, QuakeEffectId.TeSpike);
    }

    /// <summary><c>Laser_Touch</c>.</summary>
    private static void LaserTouch(Entity p, Entity other)
    {
        if (Qc.Damageable(other)) QuakeProjectileManager.HitDirect(p, other, p.Smb().Dmg, QuakeAmmo.Cells);
        else Qc.SoundAt(p.Origin, "enforcer/enfstop.wav");
        End(p, QuakeEffectId.TeSpike);
    }

    private static void SnowTouch(Entity p, Entity other)
    {
        if (Qc.Damageable(other))
        {
            if (Qc.IsMonster(other)) Slow(other, 3f + 2f * Qc.Random());
            QuakeProjectileManager.HitDirect(p, other, p.Smb().Dmg);
        }
        End(p, QuakeEffectId.TeSpike);
    }

    private static void Slow(Entity e, float seconds)
    {
        if (StatusEffectManager.Remaining(e, QuakeStatusEffectId.Slowness) < seconds) StatusEffectManager.Apply(e, QuakeStatusEffectId.Slowness, seconds);
    }

    /// <summary>Direct damage with up to a fifth more, then a blast that spares the one it hit.</summary>
    private static void Burst(Entity p, Entity other, bool rockets, bool explosion)
    {
        float damage = p.Smb().Dmg;
        if (Qc.Damageable(other))
        {
            float direct = damage + Qc.Random() * damage * 0.2f;
            if (rockets && Qc.ResistsExplosions(other)) direct *= 0.5f;
            QuakeProjectileManager.HitDirect(p, other, direct, rockets ? QuakeAmmo.Rockets : QuakeAmmo.None);
        }
        if (p.Smb().Noise is { Length: > 0 } noise) Qc.SoundAt(p.Origin, noise);
        QuakeProjectileManager.Explode(p, damage * 1.2f, other, show: explosion);
    }

    private static void BlastTouch(Entity p, Entity other) => Burst(p, other, rockets: true, explosion: true);

    private static void SlimeTouch(Entity p, Entity other)
    {
        // The original slows whatever is not a monster.
        if (Qc.Damageable(other) && !Qc.IsMonster(other)) Slow(other, 3f);
        Qc.SoundAt(p.Origin, Qc.Pick("turrets/slimepit_impact{0}.wav", 2));
        Burst(p, other, rockets: false, explosion: true);
    }

    private static void FrogTouch(Entity p, Entity other)
    {
        foreach (Entity it in Qc.InRadius(p.Origin, 16f))
            if (Qc.IsMonster(it) && Qc.Damageable(it) && it.Health > 0f) Slow(it, 3f);
        if (Qc.IsMonster(other) && Qc.Damageable(other)) Slow(other, 3f);
        Qc.SoundAt(p.Origin, "weapons/grape_impact.wav");
        End(p, QuakeEffectId.TePoisonbig);
    }

    private static void MimeBallTouch(Entity p, Entity other)
    {
        if (other.TakeDamage == DamageMode.Aim && Qc.ValidTarget(other, p.Owner)) QuakeProjectileManager.HitDirect(p, other, p.Smb().Dmg);
        Bounced(p, "player_mime/bounce.wav", 0.7f);
    }

    private static void BowlingTouch(Entity p, Entity other)
    {
        if (Qc.Damageable(other) && QuakeTurretSystem.MayHit(QuakeTurretId.BowlingBall, other, 0.25f))
            QuakeProjectileManager.HitDirect(p, other, p.Smb().Dmg);
        Bounced(p, Qc.Pick("turrets/bowlingball_bounce{0}.wav", 4), 0.5f);
    }

    private static void Bounced(Entity p, string sample, float volume)
    {
        if (p.IsFreed) return;
        SmbState s = p.Smb();
        if (s.Delay < Qc.Time) Qc.HitSound(p, sample, volume);
        s.Delay = Qc.Time + 0.1f;
    }

    private static void FirePlasma(QuakeTurret t)
    {
        t.Count ^= 1;
        Say(t, "hipweap/laserg.wav", 0.5f);
        if (t.Count == 1)
        {
            Bolt(t, QuakeProjectileId.PlasmaCannon, 600f, t.Damage, LaserTouch);
            return;
        }
        Vector3 right = Right(t) * 6f, below = t.ShotOrigin - new Vector3(0f, 0f, 4f);
        Bolt(t, QuakeProjectileId.PlasmaCannon, 600f, t.Damage * 0.5f, LaserTouch, origin: below + right);
        Bolt(t, QuakeProjectileId.PlasmaCannon, 600f, t.Damage * 0.5f, LaserTouch, origin: below - right);
    }

    /// <summary>Two homing rockets for whoever comes close, then a pause.</summary>
    private static void HelibladeRockets(QuakeTurret t)
    {
        if (t.Enemy is not { } enemy || Qc.Time < t.Attack2Finished) return;
        float power = t.Power(0.2f);
        if (t.Count <= 0)
        {
            if (t.EnemyDistance <= 300f * power) t.Count = 2;
            return;
        }
        t.Count--;
        t.Attack2Finished = Qc.Time + (t.Count == 0 ? 3f : 0.5f) / power;
        Qc.Sound(t.Edict, SoundChannel.Item, "weapons/sgun1.wav", 0.5f);
        Axes v = Axes.From(t.Edict.Angles);
        Entity rocket = Bolt(t, QuakeProjectileId.Rocket, 800f, t.Damage * 2f, QuakeProjectileManager.MissileTouch, v.F,
            Qc.Center(t.Edict) + v.R * (t.Count > 0 ? 12f : -12f), life: 10f);
        Chase(rocket, enemy, 450f);
    }

    /// <summary>Flies straight at its target until one of the two is gone.</summary>
    private static void Chase(Entity p, Entity? target, float speed)
    {
        p.Enemy = target;
        QuakeProjectileManager.Every(p, 0.001f, self =>
        {
            if (self.Enemy is not { IsFreed: false } prey || prey.Health < 1f || (prey.Flags & EntFlags.NoTarget) != 0)
            {
                self.Enemy = null;
                return;
            }
            self.Smb().Speed = speed;
            QuakeProjectileManager.Steer(self, prey);
        }, first: 0.05f);
    }

    private static Entity? RandomMonster(Vector3 origin, float range)
    {
        List<Entity> near = Qc.InRadius(origin, range);
        near.RemoveAll(static it => !Qc.IsMonster(it) || !Qc.Damageable(it) || it.Health <= 0f || it.Smb().Charmer is not null);
        return near.Count == 0 ? null : near[Qc.RandomInt(near.Count)];
    }

    /// <summary>A stinging insect: looks for another victim when its first one dies.</summary>
    private static Entity Homing(QuakeTurret t, QuakeProjectileId look, string className, Vector3 origin, Vector3 velocity, Entity enemy)
    {
        float range = 256f * t.Power(0.2f), next = 0f;
        Entity p = QuakeProjectileManager.Launch(new Shot(t.Edict, QuakeWeaponId.None, origin, velocity)
        {
            ClassName = className, Look = look, Damage = t.Damage, DeathType = DeathType, Life = 3.6f, Solid = Solid.Trigger,
        });
        p.Enemy = enemy;
        QuakeProjectileManager.Every(p, 0.001f, self =>
        {
            if (self.Enemy is not { IsFreed: false } prey || prey.Health < 1f) self.Enemy = prey = RandomMonster(self.Origin, range)!;
            if (Qc.Time >= next)
            {
                next = Qc.Time + 0.5f;
                foreach (Entity it in Touching(self.Origin, 16f))
                    if ((it.Smb().Traits & TargetTraits.Boss) == 0) QuakeProjectileManager.HitDirect(self, it, self.Smb().Dmg);
            }
            self.Smb().Speed = 250f;
            if (prey is { IsFreed: false }) QuakeProjectileManager.Steer(self, prey);
            else self.Velocity = Vector3.Zero;
        });
        return p;
    }

    /// <summary>Living monsters whose body comes this close to a point.</summary>
    private static List<Entity> Touching(Vector3 origin, float range)
    {
        List<Entity> found = Qc.InRadius(origin, range);
        found.RemoveAll(static it => !Qc.IsMonster(it) || !Qc.Damageable(it) || it.Health <= 0f);
        return found;
    }

    private static void Nimbus(QuakeTurret t, Entity enemy)
    {
        float range = 256f * t.Power(0.2f), next = 0f;
        Entity cloud = QuakeProjectileManager.Launch(new Shot(t.Edict, QuakeWeaponId.None, t.ShotOrigin, QMath.Normalize(Above(enemy) - t.ShotOrigin) * 200f)
        {
            ClassName = "nimbus", Look = QuakeProjectileId.Nimbus, Damage = t.Damage, DeathType = DeathType, Life = 6f, Solid = Solid.Trigger,
        });
        cloud.Enemy = enemy;
        QuakeProjectileManager.Every(cloud, 0.001f, self =>
        {
            if (self.Enemy is not { IsFreed: false } prey || prey.Health < 1f) self.Enemy = prey = RandomMonster(self.Origin, range)!;
            if (Qc.Time >= next)
            {
                next = Qc.Time + 0.25f;
                foreach (Entity it in Touching(self.Origin, 100f))
                    if (Qc.Center(it).Z <= self.Origin.Z && Qc.ValidTarget(it, self.Owner)) QuakeProjectileManager.HitDirect(self, it, self.Smb().Dmg);
            }
            Vector3 to = prey is { IsFreed: false } ? Above(prey) - self.Origin : Vector3.Zero;
            self.Velocity = to.LengthSquared() < 16f ? Vector3.Zero : QMath.Normalize(to) * 200f;
        });

        static Vector3 Above(Entity it) => it.Origin + new Vector3(0f, 0f, it.Maxs.Z + 64f);
    }

    private static void PartyPopper(QuakeTurret t)
    {
        t.BusyUntil = Qc.Time + 2f;
        Animate(t, 2f);
        t.Edict.Frame = 1 + Qc.RandomInt(3);
        float r = Qc.Random(), power = t.Power(0.2f);
        if (r < 0.16f)
        {
            Say(t, "turrets/popper_poison_fire.wav");
            Bolt(t, QuakeProjectileId.PopperPoison, 250f, 30f * power, (p, other) =>
            {
                Qc.Effect(QuakeEffectId.TePoisonbig, p.Origin);
                Burst(p, other, rockets: true, explosion: false);
            }, noise: "turrets/popper_poison_impact.wav");
        }
        else if (r < 0.32f)
        {
            Say(t, "turrets/popper_striker_fire.wav");
            Bolt(t, QuakeProjectileId.PopperStriker, 1800f, 40f * power);
        }
        else if (r < 0.48f)
        {
            Say(t, Qc.Pick("turrets/popper_djinn_fire{0}.wav", 2));
            Bolt(t, QuakeProjectileId.PopperDjinn, 600f, Math.Clamp(Qc.Random() * 60f, 10f, 60f) * power);
        }
        else if (r < 0.64f)
        {
            Say(t, Qc.Pick("turrets/popper_arrow_fire{0}.wav", 3));
            Bolt(t, QuakeProjectileId.PopperArrow, 360f, 16f * power, (p, other) =>
            {
                Qc.SoundAt(p.Origin, Qc.Pick(Qc.Damageable(other) ? "turrets/popper_arrow_hit{0}.wav" : "turrets/popper_arrow_impact{0}.wav", 3));
                SpikeTouch(p, other);
            });
        }
        else if (r < 0.80f)
        {
            Say(t, "turrets/popper_magic_fire.wav");
            Bolt(t, QuakeProjectileId.PopperMagic, 300f, 15f * power);
        }
        else
        {
            Say(t, Qc.Pick("turrets/popper_fireball_fire{0}.wav", 2));
            Bolt(t, QuakeProjectileId.Lavaball, 300f, 22f * power, (p, other) => Burst(p, other, rockets: false, explosion: true), noise: "weapons/r_exp3b.wav");
        }
    }

    /// <summary>A can that rolls through everything in its way.</summary>
    private static void RollCan(QuakeTurret t)
    {
        Vector3 direction = QMath.Normalize(t.ShotDirection with { Z = 0f });
        Entity can = QuakeProjectileManager.Launch(new Shot(t.Edict, QuakeWeaponId.None, t.ShotOrigin, direction * 500f)
        {
            ClassName = "can", Look = QuakeProjectileId.CanSmall, Damage = t.Damage, DeathType = DeathType, Life = 1.7f,
            Solid = Solid.Trigger, Move = MoveType.Noclip, Spin = new Vector3(-180f, 0f, 0f),
        });
        Api.Entities.SetSize(can, new Vector3(-12f, -12f, 0f), new Vector3(12f));
        Qc.HitSound(can, "player_pepsiman/can_roll.wav");
        HashSet<Entity> hit = [];
        QuakeProjectileManager.Every(can, 0.001f, self =>
        {
            foreach (Entity it in Qc.InRadius(self.Origin, 24f))
            {
                if (it == self || it == self.Owner || !Qc.Damageable(it) || !Qc.IsMonster(it) && !Qc.IsPlayer(it) || !hit.Add(it)) continue;
                if (it.Smb().ClipGroup is { } group && group == self.Smb().ClipGroup) continue;
                QuakeProjectileManager.HitDirect(self, it, self.Smb().Dmg);
            }
        });
    }

    /// <summary>A bolt that goes through every monster on its way.</summary>
    private static void Harpoon(QuakeTurret t)
    {
        if (t.Head is { } head) head.Frame = 1f;
        Say(t, Qc.Pick("turrets/harpoon_fire{0}.wav", 2));
        Entity bolt = QuakeProjectileManager.Launch(new Shot(t.Edict, QuakeWeaponId.None, t.ShotOrigin, t.ShotDirection * 800f)
        {
            ClassName = "crossbow_bolt", Look = QuakeProjectileId.CrossbowBolt, Damage = t.Damage, DeathType = DeathType, Life = 12f,
            Solid = Solid.Trigger, Touch = (p, other) => { if (other.Solid == Solid.Bsp) End(p, QuakeEffectId.TeSpike); },
        });
        HashSet<Entity> hit = [];
        QuakeProjectileManager.Every(bolt, 0.001f, self =>
        {
            foreach (Entity it in Touching(self.Origin, 32f))
                if (hit.Add(it)) QuakeProjectileManager.HitDirect(self, it, self.Smb().Dmg);
        });
    }

    /// <summary><c>SniperLightningDamage</c>: through up to five targets, each hurt a little less.</summary>
    private static void Rail(QuakeTurret t)
    {
        Say(t, "weapons/rail2.wav", 0.5f);
        Vector3 from = t.ShotOrigin, end = from + t.ShotDirection * t.Range;
        Entity? ignore = t.Edict;
        for (int hits = 0; hits < 5; hits++)
        {
            TraceResult trace = Qc.Trace(from, end, ignore);
            if (trace.Fraction >= 1f) break;
            if (trace.Ent is not { } target || !Qc.Damageable(target) || target.Solid == Solid.Bsp)
            {
                end = trace.EndPos;
                break;
            }
            Qc.Blood(target, trace.EndPos, new Vector3(0f, 0f, 100f), t.Damage);
            t.System.Hurt(t, target, MathF.Floor(t.Damage * (1f - hits / 6f)));
            // Go on behind the body, so the next trace does not meet it again.
            from = trace.EndPos + t.ShotDirection * (target.Maxs.X - target.Mins.X + 1f);
            ignore = target;
            if (Vector3.Dot(end - from, t.ShotDirection) <= 0f) break;
        }
        Qc.Lightning(t.ShotOrigin, end);
    }

    // ----- turrets that act in their think step -----

    private static bool CanBePushed(Entity it) => (it.Smb().Traits & (TargetTraits.Boss | TargetTraits.Stationary)) == 0;

    /// <summary>Throws something away from the turret; the bigger, the less far.</summary>
    private static void Shove(QuakeTurret t, Entity it, float speed, float up, float strength = 100f)
    {
        if (!CanBePushed(it)) return;
        float share = strength / (it.Size.Length() + 1f);
        it.Velocity = QMath.Normalize(it.Origin - t.Edict.Origin) * (speed * share);
        it.Velocity.Z = up * share;
        Qc.LeaveGround(it);
    }

    private static void Around(QuakeTurret t, float margin, Action<Entity> act)
        => InBox(t, t.Edict.AbsMin - new Vector3(margin), t.Edict.AbsMax + new Vector3(margin), act);

    /// <summary>Every living, hostile monster in a box.</summary>
    private static void InBox(QuakeTurret t, Vector3 mins, Vector3 maxs, Action<Entity> act)
    {
        List<Entity> found = [];
        Api.Entities.FindInBox(mins, maxs, found);
        foreach (Entity it in found)
            if (it != t.Edict && Qc.IsMonster(it) && !it.IsFreed && it.Health > 0f && it.Smb().Charmer is null && it.MoveType != MoveType.Noclip) act(it);
    }

    private static void PotatoMine(QuakeTurret t)
    {
        Rest(t);
        if (Qc.Time <= t.AttackFinished) return;
        t.AttackFinished = Qc.Time + 0.5f;
        Entity? near = Qc.InRadius(t.Edict.Origin, t.Range).Find(it => Qc.Damageable(it) && t.IsValid(it, TurretSelect.Monsters));
        if (near is null) { t.LastVictim = null; return; }
        if (t.LastVictim is null)
        {
            // Someone is close: it beeps first.
            t.LastVictim = near;
            t.AttackFinished = Qc.Time + 1f;
            Animate(t);
            Say(t, "turrets/potatomine_arm.wav");
            return;
        }
        t.LastVictim = null;
        t.AttackFinished = Qc.Time + t.Refire;
        foreach (Entity it in Touching(t.View, t.Range))
        {
            if (it.Smb().Charmer is not null || it.MoveType == MoveType.Noclip) continue;
            Shove(t, it, 200f, 85f);
            t.System.Hurt(t, it, Qc.ResistsExplosions(it) ? t.Damage * 0.5f : t.Damage);
        }
        Qc.Explosion(t.View);
        t.System.Wear(t, 10f);
    }

    private static bool NeedsHealing(QuakeTurret t, Entity it)
    {
        if (it == t.Edict || it.Health <= 0f) return false;
        if (Qc.IsPlayer(it)) return Qc.IsAlive(it) && it.Health <= HealthLimit;
        return t.System.Of(it) is { } other && other.Def.Id != t.Def.Id && it.Health < it.MaxHealth;
    }

    private static void WorldTree(QuakeTurret t)
    {
        if (Qc.Time < t.IdleFinished) return;
        t.IdleFinished = Qc.Time + 0.33f;
        foreach (Entity it in t.System.PlayersAndTurrets(t.View, t.Def.Range))
        {
            if (!NeedsHealing(t, it)) continue;
            bool player = Qc.IsPlayer(it);
            if (!Qc.Heal(it, MathF.Max(1f, MathF.Floor(player ? t.Damage * 0.5f : t.Damage)), player)) continue;
            it.Smb().HealthRotCheck = Qc.Time + 2f;
            if (QuakeTurretSystem.MayHit(QuakeTurretId.WorldTree, it, 1f)) Qc.Effect(QuakeEffectId.QccMushroom, Qc.Center(it));
        }
    }

    private static void AngelStatue(QuakeTurret t)
    {
        if (Qc.Time < t.Attack2Finished) return;
        t.Edict.Frame = 0f;
        if (Qc.Time < t.IdleFinished) return;
        t.IdleFinished = Qc.Time + 0.1f;
        List<Entity> near = t.System.PlayersAndTurrets(t.View, t.Range);
        if (!near.Exists(it => t.System.Of(it) is { } other && other.Def.Id != t.Def.Id && it.Health > 0f && it.Health <= it.MaxHealth * 0.2f)) return;
        foreach (Entity it in near)
        {
            if (!NeedsHealing(t, it)) continue;
            float most = it.MaxHealth > 0f ? it.MaxHealth : 100f;
            if (!Qc.Heal(it, MathF.Max(1f, MathF.Floor(most * 0.5f)), Qc.IsPlayer(it))) continue;
            it.Smb().HealthRotCheck = Qc.Time + 2f;
            Qc.Effect(QuakeEffectId.RuneHeal, Qc.Center(it));
        }
        t.Attack2Finished = Qc.Time + 5f;
        t.Edict.Frame = 1f;
        Qc.Effect(QuakeEffectId.AngelHealing, t.Edict.Origin + new Vector3(0f, 0f, 92f));
        Qc.Sound(t.Edict, SoundChannel.Item, "items/revival.wav", 1f, 0.5f);
        t.System.Wear(t, t.Edict.MaxHealth * 0.1f);
    }

    /// <summary>Players and monsters inside a turret one walks through.</summary>
    private static List<Entity> Visitors(QuakeTurret t)
    {
        List<Entity> found = [];
        Vector3 inset = new(16f, 16f, 0f);
        Api.Entities.FindInBox(t.Edict.AbsMin + inset, t.Edict.AbsMax - inset, found);
        found.RemoveAll(static it => it.IsFreed || !Qc.IsMonster(it) && !Qc.IsPlayer(it) || it.MoveType == MoveType.Noclip || it.Health <= 0f);
        return found;
    }

    private static void JumpingCastle(QuakeTurret t)
    {
        int monsters = 0;
        foreach (Entity it in Visitors(t))
        {
            if (!CanBePushed(it) || (it.Flags & (EntFlags.Fly | EntFlags.Swim)) != 0 || it.MoveType == MoveType.Fly || !t.System.MayHit(t, it, 0.2f)) continue;
            float share = 100f / MathF.Max(1f, it.Size.Length());
            it.Velocity = Qc.RandomVec() * (100f * share);
            it.Velocity.Z = 300f * t.Power(0.25f) * share;
            Qc.LeaveGround(it);
            Qc.Sound(it, SoundChannel.Voice, Qc.Pick("turrets/jumpingcastle_bounce{0}.wav", 3));
            if (Qc.IsMonster(it)) monsters++;
        }
        if (monsters > 0 && t.System.InTowerDefense) t.System.Wear(t, 10f * monsters);
    }

    private static void Swings(QuakeTurret t)
    {
        int monsters = 0;
        foreach (Entity it in Visitors(t))
        {
            if (!t.System.MayHit(t, it, 0.5f)) continue;
            Qc.Sound(it, SoundChannel.Voice, Qc.Random() < 0.8f ? "turrets/swing_launch.wav" : "turrets/weeee.wav");
            Shove(t, it, 350f, 125f, 40f * t.Power(0.25f));
            if (!Qc.IsMonster(it) || !t.System.InTowerDefense) continue;
            t.System.Hurt(t, it, t.Damage);
            monsters++;
        }
        if (monsters > 0) t.System.Wear(t, 5f * monsters);
    }

    /// <summary>Burns everything below it.</summary>
    private static void Ufo(QuakeTurret t)
    {
        t.Edict.Frame = t.IdleFinished > Qc.Time ? 1f : 0f;
        if (Qc.Time < t.AttackFinished) return;
        t.AttackFinished = Qc.Time + 0.25f;
        float cone = MathF.Cos(t.MaxPitch * 0.5f * QMath.Deg2Rad);
        foreach (Entity it in Touching(t.View, t.Range))
        {
            if (it.Smb().Charmer is not null || t.System.IsInvincible(it)) continue;
            Vector3 at = Qc.Center(it);
            if (-QMath.Normalize(at - t.View).Z < cone || !Api.Trace.CheckPvs(t.View, at)) continue;
            if (QuakeTurretSystem.MayHit(QuakeTurretId.Ufo, it, 0.1f)) Qc.HitSound(it, "turrets/ufo_tink1.wav");
            t.System.Hurt(t, it, t.Damage);
            t.IdleFinished = Qc.Time + 1f;
        }
    }

    /// <summary>Sends the nearest monster projectile back.</summary>
    private static void FlyTrap(QuakeTurret t)
    {
        Entity? catchable = null;
        float nearest = t.Range * t.Range;
        foreach (Entity it in QuakeProjectileManager.Live)
        {
            if (!Qc.IsMonster(it.Owner) || it.Velocity == Vector3.Zero || it.Smb().ClipGroup is { } group && group == t.Edict.Smb().ClipGroup) continue;
            float distance = (it.Origin - t.View).LengthSquared();
            if (distance > nearest || !t.WithinAngles(it.Origin)) continue;
            nearest = distance;
            catchable = it;
        }
        if (catchable is not null)
        {
            Animate(t);
            SmbState s = catchable.Smb();
            Entity? thrower = catchable.Owner;
            catchable.Owner = t.Edict;
            catchable.Enemy = thrower;
            s.ClipGroup = t.Edict.Smb().ClipGroup;
            s.DeathType = DeathType;
            catchable.Velocity = -catchable.Velocity;
            catchable.Angles = QMath.VecToAngles(catchable.Velocity);
            Rattle(t, Qc.Pick("turrets/flytrap_spit{0}.wav", 2));
            t.System.Wear(t, MathF.Min(5f, s.Dmg > 0f ? s.Dmg * 0.5f : 5f));
        }
        Rest(t);
    }

    /// <summary>Blades that come out while someone is near and cut everything in a wide, flat box.</summary>
    private static void SliceNDice(QuakeTurret t)
    {
        const int Out = 4;
        if (Qc.Time >= t.Attack2Finished)
        {
            if (t.Enemy is not null && t.Count < Out)
            {
                t.Attack2Finished = Qc.Time + 0.5f;
                t.Count++;
            }
            else if (t.Enemy is null && t.Count > 0)
            {
                t.Attack2Finished = Qc.Time + 1f;
                t.Count--;
            }
        }
        float share = t.Count / (float)Out;
        if (t.Head is { } head)
        {
            head.Frame = t.Count;
            head.AVelocity = new Vector3(0f, 720f * share, 0f);
        }
        if (t.Count == 0) return;
        Vector3 reach = new Vector3(100f, 100f, 6f) * share;
        InBox(t, new Vector3(t.Edict.AbsMin.X, t.Edict.AbsMin.Y, t.Edict.AbsMax.Z - 12f) - reach, t.Edict.AbsMax - new Vector3(0f, 0f, 4f) + reach, it =>
        {
            if (!t.System.MayHit(t, it, 0.25f)) return;
            Qc.HitSound(it, "enviro/physics/trcut.wav");
            t.System.Hurt(t, it, t.Damage);
        });
    }

    // ----- presents -----

    /// <summary>In Tower Defense a present bought between waves opens when the next one starts.</summary>
    private static void PresentWaits(QuakeTurret t)
    {
        if (t.System.Defense is not { } defense) return;
        if (defense.Phase == TowerDefensePhase.Build) t.Count = 1;
        else if (defense.Phase == TowerDefensePhase.Combat && t.Count == 1) t.System.Destroy(t, null);
    }

    /// <summary><c>present_explode</c>.</summary>
    private static void OpenPresent(QuakeTurret t)
    {
        float r = Qc.Random();
        Vector3 origin = t.Edict.Origin;
        if (r < 0.75f)
        {
            QuakeTurretDef[] choices = [.. QuakeTurrets.All.ToArray().Where(def => !def.Has(QuakeTurretFlags.NoJester)
                && (t.Def.Slot >= 2 ? def.Slot >= 2 : def.Slot == t.Def.Slot))];
            if (choices.Length > 0)
            {
                QuakeTurretDef def = choices[Qc.RandomInt(choices.Length)];
                QuakeTurret? inside = t.System.Spawn(def.Id, origin - new Vector3(0f, 0f, def.Mins.Z), t.Edict.Angles.Y, t.Builder, t.Level, t.Edict.Smb().ClipGroup);
                if (inside is not null)
                {
                    inside.AttackFinished = Qc.Time + 3f;
                    inside.Units = t.Units;
                }
            }
        }
        else if (r < 0.90f) t.System.Fuel.Scatter(origin, 20 * (t.Level + 1), null, chest: true);
        else if (r < 0.95f) t.System.DropItem?.Invoke(origin);
        else if (t.System.SpawnMonster?.Invoke("monster_shambler", origin + new Vector3(0f, 0f, 24f), t.Edict.Angles.Y) is { } shambler)
        {
            shambler.Smb().ClipGroup = QuakeTurretSystem.MonsterGroup;
            shambler.Smb().DamageMod = 1f + (t.Level + 1) / 5f;
        }
        Qc.Effect(QuakeEffectId.PresentOpen, Qc.Center(t.Edict));
        Qc.SoundAt(origin, t.Def.Slot switch
        {
            1 => "turrets/present_moderate.wav", 2 => "turrets/present_expensive.wav", _ => "turrets/present_cheaper.wav",
        });
    }
}
