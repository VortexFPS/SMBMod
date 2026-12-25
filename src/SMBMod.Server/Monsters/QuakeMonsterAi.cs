#nullable disable warnings
using System.Numerics;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;

namespace SMBMod.Server.Monsters;

/// <summary>
/// The brain all monsters share (server/monsters/ai.qc, fight.qc and common/monsters/monster.qc): spawning, noticing players,
/// walking, chasing, choosing an attack.
/// </summary>
internal static partial class QuakeMonsterAi
{
    /// <summary>The category of the monsters a wave sent out.</summary>
    internal const string CategoryMonster = "monster";
    internal const int AsStraight = 1;
    internal const int AsSliding = 2;
    internal const int AsMelee = 3;
    internal const int AsMissile = 4;
    internal const int AsDodging = 5;
    internal const int MonsterNosightsound = 16;
    internal const int MonsterAttackFriend = 32;
    internal const int SpawnflagNearsighted = 8192;
    internal const int SpawnflagNoContentsDamage = 16384;
    internal const int CharmedRadius = 1500;
    internal const int MaxCharmerDistance = 200;
    internal const int MinCharmerDistance = 150;
    internal const int ToocloseCharmerDistance = 120;
    internal const int MonsterIgnoreplayer = 131072;
    internal const int MonsterHealthtrigger = 1048576;
    internal const int MonsterWaketrigger = 2097152;
    internal const int MinAngleDelta = 10;
    internal const int FsTypeslow = 1;
    internal const int FsTypedrag = 2;
    internal const int FsTypelight = 3;
    internal const int FsTypemedium = 4;
    internal const int FsTypeheavy = 5;
    internal const int FsTypelarge = 6;
    internal const int FsTypegiant = 7;
    internal const int FsTypecustom = 9;
    internal const int FsFlying = 10;
    internal const float AttnFeetl = 1.5f;
    internal const int AttnFeet = 2;
    internal const float AttnBoss = 0.5f;
    internal const int DiNodir = -1;
    [MapState] internal static Ent SightEntity = World;
    [MapState] internal static float SightEntityTime = 0f;
    internal static readonly Vector3 RangesNormal = V(120, 500, 1000);
    internal static readonly Vector3 RangesNearsighted = V(120, 300, 340);
    internal static readonly Vector3 RangesChicken = V(60, 500, 1000);
    internal const float VisionconeNormal = 0.3f;
    internal const float VisionconeNearsighted = 0.866f;
    internal const int FlDecoy = 1 << (20);
    internal const int FlClone = 1 << (21);
    internal const int FlMinion = 1 << (22);
    internal const int MonsterSpawned = 4;
    internal const int MonsterSpawnedAngry = 8;
    internal const int MonsterSpawnedTfog = 16;
    internal const int MonsterWaitwalk = 4096;
    internal const int SpawnTriggered = 16;
    internal const int MonsterSpawntriggered = 64;
    internal const int SpawnInstawake = 128;

    internal static bool CanTakedamage(Ent e, Ent actor)
    {
        return (e.Takedamage > 0);
    }

    internal static void Changeyaw(Ent self)
    {
        float current = AngleMod(self.Angles.Y);
        if (current == self.IdealYaw)
            return;
        float move = self.IdealYaw - current;
        if (self.IdealYaw > current)
        {
            if (move >= 180)
                move -= 360;
        }
        else
        {
            if (move <= -180)
                move += 360;
        }
        if (move > 0)
        {
            if (move > self.YawSpeed)
                move = self.YawSpeed;
        }
        else
        {
            if (move < -self.YawSpeed)
                move = -self.YawSpeed;
        }
        current += move;
        self.Angles = self.Angles with { Y = AngleMod(current) };
    }

    internal static bool TCheckbottom(Ent self)
    {
        Vector3 minz = self.Origin + self.Mins;
        Vector3 maxz = self.Origin + self.Maxs;
        Vector3 start = minz - V(0, 0, 1);
        for (int j = 0; j <= 1; j += 1)
        {
            for (int k = 0; k <= 1; k += 1)
            {
                start.X = j != 0 ? maxz.X : minz.X;
                start.Y = k != 0 ? maxz.Y : minz.Y;
                if (PointContents(start) != ContentSolid)
                    goto realcheck;
            }
        }
        return true;
    realcheck:
        start.Z = minz.Z;
        Vector3 stop = Vector3.Zero;
        stop.X = (minz.X + maxz.X) * 0.5f;
        start.X = stop.X;
        stop.Y = (minz.Y + maxz.Y) * 0.5f;
        start.Y = stop.Y;
        stop.Z = start.Z - 2 * Cvars.SvStepheight;
        TraceLine(start, stop, MoveNomonsters, self);
        if (trace_fraction == 1f)
            return false;
        float mid = 0f;
        float bottom = 0f;
        bottom = trace_endpos.Z;
        mid = bottom;
        for (int j = 0; j <= 1; j += 1)
        {
            for (int k = 0; k <= 1; k += 1)
            {
                stop.X = (j != 0 ? maxz.X : minz.X);
                start.X = stop.X;
                stop.Y = (k != 0 ? maxz.Y : minz.Y);
                start.Y = stop.Y;
                TraceLine(start, stop, MoveNomonsters, self);
                if (trace_fraction != 1f && trace_endpos.Z > bottom)
                    bottom = trace_endpos.Z;
                if (trace_fraction == 1f || mid - trace_endpos.Z > Cvars.SvStepheight)
                    return false;
            }
        }
        return true;
    }

    internal static bool TMovestep(Ent self, Vector3 move, bool relink, bool noenemy)
    {
        Vector3 oldorg = self.Origin;
        Vector3 neworg = self.Origin + move;
        if ((self.Flags & FlSwim) != 0 || (self.Flags & FlFly) != 0)
        {
            for (int j = 0; j < 2; j += 1)
            {
                Ent targ = World;
                neworg = self.Origin + move;
                if (noenemy)
                    targ = World;
                else
                {
                    targ = self.Enemy;
                    if (!targ)
                        targ = self.Goalentity;
                    if (j == 0 && targ)
                    {
                        float dz = self.Origin.Z - targ.Origin.Z;
                        float maxheight = 40;
                        if ((self.Monsterdef.Spawnflags & MonsterBit.Boss) != 0 && VLen(self.Origin - targ.Origin) > 300)
                            maxheight = 250;
                        else if (self.Enemy && self.Monsterdef == Monsters.PvZombieBalloon)
                            maxheight = 400;
                        else if (!self.Enemy)
                            maxheight = 1;
                        if ((self.Monsterdef == Monsters.Pumpking || self.Monsterdef == Monsters.SkeletronPrime) && VLen(self.Origin - targ.Origin) > 300)
                            dz = self.Origin.Z - (targ.Origin.Z + 64);
                        else if (self.Monsterdef == Monsters.GolemHead)
                            dz = self.Origin.Z - (targ.Origin.Z + 250);
                        else if (self.Monsterdef == Monsters.PvZombieBalloon && self.Enemy)
                            dz = self.Origin.Z - (targ.Origin.Z + 200);
                        else if (self.Monsterdef == Monsters.IceQueen)
                        {
                            dz = self.Origin.Z - (targ.Origin.Z + 72);
                            maxheight = 250;
                        }
                        if (dz > maxheight)
                            neworg.Z -= 8;
                        if (dz < 30)
                            neworg.Z += 8;
                    }
                }
                TraceBox(self.Origin, self.Mins, self.Maxs, neworg, MoveNormal, self);
                if (trace_fraction == 1)
                {
                    if ((self.Flags & FlSwim) != 0 && ((int)ModQ1bspSuperContentsFromNativeContents(PointContents(trace_endpos)) & DpcontentsLiquidsmask) == 0)
                        return false;
                    self.Origin = trace_endpos;
                    if (relink)
                        LinkEdict(self, true);
                    return true;
                }
                if (!targ)
                    break;
            }
            return false;
        }
        neworg.Z += Cvars.SvStepheight;
        Vector3 end = neworg;
        end.Z -= Cvars.SvStepheight * 2;
        TraceBox(neworg, self.Mins, self.Maxs, end, MoveNormal, self);
        if (trace_startsolid)
        {
            neworg.Z -= Cvars.SvStepheight;
            TraceBox(neworg, self.Mins, self.Maxs, end, MoveNormal, self);
            if (trace_startsolid)
                return false;
        }
        bool charmedCheck = Cvars.PetsTeleport ? false : self.Charmed;
        if (trace_fraction == 1 && !charmedCheck)
        {
            if ((self.Flags & FlPartialground) != 0)
            {
                self.Origin = self.Origin + move;
                if (relink)
                    LinkEdict(self, true);
                UnsetOnGround(self);
                return true;
            }
            return false;
        }
        Vector3 oldtracenormal = trace_plane_normal;
        Ent oldtraceent = trace_ent;
        self.Origin = trace_endpos;
        if (!charmedCheck && !TCheckbottom(self))
        {
            if ((self.Flags & FlPartialground) != 0)
            {
                if (relink)
                    LinkEdict(self, true);
                return true;
            }
            self.Origin = oldorg;
            return false;
        }
        self.Flags &= ~FlPartialground;
        self.Groundentity = oldtraceent;
        if (relink)
            LinkEdict(self, true);
        return true;
    }

