using System.Numerics;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Physics;
using VortexArena.Common.Services;

namespace SMBMod.Server.Turrets;

/// <summary><c>TFL_TARGETSELECT_*</c>: what a turret accepts as a target.</summary>
[Flags]
public enum TurretSelect
{
    None = 0, Sight = 1, Players = 2, Missiles = 4, AngleLimits = 8, RangeLimits = 16, Monsters = 32, NoTurrets = 64, MissilesOnly = 128,
}

/// <summary><c>TFL_AIM_*</c>: how a turret works out where to shoot.</summary>
[Flags]
public enum TurretAim
{
    None = 0,
    /// <summary>At the middle of the target, with no prediction.</summary>
    Simple = 1,
    /// <summary>Ahead of a moving target.</summary>
    Lead = 2,
    /// <summary>Counts the flight time of the shot in.</summary>
    ShotTime = 4,
    /// <summary>At the floor below the target.</summary>
    Splash = 8,
    /// <summary>Follows the fall of an airborne target.</summary>
    Fall = 16,
}

/// <summary><c>TFL_FIRECHECK_*</c>: what has to be true before a shot. None means the turret never holds its fire.</summary>
[Flags]
public enum TurretCheck
{
    None = 0, Alive = 1, Distances = 2, Sight = 4, AimDistance = 8, Refire = 16, SpareTurrets = 32,
}

/// <summary><c>TFL_SHOOT_*</c>: how a turret spends its shots.</summary>
public enum TurretShoot : byte
{
    /// <summary>Never shoots; everything it does happens in its think step.</summary>
    None,
    Normal,
    /// <summary>Finishes a salvo even when the target is gone.</summary>
    WholeVolley,
    /// <summary>Acts on every valid target at once.</summary>
    EveryTarget,
    /// <summary>Looks for a new target after each salvo.</summary>
    ClearTarget,
}

/// <summary>
/// One turret in the world: the shared part of common/turrets/sv_turrets.qc, which picks a target, turns the head toward
/// it and decides when to fire. What a shot is comes from <see cref="TurretBehaviors"/>.
/// </summary>
public sealed class QuakeTurret
{
    private const float IdleAfter = 5f;
    private const float MinimumScanInterval = 0.1f;
    private const float ScanInterval = 1f;
    private const float ValidateInterval = 0.5f;
    private const float GroundFriction = 20f;

    private readonly TurretBehavior _behavior;
    private float _scannedAt = float.NegativeInfinity, _validateAt, _trackingUntil;
    private Vector2 _headVelocity;

    internal QuakeTurret(QuakeTurretSystem system, QuakeTurretDef def, Entity edict)
    {
        System = system;
        Def = def;
        Edict = edict;
        _behavior = TurretBehaviors.Of(def.Id);
    }

    public QuakeTurretSystem System { get; }
    public QuakeTurretDef Def { get; }
    public Entity Edict { get; }
    /// <summary>The part that turns, for turrets made of two models.</summary>
    public Entity? Head { get; internal set; }
    /// <summary>The player who built it; gets its kills.</summary>
    public Entity? Builder { get; internal set; }
    /// <summary>Upgrades so far, 0 to <see cref="QuakeTurrets.MaxLevel"/>.</summary>
    public int Level { get; internal set; }
    public int Units { get; internal set; }
    public bool IsRemoved { get; internal set; }

    // Numbers after upgrades.
    public float Damage { get; private set; }
    public float Refire { get; private set; }
    public float Spread { get; private set; }
    public float Force { get; private set; }
    public float Radius { get; private set; }
    public float ShotSpeed { get; private set; }
    public int Volley { get; private set; }
    public float VolleyRefire { get; private set; }
    public float Range { get; private set; }
    public float RangeMin { get; private set; }
    public float RangeOptimal { get; private set; }
    public float FireTolerance { get; private set; }
    public float AimSpeed { get; private set; }
    public float MaxYaw { get; private set; }
    public float MaxPitch { get; private set; }

