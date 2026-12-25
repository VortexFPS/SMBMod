#nullable disable warnings
// Converted from common/monsters/monster/devourer.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class DevourerScript
{
    internal const int GridTwist = 0;
    internal const int GridHelix = 1;
    internal const int GridSquare = 2;
    internal const int GridSingle = 3;
    internal const int DogGridStrike = 1 << (4);
    internal const int DogGridBits = DogGridStrike;
    internal const float AttnDevourer = 0.015625f;
    internal const int ClipgroupDevourer = 31;
    internal const int AsDogNormal = 1;
    internal const int AsDogStraight = 2;
    internal const int AsDogGrid = 3;
    internal const int AsDogPortaldash = 4;
    internal const int DogStateNormal = 0;
    internal const int DogStatePortal = 1;
    internal const int DogStateHidden = 2;

    internal static float DogAligntogrid(float point, float gridSize)
    {
        point = Floor((point / gridSize) + 0.5f) * gridSize;
        return point;
    }

    internal static void DogGridFire(Ent self, float pattern, Vector3 from, Vector3 to)
    {
        float hitsize = 3;
        if (((int)pattern & GridSingle) != 0 || ((int)pattern & GridTwist) != 0)
            hitsize = 14;
        TraceBox(from, V(-1, -1, -1) * hitsize, V(1, 1, 1) * hitsize, to, MoveNormal, self);
        if (trace_ent.Takedamage != 0 && Time >= trace_ent.HurtAntispam)
        {
            trace_ent.HurtAntispam = Time + 0.2f;
            float damage = 40;
            if (((int)pattern & GridSingle) != 0)
                damage *= 2;
            TDamage(trace_ent, self, self, damage, DeathType.Devourer);
        }
    }

    internal static void DogGridSingle(Ent self, float pattern, Vector3 org, float gridSize, Vector3 slant)
    {
        float verticalHeight = 1500;
        float bottomZOffset = -(verticalHeight * 0.5f);
        float topZOffset = verticalHeight * 0.5f;
        Vector3 bottomSlant = slant * bottomZOffset;
        Vector3 topSlant = slant * topZOffset;
        Vector3 top = org + topSlant;
        top.Z += topZOffset;
        Vector3 bottom = org + bottomSlant;
        bottom.Z += bottomZOffset;
        DogGridFire(self, pattern, top, bottom);
    }

    internal static void DogGridTwist(Ent self, float pattern, Vector3 org, float gridSize, Vector3 slant)
    {
        float rings = 2;
        float pillarsPerRing = 10;
        float verticalHeight = 1500;
        float twistIntensity = 1.8f;
        float pinchFactor = 0.02f;
        for (int r = 1; r <= rings; r += 1)
        {
            float currentRadius = r * gridSize;
            for (int p = 0; p < pillarsPerRing; p += 1)
            {
                float baseAngle = (p / pillarsPerRing) * 6.28318f;
                float bottomZOffset = -(verticalHeight * 0.5f);
                float topZOffset = verticalHeight * 0.5f;
                float midZOffset = 0;
                Vector3 bottomSlant = slant * bottomZOffset;
                Vector3 topSlant = slant * topZOffset;
                Vector3 midSlant = slant * midZOffset;
                Vector3 bottomPt = Vector3.Zero;
                bottomPt.X = org.X + (Cos(baseAngle) * currentRadius) + bottomSlant.X;
                bottomPt.Y = org.Y + (Sin(baseAngle) * currentRadius) + bottomSlant.Y;
                bottomPt.Z = org.Z + bottomZOffset + bottomSlant.Z;
                float topAngle = baseAngle + (r * twistIntensity);
                Vector3 topPt = Vector3.Zero;
                topPt.X = org.X + (Cos(topAngle) * currentRadius) + topSlant.X;
                topPt.Y = org.Y + (Sin(topAngle) * currentRadius) + topSlant.Y;
                topPt.Z = org.Z + topZOffset + topSlant.Z;
                float midAngle = baseAngle + (r * twistIntensity * 0.5f);
                float midRadius = currentRadius * pinchFactor;
                Vector3 midPt = Vector3.Zero;
                midPt.X = org.X + (Cos(midAngle) * midRadius) + midSlant.X;
                midPt.Y = org.Y + (Sin(midAngle) * midRadius) + midSlant.Y;
                midPt.Z = org.Z + midZOffset + midSlant.Z;
                DogGridFire(self, pattern, bottomPt, midPt);
                DogGridFire(self, pattern, midPt, topPt);
            }
        }
    }

    internal static void DogGridHelix(Ent self, float pattern, Vector3 org, float segments, float gridSize)
    {
        float helixRadius = 64;
        float heightStep = 8;
        float twistSpeed = 0.25f;
        float totalHeight = segments * heightStep;
        Vector3 helixStart = org - (V(0, 0, 1) * (totalHeight * 0.5f));
        for (int i = 0; i < segments; i += 1)
        {
            float angle = i * twistSpeed;
            float currentHeight = helixStart.Z + (i * heightStep);
            Vector3 strandA = Vector3.Zero;
            strandA.X = org.X + (Cos(angle) * helixRadius);
            strandA.Y = org.Y + (Sin(angle) * helixRadius);
            strandA.Z = currentHeight;
            Vector3 strandB = Vector3.Zero;
            strandB.X = org.X - (Cos(angle) * helixRadius);
            strandB.Y = org.Y - (Sin(angle) * helixRadius);
            strandB.Z = currentHeight;
            if (Mod(i, 2) == 0)
                DogGridFire(self, pattern, strandA, strandB);
            if (i < (segments - 1))
            {
                float nextAngle = (i + 1) * twistSpeed;
                float nextHeight = helixStart.Z + ((i + 1) * heightStep);
                Vector3 nextStrandA = Vector3.Zero;
                nextStrandA.X = org.X + (Cos(nextAngle) * helixRadius);
                nextStrandA.Y = org.Y + (Sin(nextAngle) * helixRadius);
                nextStrandA.Z = nextHeight;
                Vector3 nextStrandB = Vector3.Zero;
                nextStrandB.X = org.X - (Cos(nextAngle) * helixRadius);
                nextStrandB.Y = org.Y - (Sin(nextAngle) * helixRadius);
                nextStrandB.Z = nextHeight;
                DogGridFire(self, pattern, strandA, nextStrandA);
                DogGridFire(self, pattern, strandB, nextStrandB);
            }
        }
    }

    internal static void DogGridSquare(Ent self, float pattern, Vector3 org, float segments, float gridSize, Vector3 gridSlant, Vector3 offset)
    {
        float halfGridWidth = (segments * gridSize) * 0.5f;
        float gridTotalLength = segments * gridSize;
        Vector3 totalSlantOffset = gridSlant * gridTotalLength;
        Vector3 gridStart = Vector3.Zero;
        gridStart.X = DogAligntogrid(org.X - halfGridWidth, gridSize) - (totalSlantOffset.X * 0.5f);
        gridStart.Y = DogAligntogrid(org.Y - halfGridWidth, gridSize) - (totalSlantOffset.Y * 0.5f);
        gridStart.Z = DogAligntogrid(org.Z - halfGridWidth, gridSize) - (totalSlantOffset.Z * 0.5f);
        gridStart.X += gridSize * offset.X;
        gridStart.Y += gridSize * offset.Y;
        for (int i = 0; i <= segments; i += 1)
        {
            for (int j = 0; j <= segments; j += 1)
            {
                float offsetA = i * gridSize;
                float offsetB = j * gridSize;
                Vector3 fromz = gridStart + (V(1, 0, 0) * offsetA) + (V(0, 1, 0) * offsetB);
                Vector3 toz = fromz + (V(0, 0, 1) * gridTotalLength) + (gridSlant * gridTotalLength);
                DogGridFire(self, pattern, fromz, toz);
            }
        }
    }

    internal static void DogGridPickpattern(Ent self, Vector3 org, float pattern, float randomness)
    {
        float patternGrid = pattern;
        patternGrid = (int)patternGrid & ~DogGridBits;
        switch (patternGrid)
        {
            default:
            case GridTwist:
            {
                Vector3 slant = V(0.25f, 0, 0);
                if (randomness != 0)
                    slant = V(0.75f, 0.75f, 0);
                DogGridSingle(self, pattern, org, 150, slant);
                break;
            }
            case GridHelix:
                DogGridHelix(self, pattern, org, 32, 6);
                break;
            case GridSquare:
            {
                Vector3 offset = Vector3.Zero;
                Vector3 slant = Vector3.Zero;
                if (randomness == 1)
                {
                    offset = V(-0.25f, -0.25f, 0);
                    slant = V(-1, 0, 0);
                }
                else if (randomness == 2)
                {
                    offset = V(0.5f, 0.5f, 0);
                    slant = V(1, 1, 0);
                }
                DogGridSquare(self, pattern, org, 26, 180, slant, offset);
                break;
            }
        }
    }

    internal static float DevourerShortangle(float ang1, float ang2)
    {
        return ShortAngle(AngleMods(ang1), AngleMods(ang2));
    }

    internal static void DevourerSetangle(Ent self, Vector3 ideal, float angspeed)
    {
        if (self.Angles == ideal)
            return;
        ideal -= self.Angles;
        self.Angles = self.Angles with { X = self.Angles.X + Bound(-angspeed, DevourerShortangle(ideal.X, self.Angles.X), angspeed) };
        self.Angles = self.Angles with { Y = self.Angles.Y + Bound(-angspeed, DevourerShortangle(ideal.Y, self.Angles.Y), angspeed) };
        self.Angles = self.Angles with { Z = self.Angles.Z + Bound(-angspeed, DevourerShortangle(ideal.Z, self.Angles.Z), angspeed) };
    }

    internal static Vector3 DevourerGetIdeal(Ent self, Vector3 myorg, Vector3 targorg)
    {
        Vector3 ideal = AimVec(myorg, targorg);
        ideal.X = -ideal.X;
        ideal.Z = ideal.X * 1.5f;
        return ideal;
    }

    internal static void DevourerMove(Ent self, Ent targ, float velmax, float turnrate)
    {
        float vel = VLen(self.Velocity);
        if (vel == 0)
            vel = 1;
        if (targ)
        {
            Vector3 newdir = AiSteerto(self, CenterOrViewOfs(targ), turnrate);
            self.Velocity = newdir * vel;
        }
        AiAccelerate(self, FrameTime, Normalize(self.Velocity), vel, velmax, 0.25f);
    }

    internal static void DevourerMovetogoal(Ent self, Vector3 goal)
    {
        Vector3 myorg = CenterOrViewOfs(self);
        float angspeed = 8;
        float movespeed = self.Enemy ? 700 : 400;
        if (self.Bosswave > 2)
            movespeed *= 1.25f;
        if (Time < self.DevourerChargetime)
            movespeed = 1500;
        switch (self.AttackState)
        {
            default:
            case AsDogNormal:
                angspeed = 1 + ((1 + Sin(Time * 2)) * 5);
                if (VLen(myorg - goal) <= 128)
                    angspeed = 3;
                break;
            case AsDogStraight:
                angspeed = 3;
                movespeed = 1000;
                break;
            case AsDogGrid:
            {
                Vector3 offset = Vec2(self.Origin - goal);
                if (VLen(offset) <= 0)
                    offset.X = 1;
                float currentAngle = Atan2(offset.Y, offset.X);
                float nextAngle = currentAngle + 0.15f;
                float orbitRadius = 600;
                goal.X += (Cos(nextAngle) * orbitRadius);
                goal.Y += (Sin(nextAngle) * orbitRadius);
                goal.Z += 512;
                movespeed = 500;
                break;
            }
        }
        if (self.State == DogStatePortal)
        {
            movespeed = 1200;
            angspeed = 45;
        }
        if (self.State != DogStateHidden)
        {
            if (angspeed != 0)
                angspeed /= 180;
            Vector3 newdir = AiSteerto(self, goal, angspeed);
            self.Velocity = newdir * movespeed;
        }
        if (VLen(self.Velocity) > 0)
            self.Angles = VecToAngles(self.Velocity);
    }

    internal static void DevourerGridSend(Ent self) { Broadcast("dog_grid", self.Origin, self.Cnt, self.Count); }

    internal static void DevourerGridStrike(Ent self)
    {
        self.Cnt = (int)self.Cnt | DogGridStrike;
        DevourerGridSend(self);
        PlaySound(self, ChWeaponB, "devourer/laserwall_fire.wav", 1, AttnDevourer);
        float oldsolid = self.Realowner.Dphitcontentsmask;
        self.Realowner.Dphitcontentsmask = DpcontentsBody | DpcontentsCorpse;
        DogGridPickpattern(self.Realowner, self.Origin, self.Cnt, self.Count);
        self.Realowner.Dphitcontentsmask = (int)oldsolid;
        Delete(self);
    }

    internal static void DevourerGridPrestrike(Ent self)
    {
        SetThink(self, DevourerGridStrike);
        self.Nextthink = Time + 1.5f;
        PlaySound(self, ChWeaponB, "devourer/laserwall_spawn.wav", 1, AttnDevourer);
        DevourerGridSend(self);
    }

    internal static void DevourerGridSendstrike(Ent self, Vector3 org, float pattern, float initialDelay)
    {
        Ent grid = SpawnEntity();
        grid.Classname = "devourer_grid";
        grid.Origin = org;
        grid.Realowner = self;
        grid.Owner = self;
        grid.Cnt = pattern;
        grid.Clipgroup = self.Clipgroup;
        grid.Dphitcontentsmask = DpcontentsBody | DpcontentsCorpse;
        grid.Count = 0;
        if (pattern == GridSquare)
        {
            grid.Count = self.MiscBulletcounter;
            self.MiscBulletcounter += 1;
            if (self.MiscBulletcounter > 2)
                self.MiscBulletcounter = 0;
        }
        else if (pattern == GridTwist)
        {
            grid.Count = (self.Reversed ? 1 : 0);
            self.Reversed = self.Reversed ? false : true;
        }
        SetThink(grid, DevourerGridPrestrike);
        grid.Nextthink = Time + initialDelay;
    }

    internal static void FaithFireballFire(Ent self, Vector3 org, Vector3 dir)
    {
        Vector3 spread = V(0.1f, 0.1f, 0);
        dir += (Crandom() * spread.X) * v_right + (Crandom() * spread.Y) * v_up;
        Ent newmis = LaunchSpike(self, org, dir);
        newmis.Projectiledeathtype = DeathType.Magic(DeathType.Devourer);
        newmis.Classname = "faith_fireball";
        newmis.Owner = self;
        newmis.Dmg = 60;
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Velocity = dir * 400;
        SetTouch(newmis, MissileTouch);
        CsqcProjectile(newmis, true, QuakeProjectileId.FaithFireball, true);
    }

    internal static void DevourerFaithFireball(Ent self, Ent targ)
    {
        float projcnt = Max(1, Rint(Random() * 4));
        Vector3 org = self.Origin;
        Vector3 targOrg = AiShotlead(org, targ.Origin, targ.Velocity, 400);
        Vector3 dir = Normalize(targOrg - org);
        for (int j = 0; j < projcnt; j += 1)
            FaithFireballFire(self, self.Origin, dir);
    }

    internal static void DevourerPortaldash(Ent self, Ent targ)
    {
        Vector3 dir = Normalize(targ.Origin - self.Origin);
        float dist = VLen(targ.Origin - self.Origin) * 2;
        Vector3 org = dir * dist;
        Ent portal = DevourerPortalCreate(self, org);
        self.PortalIn = portal;
    }

    internal static void DevourerAttackframe(Ent self)
    {
        if (Time < self.AttackFinished)
            return;
        Ent targ = self.Enemy;
        if (!targ)
            return;
        switch (self.AttackState)
        {
            case AsDogNormal:
                if (Time >= self.Attack2Finished)
                {
                    self.AttackFinished = Time + 5;
                    self.AttackState = AsDogGrid;
                    self.Attack2Finished = Time + 15;
                    break;
                }
                if (Time >= self.AttackFinished && self.Bosswave >= 1)
                {
                    if (Coop && Skill >= 1)
                    {
                        foreach (Ent it in Clients())
                        {
                            if (!(IsPlayer(it) && it.Health > 0 && (it.Flags & FlNotarget) == 0))
                                continue;
                            if (CheckPvs(self.Origin, it))
                                DevourerFaithFireball(self, it);
                        }
                    }
                    else
                        DevourerFaithFireball(self, targ);
                    self.AttackFinished = Time + 10 + (Random() * 5);
                }
                if (Time > self.IdleFinished && Time > self.DevourerChargetime)
                {
                    self.IdleFinished = Time + 1;
                    if (Random() < 0.1f && Infront(self, targ) && VLen(targ.Origin - self.Origin) > 1000)
                        self.DevourerChargetime = Time + 1 + Random();
                }
                break;
            case AsDogGrid:
                if (Time >= self.Attack2Finished)
                {
                    self.AttackState = AsDogNormal;
                    self.Attack2Finished = Time + 30 + Random() * 5;
                    break;
                }
                if (self.Bosswave < 3)
                    DevourerGridSendstrike(self, targ.Origin, GridTwist, 0);
                else
                    DevourerGridSendstrike(self, targ.Origin, GridSingle, 0);
                if (self.Bosswave < 1)
                    DevourerGridSendstrike(self, self.Origin, GridSquare, 0);
                else if (self.Bosswave < 2)
                {
                    DevourerGridSendstrike(self, self.Origin, GridSquare, 0.25f);
                    DevourerGridSendstrike(self, self.Origin, GridSquare, 0.5f);
                }
                else
                {
                    self.MiscBulletcounter = 1;
                    DevourerGridSendstrike(self, self.Origin, GridSquare, 0);
                    DevourerGridSendstrike(self, self.Origin, GridSquare, 0);
                }
                self.AttackFinished = Time + 4;
                break;
            case AsDogPortaldash:
                if (Time >= self.Attack2Finished)
                {
                    self.AttackState = AsDogNormal;
                    self.Attack2Finished = Time + 30 + Random() * 5;
                    break;
                }
                if (!self.PortalIn)
                {
                    self.AttackFinished = Time + 5;
                    DevourerPortaldash(self, targ);
                }
                break;
        }
    }

    internal static void DevourerResummon(Ent self, Vector3 org)
    {
        QuakeMonsterScript? mon = Monsters.TrueDevourer;
        Ent monster = SpawnEntity("monster");
        monster.Scale = self.Scale != 0 ? self.Scale : 1;
        monster.Scale *= 1.25f;
        monster.Skin = 1;
        monster.Bosswave = 3;
        MinionSpawn(self, org, monster, mon);
        monster.MaxHealth = self.MaxHealth;
        monster.Health = self.Health;
        monster.Flags &= ~FlClone;
        for (Ent ent = self; ent; ent = ent.DevourerNext)
        {
            SetThink(ent, Delete);
            ent.Nextthink = Time;
        }
    }

    internal static void DevourerFade(Ent self)
    {
        float myscale = self.Scale != 0 ? self.Scale : 1;
        if (self.DevourerFading == 1)
        {
            self.Alpha -= (Cvars.DevourerFaderate * FrameTime) / myscale;
            if (self.Alpha <= 0.01f)
            {
                self.DevourerFading = 0;
                self.State = DogStateHidden;
                self.Solid = SolidNot;
                self.Alpha = -1;
                self.PortalIn = World;
                SetOrigin(self, self.Origin);
                if (self.DevourerNext)
                    self.DevourerNext.DevourerFading = 1;
                if (!self.DevourerNext && self.Realowner)
                {
                    if (self.Realowner.Monsterdef == Monsters.Devourer)
                        DevourerResummon(self.Realowner, self.Origin + RandomVec() * 64);
                    else
                        DevourerPortaldash(self.Realowner, self.Realowner.Enemy);
                }
            }
        }
        else if (self.DevourerFading == -1)
        {
            self.Alpha += (Cvars.DevourerFaderate * FrameTime) / myscale;
            if (self.Alpha >= 1)
            {
                self.DevourerFading = 0;
                self.Solid = SolidBbox;
                self.Takedamage = DamageAim;
                self.AttackState = AsDogNormal;
                self.Alpha = 1;
                SetOrigin(self, self.Origin);
                if (self.DevourerNext)
                {
                    self.DevourerNext.Alpha = 0.01f;
                    self.DevourerNext.State = DogStateNormal;
                }
            }
        }
    }

    internal static void DevourerPortalThink(Ent self)
    {
        self.Nextthink = Time + 0.1f;
        if (self.Cnt > 0 && Time >= self.Cnt)
        {
            if (self.Realowner.PortalIn == self)
                self.Realowner.PortalIn = World;
            ZerstorerScript.VortexFade(self);
            return;
        }
        self.Frame += 1;
        if (self.Frame > 23)
            self.Frame = 0;
    }

    internal static Ent DevourerPortalCreate(Ent self, Vector3 org)
    {
        Ent portal = SpawnEntity();
        portal.Classname = "devourer_portal";
        portal.Realowner = self;
        SetMovetype(portal, MovetypeNone);
        SetModel(portal, "progs/vortex.mdl");
        SetSize(portal, V(-32, -32, -24), V(32, 32, 32));
        SetOrigin(portal, org);
        SetThink(portal, DevourerPortalThink);
        portal.Nextthink = Time + 0.1f;
        portal.Frame = 0;
        portal.Cnt = Time + 10;
        portal.Scale = 3;
        PlaySound(portal, ChTriggerSingle, "devourer/rift_open.wav", 1, AttnDevourer);
        return portal;
    }

    internal static Ent DevourerPickmovegoal(Ent self)
    {
        if (self.PortalIn)
            return self.PortalIn;
        else if (self.Enemy)
            return self.Enemy;
        else if (self.Charmer)
            return self.Charmer;
        else if (!BoxesOverlap(self.Absmin, self.Absmax, World.Mins, World.Maxs))
            return World;
        return self.DevourerPrev;
    }

    internal static void DevourerCheckwave(Ent self)
    {
        if (self.Charmed)
            return;
        if (self.Bosswave < 1 && self.Health <= (self.MaxHealth * 0.75f))
            self.Bosswave = 1;
        if (self.Bosswave < 2 && self.Health <= (self.MaxHealth * 0.65f))
        {
            self.Bosswave = 2;
            self.Health = self.MaxHealth * 0.65f;
            self.AttackState = AsDogStraight;
            for (Ent ent = self; ent; ent = ent.DevourerNext)
            {
                ent.State = DogStatePortal;
                ent.Solid = SolidNot;
                ent.Takedamage = DamageNo;
            }
            self.AttackFinished = Time + 5;
            self.Attack2Finished = Time + 5;
            Ent portal = DevourerPortalCreate(self, self.Origin + RandomVec() * 512);
            portal.Cnt = Time + 30;
            self.PortalIn = portal;
            return;
        }
        if (self.Bosswave < 4 && self.Health <= (self.MaxHealth * 0.25f))
        {
            self.Bosswave = 4;
            self.AttackState = AsDogGrid;
            self.AttackFinished = Time + 5;
            self.Attack2Finished = Time + 15;
            return;
        }
    }

    internal static void DevourerThink(Ent self)
    {
        if (!IsMonster(self))
            return;
        SetThink(self, DevourerThink);
        self.Nextthink = Time;
        DevourerCheckwave(self);
        if (self.DevourerFading == 0 && self.PortalIn && VLen(self.PortalIn.Origin - self.Origin) < 96)
            self.DevourerFading = 1;
        if (self.DevourerFading != 0 && self.State != DogStateHidden)
            DevourerFade(self);
        if (self.State == DogStateNormal)
            PlanteraScript.BossFindTarget(self);
        if (self.State != DogStateHidden)
            self.Goalentity = DevourerPickmovegoal(self);
        DevourerMovetogoal(self, CenterOrViewOfs(self.Goalentity));
        if (self.State == DogStateNormal && !self.Charmed)
            DevourerAttackframe(self);
    }

    internal static void DevourerPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.State != DogStateNormal)
            return;
        SpamSound(self, ChVoice, "destroyer/hit", 1, AttnNorm);
    }

    internal static void DevourerHitboxTouch(Ent self, Ent toucher)
    {
        Ent own = (self.Classname == "monster_hitbox") ? self.Realowner : self;
        if ((toucher.Flags & FlProjectile) != 0)
            return;
        if (Time < toucher.HurtAntispam)
            return;
        if (toucher.Takedamage == 0 || !DamageValidTarget(toucher, own))
            return;
        if (toucher == own || toucher.Owner == own)
            return;
        toucher.HurtAntispam = Time + 1;
        float damage = 30;
        if (self.Classname != "monster_hitbox")
            damage = 120;
        TDamage(toucher, self, own, damage, DeathType.Devourer);
    }

    internal static void DevourerPartThink(Ent self)
    {
        if (self.Realowner.Health < 1 || !self.Realowner || WasFreed(self.Realowner))
        {
            Delete(self);
            return;
        }
        SetThink(self, DevourerPartThink);
        self.Nextthink = Time;
        if (self.DevourerFading != 0 && self.State != DogStateHidden)
            DevourerFade(self);
        Ent targ = self.DevourerPrev;
        Vector3 myorg = CenterOrViewOfs(self);
        Vector3 targorg = CenterOrViewOfs(targ);
        Vector3 aimangle = AimVec(myorg, targorg);
        MakeVectors(aimangle);
        float myscale = self.Scale != 0 ? self.Scale : 1;
        SetOrigin(self, targ.Origin + v_forward * (-self.Maxs.Z * (myscale * 2)));
        self.Goalentity = targ;
        Vector3 ideal = DevourerGetIdeal(self, myorg, targorg);
        DevourerSetangle(self, ideal, 3);
        if (self.Solid == SolidNot)
            return;
        Vector3 emin = self.Absmin;
        Vector3 emax = self.Absmax;
        emin -= V(1, 1, 1);
        emax += V(1, 1, 1);
        foreach (Ent it in InBox(emin, emax))
        {
            if (it == self)
                continue;
            if (it.MoveNomonsters != MoveNomonsters && it.MoveNomonsters != MoveWorldonly)
                DevourerHitboxTouch(self, it);
        }
    }

    internal static Ent DevourerSpawnPart(Ent self, Ent prev, string partmdl)
    {
        QuakeMonsterScript? mon = self.Monsterdef;
        Ent ent = SpawnEntity();
        ent.Classname = "monster_hitbox";
        ent.Owner = self;
        ent.Realowner = self;
        ent.DevourerPrev = prev;
        ent.Clipgroup = self.Clipgroup;
        ent.Takedamage = DamageNo;
        ent.Solid = SolidNot;
        ent.Alpha = -1;
        ent.DevourerFading = -1;
        ent.State = DogStateHidden;
        ent.Scale = self.Scale;
        ent.Skin = self.Skin;
        ent.ThPain = DevourerPain;
        ent.Colormod = self.Colormod;
        SetModel(ent, partmdl);
        SetSize(ent, mon.Mins * ent.Scale, mon.Maxs * ent.Scale);
        ent.Angles = self.Angles;
        SetOrigin(ent, prev.Origin);
        SetThink(ent, DevourerPartThink);
        ent.Nextthink = Time;
        prev.DevourerNext = ent;
        return ent;
    }

    internal static void DevourerSpawnBody(Ent self)
    {
        Ent ent = self;
        float segments = Rint(82 * (self.Scale != 0 ? self.Scale : 1));
        for (int j = 0; j <= segments; j += 1)
            ent = DevourerSpawnPart(self, ent, "progs/devourer_body.mdl");
        ent = DevourerSpawnPart(self, ent, "progs/devourer_tail.mdl");
        ent.DevourerNext = World;
        self.DevourerPrev = ent;
    }

    internal static void DevourerHeadExplode(Ent self)
    {
        self.Nextthink = Time + 1;
        self.Cnt += 1;
        if (self.Cnt > 3)
        {
            ModeleffectSpawn("models/sphere/sphere.md3", 0, 0, self.Origin, Vector3.Zero, Vector3.Zero, Vector3.Zero, 0, 600, 0.2f, 0.1f, 1.5f);
            PlaySound(self, ChVoice, "devourer/death.wav", 1, AttnDevourer);
            Delete(self);
            return;
        }
        float r = Random();
        if (r < 0.25f)
            PlaySound(self, ChVoice, "devourer/segment_break1.wav", 1, AttnDevourer);
        else if (r < 0.50f)
            PlaySound(self, ChVoice, "devourer/segment_break2.wav", 1, AttnDevourer);
        else if (r < 0.75f)
            PlaySound(self, ChVoice, "devourer/segment_break3.wav", 1, AttnDevourer);
        else
            PlaySound(self, ChVoice, "devourer/segment_break4.wav", 1, AttnDevourer);
    }

    internal static void DevourerPartExplode(Ent self) { Ent gib = ThrowGib(self, self, self.Model, -70); gib.Scale = 0.5f; Delete(self); }

    internal static void DevourerDeath(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledInvoked:
                for (Ent ent = self; ent; ent = ent.DevourerNext)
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
        for (Ent ent = self; ent; ent = ent.DevourerNext)
        {
            ent.Velocity = Vector3.Zero;
            float stime = 2;
            if (Mod(segments, 2) != 0)
                stime = 3;
            else if (Mod(segments, 3) != 0)
                stime = 4;
            SetThink(ent, DevourerPartExplode);
            ent.Nextthink = Time + stime;
            SetTouch(ent, null);
            ent.Takedamage = DamageNo;
            ent.Solid = SolidNot;
            segments += 1;
        }
        SetThink(self, DevourerHeadExplode);
        self.Nextthink = Time + 1;
        self.Cnt = 0;
    }

    internal static void DevourerAppear(Ent self)
    {
        self.DevourerFading = -1;
        self.State = DogStateNormal;
        self.AttackFinished = Time + 5;
        self.Attack2Finished = Time + 30;
        SetThink(self, DevourerThink);
        self.Nextthink = Time;
        self.Alpha = 0.01f;
        PlaySoundAt(World, self.Origin, ChTrigger, "devourer/spawn.wav", 1, AttnDevourer);
    }

    internal static void SpawnMonsterDevourer(Ent self) { MonsterStart(self, true, Monsters.Devourer); }

    internal static void DevourerSetup(Ent actor)
    {
        if (actor.Scale == 0)
            actor.Scale = actor.Charmed ? 0.5f : 1;
        actor.Health = 30000;
        actor.Gibhealth = 0;
        SetMovetype(actor, MovetypeNoclip);
        if (actor.Clipgroup is null)
            actor.Clipgroup = ClipgroupDevourer;
        actor.AttackState = AsDogStraight;
        actor.State = DogStateHidden;
        actor.HadEnemy = true;
        actor.ThStand = DevourerThink;
        actor.ThWalk = DevourerThink;
        actor.ThRun = DevourerThink;
        actor.ThDie = DevourerDeath;
        actor.ThPain = DevourerPain;
        actor.YawSpeed = 5;
        DevourerPortalCreate(actor, actor.Origin);
        DevourerSpawnBody(actor);
        actor.Solid = SolidNot;
        actor.Takedamage = DamageNo;
        actor.Alpha = -1;
        SetThink(actor, DevourerAppear);
        actor.Nextthink = Time + 5;
    }

    internal static bool SetupDevourer(QuakeMonsterScript? self, Ent actor)
    {
        actor.Bosswave = 0;
        DevourerSetup(actor);
        return true;
    }

    internal static bool SetupTrueDevourer(QuakeMonsterScript? self, Ent actor)
    {
        DevourerSetup(actor);
        return true;
    }
}
