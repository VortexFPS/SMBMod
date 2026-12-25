#nullable disable warnings
// Converted from common/monsters/monster/phantom_swordsman.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class PhantomSwordsmanScript
{
    internal const int AnimSwordStand1 = 0;
    internal const int AnimSwordRunb1 = 1;
    internal const int AnimSwordAttackb1 = 9;
    internal const int AnimSwordDeath1 = 19;
    internal const int AnimSwordDeathb1 = 29;

    internal static void SwordStand1(Ent self) { SetAnim(self, AnimSwordStand1, SwordStand1); AiStand(self); }
    internal static void SwordRun8(Ent self) { SetAnimofs(self, AnimSwordRunb1, 8, SwordRun1); AiRun(self, 14); }
    internal static void SwordRun7(Ent self) { SetAnimofs(self, AnimSwordRunb1, 7, SwordRun8); AiRun(self, 14); }
    internal static void SwordRun6(Ent self) { SetAnimofs(self, AnimSwordRunb1, 6, SwordRun7); AiRun(self, 14); }
    internal static void SwordRun5(Ent self) { SetAnimofs(self, AnimSwordRunb1, 5, SwordRun6); AiRun(self, 14); }
    internal static void SwordRun4(Ent self) { SetAnimofs(self, AnimSwordRunb1, 4, SwordRun5); AiRun(self, 14); }
    internal static void SwordRun3(Ent self) { SetAnimofs(self, AnimSwordRunb1, 3, SwordRun4); AiRun(self, 14); }
    internal static void SwordRun2(Ent self) { SetAnimofs(self, AnimSwordRunb1, 2, SwordRun3); AiRun(self, 14); }
    internal static void SwordRun1(Ent self) { SetAnimofs(self, AnimSwordRunb1, 1, SwordRun2); self.Effects = EfDimlight; AiRun(self, 14); }
    internal static void SwordAtk10(Ent self) { SetAnimofs(self, AnimSwordAttackb1, 10, SwordRun1); AiCharge(self, 14); }
    internal static void SwordAtk9(Ent self) { SetAnimofs(self, AnimSwordAttackb1, 9, SwordAtk10); AiCharge(self, 14); }
    internal static void SwordAtk8(Ent self) { SetAnimofs(self, AnimSwordAttackb1, 8, SwordAtk9); AiCharge(self, 14); }
    internal static void SwordAtk7(Ent self) { SetAnimofs(self, AnimSwordAttackb1, 7, SwordAtk8); AiMelee(self, DeathType.Sword, 60, true); }
    internal static void SwordAtk6(Ent self) { SetAnimofs(self, AnimSwordAttackb1, 6, SwordAtk7); AiMelee(self, DeathType.Sword, 60, true); }
    internal static void SwordAtk5(Ent self) { SetAnimofs(self, AnimSwordAttackb1, 5, SwordAtk6); AiMelee(self, DeathType.Sword, 60, true); }
    internal static void SwordAtk4(Ent self) { SetAnimofs(self, AnimSwordAttackb1, 4, SwordAtk5); AiCharge(self, 14); WParryTrigger(self, 0); }
    internal static void SwordAtk3(Ent self) { SetAnimofs(self, AnimSwordAttackb1, 3, SwordAtk4); AiCharge(self, 14); }
    internal static void SwordAtk2(Ent self) { SetAnimofs(self, AnimSwordAttackb1, 2, SwordAtk3); AiCharge(self, 14); }

    internal static void SwordAtk1(Ent self)
    {
        SetAnimofs(self, AnimSwordAttackb1, 1, SwordAtk2);
        PlaySound(self, 0, "knight/sword1.wav", 1, 1);
        AiCharge(self, 14);
    }

    internal static void SwordParry4(Ent self) { SetAnimofs(self, AnimSwordAttackb1, 4, SwordRun1); }
    internal static void SwordParry3(Ent self) { SetAnimofs(self, AnimSwordAttackb1, 5, SwordParry4); }
    internal static void SwordParry2(Ent self) { SetAnimofs(self, AnimSwordAttackb1, 6, SwordParry3); }
    internal static void SwordParry1(Ent self) { SetAnimofs(self, AnimSwordAttackb1, 7, SwordParry2); }
    internal static void SwordDie10(Ent self) { SetAnimofs(self, AnimSwordDeath1, 10, SwordDie10); CorpseThink(self); }
    internal static void SwordDie9(Ent self) { SetAnimofs(self, AnimSwordDeath1, 9, SwordDie10); }
    internal static void SwordDie8(Ent self) { SetAnimofs(self, AnimSwordDeath1, 8, SwordDie9); }
    internal static void SwordDie7(Ent self) { SetAnimofs(self, AnimSwordDeath1, 7, SwordDie8); PlaySound(self, 1, "player/axhit2.wav", 0.5f, AttnNorm); }
    internal static void SwordDie6(Ent self) { SetAnimofs(self, AnimSwordDeath1, 6, SwordDie7); }
    internal static void SwordDie5(Ent self) { SetAnimofs(self, AnimSwordDeath1, 5, SwordDie6); }
    internal static void SwordDie4(Ent self) { SetAnimofs(self, AnimSwordDeath1, 4, SwordDie5); }
    internal static void SwordDie3(Ent self) { SetAnimofs(self, AnimSwordDeath1, 3, SwordDie4); }
    internal static void SwordDie2(Ent self) { SetAnimofs(self, AnimSwordDeath1, 2, SwordDie3); }
    internal static void SwordDie1(Ent self) { SetAnimofs(self, AnimSwordDeath1, 1, SwordDie2); self.Solid = SolidNot; }
    internal static void SwordDieb11(Ent self) { SetAnimofs(self, AnimSwordDeathb1, 11, SwordDieb11); CorpseThink(self); }
    internal static void SwordDieb10(Ent self) { SetAnimofs(self, AnimSwordDeathb1, 10, SwordDieb11); }
    internal static void SwordDieb9(Ent self) { SetAnimofs(self, AnimSwordDeathb1, 9, SwordDieb10); }
    internal static void SwordDieb8(Ent self) { SetAnimofs(self, AnimSwordDeathb1, 8, SwordDieb9); }

    internal static void SwordDieb7(Ent self)
    {
        SetAnimofs(self, AnimSwordDeathb1, 7, SwordDieb8);
        PlaySound(self, 1, "player/axhit2.wav", 0.5f, AttnNorm);
    }

    internal static void SwordDieb6(Ent self) { SetAnimofs(self, AnimSwordDeathb1, 6, SwordDieb7); }
    internal static void SwordDieb5(Ent self) { SetAnimofs(self, AnimSwordDeathb1, 5, SwordDieb6); }
    internal static void SwordDieb4(Ent self) { SetAnimofs(self, AnimSwordDeathb1, 4, SwordDieb5); }
    internal static void SwordDieb3(Ent self) { SetAnimofs(self, AnimSwordDeathb1, 3, SwordDieb4); }
    internal static void SwordDieb2(Ent self) { SetAnimofs(self, AnimSwordDeathb1, 2, SwordDieb3); }
    internal static void SwordDieb1(Ent self) { SetAnimofs(self, AnimSwordDeathb1, 1, SwordDieb2); self.Solid = SolidNot; }

    internal static void SwordDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        self.Effects = 0;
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
            SwordDie1(self);
        else
            SwordDieb1(self);
    }

    internal static void SwordPause(Ent self) { self.ThRun = SwordRun1; SetThink(self, SwordRun1); self.Nextthink = Time + self.Delay; self.Delay = 0; }

    internal static void SwordPainParry(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (deathtype != DeathType.Generic)
            return;
        if (Time < self.PainFinished)
            return;
        self.PainFinished = Time;
        SwordParry1(self);
    }

    internal static void SwordPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (Time < self.PainFinished)
            return;
        self.PainFinished = Time;
        self.ThRun = SwordRun1;
        SetThink(self, SwordRun1);
        self.Nextthink = Time + 0.1f;
        self.Delay = 0;
        self.ThPain = SwordPainParry;
    }

    internal static void SpawnMonsterSword(Ent self) { MonsterStart(self, true, Monsters.PhantomSwordsman); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (actor.Delay == 0)
            actor.Delay = 10;
        actor.Health = 150;
        actor.ThStand = SwordStand1;
        actor.ThWalk = SwordStand1;
        actor.ThRun = SwordPause;
        actor.ThMelee = SwordAtk1;
        actor.ThDie = SwordDie;
        actor.ThPain = SwordPain;
        return true;
    }

    internal static void StarFire(QuakeMonsterScript? self, Ent actor, EntitySlot weaponentity)
    {
        QuakeMonsterScript? mon = Monsters.Knight;
        if (mon.StarFire is not null)
            mon.StarFire?.Invoke(mon, actor, weaponentity);
    }
}