    // How this kind of turret works; a behavior's setup may change them.
    public TurretSelect Select { get; internal set; }
    public TurretAim Aim { get; internal set; }
    public TurretCheck Checks { get; internal set; }
    public TurretShoot Shoot { get; internal set; }
    public bool TracksPitch { get; internal set; }
    public bool TracksYaw { get; internal set; }
    public bool ShakesHead { get; internal set; }
    public float ViewHeight { get; internal set; }

    // State.
    public Entity? Enemy { get; set; }
    /// <summary>Pitch (up is positive) and yaw of the head relative to the body, in degrees.</summary>
    public Vector2 HeadAngles { get; private set; }
    public float AttackFinished { get; set; }
    /// <summary>Shots left in the current salvo.</summary>
    public int VolleyLeft { get; private set; }
    public Vector3 ShotOrigin { get; private set; }
    public Vector3 ShotDirection { get; private set; } = Vector3.UnitX;
    public Vector3 AimPoint { get; private set; }
    /// <summary>Where a shot fired now would end.</summary>
    public Vector3 ImpactPoint { get; private set; }
    public float EnemyDistance { get; private set; }

    // Free for the behaviors, like the QuakeC fields of these names.
    internal float Attack2Finished, IdleFinished, SpamTime, BusyUntil;
    internal int Count;
    internal Entity? LastVictim;

    public bool IsAlive => !IsRemoved && !Edict.IsFreed && Edict.Health > 0f;
    /// <summary><c>origin + view_ofs</c>.</summary>
    public Vector3 View => Edict.Origin + new Vector3(0f, 0f, ViewHeight);

    /// <summary><c>turret_getpower</c>: what upgrades multiply a number with.</summary>
    public float Power(float scale) => 1f + Level * 0.9f * scale;

    // ----- numbers -----

    /// <summary>Works out every number for the current level, and heals the turret completely.</summary>
    internal void ApplyLevel()
    {
        QuakeTurretDef d = Def;
        float power = Power(0.2f), turn = Power(0.05f);
        float refire = Math.Clamp(d.Refire > 0f ? d.Refire / power : 1f, 0.01f, 9999f);
        Refire = refire;
        Damage = MathF.Max(1f, d.Damage > 0f ? d.Damage * power : refire * 50f);
        Radius = MathF.Max(1f, d.Radius > 0f ? d.Radius : Damage * 0.5f);
        ShotSpeed = MathF.Max(1f, d.ShotSpeed > 0f ? d.ShotSpeed : 2500f);
        Spread = Math.Clamp(d.Spread > 0f ? d.Spread : 0.0125f, 0.0001f, 500f);
        Force = Math.Clamp(d.Force > 0f ? d.Force : Damage * 0.5f + Radius * 0.5f, 0.001f, 5000f);
        Volley = Math.Clamp(d.Volley > 0 ? d.Volley : 1, 1, 20);
        VolleyRefire = Math.Clamp(d.VolleyRefire > 0f ? d.VolleyRefire / power : refire * Volley, refire, MathF.Max(60f, refire));
        float reach = d.Has(QuakeTurretFlags.ConstantRange) ? 1f : power;
        Range = d.Range > 0f ? d.Range * reach : ShotSpeed * 0.5f;
        RangeMin = d.RangeMin > 0f ? d.RangeMin * reach : Radius * 2f;
        RangeOptimal = d.RangeOptimal > 0f ? d.RangeOptimal * reach : Range * 0.5f;
        FireTolerance = d.FireTolerance > 0f ? d.FireTolerance : 5f + Radius * 2f;
        AimSpeed = Math.Clamp(d.AimSpeed > 0f ? d.AimSpeed : d.Track is QuakeTurretTrack.FluidInertia or QuakeTurretTrack.FluidPrecise ? 180f : 36f, 0.1f, 1000f);
        MaxYaw = MathF.Min(360f, d.MaxYaw > 0f ? d.MaxYaw * turn : 90f);
        MaxPitch = MathF.Min(90f, d.MaxPitch > 0f ? d.MaxPitch * turn : 20f);
        Edict.MaxHealth = (d.Health > 0f ? d.Health : 1000f) * power;
        Edict.Health = Edict.MaxHealth;
    }

