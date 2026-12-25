using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.Items;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Gameplay.Damage;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Vehicles;

/// <summary>What tanks fire (common/tank/weapons.qc). All of it counts as being crushed, so hand weapon rules leave it alone.</summary>
internal static class TankWeapons
{
    private const int MuzzleFlash = 2;
    private static readonly float[] Growing = [300f, 250f, 200f, 200f, 150f];

    internal static void Update(QuakeTank tank, bool fire, bool jumpPressed)
    {
        if (jumpPressed)
            foreach (Entity rocket in QuakeProjectileManager.Live.Where(p => p.ClassName == "grocket" && p.Owner == tank.Player).ToArray())
                GuidedBurst(rocket, null);
        if (fire && Qc.Time > tank.AttackFinished) Fire(tank);
    }

    /// <summary>One shot of the tank's own weapon.</summary>
    internal static void Fire(QuakeTank tank)
    {
        float refire = 0f;
        switch (tank.Weapon)
        {
            case TankWeapon.AutoCannon: refire = 0.1f; AutoCannon(tank); break;
            case TankWeapon.Rockets: refire = 0.5f; Rocket(tank); break;
            case TankWeapon.BigRockets: refire = 1f; BigRocket(tank); break;
            case TankWeapon.GuidedRockets: refire = 0.8f; if (!tank.Player.OnGround) { tank.AttackFinished = Qc.Time + refire; return; } Guided(tank); break;
            case TankWeapon.Mines: refire = 0.3f; Mine(tank); break;
            case TankWeapon.Plasma: refire = 0.4f + Plasma(tank); break;
            default: refire = 0.7f; BigGun(tank); break;
        }
        tank.AttackFinished = Qc.Time + refire;
        tank.ShotsFired++;
    }

    /// <summary><c>TankAim</c>: along the hull, or with the second attack button where the player looks, but hardly downward.</summary>
    internal static Axes Aim(QuakeTank tank)
    {
        if (!PlayerKeys.Attack2(tank.Player)) return tank.Hull;
        Axes view = Qc.View(tank.Player);
        return view.F.Z < 0f ? new Axes(view.F with { Z = view.F.Z * 0.1f }, view.R, view.U) : view;
    }

    private static void Bang(QuakeTank tank, string sound)
    {
        tank.Edict.Effects |= MuzzleFlash;
        Qc.Sound(tank.Edict, SoundChannel.WeaponAuto, sound);
    }

    private static void PushBack(QuakeTank tank, float amount)
    {
        Qc.LeaveGround(tank.Player);
        tank.Player.Velocity += tank.Hull.F * -amount + Vector3.UnitZ;
    }

    private static Entity Launch(QuakeTank tank, string className, string model, Vector3 velocity, Action<Entity, Entity> touch, float life = 5f)
        => QuakeProjectileManager.Launch(Projectile(tank, className, model, velocity, touch, life));

    private static Shot Projectile(QuakeTank tank, string className, string model, Vector3 velocity, Action<Entity, Entity> touch, float life = 5f)
        => new(tank.Player, QuakeWeaponId.None, tank.Edict.Origin, velocity)
        {
            ClassName = className, Model = model, DeathType = DeathTypes.VhCrush, Life = life, Touch = touch,
        };

    private static Vector3 Spin() => new(0f, 0f, Qc.Random() > 0.5f ? 360f : -360f);
    private static Vector3 Tumble() => new Vector3(Qc.Crandom(), Qc.Crandom(), Qc.Crandom()) * 360f;

    // ----- Guns -----

    private static void BigGun(QuakeTank tank)
    {
        Bang(tank, "tank/bgun.wav");
        Bullets(tank, 25, 4f, Aim(tank), Vector3.Zero, 0.03f);
        PushBack(tank, 70f);
    }

    private static void AutoCannon(QuakeTank tank)
    {
        Bang(tank, "tank/gg_bang.wav");
        Vector3 off = new Vector3(Qc.Crandom(), Qc.Crandom(), Qc.Crandom()) * 0.02f;
        if (tank.WideCannon) off += new Vector3(Qc.Crandom(), Qc.Crandom(), Qc.Crandom()) * 0.13f;
        Bullets(tank, 4, 4f, Aim(tank), off, 0.01f);
        PushBack(tank, 18f);
    }

