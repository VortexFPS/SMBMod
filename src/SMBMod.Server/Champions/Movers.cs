using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay.Damage;
using VortexArena.Common.Math;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Services;
using static SMBMod.Server.Champions.ChampionTools;

namespace SMBMod.Server.Champions;

// Champions whose trick is a way of moving.

/// <summary>Kazooie's wings: hold the ability button to glide.</summary>
public sealed class BanjoBehavior() : ChampionBehavior(QuakeChampionId.Banjo)
{
    public override int Charges(ChampionPlayer c) => (int)(c.Fuel / 10f) * 10;

    public override void Think(ChampionPlayer c, float dt)
    {
        bool flying = c.Flag;
        Jetpack(c, dt, 100f, 10f, 300f, 260f, 15f, climbs: false);
        if (c.Flag && !flying) Qc.Sound(c.Player, SoundChannel.PlayerAuto, "player_banjo/flight.wav");
    }

    public override void Physics(ChampionPlayer c, ref GameHooks.PlayerPhysicsModifyArgs args)
    {
        if (c.Flag) args.GravityMultiplier *= 0.8f;
    }
}

/// <summary>A jetpack, and something to say about everything.</summary>
public sealed class DukeBehavior() : ChampionBehavior(QuakeChampionId.Duke)
{
    private const float TauntWait = 6f;
    private static readonly string[] Taunts =
    [
        "aisle", "amess", "betduke", "betduke2", "bitchn", "bloodboot", "blowit", "bookem", "cool", "getsom", "gmeovr", "gothrt", "groovy", "hail",
        "hehehe", "hell90s", "imgood", "inhell", "itsgood", "kicka", "lookin",
    ];

    public override int Charges(ChampionPlayer c) => (int)(c.Fuel / 10f) * 10;

    public override void Think(ChampionPlayer c, float dt) => Jetpack(c, dt, 75f, 200f, 150f, 200f, 500f, climbs: true);

    public override void Physics(ChampionPlayer c, ref GameHooks.PlayerPhysicsModifyArgs args)
    {
        if (c.Flag) args.GravityMultiplier *= 0.5f;
    }

    public override void Killed(ChampionPlayer c, Entity victim) => Taunt(c);
    public override void GotArmor(ChampionPlayer c, float before) => Taunt(c);

    private static void Taunt(ChampionPlayer c)
    {
        if (c.Now < c.Time1) return;
        c.Time1 = c.Now + TauntWait;
        c.Voice($"player_duke/{Taunts[Qc.RandomInt(Taunts.Length)]}.wav");
    }
}

/// <summary>A flying robot, and only for a while: three lasers at a time and a jetpack that hardly uses fuel.</summary>
public sealed class FloydBehavior() : ChampionBehavior(QuakeChampionId.Floyd)
{
    public override int Charges(ChampionPlayer c) => (int)(c.Fuel / 10f) * 10;

    public override void Think(ChampionPlayer c, float dt)
    {
        Jetpack(c, dt, 15f, 200f, 150f, 200f, 500f, climbs: true);
        if (!c.Firing || c.Now < c.Time1) return;
        c.Time1 = c.Now + 1.5f;
        for (int i = 0; i < 3; i++)
        {
            float side = 6f - 6f * i;
            c.After(0.3f * i, () => Laser(c, side));
        }
    }

    public override void Physics(ChampionPlayer c, ref GameHooks.PlayerPhysicsModifyArgs args)
    {
        if (c.Flag) args.GravityMultiplier *= 0.5f;
    }

    private static void Laser(ChampionPlayer c, float side)
    {
        Axes v = Qc.View(c.Player);
        Vector3 org = c.Player.Origin + v.F * 30f + v.R * side + new Vector3(0f, 0f, 28f);
        Qc.Sound(c.Player, SoundChannel.WeaponSingle, "floyd/fire.wav");
        Throw(c, "floyd_laser", "progs/flaser.mdl", org, v.F * 1000f, QuakeDeathType.Laser, 15f, 5f, MoveType.Fly);
    }
}

