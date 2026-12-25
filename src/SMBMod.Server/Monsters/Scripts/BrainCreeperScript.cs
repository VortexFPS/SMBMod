#nullable disable warnings
// Converted from common/monsters/monster/brain_creeper.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class BrainCreeperScript
{
    internal static bool BrainCreeperCheckAttack(Ent self)
    {
        if (Time < self.AttackFinished)
            return false;
        if (!self.EnemyVisible)
            return false;
        if (self.EnemyRange == RangeFar)
            return false;
        Ent targ = self.Enemy;
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        TraceLine(spot1, spot2, 0, self);
        bool drivingCheck = true;
        if (trace_ent != targ && drivingCheck)
            return false;
        float chance = 0;
        if (self.EnemyRange == RangeMelee)
            chance = 0;
        else if (self.EnemyRange == RangeNear)
            chance = 0.4f;
        else if (self.EnemyRange == RangeMid)
            chance = 0.6f;
        if (Time > self.AttackFinished && self.ThMissile is not null && Random() < chance)
            self.StartMissile();
        return false;
    }

    internal static void BrainCreeperAttack(Ent self)
    {
        self.AttackFinished = Time + 6 + (Random() * 6);
        self.Attack2Finished = Time + 3 + (Random() * 3);
    }

    internal static void BrainCreeperSetangle(Ent self)
    {
        if (!self.Goalentity)
            return;
        Vector3 myorg = CenterOrViewOfs(self);
        Vector3 targorg = CenterOrViewOfs(self.Goalentity);
        Vector3 ideal = VecToAngles(Normalize(targorg - myorg));
        if (self.Angles == ideal)
            return;
        float angspeed = self.YawSpeed;
        ideal -= self.Angles;
        self.Angles = self.Angles with { X = self.Angles.X + Bound(-angspeed, AngleMods(ideal.X), angspeed) };
        self.Angles = self.Angles with { Y = self.Angles.Y + Bound(-angspeed, AngleMods(ideal.Y), angspeed) };
        self.Angles = self.Angles with { Z = self.Angles.Z + Bound(-angspeed, AngleMods(ideal.Z), angspeed) };
    }

    internal static void BrainCreeperMovetogoal(Ent self, float movespeed, bool dobrake)
    {
        BrainCreeperSetangle(self);
        Vector3 ang = self.Angles;
        ang.X = -ang.X;
        MakeVectors(ang);
        Vector3 dir = v_forward;
        if ((Time > self.Attack2Finished || !self.Enemy) && self.Owner)
        {
            dobrake = false;
            Vector3 ownerOrg = ((self.Owner.Absmin + self.Owner.Absmax) * 0.5f) + (V(1, 1, 1) * Sin(512 * MathF.PI * Time));
            dir = Normalize(ownerOrg - self.Origin);
        }
        dir = dir + v_right * Sin(Cos(2 * self.SpawnTime) * MathF.PI * Time) + v_up * Cos(Sin(0.15f * self.SpawnTime) * MathF.PI * Time);
        if (dobrake)
            movespeed = Max(0, VLen(self.Velocity) - movespeed);
        self.Velocity = dir * movespeed;
    }

    internal static void BrainCreeperMoveLoop(Ent self)
    {
        SetThink(self, BrainCreeperMoveLoop);
        self.Nextthink = Time;
        if (self.Owner)
            self.Enemy = self.Owner.Enemy;
        else
            PlanteraScript.BossFindTarget(self);
        if (self.Enemy)
            self.Goalentity = self.Enemy;
        else if (self.Charmer)
            self.Goalentity = self.Charmer;
        else if (self.Goalentity.Classname != "path_corner")
            self.Goalentity = self.Owner ? self.Owner : World;
        if (self.Enemy)
        {
            self.EnemyVisible = Visible(self, self.Enemy);
            self.EnemyRange = Range(self, self.Enemy);
        }
        if (self.Enemy)
            CheckAnyAttack(self);
        float movespeed = 300;
        bool dobrake = false;
        if (!self.Goalentity)
            dobrake = true;
        BrainCreeperMovetogoal(self, movespeed, dobrake);
    }

    internal static void BrainCreeperPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (Time < self.PainFinished)
            return;
        if (Random() < 0.25f)
            self.Attack2Finished = Time;
        self.PainFinished = Time + 0.2f;
        PlaySound(self, ChVoice, "brain/pain.wav", 1, AttnNorm);
    }

    internal static void BrainCreeperDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        self.Velocity = Vector3.Zero;
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                break;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "brain/death.wav", 1, AttnNorm);
        SpawnTouchblood(self, 60, inflictor);
        SendEffect(QuakeEffectId.BrainCreeperDeath, self.Origin, Vector3.Zero, 1);
        Delete(self);
    }

    internal static void BrainCreeperTouch(Ent self, Ent toucher)
    {
        if ((toucher.Flags & FlProjectile) != 0)
            return;
        if (Time < toucher.HurtAntispam)
            return;
        if (toucher.Takedamage == 0 || !DamageValidTarget(toucher, self))
            return;
        if (toucher == self.Owner || toucher.Owner == self)
            return;
        toucher.HurtAntispam = Time + 0.2f;
        float damage = 10 + (Random() * 4) + (Random() * 2);
        TDamage(toucher, self, self, damage, DeathType.BrainCreeper);
    }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.YawSpeed = 20;
        SetTouch(actor, BrainCreeperTouch);
        SetMovetype(actor, MovetypeFly);
        actor.AttackFinished = Time + 3 + (Random() * 3);
        actor.SpawnTime = Time + Random();
        actor.Solid = SolidCorpse;
        SetOrigin(actor, actor.Origin);
        actor.Health = 100;
        actor.ThStand = BrainCreeperMoveLoop;
        actor.ThWalk = BrainCreeperMoveLoop;
        actor.ThRun = BrainCreeperMoveLoop;
        actor.ThPain = BrainCreeperPain;
        actor.ThDie = BrainCreeperDie;
        actor.ThMissile = BrainCreeperAttack;
        actor.Checkattack = BrainCreeperCheckAttack;
        return true;
    }
}
