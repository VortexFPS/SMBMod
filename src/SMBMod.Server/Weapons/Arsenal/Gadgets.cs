using PlayerKeys = SMBMod.Server.Core.PlayerKeys;
using System.Numerics;
using SMBMod.Server.StatusEffects;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Weapons;

/// <summary>ball.qc: the dodgeball. Fire throws; the other button catches with empty hands and deflects with a ball in them.</summary>
public sealed class Ball : QuakeWeaponBase
{
    public const string BallClass = "dodgeball";
    private const int Plain = 0, Strong = 1, Sprint = 2, Super = 3;

    public Ball() : base(QuakeWeaponId.Ball)
    {
        Damage = 20f;
        Refire = 0.4f;
        Speed = 850f;
    }

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        SmbState s = c.Actor.Smb();
        if (!c.Ready || Qc.Time <= s.CatchingUntil || Qc.Time <= s.DeflectingUntil) return;
        if (fire && s.HasBall)
        {
            c.Prepare(Refire);
            c.After(0.2f, () => { if (s.HasBall) Throw(c.Actor, s.Sprinting ? Sprint : Plain); });
        }
        else if (alt)
        {
            c.Prepare(0.6f);
            if (!s.HasBall) s.CatchingUntil = Qc.Time + 0.2f;
            else
            {
                s.DeflectingUntil = Qc.Time + 0.3f;
                Qc.FireSound(c.Actor, "dodgeball/deflect_woosh_db.wav");
            }
        }
    }

    public static Entity Throw(Entity owner, int kind = Plain)
    {
        owner.Smb().HasBall = false;
        Qc.Punch(owner, -1f);
        Qc.FireSound(owner, "zombie/z_shot1.wav");
        Axes v = Qc.View(owner);
        Vector3 velocity = v.F * (kind == Sprint ? 1150f : 850f) + v.U * 200f + v.R * (Qc.Crandom() * 10f) + v.U * (Qc.Crandom() * 10f);
        Entity ball = QuakeProjectileManager.Launch(new Shot(owner, QuakeWeaponId.Ball, owner.Origin, velocity)
        {
            ClassName = BallClass, Model = "progs/ball_db.mdl", Move = MoveType.Bounce, HalfSize = 5f, Spin = new Vector3(300f), Life = 10f,
            Touch = Touched,
        });
        ball.Smb().Cnt = kind;
        ball.Smb().Charmer = owner; // who gets the credit after the ball has bounced
        return ball;
    }

    private static void Touched(Entity ball, Entity other)
    {
        SmbState b = ball.Smb();
        int bounces = ++ball.Count;
        if (bounces > 1) ball.Owner = null;
        bool being = other.TakeDamage == DamageMode.Aim || Qc.IsPlayer(other) || Qc.IsMonster(other);
        if (!being || !Qc.IsAlive(other)) { Qc.HitSound(ball, "dodgeball/bounce_db.wav"); return; }
        SmbState o = other.Smb();
        int kind = (int)b.Cnt;
        if (ball.OnGround || bounces > 1 && ball.Velocity.Length() < 100f)
        {
            if (Qc.IsPlayer(other) && !o.HasBall) Catch(ball, other);
            return;
        }
        if (Qc.Time < o.CatchingUntil && Vector3.Dot(QMath.Normalize(ball.Origin - other.Origin), Qc.View(other).F) > 0.3f)
        {
            // Catching a hard throw still stings.
            float sting = kind != Plain && bounces == 1 ? DamageOf(kind) * 0.1f : 0f;
            Entity? from = ball.Owner;
            Catch(ball, other);
            if (sting > 0f) Qc.Damage(other, null, from, sting, Qc.DeathTypeOf(QuakeWeaponId.Ball));
            return;
        }
        if (Qc.Time < o.DeflectingUntil) { Qc.HitSound(ball, "dodgeball/bounce_db.wav"); return; }
        if (bounces != 1 || Qc.Time < b.Delay || !Qc.ValidTarget(other, ball.Owner)) { Qc.HitSound(ball, "dodgeball/bounce_db.wav"); return; }
        b.Delay = Qc.Time + 0.5f;
        float damage = DamageOf(kind);
        if (Qc.Random() < kind switch { Strong => 0.15f, Sprint => 0.1f, Super => 0.25f, _ => 0.05f })
        {
            damage *= 3f;
            if (Qc.IsPlayer(ball.Owner)) VortexArena.Common.Gameplay.MapMover.Centerprint(ball.Owner, "Critical!!");
        }
        if (kind != Plain)
        {
            if (ball.Origin.Z >= other.Origin.Z + other.Maxs.Z * 0.7f) damage *= 2f;
            if (other.MoveType is MoveType.Walk or MoveType.Step)
            {
                other.Velocity += QMath.Normalize(ball.Velocity) * 1500f;
                Qc.LeaveGround(other);
            }
        }
        Qc.HitSound(other, Qc.Pick("dodgeball/hit{0}_db.wav", 2));
        QuakeProjectileManager.HitDirect(ball, other, damage);
    }

    private static float DamageOf(int kind) => kind switch
    {
        Strong => 80f + 20f * Qc.Random(), Sprint => 40f + 35f * Qc.Random(), Super => 100f + 50f * Qc.Random(), _ => 20f + 30f * Qc.Random(),
    };

    private static void Catch(Entity ball, Entity player)
    {
        player.Smb().HasBall = true;
        player.Smb().CatchingUntil = 0f;
        Qc.HitSound(player, "dodgeball/catch_db.wav");
        ball.Smb().IsProjectile = false;
        Qc.RemoveAfter(ball, 0f);
    }
}

