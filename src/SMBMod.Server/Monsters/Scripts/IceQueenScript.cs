#nullable disable warnings
// Converted from common/monsters/monster/ice_queen.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class IceQueenScript
{
    internal const int AnimIceQueen = 0;

    internal static bool IceQueenCheckAttack(Ent self)
    {
        if (Time < self.AttackFinished)
            return false;
        if (!self.EnemyVisible)
            return false;
        if (self.EnemyRange == RangeFar)
        {
            if (self.AttackState != AsStraight)
            {
                self.AttackState = AsStraight;
                IceQueenRun1(self);
            }
            return false;
        }
        Ent targ = self.Enemy;
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        TraceLine(spot1, spot2, 0, self);
        bool drivingCheck = true;
        if (trace_ent != targ && drivingCheck)
        {
            if (self.AttackState != AsDodging)
            {
                self.AttackState = AsDodging;
                IceQueenRun1(self);
            }
            return false;
        }
        float chance = 0f;
        if (self.EnemyRange == RangeMelee)
            chance = 0.9f;
        else if (self.EnemyRange == RangeNear)
            chance = 0.6f;
        else if (self.EnemyRange == RangeMid)
            chance = 0.2f;
        else
            chance = 0;
        if (Random() < chance)
        {
            self.AttackState = AsMissile;
            return true;
        }
        if (self.EnemyRange == RangeMid)
        {
            if (self.AttackState != AsDodging)
            {
                self.AttackState = AsDodging;
                IceQueenRun1(self);
            }
        }
        else
        {
            if (self.Health <= (self.MaxHealth * 0.5f))
            {
                if (self.AttackState != AsDodging)
                {
                    self.AttackState = AsDodging;
                    IceQueenSide1(self);
                }
            }
            else
            {
                if (self.AttackState != AsSliding)
                {
                    self.AttackState = AsSliding;
                    IceQueenSide1(self);
                }
            }
        }
        return false;
    }

    internal static void IceQueenAttackFinished(Ent self)
    {
        if (self.EnemyRange >= RangeMid || !self.EnemyVisible)
        {
            self.AttackState = AsDodging;
            SetThink(self, IceQueenRun1);
        }
        else
        {
            self.AttackState = AsSliding;
            SetThink(self, IceQueenSide1);
        }
    }

    internal static void FrostTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (toucher.Solid == SolidTrigger)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        if (toucher.Takedamage != 0)
        {
            float damg = (self.Dmg != 0 ? self.Dmg : 9);
            SpawnTouchblood(self, damg, toucher);
            TDamage(toucher, self, self.Owner, damg, self.Projectiledeathtype);
            float slowtime = Floor(Skill + 3 + 2 * Random());
            float curtime = StatusTime(QuakeStatusEffectId.Slowness, toucher);
            if ((Time + slowtime) > curtime)
                StatusApply(QuakeStatusEffectId.Slowness, toucher, Time + slowtime, 0);
        }
        PlaySound(self, ChWeaponSingle, "ice_queen/frostshard_impact.wav", 1, AttnNorm);
        Particle(self.Origin, Vector3.Zero, 40, 10);
        Delete(self);
    }

    internal static void IceQueenFrostWave(Ent self, float offset)
    {
        PlaySound(self, ChWeaponSingle, "ice_queen/frostwave_fire.wav", 1, AttnBoss);
        FixedMakeVectors(self.Angles);
        Vector3 org = self.Origin + v_up * 100 + v_right * offset;
        Vector3 dir = Normalize(self.Enemy.Origin - org);
        Ent newmis = LaunchSpike(self, org, dir);
        newmis.Angles = VecToAngles(newmis.Velocity);
        SetTouch(newmis, FrostTouch);
        newmis.Dmg = 15;
        newmis.Angles = newmis.Angles with { X = newmis.Angles.X - 45 };
        newmis.Projectiledeathtype = DeathType.IceQueen;
        SetModel(newmis, "progs/s_frostwave.spr");
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Effects |= EfDoublesided;
    }

    internal static void IceShardThink(Ent self)
    {
        if (Time >= self.Count)
        {
            Delete(self);
            return;
        }
        self.Frame += 1;
        if (self.Frame > 5)
            self.Frame = 0;
    }

    internal static void IceQueenIceShard(Ent self, Vector3 org, Vector3 dir, Vector3 vel)
    {
        Ent newmis = LaunchSpike(self, org, dir);
        newmis.Velocity = vel;
        newmis.Avelocity = Vector3.Zero;
        newmis.Dmg = 9;
        SetTouch(newmis, FrostTouch);
        SetMovetype(newmis, MovetypeToss);
        newmis.Angles = VecToAngles(newmis.Velocity);
        newmis.Projectiledeathtype = DeathType.IceQueen;
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        SetThink(newmis, IceShardThink);
        newmis.Nextthink = Time + 0.1f;
        newmis.Count = Time + 7;
        newmis.Noise = "ice_queen/frostshard_impact.wav";
        CsqcProjectile(newmis, true, QuakeProjectileId.Frostshard, true);
    }

    internal static void IceQueenStand1(Ent self) { SetAnim(self, AnimIceQueen, IceQueenStand1); AiStand(self); }
    internal static void IceQueenWalk1(Ent self) { SetAnim(self, AnimIceQueen, IceQueenWalk1); AiWalk(self, 8); }
    internal static void IceQueenSide1(Ent self) { SetAnim(self, AnimIceQueen, IceQueenSide1); AiRun(self, 8); }
    internal static void IceQueenRun1(Ent self) { SetAnim(self, AnimIceQueen, IceQueenRun1); AiRun(self, 16); }
    internal static void IceQueenSlide(Ent self, float dist) { self.EnemyYaw = VecToYaw(self.Enemy.Origin - self.Origin); AiRunSlide(self, dist); }
    internal static void IceQueenWave11(Ent self) { SetAnim(self, 11, IceQueenRun1); AiFace(self); IceQueenAttackFinished(self); }
    internal static void IceQueenWave10(Ent self) { SetAnim(self, 10, IceQueenWave11); IceQueenSlide(self, 20); IceQueenFrostWave(self, -24); }
    internal static void IceQueenWave9(Ent self) { SetAnim(self, 9, IceQueenWave10); IceQueenSlide(self, 20); }
    internal static void IceQueenWave8(Ent self) { SetAnim(self, 8, IceQueenWave9); IceQueenSlide(self, 20); IceQueenFrostWave(self, -24); }
    internal static void IceQueenWave7(Ent self) { SetAnim(self, 7, IceQueenWave8); IceQueenSlide(self, 20); }
    internal static void IceQueenWave6(Ent self) { SetAnim(self, 6, IceQueenWave7); IceQueenSlide(self, 20); }
    internal static void IceQueenWave5(Ent self) { SetAnim(self, 5, IceQueenWave6); IceQueenSlide(self, 20); IceQueenFrostWave(self, 24); }
    internal static void IceQueenWave4(Ent self) { SetAnim(self, 4, IceQueenWave5); IceQueenSlide(self, 20); }
    internal static void IceQueenWave3(Ent self) { SetAnim(self, 3, IceQueenWave4); IceQueenSlide(self, 20); IceQueenFrostWave(self, 24); }
    internal static void IceQueenWave2(Ent self) { SetAnim(self, 2, IceQueenWave3); IceQueenSlide(self, 20); }
    internal static void IceQueenWave1(Ent self) { SetAnim(self, 1, IceQueenWave2); AiFace(self); }

    internal static void IceQueenShard1(Ent self)
    {
        SetAnim(self, 0, IceQueenShard1);
        self.Frame = (Random() < 0.5f) ? 0 : 11;
        if (Random() > 0.5f)
        {
            Vector3 org = self.Origin + RandomVec() * 16;
            Vector3 dir = V(0, 0, -1);
            IceQueenIceShard(self, org, dir, dir * 5);
        }
        self.Walkframe += 1;
        if (self.Walkframe > 64)
        {
            SetThink(self, IceQueenRun1);
            IceQueenAttackFinished(self);
        }
        AiCharge(self, 20);
    }

    internal static void IceQueenSpin1(Ent self)
    {
        SetAnim(self, 0, IceQueenSpin1);
        if (Time >= self.AttackFinished)
        {
            self.AttackFinished = Time + 2 + (Random() * 2);
            SetThink(self, IceQueenRun1);
            self.Frame = 12;
            return;
        }
        self.Walkframe += 1;
        if (self.Walkframe > 20)
            self.Walkframe = 13;
        self.Frame = self.Walkframe;
        Vector3 myorg = self.Origin + V(0, 0, 70);
        for (int j = 0; j < 7; j += 1)
        {
            Vector3 org = myorg + (V(0, 0, 1) * (Random() * 32));
            Vector3 dir = Normalize(RandomVec() * 1000);
            Vector3 vel = dir * 700;
            vel.Z = Bound(-100, vel.Z, 100);
            IceQueenIceShard(self, org, dir, vel);
        }
    }

    internal static void IceQueenGib(Ent self)
    {
        PlaySound(self, ChVoice, "ice_queen/death.wav", 1, AttnBoss);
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

    internal static void IceQueenDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                IceQueenGib(self);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        IceQueenGib(self);
        Delete(self);
    }

    internal static void IceQueenPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (Time < self.PainFinished)
            return;
        self.PainFinished = Time + 0.2f;
        PlaySound(self, ChVoice, "ice_queen/pain.wav", 1, AttnBoss);
    }

    internal static void IceQueenMissile(Ent self)
    {
        self.AttackFinished = Time + 2 + (2 * Random());
        self.Walkframe = 0;
        if (Random() < 0.3f)
        {
            self.AttackFinished = Time + 3 + (Random() * 3);
            self.Walkframe = 13;
            IceQueenSpin1(self);
        }
        else if (Random() < 0.6f)
            IceQueenWave1(self);
        else
        {
            self.AttackFinished = Time + 5 + (2 * Random());
            IceQueenShard1(self);
        }
    }

    internal static void SpawnMonsterIceQueen(Ent self) { MonsterStart(self, true, Monsters.IceQueen); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 2200;
        actor.ThStand = IceQueenStand1;
        actor.ThWalk = IceQueenWalk1;
        actor.ThRun = IceQueenRun1;
        actor.ThMissile = IceQueenMissile;
        actor.ThPain = IceQueenPain;
        actor.ThDie = IceQueenDie;
        actor.Checkattack = IceQueenCheckAttack;
        return true;
    }
}
