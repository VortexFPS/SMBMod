#nullable disable warnings
// Converted from common/monsters/monster/sam.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class SamScript
{
    internal const int AnimSamStand = 0;
    internal const int AnimSamWalk = 13;
    internal const int AnimSamRun = 21;
    internal const int AnimSamLeap = 27;
    internal const int AnimSamPain = 39;
    internal const int AnimSamDeath = 45;
    internal const int AnimSamAttacka = 54;

    internal static void Sam1Stand1(Ent self)
    {
        SetThink(self, Sam1Stand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 12)
            self.Walkframe = 0;
        self.Frame = AnimSamStand + self.Walkframe;
        AiStand(self);
    }

    internal static void Sam1Walk8(Ent self) { SetAnimofs(self, AnimSamWalk, 8, Sam1Walk1); AiWalk(self, 10); }
    internal static void Sam1Walk7(Ent self) { SetAnimofs(self, AnimSamWalk, 7, Sam1Walk8); AiWalk(self, 10); }
    internal static void Sam1Walk6(Ent self) { SetAnimofs(self, AnimSamWalk, 6, Sam1Walk7); AiWalk(self, 6); }
    internal static void Sam1Walk5(Ent self) { SetAnimofs(self, AnimSamWalk, 5, Sam1Walk6); AiWalk(self, 4); MonsterFootstep(self, false); }
    internal static void Sam1Walk4(Ent self) { SetAnimofs(self, AnimSamWalk, 4, Sam1Walk5); AiWalk(self, 7); }
    internal static void Sam1Walk3(Ent self) { SetAnimofs(self, AnimSamWalk, 3, Sam1Walk4); AiWalk(self, 6); }
    internal static void Sam1Walk2(Ent self) { SetAnimofs(self, AnimSamWalk, 2, Sam1Walk3); AiWalk(self, 6); }

    internal static void Sam1Walk1(Ent self)
    {
        SetAnimofs(self, AnimSamWalk, 1, Sam1Walk2);
        if (Random() < 0.2f)
        {
            if (Random() > 0.5f)
                PlaySound(self, ChVoice, "sam/cybhoof.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "sam/cybmet.wav", 1, AttnIdle);
        }
        AiWalk(self, 8);
        MonsterFootstep(self, false);
    }

    internal static void Sam1Run6(Ent self) { SetAnimofs(self, AnimSamRun, 6, Sam1Run1); AiRun(self, 36); }
    internal static void Sam1Run5(Ent self) { SetAnimofs(self, AnimSamRun, 5, Sam1Run6); AiRun(self, 15); MonsterFootstep(self, false); }
    internal static void Sam1Run4(Ent self) { SetAnimofs(self, AnimSamRun, 4, Sam1Run5); AiRun(self, 20); }
    internal static void Sam1Run3(Ent self) { SetAnimofs(self, AnimSamRun, 3, Sam1Run4); AiRun(self, 36); }
    internal static void Sam1Run2(Ent self) { SetAnimofs(self, AnimSamRun, 2, Sam1Run3); AiRun(self, 15); MonsterFootstep(self, false); }

    internal static void Sam1Run1(Ent self)
    {
        SetAnimofs(self, AnimSamRun, 1, Sam1Run2);
        if (Random() < 0.2f)
        {
            if (Random() > 0.5f)
                PlaySound(self, ChVoice, "sam/cybhoof.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "sam/cybmet.wav", 1, AttnIdle);
        }
        AiRun(self, 20);
    }

    internal static void Sam1Jump12(Ent self) { SetAnimofs(self, AnimSamLeap, 12, Sam1Run1); }
    internal static void Sam1Jump11(Ent self) { SetAnimofs(self, AnimSamLeap, 11, Sam1Jump12); MonsterFootstep(self, false); }

    internal static void Sam1Jump10(Ent self)
    {
        SetAnimofs(self, AnimSamLeap, 10, Sam1Jump1);
        if (self.Exptime != 0)
            return;
        if (IsOnGround(self))
        {
            SetTouch(self, null);
            SetThink(self, Sam1Jump11);
            return;
        }
        SetThink(self, Sam1Jump10);
    }

    internal static void Sam1Jump9(Ent self) { SetAnimofs(self, AnimSamLeap, 9, Sam1Jump10); }
    internal static void Sam1Jump8(Ent self) { SetAnimofs(self, AnimSamLeap, 8, Sam1Jump9); }
    internal static void Sam1Jump7(Ent self) { SetAnimofs(self, AnimSamLeap, 7, Sam1Jump8); }
    internal static void Sam1Jump6(Ent self) { SetAnimofs(self, AnimSamLeap, 6, Sam1Jump7); }
    internal static void Sam1Jump5(Ent self) { SetAnimofs(self, AnimSamLeap, 5, Sam1Jump6); }

    internal static void Sam1Jump4(Ent self)
    {
        SetAnimofs(self, AnimSamLeap, 4, Sam1Jump5);
        if (self.Health <= 0)
        {
            SetTouch(self, null);
            SetThink(self, Sam1Die1);
            return;
        }
        AiFace(self);
        SetTouch(self, SamJumpTouch);
        self.Origin = self.Origin with { Z = self.Origin.Z + 1 };
        FixedMakeVectors(self.Angles);
        self.Velocity = v_forward * 600 + V(0, 0, 250);
        UnsetOnGround(self);
    }

    internal static void Sam1Jump3(Ent self) { SetAnimofs(self, AnimSamLeap, 3, Sam1Jump4); AiFace(self); }
    internal static void Sam1Jump2(Ent self) { SetAnimofs(self, AnimSamLeap, 2, Sam1Jump3); AiFace(self); }
    internal static void Sam1Jump1(Ent self) { SetAnimofs(self, AnimSamLeap, 1, Sam1Jump2); AiFace(self); }
    internal static void Sam1Atta15(Ent self) { SetAnimofs(self, AnimSamAttacka, 15, Sam1Run1); AiCharge(self, 4); }
    internal static void Sam1Atta14(Ent self) { SetAnimofs(self, AnimSamAttacka, 14, Sam1Atta15); AiCharge(self, 4); }
    internal static void Sam1Atta13(Ent self) { SetAnimofs(self, AnimSamAttacka, 13, Sam1Atta14); AiCharge(self, 8); }
    internal static void Sam1Atta12(Ent self) { SetAnimofs(self, AnimSamAttacka, 12, Sam1Atta13); AiCharge(self, 5); }
    internal static void Sam1Atta11(Ent self) { SetAnimofs(self, AnimSamAttacka, 11, Sam1Atta12); SamMelee(self, -200); }
    internal static void Sam1Atta10(Ent self) { SetAnimofs(self, AnimSamAttacka, 10, Sam1Atta11); AiCharge(self, 2); MonsterFootstep(self, false); }
    internal static void Sam1Atta9(Ent self) { SetAnimofs(self, AnimSamAttacka, 9, Sam1Atta10); AiCharge(self, 4); }
    internal static void Sam1Atta8(Ent self) { SetAnimofs(self, AnimSamAttacka, 8, Sam1Atta9); AiCharge(self, 8); }
    internal static void Sam1Atta7(Ent self) { SetAnimofs(self, AnimSamAttacka, 7, Sam1Atta8); AiCharge(self, 6); }
    internal static void Sam1Atta6(Ent self) { SetAnimofs(self, AnimSamAttacka, 6, Sam1Atta7); AiCharge(self, 1); }
    internal static void Sam1Atta5(Ent self) { SetAnimofs(self, AnimSamAttacka, 5, Sam1Atta6); AiCharge(self, 2); SamMelee(self, 200); }
    internal static void Sam1Atta4(Ent self) { SetAnimofs(self, AnimSamAttacka, 4, Sam1Atta5); AiCharge(self, 1); }
    internal static void Sam1Atta3(Ent self) { SetAnimofs(self, AnimSamAttacka, 3, Sam1Atta4); AiCharge(self, 0); }
    internal static void Sam1Atta2(Ent self) { SetAnimofs(self, AnimSamAttacka, 2, Sam1Atta3); AiCharge(self, 0); MonsterFootstep(self, false); }
    internal static void Sam1Atta1(Ent self) { SetAnimofs(self, AnimSamAttacka, 1, Sam1Atta2); AiCharge(self, 4); }
    internal static void Sam1Pain6(Ent self) { SetAnimofs(self, AnimSamPain, 6, Sam1Run1); }
    internal static void Sam1Pain5(Ent self) { SetAnimofs(self, AnimSamPain, 5, Sam1Pain6); }
    internal static void Sam1Pain4(Ent self) { SetAnimofs(self, AnimSamPain, 4, Sam1Pain5); }
    internal static void Sam1Pain3(Ent self) { SetAnimofs(self, AnimSamPain, 3, Sam1Pain4); }
    internal static void Sam1Pain2(Ent self) { SetAnimofs(self, AnimSamPain, 2, Sam1Pain3); }
    internal static void Sam1Pain1(Ent self) { SetAnimofs(self, AnimSamPain, 1, Sam1Pain2); }

    internal static void Sam1Pain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (GetTouch(self) == SamJumpTouch)
            return;
        self.PainFinished = Time + 1;
        PlaySound(self, ChVoice, "sam/cybpain.wav", 1, AttnNorm);
        if (Random() * 200 > damage)
            return;
        Sam1Pain1(self);
    }

    internal static void Sam1Die9(Ent self) { SetAnimofs(self, AnimSamDeath, 9, Sam1Die9); CorpseThink(self); }
    internal static void Sam1Die8(Ent self) { SetAnimofs(self, AnimSamDeath, 8, Sam1Die9); }
    internal static void Sam1Die7(Ent self) { SetAnimofs(self, AnimSamDeath, 7, Sam1Die8); }
    internal static void Sam1Die6(Ent self) { SetAnimofs(self, AnimSamDeath, 6, Sam1Die7); }
    internal static void Sam1Die5(Ent self) { SetAnimofs(self, AnimSamDeath, 5, Sam1Die6); }
    internal static void Sam1Die4(Ent self) { SetAnimofs(self, AnimSamDeath, 4, Sam1Die5); }
    internal static void Sam1Die3(Ent self) { SetAnimofs(self, AnimSamDeath, 3, Sam1Die4); }
    internal static void Sam1Die2(Ent self) { SetAnimofs(self, AnimSamDeath, 2, Sam1Die3); }

    internal static void Sam1Die1(Ent self)
    {
        SetAnimofs(self, AnimSamDeath, 1, Sam1Die2);
        if (Random() > 0.5f)
            PlaySound(self, ChVoice, "sam/servo.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "sam/cybdie.wav", 1, AttnNorm);
        self.Solid = SolidNot;
    }

    internal static void SamDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/h_sam.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1_sam.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2_sam.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3_sam.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        Sam1Die1(self);
    }

    internal static void SamMeleeAttack(Ent self) { Sam1Atta1(self); }

    internal static bool CheckSamMelee(Ent self)
    {
        if (self.EnemyRange == RangeMelee)
        {
            self.AttackState = AsMelee;
            return true;
        }
        return false;
    }

    internal static bool CheckSamJump(Ent self)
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

    internal static bool SamCheckAttack(Ent self)
    {
        if (CheckSamMelee(self))
        {
            self.AttackState = AsMelee;
            return true;
        }
        if (CheckSamJump(self))
        {
            self.AttackState = AsMissile;
            PlaySound(self, ChVoice, "sam/cybfire.wav", 1, AttnNorm);
            return true;
        }
        return false;
    }

    internal static void SamMelee(Ent self, float side)
    {
        AiFace(self);
        TWalkmove(self, self.IdealYaw, 12);
        if (VLen(self.Enemy.Origin - self.Origin) > 100)
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        PlaySound(self, ChWeaponSingle, "sam/boom.wav", 1, AttnNorm);
        float ldmg = 10 + 5 * Random();
        TDamage(self.Enemy, self, self, ldmg, DeathType.Sam);
        FixedMakeVectors(self.Angles);
        SpawnMeatSpray(self, self.Origin + v_forward * 16, side * v_right);
    }

    internal static void SamJumpTouch(Ent self, Ent toucher)
    {
        if (self.Health <= 0 || (self.Takedamage == 0))
            return;
        AiJumpbreakable(self, toucher, 50);
        if (toucher.Takedamage != 0 && self.AttackFinished < Time)
        {
            if (VLen(self.Velocity) > 400)
            {
                float ldmg = 40 + 10 * Random();
                TDamage(toucher, self, self, ldmg, DeathType.Sam);
                self.AttackFinished = Time + 0.5f;
            }
        }
        if (!TCheckbottom(self))
        {
            if (IsOnGround(self) && self.Exptime == 0)
            {
                SetTouch(self, null);
                SetThink(self, Sam1Jump1);
                self.Nextthink = Time + 0.1f;
            }
            return;
        }
    }

    internal static void SpawnMonsterSam(Ent self) { MonsterStart(self, true, Monsters.Sam); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 350;
        actor.Gibhealth = -80;
        actor.ThStand = Sam1Stand1;
        actor.ThWalk = Sam1Walk1;
        actor.ThRun = Sam1Run1;
        actor.ThDie = SamDie;
        actor.ThMelee = SamMeleeAttack;
        actor.ThMissile = Sam1Jump1;
        actor.ThPain = Sam1Pain;
        actor.Checkattack = SamCheckAttack;
        actor.Steptype = FsTypeslow;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        if (Random() <= 0.2f)
            PlaySound(actor, ChVoice, "sam/sam.wav", 1, AttnNorm);
        else
            PlaySound(actor, ChVoice, "sam/cybsee.wav", 1, AttnNorm);
        return true;
    }
}
