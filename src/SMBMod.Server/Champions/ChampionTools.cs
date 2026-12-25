using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay.Damage;
using VortexArena.Common.Math;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Services;

namespace SMBMod.Server.Champions;

/// <summary>What several champions share: finding enemies, bumping into them, throwing things.</summary>
public static class ChampionTools
{
    /// <summary>Who a champion's attacks may hurt: living players and monsters that are not friends.</summary>
    public static bool Foe(Entity target, Entity owner)
        => target != owner && (Qc.IsPlayer(target) || Qc.IsMonster(target)) && Qc.IsAlive(target) && Qc.Damageable(target)
            && Qc.ValidTarget(target, owner);

    public static IEnumerable<Entity> Foes(Entity owner, Vector3 center, float radius, bool sight = false)
        => Qc.InRadius(center, radius).Where(it => Foe(it, owner) && (!sight || Qc.CanDamage(it, center, owner)));

    public static bool IsBoss(Entity e) => (e.Smb().Traits & TargetTraits.Boss) != 0;

    /// <summary>Too heavy to be thrown around.</summary>
    public static bool IsFixed(Entity e) => (e.Smb().Traits & (TargetTraits.Boss | TargetTraits.Stationary)) != 0;

    /// <summary>Throws something along a direction; small targets fly further.</summary>
    public static void Push(Entity target, Vector3 forward, float along, float up)
    {
        if (IsFixed(target)) return;
        float share = 100f / MathF.Max(1f, (target.Maxs - target.Mins).Length());
        target.Velocity = forward * (along * share) + new Vector3(0f, 0f, up * share);
        Qc.LeaveGround(target);
    }

    /// <summary>The sparkle of a teleport.</summary>
    public static void Flash(Vector3 origin) => EffectEmitter.EmitByEffectInfoName("TE_TELEPORT", origin, Vector3.Zero, 1);

    /// <summary>Enemies whose body meets the player's.</summary>
    public static List<Entity> Touching(ChampionPlayer c, float margin = 3f)
    {
        Player p = c.Player;
        Vector3 low = p.Origin + p.Mins - new Vector3(margin), high = p.Origin + p.Maxs + new Vector3(margin);
        List<Entity> found = [];
        foreach (Entity it in Foes(p, p.Origin, 192f))
        {
            Vector3 a = it.Origin + it.Mins, b = it.Origin + it.Maxs;
            if (a.X <= high.X && b.X >= low.X && a.Y <= high.Y && b.Y >= low.Y && a.Z <= high.Z && b.Z >= low.Z) found.Add(it);
        }
        return found;
    }

    /// <summary>Runs into enemies in front: hurts each one at most every <paramref name="again"/> seconds and throws it.</summary>
    public static int Bash(ChampionPlayer c, float damage, float undead, float along, float up, float again, QuakeDeathType cause = QuakeDeathType.Crush,
        string sound = "")
    {
        int hits = 0;
        Vector3 forward = c.Facing.F;
        foreach (Entity it in Touching(c))
        {
            Vector3 to = (it.Origin - c.Player.Origin) with { Z = 0f };
            if (to.LengthSquared() > 1f && Vector3.Dot(Vector3.Normalize(to), forward) < 0.3f || !c.MayBump(it, again)) continue;
            Push(it, forward, along, up);
            QuakeGame.Hurt(it, c.Player, c.Player, Qc.IsUndead(it) ? undead : damage, cause);
            if (sound.Length != 0) Qc.HitSound(c.Player, sound);
            hits++;
        }
        return hits;
    }

