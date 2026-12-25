using System.Numerics;
using SMBMod.Server.StatusEffects;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Services;

namespace SMBMod.Server.Weapons;

/// <summary>Things a player drops in front of them that then stand on the floor: cannon, chimes, nuke, mushroom.</summary>
public static class Deployed
{
    internal static float Gravity => Api.Cvars.GetFloat("sv_gravity") is > 0f and var g ? g : 800f;

    /// <summary>
    /// Drops an object. It has three seconds to find a floor, or it is gone. <paramref name="landed"/> runs once, on the floor.
    /// </summary>
    public static Entity Drop(Entity owner, QuakeWeaponId weapon, string className, string model, float forward, float up, Action<Entity> landed)
    {
        Axes v = Qc.View(owner);
        Entity e = Qc.Spawn(className + "_projectile", owner.Origin + owner.ViewOfs * 0.75f, owner);
        SmbState s = e.Smb();
        s.Weapon = weapon;
        s.DeathType = Qc.DeathTypeOf(weapon);
        s.ClipGroup = owner.Smb().ClipGroup;
        Api.Entities.SetModel(e, model);
        Api.Entities.SetSize(e, new Vector3(-16f), new Vector3(16f, 16f, 32f));
        e.Solid = Solid.Trigger;
        e.DpHitContentsMask = Qc.ContentsSolid;
        e.MoveType = MoveType.Toss;
        e.Velocity = v.F * forward + v.U * up;
        e.Angles = new Vector3(0f, Qc.ViewAngles(owner).Y, 0f);
        float until = Qc.Time + 3f;
        Qc.ThinkIn(e, 0.05f, Wait);
        return e;

        void Wait(Entity self)
        {
            if (self.OnGround)
            {
                self.ClassName = className;
                self.Velocity = Vector3.Zero;
                landed(self);
                return;
            }
            if (Qc.Time >= until) Qc.Remove(self);
            else Qc.ThinkIn(self, 0.02f, Wait);
        }
    }

    /// <summary>The weapon is the thing that was dropped: gone from the player's hands unless they are a sharpshooter.</summary>
    public static void Spend(WeaponContext c)
    {
        if (!Qc.IsPlayer(c.Actor) || Qc.HasEffect(c.Actor, QuakeStatusEffectId.SharpShooter)) return;
        QuakeWeaponRegistry.Take(c.Actor, c.Weapon);
    }

    /// <summary>Follows a thrown box until it meets something (<c>tracetoss</c>). Returns false when it starts in a wall.</summary>
    public static bool Toss(Vector3 from, Vector3 velocity, Vector3 mins, Vector3 maxs, Entity? ignore, out Vector3 end)
    {
        end = from;
        const float step = 0.05f;
        for (int i = 0; i < 200; i++)
        {
            Vector3 next = end + velocity * step - new Vector3(0f, 0f, 0.5f * Gravity * step * step);
            velocity.Z -= Gravity * step;
            TraceResult t = Api.Trace.Trace(end, mins, maxs, next, MoveFilter.WorldOnly, ignore);
            if (i == 0 && t.StartSolid) return false;
            end = t.EndPos;
            if (t.Fraction >= 1f) continue;
            if (t.PlaneNormal.Z > 0.7f) return true;
            // Against a wall it slides down.
            velocity -= t.PlaneNormal * Vector3.Dot(velocity, t.PlaneNormal);
        }
        return true;
    }

    /// <summary>The floor under a point.</summary>
    public static Vector3 Floor(Vector3 from) => Qc.Trace(from, from - new Vector3(0f, 0f, 8192f), null, MoveFilter.WorldOnly).EndPos;

    /// <summary>Players this helper may heal: everyone in cooperative play, only its owner in deathmatch.</summary>
    internal static bool Friend(Entity it, Entity? owner) => Qc.IsPlayer(it) && Qc.IsAlive(it) && (SmbRules.Deathmatch == 0 || it == owner);
}
