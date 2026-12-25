#nullable disable warnings
// Converted from common/monsters/monster/mace_ogre.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class MaceOgreScript
{
    internal const int AnimHogremacStand = 0;
    internal const int AnimHogremacWalk = 8;
    internal const int AnimHogremacWalkB = 20;
    internal const int AnimHogremacRun = 32;
    internal const int AnimHogremacSwing = 40;
    internal const int AnimHogremacSmash = 54;
    internal const int AnimHogremacTuridle = 68;
    internal const int AnimHogremacShoot = 76;
    internal const int AnimHogremacTurpainA = 84;
    internal const int AnimHogremacPainA = 89;
    internal const int AnimHogremacPainB = 94;
    internal const int AnimHogremacPainC = 107;
    internal const int AnimHogremacTurwake = 124;
    internal const int AnimHogremacTurrel = 128;
    internal const int AnimHogremacDeathA = 132;
    internal const int AnimHogremacDeathB = 142;
    internal const int MonHogremacMetal = 4;

    internal static void HogremacStand1(Ent self)
    {
        SetThink(self, HogremacStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 8)
            self.Walkframe = 0;
        self.Frame = AnimHogremacStand + self.Walkframe;
        AiStand(self);
        if (self.Walkframe == 0 && Random() < 0.2f)
            PlaySound(self, ChVoice, "ogre/ogidle.wav", 1, AttnIdle);
    }

    internal static void HogremacWalkB12(Ent self) { SetAnimofs(self, AnimHogremacWalkB, 12, HogremacWalk1); AiWalk(self, 0); }

    internal static void HogremacWalkB11(Ent self)
    {
        SetAnimofs(self, AnimHogremacWalkB, 11, HogremacWalkB12);
        MonsterFootstep(self, false);
        AiWalk(self, 0);
    }

    internal static void HogremacWalkB10(Ent self) { SetAnimofs(self, AnimHogremacWalkB, 10, HogremacWalkB11); AiWalk(self, 2); }
    internal static void HogremacWalkB9(Ent self) { SetAnimofs(self, AnimHogremacWalkB, 9, HogremacWalkB10); AiWalk(self, 6); }

    internal static void HogremacWalkB8(Ent self)
    {
        SetAnimofs(self, AnimHogremacWalkB, 8, HogremacWalkB9);
        AiWalk(self, 7);
        if (Random() < 0.1f)
            HogremacSound(self, 1);
    }

    internal static void HogremacWalkB7(Ent self) { SetAnimofs(self, AnimHogremacWalkB, 7, HogremacWalkB8); AiWalk(self, 6); }
    internal static void HogremacWalkB6(Ent self) { SetAnimofs(self, AnimHogremacWalkB, 6, HogremacWalkB7); AiWalk(self, 0); }

    internal static void HogremacWalkB5(Ent self)
    {
        SetAnimofs(self, AnimHogremacWalkB, 5, HogremacWalkB6);
        MonsterFootstep(self, false);
        AiWalk(self, 0);
    }

    internal static void HogremacWalkB4(Ent self) { SetAnimofs(self, AnimHogremacWalkB, 4, HogremacWalkB5); AiWalk(self, 4); }

    internal static void HogremacWalkB3(Ent self)
    {
        SetAnimofs(self, AnimHogremacWalkB, 3, HogremacWalkB4);
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "ogre/ogidle.wav", 1, AttnIdle);
        AiWalk(self, 6);
    }

    internal static void HogremacWalkB2(Ent self) { SetAnimofs(self, AnimHogremacWalkB, 2, HogremacWalkB3); AiWalk(self, 6); }
    internal static void HogremacWalkB1(Ent self) { SetAnimofs(self, AnimHogremacWalkB, 1, HogremacWalkB2); AiWalk(self, 4); }

    internal static void HogremacWalk12(Ent self)
    {
        SetAnimofs(self, AnimHogremacWalk, 12, HogremacWalk1);
        MonsterFootstep(self, false);
        if (Random() < 0.05f)
            SetThink(self, HogremacWalkB1);
        AiWalk(self, 4);
    }

    internal static void HogremacWalk11(Ent self) { SetAnimofs(self, AnimHogremacWalk, 11, HogremacWalk12); AiWalk(self, 3); }
    internal static void HogremacWalk10(Ent self) { SetAnimofs(self, AnimHogremacWalk, 10, HogremacWalk11); AiWalk(self, 4); }

    internal static void HogremacWalk9(Ent self)
    {
        SetAnimofs(self, AnimHogremacWalk, 9, HogremacWalk10);
        AiWalk(self, 4);
        if (Random() < 0.1f)
            HogremacSound(self, 1);
    }

    internal static void HogremacWalk8(Ent self) { SetAnimofs(self, AnimHogremacWalk, 8, HogremacWalk9); AiWalk(self, 4); }
    internal static void HogremacWalk7(Ent self) { SetAnimofs(self, AnimHogremacWalk, 7, HogremacWalk8); AiWalk(self, 4); }
    internal static void HogremacWalk6(Ent self) { SetAnimofs(self, AnimHogremacWalk, 6, HogremacWalk7); MonsterFootstep(self, false); AiWalk(self, 4); }
    internal static void HogremacWalk5(Ent self) { SetAnimofs(self, AnimHogremacWalk, 5, HogremacWalk6); AiWalk(self, 4); }
    internal static void HogremacWalk4(Ent self) { SetAnimofs(self, AnimHogremacWalk, 4, HogremacWalk5); AiWalk(self, 4); }

    internal static void HogremacWalk3(Ent self)
    {
        SetAnimofs(self, AnimHogremacWalk, 3, HogremacWalk4);
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "ogre/ogidle.wav", 1, AttnIdle);
        AiWalk(self, 4);
    }

    internal static void HogremacWalk2(Ent self) { SetAnimofs(self, AnimHogremacWalk, 2, HogremacWalk3); AiWalk(self, 4); }
    internal static void HogremacWalk1(Ent self) { SetAnimofs(self, AnimHogremacWalk, 1, HogremacWalk2); AiWalk(self, 4); }
    internal static void HogremacRun8(Ent self) { SetAnimofs(self, AnimHogremacRun, 8, HogremacRun1); AiRun(self, 13); }
    internal static void HogremacRun7(Ent self) { SetAnimofs(self, AnimHogremacRun, 7, HogremacRun8); AiRun(self, 18); }
    internal static void HogremacRun6(Ent self) { SetAnimofs(self, AnimHogremacRun, 6, HogremacRun7); MonsterFootstep(self, false); AiRun(self, 16); }
    internal static void HogremacRun5(Ent self) { SetAnimofs(self, AnimHogremacRun, 5, HogremacRun6); AiRun(self, 8); }
    internal static void HogremacRun4(Ent self) { SetAnimofs(self, AnimHogremacRun, 4, HogremacRun5); AiRun(self, 13); }
    internal static void HogremacRun3(Ent self) { SetAnimofs(self, AnimHogremacRun, 3, HogremacRun4); AiRun(self, 13); }
    internal static void HogremacRun2(Ent self) { SetAnimofs(self, AnimHogremacRun, 2, HogremacRun3); MonsterFootstep(self, false); AiRun(self, 13); }

    internal static void HogremacRun1(Ent self)
    {
        SetAnimofs(self, AnimHogremacRun, 1, HogremacRun2);
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "ogre/ogidle.wav", 1, AttnIdle);
        AiRun(self, 8);
    }

    internal static void HogremacSwing14(Ent self) { SetAnimofs(self, AnimHogremacSwing, 14, HogremacRun1); AiFace(self); }
    internal static void HogremacSwing13(Ent self) { SetAnimofs(self, AnimHogremacSwing, 13, HogremacSwing14); AiFace(self); }

    internal static void HogremacSwing12(Ent self)
    {
        SetAnimofs(self, AnimHogremacSwing, 12, HogremacSwing13);
        AiFace(self);
        MonsterFootstep(self, false);
    }

    internal static void HogremacSwing11(Ent self) { SetAnimofs(self, AnimHogremacSwing, 11, HogremacSwing12); AiForward(self, 4); }
    internal static void HogremacSwing10(Ent self) { SetAnimofs(self, AnimHogremacSwing, 10, HogremacSwing11); AiForward(self, 4); }
    internal static void HogremacSwing9(Ent self) { SetAnimofs(self, AnimHogremacSwing, 9, HogremacSwing10); AiForward(self, 4); }
    internal static void HogremacSwing8(Ent self) { SetAnimofs(self, AnimHogremacSwing, 8, HogremacSwing9); AiForward(self, 4); }

    internal static void HogremacSwing7(Ent self)
    {
        SetAnimofs(self, AnimHogremacSwing, 7, HogremacSwing8);
        AiForward(self, 4);
        MonsterFootstep(self, false);
    }

    internal static void HogremacSwing6(Ent self)
    {
        SetAnimofs(self, AnimHogremacSwing, 6, HogremacSwing7);
        AiForward(self, 7);
        if (AiMeleesmash(self, DeathType.MaceOgre, 120, 20))
            PlaySound(self, ChWeaponSingle, "gibs/gibheavy1.wav", 1, AttnNorm);
    }

    internal static void HogremacSwing5(Ent self) { SetAnimofs(self, AnimHogremacSwing, 5, HogremacSwing6); AiCharge(self, 7); }
    internal static void HogremacSwing4(Ent self) { SetAnimofs(self, AnimHogremacSwing, 4, HogremacSwing5); AiCharge(self, 6); }
    internal static void HogremacSwing3(Ent self) { SetAnimofs(self, AnimHogremacSwing, 3, HogremacSwing4); AiCharge(self, 6); }
    internal static void HogremacSwing2(Ent self) { SetAnimofs(self, AnimHogremacSwing, 2, HogremacSwing3); AiCharge(self, 10); HogremacSound(self, 4); }
    internal static void HogremacSwing1(Ent self) { SetAnimofs(self, AnimHogremacSwing, 1, HogremacSwing2); AiCharge(self, 10); }
    internal static void HogremacSmash14(Ent self) { SetAnimofs(self, AnimHogremacSmash, 14, HogremacRun1); AiFace(self); }
    internal static void HogremacSmash13(Ent self) { SetAnimofs(self, AnimHogremacSmash, 13, HogremacSmash14); AiFace(self); }
    internal static void HogremacSmash12(Ent self) { SetAnimofs(self, AnimHogremacSmash, 12, HogremacSmash13); }
    internal static void HogremacSmash11(Ent self) { SetAnimofs(self, AnimHogremacSmash, 11, HogremacSmash12); }

    internal static void HogremacSmash10(Ent self)
    {
        SetAnimofs(self, AnimHogremacSmash, 10, HogremacSmash11);
        AiFace(self);
        if (AiMeleesmash(self, DeathType.MaceOgre, 120, 30))
            PlaySound(self, ChWeaponSingle, "gibs/gibheavy1.wav", 1, AttnNorm);
        MakeVectors(self.Angles);
        Vector3 ang = self.Origin + (v_forward * 56) + (-v_up * 22);
        ParticleExplode(ang, 24, 0.5f, ParticleBurstFire, ParticleBurstShockwave);
        PlaySound(self, ChWeaponSingle, "ogre/ham_hit.wav", 1, AttnIdle);
    }

    internal static void HogremacSmash9(Ent self) { SetAnimofs(self, AnimHogremacSmash, 9, HogremacSmash10); AiFace(self); }
    internal static void HogremacSmash8(Ent self) { SetAnimofs(self, AnimHogremacSmash, 8, HogremacSmash9); AiFace(self); MonsterFootstep(self, false); }
    internal static void HogremacSmash7(Ent self) { SetAnimofs(self, AnimHogremacSmash, 7, HogremacSmash8); AiCharge(self, 5); }
    internal static void HogremacSmash6(Ent self) { SetAnimofs(self, AnimHogremacSmash, 6, HogremacSmash7); AiCharge(self, 5); }
    internal static void HogremacSmash5(Ent self) { SetAnimofs(self, AnimHogremacSmash, 5, HogremacSmash6); AiCharge(self, 12); }
    internal static void HogremacSmash4(Ent self) { SetAnimofs(self, AnimHogremacSmash, 4, HogremacSmash5); AiCharge(self, 12); }
    internal static void HogremacSmash3(Ent self) { SetAnimofs(self, AnimHogremacSmash, 3, HogremacSmash4); AiCharge(self, 9); }
    internal static void HogremacSmash2(Ent self) { SetAnimofs(self, AnimHogremacSmash, 2, HogremacSmash3); AiCharge(self, 9); HogremacSound(self, 1); }
    internal static void HogremacSmash1(Ent self) { SetAnimofs(self, AnimHogremacSmash, 1, HogremacSmash2); AiCharge(self, 9); }

    internal static void HogremacMelee(Ent self)
    {
        self.PainFinished = Time + 2;
        if (Random() < 0.5f)
            HogremacSmash1(self);
        else
            HogremacSwing1(self);
    }

    internal static void HogremacShoot7(Ent self) { SetAnimofs(self, AnimHogremacShoot, 6, HogremacRun1); AiFace(self); }
    internal static void HogremacShoot6(Ent self) { SetAnimofs(self, AnimHogremacShoot, 5, HogremacShoot7); AiFace(self); }
    internal static void HogremacShoot5(Ent self) { SetAnimofs(self, AnimHogremacShoot, 4, HogremacShoot6); AiFace(self); }

    internal static void HogremacShoot4(Ent self)
    {
        SetAnimofs(self, AnimHogremacShoot, 3, HogremacShoot5);
        AiFace(self);
        OgreScript.OgreFireGrenade(self);
    }

    internal static void HogremacShoot3(Ent self) { SetAnimofs(self, AnimHogremacShoot, 2, HogremacShoot4); AiFace(self); }
    internal static void HogremacShoot2(Ent self) { SetAnimofs(self, AnimHogremacShoot, 2, HogremacShoot3); AiFace(self); }
    internal static void HogremacShoot1(Ent self) { SetAnimofs(self, AnimHogremacShoot, 1, HogremacShoot2); AiFace(self); }
    internal static void HogremacPainA5(Ent self) { SetAnimofs(self, AnimHogremacPainA, 5, HogremacRun1); }
    internal static void HogremacPainA4(Ent self) { SetAnimofs(self, AnimHogremacPainA, 4, HogremacPainA5); }
    internal static void HogremacPainA3(Ent self) { SetAnimofs(self, AnimHogremacPainA, 3, HogremacPainA4); }
    internal static void HogremacPainA2(Ent self) { SetAnimofs(self, AnimHogremacPainA, 2, HogremacPainA3); }
    internal static void HogremacPainA1(Ent self) { SetAnimofs(self, AnimHogremacPainA, 1, HogremacPainA2); }

    internal static void HogremacPainB13(Ent self)
    {
        SetAnimofs(self, AnimHogremacPainB, 13, HogremacRun1);
        MonsterFootstep(self, false);
        AiForward(self, 2);
    }

    internal static void HogremacPainB12(Ent self) { SetAnimofs(self, AnimHogremacPainB, 12, HogremacPainB13); AiForward(self, 2); }
    internal static void HogremacPainB11(Ent self) { SetAnimofs(self, AnimHogremacPainB, 11, HogremacPainB12); AiForward(self, 2); }
    internal static void HogremacPainB10(Ent self) { SetAnimofs(self, AnimHogremacPainB, 10, HogremacPainB11); AiForward(self, 2); }
    internal static void HogremacPainB9(Ent self) { SetAnimofs(self, AnimHogremacPainB, 9, HogremacPainB10); AiForward(self, 2); }
    internal static void HogremacPainB8(Ent self) { SetAnimofs(self, AnimHogremacPainB, 8, HogremacPainB9); AiForward(self, 2); }
    internal static void HogremacPainB7(Ent self) { SetAnimofs(self, AnimHogremacPainB, 7, HogremacPainB8); AiForward(self, 2); }
    internal static void HogremacPainB6(Ent self) { SetAnimofs(self, AnimHogremacPainB, 6, HogremacPainB7); AiForward(self, 2); }
    internal static void HogremacPainB5(Ent self) { SetAnimofs(self, AnimHogremacPainB, 5, HogremacPainB6); }
    internal static void HogremacPainB4(Ent self) { SetAnimofs(self, AnimHogremacPainB, 4, HogremacPainB5); MonsterFootstep(self, false); }
    internal static void HogremacPainB3(Ent self) { SetAnimofs(self, AnimHogremacPainB, 3, HogremacPainB4); }
    internal static void HogremacPainB2(Ent self) { SetAnimofs(self, AnimHogremacPainB, 2, HogremacPainB3); AiPain(self, 5); }
    internal static void HogremacPainB1(Ent self) { SetAnimofs(self, AnimHogremacPainB, 1, HogremacPainB2); AiPain(self, 7); }
    internal static void HogremacPainC17(Ent self) { SetAnimofs(self, AnimHogremacPainC, 17, HogremacRun1); AiForward(self, 4); }
    internal static void HogremacPainC16(Ent self) { SetAnimofs(self, AnimHogremacPainC, 16, HogremacPainC17); AiForward(self, 5); }
    internal static void HogremacPainC15(Ent self) { SetAnimofs(self, AnimHogremacPainC, 15, HogremacPainC16); AiForward(self, 4); }
    internal static void HogremacPainC14(Ent self) { SetAnimofs(self, AnimHogremacPainC, 14, HogremacPainC15); AiForward(self, 4); }

    internal static void HogremacPainC13(Ent self)
    {
        SetAnimofs(self, AnimHogremacPainC, 13, HogremacPainC14);
        MonsterFootstep(self, false);
        AiForward(self, 3);
    }

    internal static void HogremacPainC12(Ent self) { SetAnimofs(self, AnimHogremacPainC, 12, HogremacPainC13); }
    internal static void HogremacPainC11(Ent self) { SetAnimofs(self, AnimHogremacPainC, 11, HogremacPainC12); }
    internal static void HogremacPainC10(Ent self) { SetAnimofs(self, AnimHogremacPainC, 10, HogremacPainC11); MonsterFootstep(self, false); }
    internal static void HogremacPainC9(Ent self) { SetAnimofs(self, AnimHogremacPainC, 9, HogremacPainC10); }
    internal static void HogremacPainC8(Ent self) { SetAnimofs(self, AnimHogremacPainC, 8, HogremacPainC9); }
    internal static void HogremacPainC7(Ent self) { SetAnimofs(self, AnimHogremacPainC, 7, HogremacPainC8); }
    internal static void HogremacPainC6(Ent self) { SetAnimofs(self, AnimHogremacPainC, 6, HogremacPainC7); }
    internal static void HogremacPainC5(Ent self) { SetAnimofs(self, AnimHogremacPainC, 5, HogremacPainC6); HogremacSound(self, 3); }
    internal static void HogremacPainC4(Ent self) { SetAnimofs(self, AnimHogremacPainC, 4, HogremacPainC5); }
    internal static void HogremacPainC3(Ent self) { SetAnimofs(self, AnimHogremacPainC, 3, HogremacPainC4); }
    internal static void HogremacPainC2(Ent self) { SetAnimofs(self, AnimHogremacPainC, 2, HogremacPainC3); AiPain(self, 2); }
    internal static void HogremacPainC1(Ent self) { SetAnimofs(self, AnimHogremacPainC, 1, HogremacPainC2); AiPain(self, 5); }

    internal static void HogremacPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        PlaySound(self, ChVoice, "ogre/ogpain1.wav", 1, AttnNorm);
        float r = Random();
        if (r < 0.33f)
        {
            self.PainFinished = Time + 1;
            HogremacPainA1(self);
        }
        else if (r < 0.66f)
        {
            self.PainFinished = Time + 2;
            SetThink(self, HogremacPainB1);
            self.Nextthink = Time;
        }
        else
        {
            self.PainFinished = Time + 1.7f;
            SetThink(self, HogremacPainC1);
            self.Nextthink = Time;
        }
    }

    internal static void HogremacDieA10(Ent self) { SetAnimofs(self, AnimHogremacDeathA, 10, HogremacDieA10); CorpseThink(self); }
    internal static void HogremacDieA9(Ent self) { SetAnimofs(self, AnimHogremacDeathA, 9, HogremacDieA10); }
    internal static void HogremacDieA8(Ent self) { SetAnimofs(self, AnimHogremacDeathA, 8, HogremacDieA9); HogremacSound(self, 3); }
    internal static void HogremacDieA7(Ent self) { SetAnimofs(self, AnimHogremacDeathA, 7, HogremacDieA8); }
    internal static void HogremacDieA6(Ent self) { SetAnimofs(self, AnimHogremacDeathA, 6, HogremacDieA7); AiForward(self, 1); }
    internal static void HogremacDieA5(Ent self) { SetAnimofs(self, AnimHogremacDeathA, 5, HogremacDieA6); AiForward(self, 1); }
    internal static void HogremacDieA4(Ent self) { SetAnimofs(self, AnimHogremacDeathA, 4, HogremacDieA5); AiForward(self, 1); }
    internal static void HogremacDieA3(Ent self) { SetAnimofs(self, AnimHogremacDeathA, 3, HogremacDieA4); AiForward(self, 3); }
    internal static void HogremacDieA2(Ent self) { SetAnimofs(self, AnimHogremacDeathA, 2, HogremacDieA3); AiForward(self, 14); }
    internal static void HogremacDieA1(Ent self) { SetAnimofs(self, AnimHogremacDeathA, 1, HogremacDieA2); self.Solid = SolidNot; AiForward(self, 14); }
    internal static void HogremacDieB14(Ent self) { SetAnimofs(self, AnimHogremacDeathB, 14, HogremacDieB14); CorpseThink(self); }
    internal static void HogremacDieB13(Ent self) { SetAnimofs(self, AnimHogremacDeathB, 13, HogremacDieB14); }
    internal static void HogremacDieB12(Ent self) { SetAnimofs(self, AnimHogremacDeathB, 12, HogremacDieB13); }
    internal static void HogremacDieB11(Ent self) { SetAnimofs(self, AnimHogremacDeathB, 11, HogremacDieB12); }
    internal static void HogremacDieB10(Ent self) { SetAnimofs(self, AnimHogremacDeathB, 10, HogremacDieB11); }
    internal static void HogremacDieB9(Ent self) { SetAnimofs(self, AnimHogremacDeathB, 9, HogremacDieB10); HogremacSound(self, 3); }
    internal static void HogremacDieB8(Ent self) { SetAnimofs(self, AnimHogremacDeathB, 8, HogremacDieB9); AiBack(self, 1); }
    internal static void HogremacDieB7(Ent self) { SetAnimofs(self, AnimHogremacDeathB, 7, HogremacDieB8); AiBack(self, 1); }
    internal static void HogremacDieB6(Ent self) { SetAnimofs(self, AnimHogremacDeathB, 6, HogremacDieB7); }
    internal static void HogremacDieB5(Ent self) { SetAnimofs(self, AnimHogremacDeathB, 5, HogremacDieB6); }
    internal static void HogremacDieB4(Ent self) { SetAnimofs(self, AnimHogremacDeathB, 4, HogremacDieB5); AiBack(self, 1); }
    internal static void HogremacDieB3(Ent self) { SetAnimofs(self, AnimHogremacDeathB, 3, HogremacDieB4); AiBack(self, 3); }
    internal static void HogremacDieB2(Ent self) { SetAnimofs(self, AnimHogremacDeathB, 2, HogremacDieB3); AiBack(self, 10); }
    internal static void HogremacDieB1(Ent self) { SetAnimofs(self, AnimHogremacDeathB, 1, HogremacDieB2); self.Solid = SolidNot; AiBack(self, 4); }

    internal static void HogremacDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        DropBackpack(self);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/h_hogre.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib_ogfoot1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib_ogfoot2.mdl", self.Health);
                if (Random() < 0.5f)
                    ThrowGib(self, inflictor, "progs/w_ogregl.mdl", self.Health);
                else
                    ThrowGib(self, inflictor, "progs/w_ogremac.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "ogre/ogdth.wav", 1, AttnNorm);
        if (Random() < 0.5f)
            HogremacDieA1(self);
        else
            HogremacDieB1(self);
    }

    internal static void HogremacSound(Ent self, float soundtype)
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

    internal static void SpawnMonsterHogremac(Ent self) { MonsterStart(self, true, Monsters.MaceOgre); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (Random() < 0.2f)
            actor.Spawnflags |= MonHogremacMetal;
        if (actor.Health < 1)
            actor.Health = 200;
        if ((actor.Spawnflags & MonHogremacMetal) != 0)
        {
            actor.Health += 50;
            actor.Skin = 1;
        }
        actor.Gibhealth = -80;
        actor.ThStand = HogremacStand1;
        actor.ThWalk = HogremacWalk1;
        actor.ThRun = HogremacRun1;
        actor.ThDie = HogremacDie;
        actor.ThMelee = HogremacMelee;
        actor.ThMissile = HogremacShoot1;
        actor.ThPain = HogremacPain;
        actor.Checkattack = OgreScript.OgreCheckAttack;
        actor.Steptype = FsTypemedium;
        if (actor.AmmoRockets < 0)
            actor.AmmoRockets = 0;
        else if (actor.AmmoRockets == 0)
            actor.AmmoRockets = 2;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "ogre/ogwake.wav", 1, AttnNorm);
        return true;
    }
}
