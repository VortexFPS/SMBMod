#nullable disable warnings
// Converted from common/monsters/monster/legond.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class LegondScript
{
    internal static bool LegondCheckAttack(Ent self)
    {
        if (self.EnemyRange != RangeMelee)
        {
            if (Time < self.AttackFinished)
                return false;
        }
        Ent targ = self.Enemy;
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        TraceLine(spot1, spot2, 0, self);
        if (trace_ent != targ)
            return false;
        if (trace_inopen && trace_inwater)
            return false;
        if (self.EnemyRange == RangeMelee)
        {
            self.StartMelee();
            return true;
        }
        float chance = 0;
        if (self.EnemyRange == RangeFar)
            chance = 0.1f;
        else if (self.EnemyRange == RangeMelee)
        {
            chance = 0.9f;
            self.AttackFinished = 0;
        }
        else if (self.EnemyRange == RangeNear)
        {
            if (self.ThMelee is not null)
                chance = 0.2f;
            else
                chance = 0.4f;
        }
        else if (self.EnemyRange == RangeMid)
            chance = 0.2f;
        float r = Random();
        if (Random() < chance)
        {
            if (r < 0.25f)
                LegondShootb1(self);
            else if (r < 0.5f)
                LegondShoot1(self);
            else if (r < 0.75f)
                LegondCombob1(self);
            else
                LegondLight1(self);
            self.AttackFinished = Time + (2 * Random());
            return true;
        }
        return false;
    }

    internal static void LegondStand1(Ent self)
    {
        SetThink(self, LegondStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 10)
            self.Walkframe = 0;
        self.Frame = 1 + self.Walkframe;
        AiStand(self);
    }

    internal static void LegondWalk12(Ent self) { SetAnim(self, 22, LegondWalk1); AiWalk(self, 15); }
    internal static void LegondWalk11(Ent self) { SetAnim(self, 21, LegondWalk12); AiWalk(self, 17); }
    internal static void LegondWalk10(Ent self) { SetAnim(self, 20, LegondWalk11); AiWalk(self, 16); }
    internal static void LegondWalk9(Ent self) { SetAnim(self, 19, LegondWalk10); AiWalk(self, 13); }
    internal static void LegondWalk8(Ent self) { SetAnim(self, 18, LegondWalk9); AiWalk(self, 15); }
    internal static void LegondWalk7(Ent self) { SetAnim(self, 17, LegondWalk8); AiWalk(self, 13); }
    internal static void LegondWalk6(Ent self) { SetAnim(self, 16, LegondWalk7); AiWalk(self, 14); }
    internal static void LegondWalk5(Ent self) { SetAnim(self, 15, LegondWalk6); AiWalk(self, 16); }
    internal static void LegondWalk4(Ent self) { SetAnim(self, 14, LegondWalk5); AiWalk(self, 15); }
    internal static void LegondWalk3(Ent self) { SetAnim(self, 13, LegondWalk4); AiWalk(self, 13); }
    internal static void LegondWalk2(Ent self) { SetAnim(self, 12, LegondWalk3); AiWalk(self, 14); }

    internal static void LegondWalk1(Ent self)
    {
        SetAnim(self, 11, LegondWalk1);
        float r = Random();
        if (r < 0.3f)
            PlaySound(self, ChanBody, "monsters/legond/lidle.wav", 1, AttnNorm);
        AiWalk(self, 16);
    }

    internal static void LegondRun12(Ent self) { SetAnim(self, 38, LegondRun1); AiRun(self, 23); }
    internal static void LegondRun11(Ent self) { SetAnim(self, 37, LegondRun12); AiRun(self, 15); }
    internal static void LegondRun10(Ent self) { SetAnim(self, 36, LegondRun11); AiRun(self, 19); }
    internal static void LegondRun9(Ent self) { SetAnim(self, 35, LegondRun10); AiRun(self, 18); }
    internal static void LegondRun8(Ent self) { SetAnim(self, 34, LegondRun9); AiRun(self, 17); }
    internal static void LegondRun7(Ent self) { SetAnim(self, 33, LegondRun8); AiRun(self, 16); }
    internal static void LegondRun6(Ent self) { SetAnim(self, 32, LegondRun7); AiRun(self, 15); }
    internal static void LegondRun5(Ent self) { SetAnim(self, 31, LegondRun6); AiRun(self, 17); }
    internal static void LegondRun4(Ent self) { SetAnim(self, 30, LegondRun5); AiRun(self, 18); }
    internal static void LegondRun3(Ent self) { SetAnim(self, 29, LegondRun4); AiRun(self, 16); }
    internal static void LegondRun2(Ent self) { SetAnim(self, 28, LegondRun3); AiRun(self, 17); }

    internal static void LegondRun1(Ent self)
    {
        SetAnim(self, 27, LegondRun2);
        float r = Random();
        if (r < 0.3f)
            PlaySound(self, ChanBody, "monsters/legond/lidle.wav", 1, AttnNorm);
        AiRun(self, 18);
    }

    internal static void LegondMissileTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        float damg = (70 + (Random() * 20));
        if (toucher.Takedamage != 0)
        {
            if (ResistExplosions(toucher))
                damg *= 0.5f;
            TDamage(toucher, self, self.Owner, damg, self.Projectiledeathtype);
            self.Health += damg;
        }
        TRadiusDamage(self, self.Owner, 50, self.Projectiledeathtype, toucher);
        self.Origin = self.Origin - (8 * Normalize(self.Velocity));
        SendEffect(QuakeEffectId.Explosion, self.Origin, Vector3.Zero, 1);
        BecomeExplosion(self);
    }

    internal static void LaunchRocket(Ent self, Vector3 org, Vector3 vec)
    {
        AiFace(self);
        self.AttackFinished = Time + 0.8f;
        Ent newmis = SpawnEntity();
        newmis.Flags = FlProjectile;
        newmis.Owner = self;
        newmis.Projectiledeathtype = DeathType.Legond;
        newmis.Clipgroup = self.Clipgroup;
        SetMovetype(newmis, MovetypeFly);
        newmis.Solid = SolidBbox;
        SetModel(newmis, "progs/missile2.mdl");
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        SetOrigin(newmis, org);
        newmis.Velocity = Normalize(vec) * 500;
        newmis.Angles = VecToAngles(newmis.Velocity);
        newmis.Nextthink = (Time + 5);
        SetThink(newmis, Delete);
        SetTouch(newmis, LegondMissileTouch);
        Push(Lists.Projectiles, newmis);
    }

    internal static void LegondFireRocket(Ent self)
    {
        self.Effects |= EfMuzzleflash;
        MakeVectors(self.Angles);
        Vector3 org = ((((self.Origin + (v_forward * 8)) + (v_right * 12)) + (v_up * 12)) + V(0, 0, 16));
        PlaySound(self, ChanWeapon, "monsters/legond/lshot.wav", 1, AttnNorm);
        LaunchRocket(self, org, ((self.Enemy.Origin - self.Origin) - ((v_up * Random()) * 80)));
    }

    internal static void LegondFireRocketB(Ent self)
    {
        self.Effects |= EfMuzzleflash;
        MakeVectors(self.Angles);
        Vector3 org = ((((self.Origin + (v_forward * 8)) - (v_right * 12)) + (v_up * 12)) + V(0, 0, 16));
        Vector3 org2 = ((((self.Origin + (v_forward * 8)) + (v_right * 12)) + (v_up * 12)) + V(0, 0, 16));
        float r = Random() * 80;
        PlaySound(self, ChanWeapon, "monsters/legond/lshot.wav", 1, AttnNorm);
        LaunchRocket(self, org, ((self.Enemy.Origin - self.Origin) - (v_up * r)));
        PlaySound(self, ChanWeapon, "monsters/legond/lshot.wav", 1, AttnNorm);
        LaunchRocket(self, org2, ((self.Enemy.Origin - self.Origin) - (v_up * r)));
    }

    internal static void LegondShoot12(Ent self) { SetAnim(self, 73, LegondRun1); AiFace(self); }
    internal static void LegondShoot11(Ent self) { SetAnim(self, 72, LegondShoot12); AiFace(self); }
    internal static void LegondShoot10(Ent self) { SetAnim(self, 71, LegondShoot11); AiFace(self); }
    internal static void LegondShoot9(Ent self) { SetAnim(self, 70, LegondShoot10); AiFace(self); }
    internal static void LegondShoot8(Ent self) { SetAnim(self, 69, LegondShoot9); AiFace(self); LegondFireRocket(self); }
    internal static void LegondShoot7(Ent self) { SetAnim(self, 68, LegondShoot8); AiFace(self); }
    internal static void LegondShoot6(Ent self) { SetAnim(self, 67, LegondShoot7); AiFace(self); }
    internal static void LegondShoot5(Ent self) { SetAnim(self, 66, LegondShoot6); AiFace(self); }
    internal static void LegondShoot4(Ent self) { SetAnim(self, 65, LegondShoot5); AiFace(self); }
    internal static void LegondShoot3(Ent self) { SetAnim(self, 64, LegondShoot4); AiFace(self); }
    internal static void LegondShoot2(Ent self) { SetAnim(self, 63, LegondShoot3); AiFace(self); }
    internal static void LegondShoot1(Ent self) { SetAnim(self, 62, LegondShoot2); AiFace(self); }
    internal static void LegondShootb14(Ent self) { SetAnim(self, 87, LegondRun1); AiFace(self); }
    internal static void LegondShootb13(Ent self) { SetAnim(self, 86, LegondShootb14); AiFace(self); }
    internal static void LegondShootb12(Ent self) { SetAnim(self, 85, LegondShootb13); AiFace(self); }
    internal static void LegondShootb11(Ent self) { SetAnim(self, 84, LegondShootb12); AiFace(self); }
    internal static void LegondShootb10(Ent self) { SetAnim(self, 83, LegondShootb11); AiFace(self); LegondFireRocketB(self); }
    internal static void LegondShootb9(Ent self) { SetAnim(self, 82, LegondShootb10); AiFace(self); }
    internal static void LegondShootb8(Ent self) { SetAnim(self, 81, LegondShootb9); AiFace(self); }
    internal static void LegondShootb7(Ent self) { SetAnim(self, 80, LegondShootb8); AiFace(self); }
    internal static void LegondShootb6(Ent self) { SetAnim(self, 79, LegondShootb7); AiFace(self); }
    internal static void LegondShootb5(Ent self) { SetAnim(self, 78, LegondShootb6); AiFace(self); }
    internal static void LegondShootb4(Ent self) { SetAnim(self, 77, LegondShootb5); AiFace(self); }
    internal static void LegondShootb3(Ent self) { SetAnim(self, 76, LegondShootb4); AiFace(self); }
    internal static void LegondShootb2(Ent self) { SetAnim(self, 75, LegondShootb3); AiFace(self); }
    internal static void LegondShootb1(Ent self) { SetAnim(self, 74, LegondShootb2); AiFace(self); }

    internal static void LegondFireLightning(Ent self)
    {
        float cont = ModQ1bspSuperContentsFromNativeContents(PointContents(self.Origin));
        if (((int)cont & DpcontentsLiquidsmask) != 0)
        {
            TRadiusDamage(self, self, 35 * 10, DeathType.Discharge, World);
            return;
        }
        self.Effects |= EfMuzzleflash;
        AiFace(self);
        FixedMakeVectors(self.Angles);
        PlaySound(self, ChanItem, "monsters/legond/lpull.wav", 1, AttnNorm);
        Vector3 org = self.Origin + V(0, 0, 12);
        org += v_right * 8;
        Vector3 dir = Normalize((self.Enemy.Origin + V(0, 0, 16)) - org);
        TraceLine(org, (self.Origin + (dir * 600)), 1, self);
        SendCSQCLightningBeam(org + V(0, 0, 16), trace_endpos);
        LightningDamage(org, (trace_endpos + (v_forward * 4)), self, 4, DeathType.Legond);
        UnsetOnGround(self);
    }

    internal static void LegondLight13(Ent self) { SetAnim(self, 39, LegondRun1); AiFace(self); }
    internal static void LegondLight12(Ent self) { SetAnim(self, 40, LegondLight13); AiFace(self); }
    internal static void LegondLight11(Ent self) { SetAnim(self, 41, LegondLight12); AiFace(self); }
    internal static void LegondLight10(Ent self) { SetAnim(self, 42, LegondLight11); AiFace(self); }
    internal static void LegondLight9(Ent self) { SetAnim(self, 43, LegondLight10); AiFace(self); }
    internal static void LegondLight8(Ent self) { SetAnim(self, 44, LegondLight9); AiFace(self); }
    internal static void LegondLight7(Ent self) { SetAnim(self, 45, LegondLight8); AiFace(self); LegondFireLightning(self); }
    internal static void LegondLight6(Ent self) { SetAnim(self, 45, LegondLight7); AiFace(self); LegondFireLightning(self); }
    internal static void LegondLight5(Ent self) { SetAnim(self, 45, LegondLight6); AiFace(self); LegondFireLightning(self); }
    internal static void LegondLight4(Ent self) { SetAnim(self, 46, LegondLight5); AiFace(self); }
    internal static void LegondLight3(Ent self) { SetAnim(self, 47, LegondLight4); AiFace(self); }
    internal static void LegondLight2(Ent self) { SetAnim(self, 48, LegondLight3); AiFace(self); }
    internal static void LegondLight1(Ent self) { SetAnim(self, 49, LegondLight2); AiFace(self); }

    internal static void LegondPunch(Ent self)
    {
        if (!self.Enemy)
            return;
        PlaySound(self, ChanBody, "monsters/legond/lswipe.wav", 1, AttnNorm);
        if (VLen(self.Enemy.Origin - self.Origin) > 100)
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        FixedMakeVectors(self.Angles);
        float ldmg = Random() + Random() + Random() * 9;
        PlaySound(self, ChanWeapon, "monsters/legond/legsmak.wav", 1, AttnNorm);
        TDamage(self.Enemy, self, self, ldmg, DeathType.Legond);
        SpawnMeatSpray(self, self.Origin + (v_forward * 16), (Crandom() * 100) * v_right);
        SpawnMeatSpray(self, self.Origin + (v_forward * 16), (Crandom() * 100) * v_right);
        UnsetOnGround(self);
    }

    internal static void LegondPunch11(Ent self) { SetAnim(self, 49, LegondRun1); AiCharge(self, 12); }
    internal static void LegondPunch10(Ent self) { SetAnim(self, 48, LegondPunch11); AiCharge(self, 10); }
    internal static void LegondPunch9(Ent self) { SetAnim(self, 47, LegondPunch10); AiCharge(self, 11); }
    internal static void LegondPunch8(Ent self) { SetAnim(self, 46, LegondPunch9); AiCharge(self, 9); }
    internal static void LegondPunch7(Ent self) { SetAnim(self, 45, LegondPunch8); AiCharge(self, 8); }
    internal static void LegondPunch6(Ent self) { SetAnim(self, 44, LegondPunch7); AiCharge(self, 12); }
    internal static void LegondPunch5(Ent self) { SetAnim(self, 43, LegondPunch6); AiCharge(self, 10); LegondPunch(self); }
    internal static void LegondPunch4(Ent self) { SetAnim(self, 42, LegondPunch5); AiCharge(self, 11); LegondPunch(self); }
    internal static void LegondPunch3(Ent self) { SetAnim(self, 41, LegondPunch4); AiCharge(self, 9); }
    internal static void LegondPunch2(Ent self) { SetAnim(self, 40, LegondPunch3); AiCharge(self, 8); }
    internal static void LegondPunch1(Ent self) { SetAnim(self, 39, LegondPunch2); AiCharge(self, 12); }

    internal static void LegondSoftPunch(Ent self)
    {
        if (!self.Enemy)
            return;
        PlaySound(self, ChanBody, "monsters/legond/lswipe.wav", 1, AttnNorm);
        if (VLen(self.Enemy.Origin - self.Origin) > 100)
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        float ldmg = Random() + Random() + Random() * 3;
        PlaySound(self, ChanWeapon, "monsters/legond/legsmak.wav", 1, AttnNorm);
        TDamage(self.Enemy, self, self, ldmg, DeathType.Legond);
        self.Health = self.Health + ldmg;
        SpawnMeatSpray(self, self.Origin + v_forward * 16, (Crandom() * 100) * v_right);
    }

    internal static void LegondCombo30(Ent self) { SetAnim(self, 39, LegondRun1); AiFace(self); }
    internal static void LegondCombo29(Ent self) { SetAnim(self, 41, LegondCombo30); AiFace(self); }
    internal static void LegondCombo28(Ent self) { SetAnim(self, 43, LegondCombo29); AiFace(self); LegondFireLightning(self); }
    internal static void LegondCombo27(Ent self) { SetAnim(self, 45, LegondCombo28); AiFace(self); LegondFireLightning(self); }
    internal static void LegondCombo26(Ent self) { SetAnim(self, 47, LegondCombo27); AiFace(self); LegondFireLightning(self); }
    internal static void LegondCombo25(Ent self) { SetAnim(self, 49, LegondCombo26); AiFace(self); }
    internal static void LegondCombo24(Ent self) { SetAnim(self, 72, LegondCombo25); AiFace(self); }
    internal static void LegondCombo23(Ent self) { SetAnim(self, 70, LegondCombo24); AiFace(self); }
    internal static void LegondCombo22(Ent self) { SetAnim(self, 68, LegondCombo23); AiFace(self); LegondFireRocket(self); }
    internal static void LegondCombo21(Ent self) { SetAnim(self, 66, LegondCombo22); AiFace(self); }
    internal static void LegondCombo20(Ent self) { SetAnim(self, 64, LegondCombo21); AiFace(self); }
    internal static void LegondCombo19(Ent self) { SetAnim(self, 62, LegondCombo20); AiFace(self); }
    internal static void LegondCombo18(Ent self) { SetAnim(self, 60, LegondCombo19); AiCharge(self, 12); }
    internal static void LegondCombo17(Ent self) { SetAnim(self, 58, LegondCombo18); AiCharge(self, 10); }
    internal static void LegondCombo16(Ent self) { SetAnim(self, 56, LegondCombo17); AiCharge(self, 11); }
    internal static void LegondCombo15(Ent self) { SetAnim(self, 54, LegondCombo16); AiCharge(self, 9); LegondPunch(self); }
    internal static void LegondCombo14(Ent self) { SetAnim(self, 52, LegondCombo15); AiCharge(self, 8); }
    internal static void LegondCombo13(Ent self) { SetAnim(self, 50, LegondCombo14); AiCharge(self, 12); }
    internal static void LegondCombo12(Ent self) { SetAnim(self, 49, LegondCombo13); AiCharge(self, 12); }
    internal static void LegondCombo11(Ent self) { SetAnim(self, 46, LegondCombo12); AiCharge(self, 10); LegondSoftPunch(self); }
    internal static void LegondCombo10(Ent self) { SetAnim(self, 45, LegondCombo11); AiCharge(self, 11); LegondSoftPunch(self); }
    internal static void LegondCombo9(Ent self) { SetAnim(self, 43, LegondCombo10); AiCharge(self, 9); }
    internal static void LegondCombo8(Ent self) { SetAnim(self, 41, LegondCombo9); AiCharge(self, 8); }
    internal static void LegondCombo7(Ent self) { SetAnim(self, 39, LegondCombo8); AiCharge(self, 12); }
    internal static void LegondCombo6(Ent self) { SetAnim(self, 49, LegondCombo7); AiCharge(self, 12); }
    internal static void LegondCombo5(Ent self) { SetAnim(self, 46, LegondCombo6); AiCharge(self, 10); LegondSoftPunch(self); }
    internal static void LegondCombo4(Ent self) { SetAnim(self, 45, LegondCombo5); AiCharge(self, 11); LegondSoftPunch(self); }
    internal static void LegondCombo3(Ent self) { SetAnim(self, 43, LegondCombo4); AiCharge(self, 9); }
    internal static void LegondCombo2(Ent self) { SetAnim(self, 41, LegondCombo3); AiCharge(self, 8); }
    internal static void LegondCombo1(Ent self) { SetAnim(self, 39, LegondCombo2); AiCharge(self, 12); }
    internal static void LegondCombob23(Ent self) { SetAnim(self, 58, LegondRun1); AiCharge(self, 11); }
    internal static void LegondCombob22(Ent self) { SetAnim(self, 57, LegondCombob23); AiCharge(self, 8); LegondPunch(self); }
    internal static void LegondCombob21(Ent self) { SetAnim(self, 56, LegondCombob22); AiCharge(self, 10); }
    internal static void LegondCombob20(Ent self) { SetAnim(self, 57, LegondCombob21); AiCharge(self, 12); }
    internal static void LegondCombob19(Ent self) { SetAnim(self, 58, LegondCombob20); AiCharge(self, 11); }
    internal static void LegondCombob18(Ent self) { SetAnim(self, 56, LegondCombob19); AiCharge(self, 8); LegondSoftPunch(self); }
    internal static void LegondCombob17(Ent self) { SetAnim(self, 54, LegondCombob18); AiCharge(self, 10); }
    internal static void LegondCombob16(Ent self) { SetAnim(self, 52, LegondCombob17); AiCharge(self, 9); }
    internal static void LegondCombob15(Ent self) { SetAnim(self, 50, LegondCombob16); AiCharge(self, 12); }
    internal static void LegondCombob14(Ent self) { SetAnim(self, 39, LegondCombob15); AiFace(self); }
    internal static void LegondCombob13(Ent self) { SetAnim(self, 41, LegondCombob14); AiFace(self); }
    internal static void LegondCombob12(Ent self) { SetAnim(self, 43, LegondCombob13); AiFace(self); LegondFireLightning(self); }
    internal static void LegondCombob11(Ent self) { SetAnim(self, 45, LegondCombob12); AiFace(self); LegondFireLightning(self); }
    internal static void LegondCombob10(Ent self) { SetAnim(self, 47, LegondCombob11); AiFace(self); LegondFireLightning(self); }
    internal static void LegondCombob9(Ent self) { SetAnim(self, 49, LegondCombob10); AiFace(self); }
    internal static void LegondCombob8(Ent self) { SetAnim(self, 87, LegondCombob9); AiFace(self); }
    internal static void LegondCombob7(Ent self) { SetAnim(self, 85, LegondCombob8); AiFace(self); }
    internal static void LegondCombob6(Ent self) { SetAnim(self, 83, LegondCombob7); AiFace(self); LegondFireRocketB(self); }
    internal static void LegondCombob5(Ent self) { SetAnim(self, 82, LegondCombob6); AiFace(self); }
    internal static void LegondCombob4(Ent self) { SetAnim(self, 80, LegondCombob5); AiFace(self); }
    internal static void LegondCombob3(Ent self) { SetAnim(self, 78, LegondCombob4); AiFace(self); }
    internal static void LegondCombob2(Ent self) { SetAnim(self, 76, LegondCombob3); AiFace(self); }
    internal static void LegondCombob1(Ent self) { SetAnim(self, 74, LegondCombob2); AiFace(self); }
    internal static void LegondKick12(Ent self) { SetAnim(self, 61, LegondRun1); AiCharge(self, 12); }
    internal static void LegondKick11(Ent self) { SetAnim(self, 60, LegondKick12); AiCharge(self, 8); }
    internal static void LegondKick10(Ent self) { SetAnim(self, 59, LegondKick11); AiCharge(self, 10); }
    internal static void LegondKick9(Ent self) { SetAnim(self, 58, LegondKick10); AiCharge(self, 11); }
    internal static void LegondKick8(Ent self) { SetAnim(self, 57, LegondKick9); AiCharge(self, 9); LegondPunch(self); }
    internal static void LegondKick7(Ent self) { SetAnim(self, 56, LegondKick8); AiCharge(self, 8); LegondPunch(self); }
    internal static void LegondKick6(Ent self) { SetAnim(self, 55, LegondKick7); AiCharge(self, 12); LegondPunch(self); }
    internal static void LegondKick5(Ent self) { SetAnim(self, 54, LegondKick6); AiCharge(self, 10); }
    internal static void LegondKick4(Ent self) { SetAnim(self, 53, LegondKick5); AiCharge(self, 11); }
    internal static void LegondKick3(Ent self) { SetAnim(self, 52, LegondKick4); AiCharge(self, 9); }
    internal static void LegondKick2(Ent self) { SetAnim(self, 51, LegondKick3); AiCharge(self, 8); }
    internal static void LegondKick1(Ent self) { SetAnim(self, 50, LegondKick2); AiCharge(self, 12); }

    internal static void LegondMelee(Ent self)
    {
        if (Random() < 0.4f)
            LegondPunch1(self);
        else if (Random() > 0.7f)
            LegondKick1(self);
        else
            LegondCombo1(self);
    }

    internal static void LegondDesReturn(Ent self) { self.Cnt = 0; }

    internal static void SpawnLegondTeledes(Ent self)
    {
        self.Solid = SolidBbox;
        SetModel(self, "null");
        SetMovetype(self, MovetypeFly);
        self.Velocity = Vector3.Zero;
        SetSize(self, Vector3.Zero, Vector3.Zero);
        self.Cnt = 1;
        self.Nextthink = Time + (Random() * 20);
        SetThink(self, LegondDesReturn);
    }

    internal static void LegondTeleport(Ent self)
    {
        foreach (Ent it in InRadius(self.Origin, 500))
        {
            if (!(it.Classname == "legond_teledes" && it.Cnt == 0 && (Random() < 0.3f)))
                continue;
            TeTeleport(self.Origin);
            TeTeleport(it.Origin);
            SetOrigin(self, it.Origin);
            float v = Random() * 5;
            string tmpstr = "";
            if (v < 1)
                tmpstr = "misc/r_tele1.wav";
            else if (v < 2)
                tmpstr = "misc/r_tele2.wav";
            else if (v < 3)
                tmpstr = "misc/r_tele3.wav";
            else if (v < 4)
                tmpstr = "misc/r_tele4.wav";
            else
                tmpstr = "misc/r_tele5.wav";
            PlaySound(self, ChanItem, tmpstr, 1, AttnNorm);
            PlaySound(self, ChanAuto, "monsters/legond/legond.wav", 1, AttnNorm);
            it.Cnt = 1;
            it.Nextthink = Time + (Random() * 20);
            SetThink(it, LegondDesReturn);
            break;
        }
    }

    internal static void LegondPain11(Ent self) { SetAnim(self, 88, LegondRun1); LegondTeleport(self); }
    internal static void LegondPain10(Ent self) { SetAnim(self, 89, LegondPain11); AiPainforward(self, 0); }
    internal static void LegondPain9(Ent self) { SetAnim(self, 90, LegondPain10); AiPainforward(self, 5); }
    internal static void LegondPain8(Ent self) { SetAnim(self, 91, LegondPain9); AiPainforward(self, 5); }
    internal static void LegondPain7(Ent self) { SetAnim(self, 92, LegondPain8); AiPainforward(self, 2); }
    internal static void LegondPain6(Ent self) { SetAnim(self, 93, LegondPain7); AiPainforward(self, 4); }
    internal static void LegondPain5(Ent self) { SetAnim(self, 92, LegondPain6); AiPainforward(self, 2); }
    internal static void LegondPain4(Ent self) { SetAnim(self, 91, LegondPain5); }
    internal static void LegondPain3(Ent self) { SetAnim(self, 90, LegondPain4); }
    internal static void LegondPain2(Ent self) { SetAnim(self, 89, LegondPain3); AiPainforward(self, 3); }
    internal static void LegondPain1(Ent self) { SetAnim(self, 88, LegondPain2); AiPainforward(self, 0); }

    internal static void LegondPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.Health <= 0)
            return;
        if (self.PainFinished > Time)
            return;
        if ((Random() * 275) > damage)
            return;
        if (Random() <= 0.5f)
            PlaySound(self, ChanVoice, "monsters/legond/lpain1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChanVoice, "monsters/legond/lpain2.wav", 1, AttnNorm);
        self.PainFinished = Time + 5;
        SetThink(self, LegondPain1);
        self.Nextthink = Time;
    }

    internal static void LegondNextLevel(Ent self)
    {
        if (GameType == GametypeHorde || GameType == GametypeTd || self.Charmed)
            return;
        if ((CoopMode != 2 || World.Model == "maps/aopend.bsp") && self.Target.Length != 0)
            NextLevel();
    }

    internal static void LegondDie24(Ent self) { SetAnim(self, 109, LegondDie24); CorpseThink(self); }
    internal static void LegondDie23(Ent self) { SetAnim(self, 109, LegondDie24); LegondNextLevel(self); }
    internal static void LegondDie22(Ent self) { SetAnim(self, 109, LegondDie23); }
    internal static void LegondDie21(Ent self) { SetAnim(self, 109, LegondDie22); }
    internal static void LegondDie20(Ent self) { SetAnim(self, 109, LegondDie21); }
    internal static void LegondDie19(Ent self) { SetAnim(self, 109, LegondDie20); }
    internal static void LegondDie18(Ent self) { SetAnim(self, 109, LegondDie19); }
    internal static void LegondDie17(Ent self) { SetAnim(self, 109, LegondDie18); }
    internal static void LegondDie16(Ent self) { SetAnim(self, 109, LegondDie17); }
    internal static void LegondDie15(Ent self) { SetAnim(self, 108, LegondDie16); }
    internal static void LegondDie14(Ent self) { SetAnim(self, 107, LegondDie15); }
    internal static void LegondDie13(Ent self) { SetAnim(self, 106, LegondDie14); }
    internal static void LegondDie12(Ent self) { SetAnim(self, 105, LegondDie13); }
    internal static void LegondDie11(Ent self) { SetAnim(self, 104, LegondDie12); }
    internal static void LegondDie10(Ent self) { SetAnim(self, 103, LegondDie11); }
    internal static void LegondDie9(Ent self) { SetAnim(self, 102, LegondDie10); }
    internal static void LegondDie8(Ent self) { SetAnim(self, 101, LegondDie9); }
    internal static void LegondDie7(Ent self) { SetAnim(self, 100, LegondDie8); }
    internal static void LegondDie6(Ent self) { SetAnim(self, 99, LegondDie7); }
    internal static void LegondDie5(Ent self) { SetAnim(self, 98, LegondDie6); PlaySound(self, ChanAuto, "monsters/legond/ldeath.wav", 1, AttnNorm); }
    internal static void LegondDie4(Ent self) { SetAnim(self, 97, LegondDie5); }
    internal static void LegondDie3(Ent self) { SetAnim(self, 96, LegondDie4); }
    internal static void LegondDie2(Ent self) { SetAnim(self, 95, LegondDie3); }

    internal static void LegondDie1(Ent self)
    {
        SetAnim(self, 94, LegondDie2);
        PlaySound(self, ChanAuto, "monsters/legond/lpain2.wav", 1, AttnNorm);
        self.Solid = SolidNot;
    }

    internal static void LegondDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                goto default;
            default:
                LegondNextLevel(self);
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        LegondDie1(self);
    }

    internal static void SpawnMonsterLegond(Ent self) { MonsterStart(self, true, Monsters.Legond); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 2000;
        actor.Gibhealth = -150;
        actor.ThStand = LegondStand1;
        actor.ThWalk = LegondWalk1;
        actor.ThRun = LegondRun1;
        actor.ThMelee = LegondMelee;
        actor.ThPain = LegondPain;
        actor.ThDie = LegondDie;
        actor.ThMissile = LegondShoot1;
        actor.Checkattack = LegondCheckAttack;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "monsters/legond/legond.wav", 1, AttnNorm);
        return true;
    }
}