    internal void Begin()
    {
        QuakeTurretDef d = Def;
        Aim = TurretAim.Lead | TurretAim.ShotTime;
        if (d.Has(QuakeTurretFlags.Splash)) Aim |= TurretAim.Splash;
        Checks = TurretCheck.Alive | TurretCheck.Distances | TurretCheck.Sight | TurretCheck.AimDistance | TurretCheck.Refire;
        Select = TurretSelect.Sight | TurretSelect.Monsters | TurretSelect.RangeLimits | TurretSelect.AngleLimits;
        if (d.Has(QuakeTurretFlags.Missile)) Select |= TurretSelect.Missiles;
        if (d.Has(QuakeTurretFlags.Player)) Select |= TurretSelect.Players;
        Shoot = TurretShoot.Normal;
        TracksPitch = TracksYaw = true;
        // Without a height of its own a turret shoots from the QuakeC default.
        ViewHeight = 50f;
        _behavior.Setup?.Invoke(this);
        VolleyLeft = Volley;
        UpdateAim();
    }

    /// <summary>A turret that only thinks: walls, mines, healers.</summary>
    internal void MakePassive()
    {
        Aim = TurretAim.None;
        Checks = TurretCheck.None;
        Select = TurretSelect.None;
        Shoot = TurretShoot.None;
        TracksPitch = TracksYaw = false;
    }

    // ----- thinking -----

    internal void Think(float dt)
    {
        if (!Def.Has(QuakeTurretFlags.Moves)) SlowDown();
        if (!IsAlive) return;

        if (Shoot == TurretShoot.None)
        {
            _behavior.Think?.Invoke(this);
            return;
        }
        if (Shoot == TurretShoot.EveryTarget)
        {
            if (AttackFinished <= Qc.Time)
            {
                foreach (Entity it in Qc.InRadius(Edict.Origin, Range))
                {
                    if (!Qc.Damageable(it) || !IsValid(it, Select)) continue;
                    Enemy = it;
                    UpdateAim();
                    if (MayFire()) _behavior.Fire?.Invoke(this);
                    if (!IsAlive) return;
                }
                AttackFinished = Qc.Time + Refire;
            }
            Enemy = null;
            _behavior.Think?.Invoke(this);
            return;
        }

        if (Shoot == TurretShoot.WholeVolley && VolleyLeft != Volley)
        {
            // A salvo under way goes on with or without a target.
            if (Enemy is not null && !IsValid(Enemy, Select)) Enemy = null;
            UpdateAim();
            Track(dt);
            UpdateAim();
            if (MayFire()) Fire();
            if (IsAlive) _behavior.Think?.Invoke(this);
            return;
        }

        bool scan = _scannedAt + ScanInterval < Qc.Time;
        if (Enemy is not null && _validateAt < Qc.Time)
        {
            _validateAt = Qc.Time + ValidateInterval;
            if (!IsValid(Enemy, Select))
            {
                Enemy = null;
                scan = true;
            }
        }
        else if (Enemy is { IsFreed: true }) Enemy = null;
        if (scan && _scannedAt + MinimumScanInterval <= Qc.Time)
        {
            _scannedAt = Qc.Time;
            Enemy = PickTarget();
        }

        UpdateAim();
        if (Enemy is not null) _trackingUntil = Qc.Time + IdleAfter;
        Track(dt);
        UpdateAim();
        if (Enemy is not null && MayFire()) Fire();
        if (IsAlive) _behavior.Think?.Invoke(this);
    }

    private void SlowDown()
    {
        Vector3 flat = Edict.Velocity with { Z = 0f };
        float speed = flat.Length();
        if (speed <= 0f) return;
        flat *= MathF.Max(0f, speed - GroundFriction) / speed;
        Edict.Velocity = new Vector3(flat.X, flat.Y, Edict.Velocity.Z);
    }

    // ----- targets -----

