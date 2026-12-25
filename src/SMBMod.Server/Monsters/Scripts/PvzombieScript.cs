#nullable disable warnings
// Converted from common/monsters/monster/pvzombie.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class PvzombieScript
{
    internal const int PvzWorker = 0;
    internal const int PvzBalloon = 1;
    internal const int PvzDuckie = 2;
    internal const int PvzBuckethead = 3;
    internal const int PvzNewspaper = 4;
    internal const int PvzConehead = 5;
    internal const int AnimPvzIdle = 0;
    internal const int AnimPvzWalk = 9;
    internal const int AnimPvzRun = 26;
    internal const int AnimPvzPain = 35;
    internal const int AnimPvzAttack = 42;
    internal const int AnimPvzDeatha = 51;
    internal const int AnimPvzDeathb = 64;
    internal const int AnimPvzDeathc = 76;
    internal const int AnimPvzDeathd = 88;

    internal static void PvzBite(Ent self)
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
        float ldmg = (Random() + Random() + Random()) * 8;
        TDamage(self.Enemy, self, self, ldmg, DeathType.Pvzombie);
    }

    internal static void PvZombieJumpTouch(Ent self, Ent toucher)
    {
        if (self.Health <= 0 || self.Takedamage == 0)
            return;
        AiJumpbreakable(self, toucher, 20);
        if (toucher.Takedamage != 0 && self.AttackFinished < Time)
        {
            if (VLen(self.Velocity) > 300)
            {
                float ldmg = 10 + 10 * Random();
                TDamage(toucher, self, self, ldmg, DeathType.Pvzombie);
                self.AttackFinished = Time + 0.5f;
            }
        }
        if (!TCheckbottom(self))
        {
            if (IsOnGround(self) && self.Exptime == 0)
            {
                SetTouch(self, null);
                SetThink(self, PvzLeap1);
                self.Nextthink = Time + 0.1f;
            }
            return;
        }
        SetTouch(self, null);
        if (self.Exptime != 0)
            return;
        SetThink(self, PvzRun);
        self.Nextthink = Time + 0.1f;
    }

    internal static void PvzStand(Ent self)
    {
        self.Nextthink = Time + 0.1f;
        SetThink(self, PvzStand);
        self.Frame = AnimPvzIdle + self.Walkframe;
        self.Walkframe += 1;
        if (self.Walkframe >= 9)
            self.Walkframe = 0;
        AiStand(self);
    }

    internal static void PvzWalk(Ent self)
    {
        self.Nextthink = Time + 0.1f;
        SetThink(self, PvzWalk);
        if (self.Walkframe == 0 && Random() < 0.25f)
        {
            if (Random() > 0.5f)
                PlaySound(self, ChVoice, "pvz/groan.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "pvz/groan3.wav", 1, AttnIdle);
        }
        if (Mod(self.Walkframe, 2) != 0)
            MonsterFootstep(self, false);
        self.Frame = AnimPvzWalk + self.Walkframe;
        self.Walkframe += 1;
        if (self.Walkframe >= 17)
            self.Walkframe = 0;
        AiWalk(self, 3);
    }

    internal static void PvzRun(Ent self)
    {
        self.Nextthink = Time + 0.1f;
        SetThink(self, PvzRun);
        if (self.Walkframe == 0 && Random() < 0.25f)
        {
            if (Random() > 0.5f)
                PlaySound(self, ChVoice, "pvz/groan.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "pvz/groan3.wav", 1, AttnIdle);
        }
        self.Frame = AnimPvzRun + self.Walkframe;
        self.Walkframe += 1;
        if (self.Walkframe >= 8)
            self.Walkframe = 0;
        switch (self.Walkframe + 1)
        {
            case 1:
                AiRun(self, 5);
                break;
            case 2:
                AiRun(self, 6);
                MonsterFootstep(self, false);
                break;
            case 3:
                AiRun(self, 6);
                break;
            case 4:
                AiRun(self, 5);
                MonsterFootstep(self, false);
                break;
            case 5:
                AiRun(self, 6);
                break;
            case 6:
                AiRun(self, 5);
                break;
            case 7:
                AiRun(self, 8);
                MonsterFootstep(self, false);
                break;
            case 8:
                AiRun(self, 6);
                break;
            default:
                AiRun(self, 5);
                break;
        }
    }

    internal static void PvzAtta9(Ent self) { SetAnimofs(self, AnimPvzAttack, 9, PvzRun); AiCharge(self, 0); }
    internal static void PvzAtta8(Ent self) { SetAnimofs(self, AnimPvzAttack, 8, PvzAtta9); AiCharge(self, 0); }
    internal static void PvzAtta7(Ent self) { SetAnimofs(self, AnimPvzAttack, 7, PvzAtta8); AiCharge(self, 0); MonsterFootstep(self, false); }
    internal static void PvzAtta6(Ent self) { SetAnimofs(self, AnimPvzAttack, 6, PvzAtta7); AiCharge(self, 0); }
    internal static void PvzAtta5(Ent self) { SetAnimofs(self, AnimPvzAttack, 5, PvzAtta6); AiCharge(self, 0); }
    internal static void PvzAtta4(Ent self) { SetAnimofs(self, AnimPvzAttack, 4, PvzAtta5); PvzBite(self); }
    internal static void PvzAtta3(Ent self) { SetAnimofs(self, AnimPvzAttack, 3, PvzAtta4); AiCharge(self, 0); }
    internal static void PvzAtta2(Ent self) { SetAnimofs(self, AnimPvzAttack, 2, PvzAtta3); AiCharge(self, 0); }
    internal static void PvzAtta1(Ent self) { SetAnimofs(self, AnimPvzAttack, 1, PvzAtta2); AiCharge(self, 0); }
    internal static void PvzLeap1(Ent self) { PvzAtta1(self); }
    internal static void PvzPain7(Ent self) { SetAnimofs(self, AnimPvzPain, 7, PvzRun); }
    internal static void PvzPain6(Ent self) { SetAnimofs(self, AnimPvzPain, 6, PvzPain7); }
    internal static void PvzPain5(Ent self) { SetAnimofs(self, AnimPvzPain, 5, PvzPain6); }
    internal static void PvzPain4(Ent self) { SetAnimofs(self, AnimPvzPain, 4, PvzPain5); }
    internal static void PvzPain3(Ent self) { SetAnimofs(self, AnimPvzPain, 3, PvzPain4); }
    internal static void PvzPain2(Ent self) { SetAnimofs(self, AnimPvzPain, 2, PvzPain3); }
    internal static void PvzPain1(Ent self) { SetAnimofs(self, AnimPvzPain, 1, PvzPain2); }

    internal static void PvzPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        PlaySound(self, ChVoice, "pvz/groan2.wav", 1, AttnNorm);
        self.PainFinished = Time + 1;
        PvzPain1(self);
    }

    internal static void PvzDiea(Ent self)
    {
        self.Nextthink = Time + 0.1f;
        SetThink(self, PvzDiea);
        self.Frame = AnimPvzDeatha + self.Walkframe;
        self.Walkframe += 1;
        if (self.Walkframe >= 13)
            CorpseThink(self);
    }

    internal static void PvzDieb(Ent self)
    {
        self.Nextthink = Time + 0.1f;
        SetThink(self, PvzDieb);
        self.Frame = AnimPvzDeathb + self.Walkframe;
        self.Walkframe += 1;
        if (self.Walkframe >= 12)
            CorpseThink(self);
    }

    internal static void PvzDiec(Ent self)
    {
        self.Nextthink = Time + 0.1f;
        SetThink(self, PvzDiec);
        self.Frame = AnimPvzDeathc + self.Walkframe;
        self.Walkframe += 1;
        if (self.Walkframe >= 12)
            CorpseThink(self);
    }

    internal static void PvzDied(Ent self)
    {
        self.Nextthink = Time + 0.1f;
        SetThink(self, PvzDied);
        self.Frame = AnimPvzDeathd + self.Walkframe;
        self.Walkframe += 1;
        if (self.Walkframe >= 8)
            CorpseThink(self);
    }

    internal static string PvzHeadmodel(float num)
    {
        return "progs/h_pvz_worker.mdl";
    }

    internal static string PvzGetmodel(float num)
    {
        switch (num)
        {
            case PvzDuckie:
                return "progs/pvz_duckie.mdl";
            case PvzBuckethead:
                return "progs/pvz_buckethead.mdl";
            case PvzNewspaper:
                return "progs/pvz_newspaper.mdl";
            case PvzConehead:
                return "progs/pvz_conehead.mdl";
        }
        return "progs/pvz_worker.mdl";
    }

    internal static void PvzDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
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
                    ThrowGib(self, inflictor, PvzHeadmodel(self.Variant), self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "pvz/groan4.wav", 1, AttnNorm);
        self.Solid = SolidNot;
        self.Walkframe = 0;
        float r = Random();
        if (r < 0.25f)
            PvzDiea(self);
        else if (r < 0.50f)
            PvzDieb(self);
        else if (r < 0.75f)
            PvzDiec(self);
        else
            PvzDied(self);
    }

    internal static bool CheckPvZombieMelee(Ent self)
    {
        if (self.EnemyRange == RangeMelee)
        {
            self.AttackState = AsMelee;
            return true;
        }
        return false;
    }

    internal static bool CheckPvZombieJump(Ent self)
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

    internal static bool PvZombieCheckAttack(Ent self)
    {
        if (CheckPvZombieMelee(self))
        {
            self.AttackState = AsMelee;
            return true;
        }
        return false;
    }

    internal static void SpawnMonsterPvzombie(Ent self) { MonsterStart(self, true, Monsters.PvZombie); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (actor.Variant == 0 && Random() < 0.2f)
        {
            RandomSelectionInit();
            RandomSelectionAdd(PvzWorker, 1, 1);
            RandomSelectionAdd(PvzDuckie, 0.1f, 1);
            RandomSelectionAdd(PvzBuckethead, 0.25f, 1);
            RandomSelectionAdd(PvzNewspaper, 0.25f, 1);
            RandomSelectionAdd(PvzConehead, 0.25f, 1);
            actor.Variant = RandomSelectionFloat;
        }
        if (actor.Variant != 0 && (actor.MdlBody.Length == 0))
        {
            string mymdl = PvzGetmodel(actor.Variant);
            string headmdl = PvzHeadmodel(actor.Variant);
            Vector3 oldmin = actor.Mins;
            Vector3 oldmax = actor.Maxs;
            SetModel(actor, mymdl);
            SetSize(actor, oldmin, oldmax);
        }
        if (actor.MdlBody != "")
        {
            Vector3 oldmin = actor.Mins;
            Vector3 oldmax = actor.Maxs;
            SetModel(actor, actor.MdlBody);
            SetSize(actor, oldmin, oldmax);
        }
        if (actor.Variant == PvzBalloon)
            actor.Skin = 1;
        else if (actor.Variant == PvzBuckethead)
        {
            actor.Health = 100;
            actor.ResistCells = 0.5f;
            actor.ResistShells = actor.ResistCells;
            actor.ResistRockets = 0.5f;
            actor.ResistNails = actor.ResistRockets;
        }
        else if (actor.Variant != 0)
            actor.Health = 120;
        if (actor.Health == 0)
            actor.Health = 75;
        actor.Gibhealth = -35;
        actor.ThStand = PvzStand;
        actor.ThWalk = PvzWalk;
        actor.ThRun = PvzRun;
        actor.ThPain = PvzPain;
        actor.ThDie = PvzDie;
        actor.ThMelee = PvzAtta1;
        actor.Checkattack = PvZombieCheckAttack;
        actor.Steptype = FsTypeslow;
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