/// <summary>The pogo stick bounces by itself and always goes where Keen looks. Landing on a head hurts.</summary>
public sealed class KeenBehavior() : ChampionBehavior(QuakeChampionId.Keen)
{
    public static bool OnPogo(ChampionPlayer c) => c.Player.WaterLevel <= 0 && Holding(c) == QuakeWeaponId.Pogo;

    public override float JumpScale(ChampionPlayer c) => OnPogo(c) ? 0f : c.Flat.Length() < c.MaxSpeed * 0.6f ? 2.5f : 1f;

    public override void Physics(ChampionPlayer c, ref GameHooks.PlayerPhysicsModifyArgs args)
    {
        if (!OnPogo(c)) return;
        Player p = c.Player;
        if (c.OnGround)
        {
            p.Velocity += new Vector3(0f, 0f, c.JumpDown ? 540f : 270f);
            QuakeGame.ClearOnGround(p);
            Qc.Sound(p, SoundChannel.Player, "player_keen/pogo.wav");
            return;
        }
        float speed = c.Flat.Length();
        if (speed < 320f) speed += 5f;
        p.Velocity = c.Facing.F * speed + new Vector3(0f, 0f, p.Velocity.Z);
    }

    public override void Think(ChampionPlayer c, float dt)
    {
        if (OnPogo(c) && !Qc.HasEffect(c.Player, QuakeStatusEffectId.JumpBoots)) Stomp(c, 70f, 70f, 150f, 400f, "player_keen/jumpatk.wav");
    }
}

/// <summary>Jumping on enemies hurts them.</summary>
public sealed class MarioBehavior() : ChampionBehavior(QuakeChampionId.Mario)
{
    public override void Think(ChampionPlayer c, float dt)
    {
        if (!Qc.HasEffect(c.Player, QuakeStatusEffectId.JumpBoots)) Stomp(c, 50f, 120f, 150f, 400f, "items/goomba.wav");
    }
}

/// <summary>
/// Puffs up to fly for a few jumps and dashes along the floor. Everything Kirby eats is handled by the Star, whose copied
/// abilities are in <see cref="KirbyAbilities"/>.
/// </summary>
public sealed class KirbyBehavior() : ChampionBehavior(QuakeChampionId.Kirby)
{
    private const int Puffs = 8;

    public override int Charges(ChampionPlayer c) => Puffs - c.Jumps;

    public override void Clear(ChampionPlayer c) => c.Smb.Kirby.Clear();

    public override void Ability(ChampionPlayer c)
    {
        KirbyState k = c.Smb.Kirby;
        if (!c.OnGround || c.Now < c.ActiveUntil || k.Full || k.Flying || c.Player.WaterLevel > 1 || c.Flat.Length() > c.MaxSpeed * 0.3f) return;
        c.Player.Velocity += c.Facing.F * 500f + new Vector3(0f, 0f, 100f);
        QuakeGame.ClearOnGround(c.Player);
        c.ActiveUntil = c.Now + 1f;
        Qc.Sound(c.Player, SoundChannel.PlayerAuto, "player_kirby/slide.wav");
    }

    public override void Think(ChampionPlayer c, float dt)
    {
        if (c.OnGround || c.Player.WaterLevel > 1)
        {
            c.Jumps = 0;
            c.Smb.Kirby.Flying = false;
        }
        if (c.Now < c.ActiveUntil) Bash(c, 40f, 120f, 200f, 65f, 0.5f, QuakeDeathType.Crush, "player_kirby/bonk.wav");
    }

    public override void Jump(ChampionPlayer c, ref MutatorHooks.PlayerJumpArgs args, bool fresh)
    {
        KirbyState k = c.Smb.Kirby;
        if (!fresh || c.OnGround || c.Player.WaterLevel > 1 || k.Full || c.Jumps >= Puffs) return;
        c.Jumps++;
        k.Flying = true;
        c.Player.Velocity = c.Player.Velocity with { Z = args.JumpHeight };
        Qc.Sound(c.Player, SoundChannel.PlayerAuto, Qc.Pick("player_kirby/fly{0}.wav", 4));
    }