    internal static bool TWalkmove(Ent self, float yaw, float dist)
    {
        if (StatusActive(QuakeStatusEffectId.Slowness, self))
            dist *= 0.15f;
        if (StatusActive(QuakeStatusEffectId.JesterSpeed, self))
            dist *= 1.5f;
        if (!(IsOnGround(self) || (self.Flags & FlSwim) != 0 || (self.Flags & FlFly) != 0))
            return false;
        yaw = yaw * MathF.PI * 2 / 360;
        Vector3 move = Vector3.Zero;
        move.X = Cos(yaw) * dist;
        move.Y = Sin(yaw) * dist;
        return TMovestep(self, move, true, false);
    }

    internal static bool TStepdirection(Ent self, float yaw, float dist)
    {
        self.IdealYaw = yaw;
        Changeyaw(self);
        yaw = yaw * MathF.PI * 2 / 360;
        Vector3 move = Vector3.Zero;
        move.X = Cos(yaw) * dist;
        move.Y = Sin(yaw) * dist;
        Vector3 oldorg = self.Origin;
        if (TMovestep(self, move, false, false))
        {
            float delta = self.Angles.Y - self.IdealYaw;
            if (delta > 45 && delta < 315)
                self.Origin = oldorg;
            LinkEdict(self, true);
            return true;
        }
        LinkEdict(self, true);
        return false;
    }

    internal static void TNewchasedir(Ent self, Ent targ, float dist)
    {
        float olddir = AngleMod(Rint(self.IdealYaw / 45) * 45);
        float turnaround = AngleMod(olddir - 180);
        Vector3 delta = Vec2(targ.Origin - self.Origin);
        Vector3 d = Vector3.Zero;
        d.X = ((delta.X > 10) ? 0 : ((delta.X < -10) ? 180 : DiNodir));
        d.Y = ((delta.Y < -10) ? 270 : ((delta.Y > 10) ? 90 : DiNodir));
        if (d.X != DiNodir && d.Y != DiNodir)
        {
            float tdir = 0f;
            if (d.X == 0)
                tdir = (d.Y == 90) ? 45 : 315;
            else
                tdir = (d.Y == 90) ? 135 : 215;
            if (tdir != turnaround && TStepdirection(self, tdir, dist))
                return;
        }
        if (Random() <= 0.333f || Abs(delta.Y) > Abs(delta.X))
            d = Vec2(d.Y, d.X);
        if (d.X != DiNodir && d.X != turnaround && TStepdirection(self, d.X, dist))
            return;
        if (d.Y != DiNodir && d.Y != turnaround && TStepdirection(self, d.Y, dist))
            return;
        if (olddir != DiNodir && TStepdirection(self, olddir, dist))
            return;
        if (Random() <= 0.5f)
        {
            for (int j = 0; j <= 315; j += 45)
            {
                if (j != turnaround && TStepdirection(self, j, dist))
                    return;
            }
        }
        else
        {
            for (int j = 315; j >= 0; j -= 45)
            {
                if (j != turnaround && TStepdirection(self, j, dist))
                    return;
            }
        }
        if (turnaround != DiNodir && TStepdirection(self, turnaround, dist))
            return;
        self.IdealYaw = olddir;
        if (!TCheckbottom(self))
            self.Flags |= FlPartialground;
    }

    internal static void TMovetogoal(Ent self, float dist)
    {
        if (StatusActive(QuakeStatusEffectId.Slowness, self))
            dist *= 0.15f;
        if (StatusActive(QuakeStatusEffectId.JesterSpeed, self))
            dist *= 1.5f;
        if (Random() < 0.75f && StatusActive(QuakeStatusEffectId.Confused, self))
            self.IdealYaw = Crandom() * 180;
        if (!(IsOnGround(self) || (self.Flags & FlSwim) != 0 || (self.Flags & FlFly) != 0))
            return;
        Vector3 rdist = V(1, 1, 1) * dist;
        if ((self.Monsterdef.Spawnflags & MonsterBit.Passtarget) == 0 && self.Enemy && BoxesOverlap(self.Goalentity.Absmin, self.Goalentity.Absmax, self.Absmin - rdist, self.Absmax + rdist))
            return;
        if (Random() <= 0.333f || !TStepdirection(self, self.IdealYaw, dist))
            TNewchasedir(self, self.Goalentity, dist);
    }

    internal static float Range(Ent self, Ent targ)
    {
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        Vector3 offset = V(1, 1, 1);
        if (BoxesOverlap(self.Absmin - offset, self.Absmax + offset, targ.Absmin - offset, targ.Absmax + offset))
            return RangeMelee;
        Vector3 ranges = RangesNormal;
        if ((self.Spawnflags & SpawnflagNearsighted) != 0 || self.Monsterdef == Monsters.Squeak || self.Monsterdef == Monsters.PvZombieBalloon)
        {
            if (self.Enemy)
                ranges = RangesNormal * 0.8f;
            else
                ranges = RangesNearsighted;
        }
        else if (self.Monsterdef == Monsters.Chicken)
            ranges = RangesChicken;
        if (VLen(spot1 - spot2) < ranges.X)
            return RangeMelee;
        if (VLen(spot1 - spot2) < ranges.Y)
            return RangeNear;
        if (VLen(spot1 - spot2) < ranges.Z)
            return RangeMid;
        return RangeFar;
    }

    internal static bool Visible(Ent self, Ent targ)
    {
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        TraceLine(spot1, spot2, MoveNomonsters, self);
        if (trace_inopen && trace_inwater)
            return false;
        bool drivingCheck = true;
        if (trace_fraction == 1 && drivingCheck)
        {
            self.VisibleDistance = VLen(spot2 - spot1);
            return true;
        }
        return false;
    }

    internal static bool Infront(Ent self, Ent targ)
    {
        if (IsPlayer(self))
            MakeVectors(self.VAngle);
        else
            FixedMakeVectors(self.Angles);
        Vector3 vec = Normalize(targ.Origin - self.Origin);
        float dot = Dot(vec, v_forward);
        float dottarget = VisionconeNormal;
        if (self.Monsterdef == Monsters.Squeak)
            dottarget = 0;
        else if (IsPlayer(self) || (self.Spawnflags & SpawnflagNearsighted) != 0)
            dottarget = VisionconeNearsighted;
        return (dot > dottarget);
    }

    internal static bool VisblockedWide(Ent self, Ent targ, Vector3 sOfset, Vector3 tOfset)
    {
        Vector3 spot3 = Vector3.Zero;
        Vector3 trLine = Vector3.Zero;
        bool trLeftmon = false;
        bool trRightmon = false;
        FixedMakeVectors(self.Angles);
        Vector3 spot1 = self.Origin + sOfset.X * v_forward + sOfset.Y * v_right + sOfset.Z * v_up;
        Vector3 spot2 = targ.Origin + tOfset;
        TraceLine(spot1, spot2, 0, self);
        if (trace_ent == targ)
            trLine.X = 1;
        if (trace_inopen && trace_inwater)
            trLine.X = 0;
        spot3 = spot1 - (v_right * 16);
        TraceLine(spot3, spot2, 0, self);
        if (trace_ent == targ)
            trLine.Y = 1;
        else if (trace_ent)
            trLeftmon = true;
        spot3 = spot1 + (v_right * 16);
        TraceLine(spot3, spot2, 0, self);
        if (trace_ent == targ)
            trLine.Z = 1;
        else if (trace_ent)
            trRightmon = true;
        bool trResult = true;
        if (trLine.X + trLine.Y + trLine.Z == 3)
            trResult = false;
        else if (trLine.X != 0)
        {
            if (trLeftmon || trRightmon)
                trResult = true;
            else if (trLine.Y + trLine.Z == 1)
                trResult = false;
        }
        return trResult;
    }

    internal static bool ZOverlap(Ent self, Ent targ)
    {
        return (self.Absmin.Z < targ.Absmax.Z && targ.Absmin.Z < self.Absmax.Z);
    }

