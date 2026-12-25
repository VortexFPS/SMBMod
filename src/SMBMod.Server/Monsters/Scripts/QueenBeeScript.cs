#nullable disable warnings
// Converted from common/monsters/monster/queen_bee.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class QueenBeeScript
{
    internal static void QbAnim(Ent self, Action<Ent>? tnk)
    {
        self.Walkframe += 1;
        if (self.Walkframe > 1)
            self.Walkframe = 0;
        self.Frame = self.Walkframe;
        self.Nextthink = Time + 0.1f;
        SetThink(self, tnk);
    }

    internal static void QbMovetogoal(Ent self, float dist)
    {
        if (StatusActive(QuakeStatusEffectId.Slowness, self))
            dist *= 0.5f;
        if (StatusActive(QuakeStatusEffectId.JesterSpeed, self))
            dist *= 1.5f;
        self.EnemyRange = Range(self, self.Enemy);
        if (self.Enemy && self.EnemyRange == RangeMelee && GetTouch(self) is not null && AiCheckmelee(self, 100, 0))
            GetTouch(self)?.Invoke(self, self.Enemy);
        if (!TStepdirection(self, self.IdealYaw, dist))
        {
            SetTouch(self, null);
            SetThink(self, QbRun1);
        }
    }

    internal static void QbStand1(Ent self) { QbAnim(self, QbStand1); AiStand(self); }
    internal static void QbWalk6(Ent self) { QbAnim(self, QbWalk1); AiWalk(self, 3); }
    internal static void QbWalk5(Ent self) { QbAnim(self, QbWalk6); AiWalk(self, 3); }
    internal static void QbWalk4(Ent self) { QbAnim(self, QbWalk5); AiWalk(self, 4); }
    internal static void QbWalk3(Ent self) { QbAnim(self, QbWalk4); AiWalk(self, 3); }
    internal static void QbWalk2(Ent self) { QbAnim(self, QbWalk3); AiWalk(self, 2); }
    internal static void QbWalk1(Ent self) { QbAnim(self, QbWalk2); AiWalk(self, 3); }

    internal static void QueenBeeJumpTouch(Ent self, Ent toucher)
    {
        if (self.Health <= 0 || self.Takedamage == 0)
            return;
        if (toucher.Takedamage != 0)
        {
            float admg = 20;
            float ldmg = ((Random() + Random()) + Random()) * admg;
            TDamage(toucher, self, self, ldmg, DeathType.QueenBee);
            SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
            SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
            SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
            SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
            SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
            SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
        }
        SetTouch(self, null);
    }

    internal static void QbAtkc6(Ent self)
    {
        QbAnim(self, QbRun1);
        QbMovetogoal(self, 5);
        SetTouch(self, null);
        if (Random() < 0.5f)
            SetThink(self, QbAtkc1);
    }

    internal static void QbAtkc5(Ent self) { QbAnim(self, QbAtkc6); QbMovetogoal(self, 10); }
    internal static void QbAtkc4(Ent self) { QbAnim(self, QbAtkc5); QbMovetogoal(self, 10); }
    internal static void QbAtkc3(Ent self) { QbAnim(self, QbAtkc4); QbMovetogoal(self, 10); }
    internal static void QbAtkc2(Ent self) { QbAnim(self, QbAtkc3); QbMovetogoal(self, 10); }

    internal static void QbAtkc1(Ent self)
    {
        QbAnim(self, QbAtkc2);
        if (self.Health <= 0)
        {
            SetTouch(self, null);
            SetThink(self, GibQb);
            return;
        }
        if (Random() < 0.33f)
            PlaySound(self, ChVoice, "queen_bee/sight.wav", 1, AttnBoss);
        AiFace(self);
        SetTouch(self, QueenBeeJumpTouch);
        self.AttackFinished = Time + 2 + (Random() * 2);
    }

    internal static void QbAtkd15(Ent self) { QbAnim(self, QbRun1); QbMovetogoal(self, 30); SetTouch(self, null); }
    internal static void QbAtkd14(Ent self) { QbAnim(self, QbAtkd15); QbMovetogoal(self, 60); }
    internal static void QbAtkd13(Ent self) { QbAnim(self, QbAtkd14); QbMovetogoal(self, 60); }
    internal static void QbAtkd12(Ent self) { QbAnim(self, QbAtkd13); QbMovetogoal(self, 60); }
    internal static void QbAtkd11(Ent self) { QbAnim(self, QbAtkd12); QbMovetogoal(self, 60); }
    internal static void QbAtkd10(Ent self) { QbAnim(self, QbAtkd11); QbMovetogoal(self, 60); }
    internal static void QbAtkd9(Ent self) { QbAnim(self, QbAtkd10); QbMovetogoal(self, 60); }
    internal static void QbAtkd8(Ent self) { QbAnim(self, QbAtkd9); QbMovetogoal(self, 60); }
    internal static void QbAtkd7(Ent self) { QbAnim(self, QbAtkd8); QbMovetogoal(self, 60); }
    internal static void QbAtkd6(Ent self) { QbAnim(self, QbAtkd7); QbMovetogoal(self, 60); }
    internal static void QbAtkd5(Ent self) { QbAnim(self, QbAtkd6); }
    internal static void QbAtkd4(Ent self) { QbAnim(self, QbAtkd5); }
    internal static void QbAtkd3(Ent self) { QbAnim(self, QbAtkd4); }
    internal static void QbAtkd2(Ent self) { QbAnim(self, QbAtkd3); }

    internal static void QbAtkd1(Ent self)
    {
        QbAnim(self, QbAtkd2);
        if (self.Health <= 0)
        {
            SetTouch(self, null);
            SetThink(self, GibQb);
            return;
        }
        AiFace(self);
        SetTouch(self, QueenBeeJumpTouch);
        self.AttackFinished = Time + 2 + (Random() * 2);
    }

    internal static void QbRun6(Ent self) { QbAnim(self, QbRun1); AiRun(self, 20); }
    internal static void QbRun5(Ent self) { QbAnim(self, QbRun6); AiRun(self, 24); }
    internal static void QbRun4(Ent self) { QbAnim(self, QbRun5); AiRun(self, 22); }
    internal static void QbRun3(Ent self) { QbAnim(self, QbRun4); AiRun(self, 24); }
    internal static void QbRun2(Ent self) { QbAnim(self, QbRun3); AiRun(self, 20); }

    internal static void QbRun1(Ent self)
    {
        QbAnim(self, QbRun2);
        if (Random() < 0.2f)
        {
            QbAtkd1(self);
            return;
        }
        if (Random() < 0.3f)
        {
            QbAtkc1(self);
            return;
        }
        AiRun(self, 16);
    }

    internal static void QbSuck(Ent self)
    {
        if (!self.Enemy)
            return;
        AiCharge(self, 0);
        if (VLen(self.Enemy.Origin - self.Origin) > 100)
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        float ldmg = (((Random() + Random()) + Random()) * 10);
        TDamage(self.Enemy, self, self, ldmg, DeathType.QueenBee);
        SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
        SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
        SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
        SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
        SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
        SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
    }

    internal static void QbAtk17(Ent self) { QbAnim(self, QbRun1); AiCharge(self, 18); }
    internal static void QbAtk16(Ent self) { QbAnim(self, QbAtk17); AiCharge(self, 19); QbSuck(self); }
    internal static void QbAtk15(Ent self) { QbAnim(self, QbAtk16); AiCharge(self, 20); }
    internal static void QbAtk14(Ent self) { QbAnim(self, QbAtk15); AiCharge(self, 21); }
    internal static void QbAtk13(Ent self) { QbAnim(self, QbAtk14); AiCharge(self, 22); }
    internal static void QbAtk12(Ent self) { QbAnim(self, QbAtk13); AiCharge(self, 23); QbSuck(self); }
    internal static void QbAtk11(Ent self) { QbAnim(self, QbAtk12); AiCharge(self, 24); }
    internal static void QbAtk10(Ent self) { QbAnim(self, QbAtk11); AiCharge(self, 25); }
    internal static void QbAtk9(Ent self) { QbAnim(self, QbAtk10); AiCharge(self, 26); }
    internal static void QbAtk8(Ent self) { QbAnim(self, QbAtk9); AiCharge(self, 27); QbSuck(self); }
    internal static void QbAtk7(Ent self) { QbAnim(self, QbAtk8); AiCharge(self, 26); }
    internal static void QbAtk6(Ent self) { QbAnim(self, QbAtk7); AiCharge(self, 25); }
    internal static void QbAtk5(Ent self) { QbAnim(self, QbAtk6); AiCharge(self, 24); }
    internal static void QbAtk4(Ent self) { QbAnim(self, QbAtk5); AiCharge(self, 23); QbSuck(self); }
    internal static void QbAtk3(Ent self) { QbAnim(self, QbAtk4); AiCharge(self, 22); }
    internal static void QbAtk2(Ent self) { QbAnim(self, QbAtk3); AiCharge(self, 21); }
    internal static void QbAtk1(Ent self) { QbAnim(self, QbAtk2); AiCharge(self, 20); QbSuck(self); }

    internal static void QueenBeeFireBaby(Ent self)
    {
        if (QueryMinionactive(self) <= 0)
            return;
        MakeVectors(self.Angles);
        Vector3 org = CenterOrViewOfs(self) + v_forward * 64 + v_up * -48;
        self.QbSummonflag = (FindMinionspace(org) ? 1 : 0);
        if (self.QbSummonflag != 0)
        {
            PlaySound(self, ChVoice, "queen_bee/stinger_attack.wav", 1, AttnBoss);
            Ent pet = MinionSpawn(self, org, SpawnEntity("monster"), Monsters.Bee);
            pet.Velocity = v_forward * (Random() * 400) + RandomVec() * 70;
            pet.Angles = self.Angles;
        }
    }

    internal static void QbAtkb10(Ent self) { QbAnim(self, QbRun1); AiFace(self); QueenBeeFireBaby(self); }
    internal static void QbAtkb9(Ent self) { QbAnim(self, QbAtkb10); AiFace(self); QueenBeeFireBaby(self); }
    internal static void QbAtkb8(Ent self) { QbAnim(self, QbAtkb9); AiFace(self); QueenBeeFireBaby(self); }
    internal static void QbAtkb7(Ent self) { QbAnim(self, QbAtkb8); AiFace(self); QueenBeeFireBaby(self); }
    internal static void QbAtkb6(Ent self) { QbAnim(self, QbAtkb7); AiFace(self); QueenBeeFireBaby(self); }
    internal static void QbAtkb5(Ent self) { QbAnim(self, QbAtkb6); AiFace(self); QueenBeeFireBaby(self); }
    internal static void QbAtkb4(Ent self) { QbAnim(self, QbAtkb5); AiFace(self); QueenBeeFireBaby(self); }
    internal static void QbAtkb3(Ent self) { QbAnim(self, QbAtkb4); AiFace(self); QueenBeeFireBaby(self); }
    internal static void QbAtkb2(Ent self) { QbAnim(self, QbAtkb3); AiFace(self); }
    internal static void QbAtkb1(Ent self) { QbAnim(self, QbAtkb2); AiFace(self); }

    internal static void QueenBeeStinger(Ent self)
    {
        PlaySound(self, ChWeaponSingle, "queen_bee/stinger_attack.wav", 1, AttnBoss);
        Vector3 dir = Normalize(self.Enemy.Origin - self.Origin);
        Vector3 spread = V(0.1f, 0.1f, 0);
        dir += (Crandom() * spread.X) * v_right + (Crandom() * spread.Y) * v_up;
        Ent missile = LaunchSpike(self, self.Origin, dir);
        missile.Modelflags = MfGrenade;
        missile.Poisonous = true;
        missile.Projectiledeathtype = DeathType.QueenBee;
    }

    internal static void QbAtka10(Ent self) { QbAnim(self, QbRun1); AiFace(self); }
    internal static void QbAtka9(Ent self) { QbAnim(self, QbAtka10); AiFace(self); QueenBeeStinger(self); }
    internal static void QbAtka8(Ent self) { QbAnim(self, QbAtka9); AiFace(self); }
    internal static void QbAtka7(Ent self) { QbAnim(self, QbAtka8); AiFace(self); QueenBeeStinger(self); }
    internal static void QbAtka6(Ent self) { QbAnim(self, QbAtka7); AiFace(self); }
    internal static void QbAtka5(Ent self) { QbAnim(self, QbAtka6); AiFace(self); QueenBeeStinger(self); }
    internal static void QbAtka4(Ent self) { QbAnim(self, QbAtka5); AiFace(self); }
    internal static void QbAtka3(Ent self) { QbAnim(self, QbAtka4); AiFace(self); QueenBeeStinger(self); }
    internal static void QbAtka2(Ent self) { QbAnim(self, QbAtka3); AiFace(self); }
    internal static void QbAtka1(Ent self) { QbAnim(self, QbAtka2); AiFace(self); }

    internal static void QbAttack(Ent self)
    {
        if (Random() < 0.5f)
            QbAtkb1(self);
        else
            QbAtka1(self);
    }

    internal static void QbPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (self.Health <= 0)
            return;
        PlaySound(self, ChVoice, "queen_bee/pain.wav", 1, AttnBoss);
        self.PainFinished = Time + 0.2f;
    }

    internal static void GibQb(Ent self)
    {
        PlaySound(self, ChVoice, "queen_bee/death.wav", 1, AttnBoss);
        ThrowGib(self, self, "progs/xtragib.mdl", self.Health);
        ThrowGib(self, self, "progs/gib1.mdl", self.Health);
        ThrowGib(self, self, "progs/bone.mdl", self.Health);
        ThrowGib(self, self, "progs/gib2.mdl", self.Health);
        ThrowGib(self, self, "progs/xtragib.mdl", self.Health);
        ThrowGib(self, self, "progs/bone2.mdl", self.Health);
        ThrowGib(self, self, "progs/gib1.mdl", self.Health);
        ThrowGib(self, self, "progs/xtragib.mdl", self.Health);
        ThrowGib(self, self, "progs/gib2.mdl", self.Health);
        ThrowGib(self, self, "progs/xtragib.mdl", self.Health);
        ThrowGib(self, self, "progs/rawbone.mdl", self.Health);
        ThrowGib(self, self, "progs/gib3.mdl", self.Health);
        ThrowGib(self, self, "progs/rawbone.mdl", self.Health);
    }

    internal static void QbDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                GibQb(self);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        GibQb(self);
        Delete(self);
    }

    internal static void SpawnMonsterQueenBee(Ent self) { MonsterStart(self, true, Monsters.QueenBee); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (actor.MinionMaxcount == 0)
            actor.MinionMaxcount = 16;
        actor.Poisonous = true;
        actor.Health = 3640;
        actor.ThStand = QbStand1;
        actor.ThWalk = QbWalk1;
        actor.ThRun = QbRun1;
        actor.ThMelee = QbAtk1;
        actor.ThMissile = QbAttack;
        actor.ThPain = QbPain;
        actor.ThDie = QbDie;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "queen_bee/sight.wav", 1, AttnNorm);
        return true;
    }
}
