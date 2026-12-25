using System.Numerics;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Core;

/// <summary>
/// Quake's player movement: friction, acceleration, jumping, swimming, climbing, and the sliding move that walks up
/// steps. The functions only touch the entity they are given, so the same code serves players and tests.
/// </summary>
public static class QuakeMover
{
    /// <summary>Slopes steeper than this do not carry a player (the z part of the surface normal).</summary>
    public const float WalkableSlope = 0.7f;

    /// <summary>Speed a player gets upward when climbing out of water.</summary>
    public const float WaterJumpSpeed = 225f;

    private const float FrictionStep = 1f / 256f;
    private const float LadderFriction = 64f;
    private const float WaterSpeedFactor = 0.7f;
    private const float WaterSinkSpeed = 60f;
    private const int MaxBumps = 4;
    private const int MaxClipPlanes = 5;

    [Flags]
    public enum Hit
    {
        None = 0,
        Floor = 1,
        Wall = 2,
        Stuck = 4,
        Teleported = 8,
    }

    // ------------------------------------------------------------------------------------------------------------
    //  Velocity
    // ------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// Slows a horizontal velocity down. The result does not depend on how a stretch of time is cut into steps:
    /// it is what 256 steps a second would give.
    /// </summary>
    public static Vector3 ApplyFriction(Vector3 velocity, float friction, float stopSpeed, float dt)
    {
        float speed = new Vector2(velocity.X, velocity.Y).Length();
        if (speed <= 0f || friction <= 0f)
            return velocity;

        float keep = 1f - friction * FrictionStep;
        if (keep <= 0f)
            return new Vector3(0f, 0f, velocity.Z);

        float decay = MathF.Pow(keep, dt / FrictionStep);
        float newSpeed;
        if (speed >= stopSpeed && speed * decay >= stopSpeed)
        {
            newSpeed = speed * decay;
        }
        else if (speed > stopSpeed)
        {
            // Crosses the stop speed within this step: exponential until there, linear afterwards.
            float timeToStopSpeed = FrictionStep * MathF.Log(stopSpeed / speed) / MathF.Log(keep);
            newSpeed = stopSpeed - stopSpeed * friction * (dt - timeToStopSpeed);
        }
        else
        {
            newSpeed = speed - friction * dt * stopSpeed;
        }

        float factor = MathF.Max(0f, newSpeed) / speed;
        return new Vector3(velocity.X * factor, velocity.Y * factor, velocity.Z);
    }

    /// <summary>Ground acceleration: adds speed along <paramref name="direction"/> until <paramref name="wishSpeed"/>.</summary>
    public static Vector3 Accelerate(Vector3 velocity, Vector3 direction, float wishSpeed, float acceleration, float dt)
    {
        float missing = wishSpeed - Vector3.Dot(velocity, direction);
        return missing <= 0f ? velocity : velocity + MathF.Min(acceleration * dt * wishSpeed, missing) * direction;
    }

    /// <summary>
    /// Air acceleration, with the property that makes bunny hopping work: only the speed along the wished direction
    /// is limited to <paramref name="airSpeedLimit"/>, so turning while strafing keeps adding speed.
    /// </summary>
    public static Vector3 AirAccelerate(Vector3 velocity, Vector3 direction, float wishSpeed, float airSpeedLimit,
        float acceleration, float dt)
    {
        float missing = MathF.Min(wishSpeed, airSpeedLimit) - Vector3.Dot(velocity, direction);
        return missing <= 0f ? velocity : velocity + MathF.Min(acceleration * wishSpeed * dt, missing) * direction;
    }

    /// <summary>Challenge ProMode air control: turns the velocity toward the wished direction without changing the speed.</summary>
    public static Vector3 AirControl(Vector3 velocity, Vector3 direction, float strength, float dt)
    {
        var horizontal = new Vector3(velocity.X, velocity.Y, 0f);
        float speed = horizontal.Length();
        if (speed <= 0f)
            return velocity;

        horizontal /= speed;
        float dot = Vector3.Dot(horizontal, direction);
        if (dot <= 0f)
            return velocity;

        horizontal = QMath.Normalize(horizontal * speed + direction * (32f * strength * dot * dot * dt)) * speed;
        return new Vector3(horizontal.X, horizontal.Y, velocity.Z);
    }

