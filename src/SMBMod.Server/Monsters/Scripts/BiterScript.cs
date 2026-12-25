#nullable disable warnings
// Converted from common/monsters/monster/biter.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class BiterScript
{
    internal const int AnimBiterStand = 0;
    internal const int AnimBiterWalk = 13;
    internal const int AnimBiterRun = 21;
    internal const int AnimBiterLeap = 27;
    internal const int AnimBiterPain = 39;
    internal const int AnimBiterDeath = 45;
    internal const int AnimBiterAttacka = 54;

    internal static void BiterStand1(Ent self)
    {
        SetThink(self, BiterStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 12)
            self.Walkframe = 0;
        self.Frame = AnimBiterStand + self.Walkframe;
        AiStand(self);
    }

    internal static void BiterWalk1(Ent self)
    {
        MonsterAnimate(self, AnimBiterWalk, 8, BiterWalk1, BiterWalk1);
        float mspeed = 8;
        switch (self.Walkframe + 1)
        {
            case 1:
                if (Random() < 0.2f)
                    PlaySound(self, ChVoice, "biter/idle.wav", 1, AttnIdle);
                MonsterFootstep(self, false);
                break;
            case 2:
                mspeed = 6;
                MonsterFootstep(self, false);
                break;
            case 3:
                mspeed = 6;
                break;
            case 4:
                mspeed = 7;
                break;
            case 5:
                mspeed = 4;
                MonsterFootstep(self, false);
                break;
            case 6:
                mspeed = 6;
                break;
            case 7:
                mspeed = 10;
                MonsterFootstep(self, false);
                break;
            case 8:
                mspeed = 10;
                break;
        }
        AiWalk(self, mspeed);
    }

    internal static void BiterRun1(Ent self)
    {
        MonsterAnimate(self, AnimBiterRun, 6, BiterRun1, BiterRun1);
        float mspeed = 20;
        switch (self.Walkframe + 1)
        {
            case 1:
                if (Random() < 0.2f)
                    PlaySound(self, ChVoice, "biter/idle.wav", 1, AttnIdle);
                break;
            case 2:
                mspeed = 15;
                MonsterFootstep(self, false);
                break;
            case 3:
                mspeed = 36;
                break;
            case 4:
                mspeed = 20;
                break;
            case 5:
                mspeed = 15;
                MonsterFootstep(self, false);
                break;
            case 6:
                mspeed = 36;
                break;
        }
        AiRun(self, mspeed);
    }

    internal static void BiterJump12(Ent self) { SetAnimofs(self, AnimBiterLeap, 12, BiterRun1); }

    internal static void BiterJump11(Ent self)
    {
        SetAnimofs(self, AnimBiterLeap, 11, BiterJump12);
        PlaySound(self, ChVoice, "biter/land.wav", 1, AttnNorm);
    }

    internal static void BiterJump10(Ent self)
    {
        SetAnimofs(self, AnimBiterLeap, 10, BiterJump1);
        if (self.Exptime != 0)
            return;
        if (IsOnGround(self))
        {
            SetTouch(self, null);
            SetThink(self, BiterJump11);
            return;
        }
        SetThink(self, BiterJump10);
    }

    internal static void BiterJump9(Ent self) { SetAnimofs(self, AnimBiterLeap, 9, BiterJump10); }
    internal static void BiterJump8(Ent self) { SetAnimofs(self, AnimBiterLeap, 8, BiterJump9); }
    internal static void BiterJump7(Ent self) { SetAnimofs(self, AnimBiterLeap, 7, BiterJump8); }
    internal static void BiterJump6(Ent self) { SetAnimofs(self, AnimBiterLeap, 6, BiterJump7); }
    internal static void BiterJump5(Ent self) { SetAnimofs(self, AnimBiterLeap, 5, BiterJump6); }

    internal static void BiterJump4(Ent self)
    {
        SetAnimofs(self, AnimBiterLeap, 4, BiterJump5);
        if (self.Health <= 0)
        {
            SetTouch(self, null);
            SetThink(self, BiterDie1);
            return;
        }
        AiFace(self);
        SetTouch(self, BiterJumpTouch);
        self.Origin = self.Origin with { Z = self.Origin.Z + 1 };
        FixedMakeVectors(self.Angles);
        self.Velocity = v_forward * 600 + V(0, 0, 250);
        UnsetOnGround(self);
    }

    internal static void BiterJump3(Ent self) { SetAnimofs(self, AnimBiterLeap, 3, BiterJump4); AiFace(self); }
    internal static void BiterJump2(Ent self) { SetAnimofs(self, AnimBiterLeap, 2, BiterJump3); AiFace(self); }
    internal static void BiterJump1(Ent self) { SetAnimofs(self, AnimBiterLeap, 1, BiterJump2); AiFace(self); }
    internal static void BiterAtta15(Ent self) { SetAnimofs(self, AnimBiterAttacka, 15, BiterRun1); AiCharge(self, 4); }
    internal static void BiterAtta14(Ent self) { SetAnimofs(self, AnimBiterAttacka, 14, BiterAtta15); AiCharge(self, 4); }
    internal static void BiterAtta13(Ent self) { SetAnimofs(self, AnimBiterAttacka, 13, BiterAtta14); AiCharge(self, 8); }
    internal static void BiterAtta12(Ent self) { SetAnimofs(self, AnimBiterAttacka, 12, BiterAtta13); AiCharge(self, 5); }
    internal static void BiterAtta11(Ent self) { SetAnimofs(self, AnimBiterAttacka, 11, BiterAtta12); BiterMelee(self, -200); }
    internal static void BiterAtta10(Ent self) { SetAnimofs(self, AnimBiterAttacka, 10, BiterAtta11); AiCharge(self, 2); MonsterFootstep(self, false); }
    internal static void BiterAtta9(Ent self) { SetAnimofs(self, AnimBiterAttacka, 9, BiterAtta10); AiCharge(self, 4); }
    internal static void BiterAtta8(Ent self) { SetAnimofs(self, AnimBiterAttacka, 8, BiterAtta9); AiCharge(self, 8); }
    internal static void BiterAtta7(Ent self) { SetAnimofs(self, AnimBiterAttacka, 7, BiterAtta8); AiCharge(self, 6); }
    internal static void BiterAtta6(Ent self) { SetAnimofs(self, AnimBiterAttacka, 6, BiterAtta7); AiCharge(self, 1); }
    internal static void BiterAtta5(Ent self) { SetAnimofs(self, AnimBiterAttacka, 5, BiterAtta6); AiCharge(self, 2); BiterMelee(self, 200); }
    internal static void BiterAtta4(Ent self) { SetAnimofs(self, AnimBiterAttacka, 4, BiterAtta5); AiCharge(self, 1); }
    internal static void BiterAtta3(Ent self) { SetAnimofs(self, AnimBiterAttacka, 3, BiterAtta4); AiCharge(self, 0); }
    internal static void BiterAtta2(Ent self) { SetAnimofs(self, AnimBiterAttacka, 2, BiterAtta3); AiCharge(self, 0); MonsterFootstep(self, false); }
    internal static void BiterAtta1(Ent self) { SetAnimofs(self, AnimBiterAttacka, 1, BiterAtta2); AiCharge(self, 4); }
    internal static void BiterPain1(Ent self) { MonsterAnimate(self, AnimBiterPain, 6, BiterPain1, BiterRun1); }

    internal static void BiterPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (GetTouch(self) == BiterJumpTouch)
            return;
        if (self.PainFinished > Time)
            return;
        self.PainFinished = Time + 1;
        if (Random() < 0.5f)
            PlaySound(self, ChVoice, "biter/pain1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "biter/pain2.wav", 1, AttnNorm);
        if (Random() * 200 > damage)
            return;
        BiterPain1(self);
    }

    internal static void BiterDie1(Ent self) { MonsterAnimate(self, AnimBiterDeath, 9, BiterDie1, CorpseThink); }

    internal static void BiterDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "biter/gib.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/h_biter.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/h_biter.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/bone.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/bone.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/bone.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/bone.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/bone.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        self.Solid = SolidNot;
        if (Random() < 0.5f)
            PlaySound(self, ChVoice, "biter/death1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "biter/death2.wav", 1, AttnNorm);
        BiterDie1(self);
    }

    internal static void BiterMeleeAttack(Ent self) { BiterAtta1(self); }

    internal static bool CheckBiterMelee(Ent self)
    {
        if (self.EnemyRange == RangeMelee)
        {
            self.AttackState = AsMelee;
            return true;
        }
        return false;
    }

    internal static bool CheckBiterJump(Ent self)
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

    internal static bool BiterCheckAttack(Ent self)
    {
        if (CheckBiterMelee(self))
        {
            self.AttackState = AsMelee;
            return true;
        }
        if (CheckBiterJump(self))
        {
            self.AttackState = AsMissile;
            PlaySound(self, ChVoice, "biter/jump.wav", 1, AttnNorm);
            return true;
        }
        return false;
    }

    internal static void BiterMelee(Ent self, float side)
    {
        AiFace(self);
        TWalkmove(self, self.IdealYaw, 12);
        if (VLen(self.Enemy.Origin - self.Origin) > 100)
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        PlaySound(self, ChWeaponSingle, "demon/dhit2.wav", 1, AttnNorm);
        float ldmg = 10 + 5 * Random();
        TDamage(self.Enemy, self, self, ldmg, DeathType.Biter);
        FixedMakeVectors(self.Angles);
        SpawnMeatSpray(self, self.Origin + v_forward * 16, side * v_right);
    }

    internal static void BiterJumpTouch(Ent self, Ent toucher)
    {
        if (self.Health <= 0 || (self.Takedamage == 0))
            return;
        AiJumpbreakable(self, toucher, 50);
        if (toucher.Takedamage != 0 && self.AttackFinished < Time)
        {
            if (VLen(self.Velocity) > 400)
            {
                float ldmg = 40 + 10 * Random();
                TDamage(toucher, self, self, ldmg, DeathType.Biter);
                self.AttackFinished = Time + 0.5f;
            }
        }
        if (!TCheckbottom(self))
        {
            if (IsOnGround(self) && self.Exptime == 0)
            {
                SetTouch(self, null);
                SetThink(self, BiterJump1);
                self.Nextthink = Time + 0.1f;
            }
            return;
        }
    }

    internal static void SpawnMonsterBiter(Ent self) { MonsterStart(self, true, Monsters.Biter); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 150;
        actor.Gibhealth = -30;
        actor.ThStand = BiterStand1;
        actor.ThWalk = BiterWalk1;
        actor.ThRun = BiterRun1;
        actor.ThDie = BiterDie;
        actor.ThMelee = BiterMeleeAttack;
        actor.ThMissile = BiterJump1;
        actor.ThPain = BiterPain;
        actor.Checkattack = BiterCheckAttack;
        actor.Stepc1 = "biter/step1.wav";
        actor.Stepc2 = "biter/step2.wav";
        actor.Stepc3 = "biter/step3.wav";
        actor.Stepc4 = "biter/step4.wav";
        actor.Stepc5 = "biter/step5.wav";
        actor.Steptype = FsTypecustom;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "biter/sight.wav", 1, AttnNorm);
        return true;
    }
}
