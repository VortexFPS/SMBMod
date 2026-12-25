#nullable disable warnings
// Converted from common/monsters/monster/lavaman.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class LavamanScript
{
    internal const int AnimLavamanRise1 = 0;
    internal const int AnimLavamanWalk1 = 17;
    internal const int AnimLavamanDeath1 = 48;
    internal const int AnimLavamanAttack1 = 57;
    internal const int AnimLavamanShocka1 = 80;

    internal static bool LavaManCheckAttack(Ent self)
    {
        AiFace(self);
        Ent targ = self.Enemy;
        if (VLen(self.Origin - targ.Origin) > 1600)
        {
            self.Enemy = World;
            return false;
        }
        Vector3 spot1 = self.Origin + V(0, 0, 64);
        TraceLine(spot1, targ.Origin, 0, self);
        if (trace_inopen && trace_inwater)
            return false;
        bool drivingCheck = true;
        if (trace_ent != targ && drivingCheck)
            return false;
        if (Time < self.AttackFinished)
            return false;
        self.StartMissile();
        self.AttackFinished = Time + (1 * Random());
        return true;
    }

    internal static void LavamanHunt(Ent self)
    {
        if (self.Enemy.Health <= 0 || (Coop && Random() < 0.02f))
            self.Enemy = World;
        if (!self.Enemy)
        {
            RandomSelectionInit();
            foreach (Ent it in InRadius(self.Origin, 1024))
            {
                if (it == self)
                    continue;
                if (self.Enemy == it || it.Health <= 0 || (it.Flags & FlNotarget) != 0)
                    continue;
                if (!DamageValidTarget(it, self))
                    continue;
                TraceLine(CenterOrViewOfs(self), it.Origin, 1, self);
                if (trace_fraction != 1)
                    continue;
                RandomSelectionAdd(it, 1, 1);
            }
            self.Enemy = RandomSelectionEnt;
        }
        if (self.Enemy)
        {
            AiFace(self);
            self.Movetarget = self.Enemy;
            self.Goalentity = self.Enemy;
        }
    }

    internal static void LavamanRise17(Ent self)
    {
        SetAnimofs(self, AnimLavamanRise1, 17, LavamanFire1);
        if (!self.Enemy)
            SetThink(self, self.ThStand);
    }

    internal static void LavamanRise16(Ent self) { SetAnimofs(self, AnimLavamanRise1, 16, LavamanRise17); }
    internal static void LavamanRise15(Ent self) { SetAnimofs(self, AnimLavamanRise1, 15, LavamanRise16); }
    internal static void LavamanRise14(Ent self) { SetAnimofs(self, AnimLavamanRise1, 14, LavamanRise15); }
    internal static void LavamanRise13(Ent self) { SetAnimofs(self, AnimLavamanRise1, 13, LavamanRise14); }
    internal static void LavamanRise12(Ent self) { SetAnimofs(self, AnimLavamanRise1, 12, LavamanRise13); }
    internal static void LavamanRise11(Ent self) { SetAnimofs(self, AnimLavamanRise1, 11, LavamanRise12); }
    internal static void LavamanRise10(Ent self) { SetAnimofs(self, AnimLavamanRise1, 10, LavamanRise11); }
    internal static void LavamanRise9(Ent self) { SetAnimofs(self, AnimLavamanRise1, 9, LavamanRise10); }
    internal static void LavamanRise8(Ent self) { SetAnimofs(self, AnimLavamanRise1, 8, LavamanRise9); }
    internal static void LavamanRise7(Ent self) { SetAnimofs(self, AnimLavamanRise1, 7, LavamanRise8); }
    internal static void LavamanRise6(Ent self) { SetAnimofs(self, AnimLavamanRise1, 6, LavamanRise7); }
    internal static void LavamanRise5(Ent self) { SetAnimofs(self, AnimLavamanRise1, 5, LavamanRise6); }
    internal static void LavamanRise4(Ent self) { SetAnimofs(self, AnimLavamanRise1, 4, LavamanRise5); }
    internal static void LavamanRise3(Ent self) { SetAnimofs(self, AnimLavamanRise1, 3, LavamanRise4); }

    internal static void LavamanRise2(Ent self)
    {
        SetAnimofs(self, AnimLavamanRise1, 2, LavamanRise3);
        PlaySound(self, ChVoice, "boss1/sight1.wav", 1, AttnNorm);
    }

    internal static void LavamanRise1(Ent self)
    {
        SetAnimofs(self, AnimLavamanRise1, 1, LavamanRise2);
        PlaySound(self, ChWeaponSingle, "boss1/out1.wav", 1, AttnNorm);
    }

    internal static void LavamanStand(Ent self)
    {
        if (self.Enemy && self.Enemy.Health > 0)
            LavaManCheckAttack(self);
        else
            LavamanHunt(self);
        AiStand(self);
    }

    internal static void LavamanIdle9(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 1, LavamanIdle1); LavamanStand(self); }
    internal static void LavamanIdle8(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 2, LavamanIdle9); LavamanStand(self); }
    internal static void LavamanIdle7(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 3, LavamanIdle8); LavamanStand(self); }
    internal static void LavamanIdle6(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 4, LavamanIdle7); LavamanStand(self); }
    internal static void LavamanIdle5(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 5, LavamanIdle6); LavamanStand(self); }
    internal static void LavamanIdle4(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 4, LavamanIdle5); LavamanStand(self); }
    internal static void LavamanIdle3(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 3, LavamanIdle4); LavamanStand(self); }
    internal static void LavamanIdle2(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 2, LavamanIdle3); LavamanStand(self); }

    internal static void LavamanIdle1(Ent self)
    {
        SetAnimofs(self, AnimLavamanWalk1, 1, LavamanIdle2);
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "boss1/sight1.wav", 1, AttnNorm);
    }

    internal static void LavamanWalk(Ent self)
    {
        if (self.Enemy && self.Enemy.Health > 0)
            LavaManCheckAttack(self);
        else
            LavamanHunt(self);
        AiWalk(self, 2);
    }

    internal static void LavamanWalk31(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 31, LavamanWalk1); }
    internal static void LavamanWalk30(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 30, LavamanWalk31); LavamanWalk(self); }
    internal static void LavamanWalk29(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 29, LavamanWalk30); LavamanWalk(self); }
    internal static void LavamanWalk28(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 28, LavamanWalk29); LavamanWalk(self); }
    internal static void LavamanWalk27(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 27, LavamanWalk28); LavamanWalk(self); }
    internal static void LavamanWalk26(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 26, LavamanWalk27); LavamanWalk(self); }
    internal static void LavamanWalk25(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 25, LavamanWalk26); LavamanWalk(self); }
    internal static void LavamanWalk24(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 24, LavamanWalk25); LavamanWalk(self); }
    internal static void LavamanWalk23(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 23, LavamanWalk24); LavamanWalk(self); }
    internal static void LavamanWalk22(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 22, LavamanWalk23); LavamanWalk(self); }
    internal static void LavamanWalk21(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 21, LavamanWalk22); LavamanWalk(self); }
    internal static void LavamanWalk20(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 20, LavamanWalk21); LavamanWalk(self); }
    internal static void LavamanWalk19(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 19, LavamanWalk20); LavamanWalk(self); }
    internal static void LavamanWalk18(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 18, LavamanWalk19); LavamanWalk(self); }
    internal static void LavamanWalk17(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 17, LavamanWalk18); LavamanWalk(self); }
    internal static void LavamanWalk16(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 16, LavamanWalk17); LavamanWalk(self); }
    internal static void LavamanWalk15(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 15, LavamanWalk16); LavamanWalk(self); }
    internal static void LavamanWalk14(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 14, LavamanWalk15); LavamanWalk(self); }
    internal static void LavamanWalk13(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 13, LavamanWalk14); LavamanWalk(self); }
    internal static void LavamanWalk12(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 12, LavamanWalk13); LavamanWalk(self); }
    internal static void LavamanWalk11(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 11, LavamanWalk12); LavamanWalk(self); }
    internal static void LavamanWalk10(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 10, LavamanWalk11); LavamanWalk(self); }
    internal static void LavamanWalk9(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 9, LavamanWalk10); LavamanWalk(self); }
    internal static void LavamanWalk8(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 8, LavamanWalk9); LavamanWalk(self); }
    internal static void LavamanWalk7(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 7, LavamanWalk8); LavamanWalk(self); }
    internal static void LavamanWalk6(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 6, LavamanWalk7); LavamanWalk(self); }
    internal static void LavamanWalk5(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 5, LavamanWalk6); LavamanWalk(self); }
    internal static void LavamanWalk4(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 4, LavamanWalk5); LavamanWalk(self); }
    internal static void LavamanWalk3(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 3, LavamanWalk4); LavamanWalk(self); }
    internal static void LavamanWalk2(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 2, LavamanWalk3); LavamanWalk(self); }
    internal static void LavamanWalk1(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 1, LavamanWalk2); LavamanWalk(self); }

    internal static void LavamanRun(Ent self)
    {
        if (self.Enemy && self.Enemy.Health > 0)
            LavaManCheckAttack(self);
        else
            LavamanHunt(self);
        AiRun(self, 2);
    }

    internal static void LavamanRun31(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 31, LavamanRun1); }
    internal static void LavamanRun30(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 30, LavamanRun31); LavamanRun(self); }
    internal static void LavamanRun29(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 29, LavamanRun30); LavamanRun(self); }
    internal static void LavamanRun28(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 28, LavamanRun29); LavamanRun(self); }
    internal static void LavamanRun27(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 27, LavamanRun28); LavamanRun(self); }
    internal static void LavamanRun26(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 26, LavamanRun27); LavamanRun(self); }
    internal static void LavamanRun25(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 25, LavamanRun26); LavamanRun(self); }
    internal static void LavamanRun24(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 24, LavamanRun25); LavamanRun(self); }
    internal static void LavamanRun23(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 23, LavamanRun24); LavamanRun(self); }
    internal static void LavamanRun22(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 22, LavamanRun23); LavamanRun(self); }
    internal static void LavamanRun21(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 21, LavamanRun22); LavamanRun(self); }
    internal static void LavamanRun20(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 20, LavamanRun21); LavamanRun(self); }
    internal static void LavamanRun19(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 19, LavamanRun20); LavamanRun(self); }
    internal static void LavamanRun18(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 18, LavamanRun19); LavamanRun(self); }
    internal static void LavamanRun17(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 17, LavamanRun18); LavamanRun(self); }
    internal static void LavamanRun16(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 16, LavamanRun17); LavamanRun(self); }
    internal static void LavamanRun15(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 15, LavamanRun16); LavamanRun(self); }
    internal static void LavamanRun14(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 14, LavamanRun15); LavamanRun(self); }
    internal static void LavamanRun13(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 13, LavamanRun14); LavamanRun(self); }
    internal static void LavamanRun12(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 12, LavamanRun13); LavamanRun(self); }
    internal static void LavamanRun11(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 11, LavamanRun12); LavamanRun(self); }
    internal static void LavamanRun10(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 10, LavamanRun11); LavamanRun(self); }
    internal static void LavamanRun9(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 9, LavamanRun10); LavamanRun(self); }
    internal static void LavamanRun8(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 8, LavamanRun9); LavamanRun(self); }
    internal static void LavamanRun7(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 7, LavamanRun8); LavamanRun(self); }
    internal static void LavamanRun6(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 6, LavamanRun7); LavamanRun(self); }
    internal static void LavamanRun5(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 5, LavamanRun6); LavamanRun(self); }
    internal static void LavamanRun4(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 4, LavamanRun5); LavamanRun(self); }
    internal static void LavamanRun3(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 3, LavamanRun4); LavamanRun(self); }
    internal static void LavamanRun2(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 2, LavamanRun3); LavamanRun(self); }
    internal static void LavamanRun1(Ent self) { SetAnimofs(self, AnimLavamanWalk1, 1, LavamanRun2); LavamanRun(self); }
    internal static void LavamanFire23(Ent self) { SetAnimofs(self, AnimLavamanAttack1, 23, LavamanRun1); }
    internal static void LavamanFire22(Ent self) { SetAnimofs(self, AnimLavamanAttack1, 22, LavamanFire23); }
    internal static void LavamanFire21(Ent self) { SetAnimofs(self, AnimLavamanAttack1, 21, LavamanFire22); AiFace(self); }
    internal static void LavamanFire20(Ent self) { SetAnimofs(self, AnimLavamanAttack1, 20, LavamanFire21); AiFace(self); }
    internal static void LavamanFire19(Ent self) { SetAnimofs(self, AnimLavamanAttack1, 19, LavamanFire20); AiFace(self); }
    internal static void LavamanFire18(Ent self) { SetAnimofs(self, AnimLavamanAttack1, 18, LavamanFire19); LavamanMissile(self, 2); }
    internal static void LavamanFire17(Ent self) { SetAnimofs(self, AnimLavamanAttack1, 17, LavamanFire18); AiFace(self); }
    internal static void LavamanFire16(Ent self) { SetAnimofs(self, AnimLavamanAttack1, 16, LavamanFire17); }
    internal static void LavamanFire15(Ent self) { SetAnimofs(self, AnimLavamanAttack1, 15, LavamanFire16); }
    internal static void LavamanFire14(Ent self) { SetAnimofs(self, AnimLavamanAttack1, 14, LavamanFire15); AiFace(self); }
    internal static void LavamanFire13(Ent self) { SetAnimofs(self, AnimLavamanAttack1, 13, LavamanFire14); AiFace(self); }
    internal static void LavamanFire12(Ent self) { SetAnimofs(self, AnimLavamanAttack1, 12, LavamanFire13); }
    internal static void LavamanFire11(Ent self) { SetAnimofs(self, AnimLavamanAttack1, 11, LavamanFire12); AiFace(self); }
    internal static void LavamanFire10(Ent self) { SetAnimofs(self, AnimLavamanAttack1, 10, LavamanFire11); }
    internal static void LavamanFire9(Ent self) { SetAnimofs(self, AnimLavamanAttack1, 9, LavamanFire10); AiFace(self); }
    internal static void LavamanFire8(Ent self) { SetAnimofs(self, AnimLavamanAttack1, 8, LavamanFire9); AiFace(self); }
    internal static void LavamanFire7(Ent self) { SetAnimofs(self, AnimLavamanAttack1, 7, LavamanFire8); LavamanMissile(self, 1); }
    internal static void LavamanFire6(Ent self) { SetAnimofs(self, AnimLavamanAttack1, 6, LavamanFire7); AiFace(self); }
    internal static void LavamanFire5(Ent self) { SetAnimofs(self, AnimLavamanAttack1, 5, LavamanFire6); }
    internal static void LavamanFire4(Ent self) { SetAnimofs(self, AnimLavamanAttack1, 4, LavamanFire5); AiFace(self); }
    internal static void LavamanFire3(Ent self) { SetAnimofs(self, AnimLavamanAttack1, 3, LavamanFire4); AiFace(self); }
    internal static void LavamanFire2(Ent self) { SetAnimofs(self, AnimLavamanAttack1, 2, LavamanFire3); }
    internal static void LavamanFire1(Ent self) { SetAnimofs(self, AnimLavamanAttack1, 1, LavamanFire2); AiFace(self); }
    internal static void LavamanShocka10(Ent self) { SetAnimofs(self, AnimLavamanShocka1, 10, LavamanRun1); }
    internal static void LavamanShocka9(Ent self) { SetAnimofs(self, AnimLavamanShocka1, 9, LavamanShocka10); }
    internal static void LavamanShocka8(Ent self) { SetAnimofs(self, AnimLavamanShocka1, 8, LavamanShocka9); }
    internal static void LavamanShocka7(Ent self) { SetAnimofs(self, AnimLavamanShocka1, 7, LavamanShocka8); }
    internal static void LavamanShocka6(Ent self) { SetAnimofs(self, AnimLavamanShocka1, 6, LavamanShocka7); }
    internal static void LavamanShocka5(Ent self) { SetAnimofs(self, AnimLavamanShocka1, 5, LavamanShocka6); }
    internal static void LavamanShocka4(Ent self) { SetAnimofs(self, AnimLavamanShocka1, 4, LavamanShocka5); }
    internal static void LavamanShocka3(Ent self) { SetAnimofs(self, AnimLavamanShocka1, 3, LavamanShocka4); }
    internal static void LavamanShocka2(Ent self) { SetAnimofs(self, AnimLavamanShocka1, 2, LavamanShocka3); }
    internal static void LavamanShocka1(Ent self) { SetAnimofs(self, AnimLavamanShocka1, 1, LavamanShocka2); }

    internal static void LavamanPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (Random() < 0.05f)
        {
            self.PainFinished = Time + 2;
            LavamanShocka1(self);
        }
    }

    internal static void LavamanDeath10(Ent self) { SetAnimofs(self, AnimLavamanDeath1, 9, LavamanDeath10); Delete(self); }

    internal static void LavamanDeath9(Ent self)
    {
        SetAnimofs(self, AnimLavamanDeath1, 9, LavamanDeath10);
        PlaySound(self, ChVoice, "boss1/out1.wav", 1, AttnNorm);
        TeLavasplash(self.Origin);
    }

    internal static void LavamanDeath8(Ent self) { SetAnimofs(self, AnimLavamanDeath1, 8, LavamanDeath9); }
    internal static void LavamanDeath7(Ent self) { SetAnimofs(self, AnimLavamanDeath1, 7, LavamanDeath8); }
    internal static void LavamanDeath6(Ent self) { SetAnimofs(self, AnimLavamanDeath1, 6, LavamanDeath7); }
    internal static void LavamanDeath5(Ent self) { SetAnimofs(self, AnimLavamanDeath1, 5, LavamanDeath6); }
    internal static void LavamanDeath4(Ent self) { SetAnimofs(self, AnimLavamanDeath1, 4, LavamanDeath5); }
    internal static void LavamanDeath3(Ent self) { SetAnimofs(self, AnimLavamanDeath1, 3, LavamanDeath4); }
    internal static void LavamanDeath2(Ent self) { SetAnimofs(self, AnimLavamanDeath1, 2, LavamanDeath3); }
    internal static void LavamanDeath1(Ent self) { SetAnimofs(self, AnimLavamanDeath1, 1, LavamanDeath2); }

    internal static void LavamanDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "boss1/out1.wav", 1, AttnNorm);
                TeLavasplash(self.Origin);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "boss1/death.wav", 1, AttnNorm);
        self.Solid = SolidNot;
        SetThink(self, LavamanDeath1);
        self.Nextthink = Time;
    }

    internal static void LavamanTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        float damg = 40;
        if (toucher.Takedamage != 0)
        {
            if (ResistExplosions(toucher))
                damg *= 0.5f;
            TDamage(toucher, self, self.Owner, damg, self.Projectiledeathtype);
        }
        TRadiusDamage(self, self.Owner, 40, self.Projectiledeathtype, toucher);
        self.Origin = self.Origin - 8 * Normalize(self.Velocity);
        SendEffect(QuakeEffectId.Explosion, self.Origin, Vector3.Zero, 1);
        BecomeExplosion(self);
    }

    internal static void LavamanMissile(Ent self, float attackNumber)
    {
        MakeVectors(self.Angles);
        Vector3 org = self.Origin + v_forward * 40 + v_right * 65 + v_up * 130;
        if (attackNumber == 1)
            org = self.Origin + v_forward * 40 + v_right * 65 + v_up * 130;
        else if (attackNumber == 2)
            org = self.Origin + v_forward * 40 - v_right * 75 + v_up * 125;
        Vector3 d = self.Enemy.Origin;
        float t = VLen(d - org);
        t = t / 380;
        if (t > 1.75f)
            t = 1.75f;
        if (t < 1)
            t = 1;
        Vector3 vec = Normalize(d - org);
        Ent fireball = SpawnEntity("lavaman_ball");
        fireball.Flags = FlProjectile;
        fireball.Owner = self;
        fireball.Realowner = self;
        SetMovetype(fireball, MovetypeToss);
        fireball.Gravity = 1;
        fireball.Projectiledeathtype = DeathType.Lavaman;
        fireball.Clipgroup = self.Clipgroup;
        fireball.Solid = SolidBbox;
        fireball.Angles = VecToAngles(vec);
        SetTouch(fireball, LavamanTouch);
        SetSize(fireball, Vector3.Zero, Vector3.Zero);
        SetOrigin(fireball, org);
        fireball.Velocity = vec * 600 * t;
        fireball.Velocity = fireball.Velocity with { Z = fireball.Velocity.Z + (200 * t) };
        fireball.Avelocity = V(200, 100, 300);
        SetThink(fireball, Delete);
        fireball.Nextthink = Time + 6;
        Push(Lists.Projectiles, fireball);
        CsqcProjectile(fireball, true, QuakeProjectileId.LavamanFireball, true);
        PlaySound(self, ChWeaponSingle, "boss1/throw.wav", 1, AttnNorm);
        if (self.Enemy.Health <= 0)
            LavamanIdle1(self);
    }

    internal static void LavamanAwake(Ent self)
    {
        self.Takedamage = DamageAim;
        self.ViewOfs = V(0, 0, 48);
        if (self.YawSpeed == 0)
            self.YawSpeed = 10;
        self.Health = 1250 + (250 * Skill);
        self.ThStand = LavamanIdle1;
        self.ThWalk = LavamanWalk1;
        self.ThRun = LavamanWalk1;
        self.ThMissile = LavamanFire1;
        self.ThPain = LavamanPain;
        self.ThDie = LavamanDie;
        self.ThMelee = LavamanFire1;
        TeLavasplash(self.Origin);
        DropToFloorQcDelayedInit(self);
        LavamanRise1(self);
    }

    internal static void SpawnMonsterLavaMan(Ent self) { MonsterStart(self, (self.Spawnflags & 2) != 0, Monsters.LavaMan); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        LavamanAwake(actor);
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "boss1/sight1.wav", 1, AttnNorm);
        return true;
    }
}
