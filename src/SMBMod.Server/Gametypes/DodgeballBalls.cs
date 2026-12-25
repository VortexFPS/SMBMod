using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;

namespace SMBMod.Server.Gametypes;

/// <summary><c>STAT(SPECIAL)</c>.</summary>
public enum SpecialBall : byte { None, Ice, Homing, Bomb, Fire, Roflcopter, Sentry }

/// <summary>How a plain ball was thrown (<c>cnt</c>).</summary>
public enum BallThrow : byte { Plain, Power, Sprint, PowerSprint }

/// <summary>
/// The balls of Dodgeball (common/dodgeball/balls.qc, sentry.qc). The Ball weapon throws and catches; a ball it throws is
/// taken over here, so that it returns to the field instead of disappearing.
/// </summary>
public sealed class DodgeballBalls(Dodgeball match, SmbQuakeMod mod)
{
    private const float ReturnAfterThrow = 10f, ReturnAfter = 20f, SentryLife = 10f;
    private static readonly Vector3 Spin = new(300f);

    /// <summary>A ball anyone can pick up and throw, however often.</summary>
    private sealed class PlainBall(Entity edict)
    {
        public Entity Edict { get; } = edict;
        public Entity? Thrower;
        public BallThrow Kind;
        public int Bounces;
        public float HurtAgainAt, ReturnAt;
    }

    private sealed class Copter(Entity edict, Entity owner, Entity propeller)
    {
        public Entity Edict { get; } = edict;
        public Entity Owner { get; } = owner;
        public Entity Propeller { get; } = propeller;
        public DodgeTeam Team;
        public float ExplodeAt, FlyAt, SpeakAt, NoiseAt;
        public bool Destroyed;
    }

    private sealed class SentryGun(Entity edict, Entity stand, Entity builder, DodgeTeam team)
    {
        public Entity Edict { get; } = edict;
        public Entity Stand { get; } = stand;
        public Entity Builder { get; } = builder;
        public DodgeTeam Team { get; } = team;
        public Entity? Enemy;
        public int Level, Kills, Barrel;
        public float Until, NextAt;
        public bool Destroyed;
    }

    private readonly List<(Vector3 Origin, Vector3 Angles)> _spots = [];
    private readonly List<PlainBall> _balls = [];
    private readonly Dictionary<Entity, SpecialBall> _held = new(ReferenceEqualityComparer.Instance);
    private readonly List<(SpecialBall Kind, float At)> _specials = [];
    private readonly List<float> _newBalls = [];
    private readonly List<Copter> _copters = [];
    private readonly List<(Entity Stand, Entity Builder, float At)> _building = [];
    private readonly List<SentryGun> _sentries = [];

    private static string DeathType => Qc.DeathTypeOf(QuakeWeaponId.Ball);

    /// <summary>The ordinary balls nobody holds.</summary>
    public IEnumerable<Entity> Loose => _balls.Where(static b => !b.Edict.IsFreed).Select(static b => b.Edict);
    public IEnumerable<Entity> Copters => _copters.Select(static c => c.Edict);
    public IEnumerable<Entity> Sentries => _sentries.Select(static s => s.Edict);

    public SpecialBall HeldSpecial(Entity player) => _held.GetValueOrDefault(player);

    public static string NameOf(SpecialBall kind) => kind switch
    {
        SpecialBall.Ice => "Ice Ball", SpecialBall.Homing => "Homing Ball", SpecialBall.Bomb => "Bomb Ball", SpecialBall.Fire => "Fire Ball",
        SpecialBall.Roflcopter => "Roflcopter", SpecialBall.Sentry => "Sentry Ball", _ => "Ball",
    };

    private static (string Model, int Skin) LookOf(SpecialBall kind) => kind switch
    {
        SpecialBall.Ice => ("progs/ball_db.mdl", 1), SpecialBall.Homing => ("progs/ball3_db.mdl", 0), SpecialBall.Bomb => ("progs/ball3_db.mdl", 1),
        SpecialBall.Fire => ("progs/ball3_db.mdl", 2), SpecialBall.Roflcopter => ("progs/ball_roflcopter_db.mdl", 0), SpecialBall.Sentry => ("progs/ball_spanner_db.mdl", 0),
        _ => ("progs/ball_db.mdl", 0),
    };

