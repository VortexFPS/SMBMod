#nullable disable warnings
// Converted from common/monsters/monster/eidolon.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class EidolonScript
{
    internal const int AnimEidolonStand = 0;
    internal const int AnimEidolonWalk = 14;
    internal const int AnimEidolonSpell = 38;
    internal const int AnimEidolonHowl = 58;
    internal const int AnimEidolonCrouch = 86;
    internal const int AnimEidolonCrWait = 116;
    internal const int AnimEidolonGrow = 131;
    internal const int AnimEidolonBreath = 155;
    internal const int AnimEidolonPower = 198;
    internal const int AnimEidolonPainA = 218;
    internal const int AnimEidolonPainB = 227;
    internal const int EidolonPhase1 = 1;
    internal const int EidolonPhase2 = 2;
    internal const int EidolonWalk = 2;
    internal const int EidolonRun = 4;

    internal static bool EidolonAngcheck(Ent self, Vector3 targorg, float angdiff)
    {
        self.IdealYaw = VecToYaw(targorg - self.Origin);
        if ((self.IdealYaw - angdiff) > self.Angles.Y)
            return true;
        else if ((self.IdealYaw + angdiff) < self.Angles.Y)
            return true;
        return false;
    }

    internal static void EidolonWaveSetupHP(Ent self)
    {
        if (self.Bosswave >= self.Bosswavetotal)
        {
            self.Health = self.Bosswaveqty;
            self.Bosswavetrig = -1000;
        }
        else
        {
            self.Health = ((self.Bosswavetotal - self.Bosswave) + 1) * self.Bosswaveqty;
            self.Bosswavetrig = self.Health - self.Bosswaveqty;
        }
    }

    internal static bool EidolonWaveCheck(Ent self)
    {
        if (self.Health > 1 && self.Health < self.Bosswavetrig)
        {
            self.Noise = "";
            if (self.Bosswave == 1)
                self.Noise = self.Noise1;
            else if (self.Bosswave == 2)
                self.Noise = self.Noise2;
            else if (self.Bosswave == 3)
                self.Noise = self.Noise3;
            else if (self.Bosswave == 4)
                self.Noise = self.Noise4;
            if (self.Noise != "")
            {
                self.Attachment2 = Find(World, static e => e.Targetname, self.Noise);
                if (self.Attachment2.Classname == "monster_eidolon_wavetrig")
                {
                    if (self.Attachment2.Target.Length != 0)
                    {
                        foreach (Ent it in EntitiesWhere(static e => e.Targetname, self.Attachment2.Target))
                        {
                            if (it.Use is not null)
                                it.Use?.Invoke(it, World, self);
                        }
                    }
                    EidolonAttackE1(self);
                }
            }
            self.Bosswave += 1;
            EidolonWaveSetupHP(self);
            return true;
        }
        return false;
    }

    internal static void EidolonIdle(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.Walkframe == 1 && Random() < 0.15f)
        {
            if (Random() < 0.5f)
                PlaySound(self, ChVoice, "eidolon/idle1.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "eidolon/idle2.wav", 1, AttnIdle);
        }
        self.Nextthink = Time + 0.05f;
        self.Walkframe += 1;
        if (self.Walkframe > 14)
            self.Walkframe = 0;
        self.Frame = AnimEidolonStand + self.Walkframe;
        FindTarget(self);
        if (self.Style == EidolonPhase1)
        {
            self.Nextthink = Time + 0.1f;
            if (IsPlayer(self.Enemy) || IsMonster(self.Enemy))
            {
                if (EidolonAngcheck(self, self.Enemy.Origin, 60))
                    SetThink(self, self.ThWalk);
            }
        }
    }

    internal static void EidolonStand1(Ent self) { SetAnimofs(self, AnimEidolonStand, 1, EidolonIdle); self.Walkframe = 0; }

    internal static void EidolonMove(Ent self, float fstate)
    {
        if (self.Health < 1)
            return;
        self.Nextthink = Time + 0.05f;
        self.Walkframe += 1;
        if (self.Walkframe > 23)
            self.Walkframe = 0;
        self.Frame = AnimEidolonWalk + self.Walkframe;
        if (self.Frame == AnimEidolonWalk && Random() < 0.15f)
        {
            if (Random() < 0.5f)
                PlaySound(self, ChVoice, "eidolon/idle1.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "eidolon/idle2.wav", 1, AttnIdle);
        }
        if (self.Frame == (AnimEidolonWalk + 1) || self.Frame == (AnimEidolonWalk + 13))
            MonsterFootstep(self, false);
        if (self.Style == EidolonPhase1)
        {
            if (EidolonAngcheck(self, self.Enemy.Origin, 10))
                Changeyaw(self);
            else
            {
                if (self.Walkframe < 4 || self.Walkframe > 20)
                    SetThink(self, self.ThStand);
            }
        }
        else if (self.Style == EidolonPhase2 && fstate == EidolonWalk)
        {
            if (FindTarget(self))
                return;
            if (VLen(self.Movelast.Origin - self.Origin) < 80)
            {
                if (IsPlayer(self.Oldenemy))
                {
                    self.Enemy = self.Oldenemy;
                    self.Oldenemy = World;
                }
                if (EidolonAngcheck(self, self.Enemy.Origin, 10))
                    Changeyaw(self);
                else
                    SetThink(self, self.ThStand);
            }
            else
                TMovetogoal(self, 6);
        }
        else if (fstate == EidolonRun && self.Enemy)
            AiRun(self, 6);
    }

    internal static void EidolonWalk1(Ent self) { SetAnimofs(self, AnimEidolonWalk, 1, EidolonWalk1); EidolonMove(self, EidolonWalk); }
    internal static void EidolonRun1(Ent self) { SetAnimofs(self, AnimEidolonWalk, 1, EidolonRun1); EidolonMove(self, EidolonRun); }

    internal static void EidolonCreateAttachment(Ent self)
    {
        if (!self.Attachment)
        {
            self.Attachment = SpawnEntity();
            self.Attachment.Owner = self;
            self.Attachment.Classname = "attachment";
            self.Attachment.Mdl = "progs/proj_eidolonrock1.mdl";
        }
    }

    internal static void EidolonSetupAttachment(Ent self)
    {
        if (self.Health < 1)
            return;
        if (!self.Attachment)
            EidolonCreateAttachment(self);
        SetMovetype(self.Attachment, MovetypeNone);
        self.Attachment.Solid = SolidNot;
        SetModel(self.Attachment, "null");
        SetSize(self.Attachment, Vector3.Zero, Vector3.Zero);
        SetOrigin(self.Attachment, self.Origin);
        self.Attachment.Angles = self.Angles;
        self.Attachment.Skin = 0;
        self.Attachment.Frame = self.Attachment.Skin;
    }

    internal static void EidolonFinishAttachment(Ent self)
    {
        if (self.Attachment)
            SetModel(self.Attachment, "");
    }

    internal static void EidolonRemoveAttachment(Ent self)
    {
        if (self.Attachment)
        {
            SetThink(self.Attachment, Delete);
            self.Attachment.Nextthink = Time + 0.1f;
        }
        self.Attachment = World;
    }

    internal static void EidolonLaunchmissile(Ent self, Vector3 org, Vector3 dir)
    {
        Ent newmis = LaunchSpike(self, org, dir);
        SetModel(newmis, "progs/proj_eidolonrock1.mdl");
        newmis.Avelocity = RandomVec() * 200;
        newmis.Dmg = 25;
        newmis.Frame = 7;
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        if (Random() < 0.5f)
            newmis.Noise = "eidolon/rock_hit1.wav";
        else
            newmis.Noise = "eidolon/rock_hit2.wav";
        newmis.Nextthink = Time + 7;
        SetThink(newmis, Delete);
        newmis.Velocity = dir * (400 + (Skill * 150) + Random() * 10);
        SetTouch(newmis, MissileTouch);
        newmis.Projectiledeathtype = DeathType.Eidolon;
    }

    internal static void FireAttackA(Ent self, Vector3 rockofs)
    {
        EidolonFinishAttachment(self);
        if (!self.Enemy)
            return;
        if (self.Health < 1)
            return;
        MakeVectors(self.Angles);
        Vector3 org = self.Origin + AttackVector(rockofs);
        self.Effects |= EfMuzzleflash;
        float foffset = 8;
        float offset = -foffset;
        float shotcount = 3;
        while (shotcount > 0)
        {
            Vector3 offang = VecToAngles((self.Enemy.Origin - V(0, 0, 24)) - org);
            offang.Y += offset;
            FixedMakeVectors(offang);
            Vector3 sorg = org + v_up * (5 + Random() * 10);
            Vector3 dir = Normalize(v_forward);
            dir.Z = 0 - dir.Z + (Random() - 0.5f) * 0.1f;
            EidolonLaunchmissile(self, sorg, dir);
            offset += foffset;
            shotcount -= 1;
        }
    }

    internal static void SetupAttackA(Ent self, Vector3 rockofs, float rockframe)
    {
        if (!self.Attachment)
            EidolonCreateAttachment(self);
        if (rockframe == 0)
        {
            SetMovetype(self.Attachment, MovetypeNone);
            self.Attachment.Solid = SolidNot;
            SetModel(self.Attachment, self.Attachment.Mdl);
            SetSize(self.Attachment, Vector3.Zero, Vector3.Zero);
            PlaySound(self, ChWeaponSingle, "eidolon/attacka.wav", 1, AttnNorm);
        }
        MakeVectors(self.Angles);
        Vector3 org = self.Origin + AttackVector(rockofs);
        SetOrigin(self.Attachment, org);
        self.Attachment.Angles = self.Angles;
        self.Attachment.Angles = self.Attachment.Angles with { X = Random() * 360 };
        self.Attachment.Frame = rockframe;
        TeExplosion2(self.Attachment.Origin, 10 + Rint(Random() * 10), 0.5f + Random());
    }

    internal static void EidolonAttackA2(Ent self)
    {
        if (self.Health < 0)
            return;
        self.Nextthink = Time + 0.05f;
        self.Walkframe = self.Walkframe + 1;
        if (self.Walkframe > 19)
            SetThink(self, self.ThRun);
        self.Frame = AnimEidolonSpell + self.Walkframe;
        if (self.Frame < AnimEidolonSpell + (4 - 1))
            AiFace(self);
        if (self.Frame == AnimEidolonSpell + (3 - 1))
            EidolonSetupAttachment(self);
        else if (self.Frame == AnimEidolonSpell + (4 - 1))
            SetupAttackA(self, V(60, 18, 64), 0);
        else if (self.Frame == AnimEidolonSpell + (5 - 1))
            SetupAttackA(self, V(62, 18, 68), 1);
        else if (self.Frame == AnimEidolonSpell + (6 - 1))
            SetupAttackA(self, V(64, 18, 72), 2);
        else if (self.Frame == AnimEidolonSpell + (7 - 1))
            SetupAttackA(self, V(68, 18, 78), 3);
        else if (self.Frame == AnimEidolonSpell + (8 - 1))
            SetupAttackA(self, V(72, 18, 86), 4);
        else if (self.Frame == AnimEidolonSpell + (9 - 1))
            SetupAttackA(self, V(74, 18, 96), 5);
        else if (self.Frame == AnimEidolonSpell + (10 - 1))
            SetupAttackA(self, V(70, 18, 104), 6);
        else if (self.Frame == AnimEidolonSpell + (11 - 1))
            SetupAttackA(self, V(72, 18, 112), 7);
        else if (self.Frame == AnimEidolonSpell + (12 - 1))
            SetupAttackA(self, V(73, 18, 112), 7);
        else if (self.Frame == AnimEidolonSpell + (13 - 1))
            FireAttackA(self, V(73, 18, 112));
    }

    internal static void EidolonAttackA1(Ent self)
    {
        SetAnimofs(self, AnimEidolonSpell, 1, EidolonAttackA2);
        AiFace(self);
        self.PainFinished = Time + 1.5f;
        self.Walkframe = 0;
    }

    internal static void EidolonAttackB1(Ent self) { }

    internal static void RockTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (toucher.Solid == SolidTrigger)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        float vol = 0.5f + Random() * 0.5f;
        float r = Random();
        if (r < 0.25f)
            PlaySound(self, ChWeaponSingle, "break/rock_i1.wav", vol, 2);
        else if (r < 0.5f)
            PlaySound(self, ChWeaponSingle, "break/rock_i2.wav", vol, 2);
        else if (r < 0.75f)
            PlaySound(self, ChWeaponSingle, "break/rock_i3.wav", vol, 2);
        else
            PlaySound(self, ChWeaponSingle, "break/rock_i4.wav", vol, 2);
        if (toucher.Takedamage != 0)
        {
            float damg = 9;
            SpawnTouchblood(self, damg, toucher);
            TDamage(toucher, self, self.Owner, damg, self.Projectiledeathtype);
        }
        else
            TeGunshot(self.Origin);
        Delete(self);
    }

    internal static void FireAttackC(Ent self, Vector3 rockofs)
    {
        if (!self.Enemy)
            return;
        if (self.Health < 1)
            return;
        MakeVectors(self.Angles);
        Vector3 org = self.Origin + AttackVector(rockofs) + v_right * (Crandom() * 8) + v_up * (Crandom() * 16);
        Vector3 dir = Normalize(self.Enemy.Origin - org);
        TeExplosion2(org, 5 + Rint(Random() * 5), 2);
        self.Effects |= EfMuzzleflash;
        Ent newmis = LaunchSpike(self, org, dir);
        newmis.Projectiledeathtype = DeathType.Eidolon;
        if (Random() < 0.5f)
            SetModel(newmis, "progs/proj_golemrock1.mdl");
        else if (Random() < 0.5f)
            SetModel(newmis, "progs/piano_musicnote_brown.mdl");
        else
            SetModel(newmis, "progs/proj_golemrock2.mdl");
        newmis.Avelocity = RandomVec() * 200;
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Frame = Rint(Random() * 9);
        newmis.Velocity = dir * (400 + (Skill * 225));
        SetTouch(newmis, RockTouch);
    }

    internal static void EidolonAttackC2(Ent self)
    {
        if (self.Health < 0)
            return;
        self.Nextthink = Time + 0.05f;
        AiFace(self);
        self.Walkframe = self.Walkframe + 1;
        if (self.Walkframe > 43)
            SetThink(self, self.ThRun);
        self.Frame = AnimEidolonBreath + self.Walkframe;
        if (self.Frame == AnimEidolonBreath + (4 - 1))
            PlaySound(self, ChWeaponSingle, "eidolon/attackc.wav", 1, AttnNorm);
        if (self.Frame > AnimEidolonBreath + (17 - 1) && self.Frame < AnimEidolonBreath + (35 - 1))
            FireAttackC(self, V(56, 0, 44));
    }

    internal static void EidolonAttackC1(Ent self)
    {
        SetAnimofs(self, AnimEidolonBreath, 1, EidolonAttackC2);
        AiFace(self);
        self.PainFinished = Time + 2;
        self.Walkframe = 0;
    }

    internal static void EidolonAttackD1(Ent self) { }

    internal static void SetupAttackE(Ent self, Vector3 rockofs, float rockframe)
    {
        if (!self.Attachment)
            EidolonCreateAttachment(self);
        if (rockframe == 0)
        {
            SetMovetype(self.Attachment, MovetypeNone);
            self.Attachment.Solid = SolidNot;
            SetOrigin(self.Attachment, self.Origin);
            SetModel(self.Attachment, self.Attachment.Mdl);
            SetSize(self.Attachment, Vector3.Zero, Vector3.Zero);
            self.Attachment.Skin = 1;
            PlaySound(self, ChVoice, "eidolon/attacke.wav", 1, AttnNorm);
            PlaySound(self, ChWeaponSingle, "weapons/lhit.wav", 1, AttnNorm);
        }
        if (rockframe == 7)
        {
            EidolonFinishAttachment(self);
            if (self.Attachment2.Target2.Length != 0)
            {
                foreach (Ent it in EntitiesWhere(static e => e.Targetname, self.Attachment2.Target2))
                {
                    if (it.Use is not null)
                        it.Use?.Invoke(it, World, self);
                }
            }
        }
        else
        {
            MakeVectors(self.Angles);
            Vector3 org = self.Origin + AttackVector(rockofs);
            SetOrigin(self.Attachment, org);
            self.Attachment.Angles = self.Angles;
            self.Attachment.Angles = self.Attachment.Angles with { X = Random() * 360 };
            self.Attachment.Frame = rockframe;
            TeExplosion2(self.Attachment.Origin, 10 + Rint(Random() * 10), 0.5f + Random());
            self.Effects |= EfMuzzleflash;
            SendCSQCLightningBeam(self.Attachment.Origin, self.Attachment2.Origin);
        }
    }

    internal static void EidolonAttackEFiring(Ent self)
    {
        self.Nextthink = Time + 0.1f;
        self.Walkframe += 1;
        if (self.Walkframe > 19)
        {
            SetThink(self, self.ThRun);
            self.Walkframe = 0;
            ResistChangeType(self, false);
            self.Takedamage = DamageYes;
            self.Goalentity = self.Enemy;
        }
        self.Frame = AnimEidolonPower + self.Walkframe;
        if (self.Frame == AnimEidolonPower + (7 - 1))
            SetupAttackE(self, V(68, 16, 84), 0);
        else if (self.Frame == AnimEidolonPower + (8 - 1))
            SetupAttackE(self, V(72, 16, 92), 1);
        else if (self.Frame == AnimEidolonPower + (9 - 1))
            SetupAttackE(self, V(74, 16, 94), 2);
        else if (self.Frame == AnimEidolonPower + (10 - 1))
            SetupAttackE(self, V(76, 16, 98), 3);
        else if (self.Frame == AnimEidolonPower + (11 - 1))
            SetupAttackE(self, V(76, 16, 102), 4);
        else if (self.Frame == AnimEidolonPower + (12 - 1))
            SetupAttackE(self, V(78, 16, 104), 5);
        else if (self.Frame == AnimEidolonPower + (13 - 1))
            SetupAttackE(self, V(80, 16, 104), 7);
    }

    internal static void EidolonAttackE2(Ent self) { SetAnimofs(self, AnimEidolonPower, 1, EidolonAttackEFiring); self.Walkframe = 0; }

    internal static void EidolonAttackETurning(Ent self)
    {
        self.Nextthink = Time + 0.05f;
        if (EidolonAngcheck(self, self.Attachment2.Origin, 5))
            Changeyaw(self);
        self.Walkframe += 1;
        if (self.Walkframe > 23)
        {
            SetThink(self, EidolonAttackE2);
            self.Walkframe = 0;
        }
        self.Frame = AnimEidolonWalk + self.Walkframe;
        if (self.Frame == (AnimEidolonWalk + 1) || self.Frame == (AnimEidolonWalk + 13))
            MonsterFootstep(self, false);
        if (VLen(self.Attachment2.Origin - self.Origin) > 192)
            TMovetogoal(self, 6);
        else
            TWalkmove(self, self.IdealYaw - 180, 3);
    }

    internal static void EidolonAttackE1(Ent self)
    {
        SetAnimofs(self, AnimEidolonWalk, 1, EidolonAttackETurning);
        ResistChangeType(self, true);
        self.Takedamage = DamageNo;
        self.Goalentity = self.Attachment2;
        self.YawSpeed = 6;
        self.Walkframe = 0;
        if (!EidolonAngcheck(self, self.Attachment2.Origin, 5))
            SetThink(self, EidolonAttackE2);
    }

    internal static void EidolonPainA2(Ent self)
    {
        if (self.Health < 1)
            return;
        self.Nextthink = Time + 0.1f;
        self.Walkframe += 1;
        if (self.Walkframe > 8)
        {
            self.Frame = AnimEidolonPainA + (8 - 1);
            SetThink(self, EidolonRun1);
        }
        else
            self.Frame = AnimEidolonPainA + self.Walkframe;
    }

    internal static void EidolonPainA1(Ent self) { SetAnimofs(self, AnimEidolonPainA, 1, EidolonPainA2); self.Walkframe = 0; }

    internal static void EidolonPainB2(Ent self)
    {
        if (self.Health < 1)
            return;
        self.Nextthink = Time + 0.05f;
        self.Walkframe += 1;
        if (self.Walkframe > 19)
        {
            self.Frame = AnimEidolonPainB + (20 - 1);
            SetThink(self, EidolonRun1);
        }
        else
            self.Frame = AnimEidolonPainB + self.Walkframe;
    }

    internal static void EidolonPainB1(Ent self) { SetAnimofs(self, AnimEidolonPainB, 1, EidolonPainB2); self.Walkframe = 0; }

    internal static void EidolonPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (EidolonWaveCheck(self))
            return;
        if (Time < self.PainFinished)
            return;
        if (Random() * 400 > damage)
            return;
        EidolonFinishAttachment(self);
        PlaySound(self, ChVoice, "eidolon/pain.wav", 1, AttnNorm);
        if (Random() < 0.7f)
        {
            self.PainFinished = Time;
            EidolonPainA1(self);
        }
        else
        {
            self.PainFinished = Time + 2;
            EidolonPainB1(self);
        }
    }

    internal static void EidolonExplode(Ent self)
    {
        if (self.Message2.Length != 0)
        {
            foreach (Ent it in EntitiesWhere(static e => e.Targetname, self.Message2))
            {
                if (it.Use is not null)
                    it.Use?.Invoke(it, World, self);
            }
        }
        TeExplosion2(self.Origin, 35, 8);
        SpawnExplosion(ExplodePlasmaBig, self.Origin, "eidolon/explode_death.wav");
        ThrowGib(self, self, "progs/proj_golemrock1.mdl", -500);
        ThrowGib(self, self, "progs/proj_golemrock2.mdl", -500);
        ThrowGib(self, self, "progs/gib1.mdl", -500);
        ThrowGib(self, self, "progs/gib2.mdl", -500);
        if (self.Movelast)
            Delete(self.Movelast);
        Delete(self);
    }

    internal static void EidolonDie2(Ent self)
    {
        self.Nextthink = Time + 0.1f;
        if (self.Walkframe < 30)
        {
            self.Walkframe += 1;
            self.Frame = AnimEidolonCrouch + self.Walkframe;
        }
        else
        {
            self.Frame = AnimEidolonCrouch + (30 - 1);
            if (Random() < 0.5f)
                Particle(self.Origin, V(0, 0, 1) * (20 + Random() * 20), 100, 100);
            else
            {
                SpawnProjectileSmoke(self.Origin, 150, 100, 300);
                Particle(self.Origin, V(0, 0, 1) * (10 + Random() * 10), 16, 16);
            }
            if (Random() < 0.5f)
            {
                Vector3 rpos1 = self.Origin - V(0, 0, 16);
                Vector3 rpos2 = RandomVec() * 50;
                rpos2.Z = 25 + Random() * 25;
                rpos2 = Normalize(rpos2);
                TraceLine(rpos1, rpos1 + rpos2 * 600, 0, self);
                SendCSQCLightningBeam(self.Origin, trace_endpos);
                if (Random() < 0.5f)
                {
                    if (Random() < 0.5f)
                        PlaySound(self, ChanBody, "eidolon/elec_arch1.wav", 1, AttnNorm);
                    else
                        PlaySound(self, ChanBody, "eidolon/elec_arch2.wav", 1, AttnNorm);
                }
            }
            self.Lip += 1;
            self.Nextthink = Time + 0.1f;
            if (self.Lip == 26)
                PlaySound(self, ChVoice, "eidolon/implode_death.wav", 1, AttnNone);
            if (self.Lip > 40)
            {
                EidolonExplode(self);
                Delete(self);
                return;
            }
        }
    }

    internal static void EidolonDie1(Ent self)
    {
        SetAnimofs(self, AnimEidolonCrouch, 1, EidolonDie2);
        self.Lip = 0;
        self.Walkframe = self.Lip;
        self.Solid = SolidNot;
    }

    internal static void EidolonDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        self.Deadflag = DeadDead;
        self.Effects = 0;
        EidolonFinishAttachment(self);
        EidolonRemoveAttachment(self);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                EidolonExplode(self);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "eidolon/death.wav", 1, AttnNorm);
        EidolonDie1(self);
    }

    internal static void EidolonFree2(Ent self)
    {
        if (self.Health < 1)
            return;
        self.Nextthink = Time + 0.1f;
        self.Walkframe += 1;
        if (self.Walkframe > 27)
        {
            self.ThStand = EidolonStand1;
            self.ThWalk = EidolonWalk1;
            self.ThRun = EidolonRun1;
            self.YawSpeed = 20;
            ResistChangeType(self, false);
            if (self.Enemy)
                SetThink(self, self.ThRun);
            else
            {
                self.Movetarget = self.Movelast;
                self.Goalentity = self.Movetarget;
                SetThink(self, self.ThWalk);
            }
        }
        self.Frame = AnimEidolonHowl + self.Walkframe;
    }

    internal static void EidolonFree1(Ent self)
    {
        SetAnimofs(self, AnimEidolonHowl, 1, EidolonFree2);
        self.Takedamage = DamageAim;
        self.ThRun = EidolonFree2;
        self.ThWalk = self.ThRun;
        self.ThStand = self.ThWalk;
        PlaySound(self, ChVoice, "eidolon/sight.wav", 1, AttnNorm);
        self.Walkframe = 0;
    }

    internal static bool EidolonCheckAttack(Ent self)
    {
        if (EidolonWaveCheck(self))
            return false;
        if (self.EnemyRange == RangeFar)
            return false;
        if (Time < self.AttackFinished)
            return false;
        if (VLen(self.Origin - self.Movelast.Origin) > 448)
        {
            if (self.EnemyVisible)
            {
                self.AttackState = AsMelee;
                return true;
            }
            else
            {
                self.Oldenemy = self.Enemy;
                self.Enemy = World;
                self.Movetarget = self.Movelast;
                self.Goalentity = self.Movetarget;
                self.AttackState = AsStraight;
                SetThink(self, self.ThWalk);
                return false;
            }
        }
        Ent targ = self.Enemy;
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        TraceLine(spot1, spot2, MoveNormal, self);
        if (trace_inopen && trace_inwater)
            return false;
        bool drivingCheck = true;
        if (trace_ent != targ && drivingCheck)
            return false;
        if (VLen(self.Enemy.Origin - self.Origin) < 192)
        {
            self.AttackState = AsMelee;
            return true;
        }
        if (Time < self.AttackFinished)
            return false;
        if (self.EnemyRange == RangeFar)
            return false;
        if (VLen(self.Enemy.Origin - self.Origin) < 384 && Random() < 0.75f)
        {
            float aspeed = (4 - Skill) * 0.75f;
            self.AttackFinished = Time + aspeed + Random();
            self.AttackState = AsMelee;
            return true;
        }
        else
        {
            float aspeed = (4 - Skill) * 1;
            self.AttackFinished = Time + aspeed + Random();
            self.AttackState = AsMissile;
            return true;
        }
    }

    internal static void EidolonWakeup(Ent self, Ent actor, Ent trigger)
    {
        self.Use = null;
        self.Style = EidolonPhase2;
        self.ThMelee = EidolonAttackC1;
        self.ThMissile = EidolonAttackA1;
        self.ThPain = EidolonPain;
        self.ThDie = EidolonDie;
        self.PainFinished = Time + 3;
        self.AttackFinished = Time + 2;
        self.ThRun = EidolonFree1;
        self.ThWalk = self.ThRun;
        self.ThStand = self.ThWalk;
        SetThink(self, EidolonFree1);
        self.Nextthink = Time + 0.1f;
    }

    internal static void EidolonTetherFollow(Ent self)
    {
        if (!self.Owner || self.Owner.Health < 1)
            return;
        SetThink(self, EidolonTetherFollow);
        self.Nextthink = Time + 0.1f;
        if (self.Owner.Charmed && self.Owner.Charmer)
            SetOrigin(self, self.Owner.Charmer.Origin);
        else
            SetOrigin(self, self.Owner.Origin);
    }

    internal static void EidolonStart(Ent self)
    {
        self.Style = EidolonPhase1;
        self.YawSpeed = 6;
        self.Takedamage = DamageNo;
        self.ResistCells = 0;
        self.ResistShells = self.ResistCells;
        self.ResistRockets = 0.75f;
        self.ResistNails = self.ResistRockets;
        ResistSave(self);
        ResistChangeType(self, true);
        self.Bosswave = 1;
        self.Bosswavetotal = 5;
        self.Bosswaveqty = ((GameType == GametypeHorde || self.Charmed) ? 250 : 500);
        self.MaxHealth = self.Bosswavetotal * self.Bosswaveqty;
        EidolonWaveSetupHP(self);
        self.Checkattack = EidolonCheckAttack;
        self.ThRun = null;
        self.ThWalk = self.ThRun;
        self.ThStand = self.ThWalk;
        self.ThMissile = null;
        self.ThDie = null;
        self.ThPain = null;
        self.Movelast = SpawnEntity();
        self.Movelast.Owner = self;
        self.Movelast.Classname = "tether";
        SetMovetype(self.Movelast, MovetypeNone);
        self.Movelast.Solid = SolidNot;
        SetOrigin(self.Movelast, self.Origin);
        if (self.Targetname.Length == 0)
        {
            SetThink(self.Movelast, EidolonTetherFollow);
            self.Movelast.Nextthink = Time + 0.1f;
        }
        self.Message2 = self.Target;
        self.Deathtarget = "";
        self.Target2 = self.Deathtarget;
        self.Target = self.Target2;
        self.ThStand = EidolonStand1;
        self.ThRun = EidolonWalk1;
        self.ThWalk = self.ThRun;
        if (self.Targetname.Length != 0)
        {
            SetThink(self, self.ThStand);
            self.Nextthink = Time + 0.1f;
            self.Use = EidolonWakeup;
        }
        else
            EidolonWakeup(self, World, World);
    }

    internal static void SpawnMonsterEidolon(Ent self) { MonsterStart(self, true, Monsters.Eidolon); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Stepc1 = "eidolon/footstep1.wav";
        actor.Stepc2 = "eidolon/footstep2.wav";
        actor.Stepc3 = "eidolon/footstep3.wav";
        actor.Stepc4 = "eidolon/footstep4.wav";
        actor.Stepc5 = "eidolon/footstep1.wav";
        actor.Steptype = FsTypecustom;
        if (Random() > 0.5f)
            actor.Skin = 1;
        actor.Health = 50000;
        actor.Gibhealth = -150;
        EidolonStart(actor);
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "eidolon/sight.wav", 1, AttnNorm);
        return true;
    }

    internal static void SpawnMonsterEidolonWavetrig(Ent self)
    {
        self.Solid = SolidNot;
        SetMovetype(self, MovetypeNone);
        self.Takedamage = DamageNo;
        SetSize(self, Vector3.Zero, Vector3.Zero);
    }
}
