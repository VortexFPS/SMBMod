#nullable disable warnings
// Converted from common/monsters/monster/redstone_cube.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class RedstoneCubeScript
{
    internal const int AnimRcubeStand = 0;
    internal const int AnimRcubeWalk = 21;
    internal const int AnimRcubeAttack = 31;

    internal static void RcubeStand1(Ent self)
    {
        SetAnimofs(self, AnimRcubeStand, self.Walkframe + 1, RcubeStand1);
        self.Walkframe += 1;
        if (self.Walkframe >= 21)
            self.Walkframe = 0;
        AiStand(self);
    }

    internal static void RcubeWalk10(Ent self) { SetAnimofs(self, AnimRcubeWalk, 10, RcubeWalk1); AiWalk(self, 4); }
    internal static void RcubeWalk9(Ent self) { SetAnimofs(self, AnimRcubeWalk, 9, RcubeWalk10); AiWalk(self, 3); }
    internal static void RcubeWalk8(Ent self) { SetAnimofs(self, AnimRcubeWalk, 8, RcubeWalk9); AiWalk(self, 3); MonsterFootstep(self, false); }
    internal static void RcubeWalk7(Ent self) { SetAnimofs(self, AnimRcubeWalk, 7, RcubeWalk8); AiWalk(self, 8); }
    internal static void RcubeWalk6(Ent self) { SetAnimofs(self, AnimRcubeWalk, 6, RcubeWalk7); AiWalk(self, 6); }
    internal static void RcubeWalk5(Ent self) { SetAnimofs(self, AnimRcubeWalk, 5, RcubeWalk6); AiWalk(self, 4); MonsterFootstep(self, false); }
    internal static void RcubeWalk4(Ent self) { SetAnimofs(self, AnimRcubeWalk, 4, RcubeWalk5); AiWalk(self, 3); }
    internal static void RcubeWalk3(Ent self) { SetAnimofs(self, AnimRcubeWalk, 3, RcubeWalk4); AiWalk(self, 6); MonsterFootstep(self, false); }
    internal static void RcubeWalk2(Ent self) { SetAnimofs(self, AnimRcubeWalk, 2, RcubeWalk3); AiWalk(self, 8); }
    internal static void RcubeWalk1(Ent self) { SetAnimofs(self, AnimRcubeWalk, 1, RcubeWalk2); AiWalk(self, 4); }
    internal static void RcubeRun10(Ent self) { SetAnimofs(self, AnimRcubeWalk, 10, RcubeRun1); AiRun(self, 20); }
    internal static void RcubeRun9(Ent self) { SetAnimofs(self, AnimRcubeWalk, 9, RcubeRun10); AiRun(self, 26); }
    internal static void RcubeRun8(Ent self) { SetAnimofs(self, AnimRcubeWalk, 8, RcubeRun9); AiRun(self, 26); MonsterFootstep(self, false); }
    internal static void RcubeRun7(Ent self) { SetAnimofs(self, AnimRcubeWalk, 7, RcubeRun8); AiRun(self, 23); }
    internal static void RcubeRun6(Ent self) { SetAnimofs(self, AnimRcubeWalk, 6, RcubeRun7); AiRun(self, 20); }
    internal static void RcubeRun5(Ent self) { SetAnimofs(self, AnimRcubeWalk, 5, RcubeRun6); AiRun(self, 16); MonsterFootstep(self, false); }
    internal static void RcubeRun4(Ent self) { SetAnimofs(self, AnimRcubeWalk, 4, RcubeRun5); AiRun(self, 23); }
    internal static void RcubeRun3(Ent self) { SetAnimofs(self, AnimRcubeWalk, 3, RcubeRun4); AiRun(self, 13); MonsterFootstep(self, false); }
    internal static void RcubeRun2(Ent self) { SetAnimofs(self, AnimRcubeWalk, 2, RcubeRun3); AiRun(self, 20); }
    internal static void RcubeRun1(Ent self) { SetAnimofs(self, AnimRcubeWalk, 1, RcubeRun2); AiRun(self, 16); }
    internal static void RcubeAtk15(Ent self) { SetAnimofs(self, AnimRcubeAttack, 15, RcubeRun1); }
    internal static void RcubeAtk14(Ent self) { SetAnimofs(self, AnimRcubeAttack, 14, RcubeAtk15); }
    internal static void RcubeAtk13(Ent self) { SetAnimofs(self, AnimRcubeAttack, 13, RcubeAtk14); }
    internal static void RcubeAtk12(Ent self) { SetAnimofs(self, AnimRcubeAttack, 12, RcubeAtk13); }
    internal static void RcubeAtk11(Ent self) { SetAnimofs(self, AnimRcubeAttack, 11, RcubeAtk12); }
    internal static void RcubeAtk10(Ent self) { SetAnimofs(self, AnimRcubeAttack, 10, RcubeAtk11); }
    internal static void RcubeAtk9(Ent self) { SetAnimofs(self, AnimRcubeAttack, 9, RcubeAtk10); AiCharge(self, 1); }
    internal static void RcubeAtk8(Ent self) { SetAnimofs(self, AnimRcubeAttack, 8, RcubeAtk9); AiCharge(self, 3); }
    internal static void RcubeAtk7(Ent self) { SetAnimofs(self, AnimRcubeAttack, 7, RcubeAtk8); AiCharge(self, 1); }

    internal static void RcubeAtk6(Ent self)
    {
        SetAnimofs(self, AnimRcubeAttack, 6, RcubeAtk7);
        AiCharge(self, 4);
        AiMelee(self, DeathType.RedstoneCube, 60, true);
    }

    internal static void RcubeAtk5(Ent self)
    {
        SetAnimofs(self, AnimRcubeAttack, 5, RcubeAtk6);
        AiCharge(self, 2);
        AiMelee(self, DeathType.RedstoneCube, 60, true);
    }

    internal static void RcubeAtk4(Ent self)
    {
        SetAnimofs(self, AnimRcubeAttack, 4, RcubeAtk5);
        AiCharge(self, 3);
        WParryTrigger(self, 0);
        MonsterFootstep(self, false);
    }

    internal static void RcubeAtk3(Ent self) { SetAnimofs(self, AnimRcubeAttack, 3, RcubeAtk4); AiCharge(self, 4); }
    internal static void RcubeAtk2(Ent self) { SetAnimofs(self, AnimRcubeAttack, 2, RcubeAtk3); AiCharge(self, 7); }
    internal static void RcubeAtk1(Ent self) { SetAnimofs(self, AnimRcubeAttack, 1, RcubeAtk2); AiCharge(self, 0); }
    internal static void RcubePain(Ent self, Ent attacker, float damage, string deathtype) { }

    internal static void RcubeDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                SpawnExplosion(ExplodeBig, CenterOrViewOfs(self), "weapons/r_exp3b.wav");
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        float r = Random();
        if (r < 0.33f)
            PlaySound(self, ChVoice, "redstone_cube/lavaburst1.wav", 1, AttnNorm);
        else if (r < 0.66f)
            PlaySound(self, ChVoice, "redstone_cube/lavaburst2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "redstone_cube/lavaburst3.wav", 1, AttnNorm);
        Ent gib = ThrowGib(self, inflictor, "progs/redstone_cube.mdl", self.Health);
        SetSize(gib, self.Mins, self.Maxs);
        gib.Skin = 1;
        Delete(self);
    }

    internal static void SpawnMonsterRedstoneCube(Ent self) { MonsterStart(self, true, Monsters.RedstoneCube); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 80;
        actor.Gibhealth = -40;
        actor.ThStand = RcubeStand1;
        actor.ThWalk = RcubeWalk1;
        actor.ThRun = RcubeRun1;
        actor.ThMelee = RcubeAtk1;
        actor.ThPain = RcubePain;
        actor.ThDie = RcubeDie;
        actor.Skin = 0;
        actor.Stepc1 = "redstone_cube/walk1.wav";
        actor.Stepc2 = "redstone_cube/walk2.wav";
        actor.Stepc3 = "redstone_cube/walk3.wav";
        actor.Stepc4 = "redstone_cube/walk4.wav";
        actor.Stepc5 = "redstone_cube/walk1.wav";
        actor.Steptype = FsTypecustom;
        return true;
    }
}
