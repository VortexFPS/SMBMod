#nullable disable warnings
// Converted from common/monsters/monster/minotaur.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class MinotaurScript
{
    internal const int AnimMinotaurBwalk = 0;
    internal const int AnimMinotaurCharge = 24;
    internal const int AnimMinotaurDeath = 36;
    internal const int AnimMinotaurGore = 61;
    internal const int AnimMinotaurHowl = 73;
    internal const int AnimMinotaurJump = 109;
    internal const int AnimMinotaurPain = 133;
    internal const int AnimMinotaurShake = 141;
    internal const int AnimMinotaurMagic = 161;
    internal const int AnimMinotaurStand = 203;
    internal const int AnimMinotaurWalk = 227;
    internal const int MinoBlue = 0;
    internal const int MinoGreen = 1;
    internal const int MinoRed = 2;
    internal const int MonMinotaurMinions = 4;

    internal static void MinoStand12(Ent self) { SetAnimofs(self, AnimMinotaurStand, 23, MinoStand1); AiStand(self); }
    internal static void MinoStand11(Ent self) { SetAnimofs(self, AnimMinotaurStand, 21, MinoStand12); AiStand(self); }
    internal static void MinoStand10(Ent self) { SetAnimofs(self, AnimMinotaurStand, 19, MinoStand11); AiStand(self); }
    internal static void MinoStand9(Ent self) { SetAnimofs(self, AnimMinotaurStand, 17, MinoStand10); AiStand(self); }
    internal static void MinoStand8(Ent self) { SetAnimofs(self, AnimMinotaurStand, 15, MinoStand9); AiStand(self); }
    internal static void MinoStand7(Ent self) { SetAnimofs(self, AnimMinotaurStand, 13, MinoStand8); AiStand(self); }
    internal static void MinoStand6(Ent self) { SetAnimofs(self, AnimMinotaurStand, 11, MinoStand7); AiStand(self); }
    internal static void MinoStand5(Ent self) { SetAnimofs(self, AnimMinotaurStand, 9, MinoStand6); AiStand(self); }
    internal static void MinoStand4(Ent self) { SetAnimofs(self, AnimMinotaurStand, 7, MinoStand5); AiStand(self); }
    internal static void MinoStand3(Ent self) { SetAnimofs(self, AnimMinotaurStand, 5, MinoStand4); AiStand(self); }
    internal static void MinoStand2(Ent self) { SetAnimofs(self, AnimMinotaurStand, 3, MinoStand3); AiStand(self); }

    internal static void MinoStand1(Ent self)
    {
        SetAnimofs(self, AnimMinotaurStand, 1, MinoStand2);
        AiStand(self);
        if (Random() > 0.8f)
            PlaySound(self, ChVoice, ((Random() > 0.5f) ? "minotaur/idle1.wav" : "minotaur/idle2.wav"), 1, AttnIdle);
    }

    internal static void MinoWalk12(Ent self) { SetAnimofs(self, AnimMinotaurWalk, 23, MinoWalk1); AiWalk(self, 9); }
    internal static void MinoWalk11(Ent self) { SetAnimofs(self, AnimMinotaurWalk, 21, MinoWalk12); AiWalk(self, 4); }
    internal static void MinoWalk10(Ent self) { SetAnimofs(self, AnimMinotaurWalk, 19, MinoWalk11); AiWalk(self, 10); MonsterFootstep(self, false); }
    internal static void MinoWalk9(Ent self) { SetAnimofs(self, AnimMinotaurWalk, 17, MinoWalk10); AiWalk(self, 9); }
    internal static void MinoWalk8(Ent self) { SetAnimofs(self, AnimMinotaurWalk, 15, MinoWalk9); AiWalk(self, 12); }
    internal static void MinoWalk7(Ent self) { SetAnimofs(self, AnimMinotaurWalk, 13, MinoWalk8); AiWalk(self, 12); }
    internal static void MinoWalk6(Ent self) { SetAnimofs(self, AnimMinotaurWalk, 11, MinoWalk7); AiWalk(self, 9); }
    internal static void MinoWalk5(Ent self) { SetAnimofs(self, AnimMinotaurWalk, 9, MinoWalk6); AiWalk(self, 4); }
    internal static void MinoWalk4(Ent self) { SetAnimofs(self, AnimMinotaurWalk, 7, MinoWalk5); AiWalk(self, 10); MonsterFootstep(self, false); }
    internal static void MinoWalk3(Ent self) { SetAnimofs(self, AnimMinotaurWalk, 5, MinoWalk4); AiWalk(self, 9); }
    internal static void MinoWalk2(Ent self) { SetAnimofs(self, AnimMinotaurWalk, 3, MinoWalk3); AiWalk(self, 12); }

    internal static void MinoWalk1(Ent self)
    {
        SetAnimofs(self, AnimMinotaurWalk, 1, MinoWalk2);
        AiWalk(self, 12);
        if (Random() > 0.8f)
            PlaySound(self, ChVoice, ((Random() > 0.5f) ? "minotaur/idle1.wav" : "minotaur/idle2.wav"), 1, AttnIdle);
    }

    internal static void MinoRage6(Ent self) { SetAnimofs(self, AnimMinotaurCharge, 12, MinoRun); AiRun(self, 26); }
    internal static void MinoRage5(Ent self) { SetAnimofs(self, AnimMinotaurCharge, 10, MinoRage6); AiRun(self, 28); MonsterFootstep(self, false); }
    internal static void MinoRage4(Ent self) { SetAnimofs(self, AnimMinotaurCharge, 8, MinoRage5); AiRun(self, 34); }
    internal static void MinoRage3(Ent self) { SetAnimofs(self, AnimMinotaurCharge, 6, MinoRage4); AiRun(self, 26); }
    internal static void MinoRage2(Ent self) { SetAnimofs(self, AnimMinotaurCharge, 4, MinoRage3); AiRun(self, 28); MonsterFootstep(self, false); }

    internal static void MinoRage1(Ent self)
    {
        SetAnimofs(self, AnimMinotaurCharge, 2, MinoRage2);
        AiRun(self, 34);
        if (Random() > 0.8f)
            PlaySound(self, ChVoice, ((Random() > 0.5f) ? "minotaur/idle1.wav" : "minotaur/idle2.wav"), 1, AttnIdle);
    }

    internal static void MinoRun12(Ent self) { SetAnimofs(self, AnimMinotaurWalk, 23, MinoRun); AiRun(self, 9); }
    internal static void MinoRun11(Ent self) { SetAnimofs(self, AnimMinotaurWalk, 21, MinoRun12); AiRun(self, 4); }
    internal static void MinoRun10(Ent self) { SetAnimofs(self, AnimMinotaurWalk, 19, MinoRun11); AiRun(self, 10); MonsterFootstep(self, false); }
    internal static void MinoRun9(Ent self) { SetAnimofs(self, AnimMinotaurWalk, 17, MinoRun10); AiRun(self, 9); }
    internal static void MinoRun8(Ent self) { SetAnimofs(self, AnimMinotaurWalk, 15, MinoRun9); AiRun(self, 12); }
    internal static void MinoRun7(Ent self) { SetAnimofs(self, AnimMinotaurWalk, 13, MinoRun8); AiRun(self, 12); }
    internal static void MinoRun6(Ent self) { SetAnimofs(self, AnimMinotaurWalk, 11, MinoRun7); AiRun(self, 9); }
    internal static void MinoRun5(Ent self) { SetAnimofs(self, AnimMinotaurWalk, 9, MinoRun6); AiRun(self, 4); }
    internal static void MinoRun4(Ent self) { SetAnimofs(self, AnimMinotaurWalk, 7, MinoRun5); AiRun(self, 10); MonsterFootstep(self, false); }
    internal static void MinoRun3(Ent self) { SetAnimofs(self, AnimMinotaurWalk, 5, MinoRun4); AiRun(self, 9); }
    internal static void MinoRun2(Ent self) { SetAnimofs(self, AnimMinotaurWalk, 3, MinoRun3); AiRun(self, 12); }

    internal static void MinoRun1(Ent self)
    {
        SetAnimofs(self, AnimMinotaurWalk, 1, MinoRun2);
        AiRun(self, 12);
        if (Random() > 0.8f)
            PlaySound(self, ChVoice, ((Random() > 0.5f) ? "minotaur/idle1.wav" : "minotaur/idle2.wav"), 1, AttnIdle);
    }

    internal static void MinoRun(Ent self)
    {
        if (self.AttackRage != 0)
            MinoRage1(self);
        else
            MinoRun1(self);
    }

    internal static void MinoHowl12(Ent self) { SetAnimofs(self, AnimMinotaurHowl, 31, MinoRun); }
    internal static void MinoHowl11(Ent self) { SetAnimofs(self, AnimMinotaurHowl, 29, MinoHowl12); }
    internal static void MinoHowl10(Ent self) { SetAnimofs(self, AnimMinotaurHowl, 27, MinoHowl11); }
    internal static void MinoHowl9(Ent self) { SetAnimofs(self, AnimMinotaurHowl, 25, MinoHowl10); }
    internal static void MinoHowl8(Ent self) { SetAnimofs(self, AnimMinotaurHowl, 23, MinoHowl9); }
    internal static void MinoHowl7(Ent self) { SetAnimofs(self, AnimMinotaurHowl, 21, MinoHowl8); }
    internal static void MinoHowl6(Ent self) { SetAnimofs(self, AnimMinotaurHowl, 19, MinoHowl7); }
    internal static void MinoHowl5(Ent self) { SetAnimofs(self, AnimMinotaurHowl, 9, MinoHowl6); }
    internal static void MinoHowl4(Ent self) { SetAnimofs(self, AnimMinotaurHowl, 7, MinoHowl5); }
    internal static void MinoHowl3(Ent self) { SetAnimofs(self, AnimMinotaurHowl, 5, MinoHowl4); }
    internal static void MinoHowl2(Ent self) { SetAnimofs(self, AnimMinotaurHowl, 3, MinoHowl3); }

    internal static void MinoHowl1(Ent self)
    {
        SetAnimofs(self, AnimMinotaurHowl, 1, MinoHowl2);
        PlaySound(self, ChWeaponSingle, "minotaur/attack1long.wav", 1, AttnNorm);
    }

    internal static void MinoClaw(Ent self, float side)
    {
        if (!self.Enemy)
            return;
        if (self.Health < 1)
            return;
        AiFace(self);
        AiDamagebreakable(self, 50);
        if (self.Enemy.Takedamage == 0 || !AiCheckmelee(self, 100, 64))
            PlaySound(self, ChWeaponSingle, "minotaur/swipe.wav", 1, AttnNorm);
        else
        {
            if (self.Lefty != 0)
                PlaySound(self, ChWeaponSingle, "minotaur/strike1.wav", 1, AttnNorm);
            else
                PlaySound(self, ChWeaponSingle, "minotaur/strike2.wav", 1, AttnNorm);
            self.Lefty = 1 - self.Lefty;
            float ldmg = 12 + 6 * Random();
            if (self.AttackRage != 0)
                ldmg *= 2;
            TDamage(self.Enemy, self, self, ldmg, DeathType.Minotaur);
            FixedMakeVectors(self.Angles);
            SpawnMeatSpray(self, self.Origin + v_forward * 16, side * v_right);
        }
    }

    internal static void MinoSlapL6(Ent self) { SetAnimofs(self, AnimMinotaurBwalk, 5, MinoSlapR1); AiCharge(self, 9); }
    internal static void MinoSlapL5(Ent self) { SetAnimofs(self, AnimMinotaurBwalk, 3, MinoSlapL6); AiCharge(self, 12); }
    internal static void MinoSlapL4(Ent self) { SetAnimofs(self, AnimMinotaurBwalk, 1, MinoSlapL5); AiCharge(self, 12); MinoClaw(self, -250); }
    internal static void MinoSlapL3(Ent self) { SetAnimofs(self, AnimMinotaurBwalk, 23, MinoSlapL4); AiCharge(self, 9); }
    internal static void MinoSlapL2(Ent self) { SetAnimofs(self, AnimMinotaurBwalk, 21, MinoSlapL3); AiCharge(self, 4); }
    internal static void MinoSlapL1(Ent self) { SetAnimofs(self, AnimMinotaurBwalk, 19, MinoSlapL2); AiCharge(self, 10); MonsterFootstep(self, false); }

    internal static void MinoSlapR6(Ent self)
    {
        SetAnimofs(self, AnimMinotaurBwalk, 17, MinoRun);
        AiCharge(self, 9);
        if (Random() < 0.5f && self.Enemy.Health > 0 && AiCheckmelee(self, 100, 64) && Visible(self, self.Enemy))
            SetThink(self, MinoSlapL1);
    }

    internal static void MinoSlapR5(Ent self) { SetAnimofs(self, AnimMinotaurBwalk, 15, MinoSlapR6); AiCharge(self, 12); }
    internal static void MinoSlapR4(Ent self) { SetAnimofs(self, AnimMinotaurBwalk, 13, MinoSlapR5); AiCharge(self, 12); MinoClaw(self, 250); }
    internal static void MinoSlapR3(Ent self) { SetAnimofs(self, AnimMinotaurBwalk, 11, MinoSlapR4); AiCharge(self, 9); }
    internal static void MinoSlapR2(Ent self) { SetAnimofs(self, AnimMinotaurBwalk, 9, MinoSlapR3); AiCharge(self, 4); }
    internal static void MinoSlapR1(Ent self) { SetAnimofs(self, AnimMinotaurBwalk, 7, MinoSlapR2); AiCharge(self, 10); MonsterFootstep(self, false); }
    internal static void MinoGore6(Ent self) { SetAnimofs(self, AnimMinotaurGore, 12, MinoRun); AiCharge(self, 26); }
    internal static void MinoGore5(Ent self) { SetAnimofs(self, AnimMinotaurGore, 10, MinoGore6); AiCharge(self, 28); MonsterFootstep(self, false); }
    internal static void MinoGore4(Ent self) { SetAnimofs(self, AnimMinotaurGore, 8, MinoGore5); AiCharge(self, 34); }
    internal static void MinoGore3(Ent self) { SetAnimofs(self, AnimMinotaurGore, 6, MinoGore4); AiCharge(self, 26); MinoClaw(self, -250); }
    internal static void MinoGore2(Ent self) { SetAnimofs(self, AnimMinotaurGore, 4, MinoGore3); AiCharge(self, 28); MonsterFootstep(self, false); }
    internal static void MinoGore1(Ent self) { SetAnimofs(self, AnimMinotaurGore, 2, MinoGore2); AiCharge(self, 34); }

    internal static void MinoMelee(Ent self)
    {
        if (self.AttackRage != 0)
            MinoGore1(self);
        else
        {
            if (Random() < 0.5f)
                MinoSlapR1(self);
            else
                MinoSlapL1(self);
        }
    }

    internal static void MinoJumpTouch(Ent self, Ent toucher)
    {
        if (self.Health < 1)
            return;
        AiJumpbreakable(self, toucher, 30);
        SetTouch(self, null);
        self.Count += 1;
        SetThink(self, MinoJump10);
        if (CanDamage(toucher, self))
        {
            if (VLen(self.Velocity) > 300)
            {
                float ldmg = 20 + 10 * Random();
                TDamage(toucher, self, self, ldmg, DeathType.Minotaur);
                SpawnTouchblood(self, ldmg * 3, toucher);
            }
        }
        if (!TCheckbottom(self))
        {
            if (IsOnGround(self))
            {
                if (self.Count < 2)
                    SetThink(self, MinoJump1);
            }
        }
        self.Nextthink = Time + 0.1f;
    }

    internal static void MinoJump12(Ent self)
    {
        SetAnimofs(self, AnimMinotaurJump, 23, MinoRun);
        AiCharge(self, 10);
        self.Angles = self.Angles with { Z = 0 };
        self.Angles = self.Angles with { X = self.Angles.Z };
        if (self.Enemy.Health > 0 && AiCheckmelee(self, 100, 64))
            SetThink(self, MinoMelee);
    }

    internal static void MinoJump10(Ent self) { SetAnimofs(self, AnimMinotaurJump, 19, MinoJump12); AiCharge(self, 8); MonsterFootstep(self, false); }

    internal static void MinoJump8(Ent self)
    {
        SetAnimofs(self, AnimMinotaurJump, 15, MinoJump8);
        if (self.Velocity == Vector3.Zero || self.Oldorigin == self.Origin)
        {
            self.IdealYaw = Random() * 360;
            SetThink(self, MinoJump4);
        }
        self.Oldorigin = self.Origin;
    }

    internal static void MinoJump7(Ent self) { SetAnimofs(self, AnimMinotaurJump, 13, MinoJump8); AiFace(self); }
    internal static void MinoJump6(Ent self) { SetAnimofs(self, AnimMinotaurJump, 11, MinoJump7); }
    internal static void MinoJump5(Ent self) { SetAnimofs(self, AnimMinotaurJump, 9, MinoJump6); AiFace(self); }

    internal static void MinoJump4(Ent self)
    {
        SetAnimofs(self, AnimMinotaurJump, 7, MinoJump5);
        AiFace(self);
        SetTouch(self, MinoJumpTouch);
        MakeVectors(self.Angles);
        self.Velocity = (v_forward * 450) + (V(0, 0, 1) * 250);
        UnsetOnGround(self);
        self.Oldorigin = self.Origin;
    }

    internal static void MinoJump3(Ent self) { SetAnimofs(self, AnimMinotaurJump, 5, MinoJump4); AiFace(self); }
    internal static void MinoJump2(Ent self) { SetAnimofs(self, AnimMinotaurJump, 3, MinoJump3); AiFace(self); }

    internal static void MinoJump1(Ent self)
    {
        SetAnimofs(self, AnimMinotaurJump, 1, MinoJump2);
        if (Random() < 0.5f)
            PlaySound(self, ChVoice, "minotaur/idle1com.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "minotaur/idle2com.wav", 1, AttnNorm);
    }

    internal static float MinotaurSkinType(Ent targ)
    {
        if ((targ.Spawnflags & MonMinotaurMinions) != 0)
            return targ.Poisonous ? MinoGreen : MinoRed;
        return MinoBlue;
    }

    internal static void MinotaurCreateAttachment(Ent self)
    {
        if (!self.Attachment)
        {
            self.Attachment = SpawnEntity();
            self.Attachment.Owner = self;
            self.Attachment.Classname = "attachment";
            self.Attachment.Mdl = "progs/proj_minoball.mdl";
        }
        if (!self.Attachment2)
        {
            self.Attachment2 = SpawnEntity();
            self.Attachment2.Owner = self;
            self.Attachment2.Classname = "attachment";
            self.Attachment2.Mdl = "progs/proj_minoball.mdl";
        }
    }

    internal static void MinotaurFinishAttachment(Ent self)
    {
        if (self.Attachment)
            SetModel(self.Attachment, "");
        if (self.Attachment2)
            SetModel(self.Attachment2, "");
    }

    internal static void MinotaurRemoveAttachment(Ent self)
    {
        if (self.Attachment)
        {
            SetThink(self.Attachment, Delete);
            self.Attachment.Nextthink = Time + 0.1f;
        }
        self.Attachment = World;
        if (self.Attachment2)
        {
            SetThink(self.Attachment2, Delete);
            self.Attachment2.Nextthink = Time + 0.1f;
        }
        self.Attachment2 = World;
    }

    internal static void MinotaurHandball(Ent self, Ent handent, Vector3 orgofs, float dbframe)
    {
        if (dbframe == 0)
        {
            SetOrigin(handent, self.Origin);
            SetModel(handent, handent.Mdl);
            SetSize(handent, Vector3.Zero, Vector3.Zero);
            SetMovetype(handent, MovetypeNone);
            handent.Solid = SolidNot;
            handent.Skin = MinotaurSkinType(self);
            handent.Alpha = 0.85f;
        }
        Vector3 org = self.Origin + AttackVector(orgofs);
        SetOrigin(handent, org);
        handent.Angles = handent.Angles with { Y = Rint(Random() * 359) };
        handent.Frame = dbframe;
    }

    internal static void MinotaurHands(Ent self, Vector3 leftofs, Vector3 rightofs, float dbframe)
    {
        if (self.Health < 1)
            return;
        AiFace(self);
        MakeVectors(self.Angles);
        MinotaurHandball(self, self.Attachment, leftofs, dbframe);
        MinotaurHandball(self, self.Attachment2, rightofs, dbframe);
    }

    internal static void MinotaurFire(Ent self, Vector3 orgofs, float angofs)
    {
        if (!self.Enemy)
            return;
        if (self.Health < 1)
            return;
        self.Effects |= EfMuzzleflash;
        MakeVectors(self.Angles);
        Vector3 org = self.Origin + AttackVector(orgofs);
        Vector3 dir = (self.Enemy.Origin - org) + (v_right * (angofs * 30));
        dir = Normalize(dir);
        if ((self.Spawnflags & MonMinotaurMinions) != 0)
        {
            Ent newmis = LaunchSpike(self, org, dir);
            newmis.Projectiledeathtype = DeathType.Minotaur;
            newmis.Poisonous = self.Poisonous;
            if (newmis.Poisonous)
                SetModel(newmis, "progs/proj_minopoison.mdl");
            else
                SetModel(newmis, "progs/proj_minoblood.mdl");
            SetSize(newmis, Vector3.Zero, Vector3.Zero);
            newmis.Velocity = dir * (500 + (Skill * 150));
            if (newmis.Poisonous)
                CsqcProjectile(newmis, true, QuakeProjectileId.MinotaurPoison, true);
            else
                CsqcProjectile(newmis, true, QuakeProjectileId.MinotaurBlood, true);
        }
        else
        {
            Ent plasma = LaunchPlasma(self, org, dir);
            plasma.Projectiledeathtype = DeathType.Minotaur;
            plasma.Velocity = dir * (300 + (Skill * 150));
            CsqcProjectile(plasma, true, QuakeProjectileId.MinotaurPlasma, true);
        }
    }

    internal static void MinoMagic16(Ent self) { SetAnimofs(self, AnimMinotaurMagic, 31, MinoRun); AiFace(self); }
    internal static void MinoMagic15(Ent self) { SetAnimofs(self, AnimMinotaurMagic, 29, MinoMagic16); AiFace(self); }
    internal static void MinoMagic14(Ent self) { SetAnimofs(self, AnimMinotaurMagic, 27, MinoMagic15); }

    internal static void MinoMagic13(Ent self)
    {
        SetAnimofs(self, AnimMinotaurMagic, 25, MinoMagic14);
        MinotaurFinishAttachment(self);
        AiFace(self);
        MakeVectors(self.Angles);
        Vector3 finalang = self.Origin + (v_forward * 44) + (v_up * 32);
        if (self.Poisonous)
            ParticleExplode(finalang, 50, 3, ParticleBurstGreen, ParticleBurstMinotaur);
        else if ((self.Spawnflags & MonMinotaurMinions) != 0)
            ParticleExplode(finalang, 50, 3, ParticleBurstRed, ParticleBurstMinotaur);
        else
            ParticleExplode(finalang, 50, 3, ParticleBurstBlue, ParticleBurstMinotaur);
        if (Random() < 0.3f)
            PlaySound(self, ChanBody, "minotaur/attack1end.wav", 1, AttnNorm);
    }

    internal static void MinoMagic12(Ent self)
    {
        SetAnimofs(self, AnimMinotaurMagic, 23, MinoMagic13);
        AiForward(self, 8);
        MinotaurHands(self, V(44, 0, 46), V(44, 2, 44), 2);
        MinotaurFire(self, V(44, 0, 45), 2);
    }

    internal static void MinoMagic11(Ent self)
    {
        SetAnimofs(self, AnimMinotaurMagic, 21, MinoMagic12);
        AiForward(self, 4);
        MonsterFootstep(self, false);
        MinotaurHands(self, V(28, 0, 50), V(28, 2, 48), 3);
        MinotaurFire(self, V(28, 0, 49), 1);
    }

    internal static void MinoMagic10(Ent self)
    {
        SetAnimofs(self, AnimMinotaurMagic, 19, MinoMagic11);
        AiBack(self, 4);
        MinotaurHands(self, V(20, 0, 48), V(20, 2, 46), 4);
        MinotaurFire(self, V(20, 0, 47), 0);
    }

    internal static void MinoMagic9(Ent self)
    {
        SetAnimofs(self, AnimMinotaurMagic, 17, MinoMagic10);
        AiBack(self, 8);
        MinotaurHands(self, V(32, -2, 44), V(32, 2, 44), 5);
        MinotaurFire(self, V(32, 0, 44), -1);
    }

    internal static void MinoMagic8(Ent self)
    {
        SetAnimofs(self, AnimMinotaurMagic, 15, MinoMagic9);
        PlaySound(self, ChWeaponSingle, "minotaur/bolt_fire.wav", 1, AttnNorm);
        MinotaurHands(self, V(40, -3, 46), V(40, 1, 44), 6);
        MinotaurFire(self, V(40, 0, 45), -2);
    }

    internal static void MinoMagic7(Ent self)
    {
        SetAnimofs(self, AnimMinotaurMagic, 13, MinoMagic8);
        MinotaurHands(self, V(36, -20, 56), V(24, 32, 68), 5);
    }

    internal static void MinoMagic6(Ent self)
    {
        SetAnimofs(self, AnimMinotaurMagic, 11, MinoMagic7);
        MinotaurHands(self, V(16, -36, 72), V(-12, 44, 80), 4);
    }

    internal static void MinoMagic5(Ent self)
    {
        SetAnimofs(self, AnimMinotaurMagic, 9, MinoMagic6);
        MinotaurHands(self, V(0, -40, 80), V(-10, 48, 76), 3);
    }

    internal static void MinoMagic4(Ent self)
    {
        SetAnimofs(self, AnimMinotaurMagic, 7, MinoMagic5);
        MinotaurHands(self, V(15, -16, 88), V(-10, 56, 48), 2);
    }

    internal static void MinoMagic3(Ent self)
    {
        SetAnimofs(self, AnimMinotaurMagic, 5, MinoMagic4);
        MinotaurHands(self, V(30, -12, 64), V(-20, 44, 28), 1);
    }

    internal static void MinoMagic2(Ent self)
    {
        SetAnimofs(self, AnimMinotaurMagic, 3, MinoMagic3);
        MinotaurHands(self, V(34, 0, 44), V(-20, 30, 20), 0);
    }

    internal static void MinoMagic1(Ent self)
    {
        SetAnimofs(self, AnimMinotaurMagic, 1, MinoMagic2);
        AiFace(self);
        if (Random() < 3)
            PlaySound(self, ChanBody, "minotaur/attack1start.wav", 1, AttnNorm);
    }

    internal static void MinoSumeffect(Ent self) { SendEffect(ParticleEffect("TE_PLASMABURN"), self.Origin + V(0, 0, 64), Vector3.Zero, 1); }

    internal static void MinoSumball(Ent self, float dbframe)
    {
        if (!self.MinotaurSummonflag)
            return;
        if (dbframe == 0)
        {
            SetOrigin(self.Attachment, self.Pos2);
            SetModel(self.Attachment, self.Attachment.Mdl);
            SetSize(self.Attachment, Vector3.Zero, Vector3.Zero);
            SetMovetype(self.Attachment, MovetypeNone);
            self.Attachment.Solid = SolidNot;
            self.Attachment.Skin = MinotaurSkinType(self);
        }
        self.Attachment.Angles = self.Attachment.Angles with { Y = Rint(Random() * 359) };
        self.Attachment.Frame = dbframe;
        self.Attachment.Lip = 0.3f + ((7 - dbframe) * 0.1f);
        self.Attachment.Alpha = self.Attachment.Lip;
        if (self.Poisonous)
            ParticleExplode(self.Pos2, 5 + Random() * 10, 3, ParticleBurstGreen, ParticleBurstMinotaur);
        else if ((self.Spawnflags & MonMinotaurMinions) != 0)
            ParticleExplode(self.Pos2, 5 + Random() * 10, 3, ParticleBurstRed, ParticleBurstMinotaur);
        else
            ParticleExplode(self.Pos2, 5 + Random() * 10, 3, ParticleBurstBlue, ParticleBurstMinotaur);
    }

    internal static void MinoSummon18(Ent self)
    {
        SetAnimofs(self, AnimMinotaurHowl, 35, MinoRun);
        AiFace(self);
        self.AttackFinished = Time + (1 + 2 * Random());
    }

    internal static void MinoSummon17(Ent self) { SetAnimofs(self, AnimMinotaurHowl, 33, MinoSummon18); AiFace(self); }
    internal static void MinoSummon16(Ent self) { SetAnimofs(self, AnimMinotaurHowl, 31, MinoSummon17); }

    internal static void MinoSummon15(Ent self)
    {
        SetAnimofs(self, AnimMinotaurHowl, 29, MinoSummon16);
        MinotaurFinishAttachment(self);
        if (self.MinotaurSummonflag)
        {
            if (self.Poisonous)
                ParticleExplode(self.Pos1, 50, 3, ParticleBurstGreen, ParticleBurstMinotaur);
            else if ((self.Spawnflags & MonMinotaurMinions) != 0)
                ParticleExplode(self.Pos1, 50, 3, ParticleBurstRed, ParticleBurstMinotaur);
            else
                ParticleExplode(self.Pos1, 50, 3, ParticleBurstBlue, ParticleBurstMinotaur);
        }
    }

    internal static void MinoSummon14(Ent self) { SetAnimofs(self, AnimMinotaurHowl, 27, MinoSummon15); MinoSumeffect(self); MinoSumball(self, 7); }
    internal static void MinoSummon13(Ent self) { SetAnimofs(self, AnimMinotaurHowl, 25, MinoSummon14); MinoSumeffect(self); MinoSumball(self, 6); }
    internal static void MinoSummon12(Ent self) { SetAnimofs(self, AnimMinotaurHowl, 23, MinoSummon13); MinoSumeffect(self); MinoSumball(self, 5); }
    internal static void MinoSummon11(Ent self) { SetAnimofs(self, AnimMinotaurHowl, 21, MinoSummon12); MinoSumeffect(self); MinoSumball(self, 4); }
    internal static void MinoSummon10(Ent self) { SetAnimofs(self, AnimMinotaurHowl, 19, MinoSummon11); MinoSumeffect(self); MinoSumball(self, 3); }
    internal static void MinoSummon9(Ent self) { SetAnimofs(self, AnimMinotaurHowl, 17, MinoSummon10); MinoSumeffect(self); MinoSumball(self, 2); }
    internal static void MinoSummon8(Ent self) { SetAnimofs(self, AnimMinotaurHowl, 15, MinoSummon9); MinoSumeffect(self); MinoSumball(self, 1); }

    internal static void MinoSummon7(Ent self)
    {
        SetAnimofs(self, AnimMinotaurHowl, 13, MinoSummon8);
        MinoSumeffect(self);
        MakeVectors(self.Angles);
        self.Pos1 = self.Origin + self.ViewOfs + v_forward * 64 + v_up * 32;
        self.MinotaurSummonflag = FindMinionspace(self.Pos1);
        if (self.MinotaurSummonflag)
        {
            MinionSpawn(self, self.Pos1, SpawnEntity("monster"), Monsters.Gargoyle);
            self.Pos2 = self.Pos1 - V(0, 0, 16);
            MinoSumball(self, 0);
        }
    }

    internal static void MinoSummon6(Ent self) { SetAnimofs(self, AnimMinotaurHowl, 11, MinoSummon7); MinoSumeffect(self); }
    internal static void MinoSummon5(Ent self) { SetAnimofs(self, AnimMinotaurHowl, 9, MinoSummon6); MinoSumeffect(self); }
    internal static void MinoSummon4(Ent self) { SetAnimofs(self, AnimMinotaurHowl, 7, MinoSummon5); MinoSumeffect(self); }

    internal static void MinoSummon3(Ent self)
    {
        SetAnimofs(self, AnimMinotaurHowl, 5, MinoSummon4);
        AiFace(self);
        MinoSumeffect(self);
        PlaySound(self, ChanBody, "minotaur/attack1long.wav", 1, AttnNorm);
    }

    internal static void MinoSummon2(Ent self) { SetAnimofs(self, AnimMinotaurHowl, 3, MinoSummon3); AiFace(self); }
    internal static void MinoSummon1(Ent self) { SetAnimofs(self, AnimMinotaurHowl, 1, MinoSummon2); AiFace(self); self.PainFinished = Time + 2; }

    internal static void MinoMagic(Ent self)
    {
        MinotaurCreateAttachment(self);
        if (IsPlayer(self.Enemy))
        {
            if ((self.Spawnflags & MonMinotaurMinions) != 0)
            {
                if (QueryMinionactive(self) > 0)
                    MinoSummon1(self);
                else
                    MinoMagic1(self);
            }
            else
                MinoMagic1(self);
        }
        else
            MinoMagic1(self);
    }

    internal static void MinoChargecheck(Ent self, float dist)
    {
        AiCharge(self, dist);
        if (self.ThMelee is not null && AiCheckmelee(self, 100, 64))
            self.StartMelee();
        if (self.Enemy.Health < 1 || self.AttackFinished < Time || !Infront(self, self.Enemy))
            SetThink(self, MinoRun);
    }

    internal static void MinoCharge6(Ent self) { SetAnimofs(self, AnimMinotaurCharge, 11, MinoCharge1); MinoChargecheck(self, 26); }

    internal static void MinoCharge5(Ent self)
    {
        SetAnimofs(self, AnimMinotaurCharge, 9, MinoCharge6);
        MinoChargecheck(self, 28);
        MonsterFootstep(self, false);
    }

    internal static void MinoCharge4(Ent self) { SetAnimofs(self, AnimMinotaurCharge, 7, MinoCharge5); MinoChargecheck(self, 34); }
    internal static void MinoCharge3(Ent self) { SetAnimofs(self, AnimMinotaurCharge, 5, MinoCharge4); MinoChargecheck(self, 26); }

    internal static void MinoCharge2(Ent self)
    {
        SetAnimofs(self, AnimMinotaurCharge, 3, MinoCharge3);
        MinoChargecheck(self, 28);
        MonsterFootstep(self, false);
    }

    internal static void MinoCharge1(Ent self) { SetAnimofs(self, AnimMinotaurCharge, 1, MinoCharge2); MinoChargecheck(self, 34); }

    internal static void MinoCharge(Ent self)
    {
        self.IdealYaw = VecToYaw(self.Enemy.Origin - self.Origin);
        self.AttackFinished = Time + 2 + Random();
        MinoCharge1(self);
    }

    internal static void MinoPain8(Ent self) { SetAnimofs(self, AnimMinotaurPain, 8, MinoRun); }
    internal static void MinoPain7(Ent self) { SetAnimofs(self, AnimMinotaurPain, 7, MinoPain8); }
    internal static void MinoPain6(Ent self) { SetAnimofs(self, AnimMinotaurPain, 6, MinoPain7); }
    internal static void MinoPain5(Ent self) { SetAnimofs(self, AnimMinotaurPain, 5, MinoPain6); }
    internal static void MinoPain4(Ent self) { SetAnimofs(self, AnimMinotaurPain, 4, MinoPain5); }
    internal static void MinoPain3(Ent self) { SetAnimofs(self, AnimMinotaurPain, 3, MinoPain4); }
    internal static void MinoPain2(Ent self) { SetAnimofs(self, AnimMinotaurPain, 2, MinoPain3); }
    internal static void MinoPain1(Ent self) { SetAnimofs(self, AnimMinotaurPain, 1, MinoPain2); }

    internal static void MinoShake10(Ent self)
    {
        SetAnimofs(self, AnimMinotaurShake, 19, MinoRun);
        if (self.AttackRage == 0 && Infront(self, self.Enemy))
            SetThink(self, MinoCharge);
    }

    internal static void MinoShake9(Ent self) { SetAnimofs(self, AnimMinotaurShake, 17, MinoShake10); }
    internal static void MinoShake8(Ent self) { SetAnimofs(self, AnimMinotaurShake, 15, MinoShake9); }
    internal static void MinoShake7(Ent self) { SetAnimofs(self, AnimMinotaurShake, 13, MinoShake8); }
    internal static void MinoShake6(Ent self) { SetAnimofs(self, AnimMinotaurShake, 11, MinoShake7); }
    internal static void MinoShake5(Ent self) { SetAnimofs(self, AnimMinotaurShake, 9, MinoShake6); }
    internal static void MinoShake4(Ent self) { SetAnimofs(self, AnimMinotaurShake, 7, MinoShake5); }
    internal static void MinoShake3(Ent self) { SetAnimofs(self, AnimMinotaurShake, 5, MinoShake4); }
    internal static void MinoShake2(Ent self) { SetAnimofs(self, AnimMinotaurShake, 3, MinoShake3); }
    internal static void MinoShake1(Ent self) { SetAnimofs(self, AnimMinotaurShake, 1, MinoShake2); self.PainFinished = Time + 2; }

    internal static void MinoPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.Health <= 0)
            return;
        if (self.PainFinished > Time)
            return;
        if (Random() * 200 > damage)
            return;
        self.PainFinished = Time + 2;
        MinotaurFinishAttachment(self);
        float r = Random();
        if (r < 0.5f)
            PlaySound(self, ChVoice, "minotaur/pain1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "minotaur/pain2.wav", 1, AttnNorm);
        if ((self.Spawnflags & MonMinotaurMinions) != 0)
            MinoPain1(self);
        else
        {
            if (r < 0.4f)
                MinoPain1(self);
            else
                MinoShake1(self);
        }
    }

    internal static void MinoDeath14(Ent self) { SetAnimofs(self, AnimMinotaurDeath, 25, MinoDeath14); CorpseThink(self); }
    internal static void MinoDeath13(Ent self) { SetAnimofs(self, AnimMinotaurDeath, 25, MinoDeath14); }
    internal static void MinoDeath12(Ent self) { SetAnimofs(self, AnimMinotaurDeath, 23, MinoDeath13); AiForward(self, 4); }
    internal static void MinoDeath11(Ent self) { SetAnimofs(self, AnimMinotaurDeath, 21, MinoDeath12); AiForward(self, 7); }
    internal static void MinoDeath10(Ent self) { SetAnimofs(self, AnimMinotaurDeath, 19, MinoDeath11); AiForward(self, 4); }
    internal static void MinoDeath9(Ent self) { SetAnimofs(self, AnimMinotaurDeath, 17, MinoDeath10); AiForward(self, 8); }
    internal static void MinoDeath8(Ent self) { SetAnimofs(self, AnimMinotaurDeath, 15, MinoDeath9); AiForward(self, 10); }
    internal static void MinoDeath7(Ent self) { SetAnimofs(self, AnimMinotaurDeath, 13, MinoDeath8); AiForward(self, 11); }
    internal static void MinoDeath6(Ent self) { SetAnimofs(self, AnimMinotaurDeath, 11, MinoDeath7); AiForward(self, 11); }
    internal static void MinoDeath5(Ent self) { SetAnimofs(self, AnimMinotaurDeath, 9, MinoDeath6); AiForward(self, 10); }
    internal static void MinoDeath4(Ent self) { SetAnimofs(self, AnimMinotaurDeath, 7, MinoDeath5); AiForward(self, 8); }
    internal static void MinoDeath3(Ent self) { SetAnimofs(self, AnimMinotaurDeath, 5, MinoDeath4); AiForward(self, 4); }
    internal static void MinoDeath2(Ent self) { SetAnimofs(self, AnimMinotaurDeath, 3, MinoDeath3); AiForward(self, 2); }
    internal static void MinoDeath1(Ent self) { SetAnimofs(self, AnimMinotaurDeath, 1, MinoDeath2); self.Solid = SolidNot; }

    internal static void MinoDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        MinotaurRemoveAttachment(self);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/h_minotaur.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib_minoclaw1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib_minoclaw2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib_minoleg1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib_minoleg2.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "minotaur/death.wav", 1, AttnNorm);
        MinoDeath1(self);
    }

    internal static bool MinotaurCheckAttack(Ent self)
    {
        if ((self.Spawnflags & MonMinotaurMinions) == 0 && self.Movespeed >= 0)
        {
            if (self.Health < self.MaxHealth * 0.5f && self.AttackRage == 0)
            {
                self.AttackRage = 1;
                MinoHowl1(self);
                return true;
            }
        }
        if (AiCheckmelee(self, 100, 64))
        {
            self.AttackState = AsMelee;
            return true;
        }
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
        if (self.Movespeed < 0)
        {
            self.AttackFinished = Time + 1 + 2 * Random();
            self.AttackState = AsMissile;
            return true;
        }
        if (self.AttackRage != 0)
        {
            self.AttackState = AsStraight;
            if (!Infront(self, self.Enemy) || Random() < 0.1f)
            {
                self.AttackFinished = Time + 2 + 2 * Random();
                self.AttackState = AsMissile;
            }
        }
        else
        {
            if (!self.EnemyVisible)
                self.AttackState = AsStraight;
            else
            {
                if ((self.Spawnflags & MonMinotaurMinions) == 0 && Random() < 0.35f)
                {
                    if (self.JumpFlag < Time && Infront(self, self.Enemy))
                    {
                        if (self.Enemy.Origin.Z <= self.Origin.Z)
                        {
                            if (VLen(self.Enemy.Origin - self.Origin) < 300)
                            {
                                self.AttackFinished = Time + Random();
                                self.Count = 0;
                                MinoJump1(self);
                                return true;
                            }
                        }
                    }
                }
                if (Time < self.AttackFinished)
                {
                    if (Random() < 0.15f && self.EnemyRange == RangeFar)
                        self.AttackState = AsStraight;
                }
                else
                {
                    self.AttackFinished = Time + 2 + 2 * Random();
                    self.AttackState = AsMissile;
                }
            }
        }
        return true;
    }

    internal static void SpawnMonsterMinotaur(Ent self) { MonsterStart(self, true, Monsters.Minotaur); }
    internal static void SpawnMonsterYakman(Ent self) { MonsterStart(self, true, Monsters.Minotaur); }
    internal static void SpawnMonsterShuffler(Ent self) { MonsterStart(self, true, Monsters.Minotaur); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 500;
        actor.Gibhealth = -60;
        actor.ThStand = MinoStand1;
        actor.ThWalk = MinoWalk1;
        actor.ThRun = MinoRun;
        actor.ThMelee = MinoMelee;
        actor.ThMissile = MinoMagic;
        actor.ThPain = MinoPain;
        actor.ThDie = MinoDie;
        if ((actor.Spawnflags & MonMinotaurMinions) != 0)
        {
            if ((actor.Poisonous ? 1 : 0) < 0)
                actor.Poisonous = false;
            else
                actor.Poisonous = true;
            actor.Skin = 1;
            if (actor.MinionMaxcount == 0)
                actor.MinionMaxcount = 3;
        }
        else
            actor.Poisonous = false;
        actor.ResistCells = 0.5f;
        actor.Reflectlightning = true;
        actor.Reflectplasma = true;
        actor.Steptype = FsTypelarge;
        actor.Checkattack = MinotaurCheckAttack;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "minotaur/sight1.wav", 1, AttnNorm);
        return true;
    }
}
