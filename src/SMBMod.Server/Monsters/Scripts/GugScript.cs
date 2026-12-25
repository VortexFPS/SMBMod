#nullable disable warnings
// Converted from common/monsters/monster/gug.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class GugScript
{
    internal static float Mrandom(float num)
    {
        return 0.5f * num - num * Random();
    }

    internal static void GugShakeThink(Ent self)
    {
        if (Time > self.Ltime)
        {
            Delete(self);
            return;
        }
        self.Nextthink = Time + 0.01f;
        SetThink(self, GugShakeThink);
        self.Enemy.Punchangle = self.Enemy.Punchangle with { X = (Time - self.Ltime) * Random() * 10 };
        self.Enemy.Punchangle = self.Enemy.Punchangle with { Y = (Time - self.Ltime) * Random() * 10 };
        self.Enemy.Punchangle = self.Enemy.Punchangle with { Z = (Time - self.Ltime) * Random() * 10 };
    }

    internal static void GugScreenShake(Ent self, float stime, Ent eshake)
    {
        Ent qent = SpawnEntity();
        qent.Classname = "gug_screen_shake";
        qent.Owner = self;
        qent.Realowner = self;
        qent.Enemy = eshake;
        SetMovetype(qent, MovetypeNone);
        qent.Solid = SolidNot;
        qent.Nextthink = Time + 0.01f;
        SetThink(qent, GugShakeThink);
        qent.Ltime = Time + stime;
        SetSize(qent, Vector3.Zero, Vector3.Zero);
        SetOrigin(qent, self.Origin);
    }

    internal static void GugQuakeThink(Ent self)
    {
        if (Time > self.Ltime)
        {
            Delete(self);
            return;
        }
        self.Nextthink = Time + 0.08f;
        SetThink(self, GugQuakeThink);
        foreach (Ent it in InRadius(self.Origin, 800))
        {
            if (!(it != self.Owner && it.Takedamage == DamageAim && IsOnGround(it) && (it.Flags & FlFly) == 0))
                continue;
            Vector3 org = (it.Absmin + it.Absmax) * 0.5f;
            float points = Max(0, 0.01f * VLen(it.Origin - org));
            points -= 9;
            if (points <= 0)
                continue;
            it.Punchangle = it.Punchangle with { X = (Time - self.Ltime) * Random() * 4 };
            it.Punchangle = it.Punchangle with { Y = (Time - self.Ltime) * Random() * 4 };
            it.Punchangle = it.Punchangle with { Z = (Time - self.Ltime) * Random() * 4 };
            if (IsOnGround(it))
            {
                UnsetOnGround(it);
                it.Velocity = it.Velocity with { Z = it.Velocity.Z + Random() * 150 };
            }
        }
    }

    internal static void GugQuake(Ent self, float stime)
    {
        self.TWidth = Time + 4.5f;
        Ent qent = SpawnEntity();
        qent.Classname = "gug_quake";
        qent.Owner = self;
        SetMovetype(qent, MovetypeNone);
        qent.Solid = SolidNot;
        qent.Realowner = self;
        SetThink(qent, GugQuakeThink);
        qent.Nextthink = Time + 0.1f;
        qent.Ltime = Time + stime;
        SetSize(qent, Vector3.Zero, Vector3.Zero);
        SetOrigin(qent, self.Origin);
    }

    internal static void GugQuakeDamage(Ent self)
    {
        foreach (Ent it in InRadius(self.Origin, 800))
        {
            if (!(it != self && it.Takedamage == DamageAim && (it.Flags & FlFly) == 0 && DamageValidTarget(it, self)))
                continue;
            Vector3 org = (it.Absmin + it.Absmax) * 0.5f;
            float points = Max(0, 0.01f * VLen(it.Origin - org));
            points -= 9;
            if (points <= 0)
                continue;
            if (IsPlayer(it) || CanDamage(it, self))
                TDamage(it, self, self, points, DeathType.Gug);
        }
    }

    internal static void GugQuake24(Ent self) { SetAnim(self, 193, GugRun1); }
    internal static void GugQuake23(Ent self) { SetAnim(self, 192, GugQuake24); }
    internal static void GugQuake22(Ent self) { SetAnim(self, 191, GugQuake23); }
    internal static void GugQuake21(Ent self) { SetAnim(self, 190, GugQuake22); }
    internal static void GugQuake20(Ent self) { SetAnim(self, 189, GugQuake21); }
    internal static void GugQuake19(Ent self) { SetAnim(self, 188, GugQuake20); }
    internal static void GugQuake18(Ent self) { SetAnim(self, 187, GugQuake19); }
    internal static void GugQuake17(Ent self) { SetAnim(self, 186, GugQuake18); GugQuakeDamage(self); }
    internal static void GugQuake16(Ent self) { SetAnim(self, 185, GugQuake17); }
    internal static void GugQuake15(Ent self) { SetAnim(self, 184, GugQuake16); GugQuakeDamage(self); }
    internal static void GugQuake14(Ent self) { SetAnim(self, 183, GugQuake15); }
    internal static void GugQuake13(Ent self) { SetAnim(self, 182, GugQuake14); GugQuakeDamage(self); }
    internal static void GugQuake12(Ent self) { SetAnim(self, 181, GugQuake13); }
    internal static void GugQuake11(Ent self) { SetAnim(self, 180, GugQuake12); GugQuakeDamage(self); }
    internal static void GugQuake10(Ent self) { SetAnim(self, 179, GugQuake11); }

    internal static void GugQuake9(Ent self)
    {
        SetAnim(self, 178, GugQuake10);
        GugQuake(self, 3.3f);
        GugQuakeDamage(self);
        self.PainFinished = Time + 1.6f;
    }

    internal static void GugQuake8(Ent self) { SetAnim(self, 177, GugQuake9); }
    internal static void GugQuake7(Ent self) { SetAnim(self, 176, GugQuake8); }
    internal static void GugQuake6(Ent self) { SetAnim(self, 175, GugQuake7); AiFace(self); }
    internal static void GugQuake5(Ent self) { SetAnim(self, 174, GugQuake6); AiFace(self); }
    internal static void GugQuake4(Ent self) { SetAnim(self, 173, GugQuake5); AiFace(self); }
    internal static void GugQuake3(Ent self) { SetAnim(self, 172, GugQuake4); AiFace(self); }
    internal static void GugQuake2(Ent self) { SetAnim(self, 171, GugQuake3); AiFace(self); }
    internal static void GugQuake1(Ent self) { SetAnim(self, 170, GugQuake2); AiFace(self); }
    internal static void GugStand80(Ent self) { SetAnim(self, 81, GugChoosestand); AiStand(self); }
    internal static void GugStand79(Ent self) { SetAnim(self, 80, GugStand80); AiStand(self); }
    internal static void GugStand78(Ent self) { SetAnim(self, 79, GugStand79); AiStand(self); }
    internal static void GugStand77(Ent self) { SetAnim(self, 78, GugStand78); AiStand(self); }
    internal static void GugStand76(Ent self) { SetAnim(self, 77, GugStand77); AiStand(self); }
    internal static void GugStand75(Ent self) { SetAnim(self, 76, GugStand76); AiStand(self); }
    internal static void GugStand74(Ent self) { SetAnim(self, 75, GugStand75); AiStand(self); }
    internal static void GugStand73(Ent self) { SetAnim(self, 74, GugStand74); AiStand(self); }
    internal static void GugStand72(Ent self) { SetAnim(self, 73, GugStand73); AiStand(self); }
    internal static void GugStand71(Ent self) { SetAnim(self, 72, GugStand72); AiStand(self); }
    internal static void GugStand70(Ent self) { SetAnim(self, 71, GugStand71); AiStand(self); }
    internal static void GugStand69(Ent self) { SetAnim(self, 70, GugStand70); AiStand(self); }
    internal static void GugStand68(Ent self) { SetAnim(self, 69, GugStand69); AiStand(self); }
    internal static void GugStand67(Ent self) { SetAnim(self, 68, GugStand68); AiStand(self); }
    internal static void GugStand66(Ent self) { SetAnim(self, 67, GugStand67); AiStand(self); }
    internal static void GugStand65(Ent self) { SetAnim(self, 66, GugStand66); AiStand(self); }
    internal static void GugStand64(Ent self) { SetAnim(self, 65, GugStand65); AiStand(self); }
    internal static void GugStand63(Ent self) { SetAnim(self, 64, GugStand64); AiStand(self); }
    internal static void GugStand62(Ent self) { SetAnim(self, 63, GugStand63); AiStand(self); }
    internal static void GugStand61(Ent self) { SetAnim(self, 62, GugStand62); AiStand(self); }
    internal static void GugStand60(Ent self) { SetAnim(self, 61, GugChoosestand); AiStand(self); }
    internal static void GugStand59(Ent self) { SetAnim(self, 60, GugStand60); AiStand(self); }
    internal static void GugStand58(Ent self) { SetAnim(self, 59, GugStand59); AiStand(self); }
    internal static void GugStand57(Ent self) { SetAnim(self, 58, GugStand58); AiStand(self); }
    internal static void GugStand56(Ent self) { SetAnim(self, 57, GugStand57); AiStand(self); }
    internal static void GugStand55(Ent self) { SetAnim(self, 56, GugStand56); AiStand(self); }
    internal static void GugStand54(Ent self) { SetAnim(self, 55, GugStand55); AiStand(self); }
    internal static void GugStand53(Ent self) { SetAnim(self, 54, GugStand54); AiStand(self); }
    internal static void GugStand52(Ent self) { SetAnim(self, 53, GugStand53); AiStand(self); }
    internal static void GugStand51(Ent self) { SetAnim(self, 52, GugStand52); AiStand(self); }
    internal static void GugStand50(Ent self) { SetAnim(self, 51, GugStand51); AiStand(self); }
    internal static void GugStand49(Ent self) { SetAnim(self, 50, GugStand50); AiStand(self); }
    internal static void GugStand48(Ent self) { SetAnim(self, 49, GugStand49); AiStand(self); }
    internal static void GugStand47(Ent self) { SetAnim(self, 48, GugStand48); AiStand(self); }
    internal static void GugStand46(Ent self) { SetAnim(self, 47, GugStand47); AiStand(self); }
    internal static void GugStand45(Ent self) { SetAnim(self, 46, GugStand46); AiStand(self); }
    internal static void GugStand44(Ent self) { SetAnim(self, 45, GugStand45); AiStand(self); }
    internal static void GugStand43(Ent self) { SetAnim(self, 44, GugStand44); AiStand(self); }
    internal static void GugStand42(Ent self) { SetAnim(self, 43, GugStand43); AiStand(self); }
    internal static void GugStand41(Ent self) { SetAnim(self, 42, GugStand42); AiStand(self); }
    internal static void GugStand40(Ent self) { SetAnim(self, 41, GugChoosestand); AiStand(self); }
    internal static void GugStand39(Ent self) { SetAnim(self, 40, GugStand40); AiStand(self); }
    internal static void GugStand38(Ent self) { SetAnim(self, 39, GugStand39); AiStand(self); }
    internal static void GugStand37(Ent self) { SetAnim(self, 38, GugStand38); AiStand(self); }
    internal static void GugStand36(Ent self) { SetAnim(self, 37, GugStand37); AiStand(self); }
    internal static void GugStand35(Ent self) { SetAnim(self, 36, GugStand36); AiStand(self); }
    internal static void GugStand34(Ent self) { SetAnim(self, 35, GugStand35); AiStand(self); }
    internal static void GugStand33(Ent self) { SetAnim(self, 34, GugStand34); AiStand(self); }
    internal static void GugStand32(Ent self) { SetAnim(self, 33, GugStand33); AiStand(self); }
    internal static void GugStand31(Ent self) { SetAnim(self, 32, GugStand32); AiStand(self); }
    internal static void GugStand30(Ent self) { SetAnim(self, 31, GugStand31); AiStand(self); }
    internal static void GugStand29(Ent self) { SetAnim(self, 30, GugStand30); AiStand(self); }
    internal static void GugStand28(Ent self) { SetAnim(self, 29, GugStand29); AiStand(self); }
    internal static void GugStand27(Ent self) { SetAnim(self, 28, GugStand28); AiStand(self); }
    internal static void GugStand26(Ent self) { SetAnim(self, 27, GugStand27); AiStand(self); }
    internal static void GugStand25(Ent self) { SetAnim(self, 26, GugStand26); AiStand(self); }
    internal static void GugStand24(Ent self) { SetAnim(self, 25, GugStand25); AiStand(self); }
    internal static void GugStand23(Ent self) { SetAnim(self, 24, GugStand24); AiStand(self); }
    internal static void GugStand22(Ent self) { SetAnim(self, 23, GugStand23); AiStand(self); }
    internal static void GugStand21(Ent self) { SetAnim(self, 22, GugStand22); AiStand(self); }
    internal static void GugStand20(Ent self) { SetAnim(self, 21, GugChoosestand); AiStand(self); }
    internal static void GugStand19(Ent self) { SetAnim(self, 20, GugStand20); AiStand(self); }
    internal static void GugStand18(Ent self) { SetAnim(self, 19, GugStand19); AiStand(self); }
    internal static void GugStand17(Ent self) { SetAnim(self, 18, GugStand18); AiStand(self); }
    internal static void GugStand16(Ent self) { SetAnim(self, 17, GugStand17); AiStand(self); }
    internal static void GugStand15(Ent self) { SetAnim(self, 16, GugStand16); AiStand(self); }
    internal static void GugStand14(Ent self) { SetAnim(self, 15, GugStand15); AiStand(self); }
    internal static void GugStand13(Ent self) { SetAnim(self, 14, GugStand14); AiStand(self); }
    internal static void GugStand12(Ent self) { SetAnim(self, 13, GugStand13); AiStand(self); }
    internal static void GugStand11(Ent self) { SetAnim(self, 12, GugStand12); AiStand(self); }
    internal static void GugStand10(Ent self) { SetAnim(self, 11, GugStand11); AiStand(self); }
    internal static void GugStand9(Ent self) { SetAnim(self, 10, GugStand10); AiStand(self); }
    internal static void GugStand8(Ent self) { SetAnim(self, 9, GugStand9); AiStand(self); }
    internal static void GugStand7(Ent self) { SetAnim(self, 8, GugStand8); AiStand(self); }
    internal static void GugStand6(Ent self) { SetAnim(self, 7, GugStand7); AiStand(self); }
    internal static void GugStand5(Ent self) { SetAnim(self, 6, GugStand6); AiStand(self); }
    internal static void GugStand4(Ent self) { SetAnim(self, 5, GugStand5); AiStand(self); }
    internal static void GugStand3(Ent self) { SetAnim(self, 4, GugStand4); AiStand(self); }
    internal static void GugStand2(Ent self) { SetAnim(self, 3, GugStand3); AiStand(self); }
    internal static void GugStand1(Ent self) { SetAnim(self, 2, GugStand2); AiStand(self); }

    internal static void GugChoosestand(Ent self)
    {
        if (Random() < 0.3f)
            PlaySound(self, ChVoice, "gug/idle.wav", 1, 0.7f);
        float rnd = Random();
        if (rnd < 0.25f)
            GugStand1(self);
        else if (rnd < 0.5f)
            GugStand21(self);
        else if (rnd < 0.75f)
            GugStand41(self);
        else
            GugStand61(self);
    }

    internal static void GugStepSound(Ent self)
    {
        float rnd = Random();
        if (rnd < 0.25f)
            PlaySound(self, ChVoice, "gug/step1.wav", 1, 0.7f);
        else if (rnd < 0.5f)
            PlaySound(self, ChVoice, "gug/step2.wav", 1, 0.7f);
        else if (rnd < 0.75f)
            PlaySound(self, ChVoice, "gug/step3.wav", 1, 0.7f);
        else
            PlaySound(self, ChVoice, "gug/step4.wav", 1, 0.7f);
        foreach (Ent it in InRadius(self.Origin, 150))
        {
            if (!(IsPlayer(it) && IsOnGround(it)))
                continue;
            GugScreenShake(self, 0.2f, it);
        }
    }

    internal static void GugWalk16(Ent self) { SetAnim(self, 97, GugWalk1); AiWalk(self, 2); }
    internal static void GugWalk15(Ent self) { SetAnim(self, 96, GugWalk16); AiWalk(self, 3); }
    internal static void GugWalk14(Ent self) { SetAnim(self, 95, GugWalk15); AiWalk(self, 4); }
    internal static void GugWalk13(Ent self) { SetAnim(self, 94, GugWalk14); AiWalk(self, 5); }
    internal static void GugWalk12(Ent self) { SetAnim(self, 93, GugWalk13); AiWalk(self, 6); }
    internal static void GugWalk11(Ent self) { SetAnim(self, 92, GugWalk12); AiWalk(self, 7); }
    internal static void GugWalk10(Ent self) { SetAnim(self, 91, GugWalk11); AiWalk(self, 8); }
    internal static void GugWalk9(Ent self) { SetAnim(self, 90, GugWalk10); AiWalk(self, 8); GugStepSound(self); }
    internal static void GugWalk8(Ent self) { SetAnim(self, 89, GugWalk9); AiWalk(self, 2); }
    internal static void GugWalk7(Ent self) { SetAnim(self, 88, GugWalk8); AiWalk(self, 3); }
    internal static void GugWalk6(Ent self) { SetAnim(self, 87, GugWalk7); AiWalk(self, 4); }
    internal static void GugWalk5(Ent self) { SetAnim(self, 86, GugWalk6); AiWalk(self, 5); }
    internal static void GugWalk4(Ent self) { SetAnim(self, 85, GugWalk5); AiWalk(self, 6); }
    internal static void GugWalk3(Ent self) { SetAnim(self, 84, GugWalk4); AiWalk(self, 7); }
    internal static void GugWalk2(Ent self) { SetAnim(self, 83, GugWalk3); AiWalk(self, 8); }
    internal static void GugWalk1(Ent self) { SetAnim(self, 82, GugWalk2); AiWalk(self, 8); GugStepSound(self); }
    internal static void GugRun8(Ent self) { SetAnim(self, 105, GugRun1); AiRun(self, 16); }
    internal static void GugRun7(Ent self) { SetAnim(self, 104, GugRun8); AiRun(self, 18); }
    internal static void GugRun6(Ent self) { SetAnim(self, 103, GugRun7); AiRun(self, 20); }
    internal static void GugRun5(Ent self) { SetAnim(self, 102, GugRun6); AiRun(self, 22); GugStepSound(self); }
    internal static void GugRun4(Ent self) { SetAnim(self, 101, GugRun5); AiRun(self, 16); }
    internal static void GugRun3(Ent self) { SetAnim(self, 100, GugRun4); AiRun(self, 18); }
    internal static void GugRun2(Ent self) { SetAnim(self, 99, GugRun3); AiRun(self, 20); }
    internal static void GugRun1(Ent self) { SetAnim(self, 98, GugRun2); AiRun(self, 22); GugStepSound(self); }

    internal static void AiGugSwing(Ent self, float dist, float yawspd)
    {
        self.YawSpeed = yawspd;
        AiFace(self);
        TMovetogoal(self, dist);
        self.YawSpeed = 15;
    }

    internal static void GugHit(Ent self, float dist, float power, float clawdmg, float stime)
    {
        MakeVectors(self.Angles);
        Vector3 dir = v_forward;
        Vector3 pushdir = dir * 100;
        foreach (Ent it in InRadius(self.Origin, dist))
        {
            if (!(it != self && it.Health > 0 && DamageValidTarget(self, self) && Visible(self, it)))
                continue;
            Vector3 pushorg = (it.Absmin + it.Absmax) * 0.5f;
            Vector3 pushdir2 = Normalize(pushorg - self.Origin) * 100;
            Vector3 veca = self.Origin + pushdir;
            Vector3 vecb = self.Origin + pushdir2;
            if (VLen(veca - vecb) < 100)
            {
                if (it == self.Enemy)
                    TDamage(it, self, self, clawdmg, DeathType.Gug);
                else
                    TDamage(it, self, self, clawdmg * 0.25f, DeathType.Gug);
                if ((it.Monsterdef.Spawnflags & MonsterBit.Boss) == 0 && (it.Monsterdef.Spawnflags & MonsterBit.Stationary) == 0)
                {
                    float vsize = VLen(it.Maxs - it.Mins);
                    if (vsize == 0)
                        vsize = 1;
                    float pushforce = 100 / vsize;
                    it.Velocity = dir * (100 * pushforce);
                    it.Velocity = it.Velocity with { Z = (330 * pushforce) };
                    UnsetOnGround(it);
                }
                if (!self.GugSlapped)
                {
                    self.GugSlapped = true;
                    PlaySound(self, ChWeaponSingle, "shambler/smack.wav", 1, AttnNorm);
                }
            }
        }
        self.GugSlapped = false;
    }

    internal static void GugSwingl23(Ent self) { SetAnim(self, 128, GugRun1); AiGugSwing(self, 18, 20); }
    internal static void GugSwingl22(Ent self) { SetAnim(self, 127, GugSwingl23); AiGugSwing(self, 20, 21); }
    internal static void GugSwingl21(Ent self) { SetAnim(self, 126, GugSwingl22); AiGugSwing(self, 22, 21); GugStepSound(self); }
    internal static void GugSwingl20(Ent self) { SetAnim(self, 125, GugSwingl21); AiGugSwing(self, 16, 22); }
    internal static void GugSwingl19(Ent self) { SetAnim(self, 124, GugSwingl20); AiGugSwing(self, 18, 26); }
    internal static void GugSwingl18(Ent self) { SetAnim(self, 123, GugSwingl19); AiGugSwing(self, 20, 27); GugHit(self, 150, 500, 45, 0.9f); }
    internal static void GugSwingl17(Ent self) { SetAnim(self, 122, GugSwingl18); AiGugSwing(self, 22, 28); GugStepSound(self); }
    internal static void GugSwingl16(Ent self) { SetAnim(self, 121, GugSwingl17); AiGugSwing(self, 2, 27); }
    internal static void GugSwingl15(Ent self) { SetAnim(self, 120, GugSwingl16); AiGugSwing(self, 1, 25); }

    internal static void GugSwingl14(Ent self)
    {
        SetAnim(self, 119, GugSwingl15);
        AiGugSwing(self, 1, 14);
        PlaySound(self, ChanBody, "gug/throw.wav", 1, AttnNorm);
    }

    internal static void GugSwingl13(Ent self)
    {
        SetAnim(self, 118, GugSwingl14);
        AiGugSwing(self, 1, 11);
        if (VLen(self.Enemy.Origin - self.Origin) > 170)
            SetThink(self, GugRun1);
    }

    internal static void GugSwingl12(Ent self) { SetAnim(self, 117, GugSwingl13); AiGugSwing(self, 1, 12); }
    internal static void GugSwingl11(Ent self) { SetAnim(self, 116, GugSwingl12); AiGugSwing(self, 1, 10); }
    internal static void GugSwingl10(Ent self) { SetAnim(self, 115, GugSwingl11); AiGugSwing(self, 2, 11); }
    internal static void GugSwingl9(Ent self) { SetAnim(self, 114, GugSwingl10); AiGugSwing(self, 6, 10); }
    internal static void GugSwingl8(Ent self) { SetAnim(self, 113, GugSwingl9); AiGugSwing(self, 10, 25); GugHit(self, 150, 300, 35, 0.6f); }
    internal static void GugSwingl7(Ent self) { SetAnim(self, 112, GugSwingl8); AiGugSwing(self, 14, 25); }
    internal static void GugSwingl6(Ent self) { SetAnim(self, 111, GugSwingl7); AiGugSwing(self, 16, 24); }
    internal static void GugSwingl5(Ent self) { SetAnim(self, 110, GugSwingl6); AiGugSwing(self, 18, 24); GugStepSound(self); }
    internal static void GugSwingl4(Ent self) { SetAnim(self, 109, GugSwingl5); AiGugSwing(self, 16, 25); }

    internal static void GugSwingl3(Ent self)
    {
        SetAnim(self, 108, GugSwingl4);
        AiGugSwing(self, 18, 25);
        PlaySound(self, ChWeaponSingle, "gug/throw.wav", 1, AttnNorm);
    }

    internal static void GugSwingl2(Ent self) { SetAnim(self, 107, GugSwingl3); AiGugSwing(self, 20, 26); }
    internal static void GugSwingl1(Ent self) { SetAnim(self, 106, GugSwingl2); AiGugSwing(self, 22, 25); GugStepSound(self); }
    internal static void GugSwingr23(Ent self) { SetAnim(self, 151, GugRun1); AiGugSwing(self, 18, 20); }
    internal static void GugSwingr22(Ent self) { SetAnim(self, 150, GugSwingr23); AiGugSwing(self, 20, 21); }
    internal static void GugSwingr21(Ent self) { SetAnim(self, 149, GugSwingr22); AiGugSwing(self, 22, 21); GugStepSound(self); }
    internal static void GugSwingr20(Ent self) { SetAnim(self, 148, GugSwingr21); AiGugSwing(self, 16, 22); }
    internal static void GugSwingr19(Ent self) { SetAnim(self, 147, GugSwingr20); AiGugSwing(self, 18, 26); }
    internal static void GugSwingr18(Ent self) { SetAnim(self, 146, GugSwingr19); AiGugSwing(self, 20, 27); GugHit(self, 150, 500, 45, 0.9f); }
    internal static void GugSwingr17(Ent self) { SetAnim(self, 145, GugSwingr18); AiGugSwing(self, 22, 28); GugStepSound(self); }
    internal static void GugSwingr16(Ent self) { SetAnim(self, 144, GugSwingr17); AiGugSwing(self, 2, 27); }
    internal static void GugSwingr15(Ent self) { SetAnim(self, 143, GugSwingr16); AiGugSwing(self, 1, 25); }

    internal static void GugSwingr14(Ent self)
    {
        SetAnim(self, 142, GugSwingr15);
        AiGugSwing(self, 1, 14);
        PlaySound(self, ChWeaponSingle, "gug/throw.wav", 1, AttnNorm);
    }

    internal static void GugSwingr13(Ent self)
    {
        SetAnim(self, 141, GugSwingr14);
        AiGugSwing(self, 1, 11);
        if (VLen(self.Enemy.Origin - self.Origin) > 170)
            SetThink(self, GugRun1);
    }

    internal static void GugSwingr12(Ent self) { SetAnim(self, 140, GugSwingr13); AiGugSwing(self, 1, 12); }
    internal static void GugSwingr11(Ent self) { SetAnim(self, 139, GugSwingr12); AiGugSwing(self, 1, 10); }
    internal static void GugSwingr10(Ent self) { SetAnim(self, 138, GugSwingr11); AiGugSwing(self, 2, 11); }
    internal static void GugSwingr9(Ent self) { SetAnim(self, 137, GugSwingr10); AiGugSwing(self, 6, 10); }
    internal static void GugSwingr8(Ent self) { SetAnim(self, 136, GugSwingr9); AiGugSwing(self, 10, 25); GugHit(self, 150, 300, 35, 0.6f); }
    internal static void GugSwingr7(Ent self) { SetAnim(self, 135, GugSwingr8); AiGugSwing(self, 14, 25); }
    internal static void GugSwingr6(Ent self) { SetAnim(self, 134, GugSwingr7); AiGugSwing(self, 16, 24); }
    internal static void GugSwingr5(Ent self) { SetAnim(self, 133, GugSwingr6); AiGugSwing(self, 18, 24); GugStepSound(self); }
    internal static void GugSwingr4(Ent self) { SetAnim(self, 132, GugSwingr5); AiGugSwing(self, 16, 25); }

    internal static void GugSwingr3(Ent self)
    {
        SetAnim(self, 131, GugSwingr4);
        AiGugSwing(self, 18, 25);
        PlaySound(self, ChanBody, "gug/throw.wav", 1, AttnNorm);
    }

    internal static void GugSwingr2(Ent self) { SetAnim(self, 130, GugSwingr3); AiGugSwing(self, 20, 26); }
    internal static void GugSwingr1(Ent self) { SetAnim(self, 129, GugSwingr2); AiGugSwing(self, 22, 25); GugStepSound(self); }

    internal static void GugMelee(Ent self)
    {
        PlaySound(self, ChVoice, "gug/swipe.wav", 1, AttnNorm);
        if (Random() > 0.5f)
            GugSwingl1(self);
        else
            GugSwingr1(self);
    }

    internal static void BileExpl6(Ent self) { SetAnim(self, 5, Delete); }
    internal static void BileExpl5(Ent self) { SetAnim(self, 4, BileExpl6); }
    internal static void BileExpl4(Ent self) { SetAnim(self, 3, BileExpl5); }
    internal static void BileExpl3(Ent self) { SetAnim(self, 2, BileExpl4); }
    internal static void BileExpl2(Ent self) { SetAnim(self, 1, BileExpl3); }
    internal static void BileExpl1(Ent self) { SetAnim(self, 0, BileExpl2); }

    internal static void BecomeBileExplosion(Ent self)
    {
        SetMovetype(self, MovetypeNone);
        self.Velocity = Vector3.Zero;
        SetTouch(self, null);
        self.Solid = SolidNot;
        SetModel(self, "progs/greenexp.spr");
        SetSize(self, Vector3.Zero, Vector3.Zero);
        BileExpl1(self);
    }

    internal static void BileFragTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        Vector3 org = self.Origin - 8 * Normalize(self.Velocity);
        if (toucher.Takedamage != 0)
        {
            TDamage(toucher, self, self.Owner, 15, self.Projectiledeathtype);
            TRadiusDamage(self, self.Owner, 10, self.Projectiledeathtype, toucher);
        }
        else
        {
            if (self.Nextthink > Time)
                return;
            TRadiusDamage(self, self.Owner, 10, self.Projectiledeathtype, World);
        }
        TeExplosion2(org, 240, 3);
        PlaySound(self, ChWeaponSingle, "gug/bile.wav", 0.5f + 0.5f * Random(), 0.8f);
        BecomeBileExplosion(self);
    }

    internal static void BileFragThink(Ent self) { BileFragTouch(self, World); }

    internal static void BileBombTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        Vector3 org = self.Origin - 8 * Normalize(self.Velocity);
        float damage = 25;
        damage += Random() * 6;
        if (toucher.Takedamage != 0)
        {
            TDamage(toucher, self, self.Owner, 20, self.Projectiledeathtype);
            TRadiusDamage(self, self.Owner, damage, self.Projectiledeathtype, toucher);
        }
        else
            TRadiusDamage(self, self.Owner, damage, self.Projectiledeathtype, World);
        float bcnt = 0;
        while (bcnt < 5)
        {
            bcnt += 1;
            Ent missile = SpawnEntity();
            missile.Flags = FlProjectile;
            missile.Classname = "bilefrag";
            missile.Owner = self;
            SetMovetype(missile, MovetypeBounce);
            missile.Projectiledeathtype = self.Projectiledeathtype;
            missile.Clipgroup = self.Clipgroup;
            missile.Solid = SolidBbox;
            MakeVectors(self.Angles);
            missile.Velocity = missile.Velocity with { X = Mrandom(1000) };
            missile.Velocity = missile.Velocity with { Y = Mrandom(1000) };
            missile.Velocity = missile.Velocity with { Z = 250 + 100 * Random() };
            missile.Avelocity = V(300, 300, 300);
            missile.Angles = VecToAngles(missile.Velocity);
            SetTouch(missile, BileFragTouch);
            missile.Owner = self.Owner;
            missile.Poisonous = self.Poisonous;
            missile.Realowner = self.Realowner;
            missile.Nextthink = Time + 0.2f + 0.4f * Random();
            SetThink(missile, BileFragThink);
            SetSize(missile, Vector3.Zero, Vector3.Zero);
            SetOrigin(missile, self.Origin);
            CsqcProjectile(missile, true, QuakeProjectileId.GugBilefrag, true);
            Push(Lists.Projectiles, missile);
        }
        TeExplosion2(org, 240, 3);
        PlaySound(self, ChWeaponSingle, "gug/bile.wav", 1, 0.8f);
        BecomeBileExplosion(self);
    }

    internal static void BileBombThink(Ent self)
    {
        self.Effects |= EfMuzzleflash;
        self.Angles = VecToAngles(self.Velocity);
        MakeVectors(self.Angles);
        float t = 0;
        while (t < 2)
        {
            Ent missile = SpawnEntity();
            missile.Flags = FlProjectile;
            missile.Projectiledeathtype = self.Projectiledeathtype;
            missile.Clipgroup = self.Clipgroup;
            missile.Owner = self.Owner;
            missile.Realowner = self.Realowner;
            missile.Poisonous = self.Poisonous;
            SetMovetype(missile, MovetypeToss);
            missile.Solid = SolidBbox;
            float spd = VLen(self.Velocity);
            Vector3 org = self.Origin;
            Vector3 vec = self.Velocity;
            if (t == 0)
                vec = vec + v_right * (spd * 0.3f);
            else
                vec = vec - v_right * (spd * 0.3f);
            vec = Normalize(vec);
            missile.Velocity = vec * spd;
            missile.Avelocity = V(300, 300, 300);
            SetTouch(missile, BileBombTouch);
            SetSize(missile, Vector3.Zero, Vector3.Zero);
            SetOrigin(missile, org);
            Push(Lists.Projectiles, missile);
            CsqcProjectile(missile, true, QuakeProjectileId.GugBilebomb, true);
            t += 1;
        }
        Delete(self);
    }

    internal static void GugBilebomb(Ent self)
    {
        self.Effects |= EfMuzzleflash;
        Ent missile = SpawnEntity();
        missile.Flags = FlProjectile;
        missile.Owner = self;
        missile.Projectiledeathtype = DeathType.Gug;
        missile.Clipgroup = self.Clipgroup;
        missile.Poisonous = true;
        SetMovetype(missile, MovetypeToss);
        missile.Solid = SolidBbox;
        float dist = VLen(self.Enemy.Origin - self.Origin);
        float spd = 1000 / (850 / dist);
        MakeVectors(self.Angles);
        Vector3 org = self.Origin;
        float t = VLen(self.Enemy.Origin - org) / spd;
        Vector3 vec = Vec2(self.Enemy.Velocity);
        Vector3 d = self.Enemy.Origin + t * vec;
        vec = Normalize(d - org);
        missile.Velocity = vec;
        missile.Velocity = missile.Velocity with { Z = 0 };
        missile.Velocity = missile.Velocity * spd;
        t = self.Enemy.Origin.Z - org.Z;
        t = 250 + 1.3f * t;
        missile.Velocity = missile.Velocity with { Z = t };
        missile.Avelocity = V(300, 300, 300);
        missile.Angles = VecToAngles(missile.Velocity);
        SetTouch(missile, BileBombTouch);
        missile.Nextthink = Time + 0.3f;
        SetThink(missile, BileBombThink);
        missile.Enemy = self.Enemy;
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, self.Origin + V(0, 0, 75));
        Push(Lists.Projectiles, missile);
        CsqcProjectile(missile, true, QuakeProjectileId.GugBilebomb, true);
    }

    internal static void GugBile26(Ent self) { SetAnim(self, 169, GugRun1); }
    internal static void GugBile25(Ent self) { SetAnim(self, 168, GugBile26); }
    internal static void GugBile24(Ent self) { SetAnim(self, 167, GugBile25); }
    internal static void GugBile23(Ent self) { SetAnim(self, 166, GugBile24); }
    internal static void GugBile22(Ent self) { SetAnim(self, 165, GugBile23); }
    internal static void GugBile21(Ent self) { SetAnim(self, 164, GugBile22); }
    internal static void GugBile20(Ent self) { SetAnim(self, 163, GugBile21); }
    internal static void GugBile19(Ent self) { SetAnim(self, 162, GugBile20); }
    internal static void GugBile18(Ent self) { SetAnim(self, 161, GugBile19); }
    internal static void GugBile17(Ent self) { SetAnim(self, 160, GugBile18); }
    internal static void GugBile16(Ent self) { SetAnim(self, 159, GugBile17); }
    internal static void GugBile15(Ent self) { SetAnim(self, 158, GugBile16); }
    internal static void GugBile14(Ent self) { SetAnim(self, 157, GugBile15); GugBilebomb(self); self.PainFinished = Time + 1.3f; }
    internal static void GugBile13(Ent self) { SetAnim(self, 156, GugBile14); AiFace(self); }
    internal static void GugBile12(Ent self) { SetAnim(self, 155, GugBile13); AiFace(self); }
    internal static void GugBile5(Ent self) { SetAnim(self, 154, GugBile12); AiFace(self); }
    internal static void GugBile3(Ent self) { SetAnim(self, 153, GugBile5); AiFace(self); }
    internal static void GugBile1(Ent self) { SetAnim(self, 152, GugBile3); AiFace(self); }

    internal static void GugMissile(Ent self)
    {
        if (Random() < 0.8f || self.TWidth > Time)
        {
            GugBile1(self);
            PlaySound(self, ChanBody, "gug/bileatk.wav", 1, 0.7f);
        }
        else
        {
            GugQuake1(self);
            PlaySound(self, ChanBody, "gug/quakeatk.wav", 1, 0.7f);
        }
    }

    internal static void GugPain6(Ent self) { SetAnim(self, 199, GugRun1); AiPain(self, 0); }
    internal static void GugPain5(Ent self) { SetAnim(self, 198, GugPain6); AiPain(self, 0); }
    internal static void GugPain4(Ent self) { SetAnim(self, 197, GugPain5); AiPain(self, 5); }
    internal static void GugPain3(Ent self) { SetAnim(self, 196, GugPain4); AiPain(self, 6); }
    internal static void GugPain2(Ent self) { SetAnim(self, 195, GugPain3); AiPain(self, 7); }
    internal static void GugPain1(Ent self) { SetAnim(self, 194, GugPain2); AiPain(self, 8); }

    internal static void GugPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.Health <= 0)
            return;
        if (self.PainFinished > Time)
            return;
        if (Random() * 400 > damage && damage > 55)
            return;
        self.PainFinished = Time + 3;
        PlaySound(self, ChVoice, "gug/pain.wav", 1, AttnNorm);
        SetThink(self, GugPain1);
        self.Nextthink = Time;
    }

    internal static void GugDeath41(Ent self) { SetAnim(self, 240, GugDeath41); CorpseThink(self); }
    internal static void GugDeath40(Ent self) { SetAnim(self, 239, GugDeath41); }
    internal static void GugDeath39(Ent self) { SetAnim(self, 238, GugDeath40); }
    internal static void GugDeath38(Ent self) { SetAnim(self, 237, GugDeath39); }
    internal static void GugDeath37(Ent self) { SetAnim(self, 236, GugDeath38); }
    internal static void GugDeath36(Ent self) { SetAnim(self, 235, GugDeath37); }
    internal static void GugDeath35(Ent self) { SetAnim(self, 234, GugDeath36); }
    internal static void GugDeath34(Ent self) { SetAnim(self, 233, GugDeath35); }
    internal static void GugDeath33(Ent self) { SetAnim(self, 232, GugDeath34); }
    internal static void GugDeath32(Ent self) { SetAnim(self, 231, GugDeath33); }
    internal static void GugDeath31(Ent self) { SetAnim(self, 230, GugDeath32); }
    internal static void GugDeath30(Ent self) { SetAnim(self, 229, GugDeath31); }
    internal static void GugDeath29(Ent self) { SetAnim(self, 228, GugDeath30); }
    internal static void GugDeath28(Ent self) { SetAnim(self, 227, GugDeath29); }
    internal static void GugDeath27(Ent self) { SetAnim(self, 226, GugDeath28); }
    internal static void GugDeath26(Ent self) { SetAnim(self, 225, GugDeath27); }

    internal static void GugDeath25(Ent self)
    {
        SetAnim(self, 224, GugDeath26);
        foreach (Ent it in InRadius(self.Origin, 550))
        {
            if (!(IsPlayer(it) && IsOnGround(it)))
                continue;
            GugScreenShake(self, 0.4f, it);
        }
    }

    internal static void GugDeath24(Ent self) { SetAnim(self, 223, GugDeath25); }
    internal static void GugDeath23(Ent self) { SetAnim(self, 222, GugDeath24); }
    internal static void GugDeath22(Ent self) { SetAnim(self, 221, GugDeath23); }
    internal static void GugDeath21(Ent self) { SetAnim(self, 220, GugDeath22); }
    internal static void GugDeath20(Ent self) { SetAnim(self, 219, GugDeath21); }
    internal static void GugDeath19(Ent self) { SetAnim(self, 218, GugDeath20); }
    internal static void GugDeath18(Ent self) { SetAnim(self, 217, GugDeath19); }
    internal static void GugDeath17(Ent self) { SetAnim(self, 216, GugDeath18); }
    internal static void GugDeath16(Ent self) { SetAnim(self, 215, GugDeath17); }
    internal static void GugDeath15(Ent self) { SetAnim(self, 214, GugDeath16); }
    internal static void GugDeath14(Ent self) { SetAnim(self, 213, GugDeath15); }
    internal static void GugDeath13(Ent self) { SetAnim(self, 212, GugDeath14); }
    internal static void GugDeath12(Ent self) { SetAnim(self, 211, GugDeath13); }
    internal static void GugDeath11(Ent self) { SetAnim(self, 210, GugDeath12); }
    internal static void GugDeath10(Ent self) { SetAnim(self, 209, GugDeath11); }
    internal static void GugDeath9(Ent self) { SetAnim(self, 208, GugDeath10); }
    internal static void GugDeath8(Ent self) { SetAnim(self, 207, GugDeath9); }
    internal static void GugDeath7(Ent self) { SetAnim(self, 206, GugDeath8); }
    internal static void GugDeath6(Ent self) { SetAnim(self, 205, GugDeath7); }
    internal static void GugDeath5(Ent self) { SetAnim(self, 204, GugDeath6); }
    internal static void GugDeath4(Ent self) { SetAnim(self, 203, GugDeath5); }
    internal static void GugDeath3(Ent self) { SetAnim(self, 202, GugDeath4); }
    internal static void GugDeath2(Ent self) { SetAnim(self, 201, GugDeath3); }
    internal static void GugDeath1(Ent self) { SetAnim(self, 200, GugDeath2); self.Solid = SolidNot; }

    internal static void GugDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        if (killedType == KilledNormal && self.DmgTake > (self.MaxHealth * 0.6f))
            killedType = KilledGibbed;
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "gug/death.wav", 1, AttnNorm);
        GugDeath1(self);
    }

    internal static bool CheckGugAttack(Ent self)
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
        Ent targ = self.Enemy;
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        if (VLen(spot1 - spot2) > 1200)
            return false;
        TraceLine(spot1, spot2, 0, self);
        if (trace_inopen && trace_inwater)
            return false;
        bool drivingCheck = true;
        if (trace_ent != targ && drivingCheck)
            return false;
        float dist = VLen(spot1 - spot2);
        float chance = 0;
        if (dist >= 600)
        {
            chance = 0.9f;
            self.AttackFinished = 0;
        }
        else if (dist >= 250)
            chance = 0.8f;
        else if (dist >= 170)
            chance = 0.2f;
        if (Random() > chance)
            return false;
        self.AttackState = AsMissile;
        self.AttackFinished = Time + 2.3f + 0.3f * Random();
        return true;
    }

    internal static void SpawnMonsterGug(Ent self) { MonsterStart(self, true, Monsters.Gug); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.YawSpeed = 15;
        actor.Health = 800;
        actor.Gibhealth = -80;
        actor.ThStand = GugStand1;
        actor.ThWalk = GugWalk1;
        actor.ThRun = GugRun1;
        actor.ThDie = GugDie;
        actor.ThMelee = GugMelee;
        actor.ThMissile = GugMissile;
        actor.ThPain = GugPain;
        actor.Checkattack = CheckGugAttack;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "gug/sight.wav", 1, AttnNorm);
        return true;
    }
}