    /// <summary>The living players take turns: a monster looks at one of them for a tenth of a second.</summary>
    internal static Ent TCheckclient(Ent self)
    {
        List<Ent> players = [.. Clients()];
        if (players.Count == 0)
            return World;
        if (Time - self.Lastchecktime >= 0.1f)
        {
            self.Lastchecktime = Time;
            for (int tried = 0; tried < players.Count; tried++)
            {
                self.Lastcheck = (self.Lastcheck + 1) % players.Count;
                if (Seen(players[(int)self.Lastcheck])) break;
            }
        }
        Ent ent = players[(int)self.Lastcheck % players.Count];
        return Seen(ent) && CheckPvs(self.Origin + self.ViewOfs, ent) ? ent : World;

        static bool Seen(Ent it) => !WasFreed(it) && it.Health > 0 && (it.Flags & FlNotarget) == 0;
    }

    internal static void UpdateCharmerGoal(Ent self)
    {
        if (self.Huntingcharmer == 1)
        {
            Ent targ = self.TriggerField ? self.TriggerField : SpawnEntity();
            self.TriggerField = targ;
            SetOrigin(targ, self.Charmer.Origin);
            self.Huntingcharmer = 2;
            self.Goalentity = targ;
        }
        else if (self.Huntingcharmer == 2)
        {
            Ent targ = self.TriggerField;
            if (Time >= targ.LastTeleport)
            {
                targ.LastTeleport = Time + 0.25f;
                TraceLine(self.Origin, self.Charmer.Origin, 1, self);
                if (trace_fraction == 1f)
                    SetOrigin(targ, self.Charmer.Origin);
            }
        }
        else
        {
            Vector3 d = Normalize(self.Origin - self.Charmer.Origin);
            Ent targ = self.TriggerField;
            SetOrigin(targ, self.Charmer.Origin + (d * 300));
        }
    }

    internal static void TeleportToTarget(Ent self, Ent targ, bool showEffect)
    {
        TraceBox(targ.Origin, self.Mins, self.Maxs, targ.Origin, MoveNomonsters, targ);
        if (trace_startsolid)
            return;
        MakeVectors(targ.Angles);
        Vector3 dir = Vector3.Zero;
        float r = Random();
        if (r < 0.33f)
            dir = v_right;
        else if (r < 0.66f)
            dir = -v_right;
        else
            dir = -v_forward;
        Vector3 from = self.Origin;
        Vector3 oldvel = self.Velocity;
        self.Velocity = dir * 600 + v_up * 220;
        SetOrigin(self, targ.Origin);
        TraceToss(self, targ);
        if (trace_startsolid || VLen(trace_endpos - targ.Origin) < 32)
        {
            SetOrigin(self, from);
            self.Velocity = oldvel;
            return;
        }
        self.Velocity = oldvel;
        SetOrigin(self, trace_endpos);
        if (showEffect)
        {
            TeTeleport(self.Origin);
            TeTeleport(from);
        }
        UnsetOnGround(self);
    }

    internal static bool CanTeleportToTarget(Ent self, Ent targ, float tprange)
    {
        if (!Cvars.PetsTeleport || GameType == GametypeHorde)
            return false;
        if (self.Health <= 0)
            return false;
        if (!IsOnGround(targ) && (self.Flags & FlFly) == 0)
            return false;
        if ((self.Monsterdef.Spawnflags & MonsterBit.Stationary) != 0 || GameOver)
            return false;
        return VLen(self.Origin - targ.Origin) > tprange;
    }

    internal static void HuntCharmer(Ent self)
    {
        self.Huntingcharmer = 1f;
        UpdateCharmerGoal(self);
        SetThink(self, self.ThWalk);
        self.IdealYaw = VecToYaw(self.Goalentity.Origin - self.Origin);
        self.Nextthink = Time + 0.1f;
    }

    internal static void FleeCharmer(Ent self)
    {
        self.Huntingcharmer = 1f;
        UpdateCharmerGoal(self);
        self.Huntingcharmer = 3;
        SetThink(self, self.ThWalk);
        self.Nextthink = Time + 0.1f;
    }

    internal static void StopHuntingCharmer(Ent self)
    {
        self.Goalentity = World;
        if (self.Huntingcharmer > 1 && self.TriggerField)
            Delete(self.TriggerField);
        self.TriggerField = World;
        self.Huntingcharmer = 0f;
        SetThink(self, self.ThStand);
        self.Nextthink = Time + 0.1f;
    }

    internal static void HuntTarget(Ent self)
    {
        self.Goalentity = self.Enemy;
        if (self.ThRun is not null)
        {
            SetThink(self, self.ThRun);
            self.Nextthink = Time + 0.1f;
        }
        self.IdealYaw = VecToYaw(self.Enemy.Origin - self.Origin);
        self.AttackFinished = Time + 1;
    }

    internal static void FoundTarget(Ent self)
    {
        bool nyxInvis = (self.Enemy.MChampion == "Nyx" && self.Enemy.StatNyxInvis);
        if (!self.Enemy || self.Enemy.Health <= 0 || (self.Enemy.Flags & FlNotarget) != 0 || nyxInvis)
        {
            self.Enemy = World;
            if (self.ThStand is not null)
            {
                SetThink(self, self.ThStand);
                self.Nextthink = Time + 0.1f;
            }
            return;
        }
        if (IsPlayer(self.Enemy))
        {
            if (self.Charmed)
            {
                self.Enemy = World;
                return;
            }
            SightEntity = self;
            SightEntityTime = Time;
        }
        else if (self.Charmed && self.Enemy.Charmed)
        {
            self.Enemy = World;
            return;
        }
        QuakeMonsterScript? mon = self.Monsterdef;
        if ((self.Spawnflags & MonsterNosightsound) == 0 && mon.Sight is not null && !mon.Sight!(mon, self))
            return;
        if ((self.Spawnflags & MonsterWaketrigger) != 0 && self.Target4.Length != 0)
        {
            SubUseTargetsEx(self, self.Enemy, self.Enemy, Bit(1) | Bit(2) | Bit(3), false);
            self.Target4 = "";
        }
        if (IsPlayer(self.Enemy) && !self.IsFrozen && self.Target.Length != 0 && (self.Spawnflags & SpawnAltTarg) != 0 && IsQBJMap())
        {
            SubUseTargetsEx(self, self.Enemy, self.Enemy, Bit(2) | Bit(3) | Bit(4), false);
            self.Target = "";
        }
        if (self.MoveMovetype == MovetypeStep && self.Movedir != Vector3.Zero)
        {
            self.Velocity = self.Movedir;
            UnsetOnGround(self);
            self.Movedir = Vector3.Zero;
        }
        self.ShowHostile = Time + 1;
        self.AggroTime = Time;
        HuntTarget(self);
    }

