#nullable disable warnings
// Converted from common/monsters/monster/wither_skeleton.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class WitherSkeletonScript
{
    internal const int AnimWskeletonShoot = 2;
    internal const int AnimWskeletonStand = 22;
    internal const int AnimWskeletonDeath = 22;
    internal const int AnimWskeletonRun = 96;
    internal const int AnimWskeletonWalk = 117;
    internal const int AnimWskeletonAttack = 71;

    internal static void WskeletonIdlesound(Ent self)
    {
        if (Time < self.PainFinished)
            return;
        if (Random() < 0.2f && Time >= self.IdleFinished)
        {
            self.IdleFinished = Time + 2;
            float r = Random();
            if (r < 0.33f)
                PlaySound(self, ChVoice, "wither_skeleton/idle1.wav", 1, AttnNorm);
            else if (r < 0.66f)
                PlaySound(self, ChVoice, "wither_skeleton/idle2.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "wither_skeleton/idle3.wav", 1, AttnNorm);
        }
    }

    internal static void WskeletonStand(Ent self)
    {
        self.Walkframe += 1;
        if (self.Walkframe < AnimWskeletonStand || self.Walkframe > 95)
            self.Walkframe = AnimWskeletonStand;
        WskeletonIdlesound(self);
        SetAnim(self, self.Walkframe, WskeletonStand);
        AiStand(self);
    }

    internal static void WskeletonMoveframe(Ent self, float startframe, float endframe)
    {
        self.Walkframe += 1;
        if (self.Walkframe < startframe || self.Walkframe > endframe)
            self.Walkframe = startframe;
        if (Time >= self.Footstep && IsOnGround(self))
        {
            self.Footstep = Time + 0.3f + Random();
            float r = Random();
            if (r < 0.25f)
                PlaySound(self, ChVoice, "wither_skeleton/step1.wav", 1, AttnNorm);
            else if (r < 0.50f)
                PlaySound(self, ChVoice, "wither_skeleton/step2.wav", 1, AttnNorm);
            else if (r < 0.75f)
                PlaySound(self, ChVoice, "wither_skeleton/step3.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "wither_skeleton/step4.wav", 1, AttnNorm);
        }
        WskeletonIdlesound(self);
    }

    internal static void WskeletonWalk(Ent self)
    {
        WskeletonMoveframe(self, AnimWskeletonWalk, 133);
        SetAnim(self, self.Walkframe, WskeletonWalk);
        AiWalk(self, 10);
    }

    internal static void WskeletonRun(Ent self)
    {
        WskeletonMoveframe(self, AnimWskeletonRun, 116);
        SetAnim(self, self.Walkframe, WskeletonRun);
        self.Nextthink = Time + 0.05f;
        AiRun(self, 8);
    }

    internal static void WskeletonMelee(Ent self)
    {
        SetAnim(self, AnimWskeletonAttack, WskeletonRun);
        self.Nextthink = Time + 0.5f;
        AiFace(self);
        AiMelee(self, DeathType.WitherSkeleton, 100, false);
        self.AttackFinished = Time + 0.5f;
        if (self.Enemy && self.Enemy.Health > 0 && AiCheckmelee(self, 100, 0))
        {
            float withertime = 6;
            float curtime = StatusTime(QuakeStatusEffectId.Withering, self.Enemy);
            if ((Time + withertime) > curtime)
                StatusApply(QuakeStatusEffectId.Withering, self.Enemy, Time + withertime, 0);
        }
    }

    internal static void WskeletonPain6(Ent self)
    {
        SetAnim(self, AnimWskeletonStand, WskeletonRun);
        self.Colormod = self.Charmed ? V(0, 1, 0) : V(1, 1, 1);
    }

    internal static void WskeletonPain5(Ent self) { SetAnim(self, AnimWskeletonStand, WskeletonPain6); }
    internal static void WskeletonPain4(Ent self) { SetAnim(self, AnimWskeletonStand, WskeletonPain5); self.Colormod = V(1, 0.8f, 0.8f); }
    internal static void WskeletonPain3(Ent self) { SetAnim(self, AnimWskeletonStand, WskeletonPain4); }

    internal static void WskeletonPain2(Ent self)
    {
        SetAnim(self, AnimWskeletonStand, WskeletonPain3);
        AiPain(self, 6);
        self.Colormod = V(1, 0.6f, 0.6f);
    }

    internal static void WskeletonPain1(Ent self) { SetAnim(self, AnimWskeletonStand, WskeletonPain2); AiPain(self, 6); }

    internal static void WskeletonPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        float r = Random();
        if (r < 0.25f)
            PlaySound(self, ChVoice, "wither_skeleton/hurt1.wav", 1, AttnNorm);
        else if (r < 0.50f)
            PlaySound(self, ChVoice, "wither_skeleton/hurt2.wav", 1, AttnNorm);
        else if (r < 0.75f)
            PlaySound(self, ChVoice, "wither_skeleton/hurt3.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "wither_skeleton/hurt4.wav", 1, AttnNorm);
        self.PainFinished = Time + 1;
        self.Colormod = V(1, 0.9f, 0.9f);
        WskeletonPain1(self);
    }

    internal static void WskeletonDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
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
            PlaySound(self, ChVoice, "wither_skeleton/death1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "wither_skeleton/death2.wav", 1, AttnNorm);
        self.Solid = SolidNot;
        McmonsterDie(self, null);
    }

    internal static void SpawnMonsterWitherSkeleton(Ent self) { MonsterStart(self, true, Monsters.WitherSkeleton); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Spawnflags |= SpawnflagNearsighted;
        actor.YawSpeed = 180;
        actor.Health = 120;
        actor.ThStand = WskeletonStand;
        actor.ThWalk = WskeletonWalk;
        actor.ThRun = WskeletonRun;
        actor.ThPain = WskeletonPain;
        actor.ThDie = WskeletonDie;
        actor.ThMelee = WskeletonMelee;
        return true;
    }
}
