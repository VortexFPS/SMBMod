#nullable disable warnings
// Converted from common/monsters/monster/vex.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class VexScript
{
    internal const int AnimVexDeath = 0;
    internal const int AnimVexFly = 2;

    internal static void VexVanish(Ent self) { SendEffect(QuakeEffectId.SmokeRing, self.Origin, V(0, 0, 80), 1); Delete(self); }

    internal static bool VexCheckAttack(Ent self)
    {
        if (Time < self.AttackFinished)
            return false;
        if (self.EnemyRange == RangeFar)
        {
            if (self.AttackState != AsStraight)
            {
                self.AttackState = AsStraight;
                VexRun1(self);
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
                VexRun1(self);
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
                VexRun1(self);
            }
        }
        return false;
    }

    internal static void VexAttackFinished(Ent self) { self.AttackState = AsDodging; SetThink(self, VexRun1); }
    internal static void VexStopSide(Ent self) { self.AttackState = AsStraight; SetThink(self, VexRun1); }
    internal static void VexStartSide(Ent self) { self.AttackState = AsSliding; SetThink(self, VexSide1); }

    internal static void VexIdlesound(Ent self)
    {
        if (self.Waitmin < Time)
        {
            self.Waitmin = Time + 2;
            float r = Random();
            if (r < 0.25f)
                PlaySound(self, ChVoice, "vex/idle1.wav", 1, AttnIdle);
            else if (r < 0.5f)
                PlaySound(self, ChVoice, "vex/idle2.wav", 1, AttnIdle);
            else if (r < 0.75f)
                PlaySound(self, ChVoice, "vex/idle3.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "vex/idle4.wav", 1, AttnIdle);
        }
    }

    internal static void VexStand6(Ent self) { SetAnim(self, AnimVexFly, VexStand1); AiStand(self); }
    internal static void VexStand5(Ent self) { SetAnim(self, AnimVexFly, VexStand6); AiStand(self); }
    internal static void VexStand4(Ent self) { SetAnim(self, AnimVexFly, VexStand5); AiStand(self); }
    internal static void VexStand3(Ent self) { SetAnim(self, AnimVexFly, VexStand4); AiStand(self); }
    internal static void VexStand2(Ent self) { SetAnim(self, AnimVexFly, VexStand3); AiStand(self); }
    internal static void VexStand1(Ent self) { SetAnim(self, AnimVexFly, VexStand2); AiStand(self); }
    internal static void VexWalk8(Ent self) { SetAnim(self, AnimVexFly, VexWalk1); AiWalk(self, 8); }
    internal static void VexWalk7(Ent self) { SetAnim(self, AnimVexFly, VexWalk8); AiWalk(self, 8); }
    internal static void VexWalk6(Ent self) { SetAnim(self, AnimVexFly, VexWalk7); AiWalk(self, 8); }
    internal static void VexWalk5(Ent self) { SetAnim(self, AnimVexFly, VexWalk6); AiWalk(self, 8); }
    internal static void VexWalk4(Ent self) { SetAnim(self, AnimVexFly, VexWalk5); AiWalk(self, 8); }
    internal static void VexWalk3(Ent self) { SetAnim(self, AnimVexFly, VexWalk4); AiWalk(self, 8); }
    internal static void VexWalk2(Ent self) { SetAnim(self, AnimVexFly, VexWalk3); AiWalk(self, 8); }
    internal static void VexWalk1(Ent self) { SetAnim(self, AnimVexFly, VexWalk2); AiWalk(self, 8); VexIdlesound(self); }
    internal static void VexSide8(Ent self) { SetAnim(self, AnimVexFly, VexRun1); AiRun(self, 16); VexStopSide(self); }
    internal static void VexSide7(Ent self) { SetAnim(self, AnimVexFly, VexSide8); AiRun(self, 16); }
    internal static void VexSide6(Ent self) { SetAnim(self, AnimVexFly, VexSide7); AiRun(self, 16); }
    internal static void VexSide5(Ent self) { SetAnim(self, AnimVexFly, VexSide6); AiRun(self, 16); }
    internal static void VexSide4(Ent self) { SetAnim(self, AnimVexFly, VexSide5); AiRun(self, 16); }
    internal static void VexSide3(Ent self) { SetAnim(self, AnimVexFly, VexSide4); AiRun(self, 16); }
    internal static void VexSide2(Ent self) { SetAnim(self, AnimVexFly, VexSide3); AiRun(self, 16); }
    internal static void VexSide1(Ent self) { SetAnim(self, AnimVexFly, VexSide2); AiRun(self, 16); VexIdlesound(self); }

    internal static float VexRunspeed(Ent self)
    {
        if (self.Enemy && self.AttackState == AsDodging && VLen(self.Enemy.Origin - self.Origin) >= 300)
            self.AttackState = AsStraight;
        float dist = 24;
        if (self.AttackState == AsDodging)
            return dist * -0.5f;
        return dist;
    }

    internal static void VexRun6(Ent self) { SetAnim(self, AnimVexFly, VexRun1); AiRun(self, VexRunspeed(self)); }
    internal static void VexRun5(Ent self) { SetAnim(self, AnimVexFly, VexRun6); AiRun(self, VexRunspeed(self)); }
    internal static void VexRun4(Ent self) { SetAnim(self, AnimVexFly, VexRun5); AiRun(self, VexRunspeed(self)); }
    internal static void VexRun3(Ent self) { SetAnim(self, AnimVexFly, VexRun4); AiRun(self, VexRunspeed(self)); }
    internal static void VexRun2(Ent self) { SetAnim(self, AnimVexFly, VexRun3); AiRun(self, VexRunspeed(self)); }
    internal static void VexRun1(Ent self) { SetAnim(self, AnimVexFly, VexRun2); AiRun(self, VexRunspeed(self)); VexIdlesound(self); }

    internal static void VexSwipe(Ent self)
    {
        if (!self.Enemy)
            return;
        AiCharge(self, 0);
        if (VLen(self.Enemy.Origin - self.Origin) > 100)
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        float ldmg = (((Random() + Random()) + Random()) * 3);
        TDamage(self.Enemy, self, self, ldmg, DeathType.Vex);
        SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
        SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
    }

    internal static void VexFast8(Ent self)
    {
        SetAnim(self, AnimVexFly, VexRun1);
        AiCharge(self, 24);
        self.AttackFinished = Time + 4;
        VexAttackFinished(self);
    }

    internal static void VexFast7(Ent self) { SetAnim(self, AnimVexFly, VexFast8); AiCharge(self, 24); }
    internal static void VexFast6(Ent self) { SetAnim(self, AnimVexFly, VexFast7); AiCharge(self, 24); }
    internal static void VexFast5(Ent self) { SetAnim(self, AnimVexFly, VexFast6); AiCharge(self, 24); VexSwipe(self); }
    internal static void VexFast4(Ent self) { SetAnim(self, AnimVexFly, VexFast5); AiCharge(self, 24); }
    internal static void VexFast3(Ent self) { SetAnim(self, AnimVexFly, VexFast4); AiCharge(self, 24); }
    internal static void VexFast2(Ent self) { SetAnim(self, AnimVexFly, VexFast3); AiCharge(self, 24); }
    internal static void VexFast1(Ent self) { SetAnim(self, AnimVexFly, VexFast2); AiCharge(self, 24); }
    internal static void VexFastb10(Ent self) { SetAnim(self, AnimVexFly, VexRun1); AiCharge(self, 24); self.AttackFinished = Time + 4; }
    internal static void VexFastb9(Ent self) { SetAnim(self, AnimVexFly, VexFastb10); AiCharge(self, 24); VexSwipe(self); }
    internal static void VexFastb8(Ent self) { SetAnim(self, AnimVexFly, VexFastb9); AiCharge(self, 24); }
    internal static void VexFastb7(Ent self) { SetAnim(self, AnimVexFly, VexFastb8); AiCharge(self, 24); }
    internal static void VexFastb6(Ent self) { SetAnim(self, AnimVexFly, VexFastb7); AiCharge(self, 24); }
    internal static void VexFastb5(Ent self) { SetAnim(self, AnimVexFly, VexFastb6); AiCharge(self, 24); }
    internal static void VexFastb4(Ent self) { SetAnim(self, AnimVexFly, VexFastb5); AiCharge(self, 24); }
    internal static void VexFastb3(Ent self) { SetAnim(self, AnimVexFly, VexFastb4); AiCharge(self, 24); }
    internal static void VexFastb2(Ent self) { SetAnim(self, AnimVexFly, VexFastb3); AiCharge(self, 24); }
    internal static void VexFastb1(Ent self) { SetAnim(self, AnimVexFly, VexFastb2); AiCharge(self, 24); }

    internal static void VexFastc11(Ent self)
    {
        SetAnim(self, AnimVexFly, VexRun1);
        AiCharge(self, 24);
        self.AttackFinished = Time + 4;
        VexAttackFinished(self);
    }

    internal static void VexFastc10(Ent self) { SetAnim(self, AnimVexFly, VexFastc11); AiCharge(self, 24); }
    internal static void VexFastc9(Ent self) { SetAnim(self, AnimVexFly, VexFastc10); AiCharge(self, 24); VexSwipe(self); }
    internal static void VexFastc8(Ent self) { SetAnim(self, AnimVexFly, VexFastc9); AiCharge(self, 24); }
    internal static void VexFastc7(Ent self) { SetAnim(self, AnimVexFly, VexFastc8); AiCharge(self, 24); }
    internal static void VexFastc6(Ent self) { SetAnim(self, AnimVexFly, VexFastc7); AiCharge(self, 24); }
    internal static void VexFastc5(Ent self) { SetAnim(self, AnimVexFly, VexFastc6); AiCharge(self, 24); }
    internal static void VexFastc4(Ent self) { SetAnim(self, AnimVexFly, VexFastc5); AiCharge(self, 24); }
    internal static void VexFastc3(Ent self) { SetAnim(self, AnimVexFly, VexFastc4); AiCharge(self, 24); }
    internal static void VexFastc2(Ent self) { SetAnim(self, AnimVexFly, VexFastc3); AiCharge(self, 24); }
    internal static void VexFastc1(Ent self) { SetAnim(self, AnimVexFly, VexFastc2); AiCharge(self, 24); }

    internal static void VexFast(Ent self)
    {
        float r = Random();
        if (r < 0.33f)
            PlaySound(self, ChVoice, "vex/charge1.wav", 1, AttnNorm);
        else if (r < 0.66f)
            PlaySound(self, ChVoice, "vex/charge2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "vex/charge3.wav", 1, AttnNorm);
        if (Random() <= 0.3f)
            VexFast1(self);
        else if (Random() <= 0.6f)
            VexFastb1(self);
        else
            VexFastc1(self);
    }

    internal static void VexPain7(Ent self) { SetAnim(self, AnimVexFly, VexRun1); VexStopSide(self); }
    internal static void VexPain6(Ent self) { SetAnim(self, AnimVexFly, VexPain7); }
    internal static void VexPain5(Ent self) { SetAnim(self, AnimVexFly, VexPain6); }
    internal static void VexPain4(Ent self) { SetAnim(self, AnimVexFly, VexPain5); }
    internal static void VexPain3(Ent self) { SetAnim(self, AnimVexFly, VexPain4); }
    internal static void VexPain2(Ent self) { SetAnim(self, AnimVexFly, VexPain3); }
    internal static void VexPain1(Ent self) { SetAnim(self, AnimVexFly, VexPain2); }
    internal static void VexDeath10(Ent self) { SetAnim(self, AnimVexDeath, VexDeath10); VexVanish(self); }
    internal static void VexDeath9(Ent self) { SetAnim(self, AnimVexDeath, VexDeath10); }
    internal static void VexDeath8(Ent self) { SetAnim(self, AnimVexDeath, VexDeath9); }
    internal static void VexDeath7(Ent self) { SetAnim(self, AnimVexDeath, VexDeath8); }
    internal static void VexDeath6(Ent self) { SetAnim(self, AnimVexDeath, VexDeath7); }
    internal static void VexDeath5(Ent self) { SetAnim(self, AnimVexDeath, VexDeath6); }
    internal static void VexDeath4(Ent self) { SetAnim(self, AnimVexDeath, VexDeath5); }
    internal static void VexDeath3(Ent self) { SetAnim(self, AnimVexDeath, VexDeath4); }
    internal static void VexDeath2(Ent self) { SetAnim(self, AnimVexDeath, VexDeath3); }

    internal static void VexDeath1(Ent self)
    {
        SetAnim(self, AnimVexDeath, VexDeath2);
        SetMovetype(self, MovetypeToss);
        self.Velocity = self.Velocity with { X = -200 + (400 * Random()) };
        self.Velocity = self.Velocity with { Y = -200 + (400 * Random()) };
        self.Velocity = self.Velocity with { Z = 100 + (100 * Random()) };
        UnsetOnGround(self);
        self.Solid = SolidNot;
    }

    internal static void VexDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        if (Random() < 0.5f)
            PlaySound(self, ChVoice, "vex/death1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "vex/death2.wav", 1, AttnNorm);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                self.Colormod = V(1, 1, 1);
                SendEffect(QuakeEffectId.SmokeRing, self.Origin, V(0, 0, 80), 1);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        VexDeath1(self);
    }

    internal static void VexPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if ((Random() * 70) > damage)
            return;
        if (Random() < 0.5f)
            PlaySound(self, ChVoice, "vex/hurt1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "vex/hurt2.wav", 1, AttnNorm);
        self.PainFinished = Time + 0.2f;
        VexPain1(self);
    }

    internal static void SpawnMonsterVex(Ent self) { MonsterStart(self, true, Monsters.Vex); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 50;
        actor.ThStand = VexStand1;
        actor.ThWalk = VexWalk1;
        actor.ThRun = VexRun1;
        actor.ThMelee = VexFast;
        actor.ThPain = VexPain;
        actor.ThDie = VexDie;
        return true;
    }
}