    internal static bool FindTarget(Ent self)
    {
        Ent client = World;
        if ((self.Spawnflags & MonsterAttackFriend) != 0 && self.Target.Length != 0 && IsMGMap())
        {
            RandomSelectionInit();
            foreach (Ent it in EntitiesWhere(static e => e.Targetname, self.Target))
            {
                if (it.Takedamage == 0)
                    continue;
                RandomSelectionAdd(it, 1, 1);
            }
            Ent f = RandomSelectionEnt;
            if (f)
            {
                self.Enemy = f;
                FoundTarget(self);
                return true;
            }
        }
        if (self.Charmed)
        {
            if (self.Huntingcharmer > 0)
            {
                float tpMaxrange = 1024;
                if (self.GrinchMax)
                    tpMaxrange = 512;
                if (IsPlayer(self.Charmer) && Time >= self.Charmer.LastTeleport && CanTeleportToTarget(self, self.Charmer, tpMaxrange))
                {
                    self.Charmer.LastTeleport = Time + 0.25f;
                    TeleportToTarget(self, self.Charmer, true);
                }
                UpdateCharmerGoal(self);
                if (VLen(self.Origin - self.Goalentity.Origin) < MinCharmerDistance)
                {
                    if ((self.Huntingcharmer == 3) && (VLen(self.Origin - self.Goalentity.Origin) > ToocloseCharmerDistance))
                        return false;
                    StopHuntingCharmer(self);
                    return true;
                }
            }
            else if (VLen(self.Origin - self.Charmer.Origin) > MaxCharmerDistance)
            {
                HuntCharmer(self);
                return false;
            }
            else if (VLen(self.Origin - self.Charmer.Origin) < ToocloseCharmerDistance)
            {
                FleeCharmer(self);
                return false;
            }
        }
        if ((self.Spawnflags & 4) != 0 && IsImpelMap())
            return false;
        if ((self.Spawnflags & MonsterIgnoreplayer) != 0 && !IsMGMap())
            return false;
        if ((self.Monsterdef.Spawnflags & MonsterBit.Ignoreplayer) != 0)
            return false;
        if (GameType == GametypeTd && !self.Charmed && self.Category == CategoryMonster && (self.Monsterdef.Spawnflags & MonsterBit.Boss) == 0)
        {
            Ent selected = World;
            float dist = 256;
            foreach (Ent it in InRadius(self.Origin, dist))
            {
                if (!(it != self && it.MonsterAttack && (it.Flags & FlNotarget) == 0 && it.Health > 0))
                    continue;
                if (SameClipgroup(it, self))
                    continue;
                if (IsPlayer(it) && VLen(it.Origin - self.Origin) > 64)
                    continue;
                dist = 256;
                if (self.Monsterdef == Monsters.PvZombieBalloon && it.Classname != "td_tower")
                    dist *= 0.5f;
                if (Visible(self, it) && self.VisibleDistance < dist)
                {
                    selected = it;
                    dist = self.VisibleDistance;
                }
            }
            if (!selected)
                return false;
            client = selected;
        }
        else if (SightEntityTime >= Time - 0.1f && (self.Spawnflags & 3) == 0 && !self.Charmed)
        {
            client = SightEntity;
            if (client.Enemy == self.Enemy)
                return true;
        }
        else if (self.Charmed)
        {
            Ent selected = World;
            float dist = CharmedRadius;
            foreach (Ent it in InRadius(self.Origin, CharmedRadius))
            {
                if (!(IsMonster(it) && (it.Flags & FlNotarget) == 0 && it.Health > 0))
                    continue;
                if (self.Monsterdef != Monsters.Squeak && (it.Monsterdef.Spawnflags & MonsterBit.Undead) != 0)
                    continue;
                if (self.ThMissile is null && (it.Flags & FlFly) != 0)
                    continue;
                if (Visible(self, it) && self.VisibleDistance < dist)
                {
                    if (it != self && it != self.Charmer && it.Charmer != self.Charmer)
                    {
                        selected = it;
                        dist = self.VisibleDistance;
                    }
                }
            }
            if (!selected)
                return false;
            client = selected;
        }
        else
        {
            client = TCheckclient(self);
            if (!client)
                return false;
        }
        if (client == self.Enemy)
            return false;
        if (client.MChampion == "FloydChamp")
            return false;
        if (client.MChampion == "Nyx" && client.StatNyxInvis)
            return false;
        if (!self.Charmed && (client.Flags & FlNotarget) != 0)
            return false;
        if (StatusActive(QuakeStatusEffectId.Invisibility, client))
            return false;
        if ((self.Monsterdef.Spawnflags & MonsterBit.Notarget) != 0)
            return false;
        float r = Range(self, client);
        if (r == RangeFar && (self.Monsterdef.Spawnflags & MonsterBit.Boss) == 0 && self.Monsterdef != Monsters.Snowman)
            return false;
        if (!Visible(self, client))
            return false;
        if (!(self.Charmed))
        {
            if (r == RangeNear)
            {
                if (client.ShowHostile < Time && !Infront(self, client))
                    return false;
                if (client.ShowHostile < Time && (self.Monsterdef.Spawnflags & MonsterBit.Lookat) != 0 && !Infront(client, self))
                    return false;
            }
            else if (r == RangeMid)
            {
                if (!Infront(self, client))
                    return false;
                if ((self.Monsterdef.Spawnflags & MonsterBit.Lookat) != 0 && !Infront(client, self))
                    return false;
            }
        }
        self.Enemy = client;
        if (!self.Charmed && !self.Enemy.Charmed && !IsPlayer(self.Enemy) && !self.Enemy.MonsterAttack)
        {
            self.Enemy = self.Enemy.Enemy;
            if ((!IsPlayer(self.Enemy) && !self.Enemy.MonsterAttack) || self.Enemy.Health < 1 || (self.Enemy.Flags & FlNotarget) != 0)
            {
                self.Enemy = World;
                return false;
            }
        }
        if ((self.Monsterdef.Spawnflags & MonsterBit.Noaggro) == 0)
            FoundTarget(self);
        return true;
    }

    internal static string FootstepSound(string input, float index)
    {
        index = Bound(1, index, 5);
        return StrCat("steps/", input, Ftos(index), ".wav");
    }

    internal static void MonsterFootstep(Ent self, bool altfoot)
    {
        float footvol = 0f;
        float footstep = 0f;
        float footstepnext = 0f;
        if (self.Health < 1)
            return;
        if (self.MoveMovetype == MovetypeNoclip)
            return;
        if (self.Watertype < ContentEmpty)
            return;
        if (self.Steptype == FsFlying)
            return;
        if (IsPlayer(self))
            footvol = 0.2f + Random() * 0.6f;
        else if (self.Enemy)
            footvol = 1;
        else if (self.Monsterdef == Monsters.Rottweiler)
            footvol = 0.2f + Random() * 0.6f;
        else
            footvol = 0.7f + Random() * 0.3f;
        if (altfoot)
        {
            footstep = self.Altsteptype;
            if (self.Altsteplast < 1)
                self.Altsteplast = Rint(1 + Random() * 4);
            footstepnext = Rint(self.Altsteplast + 1);
            if (footstepnext > 5)
                footstepnext = Rint(1 + Random() * 4);
            self.Altsteplast = footstepnext;
        }
        else
        {
            footstep = self.Steptype;
            if (self.Steplast < 1)
                self.Steplast = Rint(1 + Random() * 4);
            if (IsPlayer(self))
            {
                footstepnext = Rint(self.Steplast + Random() + Random() + Random());
                if (footstepnext > 5)
                    footstepnext -= 5;
            }
            else
            {
                footstepnext = Rint(self.Steplast + 1);
                if (footstepnext > 5)
                    footstepnext = Rint(1 + Random() * 4);
            }
            self.Steplast = footstepnext;
        }
        string stepsound = "misc/null.wav";
        switch (footstep)
        {
            case FsTypelight:
                stepsound = FootstepSound("light", footstepnext);
                break;
            case FsTypemedium:
                stepsound = FootstepSound("medium", footstepnext);
                break;
            case FsTypeheavy:
                stepsound = FootstepSound("heavy", footstepnext);
                break;
            case FsTypelarge:
                stepsound = FootstepSound("large", footstepnext);
                break;
            case FsTypegiant:
                stepsound = FootstepSound("giant", footstepnext);
                break;
            case FsTypecustom:
                if (footstepnext < 2)
                    stepsound = self.Stepc1;
                else if (footstepnext < 3)
                    stepsound = self.Stepc2;
                else if (footstepnext < 4)
                    stepsound = self.Stepc3;
                else if (footstepnext < 5)
                    stepsound = self.Stepc4;
                else
                    stepsound = self.Stepc5;
                break;
            case FsTypedrag:
                stepsound = FootstepSound("drag", footstepnext);
                break;
            default:
                stepsound = FootstepSound("slow", footstepnext);
                break;
        }
        if (footstep == FsTypelarge)
            PlaySound(self, ChVoice, stepsound, footvol, AttnFeetl);
        else
            PlaySound(self, ChVoice, stepsound, footvol, AttnFeet);
    }

    internal static void AiForward(Ent self, float dist) { TWalkmove(self, self.Angles.Y, dist); }

    internal static void AiBack(Ent self, float dist) { TWalkmove(self, (self.Angles.Y + 180), dist); }

    internal static void AiPain(Ent self, float dist) { AiBack(self, dist); }

    internal static void AiPainforward(Ent self, float dist) { TWalkmove(self, self.IdealYaw, dist); }

    internal static void AiWalk(Ent self, float dist)
    {
        if (!IsMonster(self))
            return;
        self.Phase = QuakeMonsterState.Walk;
        if (FindTarget(self))
            return;
        TMovetogoal(self, dist);
        if (self.Huntingcharmer != 0)
            self.Nextthink = Time + ((self.Nextthink - Time) / 2);
    }

    internal static void AiStand(Ent self)
    {
        self.Phase = QuakeMonsterState.Idle;
        if (FindTarget(self))
            return;
        if (IsOnGround(self) && !TCheckbottom(self))
            UnsetOnGround(self);
        if (self.Pausetime != -1 && Time > self.Pausetime)
        {
            SetThink(self, self.ThWalk);
            self.Nextthink = Time + 0.1f;
        }
    }

    internal static void AiTurn(Ent self)
    {
        if (FindTarget(self))
            return;
        Changeyaw(self);
    }

    internal static void AiTurnInPlace(Ent self)
    {
        self.Nextthink = Time + 0.1f;
        self.EnemyYaw = VecToYaw(self.Enemy.Origin - self.Origin);
        float delta = Abs(self.Angles.Y - self.EnemyYaw);
        if (delta > MinAngleDelta)
        {
            self.IdealYaw = self.EnemyYaw;
            Changeyaw(self);
        }
        else
            SetThink(self, self.ThRun);
    }

