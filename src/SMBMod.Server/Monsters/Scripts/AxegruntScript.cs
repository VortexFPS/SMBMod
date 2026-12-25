#nullable disable warnings
// Converted from common/monsters/monster/axegrunt.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class AxegruntScript
{
    internal const int AnimAxegruntAxrun = 0;
    internal const int AnimAxegruntRockrun = 6;
    internal const int AnimAxegruntStand = 12;
    internal const int AnimAxegruntAxstnd = 17;
    internal const int AnimAxegruntAxpain = 29;
    internal const int AnimAxegruntPain = 35;
    internal const int AnimAxegruntAxdeth = 41;
    internal const int AnimAxegruntDeatha = 50;
    internal const int AnimAxegruntDeathb = 61;
    internal const int AnimAxegruntDeathc = 70;
    internal const int AnimAxegruntDeathd = 85;
    internal const int AnimAxegruntDeathe = 94;
    internal const int AnimAxegruntNailatt = 103;
    internal const int AnimAxegruntLight = 105;
    internal const int AnimAxegruntRockatt = 107;
    internal const int AnimAxegruntShotatt = 113;
    internal const int AnimAxegruntAxatt = 119;
    internal const int AnimAxegruntAxattb = 125;
    internal const int AnimAxegruntAxattc = 131;
    internal const int AnimAxegruntAxattd = 137;

    internal static void AxeStand1(Ent self) { MonsterAnimate(self, AnimAxegruntAxstnd, 12, AxeStand1, AxeStand1); AiStand(self); }

    internal static void AxeRun1(Ent self)
    {
        MonsterAnimate(self, AnimAxegruntAxrun, 6, AxeRun1, AxeRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                self.State = 1;
                if (Random() < 0.2f)
                    PlaySound(self, ChVoice, "knight/idle.wav", 1, AttnIdle);
                AiRun(self, 25);
                break;
            case 2:
                AiRun(self, 18);
                break;
            case 3:
                AiRun(self, 12);
                break;
            case 4:
                AiRun(self, 25);
                break;
            case 5:
                AiRun(self, 18);
                break;
            case 6:
                AiRun(self, 12);
                break;
        }
    }

    internal static void AxeWalk1(Ent self)
    {
        MonsterAnimate(self, AnimAxegruntRockrun, 6, AxeWalk1, AxeWalk1);
        switch (self.Walkframe + 1)
        {
            case 1:
                self.Nextthink = Time + 0.15f;
                if (Random() < 0.2f)
                    PlaySound(self, ChVoice, "soldier/idle.wav", 1, AttnIdle);
                AiWalk(self, 12);
                break;
            case 2:
                self.Nextthink = Time + 0.15f;
                AiWalk(self, 9);
                break;
            case 3:
                self.Nextthink = Time + 0.15f;
                AiWalk(self, 4);
                break;
            case 4:
                self.Nextthink = Time + 0.15f;
                AiWalk(self, 12);
                break;
            case 5:
                self.Nextthink = Time + 0.15f;
                AiWalk(self, 9);
                break;
            case 6:
                self.Nextthink = Time + 0.15f;
                AiWalk(self, 4);
                break;
        }
    }

    internal static void AxeChop(Ent self, Vector3 dir)
    {
        if (!self.Enemy)
            return;
        AiChargeSide(self);
        if (VLen(self.Enemy.Origin - self.Origin) > 60)
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        float ldmg = (Random() + Random() + Random()) * 2;
        TDamage(self.Enemy, self, self, ldmg, DeathType.Axegrunt);
        Vector3 toss = v_forward * dir.X + v_right * dir.Y + v_up * dir.Z;
        self.Enemy.Velocity = self.Enemy.Velocity + toss;
    }

    internal static void AxeRunatka6(Ent self) { SetAnimofs(self, AnimAxegruntAxatt, 6, AxeRun1); AiChargeSide(self); }
    internal static void AxeRunatka5(Ent self) { SetAnimofs(self, AnimAxegruntAxatt, 5, AxeRunatka6); AxeChop(self, V(100, -40, 10)); }
    internal static void AxeRunatka4(Ent self) { SetAnimofs(self, AnimAxegruntAxatt, 4, AxeRunatka5); AxeChop(self, V(50, -20, 10)); }
    internal static void AxeRunatka3(Ent self) { SetAnimofs(self, AnimAxegruntAxatt, 3, AxeRunatka4); AiCharge(self, 10); AxeChop(self, Vector3.Zero); }
    internal static void AxeRunatka2(Ent self) { SetAnimofs(self, AnimAxegruntAxatt, 2, AxeRunatka3); AiCharge(self, 20); }

    internal static void AxeRunatka1(Ent self)
    {
        SetAnimofs(self, AnimAxegruntAxatt, 1, AxeRunatka2);
        if (Random() > 0.5f)
            PlaySound(self, ChWeaponSingle, "knight/sword2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChWeaponSingle, "knight/sword1.wav", 1, AttnNorm);
        AiCharge(self, 30);
    }

    internal static void AxeRunatkb6(Ent self) { SetAnimofs(self, AnimAxegruntAxattb, 6, AxeRun1); AiChargeSide(self); }
    internal static void AxeRunatkb5(Ent self) { SetAnimofs(self, AnimAxegruntAxattb, 5, AxeRunatkb6); AxeChop(self, V(80, 150, 20)); }
    internal static void AxeRunatkb4(Ent self) { SetAnimofs(self, AnimAxegruntAxattb, 4, AxeRunatkb5); AxeChop(self, V(40, 75, 10)); }
    internal static void AxeRunatkb3(Ent self) { SetAnimofs(self, AnimAxegruntAxattb, 3, AxeRunatkb4); AiCharge(self, 10); AxeChop(self, Vector3.Zero); }
    internal static void AxeRunatkb2(Ent self) { SetAnimofs(self, AnimAxegruntAxattb, 2, AxeRunatkb3); AiCharge(self, 20); }

    internal static void AxeRunatkb1(Ent self)
    {
        SetAnimofs(self, AnimAxegruntAxattb, 1, AxeRunatkb2);
        if (Random() > 0.5f)
            PlaySound(self, ChWeaponSingle, "knight/sword2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChWeaponSingle, "knight/sword1.wav", 1, AttnNorm);
        AiCharge(self, 30);
    }

    internal static void AxeRunatkc6(Ent self) { SetAnimofs(self, AnimAxegruntAxattc, 6, AxeRun1); AiChargeSide(self); }
    internal static void AxeRunatkc5(Ent self) { SetAnimofs(self, AnimAxegruntAxattc, 5, AxeRunatkc6); AxeChop(self, V(120, 0, 20)); }
    internal static void AxeRunatkc4(Ent self) { SetAnimofs(self, AnimAxegruntAxattc, 4, AxeRunatkc5); AxeChop(self, V(60, 0, 10)); }
    internal static void AxeRunatkc3(Ent self) { SetAnimofs(self, AnimAxegruntAxattc, 3, AxeRunatkc4); AiCharge(self, 10); AxeChop(self, Vector3.Zero); }
    internal static void AxeRunatkc2(Ent self) { SetAnimofs(self, AnimAxegruntAxattc, 2, AxeRunatkc3); AiCharge(self, 20); }

    internal static void AxeRunatkc1(Ent self)
    {
        SetAnimofs(self, AnimAxegruntAxattc, 1, AxeRunatkc2);
        if (Random() > 0.5f)
            PlaySound(self, ChWeaponSingle, "knight/sword2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChWeaponSingle, "knight/sword1.wav", 1, AttnNorm);
        AiCharge(self, 30);
    }

    internal static void AxeRunatkd1(Ent self)
    {
        MonsterAnimate(self, AnimAxegruntAxattd, 6, AxeRunatkd1, AxeRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                if (Random() > 0.5f)
                    PlaySound(self, ChWeaponSingle, "knight/sword2.wav", 1, AttnNorm);
                else
                    PlaySound(self, ChWeaponSingle, "knight/sword1.wav", 1, AttnNorm);
                AiCharge(self, 30);
                break;
            case 2:
                AiCharge(self, 20);
                break;
            case 3:
                AiCharge(self, 10);
                AxeChop(self, Vector3.Zero);
                break;
            case 4:
                AxeChop(self, V(30, -75, 100));
                break;
            case 5:
                AxeChop(self, V(60, -150, 200));
                break;
            case 6:
                AiChargeSide(self);
                break;
        }
    }

    internal static void AxeAtk(Ent self)
    {
        if (self.PainFinished > Time)
            return;
        self.State = 2;
        float r = Random();
        if (r < 0.25f)
            AxeRunatka1(self);
        else if (r < 0.5f)
            AxeRunatkb1(self);
        else if (r < 0.75f)
            AxeRunatkc1(self);
        else
            AxeRunatkd1(self);
    }

    internal static void AxePain1(Ent self)
    {
        MonsterAnimate(self, AnimAxegruntAxpain, 6, AxePain1, AxeRun1);
        switch (self.Walkframe + 1)
        {
            case 2:
                AiPainforward(self, -1);
                break;
            case 3:
                AiPainforward(self, -2);
                break;
        }
    }

    internal static void AxePain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.Health < self.MaxHealth * 0.05f)
            self.Skin = 3;
        else if (self.Health < self.MaxHealth * 0.4f)
            self.Skin = 2;
        else if (self.Health < self.MaxHealth * 0.8f)
            self.Skin = 1;
        if (self.PainFinished > Time)
            return;
        PlaySound(self, ChVoice, "axegrunt/axgpain.wav", 1, AttnNorm);
        self.State = 3;
        self.PainFinished = Time + 0.75f;
        AxePain1(self);
    }

    internal static void AxeDie1(Ent self) { MonsterAnimate(self, AnimAxegruntAxdeth, 9, AxeDie1, CorpseThink); }
    internal static void AxeDiea1(Ent self) { MonsterAnimate(self, AnimAxegruntDeatha, 11, AxeDiea1, CorpseThink); }

    internal static void AxeDiec1(Ent self)
    {
        MonsterAnimate(self, AnimAxegruntDeathc, 15, AxeDiec1, CorpseThink);
        float ftime = 0.075f;
        switch (self.Walkframe + 1)
        {
            case 1:
                AiPainforward(self, 12);
                break;
            case 2:
                AiPainforward(self, 12);
                break;
            case 3:
                AiPainforward(self, 9);
                break;
            case 4:
                AiPainforward(self, 9);
                break;
            case 5:
                AiPainforward(self, 8);
                break;
            case 6:
                ftime = 0.1f;
                AiPainforward(self, 8);
                break;
            case 7:
                ftime = 0.1f;
                AiPainforward(self, 6);
                break;
            case 8:
                ftime = 0.1f;
                AiPainforward(self, 6);
                break;
            case 9:
                ftime = 0.1f;
                AiPainforward(self, 5);
                break;
        }
        self.Nextthink = Time + ftime;
    }

    internal static void AxeDied1(Ent self) { MonsterAnimate(self, AnimAxegruntDeathd, 9, AxeDied1, CorpseThink); }
    internal static void AxeDiee1(Ent self) { MonsterAnimate(self, AnimAxegruntDeathe, 9, AxeDiee1, CorpseThink); }

    internal static void AxeDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                self.Skin = 0;
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/h_guard.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        self.Skin = 3;
        float rnd = Random();
        PlaySound(self, ChVoice, "axegrunt/axgdeath.wav", 1, AttnNorm);
        self.Solid = SolidNot;
        if ((self.State == 2) && self.Health < -15)
            AxeDiec1(self);
        else if (rnd < 0.25f)
            AxeDie1(self);
        else if (rnd < 0.50f)
            AxeDiea1(self);
        else if (rnd < 0.75f)
            AxeDied1(self);
        else
            AxeDiee1(self);
    }

    internal static void SpawnMonsterAxegrunt(Ent self) { MonsterStart(self, true, Monsters.AxeGrunt); }
    internal static void SpawnMonsterZombieman(Ent self) { MonsterStart(self, true, Monsters.AxeGrunt); }
    internal static void SpawnMonsterThug(Ent self) { MonsterStart(self, true, Monsters.AxeGrunt); }
    internal static void SpawnMonsterArmyAxe(Ent self) { MonsterStart(self, true, Monsters.AxeGrunt); }
    internal static void SpawnMonsterAxeman(Ent self) { MonsterStart(self, true, Monsters.AxeGrunt); }
    internal static void SpawnMonsterAx(Ent self) { MonsterStart(self, true, Monsters.AxeGrunt); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 75;
        actor.Gibhealth = -30;
        actor.ThStand = AxeStand1;
        actor.ThWalk = AxeWalk1;
        actor.ThRun = AxeRun1;
        actor.ThMelee = AxeAtk;
        actor.ThPain = AxePain;
        actor.ThDie = AxeDie;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "axegrunt/axgsight.wav", 1, AttnNorm);
        return true;
    }
}
