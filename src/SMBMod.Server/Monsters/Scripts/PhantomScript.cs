#nullable disable warnings
// Converted from common/monsters/monster/phantom.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class PhantomScript
{
    internal static void PhantomVanish(Ent self) { SendEffect(QuakeEffectId.SmokeRing, self.Origin, V(0, 0, 80), 1); Delete(self); }

    internal static bool PhantomCheckAttack(Ent self)
    {
        if (Time < self.AttackFinished)
            return false;
        if (self.EnemyRange == RangeFar)
        {
            if (self.AttackState != AsStraight)
            {
                self.AttackState = AsStraight;
                PhantomRun1(self);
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
                PhantomRun1(self);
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
                PhantomRun1(self);
            }
        }
        return false;
    }

    internal static void PhantomAttackFinished(Ent self) { self.AttackState = AsStraight; SetThink(self, PhantomRun1); }
    internal static void PhantomStopSide(Ent self) { self.AttackState = AsStraight; SetThink(self, PhantomRun1); }
    internal static void PhantomStartSide(Ent self) { self.AttackState = AsSliding; SetThink(self, PhantomSide1); }

    internal static void PhantomIdlesound(Ent self)
    {
        if (self.Waitmin < Time)
        {
            self.Waitmin = Time + 2 + (Random() * 2);
            if (Random() < 0.5f)
            {
                float r = Floor(Random() * 6) + 1;
                switch (r)
                {
                    default:
                    case 1:
                        PlaySound(self, ChVoice, "phantom/flap1.wav", 1, AttnNorm);
                        break;
                    case 2:
                        PlaySound(self, ChVoice, "phantom/flap2.wav", 1, AttnNorm);
                        break;
                    case 3:
                        PlaySound(self, ChVoice, "phantom/flap3.wav", 1, AttnNorm);
                        break;
                    case 4:
                        PlaySound(self, ChVoice, "phantom/flap4.wav", 1, AttnNorm);
                        break;
                    case 5:
                        PlaySound(self, ChVoice, "phantom/flap5.wav", 1, AttnNorm);
                        break;
                    case 6:
                        PlaySound(self, ChVoice, "phantom/flap6.wav", 1, AttnNorm);
                        break;
                }
            }
            else
            {
                float r = Random();
                if (r < 0.2f)
                    PlaySound(self, ChVoice, "phantom/idle1.wav", 1, AttnNorm);
                else if (r < 0.4f)
                    PlaySound(self, ChVoice, "phantom/idle2.wav", 1, AttnNorm);
                else if (r < 0.6f)
                    PlaySound(self, ChVoice, "phantom/idle3.wav", 1, AttnNorm);
                else if (r < 0.8f)
                    PlaySound(self, ChVoice, "phantom/idle4.wav", 1, AttnNorm);
                else
                    PlaySound(self, ChVoice, "phantom/idle5.wav", 1, AttnNorm);
            }
        }
    }

    internal static void PhantomStand6(Ent self) { SetAnim(self, 31, PhantomStand1); AiStand(self); }
    internal static void PhantomStand5(Ent self) { SetAnim(self, 30, PhantomStand6); AiStand(self); }
    internal static void PhantomStand4(Ent self) { SetAnim(self, 29, PhantomStand5); AiStand(self); }
    internal static void PhantomStand3(Ent self) { SetAnim(self, 28, PhantomStand4); AiStand(self); }
    internal static void PhantomStand2(Ent self) { SetAnim(self, 27, PhantomStand3); AiStand(self); }
    internal static void PhantomStand1(Ent self) { SetAnim(self, 26, PhantomStand2); AiStand(self); PhantomIdlesound(self); }
    internal static void PhantomWalk8(Ent self) { SetAnim(self, 55, PhantomWalk1); AiWalk(self, 8); }
    internal static void PhantomWalk7(Ent self) { SetAnim(self, 54, PhantomWalk8); AiWalk(self, 8); }
    internal static void PhantomWalk6(Ent self) { SetAnim(self, 53, PhantomWalk7); AiWalk(self, 8); }
    internal static void PhantomWalk5(Ent self) { SetAnim(self, 52, PhantomWalk6); AiWalk(self, 8); }
    internal static void PhantomWalk4(Ent self) { SetAnim(self, 51, PhantomWalk5); AiWalk(self, 8); }
    internal static void PhantomWalk3(Ent self) { SetAnim(self, 50, PhantomWalk4); AiWalk(self, 8); }
    internal static void PhantomWalk2(Ent self) { SetAnim(self, 49, PhantomWalk3); AiWalk(self, 8); }
    internal static void PhantomWalk1(Ent self) { SetAnim(self, 48, PhantomWalk2); AiWalk(self, 8); PhantomIdlesound(self); }
    internal static void PhantomSide8(Ent self) { SetAnim(self, 45, PhantomRun1); AiRun(self, 16); PhantomStopSide(self); }
    internal static void PhantomSide7(Ent self) { SetAnim(self, 44, PhantomSide8); AiRun(self, 16); }
    internal static void PhantomSide6(Ent self) { SetAnim(self, 43, PhantomSide7); AiRun(self, 16); }
    internal static void PhantomSide5(Ent self) { SetAnim(self, 42, PhantomSide6); AiRun(self, 16); }
    internal static void PhantomSide4(Ent self) { SetAnim(self, 41, PhantomSide5); AiRun(self, 16); }
    internal static void PhantomSide3(Ent self) { SetAnim(self, 40, PhantomSide4); AiRun(self, 16); }
    internal static void PhantomSide2(Ent self) { SetAnim(self, 39, PhantomSide3); AiRun(self, 16); }
    internal static void PhantomSide1(Ent self) { SetAnim(self, 38, PhantomSide2); AiRun(self, 16); PhantomIdlesound(self); }
    internal static void PhantomRun6(Ent self) { SetAnim(self, 37, PhantomRun1); AiRun(self, 24); }
    internal static void PhantomRun5(Ent self) { SetAnim(self, 36, PhantomRun6); AiRun(self, 24); }
    internal static void PhantomRun4(Ent self) { SetAnim(self, 35, PhantomRun5); AiRun(self, 24); }
    internal static void PhantomRun3(Ent self) { SetAnim(self, 34, PhantomRun4); AiRun(self, 24); }
    internal static void PhantomRun2(Ent self) { SetAnim(self, 33, PhantomRun3); AiRun(self, 24); }
    internal static void PhantomRun1(Ent self) { SetAnim(self, 32, PhantomRun2); AiRun(self, 24); PhantomIdlesound(self); }

    internal static void PhantomSwipe(Ent self)
    {
        if (!self.Enemy)
            return;
        AiCharge(self, 0);
        if (Random() < 0.5f)
            PlaySound(self, ChWeaponSingle, "phantom/bite1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChWeaponSingle, "phantom/bite2.wav", 1, AttnNorm);
        if (VLen(self.Enemy.Origin - self.Origin) > 100)
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        float ldmg = (((Random() + Random()) + Random()) * 3);
        TDamage(self.Enemy, self, self, ldmg, DeathType.Phantom);
        SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
        SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
    }

    internal static void PhantomFast8(Ent self)
    {
        SetAnim(self, 71, PhantomRun1);
        AiCharge(self, 24);
        self.AttackFinished = Time + 2;
        PhantomAttackFinished(self);
    }

    internal static void PhantomFast7(Ent self) { SetAnim(self, 70, PhantomFast8); AiCharge(self, 24); }
    internal static void PhantomFast6(Ent self) { SetAnim(self, 69, PhantomFast7); AiCharge(self, 24); }
    internal static void PhantomFast5(Ent self) { SetAnim(self, 68, PhantomFast6); AiCharge(self, 24); PhantomSwipe(self); }
    internal static void PhantomFast4(Ent self) { SetAnim(self, 67, PhantomFast5); AiCharge(self, 24); }
    internal static void PhantomFast3(Ent self) { SetAnim(self, 66, PhantomFast4); AiCharge(self, 24); }
    internal static void PhantomFast2(Ent self) { SetAnim(self, 65, PhantomFast3); AiCharge(self, 24); }
    internal static void PhantomFast1(Ent self) { SetAnim(self, 64, PhantomFast2); AiCharge(self, 24); }
    internal static void PhantomFastb10(Ent self) { SetAnim(self, 81, PhantomRun1); AiCharge(self, 24); self.AttackFinished = Time + 2; }
    internal static void PhantomFastb9(Ent self) { SetAnim(self, 80, PhantomFastb10); AiCharge(self, 24); PhantomSwipe(self); }
    internal static void PhantomFastb8(Ent self) { SetAnim(self, 79, PhantomFastb9); AiCharge(self, 24); }
    internal static void PhantomFastb7(Ent self) { SetAnim(self, 78, PhantomFastb8); AiCharge(self, 24); }
    internal static void PhantomFastb6(Ent self) { SetAnim(self, 77, PhantomFastb7); AiCharge(self, 24); }
    internal static void PhantomFastb5(Ent self) { SetAnim(self, 76, PhantomFastb6); AiCharge(self, 24); PhantomSwipe(self); }
    internal static void PhantomFastb4(Ent self) { SetAnim(self, 75, PhantomFastb5); AiCharge(self, 24); }
    internal static void PhantomFastb3(Ent self) { SetAnim(self, 74, PhantomFastb4); AiCharge(self, 24); }
    internal static void PhantomFastb2(Ent self) { SetAnim(self, 73, PhantomFastb3); AiCharge(self, 24); }
    internal static void PhantomFastb1(Ent self) { SetAnim(self, 72, PhantomFastb2); AiCharge(self, 24); }

    internal static void PhantomFastc11(Ent self)
    {
        SetAnim(self, 92, PhantomRun1);
        AiCharge(self, 24);
        self.AttackFinished = Time + 2;
        PhantomAttackFinished(self);
    }

    internal static void PhantomFastc10(Ent self) { SetAnim(self, 91, PhantomFastc11); AiCharge(self, 24); }
    internal static void PhantomFastc9(Ent self) { SetAnim(self, 90, PhantomFastc10); AiCharge(self, 24); PhantomSwipe(self); }
    internal static void PhantomFastc8(Ent self) { SetAnim(self, 89, PhantomFastc9); AiCharge(self, 24); }
    internal static void PhantomFastc7(Ent self) { SetAnim(self, 88, PhantomFastc8); AiCharge(self, 24); }
    internal static void PhantomFastc6(Ent self) { SetAnim(self, 87, PhantomFastc7); AiCharge(self, 24); }
    internal static void PhantomFastc5(Ent self) { SetAnim(self, 86, PhantomFastc6); AiCharge(self, 24); PhantomSwipe(self); }
    internal static void PhantomFastc4(Ent self) { SetAnim(self, 85, PhantomFastc5); AiCharge(self, 24); }
    internal static void PhantomFastc3(Ent self) { SetAnim(self, 84, PhantomFastc4); AiCharge(self, 24); }
    internal static void PhantomFastc2(Ent self) { SetAnim(self, 83, PhantomFastc3); AiCharge(self, 24); }
    internal static void PhantomFastc1(Ent self) { SetAnim(self, 82, PhantomFastc2); AiCharge(self, 24); PhantomSwipe(self); }

    internal static void PhantomFast(Ent self)
    {
        if (Random() <= 0.3f)
            PhantomFast1(self);
        else if (Random() <= 0.6f)
            PhantomFastb1(self);
        else
            PhantomFastc1(self);
    }

    internal static void PhantomPain7(Ent self) { SetAnim(self, 99, PhantomRun1); PhantomStopSide(self); }
    internal static void PhantomPain6(Ent self) { SetAnim(self, 98, PhantomPain7); }
    internal static void PhantomPain5(Ent self) { SetAnim(self, 97, PhantomPain6); }
    internal static void PhantomPain4(Ent self) { SetAnim(self, 96, PhantomPain5); }
    internal static void PhantomPain3(Ent self) { SetAnim(self, 95, PhantomPain4); }
    internal static void PhantomPain2(Ent self) { SetAnim(self, 94, PhantomPain3); }
    internal static void PhantomPain1(Ent self) { SetAnim(self, 93, PhantomPain2); }
    internal static void PhantomPainb7(Ent self) { SetAnim(self, 106, PhantomRun1); PhantomStopSide(self); }
    internal static void PhantomPainb6(Ent self) { SetAnim(self, 105, PhantomPainb7); }
    internal static void PhantomPainb5(Ent self) { SetAnim(self, 104, PhantomPainb6); }
    internal static void PhantomPainb4(Ent self) { SetAnim(self, 103, PhantomPainb5); }
    internal static void PhantomPainb3(Ent self) { SetAnim(self, 102, PhantomPainb4); }
    internal static void PhantomPainb2(Ent self) { SetAnim(self, 101, PhantomPainb3); }
    internal static void PhantomPainb1(Ent self) { SetAnim(self, 100, PhantomPainb2); }
    internal static void PhantomDeath10(Ent self) { SetAnim(self, 116, PhantomDeath10); PhantomVanish(self); }
    internal static void PhantomDeath9(Ent self) { SetAnim(self, 115, PhantomDeath10); }
    internal static void PhantomDeath8(Ent self) { SetAnim(self, 114, PhantomDeath9); }
    internal static void PhantomDeath7(Ent self) { SetAnim(self, 113, PhantomDeath8); }
    internal static void PhantomDeath6(Ent self) { SetAnim(self, 112, PhantomDeath7); }
    internal static void PhantomDeath5(Ent self) { SetAnim(self, 111, PhantomDeath6); }
    internal static void PhantomDeath4(Ent self) { SetAnim(self, 110, PhantomDeath5); }
    internal static void PhantomDeath3(Ent self) { SetAnim(self, 109, PhantomDeath4); }
    internal static void PhantomDeath2(Ent self) { SetAnim(self, 108, PhantomDeath3); }

    internal static void PhantomDeath1(Ent self)
    {
        SetAnim(self, 107, PhantomDeath2);
        SetMovetype(self, MovetypeToss);
        self.Velocity = self.Velocity with { X = -200 + (400 * Random()) };
        self.Velocity = self.Velocity with { Y = -200 + (400 * Random()) };
        self.Velocity = self.Velocity with { Z = 100 + (100 * Random()) };
        UnsetOnGround(self);
        self.Solid = SolidNot;
    }

    internal static void PhantomDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float r = Random();
        if (r < 0.33f)
            PlaySound(self, ChVoice, "phantom/death1.wav", 1, AttnNorm);
        else if (r < 0.66f)
            PlaySound(self, ChVoice, "phantom/death2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "phantom/death3.wav", 1, AttnNorm);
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
        PhantomDeath1(self);
    }

    internal static void PhantomPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if ((Random() * 70) > damage)
            return;
        float r = Random();
        if (r < 0.33f)
            PlaySound(self, ChVoice, "phantom/hurt1.wav", 1, AttnNorm);
        else if (r < 0.66f)
            PlaySound(self, ChVoice, "phantom/hurt2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "phantom/hurt3.wav", 1, AttnNorm);
        PhantomPain1(self);
        self.PainFinished = Time + 0.2f;
    }

    internal static void SpawnMonsterPhantom(Ent self) { MonsterStart(self, true, Monsters.Phantom); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 70;
        actor.ThStand = PhantomStand1;
        actor.ThWalk = PhantomWalk1;
        actor.ThRun = PhantomRun1;
        actor.ThMelee = PhantomFast;
        actor.ThPain = PhantomPain;
        actor.ThDie = PhantomDie;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        float r = Random();
        if (r < 0.25f)
            PlaySound(actor, ChVoice, "phantom/swoop1.wav", 1, AttnNorm);
        else if (r < 0.50f)
            PlaySound(actor, ChVoice, "phantom/swoop2.wav", 1, AttnNorm);
        else if (r < 0.75f)
            PlaySound(actor, ChVoice, "phantom/swoop3.wav", 1, AttnNorm);
        else
            PlaySound(actor, ChVoice, "phantom/swoop4.wav", 1, AttnNorm);
        return true;
    }
}