    /// <summary>The wished velocity in the horizontal plane the player looks along.</summary>
    public static (Vector3 Direction, float Speed) GroundWish(in QuakeMoveInput input)
    {
        QMath.AngleVectors(new Vector3(0f, input.ViewAngles.Y, 0f), out Vector3 forward, out Vector3 right, out _);
        Vector3 wish = forward * input.Forward + right * input.Right;
        float speed = wish.Length();
        return speed > 0f ? (wish / speed, speed) : (Vector3.Zero, 0f);
    }

    // ------------------------------------------------------------------------------------------------------------
    //  The whole step
    // ------------------------------------------------------------------------------------------------------------

    /// <summary>Moves a player for one step of <see cref="QuakeMoveInput.Dt"/> seconds.</summary>
    public static void Step(QuakePlayerState state, in QuakeMoveInput input, in QuakeMoveVars vars, float now)
    {
        Entity player = state.Player;
        UpdateWater(player);

        if (!input.Jump)
            state.JumpConsumed = false;

        CheckWaterJump(player, input, now);
        if (input.Jump)
            Jump(state, input, vars, now);

        // Water slows everything that moves through it.
        if (player.WaterLevel > 0 && (player.Flags & EntFlags.WaterJump) == 0)
            player.Velocity -= 0.8f * player.WaterLevel * input.Dt * player.Velocity;

        bool gravity = true;
        if ((player.Flags & EntFlags.WaterJump) != 0)
        {
            player.Velocity = new Vector3(player.MoveDir.X, player.MoveDir.Y, player.Velocity.Z);
            if (now > player.TeleportTime || player.WaterLevel == 0)
            {
                player.Flags &= ~EntFlags.WaterJump;
                player.TeleportTime = 0f;
            }
        }
        else if (player.LadderEntity is not null)
        {
            Climb(player, input, vars);
            gravity = false;
        }
        else if (player.WaterLevel >= 2)
        {
            Swim(state, input, vars, now);
            gravity = false;
        }
        else if (QuakeGame.OnGround(player))
        {
            Walk(player, input, vars);
        }
        else
        {
            Fly(player, input, vars);
        }

        WalkMove(player, input.Dt, vars, gravity);
        UpdateWater(player);
    }

    private static void Walk(Entity player, in QuakeMoveInput input, in QuakeMoveVars vars)
    {
        float friction = vars.Friction;
        if (vars.EdgeFriction != 1f && AboutToLeaveLedge(player))
            friction *= vars.EdgeFriction;

        player.Velocity = ApplyFriction(player.Velocity, friction, vars.StopSpeed, input.Dt);
        (Vector3 direction, float speed) = GroundWish(input);
        player.Velocity = Accelerate(player.Velocity, direction, MathF.Min(speed, vars.MaxSpeed), vars.Accelerate, input.Dt);
    }

    private static void Fly(Entity player, in QuakeMoveInput input, in QuakeMoveVars vars)
    {
        (Vector3 direction, float speed) = GroundWish(input);
        speed = MathF.Min(speed, vars.MaxSpeed);
        player.Velocity = AirAccelerate(player.Velocity, direction, speed, vars.MaxAirSpeed, vars.AirAccelerate, input.Dt);
        if (vars.AirControl > 0f && input.Forward != 0f && input.Right == 0f)
            player.Velocity = AirControl(player.Velocity, direction, vars.AirControl, input.Dt);
    }

    private static void Swim(QuakePlayerState state, in QuakeMoveInput input, in QuakeMoveVars vars, float now)
    {
        Entity player = state.Player;
        QMath.AngleVectors(input.ViewAngles, out Vector3 forward, out Vector3 right, out _);
        Vector3 wish = forward * input.Forward + right * input.Right + new Vector3(0f, 0f, input.Up);
        if (wish == Vector3.Zero)
            wish = new Vector3(0f, 0f, -WaterSinkSpeed);

        float speed = wish.Length();
        Vector3 direction = wish / speed;
        float speedFactor = WaterSpeedFactor;
        float acceleration = vars.Accelerate;
        if (state.HasPowerup(QuakePowerups.Wetsuit, now))
        {
            speedFactor *= player.WaterLevel >= 3 ? 1.5f : 1.25f;
            acceleration *= player.WaterLevel >= 3 ? 0.66f : 0.8f;
        }

        speed = MathF.Min(speed, vars.MaxSpeed) * speedFactor;
        player.Velocity *= MathF.Max(0f, 1f - input.Dt * vars.WaterFriction);
        player.Velocity = Accelerate(player.Velocity, direction, speed, acceleration, input.Dt);
    }

