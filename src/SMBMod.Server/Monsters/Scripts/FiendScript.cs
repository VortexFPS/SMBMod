#nullable disable warnings
// Converted from common/monsters/monster/fiend.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class FiendScript
{
    internal const int AnimDemonStand = 0;
    internal const int AnimDemonWalk = 13;
    internal const int AnimDemonRun = 21;
    internal const int AnimDemonLeap = 27;
    internal const int AnimDemonPain = 39;
    internal const int AnimDemonDeath = 45;
    internal const int AnimDemonAttacka = 54;

    internal static void Demon1Stand1(Ent self)
    {
        self.Walkframe += 1;
        if (self.Walkframe >= 12)
            self.Walkframe = 0;
        SetAnim(self, AnimDemonStand + self.Walkframe, Demon1Stand1);
        AiStand(self);
    }

    internal static void Demon1Walk8(Ent self) { SetAnimofs(self, AnimDemonWalk, 8, Demon1Walk1); AiWalk(self, 10); }
    internal static void Demon1Walk7(Ent self) { SetAnimofs(self, AnimDemonWalk, 7, Demon1Walk8); AiWalk(self, 10); }
    internal static void Demon1Walk6(Ent self) { SetAnimofs(self, AnimDemonWalk, 6, Demon1Walk7); AiWalk(self, 6); }
    internal static void Demon1Walk5(Ent self) { SetAnimofs(self, AnimDemonWalk, 5, Demon1Walk6); AiWalk(self, 4); MonsterFootstep(self, false); }
    internal static void Demon1Walk4(Ent self) { SetAnimofs(self, AnimDemonWalk, 4, Demon1Walk5); AiWalk(self, 7); }
    internal static void Demon1Walk3(Ent self) { SetAnimofs(self, AnimDemonWalk, 3, Demon1Walk4); AiWalk(self, 6); }
    internal static void Demon1Walk2(Ent self) { SetAnimofs(self, AnimDemonWalk, 2, Demon1Walk3); AiWalk(self, 6); }

    internal static void Demon1Walk1(Ent self)
    {
        SetAnimofs(self, AnimDemonWalk, 1, Demon1Walk2);
        if (Random() < 0.2f)
        {
            if (Season == SeasonXmas)
                PlaySound(self, ChVoice, "demon_xmas/idle1.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "demon/idle1.wav", 1, AttnIdle);
        }
        AiWalk(self, 8);
        MonsterFootstep(self, false);
    }

    internal static void Demon1Run6(Ent self) { SetAnimofs(self, AnimDemonRun, 6, Demon1Run1); AiRun(self, 36); }
    internal static void Demon1Run5(Ent self) { SetAnimofs(self, AnimDemonRun, 5, Demon1Run6); AiRun(self, 15); MonsterFootstep(self, false); }
    internal static void Demon1Run4(Ent self) { SetAnimofs(self, AnimDemonRun, 4, Demon1Run5); AiRun(self, 20); }
    internal static void Demon1Run3(Ent self) { SetAnimofs(self, AnimDemonRun, 3, Demon1Run4); AiRun(self, 36); }
    internal static void Demon1Run2(Ent self) { SetAnimofs(self, AnimDemonRun, 2, Demon1Run3); AiRun(self, 15); MonsterFootstep(self, false); }

    internal static void Demon1Run1(Ent self)
    {
        SetAnimofs(self, AnimDemonRun, 1, Demon1Run2);
        if (Random() < 0.2f)
        {
            if (Season == SeasonXmas)
                PlaySound(self, ChVoice, "demon_xmas/idle1.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "demon/idle1.wav", 1, AttnIdle);
        }
        AiRun(self, 20);
    }

    internal static void Demon1Jump12(Ent self) { SetAnimofs(self, AnimDemonLeap, 12, Demon1Run1); }
    internal static void Demon1Jump11(Ent self) { SetAnimofs(self, AnimDemonLeap, 11, Demon1Jump12); MonsterFootstep(self, false); }

    internal static void Demon1Jump10(Ent self)
    {
        SetAnimofs(self, AnimDemonLeap, 10, Demon1Jump1);
        if (self.Exptime != 0)
            return;
        if (IsOnGround(self))
        {
            SetTouch(self, null);
            SetThink(self, Demon1Jump11);
            return;
        }
        SetThink(self, Demon1Jump10);
    }

    internal static void Demon1Jump9(Ent self) { SetAnimofs(self, AnimDemonLeap, 9, Demon1Jump10); }
    internal static void Demon1Jump8(Ent self) { SetAnimofs(self, AnimDemonLeap, 8, Demon1Jump9); }
    internal static void Demon1Jump7(Ent self) { SetAnimofs(self, AnimDemonLeap, 7, Demon1Jump8); }
    internal static void Demon1Jump6(Ent self) { SetAnimofs(self, AnimDemonLeap, 6, Demon1Jump7); }
    internal static void Demon1Jump5(Ent self) { SetAnimofs(self, AnimDemonLeap, 5, Demon1Jump6); }

    internal static void Demon1Jump4(Ent self)
    {
        SetAnimofs(self, AnimDemonLeap, 4, Demon1Jump5);
        if (self.Health <= 0)
        {
            SetTouch(self, null);
            SetThink(self, Demon1Die1);
            return;
        }
        AiFace(self);
        SetTouch(self, DemonJumpTouch);
        self.Origin = self.Origin with { Z = self.Origin.Z + 1 };
        FixedMakeVectors(self.Angles);
        self.Velocity = v_forward * 600 + V(0, 0, 250);
        UnsetOnGround(self);
    }

    internal static void Demon1Jump3(Ent self) { SetAnimofs(self, AnimDemonLeap, 3, Demon1Jump4); AiFace(self); }
    internal static void Demon1Jump2(Ent self) { SetAnimofs(self, AnimDemonLeap, 2, Demon1Jump3); AiFace(self); }
    internal static void Demon1Jump1(Ent self) { SetAnimofs(self, AnimDemonLeap, 1, Demon1Jump2); AiFace(self); }
    internal static void Demon1Atta15(Ent self) { SetAnimofs(self, AnimDemonAttacka, 15, Demon1Run1); AiCharge(self, 4); }
    internal static void Demon1Atta14(Ent self) { SetAnimofs(self, AnimDemonAttacka, 14, Demon1Atta15); AiCharge(self, 4); }
    internal static void Demon1Atta13(Ent self) { SetAnimofs(self, AnimDemonAttacka, 13, Demon1Atta14); AiCharge(self, 8); }
    internal static void Demon1Atta12(Ent self) { SetAnimofs(self, AnimDemonAttacka, 12, Demon1Atta13); AiCharge(self, 5); }
    internal static void Demon1Atta11(Ent self) { SetAnimofs(self, AnimDemonAttacka, 11, Demon1Atta12); DemonMelee(self, -200); }
    internal static void Demon1Atta10(Ent self) { SetAnimofs(self, AnimDemonAttacka, 10, Demon1Atta11); AiCharge(self, 2); MonsterFootstep(self, false); }
    internal static void Demon1Atta9(Ent self) { SetAnimofs(self, AnimDemonAttacka, 9, Demon1Atta10); AiCharge(self, 4); }
    internal static void Demon1Atta8(Ent self) { SetAnimofs(self, AnimDemonAttacka, 8, Demon1Atta9); AiCharge(self, 8); }
    internal static void Demon1Atta7(Ent self) { SetAnimofs(self, AnimDemonAttacka, 7, Demon1Atta8); AiCharge(self, 6); }
    internal static void Demon1Atta6(Ent self) { SetAnimofs(self, AnimDemonAttacka, 6, Demon1Atta7); AiCharge(self, 1); }
    internal static void Demon1Atta5(Ent self) { SetAnimofs(self, AnimDemonAttacka, 5, Demon1Atta6); AiCharge(self, 2); DemonMelee(self, 200); }
    internal static void Demon1Atta4(Ent self) { SetAnimofs(self, AnimDemonAttacka, 4, Demon1Atta5); AiCharge(self, 1); }
    internal static void Demon1Atta3(Ent self) { SetAnimofs(self, AnimDemonAttacka, 3, Demon1Atta4); AiCharge(self, 0); }
    internal static void Demon1Atta2(Ent self) { SetAnimofs(self, AnimDemonAttacka, 2, Demon1Atta3); AiCharge(self, 0); MonsterFootstep(self, false); }
    internal static void Demon1Atta1(Ent self) { SetAnimofs(self, AnimDemonAttacka, 1, Demon1Atta2); AiCharge(self, 4); }
    internal static void Demon1Pain1(Ent self) { MonsterAnimate(self, AnimDemonPain, 6, Demon1Pain1, Demon1Run1); }

    internal static void Demon1Pain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (GetTouch(self) == DemonJumpTouch)
            return;
        self.PainFinished = Time + 1;
        if (Season == SeasonXmas)
            PlaySound(self, ChVoice, "demon_xmas/dpain1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "demon/dpain1.wav", 1, AttnNorm);
        if (Random() * 200 > damage)
            return;
        Demon1Pain1(self);
    }

    internal static void Demon1Die1(Ent self) { MonsterAnimate(self, AnimDemonDeath, 9, Demon1Die1, CorpseThink); }

    internal static void DemonDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                if (Season == SeasonXmas)
                    ThrowGib(self, inflictor, "progs/h_demon_xmas.mdl", self.Health);
                else if (IsQBJMap())
                    ThrowGib(self, inflictor, "progs/gibs/gibhead_demon.mdl", self.Health);
                else
                    ThrowGib(self, inflictor, "progs/h_demon.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        self.Solid = SolidNot;
        if (Season == SeasonXmas)
            PlaySound(self, ChVoice, "demon_xmas/ddeath.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "demon/ddeath.wav", 1, AttnNorm);
        Demon1Die1(self);
    }

    internal static void DemonMeleeAttack(Ent self) { Demon1Atta1(self); }

    internal static bool CheckDemonMelee(Ent self)
    {
        if (self.EnemyRange == RangeMelee)
        {
            self.AttackState = AsMelee;
            return true;
        }
        return false;
    }

    internal static bool CheckDemonJump(Ent self)
    {
        if (self.Origin.Z + self.Mins.Z > self.Enemy.Origin.Z + self.Enemy.Mins.Z + 0.75f * self.Enemy.Size.Z)
            return false;
        if (self.Origin.Z + self.Maxs.Z < self.Enemy.Origin.Z + self.Enemy.Mins.Z + 0.25f * self.Enemy.Size.Z)
            return false;
        Vector3 dist = Vec2(self.Enemy.Origin - self.Origin);
        if (VLen(dist) < 100)
            return false;
        if (VLen(dist) > 200)
        {
            if (Random() < 0.9f)
                return false;
        }
        return true;
    }

    internal static bool DemonCheckAttack(Ent self)
    {
        if (CheckDemonMelee(self))
        {
            self.AttackState = AsMelee;
            return true;
        }
        if (CheckDemonJump(self))
        {
            self.AttackState = AsMissile;
            if (Season == SeasonXmas)
                PlaySound(self, ChVoice, "demon_xmas/djump.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "demon/djump.wav", 1, AttnNorm);
            return true;
        }
        return false;
    }

    internal static void DemonMelee(Ent self, float side)
    {
        AiFace(self);
        TWalkmove(self, self.IdealYaw, 12);
        if (VLen(self.Enemy.Origin - self.Origin) > 100)
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        if (Season == SeasonXmas)
            PlaySound(self, ChWeaponSingle, "demon_xmas/dhit2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChWeaponSingle, "demon/dhit2.wav", 1, AttnNorm);
        float ldmg = 10 + 5 * Random();
        TDamage(self.Enemy, self, self, ldmg, DeathType.Fiend);
        FixedMakeVectors(self.Angles);
        SpawnMeatSpray(self, self.Origin + v_forward * 16, side * v_right);
    }

    internal static void DemonJumpTouch(Ent self, Ent toucher)
    {
        if (self.Health <= 0 || (self.Takedamage == 0))
            return;
        AiJumpbreakable(self, toucher, 50);
        if (toucher.Takedamage != 0 && self.AttackFinished < Time)
        {
            if (VLen(self.Velocity) > 400)
            {
                float ldmg = 40 + 10 * Random();
                TDamage(toucher, self, self, ldmg, DeathType.Fiend);
                self.AttackFinished = Time + 0.5f;
            }
        }
        if (!TCheckbottom(self))
        {
            if (IsOnGround(self) && self.Exptime == 0)
            {
                SetTouch(self, null);
                SetThink(self, Demon1Jump1);
                self.Nextthink = Time + 0.1f;
            }
            return;
        }
    }

    internal static void SpawnMonsterDemon1(Ent self)
    {
        if (Substring(World.Model, 0, 9) == "maps/mcj_")
        {
            if (Random() < 0.5f)
                MonsterStart(self, true, Monsters.Vampire);
            else
                MonsterStart(self, true, Monsters.Creeper);
            return;
        }
        MonsterStart(self, true, Monsters.Fiend);
    }

    internal static void SpawnMonsterPinky(Ent self) { MonsterStart(self, true, Monsters.Fiend); }
    internal static void SpawnMonsterCyberdemon(Ent self) { MonsterStart(self, true, Monsters.Fiend); }
    internal static void SpawnMonsterFiend(Ent self) { MonsterStart(self, true, Monsters.Fiend); }
    internal static void SpawnMonsterSnapper(Ent self) { MonsterStart(self, true, Monsters.Fiend); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (Season == SeasonXmas)
        {
            SetModel(actor, "progs/demon_xmas.mdl");
            SetSize(actor, self.Mins, self.Maxs);
        }
        else
        {
            if (IsQBJMap())
            {
                SetModel(actor, "progs/demon_qbj.mdl");
                SetSize(actor, self.Mins, self.Maxs);
            }
        }
        actor.Health = 300;
        actor.Gibhealth = -80;
        actor.ThStand = Demon1Stand1;
        actor.ThWalk = Demon1Walk1;
        actor.ThRun = Demon1Run1;
        actor.ThDie = DemonDie;
        actor.ThMelee = DemonMeleeAttack;
        actor.ThMissile = Demon1Jump1;
        actor.ThPain = Demon1Pain;
        actor.Checkattack = DemonCheckAttack;
        actor.Steptype = FsTypeslow;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        if (Season == SeasonXmas)
            PlaySound(actor, ChVoice, "demon_xmas/sight2.wav", 1, AttnNorm);
        else
            PlaySound(actor, ChVoice, "demon/sight2.wav", 1, AttnNorm);
        return true;
    }
}