    internal bool SpawnSpot(MapEntitySpawnContext map)
    {
        _spots.Add((map.Origin, map.Angles));
        return true;
    }

    internal void StartMap(int balls)
    {
        for (int i = 0; i < balls; i++) _newBalls.Add(Qc.Time + 1f + Qc.Random());
        for (SpecialBall kind = SpecialBall.Ice; kind <= SpecialBall.Fire; kind++) _specials.Add((kind, Qc.Time + 20f + Qc.Random() * 10f));
        _specials.Add((SpecialBall.Roflcopter, Qc.Time + 60f));
        _specials.Add((SpecialBall.Sentry, Qc.Time + 60f));
    }

    internal void Update()
    {
        _newBalls.RemoveAll(at =>
        {
            if (Qc.Time < at) return false;
            AddBall();
            return true;
        });
        for (int i = 0; i < _specials.Count; i++)
        {
            (SpecialBall kind, float at) = _specials[i];
            if (Qc.Time < at) continue;
            float pause = kind >= SpecialBall.Roflcopter ? 60f : 30f;
            _specials[i] = (kind, Qc.Time + pause + Qc.Random() * pause);
            if (match.AnySpawn() is not { } origin) continue;
            mod.World.TeleportFog(origin);
            Offer(kind, origin + new Vector3(0f, 0f, 1f), Tossed(100f), 20f);
        }
        AdoptThrown();
        _balls.RemoveAll(static b => b.Edict.IsFreed);
        foreach (PlainBall ball in _balls)
            if (Qc.Time >= ball.ReturnAt) SendBack(ball);
        foreach (Copter copter in _copters.ToArray()) Fly(copter);
        Build();
        foreach (SentryGun gun in _sentries.ToArray()) Guard(gun);
    }

    // ----- plain balls -----

    private void AddBall()
    {
        if (_spots.Count == 0) return;
        PlainBall ball = Put(_spots[Qc.RandomInt(_spots.Count)].Origin + new Vector3(0f, 0f, 1f), Tossed(100f), null, BallThrow.Plain, ReturnAfter);
        mod.World.TeleportFog(ball.Edict.Origin);
    }

    private static Vector3 Tossed(float speed, float up = 300f) => new(Qc.Crandom() * speed, Qc.Crandom() * speed, up);

    private PlainBall Put(Vector3 origin, Vector3 velocity, Entity? thrower, BallThrow kind, float returnAfter)
    {
        Entity e = Body(Ball.BallClass, origin, velocity, kind is BallThrow.Power or BallThrow.PowerSprint ? "progs/ball2_db.mdl" : "progs/ball_db.mdl", 0, thrower);
        PlainBall ball = new(e) { Thrower = thrower, Kind = kind, ReturnAt = Qc.Time + returnAfter };
        e.Touch = (_, other) => Touched(ball, other);
        _balls.Add(ball);
        return ball;
    }

    private static Entity Body(string className, Vector3 origin, Vector3 velocity, string model, int skin, Entity? owner, MoveType move = MoveType.Bounce)
    {
        Entity e = Qc.Spawn(className, origin, owner);
        e.MoveType = move;
        e.Solid = Solid.BBox;
        e.Velocity = velocity;
        e.AVelocity = Spin;
        e.Angles = QMath.VecToAngles(velocity);
        Api.Entities.SetModel(e, model);
        e.Skin = skin;
        Api.Entities.SetSize(e, new Vector3(-5f), new Vector3(5f));
        return e;
    }