    private static void Climb(Entity player, in QuakeMoveInput input, in QuakeMoveVars vars)
    {
        QMath.AngleVectors(input.ViewAngles, out Vector3 forward, out Vector3 right, out _);
        Vector3 wish = forward * input.Forward + right * input.Right + new Vector3(0f, 0f, input.Up);
        if (input.Jump)
            wish.Z += vars.MaxSpeed;
        float speed = wish.Length();
        player.Velocity *= MathF.Max(0f, 1f - input.Dt * MathF.Min(LadderFriction, 1f / input.Dt));
        if (speed > 0f)
            player.Velocity = wish / speed * MathF.Min(speed, vars.MaxSpeed) * WaterSpeedFactor;
        QuakeGame.ClearOnGround(player);
    }

    /// <summary>The jump key is held: jump from the ground, or swim up.</summary>
    public static bool Jump(QuakePlayerState state, in QuakeMoveInput input, in QuakeMoveVars vars, float now)
    {
        Entity player = state.Player;
        if ((player.Flags & EntFlags.WaterJump) != 0)
            return false;

        if (player.WaterLevel >= 2)
        {
            float speed = (Contents)player.WaterType switch
            {
                Contents.Slime => 80f,
                Contents.Lava => 50f,
                _ => vars.MaxSpeed * WaterSpeedFactor,
            };
            player.Velocity = player.Velocity with { Z = speed };
            QuakeGame.ClearOnGround(player);
            return true;
        }

        float height = vars.JumpVelocity * state.JumpFactor;
        if (!QuakeGame.OnGround(player))
        {
            if (state.JumpConsumed || state.UsedDoubleJump || !state.HasPowerup(QuakePowerups.DoubleJumpBoots, now))
                return false;

            player.Velocity = player.Velocity with { Z = height * 1.5f };
            state.UsedDoubleJump = true;
            state.JumpConsumed = true;
            return true;
        }

        bool mayHold = vars.BunnyHop || (state.Passives & QuakePassives.BunnyBoots) != 0;
        if (state.JumpConsumed && !mayHold)
            return false;

        if (state.HasPowerup(QuakePowerups.JumpBoots, now))
            height *= 1.5f;
        player.Velocity = player.Velocity with { Z = player.Velocity.Z + height };
        QuakeGame.ClearOnGround(player);
        state.JumpConsumed = true;
        state.UsedDoubleJump = false;
        if (!input.Predicted)
            QuakeGame.Sound(player, "player/plyrjmp8.wav", channel: SoundChannel.PlayerAuto);
        return true;
    }

    /// <summary>A swimmer who faces a ledge at the surface is thrown up onto it.</summary>
    private static void CheckWaterJump(Entity player, in QuakeMoveInput input, float now)
    {
        if (player.WaterLevel != 2 || (player.Flags & EntFlags.WaterJump) != 0 || player.Velocity.Z < -180f
            || (!input.Jump && input.Forward <= 0f))
        {
            return;
        }

        Vector3 forward = QMath.Forward(new Vector3(0f, input.ViewAngles.Y, 0f));
        Vector3 start = player.Origin + new Vector3(0f, 0f, 8f);
        TraceResult waist = Line(start, start + forward * 24f, player);
        if (waist.Fraction >= 1f)
            return;

        start.Z = player.Origin.Z + player.Maxs.Z;
        if (Line(start, start + forward * 24f, player).Fraction < 1f)
            return;

        player.MoveDir = waist.PlaneNormal * -50f;
        player.Velocity = player.Velocity with { Z = WaterJumpSpeed };
        player.Flags |= EntFlags.WaterJump;
        player.TeleportTime = now + 2f;
    }

    private static bool AboutToLeaveLedge(Entity player)
    {
        var horizontal = new Vector3(player.Velocity.X, player.Velocity.Y, 0f);
        if (horizontal == Vector3.Zero)
            return false;
        Vector3 start = player.Origin + QMath.Normalize(horizontal) * 16f;
        start.Z = player.Origin.Z + player.Mins.Z;
        return Line(start, start - new Vector3(0f, 0f, 34f), player).Fraction >= 1f;
    }

