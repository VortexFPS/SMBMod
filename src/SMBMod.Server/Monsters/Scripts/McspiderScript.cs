#nullable disable warnings
// Converted from common/monsters/monster/mcspider.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class McspiderScript
{
    internal const int AnimMcspiderStand = 1;
    internal const int AnimMcspiderWalk = 0;
    internal const int AnimMcspiderDeath = 4;
    internal const int MonMcspiderCave = 1 << (1);

    internal static void McspiderIdlesound(Ent self)
    {
        if (Time < self.PainFinished)
            return;
        if (Time >= self.IdleFinished && Random() < 0.2f)
        {
            self.IdleFinished = Time + 2;
            float r = Random();
            if (r < 0.25f)
                PlaySound(self, ChVoice, "mcspider/say1.wav", 1, AttnNorm);
            else if (r < 0.50f)
                PlaySound(self, ChVoice, "mcspider/say2.wav", 1, AttnNorm);
            else if (r < 0.75f)
                PlaySound(self, ChVoice, "mcspider/say3.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "mcspider/say4.wav", 1, AttnNorm);
        }
    }

    internal static void McspiderStand1(Ent self) { SetAnim(self, AnimMcspiderStand, McspiderStand1); AiStand(self); McspiderIdlesound(self); }

    internal static void McspiderMoveframe(Ent self)
    {
        self.Walkframe += 1;
        if (self.Walkframe < AnimMcspiderWalk || self.Walkframe >= 3)
            self.Walkframe = AnimMcspiderWalk;
        if (Time >= self.Footstep && IsOnGround(self) && self.Origin != self.Oldorigin)
        {
            self.Oldorigin = self.Origin;
            self.Footstep = Time + 0.2f * Random();
            float r = Random();
            if (r < 0.25f)
                PlaySound(self, ChVoice, "mcspider/step1.wav", 1, AttnNorm);
            else if (r < 0.50f)
                PlaySound(self, ChVoice, "mcspider/step2.wav", 1, AttnNorm);
            else if (r < 0.75f)
                PlaySound(self, ChVoice, "mcspider/step3.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "mcspider/step4.wav", 1, AttnNorm);
        }
        McspiderIdlesound(self);
    }

    internal static void McspiderWalk(Ent self) { McspiderMoveframe(self); SetAnim(self, self.Walkframe, McspiderWalk); AiWalk(self, 10); }
    internal static void McspiderRun(Ent self) { McspiderMoveframe(self); SetAnim(self, self.Walkframe, McspiderRun); AiRun(self, 16); }

    internal static void McspiderMelee(Ent self)
    {
        SetAnim(self, AnimMcspiderStand, McspiderRun);
        self.Nextthink = Time + 0.5f;
        AiFace(self);
        AiMelee(self, DeathType.Mcspider, 120, false);
        self.AttackFinished = Time + 0.5f;
        if (self.Skin == 1 && self.Enemy && self.Enemy.Health > 0 && AiCheckmelee(self, 120, 0))
        {
            float efftime = 12;
            float curtime = StatusTime(QuakeStatusEffectId.Poisoned, self.Enemy);
            if ((Time + efftime) > curtime)
                StatusApply(QuakeStatusEffectId.Poisoned, self.Enemy, Time + efftime, 0);
        }
    }

    internal static void McspiderPain6(Ent self)
    {
        SetAnim(self, AnimMcspiderStand, McspiderRun);
        self.Colormod = self.Charmed ? V(0, 1, 0) : V(1, 1, 1);
    }

    internal static void McspiderPain5(Ent self) { SetAnim(self, AnimMcspiderStand, McspiderPain6); }
    internal static void McspiderPain4(Ent self) { SetAnim(self, AnimMcspiderStand, McspiderPain5); self.Colormod = V(1, 0.8f, 0.8f); }
    internal static void McspiderPain3(Ent self) { SetAnim(self, AnimMcspiderStand, McspiderPain4); }
    internal static void McspiderPain2(Ent self) { SetAnim(self, AnimMcspiderStand, McspiderPain3); AiPain(self, 6); self.Colormod = V(1, 0.6f, 0.6f); }
    internal static void McspiderPain1(Ent self) { SetAnim(self, AnimMcspiderStand, McspiderPain2); AiPain(self, 6); }

    internal static void McspiderPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        float r = Random();
        if (r < 0.25f)
            PlaySound(self, ChVoice, "mcspider/say1.wav", 1, AttnNorm);
        else if (r < 0.50f)
            PlaySound(self, ChVoice, "mcspider/say2.wav", 1, AttnNorm);
        else if (r < 0.75f)
            PlaySound(self, ChVoice, "mcspider/say3.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "mcspider/say4.wav", 1, AttnNorm);
        self.PainFinished = Time + 1.1f;
        self.Colormod = V(1, 0.9f, 0.9f);
        SetThink(self, McspiderPain1);
        self.Nextthink = Time;
    }

    internal static void McspiderVanish(Ent self) { SendEffect(QuakeEffectId.SmokeRing, self.Origin, V(0, 0, 80), 1); Delete(self); }
    internal static void McspiderDie7(Ent self) { SetAnimofs(self, AnimMcspiderDeath, 7, McspiderVanish); self.Nextthink = Time + 0.7f; }
    internal static void McspiderDie6(Ent self) { SetAnimofs(self, AnimMcspiderDeath, 6, McspiderDie7); }
    internal static void McspiderDie5(Ent self) { SetAnimofs(self, AnimMcspiderDeath, 5, McspiderDie6); }
    internal static void McspiderDie4(Ent self) { SetAnimofs(self, AnimMcspiderDeath, 4, McspiderDie5); }
    internal static void McspiderDie3(Ent self) { SetAnimofs(self, AnimMcspiderDeath, 3, McspiderDie4); }
    internal static void McspiderDie2(Ent self) { SetAnimofs(self, AnimMcspiderDeath, 2, McspiderDie3); }
    internal static void McspiderDie1(Ent self) { SetAnimofs(self, AnimMcspiderDeath, 1, McspiderDie2); self.Solid = SolidNot; }

    internal static void McspiderDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        PlaySound(self, ChVoice, "mcspider/death.wav", 1, AttnNorm);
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
        self.Colormod = V(1, 0.6f, 0.6f);
        McspiderDie1(self);
    }

    internal static void SpawnMonsterMcspider(Ent self) { MonsterStart(self, true, Monsters.MCSpider); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (Random() < 0.25f)
            actor.Spawnflags |= MonMcspiderCave;
        actor.YawSpeed = 180;
        if ((actor.Spawnflags & MonMcspiderCave) != 0)
        {
            actor.Skin = 1;
            actor.Scale = 0.6f;
            SetSize(actor, self.Mins * actor.Scale, self.Maxs * actor.Scale);
        }
        actor.Health = 100;
        actor.ThStand = McspiderStand1;
        actor.ThWalk = McspiderWalk;
        actor.ThRun = McspiderRun;
        actor.ThPain = McspiderPain;
        actor.ThDie = McspiderDie;
        actor.ThMelee = McspiderMelee;
        return true;
    }
}
