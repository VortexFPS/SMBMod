#nullable disable warnings
// Converted from common/monsters/monster/boglord.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class BoglordScript
{
    internal const int AnimBoglordStand = 0;
    internal const int AnimBoglordWalk = 17;
    internal const int AnimBoglordRun = 29;
    internal const int AnimBoglordSmash = 35;
    internal const int AnimBoglordSwingr = 47;
    internal const int AnimBoglordSwingl = 56;
    internal const int AnimBoglordMagic = 65;
    internal const int AnimBoglordPain = 77;
    internal const int AnimBoglordDeath = 83;
    internal const int MonBoglStrong = 1 << (1);

    internal static void BoglStand1(Ent self)
    {
        SetThink(self, BoglStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 17)
            self.Walkframe = 0;
        self.Frame = AnimBoglordStand + self.Walkframe;
        AiStand(self);
        if (self.Walkframe == 0 && Random() < 0.7f)
        {
            if (Random() > 0.5f)
                PlaySound(self, ChVoice, "boglord/idle1.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "boglord/idle2.wav", 1, AttnIdle);
        }
    }

    internal static void BoglWalk12(Ent self) { SetAnimofs(self, AnimBoglordWalk, 12, BoglWalk1); AiWalk(self, 7); }
    internal static void BoglWalk11(Ent self) { SetAnimofs(self, AnimBoglordWalk, 11, BoglWalk12); AiWalk(self, 7); }
    internal static void BoglWalk10(Ent self) { SetAnimofs(self, AnimBoglordWalk, 10, BoglWalk11); AiWalk(self, 9); }
    internal static void BoglWalk9(Ent self) { SetAnimofs(self, AnimBoglordWalk, 9, BoglWalk10); AiWalk(self, 13); }
    internal static void BoglWalk8(Ent self) { SetAnimofs(self, AnimBoglordWalk, 8, BoglWalk9); AiWalk(self, 3); }
    internal static void BoglWalk7(Ent self) { SetAnimofs(self, AnimBoglordWalk, 7, BoglWalk8); AiWalk(self, 8); MonsterFootstep(self, false); }
    internal static void BoglWalk6(Ent self) { SetAnimofs(self, AnimBoglordWalk, 6, BoglWalk7); AiWalk(self, 12); }
    internal static void BoglWalk5(Ent self) { SetAnimofs(self, AnimBoglordWalk, 5, BoglWalk6); AiWalk(self, 6); }
    internal static void BoglWalk4(Ent self) { SetAnimofs(self, AnimBoglordWalk, 4, BoglWalk5); AiWalk(self, 5); }
    internal static void BoglWalk3(Ent self) { SetAnimofs(self, AnimBoglordWalk, 3, BoglWalk4); AiWalk(self, 9); }
    internal static void BoglWalk2(Ent self) { SetAnimofs(self, AnimBoglordWalk, 2, BoglWalk3); AiWalk(self, 9); MonsterFootstep(self, false); }

    internal static void BoglWalk1(Ent self)
    {
        SetAnimofs(self, AnimBoglordWalk, 1, BoglWalk2);
        AiWalk(self, 10);
        if (Random() < 0.7f)
        {
            if (Random() > 0.5f)
                PlaySound(self, ChVoice, "boglord/idle1.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "boglord/idle2.wav", 1, AttnIdle);
        }
    }

    internal static void BoglRun6(Ent self) { SetAnimofs(self, AnimBoglordRun, 6, BoglRun1); AiRun(self, 20); }
    internal static void BoglRun5(Ent self) { SetAnimofs(self, AnimBoglordRun, 5, BoglRun6); AiRun(self, 24); MonsterFootstep(self, false); }
    internal static void BoglRun4(Ent self) { SetAnimofs(self, AnimBoglordRun, 4, BoglRun5); AiRun(self, 20); }
    internal static void BoglRun3(Ent self) { SetAnimofs(self, AnimBoglordRun, 3, BoglRun4); AiRun(self, 20); }
    internal static void BoglRun2(Ent self) { SetAnimofs(self, AnimBoglordRun, 2, BoglRun3); AiRun(self, 24); MonsterFootstep(self, false); }

    internal static void BoglRun1(Ent self)
    {
        SetAnimofs(self, AnimBoglordRun, 1, BoglRun2);
        AiRun(self, 20);
        if (Random() < 0.7f)
        {
            if (Random() > 0.5f)
                PlaySound(self, ChVoice, "boglord/idle1.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "boglord/idle2.wav", 1, AttnIdle);
        }
    }

    internal static void BoglCreateAttachment(Ent self)
    {
        if (!self.Attachment)
        {
            self.Attachment = SpawnEntity();
            self.Attachment.Owner = self;
            self.Attachment.Classname = "boglord_attachment";
            self.Attachment.Alpha = 0.85f;
        }
        if (!self.Attachment2)
        {
            self.Attachment2 = SpawnEntity();
            self.Attachment2.Owner = self;
            self.Attachment2.Classname = "boglord_attachment";
            self.Attachment2.Alpha = 0.85f;
        }
        if (!self.Attachment3)
        {
            self.Attachment3 = SpawnEntity();
            self.Attachment3.Owner = self;
            self.Attachment3.Classname = "boglord_attachment";
            self.Attachment3.Alpha = 1f;
        }
    }

    internal static void BoglFinishAttachment(Ent self)
    {
        if (self.Attachment)
        {
            SetModel(self.Attachment, "null");
            SetSize(self.Attachment, Vector3.Zero, Vector3.Zero);
        }
        if (self.Attachment2)
        {
            SetModel(self.Attachment2, "null");
            SetSize(self.Attachment2, Vector3.Zero, Vector3.Zero);
        }
        if (self.Attachment3)
        {
            SetModel(self.Attachment3, "null");
            SetSize(self.Attachment3, Vector3.Zero, Vector3.Zero);
        }
    }

    internal static void BoglRemoveAttachment(Ent self)
    {
        if (self.Attachment)
        {
            SetThink(self.Attachment, Delete);
            self.Attachment.Nextthink = Time + 0.1f;
            self.Attachment = World;
        }
        if (self.Attachment2)
        {
            SetThink(self.Attachment2, Delete);
            self.Attachment2.Nextthink = Time + 0.1f;
            self.Attachment2 = World;
        }
        if (self.Attachment3)
        {
            SetThink(self.Attachment3, Delete);
            self.Attachment3.Nextthink = Time + 0.1f;
            self.Attachment3 = World;
        }
    }

    internal static void BogLordMissileTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (toucher.Takedamage != 0)
            TDamage(toucher, self, self, 20, self.Projectiledeathtype);
        if (toucher.Monsterdef is not null && (toucher.Monsterdef.Spawnflags & MonsterBit.Undead) != 0)
            TDamage(toucher, self, self, 110, self.Projectiledeathtype);
        TRadiusDamage(self, self.Owner, 30, self.Projectiledeathtype, toucher);
        PlaySound(self, ChWeaponSingle, "boglord/slime_explode.wav", 1, AttnNorm);
        if ((self.Owner.Spawnflags & MonBoglStrong) == 0)
        {
            Vector3 giborg = self.Origin - 8 * Normalize(self.Velocity);
            float gibcnt = Rint(0.5f + Random() * 3);
            for (int j = 0; j < gibcnt; j += 1)
            {
                Ent gib = ThrowGib(self, toucher, "progs/proj_blord1s.mdl", gibcnt);
                SetOrigin(gib, giborg);
                gib.Frame = 9;
            }
        }
        TeExplosion(self.Origin);
        Delete(self);
    }

    internal static Ent BoglLaunchMissile(Ent self, Vector3 org, Vector3 dir, Vector3 avel, float pspeed)
    {
        Ent newmis = LaunchSpike(self, org, dir);
        newmis.Classname = "boglord_slime";
        SetTouch(newmis, BogLordMissileTouch);
        newmis.Projectiledeathtype = DeathType.Boglord;
        newmis.Poisonous = self.Poisonous;
        if ((self.Spawnflags & MonBoglStrong) != 0)
            CsqcProjectile(newmis, true, QuakeProjectileId.BoglordStrong, true);
        else
            CsqcProjectile(newmis, true, QuakeProjectileId.Boglord, true);
        newmis.Frame = 7;
        return newmis;
    }

    internal static void BoglThrowslime(Ent self, Vector3 leftofs, Vector3 rightofs)
    {
        Vector3 org = Vector3.Zero;
        Vector3 btarg = Vector3.Zero;
        Vector3 dir = Vector3.Zero;
        Vector3 avel = Vector3.Zero;
        BoglFinishAttachment(self);
        if (!self.Enemy || self.Health < 1)
            return;
        AiFace(self);
        MakeVectors(self.Angles);
        self.Effects |= EfMuzzleflash;
        float aspeed = 600;
        org = self.Origin + AttackVector(leftofs);
        btarg = self.Enemy.Origin + v_right * 8 - v_up * 8;
        dir = Normalize(btarg - org);
        avel.X = 100 + Random() * 200;
        avel.Y = 100 + Random() * 200;
        avel.Z = 100 + Random() * 200;
        BoglLaunchMissile(self, org, dir, avel, aspeed);
        org = self.Origin + AttackVector(rightofs);
        btarg = self.Enemy.Origin - v_right * 8 - v_up * 8;
        dir = Normalize(btarg - org);
        avel.X = 100 + Random() * 200;
        avel.Y = 100 + Random() * 200;
        avel.Z = 100 + Random() * 200;
        BoglLaunchMissile(self, org, dir, avel, aspeed);
    }

    internal static void BoglSlimeball(Ent self, Vector3 leftofs, Vector3 rightofs, float sbframe, float chfeet)
    {
        Vector3 org = Vector3.Zero;
        if (self.Health < 1)
            return;
        if (!self.Attachment)
            BoglCreateAttachment(self);
        if (sbframe == 0)
        {
            SetOrigin(self.Attachment, self.Origin);
            if ((self.Spawnflags & MonBoglStrong) != 0)
                SetModel(self.Attachment, "progs/proj_blord2b.mdl");
            else
                SetModel(self.Attachment, "progs/proj_blord1b.mdl");
            SetSize(self.Attachment, Vector3.Zero, Vector3.Zero);
            SetMovetype(self.Attachment, MovetypeNone);
            self.Attachment.Solid = SolidNot;
            SetOrigin(self.Attachment2, self.Origin);
            if ((self.Spawnflags & MonBoglStrong) != 0)
                SetModel(self.Attachment2, "progs/proj_blord2b.mdl");
            else
                SetModel(self.Attachment2, "progs/proj_blord1b.mdl");
            SetSize(self.Attachment2, Vector3.Zero, Vector3.Zero);
            SetMovetype(self.Attachment2, MovetypeNone);
            self.Attachment2.Solid = SolidNot;
        }
        AiCharge(self, chfeet);
        MakeVectors(self.Angles);
        org = self.Origin + AttackVector(leftofs);
        SetOrigin(self.Attachment, org);
        self.Attachment.Angles = self.Attachment.Angles with { Y = Rint(Random() * 359) };
        self.Attachment.Frame = sbframe;
        org = self.Origin + AttackVector(rightofs);
        SetOrigin(self.Attachment2, org);
        self.Attachment2.Angles = self.Attachment2.Angles with { Y = Rint(Random() * 359) };
        self.Attachment2.Frame = sbframe;
    }

    internal static void BoglSmash12(Ent self) { SetAnimofs(self, AnimBoglordSmash, 12, BoglRun1); AiCharge(self, 4); }
    internal static void BoglSmash11(Ent self) { SetAnimofs(self, AnimBoglordSmash, 11, BoglSmash12); AiCharge(self, 5); }
    internal static void BoglSmash10(Ent self) { SetAnimofs(self, AnimBoglordSmash, 10, BoglSmash11); AiCharge(self, 0); }

    internal static void BoglSmash9(Ent self)
    {
        SetAnimofs(self, AnimBoglordSmash, 9, BoglSmash10);
        BoglThrowslime(self, V(32, 24, 108), V(42, -18, 108));
    }

    internal static void BoglSmash8(Ent self)
    {
        SetAnimofs(self, AnimBoglordSmash, 8, BoglSmash9);
        BoglSlimeball(self, V(32, 24, 108), V(42, -18, 108), 6, 0);
    }

    internal static void BoglSmash7(Ent self)
    {
        SetAnimofs(self, AnimBoglordSmash, 7, BoglSmash8);
        BoglSlimeball(self, V(-24, 20, 114), V(-26, -14, 124), 5, 0);
    }

    internal static void BoglSmash6(Ent self)
    {
        SetAnimofs(self, AnimBoglordSmash, 6, BoglSmash7);
        BoglSlimeball(self, V(-58, 20, 109), V(-62, -17, 110), 4, 1);
    }

    internal static void BoglSmash5(Ent self)
    {
        SetAnimofs(self, AnimBoglordSmash, 5, BoglSmash6);
        BoglSlimeball(self, V(-58, 30, 114), V(-60, -30, 114), 3, 4);
    }

    internal static void BoglSmash4(Ent self)
    {
        SetAnimofs(self, AnimBoglordSmash, 4, BoglSmash5);
        BoglSlimeball(self, V(-34, 48, 122), V(-34, -48, 124), 2, 5);
    }

    internal static void BoglSmash3(Ent self)
    {
        SetAnimofs(self, AnimBoglordSmash, 3, BoglSmash4);
        BoglSlimeball(self, V(-5, 66, 102), V(2, -58, 104), 1, 6);
    }

    internal static void BoglSmash2(Ent self)
    {
        SetAnimofs(self, AnimBoglordSmash, 2, BoglSmash3);
        BoglSlimeball(self, V(21, 70, 60), V(32, -53, 64), 0, 6);
        MonsterFootstep(self, false);
    }

    internal static void BoglSmash1(Ent self)
    {
        SetAnimofs(self, AnimBoglordSmash, 1, BoglSmash2);
        AiCharge(self, 2);
        float r = Random();
        if (r < 0.33f)
            PlaySound(self, ChVoice, "boglord/melee1.wav", 1, AttnNorm);
        else if (r < 0.66f)
            PlaySound(self, ChVoice, "boglord/melee2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "boglord/melee3.wav", 1, AttnNorm);
    }

    internal static Ent BlordLaunchProjectile(Ent self, Vector3 org, Vector3 dir, float pspeed)
    {
        Ent newmis = LaunchSpike(self, org, dir);
        newmis.Classname = "boglord_bolt";
        newmis.Projectiledeathtype = DeathType.Boglord;
        newmis.Velocity = dir * pspeed;
        newmis.Dmg = 20;
        if ((self.Spawnflags & MonBoglStrong) != 0)
            SetModel(newmis, "progs/proj_blordbolt2.mdl");
        else
            SetModel(newmis, "progs/proj_blordbolt1.mdl");
        newmis.Angles = VecToAngles(newmis.Velocity);
        newmis.Poisonous = self.Poisonous;
        return newmis;
    }

    internal static void BoglLightning(Ent self)
    {
        Vector3 org = Vector3.Zero;
        Vector3 dir = Vector3.Zero;
        Vector3 vec = Vector3.Zero;
        if (self.Health < 1)
            return;
        AiFace(self);
        self.Effects |= EfMuzzleflash;
        float aspeed = 700;
        PlaySound(self, ChWeaponSingle, "boglord/bolt_fire.wav", 1, AttnNorm);
        MakeVectors(self.Angles);
        org = self.Pos3 + RandomVec() * 10;
        vec = v_right * (Crandom() * (20 + Random() * 50));
        dir = Normalize((self.Enemy.Origin + vec) - org);
        BlordLaunchProjectile(self, org, dir, aspeed);
        org = self.Pos3 + RandomVec() * 10;
        vec = v_right * (Crandom() * (20 + Random() * 50));
        dir = Normalize((self.Enemy.Origin + vec) - org);
        BlordLaunchProjectile(self, org, dir, aspeed);
    }

    internal static void BoglCasting(Ent self, Vector3 leftofs, Vector3 rightofs, float sbframe)
    {
        if (self.Health < 1)
            return;
        if (!self.Attachment)
            BoglCreateAttachment(self);
        if (sbframe == 0)
        {
            SetOrigin(self.Attachment, self.Origin);
            if ((self.Spawnflags & MonBoglStrong) != 0)
                SetModel(self.Attachment, "progs/proj_blordbeam2.mdl");
            else
                SetModel(self.Attachment, "progs/proj_blordbeam1.mdl");
            SetSize(self.Attachment, Vector3.Zero, Vector3.Zero);
            SetMovetype(self.Attachment, MovetypeNone);
            self.Attachment.Solid = SolidNot;
            self.Attachment.Frame = 1;
            SetOrigin(self.Attachment2, self.Origin);
            if ((self.Spawnflags & MonBoglStrong) != 0)
                SetModel(self.Attachment2, "progs/proj_blordbeam2.mdl");
            else
                SetModel(self.Attachment2, "progs/proj_blordbeam1.mdl");
            SetSize(self.Attachment2, Vector3.Zero, Vector3.Zero);
            SetMovetype(self.Attachment2, MovetypeNone);
            self.Attachment2.Solid = SolidNot;
            self.Attachment2.Frame = 1;
            SetOrigin(self.Attachment3, self.Origin);
            if ((self.Spawnflags & MonBoglStrong) != 0)
                SetModel(self.Attachment3, "progs/proj_blord2b.mdl");
            else
                SetModel(self.Attachment3, "progs/proj_blord1b.mdl");
            SetSize(self.Attachment3, Vector3.Zero, Vector3.Zero);
            SetMovetype(self.Attachment3, MovetypeNone);
            self.Attachment3.Solid = SolidNot;
        }
        AiFace(self);
        MakeVectors(self.Angles);
        self.Pos1 = self.Origin + AttackVector(leftofs);
        self.Pos2 = self.Origin + AttackVector(rightofs);
        Vector3 dir = Normalize(self.Pos2 - self.Pos1);
        Vector3 tang = VecToAngles(dir);
        float midpoint = VLen(self.Pos2 - self.Pos1) * 0.5f;
        self.Pos3 = self.Pos1 + (dir * midpoint);
        SetOrigin(self.Attachment, self.Pos1 + (dir * 16));
        SetOrigin(self.Attachment2, self.Pos2 - (dir * 16));
        self.Attachment2.Angles = tang;
        self.Attachment.Angles = self.Attachment2.Angles;
        SetOrigin(self.Attachment3, self.Pos3);
        self.Attachment3.Angles = self.Attachment3.Angles with { Y = Rint(Random() * 359) };
        self.Attachment3.Frame = sbframe + 8;
        TeExplosion2(self.Pos1, 5 + Random() * 5, 1);
        TeExplosion2(self.Pos2, 5 + Random() * 5, 1);
    }

    internal static void BoglMagic12(Ent self) { SetAnimofs(self, AnimBoglordMagic, 12, BoglRun1); }
    internal static void BoglMagic11(Ent self) { SetAnimofs(self, AnimBoglordMagic, 11, BoglMagic12); }
    internal static void BoglMagic10(Ent self) { SetAnimofs(self, AnimBoglordMagic, 10, BoglMagic11); BoglLightning(self); MonsterFootstep(self, false); }
    internal static void BoglMagic9(Ent self) { SetAnimofs(self, AnimBoglordMagic, 9, BoglMagic10); BoglLightning(self); }

    internal static void BoglMagic6(Ent self)
    {
        SetAnimofs(self, AnimBoglordMagic, 6, BoglMagic9);
        BoglLightning(self);
        BoglFinishAttachment(self);
        float peffect = (self.Spawnflags & MonBoglStrong) != 0 ? ExplodeMed : ExplodePoisonMed;
        SpawnExplosion(peffect, self.Pos3, "boglord/slime_explode.wav");
    }

    internal static void BoglMagic5(Ent self)
    {
        SetAnimofs(self, AnimBoglordMagic, 5, BoglMagic6);
        BoglCasting(self, V(-3, 34, 119), V(19, -15, 110), 3);
    }

    internal static void BoglMagic4(Ent self)
    {
        SetAnimofs(self, AnimBoglordMagic, 4, BoglMagic5);
        BoglCasting(self, V(-28, 48, 100), V(6, 3, 110), 2);
        MonsterFootstep(self, false);
    }

    internal static void BoglMagic3(Ent self) { SetAnimofs(self, AnimBoglordMagic, 3, BoglMagic4); BoglCasting(self, V(-16, 50, 95), V(11, 0, 108), 1); }
    internal static void BoglMagic2(Ent self) { SetAnimofs(self, AnimBoglordMagic, 2, BoglMagic3); BoglCasting(self, V(0, 53, 86), V(21, -10, 102), 0); }

    internal static void BoglMagic1(Ent self)
    {
        SetAnimofs(self, AnimBoglordMagic, 1, BoglMagic2);
        AiFace(self);
        self.PainFinished = Time + 1;
        PlaySound(self, ChWeaponSingle, "boglord/attack2.wav", 1, AttnNorm);
    }

    internal static void BoglPain1(Ent self) { MonsterAnimate(self, AnimBoglordPain, 6, BoglPain1, BoglRun1); }

    internal static void BoglPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        self.PainFinished = Time + 1;
        BoglFinishAttachment(self);
        if (self.Health <= 0)
            return;
        if (Random() < 0.5f)
            PlaySound(self, ChVoice, "boglord/pain1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "boglord/pain2.wav", 1, AttnNorm);
        if (Random() * 400 > damage)
            return;
        BoglPain1(self);
    }

    internal static void BoglDeath1(Ent self) { MonsterAnimate(self, AnimBoglordDeath, 11, BoglDeath1, CorpseThink); }

    internal static void BoglordExplode(Ent self)
    {
        TRadiusDamage(self, self, self.Dmg, DeathType.Boglord, self);
        TeExplosion(self.Origin);
        SpawnExplosion(ExplodeSmall, self.Origin, "weapons/r_exp3b.wav");
        if ((self.Spawnflags & MonBoglStrong) != 0)
        {
            ThrowGib(self, self.Enemy, "progs/h_boglordb.mdl", self.Health);
            ThrowGib(self, self.Enemy, "progs/gib_blclaw1b.mdl", self.Health);
            ThrowGib(self, self.Enemy, "progs/gib_blclaw2b.mdl", self.Health);
            ThrowGib(self, self.Enemy, "progs/gib_blfoot1b.mdl", self.Health);
            ThrowGib(self, self.Enemy, "progs/gib_blfoot2b.mdl", self.Health);
        }
        else
        {
            ThrowGib(self, self.Enemy, "progs/h_boglord.mdl", self.Health);
            ThrowGib(self, self.Enemy, "progs/gib_blclaw1.mdl", self.Health);
            ThrowGib(self, self.Enemy, "progs/gib_blclaw2.mdl", self.Health);
            ThrowGib(self, self.Enemy, "progs/gib_blfoot1.mdl", self.Health);
            ThrowGib(self, self.Enemy, "progs/gib_blfoot2.mdl", self.Health);
        }
        Delete(self);
    }

    internal static void BoglDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        BoglFinishAttachment(self);
        BoglRemoveAttachment(self);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        if (killedType == KilledNormal && self.DmgTake > (self.MaxHealth * 0.6f))
            killedType = KilledGibbed;
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                SetThink(self, BoglordExplode);
                self.Nextthink = Time;
                self.Enemy = inflictor;
                self.Solid = SolidNot;
                return;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "boglord/death1.wav", 1, AttnNorm);
        self.Solid = SolidNot;
        BoglDeath1(self);
    }

    internal static bool BogLordCheckAttack(Ent self)
    {
        float achance = 0f;
        if (self.AttackRage > 0)
        {
            if (Time > self.AttackFinished && self.EnemyVisible)
            {
                if (self.AttackRage > Random())
                {
                    self.AttackState = AsMelee;
                    self.StartMelee();
                    return true;
                }
                else
                    self.AttackState = AsMissile;
                return true;
            }
        }
        if (VLen(self.Enemy.Origin - self.Origin) < 200 && CanDamage(self.Enemy, self))
        {
            if ((self.Spawnflags & MonBoglStrong) != 0)
                achance = Random();
            else
                achance = 0.1f + (Skill * 0.1f);
            if (Random() < achance)
                self.AttackState = AsMissile;
            else
            {
                self.AttackState = AsMelee;
                self.StartMelee();
            }
            self.AttackFinished = Time + (1 + 2 * Random());
            return true;
        }
        if (Time < self.AttackFinished)
            return false;
        Ent targ = self.Enemy;
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        if (VLen(spot1 - spot2) > 600)
            return false;
        TraceLine(spot1, spot2, 0, self);
        if (trace_inopen && trace_inwater)
            return false;
        bool drivingCheck = true;
        if (trace_ent != targ && drivingCheck)
            return false;
        if ((self.Spawnflags & MonBoglStrong) != 0)
            achance = Random();
        else
            achance = 0f + (Skill * 0.2f);
        if (Random() < achance)
            self.AttackState = AsMissile;
        else
        {
            self.AttackState = AsMelee;
            self.StartMelee();
        }
        self.AttackFinished = Time + (1 + 2 * Random());
        return true;
    }

    internal static void SpawnMonsterBoglord(Ent self) { MonsterStart(self, true, Monsters.BogLord); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (actor.AttackRage <= 0)
            actor.AttackRage = 0;
        if (actor.AttackRage >= 1)
            actor.AttackRage = 1;
        if ((actor.Spawnflags & MonBoglStrong) != 0)
        {
            actor.Health = 2000;
            actor.Skin = 1;
            actor.Poisonous = false;
        }
        else
        {
            actor.Health = 1600;
            actor.Skin = 0;
            actor.Poisonous = true;
        }
        actor.Gibhealth = -60;
        actor.ThStand = BoglStand1;
        actor.ThWalk = BoglWalk1;
        actor.ThRun = BoglRun1;
        actor.ThDie = BoglDie;
        actor.ThMelee = BoglSmash1;
        actor.ThMissile = BoglMagic1;
        actor.ThPain = BoglPain;
        actor.Checkattack = BogLordCheckAttack;
        actor.Steptype = FsTypelarge;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "boglord/sight.wav", 1, AttnNorm);
        return true;
    }
}