    /// <summary>What the Ball weapon threw since the last frame becomes one of ours.</summary>
    private void AdoptThrown()
    {
        foreach (Entity thrown in QuakeProjectileManager.Live.ToArray())
        {
            if (thrown.IsFreed || thrown.ClassName != Ball.BallClass || thrown.Smb().Charmer is not { } owner || !Qc.IsPlayer(owner)) continue;
            Vector3 origin = thrown.Origin, velocity = thrown.Velocity;
            BallThrow kind = (BallThrow)thrown.Smb().Cnt;
            thrown.Smb().IsProjectile = false;
            Qc.Remove(thrown);
            if (_held.Remove(owner, out SpecialBall special)) ThrowSpecial(owner, special, origin, velocity);
            else Put(origin, velocity, owner, kind, ReturnAfterThrow);
        }
    }

    internal void PowerThrow(Entity player, bool sprinting)
    {
        player.Smb().HasBall = false;
        Qc.Punch(player, -2f);
        Qc.FireSound(player, "dodgeball/powerthrow_db.wav");
        Axes v = Qc.View(player);
        Vector3 velocity = v.F * (sprinting ? 1750f : 1300f) + v.U * (200f + Qc.Crandom() * 10f) + v.R * (Qc.Crandom() * 10f);
        Put(player.Origin, velocity, player, sprinting ? BallThrow.PowerSprint : BallThrow.Power, ReturnAfterThrow);
    }

    /// <summary><c>DropBall</c>.</summary>
    internal void Drop(Entity player)
    {
        SmbState s = player.Smb();
        bool special = _held.Remove(player, out SpecialBall kind);
        if (!s.HasBall) return;
        s.HasBall = false;
        if (special) Offer(kind, player.Origin, Tossed(100f), 20f);
        else Put(player.Origin, Tossed(100f), null, BallThrow.Plain, ReturnAfterThrow);
    }

    /// <summary><c>trigger_teleportball</c>.</summary>
    internal void SendBack(Entity e)
    {
        if (_balls.Find(b => b.Edict == e) is { } ball) SendBack(ball);
    }

    private void SendBack(PlainBall ball)
    {
        ball.ReturnAt = Qc.Time + ReturnAfter;
        if (_spots.Count == 0) return;
        Entity e = ball.Edict;
        Api.Entities.SetModel(e, "progs/ball_db.mdl");
        Api.Entities.SetSize(e, new Vector3(-5f), new Vector3(5f));
        mod.World.TeleportFog(e.Origin);
        Api.Entities.SetOrigin(e, _spots[Qc.RandomInt(_spots.Count)].Origin + new Vector3(0f, 0f, 1f));
        mod.World.TeleportFog(e.Origin);
        Qc.LeaveGround(e);
        e.Velocity = Tossed(250f, 500f);
    }

    private void Touched(PlainBall ball, Entity other)
    {
        Entity e = ball.Edict;
        bool first = ++ball.Bounces == 1;
        Entity? thrower = ball.Thrower;
        if (!first) ball.Thrower = e.Owner = null;
        if (IsTarget(other))
        {
            SmbState s = other.Smb();
            bool player = Qc.IsPlayer(other), able = player && !IsFrozen(other);
            if (e.OnGround && able && !s.HasBall || able && Qc.Time < s.CatchingUntil && IsInFront(other, e))
            {
                if (!e.OnGround) CaughtInFlight(ball, other, thrower, first);
                s.HasBall = true;
                s.CatchingUntil = 0f;
                Qc.HitSound(other, "dodgeball/catch_db.wav");
                e.Touch = null;
                Qc.RemoveAfter(e, 0f);
                _balls.Remove(ball);
                return;
            }
            if (Qc.Time >= s.DeflectingUntil && first && Qc.Time >= ball.HurtAgainAt && thrower is not null && IsEnemy(thrower, other))
            {
                Hit(ball, other, thrower);
                return;
            }
        }
        Qc.HitSound(e, "dodgeball/bounce_db.wav");
        if (e.Velocity == Vector3.Zero) e.AVelocity = Vector3.Zero;
    }