/// <summary>cannon.qc: a cannon to climb into. Its passenger flies far, and crushes what they land on.</summary>
public sealed class Cannon : QuakeWeaponBase
{
    public const string PlacedClass = "cannon";
    public const float LaunchSpeed = 2000f, CrushSpeed = 1000f;

    public Cannon() : base(QuakeWeaponId.Cannon)
    {
        Damage = 2000f;
        Refire = 1.5f;
        Speed = LaunchSpeed;
        FireSound = "weapons/sword_swing.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Deployed.Drop(c.Actor, Id, PlacedClass, "progs/cannon.mdl", 200f, 20f, static e =>
        {
            Qc.SoundAt(e.Origin, "misc/clang.wav");
            Place(e, 20f);
        });
        Deployed.Spend(c);
    }

    /// <summary>Makes an entity a working cannon. Map cannons use an endless life.</summary>
    public static void Place(Entity cannon, float life)
    {
        SmbState s = cannon.Smb();
        s.Delay = Qc.Time + 0.5f;
        if (s.Dmg == 0f) s.Dmg = 2000f;
        if (s.Speed == 0f) s.Speed = LaunchSpeed;
        s.Wait = life > 0f ? Qc.Time + life : float.PositiveInfinity;
        s.CanDrag = true;
        s.Weapon = QuakeWeaponId.Cannon;
        cannon.Solid = Solid.Trigger;
        Api.Entities.SetSize(cannon, new Vector3(-16f), new Vector3(16f, 16f, 32f));
        cannon.Touch = Enter;
        Qc.ThinkIn(cannon, 0.01f, Aim);
    }

    private static void Enter(Entity cannon, Entity player)
    {
        SmbState s = cannon.Smb(), p = player.Smb();
        if (!Qc.IsPlayer(player) || !Qc.IsAlive(player) || p.Cannon is not null || cannon.Enemy is not null) return;
        if (cannon.Owner is { } owner && owner != player && !SmbRules.Coop) return;
        if (p.Cannonball || Qc.Time < s.Delay) return;
        Qc.HitSound(cannon, "plats/quake_medplat2.wav");
        s.Delay = Qc.Time + 0.25f;
        cannon.Enemy = player;
        p.Cannon = cannon;
        player.Velocity = Vector3.Zero;
        player.Alpha = -1f;
        Api.Entities.SetOrigin(player, cannon.Origin + new Vector3(0f, 0f, 8f));
    }

    private static void Aim(Entity cannon)
    {
        SmbState s = cannon.Smb();
        Entity? player = cannon.Enemy;
        if (player is not null && (player.IsFreed || !Qc.IsAlive(player) || player.Smb().Cannon != cannon))
        {
            Leave(cannon, player);
            player = null;
        }
        if (player is null)
        {
            if (Qc.Time >= s.Wait)
            {
                Qc.Explosion(cannon.Origin + new Vector3(0f, 0f, 16f));
                Qc.Remove(cannon);
                return;
            }
        }
        else
        {
            s.Wait += Qc.FrameTime;
            Vector3 view = Qc.ViewAngles(player);
            cannon.Angles = new Vector3(0f, view.Y, 0f);
            player.Velocity = Vector3.Zero;
            Api.Entities.SetOrigin(player, cannon.Origin + new Vector3(0f, 0f, 8f));
            WeaponContext hand = QuakeWeaponRegistry.Context(player, 0);
            if (hand.Ready && Qc.Time >= s.Delay && PlayerKeys.Attack(player)) Launch(cannon, player, hand);
        }
        Qc.ThinkIn(cannon, 0.001f, Aim);
    }

    internal static void Launch(Entity cannon, Entity player, WeaponContext hand)
    {
        SmbState s = cannon.Smb();
        Axes v = Axes.From(Qc.ViewAngles(player));
        Leave(cannon, player);
        s.Delay = Qc.Time + 1f;
        hand.AttackFinished = Qc.Time + 1.1f;
        Api.Entities.SetOrigin(player, cannon.Origin + new Vector3(0f, 0f, 16f));
        player.Velocity = v.F * s.Speed + Vector3.UnitZ;
        player.Smb().Cannonball = true;
        Qc.LeaveGround(player);
        Qc.Explosion(cannon.Origin + v.F * 64f + new Vector3(0f, 0f, 24f));
    }

    private static void Leave(Entity cannon, Entity player)
    {
        cannon.Enemy = null;
        if (player.IsFreed) return;
        player.Alpha = 1f;
        if (player.Smb().Cannon == cannon) player.Smb().Cannon = null;
    }

    /// <summary>
    /// A flying passenger flattens whoever they meet at more than 1000 units a second. Run every tick for each player.
    /// </summary>
    public static void Fly(Entity player)
    {
        SmbState s = player.Smb();
        if (!s.Cannonball) return;
        if (!Qc.IsAlive(player) || player.OnGround) { s.Cannonball = false; return; }
        if (player.Velocity.Length() < CrushSpeed) return;
        Vector3 ahead = player.Velocity * Qc.FrameTime;
        List<Entity> near = [];
        Api.Entities.FindInBox(Vector3.Min(player.AbsMin, player.AbsMin + ahead) - Vector3.One, Vector3.Max(player.AbsMax, player.AbsMax + ahead) + Vector3.One, near);
        foreach (Entity it in near)
            if (it != player && Qc.Damageable(it) && !Qc.IsPlayer(it) && !it.Smb().IsProjectile)
                Qc.Damage(it, player, player, 2000f, "cannonball");
    }
}