    /// <summary>Reads how deep the player stands in which liquid.</summary>
    public static void UpdateWater(Entity player)
    {
        Vector3 point = player.Origin + new Vector3(0f, 0f, player.Mins.Z + 1f);
        Contents contents = QuakeContents.At(point);
        player.WaterLevel = 0;
        player.WaterType = (int)Contents.Empty;
        if (!QuakeContents.IsLiquid(contents))
            return;

        player.WaterType = (int)contents;
        player.WaterLevel = 1;
        point.Z = player.Origin.Z + (player.Mins.Z + player.Maxs.Z) * 0.5f;
        if (!QuakeContents.IsLiquid(QuakeContents.At(point)))
            return;

        player.WaterLevel = 2;
        point.Z = player.Origin.Z + player.ViewOfs.Z;
        if (QuakeContents.IsLiquid(QuakeContents.At(point)))
            player.WaterLevel = 3;
    }

    // ------------------------------------------------------------------------------------------------------------
    //  Collision
    // ------------------------------------------------------------------------------------------------------------

    /// <summary>Moves with collisions, walks up steps, and keeps the ground state.</summary>
    public static Hit WalkMove(Entity player, float dt, in QuakeMoveVars vars, bool gravity)
    {
        bool wasOnGround = QuakeGame.OnGround(player);
        player.Flags &= ~EntFlags.OnGround;
        if (gravity)
        {
            float factor = player.Gravity != 0f ? player.Gravity : 1f;
            player.Velocity -= new Vector3(0f, 0f, factor * vars.Gravity * dt);
        }

        Vector3 startOrigin = player.Origin;
        Vector3 startVelocity = player.Velocity;
        Hit hit = SlideMove(player, dt, out _);
        if ((hit & Hit.Teleported) != 0 || (hit & Hit.Wall) == 0)
            return hit;
        if (!wasOnGround && player.WaterLevel == 0)
            return hit; // no stepping up in the middle of a jump
        if ((player.Flags & EntFlags.WaterJump) != 0)
            return hit;

        Vector3 slideOrigin = player.Origin;
        Vector3 slideVelocity = player.Velocity;
        EntFlags slideFlags = player.Flags;
        Entity? slideGround = player.GroundEntity;

        // Try the same move from one step higher, then come down again.
        player.Origin = startOrigin;
        if (!Push(player, new Vector3(0f, 0f, vars.StepHeight), out _))
            return hit;
        player.Velocity = startVelocity with { Z = 0f };
        Hit stepped = SlideMove(player, dt, out _);
        if ((stepped & Hit.Teleported) != 0)
            return stepped;

        if (!Push(player, new Vector3(0f, 0f, -vars.StepHeight + MathF.Min(0f, startVelocity.Z * dt)), out TraceResult down))
            return stepped;

        float before = new Vector2(slideOrigin.X - startOrigin.X, slideOrigin.Y - startOrigin.Y).LengthSquared();
        float after = new Vector2(player.Origin.X - startOrigin.X, player.Origin.Y - startOrigin.Y).LengthSquared();
        if (down.Fraction < 1f && down.PlaneNormal.Z > WalkableSlope && after > before + 0.001f)
        {
            player.Flags |= EntFlags.OnGround;
            player.GroundEntity = down.Ent;
            return stepped | Hit.Floor;
        }

        player.Origin = slideOrigin;
        player.Velocity = slideVelocity;
        player.Flags = slideFlags;
        player.GroundEntity = slideGround;
        return hit;
    }