    /// <summary><c>turret_validate_target</c>.</summary>
    public bool IsValid(Entity? target, TurretSelect select)
    {
        if (target is null || target.IsFreed || target == Edict || target == Builder && !select.HasFlag(TurretSelect.Players) || select == TurretSelect.None) return false;
        SmbState its = target.Smb();
        bool missile = its.IsProjectile;
        if (missile)
        {
            if ((select & (TurretSelect.Missiles | TurretSelect.MissilesOnly)) == 0 || !Qc.IsMonster(target.Owner)) return false;
        }
        else
        {
            if (select.HasFlag(TurretSelect.MissilesOnly) || target.TakeDamage == DamageMode.No || target.Health <= 0f || target.DeadState != DeadFlag.No) return false;
        }
        if (target.Alpha is > 0f and <= 0.3f || (target.Flags & EntFlags.NoTarget) != 0) return false;
        if (its.ClipGroup is { } group && group == Edict.Smb().ClipGroup) return false;
        if (System.IsInvincible(target) || its.Charmer is not null) return false;
        if (Qc.IsPlayer(target))
        {
            if (!select.HasFlag(TurretSelect.Players)) return false;
        }
        else if (!missile && !Qc.IsMonster(target)) return false;
        if (System.Of(target) is not null) return false;
        if (!Api.Trace.CheckPvs(View, Qc.Center(target))) return false;

        Vector3 to = Qc.Center(target);
        if (select.HasFlag(TurretSelect.RangeLimits))
        {
            float distance = (to - Edict.Origin).Length();
            if (distance < RangeMin || distance > Range) return false;
        }
        if (select.HasFlag(TurretSelect.AngleLimits) && !WithinAngles(to)) return false;
        if (select.HasFlag(TurretSelect.Sight))
        {
            Vector3 eye = Edict.Origin + new Vector3(0f, 0f, Edict.Maxs.Z * 0.8f);
            Vector3 near = Vector3.Clamp(eye, target.AbsMin, target.AbsMax);
            TraceResult trace = Qc.Trace(eye, near, Edict);
            if (trace.Ent != target && (near - trace.EndPos).Length() > FireTolerance) return false;
        }
        return true;
    }

    /// <summary>Is this point inside the cone the head can turn to.</summary>
    internal bool WithinAngles(Vector3 point)
    {
        Vector2 offset = AnglesTo(point, View);
        return MathF.Abs(offset.X) <= MaxPitch && MathF.Abs(offset.Y) <= MaxYaw;
    }

    /// <summary><c>turret_select_target</c>: the valid target with the best score, with a bonus for the present one.</summary>
    private Entity? PickTarget()
    {
        Entity? best = null;
        float most = 0f;
        if (Enemy is not null && IsValid(Enemy, Select))
        {
            best = Enemy;
            most = Score(Enemy) * Bias(Def.SameBias);
        }
        foreach (Entity it in Qc.InRadius(Edict.Origin, Range))
        {
            if (!Qc.Damageable(it) && !it.Smb().IsProjectile || !IsValid(it, Select)) continue;
            float score = Score(it);
            if (score <= most) continue;
            most = score;
            best = it;
        }
        return best;
    }

    private float Score(Entity target)
    {
        Vector3 to = Qc.Center(target);
        float distance = MathF.Max(1f, (to - ShotOrigin).Length());
        float ideal = MathF.Max(1f, RangeOptimal);
        float score = MathF.Min(ideal, distance) / MathF.Max(ideal, distance) * Bias(Def.RangeBias);
        if (Def.Has(QuakeTurretFlags.Support))
            return target == Enemy ? score + Bias(Def.SameBias) : score;
        Vector2 off = AnglesTo(to, ShotOrigin) - HeadAngles;
        float turn = new Vector2(Wrap(off.X), Wrap(off.Y)).Length();
        score += MathF.Max(0f, 1f - turn / MaxYaw) * Bias(Def.AngleBias);
        if (Def.MissileBias > 0f && target.Smb().IsProjectile) score += Def.MissileBias;
        if (Def.PlayerBias > 0f && Qc.IsPlayer(target)) score += Def.PlayerBias;
        return distance > Range ? score * 0.001f : score;
    }

    private static float Bias(float bias) => bias == 0f ? 1f : Math.Clamp(bias, -10f, 10f);

    // ----- aiming -----

