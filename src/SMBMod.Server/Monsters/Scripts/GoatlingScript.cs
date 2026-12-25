#nullable disable warnings
// Converted from common/monsters/monster/goatling.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class GoatlingScript
{
    internal const int AnimGoatlingCharge = 0;
    internal const int AnimGoatlingWalk = 6;
    internal const int AnimGoatlingIdle = 17;
    internal const int AnimGoatlingPain = 35;
    internal const int AnimGoatlingDeath = 50;

    internal static void GoatlingIdleSound(Ent self)
    {
        if (Random() < 0.05f)
        {
            switch (Floor(Random() * 6))
            {
                case 0:
                    PlaySound(self, ChVoice, "goatling/idle1.wav", 1, AttnNorm);
                    break;
                case 1:
                    PlaySound(self, ChVoice, "goatling/idle2.wav", 1, AttnNorm);
                    break;
                case 2:
                    PlaySound(self, ChVoice, "goatling/idle3.wav", 1, AttnNorm);
                    break;
                case 3:
                    PlaySound(self, ChVoice, "goatling/idle4.wav", 1, AttnNorm);
                    break;
                case 4:
                    PlaySound(self, ChVoice, "goatling/idle5.wav", 1, AttnNorm);
                    break;
                case 5:
                    PlaySound(self, ChVoice, "goatling/idle6.wav", 1, AttnNorm);
                    break;
            }
        }
    }

    internal static void GoatlingIdle1(Ent self)
    {
        SetThink(self, GoatlingIdle1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 12)
            self.Walkframe = 0;
        self.Frame = AnimGoatlingIdle + self.Walkframe;
        AiStand(self);
        if (self.Walkframe == 0)
            GoatlingIdleSound(self);
    }

    internal static void GoatlingWalk6(Ent self) { SetAnimofs(self, AnimGoatlingWalk, 6, GoatlingWalk1); AiWalk(self, 4); }
    internal static void GoatlingWalk5(Ent self) { SetAnimofs(self, AnimGoatlingWalk, 5, GoatlingWalk6); AiWalk(self, 5); }
    internal static void GoatlingWalk4(Ent self) { SetAnimofs(self, AnimGoatlingWalk, 4, GoatlingWalk5); AiWalk(self, 5); }
    internal static void GoatlingWalk3(Ent self) { SetAnimofs(self, AnimGoatlingWalk, 3, GoatlingWalk4); AiWalk(self, 4); }
    internal static void GoatlingWalk2(Ent self) { SetAnimofs(self, AnimGoatlingWalk, 2, GoatlingWalk3); AiWalk(self, 3); }
    internal static void GoatlingWalk1(Ent self) { SetAnimofs(self, AnimGoatlingWalk, 1, GoatlingWalk2); GoatlingIdleSound(self); AiWalk(self, 4); }
    internal static void GoatlingDiethink(Ent self) { Killed(self, World, World, DeathType.Crush); }

    internal static void GoatlingChargeTouch(Ent self, Ent toucher)
    {
        if (self.Health <= 0)
        {
            GoatlingDiethink(self);
            return;
        }
        if (toucher.Takedamage != 0)
        {
            float ldmg = 20;
            TDamage(toucher, self, self, ldmg, DeathType.Goatling);
            SetThink(self, GoatlingDiethink);
            self.Nextthink = Time + 0.1f;
            return;
        }
    }

    internal static void GoatlingCharge6(Ent self) { SetAnimofs(self, AnimGoatlingCharge, 6, GoatlingRun1); AiCharge(self, 15); }
    internal static void GoatlingCharge5(Ent self) { SetAnimofs(self, AnimGoatlingCharge, 5, GoatlingCharge6); AiCharge(self, 22); }
    internal static void GoatlingCharge4(Ent self) { SetAnimofs(self, AnimGoatlingCharge, 4, GoatlingCharge5); AiCharge(self, 22); }
    internal static void GoatlingCharge3(Ent self) { SetAnimofs(self, AnimGoatlingCharge, 3, GoatlingCharge4); AiCharge(self, 20); }

    internal static void GoatlingCharge2(Ent self)
    {
        SetAnimofs(self, AnimGoatlingCharge, 2, GoatlingCharge3);
        AiFace(self);
        SetTouch(self, GoatlingChargeTouch);
        MakeVectors(self.Angles);
        self.Origin = self.Origin with { Z = self.Origin.Z + 1 };
        self.Velocity = v_forward * 300;
        if (Random() < 0.2f)
            self.Velocity = self.Velocity with { Z = Random() * 600 };
        UnsetOnGround(self);
    }

    internal static void GoatlingCharge1(Ent self) { SetAnimofs(self, AnimGoatlingCharge, 1, GoatlingCharge2); GoatlingIdleSound(self); }
    internal static void GoatlingRun6(Ent self) { SetAnimofs(self, AnimGoatlingWalk, 6, GoatlingRun1); AiRun(self, 6); }
    internal static void GoatlingRun5(Ent self) { SetAnimofs(self, AnimGoatlingWalk, 5, GoatlingRun6); AiRun(self, 8); }
    internal static void GoatlingRun4(Ent self) { SetAnimofs(self, AnimGoatlingWalk, 4, GoatlingRun5); AiRun(self, 10); }
    internal static void GoatlingRun3(Ent self) { SetAnimofs(self, AnimGoatlingWalk, 3, GoatlingRun4); AiRun(self, 8); }
    internal static void GoatlingRun2(Ent self) { SetAnimofs(self, AnimGoatlingWalk, 2, GoatlingRun3); AiRun(self, 6); }
    internal static void GoatlingRun1(Ent self) { SetAnimofs(self, AnimGoatlingWalk, 1, GoatlingRun2); GoatlingIdleSound(self); AiFace(self); }
    internal static void GoatlingSlide5(Ent self) { SetAnimofs(self, AnimGoatlingWalk, 6, GoatlingRun1); AiRun(self, 4); }
    internal static void GoatlingSlide6(Ent self) { SetAnimofs(self, AnimGoatlingWalk, 5, GoatlingSlide6); AiRunSlide(self, 4); }
    internal static void GoatlingSlide4(Ent self) { SetAnimofs(self, AnimGoatlingWalk, 4, GoatlingSlide5); AiRunSlide(self, 4); }
    internal static void GoatlingSlide3(Ent self) { SetAnimofs(self, AnimGoatlingWalk, 3, GoatlingSlide4); AiRunSlide(self, 4); }
    internal static void GoatlingSlide2(Ent self) { SetAnimofs(self, AnimGoatlingWalk, 2, GoatlingSlide3); AiRunSlide(self, 4); }
    internal static void GoatlingSlide1(Ent self) { SetAnimofs(self, AnimGoatlingWalk, 1, GoatlingSlide2); AiRunSlide(self, 4); GoatlingIdleSound(self); }
    internal static void GoatlingPain2(Ent self) { SetAnimofs(self, AnimGoatlingPain, 2, GoatlingRun1); }
    internal static void GoatlingPain1(Ent self) { SetAnimofs(self, AnimGoatlingPain, 1, GoatlingPain2); }

    internal static void GoatlingPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (Time < self.PainFinished)
            return;
        PlaySound(self, ChVoice, "goatling/pain.wav", 1, AttnNorm);
        self.PainFinished = Time + 0.2f;
        SetThink(self, GoatlingPain1);
        self.Nextthink = Time;
    }

    internal static void GoatlingDie6(Ent self) { SetAnimofs(self, AnimGoatlingDeath, 6, GoatlingDie6); self.Health = 0; Delete(self); }
    internal static void GoatlingDie5(Ent self) { SetAnimofs(self, AnimGoatlingDeath, 5, GoatlingDie6); }
    internal static void GoatlingDie4(Ent self) { SetAnimofs(self, AnimGoatlingDeath, 4, GoatlingDie5); }
    internal static void GoatlingDie3(Ent self) { SetAnimofs(self, AnimGoatlingDeath, 3, GoatlingDie4); }
    internal static void GoatlingDie2(Ent self) { SetAnimofs(self, AnimGoatlingDeath, 2, GoatlingDie3); }
    internal static void GoatlingDie1(Ent self) { SetAnimofs(self, AnimGoatlingDeath, 1, GoatlingDie2); self.Solid = SolidNot; }
    internal static void GoatlingDieB7(Ent self) { SetAnimofs(self, AnimGoatlingDeath, 7, GoatlingDieB7); self.Health = 0; Delete(self); }
    internal static void GoatlingDieB6(Ent self) { SetAnimofs(self, AnimGoatlingDeath, 6, GoatlingDieB7); }
    internal static void GoatlingDieB5(Ent self) { SetAnimofs(self, AnimGoatlingDeath, 5, GoatlingDieB6); }
    internal static void GoatlingDieB4(Ent self) { SetAnimofs(self, AnimGoatlingDeath, 4, GoatlingDieB5); }
    internal static void GoatlingDieB3(Ent self) { SetAnimofs(self, AnimGoatlingDeath, 3, GoatlingDieB4); }
    internal static void GoatlingDieB2(Ent self) { SetAnimofs(self, AnimGoatlingDeath, 2, GoatlingDieB3); }
    internal static void GoatlingDieB1(Ent self) { SetAnimofs(self, AnimGoatlingDeath, 1, GoatlingDieB2); self.Solid = SolidNot; }

    internal static void GoatlingDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        SetTouch(self, null);
        if (Random() > 0.5f)
            PlaySound(self, ChVoice, "goatling/death1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "goatling/death2.wav", 1, AttnNorm);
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
        if (Random() < 0.6f)
            GoatlingDie1(self);
        else
            GoatlingDieB1(self);
    }

    internal static void SpawnMonsterGoatling(Ent self) { MonsterStart(self, true, Monsters.Goatling); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Scale = 0.5f;
        actor.Health = 15;
        actor.ThPain = GoatlingPain;
        actor.ThDie = GoatlingDie;
        actor.ThStand = GoatlingIdle1;
        actor.ThWalk = GoatlingWalk1;
        actor.ThRun = GoatlingRun1;
        actor.ThMissile = GoatlingCharge1;
        return true;
    }
}
