#nullable disable warnings
// Converted from common/monsters/monster/vampire.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class VampireScript
{
    internal const int AnimVampireStand = 0;
    internal const int AnimVampireWalk = 0;
    internal const int AnimVampireMelee = 32;
    internal const int AnimVampireBatCharge = 64;
    internal const int AnimVampireBatFly = 123;
    internal const int AnimVampireBatEnd = 124;
    internal const int AnimVampireDeath = 0;

    internal static void VampireIdlesound(Ent self)
    {
        if (Time < self.PainFinished)
            return;
        if (Random() < 0.2f && Time >= self.IdleFinished)
        {
            self.IdleFinished = Time + 2 + Random();
            float r = Random();
            if (r < 0.25f)
                PlaySound(self, ChVoice, "evocation_illager/idle1.wav", 1, AttnIdle);
            else if (r < 0.50f)
                PlaySound(self, ChVoice, "evocation_illager/idle2.wav", 1, AttnIdle);
            else if (r < 0.75f)
                PlaySound(self, ChVoice, "evocation_illager/idle3.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "evocation_illager/idle4.wav", 1, AttnIdle);
        }
    }

    internal static void VampireStand(Ent self)
    {
        self.Walkframe = AnimVampireStand;
        SetAnim(self, self.Walkframe, VampireStand);
        AiStand(self);
        VampireIdlesound(self);
    }

    internal static void VampireMoveframe(Ent self)
    {
        if ((self.Flags & FlFly) != 0)
        {
            self.Walkframe += 1;
            if (self.Walkframe < AnimVampireBatFly || self.Walkframe > 145)
                self.Walkframe = AnimVampireBatFly;
            return;
        }
        if (self.Enemy)
            self.Walkframe += 3;
        else
            self.Walkframe += 1;
        if (self.Walkframe <= AnimVampireWalk || self.Walkframe > 31)
            self.Walkframe = AnimVampireWalk;
        VampireIdlesound(self);
    }

    internal static void VampireWalk(Ent self) { VampireMoveframe(self); SetAnim(self, self.Walkframe, VampireWalk); AiWalk(self, 6); }

    internal static void VampireRun(Ent self)
    {
        VampireMoveframe(self);
        SetAnim(self, self.Walkframe, VampireRun);
        self.Nextthink = Time + 0.05f;
        AiRun(self, 10);
    }

    internal static void AiMeleeVampire(Ent self, string deathtype, float meleeRange, bool checkParry)
    {
        if (!self.Enemy)
            return;
        if (!AiCheckmelee(self, meleeRange, 0))
            return;
        float ldmg = (Random() + Random() + Random()) * 10;
        TDamage(self.Enemy, self, self, ldmg, deathtype);
    }

    internal static void VampireMelee10(Ent self)
    {
        SetAnimofs(self, AnimVampireMelee, 2, VampireRun);
        AiCharge(self, 3);
        self.Nextthink = Time + 0.05f;
        self.AttackFinished = Time + 1.5f;
    }

    internal static void VampireMelee9(Ent self)
    {
        SetAnimofs(self, AnimVampireMelee, 3, VampireMelee10);
        AiCharge(self, 3);
        self.Nextthink = Time + 0.05f;
    }

    internal static void VampireMelee8(Ent self)
    {
        SetAnimofs(self, AnimVampireMelee, 4, VampireMelee9);
        AiCharge(self, 3);
        self.Nextthink = Time + 0.05f;
    }

    internal static void VampireMelee7(Ent self)
    {
        SetAnimofs(self, AnimVampireMelee, 5, VampireMelee8);
        AiCharge(self, 3);
        self.Nextthink = Time + 0.05f;
    }

    internal static void VampireMelee6(Ent self)
    {
        SetAnimofs(self, AnimVampireMelee, 6, VampireMelee7);
        AiCharge(self, 3);
        self.Nextthink = Time + 0.05f;
    }

    internal static void VampireMelee5(Ent self)
    {
        SetAnimofs(self, AnimVampireMelee, 5, VampireMelee6);
        AiCharge(self, 3);
        self.Nextthink = Time + 0.05f;
        AiMeleeVampire(self, DeathType.Vampire, 100, false);
    }

    internal static void VampireMelee4(Ent self)
    {
        SetAnimofs(self, AnimVampireMelee, 4, VampireMelee5);
        AiCharge(self, 3);
        self.Nextthink = Time + 0.05f;
    }

    internal static void VampireMelee3(Ent self)
    {
        SetAnimofs(self, AnimVampireMelee, 3, VampireMelee4);
        AiCharge(self, 3);
        self.Nextthink = Time + 0.05f;
    }

    internal static void VampireMelee2(Ent self)
    {
        SetAnimofs(self, AnimVampireMelee, 2, VampireMelee3);
        AiCharge(self, 3);
        self.Nextthink = Time + 0.05f;
    }

    internal static void VampireMelee1(Ent self)
    {
        SetAnimofs(self, AnimVampireMelee, 1, VampireMelee2);
        AiCharge(self, 3);
        self.Nextthink = Time + 0.05f;
    }

    internal static void VampireMelee(Ent self)
    {
        if ((self.Flags & FlFly) != 0)
            VampireBatUntransform(self);
        else
        {
            self.AttackFinished = Time + 1;
            VampireMelee1(self);
        }
    }

    internal static void VampireBatEndFrame(Ent self)
    {
        self.Walkframe += 1;
        if (self.Walkframe > 200)
        {
            if (Random() < 0.5f)
                PlaySound(self, ChVoice, "evocation_illager/cast1.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "evocation_illager/cast2.wav", 1, AttnNorm);
            VampireRun(self);
            return;
        }
        SetAnim(self, self.Walkframe, VampireBatEndFrame);
        self.Nextthink = Time + 0.03f;
    }

    internal static void VampireBatUntransform(Ent self)
    {
        if ((self.Flags & FlFly) == 0)
            return;
        self.Flags &= ~FlFly;
        UnsetOnGround(self);
        self.PainFinished = Time + 3;
        self.ResistCells = 0;
        self.ResistShells = self.ResistCells;
        self.ResistRockets = 0;
        self.ResistNails = self.ResistRockets;
        PlaySound(self, ChVoice, "evocation_illager/prepare_wololo.wav", 1, AttnNorm);
        self.Walkframe = AnimVampireBatEnd;
        SetAnim(self, self.Walkframe, VampireBatEndFrame);
    }

    internal static void VampireBatStart(Ent self)
    {
        self.Flags |= FlFly;
        UnsetOnGround(self);
        self.ResistCells = 0.9f;
        self.ResistShells = self.ResistCells;
        self.ResistRockets = 0.9f;
        self.ResistNails = self.ResistRockets;
        if (Random() < 0.5f)
            PlaySound(self, ChVoice, "evocation_illager/cast1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "evocation_illager/cast2.wav", 1, AttnNorm);
        VampireRun(self);
    }

    internal static void VampireBatStartFrame(Ent self)
    {
        self.Walkframe += 1;
        if (self.Walkframe > 122)
        {
            VampireBatStart(self);
            return;
        }
        SetAnim(self, self.Walkframe, VampireBatStartFrame);
        self.Nextthink = Time + 0.03f;
    }

    internal static void VampireBatTransform(Ent self)
    {
        self.Walkframe = AnimVampireBatCharge;
        SetAnim(self, self.Walkframe, VampireBatStartFrame);
        if (Random() < 0.5f)
            PlaySound(self, ChVoice, "evocation_illager/prepare_attack1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "evocation_illager/prepare_attack2.wav", 1, AttnNorm);
    }

    internal static bool VampireCheckAttack(Ent self)
    {
        if (self.EnemyRange == RangeMelee)
        {
            if (CanDamage(self.Enemy, self))
            {
                self.AttackState = AsMelee;
                return true;
            }
        }
        if ((self.Flags & FlFly) != 0)
            return false;
        if (self.EnemyRange < RangeMid || self.EnemyRange == RangeFar)
            return false;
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
        self.AttackState = AsMissile;
        self.AttackFinished = Time + (2 * 2 * Random());
        return true;
    }

    internal static void VampirePain6(Ent self) { SetAnim(self, self.Walkframe, VampireRun); self.Colormod = self.Charmed ? V(0, 1, 0) : V(1, 1, 1); }
    internal static void VampirePain5(Ent self) { SetAnim(self, self.Walkframe, VampirePain6); }
    internal static void VampirePain4(Ent self) { SetAnim(self, self.Walkframe, VampirePain5); self.Colormod = V(1, 0.8f, 0.8f); }
    internal static void VampirePain3(Ent self) { SetAnim(self, self.Walkframe, VampirePain4); }
    internal static void VampirePain2(Ent self) { SetAnim(self, self.Walkframe, VampirePain3); AiPain(self, 6); self.Colormod = V(1, 0.6f, 0.6f); }
    internal static void VampirePain1(Ent self) { SetAnim(self, self.Walkframe, VampirePain2); AiPain(self, 6); }

    internal static void VampirePain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if ((self.Flags & FlFly) != 0 || (self.Walkframe >= AnimVampireBatCharge && self.Walkframe <= 122))
            return;
        if (Random() < 0.5f)
            PlaySound(self, ChVoice, "evocation_illager/hurt1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "evocation_illager/hurt2.wav", 1, AttnNorm);
        self.PainFinished = Time + 1.1f;
        self.Colormod = V(1, 0.9f, 0.9f);
        SetThink(self, VampirePain1);
        self.Nextthink = Time;
    }

    internal static void VampireDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                self.Colormod = V(1, 1, 1);
                SendEffect(QuakeEffectId.SmokeRing, self.Origin, V(0, 0, 80), 1);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        if (Random() < 0.5f)
            PlaySound(self, ChVoice, "evocation_illager/death1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "evocation_illager/death2.wav", 1, AttnNorm);
        if ((self.Flags & FlFly) != 0)
            self.Frame = AnimVampireBatFly;
        else
            self.Frame = AnimVampireStand;
        self.Solid = SolidNot;
        McmonsterDie(self, null);
    }

    internal static void SpawnMonsterVampire(Ent self) { MonsterStart(self, true, Monsters.Vampire); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.YawSpeed = 90;
        actor.Health = 200;
        actor.ThStand = VampireStand;
        actor.ThWalk = VampireWalk;
        actor.ThRun = VampireRun;
        actor.ThPain = VampirePain;
        actor.ThDie = VampireDie;
        actor.ThMelee = VampireMelee;
        actor.ThMissile = VampireBatTransform;
        actor.Checkattack = VampireCheckAttack;
        return true;
    }
}