    internal static Vector3 AiSteerto(Ent self, Vector3 targOrg, float turnrate)
    {
        Vector3 desireddir = Normalize(targOrg - self.Origin);
        Vector3 olddir = Normalize(self.Velocity);
        Vector3 newdir = Normalize(olddir + desireddir * turnrate);
        return newdir;
    }

    internal static void AiAccelerate(Ent self, float dt, Vector3 wishdir, float vel, float wishspeed, float accelRate)
    {
        float currentspeed = Dot(self.Velocity, wishdir);
        float addspeed = wishspeed - currentspeed;
        if (addspeed > 0)
        {
            float accelspeed = accelRate * dt * wishspeed;
            if (accelspeed > addspeed)
                accelspeed = addspeed;
            self.Velocity += accelspeed * wishdir;
        }
    }

    internal static void ChooseTurn(Ent self, Vector3 dest3)
    {
        Vector3 dir = self.Origin - dest3;
        Vector3 newdir = Vec2(trace_plane_normal.Y, trace_plane_normal.X);
        if (Dot(dir, newdir) > 0)
        {
            dir.X = 0 - trace_plane_normal.Y;
            dir.Y = trace_plane_normal.X;
        }
        else
        {
            dir.X = trace_plane_normal.Y;
            dir.Y = 0 - trace_plane_normal.X;
        }
        dir.Z = 0;
        self.IdealYaw = VecToYaw(dir);
    }

    internal static bool FacingIdeal(Ent self)
    {
        float delta = AngleMods(self.Angles.Y - self.IdealYaw);
        if (delta > 45 && delta < 315)
            return false;
        return true;
    }

    internal static bool CheckAnyAttack(Ent self)
    {
        if (!self.EnemyVisible)
            return false;
        if (self.Checkattack is not null)
            return self.Checkattack!(self);
        return CheckAttack(self);
    }

    internal static void AiRunMelee(Ent self)
    {
        self.IdealYaw = self.EnemyYaw;
        Changeyaw(self);
        if (self.ThMelee is not null && FacingIdeal(self))
        {
            self.StartMelee();
            self.AttackState = AsStraight;
        }
    }

    internal static void AiRunMissile(Ent self)
    {
        self.IdealYaw = self.EnemyYaw;
        Changeyaw(self);
        if (self.ThMissile is not null && FacingIdeal(self))
        {
            self.StartMissile();
            self.AttackState = AsStraight;
        }
    }

    internal static void AiRunSlide(Ent self, float dist)
    {
        self.IdealYaw = self.EnemyYaw;
        Changeyaw(self);
        float ofs = self.Lefty != 0 ? 90 : -90;
        if (TWalkmove(self, self.IdealYaw + ofs, dist))
            return;
        self.Lefty = 1 - self.Lefty;
        TWalkmove(self, self.IdealYaw - ofs, dist);
    }

    internal static void AiRunDodge(Ent self, float dist)
    {
        self.Nextthink = Time + 0.1f;
        float ofs = self.Lefty != 0 ? 40 : -40;
        if (Time > self.Ltime)
        {
            self.Lefty = 1 - self.Lefty;
            self.Ltime = Time + 0.8f;
        }
        float newyaw = self.EnemyYaw + ofs;
        self.IdealYaw = self.EnemyYaw;
        if (TWalkmove(self, newyaw, dist))
        {
            Changeyaw(self);
            return;
        }
        self.Lefty = 1 - self.Lefty;
        self.Ltime = Time + 0.8f;
        newyaw = self.EnemyYaw - ofs;
        self.IdealYaw = self.EnemyYaw;
        TWalkmove(self, newyaw, dist);
        Changeyaw(self);
    }

    internal static void AiRun(Ent self, float dist)
    {
        if (!IsMonster(self))
            return;
        self.Phase = QuakeMonsterState.Run;
        bool nyxInvis = (self.Enemy.MChampion == "Nyx" && self.Enemy.StatNyxInvis);
        if (WasFreed(self.Enemy) || self.Enemy.Health <= 0 || (self.Charmed && (self.Charmer == self.Enemy)) || (self.Enemy.Flags & FlNotarget) != 0 || nyxInvis)
        {
            self.Enemy = World;
            if (self.Charmed)
            {
                HuntCharmer(self);
                return;
            }
            nyxInvis = (self.Oldenemy.MChampion == "Nyx" && self.Oldenemy.StatNyxInvis);
            if (self.Oldenemy.Health > 0 && (self.Oldenemy.Flags & FlNotarget) == 0 && !StatusActive(QuakeStatusEffectId.Invisibility, self.Oldenemy) && !nyxInvis)
            {
                self.Enemy = self.Oldenemy;
                HuntTarget(self);
            }
            else
            {
                if (self.Movetarget)
                {
                    self.Goalentity = self.Movetarget;
                    self.ThWalk?.Invoke(self);
                }
                else
                    self.ThStand?.Invoke(self);
                return;
            }
        }
        self.ShowHostile = Time + 1;
        self.EnemyVisible = Visible(self, self.Enemy);
        if (self.EnemyVisible)
            self.SearchTime = Time + 5;
        if (Coop && self.SearchTime < Time && !self.Charmed)
        {
            if (FindTarget(self))
                return;
        }
        self.EnemyRange = Range(self, self.Enemy);
        self.EnemyYaw = VecToYaw(self.Enemy.Origin - self.Origin);
        if (self.AttackState == AsMissile)
        {
            AiRunMissile(self);
            return;
        }
        if (self.AttackState == AsMelee)
        {
            AiRunMelee(self);
            return;
        }
        if (CheckAnyAttack(self))
            return;
        if (self.AttackState == AsSliding)
        {
            AiRunSlide(self, dist);
            return;
        }
        if (self.AttackState == AsDodging)
        {
            AiRunDodge(self, dist);
            return;
        }
        if (self.RunStraight && Time > self.Endtime)
        {
            self.RunStraight = false;
            bool axis = TWalkmove(self, self.Angles.Y, dist);
            if (!axis)
            {
                self.Endtime = Time + 3;
                TMovetogoal(self, dist);
            }
        }
        else
            TMovetogoal(self, dist);
    }

    internal static void MonsterAnimate(Ent self, float startframe, float framecount, Action<Ent>? thinkfunc, Action<Ent>? loopfunc)
    {
        float endframe = framecount - 1;
        if (self.Animflag != startframe || self.Walkframe >= endframe)
        {
            self.Animflag = startframe;
            self.Walkframe = 0;
        }
        else
            self.Walkframe += 1;
        self.Frame = startframe + self.Walkframe;
        if (self.Walkframe >= endframe)
            SetThink(self, loopfunc);
        else
            SetThink(self, thinkfunc);
        self.Nextthink = Time + FramePeriod;
    }

    internal static Ent Spawnmonster(Ent monster, Vector3 spawnpos, Vector3 ang, QuakeMonsterScript? mon)
    {
        if (mon == null)
        {
            bool isWater = (PointContents(spawnpos) == ContentWater);
            RandomSelectionInit();
            foreach (QuakeMonsterScript it in Monsters.All)
            {
                if (it == null)
                    continue;
                if ((it.Spawnflags & MonsterBit.Swim) != 0 && !isWater)
                    continue;
                if ((it.Spawnflags & MonsterBit.Decoy) != 0)
                    continue;
                if ((it.Spawnflags & MonsterBit.Boss) != 0 || (it.Spawnflags & MonsterBit.Stationary) != 0 || (it.Spawnflags & MonsterBit.Hidden) != 0 || (it.Spawnflags & MonsterBit.Undead) != 0)
                    continue;
                if ((it.Spawnflags & MonsterBit.Xmas) != 0 && Season != SeasonXmas)
                    continue;
                if ((it.Spawnflags & MonsterBit.Part) != 0)
                    continue;
                RandomSelectionAdd(it, 1, 1);
            }
            mon = RandomSelectionMonster;
        }
        if (mon == null)
        {
            Delete(monster);
            return World;
        }
        Vector3 org = spawnpos;
        if ((mon.Spawnflags & MonsterBit.Controller) == 0)
        {
            org.Z += -mon.Mins.Z;
            SetOrigin(monster, org + V(0, 0, 1));
        }
        else
            SetOrigin(monster, org);
        monster.Angles = ang;
        monster.Classname = "monster";
        monster.SpawnfuncChecked = true;
        monster.NightmareChecked = true;
        return MonsterStart(monster, false, mon) ? monster : World;
    }