/// <summary>gravitygun.qc: picks things up and throws them.</summary>
public sealed class GravityGun : QuakeWeaponBase
{
    public const float GrabRange = 250f, DropRange = 500f;

    private sealed class Hold
    {
        public required MoveType Move;
        public required float Gravity;
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Entity, Hold> Holds = new();

    public GravityGun() : base(QuakeWeaponId.GravityGun) => Refire = 0.2f;

    /// <summary>Items lying around, explosive boxes, ordinary monsters and deployed gadgets.</summary>
    public static bool Draggable(Entity e, Entity player)
    {
        if (e.IsFreed || e == player || !string.IsNullOrEmpty(e.TargetName)) return false;
        SmbState s = e.Smb();
        if (s.CanDrag) return e.ClassName != "item_backpack" || e.Owner is null || e.Owner == player;
        if (e.ClassName is "misc_explobox" or "misc_explobox2") return true;
        return Qc.IsMonster(e) && Qc.IsAlive(e)
            && (s.Traits & (TargetTraits.Boss | TargetTraits.Stationary | TargetTraits.Decoy)) == 0;
    }

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        Entity actor = c.Actor;
        Entity? held = actor.Smb().Dragging;
        if (held is not null)
        {
            if (!fire || !Qc.IsAlive(actor) || held.IsFreed || held.Smb().DraggedBy != actor || !Pull(c, held))
            {
                Release(actor);
                c.AttackFinished = Qc.Time + Refire;
            }
            return;
        }
        if (fire && c.Ready && actor.Smb().Cannon is null && actor.Smb().BodyDouble is null) Grab(c);
    }

    protected internal override void Lowered(WeaponContext c) => Release(c.Actor);

    private static void Grab(WeaponContext c)
    {
        Entity actor = c.Actor;
        Axes v = c.View;
        Vector3 end = Qc.Trace(c.Eye, c.Eye + v.F * GrabRange, actor).EndPos;
        Entity? best = null;
        float nearest = float.MaxValue;
        // Items are not solid, so look along the line instead of only at what stops it.
        foreach (Entity it in Qc.InRadius(c.Eye, GrabRange))
        {
            if (!Draggable(it, actor)) continue;
            float along = Vector3.Dot(Qc.Center(it) - c.Eye, v.F);
            if (along <= 0f || along > (end - c.Eye).Length() + 32f || along >= nearest) continue;
            Vector3 point = c.Eye + v.F * along;
            if (Vector3.Clamp(point, it.AbsMin - new Vector3(8f), it.AbsMax + new Vector3(8f)) != point) continue;
            best = it;
            nearest = along;
        }
        if (best is null) return;
        SmbState b = best.Smb();
        if (b.DraggedBy is { } thief) Release(thief);
        Holds.AddOrUpdate(best, new Hold { Move = best.MoveType, Gravity = best.Gravity });
        best.MoveType = Qc.IsMonster(best) ? best.MoveType : MoveType.Fly;
        best.Gravity = 0.00001f;
        Qc.LeaveGround(best);
        b.DraggedBy = actor;
        actor.Smb().Dragging = best;
        c.Charge = nearest;
        c.Time1 = c.Time1 > 0f ? c.Time1 : 64f; // how fast the mouse wheel moves the object
        Qc.FireSound(actor, "weapons/grav_grab.wav");
    }

    private static bool Pull(WeaponContext c, Entity held)
    {
        Entity actor = c.Actor;
        Vector3 center = Qc.Center(held);
        if ((center - c.Eye).Length() > DropRange) return false;
        Axes v = c.View;
        float dt = MathF.Max(Qc.FrameTime, 0.001f), share = MathF.Min(1f, dt * 10f);
        Vector3 goal = (c.Eye + v.F * c.Charge - center) / dt;
        held.Velocity = Vector3.Lerp(held.Velocity, goal, share);
        Qc.LeaveGround(held);
        held.Angles.Y += (Qc.ViewAngles(actor).Y - held.Angles.Y) * share;
        if (Qc.Time >= c.Time2)
        {
            c.Time2 = Qc.Time + 0.05f;
            Qc.Lightning(c.ShotOrigin(v) + v.F * 32f + v.R * 12f, center);
        }
        return true;
    }

    public static void Release(Entity actor)
    {
        SmbState s = actor.Smb();
        if (s.Dragging is not { } held) return;
        s.Dragging = null;
        if (held.IsFreed) return;
        held.Smb().DraggedBy = null;
        if (Holds.TryGetValue(held, out Hold? hold))
        {
            held.MoveType = hold.Move;
            held.Gravity = hold.Gravity;
            Holds.Remove(held);
        }
        if (held.ClassName is "misc_explobox" or "misc_explobox2" || held.Smb().CanDrag && held.MoveType == MoveType.None) held.MoveType = MoveType.Toss;
        bool flies = held.MoveType is MoveType.Toss or MoveType.Walk or MoveType.Step or MoveType.FlyMissile or MoveType.Bounce or MoveType.BounceMissile;
        if (!flies || (held.Flags & EntFlags.Item) != 0 && held.Velocity.Length() < 32f) held.Velocity = Vector3.Zero;
        Qc.FireSound(actor, "weapons/grav_throw.wav");
    }

