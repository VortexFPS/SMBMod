#nullable disable warnings
// Converted from common/monsters/monster/hammer_ogre.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class HammerOgreScript
{
    internal const int AnimHogrehamStand = 0;
    internal const int AnimHogrehamWalk = 8;
    internal const int AnimHogrehamRun = 20;
    internal const int AnimHogrehamSwing = 28;
    internal const int AnimHogrehamSmash = 42;
    internal const int AnimHogrehamSlam = 56;
    internal const int AnimHogrehamTuridle = 73;
    internal const int AnimHogrehamShoot = 81;
    internal const int AnimHogrehamTurpainA = 89;
    internal const int AnimHogrehamPainA = 94;
    internal const int AnimHogrehamPainB = 99;
    internal const int AnimHogrehamPainC = 112;
    internal const int AnimHogrehamTurwake = 129;
    internal const int AnimHogrehamTurrel = 133;
    internal const int AnimHogrehamDeathA = 137;
    internal const int AnimHogrehamDeathB = 147;
    internal const int MonHogreMetal = 4;

    internal static void HogrehamStand1(Ent self)
    {
        SetThink(self, HogrehamStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 8)
            self.Walkframe = 0;
        self.Frame = AnimHogrehamStand + self.Walkframe;
        AiStand(self);
        if (self.Walkframe == 0 && Random() < 0.2f)
            PlaySound(self, ChVoice, "ogre/ogidle.wav", 1, AttnIdle);
    }

    internal static void HogrehamWalk12(Ent self)
    {
        SetAnimofs(self, AnimHogrehamWalk, 12, HogrehamWalk1);
        MonsterFootstep(self, false);
        AiWalk(self, 3);
    }

    internal static void HogrehamWalk11(Ent self) { SetAnimofs(self, AnimHogrehamWalk, 11, HogrehamWalk12); AiWalk(self, 4); }
    internal static void HogrehamWalk10(Ent self) { SetAnimofs(self, AnimHogrehamWalk, 10, HogrehamWalk11); AiWalk(self, 4); }
    internal static void HogrehamWalk9(Ent self) { SetAnimofs(self, AnimHogrehamWalk, 9, HogrehamWalk10); AiWalk(self, 4); }
    internal static void HogrehamWalk8(Ent self) { SetAnimofs(self, AnimHogrehamWalk, 8, HogrehamWalk9); AiWalk(self, 4); }
    internal static void HogrehamWalk7(Ent self) { SetAnimofs(self, AnimHogrehamWalk, 7, HogrehamWalk8); AiWalk(self, 4); }
    internal static void HogrehamWalk6(Ent self) { SetAnimofs(self, AnimHogrehamWalk, 6, HogrehamWalk7); MonsterFootstep(self, false); AiWalk(self, 4); }
    internal static void HogrehamWalk5(Ent self) { SetAnimofs(self, AnimHogrehamWalk, 5, HogrehamWalk6); AiWalk(self, 4); }
    internal static void HogrehamWalk4(Ent self) { SetAnimofs(self, AnimHogrehamWalk, 4, HogrehamWalk5); AiWalk(self, 4); }

    internal static void HogrehamWalk3(Ent self)
    {
        SetAnimofs(self, AnimHogrehamWalk, 3, HogrehamWalk4);
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "ogre/ogidle.wav", 1, AttnIdle);
        AiWalk(self, 4);
    }

    internal static void HogrehamWalk2(Ent self) { SetAnimofs(self, AnimHogrehamWalk, 2, HogrehamWalk3); AiWalk(self, 4); }
    internal static void HogrehamWalk1(Ent self) { SetAnimofs(self, AnimHogrehamWalk, 1, HogrehamWalk2); AiWalk(self, 4); }
    internal static void HogrehamRun8(Ent self) { SetAnimofs(self, AnimHogrehamRun, 8, HogrehamRun1); AiRun(self, 13); }
    internal static void HogrehamRun7(Ent self) { SetAnimofs(self, AnimHogrehamRun, 7, HogrehamRun8); AiRun(self, 18); }
    internal static void HogrehamRun6(Ent self) { SetAnimofs(self, AnimHogrehamRun, 6, HogrehamRun7); MonsterFootstep(self, false); AiRun(self, 16); }
    internal static void HogrehamRun5(Ent self) { SetAnimofs(self, AnimHogrehamRun, 5, HogrehamRun6); AiRun(self, 8); }
    internal static void HogrehamRun4(Ent self) { SetAnimofs(self, AnimHogrehamRun, 4, HogrehamRun5); AiRun(self, 13); }
    internal static void HogrehamRun3(Ent self) { SetAnimofs(self, AnimHogrehamRun, 3, HogrehamRun4); AiRun(self, 13); }
    internal static void HogrehamRun2(Ent self) { SetAnimofs(self, AnimHogrehamRun, 2, HogrehamRun3); MonsterFootstep(self, false); AiRun(self, 13); }

    internal static void HogrehamRun1(Ent self)
    {
        SetAnimofs(self, AnimHogrehamRun, 1, HogrehamRun2);
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "ogre/ogidle.wav", 1, AttnIdle);
        AiRun(self, 8);
    }

    internal static void HogrehamSwing14(Ent self) { SetAnimofs(self, AnimHogrehamSwing, 14, HogrehamRun1); AiFace(self); }
    internal static void HogrehamSwing13(Ent self) { SetAnimofs(self, AnimHogrehamSwing, 13, HogrehamSwing14); AiFace(self); }

    internal static void HogrehamSwing12(Ent self)
    {
        SetAnimofs(self, AnimHogrehamSwing, 12, HogrehamSwing13);
        AiFace(self);
        MonsterFootstep(self, false);
    }

    internal static void HogrehamSwing11(Ent self) { SetAnimofs(self, AnimHogrehamSwing, 11, HogrehamSwing12); AiForward(self, 3); }
    internal static void HogrehamSwing10(Ent self) { SetAnimofs(self, AnimHogrehamSwing, 10, HogrehamSwing11); AiForward(self, 3); }
    internal static void HogrehamSwing9(Ent self) { SetAnimofs(self, AnimHogrehamSwing, 9, HogrehamSwing10); AiForward(self, 3); }
    internal static void HogrehamSwing8(Ent self) { SetAnimofs(self, AnimHogrehamSwing, 8, HogrehamSwing9); AiForward(self, 3); }

    internal static void HogrehamSwing7(Ent self)
    {
        SetAnimofs(self, AnimHogrehamSwing, 7, HogrehamSwing8);
        AiForward(self, 7);
        MonsterFootstep(self, false);
    }

    internal static void HogrehamSwing6(Ent self)
    {
        SetAnimofs(self, AnimHogrehamSwing, 6, HogrehamSwing7);
        AiForward(self, 14);
        if (AiMeleesmash(self, DeathType.HammerOgre, 120, 20))
            PlaySound(self, ChWeaponSingle, "gibs/gibheavy1.wav", 1, AttnNorm);
    }

    internal static void HogrehamSwing5(Ent self) { SetAnimofs(self, AnimHogrehamSwing, 5, HogrehamSwing6); AiCharge(self, 12); }
    internal static void HogrehamSwing4(Ent self) { SetAnimofs(self, AnimHogrehamSwing, 4, HogrehamSwing5); AiCharge(self, 8); }
    internal static void HogrehamSwing3(Ent self) { SetAnimofs(self, AnimHogrehamSwing, 3, HogrehamSwing4); AiCharge(self, 8); }
    internal static void HogrehamSwing2(Ent self) { SetAnimofs(self, AnimHogrehamSwing, 2, HogrehamSwing3); AiCharge(self, 8); HogrehamSound(self, 4); }
    internal static void HogrehamSwing1(Ent self) { SetAnimofs(self, AnimHogrehamSwing, 1, HogrehamSwing2); AiCharge(self, 4); }
    internal static void HogrehamSmash14(Ent self) { SetAnimofs(self, AnimHogrehamSmash, 14, HogrehamRun1); AiFace(self); }
    internal static void HogrehamSmash13(Ent self) { SetAnimofs(self, AnimHogrehamSmash, 13, HogrehamSmash14); AiFace(self); }
    internal static void HogrehamSmash12(Ent self) { SetAnimofs(self, AnimHogrehamSmash, 12, HogrehamSmash13); }
    internal static void HogrehamSmash11(Ent self) { SetAnimofs(self, AnimHogrehamSmash, 11, HogrehamSmash12); }

    internal static void HogrehamSmash10(Ent self)
    {
        SetAnimofs(self, AnimHogrehamSmash, 10, HogrehamSmash11);
        AiFace(self);
        if (AiMeleesmash(self, DeathType.HammerOgre, 120, 30))
            PlaySound(self, ChWeaponSingle, "gibs/gibheavy1.wav", 1, AttnNorm);
        MakeVectors(self.Angles);
        Vector3 ang = self.Origin + (v_forward * 56) + (-v_up * 22);
        ParticleExplode(ang, 24, 0.5f, ParticleBurstFire, ParticleBurstShockwave);
        PlaySound(self, ChWeaponSingle, "ogre/ham_hit.wav", 1, AttnIdle);
    }

    internal static void HogrehamSmash9(Ent self) { SetAnimofs(self, AnimHogrehamSmash, 9, HogrehamSmash10); AiFace(self); }
    internal static void HogrehamSmash8(Ent self) { SetAnimofs(self, AnimHogrehamSmash, 8, HogrehamSmash9); AiFace(self); MonsterFootstep(self, false); }
    internal static void HogrehamSmash7(Ent self) { SetAnimofs(self, AnimHogrehamSmash, 7, HogrehamSmash8); AiFace(self); }
    internal static void HogrehamSmash6(Ent self) { SetAnimofs(self, AnimHogrehamSmash, 6, HogrehamSmash7); AiFace(self); }
    internal static void HogrehamSmash5(Ent self) { SetAnimofs(self, AnimHogrehamSmash, 5, HogrehamSmash6); AiCharge(self, 6); }
    internal static void HogrehamSmash4(Ent self) { SetAnimofs(self, AnimHogrehamSmash, 4, HogrehamSmash5); AiCharge(self, 8); }
    internal static void HogrehamSmash3(Ent self) { SetAnimofs(self, AnimHogrehamSmash, 3, HogrehamSmash4); AiCharge(self, 10); }
    internal static void HogrehamSmash2(Ent self) { SetAnimofs(self, AnimHogrehamSmash, 2, HogrehamSmash3); AiCharge(self, 10); HogrehamSound(self, 4); }
    internal static void HogrehamSmash1(Ent self) { SetAnimofs(self, AnimHogrehamSmash, 1, HogrehamSmash2); AiCharge(self, 10); }

    internal static void HogrehamSlam17(Ent self)
    {
        SetAnimofs(self, AnimHogrehamSlam, 17, HogrehamRun1);
        if (self.Enemy && self.Enemy.Health > 1)
        {
            if (self.ThMissile is not null)
            {
                Ent targ = self.Enemy;
                Vector3 spot1 = self.Origin + self.ViewOfs;
                Vector3 spot2 = targ.Origin + targ.ViewOfs;
                TraceLine(spot1, spot2, 0, self);
                if (trace_inopen && trace_inwater)
                    return;
                bool drivingCheck = true;
                if (trace_ent != targ && drivingCheck)
                    return;
                self.AttackFinished = Time + 1 * Random();
                self.AttackState = AsMissile;
                SetThink(self, static e => e.StartMissile());
            }
        }
    }

    internal static void HogrehamSlam16(Ent self) { SetAnimofs(self, AnimHogrehamSlam, 16, HogrehamSlam17); }
    internal static void HogrehamSlam15(Ent self) { SetAnimofs(self, AnimHogrehamSlam, 15, HogrehamSlam16); }
    internal static void HogrehamSlam14(Ent self) { SetAnimofs(self, AnimHogrehamSlam, 14, HogrehamSlam15); AiChargenoturn(self, 3); }

    internal static void HogrehamSlam13(Ent self)
    {
        SetAnimofs(self, AnimHogrehamSlam, 13, HogrehamSlam14);
        AiChargenoturn(self, 4);
        AiShockwave(self, V(56, 0, -22), 30, 512, 300, 500, DeathType.HammerOgre, "ogre/ham_wave.wav");
    }

    internal static void HogrehamSlam12(Ent self) { SetAnimofs(self, AnimHogrehamSlam, 12, HogrehamSlam13); AiCharge(self, 4); }
    internal static void HogrehamSlam11(Ent self) { SetAnimofs(self, AnimHogrehamSlam, 11, HogrehamSlam12); AiCharge(self, 8); }
    internal static void HogrehamSlam10(Ent self) { SetAnimofs(self, AnimHogrehamSlam, 10, HogrehamSlam11); AiCharge(self, 8); }

    internal static void HogrehamSlam9(Ent self)
    {
        SetAnimofs(self, AnimHogrehamSlam, 9, HogrehamSlam10);
        AiCharge(self, 6);
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "ogre/ogwake.wav", 1, AttnIdle);
        else
            HogrehamSound(self, 4);
    }

    internal static void HogrehamSlam8(Ent self) { SetAnimofs(self, AnimHogrehamSlam, 8, HogrehamSlam9); AiFace(self); }
    internal static void HogrehamSlam7(Ent self) { SetAnimofs(self, AnimHogrehamSlam, 7, HogrehamSlam8); AiFace(self); }
    internal static void HogrehamSlam6(Ent self) { SetAnimofs(self, AnimHogrehamSlam, 6, HogrehamSlam7); AiCharge(self, 3); }
    internal static void HogrehamSlam5(Ent self) { SetAnimofs(self, AnimHogrehamSlam, 5, HogrehamSlam6); AiCharge(self, 3); }
    internal static void HogrehamSlam4(Ent self) { SetAnimofs(self, AnimHogrehamSlam, 4, HogrehamSlam5); AiCharge(self, 2); }
    internal static void HogrehamSlam3(Ent self) { SetAnimofs(self, AnimHogrehamSlam, 3, HogrehamSlam4); AiCharge(self, 2); }
    internal static void HogrehamSlam2(Ent self) { SetAnimofs(self, AnimHogrehamSlam, 2, HogrehamSlam3); AiCharge(self, 2); }
    internal static void HogrehamSlam1(Ent self) { SetAnimofs(self, AnimHogrehamSlam, 1, HogrehamSlam2); AiCharge(self, 2); }

    internal static void HogrehamMelee(Ent self)
    {
        self.PainFinished = Time + 2;
        if ((self.Spawnflags & MonHogreMetal) != 0)
            HogrehamSlam1(self);
        else
        {
            if (Random() < 0.5f)
                HogrehamSmash1(self);
            else
                HogrehamSwing1(self);
        }
    }

    internal static void HogrehamShoot7(Ent self) { SetAnimofs(self, AnimHogrehamShoot, 6, HogrehamRun1); AiFace(self); }
    internal static void HogrehamShoot6(Ent self) { SetAnimofs(self, AnimHogrehamShoot, 5, HogrehamShoot7); AiFace(self); }
    internal static void HogrehamShoot5(Ent self) { SetAnimofs(self, AnimHogrehamShoot, 4, HogrehamShoot6); AiFace(self); }

    internal static void HogrehamShoot4(Ent self)
    {
        SetAnimofs(self, AnimHogrehamShoot, 3, HogrehamShoot5);
        AiFace(self);
        OgreScript.OgreFireGrenade(self);
    }

    internal static void HogrehamShoot3(Ent self) { SetAnimofs(self, AnimHogrehamShoot, 2, HogrehamShoot4); AiFace(self); }
    internal static void HogrehamShoot2(Ent self) { SetAnimofs(self, AnimHogrehamShoot, 2, HogrehamShoot3); AiFace(self); }
    internal static void HogrehamShoot1(Ent self) { SetAnimofs(self, AnimHogrehamShoot, 1, HogrehamShoot2); AiFace(self); }
    internal static void HogrehamPainA1(Ent self) { MonsterAnimate(self, AnimHogrehamPainA, 5, HogrehamPainA1, HogrehamRun1); }

    internal static void HogrehamPainB13(Ent self)
    {
        SetAnimofs(self, AnimHogrehamPainB, 13, HogrehamRun1);
        MonsterFootstep(self, false);
        AiForward(self, 2);
    }

    internal static void HogrehamPainB12(Ent self) { SetAnimofs(self, AnimHogrehamPainB, 12, HogrehamPainB13); AiForward(self, 2); }
    internal static void HogrehamPainB11(Ent self) { SetAnimofs(self, AnimHogrehamPainB, 11, HogrehamPainB12); AiForward(self, 2); }
    internal static void HogrehamPainB10(Ent self) { SetAnimofs(self, AnimHogrehamPainB, 10, HogrehamPainB11); AiForward(self, 2); }
    internal static void HogrehamPainB9(Ent self) { SetAnimofs(self, AnimHogrehamPainB, 9, HogrehamPainB10); AiForward(self, 2); }
    internal static void HogrehamPainB8(Ent self) { SetAnimofs(self, AnimHogrehamPainB, 8, HogrehamPainB9); AiForward(self, 2); }
    internal static void HogrehamPainB7(Ent self) { SetAnimofs(self, AnimHogrehamPainB, 7, HogrehamPainB8); AiForward(self, 2); }
    internal static void HogrehamPainB6(Ent self) { SetAnimofs(self, AnimHogrehamPainB, 6, HogrehamPainB7); AiForward(self, 2); }
    internal static void HogrehamPainB5(Ent self) { SetAnimofs(self, AnimHogrehamPainB, 5, HogrehamPainB6); }
    internal static void HogrehamPainB4(Ent self) { SetAnimofs(self, AnimHogrehamPainB, 4, HogrehamPainB5); MonsterFootstep(self, false); }
    internal static void HogrehamPainB3(Ent self) { SetAnimofs(self, AnimHogrehamPainB, 3, HogrehamPainB4); }
    internal static void HogrehamPainB2(Ent self) { SetAnimofs(self, AnimHogrehamPainB, 2, HogrehamPainB3); AiPain(self, 5); }
    internal static void HogrehamPainB1(Ent self) { SetAnimofs(self, AnimHogrehamPainB, 1, HogrehamPainB2); AiPain(self, 7); }
    internal static void HogrehamPainC17(Ent self) { SetAnimofs(self, AnimHogrehamPainC, 17, HogrehamRun1); AiForward(self, 4); }
    internal static void HogrehamPainC16(Ent self) { SetAnimofs(self, AnimHogrehamPainC, 16, HogrehamPainC17); AiForward(self, 5); }
    internal static void HogrehamPainC15(Ent self) { SetAnimofs(self, AnimHogrehamPainC, 15, HogrehamPainC16); AiForward(self, 4); }
    internal static void HogrehamPainC14(Ent self) { SetAnimofs(self, AnimHogrehamPainC, 14, HogrehamPainC15); AiForward(self, 4); }

    internal static void HogrehamPainC13(Ent self)
    {
        SetAnimofs(self, AnimHogrehamPainC, 13, HogrehamPainC14);
        MonsterFootstep(self, false);
        AiForward(self, 3);
    }

    internal static void HogrehamPainC12(Ent self) { SetAnimofs(self, AnimHogrehamPainC, 12, HogrehamPainC13); }
    internal static void HogrehamPainC11(Ent self) { SetAnimofs(self, AnimHogrehamPainC, 11, HogrehamPainC12); }
    internal static void HogrehamPainC10(Ent self) { SetAnimofs(self, AnimHogrehamPainC, 10, HogrehamPainC11); MonsterFootstep(self, false); }
    internal static void HogrehamPainC9(Ent self) { SetAnimofs(self, AnimHogrehamPainC, 9, HogrehamPainC10); }
    internal static void HogrehamPainC8(Ent self) { SetAnimofs(self, AnimHogrehamPainC, 8, HogrehamPainC9); }
    internal static void HogrehamPainC7(Ent self) { SetAnimofs(self, AnimHogrehamPainC, 7, HogrehamPainC8); }
    internal static void HogrehamPainC6(Ent self) { SetAnimofs(self, AnimHogrehamPainC, 6, HogrehamPainC7); }
    internal static void HogrehamPainC5(Ent self) { SetAnimofs(self, AnimHogrehamPainC, 5, HogrehamPainC6); HogrehamSound(self, 3); }
    internal static void HogrehamPainC4(Ent self) { SetAnimofs(self, AnimHogrehamPainC, 4, HogrehamPainC5); }
    internal static void HogrehamPainC3(Ent self) { SetAnimofs(self, AnimHogrehamPainC, 3, HogrehamPainC4); }
    internal static void HogrehamPainC2(Ent self) { SetAnimofs(self, AnimHogrehamPainC, 2, HogrehamPainC3); AiPain(self, 2); }
    internal static void HogrehamPainC1(Ent self) { SetAnimofs(self, AnimHogrehamPainC, 1, HogrehamPainC2); AiPain(self, 5); }

    internal static void HogrehamPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        PlaySound(self, ChVoice, "ogre/ogpain1.wav", 1, AttnNorm);
        float r = Random();
        if (r < 0.33f)
        {
            self.PainFinished = Time + 1;
            HogrehamPainA1(self);
        }
        else if (r < 0.66f)
        {
            self.PainFinished = Time + 2;
            SetThink(self, HogrehamPainB1);
            self.Nextthink = Time;
        }
        else
        {
            self.PainFinished = Time + 1.7f;
            SetThink(self, HogrehamPainC1);
            self.Nextthink = Time;
        }
    }

    internal static void HogrehamDieA10(Ent self) { SetAnimofs(self, AnimHogrehamDeathA, 10, HogrehamDieA10); CorpseThink(self); }
    internal static void HogrehamDieA9(Ent self) { SetAnimofs(self, AnimHogrehamDeathA, 9, HogrehamDieA10); }
    internal static void HogrehamDieA8(Ent self) { SetAnimofs(self, AnimHogrehamDeathA, 8, HogrehamDieA9); }
    internal static void HogrehamDieA7(Ent self) { SetAnimofs(self, AnimHogrehamDeathA, 7, HogrehamDieA8); HogrehamSound(self, 3); }
    internal static void HogrehamDieA6(Ent self) { SetAnimofs(self, AnimHogrehamDeathA, 6, HogrehamDieA7); AiForward(self, 1); }
    internal static void HogrehamDieA5(Ent self) { SetAnimofs(self, AnimHogrehamDeathA, 5, HogrehamDieA6); AiForward(self, 1); }
    internal static void HogrehamDieA4(Ent self) { SetAnimofs(self, AnimHogrehamDeathA, 4, HogrehamDieA5); AiForward(self, 1); }
    internal static void HogrehamDieA3(Ent self) { SetAnimofs(self, AnimHogrehamDeathA, 3, HogrehamDieA4); AiForward(self, 3); }
    internal static void HogrehamDieA2(Ent self) { SetAnimofs(self, AnimHogrehamDeathA, 2, HogrehamDieA3); AiForward(self, 14); }
    internal static void HogrehamDieA1(Ent self) { SetAnimofs(self, AnimHogrehamDeathA, 1, HogrehamDieA2); self.Solid = SolidNot; AiForward(self, 14); }
    internal static void HogrehamDieB14(Ent self) { SetAnimofs(self, AnimHogrehamDeathB, 14, HogrehamDieB14); CorpseThink(self); }
    internal static void HogrehamDieB13(Ent self) { SetAnimofs(self, AnimHogrehamDeathB, 13, HogrehamDieB14); }
    internal static void HogrehamDieB12(Ent self) { SetAnimofs(self, AnimHogrehamDeathB, 12, HogrehamDieB13); }
    internal static void HogrehamDieB11(Ent self) { SetAnimofs(self, AnimHogrehamDeathB, 11, HogrehamDieB12); }
    internal static void HogrehamDieB10(Ent self) { SetAnimofs(self, AnimHogrehamDeathB, 10, HogrehamDieB11); }
    internal static void HogrehamDieB9(Ent self) { SetAnimofs(self, AnimHogrehamDeathB, 9, HogrehamDieB10); HogrehamSound(self, 3); }
    internal static void HogrehamDieB8(Ent self) { SetAnimofs(self, AnimHogrehamDeathB, 8, HogrehamDieB9); AiBack(self, 1); }
    internal static void HogrehamDieB7(Ent self) { SetAnimofs(self, AnimHogrehamDeathB, 7, HogrehamDieB8); AiBack(self, 1); }
    internal static void HogrehamDieB6(Ent self) { SetAnimofs(self, AnimHogrehamDeathB, 6, HogrehamDieB7); }
    internal static void HogrehamDieB5(Ent self) { SetAnimofs(self, AnimHogrehamDeathB, 5, HogrehamDieB6); }
    internal static void HogrehamDieB4(Ent self) { SetAnimofs(self, AnimHogrehamDeathB, 4, HogrehamDieB5); AiBack(self, 1); }
    internal static void HogrehamDieB3(Ent self) { SetAnimofs(self, AnimHogrehamDeathB, 3, HogrehamDieB4); AiBack(self, 3); }
    internal static void HogrehamDieB2(Ent self) { SetAnimofs(self, AnimHogrehamDeathB, 2, HogrehamDieB3); AiBack(self, 10); }
    internal static void HogrehamDieB1(Ent self) { SetAnimofs(self, AnimHogrehamDeathB, 1, HogrehamDieB2); self.Solid = SolidNot; AiBack(self, 4); }

    internal static void HogrehamDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        if ((self.Spawnflags & MonHogreMetal) != 0)
            InventoryAdd(QuakeWeaponId.Hammer, self, ItemOwned);
        DropBackpack(self);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/h_hogreham.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib_ogfoot1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib_ogfoot2.mdl", self.Health);
                if (Random() < 0.5f)
                    ThrowGib(self, inflictor, "progs/w_ogregl.mdl", self.Health);
                else
                    ThrowGib(self, inflictor, "progs/w_ogreham.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "ogre/ogdth.wav", 1, AttnNorm);
        if (Random() < 0.5f)
            HogrehamDieA1(self);
        else
            HogrehamDieB1(self);
    }

    internal static void HogrehamSound(Ent self, float soundtype)
    {
        switch (soundtype)
        {
            default:
            case 1:
                PlaySound(self, ChVoice, "ogre/ogdrag.wav", 1, AttnIdle);
                break;
            case 2:
                PlaySound(self, ChWeaponSingle, "ogre/ogsawatk.wav", 1, AttnNorm);
                break;
            case 3:
                PlaySound(self, ChWeaponSingle, "gibs/gibwood.wav", 1, AttnNorm);
                break;
            case 4:
                PlaySound(self, ChVoice, "ogre/ham_swipe.wav", 1, AttnIdle);
                break;
        }
    }

    internal static bool OgreHamCheckAttack(Ent self)
    {
        if ((self.Spawnflags & MonHogreMetal) != 0)
        {
            if (VLen(self.Enemy.Origin - self.Origin) <= 250 && CanDamage(self.Enemy, self))
            {
                self.AttackState = AsMelee;
                return true;
            }
        }
        else if (VLen(self.Enemy.Origin - self.Origin) <= 120)
        {
            if (CanDamage(self.Enemy, self))
            {
                self.AttackState = AsMelee;
                return true;
            }
        }
        if (self.EnemyRange == RangeFar)
            return false;
        if (Time < self.AttackFinished)
            return false;
        if (!self.EnemyVisible)
            return false;
        Ent targ = self.Enemy;
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        TraceLine(spot1, spot2, 0, self);
        if (trace_inopen && trace_inwater)
            return false;
        bool drivingCheck = true;
        if (trace_ent != targ && drivingCheck)
            return false;
        self.AttackState = AsMissile;
        self.AttackFinished = Time + 1 * Random();
        return true;
    }

    internal static void SpawnMonsterHogreham(Ent self) { MonsterStart(self, true, Monsters.HammerOgre); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (Random() < 0.2f)
            actor.Spawnflags |= MonHogreMetal;
        if (actor.Health < 1)
            actor.Health = 300;
        if ((actor.Spawnflags & MonHogreMetal) != 0)
        {
            actor.Health += 50;
            actor.Skin = 1;
        }
        actor.Gibhealth = -80;
        actor.ThStand = HogrehamStand1;
        actor.ThWalk = HogrehamWalk1;
        actor.ThRun = HogrehamRun1;
        actor.ThDie = HogrehamDie;
        actor.ThMelee = HogrehamMelee;
        actor.ThMissile = HogrehamShoot1;
        actor.ThPain = HogrehamPain;
        actor.Checkattack = OgreHamCheckAttack;
        actor.Steptype = FsTypeheavy;
        if (actor.AmmoRockets < 0)
            actor.AmmoRockets = 0;
        else if (actor.AmmoRockets == 0)
            actor.AmmoRockets = 4;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "ogre/ogwake.wav", 1, AttnNorm);
        return true;
    }
}
