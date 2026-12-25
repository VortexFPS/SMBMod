#nullable disable warnings
// Converted from common/monsters/monster/probe.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class ProbeScript
{
    internal static bool ProbeCheckAttack(Ent self)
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

    internal static void ProbeAttack(Ent self)
    {
        self.AttackFinished = Time + 0.5f + (Random() * 2);
        Vector3 org = self.Origin;
        Ent targ = self.Enemy;
        Vector3 targOrg = (targ.Absmin + targ.Absmax) * 0.5f;
        Vector3 enemyOrg = AiShotlead(org, targOrg, targ.Velocity, 600);
        Ent newmis = EnforcerScript.LaunchLaser(self, org, enemyOrg - org);
        newmis.Projectiledeathtype = DeathType.Probe;
        PlaySound(self, ChWeaponSingle, "destroyer/laser_fire.wav", 1, AttnNorm);
    }

    internal static void ProbeSetangle(Ent self)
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

    internal static void ProbeMovetogoal(Ent self, float movespeed, bool dobrake)
    {
        ProbeSetangle(self);
        Vector3 ang = self.Angles;
        ang.X = -ang.X;
        MakeVectors(ang);
        Vector3 dir = v_forward;
        dir = dir + v_right * Sin(Cos(0.75f * self.SpawnTime) * MathF.PI * Time) + v_up * Cos(Sin(0.05f * self.SpawnTime) * MathF.PI * Time);
        if (dobrake)
            movespeed = Max(0, VLen(self.Velocity) - movespeed);
        self.Velocity = dir * movespeed;
    }

    internal static void ProbeMoveLoop(Ent self)
    {
        SetThink(self, ProbeMoveLoop);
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
            self.Goalentity = World;
        if (self.Enemy)
        {
            self.EnemyVisible = Visible(self, self.Enemy);
            self.EnemyRange = Range(self, self.Enemy);
        }
        if (self.Enemy)
            CheckAnyAttack(self);
        float movespeed = 150;
        bool dobrake = false;
        if (!self.Goalentity)
            dobrake = true;
        ProbeMovetogoal(self, movespeed, dobrake);
    }

    internal static void ProbePain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (Time < self.PainFinished)
            return;
        self.PainFinished = Time + 0.1f;
        PlaySound(self, ChVoice, "destroyer/hit.wav", 1, AttnNorm);
    }

    internal static void ProbeDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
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
        PlaySound(self, ChVoice, "destroyer/explode.wav", 1, AttnNorm);
        SendEffect(QuakeEffectId.Explosion, self.Origin, Vector3.Zero, 1);
        Ent exp = SpawnEntity();
        exp.Nextthink = Time;
        SetThink(exp, SExplode1);
        SetModel(exp, "progs/s_explod.spr");
        SetSize(exp, Vector3.Zero, Vector3.Zero);
        SetOrigin(exp, self.Origin);
        Delete(self);
    }

    internal static void ProbeTouch(Ent self, Ent toucher)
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
        TDamage(toucher, self, self, damage, DeathType.Probe);
    }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.YawSpeed = 20;
        SetTouch(actor, ProbeTouch);
        SetMovetype(actor, MovetypeFly);
        actor.AttackFinished = Time + 3 + (Random() * 3);
        actor.SpawnTime = Time + Random();
        actor.Solid = SolidCorpse;
        SetOrigin(actor, actor.Origin);
        actor.Health = 100;
        actor.ThStand = ProbeMoveLoop;
        actor.ThWalk = ProbeMoveLoop;
        actor.ThRun = ProbeMoveLoop;
        actor.ThPain = ProbePain;
        actor.ThDie = ProbeDie;
        actor.ThMissile = ProbeAttack;
        actor.Checkattack = ProbeCheckAttack;
        return true;
    }
}
