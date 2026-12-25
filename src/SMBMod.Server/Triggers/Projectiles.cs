using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Triggers;

/// <summary>What a trap can shoot.</summary>
public enum TrapShot : byte
{
    Spike,
    SuperSpike,
    LavaSpike,
    SuperLavaSpike,
    Laser,
    LavaBall,
    Rocket,
    Fireball,
}

/// <summary>The projectiles of traps.</summary>
public sealed class TrapProjectiles(QuakeGame game)
{
    private const float ExplosionDamage = 120f;

    private readonly HashSet<Entity> _flying = [];

    public IReadOnlyCollection<Entity> Flying => _flying;

    private readonly record struct Shot(string Model, float Speed, float Damage, float Lifetime, bool Explodes, string HitSound);

    private static Shot Of(TrapShot kind) => kind switch
    {
        TrapShot.Spike => new("progs/spike.mdl", 500f, 9f, 6f, false, "weapons/tink1.wav"),
        TrapShot.SuperSpike => new("progs/s_spike.mdl", 500f, 18f, 6f, false, "weapons/tink1.wav"),
        TrapShot.LavaSpike => new("progs/lspike.mdl", 500f, 15f, 6f, false, "weapons/tink1.wav"),
        TrapShot.SuperLavaSpike => new("progs/lspike.mdl", 500f, 30f, 6f, false, "weapons/tink1.wav"),
        TrapShot.Laser => new("progs/laser.mdl", 600f, 15f, 5f, false, "enforcer/enfstop.wav"),
        TrapShot.LavaBall => new("progs/lavarock.mdl", 300f, 110f, 5f, true, "weapons/r_exp3.wav"),
        TrapShot.Fireball => new("progs/lavaball.mdl", 1000f, 40f, 5f, true, "weapons/r_exp3.wav"),
        _ => new("progs/missile.mdl", 1000f, 110f, 5f, true, "weapons/r_exp3.wav"),
    };

    public Entity Fire(TrapShot kind, Entity source, Vector3 origin, Vector3 direction)
    {
        Shot shot = Of(kind);
        Entity missile = Launch(source, origin, direction * shot.Speed, shot.Model, shot.Lifetime, (self, other) => Hit(self, other, source, shot));
        if (shot.Explodes)
            Api.Entities.SetSize(missile, new Vector3(-4f), new Vector3(4f));
        if (kind == TrapShot.LavaBall)
            missile.AVelocity = new Vector3(0f, 0f, 400f);
        return missile;
    }

    /// <summary>Lets something fly until it hits; the touch decides what then happens.</summary>
    public Entity Launch(Entity source, Vector3 origin, Vector3 velocity, string model, float lifetime, Action<Entity, Entity> touch)
    {
        Entity missile = Api.Entities.Spawn();
        missile.ClassName = "trap_projectile";
        missile.Owner = source;
        missile.MoveType = MoveType.FlyMissile;
        missile.Solid = Solid.BBox;
        Api.Entities.SetModel(missile, model);
        Api.Entities.SetSize(missile, Vector3.Zero, Vector3.Zero);
        Api.Entities.SetOrigin(missile, origin);
        missile.Velocity = velocity;
        missile.Angles = QMath.VecToAngles(velocity);
        missile.Touch = (self, other) => touch(self, other);
        missile.Think = Remove;
        missile.NextThink = QuakeGame.Now + lifetime;
        _flying.Add(missile);
        return missile;
    }

    private void Hit(Entity missile, Entity other, Entity source, Shot shot)
    {
        if (other == source || other.Solid == Solid.Trigger)
            return;
        if (Api.Trace.PointContents(missile.Origin) == (int)Contents.Sky)
        {
            Remove(missile);
            return;
        }
        if (other.TakeDamage != DamageMode.No)
            QuakeGame.Hurt(other, missile, source, shot.Damage, QuakeDeathType.Trap);
        if (shot.Explodes)
        {
            game.Combat.SplashDamage(missile, source, ExplosionDamage, other, QuakeDeathType.Trap);
            game.Combat.Explode(missile.Origin, missile);
        }
        else
        {
            game.Particles(other.TakeDamage != DamageMode.No ? SmbParticleKind.Blood : SmbParticleKind.Spike, missile.Origin);
            Api.Sound.PlayAt(missile.Origin, SoundChannel.Auto, shot.HitSound, 1f, SoundLevels.AttenNorm);
        }
        Remove(missile);
    }

    public void Remove(Entity missile)
    {
        if (_flying.Remove(missile) && !missile.IsFreed)
            Api.Entities.Remove(missile);
    }

    public void Clear()
    {
        foreach (Entity missile in _flying.ToArray())
            Remove(missile);
    }
}
