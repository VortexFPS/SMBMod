#nullable disable warnings
// Converted from common/monsters/monster/fury_knight.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class FuryKnightScript
{
    internal const int AnimDfuryStandL = 0;
    internal const int AnimDfuryStandLR = 12;
    internal const int AnimDfuryStandR = 19;
    internal const int AnimDfuryStandRL = 31;
    internal const int AnimDfuryStandB = 38;
    internal const int AnimDfuryStandC = 50;
    internal const int AnimDfuryWalk = 70;
    internal const int AnimDfuryRun = 84;
    internal const int AnimDfuryPainA = 90;
    internal const int AnimDfuryPainD = 95;
    internal const int AnimDfurySlice = 111;
    internal const int AnimDfuryLunge = 125;
    internal const int AnimDfuryWAttack = 140;
    internal const int AnimDfuryRswing = 164;
    internal const int AnimDfuryLswing = 172;
    internal const int AnimDfurySmash = 180;
    internal const int AnimDfuryMagica = 195;
    internal const int AnimDfuryMagicb = 211;
    internal const int AnimDfuryDeath = 224;
    internal const int AnimDfuryDeathb = 241;
    internal const int DfurySoundPullapart = 1;
    internal const int DfurySoundOversmash = 2;
    internal const int DfurySoundJump = 3;
    internal const int DfurySoundLrfury = 4;
    internal const int DfurySoundRunswing = 5;
    internal const int DfurySoundOptional = 6;

    internal static void DfuryStandB12(Ent self) { SetAnimofs(self, AnimDfuryStandB, 12, DfuryStandL1); AiStand(self); }
    internal static void DfuryStandB11(Ent self) { SetAnimofs(self, AnimDfuryStandB, 11, DfuryStandB12); AiStand(self); }

    internal static void DfuryStandB10(Ent self)
    {
        SetAnimofs(self, AnimDfuryStandB, 10, DfuryStandB11);
        AiStand(self);
        self.Nextthink = self.Nextthink + Random() * 0.2f;
    }

    internal static void DfuryStandB9(Ent self)
    {
        SetAnimofs(self, AnimDfuryStandB, 9, DfuryStandB10);
        AiStand(self);
        self.Nextthink = self.Nextthink + Random() * 0.2f;
    }

    internal static void DfuryStandB8(Ent self)
    {
        SetAnimofs(self, AnimDfuryStandB, 8, DfuryStandB9);
        AiStand(self);
        self.Nextthink = self.Nextthink + Random() * 0.2f;
    }

    internal static void DfuryStandB7(Ent self) { SetAnimofs(self, AnimDfuryStandB, 7, DfuryStandB8); AiStand(self); }
    internal static void DfuryStandB6(Ent self) { SetAnimofs(self, AnimDfuryStandB, 6, DfuryStandB7); AiStand(self); }
    internal static void DfuryStandB5(Ent self) { SetAnimofs(self, AnimDfuryStandB, 5, DfuryStandB6); AiStand(self); }
    internal static void DfuryStandB4(Ent self) { SetAnimofs(self, AnimDfuryStandB, 4, DfuryStandB5); AiStand(self); }
    internal static void DfuryStandB3(Ent self) { SetAnimofs(self, AnimDfuryStandB, 3, DfuryStandB4); AiStand(self); }
    internal static void DfuryStandB2(Ent self) { SetAnimofs(self, AnimDfuryStandB, 2, DfuryStandB3); AiStand(self); }
    internal static void DfuryStandB1(Ent self) { SetAnimofs(self, AnimDfuryStandB, 1, DfuryStandB2); AiStand(self); }
    internal static void DfuryStandC20(Ent self) { SetAnimofs(self, AnimDfuryStandC, 20, DfuryStandL1); AiStand(self); }
    internal static void DfuryStandC19(Ent self) { SetAnimofs(self, AnimDfuryStandC, 19, DfuryStandC20); AiStand(self); }
    internal static void DfuryStandC18(Ent self) { SetAnimofs(self, AnimDfuryStandC, 18, DfuryStandC19); AiStand(self); }
    internal static void DfuryStandC17(Ent self) { SetAnimofs(self, AnimDfuryStandC, 17, DfuryStandC18); AiStand(self); }
    internal static void DfuryStandC16(Ent self) { SetAnimofs(self, AnimDfuryStandC, 16, DfuryStandC17); AiStand(self); }
    internal static void DfuryStandC15(Ent self) { SetAnimofs(self, AnimDfuryStandC, 15, DfuryStandC16); AiStand(self); }
    internal static void DfuryStandC14(Ent self) { SetAnimofs(self, AnimDfuryStandC, 14, DfuryStandC15); AiStand(self); }
    internal static void DfuryStandC13(Ent self) { SetAnimofs(self, AnimDfuryStandC, 13, DfuryStandC14); AiStand(self); }
    internal static void DfuryStandC12(Ent self) { SetAnimofs(self, AnimDfuryStandC, 12, DfuryStandC13); AiStand(self); }
    internal static void DfuryStandC11(Ent self) { SetAnimofs(self, AnimDfuryStandC, 11, DfuryStandC12); AiStand(self); }
    internal static void DfuryStandC10(Ent self) { SetAnimofs(self, AnimDfuryStandC, 10, DfuryStandC11); AiStand(self); }
    internal static void DfuryStandC9(Ent self) { SetAnimofs(self, AnimDfuryStandC, 9, DfuryStandC10); AiStand(self); }
    internal static void DfuryStandC8(Ent self) { SetAnimofs(self, AnimDfuryStandC, 8, DfuryStandC9); AiStand(self); }
    internal static void DfuryStandC7(Ent self) { SetAnimofs(self, AnimDfuryStandC, 7, DfuryStandC8); AiStand(self); }
    internal static void DfuryStandC6(Ent self) { SetAnimofs(self, AnimDfuryStandC, 6, DfuryStandC7); AiStand(self); }
    internal static void DfuryStandC5(Ent self) { SetAnimofs(self, AnimDfuryStandC, 5, DfuryStandC6); AiStand(self); }
    internal static void DfuryStandC4(Ent self) { SetAnimofs(self, AnimDfuryStandC, 4, DfuryStandC5); AiStand(self); }
    internal static void DfuryStandC3(Ent self) { SetAnimofs(self, AnimDfuryStandC, 3, DfuryStandC4); AiStand(self); }
    internal static void DfuryStandC2(Ent self) { SetAnimofs(self, AnimDfuryStandC, 2, DfuryStandC3); AiStand(self); }
    internal static void DfuryStandC1(Ent self) { SetAnimofs(self, AnimDfuryStandC, 1, DfuryStandC2); AiStand(self); }
    internal static void DfuryStandRL7(Ent self) { SetAnimofs(self, AnimDfuryStandRL, 7, DfuryStandL1); AiStand(self); }
    internal static void DfuryStandRL6(Ent self) { SetAnimofs(self, AnimDfuryStandRL, 6, DfuryStandRL7); AiStand(self); }
    internal static void DfuryStandRL5(Ent self) { SetAnimofs(self, AnimDfuryStandRL, 5, DfuryStandRL6); AiStand(self); }
    internal static void DfuryStandRL4(Ent self) { SetAnimofs(self, AnimDfuryStandRL, 4, DfuryStandRL5); AiStand(self); }
    internal static void DfuryStandRL3(Ent self) { SetAnimofs(self, AnimDfuryStandRL, 3, DfuryStandRL4); AiStand(self); }
    internal static void DfuryStandRL2(Ent self) { SetAnimofs(self, AnimDfuryStandRL, 2, DfuryStandRL3); AiStand(self); }
    internal static void DfuryStandRL1(Ent self) { SetAnimofs(self, AnimDfuryStandRL, 1, DfuryStandRL2); AiStand(self); }
    internal static void DfuryStandR12(Ent self) { SetAnimofs(self, AnimDfuryStandR, 12, DfuryStandR1); AiStand(self); }
    internal static void DfuryStandR11(Ent self) { SetAnimofs(self, AnimDfuryStandR, 11, DfuryStandR12); AiStand(self); }
    internal static void DfuryStandR10(Ent self) { SetAnimofs(self, AnimDfuryStandR, 10, DfuryStandR11); AiStand(self); }
    internal static void DfuryStandR9(Ent self) { SetAnimofs(self, AnimDfuryStandR, 9, DfuryStandR10); AiStand(self); }
    internal static void DfuryStandR8(Ent self) { SetAnimofs(self, AnimDfuryStandR, 8, DfuryStandR9); AiStand(self); }
    internal static void DfuryStandR7(Ent self) { SetAnimofs(self, AnimDfuryStandR, 7, DfuryStandR8); AiStand(self); }
    internal static void DfuryStandR6(Ent self) { SetAnimofs(self, AnimDfuryStandR, 6, DfuryStandR7); DfuryIdleSound(self); AiStand(self); }
    internal static void DfuryStandR5(Ent self) { SetAnimofs(self, AnimDfuryStandR, 5, DfuryStandR6); AiStand(self); }
    internal static void DfuryStandR4(Ent self) { SetAnimofs(self, AnimDfuryStandR, 4, DfuryStandR5); AiStand(self); }
    internal static void DfuryStandR3(Ent self) { SetAnimofs(self, AnimDfuryStandR, 3, DfuryStandR4); AiStand(self); }
    internal static void DfuryStandR2(Ent self) { SetAnimofs(self, AnimDfuryStandR, 2, DfuryStandR3); AiStand(self); }

    internal static void DfuryStandR1(Ent self)
    {
        SetAnimofs(self, AnimDfuryStandR, 1, DfuryStandR2);
        DfuryIdleSound(self);
        if (Random() < 0.2f && self.Weaponswitch < Time)
            SetThink(self, DfuryStandRL1);
        AiStand(self);
    }

    internal static void DfuryStandLR7(Ent self) { SetAnimofs(self, AnimDfuryStandLR, 7, DfuryStandR1); AiStand(self); }
    internal static void DfuryStandLR6(Ent self) { SetAnimofs(self, AnimDfuryStandLR, 6, DfuryStandLR7); AiStand(self); }
    internal static void DfuryStandLR5(Ent self) { SetAnimofs(self, AnimDfuryStandLR, 5, DfuryStandLR6); AiStand(self); }
    internal static void DfuryStandLR4(Ent self) { SetAnimofs(self, AnimDfuryStandLR, 4, DfuryStandLR5); AiStand(self); }
    internal static void DfuryStandLR3(Ent self) { SetAnimofs(self, AnimDfuryStandLR, 3, DfuryStandLR4); AiStand(self); }
    internal static void DfuryStandLR2(Ent self) { SetAnimofs(self, AnimDfuryStandLR, 2, DfuryStandLR3); AiStand(self); }
    internal static void DfuryStandLR1(Ent self) { SetAnimofs(self, AnimDfuryStandLR, 1, DfuryStandLR2); AiStand(self); }
    internal static void DfuryStandL12(Ent self) { SetAnimofs(self, AnimDfuryStandL, 12, DfuryStandL1); AiStand(self); }
    internal static void DfuryStandL11(Ent self) { SetAnimofs(self, AnimDfuryStandL, 11, DfuryStandL12); AiStand(self); }
    internal static void DfuryStandL10(Ent self) { SetAnimofs(self, AnimDfuryStandL, 10, DfuryStandL11); AiStand(self); }
    internal static void DfuryStandL9(Ent self) { SetAnimofs(self, AnimDfuryStandL, 9, DfuryStandL10); AiStand(self); }
    internal static void DfuryStandL8(Ent self) { SetAnimofs(self, AnimDfuryStandL, 8, DfuryStandL9); AiStand(self); }
    internal static void DfuryStandL7(Ent self) { SetAnimofs(self, AnimDfuryStandL, 7, DfuryStandL8); AiStand(self); }
    internal static void DfuryStandL6(Ent self) { SetAnimofs(self, AnimDfuryStandL, 6, DfuryStandL7); AiStand(self); }
    internal static void DfuryStandL5(Ent self) { SetAnimofs(self, AnimDfuryStandL, 5, DfuryStandL6); AiStand(self); }
    internal static void DfuryStandL4(Ent self) { SetAnimofs(self, AnimDfuryStandL, 4, DfuryStandL5); AiStand(self); }
    internal static void DfuryStandL3(Ent self) { SetAnimofs(self, AnimDfuryStandL, 3, DfuryStandL4); AiStand(self); }
    internal static void DfuryStandL2(Ent self) { SetAnimofs(self, AnimDfuryStandL, 2, DfuryStandL3); AiStand(self); }

    internal static void DfuryStandL1(Ent self)
    {
        SetAnimofs(self, AnimDfuryStandL, 1, DfuryStandL2);
        DfuryIdleSound(self);
        if (Random() < 0.2f && self.Weaponswitch < Time)
        {
            self.Weaponswitch = Time + 1 + Random() * 3;
            self.Lefty = self.Lip;
            while (self.Lefty == self.Lip)
                self.Lefty = Rint(Random() * 4);
            self.Lip = self.Lefty;
            if (self.Lip < 2)
                SetThink(self, DfuryStandC1);
            else if (self.Lip == 2)
                SetThink(self, DfuryStandB1);
            else
                SetThink(self, DfuryStandLR1);
        }
        AiStand(self);
    }

    internal static void DfuryWalk14(Ent self) { SetAnimofs(self, AnimDfuryWalk, 14, DfuryWalk1); AiWalk(self, 2); }
    internal static void DfuryWalk13(Ent self) { SetAnimofs(self, AnimDfuryWalk, 13, DfuryWalk14); AiWalk(self, 6); }
    internal static void DfuryWalk12(Ent self) { SetAnimofs(self, AnimDfuryWalk, 12, DfuryWalk13); AiWalk(self, 4); }
    internal static void DfuryWalk11(Ent self) { SetAnimofs(self, AnimDfuryWalk, 11, DfuryWalk12); AiWalk(self, 3); }
    internal static void DfuryWalk10(Ent self) { SetAnimofs(self, AnimDfuryWalk, 10, DfuryWalk11); AiWalk(self, 4); }
    internal static void DfuryWalk9(Ent self) { SetAnimofs(self, AnimDfuryWalk, 9, DfuryWalk10); AiWalk(self, 3); }
    internal static void DfuryWalk8(Ent self) { SetAnimofs(self, AnimDfuryWalk, 8, DfuryWalk9); AiWalk(self, 3); MonsterFootstep(self, false); }
    internal static void DfuryWalk7(Ent self) { SetAnimofs(self, AnimDfuryWalk, 7, DfuryWalk8); AiWalk(self, 2); }
    internal static void DfuryWalk6(Ent self) { SetAnimofs(self, AnimDfuryWalk, 6, DfuryWalk7); AiWalk(self, 2); }
    internal static void DfuryWalk5(Ent self) { SetAnimofs(self, AnimDfuryWalk, 5, DfuryWalk6); AiWalk(self, 4); }
    internal static void DfuryWalk4(Ent self) { SetAnimofs(self, AnimDfuryWalk, 4, DfuryWalk5); AiWalk(self, 4); }
    internal static void DfuryWalk3(Ent self) { SetAnimofs(self, AnimDfuryWalk, 3, DfuryWalk4); AiWalk(self, 5); }
    internal static void DfuryWalk2(Ent self) { SetAnimofs(self, AnimDfuryWalk, 2, DfuryWalk3); AiWalk(self, 5); MonsterFootstep(self, false); }
    internal static void DfuryWalk1(Ent self) { SetAnimofs(self, AnimDfuryWalk, 1, DfuryWalk2); DfuryIdleSound(self); AiWalk(self, 2); }
    internal static void DfuryRun6(Ent self) { SetAnimofs(self, AnimDfuryRun, 6, DfuryRun1); AiRun(self, 15); }
    internal static void DfuryRun5(Ent self) { SetAnimofs(self, AnimDfuryRun, 5, DfuryRun6); AiRun(self, 27); MonsterFootstep(self, false); }
    internal static void DfuryRun4(Ent self) { SetAnimofs(self, AnimDfuryRun, 4, DfuryRun5); AiRun(self, 16); }
    internal static void DfuryRun3(Ent self) { SetAnimofs(self, AnimDfuryRun, 3, DfuryRun4); AiRun(self, 18); }
    internal static void DfuryRun2(Ent self) { SetAnimofs(self, AnimDfuryRun, 2, DfuryRun3); AiRun(self, 27); MonsterFootstep(self, false); }
    internal static void DfuryRun1(Ent self) { SetAnimofs(self, AnimDfuryRun, 1, DfuryRun2); DfuryIdleSound(self); AiRun(self, 22); }

    internal static void DfuryIdleSound(Ent self)
    {
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "hknight/idle.wav", 1, AttnNorm);
    }

    internal static void DfurySlice11(Ent self) { SetAnimofs(self, AnimDfurySlice, 14, DfuryRun1); AiCharge(self, 7); MonsterFootstep(self, false); }
    internal static void DfurySlice10(Ent self) { SetAnimofs(self, AnimDfurySlice, 13, DfurySlice11); AiCharge(self, 0); }

    internal static void DfurySlice9(Ent self)
    {
        SetAnimofs(self, AnimDfurySlice, 11, DfurySlice10);
        AiMelee(self, DeathType.FuryKnight, 70, true);
        MonsterFootstep(self, false);
    }

    internal static void DfurySlice8(Ent self)
    {
        SetAnimofs(self, AnimDfurySlice, 9, DfurySlice9);
        AiCharge(self, 6);
        AiMelee(self, DeathType.FuryKnight, 70, true);
    }

    internal static void DfurySlice7(Ent self)
    {
        SetAnimofs(self, AnimDfurySlice, 8, DfurySlice8);
        AiCharge(self, 12);
        AiMelee(self, DeathType.FuryKnight, 70, true);
    }

    internal static void DfurySlice6(Ent self)
    {
        SetAnimofs(self, AnimDfurySlice, 7, DfurySlice7);
        AiCharge(self, 19);
        AiMelee(self, DeathType.FuryKnight, 70, true);
    }

    internal static void DfurySlice5(Ent self)
    {
        SetAnimofs(self, AnimDfurySlice, 6, DfurySlice6);
        AiCharge(self, 11);
        DfurySwordSound(self);
        AiMelee(self, DeathType.FuryKnight, 70, true);
    }

    internal static void DfurySlice4(Ent self)
    {
        SetAnimofs(self, AnimDfurySlice, 5, DfurySlice5);
        AiCharge(self, 4);
        WParryTrigger(self, 0);
        MonsterFootstep(self, false);
    }

    internal static void DfurySlice3(Ent self) { SetAnimofs(self, AnimDfurySlice, 4, DfurySlice4); AiCharge(self, 17); }
    internal static void DfurySlice2(Ent self) { SetAnimofs(self, AnimDfurySlice, 3, DfurySlice3); AiCharge(self, 10); DfurySwordSound(self); }

    internal static void DfurySlice1(Ent self)
    {
        SetAnimofs(self, AnimDfurySlice, 2, DfurySlice2);
        DfuryGruntSound(self, DfurySoundPullapart);
        AiCharge(self, 9);
    }

    internal static void DfurySmash11(Ent self) { SetAnimofs(self, AnimDfurySmash, 13, DfuryRun1); AiCharge(self, 0); }
    internal static void DfurySmash10(Ent self) { SetAnimofs(self, AnimDfurySmash, 12, DfurySmash11); AiCharge(self, 0); }

    internal static void DfurySmash9(Ent self)
    {
        SetAnimofs(self, AnimDfurySmash, 10, DfurySmash10);
        AiCharge(self, 3);
        AiMelee(self, DeathType.FuryKnight, 70, true);
    }

    internal static void DfurySmash8(Ent self)
    {
        SetAnimofs(self, AnimDfurySmash, 9, DfurySmash9);
        AiCharge(self, 2);
        WParryTrigger(self, 0);
        if (VLen(self.Enemy.Origin - self.Origin) > 40)
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        float ldmg = (Random() + Random() + Random()) * 40;
        TDamage(self.Enemy, self, self, ldmg, DeathType.FuryKnight);
        PlaySound(self, ChVoice, "gibs/gibheavy2.wav", 1, AttnNorm);
        SpawnMeatSpray(self, self.Origin + v_forward * 16, Crandom() * 100 * v_right);
        SpawnMeatSpray(self, self.Origin + v_forward * 16, Crandom() * 100 * v_right);
    }

    internal static void DfurySmash7(Ent self) { SetAnimofs(self, AnimDfurySmash, 8, DfurySmash8); AiCharge(self, 12); MonsterFootstep(self, false); }
    internal static void DfurySmash6(Ent self) { SetAnimofs(self, AnimDfurySmash, 7, DfurySmash7); AiCharge(self, 7); DfurySwordSound(self); }

    internal static void DfurySmash5(Ent self)
    {
        SetAnimofs(self, AnimDfurySmash, 6, DfurySmash6);
        DfuryGruntSound(self, DfurySoundOversmash);
        AiCharge(self, 10);
    }

    internal static void DfurySmash4(Ent self) { SetAnimofs(self, AnimDfurySmash, 5, DfurySmash5); AiCharge(self, 11); }
    internal static void DfurySmash3(Ent self) { SetAnimofs(self, AnimDfurySmash, 4, DfurySmash4); AiCharge(self, 9); MonsterFootstep(self, false); }
    internal static void DfurySmash2(Ent self) { SetAnimofs(self, AnimDfurySmash, 3, DfurySmash3); AiCharge(self, 13); }
    internal static void DfurySmash1(Ent self) { SetAnimofs(self, AnimDfurySmash, 2, DfurySmash2); AiCharge(self, 1); }

    internal static void DfuryRswing8(Ent self)
    {
        SetAnimofs(self, AnimDfuryRswing, 8, DfuryRun1);
        AiCharge(self, 1);
        if (AiCheckmelee(self, 70, 0) && self.Enemy.Health > 0)
            SetThink(self, DfuryLswing3);
    }

    internal static void DfuryRswing7(Ent self) { SetAnimofs(self, AnimDfuryRswing, 7, DfuryRswing8); AiCharge(self, 2); MonsterFootstep(self, false); }

    internal static void DfuryRswing6(Ent self)
    {
        SetAnimofs(self, AnimDfuryRswing, 6, DfuryRswing7);
        AiCharge(self, 5);
        AiMelee(self, DeathType.FuryKnight, 70, true);
        DfurySwordSound(self);
    }

    internal static void DfuryRswing5(Ent self)
    {
        SetAnimofs(self, AnimDfuryRswing, 5, DfuryRswing6);
        AiCharge(self, 7);
        AiMelee(self, DeathType.FuryKnight, 70, true);
    }

    internal static void DfuryRswing4(Ent self)
    {
        SetAnimofs(self, AnimDfuryRswing, 4, DfuryRswing5);
        AiCharge(self, 8);
        AiMelee(self, DeathType.FuryKnight, 70, true);
        MonsterFootstep(self, false);
    }

    internal static void DfuryRswing3(Ent self)
    {
        SetAnimofs(self, AnimDfuryRswing, 3, DfuryRswing4);
        DfuryGruntSound(self, DfurySoundLrfury);
        AiCharge(self, 5);
    }

    internal static void DfuryRswing1(Ent self) { SetAnimofs(self, AnimDfuryRswing, 2, DfuryRswing3); AiCharge(self, 2); }

    internal static void DfuryLswing8(Ent self)
    {
        SetAnimofs(self, AnimDfuryLswing, 8, DfuryRun1);
        AiCharge(self, 1);
        if (AiCheckmelee(self, 70, 0) && self.Enemy.Health > 0)
            SetThink(self, DfuryRswing3);
    }

    internal static void DfuryLswing7(Ent self) { SetAnimofs(self, AnimDfuryLswing, 7, DfuryLswing8); AiCharge(self, 2); MonsterFootstep(self, false); }

    internal static void DfuryLswing6(Ent self)
    {
        SetAnimofs(self, AnimDfuryLswing, 6, DfuryLswing7);
        AiCharge(self, 5);
        AiMelee(self, DeathType.FuryKnight, 70, true);
        DfurySwordSound(self);
    }

    internal static void DfuryLswing5(Ent self)
    {
        SetAnimofs(self, AnimDfuryLswing, 5, DfuryLswing6);
        AiCharge(self, 7);
        AiMelee(self, DeathType.FuryKnight, 70, true);
    }

    internal static void DfuryLswing4(Ent self)
    {
        SetAnimofs(self, AnimDfuryLswing, 4, DfuryLswing5);
        AiCharge(self, 8);
        AiMelee(self, DeathType.FuryKnight, 70, true);
        MonsterFootstep(self, false);
    }

    internal static void DfuryLswing3(Ent self)
    {
        SetAnimofs(self, AnimDfuryLswing, 3, DfuryLswing4);
        DfuryGruntSound(self, DfurySoundOptional);
        AiCharge(self, 5);
    }

    internal static void DfuryLswing1(Ent self) { SetAnimofs(self, AnimDfuryLswing, 2, DfuryLswing3); AiCharge(self, 2); }

    internal static void DfuryJumpTouch(Ent self, Ent toucher)
    {
        if (self.Health < 1)
            return;
        AiJumpbreakable(self, toucher, 30);
        SetTouch(self, null);
        SetThink(self, DfuryLunge9);
        if (CanDamage(toucher, self))
        {
            if (VLen(self.Velocity) > 300)
            {
                float ldmg = 20 + 10 * Random();
                TDamage(toucher, self, self, ldmg, DeathType.FuryKnight);
                SpawnTouchblood(self, ldmg * 3, toucher);
            }
        }
        if (!TCheckbottom(self))
        {
            if (IsOnGround(self))
            {
                if (self.Count < 2)
                    SetThink(self, DfuryLunge1);
            }
        }
        self.Nextthink = Time + 0.1f;
    }

    internal static void DfuryLunge8(Ent self)
    {
        SetAnimofs(self, AnimDfuryLunge, 8, DfuryLunge8);
        if (self.Velocity == Vector3.Zero || self.Oldorigin == self.Origin)
        {
            self.IdealYaw = Random() * 360;
            SetThink(self, DfuryLunge4);
        }
        self.Oldorigin = self.Origin;
    }

    internal static void DfuryLunge15(Ent self)
    {
        SetAnimofs(self, AnimDfuryLunge, 15, DfuryRun1);
        self.Angles = self.Angles with { Z = 0 };
        self.Angles = self.Angles with { X = self.Angles.Z };
        if (AiCheckmelee(self, 70, 0) && self.Enemy.Health > 0)
            SetThink(self, DfuryRswing3);
    }

    internal static void DfuryLunge14(Ent self) { SetAnimofs(self, AnimDfuryLunge, 14, DfuryLunge15); AiCharge(self, 1); }

    internal static void DfuryLunge13(Ent self)
    {
        SetAnimofs(self, AnimDfuryLunge, 13, DfuryLunge14);
        AiCharge(self, 1);
        AiMelee(self, DeathType.FuryKnight, 70, true);
        MonsterFootstep(self, false);
    }

    internal static void DfuryLunge12(Ent self)
    {
        SetAnimofs(self, AnimDfuryLunge, 12, DfuryLunge13);
        AiCharge(self, 1);
        AiMelee(self, DeathType.FuryKnight, 70, true);
    }

    internal static void DfuryLunge11(Ent self)
    {
        SetAnimofs(self, AnimDfuryLunge, 11, DfuryLunge12);
        AiCharge(self, 4);
        AiMelee(self, DeathType.FuryKnight, 70, true);
        DfurySwordSound(self);
    }

    internal static void DfuryLunge10(Ent self)
    {
        SetAnimofs(self, AnimDfuryLunge, 10, DfuryLunge11);
        AiCharge(self, 5);
        AiMelee(self, DeathType.FuryKnight, 70, true);
    }

    internal static void DfuryLunge9(Ent self) { SetAnimofs(self, AnimDfuryLunge, 9, DfuryLunge10); AiMelee(self, DeathType.FuryKnight, 70, true); }
    internal static void DfuryLunge7(Ent self) { SetAnimofs(self, AnimDfuryLunge, 7, DfuryLunge8); WParryTrigger(self, 0); }
    internal static void DfuryLunge6(Ent self) { SetAnimofs(self, AnimDfuryLunge, 6, DfuryLunge7); }
    internal static void DfuryLunge5(Ent self) { SetAnimofs(self, AnimDfuryLunge, 5, DfuryLunge6); }

    internal static void DfuryLunge4(Ent self)
    {
        SetAnimofs(self, AnimDfuryLunge, 4, DfuryLunge5);
        AiFace(self);
        self.JumpFlag = Time + 2;
        SetTouch(self, DfuryJumpTouch);
        FixedMakeVectors(self.Angles);
        self.Velocity = (v_forward * 500) + (V(0, 0, 1) * 250);
        UnsetOnGround(self);
        self.Oldorigin = self.Origin;
    }

    internal static void DfuryLunge3(Ent self) { SetAnimofs(self, AnimDfuryLunge, 3, DfuryLunge4); AiFace(self); }
    internal static void DfuryLunge2(Ent self) { SetAnimofs(self, AnimDfuryLunge, 2, DfuryLunge3); AiFace(self); }

    internal static void DfuryLunge1(Ent self)
    {
        SetAnimofs(self, AnimDfuryLunge, 1, DfuryLunge2);
        AiFace(self);
        self.JumpFlag = Time + 2;
        DfuryGruntSound(self, DfurySoundJump);
    }

    internal static void DfuryWatk22(Ent self)
    {
        SetAnimofs(self, AnimDfuryWAttack, 22, DfuryRun1);
        AiCharge(self, 21);
        if (self.Enemy.Health > 0)
        {
            if (AiCheckmelee(self, 70, 0))
                SetThink(self, DfuryRswing3);
            else if (AiCheckmelee(self, 150, 0))
                SetThink(self, DfurySlice1);
            else if (Random() < 0.3f)
                SetThink(self, DfuryMagic);
        }
    }

    internal static void DfuryWatk21(Ent self) { SetAnimofs(self, AnimDfuryWAttack, 21, DfuryWatk22); AiCharge(self, 25); }
    internal static void DfuryWatk20(Ent self) { SetAnimofs(self, AnimDfuryWAttack, 20, DfuryWatk21); AiCharge(self, 24); }
    internal static void DfuryWatk19(Ent self) { SetAnimofs(self, AnimDfuryWAttack, 19, DfuryWatk20); AiCharge(self, 22); }

    internal static void DfuryWatk18(Ent self)
    {
        SetAnimofs(self, AnimDfuryWAttack, 18, DfuryWatk19);
        AiCharge(self, 21);
        AiMelee(self, DeathType.FuryKnight, 70, true);
    }

    internal static void DfuryWatk17(Ent self)
    {
        SetAnimofs(self, AnimDfuryWAttack, 17, DfuryWatk18);
        AiCharge(self, 19);
        AiMelee(self, DeathType.FuryKnight, 70, true);
        MonsterFootstep(self, false);
    }

    internal static void DfuryWatk16(Ent self)
    {
        SetAnimofs(self, AnimDfuryWAttack, 16, DfuryWatk17);
        AiCharge(self, 19);
        DfurySwordSound(self);
        AiMelee(self, DeathType.FuryKnight, 70, true);
    }

    internal static void DfuryWatk15(Ent self) { SetAnimofs(self, AnimDfuryWAttack, 15, DfuryWatk16); AiCharge(self, 18); }

    internal static void DfuryWatk14(Ent self)
    {
        SetAnimofs(self, AnimDfuryWAttack, 14, DfuryWatk15);
        AiCharge(self, 18);
        DfuryGruntSound(self, DfurySoundOptional);
    }

    internal static void DfuryWatk13(Ent self) { SetAnimofs(self, AnimDfuryWAttack, 13, DfuryWatk14); AiCharge(self, 18); }
    internal static void DfuryWatk12(Ent self) { SetAnimofs(self, AnimDfuryWAttack, 12, DfuryWatk13); AiCharge(self, 19); }
    internal static void DfuryWatk11(Ent self) { SetAnimofs(self, AnimDfuryWAttack, 11, DfuryWatk12); AiCharge(self, 19); }

    internal static void DfuryWatk10(Ent self)
    {
        SetAnimofs(self, AnimDfuryWAttack, 10, DfuryWatk11);
        AiCharge(self, 21);
        AiMelee(self, DeathType.FuryKnight, 70, true);
    }

    internal static void DfuryWatk9(Ent self)
    {
        SetAnimofs(self, AnimDfuryWAttack, 9, DfuryWatk10);
        AiCharge(self, 23);
        AiMelee(self, DeathType.FuryKnight, 70, true);
    }

    internal static void DfuryWatk8(Ent self)
    {
        SetAnimofs(self, AnimDfuryWAttack, 8, DfuryWatk9);
        AiCharge(self, 22);
        DfurySwordSound(self);
        AiMelee(self, DeathType.FuryKnight, 70, true);
    }

    internal static void DfuryWatk7(Ent self) { SetAnimofs(self, AnimDfuryWAttack, 7, DfuryWatk8); AiCharge(self, 19); MonsterFootstep(self, false); }
    internal static void DfuryWatk6(Ent self) { SetAnimofs(self, AnimDfuryWAttack, 6, DfuryWatk7); AiCharge(self, 18); }

    internal static void DfuryWatk5(Ent self)
    {
        SetAnimofs(self, AnimDfuryWAttack, 5, DfuryWatk6);
        AiCharge(self, 18);
        DfuryGruntSound(self, DfurySoundRunswing);
    }

    internal static void DfuryWatk4(Ent self) { SetAnimofs(self, AnimDfuryWAttack, 4, DfuryWatk5); AiCharge(self, 18); }
    internal static void DfuryWatk3(Ent self) { SetAnimofs(self, AnimDfuryWAttack, 3, DfuryWatk4); AiCharge(self, 18); }
    internal static void DfuryWatk1(Ent self) { SetAnimofs(self, AnimDfuryWAttack, 2, DfuryWatk3); AiCharge(self, 18); MonsterFootstep(self, false); }

    internal static void DfuryMelee(Ent self)
    {
        if (IsMonster(self.Enemy))
            DfurySmash1(self);
        else
        {
            self.Lip = self.Meleeattack;
            while (self.Lip == self.Meleeattack)
                self.Lip = Rint(Random() * 2);
            self.Meleeattack = self.Lip;
            if (self.Meleeattack == 0)
                DfuryLswing1(self);
            else if (self.Meleeattack == 1)
                DfuryRswing1(self);
            else
                DfurySmash1(self);
        }
    }

    internal static void DfuryMagicaShot(Ent self, float offset)
    {
        if (!self.Enemy)
            return;
        if (self.Health < 1)
            return;
        PlaySound(self, ChWeaponSingle, "hknight/attack1.wav", 1, AttnNorm);
        float shotcount = 0f;
        if (Random() < 0.5f)
            shotcount = 2;
        else
            shotcount = 3;
        Vector3 offang = VecToAngles(self.Enemy.Origin - self.Origin);
        offang.Y += offset * 6;
        MakeVectors(offang);
        while (shotcount > 0)
        {
            Vector3 soffset = v_forward * 20 + v_up * Random() * 20;
            TraceLine(self.Origin, self.Origin + soffset, MoveNomonsters, self);
            if (!trace_startsolid)
                soffset.Z += 24;
            soffset = self.Origin + soffset;
            Vector3 dir = Normalize(v_forward);
            dir.Z = 0 - dir.Z + (Random() - 0.5f) * 0.1f;
            Ent newmis = LaunchSpike(self, soffset, dir);
            newmis.Projectiledeathtype = DeathType.FuryKnight;
            newmis.Classname = "dfury_spike";
            SetSize(newmis, Vector3.Zero, Vector3.Zero);
            newmis.Velocity = dir * 400;
            CsqcProjectile(newmis, true, QuakeProjectileId.DfuryMagica, true);
            shotcount -= 1;
        }
    }

    internal static void DfuryMagicbShot(Ent self)
    {
        if (!self.Enemy)
            return;
        if (self.Health < 1)
            return;
        PlaySound(self, ChWeaponSingle, "hknight/attack1.wav", 1, AttnNorm);
        float offset = -4;
        float shotcount = 3;
        while (shotcount > 0)
        {
            Vector3 offang = VecToAngles(self.Enemy.Origin - self.Origin);
            offang.Y += offset;
            MakeVectors(offang);
            Vector3 soffset = v_forward * 20 + v_up * (5 + Random() * 10);
            TraceLine(self.Origin, self.Origin + soffset, MoveNomonsters, self);
            if (!trace_startsolid)
                soffset.Z += 24;
            soffset = self.Origin + soffset;
            Vector3 dir = Normalize(v_forward);
            dir.Z = 0 - dir.Z + (Random() - 0.5f) * 0.1f;
            Ent newmis = LaunchSpike(self, soffset, dir);
            newmis.Projectiledeathtype = DeathType.FuryKnight;
            newmis.Classname = "dfury_spike";
            newmis.Dmg = 20;
            SetSize(newmis, Vector3.Zero, Vector3.Zero);
            newmis.Velocity = dir * 400;
            CsqcProjectile(newmis, true, QuakeProjectileId.DfuryMagicb, true);
            offset += 4;
            shotcount -= 1;
        }
    }

    internal static void DfuryAttachmentFinish(Ent self)
    {
        if (self.State != 0)
        {
            self.State = 0;
            self.Alpha = 0.1f;
            SetModel(self, "null");
        }
    }

    internal static void DfuryAttachmentSetup(Ent self, float skincolor)
    {
        if (self.Attachment && self.Attachment.State == 0)
        {
            self.Attachment.State = 1;
            SetModel(self.Attachment, "progs/mon_dfury_glow.mdl");
            self.Attachment.Alpha = 0.1f;
            self.Attachment.Skin = skincolor;
            SetOrigin(self.Attachment, self.Origin);
            self.Attachment.Angles = self.Angles;
            self.Attachment.Nextthink = Time + 0.15f;
            SetThink(self.Attachment, DfuryAttachmentFinish);
        }
    }

    internal static void DfuryAttachmentUpdate(Ent self)
    {
        if (self.Attachment && self.Attachment.State != 0)
        {
            SetOrigin(self.Attachment, self.Origin);
            self.Attachment.Angles = self.Angles;
            self.Attachment.Frame = self.Frame;
            self.Attachment.Alpha = 0.3f + Random() * 0.7f;
            self.Attachment.Nextthink = Time + 0.15f;
            SetThink(self.Attachment, DfuryAttachmentFinish);
        }
    }

    internal static void DfuryMagica15(Ent self) { SetAnimofs(self, AnimDfuryMagica, 16, DfuryRun1); }

    internal static void DfuryMagica14(Ent self)
    {
        SetAnimofs(self, AnimDfuryMagica, 15, DfuryMagica15);
        DfuryAttachmentUpdate(self);
        DfuryMagicaShot(self, 2);
    }

    internal static void DfuryMagica13(Ent self)
    {
        SetAnimofs(self, AnimDfuryMagica, 14, DfuryMagica14);
        DfuryAttachmentUpdate(self);
        DfuryMagicaShot(self, 1);
    }

    internal static void DfuryMagica12(Ent self)
    {
        SetAnimofs(self, AnimDfuryMagica, 13, DfuryMagica13);
        DfuryAttachmentUpdate(self);
        DfuryMagicaShot(self, 0);
    }

    internal static void DfuryMagica11(Ent self)
    {
        SetAnimofs(self, AnimDfuryMagica, 12, DfuryMagica12);
        DfuryAttachmentUpdate(self);
        DfuryMagicaShot(self, -1);
    }

    internal static void DfuryMagica10(Ent self)
    {
        SetAnimofs(self, AnimDfuryMagica, 11, DfuryMagica11);
        DfuryAttachmentUpdate(self);
        DfuryMagicaShot(self, -3);
    }

    internal static void DfuryMagica9(Ent self) { SetAnimofs(self, AnimDfuryMagica, 10, DfuryMagica10); AiCharge(self, 2); DfuryAttachmentUpdate(self); }
    internal static void DfuryMagica8(Ent self) { SetAnimofs(self, AnimDfuryMagica, 9, DfuryMagica9); AiCharge(self, 2); DfuryAttachmentUpdate(self); }
    internal static void DfuryMagica7(Ent self) { SetAnimofs(self, AnimDfuryMagica, 8, DfuryMagica8); AiCharge(self, 2); DfuryAttachmentUpdate(self); }
    internal static void DfuryMagica6(Ent self) { SetAnimofs(self, AnimDfuryMagica, 7, DfuryMagica7); AiCharge(self, 2); DfuryAttachmentUpdate(self); }
    internal static void DfuryMagica5(Ent self) { SetAnimofs(self, AnimDfuryMagica, 6, DfuryMagica6); AiCharge(self, 2); DfuryAttachmentSetup(self, 0); }
    internal static void DfuryMagica4(Ent self) { SetAnimofs(self, AnimDfuryMagica, 5, DfuryMagica5); AiFace(self); }
    internal static void DfuryMagica3(Ent self) { SetAnimofs(self, AnimDfuryMagica, 4, DfuryMagica4); AiFace(self); }
    internal static void DfuryMagica2(Ent self) { SetAnimofs(self, AnimDfuryMagica, 3, DfuryMagica3); AiFace(self); }
    internal static void DfuryMagica1(Ent self) { SetAnimofs(self, AnimDfuryMagica, 2, DfuryMagica2); AiFace(self); }
    internal static void DfuryMagicb13(Ent self) { SetAnimofs(self, AnimDfuryMagica, 13, DfuryRun1); }
    internal static void DfuryMagicb12(Ent self) { SetAnimofs(self, AnimDfuryMagicb, 12, DfuryMagicb13); }
    internal static void DfuryMagicb11(Ent self) { SetAnimofs(self, AnimDfuryMagicb, 11, DfuryMagicb12); }
    internal static void DfuryMagicb10(Ent self) { SetAnimofs(self, AnimDfuryMagicb, 10, DfuryMagicb11); DfuryAttachmentUpdate(self); }

    internal static void DfuryMagicb9(Ent self)
    {
        SetAnimofs(self, AnimDfuryMagicb, 9, DfuryMagicb10);
        AiFace(self);
        DfuryAttachmentUpdate(self);
        DfuryMagicbShot(self);
    }

    internal static void DfuryMagicb8(Ent self) { SetAnimofs(self, AnimDfuryMagicb, 8, DfuryMagicb9); AiFace(self); DfuryAttachmentUpdate(self); }
    internal static void DfuryMagicb7(Ent self) { SetAnimofs(self, AnimDfuryMagicb, 7, DfuryMagicb8); AiFace(self); DfuryAttachmentUpdate(self); }
    internal static void DfuryMagicb6(Ent self) { SetAnimofs(self, AnimDfuryMagicb, 6, DfuryMagicb7); AiFace(self); DfuryAttachmentUpdate(self); }
    internal static void DfuryMagicb5(Ent self) { SetAnimofs(self, AnimDfuryMagicb, 5, DfuryMagicb6); AiFace(self); DfuryAttachmentUpdate(self); }
    internal static void DfuryMagicb4(Ent self) { SetAnimofs(self, AnimDfuryMagicb, 4, DfuryMagicb5); AiFace(self); DfuryAttachmentUpdate(self); }
    internal static void DfuryMagicb3(Ent self) { SetAnimofs(self, AnimDfuryMagicb, 3, DfuryMagicb4); AiFace(self); DfuryAttachmentUpdate(self); }
    internal static void DfuryMagicb2(Ent self) { SetAnimofs(self, AnimDfuryMagicb, 2, DfuryMagicb3); AiFace(self); DfuryAttachmentSetup(self, 1); }
    internal static void DfuryMagicb1(Ent self) { SetAnimofs(self, AnimDfuryMagicb, 1, DfuryMagicb2); }

    internal static void DfuryMagic(Ent self)
    {
        self.AttackFinished = Time + 2 + Random();
        if (VLen(self.Enemy.Origin - self.Origin) < 150)
            DfuryMagica1(self);
        else
        {
            if (Random() < 0.2f)
                DfuryMagica1(self);
            else
                DfuryMagicb1(self);
        }
    }

    internal static void DfuryPainA5(Ent self) { SetAnimofs(self, AnimDfuryPainA, 5, DfuryRun1); }
    internal static void DfuryPainA4(Ent self) { SetAnimofs(self, AnimDfuryPainA, 4, DfuryPainA5); }
    internal static void DfuryPainA3(Ent self) { SetAnimofs(self, AnimDfuryPainA, 3, DfuryPainA4); }
    internal static void DfuryPainA2(Ent self) { SetAnimofs(self, AnimDfuryPainA, 2, DfuryPainA3); }
    internal static void DfuryPainA1(Ent self) { SetAnimofs(self, AnimDfuryPainA, 1, DfuryPainA2); }
    internal static void DfuryPainD11(Ent self) { SetAnimofs(self, AnimDfuryPainD, 11, DfuryRun1); }
    internal static void DfuryPainD10(Ent self) { SetAnimofs(self, AnimDfuryPainD, 10, DfuryPainD11); }
    internal static void DfuryPainD9(Ent self) { SetAnimofs(self, AnimDfuryPainD, 9, DfuryPainD10); }
    internal static void DfuryPainD8(Ent self) { SetAnimofs(self, AnimDfuryPainD, 8, DfuryPainD9); MonsterFootstep(self, false); }
    internal static void DfuryPainD7(Ent self) { SetAnimofs(self, AnimDfuryPainD, 7, DfuryPainD8); }
    internal static void DfuryPainD6(Ent self) { SetAnimofs(self, AnimDfuryPainD, 6, DfuryPainD7); }
    internal static void DfuryPainD5(Ent self) { SetAnimofs(self, AnimDfuryPainD, 5, DfuryPainD6); }
    internal static void DfuryPainD4(Ent self) { SetAnimofs(self, AnimDfuryPainD, 4, DfuryPainD5); MonsterFootstep(self, false); }
    internal static void DfuryPainD3(Ent self) { SetAnimofs(self, AnimDfuryPainD, 3, DfuryPainD4); }
    internal static void DfuryPainD2(Ent self) { SetAnimofs(self, AnimDfuryPainD, 2, DfuryPainD3); }
    internal static void DfuryPainD1(Ent self) { SetAnimofs(self, AnimDfuryPainD, 1, DfuryPainD2); }

    internal static void DfuryPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        PlaySound(self, ChVoice, "hknight/pain1.wav", 1, AttnNorm);
        if (Random() < 0.9f)
            DfuryPainA1(self);
        else if (Random() < 0.5f)
        {
            self.PainFinished = Time + 2;
            DfuryPainD1(self);
        }
        else
        {
            self.PainFinished = Time + 1.1f;
            self.Axhitme = false;
            DfuryPainD1(self);
        }
    }

    internal static void DfuryDie16(Ent self) { SetAnimofs(self, AnimDfuryDeath, 17, DfuryDie16); CorpseThink(self); }
    internal static void DfuryDie15(Ent self) { SetAnimofs(self, AnimDfuryDeath, 16, DfuryDie16); }

    internal static void DfuryDie14(Ent self)
    {
        SetAnimofs(self, AnimDfuryDeath, 15, DfuryDie15);
        PlaySound(self, ChWeaponSingle, "gibs/gibmetala.wav", 1, AttnNorm);
    }

    internal static void DfuryDie13(Ent self) { SetAnimofs(self, AnimDfuryDeath, 14, DfuryDie14); }
    internal static void DfuryDie12(Ent self) { SetAnimofs(self, AnimDfuryDeath, 13, DfuryDie13); }
    internal static void DfuryDie11(Ent self) { SetAnimofs(self, AnimDfuryDeath, 12, DfuryDie12); }
    internal static void DfuryDie10(Ent self) { SetAnimofs(self, AnimDfuryDeath, 11, DfuryDie11); }
    internal static void DfuryDie9(Ent self) { SetAnimofs(self, AnimDfuryDeath, 10, DfuryDie10); AiForward(self, 11); }
    internal static void DfuryDie8(Ent self) { SetAnimofs(self, AnimDfuryDeath, 9, DfuryDie9); AiForward(self, 10); }
    internal static void DfuryDie7(Ent self) { SetAnimofs(self, AnimDfuryDeath, 8, DfuryDie8); }

    internal static void DfuryDie6(Ent self)
    {
        SetAnimofs(self, AnimDfuryDeath, 7, DfuryDie7);
        PlaySound(self, ChWeaponSingle, "gibs/gibmetala.wav", 1, AttnNorm);
    }

    internal static void DfuryDie5(Ent self) { SetAnimofs(self, AnimDfuryDeath, 6, DfuryDie6); }
    internal static void DfuryDie4(Ent self) { SetAnimofs(self, AnimDfuryDeath, 5, DfuryDie5); }
    internal static void DfuryDie3(Ent self) { SetAnimofs(self, AnimDfuryDeath, 4, DfuryDie4); AiForward(self, 7); }
    internal static void DfuryDie2(Ent self) { SetAnimofs(self, AnimDfuryDeath, 3, DfuryDie3); AiForward(self, 8); }
    internal static void DfuryDie1(Ent self) { SetAnimofs(self, AnimDfuryDeath, 2, DfuryDie2); self.Solid = SolidNot; AiForward(self, 10); }
    internal static void DfuryDieb14(Ent self) { SetAnimofs(self, AnimDfuryDeathb, 14, DfuryDieb14); CorpseThink(self); }
    internal static void DfuryDieb13(Ent self) { SetAnimofs(self, AnimDfuryDeathb, 13, DfuryDieb14); }
    internal static void DfuryDieb12(Ent self) { SetAnimofs(self, AnimDfuryDeathb, 12, DfuryDieb13); }
    internal static void DfuryDieb11(Ent self) { SetAnimofs(self, AnimDfuryDeathb, 11, DfuryDieb12); }
    internal static void DfuryDieb10(Ent self) { SetAnimofs(self, AnimDfuryDeathb, 10, DfuryDieb11); }
    internal static void DfuryDieb9(Ent self) { SetAnimofs(self, AnimDfuryDeathb, 9, DfuryDieb10); }
    internal static void DfuryDieb8(Ent self) { SetAnimofs(self, AnimDfuryDeathb, 8, DfuryDieb9); }
    internal static void DfuryDieb7(Ent self) { SetAnimofs(self, AnimDfuryDeathb, 7, DfuryDieb8); }

    internal static void DfuryDieb6(Ent self)
    {
        SetAnimofs(self, AnimDfuryDeathb, 6, DfuryDieb7);
        PlaySound(self, ChWeaponSingle, "gibs/gibmetalb.wav", 1, AttnNorm);
    }

    internal static void DfuryDieb5(Ent self) { SetAnimofs(self, AnimDfuryDeathb, 5, DfuryDieb6); }
    internal static void DfuryDieb4(Ent self) { SetAnimofs(self, AnimDfuryDeathb, 4, DfuryDieb5); }
    internal static void DfuryDieb3(Ent self) { SetAnimofs(self, AnimDfuryDeathb, 3, DfuryDieb4); }
    internal static void DfuryDieb2(Ent self) { SetAnimofs(self, AnimDfuryDeathb, 2, DfuryDieb3); }
    internal static void DfuryDieb1(Ent self) { SetAnimofs(self, AnimDfuryDeathb, 1, DfuryDieb2); self.Solid = SolidNot; }

    internal static void DfuryDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        if (self.Attachment)
            Delete(self.Attachment);
        self.Attachment = World;
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/h_dfury.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/w_dfurysword1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/w_dfurysword2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib_knfoot_r.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "hknight/death1.wav", 1, AttnNorm);
        if (Random() > 0.5f)
            DfuryDie1(self);
        else
            DfuryDieb1(self);
    }

    internal static void DfurySwordSound(Ent self)
    {
        float r = Random();
        if (r < 0.25f)
            PlaySound(self, ChWeaponSingle, "weapons/sword1a.wav", 1, AttnNorm);
        else if (r < 0.5f)
            PlaySound(self, ChWeaponSingle, "weapons/sword2a.wav", 1, AttnNorm);
        else if (r < 0.75f)
            PlaySound(self, ChWeaponSingle, "weapons/sword1b.wav", 1, AttnNorm);
        else
            PlaySound(self, ChWeaponSingle, "weapons/sword2b.wav", 1, AttnNorm);
    }

    internal static void DfuryGruntSound(Ent self, float soundtype)
    {
        if (soundtype == DfurySoundPullapart)
            PlaySound(self, ChWeaponSingle, "dknight/dfury_grunt3.wav", 1, AttnNorm);
        else if (soundtype == DfurySoundOversmash)
            PlaySound(self, ChWeaponSingle, "dknight/dfury_grunt4.wav", 1, AttnNorm);
        else if (soundtype == DfurySoundJump)
            PlaySound(self, ChWeaponSingle, "dknight/dfury_leap.wav", 1, AttnNorm);
        else
        {
            if (soundtype == DfurySoundOptional && Random() < 0.8f)
                return;
            float r = Random();
            self.Weaponswitch = 0.6f + Random() * 0.4f;
            if (r < 0.25f)
                PlaySound(self, ChWeaponSingle, "dknight/dfury_grunt1.wav", self.Weaponswitch, AttnNorm);
            else if (r < 0.5f)
                PlaySound(self, ChWeaponSingle, "dknight/dfury_grunt2.wav", self.Weaponswitch, AttnNorm);
            else if (r < 0.75f)
                PlaySound(self, ChWeaponSingle, "dknight/dfury_grunt3.wav", self.Weaponswitch, AttnNorm);
            else
                PlaySound(self, ChWeaponSingle, "dknight/dfury_grunt4.wav", self.Weaponswitch, AttnNorm);
        }
    }

    internal static bool DFuryCheckAttack(Ent self)
    {
        if (Time < self.AttackFinished)
            return false;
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
        if (AiCheckmelee(self, 70, 0))
        {
            self.AttackState = AsMelee;
            self.StartMelee();
            return true;
        }
        if (self.Movespeed < 0)
        {
            self.AttackState = AsMissile;
            return true;
        }
        if (VLen(self.Enemy.Origin - self.Origin) < 150)
        {
            DfurySlice1(self);
            self.AttackState = AsMelee;
            return true;
        }
        if (self.JumpFlag < Time && Infront(self, self.Enemy))
        {
            if (self.Enemy.Origin.Z <= self.Origin.Z)
            {
                float edist = VLen2(self.Enemy.Origin - self.Origin);
                if (edist > 150 && edist < 350)
                {
                    self.AttackFinished = Time + Random();
                    self.Count = 0;
                    if (Random() < 0.65f)
                        DfuryLunge1(self);
                    else
                        DfuryWatk1(self);
                    return true;
                }
            }
        }
        float achance = 0;
        if (self.EnemyRange == RangeMelee)
            achance = 0.9f;
        else if (self.EnemyRange == RangeNear)
            achance = 0.4f;
        else if (self.EnemyRange > RangeNear && self.JumpFlag == -1)
            achance = 0.4f;
        else
            achance = 0;
        if (Random() < achance)
        {
            self.AttackState = AsMissile;
            return true;
        }
        return false;
    }

    internal static void SpawnMonsterDfury(Ent self) { MonsterStart(self, true, Monsters.FuryKnight); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Meleeattack = Rint(Random() * 5);
        actor.Weaponswitch = Time + 5;
        if (!actor.Attachment)
            actor.Attachment = SpawnEntity();
        actor.Attachment.Owner = actor;
        actor.Attachment.Classname = "attachment";
        SetSize(actor.Attachment, Vector3.Zero, Vector3.Zero);
        SetMovetype(actor.Attachment, MovetypeNone);
        actor.Attachment.Solid = SolidNot;
        SetOrigin(actor.Attachment, actor.Origin);
        actor.Health = 400;
        actor.Gibhealth = -40;
        actor.ThStand = DfuryStandL1;
        actor.ThWalk = DfuryWalk1;
        actor.ThRun = DfuryRun1;
        actor.ThMelee = DfuryMelee;
        actor.ThMissile = DfuryMagic;
        actor.ThPain = DfuryPain;
        actor.ThDie = DfuryDie;
        actor.Checkattack = DFuryCheckAttack;
        actor.Steptype = FsTypemedium;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "dknight/dfury_sight.wav", 1, AttnNorm);
        return true;
    }

    internal static void StarFire(QuakeMonsterScript? self, Ent actor, EntitySlot weaponentity)
    {
        QuakeMonsterScript? mon = Monsters.Knight;
        if (mon.StarFire is not null)
            mon.StarFire?.Invoke(mon, actor, weaponentity);
    }
}
