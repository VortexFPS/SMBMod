#nullable disable warnings
// Converted from common/monsters/monster/spazmatism.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class SpazmatismScript
{
    internal static void SpazBreath(Ent self)
    {
        if (Time >= self.FlySound)
        {
            self.FlySound = Time + 0.33f;
            PlaySound(self, ChWeaponA, "twins/cursed_flames.wav", 1, AttnBoss);
        }
        Vector3 ang = self.Angles;
        ang.X = -ang.X;
        MakeVectors(ang);
        Vector3 myorg = CenterOrViewOfs(self) - V(0, 0, 8);
        SendEffect(QuakeEffectId.CursedFlamejet, myorg, v_forward * 30, 3);
        TraceBox(myorg, V(-10, -10, -10), V(10, 10, 10), myorg + v_forward * 500, MoveNormal, self);
        if (trace_ent && trace_ent.Takedamage != 0 && trace_ent.Health > 0)
        {
            if (Random() <= 0.68f)
            {
                float burntime = Floor(Skill + 3 + 2 * Random());
                float curtime = StatusTime(QuakeStatusEffectId.Burning, trace_ent);
                if ((Time + burntime) > curtime)
                    StatusApply(QuakeStatusEffectId.Burning, trace_ent, Time + burntime, 0);
            }
            float damg = 4 + Random();
            TDamage(trace_ent, self, self, damg, DeathType.Spazmatism);
        }
    }

    internal static void SpazBreathLoop(Ent self)
    {
        SetThink(self, SpazBreathLoop);
        self.Nextthink = Time;
        TwinsScript.TwinsAnim(self);
        if (!self.Enemy || WasFreed(self.Enemy) || self.Enemy.Health < 1)
        {
            SetThink(self, SpazThink);
            return;
        }
        Vector3 goal = CenterOrViewOfs(self.Enemy);
        float myspeed = 150;
        if (VLen(self.Velocity) <= myspeed)
            TwinsScript.TwinsMove(self, goal, myspeed, 0.05f);
        else
            TwinsScript.TwinsBrake(self, 10);
        TwinsScript.TwinsSetangle(self, goal);
        if (Time < self.Attack2Finished)
            return;
        self.Attack2Finished = Time + 0.1f;
        self.AttackFrame += 1;
        if (self.AttackFrame > 64)
        {
            self.TwinsAttackcount = 5;
            self.AttackFinished = Time + 0.5f;
            self.AttackState = AsMissile;
            SetThink(self, SpazThink);
        }
        else if (self.AttackFrame > 8)
            SpazBreath(self);
    }

    internal static void SpazTransform(Ent self)
    {
        Vector3 oldmin = self.Mins;
        Vector3 oldmax = self.Maxs;
        SetModel(self, "progs/spazmatism.mdl");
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

    internal static void SpazSpin(Ent self)
    {
        self.Nextthink = Time;
        TwinsScript.TwinsAnim(self);
        if (Time >= self.AttackFinished)
        {
            if (self.Bosswave == 0)
            {
                SpazTransform(self);
                self.AttackFinished = Time + 2;
            }
            else
            {
                self.AttackFinished = Time + 3;
                self.AttackState = AsStraight;
                self.Avelocity = Vector3.Zero;
                self.Angles = self.Angles with { X = AngleMods(self.Angles.X) };
                SetThink(self, SpazThink);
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

    internal static void CursedFlameTouch(Ent self, Ent toucher)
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
            float efftime = Floor(Skill + 3 + 2 * Random());
            float curtime = StatusTime(QuakeStatusEffectId.Burning, toucher);
            if ((Time + efftime) > curtime)
                StatusApply(QuakeStatusEffectId.Burning, toucher, Time + efftime, 0);
        }
        PlaySound(self, ChWeaponSingle, "twins/cursed_flame_impact.wav", 1, AttnNorm);
        TeExplosion2(self.Origin, 55, 5);
        Delete(self);
    }

    internal static void SpazCursedflame(Ent self)
    {
        PlaySound(self, ChWeaponSingle, "twins/cursed_flame_fire.wav", 1, AttnBoss);
        Vector3 org = CenterOrViewOfs(self);
        float pspeed = 600;
        Ent targ = self.Enemy;
        Vector3 enemyOrg = CenterOrViewOfs(targ);
        Vector3 targOrg = AiShotlead(org, enemyOrg, targ.Velocity, pspeed);
        Vector3 dir = Normalize(targOrg - org);
        Ent newmis = LaunchSpike(self, org, dir);
        newmis.Dmg = 12;
        newmis.Velocity = dir * pspeed;
        SetTouch(newmis, CursedFlameTouch);
        newmis.Avelocity = V(180, 180, 180);
        newmis.Projectiledeathtype = DeathType.Spazmatism;
        SetModel(newmis, "progs/cursedball.mdl");
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
    }

    internal static void SpazTouch(Ent self, Ent toucher)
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
        TDamage(toucher, self, self, damage, DeathType.Spazmatism);
    }

    internal static void SpazTouchframe(Ent self)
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
                SpazTouch(self, it);
        }
    }

    internal static void SpazAttackPhase2(Ent self)
    {
        switch (self.AttackState)
        {
            default:
            case AsStraight:
                self.AttackFrame = 0;
                SetThink(self, SpazBreathLoop);
                self.Nextthink = Time;
                break;
            case AsMissile:
            {
                self.TwinsAttackcount -= 1;
                Vector3 myorg = CenterOrViewOfs(self);
                Vector3 targOrg = CenterOrViewOfs(self.Enemy);
                Vector3 dir = Normalize(targOrg - myorg);
                self.Moveto = targOrg + dir * 500;
                self.Velocity = dir * 1600;
                self.AttackFinished = Time + 2;
                if (Mod(self.TwinsAttackcount, 2) != 0)
                    PlaySound(self, ChVoice, "eoc/sight.wav", 1, AttnBoss);
                if (self.TwinsAttackcount <= 0)
                {
                    self.AttackState = AsStraight;
                    self.AttackFinished = Time + 2;
                }
                break;
            }
        }
    }

    internal static void SpazAttackPhase1(Ent self)
    {
        switch (self.AttackState)
        {
            default:
            case AsStraight:
                self.TwinsAttackcount -= 1;
                SpazCursedflame(self);
                if (Skill >= 2)
                    self.AttackFinished = Time + 1;
                else
                    self.AttackFinished = Time + 2;
                if (self.TwinsAttackcount <= 0)
                {
                    self.AttackFinished = Time + 1;
                    self.AttackState = AsDodging;
                    self.TwinsAttackcount = 5;
                }
                break;
            case AsDodging:
            {
                self.TwinsAttackcount -= 1;
                Vector3 myorg = CenterOrViewOfs(self);
                Vector3 targOrg = CenterOrViewOfs(self.Enemy);
                Vector3 dir = Normalize(targOrg - myorg);
                self.Moveto = targOrg + dir * 500;
                self.Velocity = dir * 900;
                self.AttackFinished = Time + 2;
                if (self.TwinsAttackcount <= 0)
                {
                    self.AttackFinished = Time + 5;
                    self.AttackState = AsStraight;
                    self.TwinsAttackcount = 5;
                }
                break;
            }
        }
    }

    internal static void SpazAttackframe(Ent self)
    {
        if (self.Bosswave == 0)
            SpazAttackPhase1(self);
        else
            SpazAttackPhase2(self);
    }

    internal static void SpazThink(Ent self)
    {
        self.Nextthink = Time;
        SetThink(self, SpazThink);
        TwinsScript.TwinsAnim(self);
        if (self.Bosswave == 0 && self.Health <= (self.MaxHealth * 0.40f))
        {
            self.AttackFinished = Time + 2;
            SetThink(self, SpazSpin);
            self.Nextthink = Time;
            return;
        }
        SpazTouchframe(self);
        bool hadEnemy = (self.Enemy != World);
        PlanteraScript.BossFindTarget(self);
        if (self.Enemy && !hadEnemy)
            self.AttackFinished = Time + 3;
        self.Goalentity = TwinsScript.TwinsPickmovegoal(self);
        if (self.Moveto != Vector3.Zero && VLen(self.Origin - self.Moveto) <= 64)
            self.Moveto = Vector3.Zero;
        if (self.Enemy && Time >= self.AttackFinished)
            SpazAttackframe(self);
        Vector3 goal = Vector3.Zero;
        if (self.Moveto != Vector3.Zero)
            goal = self.Moveto;
        else if (self.Enemy)
        {
            goal = CenterOrViewOfs(self.Enemy);
            float orbitRadius = 128;
            goal.X += (Sin(Time * 6) * orbitRadius);
            goal.Y += (Cos(Time * 6) * orbitRadius);
            goal.Z += 200;
        }
        else if (self.Goalentity)
            goal = CenterOrViewOfs(self.Goalentity);
        else if (self.Pos1 != Vector3.Zero)
            goal = self.Pos1;
        if (goal != Vector3.Zero)
        {
            float myspeed = self.Enemy ? 500 : 200;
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

    internal static void SpazPain(Ent self, Ent attacker, float damage, string deathtype)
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

    internal static void GibSpaz(Ent self)
    {
        PlaySound(self, ChVoice, "twins/explode.wav", 1, AttnBoss);
        SetTouch(self, null);
        SendEffect(QuakeEffectId.ExplosionSmall, CenterOrViewOfs(self), Vector3.Zero, 1);
        ThrowGib(self, self, "progs/rawbone.mdl", self.Health);
    }

    internal static void SpazDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                GibSpaz(self);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        GibSpaz(self);
        Delete(self);
    }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Bosswave = 0;
        actor.Skin = 2;
        actor.YawSpeed = 10;
        actor.TwinsAttackcount = 5;
        actor.Pos1 = actor.Origin;
        SetMovetype(actor, MovetypeNoclip);
        actor.Health = 3200;
        actor.ThStand = SpazThink;
        actor.ThWalk = SpazThink;
        actor.ThRun = SpazThink;
        actor.ThPain = SpazPain;
        actor.ThDie = SpazDie;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "eoc/sight.wav", 1, AttnNorm);
        return true;
    }
}
