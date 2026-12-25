#nullable disable warnings
// Converted from common/monsters/monster/twins.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class TwinsScript
{
    internal static Vector3 TwinsArrive(Ent self, Vector3 point, float maximalDistance)
    {
        float distance = Bound(0.001f, VLen(self.Origin - point), maximalDistance);
        Vector3 direction = Normalize(point - self.Origin);
        return direction * (distance / maximalDistance);
    }

    internal static Vector3 TwinsRepel(Ent self, Vector3 point, float maximalDistance)
    {
        float distance = Bound(0.001f, VLen(self.Origin - point), maximalDistance);
        Vector3 direction = Normalize(self.Origin - point);
        return direction * (1 - (distance / maximalDistance));
    }

    internal static Vector3 TwinsFlock(Ent self, float radius, float standoff, float separationForce, float flockForce)
    {
        Vector3 push = Vector3.Zero;
        Vector3 pull = Vector3.Zero;
        float ccount = 0;
        if (self.Buddy && VLen(self.Origin - self.Buddy.Origin) <= radius)
        {
            ccount += 1;
            push += TwinsRepel(self, self.Buddy.Origin, standoff) * separationForce;
            pull += TwinsArrive(self, self.Buddy.Origin + self.Buddy.Velocity, radius) * flockForce;
        }
        float pullscale = ccount != 0 ? (1 / ccount) : 0;
        return push + (pull * pullscale);
    }

    internal static void TwinsAnim(Ent self)
    {
        if (Time < self.AnimFinished)
            return;
        self.AnimFinished = Time + FramePeriod;
        float framecount = 19;
        if (self.Bosswave >= 1)
            framecount = 3;
        self.Walkframe += 1;
        if (self.Walkframe > framecount)
            self.Walkframe = 0;
        self.Frame = self.Walkframe;
    }

    internal static void TwinsMove(Ent self, Vector3 goal, float velmax, float turnrate)
    {
        float vel = VLen(self.Velocity);
        if (vel == 0)
            vel = 1;
        Vector3 newdir = AiSteerto(self, goal, turnrate);
        self.Velocity = newdir * vel;
        if (self.Buddy)
            self.Velocity += TwinsFlock(self, Cvars.TwinsFlockRadius, Cvars.TwinsFlockStandoff, Cvars.TwinsFlockSeparationForce, Cvars.TwinsFlockForce);
        AiAccelerate(self, FrameTime, Normalize(self.Velocity), vel, velmax, 0.25f);
    }

    internal static void TwinsBrake(Ent self, float brakespeed)
    {
        Vector3 dir = Normalize(self.Velocity);
        brakespeed = Max(0, VLen(self.Velocity) - brakespeed);
        self.Velocity = dir * brakespeed;
    }

    internal static void TwinsSetangle(Ent self, Vector3 goal)
    {
        Vector3 myorg = CenterOrViewOfs(self);
        Vector3 ideal = VecToAngles(Normalize(goal - myorg));
        if (self.Angles == ideal)
            return;
        float angspeed = self.YawSpeed;
        ideal -= self.Angles;
        self.Angles = self.Angles with { X = self.Angles.X + Bound(-angspeed, AngleMods(ideal.X), angspeed) };
        self.Angles = self.Angles with { Y = self.Angles.Y + Bound(-angspeed, AngleMods(ideal.Y), angspeed) };
        self.Angles = self.Angles with { Z = self.Angles.Z + Bound(-angspeed, AngleMods(ideal.Z), angspeed) };
    }

    internal static Ent TwinsPickmovegoal(Ent self)
    {
        if (self.Enemy)
            return self.Enemy;
        else if (self.Charmer)
            return self.Charmer;
        else if (self.Movetarget)
            return self.Movetarget;
        else if (self.Goalentity.Classname != "path_corner")
            return World;
        return self.Goalentity;
    }

    internal static void SpawnMonsterTwins(Ent self) { MonsterStart(self, true, Monsters.Twins); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        Ent spaz = ControllerCreate(actor, SpawnEntity(), Monsters.Spazmatism);
        Ent ret = ControllerCreate(actor, SpawnEntity(), Monsters.Retinazer);
        spaz.Buddy = ret;
        ret.Buddy = spaz;
        TetherSetup(spaz, ret, TetherFlesh, 9);
        return true;
    }
}