    /// <summary>Quake's SV_FlyMove: slides along up to five surfaces in one step.</summary>
    public static Hit SlideMove(Entity player, float dt, out Vector3 wallNormal)
    {
        wallNormal = Vector3.Zero;
        Hit hit = Hit.None;
        Span<Vector3> planes = stackalloc Vector3[MaxClipPlanes];
        int planeCount = 0;
        Vector3 primal = player.Velocity;
        Vector3 original = player.Velocity;
        float timeLeft = dt;

        for (int bump = 0; bump < MaxBumps && player.Velocity != Vector3.Zero && timeLeft > 0f; bump++)
        {
            if (!Push(player, player.Velocity * timeLeft, out TraceResult trace))
                return hit | Hit.Teleported;
            if (trace.AllSolid)
            {
                player.Velocity = Vector3.Zero;
                return Hit.Floor | Hit.Wall | Hit.Stuck;
            }

            if (trace.Fraction > 0f)
            {
                original = player.Velocity;
                planeCount = 0;
            }

            if (trace.Fraction >= 1f)
                break;

            if (trace.PlaneNormal.Z > WalkableSlope)
            {
                hit |= Hit.Floor;
                player.Flags |= EntFlags.OnGround;
                player.GroundEntity = trace.Ent;
            }
            else if (MathF.Abs(trace.PlaneNormal.Z) < 0.03125f)
            {
                hit |= Hit.Wall;
                wallNormal = trace.PlaneNormal;
            }

            timeLeft -= timeLeft * trace.Fraction;
            if (planeCount >= MaxClipPlanes)
            {
                player.Velocity = Vector3.Zero;
                return Hit.Floor | Hit.Wall | Hit.Stuck;
            }

            planes[planeCount++] = trace.PlaneNormal;
            Vector3 clipped = default;
            int i;
            for (i = 0; i < planeCount; i++)
            {
                clipped = Clip(original, planes[i]);
                int j;
                for (j = 0; j < planeCount; j++)
                {
                    if (j != i && Vector3.Dot(clipped, planes[j]) < 0f)
                        break;
                }

                if (j == planeCount)
                    break;
            }

            if (i < planeCount)
            {
                player.Velocity = clipped;
            }
            else if (planeCount == 2)
            {
                // Along the crease between the two surfaces.
                Vector3 crease = Vector3.Cross(planes[0], planes[1]);
                crease = QMath.Normalize(crease);
                player.Velocity = crease * Vector3.Dot(crease, player.Velocity);
            }
            else
            {
                player.Velocity = Vector3.Zero;
                return hit;
            }

            // Turned back against the original direction: stop instead of trembling in a corner.
            if (Vector3.Dot(player.Velocity, primal) <= 0f)
            {
                player.Velocity = Vector3.Zero;
                return hit;
            }
        }

        return hit;
    }

    public static Vector3 Clip(Vector3 velocity, Vector3 normal)
    {
        Vector3 result = velocity - normal * Vector3.Dot(velocity, normal);
        if (MathF.Abs(result.X) < 0.1f)
            result.X = 0f;
        if (MathF.Abs(result.Y) < 0.1f)
            result.Y = 0f;
        if (MathF.Abs(result.Z) < 0.1f)
            result.Z = 0f;
        return result;
    }

    /// <summary>Moves along <paramref name="delta"/> up to the first obstacle and lets both sides know they touched.
    /// False when a touch moved the player elsewhere, as a teleporter does.</summary>
    private static bool Push(Entity player, Vector3 delta, out TraceResult trace)
    {
        trace = Api.Trace.Trace(player.Origin, player.Mins, player.Maxs, player.Origin + delta, MoveFilter.Normal, player);
        if (trace.AllSolid)
            return true;

        player.Origin = trace.EndPos;
        Vector3 expected = player.Origin;
        if (trace.Fraction < 1f && trace.Ent is { IsFreed: false } other)
        {
            if (player.Solid != Solid.Not)
                player.Touch?.Invoke(player, other);
            if (!player.IsFreed && !other.IsFreed && other.Solid != Solid.Not)
                other.Touch?.Invoke(other, player);
        }

        return player.Origin == expected;
    }

    private static TraceResult Line(Vector3 start, Vector3 end, Entity ignore)
        => Api.Trace.Trace(start, Vector3.Zero, Vector3.Zero, end, MoveFilter.NoMonsters, ignore);
}

/// <summary>What fills a point of the map, in Quake's terms.</summary>
public static class QuakeContents
{
    private const int SolidBit = 0x1;
    private const int WaterBit = 0x10;
    private const int SlimeBit = 0x20;
    private const int LavaBit = 0x40;
    private const int SkyBit = 0x80;

    /// <summary>For tests and scripted volumes: contents that lie over the map's own.</summary>
    public static Func<Vector3, Contents?>? Override { get; set; }

    public static Contents At(Vector3 point)
    {
        if (Override?.Invoke(point) is { } contents)
            return contents;

        int bits = Api.Trace.PointContents(point);
        if ((bits & LavaBit) != 0)
            return Contents.Lava;
        if ((bits & SlimeBit) != 0)
            return Contents.Slime;
        if ((bits & WaterBit) != 0)
            return Contents.Water;
        if ((bits & SkyBit) != 0)
            return Contents.Sky;
        return (bits & SolidBit) != 0 ? Contents.Solid : Contents.Empty;
    }

    public static bool IsLiquid(Contents contents) => contents is Contents.Water or Contents.Slime or Contents.Lava;
}