    private void CaughtInFlight(PlainBall ball, Entity catcher, Entity? thrower, bool first)
    {
        if (!first || thrower is null) return;
        // A hard throw stings even when caught.
        if (ball.Kind is BallThrow.Power or BallThrow.PowerSprint) Qc.Damage(catcher, ball.Edict, thrower, RollDamage(ball.Kind).Damage * 0.1f, DeathType);
        if (Dodgeball.Classic && match.TeamOf(catcher) != match.TeamOf(thrower)) match.BringBack(match.TeamOf(catcher));
    }

    internal static (float Damage, float Critical) RollDamage(BallThrow kind) => Dodgeball.Classic ? (100f, -1f) : kind switch
    {
        BallThrow.Power => (80f + 20f * Qc.Random(), 0.15f), BallThrow.Sprint => (40f + 35f * Qc.Random(), 0.1f), BallThrow.PowerSprint => (100f + 50f * Qc.Random(), 0.25f),
        _ => (20f + 30f * Qc.Random(), 0.05f),
    };

    private void Hit(PlainBall ball, Entity target, Entity thrower)
    {
        Entity e = ball.Edict;
        ball.HurtAgainAt = Qc.Time + 0.5f;
        (float damage, float critical) = RollDamage(ball.Kind);
        if (Qc.Random() <= critical)
        {
            damage *= 3f;
            MapMover.Centerprint(thrower, "Critical!!");
            Qc.Explosion(e.Origin);
        }
        bool hard = ball.Kind is BallThrow.Power or BallThrow.PowerSprint, head = false;
        if (hard && Qc.IsPlayer(target))
        {
            Shove(target, e.Velocity);
            head = e.Origin.Z >= target.Origin.Z + target.Maxs.Z * 0.7f;
            if (head) damage *= 2f;
        }
        Qc.Blood(target, e.Origin, e.Velocity * 0.2f, damage);
        Qc.Damage(target, e, thrower, damage, DeathType);
        if (head && !Qc.IsAlive(target))
        {
            MapMover.Centerprint(thrower, "Head shot!");
            Qc.Sound(thrower, SoundChannel.Auto, "speech/headshot_db.wav");
        }
        Qc.HitSound(e, hard ? "dodgeball/hit2_db.wav" : "dodgeball/hit1_db.wav");
    }

    private static void Shove(Entity target, Vector3 direction)
    {
        Vector3 v = QMath.Normalize(direction) * 1500f;
        if (v.Z < 10f) v.Z += 300f;
        target.Velocity = v;
        Qc.LeaveGround(target);
    }

    private static bool IsTarget(Entity? e) => e is { IsFreed: false, TakeDamage: DamageMode.Aim } or Player && Qc.IsAlive(e!);

    private bool IsEnemy(Entity thrower, Entity other) => TeamOf(other) != match.TeamOf(thrower) && other != thrower;

    private DodgeTeam TeamOf(Entity e)
        => _sentries.Find(s => s.Edict == e)?.Team ?? _copters.Find(c => c.Edict == e)?.Team ?? match.TeamOf(e);

    private bool IsFrozen(Entity player) => mod.Game.Players.Find(player) is { } state && state.FrozenUntil > Qc.Time;

    private static bool IsInFront(Entity player, Entity e) => Vector3.Dot(QMath.Normalize(e.Origin - player.Origin), Qc.View(player).F) > 0.3f;

    // ----- special balls -----

    /// <summary><c>DropSpecialBall</c>: lies there for whoever wants it.</summary>
    internal Entity Offer(SpecialBall kind, Vector3 origin, Vector3 velocity, float life)
    {
        (string model, int skin) = LookOf(kind);
        Entity e = Body("dodgeball_special", origin, velocity, model, skin, null);
        e.Solid = Solid.Trigger;
        e.Touch = (ball, player) =>
        {
            if (!Qc.IsPlayer(player) || !Qc.IsAlive(player) || player.Smb().HasBall || IsFrozen(player)) return;
            mod.Game.CenterPrint((Player)player, $"You got the {NameOf(kind)}");
            Qc.Sound(player, SoundChannel.Item, "weapons/lock4.wav");
            player.Smb().HasBall = true;
            _held[player] = kind;
            ball.Touch = null;
            Qc.RemoveAfter(ball, 0f);
        };
        Qc.RemoveAfter(e, life);
        return e;
    }

