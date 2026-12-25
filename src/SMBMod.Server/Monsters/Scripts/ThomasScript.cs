#nullable disable warnings
// Converted from common/monsters/monster/thomas.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class ThomasScript
{
    internal const int AnimThomasStand = 0;
    internal const int AnimThomasWalk = 13;
    internal const int AnimThomasRun = 21;
    internal const int AnimThomasLeap = 27;
    internal const int AnimThomasPain = 39;
    internal const int AnimThomasDeath = 45;
    internal const int AnimThomasAttacka = 54;

    internal static void ThomasStand1(Ent self)
    {
        SetThink(self, ThomasStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 12)
            self.Walkframe = 0;
        self.Frame = self.Walkframe + 1;
        AiStand(self);
        ThomasHitbox(self);
    }

    internal static void ThomasWalk8(Ent self) { SetAnimofs(self, AnimThomasWalk, 8, ThomasWalk1); AiWalk(self, 10); ThomasHitbox(self); }
    internal static void ThomasWalk7(Ent self) { SetAnimofs(self, AnimThomasWalk, 7, ThomasWalk8); AiWalk(self, 10); ThomasHitbox(self); }
    internal static void ThomasWalk6(Ent self) { SetAnimofs(self, AnimThomasWalk, 6, ThomasWalk7); AiWalk(self, 6); ThomasHitbox(self); }
    internal static void ThomasWalk5(Ent self) { SetAnimofs(self, AnimThomasWalk, 5, ThomasWalk6); AiWalk(self, 4); ThomasHitbox(self); }
    internal static void ThomasWalk4(Ent self) { SetAnimofs(self, AnimThomasWalk, 4, ThomasWalk5); AiWalk(self, 7); ThomasHitbox(self); }
    internal static void ThomasWalk3(Ent self) { SetAnimofs(self, AnimThomasWalk, 3, ThomasWalk4); AiWalk(self, 6); ThomasHitbox(self); }
    internal static void ThomasWalk2(Ent self) { SetAnimofs(self, AnimThomasWalk, 2, ThomasWalk3); AiWalk(self, 6); ThomasHitbox(self); }

    internal static void ThomasWalk1(Ent self)
    {
        SetAnimofs(self, AnimThomasWalk, 1, ThomasWalk2);
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "thomas/idle.wav", 1, AttnIdle);
        AiWalk(self, 8);
    }

    internal static void ThomasRun6(Ent self) { SetAnimofs(self, AnimThomasStand, 6, ThomasRun1); AiRun(self, 36); ThomasHitbox(self); }
    internal static void ThomasRun5(Ent self) { SetAnimofs(self, AnimThomasStand, 5, ThomasRun6); AiRun(self, 15); ThomasHitbox(self); }
    internal static void ThomasRun4(Ent self) { SetAnimofs(self, AnimThomasStand, 4, ThomasRun5); AiRun(self, 20); ThomasHitbox(self); }
    internal static void ThomasRun3(Ent self) { SetAnimofs(self, AnimThomasStand, 3, ThomasRun4); AiRun(self, 36); ThomasHitbox(self); }
    internal static void ThomasRun2(Ent self) { SetAnimofs(self, AnimThomasStand, 2, ThomasRun3); AiRun(self, 15); ThomasHitbox(self); }

    internal static void ThomasRun1(Ent self)
    {
        SetAnimofs(self, AnimThomasStand, 1, ThomasRun2);
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "thomas/idle.wav", 1, AttnIdle);
        AiRun(self, 20);
        ThomasHitbox(self);
    }

    internal static void ThomasHitbox(Ent self)
    {
        if (self.Health < 1 || GetTouch(self) is null)
            return;
        Vector3 emin = self.Absmin;
        Vector3 emax = self.Absmax;
        emin -= V(16, 16, 1);
        emax += V(16, 16, 1);
        foreach (Ent it in InBox(emin, emax))
        {
            if (it == self)
                continue;
            if (it.MoveNomonsters != MoveNomonsters && it.MoveNomonsters != MoveWorldonly)
                GetTouch(self)?.Invoke(self, it);
        }
    }

    internal static void ThomasMovetogoal(Ent self, float dist)
    {
        if (StatusActive(QuakeStatusEffectId.Slowness, self))
            dist *= 0.5f;
        if (StatusActive(QuakeStatusEffectId.JesterSpeed, self))
            dist *= 1.5f;
        self.EnemyRange = Range(self, self.Enemy);
        if (self.Enemy && self.EnemyRange == RangeMelee && GetTouch(self) is not null && AiCheckmelee(self, 100, 0))
            GetTouch(self)?.Invoke(self, self.Enemy);
        ThomasHitbox(self);
        if (!TStepdirection(self, self.IdealYaw, dist))
            self.Walkframe = Max(20, self.Walkframe);
    }

    internal static void ThomasChargeloop(Ent self)
    {
        SetAnimofs(self, AnimThomasLeap, 1, ThomasChargeloop);
        self.Walkframe += 1;
        if (self.Walkframe > 32)
        {
            self.Walkframe = 0;
            ThomasRun1(self);
            return;
        }
        ThomasMovetogoal(self, 34);
    }

    internal static void ThomasCharge(Ent self)
    {
        PlaySound(self, ChVoice, "thomas/charge.wav", 1, 0.5f);
        self.Walkframe = 0;
        AiFace(self);
        ThomasChargeloop(self);
    }

    internal static void ThomasPain6(Ent self) { SetAnimofs(self, AnimThomasPain, 6, ThomasRun1); }
    internal static void ThomasPain5(Ent self) { SetAnimofs(self, AnimThomasPain, 5, ThomasPain6); }
    internal static void ThomasPain4(Ent self) { SetAnimofs(self, AnimThomasPain, 4, ThomasPain5); }
    internal static void ThomasPain3(Ent self) { SetAnimofs(self, AnimThomasPain, 3, ThomasPain4); }
    internal static void ThomasPain2(Ent self) { SetAnimofs(self, AnimThomasPain, 2, ThomasPain3); }
    internal static void ThomasPain1(Ent self) { SetAnimofs(self, AnimThomasPain, 1, ThomasPain2); }

    internal static void ThomasPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        self.PainFinished = Time + 1;
        if (Random() * 200 > damage)
            return;
        ThomasPain1(self);
    }

    internal static void ThomasExplode(Ent self)
    {
        PlaySound(self, ChTriggerSingle, "weapons/r_exp3", 1, AttnNorm);
        Ent exp = SpawnEntity();
        exp.Nextthink = Time;
        SetThink(exp, SExplode1);
        SetModel(exp, "progs/s_explod.spr");
        SetSize(exp, Vector3.Zero, Vector3.Zero);
        SetOrigin(exp, self.Origin);
        SendEffect(QuakeEffectId.Explosion, self.Origin, Vector3.Zero, 1);
    }

    internal static void ThomasGibthink(Ent self) { ThomasExplode(self); Delete(self); }
    internal static void ThomasDie9(Ent self) { SetAnimofs(self, AnimThomasDeath, 9, ThomasGibthink); self.Nextthink = Time + 1.5f; }
    internal static void ThomasDie8(Ent self) { SetAnimofs(self, AnimThomasDeath, 8, ThomasDie9); }
    internal static void ThomasDie7(Ent self) { SetAnimofs(self, AnimThomasDeath, 7, ThomasDie8); }
    internal static void ThomasDie6(Ent self) { SetAnimofs(self, AnimThomasDeath, 6, ThomasDie7); }
    internal static void ThomasDie5(Ent self) { SetAnimofs(self, AnimThomasDeath, 5, ThomasDie6); }
    internal static void ThomasDie4(Ent self) { SetAnimofs(self, AnimThomasDeath, 4, ThomasDie5); }
    internal static void ThomasDie3(Ent self) { SetAnimofs(self, AnimThomasDeath, 3, ThomasDie4); }
    internal static void ThomasDie2(Ent self) { SetAnimofs(self, AnimThomasDeath, 2, ThomasDie3); }

    internal static void ThomasDie1(Ent self)
    {
        SetAnimofs(self, AnimThomasDeath, 1, ThomasDie2);
        if (Random() > 0.5f)
            PlaySound(self, ChVoice, "thomas/death1.wav", 1, 0.5f);
        else
            PlaySound(self, ChVoice, "thomas/death2.wav", 1, 0.5f);
        self.Solid = SolidNot;
    }

    internal static void ThomasDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                ThomasExplode(self);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        ThomasDie1(self);
    }

    internal static bool CheckThomasCharge(Ent self)
    {
        if (self.Origin.Z + self.Mins.Z > self.Enemy.Origin.Z + self.Enemy.Mins.Z + 0.75f * self.Enemy.Size.Z)
            return false;
        if (self.Origin.Z + self.Maxs.Z < self.Enemy.Origin.Z + self.Enemy.Mins.Z + 0.25f * self.Enemy.Size.Z)
            return false;
        Vector3 dist = Vec2(self.Enemy.Origin - self.Origin);
        if (VLen(dist) < 100)
            return false;
        if (VLen(dist) > 200)
        {
            if (Random() < 0.9f)
                return false;
        }
        return true;
    }

    internal static bool ThomasCheckAttack(Ent self)
    {
        Ent targ = self.Enemy;
        if (self.EnemyRange == RangeFar)
            return false;
        if (Time < self.AttackFinished)
            return false;
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        TraceLine(spot1, spot2, MoveNormal, self);
        if (trace_inopen && trace_inwater)
            return false;
        bool drivingCheck = true;
        if (trace_ent != targ && drivingCheck)
            return false;
        float chance = 0;
        if (self.EnemyRange == RangeMelee)
            chance = 0.05f;
        else if (self.EnemyRange == RangeNear)
            chance = 0.4f;
        else if (self.EnemyRange == RangeMid)
            chance = 0.9f;
        if (Random() < chance && CheckThomasCharge(self))
        {
            self.StartMissile();
            self.AttackFinished = Time + 3;
            return true;
        }
        return false;
    }

    internal static void ThomasTouch(Ent self, Ent toucher)
    {
        if (self.Health <= 0 || self.Takedamage == 0 || toucher.Takedamage == 0)
            return;
        if (!DamageValidTarget(toucher, self))
            return;
        float damage = (IsPlayer(toucher) || self.Charmed) ? 150 : 1000;
        TDamage(toucher, self, self, damage, DeathType.Thomas);
    }

    internal static void SpawnMonsterThomas(Ent self) { MonsterStart(self, true, Monsters.Thomas); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 2000;
        actor.Gibhealth = -150;
        actor.Scale = 3;
        SetSize(actor, self.Mins * actor.Scale, self.Maxs * actor.Scale);
        actor.ThStand = ThomasStand1;
        actor.ThWalk = ThomasWalk1;
        actor.ThRun = ThomasRun1;
        actor.ThDie = ThomasDie;
        actor.ThMissile = ThomasCharge;
        actor.ThPain = ThomasPain;
        SetTouch(actor, ThomasTouch);
        actor.Solid = SolidCorpse;
        actor.Checkattack = ThomasCheckAttack;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "thomas/whistle.wav", 1, AttnNorm);
        return true;
    }
}