    /// <summary>
    /// The keys that push and pull the held object: next and previous weapon move it, the number keys set the step.
    /// Returns whether the key was used, so that it does not also change the weapon.
    /// </summary>
    public static bool MoveHeld(Entity player, int impulse)
    {
        if (player.Smb() is not { Dragging: not null, Selected: QuakeWeaponId.GravityGun }) return false;
        WeaponContext c = QuakeWeaponRegistry.Context(player, 0);
        switch (impulse)
        {
            case 10: c.Charge += c.Time1; break;
            case 12: c.Charge -= c.Time1; break;
            case >= 1 and <= 9: c.Time1 = 1 << impulse - 1; break;
            case 14: c.Time1 = 512f; break;
            default: return false;
        }
        c.Charge = Math.Clamp(c.Charge, 32f, DropRange - 32f);
        return true;
    }
}

/// <summary>light_disc.qc: discs that bounce off walls and come back. Five in the air at most.</summary>
public sealed class LightDisc : QuakeWeaponBase
{
    public const int Most = 5;
    public const string DiscClass = "disc";

    public LightDisc() : base(QuakeWeaponId.LightDisc)
    {
        Damage = 40f;
        Refire = 0.3f;
        Speed = 700f;
    }

    public static int InFlight(Entity owner) => QuakeProjectileManager.Live.Count(d => d.ClassName == DiscClass && d.Owner == owner);

    public override bool HasAmmo(WeaponContext c) => true;

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        if (!fire || !c.Ready || InFlight(c.Actor) >= Most) return;
        c.Prepare(Refire);
        Qc.FireSound(c.Actor, "weapons/disc_throw.wav");
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v);
        float back = Qc.Time + 1f;
        Entity disc = QuakeProjectileManager.Launch(new Shot(c.Actor, Id, org, Qc.Aim(c.Actor, v, org, Speed) * Speed)
        {
            ClassName = DiscClass, Model = "progs/light_disc.mdl", Move = MoveType.BounceMissile, Damage = Damage, Life = 8f,
            Touch = (p, other) =>
            {
                SmbState s = p.Smb();
                if (Qc.Damageable(other))
                {
                    if (Qc.Time < s.Delay) return;
                    s.Delay = Qc.Time + 0.1f;
                    QuakeProjectileManager.HitDirect(p, other, Damage);
                    back = Qc.Time;
                }
                else if (Qc.Time >= s.Cnt)
                {
                    s.Cnt = Qc.Time + 0.1f;
                    Qc.HitSound(p, "weapons/disc_bounce.wav");
                    Qc.Effect(QuakeEffectId.LightDiscBounce, p.Origin);
                }
            },
        });
        disc.BounceFactor = 1f;
        QuakeProjectileManager.Every(disc, 0.001f, p =>
        {
            if (p.Owner is not { } owner || !Qc.IsAlive(owner)) { Qc.Remove(p); return; }
            if (Qc.Time < back) return;
            Vector3 home = owner.Origin + new Vector3(0f, 0f, 10f) - p.Origin;
            if (home.Length() <= 24f)
            {
                Qc.HitSound(owner, "weapons/disc_catch.wav");
                Qc.Remove(p);
                return;
            }
            p.MoveType = MoveType.Noclip;
            p.Velocity = QMath.Normalize(home) * Speed;
        }, null, 0.001f);
    }
}

/// <summary>nuke.qc: drop it and run. Seven seconds later everything nearby burns for three and a half seconds.</summary>
public sealed class Nuke : QuakeWeaponBase
{
    public const string PlacedClass = "nuke";
    public const float Fuse = 7f, BlastTime = 3.5f;

    public Nuke() : base(QuakeWeaponId.Nuke)
    {
        Damage = 250f;
        Refire = 1.5f;
        FireSound = "weapons/sword_swing.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Deployed.Drop(c.Actor, Id, PlacedClass, "progs/nuke.mdl", 200f, 20f, e =>
        {
            Qc.HitSound(e, "enviro/physics/axemet1.wav");
            e.Smb().CanDrag = true;
            Qc.ThinkIn(e, Fuse, Detonate);
        });
        Deployed.Spend(c);
    }

    private void Detonate(Entity bomb)
    {
        Entity blast = Qc.Spawn("nuke_explosion", bomb.Origin, bomb.Owner);
        blast.Smb().DeathType = bomb.Smb().DeathType;
        blast.Smb().Scale = 0f;
        Qc.SoundAt(bomb.Origin, "weapons/r_exp3.wav");
        Qc.Effect(QuakeEffectId.NukeExplode, bomb.Origin);
        Qc.Remove(bomb);
        float until = Qc.Time + BlastTime, hurt = 0f, rumble = 0f;
        void Tick(Entity self)
        {
            if (Qc.Time >= until) { Qc.Remove(self); return; }
            SmbState s = self.Smb();
            s.Scale += 0.1f;
            if (Qc.Time >= rumble)
            {
                rumble = Qc.Time + 1f;
                Qc.HitSound(self, "equake/rumble.wav");
            }
            if (Qc.Time >= hurt)
            {
                hurt = Qc.Time + 0.25f;
                Qc.RadiusDamage(self, self.Owner, Damage * s.Scale, s.DeathType);
            }
            Qc.ThinkIn(self, 0.1f, Tick);
        }
        Tick(blast);
    }
}

/// <summary>plane.qc: a paper plane. It goes where it likes.</summary>
public sealed class PaperPlane : QuakeWeaponBase
{
    public PaperPlane() : base(QuakeWeaponId.Plane)
    {
        Damage = 30f;
        Refire = 2f;
        Speed = 500f;
    }