    internal void ThrowSpecial(Entity owner, SpecialBall kind, Vector3 origin, Vector3 velocity)
    {
        if (kind == SpecialBall.Roflcopter) LaunchCopter(owner);
        else if (kind == SpecialBall.Sentry) PlaceStand(owner);
        else ThrowLive(owner, kind, origin, velocity);
    }

    private Entity ThrowLive(Entity owner, SpecialBall kind, Vector3 origin, Vector3 velocity)
    {
        (string model, int skin) = LookOf(kind);
        Entity e = Body("dodgeball_special", origin, velocity, model, skin, owner);
        Qc.RemoveAfter(e, 5f);
        switch (kind)
        {
            case SpecialBall.Ice: e.Touch = (ball, other) => IceTouched(ball, other, owner); break;
            case SpecialBall.Bomb:
                e.Touch = (ball, _) => Burst(ball, owner, 160f, null);
                break;
            case SpecialBall.Fire:
                e.Touch = (ball, other) =>
                {
                    if (Qc.Damageable(other))
                    {
                        Qc.Damage(other, ball, owner, 20f, DeathType);
                        if (IsEnemy(owner, other) && Qc.IsAlive(other)) StatusEffectManager.Apply(other, QuakeStatusEffectId.Burning, 3f);
                    }
                    Qc.HitSound(ball, "hknight/attack1.wav");
                    End(ball);
                };
                break;
            case SpecialBall.Homing:
                e.MoveType = MoveType.FlyMissile;
                e.Velocity = Qc.View(owner).F * 400f + new Vector3(0f, 0f, 250f);
                e.Touch = (ball, other) =>
                {
                    if (Qc.Damageable(other)) Qc.Damage(other, ball, owner, 50f, DeathType);
                    Burst(ball, owner, 50f, other);
                };
                float until = Qc.Time + 10f;
                Qc.ThinkIn(e, 0.2f, ball => Home(ball, owner, until));
                break;
        }
        return e;
    }

    private void IceTouched(Entity ball, Entity other, Entity owner)
    {
        if (Qc.Damageable(other))
        {
            if (IsEnemy(owner, other) && other is Player player && mod.Game.Players.Find(player) is { } state)
            {
                if (state.FrozenUntil <= Qc.Time) MapMover.Centerprint(player, "You are frozen!");
                state.FrozenUntil = Qc.Time + 3f;
                Drop(player);
            }
            Qc.Damage(other, ball, owner, 10f, DeathType);
        }
        Qc.HitSound(ball, "dodgeball/icehit_db.wav");
        End(ball);
    }

    private void Home(Entity ball, Entity owner, float until)
    {
        if (Qc.Time >= until)
        {
            Burst(ball, owner, 50f, null);
            return;
        }
        if (ball.Enemy is not { IsFreed: false } enemy || !Qc.IsAlive(enemy))
            ball.Enemy = PlayerRespawn.Living().Where(p => IsEnemy(owner, p) && !match.IsOut(p) && Sees(ball.Origin, p, ball)).MinBy(p => (p.Origin - ball.Origin).LengthSquared());
        else ball.Velocity = QMath.Normalize(enemy.Origin + new Vector3(0f, 0f, 10f) - ball.Origin) * 350f;
        Qc.ThinkIn(ball, 0.2f, b => Home(b, owner, until));
    }

    private static bool Sees(Vector3 from, Entity target, Entity ignore)
        => Api.Trace.Trace(from, Vector3.Zero, Vector3.Zero, Qc.Center(target), MoveFilter.NoMonsters, ignore).Fraction >= 1f;

