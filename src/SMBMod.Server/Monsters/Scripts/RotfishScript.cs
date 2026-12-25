#nullable disable warnings
// Converted from common/monsters/monster/rotfish.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class RotfishScript
{
    internal const int AnimFishAttack = 0;
    internal const int AnimFishDeath = 18;
    internal const int AnimFishSwim = 39;
    internal const int AnimFishPain = 57;

    internal static void FStand1(Ent self)
    {
        SetThink(self, FStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 18)
            self.Walkframe = 0;
        self.Frame = AnimFishSwim + self.Walkframe;
        AiStand(self);
    }

    internal static void FWalk1(Ent self)
    {
        SetThink(self, FWalk1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 18)
            self.Walkframe = 0;
        self.Frame = AnimFishSwim + self.Walkframe;
        AiWalk(self, 8);
    }

    internal static void FRun9(Ent self) { SetAnimofs(self, AnimFishSwim, 17, FRun1); AiRun(self, 12); }
    internal static void FRun8(Ent self) { SetAnimofs(self, AnimFishSwim, 15, FRun9); AiRun(self, 12); }
    internal static void FRun7(Ent self) { SetAnimofs(self, AnimFishSwim, 13, FRun8); AiRun(self, 12); }
    internal static void FRun6(Ent self) { SetAnimofs(self, AnimFishSwim, 11, FRun7); AiRun(self, 12); }
    internal static void FRun5(Ent self) { SetAnimofs(self, AnimFishSwim, 9, FRun6); AiRun(self, 12); }
    internal static void FRun4(Ent self) { SetAnimofs(self, AnimFishSwim, 7, FRun5); AiRun(self, 12); }
    internal static void FRun3(Ent self) { SetAnimofs(self, AnimFishSwim, 5, FRun4); AiRun(self, 12); }
    internal static void FRun2(Ent self) { SetAnimofs(self, AnimFishSwim, 3, FRun3); AiRun(self, 12); }

    internal static void FRun1(Ent self)
    {
        SetAnimofs(self, AnimFishSwim, 1, FRun2);
        AiRun(self, 12);
        if (Random() < 0.5f)
            PlaySound(self, ChVoice, ((self.Model == "progs/dopefish.mdl") ? "dopefish/idle.wav" : "fish/idle.wav"), 1, AttnNorm);
    }

    internal static void FishMelee(Ent self)
    {
        if (!self.Enemy)
            return;
        if (VLen(self.Enemy.Origin - self.Origin) > 60)
            return;
        AiDamagebreakable(self, 5);
        PlaySound(self, ChVoice, ((self.Model == "progs/dopefish.mdl") ? "dopefish/bite.wav" : "fish/bite.wav"), 1, AttnNorm);
        float ldmg = (Random() + Random()) * 3;
        TDamage(self.Enemy, self, self, ldmg, DeathType.Rotfish);
    }

    internal static void FAttack18(Ent self) { SetAnimofs(self, AnimFishAttack, 18, FAttack1); AiCharge(self, 10); }
    internal static void FAttack17(Ent self) { SetAnimofs(self, AnimFishAttack, 17, FAttack18); AiCharge(self, 10); }
    internal static void FAttack16(Ent self) { SetAnimofs(self, AnimFishAttack, 16, FAttack17); AiCharge(self, 10); }
    internal static void FAttack15(Ent self) { SetAnimofs(self, AnimFishAttack, 15, FAttack16); FishMelee(self); }
    internal static void FAttack14(Ent self) { SetAnimofs(self, AnimFishAttack, 14, FAttack15); AiCharge(self, 10); }
    internal static void FAttack13(Ent self) { SetAnimofs(self, AnimFishAttack, 13, FAttack14); AiCharge(self, 10); }
    internal static void FAttack12(Ent self) { SetAnimofs(self, AnimFishAttack, 12, FAttack13); AiCharge(self, 10); }
    internal static void FAttack11(Ent self) { SetAnimofs(self, AnimFishAttack, 11, FAttack12); AiCharge(self, 10); }
    internal static void FAttack10(Ent self) { SetAnimofs(self, AnimFishAttack, 10, FAttack11); AiCharge(self, 10); }
    internal static void FAttack9(Ent self) { SetAnimofs(self, AnimFishAttack, 9, FAttack10); FishMelee(self); }
    internal static void FAttack8(Ent self) { SetAnimofs(self, AnimFishAttack, 8, FAttack9); AiCharge(self, 10); }
    internal static void FAttack7(Ent self) { SetAnimofs(self, AnimFishAttack, 7, FAttack8); AiCharge(self, 10); }
    internal static void FAttack6(Ent self) { SetAnimofs(self, AnimFishAttack, 6, FAttack7); AiCharge(self, 10); }
    internal static void FAttack5(Ent self) { SetAnimofs(self, AnimFishAttack, 5, FAttack6); AiCharge(self, 10); }
    internal static void FAttack4(Ent self) { SetAnimofs(self, AnimFishAttack, 4, FAttack5); AiCharge(self, 10); }
    internal static void FAttack3(Ent self) { SetAnimofs(self, AnimFishAttack, 3, FAttack4); FishMelee(self); }
    internal static void FAttack2(Ent self) { SetAnimofs(self, AnimFishAttack, 2, FAttack3); AiCharge(self, 10); }
    internal static void FAttack1(Ent self) { SetAnimofs(self, AnimFishAttack, 1, FAttack2); AiCharge(self, 10); }
    internal static void FDeath21(Ent self) { SetAnimofs(self, AnimFishDeath, 18, FDeath21); self.Solid = SolidNot; CorpseThink(self); }
    internal static void FDeath20(Ent self) { SetAnimofs(self, AnimFishDeath, 18, FDeath21); }
    internal static void FDeath19(Ent self) { SetAnimofs(self, AnimFishDeath, 18, FDeath20); }
    internal static void FDeath18(Ent self) { SetAnimofs(self, AnimFishDeath, 18, FDeath19); }
    internal static void FDeath17(Ent self) { SetAnimofs(self, AnimFishDeath, 17, FDeath18); }
    internal static void FDeath16(Ent self) { SetAnimofs(self, AnimFishDeath, 16, FDeath17); }
    internal static void FDeath15(Ent self) { SetAnimofs(self, AnimFishDeath, 15, FDeath16); }
    internal static void FDeath14(Ent self) { SetAnimofs(self, AnimFishDeath, 14, FDeath15); }
    internal static void FDeath13(Ent self) { SetAnimofs(self, AnimFishDeath, 13, FDeath14); }
    internal static void FDeath12(Ent self) { SetAnimofs(self, AnimFishDeath, 12, FDeath13); }
    internal static void FDeath11(Ent self) { SetAnimofs(self, AnimFishDeath, 11, FDeath12); }
    internal static void FDeath10(Ent self) { SetAnimofs(self, AnimFishDeath, 10, FDeath11); }
    internal static void FDeath9(Ent self) { SetAnimofs(self, AnimFishDeath, 9, FDeath10); }
    internal static void FDeath8(Ent self) { SetAnimofs(self, AnimFishDeath, 8, FDeath9); }
    internal static void FDeath7(Ent self) { SetAnimofs(self, AnimFishDeath, 7, FDeath8); }
    internal static void FDeath6(Ent self) { SetAnimofs(self, AnimFishDeath, 6, FDeath7); }
    internal static void FDeath5(Ent self) { SetAnimofs(self, AnimFishDeath, 5, FDeath6); }
    internal static void FDeath4(Ent self) { SetAnimofs(self, AnimFishDeath, 4, FDeath5); }
    internal static void FDeath3(Ent self) { SetAnimofs(self, AnimFishDeath, 3, FDeath4); }
    internal static void FDeath2(Ent self) { SetAnimofs(self, AnimFishDeath, 2, FDeath3); }

    internal static void FDeath1(Ent self, Ent inflictor, Ent attacker)
    {
        SetAnimofs(self, AnimFishDeath, 1, FDeath2);
        PlaySound(self, ChVoice, ((self.Model == "progs/dopefish.mdl") ? "dopefish/death.wav" : "fish/death.wav"), 1, AttnNorm);
        self.Solid = SolidNot;
    }

    internal static void FPain9(Ent self) { SetAnimofs(self, AnimFishPain, 9, FRun1); AiPain(self, 6); }
    internal static void FPain8(Ent self) { SetAnimofs(self, AnimFishPain, 8, FPain9); AiPain(self, 6); }
    internal static void FPain7(Ent self) { SetAnimofs(self, AnimFishPain, 7, FPain8); AiPain(self, 6); }
    internal static void FPain6(Ent self) { SetAnimofs(self, AnimFishPain, 6, FPain7); AiPain(self, 6); }
    internal static void FPain5(Ent self) { SetAnimofs(self, AnimFishPain, 5, FPain6); AiPain(self, 6); }
    internal static void FPain4(Ent self) { SetAnimofs(self, AnimFishPain, 4, FPain5); AiPain(self, 6); }
    internal static void FPain3(Ent self) { SetAnimofs(self, AnimFishPain, 3, FPain4); AiPain(self, 6); }
    internal static void FPain2(Ent self) { SetAnimofs(self, AnimFishPain, 2, FPain3); AiPain(self, 6); }
    internal static void FPain1(Ent self) { SetAnimofs(self, AnimFishPain, 1, FPain2); }

    internal static void FishDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        FDeath1(self, inflictor, attacker);
    }

    internal static void FishPain(Ent self, Ent attacker, float damage, string deathtype) { SetThink(self, FPain1); self.Nextthink = Time; }

    internal static void SpawnMonsterFish(Ent self)
    {
        if (Substring(World.Model, 0, 9) == "maps/mcj_")
        {
            MonsterStart(self, true, Monsters.MCGuardian);
            return;
        }
        MonsterStart(self, true, Monsters.Rotfish);
    }

    internal static void SpawnMonsterFrogman(Ent self) { self.Spawnflags |= 2; MonsterStart(self, true, Monsters.Rotfish); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if ((Random() <= 0.1f || (actor.Spawnflags & 2) != 0) && FileExists("progs/dopefish.mdl"))
        {
            SetModel(actor, "progs/dopefish.mdl");
            SetSize(actor, self.Mins, self.Maxs);
        }
        else if (IsQBJMap())
        {
            SetModel(actor, "progs/fish_qbj.mdl");
            SetSize(actor, self.Mins, self.Maxs);
        }
        actor.Health = 25;
        actor.Gibhealth = -20;
        actor.ThStand = FStand1;
        actor.ThWalk = FWalk1;
        actor.ThRun = FRun1;
        actor.ThDie = FishDie;
        actor.ThPain = FishPain;
        actor.ThMelee = FAttack1;
        return true;
    }
}
