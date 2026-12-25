#nullable disable warnings
// Converted from common/monsters/monster/destroyer.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class DestroyerScript
{
    internal const float AttnDestroyer = 0.2f;
    internal const int ClipgroupDestroyer = 20;

    internal static void DesSetangle(Ent self)
    {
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

    internal static void DesMovetogoal(Ent self, float movespeed)
    {
        DesSetangle(self);
        Vector3 ang = self.Angles;
        ang.X = -ang.X;
        MakeVectors(ang);
        self.Velocity = v_forward * movespeed + v_up * (Sin(Time) * movespeed);
    }

    internal static void DesMoveLoop(Ent self)
    {
        if (!IsMonster(self))
            return;
        SetThink(self, DesMoveLoop);
        self.Nextthink = Time + FramePeriod;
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
        if (self.Enemy)
            self.Goalentity = self.Enemy;
        else if (self.Charmer)
            self.Goalentity = self.Charmer;
        else if (!BoxesOverlap(self.Absmin, self.Absmax, World.Mins, World.Maxs))
            self.Goalentity = World;
        else
            self.Goalentity = self.DesPrev;
        float movespeed = self.Enemy ? 400 : 300;
        DesMovetogoal(self, movespeed);
        if (Time > self.IdleFinished)
        {
            PlaySound(self, ChShots, "destroyer/dig.wav", 1, AttnDestroyer);
            if (self.Enemy)
            {
                float digrate = 0.8f;
                float mydist = VLen2(self.Enemy.Origin - self.Origin);
                if (mydist >= Pow(1000, 2))
                    digrate = 0.5f;
                else if (mydist >= Pow(500, 2))
                    digrate = 0.2f;
                else
                    digrate = 0.1f;
                self.IdleFinished = Time + digrate;
            }
            else
                self.IdleFinished = Time + 1;
        }
    }

    internal static void DesPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        SpamSound(self, ChVoice, "destroyer/hit", 1, AttnNorm);
        if (self.Classname != "monster_hitbox" || !self.DesNext)
            return;
        if (self.Skin == 1 || self.Realowner.Charmed)
            return;
        if (Random() < 0.1f && CheckPvs(self.Origin, attacker))
        {
            TraceBox(self.Origin, Monsters.Probe.Mins, Monsters.Probe.Maxs, self.Origin, MoveNomonsters, self);
            if (trace_startsolid)
                return;
            self.Skin = 1;
            MinionSpawn(self.Realowner, self.Origin, SpawnEntity("monster"), Monsters.Probe);
        }
    }

    internal static void DesHitboxTouch(Ent self, Ent toucher)
    {
        Ent own = (self.Classname == "monster_hitbox") ? self.Realowner : self;
        if (toucher.Monsterdef == Monsters.Probe)
            return;
        if ((toucher.Flags & FlProjectile) != 0)
            return;
        if (Time < toucher.HurtAntispam)
            return;
        if (toucher.Takedamage == 0 || !DamageValidTarget(toucher, own))
            return;
        if (toucher == own || toucher.Owner == own)
            return;
        toucher.HurtAntispam = Time + 0.2f;
        float damage = 30;
        if (self.Classname != "monster_hitbox")
            damage = 120;
        TDamage(toucher, self, own, damage, DeathType.Destroyer);
    }

    internal static void DesHitboxProc(Ent self)
    {
        if (self.Realowner.Health < 1 || !self.Realowner || WasFreed(self.Realowner))
        {
            Delete(self);
            return;
        }
        SetThink(self, DesHitboxProc);
        self.Nextthink = Time;
        if (Skill >= 2 && self.Skin != 1 && !self.Realowner.Charmed && Time >= self.AttackFinished && self.Realowner.Enemy)
        {
            Ent client = TCheckclient(self);
            if (client && Random() < 0.04f && VLen(self.Origin - client.Origin) <= 2000)
            {
                Ent newmis = EnforcerScript.LaunchLaser(self.Realowner, self.Origin, client.Origin - self.Origin);
                newmis.Projectiledeathtype = DeathType.Destroyer;
                PlaySound(self, ChWeaponSingle, "destroyer/laser_fire.wav", 1, AttnNorm);
                self.AttackFinished = Time + 1 + Random() * 3;
            }
            else
                self.AttackFinished = Time + 0.1f;
        }
        Ent targ = self.DesPrev;
        Vector3 aimangle = AimVec(self.Origin, targ.Origin);
        MakeVectors(aimangle);
        SetOrigin(self, targ.Origin + v_forward * -self.Maxs.Z);
        self.YawSpeed = 2;
        self.Goalentity = targ;
        DesSetangle(self);
        Vector3 emin = self.Absmin;
        Vector3 emax = self.Absmax;
        emin -= V(1, 1, 1);
        emax += V(1, 1, 1);
        foreach (Ent it in InBox(emin, emax))
        {
            if (it == self)
                continue;
            if (it.MoveNomonsters != MoveNomonsters && it.MoveNomonsters != MoveWorldonly)
                DesHitboxTouch(self, it);
        }
    }

    internal static Ent DesSpawnPart(Ent self, Ent prev, string partmdl)
    {
        QuakeMonsterScript? mon = self.Monsterdef;
        Ent ent = SpawnEntity();
        ent.Classname = "monster_hitbox";
        ent.Owner = self;
        ent.Realowner = self;
        ent.DesPrev = prev;
        ent.Clipgroup = self.Clipgroup;
        ent.Takedamage = DamageAim;
        ent.Solid = SolidBbox;
        ent.Scale = self.Scale;
        ent.ThPain = DesPain;
        ent.Colormod = self.Colormod;
        SetModel(ent, partmdl);
        SetSize(ent, mon.Mins * ent.Scale, mon.Maxs * ent.Scale);
        ent.Angles = self.Angles;
        SetOrigin(ent, prev.Origin - (V(0, 0, 1) * mon.Maxs.Z));
        SetThink(ent, DesHitboxProc);
        ent.Nextthink = Time;
        prev.DesNext = ent;
        return ent;
    }

    internal static void DesSpawnBody(Ent self)
    {
        Ent ent = self;
        float segments = Rint(80 * (self.Scale != 0 ? self.Scale : 1));
        for (int j = 0; j <= segments; j += 1)
            ent = DesSpawnPart(self, ent, "progs/destroyer_body.mdl");
        ent = DesSpawnPart(self, ent, "progs/destroyer_tail.mdl");
        ent.DesNext = World;
        self.DesPrev = ent;
    }

    internal static void DesPartExplode(Ent self)
    {
        TeExplosion(self.Origin);
        PlaySound(self, ChVoice, "destroyer/explode.wav", 1, AttnDestroyer);
        Delete(self);
    }

    internal static void DesDeath(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledInvoked:
                for (Ent ent = self; ent; ent = ent.DesNext)
                {
                    FxInvoked(ent);
                    SetThink(ent, Delete);
                    ent.Nextthink = Time;
                    ent.Solid = SolidNot;
                    ent.Takedamage = DamageNo;
                    ent.Velocity = Vector3.Zero;
                }
                return;
        }
        float segments = 1;
        for (Ent ent = self; ent; ent = ent.DesNext)
        {
            ent.Velocity = Vector3.Zero;
            SetThink(ent, DesPartExplode);
            ent.Nextthink = Time + (0.1f * segments);
            SetTouch(ent, null);
            ent.Takedamage = DamageNo;
            ent.Solid = SolidNot;
            ent.Skin = 1;
            segments += 1;
        }
    }

    internal static void SpawnMonsterDestroyer(Ent self) { MonsterStart(self, true, Monsters.Destroyer); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (actor.Charmed)
            actor.Scale = 0.5f;
        if (actor.Scale == 0)
            actor.Scale = 1;
        actor.Health = 20000;
        actor.Gibhealth = 0;
        SetMovetype(actor, MovetypeNoclip);
        if (actor.Clipgroup is null)
            actor.Clipgroup = ClipgroupDestroyer;
        actor.ThStand = DesMoveLoop;
        actor.ThWalk = DesMoveLoop;
        actor.ThRun = DesMoveLoop;
        actor.ThDie = DesDeath;
        actor.ThPain = DesPain;
        actor.YawSpeed = 5;
        DesSpawnBody(actor);
        return true;
    }
}