    internal static void MonsterCharm(Ent self, Ent actor, bool docharm)
    {
        if (docharm)
        {
            self.Charmed = true;
            self.Charmer = actor;
            self.Colormod = V(0, 1, 0);
            self.Clipgroup = actor.Clipgroup;
        }
        else
        {
            self.Charmed = false;
            self.Charmer = World;
            self.Colormod = Vector3.Zero;
            self.Clipgroup = null;
        }
    }

    internal static void MonsterUse(Ent self, Ent actor, Ent trigger)
    {
        bool nyxInvis = (actor.MChampion == "Nyx" && actor.StatNyxInvis);
        if (self.Enemy || self.Health <= 0 || StatusActive(QuakeStatusEffectId.Invisibility, actor) || nyxInvis || (actor.Flags & FlNotarget) != 0 || (!IsPlayer(actor) && !IsMonster(actor)))
            return;
        if ((self.Monsterdef.Spawnflags & MonsterBit.Controller) != 0)
            return;
        if (IsMonster(actor))
        {
            self.Enemy = actor.Enemy;
            self.Oldenemy = actor.Oldenemy;
        }
        else
            self.Enemy = actor;
        self.Nextthink = Time + 0.1f;
        SetThink(self, FoundTarget);
    }

    internal static void MonsterBeginWalking(Ent self, Ent actor, Ent trigger)
    {
        self.Use = MonsterUse;
        self.Pausetime = 0;
        if (self.ThWalk is not null)
        {
            SetThink(self, self.ThWalk);
            self.Nextthink = Time;
        }
    }

    internal static void MonsterStartGo(Ent self)
    {
        QuakeMonsterScript? mon = self.Monsterdef;
        bool isWalker = ((mon.Spawnflags & MonsterBit.Swim) == 0 && (mon.Spawnflags & MonsterBit.Fly) == 0);
        if (self.Rmovedir != Vector3.Zero)
        {
            MakeVectors(self.Angles);
            self.Movedir = v_forward * self.Rmovedir.X + v_right * self.Rmovedir.Y + v_up * self.Rmovedir.Z;
            self.Rmovedir = Vector3.Zero;
        }
        if (self.YawSpeed == 0)
            self.YawSpeed = (isWalker ? 20 : 10);
        if (isWalker && self.Movedir == Vector3.Zero && (self.Spawnflags & SpawnTriggered) == 0)
        {
            self.Origin = self.Origin with { Z = self.Origin.Z + 1 };
            DropToFloorQcDelayedInit(self);
        }
        if ((self.Spawnflags & SpawnTriggered) != 0 && self.Movedir != Vector3.Zero)
        {
            self.Velocity = self.Movedir;
            self.Movedir = Vector3.Zero;
        }
        self.ViewOfs = ((mon.Spawnflags & MonsterBit.Swim) != 0 ? V(0, 0, 10) : V(0, 0, 25));
        self.Takedamage = DamageAim;
        self.IdealYaw = Dot(self.Angles, V(0, 1, 0));
        if (self.Use is null)
            self.Use = MonsterUse;
        if ((mon.Spawnflags & MonsterBit.Swim) == 0 && (self.Flags & FlDecoy) == 0 && ((self.Spawnflags & SpawnflagNoContentsDamage) == 0 && !IsQBJMap()) && (mon.Spawnflags & MonsterBit.Boss) == 0)
        {
            if (!self.Damagedbycontents)
                Push(Lists.Damagedbycontents, self);
            self.Damagedbycontents = true;
        }
        if ((mon.Spawnflags & MonsterBit.Swim) == 0)
            TraceBox(self.Origin, self.Mins, self.Maxs, self.Origin, MoveNomonsters, self);
        if (self.Health <= 0)
            return;
        if (MonsterCheckspawnedflag(self))
        {
            SpawnTdeath(self.Origin, self);
            if ((self.Spawnflags & MonsterSpawnedTfog) != 0)
                SpawnTfog(self.Origin);
        }
        if (self.Enemy)
        {
            if (self.ThStand is not null)
                self.ThStand?.Invoke(self);
            SetThink(self, FoundTarget);
            self.Nextthink = Time;
        }
        else if (self.Target.Length != 0)
        {
            if ((self.Spawnflags & MonsterAttackFriend) != 0)
            {
                RandomSelectionInit();
                for (Ent targ = FindChain(static e => e.Targetname, self.Target); targ; targ = targ.Chain)
                {
                    if (targ.Takedamage == 0)
                        continue;
                    RandomSelectionAdd(targ, 1, 1);
                }
                Ent f = RandomSelectionEnt;
                if (f)
                {
                    self.Enemy = f;
                    FoundTarget(self);
                    return;
                }
            }
            if (self.Movetarget && self.Movetarget.Classname == "path_corner")
                self.Goalentity = self.Movetarget;
            else
            {
                Ent targ = Find(World, static e => e.Targetname, self.Target);
                if (targ && targ.Classname == "path_corner")
                {
                    self.Movetarget = targ;
                    self.Goalentity = self.Movetarget;
                }
            }
            if (!self.Movetarget || self.Movetarget.Classname != "path_corner")
            {
                self.Pausetime = -1;
                if (self.ThStand is not null)
                {
                    SetThink(self, self.ThStand);
                    self.Nextthink = Time;
                }
            }
            else
            {
                if ((self.Spawnflags & MonsterWaitwalk) != 0)
                {
                    self.Pausetime = -1;
                    if (self.ThStand is not null)
                    {
                        SetThink(self, self.ThStand);
                        self.Nextthink = Time;
                    }
                    self.Use = MonsterBeginWalking;
                }
                else
                {
                    self.IdealYaw = VecToYaw(self.Goalentity.Origin - self.Origin);
                    if (self.ThWalk is not null)
                    {
                        SetThink(self, self.ThWalk);
                        self.Nextthink = Time;
                    }
                }
            }
        }
        else
        {
            self.Pausetime = -1;
            if (self.ThStand is not null)
            {
                SetThink(self, self.ThStand);
                self.Nextthink = Time;
            }
        }
        if (MonsterCheckspawnedflag(self))
        {
            if (GameType == GametypeHorde || GameType == GametypeTd)
                MonstersTotal += 1;
            if ((self.Spawnflags & MonsterSpawnedAngry) != 0)
                MonsterUse(self, World, World);
        }
    }

    internal static bool MonsterCheckspawnedflag(Ent self)
    {
        if ((self.Spawnflags & MonsterSpawned) == 0)
            return false;
        return IsMGMap();
    }

    internal static void StartMonster(Ent self, Ent actor, Ent trigger)
    {
        self.Solid = self.Oldsolid;
        self.Oldsolid = 0;
        self.Effects &= ~EfNodraw;
        self.Use = MonsterUse;
        MonsterStartGo(self);
    }

    internal static Ent FindTouching(Ent self, bool onlymonsters)
    {
        Vector3 mymin = self.Monsterdef.Mins;
        Vector3 mymax = self.Monsterdef.Maxs;
        Vector3 org = self.Origin + 0.5f * (mymin + mymax);
        Vector3 mysize = (mymax - mymin);
        Vector3 padding = V(2, 2, 2);
        Ent found = World;
        foreach (Ent it in InRadius(org, mysize.Z + 64))
        {
            if (it.Health <= 0 || (it.Solid == SolidNot || it.Solid == SolidTrigger) || !BoxesOverlap(self.Origin + mymin - padding, self.Origin + mymax + padding, it.Absmin, it.Absmax) || (onlymonsters && !IsMonster(it)))
                continue;
            found = it;
            break;
        }
        return found;
    }

    internal static void MonsterAppearDelayed(Ent self)
    {
        if ((self.Spawnflags & SpawnNoTfrag) != 0 && FindTouching(self, true))
        {
            self.Nextthink = Time + 0.25f;
            return;
        }
        if ((self.Spawnflags & SpawnTriggered) != 0 && (self.Spawnflags & SpawnNoTfog) == 0)
            SpawnTfog(self.Origin);
        MonsterStart(self, false, self.Monsterdef);
    }

    internal static void MonsterAppear(Ent self, Ent actor, Ent trigger)
    {
        if (self.Count == -4)
        {
            float clients = 0;
            foreach (Ent it in Clients())
            {
                if (!(IsPlayer(it) && IsPlayer(it)))
                    continue;
                clients += 1;
            }
            self.Count = clients;
        }
        bool addnew = (self.Count == 0);
        if (self.Count > 1)
        {
            self.Count -= 1;
            addnew = true;
        }
        if (addnew)
        {
            Ent newmon = SpawnEntity();
            CopyEntity(self, newmon);
            Push(Lists.Moveables, newmon);
            Push(Lists.Monsters, newmon);
        }
        float timer = self.Delay != 0 ? self.Delay : 0;
        if (self.Wait != 0)
            timer = self.Wait + Random() * self.Rand;
        SetThink(self, MonsterAppearDelayed);
        self.Nextthink = Time + timer;
        self.Use = null;
        if ((self.Spawnflags & SpawnInstawake) != 0 && (IsMonster(actor) || IsPlayer(actor)))
        {
            if (IsMonster(actor))
            {
                self.Enemy = actor.Enemy;
                self.Oldenemy = actor.Oldenemy;
            }
            else
                self.Enemy = actor;
        }
    }