    public override void Physics(ChampionPlayer c, ref GameHooks.PlayerPhysicsModifyArgs args)
    {
        if (!c.Smb.Kirby.Flying) return;
        args.GravityMultiplier *= 0.5f;
        args.AirAccelMultiplier *= 0.2f;
    }
}

/// <summary>Walks the ghost world, untouched and unarmed, and jumps off walls.</summary>
public sealed class NyxBehavior() : ChampionBehavior(QuakeChampionId.Nyx)
{
    private const float WallForce = 270f;

    public override void Ability(ChampionPlayer c)
    {
        if (c.Flag) Leave(c);
        else
        {
            c.Flag = true;
            c.Player.Solid = Solid.Trigger;
            c.Player.Alpha = 0.35f;
            ChampionTools.Flash(c.Player.Origin);
            Qc.Sound(c.Player, SoundChannel.Player, "player_nyx/invisenter.wav");
            if (Qc.Random() < 0.5f) c.Say("player_nyx/invis{0}.wav", 4);
        }
        c.Cooldown(c.Def.ActiveCooldown);
    }

    public override void Think(ChampionPlayer c, float dt)
    {
        if (!c.Flag) return;
        c.ActiveUntil = c.Now + 0.1f;
        WeaponContext hands = QuakeWeaponRegistry.Context(c.Player, 0);
        hands.AttackFinished = MathF.Max(hands.AttackFinished, c.Now + 0.1f);
    }

    public override void Clear(ChampionPlayer c)
    {
        if (c.Flag) Leave(c);
    }

    private static void Leave(ChampionPlayer c)
    {
        c.Flag = false;
        if (c.Player.Solid == Solid.Trigger) c.Player.Solid = Solid.SlideBox;
        c.Player.Alpha = 1f;
        ChampionTools.Flash(c.Player.Origin);
        Qc.Sound(c.Player, SoundChannel.Player, "player_nyx/invisexit.wav");
    }

    public override void Jump(ChampionPlayer c, ref MutatorHooks.PlayerJumpArgs args, bool fresh)
    {
        if (!fresh || c.OnGround || c.Player.WaterLevel > 0 || c.Now < c.Time1 || Wall(c, 10f) is not { } normal) return;
        Vector3 v = (c.Player.Velocity + normal * WallForce) / 1.15f;
        c.Player.Velocity = v with { Z = WallForce * 0.5f };
        c.Time1 = c.Now + 0.5f;
        Qc.Effect(QuakeEffectId.SmokeRing, c.Player.Origin, normal, 5);
    }

    /// <summary>The direction away from the closest steep wall, or null.</summary>
    internal static Vector3? Wall(ChampionPlayer c, float reach)
    {
        Player p = c.Player;
        Axes f = c.Facing;
        foreach (Vector3 dir in (ReadOnlySpan<Vector3>)[f.F, -f.F, f.R, -f.R])
        {
            TraceResult t = Api.Trace.Trace(p.Origin, p.Mins, p.Maxs, p.Origin + dir * reach, MoveFilter.NoMonsters, p);
            if (t.Fraction < 1f && !t.StartSolid && t.PlaneNormal.Z < 0.2f) return t.PlaneNormal;
        }
        return null;
    }
}

/// <summary>Shantae as a monkey: small, unarmed, and at home on any wall.</summary>
public sealed class MonkeyBehavior() : ChampionBehavior(QuakeChampionId.Monkey)
{
    private const float ClimbSpeed = 200f;

    public override void Ability(ChampionPlayer c) => ShantaeBehavior.Back(c);

