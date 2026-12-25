#nullable disable warnings
// Converted from common/monsters/monster/vindicator.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class VindicatorScript
{
    internal const int AnimVindicatorStand = 0;
    internal const int AnimVindicatorAtk = 41;
    internal const int AnimVindicatorWalk = 57;
    internal const int AnimVindicatorRun = 69;
    internal const int AnimVindicatorPain = 81;

    internal static void VindicatorIdlesound(Ent self)
    {
        if (Time < self.PainFinished)
            return;
        if (Random() < 0.2f && Time >= self.IdleFinished)
        {
            self.IdleFinished = Time + 2 + (Random() * 2);
            float r = Random();
            if (r < 0.25f)
                PlaySound(self, ChVoice, "vindicator/idle1.wav", 1, AttnIdle);
            else if (r < 0.5f)
                PlaySound(self, ChVoice, "vindicator/idle2.wav", 1, AttnIdle);
            else if (r < 0.75f)
                PlaySound(self, ChVoice, "vindicator/idle3.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "vindicator/idle4.wav", 1, AttnIdle);
        }
    }

    internal static void VindicatorMoveframe(Ent self, float startframe, float endframe)
    {
        self.Walkframe += 1;
        if (self.Walkframe < startframe || self.Walkframe > endframe)
            self.Walkframe = startframe;
        VindicatorIdlesound(self);
    }

    internal static void VindicatorStand(Ent self)
    {
        VindicatorMoveframe(self, AnimVindicatorStand, 40);
        SetAnim(self, self.Walkframe, VindicatorStand);
        AiStand(self);
    }

    internal static void VindicatorWalk(Ent self)
    {
        VindicatorMoveframe(self, AnimVindicatorWalk, 68);
        SetAnim(self, self.Walkframe, VindicatorWalk);
        self.Nextthink = Time + 0.05f;
        AiWalk(self, 8);
    }

    internal static void VindicatorRun(Ent self)
    {
        VindicatorMoveframe(self, AnimVindicatorRun, 80);
        SetAnim(self, self.Walkframe, VindicatorRun);
        self.Nextthink = Time + 0.05f;
        AiRun(self, 16);
    }

    internal static void VinAtkfrm(Ent self) { self.Nextthink = Time + 0.05f; }
    internal static void VindicatorAtk16(Ent self) { SetAnimofs(self, AnimVindicatorAtk, 16, VindicatorRun); VinAtkfrm(self); }
    internal static void VindicatorAtk15(Ent self) { SetAnimofs(self, AnimVindicatorAtk, 15, VindicatorAtk16); VinAtkfrm(self); }
    internal static void VindicatorAtk14(Ent self) { SetAnimofs(self, AnimVindicatorAtk, 14, VindicatorAtk15); VinAtkfrm(self); }
    internal static void VindicatorAtk13(Ent self) { SetAnimofs(self, AnimVindicatorAtk, 13, VindicatorAtk14); VinAtkfrm(self); }
    internal static void VindicatorAtk12(Ent self) { SetAnimofs(self, AnimVindicatorAtk, 12, VindicatorAtk13); VinAtkfrm(self); }
    internal static void VindicatorAtk11(Ent self) { SetAnimofs(self, AnimVindicatorAtk, 11, VindicatorAtk12); VinAtkfrm(self); }
    internal static void VindicatorAtk10(Ent self) { SetAnimofs(self, AnimVindicatorAtk, 10, VindicatorAtk11); VinAtkfrm(self); }
    internal static void VindicatorAtk9(Ent self) { SetAnimofs(self, AnimVindicatorAtk, 9, VindicatorAtk10); AiCharge(self, 1); VinAtkfrm(self); }

    internal static void VindicatorAtk8(Ent self)
    {
        SetAnimofs(self, AnimVindicatorAtk, 8, VindicatorAtk9);
        AiCharge(self, 3);
        AiMelee(self, DeathType.Vindicator, 60, true);
        VinAtkfrm(self);
    }

    internal static void VindicatorAtk7(Ent self)
    {
        SetAnimofs(self, AnimVindicatorAtk, 7, VindicatorAtk8);
        AiCharge(self, 1);
        AiMelee(self, DeathType.Vindicator, 60, true);
        VinAtkfrm(self);
    }

    internal static void VindicatorAtk6(Ent self)
    {
        SetAnimofs(self, AnimVindicatorAtk, 6, VindicatorAtk7);
        AiCharge(self, 4);
        AiMelee(self, DeathType.Vindicator, 60, true);
        VinAtkfrm(self);
    }

    internal static void VindicatorAtk5(Ent self)
    {
        SetAnimofs(self, AnimVindicatorAtk, 5, VindicatorAtk6);
        AiCharge(self, 3);
        WParryTrigger(self, 0);
        VinAtkfrm(self);
    }

    internal static void VindicatorAtk4(Ent self) { SetAnimofs(self, AnimVindicatorAtk, 4, VindicatorAtk5); AiCharge(self, 0); VinAtkfrm(self); }

    internal static void VindicatorAtk3(Ent self)
    {
        SetAnimofs(self, AnimVindicatorAtk, 3, VindicatorAtk4);
        PlaySound(self, ChWeaponSingle, "knight/sword1.wav", 1, AttnNorm);
        AiCharge(self, 4);
        VinAtkfrm(self);
    }

    internal static void VindicatorAtk2(Ent self) { SetAnimofs(self, AnimVindicatorAtk, 2, VindicatorAtk3); AiCharge(self, 7); VinAtkfrm(self); }
    internal static void VindicatorAtk1(Ent self) { SetAnimofs(self, AnimVindicatorAtk, 1, VindicatorAtk2); AiCharge(self, 0); VinAtkfrm(self); }
    internal static void VindicatorPain12(Ent self) { SetAnimofs(self, AnimVindicatorPain, 12, VindicatorRun); }
    internal static void VindicatorPain11(Ent self) { SetAnimofs(self, AnimVindicatorPain, 11, VindicatorPain12); }
    internal static void VindicatorPain10(Ent self) { SetAnimofs(self, AnimVindicatorPain, 10, VindicatorPain11); }
    internal static void VindicatorPain9(Ent self) { SetAnimofs(self, AnimVindicatorPain, 9, VindicatorPain10); }
    internal static void VindicatorPain8(Ent self) { SetAnimofs(self, AnimVindicatorPain, 8, VindicatorPain9); }
    internal static void VindicatorPain7(Ent self) { SetAnimofs(self, AnimVindicatorPain, 7, VindicatorPain8); }

    internal static void VindicatorPain6(Ent self)
    {
        SetAnimofs(self, AnimVindicatorPain, 6, VindicatorPain7);
        self.Colormod = self.Charmed ? V(0, 1, 0) : V(1, 1, 1);
    }

    internal static void VindicatorPain5(Ent self) { SetAnimofs(self, AnimVindicatorPain, 5, VindicatorPain6); }
    internal static void VindicatorPain4(Ent self) { SetAnimofs(self, AnimVindicatorPain, 4, VindicatorPain5); self.Colormod = V(1, 0.8f, 0.8f); }
    internal static void VindicatorPain3(Ent self) { SetAnimofs(self, AnimVindicatorPain, 3, VindicatorPain4); }

    internal static void VindicatorPain2(Ent self)
    {
        SetAnimofs(self, AnimVindicatorPain, 2, VindicatorPain3);
        AiPain(self, 6);
        self.Colormod = V(1, 0.6f, 0.6f);
    }

    internal static void VindicatorPain1(Ent self) { SetAnimofs(self, AnimVindicatorPain, 1, VindicatorPain2); AiPain(self, 6); }

    internal static void VindicatorPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (Random() * 200 > damage)
            return;
        float r = Random();
        if (r < 0.33f)
            PlaySound(self, ChVoice, "vindicator/hurt1.wav", 1, AttnNorm);
        else if (r < 0.66f)
            PlaySound(self, ChVoice, "vindicator/hurt2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "vindicator/hurt3.wav", 1, AttnNorm);
        self.PainFinished = Time + 1.1f;
        self.Colormod = V(1, 0.9f, 0.9f);
        self.Scale = 1;
        VindicatorPain1(self);
    }

    internal static void VindicatorDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                self.Colormod = V(1, 1, 1);
                ThrowGib(self, inflictor, "progs/h_vindicator.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        if (Random() < 0.5f)
            PlaySound(self, ChVoice, "vindicator/death1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "vindicator/death2.wav", 1, AttnNorm);
        self.Solid = SolidNot;
        McmonsterDie(self, null);
    }

    internal static void SpawnMonsterVindicator(Ent self) { MonsterStart(self, true, Monsters.Vindicator); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Spawnflags |= SpawnflagNearsighted;
        actor.YawSpeed = 180;
        actor.Health = 150;
        actor.Gibhealth = -55;
        actor.ThStand = VindicatorStand;
        actor.ThWalk = VindicatorWalk;
        actor.ThRun = VindicatorRun;
        actor.ThPain = VindicatorPain;
        actor.ThDie = VindicatorDie;
        actor.ThMelee = VindicatorAtk1;
        return true;
    }
}