    protected override void Fire(WeaponContext c)
    {
        Entity actor = c.Actor;
        Qc.FireSound(actor, Qc.Pick("weapons/momwoosh{0}.wav", 4));
        c.After(0.8f, () => Qc.Sound(actor, SoundChannel.WeaponAuto, "weapons/paperfolding1.wav"));
        Axes v = c.View;
        Vector3 org = c.ShotOrigin(v) - new Vector3(0f, 0f, 16f);
        Entity plane = QuakeProjectileManager.Launch(new Shot(actor, Id, org, Qc.Aim(actor, v, org, Speed) * Speed)
        {
            ClassName = "paper_plane", Model = "progs/paperplane.mdl", Damage = Damage, Life = 30f,
            Touch = static (p, other) =>
            {
                if (Qc.Damageable(other)) QuakeProjectileManager.HitDirect(p, other, p.Smb().Dmg);
                p.Touch = null;
                p.Smb().IsProjectile = false;
                p.Solid = Solid.Trigger;
                p.DpHitContentsMask = Qc.ContentsSolid;
                p.MoveType = MoveType.Toss;
                p.Velocity = new Vector3(-100f + 20f * Qc.Random(), -100f + 20f * Qc.Random(), -100f);
                p.AVelocity = new Vector3(300f);
                Qc.RemoveAfter(p, 30f);
            },
        });
        QuakeProjectileManager.Every(plane, 0.1f, p =>
        {
            Axes a = Axes.From(new Vector3(-p.Angles.X, p.Angles.Y, 0f));
            p.Velocity += a.R * (Qc.Crandom() * 60f) + a.U * (Qc.Crandom() * 60f);
            p.Angles = QMath.VecToAngles(p.Velocity);
        });
    }
}

/// <summary>portalgun.qc: one portal per button. What goes in at one comes out at the other, a little faster.</summary>
public sealed class PortalGun : QuakeWeaponBase
{
    public const string PortalClass = "quake_portal";
    public const float PortalLife = 120f;

    public PortalGun() : base(QuakeWeaponId.PortalGun) => Refire = 0.8f;

    /// <summary>The player's portal of one colour (1 or 2), if it is open.</summary>
    public static Entity? Portal(Entity owner, int number)
        => Api.Entities.FindByClass(PortalClass).FirstOrDefault(p => !p.IsFreed && p.Owner == owner && p.Count == number);

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        if (fire && Qc.Time >= c.Time1) { c.Time1 = Qc.Time + Refire; Open(c, 1); }
        if (alt && Qc.Time >= c.Time2) { c.Time2 = Qc.Time + Refire; Open(c, 2); }
    }

    private static void Open(WeaponContext c, int number)
    {
        Entity actor = c.Actor;
        Qc.FireSound(actor, "portal/fire.wav");
        if (Portal(actor, number) is { } old) Close(old);
        TraceResult t = Qc.Trace(c.Eye, c.Eye + c.View.F * 100000f, actor, MoveFilter.NoMonsters);
        bool wall = Qc.Hit(t) && !t.StartSolid && (t.Ent is null || t.Ent.Solid == Solid.Bsp && t.Ent.MoveType is MoveType.None && t.Ent.Velocity == Vector3.Zero);
        if (!wall || Qc.InSky(t.EndPos - t.PlaneNormal * 2f) || Qc.InSky(t.EndPos + t.PlaneNormal * 2f))
        {
            Qc.SoundAt(t.EndPos, "portal/close.wav");
            Teleported(t.EndPos);
            return;
        }
        Entity portal = Qc.Spawn(PortalClass, t.EndPos + t.PlaneNormal, actor);
        portal.Count = number;
        portal.Solid = Solid.Trigger;
        portal.Angles = QMath.VecToAngles(t.PlaneNormal);
        portal.Smb().Pos1 = t.PlaneNormal;
        Api.Entities.SetModel(portal, $"progs/portal{number}.bsp");
        // As wide as a door, flat along the wall's normal.
        Vector3 n = Vector3.Abs(t.PlaneNormal);
        Vector3 half = new(32f - 28f * n.X, 32f - 28f * n.Y, 48f - 44f * n.Z);
        Api.Entities.SetSize(portal, -half, half);
        portal.Touch = Enter;
        Qc.ThinkIn(portal, PortalLife, Close);
    }

    private static void Teleported(Vector3 org) => EffectEmitter.EmitByEffectInfoName("TE_TELEPORT", org, Vector3.Zero, 1);

    private static void Close(Entity portal)
    {
        Qc.SoundAt(portal.Origin, "portal/close.wav");
        Teleported(portal.Origin);
        Qc.Remove(portal);
    }

    private static void Enter(Entity portal, Entity other)
    {
        if (portal.Owner is not { } owner || Portal(owner, 3 - portal.Count) is not { } exit) return;
        if (!Qc.Damageable(other) || other.Solid == Solid.Bsp || other.Maxs.X - other.Mins.X > 32f) return;
        if ((other.Smb().Traits & (TargetTraits.Boss | TargetTraits.Stationary)) != 0) return;
        SmbState p = portal.Smb(), x = exit.Smb();
        if (Qc.Time < p.Delay) return;
        p.Delay = x.Delay = Qc.Time + 0.2f;
        Vector3 normal = x.Pos1;
        float speed = other.Velocity.Length();
        Teleported(other.Origin);
        Qc.SoundAt(portal.Origin, "portal/use.wav");
        Api.Entities.SetOrigin(other, exit.Origin + normal * 48f);
        other.Velocity = normal * ((speed + 120f) * 0.9f);
        if (MathF.Abs(normal.Z) < 0.9f)
        {
            float yaw = MathF.Atan2(normal.Y, normal.X) * 180f / MathF.PI;
            other.Angles = new Vector3(0f, yaw, 0f);
            if (Qc.IsPlayer(other)) other.ViewAngles = new Vector3(other.ViewAngles.X, yaw, 0f);
        }
        other.TeleportTime = Qc.Time + 0.7f;
        Qc.LeaveGround(other);
        Teleported(other.Origin);
        Qc.SoundAt(exit.Origin, "portal/use.wav");
        Qc.ThinkIn(portal, PortalLife, Close);
        Qc.ThinkIn(exit, PortalLife, Close);
    }
}