    /// <summary>Pitch (up positive) and yaw from one point to another, relative to the body.</summary>
    private Vector2 AnglesTo(Vector3 point, Vector3 from)
    {
        Vector3 to = point - from;
        float flat = MathF.Sqrt(to.X * to.X + to.Y * to.Y);
        float yaw = flat < 0.01f ? 0f : Wrap(MathF.Atan2(to.Y, to.X) * QMath.Rad2Deg - Edict.Angles.Y);
        return new Vector2(MathF.Atan2(to.Z, flat) * QMath.Rad2Deg, yaw);
    }

    /// <summary>Refreshes the aim point, the way the head points and where a shot would land.</summary>
    private void UpdateAim()
    {
        ShotOrigin = View;
        ShotDirection = QMath.Forward(new Vector3(-HeadAngles.X, Edict.Angles.Y + HeadAngles.Y, 0f));
        AimPoint = Enemy is { IsFreed: false } ? PredictAim(Enemy) : ShotOrigin + ShotDirection * RangeOptimal;
        float reach = MathF.Max(1f, (AimPoint - ShotOrigin).Length());
        EnemyDistance = reach;
        // Turrets that do not turn hit whatever they picked.
        if (!TracksYaw && !TracksPitch && Enemy is not null) ShotDirection = (AimPoint - ShotOrigin) / reach;
        TraceResult trace = Api.Trace.Trace(ShotOrigin, -Vector3.One, Vector3.One, ShotOrigin + ShotDirection * reach, MoveFilter.Normal, Edict);
        ImpactPoint = trace.EndPos;
        ImpactEntity = trace.Fraction < 1f ? trace.Ent : null;
    }

    /// <summary>What stands in the line of fire.</summary>
    public Entity? ImpactEntity { get; private set; }

    private Vector3 PredictAim(Entity target)
    {
        Vector3 at = Qc.Center(target);
        if (Aim is TurretAim.None or TurretAim.Simple || Aim.HasFlag(TurretAim.Simple)) return at;
        Vector3 ahead = at;
        if (Aim.HasFlag(TurretAim.Lead))
        {
            float wait = MathF.Max(AttackFinished - Qc.Time, 0f) + Qc.FrameTime;
            if (Aim.HasFlag(TurretAim.ShotTime)) wait += (at - ShotOrigin).Length() / ShotSpeed;
            Vector3 velocity = target.Velocity;
            ahead = at + velocity * wait;
            if (Aim.HasFlag(TurretAim.Fall) && !target.OnGround && target.MoveType is MoveType.Walk or MoveType.Toss or MoveType.Bounce or MoveType.Step)
            {
                ahead.Z -= 0.5f * Deployed.Gravity * wait * wait;
                TraceResult fall = Qc.Trace(at, ahead, target, MoveFilter.WorldOnly);
                ahead = fall.EndPos;
            }
        }
        if (Aim.HasFlag(TurretAim.Splash))
        {
            TraceResult floor = Qc.Trace(ahead + new Vector3(0f, 0f, 32f), ahead - new Vector3(0f, 0f, 64f), target, MoveFilter.WorldOnly);
            if (floor.Fraction is < 1f and > 0f) ahead = floor.EndPos;
        }
        return ahead;
    }