    private static void Burst(Entity e, Entity owner, float damage, Entity? ignore)
    {
        e.Touch = null;
        Qc.RadiusDamage(e, owner, damage, DeathType, ignore);
        Qc.Explosion(e.Origin - 8f * QMath.Normalize(e.Velocity));
        End(e);
    }

    private static void End(Entity e)
    {
        e.Touch = null;
        e.Solid = Solid.Not;
        Qc.RemoveAfter(e, 0f);
    }

    // ----- the Roflcopter -----

    private void LaunchCopter(Entity owner)
    {
        Qc.FireSound(owner, "speech/coptergoes_db.wav");
        Entity e = Body("roflcopter", owner.Origin, new Vector3(0f, 0f, 100f), "progs/bigball_db.mdl", 0, owner, MoveType.Fly);
        e.Angles = new Vector3(0f, owner.Angles.Y, 0f);
        e.AVelocity = Vector3.Zero;
        Api.Entities.SetSize(e, new Vector3(-16f, -16f, -24f), new Vector3(16f, 16f, 11f));
        Entity propeller = Qc.Spawn("propeller", owner.Origin, e);
        propeller.Angles = e.Angles;
        Api.Entities.SetModel(propeller, "progs/prop_db.mdl");
        Api.Entities.SetSize(propeller, new Vector3(-32f, -32f, 0f), new Vector3(32f, 32f, 20f));
        float life = 5f + 2f * Qc.Random();
        Copter copter = new(e, owner, propeller) { Team = match.TeamOf(owner), ExplodeAt = Qc.Time + life, FlyAt = Qc.Time + 1f + Qc.Random(), SpeakAt = Qc.Time + life - 1.5f };
        MakeBreakable(e, 150f, () => copter.Destroyed = true);
        e.Touch = (_, other) => copter.Destroyed |= other.Solid == Solid.Bsp;
        _copters.Add(copter);
    }

    private void MakeBreakable(Entity e, float health, Action destroyed)
    {
        e.Health = e.MaxHealth = health;
        e.TakeDamage = DamageMode.Aim;
        MapMover.InstallEventDamage(e, (_, _, attacker, _, damage, _, _) =>
        {
            if (attacker is not null && TeamOf(e) == match.TeamOf(attacker)) return;
            e.Health -= damage;
            if (e.Health <= 0f) destroyed();
        });
    }

    private void Fly(Copter c)
    {
        Entity e = c.Edict;
        bool stopped = match.CountingDown;
        if (e.IsFreed || stopped || c.Destroyed || Qc.Time >= c.ExplodeAt)
        {
            _copters.Remove(c);
            if (!c.Propeller.IsFreed) Qc.Remove(c.Propeller);
            if (e.IsFreed) return;
            e.TakeDamage = DamageMode.No;
            Qc.RadiusDamage(e, c.Owner, 100f, DeathType);
            Qc.Explosion(e.Origin);
            if (!stopped) Scatter(c);
            End(e);
            return;
        }
        if (Qc.Time >= c.SpeakAt)
        {
            c.SpeakAt = float.PositiveInfinity;
            Qc.FireSound(e, "speech/takesome_db.wav");
        }
        if (Qc.Time >= c.NoiseAt)
        {
            c.NoiseAt = Qc.Time + 0.45f;
            Qc.Sound(e, SoundChannel.Voice, "speech/roflcopter_db.wav");
        }
        e.Velocity = Qc.Time < c.FlyAt ? new Vector3(0f, 0f, 100f) : QMath.Forward(e.Angles) * (Dodgeball.Classic ? 5f : 100f);
        Qc.LeaveGround(e);
        Api.Entities.SetOrigin(c.Propeller, e.Origin);
        Vector3 low = e.Origin + c.Propeller.Mins, high = e.Origin + c.Propeller.Maxs;
        foreach (Player player in PlayerRespawn.Living().ToArray())
            if (match.TeamOf(player) != c.Team && Waves.Overlaps(player.Origin + player.Mins, player.Origin + player.Maxs, low, high))
                Qc.Damage(player, c.Propeller, c.Owner, 50000f, DeathType);
    }

