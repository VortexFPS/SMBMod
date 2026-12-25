#nullable disable warnings
// Converted from common/monsters/monster/demon_eye.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class DemonEyeScript
{
    internal static void DemonEyeAnim(Ent self)
    {
        if (Time < self.AnimFinished)
            return;
        self.AnimFinished = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe > 10)
            self.Walkframe = 0;
        self.Frame = self.Walkframe;
    }

    internal static void DemonEyeMove(Ent self, Ent targ, float velmax, float turnrate)
    {
        float vel = VLen(self.Velocity);
        if (vel == 0)
            vel = 1;
        if (targ)
        {
            Vector3 newdir = AiSteerto(self, CenterOrViewOfs(targ), turnrate);
            self.Velocity = newdir * vel;
        }
        AiAccelerate(self, FrameTime, Normalize(self.Velocity), vel, velmax, 0.25f);
    }

    internal static void DemonEyeBrake(Ent self, float brakespeed)
    {
        Vector3 dir = Normalize(self.Velocity);
        brakespeed = Max(0, VLen(self.Velocity) - brakespeed);
        self.Velocity = dir * brakespeed;
    }

    internal static void DemonEyeCheckenemy(Ent self)
    {
        bool nyxInvis = (self.Enemy.MChampion == "Nyx" && self.Enemy.StatNyxInvis);
        if (WasFreed(self.Enemy) || self.Enemy.Health <= 0 || (self.Charmed && (self.Charmer == self.Enemy)) || (self.Enemy.Flags & FlNotarget) != 0 || nyxInvis)
        {
            self.Enemy = World;
            if (self.Charmed)
                return;
            nyxInvis = (self.Oldenemy.MChampion == "Nyx" && self.Oldenemy.StatNyxInvis);
            if (self.Oldenemy.Health > 0 && (self.Oldenemy.Flags & FlNotarget) == 0 && !StatusActive(QuakeStatusEffectId.Invisibility, self.Oldenemy) && !nyxInvis)
                self.Enemy = self.Oldenemy;
        }
    }

    internal static void DemonEyeThink(Ent self)
    {
        self.Nextthink = Time;
        SetThink(self, DemonEyeThink);
        DemonEyeAnim(self);
        if (self.Enemy)
            DemonEyeCheckenemy(self);
        else
            FindTarget(self);
        if (self.Enemy)
            self.Goalentity = self.Enemy;
        else if (self.Charmed)
            self.Goalentity = self.Charmer;
        else if (self.Movetarget)
            self.Goalentity = self.Movetarget;
        else if (self.Goalentity.Classname != "path_corner")
            self.Goalentity = self.Owner ? self.Owner : World;
        float myspeed = self.Enemy ? Cvars.DemonEyeSpeedChase : Cvars.DemonEyeSpeedIdle;
        if (self.Goalentity)
            DemonEyeMove(self, self.Goalentity, myspeed, Cvars.DemonEyeTurnrate);
        else
            DemonEyeBrake(self, Cvars.DemonEyeSpeedBrake);
        if (VLen(self.Velocity) > 0)
            self.Angles = VecToAngles(self.Velocity);
    }

    internal static void DemonEyeTouch(Ent self, Ent toucher)
    {
        if ((toucher.Flags & FlProjectile) != 0)
            return;
        if (Time < toucher.HurtAntispam)
            return;
        if (toucher.Takedamage == 0 || !DamageValidTarget(toucher, self))
            return;
        if (toucher == self.Owner || toucher.Owner == self)
            return;
        toucher.HurtAntispam = Time + 0.2f;
        float damage = 8 + (Random() * 4) + (Random() * 2);
        TDamage(toucher, self, self, damage, DeathType.DemonEye);
    }

    internal static void DemonEyeGib(Ent self, Ent inflictor)
    {
        PlaySound(self, ChVoice, "demon_eye/death.wav", 1, AttnNorm);
        ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
        ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
        ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
        ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
    }

    internal static void DemonEyeDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                DemonEyeGib(self, inflictor);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        DemonEyeGib(self, inflictor);
        Delete(self);
    }

    internal static void DemonEyePain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        PlaySound(self, ChanBody, "demon_eye/pain.wav", 1, AttnNorm);
        self.PainFinished = Time + 0.2f;
    }

    internal static void SpawnMonsterDemonEye(Ent self) { MonsterStart(self, true, Monsters.DemonEye); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Skin = Bound(0, Floor(Random() * 5), 4);
        actor.Health = 75;
        actor.ThStand = DemonEyeThink;
        actor.ThWalk = DemonEyeThink;
        actor.ThRun = DemonEyeThink;
        actor.ThPain = DemonEyePain;
        actor.ThDie = DemonEyeDie;
        SetTouch(actor, DemonEyeTouch);
        SetMovetype(actor, MovetypeBouncemissile);
        actor.Solid = SolidCorpse;
        return true;
    }
}
