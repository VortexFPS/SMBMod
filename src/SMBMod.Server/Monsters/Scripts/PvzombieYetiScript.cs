#nullable disable warnings
// Converted from common/monsters/monster/pvzombie_yeti.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class PvzombieYetiScript
{
    internal const int AnimPvzYetiIdle = 0;
    internal const int AnimPvzYetiWalk = 9;
    internal const int AnimPvzYetiRun = 26;
    internal const int AnimPvzYetiPain = 35;
    internal const int AnimPvzYetiAttack = 42;
    internal const int AnimPvzYetiDeatha = 51;
    internal const int AnimPvzYetiDeathb = 64;
    internal const int AnimPvzYetiDeathc = 76;
    internal const int AnimPvzYetiDeathd = 88;

    internal static void PvzYetiBite(Ent self)
    {
        if (!self.Enemy)
            return;
        AiCharge(self, 4);
        if (!CanDamage(self.Enemy, self))
            return;
        if (VLen(self.Enemy.Origin - self.Origin) > 100)
            return;
        if (Random() > 0.5f)
            PlaySound(self, ChVoice, "pvz/chomp.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "pvz/chomp2.wav", 1, AttnNorm);
        float ldmg = (Random() + Random() + Random()) * 32;
        TDamage(self.Enemy, self, self, ldmg, DeathType.PvzombieYeti);
    }

    internal static void PvzYetiStand1(Ent self)
    {
        SetThink(self, PvzYetiStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 9)
            self.Walkframe = 0;
        self.Frame = AnimPvzYetiIdle + self.Walkframe;
        AiStand(self);
    }

    internal static void PvzYetiWalk17(Ent self) { SetAnimofs(self, AnimPvzYetiWalk, 17, PvzYetiWalk1); AiWalk(self, 5); }
    internal static void PvzYetiWalk16(Ent self) { SetAnimofs(self, AnimPvzYetiWalk, 16, PvzYetiWalk17); AiWalk(self, 5); MonsterFootstep(self, false); }
    internal static void PvzYetiWalk15(Ent self) { SetAnimofs(self, AnimPvzYetiWalk, 15, PvzYetiWalk16); AiWalk(self, 5); }
    internal static void PvzYetiWalk14(Ent self) { SetAnimofs(self, AnimPvzYetiWalk, 14, PvzYetiWalk15); AiWalk(self, 5); MonsterFootstep(self, false); }
    internal static void PvzYetiWalk13(Ent self) { SetAnimofs(self, AnimPvzYetiWalk, 13, PvzYetiWalk14); AiWalk(self, 5); }
    internal static void PvzYetiWalk12(Ent self) { SetAnimofs(self, AnimPvzYetiWalk, 12, PvzYetiWalk13); AiWalk(self, 5); MonsterFootstep(self, false); }
    internal static void PvzYetiWalk11(Ent self) { SetAnimofs(self, AnimPvzYetiWalk, 11, PvzYetiWalk12); AiWalk(self, 5); }
    internal static void PvzYetiWalk10(Ent self) { SetAnimofs(self, AnimPvzYetiWalk, 10, PvzYetiWalk11); AiWalk(self, 5); MonsterFootstep(self, false); }
    internal static void PvzYetiWalk9(Ent self) { SetAnimofs(self, AnimPvzYetiWalk, 9, PvzYetiWalk10); AiWalk(self, 5); }
    internal static void PvzYetiWalk8(Ent self) { SetAnimofs(self, AnimPvzYetiWalk, 8, PvzYetiWalk9); AiWalk(self, 5); MonsterFootstep(self, false); }
    internal static void PvzYetiWalk7(Ent self) { SetAnimofs(self, AnimPvzYetiWalk, 7, PvzYetiWalk8); AiWalk(self, 5); }
    internal static void PvzYetiWalk6(Ent self) { SetAnimofs(self, AnimPvzYetiWalk, 6, PvzYetiWalk7); AiWalk(self, 5); MonsterFootstep(self, false); }
    internal static void PvzYetiWalk5(Ent self) { SetAnimofs(self, AnimPvzYetiWalk, 5, PvzYetiWalk6); AiWalk(self, 5); }
    internal static void PvzYetiWalk4(Ent self) { SetAnimofs(self, AnimPvzYetiWalk, 4, PvzYetiWalk5); AiWalk(self, 5); MonsterFootstep(self, false); }
    internal static void PvzYetiWalk3(Ent self) { SetAnimofs(self, AnimPvzYetiWalk, 3, PvzYetiWalk4); AiWalk(self, 5); }
    internal static void PvzYetiWalk2(Ent self) { SetAnimofs(self, AnimPvzYetiWalk, 2, PvzYetiWalk3); AiWalk(self, 5); MonsterFootstep(self, false); }

    internal static void PvzYetiWalk1(Ent self)
    {
        SetAnimofs(self, AnimPvzYetiWalk, 1, PvzYetiWalk2);
        if (Random() < 0.25f)
        {
            if (Random() > 0.5f)
                PlaySound(self, ChVoice, "pvz/lowgroan.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "pvz/lowgroan2.wav", 1, AttnIdle);
        }
        AiWalk(self, 5);
    }

    internal static void PvzYetiRun8(Ent self) { SetAnimofs(self, AnimPvzYetiRun, 8, PvzYetiRun1); AiRun(self, 10); }
    internal static void PvzYetiRun7(Ent self) { SetAnimofs(self, AnimPvzYetiRun, 7, PvzYetiRun8); AiRun(self, 14); MonsterFootstep(self, false); }
    internal static void PvzYetiRun6(Ent self) { SetAnimofs(self, AnimPvzYetiRun, 6, PvzYetiRun7); AiRun(self, 9); }
    internal static void PvzYetiRun5(Ent self) { SetAnimofs(self, AnimPvzYetiRun, 5, PvzYetiRun6); AiRun(self, 10); }
    internal static void PvzYetiRun4(Ent self) { SetAnimofs(self, AnimPvzYetiRun, 4, PvzYetiRun5); AiRun(self, 9); MonsterFootstep(self, false); }
    internal static void PvzYetiRun3(Ent self) { SetAnimofs(self, AnimPvzYetiRun, 3, PvzYetiRun4); AiRun(self, 10); }
    internal static void PvzYetiRun2(Ent self) { SetAnimofs(self, AnimPvzYetiRun, 2, PvzYetiRun3); AiRun(self, 10); MonsterFootstep(self, false); }

    internal static void PvzYetiRun1(Ent self)
    {
        SetAnimofs(self, AnimPvzYetiRun, 1, PvzYetiRun2);
        if (Random() < 0.2f)
        {
            if (Random() > 0.5f)
                PlaySound(self, ChVoice, "pvz/lowgroan.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "pvz/lowgroan2.wav", 1, AttnIdle);
        }
        AiRun(self, 9);
    }

    internal static void PvzYetiAtta9(Ent self) { SetAnimofs(self, AnimPvzYetiAttack, 9, PvzYetiRun1); AiCharge(self, 0); }
    internal static void PvzYetiAtta8(Ent self) { SetAnimofs(self, AnimPvzYetiAttack, 8, PvzYetiAtta9); AiCharge(self, 0); }
    internal static void PvzYetiAtta7(Ent self) { SetAnimofs(self, AnimPvzYetiAttack, 7, PvzYetiAtta8); AiCharge(self, 0); MonsterFootstep(self, false); }
    internal static void PvzYetiAtta6(Ent self) { SetAnimofs(self, AnimPvzYetiAttack, 6, PvzYetiAtta7); AiCharge(self, 0); }
    internal static void PvzYetiAtta5(Ent self) { SetAnimofs(self, AnimPvzYetiAttack, 5, PvzYetiAtta6); AiCharge(self, 0); }
    internal static void PvzYetiAtta4(Ent self) { SetAnimofs(self, AnimPvzYetiAttack, 4, PvzYetiAtta5); PvzYetiBite(self); }
    internal static void PvzYetiAtta3(Ent self) { SetAnimofs(self, AnimPvzYetiAttack, 3, PvzYetiAtta4); AiCharge(self, 0); }
    internal static void PvzYetiAtta2(Ent self) { SetAnimofs(self, AnimPvzYetiAttack, 2, PvzYetiAtta3); AiCharge(self, 0); }
    internal static void PvzYetiAtta1(Ent self) { SetAnimofs(self, AnimPvzYetiAttack, 1, PvzYetiAtta2); AiCharge(self, 0); }
    internal static void PvzYetiLeap1(Ent self) { PvzYetiAtta1(self); }
    internal static void PvzYetiPain7(Ent self) { SetAnimofs(self, AnimPvzYetiPain, 7, PvzYetiRun1); }
    internal static void PvzYetiPain6(Ent self) { SetAnimofs(self, AnimPvzYetiPain, 6, PvzYetiPain7); }
    internal static void PvzYetiPain5(Ent self) { SetAnimofs(self, AnimPvzYetiPain, 5, PvzYetiPain6); }
    internal static void PvzYetiPain4(Ent self) { SetAnimofs(self, AnimPvzYetiPain, 4, PvzYetiPain5); }
    internal static void PvzYetiPain3(Ent self) { SetAnimofs(self, AnimPvzYetiPain, 3, PvzYetiPain4); }
    internal static void PvzYetiPain2(Ent self) { SetAnimofs(self, AnimPvzYetiPain, 2, PvzYetiPain3); }
    internal static void PvzYetiPain1(Ent self) { SetAnimofs(self, AnimPvzYetiPain, 1, PvzYetiPain2); }

    internal static void PvzYetiPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        PlaySound(self, ChVoice, "pvz/groan2.wav", 1, AttnNorm);
        self.PainFinished = Time + 1;
    }

    internal static void PvzYetiDiea13(Ent self) { SetAnimofs(self, AnimPvzYetiDeatha, 13, PvzYetiDiea13); CorpseThink(self); }
    internal static void PvzYetiDiea12(Ent self) { SetAnimofs(self, AnimPvzYetiDeatha, 12, PvzYetiDiea13); }
    internal static void PvzYetiDiea11(Ent self) { SetAnimofs(self, AnimPvzYetiDeatha, 11, PvzYetiDiea12); }
    internal static void PvzYetiDiea10(Ent self) { SetAnimofs(self, AnimPvzYetiDeatha, 10, PvzYetiDiea11); }
    internal static void PvzYetiDiea9(Ent self) { SetAnimofs(self, AnimPvzYetiDeatha, 9, PvzYetiDiea10); }
    internal static void PvzYetiDiea8(Ent self) { SetAnimofs(self, AnimPvzYetiDeatha, 8, PvzYetiDiea9); }
    internal static void PvzYetiDiea7(Ent self) { SetAnimofs(self, AnimPvzYetiDeatha, 7, PvzYetiDiea8); }
    internal static void PvzYetiDiea6(Ent self) { SetAnimofs(self, AnimPvzYetiDeatha, 6, PvzYetiDiea7); }
    internal static void PvzYetiDiea5(Ent self) { SetAnimofs(self, AnimPvzYetiDeatha, 5, PvzYetiDiea6); }
    internal static void PvzYetiDiea4(Ent self) { SetAnimofs(self, AnimPvzYetiDeatha, 4, PvzYetiDiea5); }
    internal static void PvzYetiDiea3(Ent self) { SetAnimofs(self, AnimPvzYetiDeatha, 3, PvzYetiDiea4); }
    internal static void PvzYetiDiea2(Ent self) { SetAnimofs(self, AnimPvzYetiDeatha, 2, PvzYetiDiea3); }
    internal static void PvzYetiDiea1(Ent self) { SetAnimofs(self, AnimPvzYetiDeatha, 1, PvzYetiDiea2); }
    internal static void PvzYetiDieb12(Ent self) { SetAnimofs(self, AnimPvzYetiDeathb, 12, PvzYetiDieb12); CorpseThink(self); }
    internal static void PvzYetiDieb11(Ent self) { SetAnimofs(self, AnimPvzYetiDeathb, 11, PvzYetiDieb12); }
    internal static void PvzYetiDieb10(Ent self) { SetAnimofs(self, AnimPvzYetiDeathb, 10, PvzYetiDieb11); }
    internal static void PvzYetiDieb9(Ent self) { SetAnimofs(self, AnimPvzYetiDeathb, 9, PvzYetiDieb10); }
    internal static void PvzYetiDieb8(Ent self) { SetAnimofs(self, AnimPvzYetiDeathb, 8, PvzYetiDieb9); }
    internal static void PvzYetiDieb7(Ent self) { SetAnimofs(self, AnimPvzYetiDeathb, 7, PvzYetiDieb8); }
    internal static void PvzYetiDieb6(Ent self) { SetAnimofs(self, AnimPvzYetiDeathb, 6, PvzYetiDieb7); }
    internal static void PvzYetiDieb5(Ent self) { SetAnimofs(self, AnimPvzYetiDeathb, 5, PvzYetiDieb6); }
    internal static void PvzYetiDieb4(Ent self) { SetAnimofs(self, AnimPvzYetiDeathb, 4, PvzYetiDieb5); }
    internal static void PvzYetiDieb3(Ent self) { SetAnimofs(self, AnimPvzYetiDeathb, 3, PvzYetiDieb4); }
    internal static void PvzYetiDieb2(Ent self) { SetAnimofs(self, AnimPvzYetiDeathb, 2, PvzYetiDieb3); }
    internal static void PvzYetiDieb1(Ent self) { SetAnimofs(self, AnimPvzYetiDeathb, 1, PvzYetiDieb2); }
    internal static void PvzYetiDiec12(Ent self) { SetAnimofs(self, AnimPvzYetiDeathc, 12, PvzYetiDiec12); CorpseThink(self); }
    internal static void PvzYetiDiec11(Ent self) { SetAnimofs(self, AnimPvzYetiDeathc, 11, PvzYetiDiec12); }
    internal static void PvzYetiDiec10(Ent self) { SetAnimofs(self, AnimPvzYetiDeathc, 10, PvzYetiDiec11); }
    internal static void PvzYetiDiec9(Ent self) { SetAnimofs(self, AnimPvzYetiDeathc, 9, PvzYetiDiec10); }
    internal static void PvzYetiDiec8(Ent self) { SetAnimofs(self, AnimPvzYetiDeathc, 8, PvzYetiDiec9); }
    internal static void PvzYetiDiec7(Ent self) { SetAnimofs(self, AnimPvzYetiDeathc, 7, PvzYetiDiec8); }
    internal static void PvzYetiDiec6(Ent self) { SetAnimofs(self, AnimPvzYetiDeathc, 6, PvzYetiDiec7); }
    internal static void PvzYetiDiec5(Ent self) { SetAnimofs(self, AnimPvzYetiDeathc, 5, PvzYetiDiec6); }
    internal static void PvzYetiDiec4(Ent self) { SetAnimofs(self, AnimPvzYetiDeathc, 4, PvzYetiDiec5); }
    internal static void PvzYetiDiec3(Ent self) { SetAnimofs(self, AnimPvzYetiDeathc, 3, PvzYetiDiec4); }
    internal static void PvzYetiDiec2(Ent self) { SetAnimofs(self, AnimPvzYetiDeathc, 2, PvzYetiDiec3); }
    internal static void PvzYetiDiec1(Ent self) { SetAnimofs(self, AnimPvzYetiDeathc, 1, PvzYetiDiec2); }
    internal static void PvzYetiDied8(Ent self) { SetAnimofs(self, AnimPvzYetiDeathd, 8, PvzYetiDied8); CorpseThink(self); }
    internal static void PvzYetiDied7(Ent self) { SetAnimofs(self, AnimPvzYetiDeathd, 7, PvzYetiDied8); }
    internal static void PvzYetiDied6(Ent self) { SetAnimofs(self, AnimPvzYetiDeathd, 6, PvzYetiDied7); }
    internal static void PvzYetiDied5(Ent self) { SetAnimofs(self, AnimPvzYetiDeathd, 5, PvzYetiDied6); }
    internal static void PvzYetiDied4(Ent self) { SetAnimofs(self, AnimPvzYetiDeathd, 4, PvzYetiDied5); }
    internal static void PvzYetiDied3(Ent self) { SetAnimofs(self, AnimPvzYetiDeathd, 3, PvzYetiDied4); }
    internal static void PvzYetiDied2(Ent self) { SetAnimofs(self, AnimPvzYetiDeathd, 2, PvzYetiDied3); }
    internal static void PvzYetiDied1(Ent self) { SetAnimofs(self, AnimPvzYetiDeathd, 1, PvzYetiDied2); }

    internal static void PvzYetiDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/grenbone.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/grenbone.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/grenbone.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/h_pvz_worker.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "pvz/groan4.wav", 1, AttnNorm);
        self.Solid = SolidNot;
        float r = Random();
        if (r < 0.25f)
            PvzYetiDiea1(self);
        else if (r < 0.50f)
            PvzYetiDieb1(self);
        else if (r < 0.75f)
            PvzYetiDiec1(self);
        else
            PvzYetiDied1(self);
    }

    internal static bool CheckPvZombieYetiMelee(Ent self)
    {
        if (self.EnemyRange == RangeMelee)
        {
            self.AttackState = AsMelee;
            return true;
        }
        return false;
    }

    internal static bool CheckPvZombieYetiJump(Ent self)
    {
        if (self.Origin.Z + self.Mins.Z > self.Enemy.Origin.Z + self.Enemy.Mins.Z + 0.75f * self.Enemy.Size.Z)
            return false;
        if (self.Origin.Z + self.Maxs.Z < self.Enemy.Origin.Z + self.Enemy.Mins.Z + 0.25f * self.Enemy.Size.Z)
            return false;
        Vector3 dist = Vec2(self.Enemy.Origin - self.Origin);
        if (VLen(dist) < 80)
            return false;
        if (VLen(dist) > 150)
            return false;
        return true;
    }

    internal static bool PvZombieYetiCheckAttack(Ent self)
    {
        if (CheckPvZombieYetiMelee(self))
        {
            self.AttackState = AsMelee;
            return true;
        }
        return false;
    }

    internal static void SpawnMonsterPvzombieYeti(Ent self) { MonsterStart(self, true, Monsters.PvZombieYeti); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (actor.Health == 0)
            actor.Health = 600;
        actor.Gibhealth = -85;
        actor.ThStand = PvzYetiStand1;
        actor.ThWalk = PvzYetiWalk1;
        actor.ThRun = PvzYetiRun1;
        actor.ThPain = PvzYetiPain;
        actor.ThDie = PvzYetiDie;
        actor.ThMelee = PvzYetiAtta1;
        actor.Checkattack = PvZombieYetiCheckAttack;
        actor.Steptype = FsTypeheavy;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        if (Random() > 0.5f)
            PlaySound(actor, ChVoice, "pvz/groan5.wav", 1, AttnNorm);
        else
            PlaySound(actor, ChVoice, "pvz/groan6.wav", 1, AttnNorm);
        return true;
    }
}
