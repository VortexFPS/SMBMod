#nullable disable warnings
// Converted from common/monsters/monster/skaarj.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class SkaarjScript
{
    internal const int AnimSkaarjStand = 0;
    internal const int AnimSkaarjDeath = 8;
    internal const int AnimSkaarjDeathc = 18;
    internal const int AnimSkaarjLoad = 29;
    internal const int AnimSkaarjPain = 40;
    internal const int AnimSkaarjPainb = 46;
    internal const int AnimSkaarjPainc = 60;
    internal const int AnimSkaarjRun = 73;
    internal const int AnimSkaarjShoot = 81;
    internal const int AnimSkaarjProwl = 90;
    internal const float SkAnimtime = 0.066666f;
    internal const float SkWalktime = 0.166666f;
    internal const float SkSpintime = 0.05f;

    internal static void Skframe(Ent self, float frm, Action<Ent>? nxtfunc, float nxtthink)
    {
        if (Time > self.SkPainanimFinished)
            self.Frame = frm;
        SetThink(self, nxtfunc);
        self.Nextthink = Time + nxtthink;
    }

    internal static void Skthink(Ent self, float t) { self.Nextthink = Time + t; }

    internal static void SkaarjStand(Ent self)
    {
        if (self.Frame >= 30 || self.Frame < 19)
            self.Frame = 19;
        else
            self.Frame += 1;
        SetThink(self, SkaarjStand);
        Skthink(self, SkWalktime);
        AiStand(self);
    }

    internal static void SkaarjSit(Ent self)
    {
        float frm = self.Frame;
        if (!(self.Frame >= 12 && self.Frame <= 18) && !(self.Frame >= 206 && self.Frame <= 203))
            frm = 12;
        else if (self.Frame == 18)
            frm = 206;
        else if (self.Frame == 213)
            frm = 12;
        else
            frm += 1;
        Skframe(self, frm, SkaarjSit, SkWalktime);
        AiStand(self);
    }

    internal static void SkaarjWalk15(Ent self)
    {
        Skframe(self, 228, SkaarjWalk1, SkWalktime);
        AiWalk(self, 8);
        if (Random() < 0.3f)
            PlaySound(self, ChVoice, "skaarj/roam11s.wav", 1, AttnIdle);
    }

    internal static void SkaarjWalk14(Ent self) { Skframe(self, 227, SkaarjWalk15, SkWalktime); AiWalk(self, 8); }
    internal static void SkaarjWalk13(Ent self) { Skframe(self, 226, SkaarjWalk14, SkWalktime); AiWalk(self, 5); }
    internal static void SkaarjWalk12(Ent self) { Skframe(self, 225, SkaarjWalk13, SkWalktime); AiWalk(self, 5); }
    internal static void SkaarjWalk11(Ent self) { Skframe(self, 224, SkaarjWalk12, SkWalktime); AiWalk(self, 5); }
    internal static void SkaarjWalk10(Ent self) { Skframe(self, 223, SkaarjWalk11, SkWalktime); AiWalk(self, 10); }
    internal static void SkaarjWalk9(Ent self) { Skframe(self, 222, SkaarjWalk10, SkWalktime); AiWalk(self, 10); }
    internal static void SkaarjWalk8(Ent self) { Skframe(self, 221, SkaarjWalk9, SkWalktime); AiWalk(self, 10); }
    internal static void SkaarjWalk7(Ent self) { Skframe(self, 220, SkaarjWalk8, SkWalktime); AiWalk(self, 8); }
    internal static void SkaarjWalk6(Ent self) { Skframe(self, 219, SkaarjWalk7, SkWalktime); AiWalk(self, 8); }
    internal static void SkaarjWalk5(Ent self) { Skframe(self, 218, SkaarjWalk6, SkWalktime); AiWalk(self, 8); }
    internal static void SkaarjWalk4(Ent self) { Skframe(self, 217, SkaarjWalk5, SkWalktime); AiWalk(self, 5); }
    internal static void SkaarjWalk3(Ent self) { Skframe(self, 216, SkaarjWalk4, SkWalktime); AiWalk(self, 8); }
    internal static void SkaarjWalk2(Ent self) { Skframe(self, 215, SkaarjWalk3, SkWalktime); AiWalk(self, 8); }
    internal static void SkaarjWalk1(Ent self) { Skframe(self, 214, SkaarjWalk2, SkWalktime); AiWalk(self, 8); }
    internal static void SkaarjStrafeleft14(Ent self) { Skframe(self, 144, SkaarjFight, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, -60); }
    internal static void SkaarjStrafeleft13(Ent self) { Skframe(self, 143, SkaarjStrafeleft14, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, -60); }
    internal static void SkaarjStrafeleft12(Ent self) { Skframe(self, 142, SkaarjStrafeleft13, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, -60); }
    internal static void SkaarjStrafeleft11(Ent self) { Skframe(self, 141, SkaarjStrafeleft12, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, -60); }
    internal static void SkaarjStrafeleft10(Ent self) { Skframe(self, 140, SkaarjStrafeleft11, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, -60); }
    internal static void SkaarjStrafeleft9(Ent self) { Skframe(self, 139, SkaarjStrafeleft10, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, -60); }
    internal static void SkaarjStrafeleft8(Ent self) { Skframe(self, 138, SkaarjStrafeleft9, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, -60); }
    internal static void SkaarjStrafeleft7(Ent self) { Skframe(self, 137, SkaarjStrafeleft8, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, -60); }
    internal static void SkaarjStrafeleft6(Ent self) { Skframe(self, 136, SkaarjStrafeleft7, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, -60); }
    internal static void SkaarjStrafeleft5(Ent self) { Skframe(self, 135, SkaarjStrafeleft6, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, -60); }
    internal static void SkaarjStrafeleft4(Ent self) { Skframe(self, 134, SkaarjStrafeleft5, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, -60); }
    internal static void SkaarjStrafeleft3(Ent self) { Skframe(self, 133, SkaarjStrafeleft4, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, -60); }
    internal static void SkaarjStrafeleft2(Ent self) { Skframe(self, 132, SkaarjStrafeleft3, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, -60); }
    internal static void SkaarjStrafeleft1(Ent self) { Skframe(self, 131, SkaarjStrafeleft2, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, -60); }

    internal static void SkaarjStrafeleftFr14(Ent self)
    {
        Skframe(self, 130, SkaarjStrafeleft1, SkAnimtime);
        SkaarjAiScript.SkStrafe(self, 6, -60);
        if (SkaarjAiScript.SkCheckrefire(self))
            SetThink(self, SkaarjStrafeleftFr1);
    }

    internal static void SkaarjStrafeleftFr13(Ent self) { Skframe(self, 129, SkaarjStrafeleftFr14, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, -60); }
    internal static void SkaarjStrafeleftFr12(Ent self) { Skframe(self, 128, SkaarjStrafeleftFr13, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, -60); }
    internal static void SkaarjStrafeleftFr11(Ent self) { Skframe(self, 127, SkaarjStrafeleftFr12, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, -60); }
    internal static void SkaarjStrafeleftFr10(Ent self) { Skframe(self, 126, SkaarjStrafeleftFr11, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, -60); }

    internal static void SkaarjStrafeleftFr9(Ent self)
    {
        Skframe(self, 125, SkaarjStrafeleftFr10, SkAnimtime);
        SkaarjFire(self, V(8, -16, 16), V(8, 24, 16));
        SkaarjAiScript.SkStrafe(self, 6, -60);
    }

    internal static void SkaarjStrafeleftFr8(Ent self) { Skframe(self, 124, SkaarjStrafeleftFr9, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, -60); }
    internal static void SkaarjStrafeleftFr7(Ent self) { Skframe(self, 123, SkaarjStrafeleftFr8, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, -60); }
    internal static void SkaarjStrafeleftFr6(Ent self) { Skframe(self, 122, SkaarjStrafeleftFr7, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, -60); }
    internal static void SkaarjStrafeleftFr5(Ent self) { Skframe(self, 121, SkaarjStrafeleftFr6, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, -60); }
    internal static void SkaarjStrafeleftFr4(Ent self) { Skframe(self, 120, SkaarjStrafeleftFr5, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, -60); }
    internal static void SkaarjStrafeleftFr3(Ent self) { Skframe(self, 119, SkaarjStrafeleftFr4, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, -60); }
    internal static void SkaarjStrafeleftFr2(Ent self) { Skframe(self, 118, SkaarjStrafeleftFr3, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, -60); }
    internal static void SkaarjStrafeleftFr1(Ent self) { Skframe(self, 117, SkaarjStrafeleftFr2, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, -60); }
    internal static void SkaarjStraferight14(Ent self) { Skframe(self, 185, SkaarjFight, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, 60); }
    internal static void SkaarjStraferight13(Ent self) { Skframe(self, 184, SkaarjStraferight14, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, 60); }
    internal static void SkaarjStraferight12(Ent self) { Skframe(self, 183, SkaarjStraferight13, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, 60); }
    internal static void SkaarjStraferight11(Ent self) { Skframe(self, 182, SkaarjStraferight12, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, 60); }
    internal static void SkaarjStraferight10(Ent self) { Skframe(self, 181, SkaarjStraferight11, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, 60); }
    internal static void SkaarjStraferight9(Ent self) { Skframe(self, 180, SkaarjStraferight10, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, 60); }
    internal static void SkaarjStraferight8(Ent self) { Skframe(self, 179, SkaarjStraferight9, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, 60); }
    internal static void SkaarjStraferight7(Ent self) { Skframe(self, 178, SkaarjStraferight8, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, 60); }
    internal static void SkaarjStraferight6(Ent self) { Skframe(self, 177, SkaarjStraferight7, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, 60); }
    internal static void SkaarjStraferight5(Ent self) { Skframe(self, 176, SkaarjStraferight6, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, 60); }
    internal static void SkaarjStraferight4(Ent self) { Skframe(self, 175, SkaarjStraferight5, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, 60); }
    internal static void SkaarjStraferight3(Ent self) { Skframe(self, 174, SkaarjStraferight4, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, 60); }
    internal static void SkaarjStraferight2(Ent self) { Skframe(self, 173, SkaarjStraferight3, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, 60); }
    internal static void SkaarjStraferight1(Ent self) { Skframe(self, 172, SkaarjStraferight2, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, 60); }

    internal static void SkaarjStraferightFr14(Ent self)
    {
        Skframe(self, 171, SkaarjStraferight1, SkAnimtime);
        SkaarjAiScript.SkStrafe(self, 6, 60);
        if (SkaarjAiScript.SkCheckrefire(self))
            SetThink(self, SkaarjStraferightFr1);
    }

    internal static void SkaarjStraferightFr13(Ent self) { Skframe(self, 170, SkaarjStraferightFr14, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, 60); }
    internal static void SkaarjStraferightFr12(Ent self) { Skframe(self, 169, SkaarjStraferightFr13, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, 60); }
    internal static void SkaarjStraferightFr11(Ent self) { Skframe(self, 168, SkaarjStraferightFr12, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, 60); }
    internal static void SkaarjStraferightFr10(Ent self) { Skframe(self, 167, SkaarjStraferightFr11, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, 60); }

    internal static void SkaarjStraferightFr9(Ent self)
    {
        Skframe(self, 166, SkaarjStraferightFr10, SkAnimtime);
        SkaarjFire(self, V(8, -16, 16), V(8, 24, 16));
        SkaarjAiScript.SkStrafe(self, 6, 60);
    }

    internal static void SkaarjStraferightFr8(Ent self) { Skframe(self, 165, SkaarjStraferightFr9, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, 60); }
    internal static void SkaarjStraferightFr7(Ent self) { Skframe(self, 164, SkaarjStraferightFr8, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, 60); }
    internal static void SkaarjStraferightFr6(Ent self) { Skframe(self, 163, SkaarjStraferightFr7, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, 60); }
    internal static void SkaarjStraferightFr5(Ent self) { Skframe(self, 162, SkaarjStraferightFr6, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, 60); }
    internal static void SkaarjStraferightFr4(Ent self) { Skframe(self, 161, SkaarjStraferightFr5, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, 60); }
    internal static void SkaarjStraferightFr3(Ent self) { Skframe(self, 160, SkaarjStraferightFr4, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, 60); }
    internal static void SkaarjStraferightFr2(Ent self) { Skframe(self, 159, SkaarjStraferightFr3, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, 60); }
    internal static void SkaarjStraferightFr1(Ent self) { Skframe(self, 158, SkaarjStraferightFr2, SkAnimtime); SkaarjAiScript.SkStrafe(self, 6, 60); }
    internal static void SkaarjFight(Ent self) { self.Cnt = 0; self.SkaarjFightFinished = Time + 1 + Random() * 1; SkaarjFight1(self); }
    internal static void SkaarjFight15(Ent self) { Skframe(self, 70, SkaarjFight1, SkAnimtime); SkaarjAiScript.SkFight(self, 0); }
    internal static void SkaarjFight14(Ent self) { Skframe(self, 69, SkaarjFight15, SkAnimtime); SkaarjAiScript.SkFight(self, 0); }
    internal static void SkaarjFight13(Ent self) { Skframe(self, 68, SkaarjFight14, SkAnimtime); SkaarjAiScript.SkFight(self, 0); }
    internal static void SkaarjFight12(Ent self) { Skframe(self, 67, SkaarjFight13, SkAnimtime); SkaarjAiScript.SkFight(self, 0); }
    internal static void SkaarjFight11(Ent self) { Skframe(self, 66, SkaarjFight12, SkAnimtime); SkaarjAiScript.SkFight(self, 0); }
    internal static void SkaarjFight10(Ent self) { Skframe(self, 65, SkaarjFight11, SkAnimtime); SkaarjAiScript.SkFight(self, 0); }
    internal static void SkaarjFight9(Ent self) { Skframe(self, 64, SkaarjFight10, SkAnimtime); SkaarjAiScript.SkFight(self, 0); }
    internal static void SkaarjFight8(Ent self) { Skframe(self, 63, SkaarjFight9, SkAnimtime); SkaarjAiScript.SkFight(self, 0); }
    internal static void SkaarjFight7(Ent self) { Skframe(self, 62, SkaarjFight8, SkAnimtime); SkaarjAiScript.SkFight(self, 0); }
    internal static void SkaarjFight6(Ent self) { Skframe(self, 61, SkaarjFight7, SkAnimtime); SkaarjAiScript.SkFight(self, 0); }
    internal static void SkaarjFight5(Ent self) { Skframe(self, 60, SkaarjFight6, SkAnimtime); SkaarjAiScript.SkFight(self, 0); }
    internal static void SkaarjFight4(Ent self) { Skframe(self, 59, SkaarjFight5, SkAnimtime); SkaarjAiScript.SkFight(self, 0); }
    internal static void SkaarjFight3(Ent self) { Skframe(self, 58, SkaarjFight4, SkAnimtime); SkaarjAiScript.SkFight(self, 0); }
    internal static void SkaarjFight2(Ent self) { Skframe(self, 57, SkaarjFight3, SkAnimtime); SkaarjAiScript.SkFight(self, 0); }
    internal static void SkaarjFight1(Ent self) { Skframe(self, 56, SkaarjFight2, SkAnimtime); SkaarjAiScript.SkFight(self, 0); }

    internal static void SkaarjJog2fight(Ent self)
    {
        if (self.Frame < 83 || self.Frame >= 93)
            self.Frame = 83;
        else
            self.Frame += 1;
        SetThink(self, SkaarjJog2fight);
        Skthink(self, SkAnimtime);
        if (self.Frame == 93)
            SetThink(self, SkaarjFight);
    }

    internal static void SkaarjRun10(Ent self) { Skframe(self, 103, SkaarjRun1, SkAnimtime); SkaarjAiScript.SkRun(self, 10); }
    internal static void SkaarjRun9(Ent self) { Skframe(self, 102, SkaarjRun10, SkAnimtime); SkaarjAiScript.SkRun(self, 5); }
    internal static void SkaarjRun8(Ent self) { Skframe(self, 101, SkaarjRun9, SkAnimtime); SkaarjAiScript.SkRun(self, 18); }
    internal static void SkaarjRun7(Ent self) { Skframe(self, 100, SkaarjRun8, SkAnimtime); SkaarjAiScript.SkRun(self, 22); }
    internal static void SkaarjRun6(Ent self) { Skframe(self, 99, SkaarjRun7, SkAnimtime); SkaarjAiScript.SkRun(self, 22); }
    internal static void SkaarjRun5(Ent self) { Skframe(self, 98, SkaarjRun6, SkAnimtime); SkaarjAiScript.SkRun(self, 10); }
    internal static void SkaarjRun4(Ent self) { Skframe(self, 97, SkaarjRun5, SkAnimtime); SkaarjAiScript.SkRun(self, 5); }
    internal static void SkaarjRun3(Ent self) { Skframe(self, 96, SkaarjRun4, SkAnimtime); SkaarjAiScript.SkRun(self, 18); }
    internal static void SkaarjRun2(Ent self) { Skframe(self, 95, SkaarjRun3, SkAnimtime); SkaarjAiScript.SkRun(self, 22); }

    internal static void SkaarjRun1(Ent self)
    {
        self.State = SkaarjAiScript.SkStRun;
        Skframe(self, 94, SkaarjRun2, SkAnimtime);
        if (SkaarjAiScript.SkCheckrefire(self))
        {
            SkaarjRunfire1(self);
            return;
        }
        self.AttackFinished = Time + 0.5f;
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "skaarj/chalnge1s.wav", 1, AttnNorm);
        SkaarjAiScript.SkRun(self, 22);
    }

    internal static void SkaarjRunfire10(Ent self) { Skframe(self, 251, SkaarjRun1, SkAnimtime); SkaarjAiScript.SkRun(self, 10); }
    internal static void SkaarjRunfire9(Ent self) { Skframe(self, 250, SkaarjRunfire10, SkAnimtime); SkaarjAiScript.SkRun(self, 5); }
    internal static void SkaarjRunfire8(Ent self) { Skframe(self, 249, SkaarjRunfire9, SkAnimtime); SkaarjAiScript.SkRun(self, 18); }

    internal static void SkaarjRunfire7(Ent self)
    {
        Skframe(self, 248, SkaarjRunfire8, SkAnimtime);
        SkaarjFire(self, V(32, -24, 16), V(32, 24, 16));
        SkaarjAiScript.SkRun(self, 22);
    }

    internal static void SkaarjRunfire6(Ent self) { Skframe(self, 247, SkaarjRunfire7, SkAnimtime); SkaarjAiScript.SkRun(self, 22); }
    internal static void SkaarjRunfire5(Ent self) { Skframe(self, 246, SkaarjRunfire6, SkAnimtime); SkaarjAiScript.SkRun(self, 10); }
    internal static void SkaarjRunfire4(Ent self) { Skframe(self, 245, SkaarjRunfire5, SkAnimtime); SkaarjAiScript.SkRun(self, 5); }
    internal static void SkaarjRunfire3(Ent self) { Skframe(self, 244, SkaarjRunfire4, SkAnimtime); SkaarjAiScript.SkRun(self, 18); }
    internal static void SkaarjRunfire2(Ent self) { Skframe(self, 243, SkaarjRunfire3, SkAnimtime); SkaarjAiScript.SkRun(self, 22); }

    internal static void SkaarjRunfire1(Ent self)
    {
        Skframe(self, 242, SkaarjRunfire2, SkAnimtime);
        self.AttackFinished = Time + 0.5f;
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "skaarj/chalnge1s.wav", 1, AttnNorm);
        SkaarjAiScript.SkRun(self, 22);
    }

    internal static void SkaarjRunCharge10(Ent self) { Skframe(self, 103, SkaarjRunCharge1, SkAnimtime); SkaarjAiScript.SkRunCharge(self, 10); }
    internal static void SkaarjRunCharge9(Ent self) { Skframe(self, 102, SkaarjRunCharge10, SkAnimtime); SkaarjAiScript.SkRunCharge(self, 5); }
    internal static void SkaarjRunCharge8(Ent self) { Skframe(self, 101, SkaarjRunCharge9, SkAnimtime); SkaarjAiScript.SkRunCharge(self, 18); }
    internal static void SkaarjRunCharge7(Ent self) { Skframe(self, 100, SkaarjRunCharge8, SkAnimtime); SkaarjAiScript.SkRunCharge(self, 22); }
    internal static void SkaarjRunCharge6(Ent self) { Skframe(self, 99, SkaarjRunCharge7, SkAnimtime); SkaarjAiScript.SkRunCharge(self, 22); }
    internal static void SkaarjRunCharge5(Ent self) { Skframe(self, 98, SkaarjRunCharge6, SkAnimtime); SkaarjAiScript.SkRunCharge(self, 10); }
    internal static void SkaarjRunCharge4(Ent self) { Skframe(self, 97, SkaarjRunCharge5, SkAnimtime); SkaarjAiScript.SkRunCharge(self, 5); }
    internal static void SkaarjRunCharge3(Ent self) { Skframe(self, 96, SkaarjRunCharge4, SkAnimtime); SkaarjAiScript.SkRunCharge(self, 18); }
    internal static void SkaarjRunCharge2(Ent self) { Skframe(self, 95, SkaarjRunCharge3, SkAnimtime); SkaarjAiScript.SkRunCharge(self, 22); }

    internal static void SkaarjRunCharge1(Ent self)
    {
        Skframe(self, 94, SkaarjRunCharge2, SkAnimtime);
        if (SkaarjAiScript.SkCheckrefire(self))
        {
            SkaarjRunfireCharge1(self);
            return;
        }
        self.AttackFinished = Time + 0.5f;
        if (VLen(self.Origin + self.ViewOfs - self.Enemy.Origin - self.Enemy.ViewOfs) > 300)
        {
            SkaarjJog2fight(self);
            return;
        }
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "skaarj/chalnge1s.wav", 1, AttnNorm);
        SkaarjAiScript.SkRunCharge(self, 22);
    }

    internal static void SkaarjRunfireCharge10(Ent self) { Skframe(self, 251, SkaarjRunCharge1, SkAnimtime); SkaarjAiScript.SkRunCharge(self, 10); }
    internal static void SkaarjRunfireCharge9(Ent self) { Skframe(self, 250, SkaarjRunfireCharge10, SkAnimtime); SkaarjAiScript.SkRunCharge(self, 5); }
    internal static void SkaarjRunfireCharge8(Ent self) { Skframe(self, 249, SkaarjRunfireCharge9, SkAnimtime); SkaarjAiScript.SkRunCharge(self, 18); }

    internal static void SkaarjRunfireCharge7(Ent self)
    {
        Skframe(self, 248, SkaarjRunfireCharge8, SkAnimtime);
        SkaarjFire(self, V(32, -24, 16), V(32, 24, 16));
        SkaarjAiScript.SkRunCharge(self, 22);
    }

    internal static void SkaarjRunfireCharge6(Ent self) { Skframe(self, 247, SkaarjRunfireCharge7, SkAnimtime); SkaarjAiScript.SkRunCharge(self, 22); }
    internal static void SkaarjRunfireCharge5(Ent self) { Skframe(self, 246, SkaarjRunfireCharge6, SkAnimtime); SkaarjAiScript.SkRunCharge(self, 10); }
    internal static void SkaarjRunfireCharge4(Ent self) { Skframe(self, 245, SkaarjRunfireCharge5, SkAnimtime); SkaarjAiScript.SkRunCharge(self, 5); }
    internal static void SkaarjRunfireCharge3(Ent self) { Skframe(self, 244, SkaarjRunfireCharge4, SkAnimtime); SkaarjAiScript.SkRunCharge(self, 18); }
    internal static void SkaarjRunfireCharge2(Ent self) { Skframe(self, 243, SkaarjRunfireCharge3, SkAnimtime); SkaarjAiScript.SkRunCharge(self, 22); }

    internal static void SkaarjRunfireCharge1(Ent self)
    {
        Skframe(self, 242, SkaarjRunfireCharge2, SkAnimtime);
        self.AttackFinished = Time + 0.5f;
        if (VLen(self.Origin + self.ViewOfs - self.Enemy.Origin - self.Enemy.ViewOfs) > 300)
            SkaarjJog2fight(self);
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "skaarj/chalnge1s.wav", 1, AttnNorm);
        SkaarjAiScript.SkRunCharge(self, 22);
    }

    internal static void SkaarjLungetouch(Ent self, Ent toucher)
    {
        if (self.Health <= 0)
        {
            SetTouch(self, null);
            return;
        }
        if (toucher.Takedamage != 0)
        {
            if (VLen(self.Velocity) > 400)
            {
                float ldmg = 30 + 10 * Random();
                TDamage(toucher, self, self, ldmg, DeathType.Skaarj);
            }
        }
        if (!TCheckbottom(self))
        {
            if (IsOnGround(self))
                SetTouch(self, null);
            return;
        }
        SetTouch(self, null);
    }

    internal static void SkaarjLunge13(Ent self) { Skframe(self, 157, SkaarjJog2fight, SkAnimtime); AiForward(self, 15); }
    internal static void SkaarjLunge12(Ent self) { Skframe(self, 156, SkaarjLunge13, SkAnimtime); AiForward(self, 20); SetTouch(self, null); }
    internal static void SkaarjLunge11(Ent self) { Skframe(self, 155, SkaarjLunge12, SkAnimtime); AiForward(self, 20); }
    internal static void SkaarjLunge10(Ent self) { Skframe(self, 154, SkaarjLunge11, SkAnimtime); }
    internal static void SkaarjLunge9(Ent self) { Skframe(self, 153, SkaarjLunge10, SkAnimtime); }
    internal static void SkaarjLunge8(Ent self) { Skframe(self, 152, SkaarjLunge9, SkAnimtime); }
    internal static void SkaarjLunge7(Ent self) { Skframe(self, 151, SkaarjLunge8, SkAnimtime); }
    internal static void SkaarjLunge6(Ent self) { Skframe(self, 150, SkaarjLunge7, SkAnimtime); }
    internal static void SkaarjLunge5(Ent self) { Skframe(self, 149, SkaarjLunge6, SkAnimtime); }
    internal static void SkaarjLunge4(Ent self) { Skframe(self, 148, SkaarjLunge5, SkAnimtime); }
    internal static void SkaarjLunge3(Ent self) { Skframe(self, 147, SkaarjLunge4, SkAnimtime); }

    internal static void SkaarjLunge2(Ent self)
    {
        Skframe(self, 146, SkaarjLunge3, SkAnimtime);
        MakeVectors(self.Angles);
        self.Origin = self.Origin with { Z = self.Origin.Z + 1 };
        self.Velocity = v_forward * 400 + V(0, 0, 250);
        SetTouch(self, SkaarjLungetouch);
        UnsetOnGround(self);
    }

    internal static void SkaarjLunge1(Ent self)
    {
        Skframe(self, 145, SkaarjLunge2, SkAnimtime);
        AiForward(self, 22);
        PlaySound(self, ChVoice, "skaarj/lunge1sk.wav", 1, AttnNorm);
    }

    internal static void SkaarjSpindamage(Ent self)
    {
        if (self.SkaarjSpinFinished)
            return;
        Vector3 dest = Normalize(self.Enemy.Origin - self.Origin);
        TraceLine(self.Origin, self.Origin + dest * 80, 0, self);
        if (trace_ent == self.Enemy)
        {
            TDamage(self.Enemy, self, self, 30, DeathType.Skaarj);
            self.SkaarjSpinFinished = true;
        }
    }

    internal static void SkaarjSpin20(Ent self) { Skframe(self, 205, SkaarjFight, SkSpintime); self.SkaarjSpinFinished = false; }
    internal static void SkaarjSpin19(Ent self) { Skframe(self, 204, SkaarjSpin20, SkSpintime); }
    internal static void SkaarjSpin18(Ent self) { Skframe(self, 203, SkaarjSpin19, SkSpintime); SkaarjSpindamage(self); }
    internal static void SkaarjSpin17(Ent self) { Skframe(self, 202, SkaarjSpin18, SkSpintime); SkaarjSpindamage(self); }
    internal static void SkaarjSpin16(Ent self) { Skframe(self, 201, SkaarjSpin17, SkSpintime); SkaarjSpindamage(self); }
    internal static void SkaarjSpin15(Ent self) { Skframe(self, 200, SkaarjSpin16, SkSpintime); SkaarjSpindamage(self); }
    internal static void SkaarjSpin14(Ent self) { Skframe(self, 199, SkaarjSpin15, SkSpintime); SkaarjSpindamage(self); }
    internal static void SkaarjSpin13(Ent self) { Skframe(self, 198, SkaarjSpin14, SkSpintime); SkaarjSpindamage(self); }
    internal static void SkaarjSpin12(Ent self) { Skframe(self, 197, SkaarjSpin13, SkSpintime); SkaarjSpindamage(self); }
    internal static void SkaarjSpin11(Ent self) { Skframe(self, 196, SkaarjSpin12, SkSpintime); SkaarjSpindamage(self); }
    internal static void SkaarjSpin10(Ent self) { Skframe(self, 195, SkaarjSpin11, SkSpintime); SkaarjSpindamage(self); }
    internal static void SkaarjSpin9(Ent self) { Skframe(self, 194, SkaarjSpin10, SkSpintime); }
    internal static void SkaarjSpin8(Ent self) { Skframe(self, 193, SkaarjSpin9, SkSpintime); }
    internal static void SkaarjSpin7(Ent self) { Skframe(self, 192, SkaarjSpin8, SkSpintime); }
    internal static void SkaarjSpin6(Ent self) { Skframe(self, 191, SkaarjSpin7, SkSpintime); }
    internal static void SkaarjSpin5(Ent self) { Skframe(self, 190, SkaarjSpin6, SkSpintime); }
    internal static void SkaarjSpin4(Ent self) { Skframe(self, 189, SkaarjSpin5, SkSpintime); }
    internal static void SkaarjSpin3(Ent self) { Skframe(self, 188, SkaarjSpin4, SkSpintime); }
    internal static void SkaarjSpin2(Ent self) { Skframe(self, 187, SkaarjSpin3, SkSpintime); }
    internal static void SkaarjSpin1(Ent self) { Skframe(self, 186, SkaarjSpin2, SkSpintime); self.SkaarjSpinFinished = false; }

    internal static void SkaarjMelee(Ent self)
    {
        if (Random() < 0.3f)
            SkaarjClaw1(self);
        else
            SkaarjSpin1(self);
    }

    internal static void SkaarjClawdamage(Ent self, float side)
    {
        AiFace(self);
        if (VLen(self.Enemy.Origin - self.Origin) > 100)
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        float ldmg = 10 + 10 * Random();
        TDamage(self.Enemy, self, self, ldmg, DeathType.Skaarj);
        MakeVectors(self.Angles);
        SpawnMeatSpray(self, self.Origin + v_forward * 16, side * v_right);
    }

    internal static void SkaarjClaw11(Ent self) { Skframe(self, 10, SkaarjFight, SkAnimtime); SkaarjAiScript.SkTrymelee(self); }
    internal static void SkaarjClaw10(Ent self) { Skframe(self, 9, SkaarjClaw11, SkAnimtime); }
    internal static void SkaarjClaw9(Ent self) { Skframe(self, 8, SkaarjClaw10, SkAnimtime); }
    internal static void SkaarjClaw8(Ent self) { Skframe(self, 7, SkaarjClaw9, SkAnimtime); SkaarjClawdamage(self, -200); }
    internal static void SkaarjClaw7(Ent self) { Skframe(self, 6, SkaarjClaw8, SkAnimtime); }
    internal static void SkaarjClaw6(Ent self) { Skframe(self, 5, SkaarjClaw7, SkAnimtime); }
    internal static void SkaarjClaw5(Ent self) { Skframe(self, 4, SkaarjClaw6, SkAnimtime); }
    internal static void SkaarjClaw4(Ent self) { Skframe(self, 3, SkaarjClaw5, SkAnimtime); }
    internal static void SkaarjClaw3(Ent self) { Skframe(self, 2, SkaarjClaw4, SkAnimtime); SkaarjClawdamage(self, 200); }
    internal static void SkaarjClaw2(Ent self) { Skframe(self, 1, SkaarjClaw3, SkAnimtime); }
    internal static void SkaarjClaw1(Ent self) { Skframe(self, 0, SkaarjClaw2, SkAnimtime); }
    internal static void SkaarjLeftdodge13(Ent self) { Skframe(self, 116, SkaarjRun1, SkAnimtime); SkaarjAiScript.SkSide(self, 25, -60); }
    internal static void SkaarjLeftdodge12(Ent self) { Skframe(self, 115, SkaarjLeftdodge13, SkAnimtime); SkaarjAiScript.SkSide(self, 25, -60); }
    internal static void SkaarjLeftdodge11(Ent self) { Skframe(self, 114, SkaarjLeftdodge12, SkAnimtime); SkaarjAiScript.SkSide(self, 25, -60); }
    internal static void SkaarjLeftdodge10(Ent self) { Skframe(self, 113, SkaarjLeftdodge11, SkAnimtime); SkaarjAiScript.SkSide(self, 25, -60); }
    internal static void SkaarjLeftdodge9(Ent self) { Skframe(self, 112, SkaarjLeftdodge10, SkAnimtime); SkaarjAiScript.SkSide(self, 25, -60); }
    internal static void SkaarjLeftdodge8(Ent self) { Skframe(self, 111, SkaarjLeftdodge9, SkAnimtime); SkaarjAiScript.SkSide(self, 25, -60); }
    internal static void SkaarjLeftdodge7(Ent self) { Skframe(self, 110, SkaarjLeftdodge8, SkAnimtime); SkaarjAiScript.SkSide(self, 25, -60); }
    internal static void SkaarjLeftdodge6(Ent self) { Skframe(self, 109, SkaarjLeftdodge7, SkAnimtime); SkaarjAiScript.SkSide(self, 25, -60); }
    internal static void SkaarjLeftdodge5(Ent self) { Skframe(self, 108, SkaarjLeftdodge6, SkAnimtime); SkaarjAiScript.SkSide(self, 25, -60); }
    internal static void SkaarjLeftdodge4(Ent self) { Skframe(self, 107, SkaarjLeftdodge5, SkAnimtime); SkaarjAiScript.SkSide(self, 15, -60); }
    internal static void SkaarjLeftdodge3(Ent self) { Skframe(self, 106, SkaarjLeftdodge4, SkAnimtime); SkaarjAiScript.SkSide(self, 15, -60); }
    internal static void SkaarjLeftdodge2(Ent self) { Skframe(self, 105, SkaarjLeftdodge3, SkAnimtime); SkaarjAiScript.SkSide(self, 15, -60); }

    internal static void SkaarjLeftdodge1(Ent self)
    {
        self.State = SkaarjAiScript.SkStDodgeLeft;
        Skframe(self, 104, SkaarjLeftdodge2, SkAnimtime);
        SkaarjAiScript.SkSide(self, 15, -60);
    }

    internal static void SkaarjRightdodge13(Ent self) { Skframe(self, 241, SkaarjRun1, SkAnimtime); SkaarjAiScript.SkSide(self, 25, 60); }
    internal static void SkaarjRightdodge12(Ent self) { Skframe(self, 240, SkaarjRightdodge13, SkAnimtime); SkaarjAiScript.SkSide(self, 25, 60); }
    internal static void SkaarjRightdodge11(Ent self) { Skframe(self, 239, SkaarjRightdodge12, SkAnimtime); SkaarjAiScript.SkSide(self, 25, 60); }
    internal static void SkaarjRightdodge10(Ent self) { Skframe(self, 238, SkaarjRightdodge11, SkAnimtime); SkaarjAiScript.SkSide(self, 25, 60); }
    internal static void SkaarjRightdodge9(Ent self) { Skframe(self, 237, SkaarjRightdodge10, SkAnimtime); SkaarjAiScript.SkSide(self, 25, 60); }
    internal static void SkaarjRightdodge8(Ent self) { Skframe(self, 236, SkaarjRightdodge9, SkAnimtime); SkaarjAiScript.SkSide(self, 25, 60); }
    internal static void SkaarjRightdodge7(Ent self) { Skframe(self, 235, SkaarjRightdodge8, SkAnimtime); SkaarjAiScript.SkSide(self, 25, 60); }
    internal static void SkaarjRightdodge6(Ent self) { Skframe(self, 234, SkaarjRightdodge7, SkAnimtime); SkaarjAiScript.SkSide(self, 25, 60); }
    internal static void SkaarjRightdodge5(Ent self) { Skframe(self, 233, SkaarjRightdodge6, SkAnimtime); SkaarjAiScript.SkSide(self, 25, 60); }
    internal static void SkaarjRightdodge4(Ent self) { Skframe(self, 232, SkaarjRightdodge5, SkAnimtime); SkaarjAiScript.SkSide(self, 15, 60); }
    internal static void SkaarjRightdodge3(Ent self) { Skframe(self, 231, SkaarjRightdodge4, SkAnimtime); SkaarjAiScript.SkSide(self, 15, 60); }
    internal static void SkaarjRightdodge2(Ent self) { Skframe(self, 230, SkaarjRightdodge3, SkAnimtime); SkaarjAiScript.SkSide(self, 15, 60); }

    internal static void SkaarjRightdodge1(Ent self)
    {
        self.State = SkaarjAiScript.SkStDodgeRight;
        Skframe(self, 229, SkaarjRightdodge2, SkAnimtime);
        SkaarjAiScript.SkSide(self, 15, 60);
    }

    internal static void SkaarjPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        float r = Random();
        if (r < 0.5f)
            PlaySound(self, ChVoice, "skaarj/injur1sk.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "skaarj/injur2sk.wav", 1, AttnNorm);
        self.SkPainanimFinished = Time + 0.25f;
        self.PainFinished = Time + 0.6f;
        self.Cnt += 1;
        if (self.State != SkaarjAiScript.SkStDodgeLeft && self.State != SkaarjAiScript.SkStDodgeRight)
        {
            if (r < 0.5f)
                self.Frame = 11;
            else
                self.Frame = 82;
        }
        if (self.Cnt > 3)
            SetThink(self, SkaarjFight);
    }

    internal static void SkaarjMissileTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (toucher.Classname == self.Classname)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        float damg = 10;
        if (toucher.Health != 0)
            TDamage(toucher, self, self.Owner, damg, self.Projectiledeathtype);
        PlaySound(self, ChWeaponSingle, "skaarj/skrjimp.wav", 1, AttnNorm);
        Delete(self);
    }

    internal static void SkaarjMissile(Ent self, Vector3 org, Vector3 dir)
    {
        Ent newmis = SpawnEntity();
        newmis.Flags = FlProjectile;
        newmis.Owner = self;
        SetMovetype(newmis, MovetypeFlymissile);
        newmis.Solid = SolidBbox;
        newmis.Classname = "skaarjmissile";
        newmis.Projectiledeathtype = DeathType.Skaarj;
        newmis.Clipgroup = self.Clipgroup;
        newmis.Velocity = dir * 500;
        newmis.Angles = VecToAngles(newmis.Velocity);
        SetTouch(newmis, SkaarjMissileTouch);
        newmis.Nextthink = Time + 5;
        SetThink(newmis, Delete);
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        SetOrigin(newmis, org);
        Push(Lists.Projectiles, newmis);
        CsqcProjectile(newmis, true, QuakeProjectileId.SkaarjBullet, true);
    }

    internal static void SkaarjFire(Ent self, Vector3 org1, Vector3 org2)
    {
        PlaySound(self, ChWeaponSingle, "skaarj/skrjshot.wav", 1, AttnNorm);
        Ent en = self.Enemy;
        Vector3 dir = en.Origin + (en.Velocity * VLen(self.Origin - self.Enemy.Origin) / 500);
        dir = Normalize(dir - self.Origin);
        FixedMakeVectors(self.Angles);
        SkaarjMissile(self, self.Origin + v_right * (-org1.Y) + v_up * org1.Z, dir);
        SkaarjMissile(self, self.Origin + v_right * (-org2.Y) + v_up * org2.Z, dir);
    }

    internal static void SkaarjDieA(Ent self)
    {
        self.Solid = SolidNot;
        if (self.Frame < 31 || self.Frame > 43)
            self.Frame = 31;
        else
            self.Frame += 1;
        if (self.Frame < 43)
        {
            SetThink(self, SkaarjDieA);
            self.Nextthink = Time + 0.075f;
        }
        else
            CorpseThink(self);
    }

    internal static void SkaarjDieB(Ent self)
    {
        self.Solid = SolidNot;
        if (self.Frame < 44 || self.Frame > 54)
            self.Frame = 44;
        else
            self.Frame += 1;
        if (self.Frame < 54)
        {
            SetThink(self, SkaarjDieA);
            self.Nextthink = Time + 0.075f;
        }
        else
            CorpseThink(self);
    }

    internal static void SkaarjDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "skaarj/death1sk.wav", 1, AttnNorm);
        if (Random() < 0.5f)
            SkaarjDieA(self);
        else
            SkaarjDieB(self);
    }

    internal static void SpawnMonsterSkaarj(Ent self) { MonsterStart(self, true, Monsters.Skaarj); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if ((actor.Spawnflags & 4) != 0)
            actor.ThStand = SkaarjSit;
        else
            actor.ThStand = SkaarjStand;
        actor.Health = 500;
        actor.Gibhealth = -50;
        actor.ThWalk = SkaarjWalk1;
        actor.ThRun = SkaarjFight;
        actor.ThPain = SkaarjPain;
        actor.ThDie = SkaarjDie;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "skaarj/syl13sk.wav", 1, AttnNorm);
        return true;
    }
}
