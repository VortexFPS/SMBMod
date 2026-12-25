#nullable disable warnings
// Converted from common/monsters/monster/eow.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class EowScript
{
    internal const float AttnEow = 0.5f;
    internal const int ClipgroupEow = 21;

    internal static void EowSetangle(Ent self, Ent targ, float angspeed)
    {
        Vector3 myorg = CenterOrViewOfs(self);
        Vector3 targorg = CenterOrViewOfs(targ);
        Vector3 ideal = VecToAngles(Normalize(targorg - myorg));
        if (self.Angles == ideal)
            return;
        ideal -= self.Angles;
        self.Angles = self.Angles with { X = self.Angles.X + Bound(-angspeed, AngleMods(ideal.X), angspeed) };
        self.Angles = self.Angles with { Y = self.Angles.Y + Bound(-angspeed, AngleMods(ideal.Y), angspeed) };
        self.Angles = self.Angles with { Z = self.Angles.Z + Bound(-angspeed, AngleMods(ideal.Z), angspeed) };
    }

    internal static void EowMovetogoal(Ent self, float movespeed)
    {
        EowSetangle(self, self.Goalentity, 8);
        Vector3 ang = self.Angles;
        ang.X = -ang.X;
        MakeVectors(ang);
        self.Velocity = v_forward * movespeed + v_up * (Sin(Time) * (movespeed * 0.5f));
    }

    internal static void EowFindTarget(Ent self)
    {
        if (self.Enemy.Health <= 0 || (Coop && Random() < 0.02f))
            self.Enemy = World;
        if (!self.Enemy)
        {
            RandomSelectionInit();
            if (self.Charmed)
            {
                foreach (Ent it in EntitiesWithFlags(static e => (int)e.Flags, FlMonster))
                {
                    if (it != self && self.Enemy != it && it.Health > 0 && (it.Flags & FlNotarget) == 0 && !it.Charmed)
                        RandomSelectionAdd(it, 1, 1);
                }
            }
            else
            {
                foreach (Ent it in Clients())
                {
                    if (!(IsPlayer(it) && it.Health > 0 && (it.Flags & FlNotarget) == 0))
                        continue;
                    RandomSelectionAdd(it, 1, 1);
                }
            }
            self.Enemy = RandomSelectionEnt;
        }
    }

    internal static void EowHeadFrame(Ent self)
    {
        EowFindTarget(self);
        if (self.Enemy)
            self.Goalentity = self.Enemy;
        else if (self.Charmer)
            self.Goalentity = self.Charmer;
        else if (!BoxesOverlap(self.Absmin, self.Absmax, World.Mins, World.Maxs))
            self.Goalentity = World;
        else
            self.Goalentity = self.EowPrev;
        for (Ent ent = self.EowNext; ent; ent = ent.EowNext)
            ent.Enemy = self.Enemy;
        float movespeed = self.Enemy ? 500 : 400;
        EowMovetogoal(self, movespeed);
        if (Time > self.IdleFinished)
        {
            PlaySound(self, ChShots, "eow/dig.wav", 1, AttnEow);
            if (self.Enemy)
            {
                float digrate = 0.8f;
                float mydist = VLen2(self.Enemy.Origin - self.Origin);
                if (mydist >= 1000000)
                    digrate = 0.6f;
                else if (mydist >= 250000)
                    digrate = 0.4f;
                else
                    digrate = 0.2f;
                self.IdleFinished = Time + digrate;
            }
            else
                self.IdleFinished = Time + 1;
        }
    }

    internal static void EowMoveLoop(Ent self)
    {
        if (!IsMonster(self))
            return;
        SetThink(self, EowMoveLoop);
        self.Nextthink = Time;
        if (!self.EowPrev && Time >= self.EowLastthink)
        {
            float dt = FramePeriod;
            float segments = 1;
            for (Ent ent = self.EowNext; ent; ent = ent.EowNext)
                segments += 1;
            if (segments < 10)
                dt *= 0.5f;
            self.EowLastthink = Time + dt;
            EowHeadFrame(self);
        }
        EowHitboxProc(self);
    }

    internal static void EowPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (self.Health <= 0)
            return;
        PlaySound(self, ChVoice, "eow/pain.wav", 1, AttnNorm);
        self.PainFinished = Time + 0.2f;
    }

    internal static void EowHitboxTouch(Ent self, Ent toucher)
    {
        if ((toucher.Flags & FlProjectile) != 0)
            return;
        if (Time < toucher.HurtAntispam)
            return;
        if (toucher.Takedamage == 0 || !DamageValidTarget(toucher, self))
            return;
        if (toucher == self || toucher.Owner == self)
            return;
        toucher.HurtAntispam = Time + 0.2f;
        float damage = 15;
        if (!self.EowPrev)
            damage = 20;
        TDamage(toucher, self, self, damage, DeathType.Eow);
    }

    internal static void EowSpitTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (toucher.Solid == SolidTrigger)
            return;
        if (toucher.Takedamage != 0)
        {
            TDamage(toucher, self, self.Owner, 10, self.Projectiledeathtype);
            PlaySound(self, ChWeaponSingle, "zombie/z_hit.wav", 1, AttnNorm);
            Delete(self);
            return;
        }
        PlaySound(self, ChWeaponSingle, "zombie/z_miss.wav", 1, AttnNorm);
        self.Velocity = Vector3.Zero;
        self.Avelocity = Vector3.Zero;
        SetThink(self, Delete);
        self.Nextthink = Time;
        SetTouch(self, null);
    }

    internal static void EowSpit(Ent self, Ent targ)
    {
        Vector3 org = self.Origin;
        Vector3 dir = Normalize(targ.Origin - org);
        PlaySound(self, ChWeaponSingle, "eow/spit.wav", 1, AttnNorm);
        Ent newmis = SpawnEntity();
        newmis.Classname = "eow_spit";
        newmis.Flags = FlProjectile;
        newmis.Owner = self;
        newmis.Realowner = self;
        SetMovetype(newmis, MovetypeFlymissile);
        newmis.Solid = SolidBbox;
        newmis.Projectiledeathtype = DeathType.Eow;
        newmis.Clipgroup = self.Clipgroup;
        newmis.Velocity = dir * 500;
        SetTouch(newmis, EowSpitTouch);
        newmis.Nextthink = Time + 5;
        SetThink(newmis, Delete);
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        SetOrigin(newmis, org);
        Push(Lists.Projectiles, newmis);
        CsqcProjectile(newmis, true, QuakeProjectileId.EowSpit, true);
    }

    internal static void EowHitboxProc(Ent self)
    {
        Ent targ = self.EowPrev;
        if (targ)
        {
            Vector3 aimangle = AimVec(self.Origin, targ.Origin);
            MakeVectors(aimangle);
            SetOrigin(self, targ.Origin + v_forward * -self.Maxs.Z);
            EowSetangle(self, targ, 1);
        }
        if (Skill >= 2 && !self.Charmed && Time >= self.AttackFinished && self.Enemy && self.EowNext)
        {
            Ent targ2 = TCheckclient(self);
            if (targ2 && Random() < 0.04f && VLen(self.Origin - targ2.Origin) <= 2000)
            {
                EowSpit(self, targ2);
                self.AttackFinished = Time + 3 + Random() * 3;
            }
            else
                self.AttackFinished = Time + 0.5f;
        }
        Vector3 emin = self.Absmin;
        Vector3 emax = self.Absmax;
        emin -= V(1, 1, 1);
        emax += V(1, 1, 1);
        foreach (Ent it in InBox(emin, emax))
        {
            if (!(it != self && !Equals(it.Clipgroup, self.Clipgroup)))
                continue;
            if (it.MoveNomonsters != MoveNomonsters && it.MoveNomonsters != MoveWorldonly)
                EowHitboxTouch(self, it);
        }
    }

    internal static Ent EowGethead(Ent self)
    {
        Ent head = self;
        for (Ent ent = self.EowPrev; ent; ent = ent.EowPrev)
            head = ent;
        return head;
    }

    internal static Ent EowGettail(Ent self)
    {
        Ent tail = self;
        for (Ent ent = self.EowNext; ent; ent = ent.EowNext)
            tail = ent;
        return tail;
    }

    internal static void EowPartSetup(Ent self)
    {
        Ent head = EowGethead(self);
        Ent tail = EowGettail(self);
        Vector3 oldmin = self.Mins;
        Vector3 oldmax = self.Maxs;
        if (tail == self)
            SetModel(self, "progs/eow_tail.mdl");
        else if (head == self)
            SetModel(self, "progs/eow_head.mdl");
        else
            SetModel(self, "progs/eow_body.mdl");
        SetSize(self, oldmin, oldmax);
    }

    internal static void EowSplitup(Ent self)
    {
        if (self.EowPrev)
        {
            Ent prev = self.EowPrev;
            prev.EowNext = World;
            if (prev.EowPrev)
                EowPartSetup(prev);
            else
            {
                prev.Health = 0;
                Killed(prev, prev, prev, DeathType.Generic);
            }
        }
        if (self.EowNext)
        {
            Ent next = self.EowNext;
            next.EowPrev = World;
            if (next.EowNext)
                EowPartSetup(next);
            else
            {
                next.Health = 0;
                Killed(next, next, next, DeathType.Generic);
            }
        }
    }

    internal static void EowDeath(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        EowSplitup(self);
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
        TeBlood(self.Origin, self.Velocity, 10);
        PlaySound(self, ChVoice, "eow/death.wav", 1, AttnNorm);
        SetThink(self, Delete);
        self.Nextthink = Time;
    }

    internal static bool SetupEaterPart(QuakeMonsterScript? self, Ent actor)
    {
        if (actor.Scale == 0)
            actor.Scale = 1;
        actor.Health = 100;
        SetMovetype(actor, MovetypeNoclip);
        if (actor.Clipgroup is null)
            actor.Clipgroup = ClipgroupEow;
        actor.ThStand = EowMoveLoop;
        actor.ThWalk = EowMoveLoop;
        actor.ThRun = EowMoveLoop;
        actor.ThDie = EowDeath;
        actor.ThPain = EowPain;
        actor.YawSpeed = 5;
        return true;
    }

    internal static void SpawnMonsterEow(Ent self) { MonsterStart(self, true, Monsters.EaterOfWorlds); }

    internal static bool SetupEaterOfWorlds(QuakeMonsterScript? self, Ent actor)
    {
        if (actor.Charmed)
            actor.Scale = 0.5f;
        QuakeMonsterScript? mon = Monsters.EaterPart;
        Ent prev = World;
        float segments = Rint(72 * (actor.Scale != 0 ? actor.Scale : 1));
        for (int j = 0; j <= segments; j += 1)
        {
            Ent part = ControllerCreate(actor, SpawnEntity(), mon);
            if (j == segments)
                SetModel(part, "progs/eow_tail.mdl");
            else if (j == 0)
                SetModel(part, "progs/eow_head.mdl");
            else
                SetModel(part, "progs/eow_body.mdl");
            SetSize(part, mon.Mins * part.Scale, mon.Maxs * part.Scale);
            Vector3 org = prev ? prev.Origin - (V(0, 0, 1) * mon.Maxs.Z) : actor.Origin;
            SetOrigin(part, org);
            part.EowPrev = prev;
            if (prev)
                prev.EowNext = part;
            prev = part;
        }
        return true;
    }
}
