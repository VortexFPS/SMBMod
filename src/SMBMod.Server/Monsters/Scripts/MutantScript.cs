#nullable disable warnings
// Converted from common/monsters/monster/mutant.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class MutantScript
{
    internal const int AnimMutantStand = 0;
    internal const int AnimMutantWalk = 13;
    internal const int AnimMutantRun = 21;
    internal const int AnimMutantLeap = 27;
    internal const int AnimMutantPain = 39;
    internal const int AnimMutantDeath = 45;
    internal const int AnimMutantAttacka = 54;

    internal static void MutantStand1(Ent self)
    {
        SetThink(self, MutantStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 12)
            self.Walkframe = 0;
        self.Frame = AnimMutantStand + self.Walkframe;
        AiStand(self);
    }

    internal static void MutantWalk8(Ent self) { SetAnimofs(self, AnimMutantWalk, 8, MutantWalk1); AiWalk(self, 10); }
    internal static void MutantWalk7(Ent self) { SetAnimofs(self, AnimMutantWalk, 7, MutantWalk8); AiWalk(self, 10); }
    internal static void MutantWalk6(Ent self) { SetAnimofs(self, AnimMutantWalk, 6, MutantWalk7); AiWalk(self, 6); }
    internal static void MutantWalk5(Ent self) { SetAnimofs(self, AnimMutantWalk, 5, MutantWalk6); AiWalk(self, 4); }
    internal static void MutantWalk4(Ent self) { SetAnimofs(self, AnimMutantWalk, 4, MutantWalk5); AiWalk(self, 7); }
    internal static void MutantWalk3(Ent self) { SetAnimofs(self, AnimMutantWalk, 3, MutantWalk4); AiWalk(self, 6); }
    internal static void MutantWalk2(Ent self) { SetAnimofs(self, AnimMutantWalk, 2, MutantWalk3); AiWalk(self, 6); }

    internal static void MutantWalk1(Ent self)
    {
        SetAnimofs(self, AnimMutantWalk, 1, MutantWalk2);
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "mutant/mutidle1.wav", 1, AttnIdle);
        AiWalk(self, 8);
    }

    internal static void MutantRun6(Ent self) { SetAnimofs(self, AnimMutantRun, 6, MutantRun1); AiRun(self, 36); }

    internal static void MutantRun5(Ent self)
    {
        SetAnimofs(self, AnimMutantRun, 5, MutantRun6);
        AiRun(self, 15);
        PlaySound(self, ChVoice, "mutant/step3.wav", 1, AttnIdle);
    }

    internal static void MutantRun4(Ent self) { SetAnimofs(self, AnimMutantRun, 4, MutantRun5); AiRun(self, 20); }
    internal static void MutantRun3(Ent self) { SetAnimofs(self, AnimMutantRun, 3, MutantRun4); AiRun(self, 36); }

    internal static void MutantRun2(Ent self)
    {
        SetAnimofs(self, AnimMutantRun, 2, MutantRun3);
        AiRun(self, 15);
        PlaySound(self, ChVoice, "mutant/step1.wav", 1, AttnIdle);
    }

    internal static void MutantRun1(Ent self)
    {
        SetAnimofs(self, AnimMutantRun, 1, MutantRun2);
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "mutant/mutidle1.wav", 1, AttnIdle);
        AiRun(self, 20);
    }

    internal static void MutantJump12(Ent self) { SetAnimofs(self, AnimMutantLeap, 12, MutantRun1); }
    internal static void MutantJump11(Ent self) { SetAnimofs(self, AnimMutantLeap, 11, MutantJump12); }

    internal static void MutantJump10(Ent self)
    {
        SetAnimofs(self, AnimMutantLeap, 10, MutantJump1);
        if (self.Exptime != 0)
            return;
        if (IsOnGround(self))
        {
            SetTouch(self, null);
            SetThink(self, MutantJump11);
            return;
        }
        SetThink(self, MutantJump10);
    }

    internal static void MutantJump9(Ent self) { SetAnimofs(self, AnimMutantLeap, 9, MutantJump10); }
    internal static void MutantJump8(Ent self) { SetAnimofs(self, AnimMutantLeap, 8, MutantJump9); }
    internal static void MutantJump7(Ent self) { SetAnimofs(self, AnimMutantLeap, 7, MutantJump8); }
    internal static void MutantJump6(Ent self) { SetAnimofs(self, AnimMutantLeap, 6, MutantJump7); }
    internal static void MutantJump5(Ent self) { SetAnimofs(self, AnimMutantLeap, 5, MutantJump6); }

    internal static void MutantJump4(Ent self)
    {
        SetAnimofs(self, AnimMutantLeap, 4, MutantJump5);
        if (self.Health <= 0)
        {
            SetTouch(self, null);
            SetThink(self, MutantDie1);
            return;
        }
        AiFace(self);
        SetTouch(self, MutantJumpTouch);
        self.Origin = self.Origin with { Z = self.Origin.Z + 1 };
        FixedMakeVectors(self.Angles);
        self.Velocity = v_forward * 600 + V(0, 0, 250);
        UnsetOnGround(self);
    }

    internal static void MutantJump3(Ent self) { SetAnimofs(self, AnimMutantLeap, 3, MutantJump4); AiFace(self); }
    internal static void MutantJump2(Ent self) { SetAnimofs(self, AnimMutantLeap, 2, MutantJump3); AiFace(self); }
    internal static void MutantJump1(Ent self) { SetAnimofs(self, AnimMutantLeap, 1, MutantJump2); AiFace(self); }
    internal static void MutantAtta15(Ent self) { SetAnimofs(self, AnimMutantAttacka, 15, MutantRun1); AiCharge(self, 2); }
    internal static void MutantAtta14(Ent self) { SetAnimofs(self, AnimMutantAttacka, 14, MutantAtta15); AiCharge(self, 4); }
    internal static void MutantAtta13(Ent self) { SetAnimofs(self, AnimMutantAttacka, 13, MutantAtta14); AiCharge(self, 4); }
    internal static void MutantAtta12(Ent self) { SetAnimofs(self, AnimMutantAttacka, 12, MutantAtta13); AiCharge(self, 4); MutantMelee(self, -200); }
    internal static void MutantAtta11(Ent self) { SetAnimofs(self, AnimMutantAttacka, 11, MutantAtta12); AiCharge(self, 2); }
    internal static void MutantAtta10(Ent self) { SetAnimofs(self, AnimMutantAttacka, 10, MutantAtta11); AiCharge(self, 5); MutantMelee(self, 200); }
    internal static void MutantAtta9(Ent self) { SetAnimofs(self, AnimMutantAttacka, 9, MutantAtta10); AiCharge(self, 1); }
    internal static void MutantAtta8(Ent self) { SetAnimofs(self, AnimMutantAttacka, 8, MutantAtta9); AiCharge(self, 2); }
    internal static void MutantAtta7(Ent self) { SetAnimofs(self, AnimMutantAttacka, 7, MutantAtta8); AiCharge(self, 4); }
    internal static void MutantAtta6(Ent self) { SetAnimofs(self, AnimMutantAttacka, 6, MutantAtta7); AiCharge(self, 4); }
    internal static void MutantAtta5(Ent self) { SetAnimofs(self, AnimMutantAttacka, 5, MutantAtta6); AiCharge(self, 4); MutantMelee(self, -200); }
    internal static void MutantAtta4(Ent self) { SetAnimofs(self, AnimMutantAttacka, 4, MutantAtta5); AiCharge(self, 2); }
    internal static void MutantAtta3(Ent self) { SetAnimofs(self, AnimMutantAttacka, 3, MutantAtta4); AiCharge(self, 5); MutantMelee(self, 200); }
    internal static void MutantAtta2(Ent self) { SetAnimofs(self, AnimMutantAttacka, 2, MutantAtta3); AiCharge(self, 1); }
    internal static void MutantAtta1(Ent self) { SetAnimofs(self, AnimMutantAttacka, 1, MutantAtta2); AiCharge(self, 4); }
    internal static void MutantPain6(Ent self) { SetAnimofs(self, AnimMutantPain, 6, MutantRun1); }
    internal static void MutantPain5(Ent self) { SetAnimofs(self, AnimMutantPain, 5, MutantPain6); }
    internal static void MutantPain4(Ent self) { SetAnimofs(self, AnimMutantPain, 4, MutantPain5); }
    internal static void MutantPain3(Ent self) { SetAnimofs(self, AnimMutantPain, 3, MutantPain4); }
    internal static void MutantPain2(Ent self) { SetAnimofs(self, AnimMutantPain, 2, MutantPain3); }
    internal static void MutantPain1(Ent self) { SetAnimofs(self, AnimMutantPain, 1, MutantPain2); }

    internal static void MutantPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.Health < self.MaxHealth * 0.6f)
            self.Skin = 1;
        if (self.PainFinished > Time)
            return;
        if (GetTouch(self) == MutantJumpTouch)
            return;
        self.PainFinished = Time + 1;
        if (Random() > 0.5f)
            PlaySound(self, ChVoice, "mutant/mutpain1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "mutant/mutpain2.wav", 1, AttnNorm);
        if (Random() * 200 > damage)
            return;
        MutantPain1(self);
    }

    internal static void MutantDie9(Ent self) { SetAnimofs(self, AnimMutantDeath, 9, MutantDie9); CorpseThink(self); }
    internal static void MutantDie8(Ent self) { SetAnimofs(self, AnimMutantDeath, 8, MutantDie9); }
    internal static void MutantDie7(Ent self) { SetAnimofs(self, AnimMutantDeath, 7, MutantDie8); }
    internal static void MutantDie6(Ent self) { SetAnimofs(self, AnimMutantDeath, 6, MutantDie7); }
    internal static void MutantDie5(Ent self) { SetAnimofs(self, AnimMutantDeath, 5, MutantDie6); }
    internal static void MutantDie4(Ent self) { SetAnimofs(self, AnimMutantDeath, 4, MutantDie5); }
    internal static void MutantDie3(Ent self) { SetAnimofs(self, AnimMutantDeath, 3, MutantDie4); }
    internal static void MutantDie2(Ent self) { SetAnimofs(self, AnimMutantDeath, 2, MutantDie3); }

    internal static void MutantDie1(Ent self)
    {
        SetAnimofs(self, AnimMutantDeath, 1, MutantDie2);
        PlaySound(self, ChVoice, "mutant/mutdeth1.wav", 1, AttnNorm);
        self.Solid = SolidNot;
    }

    internal static void MutantDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                self.Skin = 0;
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/h_mutant.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        self.Skin = 1;
        MutantDie1(self);
    }

    internal static void MutantMeleeAttack(Ent self) { MutantAtta1(self); }

    internal static bool CheckMutantMelee(Ent self)
    {
        if (self.EnemyRange == RangeMelee)
        {
            self.AttackState = AsMelee;
            return true;
        }
        return false;
    }

    internal static bool CheckMutantJump(Ent self)
    {
        if (self.Origin.Z + self.Mins.Z > self.Enemy.Origin.Z + self.Enemy.Mins.Z + 0.75f * self.Enemy.Size.Z)
            return false;
        if (self.Origin.Z + self.Maxs.Z < self.Enemy.Origin.Z + self.Enemy.Mins.Z + 0.25f * self.Enemy.Size.Z)
            return false;
        Vector3 dist = Vec2(self.Enemy.Origin - self.Origin);
        if (VLen(dist) < 100)
            return false;
        if (VLen(dist) > 200)
        {
            if (Random() < 0.9f)
                return false;
        }
        return true;
    }

    internal static bool MutantCheckAttack(Ent self)
    {
        if (CheckMutantMelee(self))
        {
            self.AttackState = AsMelee;
            return true;
        }
        if (CheckMutantJump(self))
        {
            self.AttackState = AsMissile;
            PlaySound(self, ChVoice, "mutant/mutsght1.wav", 1, AttnNorm);
            return true;
        }
        return false;
    }

    internal static void MutantMelee(Ent self, float side)
    {
        AiFace(self);
        TWalkmove(self, self.IdealYaw, 12);
        if (VLen(self.Enemy.Origin - self.Origin) > 100)
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        PlaySound(self, ChWeaponSingle, "mutant/mutatck1.wav", 1, AttnNorm);
        float ldmg = 5 + 2 * Random();
        TDamage(self.Enemy, self, self, ldmg, DeathType.Mutant);
        FixedMakeVectors(self.Angles);
        SpawnMeatSpray(self, self.Origin + v_forward * 16, side * v_right);
    }

    internal static void MutantJumpTouch(Ent self, Ent toucher)
    {
        if (self.Health <= 0 || (self.Takedamage == 0))
            return;
        if (toucher.Takedamage != 0 && self.AttackFinished < Time)
        {
            if (VLen(self.Velocity) > 400)
            {
                float ldmg = 25 + 10 * Random();
                TDamage(toucher, self, self, ldmg, DeathType.Mutant);
                self.AttackFinished = Time + 0.5f;
            }
        }
        if (!TCheckbottom(self))
        {
            if (IsOnGround(self) && self.Exptime == 0)
            {
                SetTouch(self, null);
                SetThink(self, MutantJump1);
                self.Nextthink = Time + 0.1f;
            }
            return;
        }
    }

    internal static void SpawnMonsterMutant(Ent self) { MonsterStart(self, true, Monsters.Mutant); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 220;
        actor.Gibhealth = -80;
        actor.ThStand = MutantStand1;
        actor.ThWalk = MutantWalk1;
        actor.ThRun = MutantRun1;
        actor.ThDie = MutantDie;
        actor.ThMelee = MutantMeleeAttack;
        actor.ThMissile = MutantJump1;
        actor.ThPain = MutantPain;
        actor.Checkattack = MutantCheckAttack;
        actor.Skin = 0;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "mutant/mutsrch1.wav", 1, AttnNorm);
        return true;
    }
}