/// <summary>star.qc: Kirby. Inhale enemies, then spit them out as a star or swallow them for health and their power.</summary>
public sealed class Star : QuakeWeaponBase
{
    /// <summary>
    /// The powers Kirby copies, by monster class name. In the Quake mod each lives in the monster's own source file, so the
    /// monster module fills this in: it is called every tick with whether the attack button is held. A monster without an
    /// entry gives health only.
    /// </summary>
    public static Dictionary<string, Action<WeaponContext, bool>> Abilities { get; } = [];

    /// <summary>
    /// The name <see cref="Abilities"/> has for what was eaten. Monsters of a wave or an egg do not have the class name of a
    /// map entity, so the monster module sets this as well.
    /// </summary>
    public static Func<Entity, string> PowerOf { get; set; } = static eaten => eaten.ClassName;

    /// <summary>Chance, as in <c>sv_quake_kirby_eatprojectiles</c>, that a shot escapes being swallowed; 0 = never eats shots.</summary>
    public static float EatProjectiles { get; set; }

    public Star() : base(QuakeWeaponId.Star)
    {
        Damage = 50f;
        Refire = 0.5f;
        Reach = 110f;
        Speed = 1500f;
    }

    protected internal override void Lowered(WeaponContext c) => ClearTwister(c.Actor);

    protected internal override void Think(WeaponContext c, bool fire, bool alt)
    {
        Entity actor = c.Actor;
        KirbyState k = actor.Smb().Kirby;
        if (k.Twister is not null)
        {
            // Keeps inhaling, even with a full mouth, until the button is let go.
            if (fire && !k.Flying)
            {
                if (!c.Ready) return;
                c.AttackFinished = Qc.Time + 0.2f;
                Inhale(c, k);
                return;
            }
            ClearTwister(actor);
            c.AttackFinished = Qc.Time + 0.5f;
        }
        if (alt && Qc.Time >= c.Time2) Second(c, k);
        else if (!alt) k.Discard = 0f;
        if (k.Ability.Length != 0 && Abilities.TryGetValue(k.Ability, out Action<WeaponContext, bool>? ability)) { ability(c, fire); return; }
        if (!fire || !c.Ready) return;
        if (k.Flying) { Exhale(c); c.Prepare(0.2f); k.Flying = false; }
        else if (k.Full)
        {
            Spit(c, k);
            c.Prepare(Refire);
        }
        else
        {
            Inhale(c, k);
            c.Prepare(0.2f);
        }
    }

    private void Inhale(WeaponContext c, KirbyState k)
    {
        Entity actor = c.Actor;
        if (k.Twister is null)
        {
            Entity twister = Qc.Spawn("star_twister", actor.Origin + new Vector3(0f, 0f, 8f), actor);
            Api.Entities.SetModel(twister, "progs/twister.mdl");
            twister.Alpha = 0.5f;
            k.Twister = twister;
            FollowOwner(twister);
        }
        Qc.FireSound(actor, "player_kirby/inhale.wav");
        Vector3 center = Qc.IsPlayer(actor) ? c.Eye : Qc.Center(actor);
        foreach (Entity it in Qc.InRadius(center + c.View.F * 100f, Reach))
        {
            if (it == actor || it == k.Twister || it.IsFreed) continue;
            SmbState s = it.Smb();
            if (!s.IsProjectile) { if (!Qc.Damageable(it) || Qc.Health(it) < 1f || !Qc.ValidTarget(it, actor)) continue; }
            else if (it.ClassName is not ("cat" or "thornball"))
            {
                if (EatProjectiles <= 0f || s.Delay > Qc.Time || it.Owner == actor || it.Owner is { } shooter && !Qc.ValidTarget(shooter, actor)) continue;
                if (Qc.Random() < EatProjectiles) { s.Delay = Qc.Time + 0.5f; continue; }
            }
            bool boss = (s.Traits & TargetTraits.Boss) != 0;
            if (!s.IsProjectile && !boss && (s.Traits & TargetTraits.Stationary) == 0 && it.Solid != Solid.Bsp)
            {
                float push = 100f / MathF.Max(1f, (it.Maxs - it.Mins).Length());
                Vector3 pull = QMath.Normalize(actor.Origin - it.Origin) * (100f * push);
                it.Velocity = new Vector3(pull.X, pull.Y, it.OnGround ? 25f * push : it.Velocity.Z);
                Qc.LeaveGround(it);
            }
            float limit = Qc.IsPlayer(it) ? 50f : it.ClassName == "monster_eow_part" ? 20f : 90f;
            if (!s.IsProjectile && Qc.Health(it) > limit)
            {
                Qc.Damage(it, actor, actor, 3f, DeathType);
                continue;
            }
            Vector3 theirs = Vector3.Clamp(center, it.AbsMin, it.AbsMax), mine = Vector3.Clamp(theirs, actor.AbsMin, actor.AbsMax);
            if (!boss && (theirs - mine).Length() > 32f) continue;
            if (!s.IsProjectile) k.Swallowed = Qc.IsPlayer(it) ? RandomPower() : PowerOf(it);
            k.Consumed += boss ? 5 : 1;
            k.Full = true;
            Qc.Sound(actor, SoundChannel.WeaponAuto, "player_kirby/eat.wav", 1f, 1f, false, Math.Clamp(0.5f + 0.1f * k.Consumed, 0.5f, 1.5f));
            if (s.IsProjectile)
            {
                it.Touch = null;
                it.Solid = Solid.Not;
                Qc.Remove(it);
            }
            else Qc.Damage(it, actor, actor, Qc.Health(it) + 1000f, "swallow");
        }
    }

