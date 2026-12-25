#nullable disable warnings
// Converted from common/monsters/monster/plantera.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class PlanteraScript
{
    internal const int AnimPlantera = 0;
    internal const int PlanteraClaw = 1;
    internal const int PlanteraGrabber = 2;

    internal static bool PlanteraCheckAttack(Ent self)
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
            chance = 0.2f;
        else if (self.EnemyRange == RangeMid)
            chance = 0.6f;
        if (Time > self.Attack2Finished && Random() < chance)
        {
            self.Attack2Finished = Time + 3 + (Random() * 3);
            PlanteraSecondary(self);
        }
        if (Time > self.AttackFinished && self.ThMissile is not null)
        {
            if (Infront(self, targ))
                self.StartMissile();
        }
        return false;
    }

    internal static void PlanteraSpikeTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (Time >= self.PainFinished && toucher.Takedamage == 0 && !self.Silent)
        {
            self.PainFinished = Time + 0.2f;
            PlaySound(self, ChShots, "break/wood_i4.wav", 1, AttnNorm);
        }
    }

    internal static void PlanteraSpikeThink(Ent self)
    {
        if (Time > self.Count)
        {
            SendEffect(QuakeEffectId.TeWizspike, self.Origin, Vector3.Zero, 1);
            Delete(self);
            return;
        }
        self.Nextthink = Time;
        bool didhit = false;
        foreach (Ent it in InRadius(self.Origin, self.Cnt))
        {
            if (!(it.Takedamage != 0 && it != self.Owner))
                continue;
            if (SameClipgroup(it, self))
                continue;
            if (Time < it.PlanteraSpikeDmgtime)
                continue;
            float damg = (self.Dmg != 0 ? self.Dmg : 30);
            SpawnTouchblood(self, damg, it);
            TDamage(it, self, self.Owner, damg, self.Projectiledeathtype);
            didhit = true;
            it.PlanteraSpikeDmgtime = Time + 1;
        }
        if (didhit && Time >= self.Delay)
        {
            self.Delay = Time + 0.2f;
            PlaySound(self, ChShots, "break/wood_i3.wav", 1, AttnNorm);
        }
    }

    internal static Ent PlanteraSpikeAttack(Ent self, Vector3 org, Vector3 dir)
    {
        Ent missile = SpawnEntity();
        missile.Flags = FlProjectile;
        missile.Owner = self;
        missile.Realowner = self;
        SetMovetype(missile, MovetypeBounce);
        missile.Solid = SolidTrigger;
        missile.Projectiledeathtype = DeathType.Plantera;
        missile.Cnt = 20;
        missile.Clipgroup = self.Clipgroup;
        missile.Classname = "thornball";
        missile.Dmg = 40;
        missile.Bouncefactor = 0.7f;
        missile.Bouncestop = 0.075f;
        missile.Velocity = dir * 200;
        missile.Velocity = missile.Velocity with { Z = missile.Velocity.Z + 200 };
        missile.Avelocity = V(300, 300, 300);
        missile.Angles = VecToAngles(missile.Velocity);
        SetTouch(missile, PlanteraSpikeTouch);
        missile.Count = Time + 10;
        missile.Nextthink = Time;
        SetThink(missile, PlanteraSpikeThink);
        SetSize(missile, V(-10, -10, -10), V(10, 10, 10));
        SetOrigin(missile, org);
        Push(Lists.Projectiles, missile);
        CsqcProjectile(missile, true, QuakeProjectileId.Thornball, true);
        return missile;
    }

    internal static void PlanteraSporeTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (toucher.Solid == SolidTrigger)
            return;
        float contents = PointContents(self.Origin);
        if (contents == ContentSky || contents == ContentWater)
        {
            Delete(self);
            return;
        }
        if (toucher.Takedamage != 0)
        {
            float damg = (self.Dmg != 0 ? self.Dmg : 9);
            TDamage(toucher, self, self.Owner, damg, self.Projectiledeathtype);
        }
        SendEffect(QuakeEffectId.TeWizspike, self.Origin, Vector3.Zero, 1);
        Delete(self);
    }

    internal static void PlanteraSporeThink(Ent self)
    {
        if (Time >= self.Count)
        {
            Delete(self);
            return;
        }
        Ent targ = self.Owner.Enemy;
        if (targ && VLen(self.Velocity) > 0)
        {
            float oldz = self.Velocity.Z;
            float vel = VLen(Vec2(self.Velocity));
            Vector3 vtemp = CenterOrViewOfs(targ);
            Vector3 dir = Normalize(vtemp - self.Origin);
            if (vel > 250)
                vel -= 0.25f * FrameTime;
            self.Velocity = dir * Max(vel, 250);
            self.Velocity = self.Velocity with { Z = oldz };
        }
        self.Nextthink = Time;
    }

    internal static void PlanteraSporeAttack(Ent self)
    {
        PlaySound(self, ChWeaponSingle, "plantera/seed_fire.wav", 1, AttnBoss);
        Vector3 org = CenterOrViewOfs(self);
        Vector3 dir = Normalize(self.Enemy.Origin - self.Origin);
        float maxflames = 1;
        for (int j = 0; j < maxflames; j += 1)
        {
            Ent newmis = LaunchSpike(self, org, Vector3.Zero);
            newmis.Projectiledeathtype = DeathType.Plantera;
            newmis.Dmg = 50;
            newmis.Classname = "spore";
            SetTouch(newmis, PlanteraSporeTouch);
            SetModel(newmis, "progs/plantera_spore.mdl");
            SetSize(newmis, Vector3.Zero, Vector3.Zero);
            SetThink(newmis, PlanteraSporeThink);
            newmis.Nextthink = Time;
            newmis.Count = Time + 7;
            newmis.Gravity = 0.3f;
            SetMovetype(newmis, MovetypeToss);
            newmis.Angles = Vector3.Zero;
            newmis.Avelocity = V(0, 120, 0);
            newmis.Velocity = dir * 1000 + RandomVec() * 200;
            newmis.Velocity = newmis.Velocity with { Z = 300 };
        }
    }

    internal static void PlanteraSecondary(Ent self)
    {
        if (self.Bosswave >= 1)
            PlanteraSporeAttack(self);
        else
        {
            Vector3 org = self.Origin + V(0, 0, 70);
            Vector3 dir = Normalize(self.Enemy.Origin - self.Origin);
            PlanteraSpikeAttack(self, org, dir);
        }
    }

    internal static void PlanteraHook(Ent self)
    {
        RandomSelectionInit();
        foreach (Ent it in Each(Lists.Planteraparts))
        {
            if (!(it.State == PlanteraClaw && it.HookOut && it.OnHook && Time >= it.Wait))
                continue;
            RandomSelectionAdd(it, 1, 1);
        }
        Ent targ = RandomSelectionEnt;
        if (targ)
            targ.HookOut = false;
    }

    internal static void BossFindTarget(Ent self)
    {
        if (Time < self.LastEnemycheck)
            return;
        self.LastEnemycheck = Time + 0.5f;
        if (self.Enemy.Health <= 0 || (self.Enemy.Flags & FlNotarget) != 0 || (Coop && Random() < 0.1f))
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

    internal static void PlanteraSetangle(Ent self)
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

    internal static void PlanteraMovetogoal(Ent self, float movespeed, bool dobrake)
    {
        PlanteraSetangle(self);
        Vector3 ang = self.Angles;
        ang.X = -ang.X;
        MakeVectors(ang);
        Vector3 dir = v_forward;
        if (dobrake)
            movespeed = Max(0, VLen(self.Velocity) - movespeed);
        self.Velocity = dir * movespeed;
    }

    internal static void PlanteraMoveLoop(Ent self)
    {
        SetThink(self, PlanteraMoveLoop);
        self.Nextthink = Time;
        BossFindTarget(self);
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
        if (Time >= self.IdleFinished)
        {
            self.IdleFinished = Time + 2;
            PlanteraHook(self);
            if (!self.Goalentity)
                self.State = 0;
            else if (self.Bosswave >= 1)
                self.State = 1;
            else
                self.State = self.State != 0 ? 0 : 1;
        }
        PlanteraMovetogoal(self, movespeed, self.State == 0);
    }

    internal static void PlanteraTransform(Ent self)
    {
        Vector3 oldmin = self.Mins;
        Vector3 oldmax = self.Maxs;
        SetModel(self, "progs/plantera_phase2.mdl");
        SetSize(self, oldmin, oldmax);
        PlaySound(self, ChVoice, "plantera/death.wav", 1, AttnNorm);
        self.ThMissile = null;
        self.Bosswave += 1;
        self.IdleFinished = Time;
        Broadcast("eoc_gibsplash", self.Origin, self.Health);
        for (int j = 0; j < 9; j += 1)
            PlanteraSpawnpart(self, self, "progs/plantera_grabber.mdl", PlanteraGrabber);
        if (Skill <= 1)
            return;
        foreach (Ent it in Each(Lists.Planteraparts))
        {
            if (!(it.Owner == self && it.State == PlanteraClaw))
                continue;
            PlanteraSpawnpart(self, it, "progs/plantera_grabber.mdl", PlanteraGrabber);
            PlanteraSpawnpart(self, it, "progs/plantera_grabber.mdl", PlanteraGrabber);
            PlanteraSpawnpart(self, it, "progs/plantera_grabber.mdl", PlanteraGrabber);
        }
    }

    internal static void PlanteraPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.Bosswave == 0 && self.Health <= (self.MaxHealth * 0.5f))
        {
            PlanteraTransform(self);
            return;
        }
        if (Time < self.PainFinished)
            return;
        self.PainFinished = Time + 0.1f;
        PlaySound(self, ChVoice, "plantera/pain.wav", 1, AttnBoss);
    }

    internal static void PlanteraClearparts(Ent self)
    {
        foreach (Ent it in Each(Lists.Planteraparts))
        {
            if (!(it.Owner == self))
                continue;
            if (it.TetherEnt)
                TetherRemove(it.TetherEnt);
            Delete(it);
        }
    }

    internal static void PlanteraDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        self.Velocity = Vector3.Zero;
        PlaySound(self, ChVoice, "plantera/death.wav", 1, AttnBoss);
        SpawnTouchblood(self, 60, inflictor);
        ThrowGib(self, self, "progs/gib1.mdl", -100);
        ThrowGib(self, self, "progs/gib2.mdl", -100);
        ThrowGib(self, self, "progs/gib3.mdl", -100);
        ThrowGib(self, self, "progs/gib1.mdl", -100);
        ThrowGib(self, self, "progs/gib2.mdl", -100);
        ThrowGib(self, self, "progs/gib3.mdl", -100);
        ThrowGib(self, self, "progs/gib1.mdl", -100);
        ThrowGib(self, self, "progs/gib2.mdl", -100);
        ThrowGib(self, self, "progs/gib3.mdl", -100);
        PlanteraClearparts(self);
        Delete(self);
    }

    internal static void PlanteraSeedTouch(Ent self, Ent toucher)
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
        }
        else
            SendEffect(QuakeEffectId.TeWizspike, self.Origin, Vector3.Zero, 1);
        Delete(self);
    }

    internal static void PlanteraSeedAttack(Ent self)
    {
        PlaySound(self, ChWeaponSingle, "plantera/seed_fire.wav", 1, AttnNorm);
        Ent missile = SpawnEntity("plantera_seed");
        missile.Flags = FlProjectile;
        missile.Owner = self;
        missile.Realowner = self;
        missile.Clipgroup = self.Clipgroup;
        SetMovetype(missile, MovetypeFlymissile);
        missile.Solid = SolidBbox;
        missile.Projectiledeathtype = DeathType.Plantera;
        missile.Dmg = 20;
        float bulletSpeed = 400;
        Vector3 org = self.Origin + V(0, 0, 16);
        Vector3 dir = AiShotlead(org, CenterOrViewOfs(self.Enemy), self.Enemy.Velocity, bulletSpeed);
        dir = Normalize(dir - org);
        missile.Velocity = dir * bulletSpeed;
        if (Random() <= 0.25f)
            missile.Poisonous = true;
        missile.Angles = VecToAngles(missile.Velocity);
        SetTouch(missile, PlanteraSeedTouch);
        missile.Nextthink = Time + 8;
        SetThink(missile, Delete);
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, self.Origin);
        Push(Lists.Projectiles, missile);
        if (missile.Poisonous)
            CsqcProjectile(missile, true, QuakeProjectileId.SeedPoison, true);
        else
            CsqcProjectile(missile, true, QuakeProjectileId.Seed, true);
    }

    internal static void PlanteraSeed(Ent self)
    {
        PlanteraSeedAttack(self);
        if (Random() < 0.9f)
            self.AttackFinished = Time + 0.1f;
        else
            self.AttackFinished = Time + 2 + (Random() * 2);
    }

    internal static void PlanteraPartHit(Ent self, Ent toucher)
    {
        Ent own = IsMonster(self) ? self : self.Realowner;
        if ((toucher.Flags & FlProjectile) != 0)
            return;
        if (Time < toucher.HurtAntispam)
            return;
        if (toucher.Takedamage == 0 || !DamageValidTarget(toucher, own))
            return;
        if (toucher == self.Owner || toucher.Owner == own)
            return;
        toucher.HurtAntispam = Time + 0.2f;
        float damage = self.Dmg != 0 ? self.Dmg : 40;
        TDamage(toucher, own, own, damage, DeathType.Plantera);
    }

    internal static void PlanteraPartCheckdamage(Ent self, float dmgradius)
    {
        if (Time < self.Delay)
            return;
        self.Delay = Time + 0.1f;
        foreach (Ent it in InRadius(self.Origin, dmgradius))
        {
            if (it == self)
                continue;
            if (it.MoveNomonsters != MoveNomonsters && it.MoveNomonsters != MoveWorldonly)
                PlanteraPartHit(self, it);
        }
    }

    internal static void PlanteraPartThink(Ent self)
    {
        self.Nextthink = Time;
        if (self.Owner.Health <= 0 || WasFreed(self.Owner))
        {
            if (self.TetherEnt)
                TetherRemove(self.TetherEnt);
            Delete(self);
            return;
        }
        switch (self.State)
        {
            case PlanteraClaw:
                if (!self.HookOut)
                {
                    float maxdist = (self.Bosswave >= 1) ? 1000 : 2000;
                    TraceLine(self.Owner.Origin, self.Owner.Origin + RandomVec() * maxdist, MoveNomonsters, self.Owner);
                    self.Pos1 = trace_endpos;
                    Vector3 dir = Normalize(trace_endpos - self.Origin);
                    self.Velocity = dir * 500;
                    self.Angles = VecToAngles(self.Velocity);
                    self.HookOut = true;
                    self.OnHook = false;
                    self.Frame = 0;
                }
                else if (!self.OnHook)
                {
                    if (VLen(self.Origin - self.Pos1) <= 20)
                    {
                        self.Velocity = Vector3.Zero;
                        self.OnHook = true;
                        self.Frame = 1;
                        self.Wait = Time + 1;
                    }
                }
                PlanteraPartCheckdamage(self, 24);
                break;
            case PlanteraGrabber:
            {
                Vector3 dir = Vector3.Zero;
                dir = Normalize(self.Origin - self.Goalentity.Origin);
                self.Angles = VecToAngles(dir);
                if (Time >= self.Wait)
                {
                    self.TLength = Max(50, Random() * 360);
                    self.Wait = Time + 1 + (Random() * 1);
                }
                Vector3 org = self.Goalentity.Origin + self.Pos2 * self.TLength;
                dir = Normalize(org - self.Origin);
                self.Velocity = dir * 300;
                if (Time >= self.IdleFinished)
                {
                    self.IdleFinished = Time + 0.2f;
                    self.Frame = self.Frame != 0 ? 0 : 1;
                }
                PlanteraPartCheckdamage(self, 32);
                break;
            }
        }
    }

    internal static Ent PlanteraSpawnpart(Ent self, Ent attach, string partmdl, float parttype)
    {
        Ent part = SpawnEntity("plantera_part");
        part.Solid = SolidTrigger;
        SetModel(part, partmdl);
        SetSize(part, V(-16, -16, -16), V(16, 16, 16));
        SetMovetype(part, MovetypeNoclip);
        part.Clipgroup = self.Clipgroup;
        part.Projectiledeathtype = DeathType.Plantera;
        part.Owner = self;
        part.Realowner = self;
        SetThink(part, PlanteraPartThink);
        part.Nextthink = Time;
        part.Dmg = 40;
        part.Health = 1;
        part.AttackFinished = Time + 1 + (2 * Random());
        part.Cnt = 0;
        part.Goalentity = attach;
        part.State = parttype;
        part.OnHook = false;
        part.HookOut = false;
        part.Pos1 = attach.Origin;
        SetOrigin(part, attach.Origin);
        switch (parttype)
        {
            case PlanteraClaw:
                TetherSetup(part, attach, TetherVineBig, 12);
                break;
            case PlanteraGrabber:
                part.Wait = Time + 3;
                part.TLength = Max(50, Random() * 360);
                part.Pos2 = RandomVec();
                TetherSetup(part, attach, TetherVineSmall, 6);
                break;
        }
        Push(Lists.Planteraparts, part);
        return part;
    }

    internal static void PlanteraSpawnparts(Ent self)
    {
        PlanteraSpawnpart(self, self, "progs/plantera_claw.mdl", PlanteraClaw);
        PlanteraSpawnpart(self, self, "progs/plantera_claw.mdl", PlanteraClaw);
        PlanteraSpawnpart(self, self, "progs/plantera_claw.mdl", PlanteraClaw);
    }

    internal static void SpawnMonsterPlantera(Ent self) { MonsterStart(self, true, Monsters.Plantera); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.YawSpeed = 20;
        SetTouch(actor, PlanteraPartHit);
        SetMovetype(actor, MovetypeFly);
        actor.Health = 5000;
        actor.ThStand = PlanteraMoveLoop;
        actor.ThWalk = PlanteraMoveLoop;
        actor.ThRun = PlanteraMoveLoop;
        actor.ThPain = PlanteraPain;
        actor.ThDie = PlanteraDie;
        actor.ThMissile = PlanteraSeed;
        actor.Checkattack = PlanteraCheckAttack;
        PlanteraSpawnparts(actor);
        return true;
    }
}
