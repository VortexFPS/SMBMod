#nullable disable warnings
// Converted from common/monsters/monster/bulletkin.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class BulletkinScript
{
    internal const int AnimBulletkinStand = 0;
    internal const int AnimBulletkinWalk = 7;
    internal const int AnimBulletkinRun = 23;
    internal const int AnimBulletkinAttack = 31;
    internal const int AnimBulletkinDeath = 41;
    internal const int AnimBulletkinFdeath = 55;
    internal const int AnimBulletkinPaina = 66;
    internal const int AnimBulletkinPainb = 70;
    internal const int AnimBulletkinPainc = 75;
    internal const int AnimBulletkinPaind = 83;

    internal static void BulletkinFire(Ent self)
    {
        self.Effects |= EfMuzzleflash;
        PlaySound(self, ChWeaponSingle, "bulletkin/attack.wav", 1, AttnNorm);
        FixedMakeVectors(self.Angles);
        Vector3 org = self.Origin + v_forward * 30 + v_right * 10.5f + V(0, 0, 12);
        Vector3 enemyOrg = (self.Enemy.Absmin + self.Enemy.Absmax) * 0.5f;
        Vector3 dir = Normalize(enemyOrg - org);
        Ent newmis = LaunchSpike(self, org, dir);
        newmis.Projectiledeathtype = DeathType.Bulletkin;
        newmis.Noise = "bulletkin/hit.wav";
        newmis.Dmg = 15;
        CsqcProjectile(newmis, true, QuakeProjectileId.BulletkinShot, true);
    }

    internal static void BulletkinStand1(Ent self)
    {
        SetThink(self, BulletkinStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 7)
            self.Walkframe = 0;
        self.Frame = AnimBulletkinStand + self.Walkframe;
        AiStand(self);
    }

    internal static void BulletkinWalk1(Ent self)
    {
        MonsterAnimate(self, AnimBulletkinWalk, 16, BulletkinWalk1, BulletkinWalk1);
        float mspeed = 2;
        switch (self.Walkframe + 1)
        {
            case 2:
                mspeed = 4;
                MonsterFootstep(self, false);
                break;
            case 3:
                mspeed = 4;
                break;
            case 4:
                mspeed = 3;
                break;
            case 5:
                mspeed = 1;
                break;
            case 6:
                mspeed = 2;
                break;
            case 7:
                mspeed = 2;
                break;
            case 8:
                mspeed = 1;
                break;
            case 9:
                mspeed = 2;
                break;
            case 10:
                mspeed = 4;
                MonsterFootstep(self, false);
                break;
            case 11:
                mspeed = 4;
                break;
            case 12:
                mspeed = 1;
                break;
            case 13:
                mspeed = 2;
                break;
            case 14:
                mspeed = 3;
                break;
            case 15:
                mspeed = 4;
                break;
            case 16:
                mspeed = 2;
                break;
        }
        AiWalk(self, mspeed);
    }

    internal static void BulletkinRun1(Ent self)
    {
        MonsterAnimate(self, AnimBulletkinRun, 8, BulletkinRun1, BulletkinRun1);
        float mspeed = 18;
        switch (self.Walkframe + 1)
        {
            case 2:
                mspeed = 14;
                break;
            case 3:
                mspeed = 7;
                break;
            case 4:
                mspeed = 12;
                MonsterFootstep(self, false);
                break;
            case 5:
                mspeed = 14;
                break;
            case 6:
                mspeed = 14;
                break;
            case 7:
                mspeed = 7;
                MonsterFootstep(self, false);
                break;
            case 8:
                mspeed = 11;
                break;
        }
        AiRun(self, mspeed);
    }

    internal static void BulletkinAtk14(Ent self) { SetAnimofs(self, AnimBulletkinAttack, 10, BulletkinRun1); AiFace(self); }
    internal static void BulletkinAtk13(Ent self) { SetAnimofs(self, AnimBulletkinAttack, 9, BulletkinAtk14); AiFace(self); }
    internal static void BulletkinAtk12(Ent self) { SetAnimofs(self, AnimBulletkinAttack, 8, BulletkinAtk13); AiFace(self); }
    internal static void BulletkinAtk11(Ent self) { SetAnimofs(self, AnimBulletkinAttack, 7, BulletkinAtk12); AiFace(self); }
    internal static void BulletkinAtk10(Ent self) { SetAnimofs(self, AnimBulletkinAttack, 6, BulletkinAtk11); BulletkinFire(self); }
    internal static void BulletkinAtk9(Ent self) { SetAnimofs(self, AnimBulletkinAttack, 5, BulletkinAtk10); AiFace(self); }
    internal static void BulletkinAtk8(Ent self) { SetAnimofs(self, AnimBulletkinAttack, 8, BulletkinAtk9); AiFace(self); }
    internal static void BulletkinAtk7(Ent self) { SetAnimofs(self, AnimBulletkinAttack, 7, BulletkinAtk8); AiFace(self); }
    internal static void BulletkinAtk6(Ent self) { SetAnimofs(self, AnimBulletkinAttack, 6, BulletkinAtk7); BulletkinFire(self); }
    internal static void BulletkinAtk5(Ent self) { SetAnimofs(self, AnimBulletkinAttack, 5, BulletkinAtk6); AiFace(self); }
    internal static void BulletkinAtk4(Ent self) { SetAnimofs(self, AnimBulletkinAttack, 4, BulletkinAtk5); AiFace(self); }
    internal static void BulletkinAtk3(Ent self) { SetAnimofs(self, AnimBulletkinAttack, 3, BulletkinAtk4); AiFace(self); }
    internal static void BulletkinAtk2(Ent self) { SetAnimofs(self, AnimBulletkinAttack, 2, BulletkinAtk3); AiFace(self); MonsterFootstep(self, false); }
    internal static void BulletkinAtk1(Ent self) { SetAnimofs(self, AnimBulletkinAttack, 1, BulletkinAtk2); AiFace(self); }
    internal static void BulletkinPaina1(Ent self) { MonsterAnimate(self, AnimBulletkinPaina, 4, BulletkinPaina1, BulletkinRun1); }
    internal static void BulletkinPainb1(Ent self) { MonsterAnimate(self, AnimBulletkinPainb, 5, BulletkinPainb1, BulletkinRun1); }

    internal static void BulletkinPainc1(Ent self)
    {
        MonsterAnimate(self, AnimBulletkinPainc, 8, BulletkinPainc1, BulletkinRun1);
        switch (self.Walkframe + 1)
        {
            case 2:
                MonsterFootstep(self, false);
                break;
        }
    }

    internal static void BulletkinPaind1(Ent self)
    {
        MonsterAnimate(self, AnimBulletkinPaind, 19, BulletkinPaind1, BulletkinRun1);
        switch (self.Walkframe + 1)
        {
            case 3:
                MonsterFootstep(self, false);
                break;
            case 4:
                AiPainforward(self, 2);
                break;
            case 5:
            case 11:
            case 12:
            case 13:
                AiPainforward(self, 1);
                break;
            case 16:
            case 17:
                AiPain(self, 1);
                break;
        }
    }

    internal static void BulletkinPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        float r = Random();
        if (self.PainFinished > Time)
            return;
        if (r < 0.5f)
            PlaySound(self, ChVoice, "bulletkin/pain1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "bulletkin/pain2.wav", 1, AttnNorm);
        if (r < 0.2f)
        {
            self.PainFinished = Time + 1;
            BulletkinPaina1(self);
        }
        else if (r < 0.4f)
        {
            self.PainFinished = Time + 1;
            BulletkinPainb1(self);
        }
        else if (r < 0.7f)
        {
            self.PainFinished = Time + 1;
            BulletkinPainc1(self);
        }
        else
        {
            self.PainFinished = Time + 2;
            BulletkinPaind1(self);
        }
    }

    internal static void BulletkinDeadtouch(Ent self, Ent toucher)
    {
        if (!CanTouchItem(self, toucher))
            return;
        if (self.AmmoShells != 0 && Qc.GiveAmmo(toucher.Host, QuakeAmmo.Shells, self.AmmoShells))
        {
            PlaySound(toucher, ChTriggerSingle, "weapons/lock4.wav", 1, AttnNorm);
            Delete(self);
        }
    }

    internal static void BulletkinDead(Ent self)
    {
        if (!IsMonster(self))
            return;
        Ent item = SpawnEntity("bulletkin_item");
        item.Flags = FlItem;
        item.Solid = SolidTrigger;
        item.AmmoShells = 20;
        SetMovetype(item, MovetypeToss);
        SetOrigin(item, self.Origin);
        SetModel(item, self.Model);
        SetSize(item, self.Mins, self.Maxs);
        SetTouch(item, BulletkinDeadtouch);
        item.Angles = self.Angles;
        item.Frame = self.Frame;
        CorpseFade(item);
        Delete(self);
    }

    internal static void BulletkinDie1(Ent self)
    {
        MonsterAnimate(self, AnimBulletkinDeath, 14, BulletkinDie1, BulletkinDead);
        switch (self.Walkframe + 1)
        {
            case 4:
                AiForward(self, 14);
                break;
            case 5:
                AiForward(self, 2);
                break;
            case 9:
                AiForward(self, 3);
                break;
            case 10:
            case 11:
            case 12:
                AiForward(self, 5);
                break;
        }
    }

    internal static void BulletkinFdie1(Ent self) { MonsterAnimate(self, AnimBulletkinFdeath, 11, BulletkinFdie1, BulletkinDead); }

    internal static void BulletkinDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
            {
                PlaySound(self, ChVoice, "weapons/resist_rocket.wav", 1, AttnNorm);
                TeTarexplosion(self.Origin);
                Ent gib = ThrowGib(self, inflictor, "progs/bullet_casing.mdl", self.Health);
                gib.Scale = 3;
                gib = ThrowGib(self, inflictor, "progs/bullet_casing.mdl", self.Health);
                gib.Scale = 3;
                gib = ThrowGib(self, inflictor, "progs/bullet_casing.mdl", self.Health);
                gib.Scale = 3;
                gib = ThrowGib(self, inflictor, "progs/bullet_casing.mdl", self.Health);
                gib.Scale = 3;
                goto default;
            }
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        self.Solid = SolidNot;
        PlaySound(self, ChVoice, "bulletkin/death.wav", 1, AttnNorm);
        if (Random() > 0.5f)
            BulletkinDie1(self);
        else
            BulletkinFdie1(self);
    }

    internal static void SpawnMonsterBulletkin(Ent self) { MonsterStart(self, true, Monsters.BulletKin); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 70;
        actor.Gibhealth = -35;
        actor.ThStand = BulletkinStand1;
        actor.ThWalk = BulletkinWalk1;
        actor.ThRun = BulletkinRun1;
        actor.ThPain = BulletkinPain;
        actor.ThDie = BulletkinDie;
        actor.ThMissile = BulletkinAtk1;
        actor.Stepc1 = "bulletkin/step1.wav";
        actor.Stepc2 = "bulletkin/step2.wav";
        actor.Stepc3 = "bulletkin/step3.wav";
        actor.Stepc4 = "bulletkin/step4.wav";
        actor.Stepc5 = "bulletkin/step1.wav";
        actor.Steptype = FsTypecustom;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "bulletkin/sight.wav", 1, AttnNorm);
        return true;
    }
}
