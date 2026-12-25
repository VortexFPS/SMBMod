#nullable disable warnings
// Converted from common/monsters/monster/mcguardian.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class McguardianScript
{
    internal const int AnimMcguardianAttack = 0;
    internal const int AnimMcguardianDeath = 0;
    internal const int AnimMcguardianPain = 0;
    internal const int AnimMcguardianSwim = 1;

    internal static void McguardianIdlesound(Ent self)
    {
        if (Random() < 0.5f)
        {
            float r = Random();
            if (r < 0.25f)
                PlaySound(self, ChVoice, "mcguardian/guardian_idle1.wav", 1, AttnIdle);
            else if (r < 0.50f)
                PlaySound(self, ChVoice, "mcguardian/guardian_idle2.wav", 1, AttnIdle);
            else if (r < 0.75f)
                PlaySound(self, ChVoice, "mcguardian/guardian_idle3.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "mcguardian/guardian_idle4.wav", 1, AttnIdle);
        }
    }

    internal static void McguardianStand(Ent self)
    {
        self.Nextthink = Time + 0.1f;
        SetThink(self, McguardianStand);
        if (self.Walkframe == 0)
            McguardianIdlesound(self);
        if (self.Walkframe >= 10)
            self.Frame = AnimMcguardianSwim + self.Walkframe;
        else
            self.Frame = (AnimMcguardianSwim + 10) - (self.Walkframe - 10);
        self.Walkframe += 1;
        if (self.Walkframe >= 18)
            self.Walkframe = 0;
        AiStand(self);
    }

    internal static void McguardianWalk(Ent self)
    {
        self.Nextthink = Time + 0.1f;
        SetThink(self, McguardianWalk);
        if (self.Walkframe == 0)
            McguardianIdlesound(self);
        if (self.Walkframe >= 10)
            self.Frame = AnimMcguardianSwim + self.Walkframe;
        else
            self.Frame = (AnimMcguardianSwim + 10) - self.Walkframe;
        self.Walkframe += 1;
        if (self.Walkframe >= 18)
            self.Walkframe = 0;
        AiWalk(self, 8);
    }

    internal static void McguardianRun(Ent self)
    {
        self.Nextthink = Time + 0.1f;
        SetThink(self, McguardianRun);
        if (self.Walkframe == 0)
            McguardianIdlesound(self);
        switch (self.Walkframe + 1)
        {
            case 1:
                self.Frame = (AnimMcguardianSwim - 1) + 1;
                break;
            case 2:
                self.Frame = (AnimMcguardianSwim - 1) + 3;
                break;
            case 3:
                self.Frame = (AnimMcguardianSwim - 1) + 5;
                break;
            case 4:
                self.Frame = (AnimMcguardianSwim - 1) + 7;
                break;
            case 5:
                self.Frame = (AnimMcguardianSwim - 1) + 9;
                break;
            case 6:
                self.Frame = (AnimMcguardianSwim - 1) + 7;
                break;
            case 7:
                self.Frame = (AnimMcguardianSwim - 1) + 5;
                break;
            case 8:
                self.Frame = (AnimMcguardianSwim - 1) + 3;
                break;
            case 9:
                self.Frame = (AnimMcguardianSwim - 1) + 2;
                break;
        }
        self.Walkframe += 1;
        if (self.Walkframe >= 9)
            self.Walkframe = 0;
        AiRun(self, 12);
    }

    internal static void McguardianAttack(Ent self)
    {
        SetAnim(self, AnimMcguardianAttack, McguardianAttack);
        AiFace(self);
        if (Time >= self.McguardianChargetime)
        {
            self.McguardianChargetime = Time + 1;
            if (!self.Enemy || self.Enemy.Health <= 0 || VLen(self.Origin - self.Enemy.Origin) >= 800 || !Visible(self, self.Enemy))
            {
                self.AttackFinished = Time + 2 + (Random() * 2);
                self.McguardianCharging = 0;
                McguardianRun(self);
                return;
            }
            self.McguardianCharging += 1;
            PlaySound(self, ChWeaponB, "mcguardian/attack_loop.wav", 1, AttnNorm);
            PlaySound(self.Enemy, ChWeaponB, "mcguardian/attack_loop.wav", 1, AttnNorm);
            if (self.McguardianCharging > 3)
            {
                float ldmg = (Random() + Random()) * 20;
                TDamage(self.Enemy, self, self, ldmg, DeathType.Mcguardian);
                self.McguardianCharging = 0;
                self.AttackFinished = Time + 3 + (Random() * 2);
                McguardianRun(self);
                return;
            }
        }
        if (self.Enemy)
            SendEffect(QuakeEffectId.GuardianBeam, self.Origin, self.Enemy.Origin, 1);
    }

    internal static void McguardianPain6(Ent self)
    {
        SetAnim(self, AnimMcguardianPain, McguardianRun);
        self.Colormod = self.Charmed ? V(0, 1, 0) : V(1, 1, 1);
    }

    internal static void McguardianPain5(Ent self) { SetAnim(self, AnimMcguardianPain, McguardianPain6); }
    internal static void McguardianPain4(Ent self) { SetAnim(self, AnimMcguardianPain, McguardianPain5); self.Colormod = V(1, 0.8f, 0.8f); }
    internal static void McguardianPain3(Ent self) { SetAnim(self, AnimMcguardianPain, McguardianPain4); }

    internal static void McguardianPain2(Ent self)
    {
        SetAnim(self, AnimMcguardianPain, McguardianPain3);
        AiPain(self, 6);
        self.Colormod = V(1, 0.6f, 0.6f);
    }

    internal static void McguardianPain1(Ent self) { SetAnim(self, AnimMcguardianPain, McguardianPain2); AiPain(self, 6); }

    internal static void McguardianDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        PlaySound(self, ChVoice, "mcguardian/guardian_death.wav", 1, AttnNorm);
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
        self.Solid = SolidNot;
        McmonsterDie(self, null);
    }

    internal static void McguardianPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.McguardianCharging > 0)
            return;
        if (Time < self.PainFinished)
            return;
        self.PainFinished = Time;
        float r = Random();
        if (r < 0.25f)
            PlaySound(self, ChVoice, "mcguardian/guardian_hit1.wav", 1, AttnNorm);
        else if (r < 0.50f)
            PlaySound(self, ChVoice, "mcguardian/guardian_hit2.wav", 1, AttnNorm);
        else if (r < 0.75f)
            PlaySound(self, ChVoice, "mcguardian/guardian_hit3.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "mcguardian/guardian_hit4.wav", 1, AttnNorm);
        self.Colormod = V(1, 1, 1);
        McguardianPain1(self);
    }

    internal static void SpawnMonsterMcguardian(Ent self) { MonsterStart(self, true, Monsters.MCGuardian); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 75;
        actor.ThStand = McguardianStand;
        actor.ThWalk = McguardianWalk;
        actor.ThRun = McguardianRun;
        actor.ThDie = McguardianDie;
        actor.ThPain = McguardianPain;
        actor.ThMissile = McguardianAttack;
        return true;
    }
}
