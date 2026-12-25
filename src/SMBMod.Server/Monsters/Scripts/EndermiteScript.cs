#nullable disable warnings
// Converted from common/monsters/monster/endermite.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class EndermiteScript
{
    internal const int AnimEndermiteStand = 0;
    internal const int AnimEndermiteWalk = 0;
    internal const int AnimEndermiteDeath = 2;

    internal static void EndermiteIdlesound(Ent self)
    {
        if (Time >= self.EndermiteParticletime)
        {
            self.EndermiteParticletime = Time + 0.1f;
            Vector3 offset = V(0, 0, 1);
            offset.Z *= (Random() * 16);
            SendEffect(QuakeEffectId.Enderman, self.Origin + offset + RandomVec() * 8, Vector3.Zero, 1);
        }
        if (Time < self.PainFinished)
            return;
        if (Random() < 0.2f && Time >= self.IdleFinished)
        {
            self.IdleFinished = Time + 2;
            float r = Random();
            if (r < 0.25f)
                PlaySound(self, ChVoice, "silverfish/say1.wav", 1, AttnNorm);
            else if (r < 0.5f)
                PlaySound(self, ChVoice, "silverfish/say2.wav", 1, AttnNorm);
            else if (r < 0.75f)
                PlaySound(self, ChVoice, "silverfish/say3.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "silverfish/say4.wav", 1, AttnNorm);
        }
    }

    internal static void EndermiteStand1(Ent self) { SetAnim(self, AnimEndermiteStand, EndermiteStand1); AiStand(self); EndermiteIdlesound(self); }

    internal static void EndermiteMoveframe(Ent self)
    {
        self.Walkframe += 1;
        if (self.Walkframe < AnimEndermiteWalk || self.Walkframe > 4)
            self.Walkframe = AnimEndermiteWalk;
        if (Time >= self.Footstep && IsOnGround(self) && self.Origin != self.Oldorigin)
        {
            self.Oldorigin = self.Origin;
            self.Footstep = Time + 0.2f * Random();
            float r = Random();
            if (r < 0.25f)
                PlaySound(self, ChVoice, "silverfish/step1.wav", 1, AttnNorm);
            else if (r < 0.5f)
                PlaySound(self, ChVoice, "silverfish/step2.wav", 1, AttnNorm);
            else if (r < 0.75f)
                PlaySound(self, ChVoice, "silverfish/step3.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "silverfish/step4.wav", 1, AttnNorm);
        }
        EndermiteIdlesound(self);
    }

    internal static void EndermiteWalk(Ent self) { EndermiteMoveframe(self); SetAnim(self, self.Walkframe, EndermiteWalk); AiWalk(self, 8); }
    internal static void EndermiteRun(Ent self) { EndermiteMoveframe(self); SetAnim(self, self.Walkframe, EndermiteRun); AiRun(self, 10); }

    internal static void EndermiteMelee(Ent self)
    {
        SetAnim(self, AnimEndermiteStand, EndermiteRun);
        self.Nextthink = Time + 0.5f;
        AiFace(self);
        AiMelee(self, DeathType.Endermite, 120, false);
        self.AttackFinished = Time + 0.5f;
    }

    internal static void EndermitePain6(Ent self)
    {
        SetAnim(self, AnimEndermiteStand, EndermiteRun);
        self.Colormod = self.Charmed ? V(0, 1, 0) : V(1, 1, 1);
        self.Glowmod = self.Colormod;
    }

    internal static void EndermitePain5(Ent self) { SetAnim(self, AnimEndermiteStand, EndermitePain6); }

    internal static void EndermitePain4(Ent self)
    {
        SetAnim(self, AnimEndermiteStand, EndermitePain5);
        self.Colormod = V(1, 0.8f, 0.8f);
        self.Glowmod = self.Colormod;
    }

    internal static void EndermitePain3(Ent self) { SetAnim(self, AnimEndermiteStand, EndermitePain4); }

    internal static void EndermitePain2(Ent self)
    {
        SetAnim(self, AnimEndermiteStand, EndermitePain3);
        AiPain(self, 6);
        self.Colormod = V(1, 0.6f, 0.6f);
        self.Glowmod = self.Colormod;
    }

    internal static void EndermitePain1(Ent self) { SetAnim(self, AnimEndermiteStand, EndermitePain2); AiPain(self, 6); }

    internal static void EndermitePain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        float r = Random();
        if (r < 0.33f)
            PlaySound(self, ChVoice, "silverfish/hit1.wav", 1, AttnNorm);
        else if (r < 0.66f)
            PlaySound(self, ChVoice, "silverfish/hit2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "silverfish/hit3.wav", 1, AttnNorm);
        self.PainFinished = Time + 1.1f;
        self.Colormod = V(1, 0.9f, 0.9f);
        self.Glowmod = self.Colormod;
        SetThink(self, EndermitePain1);
        self.Nextthink = Time;
    }

    internal static void EndermiteDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        PlaySound(self, ChVoice, "silverfish/kill.wav", 1, AttnNorm);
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

    internal static void SpawnMonsterEndermite(Ent self) { MonsterStart(self, true, Monsters.Endermite); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.YawSpeed = 180;
        actor.Glowmod = actor.Colormod;
        actor.Health = 25;
        actor.ThStand = EndermiteStand1;
        actor.ThWalk = EndermiteWalk;
        actor.ThRun = EndermiteRun;
        actor.ThPain = EndermitePain;
        actor.ThDie = EndermiteDie;
        actor.ThMelee = EndermiteMelee;
        return true;
    }
}