    public override void Physics(ChampionPlayer c, ref GameHooks.PlayerPhysicsModifyArgs args)
    {
        Player p = c.Player;
        bool climbing = p.MovementForward > 0f && p.WaterLevel < 2 && NyxBehavior.Wall(c, 4f) is { } normal && Vector3.Dot(normal, c.Facing.F) < -0.3f;
        if (climbing)
        {
            p.Velocity = p.Velocity with { Z = MathF.Max(p.Velocity.Z, ClimbSpeed) };
            QuakeGame.ClearOnGround(p);
        }
        c.Flag = climbing;
    }
}

/// <summary>Slides on blood and steel: fast, low and only straight ahead. In the air the same button slams down.</summary>
public sealed class V1Behavior() : ChampionBehavior(QuakeChampionId.V1)
{
    public static bool Sliding(ChampionPlayer c) => c.AbilityHeld && c.Player.WaterLevel <= 1 && c.Now >= c.AbilityTime && c.Smb.Cannon is null;

    private static bool Fast(ChampionPlayer c) => c.Player.Velocity.Length() > c.MaxSpeed * 0.6f;

    public override float SpeedScale(ChampionPlayer c) => Sliding(c) ? 2f : 1f;
    public override float JumpScale(ChampionPlayer c) => Sliding(c) && Fast(c) ? 2f : 1f;

    public override void Physics(ChampionPlayer c, ref GameHooks.PlayerPhysicsModifyArgs args)
    {
        Player p = c.Player;
        if (!Sliding(c))
        {
            c.Heading = Vector3.Zero;
            return;
        }
        c.ActiveUntil = c.Now + 0.1f;
        if (c.OnGround)
        {
            // A slide cannot be steered and hardly slows down.
            if (c.Heading == Vector3.Zero && c.Flat.Length() > 1f)
            {
                c.Heading = c.Flat;
                Qc.Sound(p, SoundChannel.Player, "player_v1/slide_start.wav");
            }
            c.Heading *= 1f - 0.4f * args.Dt;
            p.Velocity = c.Heading with { Z = p.Velocity.Z };
            return;
        }
        c.Heading = Vector3.Zero;
        if (p.Velocity.Z is <= -300f or >= 200f || c.JumpDown) return;
        Qc.Sound(p, SoundChannel.Player, "player_v1/slide_slam.wav");
        if (c.Flat.Length() < 600f) p.Velocity += c.Facing.F * 400f;
        p.Velocity -= new Vector3(0f, 0f, 800f);
        c.Flag = true;
    }

    public override void Jump(ChampionPlayer c, ref MutatorHooks.PlayerJumpArgs args, bool fresh)
    {
        if (fresh && c.OnGround && Sliding(c) && Fast(c)) Qc.Sound(c.Player, SoundChannel.Player, "player_v1/slide_jump.wav");
    }

    public override void Think(ChampionPlayer c, float dt)
    {
        if (!c.OnGround) return;
        if (c.Flag)
        {
            c.Flag = false;
            Qc.Sound(c.Player, SoundChannel.Player, "player_v1/slide_impact.wav");
            Qc.Effect(QuakeEffectId.SmokeRing, c.Player.Origin, new Vector3(0f, 0f, 10f));
            if (SmbRules.Deathmatch == 0)
                Qc.RadiusDamage(c.Player, c.Player, 100f, QuakeDeath.HostName(QuakeDeathType.Crush), c.Player);
        }
        if (Sliding(c) && Fast(c) && !Qc.HasEffect(c.Player, QuakeStatusEffectId.PowerShield))
            Bash(c, 10f, 10f, 30f, 60f, 0.5f, QuakeDeathType.Shield, "player_v1/slide_slam.wav");
    }

    public override float Taken(ChampionPlayer c, Entity? inflictor, Entity? attacker, float damage, string type)
        => Sliding(c) && DeathTypes.BaseOf(type) == DeathTypes.Fall ? 0f : damage;

    /// <summary>Blood is fuel.</summary>
    public override void Killed(ChampionPlayer c, Entity victim)
    {
        if (Qc.IsMonster(victim)) Qc.Heal(c.Player, Math.Clamp(victim.MaxHealth > 0f ? victim.MaxHealth * 0.5f : 50f, 20f, 100f), ignoreMax: false);
    }
}

