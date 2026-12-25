#nullable disable warnings
// Converted from common/monsters/monster/brain.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class BrainScript
{
    internal const int ClipgroupBrain = 23;

    internal static bool BrainCheckAttack(Ent self)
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
            chance = 0.8f;
        else if (self.EnemyRange == RangeNear)
            chance = 0.6f;
        else if (self.EnemyRange == RangeMid)
            chance = 0.4f;
        if (Time > self.AttackFinished && self.ThMissile is not null && Random() < chance)
            self.StartMissile();
        return false;
    }

    internal static bool BrainTeleport(Ent self)
    {
        Vector3 extrasize = V(1, 1, 1) * 600;
        Vector3 from = self.Origin;
        if (MoveToRandomLocationWithinBounds(self, self.Absmin - extrasize, self.Absmax + extrasize, DpcontentsSolid | DpcontentsCorpse | DpcontentsPlayerclip, DpcontentsSlime | DpcontentsLava | DpcontentsSky | DpcontentsBody | DpcontentsDonotenter, Q3surfaceflagSky, 20, 512, 512, true))
        {
            self.Mangle = V(0, 1, 0) * self.Angles.Y;
            self.Angles = Vector3.Zero;
            PlaySoundAt(World, from, ChTrigger, "brain/teleport.wav", 1, AttnNorm);
            PlaySoundAt(World, self.Origin, ChTrigger, "brain/teleport.wav", 1, AttnNorm);
            TeTeleport(self.Origin);
            TeTeleport(from);
            UnsetOnGround(self);
            return true;
        }
        return false;
    }

    internal static void BrainAttack(Ent self)
    {
        bool teleported = BrainTeleport(self);
        if (!teleported)
            self.AttackFinished = Time + 0.1f;
        else if (self.Bosswave >= 1)
            self.AttackFinished = Time + 1 + (Random() * 1);
        else
            self.AttackFinished = Time + 2 + (Random() * 2);
    }

    internal static void BrainSetangle(Ent self)
    {
        if (!self.Goalentity)
            return;
        Vector3 myorg = CenterOrViewOfs(self);
        Vector3 targorg = CenterOrViewOfs(self.Goalentity);
        Vector3 ideal = VecToAngles(Normalize(targorg - myorg));
        ideal.X = self.Angles.X;
        ideal.Z = self.Angles.Z;
        if (self.Angles == ideal)
            return;
        float angspeed = self.YawSpeed;
        ideal -= self.Angles;
        self.Angles = self.Angles with { Y = self.Angles.Y + Bound(-angspeed, AngleMods(ideal.Y), angspeed) };
    }

    internal static void BrainMovetogoal(Ent self, float movespeed, bool dobrake)
    {
        BrainSetangle(self);
        Vector3 ang = self.Angles;
        ang.X = -ang.X;
        MakeVectors(ang);
        Vector3 dir = self.Goalentity ? Normalize(CenterOrViewOfs(self.Goalentity) - self.Origin) : v_forward;
        if (dobrake)
            movespeed = Max(0, VLen(self.Velocity) - movespeed);
        self.Velocity = dir * movespeed;
    }

    internal static void BrainCheckcreepers(Ent self)
    {
        float found = 0;
        foreach (Ent it in Each(Lists.Brainparts))
        {
            if (!(it.Owner == self))
                continue;
            found += 1;
        }
        if (found <= 0)
            BrainTransform(self);
    }

    internal static void BrainMoveLoop(Ent self)
    {
        SetThink(self, BrainMoveLoop);
        self.Nextthink = Time;
        if (Time >= self.IdleFinished)
        {
            self.IdleFinished = Time + 0.1f;
            self.Frame += 1;
            if (self.Frame > 3)
                self.Frame = 0;
        }
        if (self.Bosswave < 1)
            BrainCheckcreepers(self);
        self.Takedamage = (self.Bosswave >= 1) ? DamageAim : DamageNo;
        PlanteraScript.BossFindTarget(self);
        if (self.Enemy)
            self.Goalentity = self.Enemy;
        else if (self.Charmer)
            self.Goalentity = self.Charmer;
        else if (self.Goalentity.Classname != "path_corner")
            self.Goalentity = World;
        if (self.Enemy)
        {
            self.ShowHostile = Time + 1;
            self.EnemyVisible = Visible(self, self.Enemy);
            self.EnemyRange = Range(self, self.Enemy);
            if (self.EnemyVisible)
                self.SearchTime = Time + 5;
            if (Coop && self.SearchTime < Time && !self.Charmed)
                self.Enemy = World;
        }
        if (self.Enemy)
            CheckAnyAttack(self);
        float movespeed = 80;
        if (self.Enemy)
            movespeed = (self.Bosswave >= 1) ? 240 : 160;
        bool dobrake = false;
        if (!self.Goalentity)
            dobrake = true;
        BrainMovetogoal(self, movespeed, dobrake);
    }

    internal static void BrainTransform(Ent self)
    {
        Vector3 oldmin = self.Mins;
        Vector3 oldmax = self.Maxs;
        SetModel(self, "progs/brain_phase2.mdl");
        SetSize(self, oldmin, oldmax);
        PlaySound(self, ChVoice, "brain/sight.wav", 1, AttnBoss);
        self.Bosswave += 1;
    }

    internal static void BrainPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (Time < self.PainFinished)
            return;
        self.PainFinished = Time + 0.2f;
        PlaySound(self, ChVoice, "brain/pain.wav", 1, AttnBoss);
    }

    internal static void BrainClearparts(Ent self)
    {
        foreach (Ent it in Each(Lists.Brainparts))
        {
            if (!(it.Owner == self))
                continue;
            if (it.Health > 0)
            {
                it.Health = 0;
                Killed(it, self, self, DeathType.Generic);
            }
        }
    }

    internal static void BrainDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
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
        PlaySound(self, ChVoice, "brain/death.wav", 1, AttnBoss);
        SpawnTouchblood(self, 60, inflictor);
        Broadcast("boc_gibsplash", self.Origin, self.Health);
        BrainClearparts(self);
        Delete(self);
    }

    internal static void BrainTouch(Ent self, Ent toucher)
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
        float damage = self.Dmg != 0 ? self.Dmg : 40;
        TDamage(toucher, self, self, damage, DeathType.Brain);
    }

    internal static void BrainSpawncreepers(Ent self)
    {
        for (int j = 0; j < self.MinionMaxcount; j += 1)
        {
            Ent creeper = MinionSpawn(self, self.Origin + V(0, 0, 16), SpawnEntity("monster"), Monsters.BrainCreeper);
            if (creeper)
                Push(Lists.Brainparts, creeper);
        }
    }

    internal static void SpawnMonsterBrain(Ent self) { MonsterStart(self, true, Monsters.Brain); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (actor.Clipgroup is null)
            actor.Clipgroup = ClipgroupBrain;
        actor.YawSpeed = 20;
        SetTouch(actor, BrainTouch);
        SetMovetype(actor, MovetypeFly);
        if (actor.MinionMaxcount == 0)
            actor.MinionMaxcount = 20;
        actor.Bosswave = 0;
        actor.Health = 1000;
        actor.ThStand = BrainMoveLoop;
        actor.ThWalk = BrainMoveLoop;
        actor.ThRun = BrainMoveLoop;
        actor.ThPain = BrainPain;
        actor.ThDie = BrainDie;
        actor.ThMissile = BrainAttack;
        actor.Checkattack = BrainCheckAttack;
        BrainSpawncreepers(actor);
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "brain/sight.wav", 1, AttnBoss);
        return true;
    }
}
