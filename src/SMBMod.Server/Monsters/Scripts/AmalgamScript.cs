#nullable disable warnings
// Converted from common/monsters/monster/amalgam.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class AmalgamScript
{
    internal const int AnimAmalgamIdle = 0;
    internal const int AnimAmalgamShoot = 39;
    internal const int AnimAmalgamDeath = 51;
    internal const int AnimAmalgamPain = 67;
    internal const int AnimAmalgamPainb = 71;

    internal static void SpawnMeatUndConcreteSpray(Ent self, Vector3 org, Vector3 vel)
    {
        float r = Floor(Random() * 9);
        string gibmdl = "";
        Vector3 mvel = vel;
        mvel.Z += 250 + 50 * Random();
        switch (r)
        {
            case 0:
                gibmdl = "progs/gibs/gib_conc_1.mdl";
                break;
            case 1:
                gibmdl = "progs/gibs/gib_conc_2.mdl";
                break;
            case 2:
                gibmdl = "progs/gibs/gib_conc_3.mdl";
                break;
            case 3:
                gibmdl = "progs/gibs/gib_gen_1.mdl";
                break;
            case 4:
                gibmdl = "progs/gibs/gib_gen_2.mdl";
                break;
            case 5:
                gibmdl = "progs/gibs/gib_gen_3.mdl";
                break;
            case 6:
                gibmdl = "progs/gibs/gib_gen_4.mdl";
                break;
            case 7:
                gibmdl = "progs/gibs/gib_gen_5.mdl";
                break;
            default:
                gibmdl = "progs/gibs/gib_gen_6.mdl";
                break;
        }
        Ent gib = ThrowGib(self, World, gibmdl, 0);
        gib.Velocity = mvel;
        gib.Avelocity = V(3000, 1000, 2000);
        gib.Nextthink = Time + 15 + (Random() * 15);
    }

    internal static void SpawnMeatUndConcreteBurst(Ent self, Vector3 org, Vector3 vel, float scount, bool randomOrigin)
    {
        for (float i = 0; i < scount; i = i + 1)
        {
            Vector3 randvel = vel;
            randvel = randvel + v_right * (Crandom() * 200);
            randvel = randvel + v_up * (Crandom() * 200);
            randvel = randvel + v_forward * (Crandom() * 200);
            if (randomOrigin)
            {
                org.X += Crandom() * 24;
                org.Y += Crandom() * 24;
                org.Z += Crandom() * 50 + 24;
            }
            SpawnMeatUndConcreteSpray(self, org, randvel);
        }
    }

    internal static void AmalGoopTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (self.Cnt == 0)
        {
            PlaySound(self, ChanBody, "weapons/tink1.wav", 1, AttnStatic);
            self.Cnt = 1;
        }
        if (IsPlayer(self.Owner) && (!toucher || toucher.Solid == SolidBsp))
        {
            self.Solid = SolidTrigger;
            SetOrigin(self, self.Origin);
        }
        if (toucher.Takedamage == 0)
            return;
        if (self.AttackFinished > Time)
            return;
        Ent attacker = self.Owner;
        if (!attacker || WasFreed(attacker))
            attacker = self;
        TDamage(toucher, self, attacker, self.Dmg, self.Projectiledeathtype);
        if (Random() > 0.5f)
            PlaySound(self, ChVoice, "amalg/amalg_goop1.wav", 0.6f, AttnNorm);
        else
            PlaySound(self, ChVoice, "amalg/amalg_goop2.wav", 0.6f, AttnNorm);
        GoopBlood(self, false);
        SetTouch(self, null);
        SetThink(self, Delete);
        self.Nextthink = Time;
        self.Solid = SolidNot;
    }

    internal static void AmalGoopDieLoop(Ent self)
    {
        self.Frame += 1;
        self.Alpha -= 0.04f;
        if (self.Frame >= 20)
        {
            Delete(self);
            return;
        }
        SetThink(self, AmalGoopDieLoop);
        self.Nextthink = Time + 0.05f;
    }

    internal static void AmalGoopDie(Ent self)
    {
        SetMovetype(self, MovetypeNone);
        self.Solid = SolidNot;
        self.Classname = "impact";
        self.Nextthink = Time;
        self.Frame = 0;
        self.Alpha = 1;
        if (self.Model == "progs/proj_amalgoop.mdl")
            SetModel(self, "progs/proj_amalgoop_pop.mdl");
        else
            SetModel(self, "progs/proj_amalgoop_explo_pop.mdl");
        SetSize(self, Vector3.Zero, Vector3.Zero);
        SetThink(self, AmalGoopDieLoop);
    }

    internal static void AmalGoopDrop(Ent self)
    {
        Ent item = SpawnEntity();
        item.Origin = self.Origin + V(0, 0, 24);
        item.Velocity = item.Velocity with { Z = 300 + (Random() * 100) };
        item.Velocity = item.Velocity with { X = Crandom() * 300 };
        item.Velocity = item.Velocity with { Y = Crandom() * 300 };
        item.Avelocity = V(100, 100, 100);
        item.Flags = FlItem;
        item.Solid = SolidTrigger;
        SetMovetype(item, MovetypeToss);
        item.Classname = "AmalGoop";
        SetModel(item, "progs/proj_amalgoop.mdl");
        SetSize(item, Vector3.Zero, Vector3.Zero);
        Vector3 goopSpin = Vector3.Zero;
        goopSpin.Y = (300 + Random() * 600);
        item.Avelocity = goopSpin;
        item.Skin = self.Skin;
        PlaySound(self, ChWeaponSingle, "amalg/amalgshoot.wav", 0.5f, AttnNorm);
        item.Dmg = 8;
        item.Projectiledeathtype = DeathType.Amalgam;
        SetTouch(item, AmalGoopTouch);
        SetThink(item, AmalGoopDie);
        float r = 12 + (Random() * 3);
        item.Nextthink = Time + r;
    }

    internal static void AmalGoopSpam(Ent self, float dropCount)
    {
        for (int j = 0; j < dropCount; j += 1)
            AmalGoopDrop(self);
    }

    internal static void GoopBlood(Ent self, bool forcebig)
    {
        Ent spark = SpawnEntity("goopblood");
        SetThink(spark, XBlood01);
        spark.Nextthink = Time;
        spark.Solid = SolidNot;
        if (forcebig || Random() < 0.3f)
            SetModel(spark, "progs/s_blood_128x.spr");
        else if (Random() < 0.5f)
            SetModel(spark, "progs/s_blood_96x.spr");
        else
            SetModel(spark, "progs/s_blood_64x.spr");
        SetSize(spark, Vector3.Zero, Vector3.Zero);
        SetOrigin(spark, self.Origin + V(0, 0, 16));
    }

    internal static void AmalgamNightmareBoom(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (toucher.Takedamage == 0)
            return;
        if (self.AttackFinished > Time)
            return;
        float damage = self.Dmg != 0 ? self.Dmg : 8;
        TRadiusDamage(self, self.Owner, damage, DeathType.Amalgam, self.Owner);
        Ent exp = SpawnEntity();
        exp.Nextthink = Time;
        SetThink(exp, SExplode1);
        SetModel(exp, "progs/s_explod.spr");
        SetSize(exp, Vector3.Zero, Vector3.Zero);
        SetOrigin(exp, self.Origin);
        Delete(self);
    }

    internal static void AmalgamFire(Ent self)
    {
        PlaySound(self, ChWeaponSingle, "amalg/amalgshoot.wav", 1, AttnNorm);
        FixedMakeVectors(self.Angles);
        Vector3 gorg = self.Origin + v_forward * 16;
        Vector3 dir = Normalize(self.Enemy.Origin - gorg);
        Vector3 spread = V(0.1f, 0.1f, 0) * (-15 + Random() * 45);
        dir += (Crandom() * spread.X) * v_right + (Crandom() * spread.Y) * v_up;
        Ent goop = LaunchSpike(self, gorg, dir);
        goop.Solid = SolidTrigger;
        SetMovetype(goop, MovetypeToss);
        goop.Classname = "AmalGoop";
        goop.Projectiledeathtype = DeathType.Amalgam;
        goop.Velocity = dir * (432 + (Random() * 200));
        if (Skill <= 1)
        {
            SetTouch(goop, AmalGoopTouch);
            SetModel(goop, "progs/proj_amalgoop.mdl");
            goop.Dmg = 8;
        }
        else if (Random() < 0.2f)
        {
            SetTouch(goop, AmalgamNightmareBoom);
            SetModel(goop, "progs/proj_amalgoop_explo.mdl");
            goop.Dmg = 35;
        }
        else
        {
            SetTouch(goop, AmalGoopTouch);
            SetModel(goop, "progs/proj_amalgoop.mdl");
            goop.Dmg = 8;
        }
        SetSize(goop, Vector3.Zero, Vector3.Zero);
        Vector3 goopSpin = Vector3.Zero;
        goopSpin.Y = (300 + Random() * 600);
        goop.Avelocity = goopSpin;
        goop.Skin = self.Skin;
        SetThink(goop, AmalGoopDie);
        float r = 12 + (Random() * 3);
        goop.Nextthink = Time + r;
    }

    internal static bool AmalgamCheckAttack(Ent self)
    {
        if (Time < self.AttackFinished)
            return false;
        if (!self.EnemyVisible)
            return false;
        if (self.EnemyRange >= RangeFar)
            return false;
        Ent targ = self.Enemy;
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        TraceLine(spot1, spot2, 0, self);
        if (trace_ent != targ)
            return false;
        float chance = 0f;
        if (self.EnemyRange <= RangeMelee)
            chance = 0.9f;
        else if (self.EnemyRange == RangeNear)
            chance = 0.7f;
        else if (self.EnemyRange == RangeMid)
            chance = 0.3f;
        else
            chance = 0;
        if (Random() < chance)
        {
            self.AttackFinished = Time + 2 + Random();
            self.AttackState = AsMissile;
            return true;
        }
        return false;
    }

    internal static void AmalgamAiStand(Ent self)
    {
        if (FindTarget(self))
            return;
        if (self.Pausetime != -1 && Time > self.Pausetime && self.Goalentity)
        {
            SetThink(self, self.ThWalk);
            self.Nextthink = Time + 0.1f;
            return;
        }
    }

    internal static void AmalgamIdleNoise(Ent self)
    {
        if (Random() < 0.4f)
            PlaySound(self, ChVoice, "amalg/amalgidle.wav", 1, AttnIdle);
    }

    internal static void AmalgamStand1(Ent self)
    {
        SetThink(self, AmalgamStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 39)
            self.Walkframe = 0;
        self.Frame = AnimAmalgamIdle + self.Walkframe;
        AmalgamAiStand(self);
        float myframe = self.Walkframe + 1;
        if (myframe == 1 || myframe == 17)
            AmalgamIdleNoise(self);
    }

    internal static void AmalgamWalk1(Ent self)
    {
        MonsterAnimate(self, AnimAmalgamIdle, 39, AmalgamWalk1, AmalgamWalk1);
        float mspeed = 1;
        switch (self.Walkframe + 1)
        {
            case 1:
                self.Frame = 1;
                mspeed = 1;
                AmalgamIdleNoise(self);
                break;
            case 2:
                self.Frame = 2;
                mspeed = 1;
                break;
            case 3:
                self.Frame = 3;
                mspeed = 1;
                break;
            case 4:
                self.Frame = 4;
                mspeed = 1;
                break;
            case 5:
                self.Frame = 5;
                mspeed = 2;
                break;
            case 6:
                self.Frame = 6;
                mspeed = 3;
                break;
            case 7:
                self.Frame = 7;
                mspeed = 4;
                break;
            case 8:
                self.Frame = 8;
                mspeed = 4;
                break;
            case 9:
                self.Frame = 9;
                mspeed = 2;
                break;
            case 10:
                self.Frame = 10;
                mspeed = 2;
                break;
            case 11:
                self.Frame = 11;
                mspeed = 2;
                break;
            case 12:
                self.Frame = 12;
                mspeed = 1;
                break;
            case 13:
                self.Frame = 13;
                mspeed = 0;
                break;
            case 14:
                self.Frame = 14;
                mspeed = 1;
                break;
            case 15:
                self.Frame = 15;
                mspeed = 1;
                break;
            case 16:
                self.Frame = 16;
                mspeed = 1;
                break;
            case 17:
                self.Frame = 17;
                mspeed = 3;
                AmalgamIdleNoise(self);
                break;
            case 18:
                self.Frame = 18;
                mspeed = 3;
                break;
            case 19:
                self.Frame = 19;
                mspeed = 3;
                break;
            case 20:
                self.Frame = 20;
                mspeed = 3;
                break;
            case 21:
                self.Frame = 21;
                mspeed = 2;
                break;
            case 22:
                self.Frame = 22;
                mspeed = 1;
                break;
            case 23:
                self.Frame = 23;
                mspeed = 1;
                break;
            case 24:
                self.Frame = 24;
                mspeed = 1;
                break;
            case 25:
                self.Frame = 13;
                mspeed = 0;
                break;
            case 26:
                self.Frame = 14;
                mspeed = 1;
                break;
            case 27:
                self.Frame = 15;
                mspeed = 1;
                break;
            case 28:
                self.Frame = 16;
                mspeed = 1;
                break;
            case 29:
                self.Frame = 17;
                mspeed = 3;
                break;
            case 30:
                self.Frame = 18;
                mspeed = 3;
                break;
            case 31:
                self.Frame = 19;
                mspeed = 3;
                break;
            case 32:
                self.Frame = 20;
                mspeed = 3;
                break;
            case 33:
                self.Frame = 21;
                mspeed = 2;
                break;
            case 34:
                self.Frame = 22;
                mspeed = 1;
                break;
            case 35:
                self.Frame = 23;
                mspeed = 1;
                break;
            case 36:
                self.Frame = 24;
                mspeed = 1;
                break;
            case 37:
                self.Frame = 22;
                mspeed = 1;
                break;
            case 38:
                self.Frame = 23;
                mspeed = 1;
                break;
            case 39:
                self.Frame = 24;
                mspeed = 1;
                break;
        }
        AiWalk(self, mspeed);
    }

    internal static void AmalgamRun1(Ent self)
    {
        MonsterAnimate(self, AnimAmalgamIdle, 39, AmalgamRun1, AmalgamRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                self.Frame = 1;
                break;
            case 2:
                self.Frame = 2;
                break;
            case 3:
                self.Frame = 3;
                break;
            case 4:
                self.Frame = 4;
                break;
            case 5:
                self.Frame = 5;
                break;
            case 6:
                self.Frame = 6;
                break;
            case 7:
                self.Frame = 7;
                break;
            case 8:
                self.Frame = 8;
                break;
            case 9:
                self.Frame = 9;
                break;
            case 10:
                self.Frame = 10;
                break;
            case 11:
                self.Frame = 11;
                break;
            case 12:
                self.Frame = 12;
                break;
            case 13:
                self.Frame = 13;
                break;
            case 14:
                self.Frame = 14;
                break;
            case 15:
                self.Frame = 15;
                break;
            case 16:
                self.Frame = 16;
                break;
            case 17:
                self.Frame = 17;
                break;
            case 18:
                self.Frame = 18;
                break;
            case 19:
                self.Frame = 19;
                break;
            case 20:
                self.Frame = 20;
                break;
            case 21:
                self.Frame = 21;
                break;
            case 22:
                self.Frame = 22;
                break;
            case 23:
                self.Frame = 23;
                break;
            case 24:
                self.Frame = 24;
                break;
            case 25:
                self.Frame = 13;
                break;
            case 26:
                self.Frame = 14;
                break;
            case 27:
                self.Frame = 15;
                break;
            case 28:
                self.Frame = 16;
                break;
            case 29:
                self.Frame = 17;
                break;
            case 30:
                self.Frame = 18;
                break;
            case 31:
                self.Frame = 19;
                break;
            case 32:
                self.Frame = 20;
                break;
            case 33:
                self.Frame = 21;
                break;
            case 34:
                self.Frame = 22;
                break;
            case 35:
                self.Frame = 23;
                break;
            case 36:
                self.Frame = 24;
                break;
            case 37:
                self.Frame = 22;
                break;
            case 38:
                self.Frame = 23;
                break;
            case 39:
                self.Frame = 24;
                break;
        }
        AiWalk(self, 8);
    }

    internal static void AmalgamAtk1(Ent self)
    {
        MonsterAnimate(self, AnimAmalgamShoot, 12, AmalgamAtk1, AmalgamRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                self.Angles = self.Angles with { Y = self.Angles.Y + 20 };
                break;
            case 2:
                self.Angles = self.Angles with { Y = self.Angles.Y + 20 };
                break;
            case 3:
                self.Angles = self.Angles with { Y = self.Angles.Y + 20 };
                break;
            case 4:
                self.Angles = self.Angles with { Y = self.Angles.Y + 20 };
                break;
            case 5:
                self.Angles = self.Angles with { Y = self.Angles.Y + 20 };
                break;
            case 6:
                self.Angles = self.Angles with { Y = self.Angles.Y + 20 };
                break;
            case 7:
                self.Angles = self.Angles with { Y = self.Angles.Y + 20 };
                break;
            case 8:
                AmalgamFire(self);
                self.Angles = self.Angles with { Y = self.Angles.Y + 20 };
                break;
            case 9:
                AmalgamFire(self);
                AmalgamFire(self);
                self.Angles = self.Angles with { Y = self.Angles.Y + 20 };
                break;
            case 10:
                AmalgamFire(self);
                break;
            case 11:
                AmalgamFire(self);
                AmalgamFire(self);
                self.Angles = self.Angles with { Y = self.Angles.Y + 20 };
                break;
            case 12:
                self.Angles = self.Angles with { Y = self.Angles.Y + 20 };
                break;
        }
    }

    internal static void AmalgPain1(Ent self)
    {
        MonsterAnimate(self, AnimAmalgamPain, 4, AmalgPain1, AmalgamRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                self.Avelocity = self.Avelocity with { Y = 0 };
                break;
        }
    }

    internal static void AmalgPainb1(Ent self)
    {
        MonsterAnimate(self, AnimAmalgamPainb, 6, AmalgPainb1, AmalgamRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                self.Avelocity = self.Avelocity with { Y = 0 };
                break;
            case 2:
                AiPainforward(self, 13);
                break;
            case 3:
                AiPainforward(self, 9);
                break;
        }
    }

    internal static void AmalgamDie1(Ent self)
    {
        MonsterAnimate(self, AnimAmalgamDeath, 17, AmalgamDie1, Delete);
        switch (self.Walkframe + 1)
        {
            case 1:
                SetMovetype(self, MovetypeNone);
                break;
            case 2:
                MakeVectors(self.Angles);
                SpawnMeatUndConcreteBurst(self, self.Origin + v_forward * 16, Crandom() * 100 * v_right, 5, false);
                break;
            case 10:
                MakeVectors(self.Angles);
                SpawnMeatUndConcreteBurst(self, self.Origin + v_forward * 16, Crandom() * 100 * v_right, 5, false);
                break;
            case 11:
                AmalGoopSpam(self, 2);
                break;
            case 12:
                AmalGoopSpam(self, 2);
                break;
            case 13:
                AmalGoopSpam(self, 2);
                break;
            case 14:
                AmalGoopSpam(self, 1);
                break;
            case 15:
                AmalGoopSpam(self, 1);
                break;
            case 16:
                MakeVectors(self.Angles);
                SpawnMeatUndConcreteBurst(self, self.Origin + v_forward * 16, Crandom() * 100 * v_right, 5, false);
                break;
            case 17:
                AmalGoopSpam(self, 4);
                GoopBlood(self, true);
                self.Nextthink = Time;
                break;
        }
    }

    internal static void AmalgamDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                AmalGoopSpam(self, 12);
                SpawnMeatUndConcreteBurst(self, self.Origin, VelocityForDamage(self, inflictor, self.Health), 12, true);
                GoopBlood(self, true);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        self.Solid = SolidNot;
        AmalgamDie1(self);
    }

    internal static void AmalgPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        float r = Random();
        if (Random() > 0.8f)
        {
            self.PainFinished = Time + 3;
            AmalGoopSpam(self, 5);
            self.Nextthink = Time;
            if (r > 0.5f)
                SetThink(self, AmalgPain1);
            else
                SetThink(self, AmalgPainb1);
        }
        else
            self.PainFinished = Time;
        if (r > 0.5f)
            PlaySound(self, ChVoice, "amalg/amalgpain1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "amalg/amalgpain2.wav", 1, AttnNorm);
    }

    internal static void SpawnMonsterAmalgam(Ent self) { MonsterStart(self, true, Monsters.Amalgam); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 400;
        actor.Gibhealth = -150;
        actor.ThStand = AmalgamStand1;
        actor.ThWalk = AmalgamWalk1;
        actor.ThRun = AmalgamRun1;
        actor.ThMissile = AmalgamAtk1;
        actor.ThPain = AmalgPain;
        actor.ThDie = AmalgamDie;
        actor.Checkattack = AmalgamCheckAttack;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        if (Random() <= 0.2f)
            PlaySound(actor, ChVoice, "amalg/slab.wav", 1, 0.5f);
        else
            PlaySound(actor, ChVoice, "amalg/amalgsight.wav", 1, AttnNorm);
        return true;
    }

    internal static void StarAmalgamSpitFire(Ent actor, EntitySlot weaponentity)
    {
        MakeVectors(actor.VAngle);
        float bulletSpeed = 1000;
        Vector3 org = CenterOrViewOfs(actor);
        Vector3 dir = QcAimFromorg(actor, org, bulletSpeed);
        Vector3 spread = V(0.04f, 0.04f, 0);
        Vector3 spreadDir = dir + (Crandom() * spread.X) * v_right + (Crandom() * spread.Y) * v_up;
        Ent goop = LaunchSpike(actor, org, spreadDir);
        goop.Solid = SolidBbox;
        SetMovetype(goop, MovetypeToss);
        goop.Classname = "AmalGoop";
        goop.Projectiledeathtype = DeathType.Of(QuakeWeaponId.Star);
        goop.Velocity = dir * bulletSpeed;
        SetTouch(goop, AmalGoopTouch);
        SetModel(goop, "progs/proj_amalgoop.mdl");
        goop.Dmg = 24;
        goop.Colormod = V(0.2f, 1, 0.5f);
        SetSize(goop, Vector3.Zero, Vector3.Zero);
        Vector3 goopSpin = Vector3.Zero;
        goopSpin.Y = (300 + Random() * 600);
        goop.Avelocity = goopSpin;
        SetThink(goop, AmalGoopDie);
        float r = 5 + (Random() * 3);
        goop.Nextthink = Time + r;
    }

    internal static void StarAmalgamSpit(Ent actor, EntitySlot weaponentity)
    {
        PlaySound(actor, ChWeaponSingle, "amalg/amalgshoot.wav", 1, AttnNorm);
        StarAmalgamSpitFire(actor, weaponentity);
        if (IsPlayer(actor))
            PlayerShot1(actor);
        WepGenericShot1(actor[weaponentity]);
        WeaponPrepareattack(QuakeWeaponId.Star, actor, weaponentity, Random() * 0.5f);
    }

    internal static void StarAmalgamPlatBreak(Ent self)
    {
        PlaySound(self, ChTriggerSingle, "break/rock_impact.wav", 1, AttnNorm);
        TeExplosion2(self.Origin, 4, 5);
        SetThink(self, Delete);
        self.Nextthink = Time;
        self.Solid = SolidNot;
    }

    internal static void StarAmalgamPlatThink(Ent self)
    {
        self.Nextthink = Time;
        if (self.Realowner.Groundentity == self)
            self.Count = Max(Time + 3, self.Count);
        if (Time >= self.Count)
        {
            StarAmalgamPlatBreak(self);
            return;
        }
        ModelUpdate(self);
    }

    internal static void StarAmalgamPlatDie(Ent self, Ent inflictor, Ent attacker, string deathtype) { StarAmalgamPlatBreak(self); }

    internal static void StarAmalgamPlatPlace(Ent actor, Vector3 org)
    {
        Ent block = SpawnEntity("amalgam_plat");
        block.Realowner = actor;
        block.Solid = SolidBbox;
        SetOrigin(block, org);
        SetModel(block, "progs/star_amalgam_plat.mdl");
        SetSize(block, V(-16, -16, -24), V(16, 16, 16));
        SetMovetype(block, MovetypeNone);
        block.Takedamage = DamageAim;
        block.Health = 75;
        block.Count = Time + 5;
        SetThink(block, StarAmalgamPlatThink);
        block.Nextthink = Time;
        block.ThDie = StarAmalgamPlatDie;
        block.Candrag = true;
        block.Modelflags = MfRotate;
        block.Angles = block.Angles with { Y = Random() * 360 };
    }

    internal static bool StarAmalgamPlat(Ent actor, EntitySlot weaponentity)
    {
        TraceBox(actor.Origin, V(-16, -16, -24), V(16, 16, 16), actor.Origin - V(0, 0, 48), MoveNormal, actor);
        if (trace_fraction != 1f || trace_startsolid)
            return false;
        PlaySound(actor, ChWeaponSingle, "break/rock_impact.wav", 1, AttnNorm);
        StarAmalgamPlatPlace(actor, trace_endpos);
        if (IsPlayer(actor))
            PlayerShot1(actor);
        WepGenericShot1(actor[weaponentity]);
        WeaponPrepareattack(QuakeWeaponId.Star, actor, weaponentity, 0.5f);
        return true;
    }

    internal static void StarAmalgamFrame(Ent actor, EntitySlot weaponentity, float fire)
    {
        if (((int)fire & 1) == 0 && Time >= actor.StarLastslab && !(Time < actor.WeaponAttackFinished))
        {
            QuakeMonsterScript? mon = Monsters.ById(actor.StatKirbyType);
            if (mon == Monsters.Amalgam && actor.Groundentity.Classname == "amalgam_plat")
            {
                if (Random() < 0.8f)
                {
                    actor.StarLastslab = Time + 1;
                    return;
                }
                WepGenericShot1(actor[weaponentity]);
                PlaySound(actor, ChWeaponB, "amalg/slab.wav", 1, AttnNorm);
                actor.StarLastslab = Time + 10 + (Random() * 4);
            }
        }
    }

    internal static void StarFire(QuakeMonsterScript? self, Ent actor, EntitySlot weaponentity)
    {
        if (actor.StatKirbyState == KirbyFlying)
            actor.StatKirbyState = KirbyNormal;
        bool swimming = (actor.Waterlevel > 1);
        if (!IsOnGround(actor) && !swimming && actor.VAngle.X >= 55 && actor.VAngle.X <= 110)
        {
            if (StarAmalgamPlat(actor, weaponentity))
                return;
        }
        StarAmalgamSpit(actor, weaponentity);
    }
}