    internal static bool MonsterAppearCheck(Ent self, QuakeMonsterScript? monsterId)
    {
        bool checkTriggered = (self.Spawnflags & SpawnTriggered) != 0;
        if (IsMGMap())
            checkTriggered = false;
        else if (IsAlkalineMap())
            checkTriggered = (self.Spawnflags & MonsterSpawntriggered) != 0;
        if ((monsterId.Spawnflags & MonsterBit.Appear) == 0 && !checkTriggered)
            return false;
        if (self.Targetname.Length == 0)
            return false;
        if (self.Count == -4 && !Coop)
            self.Count = 0;
        SetThink(self, null);
        self.Monsterdef = monsterId;
        self.Nextthink = 0;
        self.Use = MonsterAppear;
        self.Flags = FlMonster;
        if (self.Count == 0)
            self.Count = 1;
        if (self.Count == -1)
            self.Count = 1;
        if (self.Count != -4 && self.Count != 0)
            self.Flags |= FlSpawning;
        if ((self.Flags & FlSpawning) != 0)
            MonstersTotal += self.Count;
        return true;
    }

    internal static QuakeMonsterScript? MonsterRandomize(Ent self, QuakeMonsterScript? mon)
    {
        self.NightmareChecked = true;
        if ((mon.Spawnflags & MonsterBit.Decoy) != 0)
            return mon;
        if (Cvars.Nonightmare != "" && Cvars.Nonightmare.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(MapName, StringComparer.OrdinalIgnoreCase))
            return mon;
        if (Substring(World.Model, 0, 12) == "maps/dogjam_")
            return mon;
        if (IsQBJMap() || mon == Monsters.Swarmer || mon == Monsters.Blister || mon == Monsters.Amalgam)
            return mon;
        if ((mon.Spawnflags & MonsterBit.Hidden) != 0)
            return mon;
        bool floyd = (Substring(World.Model, 0, 9) == "maps/ffj_");
        bool minecraft = IsMCJMap();
        RandomSelectionInit();
        foreach (QuakeMonsterScript it in Monsters.All)
        {
            if ((it.Spawnflags & MonsterBit.Decoy) != 0)
                continue;
            if ((it.Spawnflags & MonsterBit.Hidden) != 0)
                continue;
            if ((it.Spawnflags & MonsterBit.Undead) != 0)
                continue;
            if ((it.Spawnflags & MonsterBit.Boss) != 0)
                continue;
            if ((it.Spawnflags & MonsterBit.Swim) != 0)
                continue;
            if ((it.Spawnflags & MonsterBit.Fly) != 0 && (mon.Spawnflags & MonsterBit.Fly) == 0)
                continue;
            if ((mon.Spawnflags & MonsterBit.Fly) != 0 && (it.Spawnflags & MonsterBit.Fly) == 0)
                continue;
            if ((it.Spawnflags & MonsterBit.Xmas) != 0 && Season != SeasonXmas)
                continue;
            if ((it.Spawnflags & MonsterBit.Blocky) == 0 && minecraft)
                continue;
            if ((it.Spawnflags & MonsterBit.Blocky) != 0 && !minecraft)
                continue;
            if (it == Monsters.Swarmer || it == Monsters.Blister || it == Monsters.Amalgam)
                continue;
            TraceBox(self.Origin, it.Mins, it.Maxs, self.Origin, MoveWorldonly, self);
            if (trace_startsolid)
                continue;
            float prio = (floyd && it == Monsters.Floyd) ? 2 : 1;
            RandomSelectionAdd(it, 1, prio);
        }
        if (RandomSelectionMonster == QuakeMonsterScript.None)
            RandomSelectionMonster = mon;
        return RandomSelectionMonster;
    }

    internal static void MonsterSetup(Ent self, QuakeMonsterScript? mon)
    {
        if (!Contains(Lists.Monsters, self))
            Push(Lists.Monsters, self);
        mon.Setup!(mon, self);
        self.MaxHealth = self.Health;
        if ((self.Realowner.Monsterdef.Spawnflags & MonsterBit.Controller) != 0)
        {
            self.Realowner.MaxHealth += self.MaxHealth;
            self.Realowner.Health += self.Health;
        }
        if (GameType != GametypeHorde && !self.Charmed && self.Health > 0 && ((mon.Spawnflags & MonsterBit.Boss) != 0 || (mon.Spawnflags & MonsterBit.Controller) != 0) && (mon.Spawnflags & MonsterBit.Part) == 0)
        {
            if (Cvars.Bossbars != 0)
                BossbarSpawn(self, mon);
        }
    }

    /// <summary>What the weapons of the players have to know about a kind of monster.</summary>
    private static TargetTraits TraitsOf(QuakeMonsterScript mon)
    {
        TargetTraits traits = TargetTraits.None;
        void Set(int bit, TargetTraits trait) { if ((mon.Spawnflags & bit) != 0) traits |= trait; }
        Set(MonsterBit.Undead, TargetTraits.Undead);
        Set(MonsterBit.Metal, TargetTraits.Metal);
        Set(MonsterBit.Explosionresistant, TargetTraits.ExplosionResistant);
        Set(MonsterBit.Boss, TargetTraits.Boss);
        Set(MonsterBit.Stationary, TargetTraits.Stationary);
        Set(MonsterBit.Decoy, TargetTraits.Decoy);
        return traits;
    }

    internal static bool MonsterStart(Ent self, bool checkAppear, QuakeMonsterScript? mon)
    {
        if (GameType != GametypeHorde && GameType != GametypeTd && Skill == 3 && !self.NightmareChecked && (mon.Spawnflags & MonsterBit.Boss) == 0 && (mon.Spawnflags & MonsterBit.Swim) == 0 && (mon.Spawnflags & MonsterBit.Undead) == 0 && (mon.Spawnflags & MonsterBit.Stationary) == 0)
            mon = MonsterRandomize(self, mon);
        if (mon == null)
        {
            Delete(self);
            return false;
        }
        if (checkAppear && Deathmatch != 0)
        {
            Delete(self);
            return false;
        }
        if (checkAppear && MonsterAppearCheck(self, mon))
            return true;
        StatusClear(self);
        self.Flags |= FlMonster;
        self.Monsterdef = mon;
        if ((mon.Spawnflags & MonsterBit.Swim) != 0)
            self.Flags |= FlSwim;
        if ((mon.Spawnflags & MonsterBit.Fly) != 0)
            self.Flags |= FlFly;
        if ((mon.Spawnflags & MonsterBit.Decoy) != 0)
            self.Flags |= FlDecoy;
        if ((mon.Spawnflags & MonsterBit.Controller) == 0)
        {
            self.Solid = SolidSlidebox;
            SetMovetype(self, MovetypeStep);
            if (self.Model.Length == 0 || Substring(self.Model, 0, 1) == "*")
                SetModel(self, mon.Model);
            SetSize(self, mon.Mins, mon.Maxs);
            self.Nextthink = self.Nextthink + Random() * 0.5f;
            SetThink(self, MonsterStartGo);
        }
        else
        {
            SetMovetype(self, MovetypeNone);
            self.Nextthink = Time;
            SetThink(self, ControllerThink);
        }
        self.ResistShells = 0;
        self.ResistNails = 0;
        self.ResistRockets = 0;
        self.ResistCells = 0;
        self.Host.Smb().Traits = TraitsOf(mon);
        MonsterSetup(self, mon);
        SetupMinionsupport(self);
        if (GameType == GametypeHorde)
        {
            if (!MonsterCheckspawnedflag(self) && (self.Flags & FlDecoy) == 0 && (self.Flags & FlClone) == 0 && (self.Flags & FlSpawning) == 0)
                MonstersTotal += 1;
        }
        else if (GameType == GametypeTd)
        {
            if ((self.Flags & FlDecoy) == 0 && (self.Flags & FlClone) == 0 && (self.Flags & FlSpawning) == 0 && self.Category != CategoryMonster)
                MonstersTotal += 1;
        }
        else if ((self.Flags & FlDecoy) == 0 && (self.Flags & FlClone) == 0 && (self.Flags & FlSpawning) == 0)
            MonstersTotal += 1;
        if (MonsterCheckspawnedflag(self))
        {
            self.Use = StartMonster;
            self.Oldsolid = self.Solid;
            self.Effects |= EfNodraw;
            self.Solid = SolidNot;
            SetThink(self, null);
            self.Nextthink = 0;
        }
        return true;
    }

