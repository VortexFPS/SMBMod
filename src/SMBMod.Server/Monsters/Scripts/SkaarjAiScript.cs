#nullable disable warnings
// Converted from common/monsters/monster/skaarj_ai.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class SkaarjAiScript
{
    internal const int SkStRun = 1;
    internal const int SkStRunfire = 2;
    internal const int SkStRunCharge = 3;
    internal const int SkStRunfireCharge = 4;
    internal const int SkStFight = 5;
    internal const int SkStDodgeLeft = 6;
    internal const int SkStDodgeRight = 7;
    internal const int SkStStrafeLeft = 8;
    internal const int SkStStrafeRight = 9;
    internal const int SkStStrafefireLeft = 10;
    internal const int SkStStrafefireRight = 11;

    internal static bool SkCheckprojectiles(Ent self)
    {
        if (Time < self.SkDodgeFinished)
            return false;
        self.SkDodgeFinished = Time + 1;
        Ent e = FindRadius(self.Origin, 512);
        while (e)
        {
            if ((e.Flags & FlProjectile) != 0)
            {
                if (e.Owner == self.Enemy)
                {
                    Vector3 missiledir = Normalize(e.Velocity);
                    TraceLine(e.Origin, e.Origin + missiledir * 1000, 0, e);
                    if (trace_fraction < 1)
                    {
                        if (trace_ent == self)
                        {
                            if (Random() < 0.5f)
                                SkaarjScript.SkaarjLeftdodge1(self);
                            else
                                SkaarjScript.SkaarjRightdodge1(self);
                            return true;
                        }
                    }
                }
            }
            e = e.Chain;
        }
        return false;
    }

    internal static bool SkCheckenemy(Ent self)
    {
        if (self.Enemy.Health <= 0 || (self.Enemy.Flags & FlNotarget) != 0)
        {
            self.Enemy = World;
            if (self.Oldenemy.Health > 0)
            {
                self.Enemy = self.Oldenemy;
                HuntTarget(self);
            }
            else
            {
                if (self.Movetarget)
                    self.ThWalk?.Invoke(self);
                else
                    self.ThStand?.Invoke(self);
                return false;
            }
        }
        self.ShowHostile = Time + 1;
        self.EnemyVisible = Visible(self, self.Enemy);
        if (self.EnemyVisible)
            self.SearchTime = Time + 5;
        if (Coop && self.SearchTime < Time)
        {
            if (FindTarget(self))
                return false;
        }
        return true;
    }

    internal static bool SkCheckrefire(Ent self)
    {
        Vector3 enemydist = (self.Origin + self.ViewOfs - self.Enemy.Origin - self.Enemy.ViewOfs);
        float rnd = Random();
        return ((VLen(enemydist) < 200 && rnd < 0.3f) || (VLen(enemydist) >= 200 && rnd < 0.7f));
    }

    internal static bool SkCheckrunfire(Ent self)
    {
        return (Random() < 0.2f);
    }

    internal static bool SkTrycharge(Ent self)
    {
        if (VLen(self.Origin + self.ViewOfs - self.Enemy.Origin - self.Enemy.ViewOfs) < 200)
        {
            SetThink(self, SkaarjScript.SkaarjRunCharge1);
            return true;
        }
        return false;
    }

    internal static bool SkTryrun(Ent self)
    {
        if (VLen(self.Origin + self.ViewOfs - self.Enemy.Origin - self.Enemy.ViewOfs) < 200)
        {
            SetThink(self, SkaarjScript.SkaarjRun1);
            return true;
        }
        return false;
    }

    internal static bool SkTrymelee(Ent self)
    {
        if (VLen(self.Origin + self.ViewOfs - self.Enemy.Origin - self.Enemy.ViewOfs) < 80)
        {
            SetThink(self, SkaarjScript.SkaarjMelee);
            return true;
        }
        return false;
    }

    internal static bool SkTryspin(Ent self)
    {
        if (VLen(self.Origin + self.ViewOfs - self.Enemy.Origin - self.Enemy.ViewOfs) < 80)
        {
            SetThink(self, SkaarjScript.SkaarjSpin1);
            return true;
        }
        return false;
    }

    internal static void SkFight(Ent self, float dist)
    {
        if (!SkCheckenemy(self))
            return;
        self.EnemyRange = Range(self, self.Enemy);
        self.EnemyYaw = VecToYaw(self.Enemy.Origin - self.Origin);
        MakeVectors(self.Angles);
        Vector3 vec = Normalize(self.Enemy.Origin - self.Origin);
        if (Dot(vec, v_forward) < 0.7f)
        {
            self.SkStrafeFinished = Time + 2 + Random() * 2;
            if (Dot(vec, v_right) > 0)
                SetThink(self, SkaarjScript.SkaarjStraferightFr1);
            else
                SetThink(self, SkaarjScript.SkaarjStrafeleftFr1);
            return;
        }
        if (SkTrymelee(self))
            return;
        if (SkTryrun(self))
            return;
        if (Time > self.SkaarjFightFinished)
        {
            SkaarjScript.SkaarjRun1(self);
            return;
        }
        if (CheckAnyAttack(self))
            return;
        if (SkCheckprojectiles(self))
            return;
        if (dist != 0)
            TMovetogoal(self, dist);
    }

    internal static void SkSide(Ent self, float dist, float yaw)
    {
        self.IdealYaw = VecToYaw(self.Enemy.Origin - self.Origin);
        Changeyaw(self);
        TWalkmove(self, self.IdealYaw + yaw, dist);
    }

    internal static void SkStrafe(Ent self, float dist, float yaw)
    {
        if (SkCheckprojectiles(self))
            return;
        SkTrymelee(self);
        SkSide(self, dist, yaw);
        if (Time > self.SkStrafeFinished)
            SetThink(self, SkaarjScript.SkaarjFight);
    }

    internal static void SkRunCharge(Ent self, float dist)
    {
        if (!SkCheckenemy(self))
            return;
        MakeVectors(self.Angles);
        self.EnemyRange = Range(self, self.Enemy);
        self.EnemyYaw = VecToYaw(self.Enemy.Origin - self.Origin);
        Vector3 enemyDir = Normalize(self.Enemy.Origin - self.Origin);
        if (VLen(self.Origin + self.ViewOfs - self.Enemy.Origin - self.Enemy.ViewOfs) < 120 && self.AttackFinished < Time)
        {
            if (Dot(enemyDir, v_forward) > 0.5f)
            {
                SkaarjScript.SkaarjLunge1(self);
                return;
            }
            else
                SkTrymelee(self);
        }
        TMovetogoal(self, dist);
    }

    internal static void SkRun(Ent self, float dist)
    {
        if (!SkCheckenemy(self))
            return;
        self.IdealYaw = VecToYaw(self.Enemy.Origin - self.Origin);
        Changeyaw(self);
        if (SkTrycharge(self))
            return;
        if (SkCheckprojectiles(self))
            return;
        if (Time > self.SkStrafeFinished)
        {
            self.SkStrafeYaw = Crandom() * 100;
            if (Random() < 0.30f)
                self.SkStrafeYaw *= -1;
            self.SkStrafeFinished = Time + 0.3f;
        }
        TWalkmove(self, self.IdealYaw + self.SkStrafeYaw, dist);
    }
}
