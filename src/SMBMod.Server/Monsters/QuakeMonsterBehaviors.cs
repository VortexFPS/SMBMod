#nullable disable warnings
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;

namespace SMBMod.Server.Monsters;

/// <summary>What several kinds of monsters do: ground slams, resistances, summoned minions, orbiting, boss bars and tethers.</summary>
internal static partial class QuakeMonsterAi
{
    internal const int PushNomonster = 32;
    internal const int MinMaxactive = 5;
    internal const int MinMaxtrigger = 5;
    internal const int MinThrowspd = 200;
    internal const int MinThrowrnd = 50;
    internal const int MinThrowside = 50;
    internal const int BossFrozen = 1 << (0);
    internal const int BossAggro = 1 << (1);
    internal const int BossbarRange = 2048;
    internal const int TetherVineBig = 1;
    internal const int TetherVineSmall = 2;
    internal const int TetherFlesh = 3;

    internal static bool AiFoundbreakable(Ent source, Ent targ, bool ignorenoshoot)
    {
        if ((targ.Classname == "func_breakable" && targ.Bsporigin) || targ.Classname == "misc_breakablemodel")
        {
            if (IsMonster(source) && (targ.Spawnflags & BreakNomonster) != 0)
                return false;
            else if (ignorenoshoot)
                return true;
            else if (targ.Brktrigmissile != 0 && source.AttackExplosive != 0)
                return true;
            else if ((targ.Spawnflags & BreakNoshoot) != 0)
                return false;
            else
                return true;
        }
        return false;
    }

    internal static bool AiTracebreakable(Ent self, float tracedist, float traceang)
    {
        MakeVectors(self.Angles);
        Vector3 spot1 = self.Origin;
        Vector3 spot2 = Vector3.Zero;
        float monHeight = (self.Maxs.Z - self.Mins.Z) * traceang;
        spot2 = spot1 + (v_forward * tracedist);
        TraceLine(spot1, spot2, 0, self);
        if (AiFoundbreakable(self, trace_ent, false))
            return true;
        spot2 = spot1 + (v_forward * tracedist) + (v_up * monHeight);
        TraceLine(spot1, spot2, 0, self);
        if (AiFoundbreakable(self, trace_ent, false))
            return true;
        spot2 = spot1 + (v_forward * tracedist) - (v_up * monHeight);
        TraceLine(spot1, spot2, 0, self);
        if (AiFoundbreakable(self, trace_ent, false))
            return true;
        return false;
    }

    internal static bool AiImmunebreakable(Ent source, Ent targ)
    {
        if ((targ.Classname == "func_breakable" && targ.Bsporigin) || targ.Classname == "misc_breakablemodel")
        {
            if (IsMonster(source) && (targ.Spawnflags & BreakNomonster) != 0)
                return true;
        }
        else if (targ.Classname == "func_pushable")
        {
            if (IsMonster(source) && (targ.Spawnflags & PushNomonster) != 0)
                return true;
        }
        return false;
    }

    internal static void AiDamagebreakable(Ent self, float brkdmg)
    {
        float ldmg = (Random() + Random() + Random()) * brkdmg;
        if (AiTracebreakable(self, 128, 0.35f))
        {
            if (IsMonster(self) && trace_ent.Brkmondmg > 0)
                ldmg *= trace_ent.Brkmondmg;
            TDamage(trace_ent, self, self, ldmg, DeathType.Generic);
        }
    }

    internal static void AiJumpbreakable(Ent self, Ent toucher, float brkdmg)
    {
        if (AiFoundbreakable(self, toucher, true) && toucher.Brktrigjump != 0)
        {
            if (toucher.Use is not null)
                toucher.Use?.Invoke(toucher, self, self);
        }
        else
            AiDamagebreakable(self, brkdmg);
    }