    internal static void MonsterFade2(Ent self)
    {
        if (self.Alpha >= 0.1f)
        {
            self.Alpha = self.Alpha - 1 * FrameTime;
            self.Nextthink = Time;
        }
        else
            Delete(self);
    }

    internal static void MonsterFade(Ent self)
    {
        if (GameType != GametypeHorde && GameType != GametypeTd)
        {
            SetThink(self, null);
            return;
        }
        if (self.Alpha == 0)
            self.Alpha = 1;
        SetThink(self, MonsterFade2);
        float fadetime = 10 + Random() * 5;
        if (GameType == GametypeTd)
            fadetime *= 0.5f;
        self.Nextthink = Time + fadetime;
    }

    internal static void McmonsterVanish(Ent self) { SendEffect(QuakeEffectId.SmokeRing, self.Origin, V(0, 0, 80), 1); Delete(self); }

    internal static void McmonsterDeathanim(Ent self)
    {
        self.Angles = self.Angles with { Z = self.Angles.Z + 15 };
        // The QuakeC never asks for the next step here, which would leave the body tilted for good and a slime whole.
        self.Nextthink = Time + FramePeriod;
        if (self.Angles.Z >= 90)
        {
            self.Angles = self.Angles with { Z = 90 };
            SetThink(self, McmonsterVanish);
            self.Nextthink = Time + 0.7f;
            if (self.Think1 is not null)
                self.Think1?.Invoke(self);
        }
    }

    internal static void McmonsterDie(Ent self, Action<Ent>? deadthink)
    {
        self.Colormod = V(1, 0.6f, 0.6f);
        self.Angles = self.Angles with { Z = 0 };
        self.Nextthink = Time;
        SetThink(self, McmonsterDeathanim);
        if (deadthink is not null)
            self.Think1 = deadthink;
    }

    internal static void ControllerThink(Ent self)
    {
        self.Nextthink = Time;
        Vector3 center = Vector3.Zero;
        float myhealth = 0;
        float found = 0;
        foreach (Ent it in Each(Lists.Moveables))
        {
            if (!(it.Realowner == self && (it.Monsterdef.Spawnflags & MonsterBit.Part) != 0))
                continue;
            if (it.Health <= 0)
                continue;
            center += it.Origin;
            found += 1;
            myhealth += it.Health;
            if (it.Enemy)
                self.HadEnemy = true;
        }
        if (myhealth <= 0)
        {
            self.Health = 0;
            Killed(self, self, self, DeathType.Generic);
            SetThink(self, Delete);
            self.Nextthink = Time;
            return;
        }
        if (found > 0)
        {
            if (center.X != 0)
                center.X /= found;
            if (center.Y != 0)
                center.Y /= found;
            if (center.Z != 0)
                center.Z /= found;
            self.Origin = center;
        }
        self.Health = myhealth;
    }

    internal static Ent ControllerCreate(Ent controller, Ent monster, QuakeMonsterScript? mon)
    {
        monster.Classname = "monster";
        SetOrigin(monster, controller.Origin);
        monster.Angles = controller.Angles;
        monster.Spawnflags = controller.Spawnflags;
        monster.Charmed = controller.Charmed;
        monster.Charmer = controller.Charmer;
        monster.Colormod = controller.Colormod;
        monster.Owner = controller;
        monster.Realowner = controller;
        monster.Enemy = controller.Enemy;
        monster.Flags |= FlClone;
        monster.Category = controller.Category;
        monster.Clipgroup = controller.Clipgroup;
        monster.Scale = controller.Scale;
        monster.Angles = controller.Angles;
        Push(Lists.Moveables, monster);
        return MonsterStart(monster, false, mon) ? monster : World;
    }

    internal static Vector3 AiShotlead(Vector3 org, Vector3 targorigin, Vector3 targvelocity, float shotspeed)
    {
        if (Skill == 0)
            return targorigin - targvelocity * 0.2f;
        else if (Skill <= 1)
            return targorigin;
        return targorigin + Vec2(targvelocity) * (VLen(targorigin - org) / shotspeed);
    }

    internal static bool CheckAttack(Ent self)
    {
        if (self.EnemyRange == RangeFar)
            return false;
        if (Time < self.AttackFinished)
            return false;
        Ent targ = self.Enemy;
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        TraceLine(spot1, spot2, MoveNormal, self);
        bool drivingCheck = true;
        if (trace_ent != targ && drivingCheck && !self.Charmed)
            return false;
        if (trace_inopen && trace_inwater)
            return false;
        if ((self.EnemyRange == RangeMelee && ZOverlap(self, self.Enemy)) || (StatusActive(QuakeStatusEffectId.Invisibility, self.Enemy) && Random() < 0.1f))
        {
            if (self.ThMelee is not null)
            {
                self.StartMelee();
                return true;
            }
        }
        if (self.ThMissile is null)
            return false;
        float chance = 0f;
        if (self.EnemyRange == RangeMelee)
            chance = 0.9f;
        else if (self.EnemyRange == RangeNear)
        {
            if (self.ThMelee is not null)
                chance = 0.2f;
            else
                chance = 0.4f;
        }
        else if (self.EnemyRange == RangeMid)
        {
            if (self.ThMelee is not null)
                chance = 0.05f;
            else
                chance = 0.1f;
        }
        else
            chance = 0;
        if (self.ThMissile is not null && Random() < chance)
        {
            self.StartMissile();
            self.AttackFinished = Time + (2 * Random());
            WParryTrigger(self, 0.5f);
            return true;
        }
        return false;
    }

    internal static void AiFace(Ent self)
    {
        if (!self.Enemy)
            return;
        self.IdealYaw = VecToYaw(self.Enemy.Origin - self.Origin);
        Changeyaw(self);
    }

    internal static void AiCharge(Ent self, float d) { AiFace(self); TMovetogoal(self, d); }

    internal static void AiChargenoturn(Ent self, float dist) { TMovetogoal(self, dist); }

    internal static void AiChargeSide(Ent self)
    {
        self.IdealYaw = VecToYaw(self.Enemy.Origin - self.Origin);
        Changeyaw(self);
        FixedMakeVectors(self.Angles);
        Vector3 dtemp = self.Enemy.Origin - 30 * v_right;
        float heading = VecToYaw(dtemp - self.Origin);
        TWalkmove(self, heading, 20);
    }

    internal static bool AiCheckmelee(Ent self, float attackdist, float attackzaxis)
    {
        if (attackzaxis <= 0)
            attackzaxis = 48;
        Vector3 spot1 = self.Enemy.Origin;
        Vector3 spot2 = self.Origin;
        float zdiff = Abs(spot1.Z - spot2.Z);
        spot2.Z = 0;
        spot1.Z = spot2.Z;
        return (VLen(spot1 - spot2) <= attackdist && zdiff <= 48);
    }

    internal static void AiMelee(Ent self, string deathtype, float meleeRange, bool checkParry)
    {
        if (!self.Enemy)
            return;
        if (!AiCheckmelee(self, meleeRange, 0))
            return;
        if (checkParry && WParry(self, self.Enemy))
            return;
        float ldmg = (Random() + Random() + Random()) * 3;
        TDamage(self.Enemy, self, self, ldmg, deathtype);
    }

    internal static void AiMeleeSide(Ent self, string deathtype, float meleeRange, bool checkParry)
    {
        if (!self.Enemy)
            return;
        AiChargeSide(self);
        if (!AiCheckmelee(self, meleeRange, 0))
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        float ldmg = (Random() + Random() + Random()) * 3;
        TDamage(self.Enemy, self, self, ldmg, deathtype);
    }

    internal static bool AiMeleesmash(Ent self, string deathtype, float meleeRange, float dmgMultiplier)
    {
        if (!self.Enemy)
            return false;
        AiDamagebreakable(self, 3 * dmgMultiplier);
        if (!AiCheckmelee(self, meleeRange, 1))
            return false;
        if (!CanDamage(self.Enemy, self))
            return false;
        if (IsMonster(self.Enemy))
            dmgMultiplier *= 2;
        float ldmg = (Random() + Random() + Random()) * dmgMultiplier;
        if (ldmg < 1)
            ldmg = 1;
        if (self.Enemy.Health < ldmg)
            ldmg *= 3;
        TDamage(self.Enemy, self, self, ldmg, deathtype);
        FixedMakeVectors(self.Angles);
        SpawnMeatSpray(self, self.Origin + v_forward * (Crandom() * 100), v_right * (Crandom() * 100));
        SpawnMeatSpray(self, self.Origin + v_forward * (Crandom() * 100), v_right * (Crandom() * 100));
        return true;
    }
}
