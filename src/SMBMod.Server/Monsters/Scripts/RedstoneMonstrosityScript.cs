#nullable disable warnings
// Converted from common/monsters/monster/redstone_monstrosity.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class RedstoneMonstrosityScript
{
    [MapState] internal static Ent Tracetossent = World;
    internal const int AnimRmAwaken = 0;
    internal const int AnimRmIdle = 10;
    internal const int AnimRmDefeat = 26;
    internal const int AnimRmWalk = 37;
    internal const int AnimRmStun = 50;
    internal const int AnimRmSpit = 65;
    internal const int AnimRmLava = 86;
    internal const int AnimRmSlam = 107;
    internal const int AnimRmSwing = 122;
    internal const int AnimRmBigswing = 134;

    internal static void RmAnim(Ent self, Action<Ent>? tnk)
    {
        self.Walkframe += 1;
        if (self.Walkframe > 3)
            self.Walkframe = 0;
        self.Frame = self.Walkframe;
        self.Nextthink = Time + 0.1f;
        SetThink(self, tnk);
    }

    internal static void RmIdlesound(Ent self)
    {
        if (Random() > 0.1f)
            return;
        if (self.Enemy)
        {
            float r = Random();
            if (r < 0.33f)
                PlaySound(self, ChVoice, "redstone_monstrosity/idle5.wav", 1, AttnBoss);
            else if (r < 0.66f)
                PlaySound(self, ChVoice, "redstone_monstrosity/idle6.wav", 1, AttnBoss);
            else
                PlaySound(self, ChVoice, "redstone_monstrosity/idle7.wav", 1, AttnBoss);
        }
        else
        {
            float r = Random();
            if (r < 0.25f)
                PlaySound(self, ChVoice, "redstone_monstrosity/idle1.wav", 1, AttnBoss);
            else if (r < 0.50f)
                PlaySound(self, ChVoice, "redstone_monstrosity/idle2.wav", 1, AttnBoss);
            else if (r < 0.75f)
                PlaySound(self, ChVoice, "redstone_monstrosity/idle3.wav", 1, AttnBoss);
            else
                PlaySound(self, ChVoice, "redstone_monstrosity/idle4.wav", 1, AttnBoss);
        }
    }

    internal static void RmStand1(Ent self)
    {
        self.Walkframe += 1;
        if (self.Walkframe >= 16)
            self.Walkframe = 0;
        SetAnimofs(self, AnimRmIdle, self.Walkframe + 1, RmStand1);
        AiStand(self);
        if (self.Walkframe == 0)
            RmIdlesound(self);
    }

    internal static void RmWalk1(Ent self)
    {
        self.Walkframe += 1;
        if (self.Walkframe >= 13)
            self.Walkframe = 0;
        SetAnimofs(self, AnimRmWalk, self.Walkframe + 1, RmWalk1);
        AiWalk(self, Bound(1, Random() * 4, 4));
        if (self.Frame == 40 || self.Frame == 46)
            MonsterFootstep(self, false);
        if (self.Walkframe == 0)
            RmIdlesound(self);
    }

    internal static Vector3 RmGetspot(Ent self, Vector3 org, Vector3 dir)
    {
        QuakeMonsterScript? mon = Monsters.RedstoneCube;
        Vector3 rmin = mon.Mins;
        Vector3 rmax = mon.Maxs;
        if (!Tracetossent)
            Tracetossent = SpawnEntity("tracetossent");
        Tracetossent.Owner = self;
        Tracetossent.Dphitcontentsmask = DpcontentsSolid;
        SetSize(Tracetossent, rmin, rmax);
        SetOrigin(Tracetossent, org);
        Tracetossent.Velocity = dir * Max(600, Random() * 1000);
        TraceToss(Tracetossent, self);
        if (trace_startsolid || VLen(trace_endpos - org) < 90)
            return Vector3.Zero;
        return trace_endpos;
    }

    internal static void RmSummon1(Ent self)
    {
        SetAnimofs(self, AnimRmLava, self.Walkframe + 1, RmSummon1);
        self.Walkframe += 1;
        if (self.Walkframe >= 21)
        {
            self.Skin = 0;
            RmRun1(self);
            return;
        }
        if ((self.Walkframe + 1) == 13)
        {
            FixedMakeVectors(self.Angles);
            for (int j = 0; j < self.AttackSummon; j += 1)
            {
                float rnd = Random() * 360;
                float radians = rnd * Deg2rad;
                Vector3 dir = Vector3.Zero;
                dir.X = Cos(radians);
                dir.Y = Sin(radians);
                dir.Z = 0;
                Vector3 org = RmGetspot(self, self.Origin + V(0, 0, 64), dir);
                if (org == Vector3.Zero)
                    continue;
                TeExplosion2(org, 40, 7);
                MinionSpawn(self, org, SpawnEntity("monster"), Monsters.RedstoneCube);
            }
        }
    }

    internal static Vector3 RmCalcVelocity(Ent actor, Vector3 org, Vector3 targOrg)
    {
        Vector3 tpos1 = targOrg;
        Vector3 v = org;
        TraceLine(v, v + V(0, 0, 1) * 65535, MoveWorldonly, actor);
        float h1 = 0.75f * VLen(v - trace_endpos);
        TraceLine(v, tpos1 + V(0, 0, 1) * 65535, MoveWorldonly, actor);
        float h2 = 0.75f * VLen(tpos1 - v);
        return TubaCalcArc(v, tpos1, ((h1 < h2) ? h1 : h2));
    }

    internal static void RmSpitFire(Ent self, Ent targ)
    {
        Vector3 org = self.Origin + V(0, 0, 112);
        Vector3 targOrg = CenterOrViewOfs(targ);
        Vector3 spread = Vec2(RandomVec() * 255);
        Ent newmis = LaunchSpike(self, org, V(0, 0, 1));
        newmis.Projectiledeathtype = DeathType.RedstoneMonstrosity;
        newmis.Classname = "rm_lavaball";
        newmis.Dmg = 60;
        newmis.Velocity = RmCalcVelocity(self, org, targOrg + spread);
        newmis.Gravity = 1;
        newmis.Noise = "weapons/r_exp3b.wav";
        SetMovetype(newmis, MovetypeToss);
        SetTouch(newmis, MissileTouch);
        CsqcProjectile(newmis, true, QuakeProjectileId.RmLavaball, true);
    }

    internal static void RmSpit1(Ent self)
    {
        SetAnimofs(self, AnimRmSpit, self.Walkframe + 1, RmSpit1);
        self.Walkframe += 1;
        if (self.Walkframe >= 21)
        {
            RmRun1(self);
            return;
        }
        if ((self.Walkframe + 1) == 8)
        {
            float r = Random();
            if (r < 0.33f)
                PlaySound(self, ChWeaponA, "redstone_monstrosity/shoot1.wav", 1, AttnBoss);
            else if (r < 0.66f)
                PlaySound(self, ChWeaponA, "redstone_monstrosity/shoot2.wav", 1, AttnBoss);
            else
                PlaySound(self, ChWeaponA, "redstone_monstrosity/shoot3.wav", 1, AttnBoss);
            foreach (Ent it in Clients())
            {
                if (!(IsPlayer(it) && it.Health > 0 && DamageValidTarget(it, self)))
                    continue;
                if (Infront(self, it))
                {
                    float scount = Max(3, Rint(Random() * 6));
                    for (int j = 0; j < scount; j += 1)
                        RmSpitFire(self, it);
                }
            }
        }
    }

    internal static void RmRun1(Ent self)
    {
        self.Walkframe += 1;
        if (self.Walkframe >= 13)
            self.Walkframe = 0;
        SetAnimofs(self, AnimRmWalk, self.Walkframe + 1, RmRun1);
        if (self.Walkframe == 0)
        {
            if (Time >= self.AttackFinished && Random() < 0.33f)
            {
                AiFace(self);
                self.AttackFinished = Time + 3 + (Random() * 3);
                self.Walkframe = 0;
                RmSpit1(self);
                return;
            }
            if (Time >= self.AttackFinished && Random() < 0.2f)
            {
                PlaySound(self, ChWeaponB, "redstone_monstrosity/lava2.wav", 1, AttnBoss);
                self.Walkframe = 0;
                self.Skin = 1;
                self.AttackFinished = Time + 3 + (Random() * 3);
                RmSummon1(self);
                return;
            }
        }
        AiRun(self, Bound(3, Random() * 10, 10));
        if (self.Frame == 40 || self.Frame == 46)
            MonsterFootstep(self, false);
        if (self.Walkframe == 0 && Random() < 0.1f)
            RmIdlesound(self);
    }

    internal static void RmBigswing1(Ent self)
    {
        MonsterAnimate(self, AnimRmBigswing, 16, RmBigswing1, RmRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                if (Random() > 0.5f)
                    PlaySound(self, ChVoice, "redstone_monstrosity/arm1.wav", 1, AttnBoss);
                else
                    PlaySound(self, ChVoice, "redstone_monstrosity/arm2.wav", 1, AttnBoss);
                break;
            case 9:
                PlaySound(self, ChShots, "redstone_monstrosity/step3.wav", 1, AttnBoss);
                AiShockwave(self, V(72, 0, -22), 110, 170, 100, 40, DeathType.RedstoneMonstrosity, "misc/null");
                break;
        }
    }

    internal static void RmSwing1(Ent self)
    {
        MonsterAnimate(self, AnimRmSwing, 12, RmSwing1, RmRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                if (Random() > 0.5f)
                    PlaySound(self, ChVoice, "redstone_monstrosity/arm1.wav", 1, AttnBoss);
                else
                    PlaySound(self, ChVoice, "redstone_monstrosity/arm2.wav", 1, AttnBoss);
                break;
            case 5:
                PlaySound(self, ChShots, "redstone_monstrosity/step2.wav", 1, AttnBoss);
                AiShockwave(self, V(64, 0, -22), 60, 170, 50, 40, DeathType.RedstoneMonstrosity, "misc/null");
                break;
        }
    }

    internal static void RmSlam1(Ent self)
    {
        MonsterAnimate(self, AnimRmSlam, 15, RmSlam1, RmRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                PlaySound(self, ChVoice, "redstone_monstrosity/shortgrowl.wav", 1, AttnBoss);
                break;
            case 8:
                TRadiusDamage(self, self, 110, DeathType.RedstoneMonstrosity, self);
                PlaySound(self, ChShots, "redstone_monstrosity/step1.wav", 1, AttnBoss);
                AiShockwave(self, V(16, -68, -22), 60, 300, 300, 600, DeathType.RedstoneMonstrosity, "misc/null");
                AiShockwave(self, V(16, 68, -22), 60, 300, 300, 600, DeathType.RedstoneMonstrosity, "misc/null");
                break;
        }
    }

    internal static void RmMelee(Ent self)
    {
        if (Random() < 0.25f)
            RmSlam1(self);
        else if (Random() < 0.33f)
            RmBigswing1(self);
        else
            RmSwing1(self);
    }

    internal static void RmPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (self.Health <= 0)
            return;
        float r = Random();
        if (r < 0.25f)
            PlaySound(self, ChVoice, "redstone_monstrosity/hurt1.wav", 1, AttnBoss);
        else if (r < 0.50f)
            PlaySound(self, ChVoice, "redstone_monstrosity/hurt2.wav", 1, AttnBoss);
        else if (r < 0.75f)
            PlaySound(self, ChVoice, "redstone_monstrosity/hurt3.wav", 1, AttnBoss);
        else
            PlaySound(self, ChVoice, "redstone_monstrosity/hurt4.wav", 1, AttnBoss);
        self.PainFinished = Time + 0.2f;
    }

    internal static void RmDeath1(Ent self) { MonsterAnimate(self, AnimRmDefeat, 11, RmDeath1, CorpseThink); }

    internal static void GibRm(Ent self)
    {
        PlaySound(self, ChanAuto, "weapons/r_exp3", 1, AttnNorm);
        Ent head = ThrowGib(self, self, "progs/redstone_cube.mdl", self.Health);
        head.Skin = 1;
        float gibcount = Floor(Max(6, Random() * 12));
        for (int j = 0; j < gibcount; j += 1)
        {
            Ent gib = ThrowGib(self, self, "progs/rubble.mdl", self.Health);
            gib.Scale = Random() * 8;
        }
    }

    internal static void RmDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                GibRm(self);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "redstone_monstrosity/death.wav", 1, AttnBoss);
        self.Solid = SolidNot;
        RmDeath1(self);
    }

    internal static void RmWakeframe(Ent self)
    {
        self.Walkframe += 1;
        self.Frame = AnimRmAwaken + self.Walkframe;
        self.Nextthink = Time + FramePeriod;
        if (self.Walkframe >= 10)
            SetThink(self, MonsterStartGo);
    }

    internal static void RmWake(Ent self, Ent actor, Ent trigger)
    {
        self.Enemy = actor;
        self.Use = null;
        self.Walkframe = 0;
        SetThink(self, RmWakeframe);
        self.Nextthink = Time;
        PlaySound(self, ChVoice, "redstone_monstrosity/awaken.wav", 1, AttnBoss);
    }

    internal static void SpawnMonsterRedstoneMonstrosity(Ent self) { MonsterStart(self, true, Monsters.RedstoneMonstrosity); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Gibhealth = -120;
        actor.Health = 2500;
        actor.ThStand = RmStand1;
        actor.ThWalk = RmWalk1;
        actor.ThRun = RmRun1;
        actor.ThMelee = RmMelee;
        actor.ThPain = RmPain;
        actor.ThDie = RmDie;
        actor.Use = RmWake;
        actor.Skin = 0;
        actor.AttackSummon = Skill + 6;
        actor.Stepc1 = "redstone_monstrosity/lightstep1.wav";
        actor.Stepc2 = "redstone_monstrosity/lightstep2.wav";
        actor.Stepc3 = "redstone_monstrosity/lightstep3.wav";
        actor.Stepc4 = "redstone_monstrosity/lightstep4.wav";
        actor.Stepc5 = "redstone_monstrosity/lightstep1.wav";
        actor.Steptype = FsTypecustom;
        if (actor.Targetname.Length == 0)
        {
            if (GameType != GametypeHorde && !actor.Charmed)
                RmWake(actor, actor.Enemy, World);
        }
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "redstone_monstrosity/growl.wav", 1, AttnBoss);
        return true;
    }
}