    internal static void AiShockwaveThink(Ent self)
    {
        self.Wait = Rint((Time - self.Ltime) * 10);
        if (self.Wait > 6)
        {
            Delete(self);
            return;
        }
        self.Frame = self.Wait;
        if (self.Wait > 4)
        {
            if (self.Delay == 0)
                self.Delay = Time;
            self.Alpha = 1 - ((Time - self.Delay) * 5);
        }
        self.Angles = self.Angles with { Y = AngleMod(self.Angles.Y + Rint(Random() * 20)) };
        self.Nextthink = Time + 0.01f;
    }

    internal static Ent AiShockwaveFromsource(Ent self, Ent attacker, Vector3 impVec, float impDamage, float impRadius, float impForward, float impUp, string deathtype, string meleehitsound)
    {
        self.Effects |= EfMuzzleflash;
        PlaySound(self, ChShotsSingle, meleehitsound, 1, AttnIdle);
        MakeVectors(self.Angles);
        Vector3 impact = self.Origin + AttackVector(impVec);
        Ent sjump = FindRadius(impact, impRadius);
        while (sjump)
        {
            if (sjump != self && sjump != attacker)
            {
                if (!(!DamageValidTarget(sjump, attacker)))
                {
                    if (IsPlayer(sjump) || IsMonster(sjump) || sjump.Classname == "misc_breakablemodel" || sjump.Classname == "monster_hitbox")
                    {
                        if (!(AiImmunebreakable(self, sjump)))
                        {
                            if ((sjump.Monsterdef.Spawnflags & MonsterBit.Boss) == 0 && sjump.Classname != "monster_hitbox")
                            {
                                if (IsOnGround(sjump) || sjump.Classname == "misc_breakablemodel")
                                {
                                    float impzdiff = Abs(sjump.Origin.Z - impact.Z);
                                    if (impzdiff < 128)
                                    {
                                        float sdist = VLen(sjump.Origin - impact);
                                        float vpercent = 1 - (sdist / impRadius);
                                        float vdamage = Rint(impDamage * vpercent);
                                        if (sjump.Classname == "misc_breakablemodel")
                                        {
                                            if (sdist > (impRadius * 0.5f))
                                                vdamage = 0;
                                        }
                                        if (vdamage > 0)
                                            TDamage(sjump, self, attacker, impDamage * vpercent, deathtype);
                                        if (IsMonster(sjump))
                                            vpercent *= 0.75f;
                                        MakeVectors(self.Angles);
                                        Vector3 fvel = (v_forward * (impForward * vpercent)) + (v_up * (impUp * vpercent));
                                        sjump.Velocity = sjump.Velocity + fvel;
                                        UnsetOnGround(sjump);
                                    }
                                }
                            }
                        }
                    }
                }
            }
            sjump = sjump.Chain;
        }
        Ent swave = SpawnEntity();
        swave.Classname = "ai_shockwave";
        swave.Mdl = "progs/proj_ringshock.mdl";
        SetModel(swave, swave.Mdl);
        SetSize(swave, Vector3.Zero, Vector3.Zero);
        SetOrigin(swave, impact);
        swave.Solid = SolidNot;
        SetMovetype(swave, MovetypeNone);
        SetThink(swave, AiShockwaveThink);
        swave.Nextthink = Time + 0.01f;
        swave.Ltime = swave.Nextthink;
        float vpart = 64 + Rint(Random() * 64);
        ParticleExplode(impact, vpart, 0.5f, ParticleBurstFire, ParticleBurstShockwave);
        return swave;
    }

    internal static Ent AiShockwave(Ent self, Vector3 impVec, float impDamage, float impRadius, float impForward, float impUp, string deathtype, string meleehitsound)
    {
        return AiShockwaveFromsource(self, self, impVec, impDamage, impRadius, impForward, impUp, deathtype, meleehitsound);
    }

    internal static bool ResistExplosions(Ent targ)
    {
        if (StatusActive(QuakeStatusEffectId.Corrosion, targ))
            return false;
        return (targ.Monsterdef is not null && (targ.Monsterdef.Spawnflags & MonsterBit.Explosionresistant) != 0);
    }

