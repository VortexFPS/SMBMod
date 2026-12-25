#nullable disable warnings
// Converted from common/monsters/monster/blister.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class BlisterScript
{
    internal const int AnimBlisterRun = 0;
    internal const int AnimBlisterWalk = 11;
    internal const int AnimBlisterStand = 24;
    internal const int AnimBlisterStunnedA = 49;
    internal const int AnimBlisterStunnedB = 59;
    internal const int AnimBlisterStunnedC = 69;

    internal static void BlisterGoopDrop(Ent self)
    {
        Ent item = SpawnEntity();
        item.Velocity = item.Velocity with { Z = 300 + (Random() * 100) };
        item.Velocity = item.Velocity with { X = Crandom() * 300 };
        item.Velocity = item.Velocity with { Y = Crandom() * 300 };
        item.Avelocity = V(100, 100, 100);
        item.Flags = FlItem;
        item.Solid = SolidTrigger;
        SetOrigin(item, self.Origin + V(0, 0, 24));
        SetMovetype(item, MovetypeToss);
        item.Classname = "BlisterGoop";
        SetModel(item, "progs/proj_amalgoop.mdl");
        SetSize(item, Vector3.Zero, Vector3.Zero);
        Vector3 goopSpin = Vector3.Zero;
        goopSpin.Y = (300 + Random() * 600);
        item.Avelocity = goopSpin;
        item.Skin = self.Skin;
        item.Dmg = 8;
        item.Projectiledeathtype = DeathType.Blister;
        SetTouch(item, AmalgamScript.AmalGoopTouch);
        SetThink(item, AmalgamScript.AmalGoopDie);
        float r = 12 + (Random() * 3);
        item.Nextthink = Time + r;
    }

    internal static void BlisterGoopSpam(Ent self, float dropCount)
    {
        for (int j = 0; j < dropCount; j += 1)
            BlisterGoopDrop(self);
    }

    internal static void SploderIdleNoise(Ent self)
    {
        if (Random() > 0.2f)
            return;
        float r = Random();
        if (r > 0.66f)
            PlaySound(self, ChVoice, "sploder/sploder_idle1.wav", 1, AttnIdle);
        else if (r > 0.33f)
            PlaySound(self, ChVoice, "sploder/sploder_idle2.wav", 1, AttnIdle);
        else
            PlaySound(self, ChVoice, "sploder/sploder_idle3.wav", 1, AttnIdle);
    }

    internal static bool SploderVisible(Ent self, Ent e)
    {
        return (!StatusActive(QuakeStatusEffectId.Invisibility, e) && Visible(self, e));
    }

    internal static void SploderForget(Ent self)
    {
        if (self.RadTime == 0)
            self.RadTime = Time + 30;
        if (Time < self.RadTime)
            return;
        if (!SploderVisible(self, self.Enemy))
        {
            if (SploderVisible(self, self.Oldenemy))
                self.Enemy = self.Oldenemy;
            else
                self.Enemy = World;
            self.Oldenemy = World;
        }
        if (!self.Enemy)
        {
            self.RadTime = 0;
            AiStand(self);
        }
    }

    internal static void SploderStand1(Ent self)
    {
        MonsterAnimate(self, AnimBlisterStand, 25, SploderStand1, SploderStand1);
        AiStand(self);
        switch (self.Walkframe + 1)
        {
            case 14:
                SploderIdleNoise(self);
                break;
        }
    }

    internal static void SploderStunnedA1(Ent self) { MonsterAnimate(self, AnimBlisterStunnedA, 9, SploderStunnedA1, SploderRun1); }
    internal static void SploderStunnedB1(Ent self) { MonsterAnimate(self, AnimBlisterStunnedB, 9, SploderStunnedB1, SploderRun1); }
    internal static void SploderStunnedC1(Ent self) { MonsterAnimate(self, AnimBlisterStunnedC, 9, SploderStunnedC1, SploderRun1); }

    internal static void SploderWalk1(Ent self)
    {
        MonsterAnimate(self, AnimBlisterWalk, 13, SploderWalk1, SploderWalk1);
        float mspeed = 3;
        switch (self.Walkframe + 1)
        {
            case 2:
                mspeed = 2;
                break;
            case 3:
                mspeed = 4;
                break;
            case 5:
                SploderIdleNoise(self);
                break;
            case 8:
                mspeed = 2;
                break;
            case 9:
                mspeed = 4;
                break;
            case 12:
                SploderIdleNoise(self);
                break;
        }
        AiWalk(self, mspeed);
    }

    internal static void Nmfast(Ent self, float frate)
    {
        if (Skill >= 2 && self.Health > 0 && self.Nextthink > 0)
            self.Nextthink = Time + frate;
    }

    internal static bool SploderCheckDistance(Ent self)
    {
        Vector3 offset = V(1, 1, 1);
        if (BoxesOverlap(self.Enemy.Absmin, self.Enemy.Absmax, self.Absmin - offset, self.Absmax + offset))
            return true;
        if (VLen((self.Enemy.Origin + self.Enemy.ViewOfs) - (self.Origin + self.ViewOfs)) < 80)
            return true;
        return false;
    }

    internal static void SploderScream(Ent self)
    {
        if (self.Cnt <= 0)
        {
            if (self.Style > 0)
                PlaySound(self, ChVoice, "sploder/sploder_scream.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "sploder/sploder_scream2.wav", 1, AttnNorm);
            self.Cnt = 6;
        }
        else
            self.Cnt -= 1;
    }

    internal static void SploderRun(Ent self, float dist)
    {
        if (!SploderCheckDistance(self))
        {
            AiRun(self, dist);
            SploderScream(self);
        }
        else
        {
            self.Health = 0;
            Killed(self, self, self, DeathType.Blister);
        }
    }

    internal static void SploderRun1(Ent self)
    {
        MonsterAnimate(self, AnimBlisterRun, 11, SploderRun1, SploderRun1);
        Nmfast(self, 0.075f);
        SploderRun(self, 28);
    }

    internal static void SploderPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        self.RadTime = Time + 60;
        if (self.PainFinished > Time)
            return;
        self.PainFinished = Time + 1.5f;
        if (Skill >= 2)
            BlisterGoopSpam(self, 2);
        if (self.Frame == 1 || self.Frame == 5 || self.Frame == 6 || self.Frame == 11)
            SploderStunnedA1(self);
        else if (self.Frame == 3 || self.Frame == 8 || self.Frame == 9)
            SploderStunnedB1(self);
        else if (self.Frame == 2 || self.Frame == 4 || self.Frame == 7 || self.Frame == 10)
            SploderStunnedC1(self);
        else if (self.Frame >= 11 && self.Frame <= 49)
            SploderStunnedA1(self);
        PlaySound(self, ChVoice, "sploder/sploder_pain.wav", 1, AttnNorm);
    }

    internal static void GibBloodBath(Ent self, float bloodsize)
    {
        Ent blood = SpawnEntity();
        SetThink(blood, XBlood01);
        blood.Nextthink = Time;
        switch (bloodsize)
        {
            case 3:
                SetModel(blood, "progs/s_blood_128x.spr");
                SetOrigin(blood, self.Origin + V(0, 0, 40));
                break;
            case 2:
                SetModel(blood, "progs/s_blood_96x.spr");
                SetOrigin(blood, self.Origin + V(0, 0, 32));
                break;
            case 1:
                SetModel(blood, "progs/s_blood_64x.spr");
                SetOrigin(blood, self.Origin + V(0, 0, 24));
                break;
            default:
                SetModel(blood, "progs/null.mdl");
                SetOrigin(blood, self.Origin);
                break;
        }
        SetSize(blood, Vector3.Zero, Vector3.Zero);
    }

    internal static void SploderExplode(Ent self)
    {
        PlaySound(self, ChVoice, "zombie/z_gib.wav", 1, AttnNorm);
        ThrowGib(self, self, "progs/gib3.mdl", self.Health);
        ThrowGib(self, self, "progs/gibs/gib_gen_1.mdl", self.Health);
        ThrowGib(self, self, "progs/gibs/gib_gen_2.mdl", self.Health);
        if (Random() > 0.5f)
            ThrowGib(self, self, "progs/gibs/gib_gen_3.mdl", self.Health);
        else
            ThrowGib(self, self, "progs/gibs/gib_gen_4.mdl", self.Health);
        if (Random() > 0.5f)
            ThrowGib(self, self, "progs/gibs/gib_gen_5.mdl", self.Health);
        else
            ThrowGib(self, self, "progs/gibs/gib_gen_6.mdl", self.Health);
        TRadiusDamage(self, self, 100, DeathType.Blister, self);
        PlaySound(self, ChanBody, "weapons/r_exp3.wav", 1, AttnNorm);
        GibBloodBath(self, 1);
        TeTarexplosion(self.Origin);
        Delete(self);
    }

    internal static void SploderDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        if (Skill >= 2)
            BlisterGoopSpam(self, 2);
        if (GetThink(self) == SploderExplode)
            return;
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                self.Enemy = attacker;
                SetThink(self, SploderExplode);
                self.Nextthink = Time + 0.05f;
                return;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        self.Enemy = attacker;
        SetThink(self, SploderExplode);
        self.Nextthink = Time + 0.05f;
        SetTouch(self, null);
        self.Takedamage = DamageNo;
    }

    internal static void SpawnMonsterSploder(Ent self) { MonsterStart(self, true, Monsters.Blister); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (actor.Health < 1)
            actor.Health = 40;
        actor.ThStand = SploderStand1;
        actor.ThWalk = SploderWalk1;
        actor.ThRun = SploderRun1;
        actor.ThDie = SploderDie;
        actor.ThPain = SploderPain;
        return true;
    }

    internal static void StarFire(QuakeMonsterScript? self, Ent actor, EntitySlot weaponentity)
    {
        QuakeMonsterScript? mon = Monsters.Boil;
        if (mon.StarFire is not null)
            mon.StarFire?.Invoke(mon, actor, weaponentity);
    }
}