    /// <summary>It leaves special balls behind; by the classic rules they are live.</summary>
    private void Scatter(Copter c)
    {
        bool classic = Dodgeball.Classic;
        float spread = classic ? 300f : QuakeGametypesModule.DodgeballDropRadius.Value;
        for (int i = classic ? 10 : 5; i > 0; i--)
        {
            SpecialBall kind = Qc.Random() < 0.3f ? SpecialBall.Ice : Qc.Random() < 0.6f ? SpecialBall.Bomb : SpecialBall.Fire;
            Vector3 velocity = Tossed(spread, 0f);
            if (classic) ThrowLive(c.Owner, kind, c.Edict.Origin, velocity);
            else Offer(kind, c.Edict.Origin - new Vector3(0f, 0f, 5f), velocity, 10f + Qc.Random() * 10f);
        }
    }

    // ----- the sentry gun -----

    private static readonly Vector3 SentryMins = new(-32f, -32f, -8f), SentryMaxs = new(32f, 32f, 74f);

    private void PlaceStand(Entity builder)
    {
        Vector3 origin = builder.Origin + QMath.Forward(new Vector3(0f, Qc.ViewAngles(builder).Y, 0f)) * 64f;
        if (Api.Trace.Trace(origin, SentryMins, SentryMaxs, origin, MoveFilter.NoMonsters, builder).StartSolid)
        {
            MapMover.Centerprint(builder, "Not enough room!");
            builder.Smb().HasBall = true;
            _held[builder] = SpecialBall.Sentry;
            return;
        }
        Entity stand = Qc.Spawn("sentry_stand", origin);
        stand.MoveType = MoveType.Toss;
        stand.Solid = Solid.SlideBox;
        stand.Angles = new Vector3(0f, builder.Angles.Y, 0f);
        Api.Entities.SetModel(stand, "progs/sentry_stand_db.mdl");
        Api.Entities.SetSize(stand, SentryMins, SentryMaxs);
        _building.Add((stand, builder, Qc.Time + 3f));
    }

    private bool CanServe(Entity builder) => !builder.IsFreed && Qc.IsAlive(builder) && !match.IsOut(builder) && !match.CountingDown && !match.Ceasefire;

    private void Build()
    {
        for (int i = _building.Count - 1; i >= 0; i--)
        {
            (Entity stand, Entity builder, float at) = _building[i];
            if (Qc.Time < at) continue;
            _building.RemoveAt(i);
            if (stand.IsFreed) continue;
            if (!CanServe(builder))
            {
                Qc.Remove(stand);
                continue;
            }
            stand.Solid = Solid.Not;
            Entity e = Qc.Spawn("sentry", stand.Origin + new Vector3(0f, 0f, 25f));
            e.Solid = Solid.SlideBox;
            e.Angles = stand.Angles;
            e.ViewOfs = new Vector3(0f, 0f, 35f);
            Api.Entities.SetModel(e, "progs/sentry_top_db.mdl");
            Api.Entities.SetSize(e, SentryMins, SentryMaxs);
            SentryGun gun = new(e, stand, builder, match.TeamOf(builder)) { Until = Qc.Time + SentryLife, NextAt = Qc.Time + 0.5f };
            MakeBreakable(e, 100f, () => gun.Destroyed = true);
            _sentries.Add(gun);
        }
    }

