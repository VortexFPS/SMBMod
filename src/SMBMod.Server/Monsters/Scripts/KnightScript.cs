#nullable disable warnings
// Converted from common/monsters/monster/knight.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class KnightScript
{
    internal const int AnimKnightStand = 0;
    internal const int AnimKnightRunb = 9;
    internal const int AnimKnightRunattack = 17;
    internal const int AnimKnightPain = 28;
    internal const int AnimKnightPainb = 31;
    internal const int AnimKnightAttackb = 42;
    internal const int AnimKnightWalk = 52;
    internal const int AnimKnightKneel = 66;
    internal const int AnimKnightStanding = 71;
    internal const int AnimKnightDeath = 75;
    internal const int AnimKnightDeathb = 85;
    internal const int MonKnightStatue = 1 << (1);

    internal static void KnIdleSound(Ent self)
    {
        if (Random() < 0.2f)
        {
            if ((self.Spawnflags & MonKnightStatue) != 0)
                PlaySound(self, ChVoice, "statue/idle.wav", 1, AttnIdle);
            else if (IsQBJMap())
            {
                float r = Random();
                if (r < 0.33f)
                    PlaySound(self, ChVoice, "knight/knight_idle_conditionreportblue.wav", 1, AttnIdle);
                else if (r < 0.66f)
                    PlaySound(self, ChVoice, "knight/knight_idle_confirmingposition.wav", 1, AttnIdle);
                else
                    PlaySound(self, ChVoice, "knight/knight_idle_yeahgoodhere.wav", 1, AttnIdle);
            }
            else
                PlaySound(self, ChVoice, "knight/idle.wav", 1, AttnIdle);
        }
    }

    internal static void KnAggroSound(Ent self)
    {
        if (Random() > 0.2f)
            return;
        if (IsQBJMap())
        {
            if (Random() > 0.5f)
                return;
            if (Random() > 0.5f)
                PlaySound(self, ChVoice, "knight/knight_aggro_dieasshole.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "knight/knight_aggro_standdown.wav", 1, AttnIdle);
            return;
        }
        PlaySound(self, ChVoice, "knight/idle.wav", 1, AttnIdle);
    }

    internal static void KnightStand1(Ent self)
    {
        SetThink(self, KnightStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 9)
            self.Walkframe = 0;
        self.Frame = AnimKnightStand + self.Walkframe;
        AiStand(self);
    }

    internal static void KnightWalk14(Ent self) { SetAnimofs(self, AnimKnightWalk, 14, KnightWalk1); AiWalk(self, 3); }
    internal static void KnightWalk13(Ent self) { SetAnimofs(self, AnimKnightWalk, 13, KnightWalk14); AiWalk(self, 4); }
    internal static void KnightWalk12(Ent self) { SetAnimofs(self, AnimKnightWalk, 12, KnightWalk13); AiWalk(self, 3); }
    internal static void KnightWalk11(Ent self) { SetAnimofs(self, AnimKnightWalk, 11, KnightWalk12); AiWalk(self, 2); }
    internal static void KnightWalk10(Ent self) { SetAnimofs(self, AnimKnightWalk, 10, KnightWalk11); AiWalk(self, 3); }
    internal static void KnightWalk9(Ent self) { SetAnimofs(self, AnimKnightWalk, 9, KnightWalk10); AiWalk(self, 3); }
    internal static void KnightWalk8(Ent self) { SetAnimofs(self, AnimKnightWalk, 8, KnightWalk9); AiWalk(self, 4); MonsterFootstep(self, false); }
    internal static void KnightWalk7(Ent self) { SetAnimofs(self, AnimKnightWalk, 7, KnightWalk8); AiWalk(self, 3); }
    internal static void KnightWalk6(Ent self) { SetAnimofs(self, AnimKnightWalk, 6, KnightWalk7); AiWalk(self, 3); }
    internal static void KnightWalk5(Ent self) { SetAnimofs(self, AnimKnightWalk, 5, KnightWalk6); AiWalk(self, 3); }
    internal static void KnightWalk4(Ent self) { SetAnimofs(self, AnimKnightWalk, 4, KnightWalk5); AiWalk(self, 4); }
    internal static void KnightWalk3(Ent self) { SetAnimofs(self, AnimKnightWalk, 3, KnightWalk4); AiWalk(self, 3); }

    internal static void KnightWalk1(Ent self)
    {
        SetAnimofs(self, AnimKnightWalk, 2, KnightWalk3);
        KnIdleSound(self);
        AiWalk(self, 2);
        MonsterFootstep(self, false);
    }

    internal static void KnightRun8(Ent self) { SetAnimofs(self, AnimKnightRunb, 8, KnightRun1); AiRun(self, 6); }
    internal static void KnightRun7(Ent self) { SetAnimofs(self, AnimKnightRunb, 7, KnightRun8); AiRun(self, 14); }
    internal static void KnightRun6(Ent self) { SetAnimofs(self, AnimKnightRunb, 6, KnightRun7); AiRun(self, 20); MonsterFootstep(self, false); }
    internal static void KnightRun5(Ent self) { SetAnimofs(self, AnimKnightRunb, 5, KnightRun6); AiRun(self, 16); }
    internal static void KnightRun4(Ent self) { SetAnimofs(self, AnimKnightRunb, 4, KnightRun5); AiRun(self, 7); }
    internal static void KnightRun3(Ent self) { SetAnimofs(self, AnimKnightRunb, 3, KnightRun4); AiRun(self, 13); }
    internal static void KnightRun2(Ent self) { SetAnimofs(self, AnimKnightRunb, 2, KnightRun3); AiRun(self, 20); MonsterFootstep(self, false); }
    internal static void KnightRun1(Ent self) { SetAnimofs(self, AnimKnightRunb, 1, KnightRun2); KnAggroSound(self); AiRun(self, 16); }
    internal static void KnightRunatk11(Ent self) { SetAnimofs(self, AnimKnightRunattack, 11, KnightRun1); AiCharge(self, 10); }

    internal static void KnightRunatk10(Ent self)
    {
        SetAnimofs(self, AnimKnightRunattack, 10, KnightRunatk11);
        AiChargeSide(self);
        MonsterFootstep(self, false);
    }

    internal static void KnightRunatk9(Ent self)
    {
        SetAnimofs(self, AnimKnightRunattack, 9, KnightRunatk10);
        AiMeleeSide(self, DeathType.Knight, 60, true);
    }

    internal static void KnightRunatk8(Ent self)
    {
        SetAnimofs(self, AnimKnightRunattack, 8, KnightRunatk9);
        AiMeleeSide(self, DeathType.Knight, 60, true);
    }

    internal static void KnightRunatk7(Ent self)
    {
        SetAnimofs(self, AnimKnightRunattack, 7, KnightRunatk8);
        AiMeleeSide(self, DeathType.Knight, 60, true);
    }

    internal static void KnightRunatk6(Ent self)
    {
        SetAnimofs(self, AnimKnightRunattack, 6, KnightRunatk7);
        AiMeleeSide(self, DeathType.Knight, 60, true);
        MonsterFootstep(self, false);
    }

    internal static void KnightRunatk5(Ent self)
    {
        SetAnimofs(self, AnimKnightRunattack, 5, KnightRunatk6);
        AiMeleeSide(self, DeathType.Knight, 60, true);
    }

    internal static void KnightRunatk4(Ent self) { SetAnimofs(self, AnimKnightRunattack, 4, KnightRunatk5); AiChargeSide(self); WParryTrigger(self, 0); }
    internal static void KnightRunatk3(Ent self) { SetAnimofs(self, AnimKnightRunattack, 3, KnightRunatk4); AiChargeSide(self); }
    internal static void KnightRunatk2(Ent self) { SetAnimofs(self, AnimKnightRunattack, 2, KnightRunatk3); AiChargeSide(self); }

    internal static void KnightRunatk1(Ent self)
    {
        SetAnimofs(self, AnimKnightRunattack, 1, KnightRunatk2);
        if (Random() > 0.5f)
            PlaySound(self, ChWeaponSingle, "knight/sword2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChWeaponSingle, "knight/sword1.wav", 1, AttnNorm);
        AiCharge(self, 20);
    }

    internal static void KnightAtk10(Ent self) { SetAnimofs(self, AnimKnightAttackb, 10, KnightRun1); AiCharge(self, 5); }
    internal static void KnightAtk9(Ent self) { SetAnimofs(self, AnimKnightAttackb, 9, KnightAtk10); AiCharge(self, 1); }

    internal static void KnightAtk8(Ent self)
    {
        SetAnimofs(self, AnimKnightAttackb, 8, KnightAtk9);
        AiCharge(self, 3);
        AiMelee(self, DeathType.Knight, 60, true);
    }

    internal static void KnightAtk7(Ent self)
    {
        SetAnimofs(self, AnimKnightAttackb, 7, KnightAtk8);
        AiCharge(self, 1);
        AiMelee(self, DeathType.Knight, 60, true);
    }

    internal static void KnightAtk6(Ent self)
    {
        SetAnimofs(self, AnimKnightAttackb, 6, KnightAtk7);
        AiCharge(self, 4);
        AiMelee(self, DeathType.Knight, 60, true);
    }

    internal static void KnightAtk5(Ent self)
    {
        SetAnimofs(self, AnimKnightAttackb, 5, KnightAtk6);
        AiCharge(self, 3);
        WParryTrigger(self, 0);
        MonsterFootstep(self, false);
    }

    internal static void KnightAtk4(Ent self) { SetAnimofs(self, AnimKnightAttackb, 4, KnightAtk5); AiCharge(self, 0); }
    internal static void KnightAtk3(Ent self) { SetAnimofs(self, AnimKnightAttackb, 3, KnightAtk4); AiCharge(self, 4); }
    internal static void KnightAtk2(Ent self) { SetAnimofs(self, AnimKnightAttackb, 2, KnightAtk3); AiCharge(self, 7); }

    internal static void KnightAtk1(Ent self)
    {
        SetAnimofs(self, AnimKnightAttackb, 1, KnightAtk2);
        PlaySound(self, ChWeaponSingle, "knight/sword1.wav", 1, AttnNorm);
        AiCharge(self, 0);
    }

    internal static void KnightAttack(Ent self)
    {
        if (VLen((self.Enemy.Origin + self.Enemy.ViewOfs) - (self.Origin + self.ViewOfs)) < 80)
            KnightAtk1(self);
        else
            KnightRunatk1(self);
    }

    internal static void KnightPain3(Ent self) { SetAnimofs(self, AnimKnightPain, 3, KnightRun1); }
    internal static void KnightPain2(Ent self) { SetAnimofs(self, AnimKnightPain, 2, KnightPain3); }
    internal static void KnightPain1(Ent self) { SetAnimofs(self, AnimKnightPain, 1, KnightPain2); }
    internal static void KnightPainb11(Ent self) { SetAnimofs(self, AnimKnightPainb, 11, KnightRun1); }
    internal static void KnightPainb10(Ent self) { SetAnimofs(self, AnimKnightPainb, 10, KnightPainb11); AiPainforward(self, 0); }
    internal static void KnightPainb9(Ent self) { SetAnimofs(self, AnimKnightPainb, 9, KnightPainb10); AiPainforward(self, 5); }

    internal static void KnightPainb8(Ent self)
    {
        SetAnimofs(self, AnimKnightPainb, 8, KnightPainb9);
        AiPainforward(self, 5);
        MonsterFootstep(self, false);
    }

    internal static void KnightPainb7(Ent self) { SetAnimofs(self, AnimKnightPainb, 7, KnightPainb8); AiPainforward(self, 2); }
    internal static void KnightPainb6(Ent self) { SetAnimofs(self, AnimKnightPainb, 6, KnightPainb7); AiPainforward(self, 4); }
    internal static void KnightPainb5(Ent self) { SetAnimofs(self, AnimKnightPainb, 5, KnightPainb6); AiPainforward(self, 2); }
    internal static void KnightPainb4(Ent self) { SetAnimofs(self, AnimKnightPainb, 4, KnightPainb5); MonsterFootstep(self, false); }
    internal static void KnightPainb3(Ent self) { SetAnimofs(self, AnimKnightPainb, 3, KnightPainb4); }
    internal static void KnightPainb2(Ent self) { SetAnimofs(self, AnimKnightPainb, 2, KnightPainb3); AiPainforward(self, 3); }
    internal static void KnightPainb1(Ent self) { SetAnimofs(self, AnimKnightPainb, 1, KnightPainb2); AiPainforward(self, 0); }

    internal static void KnightPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        float r = Random();
        if ((self.Spawnflags & MonKnightStatue) != 0)
            PlaySound(self, ChVoice, "statue/pain.wav", 1, AttnNorm);
        else if (IsQBJMap())
        {
            float r2 = Random();
            if (r2 < 0.33f)
                PlaySound(self, ChVoice, "knight/knight_pain_1.wav", 1, AttnNorm);
            else if (r2 < 0.66f)
                PlaySound(self, ChVoice, "knight/knight_pain_2.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "knight/knight_pain_3.wav", 1, AttnNorm);
        }
        else
            PlaySound(self, ChVoice, "knight/khurt.wav", 1, AttnNorm);
        if (r < 0.85f)
        {
            self.PainFinished = Time + 1;
            SetThink(self, KnightPain1);
            self.Nextthink = Time;
        }
        else
        {
            self.PainFinished = Time + 1;
            SetThink(self, KnightPainb1);
            self.Nextthink = Time;
        }
    }

    internal static void KnightBowend(Ent self) { SubSetFade(self, Time, 0.25f); }
    internal static void KnightBow5(Ent self) { SetAnimofs(self, AnimKnightKneel, 5, KnightBowend); }
    internal static void KnightBow4(Ent self) { SetAnimofs(self, AnimKnightKneel, 4, KnightBow5); }
    internal static void KnightBow3(Ent self) { SetAnimofs(self, AnimKnightKneel, 3, KnightBow4); }
    internal static void KnightBow2(Ent self) { SetAnimofs(self, AnimKnightKneel, 2, KnightBow3); }
    internal static void KnightBow1(Ent self) { SetAnimofs(self, AnimKnightKneel, 1, KnightBow2); self.Solid = SolidNot; }
    internal static void KnightDie10(Ent self) { SetAnimofs(self, AnimKnightDeath, 10, KnightDie10); CorpseThink(self); }
    internal static void KnightDie9(Ent self) { SetAnimofs(self, AnimKnightDeath, 9, KnightDie10); }
    internal static void KnightDie8(Ent self) { SetAnimofs(self, AnimKnightDeath, 8, KnightDie9); }
    internal static void KnightDie7(Ent self) { SetAnimofs(self, AnimKnightDeath, 7, KnightDie8); }
    internal static void KnightDie6(Ent self) { SetAnimofs(self, AnimKnightDeath, 6, KnightDie7); }
    internal static void KnightDie5(Ent self) { SetAnimofs(self, AnimKnightDeath, 5, KnightDie6); }
    internal static void KnightDie4(Ent self) { SetAnimofs(self, AnimKnightDeath, 4, KnightDie5); }
    internal static void KnightDie3(Ent self) { SetAnimofs(self, AnimKnightDeath, 3, KnightDie4); }
    internal static void KnightDie2(Ent self) { SetAnimofs(self, AnimKnightDeath, 2, KnightDie3); }
    internal static void KnightDie1(Ent self) { SetAnimofs(self, AnimKnightDeath, 1, KnightDie2); self.Solid = SolidNot; }
    internal static void KnightDieb11(Ent self) { SetAnimofs(self, AnimKnightDeathb, 11, KnightDieb11); CorpseThink(self); }
    internal static void KnightDieb10(Ent self) { SetAnimofs(self, AnimKnightDeathb, 10, KnightDieb11); }
    internal static void KnightDieb9(Ent self) { SetAnimofs(self, AnimKnightDeathb, 9, KnightDieb10); }
    internal static void KnightDieb8(Ent self) { SetAnimofs(self, AnimKnightDeathb, 8, KnightDieb9); }
    internal static void KnightDieb7(Ent self) { SetAnimofs(self, AnimKnightDeathb, 7, KnightDieb8); }
    internal static void KnightDieb6(Ent self) { SetAnimofs(self, AnimKnightDeathb, 6, KnightDieb7); }
    internal static void KnightDieb5(Ent self) { SetAnimofs(self, AnimKnightDeathb, 5, KnightDieb6); }
    internal static void KnightDieb4(Ent self) { SetAnimofs(self, AnimKnightDeathb, 4, KnightDieb5); }
    internal static void KnightDieb3(Ent self) { SetAnimofs(self, AnimKnightDeathb, 3, KnightDieb4); }
    internal static void KnightDieb2(Ent self) { SetAnimofs(self, AnimKnightDeathb, 2, KnightDieb3); }
    internal static void KnightDieb1(Ent self) { SetAnimofs(self, AnimKnightDeathb, 1, KnightDieb2); self.Solid = SolidNot; }

    internal static void KnightDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                if ((self.Spawnflags & MonKnightStatue) == 0 && IsQBJMap())
                    ThrowGib(self, inflictor, "progs/gibs/gibhead_knight.mdl", self.Health);
                else
                    ThrowGib(self, inflictor, "progs/h_knight.mdl", self.Health);
                if ((self.Spawnflags & MonKnightStatue) != 0)
                {
                    ThrowGib(self, inflictor, "progs/statgib1.mdl", self.Health);
                    ThrowGib(self, inflictor, "progs/statgib2.mdl", self.Health);
                    ThrowGib(self, inflictor, "progs/statgib3.mdl", self.Health);
                }
                else
                {
                    ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                    ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                    ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                }
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        if ((self.Spawnflags & MonKnightStatue) != 0)
            PlaySound(self, ChVoice, "statue/death.wav", 1, AttnNorm);
        else if (IsQBJMap())
        {
            if (Random() > 0.5f)
                PlaySound(self, ChVoice, "knight/knight_death_1.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "knight/knight_death_2.wav", 1, AttnNorm);
        }
        else
            PlaySound(self, ChVoice, "knight/kdeath.wav", 1, AttnNorm);
        if (Skill >= 2 && GameType != GametypeTd)
        {
            MinionSpawn(self, self.Origin, SpawnEntity("monster"), Monsters.PhantomSwordsman);
            KnightBow1(self);
        }
        else if (Random() < 0.5f)
            KnightDie1(self);
        else
            KnightDieb1(self);
    }

    internal static void KnightPause(Ent self, Ent actor, Ent trigger)
    {
        PlaySound(self, ChVoice, "statue/see.wav", 1, AttnNorm);
        self.Takedamage = DamageAim;
        self.ThStand = KnightStand1;
        self.ThWalk = KnightWalk1;
        self.ThRun = KnightRun1;
        self.ThMelee = KnightAtk1;
        self.ThPain = KnightPain;
        self.ThDie = KnightDie;
        self.Use = MonsterUse;
        SetThink(self, KnightRun1);
        self.Enemy = actor;
        self.Nextthink = Time + 0.1f;
        SetThink(self, FoundTarget);
        self.Delay = 0;
    }

    internal static void KnightPause1(Ent self)
    {
        self.Takedamage = DamageNo;
        self.Use = KnightPause;
        SetThink(self, KnightPause1);
        self.Nextthink = Time + 0.1f;
    }

    internal static void SpawnMonsterKnight(Ent self)
    {
        if (Substring(World.Model, 0, 9) == "maps/mcj_")
        {
            if (Random() < 0.33f)
                MonsterStart(self, true, Monsters.WitherSkeleton);
            else
                MonsterStart(self, true, Monsters.MCZombie);
            return;
        }
        MonsterStart(self, true, Monsters.Knight);
    }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if ((actor.Spawnflags & MonKnightStatue) != 0 && !IsRogueMap())
        {
            actor.Skin = 0;
            actor.Spawnflags &= ~MonKnightStatue;
        }
        if (!((actor.Spawnflags & MonKnightStatue) != 0))
        {
            if (IsQBJMap())
            {
                SetModel(actor, "progs/knight_qbj.mdl");
                SetSize(actor, self.Mins, self.Maxs);
            }
        }
        actor.Steptype = FsTypemedium;
        actor.Health = 75;
        actor.Gibhealth = -40;
        if ((actor.Spawnflags & 2) != 0)
        {
            if (actor.Frame == 0)
                actor.Frame = 44;
            actor.Skin = 1;
            actor.Takedamage = DamageNo;
            actor.ThStand = KnightPause1;
            actor.ThWalk = KnightPause1;
            actor.ThRun = KnightPause1;
            actor.Use = KnightPause;
            actor.Steptype = FsTypeheavy;
        }
        else
        {
            actor.ThStand = KnightStand1;
            actor.ThWalk = KnightWalk1;
            actor.ThRun = KnightRun1;
            actor.ThMelee = KnightAttack;
            actor.ThPain = KnightPain;
            actor.ThDie = KnightDie;
        }
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        if ((actor.Spawnflags & 2) != 0 && actor.Takedamage == DamageNo)
        {
            actor.Enemy = World;
            return false;
        }
        if (actor.Skin == 0)
        {
            if (IsQBJMap())
            {
                float r = Random();
                if (r < 0.33f)
                    PlaySound(actor, ChVoice, "knight/knight_sight_enemysighted.wav", 1, AttnNorm);
                else if (r < 0.66f)
                    PlaySound(actor, ChVoice, "knight/knight_sight_ivegother.wav", 1, AttnNorm);
                else
                    PlaySound(actor, ChVoice, "knight/knight_sight_youregoingdown.wav", 1, AttnNorm);
                return true;
            }
            PlaySound(actor, ChVoice, "knight/ksight.wav", 1, AttnNorm);
        }
        return true;
    }

    internal static void StarKnightSlamTrace(Ent actor, EntitySlot weaponentity)
    {
        Vector3 padding = V(8, 8, 8);
        TraceBox(actor.Origin, actor.Mins - padding, actor.Maxs + padding, actor.Origin - (V(0, 0, 1) * (actor.Maxs.Z + 5)), MoveNormal, actor);
        if (!trace_ent || trace_ent.Takedamage == 0 || !DamageValidTarget(trace_ent, actor))
            return;
        trace_ent.Axhitme = true;
        actor.Velocity = actor.Velocity with { Z = 400 };
        actor.Oldvelocity.Z = actor.Velocity.Z;
        UnsetOnGround(actor);
        actor[weaponentity].StarKnightInair = false;
        actor.StatKirbyJumps = 0;
        actor[weaponentity].MFrame = 0;
        WReady(actor[weaponentity]);
        if (IsPlayer(actor))
            PlayerAxe1(actor);
        actor.WeaponAttackFinished = Time + 0.5f;
        float damage = 70;
        TDamage(trace_ent, actor, actor, damage, DeathType.Of(QuakeWeaponId.Star));
        PlaySound(actor, ChShots, "kirby/slam_hit.wav", 1, AttnNorm);
    }

    internal static void StarKnightSlamFrame(Ent self)
    {
        Ent actor = self.Owner;
        EntitySlot weaponentity = self.WeaponentityFld;
        if (IsOnGround(actor) || actor.Waterlevel > 1)
        {
            PlaySound(actor, ChShots, "kirby/slam_hit.wav", 1, AttnNorm);
            self.MFrame = 0;
            WReady(self);
            return;
        }
        if (IsPlayer(actor))
            PlayerShot1(actor);
        actor.WeaponAttackFinished = Time + 0.2f;
        WepSetAnim(self, 4, StarKnightSlamFrame);
        self.WeaponNextthink = Time;
        StarKnightSlamTrace(actor, weaponentity);
    }

    internal static void StarKnightSlam(Ent actor, EntitySlot weaponentity)
    {
        PlaySound(actor, ChWeaponSingle, "kirby/slam.wav", 1, AttnNorm);
        if (actor.Velocity.Z > -800)
            actor.Velocity = actor.Velocity with { Z = actor.Velocity.Z - 800 };
        StarKnightSlamFrame(actor[weaponentity]);
    }

    internal static void StarKnightUppercutTrace(Ent actor, EntitySlot weaponentity)
    {
        MakeVectors(actor.Angles);
        Vector3 org = actor.Origin + v_forward * 64;
        TraceBox(org, V(-32, -32, -32), V(32, 32, 32), org + (V(0, 0, 1) * (actor.Maxs.Z + 5)), MoveNormal, actor);
        if (!trace_ent || trace_ent.StarKnightSliced > Time || trace_ent.Takedamage == 0 || !DamageValidTarget(trace_ent, actor))
            return;
        trace_ent.Axhitme = true;
        trace_ent.StarKnightSliced = Time + 0.5f;
        float damage = 70;
        TDamage(trace_ent, actor, actor, damage, DeathType.Of(QuakeWeaponId.Star));
        PlaySound(trace_ent, ChShots, "kirby/slam_hit.wav", 1, AttnNorm);
    }

    internal static void StarKnightUppercutFrame(Ent self)
    {
        Ent actor = self.Owner;
        EntitySlot weaponentity = self.WeaponentityFld;
        if (IsOnGround(actor) || actor.Waterlevel > 1 || actor.Velocity.Z <= 0 || actor.StatKirbyState == KirbyFlying)
        {
            self.MFrame = 0;
            WReady(self);
            return;
        }
        if (IsPlayer(actor))
            PlayerShot1(actor);
        actor.WeaponAttackFinished = Time + 0.2f;
        WepSetAnim(self, 1, StarKnightUppercutFrame);
        self.WeaponNextthink = Time;
        StarKnightUppercutTrace(actor, weaponentity);
    }

    internal static void StarKnightUppercut(Ent actor, EntitySlot weaponentity)
    {
        PlaySound(actor, ChWeaponSingle, "kirby/slice_upper.wav", 1, AttnNorm);
        actor.Velocity = actor.Velocity with { Z = Max(actor.Velocity.Z + 600, 600) };
        UnsetOnGround(actor);
        actor[weaponentity].StarKnightInair = true;
        StarKnightUppercutFrame(actor[weaponentity]);
    }

    internal static void StarKnightSlicespamTrace(Ent self, EntitySlot weaponentity, Vector3 offset)
    {
        MakeVectors(self.VAngle);
        Vector3 source = WShotorg(self, weaponentity);
        float oldsolid = self.Dphitcontentsmask;
        self.Dphitcontentsmask = DpcontentsSolid | DpcontentsBody | DpcontentsCorpse;
        float arange = 64;
        TraceLine(source, source + v_forward * arange + v_right * offset.Y + v_up * offset.Z, 0, self);
        self.Dphitcontentsmask = (int)oldsolid;
        if (trace_fraction == 1f)
            return;
        Vector3 org = trace_endpos - v_forward * 4;
        if (trace_ent.Takedamage != 0)
        {
            {
                float r = Random();
                if (trace_ent.Monsterdef == Monsters.Juggernaut)
                    PlaySound(self, ChWeaponSingle, "monsters/juggers/jbent.wav", 1, AttnNorm);
                else if (trace_ent.Monsterdef is not null && (trace_ent.Monsterdef.Spawnflags & MonsterBit.Metal) != 0)
                {
                    if (r < 0.3f)
                        PlaySound(trace_ent, ChShots, "enviro/physics/axemet1.wav", 1, AttnNorm);
                    else if (r < 0.6f)
                        PlaySound(trace_ent, ChShots, "enviro/physics/axemet2.wav", 1, AttnNorm);
                    else
                        PlaySound(trace_ent, ChShots, "enviro/physics/axemet3.wav", 1, AttnNorm);
                }
                else if (IsPlayer(trace_ent) && trace_ent.Armorvalue > 0)
                {
                    if (r < 0.3f)
                        PlaySound(trace_ent, ChShots, "enviro/physics/axemet1.wav", 1, AttnNorm);
                    else if (r < 0.6f)
                        PlaySound(trace_ent, ChShots, "enviro/physics/axemet2.wav", 1, AttnNorm);
                    else
                        PlaySound(trace_ent, ChShots, "enviro/physics/axemet3.wav", 1, AttnNorm);
                }
                else if (r < 0.5f)
                {
                    PlaySound(trace_ent, ChShots, "enviro/physics/axecut1.wav", 1, AttnNorm);
                    SpawnBlood(org, Vector3.Zero, 20, trace_ent);
                    SpawnBlood(org, Vector3.Zero, 20, trace_ent);
                    SpawnBlood(org, Vector3.Zero, 20, trace_ent);
                }
                else
                {
                    PlaySound(trace_ent, ChShots, "enviro/physics/axecut2.wav", 1, AttnNorm);
                    SpawnBlood(org, Vector3.Zero, 20, trace_ent);
                }
            }
            trace_ent.Axhitme = true;
            TDamage(trace_ent, self, self, 40, DeathType.Of(QuakeWeaponId.Star));
        }
        else
        {
            PlaySound(self, ChShots, "player/axhit2.wav", 1, AttnNorm);
            TeGunshot(org);
        }
    }

    internal static void StarKnightSlicespamFrame(Ent self)
    {
        Ent actor = self.Owner;
        EntitySlot weaponentity = self.WeaponentityFld;
        if (self.MFrame >= 18)
        {
            self.MFrame = 0;
            WReady(self);
            return;
        }
        if (IsPlayer(actor))
            PlayerShot1(actor);
        self.MFrame += 1;
        WepSetAnim(self, self.MFrame, StarKnightSlicespamFrame);
        Vector3 offset = Vector3.Zero;
        switch (self.MFrame)
        {
            case 14:
                offset = V(0, 4, -8);
                break;
            case 15:
                offset = V(0, -4, 0);
                break;
            case 16:
                offset = V(0, 8, -6);
                break;
            case 17:
                offset = V(0, 0, 8);
                break;
            case 18:
                offset = V(0, -8, 6);
                break;
        }
        StarKnightSlicespamTrace(actor, weaponentity, offset);
    }

    internal static void StarKnightSlicespam(Ent actor, EntitySlot weaponentity)
    {
        PlaySound(actor, ChWeaponSingle, "kirby/slice_spam.wav", 1, AttnNorm);
        actor[weaponentity].MFrame = 13;
        StarKnightSlicespamFrame(actor[weaponentity]);
        actor[weaponentity].Count = 0;
        WeaponPrepareattack(QuakeWeaponId.Star, actor, weaponentity, 0.8f);
    }

    internal static void StarKnightSliceHit(Ent self, Ent hitent, Vector3 org, Vector3 dir)
    {
        if (hitent.Takedamage != 0)
        {
            hitent.Axhitme = true;
            SpawnBlood(org, dir, 40, hitent);
            TeGunshot(org);
            TDamage(hitent, self, self, 40, DeathType.Of(QuakeWeaponId.Star));
            if (hitent.Solid == SolidBsp || hitent.Movetype == MovetypePush || hitent.Movetype == MovetypeNone)
                PlaySound(self, ChShots, "player/axhit2.wav", 1, AttnNorm);
            else
            {
                if ((hitent.Monsterdef.Spawnflags & MonsterBit.Metal) != 0)
                {
                    TeGunshot(org);
                    float r = Random();
                    if (r < 0.3f)
                        PlaySound(hitent, ChShots, "enviro/physics/axemet1.wav", 1, AttnNorm);
                    else if (r < 0.6f)
                        PlaySound(hitent, ChShots, "enviro/physics/axemet2.wav", 1, AttnNorm);
                    else
                        PlaySound(hitent, ChShots, "enviro/physics/axemet3.wav", 1, AttnNorm);
                }
                else
                {
                    if (Random() < 0.5f)
                        PlaySound(hitent, ChShots, "enviro/physics/axecut1.wav", 1, AttnNorm);
                    else
                        PlaySound(hitent, ChShots, "enviro/physics/axecut2.wav", 1, AttnNorm);
                }
            }
        }
        else
        {
            PlaySound(self, ChShots, "player/axhit2.wav", 0.8f, AttnNorm);
            TeGunshot(org);
        }
    }

    internal static void StarKnightSliceTrace(Ent self, EntitySlot weaponentity, float direction)
    {
        Ent hitent1 = World;
        Ent hitent2 = World;
        Vector3 hitpos1 = Vector3.Zero;
        Vector3 hitpos2 = Vector3.Zero;
        float shortestHit1 = 1000;
        float shortestHit2 = 1000;
        float oldsolid = self.Dphitcontentsmask;
        self.Dphitcontentsmask = DpcontentsSolid | DpcontentsBody | DpcontentsCorpse;
        MakeVectors(self.VAngle);
        Vector3 source = self.Origin + self.ViewOfs - v_up * 0;
        TraceLine(source, source + v_forward * 60 - v_right * (40 * direction), 0, self);
        if (trace_fraction < 1)
        {
            shortestHit1 = VLen(trace_endpos - source);
            hitent1 = trace_ent;
            hitpos1 = trace_endpos;
        }
        TraceLine(source, source + v_forward * 72 - v_right * (20 * direction), 0, self);
        if (trace_fraction < 1)
        {
            if (trace_ent == hitent1 && VLen(trace_endpos - source) < shortestHit1)
            {
                shortestHit1 = VLen(trace_endpos - source);
                hitent1 = trace_ent;
                hitpos1 = trace_endpos;
            }
            if (trace_ent != hitent1 && VLen(trace_endpos - source) < shortestHit2)
            {
                shortestHit2 = VLen(trace_endpos - source);
                hitent2 = trace_ent;
                hitpos2 = trace_endpos;
            }
        }
        TraceLine(source, source + v_forward * 86, 0, self);
        if (trace_fraction < 1)
        {
            if (trace_ent == hitent1 && VLen(trace_endpos - source) < shortestHit1)
            {
                shortestHit1 = VLen(trace_endpos - source);
                hitent1 = trace_ent;
                hitpos1 = trace_endpos;
            }
            if (trace_ent != hitent1 && VLen(trace_endpos - source) < shortestHit2)
            {
                shortestHit2 = VLen(trace_endpos - source);
                hitent2 = trace_ent;
                hitpos2 = trace_endpos;
            }
        }
        TraceLine(source, source + v_forward * 72 + v_right * (20 * direction), 0, self);
        if (trace_fraction < 1)
        {
            if (trace_ent == hitent1 && VLen(trace_endpos - source) < shortestHit1)
            {
                shortestHit1 = VLen(trace_endpos - source);
                hitent1 = trace_ent;
                hitpos1 = trace_endpos;
            }
            if (trace_ent != hitent1 && VLen(trace_endpos - source) < shortestHit2)
            {
                shortestHit2 = VLen(trace_endpos - source);
                hitent2 = trace_ent;
                hitpos2 = trace_endpos;
            }
        }
        TraceLine(source, source + v_forward * 60 + v_right * (40 * direction), 0, self);
        if (trace_fraction < 1)
        {
            if (trace_ent == hitent1 && VLen(trace_endpos - source) < shortestHit1)
            {
                shortestHit1 = VLen(trace_endpos - source);
                hitent1 = trace_ent;
                hitpos1 = trace_endpos;
            }
            if (trace_ent != hitent1 && VLen(trace_endpos - source) < shortestHit2)
            {
                shortestHit2 = VLen(trace_endpos - source);
                hitent2 = trace_ent;
                hitpos2 = trace_endpos;
            }
        }
        self.Dphitcontentsmask = (int)oldsolid;
        if (shortestHit1 == 1000 && shortestHit2 == 1000)
            return;
        self.ShowHostile = Time + 1;
        Vector3 dir = v_right * 20 - v_up * 5;
        if (shortestHit1 < 1000)
            StarKnightSliceHit(self, hitent1, hitpos1 - v_forward * 4, dir);
        if (shortestHit2 < 1000 && hitent1 != hitent2)
            StarKnightSliceHit(self, hitent2, hitpos2 - v_forward * 4, dir);
    }

    internal static void StarKnightSliceFrame(Ent self)
    {
        Ent actor = self.Owner;
        EntitySlot weaponentity = self.WeaponentityFld;
        if (self.MFrame == 8)
            StarKnightSliceTrace(actor, weaponentity, 1);
        else if (self.MFrame == 11)
            StarKnightSliceTrace(actor, weaponentity, -1);
        if (self.MFrame == 9 || self.MFrame >= 13)
        {
            self.MFrame = 0;
            WReady(self);
            return;
        }
        self.MFrame += 1;
        WepSetAnim(self, self.MFrame, StarKnightSliceFrame);
    }

    internal static void StarKnightSlice(Ent actor, EntitySlot weaponentity)
    {
        PlaySound(actor, ChWeaponSingle, "kirby/slice.wav", 1, AttnNorm);
        actor[weaponentity].Count += 1;
        if (Mod(actor[weaponentity].Count, 2) != 0)
            actor[weaponentity].MFrame = 6;
        else
            actor[weaponentity].MFrame = 10;
        WepSetAnim(actor[weaponentity], actor[weaponentity].MFrame, StarKnightSliceFrame);
        if (IsPlayer(actor))
            PlayerShot1(actor);
        WeaponPrepareattack(QuakeWeaponId.Star, actor, weaponentity, 0.4f);
    }

    internal static void StarFire(QuakeMonsterScript? self, Ent actor, EntitySlot weaponentity)
    {
        if (actor.StatKirbyState == KirbyFlying)
            actor.StatKirbyState = KirbyNormal;
        bool swimming = (actor.Waterlevel > 1);
        if (!IsOnGround(actor) && !swimming && actor.VAngle.X >= 55 && actor.VAngle.X <= 110)
        {
            StarKnightSlam(actor, weaponentity);
            return;
        }
        if (!actor[weaponentity].StarKnightInair && !swimming && actor.VAngle.X <= -55 && actor.VAngle.X >= -110)
        {
            StarKnightUppercut(actor, weaponentity);
            return;
        }
        if (IsOnGround(actor) && !swimming && actor[weaponentity].Count >= 4)
        {
            StarKnightSlicespam(actor, weaponentity);
            return;
        }
        StarKnightSlice(actor, weaponentity);
    }
}
