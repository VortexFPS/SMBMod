#nullable disable warnings
// Converted from common/monsters/monster/rottweiler.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class RottweilerScript
{
    internal const int AnimDogAttack = 0;
    internal const int AnimDogDeath = 8;
    internal const int AnimDogDeathb = 17;
    internal const int AnimDogPain = 26;
    internal const int AnimDogPainb = 32;
    internal const int AnimDogRun = 48;
    internal const int AnimDogLeap = 60;
    internal const int AnimDogStand = 69;
    internal const int AnimDogWalk = 78;

    internal static void DogBite(Ent self)
    {
        if (!self.Enemy)
            return;
        AiCharge(self, 10);
        if (!CanDamage(self.Enemy, self))
            return;
        if (VLen(self.Enemy.Origin - self.Origin) > 100)
            return;
        float ldmg = (Random() + Random() + Random()) * 8;
        TDamage(self.Enemy, self, self, ldmg, DeathType.Rottweiler);
    }

    internal static void DogJumpTouch(Ent self, Ent toucher)
    {
        if (self.Health <= 0 || self.Takedamage == 0)
            return;
        AiJumpbreakable(self, toucher, 20);
        if (toucher.Takedamage != 0 && self.AttackFinished < Time)
        {
            if (VLen(self.Velocity) > 300)
            {
                float ldmg = 10 + 10 * Random();
                TDamage(toucher, self, self, ldmg, DeathType.Rottweiler);
                self.AttackFinished = Time + 0.5f;
            }
        }
        if (!TCheckbottom(self))
        {
            if (IsOnGround(self) && self.Exptime == 0)
            {
                SetTouch(self, null);
                SetThink(self, DogLeap1);
                self.Nextthink = Time + 0.1f;
            }
            return;
        }
        SetTouch(self, null);
        if (self.Exptime != 0)
            return;
        SetThink(self, DogRun1);
        self.Nextthink = Time + 0.1f;
    }

    internal static void DogStand1(Ent self)
    {
        SetThink(self, DogStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 9)
            self.Walkframe = 0;
        self.Frame = AnimDogStand + self.Walkframe;
        AiStand(self);
    }

    internal static void DogWalk8(Ent self) { SetAnimofs(self, AnimDogWalk, 8, DogWalk1); AiWalk(self, 8); MonsterFootstep(self, false); }
    internal static void DogWalk7(Ent self) { SetAnimofs(self, AnimDogWalk, 7, DogWalk8); AiWalk(self, 8); }
    internal static void DogWalk6(Ent self) { SetAnimofs(self, AnimDogWalk, 6, DogWalk7); AiWalk(self, 8); MonsterFootstep(self, false); }
    internal static void DogWalk5(Ent self) { SetAnimofs(self, AnimDogWalk, 5, DogWalk6); AiWalk(self, 8); }
    internal static void DogWalk4(Ent self) { SetAnimofs(self, AnimDogWalk, 4, DogWalk5); AiWalk(self, 8); MonsterFootstep(self, false); }
    internal static void DogWalk3(Ent self) { SetAnimofs(self, AnimDogWalk, 3, DogWalk4); AiWalk(self, 8); }
    internal static void DogWalk2(Ent self) { SetAnimofs(self, AnimDogWalk, 2, DogWalk3); AiWalk(self, 8); MonsterFootstep(self, false); }

    internal static void DogWalk1(Ent self)
    {
        SetAnimofs(self, AnimDogWalk, 1, DogWalk2);
        if (Random() < 0.2f)
        {
            if (IsQBJMap())
                PlaySound(self, ChVoice, "dog/dog_idle.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "dog/idle.wav", 1, AttnIdle);
        }
        AiWalk(self, 8);
    }

    internal static void DogRun12(Ent self) { SetAnimofs(self, AnimDogRun, 12, DogRun1); AiRun(self, 32); }
    internal static void DogRun11(Ent self) { SetAnimofs(self, AnimDogRun, 11, DogRun12); AiRun(self, 64); }
    internal static void DogRun10(Ent self) { SetAnimofs(self, AnimDogRun, 10, DogRun11); AiRun(self, 20); MonsterFootstep(self, false); }
    internal static void DogRun9(Ent self) { SetAnimofs(self, AnimDogRun, 9, DogRun10); AiRun(self, 32); }
    internal static void DogRun8(Ent self) { SetAnimofs(self, AnimDogRun, 8, DogRun9); AiRun(self, 32); }
    internal static void DogRun7(Ent self) { SetAnimofs(self, AnimDogRun, 7, DogRun8); AiRun(self, 16); MonsterFootstep(self, false); }
    internal static void DogRun6(Ent self) { SetAnimofs(self, AnimDogRun, 6, DogRun7); AiRun(self, 32); }
    internal static void DogRun5(Ent self) { SetAnimofs(self, AnimDogRun, 5, DogRun6); AiRun(self, 64); }
    internal static void DogRun4(Ent self) { SetAnimofs(self, AnimDogRun, 4, DogRun5); AiRun(self, 20); MonsterFootstep(self, false); }
    internal static void DogRun3(Ent self) { SetAnimofs(self, AnimDogRun, 3, DogRun4); AiRun(self, 32); }
    internal static void DogRun2(Ent self) { SetAnimofs(self, AnimDogRun, 2, DogRun3); AiRun(self, 32); MonsterFootstep(self, false); }

    internal static void DogRun1(Ent self)
    {
        SetAnimofs(self, AnimDogRun, 1, DogRun2);
        if (Random() < 0.2f)
        {
            if (IsQBJMap())
                PlaySound(self, ChVoice, "dog/dog_idle.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "dog/idle.wav", 1, AttnIdle);
        }
        AiRun(self, 16);
    }

    internal static void DogAtta8(Ent self) { SetAnimofs(self, AnimDogAttack, 8, DogRun1); AiCharge(self, 10); }
    internal static void DogAtta7(Ent self) { SetAnimofs(self, AnimDogAttack, 7, DogAtta8); AiCharge(self, 10); MonsterFootstep(self, false); }
    internal static void DogAtta6(Ent self) { SetAnimofs(self, AnimDogAttack, 6, DogAtta7); AiCharge(self, 10); }
    internal static void DogAtta5(Ent self) { SetAnimofs(self, AnimDogAttack, 5, DogAtta6); AiCharge(self, 10); }
    internal static void DogAtta4(Ent self) { SetAnimofs(self, AnimDogAttack, 4, DogAtta5); DogBite(self); }
    internal static void DogAtta3(Ent self) { SetAnimofs(self, AnimDogAttack, 3, DogAtta4); AiCharge(self, 10); }
    internal static void DogAtta2(Ent self) { SetAnimofs(self, AnimDogAttack, 2, DogAtta3); AiCharge(self, 10); }
    internal static void DogAtta1(Ent self) { SetAnimofs(self, AnimDogAttack, 1, DogAtta2); AiCharge(self, 10); }

    internal static void DogLeap9(Ent self)
    {
        SetAnimofs(self, AnimDogLeap, 9, DogLeap9);
        if (IsOnGround(self))
        {
            SetThink(self, DogRun1);
            SetTouch(self, null);
        }
    }

    internal static void DogLeap8(Ent self) { SetAnimofs(self, AnimDogLeap, 8, DogLeap9); MonsterFootstep(self, false); }
    internal static void DogLeap7(Ent self) { SetAnimofs(self, AnimDogLeap, 7, DogLeap8); MonsterFootstep(self, false); }
    internal static void DogLeap6(Ent self) { SetAnimofs(self, AnimDogLeap, 6, DogLeap7); }
    internal static void DogLeap5(Ent self) { SetAnimofs(self, AnimDogLeap, 5, DogLeap6); }
    internal static void DogLeap4(Ent self) { SetAnimofs(self, AnimDogLeap, 4, DogLeap5); }
    internal static void DogLeap3(Ent self) { SetAnimofs(self, AnimDogLeap, 3, DogLeap4); }
    internal static void DogLeap2(Ent self) { SetAnimofs(self, AnimDogLeap, 2, DogLeap3); AiFace(self); }

    internal static void DogLeap1(Ent self)
    {
        SetAnimofs(self, AnimDogLeap, 1, DogLeap2);
        if (self.Health <= 0)
        {
            SetTouch(self, null);
            SetThink(self, DogDie1);
            return;
        }
        AiFace(self);
        SetTouch(self, DogJumpTouch);
        FixedMakeVectors(self.Angles);
        SetOrigin(self, self.Origin + V(0, 0, 1));
        self.Velocity = v_forward * 300 + V(0, 0, 200);
        UnsetOnGround(self);
    }

    internal static void DogPain6(Ent self) { SetAnimofs(self, AnimDogPain, 6, DogRun1); MonsterFootstep(self, false); }
    internal static void DogPain5(Ent self) { SetAnimofs(self, AnimDogPain, 5, DogPain6); }
    internal static void DogPain4(Ent self) { SetAnimofs(self, AnimDogPain, 4, DogPain5); }
    internal static void DogPain3(Ent self) { SetAnimofs(self, AnimDogPain, 3, DogPain4); }
    internal static void DogPain2(Ent self) { SetAnimofs(self, AnimDogPain, 2, DogPain3); }
    internal static void DogPain1(Ent self) { SetAnimofs(self, AnimDogPain, 1, DogPain2); }
    internal static void DogPainb16(Ent self) { SetAnimofs(self, AnimDogPainb, 16, DogRun1); }
    internal static void DogPainb15(Ent self) { SetAnimofs(self, AnimDogPainb, 15, DogPainb16); }
    internal static void DogPainb14(Ent self) { SetAnimofs(self, AnimDogPainb, 14, DogPainb15); }
    internal static void DogPainb13(Ent self) { SetAnimofs(self, AnimDogPainb, 13, DogPainb14); }
    internal static void DogPainb12(Ent self) { SetAnimofs(self, AnimDogPainb, 12, DogPainb13); MonsterFootstep(self, false); }
    internal static void DogPainb11(Ent self) { SetAnimofs(self, AnimDogPainb, 11, DogPainb12); MonsterFootstep(self, false); }
    internal static void DogPainb10(Ent self) { SetAnimofs(self, AnimDogPainb, 10, DogPainb11); AiPain(self, 10); }
    internal static void DogPainb9(Ent self) { SetAnimofs(self, AnimDogPainb, 9, DogPainb10); }
    internal static void DogPainb8(Ent self) { SetAnimofs(self, AnimDogPainb, 8, DogPainb9); AiPain(self, 4); }
    internal static void DogPainb7(Ent self) { SetAnimofs(self, AnimDogPainb, 7, DogPainb8); }
    internal static void DogPainb6(Ent self) { SetAnimofs(self, AnimDogPainb, 6, DogPainb7); AiPain(self, 2); }
    internal static void DogPainb5(Ent self) { SetAnimofs(self, AnimDogPainb, 5, DogPainb6); AiPain(self, 12); }
    internal static void DogPainb4(Ent self) { SetAnimofs(self, AnimDogPainb, 4, DogPainb5); AiPain(self, 12); }
    internal static void DogPainb3(Ent self) { SetAnimofs(self, AnimDogPainb, 3, DogPainb4); AiPain(self, 4); }
    internal static void DogPainb2(Ent self) { SetAnimofs(self, AnimDogPainb, 2, DogPainb3); }
    internal static void DogPainb1(Ent self) { SetAnimofs(self, AnimDogPainb, 1, DogPainb2); }

    internal static void DogPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (IsQBJMap())
            PlaySound(self, ChVoice, "dog/dog_dpain1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "dog/dpain1.wav", 1, AttnNorm);
        self.PainFinished = Time + 1;
        if (self.Berserk)
            return;
        if (attacker || Random() > 0.5f)
            DogPain1(self);
        else
            DogPainb1(self);
    }

    internal static void DogDie9(Ent self) { SetAnimofs(self, AnimDogDeath, 9, DogDie9); CorpseThink(self); }
    internal static void DogDie8(Ent self) { SetAnimofs(self, AnimDogDeath, 8, DogDie9); }
    internal static void DogDie7(Ent self) { SetAnimofs(self, AnimDogDeath, 7, DogDie8); }
    internal static void DogDie6(Ent self) { SetAnimofs(self, AnimDogDeath, 6, DogDie7); }
    internal static void DogDie5(Ent self) { SetAnimofs(self, AnimDogDeath, 5, DogDie6); }
    internal static void DogDie4(Ent self) { SetAnimofs(self, AnimDogDeath, 4, DogDie5); }
    internal static void DogDie3(Ent self) { SetAnimofs(self, AnimDogDeath, 3, DogDie4); }
    internal static void DogDie2(Ent self) { SetAnimofs(self, AnimDogDeath, 2, DogDie3); }
    internal static void DogDie1(Ent self) { SetAnimofs(self, AnimDogDeath, 1, DogDie2); }
    internal static void DogDieb9(Ent self) { SetAnimofs(self, AnimDogDeathb, 9, DogDieb9); CorpseThink(self); }
    internal static void DogDieb8(Ent self) { SetAnimofs(self, AnimDogDeathb, 8, DogDieb9); }
    internal static void DogDieb7(Ent self) { SetAnimofs(self, AnimDogDeathb, 7, DogDieb8); }
    internal static void DogDieb6(Ent self) { SetAnimofs(self, AnimDogDeathb, 6, DogDieb7); }
    internal static void DogDieb5(Ent self) { SetAnimofs(self, AnimDogDeathb, 5, DogDieb6); }
    internal static void DogDieb4(Ent self) { SetAnimofs(self, AnimDogDeathb, 4, DogDieb5); }
    internal static void DogDieb3(Ent self) { SetAnimofs(self, AnimDogDeathb, 3, DogDieb4); }
    internal static void DogDieb2(Ent self) { SetAnimofs(self, AnimDogDeathb, 2, DogDieb3); }
    internal static void DogDieb1(Ent self) { SetAnimofs(self, AnimDogDeathb, 1, DogDieb2); }

    internal static string DogHeadmodel(float num)
    {
        switch (num)
        {
            case 1:
                return "progs/h_dog_alkaline.mdl";
            case 2:
                return "progs/h_dog_bighead.mdl";
            case 3:
                return "progs/h_dog_birthday.mdl";
            case 4:
                return "progs/h_dog_blocky.mdl";
            case 5:
                return "progs/h_dog_chaingun.mdl";
            case 6:
                return "progs/h_dog_dragon.mdl";
            case 7:
                return "progs/h_dog_face.mdl";
            case 8:
                return "progs/h_dog_goo.mdl";
            case 9:
                return "progs/h_dog_quad.mdl";
            case 10:
                return "progs/h_dog_ranger.mdl";
            case 11:
                return "progs/h_dog_thick.mdl";
            case 12:
                return "progs/h_dog_wolf.mdl";
        }
        return "progs/h_dog.mdl";
    }

    internal static string DogGetmodel(float num)
    {
        switch (num)
        {
            case 1:
                return "progs/dog_alkaline.mdl";
            case 2:
                return "progs/dog_bighead.mdl";
            case 3:
                return "progs/dog_birthday.mdl";
            case 4:
                return "progs/dog_blocky.mdl";
            case 5:
                return "progs/dog_chaingun.mdl";
            case 6:
                return "progs/dog_dragon.mdl";
            case 7:
                return "progs/dog_face.mdl";
            case 8:
                return "progs/dog_goo.mdl";
            case 9:
                return "progs/dog_quad.mdl";
            case 10:
                return "progs/dog_ranger.mdl";
            case 11:
                return "progs/dog_thick.mdl";
            case 12:
                return "progs/dog_wolf.mdl";
        }
        return "progs/dog.mdl";
    }

    internal static void DogDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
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
                if (self.MdlHead != "")
                {
                    ThrowGib(self, inflictor, self.MdlHead, self.Health);
                    self.Skin = self.SkinHead;
                }
                else
                    ThrowGib(self, inflictor, DogHeadmodel(self.Variant), self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        if (IsQBJMap())
            PlaySound(self, ChVoice, "dog/dog_ddeath.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "dog/ddeath.wav", 1, AttnNorm);
        self.Solid = SolidNot;
        if (Random() > 0.5f)
            DogDie1(self);
        else
            DogDieb1(self);
    }

    internal static bool CheckDogMelee(Ent self)
    {
        if (self.EnemyRange == RangeMelee)
        {
            self.AttackState = AsMelee;
            return true;
        }
        return false;
    }

    internal static bool CheckDogJump(Ent self)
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

    internal static bool DogCheckAttack(Ent self)
    {
        if (CheckDogMelee(self))
        {
            self.AttackState = AsMelee;
            return true;
        }
        if (CheckDogJump(self))
        {
            self.AttackState = AsMissile;
            return true;
        }
        return false;
    }

    internal static void SpawnMonsterDog(Ent self)
    {
        if (Substring(World.Model, 0, 9) == "maps/mcj_")
        {
            MonsterStart(self, true, Monsters.MCGoat);
            return;
        }
        if (CoopMode == 2 && Random() < 0.5f)
        {
            MonsterStart(self, true, Monsters.SpiderDroid);
            return;
        }
        MonsterStart(self, true, Monsters.Rottweiler);
    }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (IsQBJMap())
        {
            actor.MdlHead = "progs/gibs/gibhead_dog.mdl";
            actor.MdlBody = "progs/dog_qbj.mdl";
        }
        if (actor.Variant == 0 && Random() < 0.2f)
        {
            actor.Variant = Floor(Random() * 12) + 1;
            if (actor.Variant == 3)
                actor.Variant = 0;
        }
        if (actor.Variant != 0 && (actor.MdlBody.Length == 0))
        {
            string dogmdl = DogGetmodel(actor.Variant);
            string headmdl = DogHeadmodel(actor.Variant);
            Vector3 oldmin = actor.Mins;
            Vector3 oldmax = actor.Maxs;
            SetModel(actor, dogmdl);
            SetSize(actor, oldmin, oldmax);
        }
        if (actor.MdlBody != "")
        {
            Vector3 oldmin = actor.Mins;
            Vector3 oldmax = actor.Maxs;
            SetModel(actor, actor.MdlBody);
            SetSize(actor, oldmin, oldmax);
        }
        if (actor.Health == 0)
            actor.Health = 25;
        actor.Gibhealth = -35;
        actor.ThStand = DogStand1;
        actor.ThWalk = DogWalk1;
        actor.ThRun = DogRun1;
        actor.ThPain = DogPain;
        actor.ThDie = DogDie;
        actor.ThMelee = DogAtta1;
        actor.ThMissile = DogLeap1;
        actor.Checkattack = DogCheckAttack;
        actor.Steptype = FsTypeslow;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        if (IsQBJMap())
            PlaySound(actor, ChVoice, "dog/dog_dsight.wav", 1, AttnNorm);
        else
            PlaySound(actor, ChVoice, "dog/dsight.wav", 1, AttnNorm);
        return true;
    }
}