    /// <summary>Lands on an enemy's head: hurts it and bounces off. Holding jump bounces higher.</summary>
    public static bool Stomp(ChampionPlayer c, float damage, float undead, float bounce, float highBounce, string sound)
    {
        Player p = c.Player;
        if (c.LastVelocity.Z >= 0f && p.Velocity.Z >= 0f && !c.OnGround) return false;
        foreach (Entity it in Touching(c))
        {
            if (p.Origin.Z + p.Mins.Z < it.Origin.Z + it.Maxs.Z - 5f || !c.MayBump(it, 0.1f)) continue;
            QuakeGame.Hurt(it, p, p, Qc.IsUndead(it) ? undead : damage, QuakeDeathType.Crush);
            Qc.Sound(p, SoundChannel.Item, sound);
            p.Velocity = p.Velocity with { Z = c.JumpHeld ? highBounce : bounce };
            QuakeGame.ClearOnGround(p);
            return true;
        }
        return false;
    }

    /// <summary>A thing thrown by an ability. It ignores its thrower and everybody the thrower may not hurt.</summary>
    public static Entity Throw(ChampionPlayer c, string className, string model, Vector3 origin, Vector3 velocity, QuakeDeathType cause, float damage,
        float life, MoveType move = MoveType.Toss, float halfSize = 0f, Action<Entity, Entity>? touch = null, Action<Entity>? expire = null,
        QuakeProjectileId look = QuakeProjectileId.None)
    {
        Entity p = QuakeProjectileManager.Launch(new Shot(c.Player, QuakeWeaponId.None, origin, velocity)
        {
            ClassName = className,
            Model = model,
            Look = look,
            Move = move,
            HalfSize = halfSize,
            Life = life,
            Damage = damage,
            DeathType = QuakeDeath.HostName(cause),
            Touch = touch ?? Hit,
            Expire = expire,
        });
        c.Module.Track(p);
        return p;
    }

    /// <summary>Hurts what it touches once, then is gone.</summary>
    public static void Hit(Entity projectile, Entity other)
    {
        if (projectile.Owner is { } owner && Foe(other, owner)) QuakeProjectileManager.HitDirect(projectile, other, projectile.Smb().Dmg);
        Qc.Remove(projectile);
    }

    /// <summary>A thing an ability leaves in the world, thinking every tenth of a second until its time is up.</summary>
    public static Entity Place(ChampionPlayer c, string className, string model, Vector3 origin, float life, Action<Entity>? think = null,
        float every = 0.1f)
    {
        Entity e = Qc.Spawn(className, origin, c.Player);
        if (model.Length != 0) Api.Entities.SetModel(e, model);
        float until = Qc.Time + life;
        Qc.ThinkIn(e, every, Tick);
        c.Module.Track(e);
        return e;

        void Tick(Entity self)
        {
            if (Qc.Time >= until) { Qc.Remove(self); return; }
            think?.Invoke(self);
            if (!self.IsFreed) Qc.ThinkIn(self, every, Tick);
        }
    }

    /// <summary>Flies up while the ability button is held and there is fuel; the tank fills on the ground.</summary>
    public static void Jetpack(ChampionPlayer c, float dt, float cost, float maxUp, float side, float sideAccel, float upAccel, bool climbs)
    {
        Player p = c.Player;
        if (c.OnGround)
        {
            c.Fuel = 100f;
            c.Flag = false;
            if (!c.AbilityHeld || !climbs) return;
        }
        c.Flag = c.AbilityHeld && c.Fuel > 0f && p.WaterLevel < 2;
        if (!c.Flag) return;
        c.Fuel = MathF.Max(0f, c.Fuel - cost * dt);
        Vector3 wish = MathF.Abs(p.MovementForward) + MathF.Abs(p.MovementRight) > 0f ? c.WishDirection : Vector3.Zero;
        Vector3 flat = c.Flat + wish * (sideAccel * dt);
        if (flat.Length() > side && flat.Length() > c.Flat.Length()) flat = Vector3.Normalize(flat) * MathF.Max(side, c.Flat.Length());
        float z = p.Velocity.Z;
        if (z < maxUp) z = MathF.Min(maxUp, z + upAccel * dt);
        p.Velocity = flat with { Z = z };
        QuakeGame.ClearOnGround(p);
        c.ActiveUntil = c.Now + 0.1f;
    }
}
