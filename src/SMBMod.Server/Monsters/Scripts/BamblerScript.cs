#nullable disable warnings
// Converted from common/monsters/monster/bambler.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class BamblerScript
{
    internal const int AnimBamStand = 0;
    internal const int AnimBamWalk = 17;
    internal const int AnimBamRun = 29;
    internal const int AnimBamSmash = 35;
    internal const int AnimBamSwingr = 47;
    internal const int AnimBamSwingl = 56;
    internal const int AnimBamMagic = 65;
    internal const int AnimBamPain = 77;
    internal const int AnimBamDeath = 83;
    internal const int MonBamblerElmo = 1 << (1);

    internal static void BamStand1(Ent self)
    {
        SetThink(self, BamStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 12)
            self.Walkframe = 0;
        self.Frame = AnimBamStand + self.Walkframe;
        AiStand(self);
    }

    internal static void BamWalk1(Ent self)
    {
        MonsterAnimate(self, AnimBamWalk, 12, BamWalk1, BamWalk1);
        float mspeed = 10;
        switch (self.Walkframe + 1)
        {
            case 1:
                mspeed = 10;
                break;
            case 2:
                mspeed = 9;
                break;
            case 3:
                mspeed = 9;
                break;
            case 4:
                mspeed = 5;
                break;
            case 5:
                mspeed = 6;
                break;
            case 6:
                mspeed = 12;
                break;
            case 7:
                mspeed = 8;
                break;
            case 8:
                mspeed = 3;
                break;
            case 9:
                mspeed = 13;
                break;
            case 10:
                mspeed = 9;
                break;
            case 11:
                mspeed = 7;
                break;
            case 12:
                mspeed = 7;
                if (Random() > 0.8f)
                {
                    if ((self.Spawnflags & MonBamblerElmo) != 0)
                        PlaySound(self, ChVoice, "bambler/elmo_idle.wav", 1, AttnNorm);
                    else
                        PlaySound(self, ChVoice, "bambler/sidle.wav", 1, AttnIdle);
                }
                break;
        }
        AiWalk(self, mspeed);
    }

    internal static void BamRun6(Ent self)
    {
        SetAnimofs(self, AnimBamRun, 6, BamRun1);
        AiRun(self, 20);
        if (Random() > 0.8f)
        {
            if ((self.Spawnflags & MonBamblerElmo) != 0)
                PlaySound(self, ChVoice, "bambler/elmo_idle.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "bambler/sidle.wav", 1, AttnIdle);
        }
    }

    internal static void BamRun5(Ent self) { SetAnimofs(self, AnimBamRun, 5, BamRun6); AiRun(self, 24); }
    internal static void BamRun4(Ent self) { SetAnimofs(self, AnimBamRun, 4, BamRun5); AiRun(self, 20); }
    internal static void BamRun3(Ent self) { SetAnimofs(self, AnimBamRun, 3, BamRun4); AiRun(self, 20); }
    internal static void BamRun2(Ent self) { SetAnimofs(self, AnimBamRun, 2, BamRun3); AiRun(self, 24); }
    internal static void BamRun1(Ent self) { SetAnimofs(self, AnimBamRun, 1, BamRun2); AiRun(self, 20); }
    internal static void BamSmash12(Ent self) { SetAnimofs(self, AnimBamSmash, 12, BamRun1); AiCharge(self, 4); }
    internal static void BamSmash11(Ent self) { SetAnimofs(self, AnimBamSmash, 11, BamSmash12); AiCharge(self, 5); }

    internal static void BamSmash10(Ent self)
    {
        SetAnimofs(self, AnimBamSmash, 10, BamSmash11);
        if (!self.Enemy)
            return;
        AiCharge(self, 0);
        if (VLen(self.Enemy.Origin - self.Origin) > 100)
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        float ldmg = (Random() + Random() + Random()) * 40;
        TDamage(self.Enemy, self, self, ldmg, DeathType.Bambler);
        if ((self.Spawnflags & MonBamblerElmo) != 0)
            PlaySound(self, ChVoice, "bambler/elmo_smack.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "bambler/smack.wav", 1, AttnNorm);
        SpawnMeatSpray(self, self.Origin + v_forward * 16, Crandom() * 100 * v_right);
        SpawnMeatSpray(self, self.Origin + v_forward * 16, Crandom() * 100 * v_right);
    }

    internal static void BamSmash9(Ent self) { SetAnimofs(self, AnimBamSmash, 9, BamSmash10); AiCharge(self, 0); }
    internal static void BamSmash8(Ent self) { SetAnimofs(self, AnimBamSmash, 8, BamSmash9); AiCharge(self, 0); }
    internal static void BamSmash7(Ent self) { SetAnimofs(self, AnimBamSmash, 7, BamSmash8); AiCharge(self, 0); }
    internal static void BamSmash6(Ent self) { SetAnimofs(self, AnimBamSmash, 6, BamSmash7); AiCharge(self, 1); }
    internal static void BamSmash5(Ent self) { SetAnimofs(self, AnimBamSmash, 5, BamSmash6); AiCharge(self, 4); }
    internal static void BamSmash4(Ent self) { SetAnimofs(self, AnimBamSmash, 4, BamSmash5); AiCharge(self, 5); }
    internal static void BamSmash3(Ent self) { SetAnimofs(self, AnimBamSmash, 3, BamSmash4); AiCharge(self, 6); }
    internal static void BamSmash2(Ent self) { SetAnimofs(self, AnimBamSmash, 2, BamSmash3); AiCharge(self, 6); }

    internal static void BamSmash1(Ent self)
    {
        SetAnimofs(self, AnimBamSmash, 1, BamSmash2);
        PlaySound(self, ChVoice, "bambler/melee1.wav", 1, AttnNorm);
        AiCharge(self, 2);
    }

    internal static void BamClaw(Ent self, float side)
    {
        if (!self.Enemy)
            return;
        AiCharge(self, 10);
        if (VLen(self.Enemy.Origin - self.Origin) > 100)
            return;
        float ldmg = (Random() + Random() + Random()) * 20;
        TDamage(self.Enemy, self, self, ldmg, DeathType.Bambler);
        if ((self.Spawnflags & MonBamblerElmo) != 0)
            PlaySound(self, ChVoice, "bambler/elmo_smack.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "bambler/smack.wav", 1, AttnNorm);
        if (side != 0)
        {
            FixedMakeVectors(self.Angles);
            SpawnMeatSpray(self, self.Origin + v_forward * 16, side * v_right);
        }
    }

    internal static void BamSwingl1(Ent self)
    {
        MonsterAnimate(self, AnimBamSwingl, 9, BamSwingl1, BamRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                PlaySound(self, ChVoice, "bambler/melee2.wav", 1, AttnNorm);
                AiCharge(self, 5);
                break;
            case 2:
                AiCharge(self, 3);
                break;
            case 3:
                AiCharge(self, 7);
                break;
            case 4:
                AiCharge(self, 3);
                break;
            case 5:
                AiCharge(self, 7);
                break;
            case 6:
                AiCharge(self, 9);
                break;
            case 7:
                AiCharge(self, 5);
                BamClaw(self, 250);
                break;
            case 8:
                AiCharge(self, 4);
                break;
            case 9:
                AiCharge(self, 8);
                if (Random() < 0.5f)
                    SetThink(self, BamSwingr1);
                break;
        }
    }

    internal static void BamSwingr1(Ent self)
    {
        MonsterAnimate(self, AnimBamSwingr, 9, BamSwingr1, BamRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                PlaySound(self, ChVoice, "bambler/melee1.wav", 1, AttnNorm);
                AiCharge(self, 1);
                break;
            case 2:
                AiCharge(self, 8);
                break;
            case 3:
                AiCharge(self, 14);
                break;
            case 4:
                AiCharge(self, 7);
                break;
            case 5:
                AiCharge(self, 3);
                break;
            case 6:
                AiCharge(self, 6);
                break;
            case 7:
                AiCharge(self, 6);
                BamClaw(self, -250);
                break;
            case 8:
                AiCharge(self, 3);
                break;
            case 9:
                AiCharge(self, 10);
                if (Random() < 0.5f)
                    SetThink(self, BamSwingl1);
                break;
        }
    }

    internal static void BamMelee(Ent self)
    {
        float chance = Random();
        if (chance > 0.6f || self.Health >= self.MaxHealth)
            BamSmash1(self);
        else if (chance > 0.3f)
            BamSwingr1(self);
        else
            BamSwingl1(self);
    }

    internal static void BamPain1(Ent self) { MonsterAnimate(self, AnimBamPain, 6, BamPain1, BamRun1); }

    internal static void BamPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.Health <= 0)
            return;
        if (self.PainFinished > Time)
            return;
        self.PainFinished = Time;
        if ((self.Spawnflags & MonBamblerElmo) != 0)
            PlaySound(self, ChVoice, "bambler/elmo_hurt.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "bambler/shurt2.wav", 1, AttnNorm);
        if (Random() * 400 > damage)
            return;
        self.PainFinished = Time + 2;
        BamPain1(self);
    }

    internal static void BamDeath1(Ent self) { MonsterAnimate(self, AnimBamDeath, 11, BamDeath1, CorpseThink); }

    internal static void BamDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/h_bams.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        self.Solid = SolidNot;
        if ((self.Spawnflags & MonBamblerElmo) != 0)
            PlaySound(self, ChVoice, "bambler/elmo_die.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "bambler/sdeath.wav", 1, AttnNorm);
        BamDeath1(self);
    }

    internal static void SpawnMonsterBambler(Ent self) { MonsterStart(self, true, Monsters.Bambler); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (Skill == 3 && Random() <= 0.25f)
            actor.Spawnflags |= MonBamblerElmo;
        if ((actor.Spawnflags & MonBamblerElmo) != 0)
        {
            SetModel(actor, "progs/bambler_elmo.mdl");
            SetSize(actor, self.Mins, self.Maxs);
        }
        actor.Health = 450;
        actor.Gibhealth = -60;
        actor.ThStand = BamStand1;
        actor.ThWalk = BamWalk1;
        actor.ThRun = BamRun1;
        actor.ThDie = BamDie;
        actor.ThMelee = BamMelee;
        actor.ThPain = BamPain;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        if ((actor.Spawnflags & MonBamblerElmo) != 0)
            PlaySound(actor, ChVoice, "bambler/elmo_sight.wav", 1, AttnNorm);
        else
            PlaySound(actor, ChVoice, "bambler/ssight.wav", 1, AttnNorm);
        return true;
    }
}
