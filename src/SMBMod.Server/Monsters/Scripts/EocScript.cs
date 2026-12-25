#nullable disable warnings
// Converted from common/monsters/monster/eoc.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class EocScript
{
    internal static void EocAnim(Ent self)
    {
        if (Time < self.AnimFinished)
            return;
        self.AnimFinished = Time + FramePeriod;
        float framecount = 19;
        if (self.Bosswave >= 1)
            framecount = 3;
        self.Walkframe += 1;
        if (self.Walkframe > framecount)
            self.Walkframe = 0;
        self.Frame = self.Walkframe;
    }

    internal static bool EOCFireBaby(Ent self, Vector3 dir)
    {
        if (QueryMinionactive(self) <= 0)
            return false;
        Vector3 org = CenterOrViewOfs(self) + dir * 64;
        bool haveSpace = FindMinionspace(org);
        if (haveSpace)
        {
            Ent pet = MinionSpawn(self, org, SpawnEntity("monster"), Monsters.DemonEye);
            pet.Velocity = dir * (Random() * 400) + RandomVec() * 70;
            pet.Angles = VecToAngles(dir);
            pet.Health = Min(pet.Health, 10);
            pet.MaxHealth = pet.Health;
            pet.Skin = 5;
            pet.Scale = 0.5f;
            SetSize(pet, pet.Mins * pet.Scale, pet.Maxs * pet.Scale);
            return true;
        }
        return false;
    }

    internal static void EocTransform(Ent self)
    {
        Vector3 oldmin = self.Mins;
        Vector3 oldmax = self.Maxs;
        SetModel(self, "progs/eoc_p2.mdl");
        SetSize(self, oldmin, oldmax);
        PlaySound(self, ChVoice, "eoc/sight.wav", 1, AttnBoss);
        self.Bosswave = 1;
        if (Skill >= 1)
        {
            Vector3 myorg = CenterOrViewOfs(self);
            float petcount = Rint(Random() * 6);
            for (int j = 1; j < petcount; j += 1)
            {
                Vector3 targOrg = RandomVec() * 200;
                EOCFireBaby(self, Normalize(targOrg - myorg));
            }
        }
        Broadcast("eoc_gibsplash", self.Origin, self.Health);
    }

    internal static void EocSetangle(Ent self, Vector3 goal)
    {
        Vector3 myorg = CenterOrViewOfs(self);
        Vector3 ideal = VecToAngles(Normalize(goal - myorg));
        if (self.Angles == ideal)
            return;
        float angspeed = self.YawSpeed;
        ideal -= self.Angles;
        self.Angles = self.Angles with { X = self.Angles.X + Bound(-angspeed, AngleMods(ideal.X), angspeed) };
        self.Angles = self.Angles with { Y = self.Angles.Y + Bound(-angspeed, AngleMods(ideal.Y), angspeed) };
        self.Angles = self.Angles with { Z = self.Angles.Z + Bound(-angspeed, AngleMods(ideal.Z), angspeed) };
    }

    internal static Ent EocPickmovegoal(Ent self)
    {
        if (self.Enemy)
            return self.Enemy;
        else if (self.Charmer)
            return self.Charmer;
        else if (self.Movetarget)
            return self.Movetarget;
        else if (self.Goalentity.Classname != "path_corner")
            return World;
        return self.Goalentity;
    }

    internal static void EocAttackframe(Ent self)
    {
        switch (self.AttackState)
        {
            default:
            case AsStraight:
                if (self.Bosswave < 1)
                {
                    self.EocAttackcount -= 1;
                    self.AttackFinished = Time + 1.5f;
                    Vector3 myorg = CenterOrViewOfs(self);
                    Vector3 targOrg = CenterOrViewOfs(self.Enemy);
                    Vector3 dir = Normalize(targOrg - myorg);
                    if (EOCFireBaby(self, dir))
                        PlaySound(self, ChVoice, "eoc/spit.wav", 1, AttnBoss);
                }
                if (self.EocAttackcount <= 0)
                {
                    self.AttackFinished = Time + 5;
                    self.AttackState = AsDodging;
                    self.EocAttackcount = 3;
                }
                break;
            case AsDodging:
            {
                self.EocAttackcount -= 1;
                Vector3 myorg = CenterOrViewOfs(self);
                Vector3 targOrg = CenterOrViewOfs(self.Enemy);
                Vector3 dir = Normalize(targOrg - myorg);
                self.Moveto = targOrg + dir * 200;
                self.Velocity = dir * 600;
                if (self.Bosswave >= 1)
                    PlaySound(self, ChVoice, "eoc/sight.wav", 1, AttnBoss);
                self.AttackFinished = Time + 2;
                if (self.EocAttackcount <= 0)
                {
                    self.AttackFinished = Time + 5;
                    if (self.Bosswave < 1)
                        self.AttackState = AsStraight;
                    else if (Skill >= 2)
                    {
                        self.AttackState = AsMissile;
                        self.AttackFinished = Time + 2;
                    }
                    else
                        self.AttackState = AsDodging;
                    self.EocAttackcount = 3;
                }
                break;
            }
            case AsMissile:
            {
                self.EocAttackcount -= 1;
                Vector3 myorg = CenterOrViewOfs(self);
                Vector3 targOrg = CenterOrViewOfs(self.Enemy);
                targOrg += RandomVec() * 250;
                Vector3 dir = Normalize(targOrg - myorg);
                self.Moveto = targOrg + dir * 150;
                self.Velocity = dir * 1200;
                float chargerate = 0.7f * Bound(0.4f, 3 * (self.Health / self.MaxHealth), 1);
                self.AttackFinished = Time + (2 * chargerate);
                PlaySound(self, ChVoice, "eoc/charge.wav", 1, AttnBoss);
                self.EocDashtime = self.AttackFinished;
                if (self.EocAttackcount <= 0)
                {
                    self.EocAttackcount = 3;
                    if (self.Health > (self.MaxHealth * 0.30f))
                    {
                        self.AttackState = AsDodging;
                        self.AttackFinished = Time + 3;
                    }
                    else
                    {
                        self.AttackState = AsMissile;
                        self.AttackFinished = Time + (3 * chargerate);
                    }
                }
                break;
            }
        }
    }

    internal static void EocTouch(Ent self, Ent toucher)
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
        float damage = 15 + (Random() * 4) + (Random() * 2);
        if (self.Bosswave >= 1)
            damage *= 2;
        TDamage(toucher, self, self, damage, DeathType.Eoc);
    }

    internal static void EocTouchframe(Ent self)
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
                EocTouch(self, it);
        }
    }

    internal static void EocMove(Ent self, Vector3 goal, float velmax, float turnrate)
    {
        float vel = VLen(self.Velocity);
        if (vel == 0)
            vel = 1;
        Vector3 newdir = AiSteerto(self, goal, turnrate);
        self.Velocity = newdir * vel;
        AiAccelerate(self, FrameTime, Normalize(self.Velocity), vel, velmax, 0.25f);
    }

    internal static void EocBrake(Ent self, float brakespeed)
    {
        Vector3 dir = Normalize(self.Velocity);
        brakespeed = Max(0, VLen(self.Velocity) - brakespeed);
        self.Velocity = dir * brakespeed;
    }

    internal static void EocSpin(Ent self)
    {
        self.Nextthink = Time;
        EocAnim(self);
        if (Time >= self.AttackFinished)
        {
            if (self.Bosswave == 0)
            {
                EocTransform(self);
                self.AttackFinished = Time + 2;
            }
            else
            {
                self.AttackFinished = Time + 3;
                self.AttackState = AsDodging;
                self.Avelocity = Vector3.Zero;
                self.Angles = self.Angles with { X = AngleMods(self.Angles.X) };
                SetThink(self, EocThink);
                ModelUpdate(self);
                return;
            }
        }
        if (VLen(self.Velocity) > 0)
            EocBrake(self, 5);
        if (self.Bosswave < 1)
            self.Avelocity = self.Avelocity with { X = Min(self.Avelocity.X + 360 * FrameTime, 540) };
        else
            self.Avelocity = self.Avelocity with { X = Max(0, self.Avelocity.X - 420 * FrameTime) };
        ModelUpdate(self);
    }

    internal static void EocThink(Ent self)
    {
        self.Nextthink = Time;
        SetThink(self, EocThink);
        EocAnim(self);
        float threshold = (Skill >= 2) ? 0.65f : 0.5f;
        if (self.Bosswave == 0 && self.Health <= (self.MaxHealth * threshold))
        {
            self.AttackFinished = Time + 3;
            SetThink(self, EocSpin);
            self.Nextthink = Time;
            ModelUpdate(self);
            return;
        }
        EocTouchframe(self);
        bool hadEnemy = (self.Enemy != World);
        PlanteraScript.BossFindTarget(self);
        if (self.Enemy && !hadEnemy)
            self.AttackFinished = Time + 5;
        self.Goalentity = EocPickmovegoal(self);
        if (self.Moveto != Vector3.Zero && VLen(self.Origin - self.Moveto) <= 64)
            self.Moveto = Vector3.Zero;
        if (self.Enemy && Time >= self.AttackFinished)
            EocAttackframe(self);
        if (Time > self.EocDashtime)
            self.Effects &= ~EfAftereffect;
        else
            self.Effects |= EfAftereffect;
        Vector3 goal = Vector3.Zero;
        if (self.Moveto != Vector3.Zero)
            goal = self.Moveto;
        else if (self.Enemy)
        {
            goal = CenterOrViewOfs(self.Enemy);
            float orbitRadius = 128;
            goal.X += (Cos(Time * 2) * orbitRadius);
            goal.Y += (Sin(Time * 2) * orbitRadius);
            goal.Z += 200;
        }
        else if (self.Goalentity)
            goal = CenterOrViewOfs(self.Goalentity);
        else if (self.Pos1 != Vector3.Zero)
            goal = self.Pos1;
        if (goal != Vector3.Zero)
        {
            float myspeed = self.Enemy ? 200 : 100;
            if (Skill >= 1)
                myspeed *= 1.5f;
            if (StatusActive(QuakeStatusEffectId.Slowness, self))
                myspeed *= 0.5f;
            if (StatusActive(QuakeStatusEffectId.JesterSpeed, self))
                myspeed *= 1.5f;
            if (VLen(self.Velocity) <= myspeed)
                EocMove(self, goal, myspeed, 0.05f);
            else
                EocBrake(self, 20);
            Vector3 lookGoal = Vector3.Zero;
            if (self.Moveto != Vector3.Zero)
                lookGoal = self.Moveto;
            else if (self.Goalentity)
                lookGoal = CenterOrViewOfs(self.Goalentity);
            else
                lookGoal = goal;
            EocSetangle(self, lookGoal);
        }
        else
            EocBrake(self, 1.5f);
        ModelUpdate(self);
    }

    internal static void EocPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (self.Health <= 0)
            return;
        PlaySound(self, ChVoice, "eoc/pain.wav", 1, AttnBoss);
        self.PainFinished = Time + 0.2f;
    }

    internal static void GibEoc(Ent self)
    {
        PlaySound(self, ChVoice, "eoc/death.wav", 1, AttnBoss);
        SetTouch(self, null);
        Broadcast("eoc_gibsplash", self.Origin, self.Health);
        ThrowGib(self, self, "progs/rawbone.mdl", self.Health);
    }

    internal static void EocDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                GibEoc(self);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        GibEoc(self);
        Delete(self);
    }

    internal static void SpawnMonsterEoc(Ent self) { MonsterStart(self, true, Monsters.EyeOfCthulhu); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (actor.MinionMaxcount == 0)
            actor.MinionMaxcount = 9;
        actor.Bosswave = 0;
        actor.Skin = 0;
        actor.YawSpeed = 10;
        actor.EocAttackcount = 3;
        actor.Pos1 = actor.Origin;
        SetMovetype(actor, MovetypeNoclip);
        actor.Health = 3640;
        actor.ThStand = EocThink;
        actor.ThWalk = EocThink;
        actor.ThRun = EocThink;
        actor.ThPain = EocPain;
        actor.ThDie = EocDie;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "eoc/sight.wav", 1, AttnBoss);
        return true;
    }
}
