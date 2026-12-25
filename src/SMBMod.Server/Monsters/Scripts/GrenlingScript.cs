#nullable disable warnings
// Converted from common/monsters/monster/grenling.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class GrenlingScript
{
    internal static bool GrenCheckAttack(Ent self)
    {
        if (Time < self.AttackFinished)
            return false;
        if (self.EnemyRange == RangeFar)
        {
            if (self.AttackState != AsStraight)
            {
                self.AttackState = AsStraight;
                GrenRun1(self);
            }
            return false;
        }
        Ent targ = self.Enemy;
        Vector3 spot1 = (self.Origin + self.ViewOfs);
        Vector3 spot2 = (targ.Origin + targ.ViewOfs);
        TraceLine(spot1, spot2, 0, self);
        if (trace_ent != targ)
        {
            if (self.AttackState != AsStraight)
            {
                self.AttackState = AsStraight;
                GrenRun1(self);
            }
            return false;
        }
        if (self.EnemyRange == RangeMelee)
            return true;
        if (self.EnemyRange == RangeMid)
        {
            if (self.AttackState != AsStraight)
            {
                self.AttackState = AsStraight;
                GrenRun1(self);
            }
        }
        return false;
    }

    internal static void GrenAttackFinished(Ent self) { self.AttackState = AsStraight; SetThink(self, GrenRun1); }
    internal static void GrenStopSide(Ent self) { self.AttackState = AsStraight; SetThink(self, GrenRun1); }
    internal static void GrenStartSide(Ent self) { self.AttackState = AsSliding; SetThink(self, GrenSide1); }

    internal static void GrenIdlesound(Ent self)
    {
        float wr = Random() * 5;
        if (self.Waitmin < Time)
        {
            self.Waitmin = (Time + 2);
            if (wr > 3.5f)
                PlaySound(self, ChanItem, "monsters/grenling/grcoon.wav", 1, AttnIdle);
            if (wr < 3)
                PlaySound(self, ChanAuto, "monsters/grenling/grhover.wav", 1, AttnIdle);
            if (wr < 2)
                PlaySound(self, ChanAuto, "monsters/grenling/grtalk1.wav", 1, AttnNorm);
            if (wr > 4)
                PlaySound(self, ChanAuto, "monsters/grenling/grtalk2.wav", 1, AttnNorm);
        }
    }

    internal static void GrenStand6(Ent self) { SetAnim(self, 31, GrenStand1); AiStand(self); }
    internal static void GrenStand5(Ent self) { SetAnim(self, 30, GrenStand6); AiStand(self); }
    internal static void GrenStand4(Ent self) { SetAnim(self, 29, GrenStand5); AiStand(self); }
    internal static void GrenStand3(Ent self) { SetAnim(self, 28, GrenStand4); AiStand(self); }
    internal static void GrenStand2(Ent self) { SetAnim(self, 27, GrenStand3); AiStand(self); }
    internal static void GrenStand1(Ent self) { SetAnim(self, 26, GrenStand2); AiStand(self); }
    internal static void GrenWalk8(Ent self) { SetAnim(self, 55, GrenWalk1); AiWalk(self, 8); }
    internal static void GrenWalk7(Ent self) { SetAnim(self, 54, GrenWalk8); AiWalk(self, 8); }
    internal static void GrenWalk6(Ent self) { SetAnim(self, 53, GrenWalk7); AiWalk(self, 8); }
    internal static void GrenWalk5(Ent self) { SetAnim(self, 52, GrenWalk6); AiWalk(self, 8); }
    internal static void GrenWalk4(Ent self) { SetAnim(self, 51, GrenWalk5); AiWalk(self, 8); }
    internal static void GrenWalk3(Ent self) { SetAnim(self, 50, GrenWalk4); AiWalk(self, 8); }
    internal static void GrenWalk2(Ent self) { SetAnim(self, 49, GrenWalk3); AiWalk(self, 8); }
    internal static void GrenWalk1(Ent self) { SetAnim(self, 48, GrenWalk2); AiWalk(self, 8); GrenIdlesound(self); }
    internal static void GrenSide8(Ent self) { SetAnim(self, 45, GrenRun1); AiRun(self, 16); GrenStopSide(self); }
    internal static void GrenSide7(Ent self) { SetAnim(self, 44, GrenSide8); AiRun(self, 16); }
    internal static void GrenSide6(Ent self) { SetAnim(self, 43, GrenSide7); AiRun(self, 16); }
    internal static void GrenSide5(Ent self) { SetAnim(self, 42, GrenSide6); AiRun(self, 16); }
    internal static void GrenSide4(Ent self) { SetAnim(self, 41, GrenSide5); AiRun(self, 16); }
    internal static void GrenSide3(Ent self) { SetAnim(self, 40, GrenSide4); AiRun(self, 16); }
    internal static void GrenSide2(Ent self) { SetAnim(self, 39, GrenSide3); AiRun(self, 16); }
    internal static void GrenSide1(Ent self) { SetAnim(self, 38, GrenSide2); AiRun(self, 16); GrenIdlesound(self); }
    internal static void GrenRun6(Ent self) { SetAnim(self, 37, GrenRun1); AiRun(self, 24); }
    internal static void GrenRun5(Ent self) { SetAnim(self, 36, GrenRun6); AiRun(self, 24); }
    internal static void GrenRun4(Ent self) { SetAnim(self, 35, GrenRun5); AiRun(self, 24); }
    internal static void GrenRun3(Ent self) { SetAnim(self, 34, GrenRun4); AiRun(self, 24); }
    internal static void GrenRun2(Ent self) { SetAnim(self, 33, GrenRun3); AiRun(self, 24); }
    internal static void GrenRun1(Ent self) { SetAnim(self, 32, GrenRun2); AiRun(self, 24); GrenIdlesound(self); }

    internal static void GrenSwipe(Ent self)
    {
        if (!self.Enemy)
            return;
        AiCharge(self, 0);
        if (VLen(self.Enemy.Origin - self.Origin) > 100)
        {
            PlaySound(self, ChanWeapon, "monsters/grenling/grswipe.wav", 1, AttnNorm);
            return;
        }
        if (!CanDamage(self.Enemy, self))
        {
            PlaySound(self, ChanWeapon, "monsters/grenling/grswipe.wav", 1, AttnNorm);
            return;
        }
        float ldmg = (((Random() + Random()) + Random()) * 3);
        TDamage(self.Enemy, self, self, ldmg, DeathType.Grenling);
        PlaySound(self, ChanAuto, "monsters/grenling/grcut.wav", 1, AttnNorm);
        SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
        SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
    }

    internal static void GrenFast8(Ent self)
    {
        SetAnim(self, 71, GrenRun1);
        AiCharge(self, 24);
        self.AttackFinished = Time + 2;
        GrenAttackFinished(self);
    }

    internal static void GrenFast7(Ent self) { SetAnim(self, 70, GrenFast8); AiCharge(self, 24); }
    internal static void GrenFast6(Ent self) { SetAnim(self, 69, GrenFast7); AiCharge(self, 24); }
    internal static void GrenFast5(Ent self) { SetAnim(self, 68, GrenFast6); AiCharge(self, 24); GrenSwipe(self); }
    internal static void GrenFast4(Ent self) { SetAnim(self, 67, GrenFast5); AiCharge(self, 24); }
    internal static void GrenFast3(Ent self) { SetAnim(self, 66, GrenFast4); AiCharge(self, 24); }
    internal static void GrenFast2(Ent self) { SetAnim(self, 65, GrenFast3); AiCharge(self, 24); }
    internal static void GrenFast1(Ent self) { SetAnim(self, 64, GrenFast2); AiCharge(self, 24); }
    internal static void GrenFastb10(Ent self) { SetAnim(self, 81, GrenRun1); AiCharge(self, 24); self.AttackFinished = Time + 2; }
    internal static void GrenFastb9(Ent self) { SetAnim(self, 80, GrenFastb10); AiCharge(self, 24); GrenSwipe(self); }
    internal static void GrenFastb8(Ent self) { SetAnim(self, 79, GrenFastb9); AiCharge(self, 24); }
    internal static void GrenFastb7(Ent self) { SetAnim(self, 78, GrenFastb8); AiCharge(self, 24); }
    internal static void GrenFastb6(Ent self) { SetAnim(self, 77, GrenFastb7); AiCharge(self, 24); }
    internal static void GrenFastb5(Ent self) { SetAnim(self, 76, GrenFastb6); AiCharge(self, 24); GrenSwipe(self); }
    internal static void GrenFastb4(Ent self) { SetAnim(self, 75, GrenFastb5); AiCharge(self, 24); }
    internal static void GrenFastb3(Ent self) { SetAnim(self, 74, GrenFastb4); AiCharge(self, 24); }
    internal static void GrenFastb2(Ent self) { SetAnim(self, 73, GrenFastb3); AiCharge(self, 24); }
    internal static void GrenFastb1(Ent self) { SetAnim(self, 72, GrenFastb2); AiCharge(self, 24); }

    internal static void GrenFastc11(Ent self)
    {
        SetAnim(self, 92, GrenRun1);
        AiCharge(self, 24);
        self.AttackFinished = Time + 2;
        GrenAttackFinished(self);
    }

    internal static void GrenFastc10(Ent self) { SetAnim(self, 91, GrenFastc11); AiCharge(self, 24); }
    internal static void GrenFastc9(Ent self) { SetAnim(self, 90, GrenFastc10); AiCharge(self, 24); GrenSwipe(self); }
    internal static void GrenFastc8(Ent self) { SetAnim(self, 89, GrenFastc9); AiCharge(self, 24); }
    internal static void GrenFastc7(Ent self) { SetAnim(self, 88, GrenFastc8); AiCharge(self, 24); }
    internal static void GrenFastc6(Ent self) { SetAnim(self, 87, GrenFastc7); AiCharge(self, 24); }
    internal static void GrenFastc5(Ent self) { SetAnim(self, 86, GrenFastc6); AiCharge(self, 24); GrenSwipe(self); }
    internal static void GrenFastc4(Ent self) { SetAnim(self, 85, GrenFastc5); AiCharge(self, 24); }
    internal static void GrenFastc3(Ent self) { SetAnim(self, 84, GrenFastc4); AiCharge(self, 24); }
    internal static void GrenFastc2(Ent self) { SetAnim(self, 83, GrenFastc3); AiCharge(self, 24); }
    internal static void GrenFastc1(Ent self) { SetAnim(self, 82, GrenFastc2); AiCharge(self, 24); GrenSwipe(self); }

    internal static void GrenFast(Ent self)
    {
        if (Random() <= 0.3f)
            GrenFast1(self);
        else if (Random() <= 0.6f)
            GrenFastb1(self);
        else
            GrenFastc1(self);
    }

    internal static void GrenPain7(Ent self) { SetAnim(self, 99, GrenRun1); GrenStopSide(self); }
    internal static void GrenPain6(Ent self) { SetAnim(self, 98, GrenPain7); }
    internal static void GrenPain5(Ent self) { SetAnim(self, 97, GrenPain6); }
    internal static void GrenPain4(Ent self) { SetAnim(self, 96, GrenPain5); }
    internal static void GrenPain3(Ent self) { SetAnim(self, 95, GrenPain4); }
    internal static void GrenPain2(Ent self) { SetAnim(self, 94, GrenPain3); }
    internal static void GrenPain1(Ent self) { SetAnim(self, 93, GrenPain2); }
    internal static void GrenPainb7(Ent self) { SetAnim(self, 106, GrenRun1); GrenStopSide(self); }
    internal static void GrenPainb6(Ent self) { SetAnim(self, 105, GrenPainb7); }
    internal static void GrenPainb5(Ent self) { SetAnim(self, 104, GrenPainb6); }
    internal static void GrenPainb4(Ent self) { SetAnim(self, 103, GrenPainb5); }
    internal static void GrenPainb3(Ent self) { SetAnim(self, 102, GrenPainb4); }
    internal static void GrenPainb2(Ent self) { SetAnim(self, 101, GrenPainb3); }
    internal static void GrenPainb1(Ent self) { SetAnim(self, 100, GrenPainb2); }
    internal static void GrenDeath10(Ent self) { SetAnim(self, 116, GrenDeath10); CorpseThink(self); }
    internal static void GrenDeath9(Ent self) { SetAnim(self, 115, GrenDeath10); }
    internal static void GrenDeath8(Ent self) { SetAnim(self, 114, GrenDeath9); }
    internal static void GrenDeath7(Ent self) { SetAnim(self, 113, GrenDeath8); }
    internal static void GrenDeath6(Ent self) { SetAnim(self, 112, GrenDeath7); }
    internal static void GrenDeath5(Ent self) { SetAnim(self, 111, GrenDeath6); }
    internal static void GrenDeath4(Ent self) { SetAnim(self, 110, GrenDeath5); }
    internal static void GrenDeath3(Ent self) { SetAnim(self, 109, GrenDeath4); }
    internal static void GrenDeath2(Ent self) { SetAnim(self, 108, GrenDeath3); }

    internal static void GrenDeath1(Ent self)
    {
        SetAnim(self, 107, GrenDeath2);
        SetMovetype(self, MovetypeToss);
        self.Velocity = self.Velocity with { X = -200 + (400 * Random()) };
        self.Velocity = self.Velocity with { Y = -200 + (400 * Random()) };
        self.Velocity = self.Velocity with { Z = 100 + (100 * Random()) };
        UnsetOnGround(self);
        PlaySound(self, ChanVoice, "monsters/grenling/grdie1.wav", 1, AttnNorm);
        self.Solid = SolidNot;
        SetSize(self, V(-29, -21, -8), V(29, 24, 4));
    }

    internal static void GrenDeathb11(Ent self) { SetAnim(self, 129, GrenDeathb11); CorpseThink(self); }
    internal static void GrenDeathb10(Ent self) { SetAnim(self, 128, GrenDeathb11); }
    internal static void GrenDeathb9(Ent self) { SetAnim(self, 127, GrenDeathb10); }
    internal static void GrenDeathb8(Ent self) { SetAnim(self, 126, GrenDeathb9); }
    internal static void GrenDeathb7(Ent self) { SetAnim(self, 125, GrenDeathb8); }
    internal static void GrenDeathb6(Ent self) { SetAnim(self, 124, GrenDeathb7); }
    internal static void GrenDeathb5(Ent self) { SetAnim(self, 123, GrenDeathb6); }
    internal static void GrenDeathb4(Ent self) { SetAnim(self, 122, GrenDeathb5); }
    internal static void GrenDeathb3(Ent self) { SetAnim(self, 121, GrenDeathb4); }
    internal static void GrenDeathb2(Ent self) { SetAnim(self, 120, GrenDeathb3); }

    internal static void GrenDeathb1(Ent self)
    {
        SetAnim(self, 119, GrenDeathb2);
        self.Velocity = self.Velocity with { X = -200 + (400 * Random()) };
        self.Velocity = self.Velocity with { Y = -200 + (400 * Random()) };
        self.Velocity = self.Velocity with { Z = 100 + (100 * Random()) };
        SetMovetype(self, MovetypeToss);
        UnsetOnGround(self);
        PlaySound(self, ChanVoice, "monsters/grenling/grdie2.wav", 1, AttnNorm);
        self.Solid = SolidNot;
        SetSize(self, V(-8, -8, -8), V(8, 8, 4));
    }

    internal static void GrenDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChanVoice, "monsters/grenling/grdie1.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/h_gren.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/grenbone.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/grenbone.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/grenbone.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/grenbone.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        if (Random() < 0.5f)
            GrenDeath1(self);
        else
            GrenDeathb1(self);
    }

    internal static void GrenPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if ((Random() * 70) > damage)
            return;
        if (Random() > 0.5f)
        {
            PlaySound(self, ChanBody, "monsters/grenling/grpain1.wav", 1, AttnNorm);
            self.PainFinished = Time + 0.2f;
            GrenPain1(self);
        }
        else
        {
            PlaySound(self, ChanBody, "monsters/grenling/grpain2.wav", 1, AttnNorm);
            self.PainFinished = Time + 0.4f;
            GrenPainb1(self);
        }
    }

    internal static void SpawnMonsterGrenling(Ent self) { MonsterStart(self, true, Monsters.Grenling); }
    internal static void SpawnMonsterGren(Ent self) { MonsterStart(self, true, Monsters.Grenling); }
    internal static void SpawnMonsterPlane(Ent self) { MonsterStart(self, true, Monsters.Grenling); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 130;
        actor.Gibhealth = -40;
        float rand = Random() * 6;
        if (rand < 1)
            actor.ThStand = GrenStand1;
        else if (rand < 2)
            actor.ThStand = GrenStand2;
        else if (rand < 3)
            actor.ThStand = GrenStand3;
        else if (rand < 4)
            actor.ThStand = GrenStand4;
        else if (rand < 5)
            actor.ThStand = GrenStand5;
        else
            actor.ThStand = GrenStand6;
        actor.ThWalk = GrenWalk1;
        actor.ThRun = GrenRun1;
        actor.ThMelee = GrenFast;
        actor.ThPain = GrenPain;
        actor.ThDie = GrenDie;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        if (Random() > 0.5f)
            PlaySound(actor, ChVoice, "monsters/grenling/grsight1.wav", 1, AttnNorm);
        else
            PlaySound(actor, ChVoice, "monsters/grenling/grsight2.wav", 1, AttnNorm);
        return true;
    }
}