    private static string RandomPower() => Abilities.Count == 0 ? "" : Abilities.Keys.ElementAt(Qc.RandomInt(Abilities.Count));

    private static void FollowOwner(Entity twister)
    {
        if (twister.Owner is not { } owner || !Qc.IsAlive(owner) || owner.Smb().Kirby.Twister != twister) { Qc.Remove(twister); return; }
        Api.Entities.SetOrigin(twister, owner.Origin + new Vector3(0f, 0f, 8f));
        twister.Angles = Qc.ViewAngles(owner) + new Vector3(-90f, 0f, 0f);
        Qc.ThinkIn(twister, 0.01f, FollowOwner);
    }

    private static void ClearTwister(Entity actor)
    {
        KirbyState k = actor.Smb().Kirby;
        if (k.Twister is { } twister) Qc.Remove(twister);
        k.Twister = null;
    }

    private void Spit(WeaponContext c, KirbyState k)
    {
        Entity actor = c.Actor;
        // The damage grows with every meal; in deathmatch only the size stays small.
        int eaten = k.Consumed;
        float damage = Damage * Math.Max(1, eaten);
        Vector3 dir = c.View.F;
        var shot = new Shot(actor, Id, c.Eye, dir * Speed)
        {
            ClassName = "star_spit", Look = QuakeProjectileId.StarSmall, Damage = damage, Life = 7f, Spin = new Vector3(-256f, 0f, 0f),
            Touch = static (p, other) =>
            {
                if (Qc.Damageable(other)) QuakeProjectileManager.HitDirect(p, other, p.Smb().Dmg);
                Burst(p);
            },
        };
        static void Ouch(Entity p, Entity _) => Qc.HitSound(p, "player_kirby/star_hit.wav");
        if (eaten >= 30)
        {
            Qc.Sound(actor, SoundChannel.PlayerAuto, "player_kirby/spit_large.wav", 1f, 0.1f, false, 0.5f);
            QuakeProjectileManager.Reaper(shot with { Look = QuakeProjectileId.StarMega, Velocity = dir * 300f, Move = MoveType.Noclip, Touch = null },
                768f, 0.5f, 120f, int.MaxValue, Ouch);
        }
        else if (eaten >= 6)
        {
            Qc.Sound(actor, SoundChannel.PlayerAuto, "player_kirby/spit_large.wav");
            QuakeProjectileManager.Reaper(shot with
            {
                Look = QuakeProjectileId.StarLarge, Velocity = dir * 600f,
                Touch = static (p, other) => { if (!Qc.Damageable(other) || other.Solid == Solid.Bsp) Burst(p); },
            }, 64f, 0.5f, 120f, int.MaxValue, Ouch);
        }
        else if (eaten >= 3)
        {
            Qc.Sound(actor, SoundChannel.PlayerAuto, "player_kirby/spit_medium.wav");
            QuakeProjectileManager.Launch(shot with { Look = QuakeProjectileId.StarMedium, Velocity = dir * 800f, HalfSize = 16f });
        }
        else
        {
            Qc.Sound(actor, SoundChannel.PlayerAuto, "player_kirby/spit.wav");
            QuakeProjectileManager.Launch(shot);
        }
        k.Consumed = 0;
        k.Full = false;
        k.Swallowed = "";
    }

    private static void Burst(Entity p)
    {
        Qc.SoundAt(p.Origin, "player_kirby/star_impact.wav");
        Qc.Effect(QuakeEffectId.TeExplosion, Qc.BetterLocation(p.Origin, 8f));
        Qc.Remove(p);
    }

    private void Exhale(WeaponContext c)
    {
        Entity actor = c.Actor;
        Vector3 forward = Axes.From(new Vector3(0f, Qc.ViewAngles(actor).Y, 0f)).F;
        Qc.Effect(QuakeEffectId.SmokeRing, actor.Origin + forward * 32f, forward * 256f);
        Qc.Sound(actor, SoundChannel.PlayerAuto, "player_kirby/exhale.wav");
        foreach (Entity it in Qc.InRadius(actor.Origin, 120f))
        {
            if (it == actor || !Qc.Damageable(it) || Qc.Health(it) <= 0f || !Qc.ValidTarget(it, actor)) continue;
            if (Vector3.Dot(QMath.Normalize(Qc.Center(it) - actor.Origin), forward) >= 0.3f) Qc.Damage(it, actor, actor, 20f, DeathType);
        }
    }