    internal static float ResistDamage(Ent targ, float resistType, float damage)
    {
        float retDamage = damage;
        if (StatusActive(QuakeStatusEffectId.Corrosion, targ))
            return retDamage;
        if (resistType == ItShells)
            retDamage = damage * (1 - targ.ResistShells);
        else if (resistType == ItNails)
            retDamage = damage * (1 - targ.ResistNails);
        else if (resistType == ItRockets)
            retDamage = damage * (1 - targ.ResistRockets);
        else if (resistType == ItCells)
            retDamage = damage * (1 - targ.ResistCells);
        return retDamage;
    }

    internal static void ResistCheckRange(Ent targ)
    {
        if (targ.ResistShells < -1)
            targ.ResistShells = -1;
        else if (targ.ResistShells > 1)
            targ.ResistShells = 1;
        if (targ.ResistNails < -1)
            targ.ResistNails = -1;
        else if (targ.ResistNails > 1)
            targ.ResistNails = 1;
        if (targ.ResistRockets < -1)
            targ.ResistRockets = -1;
        else if (targ.ResistRockets > 1)
            targ.ResistRockets = 1;
        if (targ.ResistCells < -1)
            targ.ResistCells = -1;
        else if (targ.ResistCells > 1)
            targ.ResistCells = 1;
    }

    internal static void ResistSave(Ent targ)
    {
        targ.SaveResistShells = targ.ResistShells;
        targ.SaveResistNails = targ.ResistNails;
        targ.SaveResistRockets = targ.ResistRockets;
        targ.SaveResistCells = targ.ResistCells;
    }

    internal static void ResistChangeType(Ent targ, bool artype)
    {
        if (artype)
        {
            targ.ResistNails = 1;
            targ.ResistShells = targ.ResistNails;
            targ.ResistCells = 1;
            targ.ResistRockets = targ.ResistCells;
            targ.PainFinished = 99999;
        }
        else
        {
            targ.ResistShells = targ.SaveResistShells;
            targ.ResistNails = targ.SaveResistNails;
            targ.ResistRockets = targ.SaveResistRockets;
            targ.ResistCells = targ.SaveResistCells;
            targ.PainFinished = Time + 1;
        }
    }

    internal static void ResistAxe(Ent targ, Vector3 org)
    {
        PlaySound(targ, ChWeaponSingle, "player/axhit2.wav", 1, AttnNorm);
        if (Random() < 0.5f)
            TeSpike(org);
        else
            TeGunshot(org);
        if (Random() < 0.5f)
            SpawnProjectileSmoke(org, 200, 50, 150);
    }

    internal static void ResistShells(Ent targ, Vector3 org, Vector3 vel, float damage)
    {
        if (targ.ResistShells < 1)
            SpawnBlood(org, vel * 0.2f, Rint(4 * targ.ResistShells), targ);
        if (Random() < 0.3f)
        {
            if (Random() < 0.5f)
                TeSpike(org);
            else
                TeGunshot(org);
            if (Random() < 0.5f)
                SpawnProjectileSmoke(org, 200, 50, 150);
        }
    }

    internal static void ResistNails(Ent targ, Vector3 org)
    {
        if (Random() < 0.5f)
            TeSpike(org);
        else
            TeGunshot(org);
        if (Random() < 0.5f)
            SpawnProjectileSmoke(org, 200, 50, 150);
    }

    internal static void ResistRockets(Ent targ, Vector3 org)
    {
        SpawnExplosion(ExplodeBurstSmoke, org, "weapons/resist_rocket.wav");
        SpawnProjectileSmoke(org, 200, 50, 150);
        SpawnProjectileSmoke(org, 200, 50, 250);
        SpawnProjectileSmoke(org, 300, 50, 150);
        if (targ.ResistRockets < 1)
        {
            SpawnProjectileMeat(targ, org, 200, 50, 150);
            SpawnProjectileMeat(targ, org, 300, 50, 150);
        }
    }

    internal static void ResistLightning(Ent targ, Vector3 org)
    {
        if (targ.LightningTimer < Time)
        {
            targ.LightningTimer = Time + 0.3f;
            SpawnExplosion(ExplodeBurstSmoke, org, "");
        }
        SpawnProjectileSmoke(org, 200, 50, 150);
        if (targ.ResistCells < 1 && Random() < 0.4f)
            SpawnProjectileMeat(targ, org, 200, 50, 150);
    }

