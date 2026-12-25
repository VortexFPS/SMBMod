#nullable disable warnings
// Converted from common/monsters/monster/drole.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class DroleScript
{
    internal const int AnimDroleStandA = 0;
    internal const int AnimDroleStandB = 30;
    internal const int AnimDroleStandC = 70;
    internal const int AnimDroleMagic = 100;
    internal const int AnimDroleWalk = 109;
    internal const int AnimDroleJump = 117;
    internal const int AnimDroleRun = 123;
    internal const int AnimDrolePain = 131;
    internal const int AnimDroleClawR = 132;
    internal const int AnimDroleClawL = 148;
    internal const int AnimDroleDeath = 164;
    internal const int AnimDroleBase = 190;

    internal static void DroleStandA30(Ent self) { SetAnimofs(self, AnimDroleStandA, 30, DroleStandC1); AiStand(self); }
    internal static void DroleStandA29(Ent self) { SetAnimofs(self, AnimDroleStandA, 29, DroleStandA30); AiStand(self); }
    internal static void DroleStandA28(Ent self) { SetAnimofs(self, AnimDroleStandA, 28, DroleStandA29); AiStand(self); }
    internal static void DroleStandA27(Ent self) { SetAnimofs(self, AnimDroleStandA, 27, DroleStandA28); AiStand(self); }
    internal static void DroleStandA26(Ent self) { SetAnimofs(self, AnimDroleStandA, 26, DroleStandA27); AiStand(self); }
    internal static void DroleStandA25(Ent self) { SetAnimofs(self, AnimDroleStandA, 25, DroleStandA26); AiStand(self); }
    internal static void DroleStandA24(Ent self) { SetAnimofs(self, AnimDroleStandA, 24, DroleStandA25); AiStand(self); }
    internal static void DroleStandA23(Ent self) { SetAnimofs(self, AnimDroleStandA, 23, DroleStandA24); AiStand(self); }
    internal static void DroleStandA22(Ent self) { SetAnimofs(self, AnimDroleStandA, 22, DroleStandA23); AiStand(self); }
    internal static void DroleStandA21(Ent self) { SetAnimofs(self, AnimDroleStandA, 21, DroleStandA22); AiStand(self); }
    internal static void DroleStandA20(Ent self) { SetAnimofs(self, AnimDroleStandA, 20, DroleStandA21); AiStand(self); }
    internal static void DroleStandA19(Ent self) { SetAnimofs(self, AnimDroleStandA, 19, DroleStandA20); AiStand(self); }
    internal static void DroleStandA18(Ent self) { SetAnimofs(self, AnimDroleStandA, 18, DroleStandA19); AiStand(self); }
    internal static void DroleStandA17(Ent self) { SetAnimofs(self, AnimDroleStandA, 17, DroleStandA18); AiStand(self); }
    internal static void DroleStandA16(Ent self) { SetAnimofs(self, AnimDroleStandA, 16, DroleStandA17); AiStand(self); }
    internal static void DroleStandA15(Ent self) { SetAnimofs(self, AnimDroleStandA, 15, DroleStandA16); AiStand(self); }
    internal static void DroleStandA14(Ent self) { SetAnimofs(self, AnimDroleStandA, 14, DroleStandA15); AiStand(self); }
    internal static void DroleStandA13(Ent self) { SetAnimofs(self, AnimDroleStandA, 13, DroleStandA14); AiStand(self); }
    internal static void DroleStandA12(Ent self) { SetAnimofs(self, AnimDroleStandA, 12, DroleStandA13); AiStand(self); }
    internal static void DroleStandA11(Ent self) { SetAnimofs(self, AnimDroleStandA, 11, DroleStandA12); AiStand(self); }
    internal static void DroleStandA10(Ent self) { SetAnimofs(self, AnimDroleStandA, 10, DroleStandA11); AiStand(self); }
    internal static void DroleStandA9(Ent self) { SetAnimofs(self, AnimDroleStandA, 9, DroleStandA10); AiStand(self); }
    internal static void DroleStandA8(Ent self) { SetAnimofs(self, AnimDroleStandA, 8, DroleStandA9); AiStand(self); }
    internal static void DroleStandA7(Ent self) { SetAnimofs(self, AnimDroleStandA, 7, DroleStandA8); AiStand(self); }
    internal static void DroleStandA6(Ent self) { SetAnimofs(self, AnimDroleStandA, 6, DroleStandA7); AiStand(self); }
    internal static void DroleStandA5(Ent self) { SetAnimofs(self, AnimDroleStandA, 5, DroleStandA6); AiStand(self); }
    internal static void DroleStandA4(Ent self) { SetAnimofs(self, AnimDroleStandA, 4, DroleStandA5); AiStand(self); }
    internal static void DroleStandA3(Ent self) { SetAnimofs(self, AnimDroleStandA, 3, DroleStandA4); AiStand(self); }
    internal static void DroleStandA2(Ent self) { SetAnimofs(self, AnimDroleStandA, 2, DroleStandA3); AiStand(self); }

    internal static void DroleStandA1(Ent self)
    {
        SetAnimofs(self, AnimDroleStandA, 1, DroleStandA2);
        if (Random() > 0.8f)
            PlaySound(self, ChVoice, "drole/idle.wav", 1, AttnIdle);
        AiStand(self);
    }

    internal static void DroleStandB40(Ent self) { SetAnimofs(self, AnimDroleStandB, 40, DroleStandC1); AiStand(self); }
    internal static void DroleStandB39(Ent self) { SetAnimofs(self, AnimDroleStandB, 39, DroleStandB40); AiStand(self); }
    internal static void DroleStandB38(Ent self) { SetAnimofs(self, AnimDroleStandB, 38, DroleStandB39); AiStand(self); }
    internal static void DroleStandB37(Ent self) { SetAnimofs(self, AnimDroleStandB, 37, DroleStandB38); AiStand(self); }
    internal static void DroleStandB36(Ent self) { SetAnimofs(self, AnimDroleStandB, 36, DroleStandB37); AiStand(self); }
    internal static void DroleStandB35(Ent self) { SetAnimofs(self, AnimDroleStandB, 35, DroleStandB36); AiStand(self); }
    internal static void DroleStandB34(Ent self) { SetAnimofs(self, AnimDroleStandB, 34, DroleStandB35); AiStand(self); }
    internal static void DroleStandB33(Ent self) { SetAnimofs(self, AnimDroleStandB, 33, DroleStandB34); AiStand(self); }
    internal static void DroleStandB32(Ent self) { SetAnimofs(self, AnimDroleStandB, 32, DroleStandB33); AiStand(self); }
    internal static void DroleStandB31(Ent self) { SetAnimofs(self, AnimDroleStandB, 31, DroleStandB32); AiStand(self); }
    internal static void DroleStandB30(Ent self) { SetAnimofs(self, AnimDroleStandB, 30, DroleStandB31); AiStand(self); }
    internal static void DroleStandB29(Ent self) { SetAnimofs(self, AnimDroleStandB, 29, DroleStandB30); AiStand(self); }
    internal static void DroleStandB28(Ent self) { SetAnimofs(self, AnimDroleStandB, 28, DroleStandB29); AiStand(self); }
    internal static void DroleStandB27(Ent self) { SetAnimofs(self, AnimDroleStandB, 27, DroleStandB28); AiStand(self); }
    internal static void DroleStandB26(Ent self) { SetAnimofs(self, AnimDroleStandB, 26, DroleStandB27); AiStand(self); }
    internal static void DroleStandB25(Ent self) { SetAnimofs(self, AnimDroleStandB, 25, DroleStandB26); AiStand(self); }
    internal static void DroleStandB24(Ent self) { SetAnimofs(self, AnimDroleStandB, 24, DroleStandB25); AiStand(self); }
    internal static void DroleStandB23(Ent self) { SetAnimofs(self, AnimDroleStandB, 23, DroleStandB24); AiStand(self); }
    internal static void DroleStandB22(Ent self) { SetAnimofs(self, AnimDroleStandB, 22, DroleStandB23); AiStand(self); }
    internal static void DroleStandB21(Ent self) { SetAnimofs(self, AnimDroleStandB, 21, DroleStandB22); AiStand(self); }
    internal static void DroleStandB20(Ent self) { SetAnimofs(self, AnimDroleStandB, 20, DroleStandB21); AiStand(self); }
    internal static void DroleStandB19(Ent self) { SetAnimofs(self, AnimDroleStandB, 19, DroleStandB20); AiStand(self); }
    internal static void DroleStandB18(Ent self) { SetAnimofs(self, AnimDroleStandB, 18, DroleStandB19); AiStand(self); }
    internal static void DroleStandB17(Ent self) { SetAnimofs(self, AnimDroleStandB, 17, DroleStandB18); AiStand(self); }
    internal static void DroleStandB16(Ent self) { SetAnimofs(self, AnimDroleStandB, 16, DroleStandB17); AiStand(self); }
    internal static void DroleStandB15(Ent self) { SetAnimofs(self, AnimDroleStandB, 15, DroleStandB16); AiStand(self); }
    internal static void DroleStandB14(Ent self) { SetAnimofs(self, AnimDroleStandB, 14, DroleStandB15); AiStand(self); }
    internal static void DroleStandB13(Ent self) { SetAnimofs(self, AnimDroleStandB, 13, DroleStandB14); AiStand(self); }
    internal static void DroleStandB12(Ent self) { SetAnimofs(self, AnimDroleStandB, 12, DroleStandB13); AiStand(self); }
    internal static void DroleStandB11(Ent self) { SetAnimofs(self, AnimDroleStandB, 11, DroleStandB12); AiStand(self); }
    internal static void DroleStandB10(Ent self) { SetAnimofs(self, AnimDroleStandB, 10, DroleStandB11); AiStand(self); }
    internal static void DroleStandB9(Ent self) { SetAnimofs(self, AnimDroleStandB, 9, DroleStandB10); AiStand(self); }
    internal static void DroleStandB8(Ent self) { SetAnimofs(self, AnimDroleStandB, 8, DroleStandB9); AiStand(self); }
    internal static void DroleStandB7(Ent self) { SetAnimofs(self, AnimDroleStandB, 7, DroleStandB8); AiStand(self); }
    internal static void DroleStandB6(Ent self) { SetAnimofs(self, AnimDroleStandB, 6, DroleStandB7); AiStand(self); }
    internal static void DroleStandB5(Ent self) { SetAnimofs(self, AnimDroleStandB, 5, DroleStandB6); AiStand(self); }
    internal static void DroleStandB4(Ent self) { SetAnimofs(self, AnimDroleStandB, 4, DroleStandB5); AiStand(self); }
    internal static void DroleStandB3(Ent self) { SetAnimofs(self, AnimDroleStandB, 3, DroleStandB4); AiStand(self); }
    internal static void DroleStandB2(Ent self) { SetAnimofs(self, AnimDroleStandB, 2, DroleStandB3); AiStand(self); }

    internal static void DroleStandB1(Ent self)
    {
        SetAnimofs(self, AnimDroleStandB, 1, DroleStandB2);
        if (Random() > 0.8f)
            PlaySound(self, ChVoice, "drole/idle.wav", 1, AttnIdle);
        AiStand(self);
    }

    internal static void DroleStandC30(Ent self)
    {
        SetAnimofs(self, AnimDroleStandC, 30, DroleStandC1);
        self.Idlebusy = 0f;
        if (Random() < 0.2f)
        {
            self.Idlebusy = 1f;
            self.Lefty = Random();
            if (self.Lefty < 0.3f)
                SetThink(self, DroleStandA1);
            else if (self.Lefty < 0.6f)
                SetThink(self, DroleStandB1);
            else
                SetThink(self, DroleStandC1);
        }
        AiStand(self);
    }

    internal static void DroleStandC29(Ent self) { SetAnimofs(self, AnimDroleStandC, 29, DroleStandC30); AiStand(self); }
    internal static void DroleStandC28(Ent self) { SetAnimofs(self, AnimDroleStandC, 28, DroleStandC29); AiStand(self); }
    internal static void DroleStandC27(Ent self) { SetAnimofs(self, AnimDroleStandC, 27, DroleStandC28); AiStand(self); }
    internal static void DroleStandC26(Ent self) { SetAnimofs(self, AnimDroleStandC, 26, DroleStandC27); AiStand(self); }
    internal static void DroleStandC25(Ent self) { SetAnimofs(self, AnimDroleStandC, 25, DroleStandC26); AiStand(self); }
    internal static void DroleStandC24(Ent self) { SetAnimofs(self, AnimDroleStandC, 24, DroleStandC25); AiStand(self); }
    internal static void DroleStandC23(Ent self) { SetAnimofs(self, AnimDroleStandC, 23, DroleStandC24); AiStand(self); }
    internal static void DroleStandC22(Ent self) { SetAnimofs(self, AnimDroleStandC, 22, DroleStandC23); AiStand(self); }
    internal static void DroleStandC21(Ent self) { SetAnimofs(self, AnimDroleStandC, 21, DroleStandC22); AiStand(self); }
    internal static void DroleStandC20(Ent self) { SetAnimofs(self, AnimDroleStandC, 20, DroleStandC21); AiStand(self); }
    internal static void DroleStandC19(Ent self) { SetAnimofs(self, AnimDroleStandC, 19, DroleStandC20); AiStand(self); }
    internal static void DroleStandC18(Ent self) { SetAnimofs(self, AnimDroleStandC, 18, DroleStandC19); AiStand(self); }
    internal static void DroleStandC17(Ent self) { SetAnimofs(self, AnimDroleStandC, 17, DroleStandC18); AiStand(self); }
    internal static void DroleStandC16(Ent self) { SetAnimofs(self, AnimDroleStandC, 16, DroleStandC17); AiStand(self); }
    internal static void DroleStandC15(Ent self) { SetAnimofs(self, AnimDroleStandC, 15, DroleStandC16); AiStand(self); }
    internal static void DroleStandC14(Ent self) { SetAnimofs(self, AnimDroleStandC, 14, DroleStandC15); AiStand(self); }
    internal static void DroleStandC13(Ent self) { SetAnimofs(self, AnimDroleStandC, 13, DroleStandC14); AiStand(self); }
    internal static void DroleStandC12(Ent self) { SetAnimofs(self, AnimDroleStandC, 12, DroleStandC13); AiStand(self); }
    internal static void DroleStandC11(Ent self) { SetAnimofs(self, AnimDroleStandC, 11, DroleStandC12); AiStand(self); }
    internal static void DroleStandC10(Ent self) { SetAnimofs(self, AnimDroleStandC, 10, DroleStandC11); AiStand(self); }
    internal static void DroleStandC9(Ent self) { SetAnimofs(self, AnimDroleStandC, 9, DroleStandC10); AiStand(self); }
    internal static void DroleStandC8(Ent self) { SetAnimofs(self, AnimDroleStandC, 8, DroleStandC9); AiStand(self); }
    internal static void DroleStandC7(Ent self) { SetAnimofs(self, AnimDroleStandC, 7, DroleStandC8); AiStand(self); }
    internal static void DroleStandC6(Ent self) { SetAnimofs(self, AnimDroleStandC, 6, DroleStandC7); AiStand(self); }
    internal static void DroleStandC5(Ent self) { SetAnimofs(self, AnimDroleStandC, 5, DroleStandC6); AiStand(self); }
    internal static void DroleStandC4(Ent self) { SetAnimofs(self, AnimDroleStandC, 4, DroleStandC5); AiStand(self); }
    internal static void DroleStandC3(Ent self) { SetAnimofs(self, AnimDroleStandC, 3, DroleStandC4); AiStand(self); }
    internal static void DroleStandC2(Ent self) { SetAnimofs(self, AnimDroleStandC, 2, DroleStandC3); AiStand(self); }

    internal static void DroleStandC1(Ent self)
    {
        SetAnimofs(self, AnimDroleStandC, 1, DroleStandC2);
        if (Random() > 0.8f)
            PlaySound(self, ChVoice, "drole/idle.wav", 1, AttnIdle);
        AiStand(self);
    }

    internal static void DroleWalk8(Ent self) { SetAnimofs(self, AnimDroleWalk, 8, DroleWalk1); AiWalk(self, 3); }
    internal static void DroleWalk7(Ent self) { SetAnimofs(self, AnimDroleWalk, 7, DroleWalk8); AiWalk(self, 8); }
    internal static void DroleWalk6(Ent self) { SetAnimofs(self, AnimDroleWalk, 6, DroleWalk7); AiWalk(self, 12); }
    internal static void DroleWalk5(Ent self) { SetAnimofs(self, AnimDroleWalk, 5, DroleWalk6); AiWalk(self, 6); MonsterFootstep(self, false); }
    internal static void DroleWalk4(Ent self) { SetAnimofs(self, AnimDroleWalk, 4, DroleWalk5); AiWalk(self, 5); }
    internal static void DroleWalk3(Ent self) { SetAnimofs(self, AnimDroleWalk, 3, DroleWalk4); AiWalk(self, 9); }
    internal static void DroleWalk2(Ent self) { SetAnimofs(self, AnimDroleWalk, 2, DroleWalk3); AiWalk(self, 9); }

    internal static void DroleWalk1(Ent self)
    {
        SetAnimofs(self, AnimDroleWalk, 1, DroleWalk2);
        if (Random() > 0.8f)
            PlaySound(self, ChVoice, "drole/idle.wav", 1, AttnIdle);
        AiWalk(self, 10);
        MonsterFootstep(self, false);
    }

    internal static void DroleRage8(Ent self) { SetAnimofs(self, AnimDroleRun, 8, DroleRun); AiRun(self, 28); MonsterFootstep(self, false); }
    internal static void DroleRage7(Ent self) { SetAnimofs(self, AnimDroleRun, 7, DroleRage8); AiRun(self, 30); }
    internal static void DroleRage6(Ent self) { SetAnimofs(self, AnimDroleRun, 6, DroleRage7); AiRun(self, 26); }
    internal static void DroleRage5(Ent self) { SetAnimofs(self, AnimDroleRun, 5, DroleRage6); AiRun(self, 27); }
    internal static void DroleRage4(Ent self) { SetAnimofs(self, AnimDroleRun, 4, DroleRage5); AiRun(self, 28); MonsterFootstep(self, false); }
    internal static void DroleRage3(Ent self) { SetAnimofs(self, AnimDroleRun, 3, DroleRage4); AiRun(self, 30); }
    internal static void DroleRage2(Ent self) { SetAnimofs(self, AnimDroleRun, 2, DroleRage3); AiRun(self, 26); }

    internal static void DroleRage1(Ent self)
    {
        SetAnimofs(self, AnimDroleRun, 1, DroleRage2);
        if (Random() > 0.8f)
            PlaySound(self, ChVoice, "drole/idle.wav", 1, AttnIdle);
        AiRun(self, 27);
        MonsterFootstep(self, false);
    }

    internal static void DroleRun8(Ent self) { SetAnimofs(self, AnimDroleWalk, 8, DroleRun); AiRun(self, 8); }
    internal static void DroleRun7(Ent self) { SetAnimofs(self, AnimDroleWalk, 7, DroleRun8); AiRun(self, 13); }
    internal static void DroleRun6(Ent self) { SetAnimofs(self, AnimDroleWalk, 6, DroleRun7); AiRun(self, 17); }
    internal static void DroleRun5(Ent self) { SetAnimofs(self, AnimDroleWalk, 5, DroleRun6); AiRun(self, 11); MonsterFootstep(self, false); }
    internal static void DroleRun4(Ent self) { SetAnimofs(self, AnimDroleWalk, 4, DroleRun5); AiRun(self, 10); }
    internal static void DroleRun3(Ent self) { SetAnimofs(self, AnimDroleWalk, 3, DroleRun4); AiRun(self, 14); }

    internal static void DroleRun2(Ent self)
    {
        SetAnimofs(self, AnimDroleWalk, 2, DroleRun3);
        if (Random() > 0.8f)
            PlaySound(self, ChVoice, "drole/idle.wav", 1, AttnIdle);
        AiRun(self, 14);
    }

    internal static void DroleRun1(Ent self) { SetAnimofs(self, AnimDroleWalk, 1, DroleRun2); AiRun(self, 15); MonsterFootstep(self, false); }

    internal static void DroleRun(Ent self)
    {
        if (self.AttackRage != 0)
            DroleRage1(self);
        else
            DroleRun1(self);
    }

    internal static void DroleClaw(Ent self, float side)
    {
        if (!self.Enemy)
            return;
        if (self.Health < 1)
            return;
        AiFace(self);
        AiDamagebreakable(self, 50);
        if (!AiCheckmelee(self, 90, 64) || self.Enemy.Takedamage == 0)
            PlaySound(self, ChWeaponSingle, "drole/swipe.wav", 1, AttnNorm);
        else
        {
            if (Random() < 0.5f)
                PlaySound(self, ChWeaponSingle, "drole/strike1.wav", 1, AttnNorm);
            else
                PlaySound(self, ChWeaponSingle, "drole/strike2.wav", 1, AttnNorm);
            float ldmg = 12 + 6 * Random();
            TDamage(self.Enemy, self, self, ldmg, DeathType.Drole);
            if (side != 0)
            {
                FixedMakeVectors(self.Angles);
                SpawnMeatSpray(self, self.Origin + v_forward * 16, side * v_right);
            }
        }
    }

    internal static void DroleCharge(Ent self, float ragespd)
    {
        if (self.AttackRage != 0)
            AiCharge(self, ragespd);
        else
            AiCharge(self, Rint(ragespd * 0.7f));
    }

    internal static void DroleClawR16(Ent self)
    {
        SetAnimofs(self, AnimDroleClawR, 16, DroleRun);
        DroleCharge(self, 28);
        if (Random() < 0.5f && AiCheckmelee(self, 150, 64) && self.Enemy.Health > 0 && Visible(self, self.Enemy))
            DroleClawL1(self);
    }

    internal static void DroleClawR15(Ent self)
    {
        SetAnimofs(self, AnimDroleClawR, 15, DroleClawR16);
        DroleCharge(self, 30);
        MonsterFootstep(self, false);
    }

    internal static void DroleClawR14(Ent self)
    {
        SetAnimofs(self, AnimDroleClawR, 14, DroleClawR15);
        DroleCharge(self, 26);
        PlaySound(self, ChWeaponSingle, "drole/swipe.wav", 1, AttnNorm);
    }

    internal static void DroleClawR13(Ent self) { SetAnimofs(self, AnimDroleClawR, 13, DroleClawR14); DroleCharge(self, 27); }
    internal static void DroleClawR12(Ent self) { SetAnimofs(self, AnimDroleClawR, 12, DroleClawR13); DroleCharge(self, 28); }

    internal static void DroleClawR11(Ent self)
    {
        SetAnimofs(self, AnimDroleClawR, 11, DroleClawR12);
        DroleCharge(self, 30);
        DroleClaw(self, -250);
        MonsterFootstep(self, false);
    }

    internal static void DroleClawR10(Ent self) { SetAnimofs(self, AnimDroleClawR, 10, DroleClawR11); DroleCharge(self, 26); }
    internal static void DroleClawR9(Ent self) { SetAnimofs(self, AnimDroleClawR, 9, DroleClawR10); DroleCharge(self, 27); }
    internal static void DroleClawR8(Ent self) { SetAnimofs(self, AnimDroleClawR, 8, DroleClawR9); DroleCharge(self, 28); }
    internal static void DroleClawR7(Ent self) { SetAnimofs(self, AnimDroleClawR, 7, DroleClawR8); DroleCharge(self, 30); MonsterFootstep(self, false); }
    internal static void DroleClawR6(Ent self) { SetAnimofs(self, AnimDroleClawR, 6, DroleClawR7); DroleCharge(self, 26); }
    internal static void DroleClawR5(Ent self) { SetAnimofs(self, AnimDroleClawR, 5, DroleClawR6); DroleCharge(self, 27); DroleClaw(self, -250); }
    internal static void DroleClawR4(Ent self) { SetAnimofs(self, AnimDroleClawR, 4, DroleClawR5); DroleCharge(self, 28); }
    internal static void DroleClawR3(Ent self) { SetAnimofs(self, AnimDroleClawR, 3, DroleClawR4); DroleCharge(self, 30); MonsterFootstep(self, false); }

    internal static void DroleClawR2(Ent self)
    {
        SetAnimofs(self, AnimDroleClawR, 2, DroleClawR3);
        DroleCharge(self, 26);
        PlaySound(self, ChWeaponSingle, "drole/swipe.wav", 1, AttnNorm);
    }

    internal static void DroleClawR1(Ent self) { SetAnimofs(self, AnimDroleClawR, 1, DroleClawR2); DroleCharge(self, 27); }

    internal static void DroleClawL16(Ent self)
    {
        SetAnimofs(self, AnimDroleClawL, 16, DroleRun);
        DroleCharge(self, 28);
        if (Random() < 0.5f && AiCheckmelee(self, 150, 64) && self.Enemy.Health > 0 && Visible(self, self.Enemy))
            DroleClawR1(self);
    }

    internal static void DroleClawL15(Ent self)
    {
        SetAnimofs(self, AnimDroleClawL, 15, DroleClawL16);
        DroleCharge(self, 30);
        MonsterFootstep(self, false);
    }

    internal static void DroleClawL14(Ent self)
    {
        SetAnimofs(self, AnimDroleClawL, 14, DroleClawL15);
        DroleCharge(self, 26);
        PlaySound(self, ChWeaponSingle, "drole/swipe.wav", 1, AttnNorm);
    }

    internal static void DroleClawL13(Ent self) { SetAnimofs(self, AnimDroleClawL, 13, DroleClawL14); DroleCharge(self, 27); }
    internal static void DroleClawL12(Ent self) { SetAnimofs(self, AnimDroleClawL, 12, DroleClawL13); DroleCharge(self, 28); }

    internal static void DroleClawL11(Ent self)
    {
        SetAnimofs(self, AnimDroleClawL, 11, DroleClawL12);
        DroleCharge(self, 30);
        DroleClaw(self, 250);
        MonsterFootstep(self, false);
    }

    internal static void DroleClawL10(Ent self) { SetAnimofs(self, AnimDroleClawL, 10, DroleClawL11); DroleCharge(self, 26); }
    internal static void DroleClawL9(Ent self) { SetAnimofs(self, AnimDroleClawL, 9, DroleClawL10); DroleCharge(self, 27); }
    internal static void DroleClawL8(Ent self) { SetAnimofs(self, AnimDroleClawL, 8, DroleClawL9); DroleCharge(self, 28); }
    internal static void DroleClawL7(Ent self) { SetAnimofs(self, AnimDroleClawL, 7, DroleClawL8); DroleCharge(self, 30); MonsterFootstep(self, false); }
    internal static void DroleClawL6(Ent self) { SetAnimofs(self, AnimDroleClawL, 6, DroleClawL7); DroleCharge(self, 26); }
    internal static void DroleClawL5(Ent self) { SetAnimofs(self, AnimDroleClawL, 5, DroleClawL6); DroleCharge(self, 27); DroleClaw(self, 250); }
    internal static void DroleClawL4(Ent self) { SetAnimofs(self, AnimDroleClawL, 4, DroleClawL5); DroleCharge(self, 28); }
    internal static void DroleClawL3(Ent self) { SetAnimofs(self, AnimDroleClawL, 3, DroleClawL4); DroleCharge(self, 30); MonsterFootstep(self, false); }

    internal static void DroleClawL2(Ent self)
    {
        SetAnimofs(self, AnimDroleClawL, 2, DroleClawL3);
        DroleCharge(self, 26);
        PlaySound(self, ChWeaponSingle, "drole/swipe.wav", 1, AttnNorm);
    }

    internal static void DroleClawL1(Ent self) { SetAnimofs(self, AnimDroleClawL, 1, DroleClawL2); DroleCharge(self, 27); }

    internal static void DroleMelee(Ent self)
    {
        if (Random() < 0.5f)
            DroleClawR1(self);
        else
            DroleClawL1(self);
    }

    internal static void DroleRocket4(Ent self)
    {
        SetAnim(self, 3, Delete);
        self.Nextthink = Time + 5;
        if (Skill == 0)
            self.Velocity *= 3.5f;
        else
            self.Velocity *= 4.5f;
    }

    internal static void DroleRocket3(Ent self) { SetAnim(self, 3, DroleRocket4); self.Velocity *= 1.5f; }
    internal static void DroleRocket2(Ent self) { SetAnim(self, 2, DroleRocket3); self.Velocity *= 1.5f; }
    internal static void DroleRocket1(Ent self) { SetAnim(self, 1, DroleRocket2); self.Nextthink = Time + 0.2f; }

    internal static void DroleFire(Ent self)
    {
        if (!self.Enemy)
            return;
        if (self.Health < 1)
            return;
        MakeVectors(self.Angles);
        Vector3 org = self.Origin + AttackVector(V(0, 0, 34));
        Vector3 dir = Normalize((self.Enemy.Origin + V(0, 0, -8)) - org);
        Vector3 avel = RandomVec() * 100;
        Ent newmis = LaunchSpike(self, org, dir);
        newmis.Poisonous = self.Poisonous;
        newmis.Avelocity = avel;
        newmis.Dmg = 40;
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Noise = "drole/r_explode.wav";
        newmis.Nextthink = Time + 0.025f;
        SetThink(newmis, DroleRocket1);
        newmis.Velocity = dir * 80;
        SetTouch(newmis, MissileTouch);
        newmis.Projectiledeathtype = DeathType.Drole;
        if (newmis.Poisonous)
            CsqcProjectile(newmis, true, QuakeProjectileId.DrolePoison, true);
        else
            CsqcProjectile(newmis, true, QuakeProjectileId.Drole, true);
    }

    internal static void DroleMagic9(Ent self) { SetAnimofs(self, AnimDroleMagic, 9, DroleRun); AiFace(self); }
    internal static void DroleMagic8(Ent self) { SetAnimofs(self, AnimDroleMagic, 8, DroleMagic9); AiFace(self); }
    internal static void DroleMagic7(Ent self) { SetAnimofs(self, AnimDroleMagic, 7, DroleMagic8); AiFace(self); }
    internal static void DroleMagic6(Ent self) { SetAnimofs(self, AnimDroleMagic, 6, DroleMagic7); AiFace(self); }
    internal static void DroleMagic5(Ent self) { SetAnimofs(self, AnimDroleMagic, 5, DroleMagic6); AiFace(self); }

    internal static void DroleMagic4(Ent self)
    {
        SetAnimofs(self, AnimDroleMagic, 4, DroleMagic5);
        if (Visible(self, self.Enemy))
            AiFace(self);
        DroleFire(self);
    }

    internal static void DroleMagic3(Ent self)
    {
        SetAnimofs(self, AnimDroleMagic, 3, DroleMagic4);
        if (Visible(self, self.Enemy))
            AiFace(self);
    }

    internal static void DroleMagic2(Ent self)
    {
        SetAnimofs(self, AnimDroleMagic, 2, DroleMagic3);
        if (Visible(self, self.Enemy))
            AiFace(self);
    }

    internal static void DroleMagic1(Ent self)
    {
        SetAnimofs(self, AnimDroleMagic, 1, DroleMagic2);
        PlaySound(self, ChWeaponSingle, "drole/fire.wav", 1, AttnNorm);
    }

    internal static void DrolePain6(Ent self) { SetAnimofs(self, AnimDrolePain, 6, DroleRun); AiBack(self, 4); }
    internal static void DrolePain5(Ent self) { SetAnimofs(self, AnimDrolePain, 5, DrolePain6); AiBack(self, 6); }
    internal static void DrolePain4(Ent self) { SetAnimofs(self, AnimDrolePain, 4, DrolePain5); AiBack(self, 8); }
    internal static void DrolePain3(Ent self) { SetAnimofs(self, AnimDrolePain, 3, DrolePain4); AiBack(self, 10); }
    internal static void DrolePain2(Ent self) { SetAnimofs(self, AnimDrolePain, 2, DrolePain3); AiBack(self, 10); }
    internal static void DrolePain1(Ent self) { SetAnimofs(self, AnimDrolePain, 1, DrolePain2); AiBack(self, 8); }

    internal static void DrolePain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.Health <= 0)
            return;
        if (self.PainFinished > Time)
            return;
        if (Random() * 60 > damage)
            return;
        self.PainFinished = Time + 0.6f;
        if (self.AttackRage != 0)
            PlaySound(self, ChVoice, "drole/enrage.wav", 0.5f, AttnNorm);
        else
            PlaySound(self, ChVoice, "drole/pain.wav", 1, AttnNorm);
        DrolePain1(self);
    }

    internal static void DroleExplode(Ent self, Ent inflictor, bool isgib)
    {
        float myhealth = isgib ? self.Health : -100;
        PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
        ThrowGib(self, inflictor, "progs/h_drole.mdl", myhealth);
        ThrowGib(self, inflictor, "progs/gib_drolearm1.mdl", myhealth);
        ThrowGib(self, inflictor, "progs/gib_drolearm2.mdl", myhealth);
        ThrowGib(self, inflictor, "progs/gib_droleleg1.mdl", myhealth);
        if (!isgib)
            Delete(self);
    }

    internal static void DroleDeath26(Ent self) { SetAnimofs(self, AnimDroleDeath, 26, DroleDeath26); DroleExplode(self, self, false); }
    internal static void DroleDeath25(Ent self) { SetAnimofs(self, AnimDroleDeath, 25, DroleDeath26); }
    internal static void DroleDeath24(Ent self) { SetAnimofs(self, AnimDroleDeath, 24, DroleDeath25); }
    internal static void DroleDeath23(Ent self) { SetAnimofs(self, AnimDroleDeath, 23, DroleDeath24); }
    internal static void DroleDeath22(Ent self) { SetAnimofs(self, AnimDroleDeath, 22, DroleDeath23); }
    internal static void DroleDeath21(Ent self) { SetAnimofs(self, AnimDroleDeath, 21, DroleDeath22); }
    internal static void DroleDeath20(Ent self) { SetAnimofs(self, AnimDroleDeath, 20, DroleDeath21); }
    internal static void DroleDeath19(Ent self) { SetAnimofs(self, AnimDroleDeath, 19, DroleDeath20); }
    internal static void DroleDeath18(Ent self) { SetAnimofs(self, AnimDroleDeath, 18, DroleDeath19); }
    internal static void DroleDeath17(Ent self) { SetAnimofs(self, AnimDroleDeath, 17, DroleDeath18); }
    internal static void DroleDeath16(Ent self) { SetAnimofs(self, AnimDroleDeath, 16, DroleDeath17); }
    internal static void DroleDeath15(Ent self) { SetAnimofs(self, AnimDroleDeath, 15, DroleDeath16); }
    internal static void DroleDeath14(Ent self) { SetAnimofs(self, AnimDroleDeath, 14, DroleDeath15); }
    internal static void DroleDeath13(Ent self) { SetAnimofs(self, AnimDroleDeath, 13, DroleDeath14); }
    internal static void DroleDeath12(Ent self) { SetAnimofs(self, AnimDroleDeath, 12, DroleDeath13); }
    internal static void DroleDeath11(Ent self) { SetAnimofs(self, AnimDroleDeath, 11, DroleDeath12); }
    internal static void DroleDeath10(Ent self) { SetAnimofs(self, AnimDroleDeath, 10, DroleDeath11); }
    internal static void DroleDeath9(Ent self) { SetAnimofs(self, AnimDroleDeath, 9, DroleDeath10); }
    internal static void DroleDeath8(Ent self) { SetAnimofs(self, AnimDroleDeath, 8, DroleDeath9); }
    internal static void DroleDeath7(Ent self) { SetAnimofs(self, AnimDroleDeath, 7, DroleDeath8); }
    internal static void DroleDeath6(Ent self) { SetAnimofs(self, AnimDroleDeath, 6, DroleDeath7); }
    internal static void DroleDeath5(Ent self) { SetAnimofs(self, AnimDroleDeath, 5, DroleDeath6); }
    internal static void DroleDeath4(Ent self) { SetAnimofs(self, AnimDroleDeath, 4, DroleDeath5); }
    internal static void DroleDeath3(Ent self) { SetAnimofs(self, AnimDroleDeath, 3, DroleDeath4); }
    internal static void DroleDeath2(Ent self) { SetAnimofs(self, AnimDroleDeath, 2, DroleDeath3); }
    internal static void DroleDeath1(Ent self) { SetAnimofs(self, AnimDroleDeath, 1, DroleDeath2); self.Solid = SolidNot; }

    internal static void DroleDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                DroleExplode(self, inflictor, true);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "drole/death.wav", 1, AttnNorm);
        DroleDeath1(self);
    }

    internal static bool DroleCheckAttack(Ent self)
    {
        if (self.Movespeed >= 0)
        {
            if (self.Health < self.MaxHealth * 0.7f && self.AttackRage == 0)
            {
                self.AttackRage = 1;
                return true;
            }
        }
        if (AiCheckmelee(self, 150, 64))
        {
            self.AttackState = AsMelee;
            return true;
        }
        if (!self.EnemyVisible)
            return false;
        Ent targ = self.Enemy;
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        TraceLine(spot1, spot2, 0, self);
        if (trace_inopen && trace_inwater)
            return false;
        bool drivingCheck = true;
        if (trace_ent != targ && drivingCheck)
            return false;
        if (self.Movespeed < 0)
        {
            self.AttackFinished = Time + 1 + 2 * Random();
            self.AttackState = AsMissile;
            return true;
        }
        if (self.AttackRage != 0)
        {
            self.AttackState = AsStraight;
            if (VLen(self.Enemy.Origin) > 300 && Random() < 0.3f)
            {
                self.AttackFinished = Time + 2 + 2 * Random();
                self.AttackState = AsMissile;
            }
        }
        else
        {
            if (!self.EnemyVisible)
                self.AttackState = AsStraight;
            else
            {
                if (Time < self.AttackFinished)
                {
                    if (VLen(self.Enemy.Origin) > 300 && Random() < 0.15f)
                    {
                        self.AttackSidedeny = Time + 1 + Random();
                        self.AttackState = AsStraight;
                    }
                    else if (self.AttackSidedeny < Time)
                        self.AttackState = AsDodging;
                    return true;
                }
                else
                {
                    self.AttackFinished = Time + 1 + 2 * Random();
                    self.AttackState = AsMissile;
                }
            }
        }
        return true;
    }

    internal static void SpawnMonsterDrole(Ent self) { MonsterStart(self, true, Monsters.Drole); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 500;
        actor.Gibhealth = -50;
        actor.ThStand = DroleStandC1;
        actor.ThWalk = DroleWalk1;
        actor.ThRun = DroleRun;
        actor.ThMelee = DroleMelee;
        actor.ThMissile = DroleMagic1;
        actor.ThPain = DrolePain;
        actor.ThDie = DroleDie;
        actor.Checkattack = DroleCheckAttack;
        actor.Steptype = FsTypeheavy;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "drole/sight.wav", 1, AttnNorm);
        return true;
    }
}