    private static void Second(WeaponContext c, KirbyState k)
    {
        Entity actor = c.Actor;
        if (k.Ability.Length != 0)
        {
            k.Discard += Qc.FrameTime * 0.7f;
            if (k.Discard < 1f) return;
            // Holding the button spits the power back into the mouth.
            Qc.Effect(QuakeEffectId.TeExplosion, actor.Origin);
            Qc.Sound(actor, SoundChannel.PlayerAuto, "player_kirby/ability_lost.wav");
            k.Swallowed = k.Ability;
            k.Ability = "";
            k.Discard = 0f;
            k.Consumed++;
            k.Full = true;
            c.AttackFinished = MathF.Max(c.AttackFinished, Qc.Time + 0.25f);
            c.Time2 = Qc.Time + 1f;
            return;
        }
        if (!c.Ready || !k.Full) { c.Time2 = Qc.Time + 0.1f; return; }
        Swallow(c, k);
    }

    private static void Swallow(WeaponContext c, KirbyState k)
    {
        Entity actor = c.Actor;
        Qc.Sound(actor, SoundChannel.PlayerAuto, "player_kirby/swallow.wav");
        if (k.Swallowed is "monster_goat" or "monster_goatling")
        {
            k.Consumed--;
            Qc.Sound(actor, SoundChannel.PlayerAuto, QuakeSounds.PathOf(QuakeSoundId.KirbyGoated));
            Qc.Damage(actor, actor, null, 20f, "generic");
            VortexArena.Common.Gameplay.MapMover.Centerprint(actor, "THOU SHALL NOT EAT THE HOLY ONE\n");
            if (!Qc.IsAlive(actor)) return;
        }
        else if (Abilities.ContainsKey(k.Swallowed))
        {
            k.Consumed--;
            k.Ability = k.Swallowed;
            Qc.Effect(QuakeEffectId.TeExplosion, actor.Origin);
            Qc.Sound(actor, SoundChannel.PlayerAuto, "player_kirby/ability.wav");
        }
        if (k.Consumed > 0 && Qc.Heal(actor, 5f * k.Consumed, true)) actor.Smb().HealthRotCheck = Qc.Time + 5f;
        k.Consumed = 0;
        k.Full = false;
        k.Swallowed = "";
        c.AttackFinished = MathF.Max(c.AttackFinished, Qc.Time + 0.25f);
        c.Time2 = Qc.Time + 0.25f;
    }
}

/// <summary>chimes.qc: hang it up. For five minutes it sends notes at whatever comes near.</summary>
public sealed class Chimes : QuakeWeaponBase
{
    public const string PlacedClass = "chimes";

    public Chimes() : base(QuakeWeaponId.Chimes)
    {
        Damage = 15f;
        Splash = 18f;
        Refire = 1.5f;
        Speed = 600f;
        Reach = 700f;
        FireSound = "weapons/sword_swing.wav";
    }

    protected override void Fire(WeaponContext c)
    {
        Deployed.Drop(c.Actor, Id, PlacedClass, "progs/chimes.mdl", 200f, 20f, e =>
        {
            // One set each.
            foreach (Entity old in Api.Entities.FindByClass(PlacedClass).ToArray())
                if (old != e && old.Owner == e.Owner) Shatter(old);
            e.Smb().CanDrag = true;
            e.Smb().Wait = Qc.Time + 300f;
            e.Smb().Delay = Qc.Time + 1f;
            e.Smb().Cnt = Qc.Time + 4f;
            Qc.ThinkIn(e, 0.1f, Ring);
        });
        Deployed.Spend(c);
    }

    private void Ring(Entity self)
    {
        SmbState s = self.Smb();
        if (Qc.Time >= s.Wait || self.Owner is not { IsFreed: false } owner) { Shatter(self); return; }
        Entity? prey = Qc.Time >= s.Delay ? Qc.NearbyTarget(self, owner, Reach) : null;
        if (prey is not null)
        {
            s.Delay = Qc.Time + 0.7f;
            Vector3 org = self.Origin + new Vector3(0f, 0f, self.Maxs.Z);
            Qc.HitSound(self, Qc.Pick("skullwiz/skull{0}.wav", 2), 0.7f);
            QuakeProjectileManager.Launch(new Shot(owner, Id, org, QMath.Normalize(Qc.Center(prey) - org) * Speed)
            {
                ClassName = "tubanote", Model = "progs/piano_musicnote_white.mdl", Solid = Solid.Corpse, Damage = Damage, Life = 3f,
                Expire = QuakeProjectileManager.CartoonBurst,
                Touch = (p, other) =>
                {
                    float direct = Damage * (1f + Qc.Random());
                    if (Qc.ResistsExplosions(other)) direct *= 0.5f;
                    if (Qc.Damageable(other)) QuakeProjectileManager.HitDirect(p, other, direct);
                    Qc.RadiusDamage(p, p.Owner, Splash, p.Smb().DeathType, other);
                    QuakeProjectileManager.CartoonBurst(p);
                },
            });
        }
        else if (Qc.Time >= s.Cnt && Qc.Random() < 0.2f)
        {
            s.Cnt = Qc.Time + 4f;
            Qc.HitSound(self, Qc.Pick("weapons/chimes_idle{0}.wav", 4));
        }
        Qc.ThinkIn(self, 0.1f, Ring);
    }

    private static void Shatter(Entity chimes)
    {
        Qc.SoundAt(chimes.Origin, "weapons/ice_shatter.wav");
        Qc.Remove(chimes);
    }
}