    internal static void ResistPlasma(Ent targ, Vector3 org)
    {
        SpawnExplosion(ExplodeBurstSmoke, org, "weapons/plasma_hit.wav");
        SpawnProjectileSmoke(org, 200, 50, 150);
        SpawnProjectileSmoke(org, 200, 50, 250);
        SpawnProjectileSmoke(org, 300, 50, 150);
        if (targ.ResistCells < 1 && Random() < 0.3f)
            SpawnProjectileMeat(targ, org, 200, 50, 150);
    }

    internal static void SetupMinionsupport(Ent self)
    {
        self.MinionActive = true;
        self.MinionCount = 0;
        self.MinionTrigger = 0;
        if (self.MinionMaxcount == 0)
            self.MinionMaxcount = MinMaxactive;
        if (self.MinionMaxtrigger == 0)
            self.MinionMaxtrigger = MinMaxtrigger;
    }

    internal static void UpdateMinioncount(Ent msource, float countupd)
    {
        if (!msource.MinionActive)
            return;
        msource.MinionCount += countupd;
        if (msource.MinionCount < 0)
            msource.MinionCount = 0;
        if (msource.MinionCount > msource.MinionMaxcount)
            msource.MinionCount = msource.MinionMaxcount;
        if (countupd > 0)
        {
            msource.MinionTrigger += countupd;
            if (msource.MinionTrigger >= msource.MinionMaxtrigger)
            {
                msource.MinionTrigger = 0;
                if (msource.Miniontarget != "")
                {
                    foreach (Ent it in EntitiesWhere(static e => e.Targetname, msource.Miniontarget))
                    {
                        if (it.Use is not null)
                            it.Use?.Invoke(it, (IsPlayer(msource) ? msource : World), msource);
                    }
                }
            }
        }
    }

    internal static float QueryMinionactive(Ent msource)
    {
        if (!msource.MinionActive)
            return -1;
        return ((msource.MinionCount < msource.MinionMaxcount) ? 1 : 0);
    }

    internal static void TouchMinionspace(Ent self, Ent toucher)
    {
        if (IsPlayer(toucher))
            self.Aflag = 1;
    }

    internal static void SetupMinionspace(Ent self, Vector3 org, Vector3 minspace, Vector3 maxspace)
    {
        if (!self.MinionTest)
            self.MinionTest = SpawnEntity();
        SetMovetype(self.MinionTest, MovetypeNone);
        self.MinionTest.Solid = SolidTrigger;
        SetModel(self.MinionTest, "");
        self.MinionTest.Frame = 0;
        self.MinionTest.Skin = self.MinionTest.Frame;
        self.MinionTest.Flags = 0;
        SetOrigin(self.MinionTest, org);
        SetSize(self.MinionTest, minspace, maxspace);
        SetTouch(self.MinionTest, TouchMinionspace);
        self.MinionTest.Aflag = 0;
    }

    internal static bool TestMinionspace(Ent self)
    {
        if (!self.MinionTest)
            return false;
        if (PointContents(self.MinionTest.Origin) != ContentEmpty)
            return false;
        if (PointContents(self.MinionTest.Origin + V(-16, -16, -24)) != ContentEmpty)
            return false;
        if (PointContents(self.MinionTest.Origin + V(16, 16, 40)) != ContentEmpty)
            return false;
        SetTouch(self.MinionTest, null);
        return self.MinionTest.Aflag == 0;
    }

    internal static bool FindMinionspace(Vector3 org)
    {
        if (PointContents(org) != ContentEmpty)
            return false;
        if (PointContents(org + V(-16, -16, -24)) != ContentEmpty)
            return false;
        if (PointContents(org + V(16, 16, 40)) != ContentEmpty)
            return false;
        bool foundclient = true;
        Ent minstuff = FindRadius(org, 128);
        while (minstuff)
        {
            if (IsPlayer(minstuff))
            {
                foundclient = false;
                break;
            }
            minstuff = minstuff.Chain;
        }
        return foundclient;
    }

