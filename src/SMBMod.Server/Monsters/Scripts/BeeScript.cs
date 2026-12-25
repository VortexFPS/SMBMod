#nullable disable warnings
// Converted from common/monsters/monster/bee.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class BeeScript
{
    internal static void BeeAnim(Ent self, Action<Ent>? tnk)
    {
        self.Walkframe += 1;
        if (self.Walkframe > 3)
            self.Walkframe = 0;
        self.Frame = self.Walkframe;
        self.Nextthink = Time + 0.1f;
        SetThink(self, tnk);
    }

    internal static bool BeeCheckAttack(Ent self)
    {
        if (Time < self.AttackFinished)
            return false;
        if (self.EnemyRange == RangeFar)
        {
            if (self.AttackState != AsStraight)
            {
                self.AttackState = AsStraight;
                BeeRun1(self);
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
                BeeRun1(self);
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
                BeeRun1(self);
            }
        }
        return false;
    }

    internal static void BeeAttackFinished(Ent self) { self.AttackState = AsStraight; SetThink(self, BeeRun1); }
    internal static void BeeStand1(Ent self) { BeeAnim(self, BeeStand1); AiStand(self); }
    internal static void BeeWalk1(Ent self) { BeeAnim(self, BeeWalk1); AiWalk(self, 8); }
    internal static void BeeRun1(Ent self) { BeeAnim(self, BeeRun1); AiRun(self, 24); }

    internal static void BeeSwipe(Ent self)
    {
        if (!self.Enemy)
            return;
        AiCharge(self, 0);
        if (VLen(self.Enemy.Origin - self.Origin) > 100)
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        float ldmg = 2 + (Random() * 2);
        TDamage(self.Enemy, self, self, ldmg, DeathType.Bee);
        SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
        SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
    }

    internal static void BeeFast8(Ent self) { BeeAnim(self, BeeRun1); AiCharge(self, 24); self.AttackFinished = Time + 2; BeeAttackFinished(self); }
    internal static void BeeFast7(Ent self) { BeeAnim(self, BeeFast8); AiCharge(self, 24); }
    internal static void BeeFast6(Ent self) { BeeAnim(self, BeeFast7); AiCharge(self, 24); }
    internal static void BeeFast5(Ent self) { BeeAnim(self, BeeFast6); AiCharge(self, 24); BeeSwipe(self); }
    internal static void BeeFast4(Ent self) { BeeAnim(self, BeeFast5); AiCharge(self, 24); }
    internal static void BeeFast3(Ent self) { BeeAnim(self, BeeFast4); AiCharge(self, 24); }
    internal static void BeeFast2(Ent self) { BeeAnim(self, BeeFast3); AiCharge(self, 24); }
    internal static void BeeFast1(Ent self) { BeeAnim(self, BeeFast2); AiCharge(self, 24); }
    internal static void BeeFastb10(Ent self) { BeeAnim(self, BeeRun1); AiCharge(self, 24); self.AttackFinished = Time + 2; }
    internal static void BeeFastb9(Ent self) { BeeAnim(self, BeeFastb10); AiCharge(self, 24); BeeSwipe(self); }
    internal static void BeeFastb8(Ent self) { BeeAnim(self, BeeFastb9); AiCharge(self, 24); }
    internal static void BeeFastb7(Ent self) { BeeAnim(self, BeeFastb8); AiCharge(self, 24); }
    internal static void BeeFastb6(Ent self) { BeeAnim(self, BeeFastb7); AiCharge(self, 24); }
    internal static void BeeFastb5(Ent self) { BeeAnim(self, BeeFastb6); AiCharge(self, 24); BeeSwipe(self); }
    internal static void BeeFastb4(Ent self) { BeeAnim(self, BeeFastb5); AiCharge(self, 24); }
    internal static void BeeFastb3(Ent self) { BeeAnim(self, BeeFastb4); AiCharge(self, 24); }
    internal static void BeeFastb2(Ent self) { BeeAnim(self, BeeFastb3); AiCharge(self, 24); }
    internal static void BeeFastb1(Ent self) { BeeAnim(self, BeeFastb2); AiCharge(self, 24); }
    internal static void BeeFastc11(Ent self) { BeeAnim(self, BeeRun1); AiCharge(self, 24); self.AttackFinished = Time + 2; BeeAttackFinished(self); }
    internal static void BeeFastc10(Ent self) { BeeAnim(self, BeeFastc11); AiCharge(self, 24); }
    internal static void BeeFastc9(Ent self) { BeeAnim(self, BeeFastc10); AiCharge(self, 24); BeeSwipe(self); }
    internal static void BeeFastc8(Ent self) { BeeAnim(self, BeeFastc9); AiCharge(self, 24); }
    internal static void BeeFastc7(Ent self) { BeeAnim(self, BeeFastc8); AiCharge(self, 24); }
    internal static void BeeFastc6(Ent self) { BeeAnim(self, BeeFastc7); AiCharge(self, 24); }
    internal static void BeeFastc5(Ent self) { BeeAnim(self, BeeFastc6); AiCharge(self, 24); BeeSwipe(self); }
    internal static void BeeFastc4(Ent self) { BeeAnim(self, BeeFastc5); AiCharge(self, 24); }
    internal static void BeeFastc3(Ent self) { BeeAnim(self, BeeFastc4); AiCharge(self, 24); }
    internal static void BeeFastc2(Ent self) { BeeAnim(self, BeeFastc3); AiCharge(self, 24); }
    internal static void BeeFastc1(Ent self) { BeeAnim(self, BeeFastc2); AiCharge(self, 24); BeeSwipe(self); }

    internal static void BeeFast(Ent self)
    {
        if (Random() <= 0.3f)
            BeeFast1(self);
        else if (Random() <= 0.6f)
            BeeFastb1(self);
        else
            BeeFastc1(self);
    }

    internal static void BeePain7(Ent self) { BeeAnim(self, BeeRun1); self.AttackState = AsStraight; }
    internal static void BeePain6(Ent self) { BeeAnim(self, BeePain7); }
    internal static void BeePain5(Ent self) { BeeAnim(self, BeePain6); }
    internal static void BeePain4(Ent self) { BeeAnim(self, BeePain5); }
    internal static void BeePain3(Ent self) { BeeAnim(self, BeePain4); }
    internal static void BeePain2(Ent self) { BeeAnim(self, BeePain3); }
    internal static void BeePain1(Ent self) { BeeAnim(self, BeePain2); }

    internal static void BeeGib(Ent self)
    {
        PlaySound(self, ChVoice, "bee/death.wav", 1, AttnNorm);
        Particle(self.Origin, Vector3.Zero, 79, (Random() * 40) * 1);
        Particle(self.Origin, Vector3.Zero, 74, (Random() * 40) * 5);
        Particle(self.Origin, Vector3.Zero, 69, (Random() * 40) * 2);
    }

    internal static void BeeDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                BeeGib(self);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        BeeGib(self);
        Delete(self);
    }

    internal static void BeePain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        PlaySound(self, ChanBody, "bee/pain.wav", 1, AttnNorm);
        BeePain1(self);
        self.PainFinished = Time + 0.2f;
    }

    internal static void SpawnMonsterBee(Ent self) { MonsterStart(self, true, Monsters.Bee); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Poisonous = true;
        actor.Health = 25;
        actor.ThStand = BeeStand1;
        actor.ThWalk = BeeWalk1;
        actor.ThRun = BeeRun1;
        actor.ThMelee = BeeFast;
        actor.ThPain = BeePain;
        actor.ThDie = BeeDie;
        return true;
    }
}
