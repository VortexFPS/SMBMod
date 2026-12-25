#nullable disable warnings
// Converted from common/monsters/monster/swarmer.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class SwarmerScript
{
    internal static void SwarmerTransparency(Ent self)
    {
        if (Skill < 2)
            return;
        if (!self.Enemy)
            return;
        float dist = VLen(self.Origin - self.Enemy.Origin) - 100;
        if (dist == 0)
            dist = 1;
        self.Alpha = 1f - (0.8f * Sqrt(dist / 300f));
        if (self.Alpha == 0)
            self.Alpha = -1;
    }

    internal static void SwarmerStand1(Ent self)
    {
        SetThink(self, SwarmerStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe > 14)
            self.Walkframe = 0;
        self.Frame = 0 + self.Walkframe;
        SwarmerTransparency(self);
        AiStand(self);
    }

    internal static void SwarmerFootStep(Ent self)
    {
        float rSnd = Random() * 5;
        if (rSnd < 1)
            PlaySound(self, ChVoice, "swarmer/footstep1.wav", 1, AttnNorm);
        else if (rSnd < 2)
            PlaySound(self, ChVoice, "swarmer/footstep2.wav", 1, AttnNorm);
        else if (rSnd < 3)
            PlaySound(self, ChVoice, "swarmer/footstep3.wav", 1, AttnNorm);
        else if ((rSnd < 4))
            PlaySound(self, ChVoice, "swarmer/footstep4.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "swarmer/footstep5.wav", 1, AttnNorm);
    }

    internal static void SwarmerWalk18(Ent self)
    {
        SetAnim(self, 32, SwarmerWalk1);
        AiWalk(self, 8);
        float rSnd = Random() * 4;
        if (rSnd < 1)
            PlaySound(self, ChVoice, "swarmer/idle1.wav", 0.4f, 3.5f);
        else if (rSnd < 2)
            PlaySound(self, ChVoice, "swarmer/idle2.wav", 0.4f, 3.5f);
        else if (rSnd < 3)
            PlaySound(self, ChVoice, "swarmer/idle3.wav", 0.4f, 3.5f);
        else
            PlaySound(self, ChVoice, "swarmer/idle4.wav", 0.4f, 3.5f);
    }

    internal static void SwarmerWalk17(Ent self) { SetAnim(self, 31, SwarmerWalk18); SwarmerTransparency(self); AiWalk(self, 3); }
    internal static void SwarmerWalk16(Ent self) { SetAnim(self, 30, SwarmerWalk17); SwarmerTransparency(self); AiWalk(self, 7); }
    internal static void SwarmerWalk15(Ent self) { SetAnim(self, 29, SwarmerWalk16); SwarmerTransparency(self); AiWalk(self, 6); }
    internal static void SwarmerWalk14(Ent self) { SetAnim(self, 28, SwarmerWalk15); SwarmerTransparency(self); AiWalk(self, 4); }
    internal static void SwarmerWalk13(Ent self) { SetAnim(self, 27, SwarmerWalk14); SwarmerTransparency(self); AiWalk(self, 2); }
    internal static void SwarmerWalk12(Ent self) { SetAnim(self, 26, SwarmerWalk13); SwarmerTransparency(self); AiWalk(self, 0); }
    internal static void SwarmerWalk11(Ent self) { SetAnim(self, 25, SwarmerWalk12); SwarmerTransparency(self); AiWalk(self, 0); }
    internal static void SwarmerWalk10(Ent self) { SetAnim(self, 24, SwarmerWalk11); SwarmerTransparency(self); AiWalk(self, 0); }
    internal static void SwarmerWalk9(Ent self) { SetAnim(self, 23, SwarmerWalk10); SwarmerTransparency(self); AiWalk(self, 2); }
    internal static void SwarmerWalk8(Ent self) { SetAnim(self, 22, SwarmerWalk9); SwarmerTransparency(self); AiWalk(self, 4); }
    internal static void SwarmerWalk7(Ent self) { SetAnim(self, 21, SwarmerWalk8); SwarmerTransparency(self); AiWalk(self, 4); }
    internal static void SwarmerWalk6(Ent self) { SetAnim(self, 20, SwarmerWalk7); SwarmerTransparency(self); AiWalk(self, 3); }
    internal static void SwarmerWalk5(Ent self) { SetAnim(self, 19, SwarmerWalk6); SwarmerTransparency(self); AiWalk(self, 2); }
    internal static void SwarmerWalk4(Ent self) { SetAnim(self, 18, SwarmerWalk5); SwarmerTransparency(self); AiWalk(self, 1); }
    internal static void SwarmerWalk3(Ent self) { SetAnim(self, 17, SwarmerWalk4); SwarmerTransparency(self); AiWalk(self, 0); }
    internal static void SwarmerWalk2(Ent self) { SetAnim(self, 16, SwarmerWalk3); SwarmerTransparency(self); AiWalk(self, 1); }
    internal static void SwarmerWalk1(Ent self) { SetAnim(self, 15, SwarmerWalk2); SwarmerTransparency(self); AiWalk(self, 1); }

    internal static void AiSwarmerRun(Ent self, float step)
    {
        if (!self.Enemy)
            return;
        Vector3 prevOrg = self.Origin;
        AiRun(self, step);
        if (self.Origin == prevOrg)
            return;
        Vector3 origin = self.Origin;
        float eYaw = VecToYaw(self.Enemy.Origin - self.Origin);
        if (self.EnemyVisible)
        {
            Vector3 enemyRange2D = Vec2(self.Origin) - Vec2(self.Enemy.Origin);
            if (VLen(enemyRange2D) < 512)
            {
                if (VLen(enemyRange2D) < 192)
                    self.Frame += 8;
                float loopStep = 12;
                float count = Floor(128 / loopStep);
                while (count > 0)
                {
                    count -= 1;
                    if (!TWalkmove(self, eYaw, loopStep))
                        count = -666;
                }
                SetOrigin(self, origin);
                if (count != -666)
                {
                    self.IdealYaw = eYaw + Crandom();
                    Changeyaw(self);
                    TWalkmove(self, eYaw, step);
                    return;
                }
            }
        }
        TMovetogoal(self, 1);
        TWalkmove(self, self.Angles.Y, step - 1);
        Vector3 vec = Vector3.Zero;
        vec.Y = self.IdealYaw;
        MakeVectors(vec);
        vec = (self.Origin + (v_forward * 32));
        self.IdealYaw = self.IdealYaw + Crandom();
        if (self.Origin == origin)
        {
            if (self.EnemyRange <= RangeMelee)
            {
                self.IdealYaw = eYaw;
                Changeyaw(self);
            }
            else
            {
                self.IdealYaw = (Random() * 360);
                Changeyaw(self);
            }
        }
    }

    internal static void SwarmerRun8(Ent self)
    {
        SetAnim(self, 40, SwarmerRun1);
        SwarmerTransparency(self);
        AiSwarmerRun(self, 24);
        if (Time > self.IdleFinished)
        {
            float rSnd = Random() * 4;
            if (rSnd < 1)
                PlaySound(self, ChVoice, "swarmer/idle5.wav", 0.4f, 3.5f);
            else if (rSnd < 2)
                PlaySound(self, ChVoice, "swarmer/idle6.wav", 0.4f, 3.5f);
            else if (rSnd < 3)
                PlaySound(self, ChVoice, "swarmer/idle7.wav", 0.4f, 3.5f);
            else
                PlaySound(self, ChVoice, "swarmer/idle8.wav", 0.4f, 3.5f);
            self.IdleFinished = (Time + 6) + (Random() * 2);
        }
    }

    internal static void SwarmerRun7(Ent self) { SetAnim(self, 39, SwarmerRun8); SwarmerTransparency(self); AiSwarmerRun(self, 24); }

    internal static void SwarmerRun6(Ent self)
    {
        SetAnim(self, 38, SwarmerRun7);
        SwarmerTransparency(self);
        AiSwarmerRun(self, 24);
        SwarmerFootStep(self);
    }

    internal static void SwarmerRun5(Ent self) { SetAnim(self, 37, SwarmerRun6); SwarmerTransparency(self); AiSwarmerRun(self, 24); }
    internal static void SwarmerRun4(Ent self) { SetAnim(self, 36, SwarmerRun5); SwarmerTransparency(self); AiSwarmerRun(self, 24); }
    internal static void SwarmerRun3(Ent self) { SetAnim(self, 35, SwarmerRun4); SwarmerTransparency(self); AiSwarmerRun(self, 24); }

    internal static void SwarmerRun2(Ent self)
    {
        SetAnim(self, 34, SwarmerRun3);
        SwarmerTransparency(self);
        AiSwarmerRun(self, 24);
        SwarmerFootStep(self);
    }

    internal static void SwarmerRun1(Ent self) { SetAnim(self, 33, SwarmerRun2); SwarmerTransparency(self); AiSwarmerRun(self, 24); }

    internal static void SwarmerMeleeAttack(Ent self)
    {
        if (!self.Enemy)
            return;
        Vector3 delta = self.Enemy.Origin - self.Origin;
        float dist = VLen(delta);
        dist = (dist - self.Enemy.Maxs.X) - self.Maxs.X;
        if (dist > 24)
            return;
        float rSnd = Random() * 4;
        if (rSnd < 1)
            PlaySound(self, ChWeaponSingle, "swarmer/punch1.wav", 1, AttnNorm);
        else if (rSnd < 2)
            PlaySound(self, ChWeaponSingle, "swarmer/punch2.wav", 1, AttnNorm);
        else if (rSnd < 3)
            PlaySound(self, ChWeaponSingle, "swarmer/punch3.wav", 1, AttnNorm);
        else
            PlaySound(self, ChWeaponSingle, "swarmer/punch4.wav", 1, AttnNorm);
        TDamage(self.Enemy, self, self, 4, DeathType.Swarmer);
    }

    internal static void AiSwarmerCharge(Ent self, float step) { AiFace(self); TWalkmove(self, self.Angles.Y, step); }
    internal static void SwarmerAtkl8(Ent self) { SetAnim(self, 56, SwarmerRun1); SwarmerTransparency(self); AiSwarmerCharge(self, 24); }
    internal static void SwarmerAtkl7(Ent self) { SetAnim(self, 55, SwarmerAtkl8); SwarmerTransparency(self); AiSwarmerCharge(self, 24); }
    internal static void SwarmerAtkl6(Ent self) { SetAnim(self, 54, SwarmerAtkl7); SwarmerTransparency(self); AiSwarmerCharge(self, 24); }
    internal static void SwarmerAtkl5(Ent self) { SetAnim(self, 53, SwarmerAtkl6); SwarmerTransparency(self); AiSwarmerCharge(self, 24); }

    internal static void SwarmerAtkl4(Ent self)
    {
        SetAnim(self, 52, SwarmerAtkl5);
        SwarmerTransparency(self);
        AiSwarmerCharge(self, 24);
        SwarmerMeleeAttack(self);
    }

    internal static void SwarmerAtkl3(Ent self) { SetAnim(self, 51, SwarmerAtkl4); SwarmerTransparency(self); AiSwarmerCharge(self, 24); }
    internal static void SwarmerAtkl2(Ent self) { SetAnim(self, 50, SwarmerAtkl3); SwarmerTransparency(self); AiSwarmerCharge(self, 24); }
    internal static void SwarmerAtkl1(Ent self) { SetAnim(self, 49, SwarmerAtkl2); SwarmerTransparency(self); AiSwarmerCharge(self, 24); }
    internal static void SwarmerAtkr8(Ent self) { SetAnim(self, 64, SwarmerRun1); SwarmerTransparency(self); AiSwarmerCharge(self, 24); }
    internal static void SwarmerAtkr7(Ent self) { SetAnim(self, 63, SwarmerAtkr8); SwarmerTransparency(self); AiSwarmerCharge(self, 24); }
    internal static void SwarmerAtkr6(Ent self) { SetAnim(self, 62, SwarmerAtkr7); SwarmerTransparency(self); AiSwarmerCharge(self, 24); }
    internal static void SwarmerAtkr5(Ent self) { SetAnim(self, 61, SwarmerAtkr6); SwarmerTransparency(self); AiSwarmerCharge(self, 24); }

    internal static void SwarmerAtkr4(Ent self)
    {
        SetAnim(self, 60, SwarmerAtkr5);
        SwarmerTransparency(self);
        AiSwarmerCharge(self, 24);
        SwarmerMeleeAttack(self);
    }

    internal static void SwarmerAtkr3(Ent self) { SetAnim(self, 59, SwarmerAtkr4); SwarmerTransparency(self); AiSwarmerCharge(self, 24); }
    internal static void SwarmerAtkr2(Ent self) { SetAnim(self, 58, SwarmerAtkr3); SwarmerTransparency(self); AiSwarmerCharge(self, 24); }
    internal static void SwarmerAtkr1(Ent self) { SetAnim(self, 57, SwarmerAtkr2); SwarmerTransparency(self); AiSwarmerCharge(self, 24); }
    internal static void SwarmerAtkm8(Ent self) { SetAnim(self, 72, SwarmerRun1); SwarmerTransparency(self); AiSwarmerCharge(self, 24); }
    internal static void SwarmerAtkm7(Ent self) { SetAnim(self, 71, SwarmerAtkm8); SwarmerTransparency(self); AiSwarmerCharge(self, 24); }
    internal static void SwarmerAtkm6(Ent self) { SetAnim(self, 70, SwarmerAtkm7); SwarmerTransparency(self); AiSwarmerCharge(self, 24); }
    internal static void SwarmerAtkm5(Ent self) { SetAnim(self, 69, SwarmerAtkm6); SwarmerTransparency(self); AiSwarmerCharge(self, 24); }

    internal static void SwarmerAtkm4(Ent self)
    {
        SetAnim(self, 68, SwarmerAtkm5);
        SwarmerTransparency(self);
        AiSwarmerCharge(self, 24);
        SwarmerMeleeAttack(self);
    }

    internal static void SwarmerAtkm3(Ent self) { SetAnim(self, 67, SwarmerAtkm4); SwarmerTransparency(self); AiSwarmerCharge(self, 24); }
    internal static void SwarmerAtkm2(Ent self) { SetAnim(self, 66, SwarmerAtkm3); SwarmerTransparency(self); AiSwarmerCharge(self, 24); }
    internal static void SwarmerAtkm1(Ent self) { SetAnim(self, 65, SwarmerAtkm2); SwarmerTransparency(self); AiSwarmerCharge(self, 24); }

    internal static void SwarmerMelee(Ent self)
    {
        float r = Random() * 7;
        if (r < 1)
            PlaySound(self, ChVoice, "swarmer/attack1.wav", 1, AttnNorm);
        else if (r < 2)
            PlaySound(self, ChVoice, "swarmer/attack2.wav", 1, AttnNorm);
        else if (r < 3)
            PlaySound(self, ChVoice, "swarmer/attack3.wav", 1, AttnNorm);
        else if (r < 4)
            PlaySound(self, ChVoice, "swarmer/attack4.wav", 1, AttnNorm);
        else if (r < 5)
            PlaySound(self, ChVoice, "swarmer/attack5.wav", 1, AttnNorm);
        else if (r < 6)
            PlaySound(self, ChVoice, "swarmer/attack6.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "swarmer/attack7.wav", 1, AttnNorm);
        if (Random() < 0.75f)
        {
            if (self.State != 0)
                SwarmerAtkl1(self);
            else
                SwarmerAtkr1(self);
            self.State = self.State != 0 ? 0 : 1;
        }
        else
            SwarmerAtkm1(self);
    }

    internal static void SwarmerPain(Ent self, Ent attacker, float damage, string deathtype) { }
    internal static void SwarmerDeathA11(Ent self) { SetAnim(self, 83, SwarmerDeathA11); CorpseThink(self); }
    internal static void SwarmerDeathA10(Ent self) { SetAnim(self, 82, SwarmerDeathA11); }
    internal static void SwarmerDeathA9(Ent self) { SetAnim(self, 81, SwarmerDeathA10); AiPain(self, 2); }
    internal static void SwarmerDeathA8(Ent self) { SetAnim(self, 80, SwarmerDeathA9); AiPain(self, 1); }
    internal static void SwarmerDeathA7(Ent self) { SetAnim(self, 79, SwarmerDeathA8); AiPain(self, 1); }
    internal static void SwarmerDeathA6(Ent self) { SetAnim(self, 78, SwarmerDeathA7); AiPain(self, 2); }
    internal static void SwarmerDeathA5(Ent self) { SetAnim(self, 77, SwarmerDeathA6); AiPain(self, 1); }
    internal static void SwarmerDeathA4(Ent self) { SetAnim(self, 76, SwarmerDeathA5); AiPain(self, 3); }
    internal static void SwarmerDeathA3(Ent self) { SetAnim(self, 75, SwarmerDeathA4); AiPain(self, 5); }
    internal static void SwarmerDeathA2(Ent self) { SetAnim(self, 74, SwarmerDeathA3); AiPain(self, 8); }
    internal static void SwarmerDeathA1(Ent self) { SetAnim(self, 73, SwarmerDeathA2); }
    internal static void SwarmerDeathB9(Ent self) { SetAnim(self, 92, SwarmerDeathB9); CorpseThink(self); }
    internal static void SwarmerDeathB8(Ent self) { SetAnim(self, 91, SwarmerDeathB9); }
    internal static void SwarmerDeathB7(Ent self) { SetAnim(self, 90, SwarmerDeathB8); }
    internal static void SwarmerDeathB6(Ent self) { SetAnim(self, 89, SwarmerDeathB7); }
    internal static void SwarmerDeathB5(Ent self) { SetAnim(self, 88, SwarmerDeathB6); AiPain(self, 4); }
    internal static void SwarmerDeathB4(Ent self) { SetAnim(self, 87, SwarmerDeathB5); AiPain(self, 8); }
    internal static void SwarmerDeathB3(Ent self) { SetAnim(self, 86, SwarmerDeathB4); AiPain(self, 16 + Random() * 8); }
    internal static void SwarmerDeathB2(Ent self) { SetAnim(self, 85, SwarmerDeathB3); AiPain(self, 16 + Random() * 8); }
    internal static void SwarmerDeathB1(Ent self) { SetAnim(self, 84, SwarmerDeathB2); AiPain(self, 16 + Random() * 8); }
    internal static void SwarmerDeathC11(Ent self) { SetAnim(self, 103, SwarmerDeathC11); CorpseThink(self); }
    internal static void SwarmerDeathC10(Ent self) { SetAnim(self, 102, SwarmerDeathC11); TWalkmove(self, self.Angles.Y + 90, 6); }
    internal static void SwarmerDeathC9(Ent self) { SetAnim(self, 101, SwarmerDeathC10); TWalkmove(self, self.Angles.Y + 90, 2); }
    internal static void SwarmerDeathC8(Ent self) { SetAnim(self, 100, SwarmerDeathC9); }
    internal static void SwarmerDeathC7(Ent self) { SetAnim(self, 99, SwarmerDeathC8); }
    internal static void SwarmerDeathC6(Ent self) { SetAnim(self, 98, SwarmerDeathC7); }
    internal static void SwarmerDeathC5(Ent self) { SetAnim(self, 97, SwarmerDeathC6); }
    internal static void SwarmerDeathC4(Ent self) { SetAnim(self, 96, SwarmerDeathC5); }
    internal static void SwarmerDeathC3(Ent self) { SetAnim(self, 95, SwarmerDeathC4); self.Takedamage = DamageNo; }
    internal static void SwarmerDeathC2(Ent self) { SetAnim(self, 94, SwarmerDeathC3); }
    internal static void SwarmerDeathC1(Ent self) { SetAnim(self, 93, SwarmerDeathC2); }
    internal static void SwarmerDeathD10(Ent self) { SetAnim(self, 113, SwarmerDeathD10); CorpseThink(self); }
    internal static void SwarmerDeathD9(Ent self) { SetAnim(self, 112, SwarmerDeathD10); }
    internal static void SwarmerDeathD8(Ent self) { SetAnim(self, 111, SwarmerDeathD9); }
    internal static void SwarmerDeathD7(Ent self) { SetAnim(self, 110, SwarmerDeathD8); }
    internal static void SwarmerDeathD6(Ent self) { SetAnim(self, 109, SwarmerDeathD7); AiForward(self, 4); }
    internal static void SwarmerDeathD5(Ent self) { SetAnim(self, 108, SwarmerDeathD6); AiForward(self, 8); }
    internal static void SwarmerDeathD4(Ent self) { SetAnim(self, 107, SwarmerDeathD5); AiForward(self, 14); }
    internal static void SwarmerDeathD3(Ent self) { SetAnim(self, 106, SwarmerDeathD4); AiSwarmerCharge(self, 16); }
    internal static void SwarmerDeathD2(Ent self) { SetAnim(self, 105, SwarmerDeathD3); AiSwarmerCharge(self, 20); }
    internal static void SwarmerDeathD1(Ent self) { SetAnim(self, 104, SwarmerDeathD2); AiSwarmerCharge(self, 24); }

    internal static void SwarmerDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/gibs/gibhead_swarmer.mdl", self.Health);
                BlisterScript.GibBloodBath(self, 1);
                ThrowGib(self, inflictor, "progs/gibs/gib_gen_1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gibs/gib_gen_2.mdl", self.Health);
                if (Random() > 0.5f)
                    ThrowGib(self, inflictor, "progs/gibs/gib_gen_3.mdl", self.Health);
                else
                    ThrowGib(self, inflictor, "progs/gibs/gib_gen_4.mdl", self.Health);
                if (Random() > 0.5f)
                    ThrowGib(self, inflictor, "progs/gibs/gib_gen_5.mdl", self.Health);
                else
                    ThrowGib(self, inflictor, "progs/gibs/gib_gen_6.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        if (Skill >= 2)
            self.Alpha = 1f;
        self.Solid = SolidTrigger;
        SetOrigin(self, self.Origin);
        float r = Random();
        if (r < 0.33f)
            PlaySound(self, ChVoice, "swarmer/death1.wav", 1, AttnNorm);
        else if (r < 0.66f)
            PlaySound(self, ChVoice, "swarmer/death2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "swarmer/death3.wav", 1, AttnNorm);
        r = Random();
        if (r <= 0.25f)
            SetThink(self, SwarmerDeathA1);
        else if (r <= 0.5f)
            SetThink(self, SwarmerDeathB1);
        else if (r <= 0.75f)
            SetThink(self, SwarmerDeathC1);
        else
            SetThink(self, SwarmerDeathD1);
        self.Nextthink = Time;
    }

    internal static void SpawnMonsterSwarmer(Ent self) { MonsterStart(self, true, Monsters.Swarmer); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Steptype = FsTypemedium;
        actor.Health = 10;
        actor.Gibhealth = -40;
        actor.ThStand = SwarmerStand1;
        actor.ThWalk = SwarmerWalk1;
        actor.ThRun = SwarmerRun1;
        actor.ThPain = SwarmerPain;
        actor.ThDie = SwarmerDie;
        actor.ThMelee = SwarmerMelee;
        if (Skill >= 2)
            actor.Alpha = 0.2f;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        float r = Random();
        if (r < 0.33f)
            PlaySound(actor, ChVoice, "swarmer/sight1.wav", 1, AttnNorm);
        else if (r < 0.66f)
            PlaySound(actor, ChVoice, "swarmer/sight1.wav", 1, AttnNorm);
        else
            PlaySound(actor, ChVoice, "swarmer/sight1.wav", 1, AttnNorm);
        return true;
    }
}
