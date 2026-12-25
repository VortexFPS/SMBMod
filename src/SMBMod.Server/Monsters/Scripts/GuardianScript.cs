#nullable disable warnings
// Converted from common/monsters/monster/guardian.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class GuardianScript
{
    internal const int AnimMorphMfstand1 = 0;
    internal const int AnimMorphStart01 = 1;
    internal const int AnimMorphMfrun01 = 32;
    internal const int AnimMorphMfwlk01 = 43;
    internal const int AnimMorphMfata01 = 56;
    internal const int AnimMorphMfatb01 = 65;
    internal const int AnimMorphMfatc01 = 76;
    internal const int AnimMorphMfknck01 = 92;
    internal const int AnimMorphMfpain01 = 104;
    internal const int AnimMorphMfpbin01 = 114;
    internal const int AnimMorphMfdth01 = 121;
    internal const int MorphAztec = 1 << (1);
    internal const int MorphEgypt = 1 << (2);
    internal const int MorphGreek = 1 << (3);

    internal static void MorphStand1(Ent self) { SetAnimofs(self, AnimMorphMfstand1, 1, MorphStand1); AiStand(self); }
    internal static void MorphWalk13(Ent self) { SetAnimofs(self, AnimMorphMfwlk01, 13, MorphWalk1); AiWalk(self, 3); }
    internal static void MorphWalk12(Ent self) { SetAnimofs(self, AnimMorphMfwlk01, 12, MorphWalk13); AiWalk(self, 4); }
    internal static void MorphWalk11(Ent self) { SetAnimofs(self, AnimMorphMfwlk01, 11, MorphWalk12); AiWalk(self, 5); }
    internal static void MorphWalk10(Ent self) { SetAnimofs(self, AnimMorphMfwlk01, 10, MorphWalk11); AiWalk(self, 5); }
    internal static void MorphWalk9(Ent self) { SetAnimofs(self, AnimMorphMfwlk01, 9, MorphWalk10); AiWalk(self, 4); }
    internal static void MorphWalk8(Ent self) { SetAnimofs(self, AnimMorphMfwlk01, 8, MorphWalk9); AiWalk(self, 3); }
    internal static void MorphWalk7(Ent self) { SetAnimofs(self, AnimMorphMfwlk01, 7, MorphWalk8); AiWalk(self, 2); }
    internal static void MorphWalk6(Ent self) { SetAnimofs(self, AnimMorphMfwlk01, 6, MorphWalk7); AiWalk(self, 4); }
    internal static void MorphWalk5(Ent self) { SetAnimofs(self, AnimMorphMfwlk01, 5, MorphWalk6); AiWalk(self, 5); }
    internal static void MorphWalk4(Ent self) { SetAnimofs(self, AnimMorphMfwlk01, 4, MorphWalk5); AiWalk(self, 5); }
    internal static void MorphWalk3(Ent self) { SetAnimofs(self, AnimMorphMfwlk01, 3, MorphWalk4); AiWalk(self, 4); }
    internal static void MorphWalk2(Ent self) { SetAnimofs(self, AnimMorphMfwlk01, 2, MorphWalk3); AiWalk(self, 2); }
    internal static void MorphWalk1(Ent self) { SetAnimofs(self, AnimMorphMfwlk01, 1, MorphWalk2); AiWalk(self, 3); }
    internal static void MorphRun11(Ent self) { SetAnimofs(self, AnimMorphMfrun01, 11, MorphRun1); AiRun(self, 11); }
    internal static void MorphRun10(Ent self) { SetAnimofs(self, AnimMorphMfrun01, 10, MorphRun11); AiRun(self, 15); }
    internal static void MorphRun9(Ent self) { SetAnimofs(self, AnimMorphMfrun01, 9, MorphRun10); AiRun(self, 19); }
    internal static void MorphRun8(Ent self) { SetAnimofs(self, AnimMorphMfrun01, 8, MorphRun9); AiRun(self, 15); }
    internal static void MorphRun7(Ent self) { SetAnimofs(self, AnimMorphMfrun01, 7, MorphRun8); AiRun(self, 11); }
    internal static void MorphRun6(Ent self) { SetAnimofs(self, AnimMorphMfrun01, 6, MorphRun7); AiRun(self, 7); }
    internal static void MorphRun5(Ent self) { SetAnimofs(self, AnimMorphMfrun01, 5, MorphRun6); AiRun(self, 11); }
    internal static void MorphRun4(Ent self) { SetAnimofs(self, AnimMorphMfrun01, 4, MorphRun5); AiRun(self, 16); }
    internal static void MorphRun3(Ent self) { SetAnimofs(self, AnimMorphMfrun01, 3, MorphRun4); AiRun(self, 16); }
    internal static void MorphRun2(Ent self) { SetAnimofs(self, AnimMorphMfrun01, 2, MorphRun3); AiRun(self, 11); }

    internal static void MorphRun1(Ent self)
    {
        SetAnimofs(self, AnimMorphMfrun01, 1, MorphRun2);
        if (self.Skin == 2)
        {
            self.Solid = SolidSlidebox;
            self.Takedamage = DamageAim;
            self.Skin = 0;
        }
        AiRun(self, 7);
    }

    internal static void MorphStab2(Ent self)
    {
        if (!self.Enemy)
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        AiFace(self);
        Vector3 dir = self.Enemy.Origin - self.Origin + self.Enemy.ViewOfs;
        Vector3 dist = dir;
        dir = Normalize(dir);
        MakeVectors(self.Angles);
        if (VLen(dist) <= 90)
        {
            PlaySound(self, ChWeaponSingle, "enforcer/enfstop.wav", 1, AttnStatic);
            float attackDamage = (Random() * 10) + 20;
            TDamage(self.Enemy, self, self, attackDamage, DeathType.Guardian);
            SpawnBlood(self.Enemy.Origin, v_forward * 150, 14, self.Enemy);
        }
        else
        {
            self.Effects |= EfMuzzleflash;
            Vector3 org = self.Origin + v_forward * 80 + v_right * 4 + V(0, 0, 4);
            EnforcerScript.LaunchLaser(self, org, dir);
            if (VLen(dist) > 0)
            {
                EnforcerScript.LaunchLaser(self, org, (dir + v_right * 0.04f));
                EnforcerScript.LaunchLaser(self, org, (dir - v_right * 0.04f));
            }
            else
            {
                EnforcerScript.LaunchLaser(self, org, (dir + v_right * 0.10f));
                EnforcerScript.LaunchLaser(self, org, (dir - v_right * 0.10f));
            }
        }
    }

    internal static void MorphAttack01(Ent self)
    {
        MonsterAnimate(self, AnimMorphMfatb01, 12, MorphAttack01, MorphRun1);
        float myframe = self.Walkframe + 1;
        if (myframe == 7)
            MorphStab2(self);
        else
            AiFace(self);
    }

    internal static void MorphBigattack01(Ent self)
    {
        MonsterAnimate(self, AnimMorphMfatc01, 17, MorphBigattack01, MorphRun1);
        float myframe = self.Walkframe + 1;
        if (myframe == 10)
            MorphStab2(self);
        else
            AiFace(self);
    }

    internal static void MorphSmack(Ent self)
    {
        if (!self.Enemy)
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        AiFace(self);
        if (VLen(self.Enemy.Origin - self.Origin) > 100)
            return;
        float ldmg = (Random() * 10) + 10;
        TDamage(self.Enemy, self, self, ldmg, DeathType.Guardian);
        MakeVectors(self.Angles);
        self.Enemy.Velocity = v_forward * 100 + V(0, 0, 100);
    }

    internal static void MorphKnockback12(Ent self) { SetAnimofs(self, AnimMorphMfknck01, 12, MorphRun1); AiFace(self); }
    internal static void MorphKnockback11(Ent self) { SetAnimofs(self, AnimMorphMfknck01, 11, MorphKnockback12); AiFace(self); }
    internal static void MorphKnockback10(Ent self) { SetAnimofs(self, AnimMorphMfknck01, 10, MorphKnockback11); AiFace(self); }
    internal static void MorphKnockback09(Ent self) { SetAnimofs(self, AnimMorphMfknck01, 9, MorphKnockback10); MorphSmack(self); }
    internal static void MorphKnockback08(Ent self) { SetAnimofs(self, AnimMorphMfknck01, 8, MorphKnockback09); AiFace(self); }
    internal static void MorphKnockback07(Ent self) { SetAnimofs(self, AnimMorphMfknck01, 7, MorphKnockback08); AiFace(self); }
    internal static void MorphKnockback06(Ent self) { SetAnimofs(self, AnimMorphMfknck01, 6, MorphKnockback07); AiFace(self); }
    internal static void MorphKnockback05(Ent self) { SetAnimofs(self, AnimMorphMfknck01, 5, MorphKnockback06); AiFace(self); }
    internal static void MorphKnockback04(Ent self) { SetAnimofs(self, AnimMorphMfknck01, 4, MorphKnockback05); AiFace(self); }
    internal static void MorphKnockback03(Ent self) { SetAnimofs(self, AnimMorphMfknck01, 3, MorphKnockback04); AiFace(self); }
    internal static void MorphKnockback02(Ent self) { SetAnimofs(self, AnimMorphMfknck01, 2, MorphKnockback03); AiFace(self); }
    internal static void MorphKnockback01(Ent self) { SetAnimofs(self, AnimMorphMfknck01, 1, MorphKnockback02); AiFace(self); }

    internal static void MorphAttack(Ent self)
    {
        float attackChoice = Random();
        if (attackChoice < 0.50f)
            MorphBigattack01(self);
        else if (attackChoice < 0.75f)
            MorphAttack01(self);
        else
            MorphKnockback01(self);
    }

    internal static void GuardianLaserTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        if ((self.Spawnflags & SpawnflagSilent) == 0)
            PlaySound(self, ChWeaponSingle, "enforcer/enfstop.wav", 1, AttnStatic);
        Vector3 org = self.Origin - 8 * Normalize(self.Velocity);
        if (toucher.Health != 0)
        {
            SpawnBlood(org, self.Velocity * 0.2f, 15, toucher);
            TDamage(toucher, self, self.Owner, 15, self.Projectiledeathtype);
        }
        else
            TeGunshot(org);
        Delete(self);
    }

    internal static Ent LaunchGuardianLaser(Ent self, Vector3 org, Vector3 vec)
    {
        Vector3 vec2 = Normalize(vec);
        Ent newmis = SpawnEntity("enforcer_laser");
        newmis.Flags = FlProjectile;
        newmis.Owner = self;
        newmis.Realowner = self;
        newmis.Projectiledeathtype = DeathType.Guardian;
        newmis.Clipgroup = self.Clipgroup;
        SetMovetype(newmis, MovetypeFly);
        newmis.Solid = SolidBbox;
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        if (!self.GuardianOwner)
            newmis.Skin = 1;
        SetOrigin(newmis, org);
        newmis.Velocity = vec2 * 600;
        newmis.Angles = VecToAngles(newmis.Velocity);
        newmis.Nextthink = Time + 5;
        SetThink(newmis, Delete);
        SetTouch(newmis, GuardianLaserTouch);
        Push(Lists.Projectiles, newmis);
        CsqcProjectile(newmis, true, QuakeProjectileId.Laser, true);
        return newmis;
    }

    internal static void MorphFire(Ent self)
    {
        AiFace(self);
        self.Effects |= EfMuzzleflash;
        MakeVectors(self.Angles);
        Vector3 org = self.Origin + v_forward * 30 + v_right * 8.5f + V(0, 0, 16);
        Vector3 dir = Normalize(self.Enemy.Origin - self.Origin);
        LaunchGuardianLaser(self, org, dir);
        if (VLen(self.Enemy.Origin - self.Origin) > 400)
        {
            LaunchGuardianLaser(self, org, (dir + v_right * 0.04f));
            LaunchGuardianLaser(self, org, (dir - v_right * 0.04f));
        }
        else
        {
            LaunchGuardianLaser(self, org, (dir + v_right * 0.10f));
            LaunchGuardianLaser(self, org, (dir - v_right * 0.10f));
        }
    }

    internal static void MorphFire9(Ent self) { SetAnimofs(self, AnimMorphMfata01, 9, MorphRun1); AiFace(self); }
    internal static void MorphFire8(Ent self) { SetAnimofs(self, AnimMorphMfata01, 8, MorphFire9); AiFace(self); }
    internal static void MorphFire7(Ent self) { SetAnimofs(self, AnimMorphMfata01, 7, MorphFire8); AiFace(self); }
    internal static void MorphFire6(Ent self) { SetAnimofs(self, AnimMorphMfata01, 6, MorphFire7); AiFace(self); }
    internal static void MorphFire5(Ent self) { SetAnimofs(self, AnimMorphMfata01, 5, MorphFire6); AiFace(self); }
    internal static void MorphFire4(Ent self) { SetAnimofs(self, AnimMorphMfata01, 4, MorphFire5); MorphFire(self); }
    internal static void MorphFire3(Ent self) { SetAnimofs(self, AnimMorphMfata01, 3, MorphFire4); AiFace(self); }
    internal static void MorphFire2(Ent self) { SetAnimofs(self, AnimMorphMfata01, 2, MorphFire3); AiFace(self); }
    internal static void MorphFire1(Ent self) { SetAnimofs(self, AnimMorphMfata01, 1, MorphFire2); AiFace(self); }
    internal static void MorphPainA10(Ent self) { SetAnimofs(self, AnimMorphMfpain01, 10, MorphRun1); MorphTeleport(self); }
    internal static void MorphPainA9(Ent self) { SetAnimofs(self, AnimMorphMfpain01, 9, MorphPainA10); }
    internal static void MorphPainA8(Ent self) { SetAnimofs(self, AnimMorphMfpain01, 8, MorphPainA9); }
    internal static void MorphPainA7(Ent self) { SetAnimofs(self, AnimMorphMfpain01, 7, MorphPainA8); }
    internal static void MorphPainA6(Ent self) { SetAnimofs(self, AnimMorphMfpain01, 6, MorphPainA7); }
    internal static void MorphPainA5(Ent self) { SetAnimofs(self, AnimMorphMfpain01, 5, MorphPainA6); }
    internal static void MorphPainA4(Ent self) { SetAnimofs(self, AnimMorphMfpain01, 4, MorphPainA5); }
    internal static void MorphPainA3(Ent self) { SetAnimofs(self, AnimMorphMfpain01, 3, MorphPainA4); }
    internal static void MorphPainA2(Ent self) { SetAnimofs(self, AnimMorphMfpain01, 2, MorphPainA3); }
    internal static void MorphPainA1(Ent self) { SetAnimofs(self, AnimMorphMfpain01, 1, MorphPainA2); }
    internal static void MorphPainB7(Ent self) { SetAnimofs(self, AnimMorphMfpbin01, 7, MorphRun1); MorphTeleport(self); }
    internal static void MorphPainB6(Ent self) { SetAnimofs(self, AnimMorphMfpbin01, 6, MorphPainB7); }
    internal static void MorphPainB5(Ent self) { SetAnimofs(self, AnimMorphMfpbin01, 5, MorphPainB6); }
    internal static void MorphPainB4(Ent self) { SetAnimofs(self, AnimMorphMfpbin01, 4, MorphPainB5); }
    internal static void MorphPainB3(Ent self) { SetAnimofs(self, AnimMorphMfpbin01, 3, MorphPainB4); }
    internal static void MorphPainB2(Ent self) { SetAnimofs(self, AnimMorphMfpbin01, 2, MorphPainB3); }
    internal static void MorphPainB1(Ent self) { SetAnimofs(self, AnimMorphMfpbin01, 1, MorphPainB2); }

    internal static void MorphPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (Skill >= 2)
        {
            if (Random() > 0.5f)
                MorphTeleport(self);
            return;
        }
        if (Random() > 0.25f)
            return;
        float painChoice = Random();
        self.PainFinished = Time + 2;
        PlaySound(self, ChVoice, "guard/pain1.wav", 1, AttnNorm);
        if (painChoice > 0.6f)
            SetThink(self, MorphPainB1);
        else
            SetThink(self, MorphPainA1);
        self.Nextthink = Time + 0.1f;
    }

    internal static void MorphDie21(Ent self) { SetAnimofs(self, AnimMorphMfdth01, 21, MorphDie21); Delete(self); }
    internal static void MorphDie20(Ent self) { SetAnimofs(self, AnimMorphMfdth01, 20, MorphDie21); }
    internal static void MorphDie19(Ent self) { SetAnimofs(self, AnimMorphMfdth01, 19, MorphDie20); }
    internal static void MorphDie18(Ent self) { SetAnimofs(self, AnimMorphMfdth01, 18, MorphDie19); }
    internal static void MorphDie17(Ent self) { SetAnimofs(self, AnimMorphMfdth01, 17, MorphDie18); }
    internal static void MorphDie16(Ent self) { SetAnimofs(self, AnimMorphMfdth01, 16, MorphDie17); }
    internal static void MorphDie15(Ent self) { SetAnimofs(self, AnimMorphMfdth01, 15, MorphDie16); }
    internal static void MorphDie14(Ent self) { SetAnimofs(self, AnimMorphMfdth01, 14, MorphDie15); }
    internal static void MorphDie13(Ent self) { SetAnimofs(self, AnimMorphMfdth01, 13, MorphDie14); }
    internal static void MorphDie12(Ent self) { SetAnimofs(self, AnimMorphMfdth01, 12, MorphDie13); }
    internal static void MorphDie11(Ent self) { SetAnimofs(self, AnimMorphMfdth01, 11, MorphDie12); }
    internal static void MorphDie10(Ent self) { SetAnimofs(self, AnimMorphMfdth01, 10, MorphDie11); }
    internal static void MorphDie9(Ent self) { SetAnimofs(self, AnimMorphMfdth01, 9, MorphDie10); self.Skin += 1; }
    internal static void MorphDie8(Ent self) { SetAnimofs(self, AnimMorphMfdth01, 8, MorphDie9); }
    internal static void MorphDie7(Ent self) { SetAnimofs(self, AnimMorphMfdth01, 7, MorphDie8); }
    internal static void MorphDie6(Ent self) { SetAnimofs(self, AnimMorphMfdth01, 6, MorphDie7); }
    internal static void MorphDie5(Ent self) { SetAnimofs(self, AnimMorphMfdth01, 5, MorphDie6); }
    internal static void MorphDie4(Ent self) { SetAnimofs(self, AnimMorphMfdth01, 4, MorphDie5); }
    internal static void MorphDie3(Ent self) { SetAnimofs(self, AnimMorphMfdth01, 3, MorphDie4); }
    internal static void MorphDie2(Ent self) { SetAnimofs(self, AnimMorphMfdth01, 2, MorphDie3); }
    internal static void MorphDie1(Ent self) { SetAnimofs(self, AnimMorphMfdth01, 1, MorphDie2); }

    internal static void MorphDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "guard/death.wav", 1, AttnNorm);
                SendEffect(QuakeEffectId.SmokeLarge, self.Origin, Vector3.Zero, 1);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "guard/death.wav", 1, AttnNorm);
        self.Solid = SolidNot;
        SetThink(self, MorphDie1);
        self.Nextthink = Time + 0.1f;
    }

    internal static void MorphWake31(Ent self)
    {
        SetAnimofs(self, AnimMorphStart01, 31, MorphStand1);
        self.Solid = SolidSlidebox;
        self.Takedamage = DamageAim;
        self.Skin -= 1;
        if (self.GuardianOwner)
        {
            SetThink(self, MorphRun1);
            self.Nextthink = Time + 0.1f;
        }
    }

    internal static void MorphWake30(Ent self) { SetAnimofs(self, AnimMorphStart01, 30, MorphWake31); }
    internal static void MorphWake29(Ent self) { SetAnimofs(self, AnimMorphStart01, 29, MorphWake30); }
    internal static void MorphWake28(Ent self) { SetAnimofs(self, AnimMorphStart01, 28, MorphWake29); }
    internal static void MorphWake27(Ent self) { SetAnimofs(self, AnimMorphStart01, 27, MorphWake28); }
    internal static void MorphWake26(Ent self) { SetAnimofs(self, AnimMorphStart01, 26, MorphWake27); }
    internal static void MorphWake25(Ent self) { SetAnimofs(self, AnimMorphStart01, 25, MorphWake26); }
    internal static void MorphWake24(Ent self) { SetAnimofs(self, AnimMorphStart01, 24, MorphWake25); }
    internal static void MorphWake23(Ent self) { SetAnimofs(self, AnimMorphStart01, 23, MorphWake24); }
    internal static void MorphWake22(Ent self) { SetAnimofs(self, AnimMorphStart01, 22, MorphWake23); }
    internal static void MorphWake21(Ent self) { SetAnimofs(self, AnimMorphStart01, 21, MorphWake22); }
    internal static void MorphWake20(Ent self) { SetAnimofs(self, AnimMorphStart01, 20, MorphWake21); }
    internal static void MorphWake18(Ent self) { SetAnimofs(self, AnimMorphStart01, 18, MorphWake20); }
    internal static void MorphWake17(Ent self) { SetAnimofs(self, AnimMorphStart01, 17, MorphWake18); }
    internal static void MorphWake16(Ent self) { SetAnimofs(self, AnimMorphStart01, 16, MorphWake17); }
    internal static void MorphWake15(Ent self) { SetAnimofs(self, AnimMorphStart01, 15, MorphWake16); self.Skin = 1; }
    internal static void MorphWake14(Ent self) { SetAnimofs(self, AnimMorphStart01, 14, MorphWake15); }
    internal static void MorphWake13(Ent self) { SetAnimofs(self, AnimMorphStart01, 13, MorphWake14); }
    internal static void MorphWake12(Ent self) { SetAnimofs(self, AnimMorphStart01, 12, MorphWake13); }
    internal static void MorphWake11(Ent self) { SetAnimofs(self, AnimMorphStart01, 11, MorphWake12); }
    internal static void MorphWake10(Ent self) { SetAnimofs(self, AnimMorphStart01, 10, MorphWake11); }
    internal static void MorphWake9(Ent self) { SetAnimofs(self, AnimMorphStart01, 9, MorphWake10); }
    internal static void MorphWake8(Ent self) { SetAnimofs(self, AnimMorphStart01, 8, MorphWake9); }
    internal static void MorphWake7(Ent self) { SetAnimofs(self, AnimMorphStart01, 7, MorphWake8); }
    internal static void MorphWake6(Ent self) { SetAnimofs(self, AnimMorphStart01, 6, MorphWake7); }
    internal static void MorphWake5(Ent self) { SetAnimofs(self, AnimMorphStart01, 5, MorphWake6); }
    internal static void MorphWake4(Ent self) { SetAnimofs(self, AnimMorphStart01, 4, MorphWake5); }
    internal static void MorphWake3(Ent self) { SetAnimofs(self, AnimMorphStart01, 3, MorphWake4); }
    internal static void MorphWake2(Ent self) { SetAnimofs(self, AnimMorphStart01, 2, MorphWake3); }

    internal static void MorphWake1(Ent self)
    {
        SetAnimofs(self, AnimMorphStart01, 1, MorphWake2);
        PlaySound(self, ChVoice, "guard/see1.wav", 1, AttnNorm);
        if (self.GuardianOwner)
            self.GuardianOwner.ChildrenSpawned += 1;
    }

    internal static void MorphSetup(Ent self)
    {
        self.Solid = SolidSlidebox;
        SetMovetype(self, MovetypeStep);
        self.Takedamage = DamageNo;
        self.Flags |= FlMonster;
        self.IdealYaw = Dot(self.Angles, V(0, 1, 0));
        if (self.YawSpeed == 0)
            self.YawSpeed = 20;
        self.ViewOfs = V(0, 0, 25);
        self.Frame = AnimMorphStart01;
        if (!self.Damagedbycontents)
            Push(Lists.Damagedbycontents, self);
        self.Damagedbycontents = true;
        SetModel(self, self.Mdl);
        SetSize(self, HullMin, HullMax);
        self.ThStand = MorphStand1;
        self.ThWalk = MorphWalk1;
        self.ThRun = MorphRun1;
        self.ThMissile = MorphFire1;
        self.ThMelee = MorphAttack;
        self.ThPain = MorphPain;
        self.ThDie = MorphDie;
        if (self.GuardianOwner)
        {
            self.Effects = EfStardust;
            self.Health = 200;
            self.Spawnflags = self.GuardianOwner.Spawnflags;
        }
        else
        {
            self.Effects |= EfDimlight;
            self.Health = 2000;
        }
        self.Gibhealth = -120;
        self.MaxHealth = self.Health;
        self.Skin = 2;
    }

    internal static void MorphWake(Ent self) { MorphSetup(self); SetThink(self, MorphWake1); self.Nextthink = Time + 0.1f; }

    internal static void MorphTeleport(Ent self)
    {
        if (self.GuardianOwner || (self.Flags & FlClone) != 0)
            return;
        if (self.ChildrenSpawned > (1 + Skill))
            return;
        Ent theDest = OverlordScript.OverlordFindDest3(self);
        if (!theDest)
            return;
        Ent theChild = SpawnEntity("monster_morph");
        theChild.Monsterdef = self.Monsterdef;
        theChild.Flags = FlClone;
        theChild.Mdl = self.Mdl;
        theChild.Angles = theDest.Mangle;
        theChild.GuardianOwner = self;
        theChild.Enemy = self.Enemy;
        theChild.Movetarget = self.Movetarget;
        theChild.Goalentity = self.Goalentity;
        theChild.Mangle = theDest.Mangle;
        MorphSetup(theChild);
        SetOrigin(theChild, theDest.Origin);
        DropToFloorQcDelayedInit(theChild);
        SetThink(theChild, MorphWake1);
        theChild.Nextthink = Time + 0.3f;
    }

    internal static void SpawnMonsterMorph(Ent self) { MonsterStart(self, true, Monsters.Guardian); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if ((actor.Spawnflags & MorphAztec) == 0 && (actor.Spawnflags & MorphEgypt) == 0 && (actor.Spawnflags & MorphGreek) == 0)
        {
            float r = Random();
            if (r > 0.66f)
                actor.Spawnflags |= MorphAztec;
            else if (r > 0.33f)
                actor.Spawnflags |= MorphEgypt;
            else
                actor.Spawnflags |= MorphGreek;
        }
        if ((actor.Spawnflags & MorphAztec) != 0)
            actor.Mdl = "progs/morph_az.mdl";
        else if ((actor.Spawnflags & MorphEgypt) != 0)
            actor.Mdl = "progs/morph_eg.mdl";
        else if ((actor.Spawnflags & MorphGreek) != 0)
            actor.Mdl = "progs/morph_gr.mdl";
        SetModel(actor, "null");
        SetSize(actor, Vector3.Zero, Vector3.Zero);
        MorphWake(actor);
        return true;
    }
}