    /// <summary><c>turret_track</c>: turns the head toward the target, or back to rest a while after the last one.</summary>
    private void Track(float dt)
    {
        if (!TracksPitch && !TracksYaw || dt <= 0f) return;
        Vector2 want = Enemy is not null ? AnglesTo(AimPoint, ShotOrigin) : Qc.Time < _trackingUntil ? HeadAngles : Vector2.Zero;
        // A head that can turn all the way round takes the short way.
        Vector2 off = want - HeadAngles;
        if (MaxYaw >= 180f) off.Y = Wrap(off.Y);
        Vector2 speed;
        switch (Def.Track)
        {
            case QuakeTurretTrack.FluidPrecise:
                speed = Vector2.Clamp(off / dt, new Vector2(-AimSpeed), new Vector2(AimSpeed));
                break;
            case QuakeTurretTrack.FluidInertia:
                float blend = Def.BlendRate > 0f ? Def.BlendRate : 0.35f;
                Vector2 pull = new(Def.PitchAcceleration > 0f ? Def.PitchAcceleration : 0.5f, Def.YawAcceleration > 0f ? Def.YawAcceleration : 0.5f);
                Vector2 step = Vector2.Clamp(off * pull * AimSpeed * dt, new Vector2(-AimSpeed), new Vector2(AimSpeed));
                speed = _headVelocity * blend + step * (1f - blend);
                break;
            default:
                speed = Vector2.Clamp(off / dt, new Vector2(-AimSpeed), new Vector2(AimSpeed));
                break;
        }
        if (!TracksPitch) speed.X = 0f;
        if (!TracksYaw) speed.Y = 0f;
        Vector2 next = HeadAngles + speed * dt;
        if (MathF.Abs(next.X) > MaxPitch) { next.X = MathF.CopySign(MaxPitch, next.X); speed.X = 0f; }
        if (MaxYaw >= 180f) next.Y = Wrap(next.Y);
        else if (MathF.Abs(next.Y) > MaxYaw) { next.Y = MathF.CopySign(MaxYaw, next.Y); speed.Y = 0f; }
        _headVelocity = speed;
        TurnHead(next);
    }

    internal void TurnHead(Vector2 angles)
    {
        HeadAngles = angles;
        if (Head is { IsFreed: false } head && head.AVelocity == Vector3.Zero)
            head.Angles = new Vector3(-angles.X, Edict.Angles.Y + angles.Y, 0f);
    }

    /// <summary>A hit knocks the head about.</summary>
    internal void ShakeHead(float damage)
        => TurnHead(new Vector2(
            Math.Clamp(HeadAngles.X + (Qc.Random() - 0.5f) * damage, -MaxPitch, MaxPitch),
            Math.Clamp(HeadAngles.Y + (Qc.Random() - 0.5f) * damage, -MaxYaw, MaxYaw)));

    // ----- firing -----

    /// <summary><c>turret_firecheck</c>.</summary>
    private bool MayFire()
    {
        if (Qc.Time < BusyUntil) return false;
        if (Checks == TurretCheck.None) return true;
        if (Checks.HasFlag(TurretCheck.Refire) && AttackFinished > Qc.Time) return false;
        if (Shoot == TurretShoot.WholeVolley && VolleyLeft != Volley) return true;
        if (Enemy is null || Checks.HasFlag(TurretCheck.Alive) && !Enemy.Smb().IsProjectile && (Enemy.Health <= 0f || Enemy.DeadState != DeadFlag.No)) return false;
        // Something else that is a good target walked into the line of fire.
        if (ImpactEntity is { } other && other != Enemy && Qc.Damageable(other) && IsValid(other, Select))
        {
            Enemy = other;
            return true;
        }
        if (Checks.HasFlag(TurretCheck.Distances) && (AimPoint - ShotOrigin).Length() < RangeMin) return false;
        if (Checks.HasFlag(TurretCheck.SpareTurrets) && System.Of(ImpactEntity) is not null) return false;
        if (Checks.HasFlag(TurretCheck.AimDistance) && (TracksPitch || TracksYaw))
        {
            // One that cannot raise its head lobs its shots; only the direction counts.
            Vector3 miss = TracksPitch ? ImpactPoint - AimPoint
                : ShotOrigin + ShotDirection * EnemyDistance - (AimPoint with { Z = ShotOrigin.Z });
            if (miss.Length() - 0.5f * Enemy.Size.Length() > FireTolerance) return false;
        }
        return true;
    }

    private void Fire()
    {
        AttackFinished = Qc.Time + Refire;
        _behavior.Fire?.Invoke(this);
        VolleyLeft--;
        if (VolleyLeft > 0) return;
        VolleyLeft = Volley;
        if (Shoot == TurretShoot.ClearTarget) Enemy = null;
        if (Volley > 1) AttackFinished = Qc.Time + VolleyRefire;
    }

    /// <summary>The same angle between -180 and 180 degrees.</summary>
    private static float Wrap(float angle) => angle - 360f * MathF.Floor((angle + 180f) / 360f);

    internal void Died() => _behavior.Death?.Invoke(this);
}
