#nullable disable warnings
// Converted from common/monsters/monster/retinazer.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class RetinazerScript
{
    internal static void RetTransform(Ent self)
    {
        Vector3 oldmin = self.Mins;
        Vector3 oldmax = self.Maxs;
        SetModel(self, "progs/retinazer.mdl");
        SetSize(self, oldmin, oldmax);
        PlaySound(self, ChVoice, "eoc/sight.wav", 1, AttnBoss);
        self.Bosswave += 1;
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
        if (self.TetherEnt)
            TetherRemove(self.TetherEnt);
        else if (self.Buddy && self.Buddy.TetherEnt)
            TetherRemove(self.Buddy.TetherEnt);
    }

    internal static void RetSpin(Ent self)
    {
        self.Nextthink = Time;
        TwinsScript.TwinsAnim(self);
        if (Time >= self.AttackFinished)
        {
            if (self.Bosswave == 0)
            {
                RetTransform(self);
                self.AttackFinished = Time + 2;
            }
            else
            {
                self.AttackFinished = Time + 3;
                self.AttackState = AsStraight;
                self.TwinsAttackcount = 3;
                self.Avelocity = Vector3.Zero;
                self.Angles = self.Angles with { X = AngleMods(self.Angles.X) };
                SetThink(self, RetThink);
                return;
            }
        }
        if (VLen(self.Velocity) > 0)
            TwinsScript.TwinsBrake(self, 5);
        if (self.Bosswave < 1)
            self.Avelocity = self.Avelocity with { X = Min(self.Avelocity.X + 720 * FrameTime, 720) };
        else
            self.Avelocity = self.Avelocity with { X = Max(0, self.Avelocity.X - 900 * FrameTime) };
    }

    internal static void RetLaser(Ent self)
    {
        if (!self.Enemy || self.Enemy.Health <= 0)
            return;
        Ent targ = self.Enemy;
        Ent newmis = EnforcerScript.LaunchLaser(self, self.Origin, targ.Origin - self.Origin);
        newmis.Projectiledeathtype = DeathType.Retinazer;
        PlaySound(self, ChWeaponSingle, "twins/laser_fire.wav", 1, AttnNorm);
    }

    internal static void RetTouch(Ent self, Ent toucher)
    {
        if ((toucher.Flags & FlProjectile) != 0)
            return;
        if (SameClipgroup(self, toucher))
            return;
        if (Time < toucher.HurtAntispam)
            return;
        if (toucher.Takedamage == 0 || !DamageValidTarget(toucher, self))
            return;
        if (toucher == self.Owner || toucher.Owner == self)
            return;
        toucher.HurtAntispam = Time + 0.5f;
        float damage = 18 + (Random() * 6) + (Random() * 4);
        if (self.Bosswave >= 1)
            damage *= 2;
        TDamage(toucher, self, self, damage, DeathType.Retinazer);
    }

    internal static void RetTouchframe(Ent self)
    {
        Vector3 emin = self.Absmin;
        Vector3 emax = self.Absmax;
        emin -= V(1, 1, 1);
        emax += V(1, 1, 1);
        foreach (Ent it in InBox(emin, emax))
        {
            if (it == self)
                continue;
            if (it.MoveNomonsters != MoveNomonsters && it.MoveNomonsters != MoveWorldonly)
                RetTouch(self, it);
        }
    }

    internal static void RetAttackPhase2(Ent self)
    {
        switch (self.AttackState)
        {
            default:
            case AsStraight:
                self.TwinsAttackcount -= 1;
                RetLaser(self);
                self.AttackFinished = Time + 1;
                if (self.TwinsAttackcount <= 0)
                {
                    self.AttackFinished = Time + 1;
                    self.AttackState = AsDodging;
                    self.TwinsAttackcount = 9;
                }
                break;
            case AsDodging:
                self.TwinsAttackcount -= 1;
                RetLaser(self);
                self.AttackFinished = Time + 0.15f;
                if (self.TwinsAttackcount <= 0)
                {
                    self.AttackFinished = Time + 3;
                    self.AttackState = AsStraight;
                    self.TwinsAttackcount = 2;
                }
                break;
        }
    }

    internal static void RetAttackPhase1(Ent self)
    {
        switch (self.AttackState)
        {
            default:
            case AsStraight:
                self.TwinsAttackcount -= 1;
                RetLaser(self);
                self.AttackFinished = Time + 1;
                if (self.TwinsAttackcount <= 0)
                {
                    self.AttackFinished = Time + 1;
                    self.AttackState = AsDodging;
                    self.TwinsAttackcount = 4;
                }
                break;
            case AsDodging:
            {
                self.TwinsAttackcount -= 1;
                Vector3 myorg = CenterOrViewOfs(self);
                Vector3 targOrg = CenterOrViewOfs(self.Enemy);
                Vector3 dir = Normalize(targOrg - myorg);
                self.Moveto = targOrg + dir * 400;
                self.Velocity = dir * 700;
                self.AttackFinished = Time + 2;
                if (self.TwinsAttackcount <= 0)
                {
                    self.AttackFinished = Time + 5;
                    self.AttackState = AsStraight;
                    self.TwinsAttackcount = 6;
                }
                break;
            }
        }
    }

    internal static void RetAttackframe(Ent self)
    {
        if (self.Bosswave == 0)
            RetAttackPhase1(self);
        else
            RetAttackPhase2(self);
    }

    internal static void RetThink(Ent self)
    {
        self.Nextthink = Time;
        SetThink(self, RetThink);
        TwinsScript.TwinsAnim(self);
        if (self.Bosswave == 0 && self.Health <= (self.MaxHealth * 0.40f))
        {
            self.AttackFinished = Time + 2;
            SetThink(self, RetSpin);
            self.Nextthink = Time;
            return;
        }
        RetTouchframe(self);
        bool hadEnemy = (self.Enemy != World);
        PlanteraScript.BossFindTarget(self);
        if (self.Enemy && !hadEnemy)
            self.AttackFinished = Time + 6;
        self.Goalentity = TwinsScript.TwinsPickmovegoal(self);
        if (self.Moveto != Vector3.Zero && VLen(self.Origin - self.Moveto) <= 64)
            self.Moveto = Vector3.Zero;
        if (self.Enemy && Time >= self.AttackFinished)
            RetAttackframe(self);
        Vector3 goal = Vector3.Zero;
        if (self.Moveto != Vector3.Zero)
            goal = self.Moveto;
        else if (self.Enemy)
        {
            goal = CenterOrViewOfs(self.Enemy);
            float orbitRadius = 128;
            goal.X += (Cos(Time * 6) * orbitRadius);
            goal.Y += (Sin(Time * 6) * orbitRadius);
            if (self.Bosswave < 1)
                goal.Z += 200;
        }
        else if (self.Goalentity)
            goal = CenterOrViewOfs(self.Goalentity);
        else if (self.Pos1 != Vector3.Zero)
            goal = self.Pos1;
        if (goal != Vector3.Zero)
        {
            float myspeed = self.Enemy ? 400 : 200;
            if (self.Bosswave >= 1)
                myspeed *= 0.7f;
            if (StatusActive(QuakeStatusEffectId.Slowness, self))
                myspeed *= 0.5f;
            if (StatusActive(QuakeStatusEffectId.JesterSpeed, self))
                myspeed *= 1.5f;
            if (VLen(self.Velocity) <= myspeed)
                TwinsScript.TwinsMove(self, goal, myspeed, 0.1f);
            else
                TwinsScript.TwinsBrake(self, 20);
            Vector3 lookGoal = Vector3.Zero;
            if (self.Moveto != Vector3.Zero)
                lookGoal = self.Moveto;
            else if (self.Goalentity)
                lookGoal = CenterOrViewOfs(self.Goalentity);
            else
                lookGoal = goal;
            TwinsScript.TwinsSetangle(self, lookGoal);
        }
        else
            TwinsScript.TwinsBrake(self, 2);
    }

    internal static void RetPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (self.Health <= 0)
            return;
        if (self.Bosswave >= 1)
            PlaySound(self, ChVoice, "twins/hit.wav", 1, AttnBoss);
        else
            PlaySound(self, ChVoice, "eoc/pain.wav", 1, AttnBoss);
        self.PainFinished = Time + 0.1f;
    }

    internal static void GibRet(Ent self)
    {
        PlaySound(self, ChVoice, "twins/explode.wav", 1, AttnBoss);
        SetTouch(self, null);
        SendEffect(QuakeEffectId.ExplosionSmall, CenterOrViewOfs(self), Vector3.Zero, 1);
        ThrowGib(self, self, "progs/rawbone.mdl", self.Health);
    }

    internal static void RetDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                GibRet(self);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        GibRet(self);
        Delete(self);
    }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Bosswave = 0;
        actor.Skin = 1;
        actor.YawSpeed = 10;
        actor.TwinsAttackcount = 5;
        actor.Pos1 = actor.Origin;
        SetMovetype(actor, MovetypeNoclip);
        actor.Health = 3000;
        actor.ThStand = RetThink;
        actor.ThWalk = RetThink;
        actor.ThRun = RetThink;
        actor.ThPain = RetPain;
        actor.ThDie = RetDie;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "eoc/sight.wav", 1, AttnNorm);
        return true;
    }
}