    internal static void ExplodeEgg(Ent self)
    {
        SetModel(self, "null");
        SetSize(self, Vector3.Zero, Vector3.Zero);
        if (Random() > 0.5f)
        {
            Ent gib = ThrowGib(self, self, "progs/proj_wraithshell.mdl", Rint(2 + Random() * 4));
            gib.Frame = 9;
        }
        else
        {
            Ent gib = ThrowGib(self, self, "progs/proj_shalshell.mdl", Rint(2 + Random() * 4));
            gib.Frame = 9;
        }
        SetThink(self, Delete);
        self.Nextthink = Time + 0.1f;
    }

    internal static Ent MinionSpawn(Ent actor, Vector3 org, Ent monster, QuakeMonsterScript? mon)
    {
        Ent targ = actor.Enemy;
        if (mon == null || (mon.Spawnflags & MonsterBit.Decoy) != 0)
        {
            Delete(monster);
            return World;
        }
        monster.MinionActive = true;
        monster.Enemy = targ;
        monster.Flags = FlMonster | FlClone | FlMinion;
        monster.Category = actor.Category;
        monster.Charmed = actor.Charmed;
        monster.Colormod = actor.Colormod;
        monster.Charmer = actor.Charmer;
        monster.Clipgroup = actor.Clipgroup;
        monster.Movetarget = actor.Movetarget;
        monster.Goalentity = actor.Goalentity;
        monster.Owner = actor;
        monster = Spawnmonster(monster, org, V(0, 1, 0) * actor.Angles.Y, mon);
        if (!monster)
            return World;
        if (IsMonster(actor))
            UpdateMinioncount(actor, 1);
        if (monster.Charmed)
        {
            monster.Health = Max(monster.Health, 1000);
            monster.Health = Min(monster.Health, actor.Health);
            monster.MaxHealth = monster.Health;
        }
        return monster;
    }

    internal static void HatchEgg(Ent self)
    {
        SetTouch(self, null);
        self.Takedamage = DamageNo;
        QuakeMonsterScript? mon = self.Monsterdef;
        TraceBox(self.Origin, self.Mins, self.Maxs, self.Origin, MoveNomonsters, self);
        if (trace_startsolid || PointContents(self.Origin) == ContentSolid)
        {
            self.Cnt += 1;
            if (self.Cnt > 5)
            {
                TeTarexplosion(self.Origin);
                TRadiusDamage(self, self.Owner, 50, self.Projectiledeathtype, self);
                Ent exp = SpawnEntity();
                exp.Nextthink = Time;
                SetThink(exp, SExplode1);
                SetModel(exp, "progs/s_explod.spr");
                SetSize(exp, Vector3.Zero, Vector3.Zero);
                SetOrigin(exp, self.Origin);
                Delete(self);
                return;
            }
            SetThink(self, HatchEgg);
            self.Nextthink = Time + 1 + Random();
            self.Solid = SolidNot;
            return;
        }
        Ent minion = MinionSpawn(self.Owner, self.Origin, SpawnEntity("monster"), mon);
        if (IsPlayer(self.Owner))
        {
            minion.Charmed = true;
            minion.Charmer = self.Owner;
        }
        TeWizspike(self.Origin);
        SetModel(self, "null");
        SetSize(self, Vector3.Zero, Vector3.Zero);
        SetThink(self, ExplodeEgg);
        self.Nextthink = Time + 0.4f;
    }