    private void Guard(SentryGun gun)
    {
        Entity e = gun.Edict;
        if (e.IsFreed || gun.Destroyed || !CanServe(gun.Builder) || Qc.Time >= gun.Until)
        {
            _sentries.Remove(gun);
            if (!gun.Stand.IsFreed) Qc.Remove(gun.Stand);
            if (e.IsFreed) return;
            if (gun.Destroyed)
            {
                MapMover.Centerprint(gun.Builder, "Your sentry gun was destroyed.");
                Qc.Explosion(e.Origin + new Vector3(0f, 0f, 32f));
            }
            else mod.World.TeleportFog(e.Origin + new Vector3(0f, 0f, 32f));
            Qc.Remove(e);
            return;
        }
        if (Qc.Time < gun.NextAt) return;
        Upgrade(gun);
        if (gun.Enemy is not { IsFreed: false } enemy || !Qc.IsAlive(enemy) || match.IsOut(enemy) || !Sees(e.Origin + e.ViewOfs, enemy, e))
        {
            gun.Enemy = PlayerRespawn.Living().Where(p => match.TeamOf(p) != gun.Team && !match.IsOut(p) && (p.Origin - e.Origin).Length() < 1000f && Sees(e.Origin + e.ViewOfs, p, e))
                .MinBy(p => (p.Origin - e.Origin).LengthSquared());
            gun.NextAt = Qc.Time + 0.1f;
            return;
        }
        gun.NextAt = Qc.Time + (gun.Level == 2 ? 0.16f : 0.25f);
        Vector3 to = enemy.Origin - e.Origin;
        float yaw = QMath.VecToAngles(to).Y, off = Wrap(yaw - e.Angles.Y);
        e.Angles = e.Angles with { Y = e.Angles.Y + Math.Clamp(off, -25f, 25f) };
        if (MathF.Abs(Wrap(yaw - e.Angles.Y)) > 25f) return;
        // One barrel, then two, then three.
        gun.Barrel = (gun.Barrel + 1) % (gun.Level + 1);
        (float side, float up) = gun.Barrel switch { 1 => (11f, 46f), 2 => (-11f, 46f), _ => (0f, 61f) };
        QMath.AngleVectors(e.Angles, out Vector3 forward, out Vector3 right, out _);
        Vector3 muzzle = e.Origin + forward * 32f + right * side + new Vector3(0f, 0f, up);
        Shoot(gun, muzzle, QMath.Normalize(enemy.Origin - muzzle), hard: gun.Level == 2 && gun.Kills >= 6);

        static float Wrap(float angle) => angle - 360f * MathF.Round(angle / 360f);
    }

    private static void Upgrade(SentryGun gun)
    {
        int level = gun.Kills >= 4 ? 2 : gun.Kills >= 2 ? 1 : 0;
        if (level <= gun.Level) return;
        gun.Level = level;
        gun.Edict.Health = gun.Edict.MaxHealth = level == 2 ? 216f : 180f;
    }

    private void Shoot(SentryGun gun, Vector3 origin, Vector3 dir, bool hard)
    {
        Qc.FireSound(gun.Edict, "weapons/spike2.wav");
        Entity e = Body("dodgeball_sentry", origin, dir * (hard ? 1300f : 850f), hard ? "progs/ball2_db.mdl" : "progs/ball_db.mdl", 0, gun.Edict, MoveType.FlyMissile);
        Qc.RemoveAfter(e, 5f);
        string sound = hard ? "dodgeball/hit2_db.wav" : "dodgeball/hit1_db.wav";
        e.Touch = (ball, other) =>
        {
            if (!IsTarget(other) || TeamOf(other) == gun.Team)
            {
                Qc.HitSound(ball, "dodgeball/bounce_db.wav");
                End(ball);
                return;
            }
            Qc.HitSound(ball, sound);
            if (Qc.Time < other.Smb().DeflectingUntil)
            {
                ball.Touch = null;
                ball.MoveType = MoveType.Bounce;
                Qc.RemoveAfter(ball, 1f);
                return;
            }
            if (hard && Qc.IsPlayer(other)) Shove(other, ball.Velocity);
            Qc.Damage(other, ball, gun.Builder, hard ? 80f + 20f * Qc.Random() : 20f + 30f * Qc.Random(), DeathType);
            if (!Qc.IsAlive(other)) gun.Kills++;
            End(ball);
        };
    }

    internal void Clear()
    {
        _balls.Clear();
        _held.Clear();
        _copters.Clear();
        _sentries.Clear();
        _building.Clear();
        _specials.Clear();
        _newBalls.Clear();
    }
}
