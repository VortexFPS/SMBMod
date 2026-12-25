#nullable disable warnings
// Converted from common/monsters/monster/empress_projectiles.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class EmpressProjectilesScript
{
    internal const int ProjFriendly = 1 << (0);
    internal const int ProjHostile = 1 << (1);

    internal static Vector3 VecSmoothstep(Vector3 v1, Vector3 v2, float amount)
    {
        amount = Bound(0, amount, 1);
        float smoothT = (amount * amount) * (3 - (2 * amount));
        Vector3 result = Vector3.Zero;
        result.X = v1.X + smoothT * (v2.X - v1.X);
        result.Y = v1.Y + smoothT * (v2.Y - v1.Y);
        result.Z = v1.Z + smoothT * (v2.Z - v1.Z);
        return result;
    }

    internal static void EmpressProjectileTouch(Ent self, Ent toucher)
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
        toucher.HurtAntispam = Time + 0.25f;
        float damage = self.Dmg != 0 ? self.Dmg : 50;
        TDamage(toucher, self, self.Owner, damage, DeathType.Empress);
    }

    internal static void EmpressProjectileTouchframe(Ent self)
    {
        Vector3 emin = self.Origin - self.Size;
        Vector3 emax = self.Origin + self.Size;
        emin -= V(1, 1, 1);
        emax += V(1, 1, 1);
        foreach (Ent it in InBox(emin, emax))
        {
            if (it == self)
                continue;
            if (it.MoveNomonsters != MoveNomonsters && it.MoveNomonsters != MoveWorldonly)
                EmpressProjectileTouch(self, it);
        }
    }

    internal static void EmpressRainbowstreakThink(Ent self)
    {
        self.Nextthink = Time + TickRate;
        float num = 140;
        float num2 = 20;
        float homeSpeed = 30 * EmpressScript.PhysScale;
        bool dospin = false;
        bool dohome = false;
        float maxrange = 800;
        float lerpval = 0.05f;
        float lerpscale = 0.1f;
        if (self.Timeleft > num)
            dospin = true;
        else if (self.Timeleft > num2)
            dohome = true;
        if (dospin)
        {
            float whoami = self.Host.Index;
            float valDiv = whoami / 6;
            float fraction = valDiv - Floor(valDiv);
            float radians = fraction + (self.Origin.X / 320) + (self.Origin.Z / 160);
            float degrees = radians * 57.29578f;
            float wave = Cos(degrees);
            Vector3 dir = Normalize(self.Velocity);
            float bspeed = VLen(self.Velocity);
            Vector3 waveVel = dir * (bspeed * wave);
            float rotation = wave * 1.5f;
            self.Velocity = EmpressScript.RotatedBy(waveVel, rotation, Vector3.Zero);
        }
        if (((int)self.State & ProjFriendly) != 0)
        {
            if (self.Enemy && (self.Enemy.Health < 1 || (self.Enemy.Flags & FlNotarget) != 0))
                self.Enemy = World;
            if (!self.Enemy)
                self.Enemy = WPickNearbyTarget(self, self.Owner, maxrange, false, false);
        }
        if (dohome)
        {
            Vector3 vel = self.Velocity;
            if (((int)self.State & ProjHostile) != 0 && self.Enemy)
                vel = EmpressScript.DirectionTo(self.Origin, CenterOrViewOfs(self.Enemy)) * homeSpeed;
            if (((int)self.State & ProjFriendly) != 0)
            {
                if (self.Enemy)
                {
                    if (self.Timeleft < 10)
                        self.Timeleft = 10;
                    vel = EmpressScript.DirectionTo(self.Origin, CenterOrViewOfs(self.Enemy)) * homeSpeed;
                }
                else
                    self.Timeleft -= 1;
            }
            float amount = EmpressScript.EmpressLerpf(lerpval, lerpscale, EmpressScript.EmpressLerpClamped(num, 30 * EmpressScript.PhysScale, self.Timeleft, true));
            self.Velocity = VecSmoothstep(self.Velocity, vel, amount);
        }
        self.FadeTime = Time + (EmpressScript.EmpressLerpClamped(240, 220, self.Timeleft, true) / 60);
        self.FadeRate = 1;
        self.Timeleft -= 1;
        if (self.Timeleft <= 0)
        {
            Delete(self);
            return;
        }
        EmpressProjectileTouchframe(self);
    }

    internal static void EmpressRainbowstreakCreate(Ent self, Vector3 org, Vector3 vel, Ent targ, float damage, bool enraged)
    {
        Ent newmis = LaunchSpike(self, org, vel);
        newmis.Projectiledeathtype = DeathType.Empress;
        newmis.Dmg = damage;
        newmis.Velocity = vel;
        SetTouch(newmis, null);
        SetThink(newmis, EmpressRainbowstreakThink);
        newmis.Nextthink = Time + TickRate;
        newmis.Timeleft = 200;
        newmis.Solid = SolidCorpse;
        newmis.State = ProjHostile;
        newmis.Dphitcontentsmask = DpcontentsBody | DpcontentsCorpse;
        newmis.Enemy = targ;
        newmis.Size = V(30, 30, 30);
        if (enraged)
            CsqcProjectile(newmis, false, QuakeProjectileId.EnragedStreak, true);
        else
            CsqcProjectile(newmis, false, QuakeProjectileId.EmpressStreak, true);
    }

    internal static void EmpressLanceThink(Ent self)
    {
        self.Nextthink = Time;
        if (Time >= self.Cnt)
        {
            Delete(self);
            return;
        }
        EmpressProjectileTouchframe(self);
    }

    internal static void EmpressLanceLaunch(Ent self)
    {
        Vector3 ang = self.Angles;
        ang.X = -ang.X;
        MakeVectors(ang);
        Vector3 org = self.Origin;
        Vector3 dir = v_forward;
        Ent newmis = LaunchSpike(self.Owner, org, dir);
        newmis.Projectiledeathtype = DeathType.Empress;
        SetTouch(newmis, null);
        SetMovetype(newmis, MovetypeNoclip);
        newmis.Dmg = self.Dmg;
        newmis.Velocity = dir * (40 * EmpressScript.PhysScale);
        newmis.Cnt = Time + 2.5f;
        SetThink(newmis, EmpressLanceThink);
        newmis.Nextthink = Time;
        newmis.Size = V(30, 30, 30);
        CsqcProjectile(newmis, true, QuakeProjectileId.EmpressLance, false);
        Delete(self);
    }

    internal static void EmpressLanceCreate(Ent self, Vector3 org, bool enraged, Vector3 dir, float damage, float timer)
    {
        Ent newmis = SpawnEntity();
        newmis.Classname = "lance_pre";
        newmis.Owner = self;
        SetMovetype(newmis, MovetypeNone);
        SetModel(newmis, "progs/proj_terraprisma.mdl");
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        SetThink(newmis, EmpressLanceLaunch);
        newmis.Nextthink = Time + 1;
        newmis.Dmg = damage;
        SetOrigin(newmis, org);
        newmis.Velocity = Vector3.Zero;
        newmis.Angles = VecToAngles(dir);
        Vector3 end = org + dir * 800;
        Broadcast("empress_lance_telegraph", org, end, Floor(timer * 255), enraged);
    }

    internal static void EmpressAuroraCreate(Ent self, Vector3 org)
    {
        Ent newmis = SpawnEntity();
        newmis.Classname = "aurora";
        SetMovetype(newmis, MovetypeNone);
        newmis.Owner = self;
        newmis.Realowner = self;
        newmis.Origin = org;
        newmis.Velocity = Vector3.Zero;
        LinkVisual(newmis, "aurora");
    }

    internal static void EmpressEverlastingThink(Ent self)
    {
        self.Nextthink = Time + TickRate;
        self.Timeleft -= 1;
        if (self.Timeleft <= 0)
        {
            Delete(self);
            return;
        }
        float turnDecay = 0.94f;
        float speedAccel = 25;
        float vertLift = 150;
        self.Speed += (speedAccel * 0.015625f);
        self.Lip *= turnDecay;
        Vector3 curAng = VecToAngles(self.Velocity);
        curAng.Y += self.Lip;
        MakeVectors(curAng);
        Vector3 horizontalVel = v_forward * self.Speed;
        self.Velocity = self.Velocity with { X = horizontalVel.X };
        self.Velocity = self.Velocity with { Y = horizontalVel.Y };
        self.Velocity = self.Velocity with { Z = Sin(Time * 2) * vertLift };
        EmpressProjectileTouchframe(self);
    }

    internal static void EmpressEverlastingCreate(Ent self, Vector3 org, Vector3 vel, Ent targ, float damage, float timer, bool enraged)
    {
        Ent newmis = LaunchSpike(self, org, vel);
        newmis.Projectiledeathtype = DeathType.Empress;
        newmis.Dmg = damage;
        newmis.Velocity = vel;
        SetTouch(newmis, null);
        SetThink(newmis, EmpressEverlastingThink);
        newmis.Nextthink = Time + TickRate;
        newmis.Timeleft = 660;
        newmis.Solid = SolidCorpse;
        newmis.State = ProjHostile;
        newmis.Dphitcontentsmask = DpcontentsBody | DpcontentsCorpse;
        newmis.Enemy = targ;
        newmis.Count = timer;
        newmis.Lip = 6;
        newmis.Speed = VLen(vel);
        newmis.Size = V(30, 30, 30);
        if (enraged)
            CsqcProjectile(newmis, false, QuakeProjectileId.EnragedEverlasting, true);
        else
            CsqcProjectile(newmis, false, QuakeProjectileId.EmpressEverlasting, true);
    }

    internal static Vector3 SundanceRotate(Ent self)
    {
        float age = Time - self.Spawntime;
        float totalLifetime = self.Cnt - self.Spawntime;
        float tickAge = age * 60;
        float fadeIn = Bound(0, tickAge / 20, 1);
        float framesRemaining = (totalLifetime - age) * 60;
        float fadeOut = Bound(0, framesRemaining / 60, 1);
        float currentScale = fadeIn * fadeOut;
        self.Scale = currentScale;
        float rotationSpeedPerFrame = 35 * 0.015625f;
        float radTurn = rotationSpeedPerFrame * 0.01745329f;
        Vector3 oldDir = self.Movedir;
        Vector3 newDir = Vector3.Zero;
        newDir.X = oldDir.X * Cos(radTurn) - oldDir.Y * Sin(radTurn);
        newDir.Y = oldDir.X * Sin(radTurn) + oldDir.Y * Cos(radTurn);
        newDir.Z = oldDir.Z;
        return newDir;
    }

    internal static void EmpressSundanceThink(Ent self)
    {
        self.Nextthink = Time + TickRate;
        if (Time >= self.Cnt)
        {
            Delete(self);
            return;
        }
        Vector3 oldang = self.Angles;
        Vector3 dir = SundanceRotate(self);
        self.Movedir = Normalize(dir);
        self.Angles = VecToAngles(dir);
        if (self.Angles != oldang)
            self.SendFlags = (int)self.SendFlags | Bit(2);
        if (self.Owner)
        {
            Vector3 org = CenterOrViewOfs(self.Owner);
            if (org != self.Origin)
            {
                SetOrigin(self, org);
                self.SendFlags = (int)self.SendFlags | Bit(1);
            }
        }
        float age = Time - self.Spawntime;
        float fadeIn = Bound(0, age * 0.33f, 1);
        float arange = 500 * fadeIn;
        Vector3 endpoint = self.Origin + (self.Movedir * arange);
        float mysize = 112 * self.Scale;
        TraceBox(self.Origin, V(-1, -1, -1) * mysize, V(1, 1, 1) * mysize, endpoint, MoveNormal, self.Owner);
        if (trace_ent.Takedamage != 0 && Time >= trace_ent.HurtAntispam)
        {
            trace_ent.HurtAntispam = Time + 0.5f;
            TDamage(trace_ent, self, self.Owner, self.Dmg, self.Projectiledeathtype);
        }
    }

    internal static void EmpressSundanceCreate(Ent self, Vector3 org, Vector3 dir, float damage, float timer, bool enraged)
    {
        Ent newmis = SpawnEntity();
        newmis.Classname = "sundance";
        SetMovetype(newmis, MovetypeNone);
        newmis.Owner = self;
        newmis.Realowner = self;
        newmis.Origin = org;
        newmis.Velocity = Vector3.Zero;
        newmis.Dmg = damage;
        newmis.Lip = timer;
        newmis.Cnt = Time + 3;
        newmis.Spawntime = Time;
        newmis.State = (enraged ? 1 : 0);
        SetThink(newmis, EmpressSundanceThink);
        newmis.Nextthink = Time + TickRate;
        newmis.Movedir = dir;
        newmis.Projectiledeathtype = DeathType.Empress;
        LinkVisual(newmis, "sundance");
        PlaySound(newmis, ChShots, "empress/star.wav", 1, AttnBoss);
    }
}