    internal static void EggTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner || toucher.Solid == SolidTrigger)
            return;
        if (toucher.Takedamage == DamageAim && self.Velocity != Vector3.Zero)
        {
            self.Angles = VecToAngles(self.Mangle);
            self.Angles = self.Angles with { Y = AngleMods(self.Angles.Y + 180) };
            self.Velocity = -self.Mangle;
            self.Mangle = self.Velocity;
            PlaySound(self, ChWeaponSingle, ((Random() > 0.5f) ? "wraith/bounce.wav" : "shalrath/bounce.wav"), 1, AttnNorm);
            if (VLen(self.Velocity) > 100)
                self.Nextthink = Time + 1.5f;
        }
        else
        {
            PlaySound(self, ChWeaponSingle, ((Random() > 0.5f) ? "wraith/bounce.wav" : "shalrath/bounce.wav"), 1, AttnNorm);
            if (self.Velocity == Vector3.Zero)
                self.Avelocity = Vector3.Zero;
        }
    }

    internal static Ent CreateEgg(Ent self, QuakeMonsterScript? mon)
    {
        Ent missile = SpawnEntity("egg");
        missile.Owner = self;
        missile.Realowner = self;
        missile.Flags = FlProjectile;
        SetMovetype(missile, MovetypeBounce);
        missile.Projectiledeathtype = DeathType.Crush;
        missile.Solid = SolidCorpse;
        missile.Dphitcontentsmask = DpcontentsSolid | DpcontentsBody | DpcontentsCorpse;
        missile.Avelocity = Vector3.Zero;
        missile.Enemy = self.Enemy;
        missile.Monsterdef = mon;
        missile.Clipgroup = self.Clipgroup;
        SetTouch(missile, EggTouch);
        SetThink(missile, HatchEgg);
        missile.Nextthink = Time + 1.5f;
        SetModel(missile, "progs/squeak_egg.mdl");
        SetSize(missile, mon.Mins, mon.Maxs);
        return missile;
    }

    internal static void AiOrbit(Ent self, Ent destEnt, float radius, Vector3 offset)
    {
        Vector3 dir = Vector3.Zero;
        if (self.OrbitPosition > 3)
            self.OrbitPosition = 0;
        else if (self.OrbitPosition < 0)
            self.OrbitPosition = 0;
        TraceLine(self.Origin, destEnt.Origin + offset, 1, World);
        if (trace_fraction < 1)
        {
            SetOrigin(self, destEnt.Origin + offset);
            self.OrbitPosition = self.OrbitPosition + 1;
            return;
        }
        if (self.OrbitPosition == 0)
        {
            dir = (destEnt.Origin + offset) - self.Origin;
            dir.X = dir.X + radius;
        }
        else if (self.OrbitPosition == 1)
        {
            dir = (destEnt.Origin + offset) - self.Origin;
            dir.Y = dir.Y + radius;
        }
        else if (self.OrbitPosition == 2)
        {
            dir = (destEnt.Origin + offset) - self.Origin;
            dir.X = dir.X - radius;
        }
        else
        {
            dir = (destEnt.Origin + offset) - self.Origin;
            dir.Y = dir.Y - radius;
        }
        if (VLen(dir) < 8)
            self.OrbitPosition = self.OrbitPosition + 1;
        else if (VLen(dir) < 50)
        {
            self.Velocity = Normalize(dir);
            self.Velocity = self.Velocity * 150;
        }
        else
        {
            self.Velocity = Normalize(dir);
            self.Velocity = self.Velocity * 500;
        }
    }

    internal static void AiTrack(Ent self, Ent destEnt, float trackSpeed)
    {
        Vector3 dir = destEnt.Origin + destEnt.ViewOfs;
        dir = Normalize(dir - self.Origin);
        self.Velocity = dir * trackSpeed;
    }

    internal static void AccelerateGib(Ent self, string gibname, float dm)
    {
        Ent gib = SpawnEntity();
        gib.Origin = self.Origin;
        SetModel(gib, gibname);
        SetSize(gib, V(-8, -8, -8), V(8, 8, 8));
        gib.Velocity = -1.25f * self.Velocity;
        MakeVectors(gib.Velocity);
        float offset1 = Random() * 300 - 150;
        gib.Velocity = gib.Velocity + v_right * offset1;
        offset1 = Random() * 300 - 150;
        gib.Velocity = gib.Velocity + v_up * offset1;
        SetMovetype(gib, MovetypeBounce);
        gib.Solid = SolidNot;
        gib.Avelocity = gib.Avelocity with { X = Random() * 600 };
        gib.Avelocity = gib.Avelocity with { Y = Random() * 600 };
        gib.Avelocity = gib.Avelocity with { Z = Random() * 600 };
        SetThink(gib, Delete);
        gib.Ltime = Time;
        gib.Nextthink = Time + 10 + Random() * 10;
        gib.Frame = 0;
        gib.Flags = 0;
    }

    internal static void ViolentDeath(Ent self, float gibCount)
    {
        while (gibCount > 0)
        {
            AccelerateGib(self, "progs/gib1.mdl", (-4 * gibCount));
            AccelerateGib(self, "progs/gib2.mdl", (-6 * gibCount));
            AccelerateGib(self, "progs/gib3.mdl", (-8 * gibCount));
            gibCount = gibCount - 3;
        }
    }

    internal static void BossbarThink(Ent self)
    {
        if (!self.Owner || WasFreed(self.Owner) || self.Owner.Health < 1)
        {
            Delete(self);
            return;
        }
        self.Nextthink = Time;
        Ent boss = self.Owner;
        if (boss.Enemy || boss.HadEnemy)
            self.HadEnemy = true;
        if (self.MaxHealth != boss.MaxHealth || self.Health != boss.Health)
        {
            self.MaxHealth = boss.MaxHealth;
            self.Health = boss.Health;
            self.SendFlags = (int)self.SendFlags | Bit(1);
        }
        if (self.Origin != boss.Origin)
        {
            self.Origin = boss.Origin;
            self.SendFlags = (int)self.SendFlags | Bit(2);
        }
        float bossState = 0;
        if (boss.IsFrozen)
            bossState = (int)bossState | BossFrozen;
        if (self.HadEnemy)
            bossState = (int)bossState | BossAggro;
        if (self.State != bossState)
        {
            self.State = bossState;
            self.SendFlags = (int)self.SendFlags | Bit(3);
        }
    }

    internal static void BossbarSpawn(Ent self, QuakeMonsterScript? mon)
    {
        foreach (Ent it in Each(Lists.Bossbars))
        {
            if (!(it.Owner == self))
                continue;
            Delete(it);
        }
        Ent bar = SpawnEntity("bossbar");
        SetMovetype(bar, MovetypeNone);
        bar.Owner = self;
        SetThink(bar, BossbarThink);
        bar.Nextthink = Time;
        bar.MaxHealth = self.MaxHealth;
        bar.Health = self.Health;
        bar.Monsterdef = mon;
        bar.Origin = self.Origin;
        bar.State = 0;
        bar.HadEnemy = false;
        LinkVisual(bar, "bossbar");
        Push(Lists.Bossbars, bar);
    }

    internal static void TetherRemove(Ent self)
    {
        if (self.Enemy.TetherEnt == self)
            self.Enemy.TetherEnt = World;
        Delete(self);
    }

    internal static void TetherThink(Ent self)
    {
        if (!self.Enemy || self.Enemy.TetherEnt != self || self.Enemy.Health <= 0 || !self.Goalentity || self.Goalentity.Health <= 0)
        {
            TetherRemove(self);
            return;
        }
        self.Nextthink = Time;
        if (self.Enemy.Origin != self.Pos1)
        {
            self.SendFlags = (int)self.SendFlags | 2;
            self.Pos1 = self.Enemy.Origin;
        }
        if (self.Goalentity.Origin != self.Pos2)
        {
            self.SendFlags = (int)self.SendFlags | 4;
            self.Pos2 = self.Goalentity.Origin;
        }
    }

    internal static void TetherSetup(Ent from, Ent to, float tethertype, float tetherwidth)
    {
        Ent tether = SpawnEntity("tether");
        tether.Enemy = from;
        tether.Goalentity = to;
        tether.Cnt = tethertype;
        tether.Count = tetherwidth;
        SetThink(tether, TetherThink);
        tether.Nextthink = Time;
        tether.Pos1 = from.Origin;
        tether.Pos2 = to.Origin;
        from.TetherEnt = tether;
        LinkVisual(tether, "tether");
    }
}