    private static void Bullets(QuakeTank tank, int count, float damage, Axes aim, Vector3 off, float spread)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 way = aim.F + off + aim.R * (Qc.Crandom() * spread) + aim.U * (Qc.Crandom() * spread);
            QuakeProjectileManager.Launch(Projectile(tank, "bullet", "", way * (2000f + Qc.Crandom() * 10f), BulletTouch, 6f) with
            {
                Look = QuakeProjectileId.Bullet, Damage = damage,
            });
        }
    }

    private static void BulletTouch(Entity p, Entity other)
    {
        if (Qc.Damageable(other))
        {
            Qc.Blood(other, p.Origin, p.Velocity, p.Smb().Dmg);
            QuakeProjectileManager.HitDirect(p, other, p.Smb().Dmg);
        }
        else Qc.Gunshot(p.Origin);
        Qc.Remove(p);
    }

    // ----- Rockets -----

    private static void Rocket(QuakeTank tank)
    {
        Bang(tank, "weapons/sgun1.wav");
        Launch(tank, "trocket", "progs/missile.mdl", Aim(tank).F * 1500f, static (p, other) =>
        {
            if (Qc.Damageable(other)) QuakeProjectileManager.HitDirect(p, other, 50f + Qc.Random() * 20f);
            QuakeProjectileManager.Explode(p, 100f, other);
        });
        PushBack(tank, 150f);
    }

    private static void BigRocket(QuakeTank tank)
    {
        Bang(tank, "tank/megarock.wav");
        QuakeProjectileManager.Launch(Projectile(tank, "brocket", "", Aim(tank).F * 900f, static (p, other) =>
        {
            if (Qc.Damageable(other)) QuakeProjectileManager.HitDirect(p, other, 100f + Qc.Random() * 60f);
            Entity owner = p.Owner!, blast = Qc.Spawn("tank_blast", p.Origin - QMath.Normalize(p.Velocity) * 8f, owner);
            QuakeProjectileManager.Explode(p, 150f, other);
            Api.Entities.SetModel(blast, "progs/tsphere.mdl");
            blast.Solid = Solid.Not;
            blast.MoveType = MoveType.Noclip;
            blast.AVelocity = Tumble();
            Qc.ThinkIn(blast, 0.05f, self => Grow(self, 0));
        }) with { Look = QuakeProjectileId.TankBigrocket });
        PushBack(tank, 500f);
    }

    /// <summary>The explosion goes on for half a second.</summary>
    private static void Grow(Entity blast, int step)
    {
        if (step >= Growing.Length) { Qc.Remove(blast); return; }
        blast.Frame = step;
        Qc.RadiusDamage(blast, blast.Owner, Growing[step], DeathTypes.VhCrush);
        Qc.ThinkIn(blast, 0.1f, self => Grow(self, step + 1));
    }

    private static void Guided(QuakeTank tank)
    {
        Bang(tank, "tank/guided.wav");
        Entity rocket = Launch(tank, "grocket", "progs/grocket.mdl", tank.Hull.F * 1200f, GuidedBurst, 1e6f);
        rocket.Smb().Dmg = 100f;
        float beep = 0f;
        QuakeProjectileManager.Every(rocket, 0.001f, self =>
        {
            if (tank.Edict.IsFreed || tank.Edict.ClassName != "tank" || tank.Weapon != TankWeapon.GuidedRockets) { Qc.Remove(self); return; }
            Vector3 dir = PlayerKeys.Attack2(tank.Player) ? Qc.View(tank.Player).F : tank.Hull.F;
            self.Velocity = dir * 1200f;
            self.Angles = QMath.VecToAngles(dir);
            if (Qc.Time < beep) return;
            beep = Qc.Time + 1f;
            Qc.Sound(self, SoundChannel.Body, "tank/radar.wav");
            self.Smb().Dmg = MathF.Max(10f, self.Smb().Dmg - 10f);
        });
    }

    private static void GuidedBurst(Entity p, Entity? other)
    {
        float damage = p.Smb().Dmg + Qc.Random() * 60f + 1f;
        if (other is not null && Qc.Damageable(other)) QuakeProjectileManager.HitDirect(p, other, damage);
        QuakeProjectileManager.Explode(p, damage, other);
    }

    // ----- Mines -----

    private static void Mine(QuakeTank tank)
    {
        Qc.Sound(tank.Edict, SoundChannel.WeaponAuto, "tank/minelay.wav");
        Axes hull = tank.Hull;
        int landings = 20;
        bool armed = false;
        float until = 0f;
        void Boom(Entity p)
        {
            Qc.Sound(p, SoundChannel.Body, "tank/minedet.wav");
            QuakeProjectileManager.Explode(p, tank.ClusterMines ? 80f : 100f);
        }
        void Watch(Entity p)
        {
            if (Qc.Time > until || tank.Edict.IsFreed || tank.Edict.ClassName != "tank" || tank.Weapon != TankWeapon.Mines) Boom(p);
            else Qc.ThinkIn(p, 0.1f, Watch);
        }
        void Arm(Entity p)
        {
            armed = true;
            until = Qc.Time + 5f;
            Qc.Sound(p, SoundChannel.WeaponAuto, "tank/gg_clik2.wav", 0.5f);
            Api.Entities.SetSize(p, new Vector3(-32f), new Vector3(32f));
            Api.Entities.SetOrigin(p, p.Origin);
            // Not beside another mine, nor where players appear.
            if (QuakeProjectileManager.Live.Any(it => it != p && it.ClassName is "mine" or "cmine" && it != p && Vector3.Distance(it.Origin, p.Origin) <= 100f)
                || (Api.Entities.All ?? []).Any(it => !it.IsFreed && it.ClassName is "info_player_deathmatch" or "info_teleport_destination"
                    && Vector3.Distance(it.Origin, p.Origin) <= 100f)) until = Qc.Time;
            Qc.ThinkIn(p, 0.1f, Watch);
        }
        QuakeProjectileManager.Launch(Projectile(tank, tank.ClusterMines ? "cmine" : "mine", "progs/mine.mdl",
            hull.U * (100f + Qc.Crandom() * 10f) + hull.F * 500f, (p, other) =>
            {
                if (other == tank.Edict || other.Owner == tank.Player) return;
                bool victim = Qc.Damageable(other) && Qc.ValidTarget(other, tank.Player);
                if (victim) { Boom(p); return; }
                if (armed) return;
                Qc.HitSound(p, "tank/_minehit.wav");
                p.AVelocity = new Vector3(0f, 0f, 360f);
                if (--landings < 0) Boom(p);
                else Qc.ThinkIn(p, 1f, Arm);
            }) with { Move = MoveType.Bounce, Solid = Solid.Trigger, Spin = new Vector3(300f), Expire = Arm });
    }

    // ----- Plasma -----

    private const string PlasmaModel = "progs/plasma.mdl";

    /// <summary>Fires the tank's kind of plasma and returns how much longer than usual the next shot takes.</summary>
    private static float Plasma(QuakeTank tank)
    {
        Bang(tank, tank.Plasma switch { TankPlasma.Spread => "tank/spread2.wav", TankPlasma.Charged => "tank/pd_plsm4.wav", _ => "tank/pd_plsm1.wav" });
        Axes aim = Aim(tank);
        switch (tank.Plasma)
        {
            case TankPlasma.Bouncing:
                Bouncing(tank, aim);
                return 0.3f;
            case TankPlasma.Spread:
                for (int i = -2; i <= 2; i++) Ball(tank, "splasma", aim.F * 1150f + aim.R * (i * 150f), 20f, 20f, 3);
                return 0.4f;
            case TankPlasma.Homing:
                Homing(tank, aim);
                return 0.6f;
            case TankPlasma.Charged:
                Ball(tank, "cplasma", aim.F * 1000f, 650f, 100f, 0, "tank/chrgehit.wav");
                return 0.6f;
            default:
                Ball(tank, "plasma", aim.F * 1000f, 70f, 20f, 0);
                return 0f;
        }
    }

    private static Entity Ball(QuakeTank tank, string className, Vector3 velocity, float damage, float more, int skin, string sound = "tank/pwall2.wav")
    {
        Entity ball = QuakeProjectileManager.Launch(Projectile(tank, className, PlasmaModel, velocity, (p, other) => PlasmaHit(p, other, damage, more, sound), 10f)
            with { Spin = Spin() });
        ball.Skin = skin;
        return ball;
    }

    private static void PlasmaHit(Entity p, Entity? other, float damage, float more, string sound = "tank/pwall2.wav")
    {
        if (other is not null && Qc.Damageable(other)) QuakeProjectileManager.HitDirect(p, other, damage + Qc.Random() * more);
        Qc.HitSound(p, sound);
        QuakeProjectileManager.Explode(p, 0f);
    }

    /// <summary>Bounces off five walls at full speed.</summary>
    private static void Bouncing(QuakeTank tank, Axes aim)
    {
        int left = 5;
        Entity ball = QuakeProjectileManager.Launch(Projectile(tank, "bplasma", PlasmaModel, aim.F * 1000f, (p, other) =>
        {
            if (Qc.Damageable(other) || left < 1) { PlasmaHit(p, other, 100f, 20f); return; }
            left--;
            Qc.HitSound(p, "tank/pd_pbnc.wav");
            Qc.ThinkIn(p, 3f, Qc.Remove);
        }, 3f) with { Move = MoveType.BounceMissile, Spin = Tumble() });
        ball.Skin = 1;
    }

    private static void Homing(QuakeTank tank, Axes aim)
    {
        Entity? prey = null;
        Entity ball = Ball(tank, "hplasma", aim.F * 1000f, 50f, 20f, 2);
        ball.Smb().Wait = Qc.Time + 7f;
        QuakeProjectileManager.Every(ball, 0.2f, p =>
        {
            if (prey is null || prey.IsFreed || !Qc.IsAlive(prey) || (prey.Flags & EntFlags.NoTarget) != 0)
            {
                prey = Qc.NearbyTarget(p, p.Owner, 500f);
                if (prey is null) return;
                Qc.Sound(p, SoundChannel.WeaponAuto, "tank/ioncanno.wav");
                if (Qc.IsPlayer(prey)) QuakeItemManager.Notify?.Invoke(prey, QuakeNotificationId.CenterTankLockon, [tank.Player.NetName]);
            }
            p.Velocity = QMath.Normalize(prey.Origin + Vector3.UnitZ * 10f - p.Origin) * 500f;
            p.Angles = QMath.VecToAngles(p.Velocity);
            p.AVelocity = Vector3.Zero;
        }, static p => PlasmaHit(p, null, 0f, 0f));
    }
}