/// <summary>Enyo with wings and two guns. Jump climbs, the ability button dives.</summary>
public sealed class ValkyrieBehavior() : ChampionBehavior(QuakeChampionId.Valkyrie)
{
    private const float Friction = 3f, Accel = 15f, TopSpeed = 420f * 1.2f, Climb = 294f;

    public override void Activate(ChampionPlayer c)
    {
        c.Player.Velocity += new Vector3(0f, 0f, 350f);
        QuakeGame.ClearOnGround(c.Player);
        Qc.Sound(c.Player, SoundChannel.PlayerAuto, "player_enyo/wings.wav");
    }

    public override void Physics(ChampionPlayer c, ref GameHooks.PlayerPhysicsModifyArgs args)
    {
        Player p = c.Player;
        if (c.OnGround && !c.JumpDown) return;
        Axes v = Qc.View(p);
        Vector3 wish = v.F * p.MovementForward + v.R * p.MovementRight;
        float speed = MathF.Min(wish.Length(), TopSpeed);
        Vector3 dir = wish.LengthSquared() > 1f ? Vector3.Normalize(wish) : Vector3.Zero;
        Vector3 now = p.Velocity * MathF.Max(0f, 1f - Friction * args.Dt);
        float missing = speed - Vector3.Dot(now, dir);
        if (missing > 0f) now += dir * MathF.Min(missing, Accel * args.Dt * speed);
        if (c.JumpDown) now.Z = MathF.Max(now.Z, Climb);
        else if (c.AbilityHeld) now.Z = MathF.Min(now.Z, -Climb);
        p.Velocity = now;
        if (now.Z > 0f) QuakeGame.ClearOnGround(p);
    }
}

/// <summary>Quake 3 with the speed limit taken off: accelerates in the air like nobody else.</summary>
public sealed class ErebusBehavior() : ChampionBehavior(QuakeChampionId.Erebus)
{
    private const float RunSpeed = 360f;

    public override float SpeedScale(ChampionPlayer c) => RunSpeed / MathF.Max(1f, c.MaxSpeed / c.Def.SpeedScale);

    public override void Physics(ChampionPlayer c, ref GameHooks.PlayerPhysicsModifyArgs args) => args.AirAccelMultiplier *= 2f;
}

/// <summary>Knocks everybody over by walking into them. Only for people on the list.</summary>
public sealed class DingusBehavior() : ChampionBehavior(QuakeChampionId.Dingus)
{
    public override void Think(ChampionPlayer c, float dt)
    {
        if (c.LastVelocity.LengthSquared() > 1f)
            Bash(c, 1000f, 1000f, 20f, 50f, MathF.Max(0.05f, ChampionCvars.DingusTime.Value), QuakeDeathType.Crush, "player_dingus/oops.wav");
    }
}

/// <summary>Headbutts from a standing start.</summary>
public sealed class GoatBehavior() : ChampionBehavior(QuakeChampionId.Goat)
{
    public override void Ability(ChampionPlayer c)
    {
        if (!c.OnGround || c.Now < c.ActiveUntil || c.Flat.Length() > c.MaxSpeed * 0.3f) return;
        Leap(c, 700f, 100f, c.Def.ActiveDuration);
        c.Voice("goatling/idle6.wav");
    }

    public override void Think(ChampionPlayer c, float dt)
    {
        if (c.Now < c.ActiveUntil) Bash(c, 30f, 120f, 300f, 125f, 0.5f, QuakeDeathType.GoatBonk, "player_goat/bonk.wav");
    }

    internal static void Leap(ChampionPlayer c, float along, float up, float seconds)
    {
        c.Player.Velocity += c.Facing.F * along + new Vector3(0f, 0f, up);
        QuakeGame.ClearOnGround(c.Player);
        c.ActiveUntil = c.Now + seconds;
    }
}
