#nullable disable warnings
// Converted from common/monsters/monster/grunt.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class GruntScript
{
    internal const int AnimArmyStand = 0;
    internal const int AnimArmyDeath = 8;
    internal const int AnimArmyDeathc = 18;
    internal const int AnimArmyLoad = 29;
    internal const int AnimArmyPain = 40;
    internal const int AnimArmyPainb = 46;
    internal const int AnimArmyPainc = 60;
    internal const int AnimArmyRun = 73;
    internal const int AnimArmyShoot = 81;
    internal const int AnimArmyProwl = 90;
    internal const int GruntShotgun = 0;
    internal const int GruntPistol = 1;
    internal const int GruntRocket = 2;

    internal static void ArmyIdlesound(Ent self)
    {
        if (IsQBJMap())
        {
            if (Random() < 0.08f)
            {
                float rs = (Random() * 5);
                if (rs < 1)
                    PlaySound(self, ChVoice, "grunt/soldier_idle_inposition.wav", 1, AttnIdle);
                else if (rs < 2)
                    PlaySound(self, ChVoice, "grunt/soldier_idle_standingby.wav", 1, AttnIdle);
                else if (rs < 3)
                    PlaySound(self, ChVoice, "grunt/soldier_idle_ten2.wav", 1, AttnIdle);
                else if (rs < 4)
                    PlaySound(self, ChVoice, "grunt/soldier_idle_ten4.wav", 1, AttnIdle);
                else
                    PlaySound(self, ChVoice, "grunt/soldier_idle_unithasnocontact.wav", 1, AttnIdle);
            }
        }
        else if (Random() < 0.2f)
            PlaySound(self, ChVoice, "soldier/idle.wav", 1, AttnIdle);
    }

    internal static void ArmyAggrosound(Ent self)
    {
        if (IsQBJMap())
        {
            if (Time > self.ShowHostile && Random() < 0.05f)
            {
                float rs = (Random() * 6);
                if (rs < 1)
                    PlaySound(self, ChVoice, "grunt/soldier_aggro_breakcover.wav", 1, AttnNorm);
                else if (rs < 2)
                    PlaySound(self, ChVoice, "grunt/soldier_aggro_converging.wav", 1, AttnNorm);
                else if (rs < 3)
                    PlaySound(self, ChVoice, "grunt/soldier_aggro_mobile.wav", 1, AttnNorm);
                else if (rs < 4)
                    PlaySound(self, ChVoice, "grunt/soldier_aggro_movingin.wav", 1, AttnNorm);
                else if (rs < 5)
                    PlaySound(self, ChVoice, "grunt/soldier_aggro_outbreak.wav", 1, AttnNorm);
                else
                    PlaySound(self, ChVoice, "grunt/soldier_aggro_stopresisting.wav", 1, AttnNorm);
            }
        }
        else if (Random() < 0.2f)
            PlaySound(self, ChVoice, "soldier/idle.wav", 1, AttnIdle);
    }

    internal static void ArmyStand1(Ent self) { MonsterAnimate(self, AnimArmyStand, 8, ArmyStand1, ArmyStand1); AiStand(self); }

    internal static void ArmyWalk1(Ent self)
    {
        MonsterAnimate(self, AnimArmyProwl, 24, ArmyWalk1, ArmyWalk1);
        float mspeed = 1;
        switch (self.Walkframe + 1)
        {
            case 1:
                MonsterFootstep(self, false);
                ArmyIdlesound(self);
                break;
            case 5:
                mspeed = 2;
                break;
            case 6:
                mspeed = 3;
                break;
            case 7:
            case 8:
                mspeed = 4;
                break;
            case 9:
            case 10:
            case 11:
                mspeed = 2;
                break;
            case 12:
                MonsterFootstep(self, false);
                break;
            case 13:
                mspeed = 0;
                break;
            case 17:
            case 18:
            case 20:
                mspeed = 3;
                break;
            case 21:
                mspeed = 2;
                break;
        }
        AiWalk(self, mspeed);
    }

    internal static void ArmyRun1(Ent self)
    {
        MonsterAnimate(self, AnimArmyRun, 8, ArmyRun1, ArmyRun1);
        float mspeed = 11;
        switch (self.Walkframe + 1)
        {
            case 1:
                ArmyAggrosound(self);
                break;
            case 2:
                mspeed = 15;
                MonsterFootstep(self, false);
                break;
            case 3:
            case 4:
                mspeed = 10;
                break;
            case 5:
                mspeed = 8;
                break;
            case 6:
                mspeed = 15;
                MonsterFootstep(self, false);
                break;
            case 7:
                mspeed = 10;
                break;
            case 8:
                mspeed = 8;
                break;
        }
        AiRun(self, mspeed);
    }

    internal static void ArmyAtk1(Ent self)
    {
        MonsterAnimate(self, AnimArmyShoot, 9, ArmyAtk1, ArmyRun1);
        AiFace(self);
        switch (self.Walkframe + 1)
        {
            case 5:
                ArmyFire(self);
                self.Effects |= EfMuzzleflash;
                break;
        }
    }

    internal static void ArmyPain1(Ent self)
    {
        MonsterAnimate(self, AnimArmyPain, 6, ArmyPain1, ArmyRun1);
        switch (self.Walkframe + 1)
        {
            case 6:
                AiPain(self, 1);
                break;
        }
    }

    internal static void ArmyPainb1(Ent self)
    {
        MonsterAnimate(self, AnimArmyPainb, 14, ArmyPainb1, ArmyRun1);
        switch (self.Walkframe + 1)
        {
            case 2:
                AiPainforward(self, 13);
                break;
            case 3:
                AiPainforward(self, 9);
                break;
            case 11:
                MonsterFootstep(self, false);
                break;
            case 12:
                AiPain(self, 2);
                break;
        }
    }

    internal static void ArmyPainc1(Ent self)
    {
        MonsterAnimate(self, AnimArmyPainc, 13, ArmyPainc1, ArmyRun1);
        switch (self.Walkframe + 1)
        {
            case 2:
                AiPain(self, 1);
                break;
            case 5:
            case 6:
                AiPainforward(self, 1);
                break;
            case 8:
                AiPain(self, 1);
                break;
            case 9:
                AiPainforward(self, 4);
                MonsterFootstep(self, false);
                break;
            case 10:
                AiPainforward(self, 3);
                break;
            case 11:
                AiPainforward(self, 6);
                break;
            case 12:
                AiPainforward(self, 8);
                break;
        }
    }

    internal static void ArmyPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        float r = Random();
        if (r < 0.2f)
        {
            self.PainFinished = Time + 0.6f;
            ArmyPain1(self);
            if (IsQBJMap())
                PlaySound(self, ChVoice, "grunt/soldier_pain1.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "soldier/pain1.wav", 1, AttnNorm);
        }
        else if (r < 0.6f)
        {
            self.PainFinished = Time + 1.1f;
            ArmyPainb1(self);
            if (IsQBJMap())
                PlaySound(self, ChVoice, "grunt/soldier_pain2.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "soldier/pain2.wav", 1, AttnNorm);
        }
        else
        {
            self.PainFinished = Time + 1.1f;
            ArmyPainc1(self);
            if (IsQBJMap())
                PlaySound(self, ChVoice, "grunt/soldier_pain3.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "soldier/pain2.wav", 1, AttnNorm);
        }
    }

    internal static void ArmyFire(Ent self)
    {
        AiFace(self);
        Ent en = self.Enemy;
        Vector3 org = self.Origin;
        if (self.Variant == GruntRocket && !IsPlayer(self))
            org.Z = self.Absmin.Z + self.Size.Z * 0.7f;
        Vector3 dir = AiShotlead(org, (en.Absmin + en.Absmax) * 0.5f, en.Velocity, 900);
        dir = Normalize(dir - org);
        switch (self.Variant)
        {
            default:
            case GruntShotgun:
                if (IsQBJMap())
                    PlaySound(self, ChWeaponSingle, "weapons/shotgn2.wav", 1, AttnNorm);
                else
                    PlaySound(self, ChWeaponSingle, "soldier/sattck1.wav", 1, AttnNorm);
                FireBullets(self, 4, 4, org, dir, V(0.1f, 0.1f, 0), DeathType.Grunt);
                break;
            case GruntRocket:
            {
                PlaySound(self, ChWeaponSingle, "weapons/sgun1.wav", 1, AttnNorm);
                Ent newmis = LaunchSpike(self, org, dir);
                newmis.Noise = "weapons/r_exp3.wav";
                newmis.Dmg = 40;
                SetSize(newmis, Vector3.Zero, Vector3.Zero);
                newmis.Velocity = dir * 900;
                SetTouch(newmis, MissileTouch);
                newmis.Projectiledeathtype = DeathType.Grunt;
                CsqcProjectile(newmis, true, QuakeProjectileId.Rocket, true);
                break;
            }
            case GruntPistol:
            {
                PlaySound(self, ChWeaponSingle, "pistol/pistol_fire.wav", 1, AttnNorm);
                float bulletSpeed = 800 + (Skill * 150);
                MakeVectors(self.Angles);
                Vector3 srcOrigin = org;
                if (!IsPlayer(self))
                    srcOrigin.Z = self.Absmin.Z + self.Size.Z * 0.7f;
                TraceLine(srcOrigin, srcOrigin + v_forward, MoveNormal, self);
                srcOrigin = trace_endpos;
                float shotcount = 1;
                Vector3 spread = V(0.05f, 0.05f, 0);
                for (int j = 0; j < shotcount; j += 1)
                {
                    float varSpeed = Crandom() * 10 + bulletSpeed;
                    Vector3 spreadDir = dir + (Crandom() * spread.X) * v_right + (Crandom() * spread.Y) * v_up;
                    Ent missile = LaunchSpike(self, srcOrigin, spreadDir);
                    missile.Classname = "bullet";
                    missile.Velocity = spreadDir * varSpeed;
                    missile.Projectiledeathtype = DeathType.Grunt;
                    missile.Dmg = 12;
                    CsqcProjectile(missile, true, QuakeProjectileId.Bullet, true);
                }
                break;
            }
        }
    }

    internal static void ArmyDie1(Ent self) { MonsterAnimate(self, AnimArmyDeath, 10, ArmyDie1, CorpseThink); }

    internal static void ArmyCdie1(Ent self)
    {
        MonsterAnimate(self, AnimArmyDeathc, 11, ArmyCdie1, CorpseThink);
        switch (self.Walkframe + 1)
        {
            case 2:
                AiBack(self, 5);
                break;
            case 3:
                AiBack(self, 4);
                break;
            case 4:
                AiBack(self, 13);
                break;
            case 5:
                AiBack(self, 3);
                break;
            case 6:
                AiBack(self, 4);
                break;
        }
    }

    internal static void ArmyDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        switch (self.Variant)
        {
            default:
            case GruntShotgun:
                self.AmmoShells = 5;
                break;
            case GruntRocket:
                self.AmmoRockets = 1;
                break;
            case GruntPistol:
                self.AmmoShells = 4;
                break;
        }
        DropBackpack(self);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                if (self.MdlHead != "")
                    ThrowGib(self, inflictor, self.MdlHead, self.Health);
                else
                    ThrowGib(self, inflictor, "progs/h_guard.mdl", self.Health);
                if (IsQBJMap())
                {
                    ThrowGib(self, inflictor, "progs/gibs/gib_gen_1.mdl", self.Health);
                    ThrowGib(self, inflictor, "progs/gibs/gib_gen_2.mdl", self.Health);
                    if (Random() < 0.5f)
                        ThrowGib(self, inflictor, "progs/gibs/gib_gen_3.mdl", self.Health);
                    else
                        ThrowGib(self, inflictor, "progs/gibs/gib_gen_4.mdl", self.Health);
                    if (Random() < 0.5f)
                        ThrowGib(self, inflictor, "progs/gibs/gib_gen_5.mdl", self.Health);
                    else
                        ThrowGib(self, inflictor, "progs/gibs/gib_gen_6.mdl", self.Health);
                }
                else
                {
                    ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                    ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                    ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                }
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        if (IsQBJMap())
        {
            if (Random() < 0.5f)
                PlaySound(self, ChVoice, "grunt/soldier_death1.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "grunt/soldier_death2.wav", 1, AttnNorm);
        }
        else
            PlaySound(self, ChVoice, "soldier/death1.wav", 1, AttnNorm);
        self.Solid = SolidNot;
        if (Random() < 0.5f)
            ArmyDie1(self);
        else
            ArmyCdie1(self);
    }

    internal static bool SoldierCheckAttack(Ent self)
    {
        Ent targ = self.Enemy;
        if (self.EnemyRange == RangeFar)
            return false;
        if (Time < self.AttackFinished)
            return false;
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        TraceLine(spot1, spot2, MoveNormal, self);
        if (trace_inopen && trace_inwater)
            return false;
        bool drivingCheck = true;
        if (trace_ent != targ && drivingCheck)
            return false;
        float chance = 0;
        if (self.EnemyRange == RangeMelee)
            chance = 0.9f;
        else if (self.EnemyRange == RangeNear)
            chance = 0.4f;
        else if (self.EnemyRange == RangeMid)
            chance = 0.05f;
        if (self.ThMissile is not null && Random() < chance)
        {
            self.StartMissile();
            self.AttackFinished = Time + (1 * Random());
            if (Random() < 0.3f)
                self.Lefty = (self.Lefty == 0 ? 1 : 0);
            return true;
        }
        return false;
    }

    internal static void SpawnMonsterArmy(Ent self)
    {
        if (Substring(World.Model, 0, 9) == "maps/mcj_")
        {
            MonsterStart(self, true, Monsters.Skeleton);
            return;
        }
        MonsterStart(self, true, Monsters.Grunt);
    }

    internal static void SpawnMonsterNailgrunt(Ent self) { MonsterStart(self, true, Monsters.Grunt); }
    internal static void SpawnMonsterRanger(Ent self) { MonsterStart(self, true, Monsters.Grunt); }
    internal static void SpawnMonsterArmyRocket(Ent self) { self.Variant = GruntRocket; MonsterStart(self, true, Monsters.Grunt); }
    internal static void SpawnMonsterArmyPistol(Ent self) { self.Variant = GruntPistol; MonsterStart(self, true, Monsters.Grunt); }
    internal static void SpawnMonsterHeadless(Ent self) { MonsterStart(self, true, Monsters.Grunt); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (IsQBJMap())
        {
            switch (actor.Variant)
            {
                default:
                case GruntShotgun:
                    actor.MdlBody = "progs/soldier_shotgun_qbj.mdl";
                    actor.MdlHead = "progs/gibs/gibhead_grunt_s.mdl";
                    break;
                case GruntRocket:
                    actor.MdlBody = "progs/soldier_rocket_qbj.mdl";
                    actor.MdlHead = "progs/gibs/gibhead_grunt_r.mdl";
                    break;
                case GruntPistol:
                    actor.MdlBody = "progs/soldier_pistol_qbj.mdl";
                    actor.MdlHead = "progs/gibs/gibhead_grunt_p.mdl";
                    break;
            }
        }
        else
            actor.Variant = GruntShotgun;
        if (actor.MdlBody != "")
        {
            Vector3 oldmin = actor.Mins;
            Vector3 oldmax = actor.Maxs;
            SetModel(actor, actor.MdlBody);
            SetSize(actor, oldmin, oldmax);
        }
        actor.Health = 30;
        actor.Gibhealth = -35;
        actor.ThStand = ArmyStand1;
        actor.ThWalk = ArmyWalk1;
        actor.ThRun = ArmyRun1;
        actor.ThMissile = ArmyAtk1;
        actor.ThPain = ArmyPain;
        actor.ThDie = ArmyDie;
        actor.Checkattack = SoldierCheckAttack;
        actor.Steptype = FsTypemedium;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        if (IsQBJMap())
        {
            float rs = (Random() * 3);
            if (rs < 1)
                PlaySound(actor, ChVoice, "grunt/soldier_sight_contact.wav", 1, AttnNorm);
            else if (rs < 2)
                PlaySound(actor, ChVoice, "grunt/soldier_sight_hostile.wav", 1, AttnNorm);
            else
                PlaySound(actor, ChVoice, "grunt/soldier_sight_target.wav", 1, AttnNorm);
            return true;
        }
        PlaySound(actor, ChVoice, "soldier/sight1.wav", 1, AttnNorm);
        return true;
    }
}
