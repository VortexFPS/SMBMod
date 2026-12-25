#nullable disable warnings
// Converted from common/monsters/monster/arachnofloyd.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class ArachnofloydScript
{
    internal const int AnimArachnofloydWalk = 0;
    internal const int AnimArachnofloydIdle = 14;
    internal const int AnimArachnofloydPaina = 41;
    internal const int AnimArachnofloydPainb = 50;
    internal const int AnimArachnofloydLeap = 69;
    internal const int AnimArachnofloydLight = 80;
    internal const int AnimArachnofloydDeath = 91;

    internal static void ArfStep(Ent self, float num)
    {
        if (num == 1)
            PlaySound(self, 5, "arachnofloyd/step1.wav", 1, 1.5f);
        else
            PlaySound(self, 5, "arachnofloyd/step2.wav", 1, 1.5f);
    }

    internal static void ArfWhirr(Ent self) { PlaySound(self, ChanBody, "arachnofloyd/whirr1.wav", 1, AttnIdle); }

    internal static void CheckOnground(Ent self)
    {
        if (IsOnGround(self))
            SetTouch(self, null);
    }

    internal static void ArfStand1(Ent self)
    {
        SetThink(self, ArfStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 27)
            self.Walkframe = 0;
        self.Frame = AnimArachnofloydIdle + self.Walkframe;
        if (self.Walkframe == 0 && Random() < 0.2f)
        {
            if (Random() < 0.1f)
                PlaySound(self, ChVoice, "arachnofloyd/idle1.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "arachnofloyd/idle2.wav", 1, AttnIdle);
        }
        AiStand(self);
    }

    internal static void ArfWalk1(Ent self)
    {
        MonsterAnimate(self, AnimArachnofloydWalk, 14, ArfWalk1, ArfWalk1);
        float mspeed = 10;
        switch (self.Walkframe + 1)
        {
            case 2:
                mspeed = 4;
                ArfWhirr(self);
                break;
            case 3:
                mspeed = 2;
                break;
            case 4:
                mspeed = 0;
                ArfStep(self, 1);
                break;
            case 5:
                mspeed = 4;
                break;
            case 6:
                mspeed = 8;
                break;
            case 7:
                mspeed = 8;
                break;
            case 8:
                mspeed = 8;
                break;
            case 9:
                mspeed = 8;
                break;
            case 10:
                mspeed = 8;
                ArfWhirr(self);
                break;
            case 11:
                mspeed = 4;
                break;
            case 12:
                mspeed = 2;
                ArfStep(self, 2);
                break;
            case 13:
                mspeed = 0;
                break;
            case 14:
                mspeed = 4;
                break;
        }
        AiWalk(self, mspeed);
    }

    internal static void ArfRunFr(Ent self, float dist) { CheckOnground(self); AiRun(self, dist); self.Nextthink = Time + 0.075f; }

    internal static void ArfRun1(Ent self)
    {
        MonsterAnimate(self, AnimArachnofloydWalk, 14, ArfRun1, ArfRun1);
        float mspeed = 12;
        switch (self.Walkframe + 1)
        {
            case 1:
                ArfWhirr(self);
                break;
            case 2:
                mspeed = 8;
                break;
            case 3:
                mspeed = 4;
                break;
            case 4:
                mspeed = 0;
                ArfStep(self, 1);
                break;
            case 5:
                mspeed = 0;
                break;
            case 6:
                mspeed = 4;
                break;
            case 7:
                mspeed = 12;
                break;
            case 8:
                mspeed = 12;
                break;
            case 9:
                mspeed = 12;
                ArfWhirr(self);
                break;
            case 10:
                mspeed = 12;
                break;
            case 11:
                mspeed = 6;
                break;
            case 12:
                mspeed = 2;
                ArfStep(self, 2);
                break;
            case 13:
                mspeed = 0;
                break;
            case 14:
                mspeed = 6;
                break;
        }
        ArfRunFr(self, mspeed);
    }

    internal static void ArfPaina1(Ent self) { MonsterAnimate(self, AnimArachnofloydPaina, 9, ArfPaina1, ArfRun1); }
    internal static void ArfPainb1(Ent self) { MonsterAnimate(self, AnimArachnofloydPainb, 19, ArfPainb1, ArfRun1); }

    internal static void ArfPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (Random() * 200 > damage)
            return;
        self.PainFinished = Time + 2;
        if (Random() < 0.5f)
        {
            self.Nextthink = Time;
            SetThink(self, ArfPaina1);
            PlaySound(self, ChVoice, "arachnofloyd/pain1.wav", 1, AttnNorm);
        }
        else
        {
            self.Nextthink = Time;
            SetThink(self, ArfPainb1);
            PlaySound(self, ChVoice, "arachnofloyd/pain2.wav", 1, AttnNorm);
        }
    }

    internal static void ArfExplode(Ent self)
    {
        PlaySound(self, ChVoice, "arachnofloyd/death1.wav", 1, AttnNorm);
        ThrowGib(self, self, "progs/h_arach.mdl", self.Health);
        ThrowGib(self, self, "progs/fgib1.mdl", self.Health);
        ThrowGib(self, self, "progs/fgib1.mdl", self.Health);
        ThrowGib(self, self, "progs/fgib1.mdl", self.Health);
        ThrowGib(self, self, "progs/fgib1.mdl", self.Health);
        ThrowGib(self, self, "progs/fgib1.mdl", self.Health);
        Ent exp = SpawnEntity();
        exp.Nextthink = Time;
        SetThink(exp, SExplode1);
        SetModel(exp, "progs/s_explod.spr");
        SetSize(exp, Vector3.Zero, Vector3.Zero);
        SetOrigin(exp, self.Origin);
        Delete(self);
    }

    internal static void ArfDie1(Ent self) { MonsterAnimate(self, AnimArachnofloydDeath, 23, ArfDie1, ArfExplode); }

    internal static void ArfDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                ArfExplode(self);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        self.Solid = SolidNot;
        PlaySound(self, ChVoice, "arachnofloyd/death2.wav", 1, AttnNorm);
        ArfDie1(self);
    }

    internal static void ArfTouchJump(Ent self, Ent toucher)
    {
        if (IsPlayer(toucher) && toucher.PainFinished > Time)
            return;
        if (toucher.Takedamage != 0)
        {
            TDamage(toucher, self, self, 60, DeathType.Arachnofloyd);
            toucher.PainFinished = Time + 1;
        }
    }

    internal static void ArfLeap1(Ent self)
    {
        MonsterAnimate(self, AnimArachnofloydLeap, 11, ArfLeap1, ArfRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                self.YawSpeed = 30;
                AiFace(self);
                break;
            case 2:
            case 3:
            case 4:
            case 5:
                AiFace(self);
                break;
            case 6:
                AiFace(self);
                self.YawSpeed = 20;
                PlaySound(self, ChVoice, "arachnofloyd/leap.wav", 0.7f, AttnNorm);
                FixedMakeVectors(self.Angles);
                UnsetOnGround(self);
                self.Velocity = v_forward * 400;
                self.Velocity = self.Velocity with { Z = self.Velocity.Z + 275 };
                SetTouch(self, ArfTouchJump);
                break;
            case 7:
            case 8:
            case 9:
            case 10:
                CheckOnground(self);
                break;
            case 11:
                self.AttackFinished = Time + 2;
                CheckOnground(self);
                break;
        }
    }

    internal static void ArfFireLightning(Ent self, float offs)
    {
        float cont = ModQ1bspSuperContentsFromNativeContents(PointContents(self.Origin));
        if (((int)cont & DpcontentsLiquidsmask) != 0)
        {
            TRadiusDamage(self, self, 35 * 8, DeathType.Discharge, World);
            return;
        }
        self.Effects |= EfMuzzleflash;
        MakeVectors(self.Angles);
        Vector3 org = self.Origin + v_right * offs * 32 + v_forward * 24 + V(0, 0, 24);
        Vector3 org2 = self.Origin + v_right * offs * 32 + v_forward * 24 + V(0, 0, 24);
        Vector3 dir = self.Enemy.Origin - org;
        dir = Normalize(dir);
        TraceLine(org, org + dir * 300, 1, self);
        SendCSQCLightningBeam(org2, trace_endpos);
        LightningDamage(org, trace_endpos, self, 8, DeathType.Arachnofloyd);
    }

    internal static void ArfChargeLightning(Ent self, float fr)
    {
        self.Effects |= EfMuzzleflash;
        MakeVectors(self.Sibling.Angles);
        self.Sibling.Origin = self.Origin + v_forward * 48 + v_up * -56 + v_right * -12;
        SetOrigin(self.Sibling, self.Sibling.Origin);
        self.Sibling.Angles = self.Angles;
        if (fr == 1)
            PlaySound(self, ChWeaponSingle, "misc/power.wav", 1, AttnNorm);
    }

    internal static void ArfLightningRemove(Ent lt)
    {
        if (lt.Owner.Sibling == lt)
            lt.Owner.Sibling = World;
        Delete(lt);
    }

    internal static void ArfLightningThink(Ent self)
    {
        if (Time > self.AttackFinished)
        {
            ArfLightningRemove(self);
            return;
        }
        if (self.Frame >= 2)
            self.Frame = 0;
        else
            self.Frame += 1;
        self.Nextthink = Time + 0.05f;
    }

    internal static void ArfLight1(Ent self)
    {
        MonsterAnimate(self, AnimArachnofloydLight, 11, ArfLight1, ArfRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                AiFace(self);
                if (!self.Sibling)
                    self.Sibling = SpawnEntity();
                self.Sibling.Owner = self;
                self.Sibling.Nextthink = Time + 0.05f;
                SetThink(self.Sibling, ArfLightningThink);
                self.Sibling.AttackFinished = Time + 0.7f;
                SetModel(self.Sibling, "progs/s_light.mdl");
                ArfChargeLightning(self, 1);
                break;
            case 2:
                AiFace(self);
                ArfChargeLightning(self, 2);
                break;
            case 3:
                AiFace(self);
                ArfChargeLightning(self, 1);
                break;
            case 4:
                AiFace(self);
                ArfChargeLightning(self, 2);
                break;
            case 5:
                AiFace(self);
                ArfChargeLightning(self, 1);
                break;
            case 6:
                AiFace(self);
                ArfChargeLightning(self, 2);
                break;
            case 7:
                AiFace(self);
                PlaySound(self, ChWeaponSingle, "shambler/sboom.wav", 1, AttnNorm);
                ArfFireLightning(self, 1);
                break;
            case 8:
                AiFace(self);
                ArfFireLightning(self, -1);
                break;
            case 9:
                AiFace(self);
                ArfFireLightning(self, 1);
                break;
            case 10:
                AiFace(self);
                ArfFireLightning(self, -1);
                break;
            case 11:
                AiFace(self);
                ArfFireLightning(self, 1);
                self.AttackFinished = Time + 3.25f;
                break;
        }
    }

    internal static bool ArfCheckAttack(Ent self)
    {
        if (self.EnemyRange == RangeMelee)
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
        if (VLen(spot1 - spot2) > 600)
            return false;
        TraceLine(spot1, spot2, 0, self);
        if (trace_inopen && trace_inwater)
            return false;
        if (trace_ent != targ)
            return false;
        self.AttackState = AsMissile;
        self.AttackFinished = Time + (2 * 2 * Random());
        return true;
    }

    internal static void SpawnMonsterArachnofloyd(Ent self) { MonsterStart(self, true, Monsters.Arachnofloyd); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 600;
        actor.Gibhealth = -60;
        actor.ThStand = ArfStand1;
        actor.ThWalk = ArfWalk1;
        actor.ThRun = ArfRun1;
        actor.ThMissile = ArfLight1;
        actor.ThMelee = ArfLeap1;
        actor.ThPain = ArfPain;
        actor.ThDie = ArfDie;
        actor.Checkattack = ArfCheckAttack;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "arachnofloyd/sight.wav", 1, AttnNorm);
        return true;
    }
}
