#nullable disable warnings
// Converted from common/monsters/monster/gargoyle.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class GargoyleScript
{
    internal const int AnimGargoyleDeath = 0;
    internal const int AnimGargoyleAttack = 14;
    internal const int AnimGargoyleFly = 36;
    internal const int AnimGargoyleGrow = 56;
    internal const int AnimGargoyleFlyup = 66;
    internal const int AnimGargoylePerch = 89;
    internal const int AnimGargoyleSwoop = 113;
    internal const int AnimGargoyleSwooploop = 133;
    internal const int AnimGargoyleSwoopend = 137;
    internal const int AnimGargoyleSwoopout = 152;
    internal const int MonGargoyleStatue = 2;
    internal const int MonGargoylePerch = 4;

    internal static void Gargoylewings(Ent self) { PlaySound(self, ChanItem, "gargoyle/wings1.wav", 1, AttnIdle); }
    internal static void GargIdle10(Ent self) { SetAnimofs(self, AnimGargoyleFly, 20, GargIdle1); AiStand(self); }
    internal static void GargIdle9(Ent self) { SetAnimofs(self, AnimGargoyleFly, 18, GargIdle10); AiStand(self); }
    internal static void GargIdle8(Ent self) { SetAnimofs(self, AnimGargoyleFly, 16, GargIdle9); AiStand(self); }
    internal static void GargIdle7(Ent self) { SetAnimofs(self, AnimGargoyleFly, 14, GargIdle8); AiStand(self); }
    internal static void GargIdle6(Ent self) { SetAnimofs(self, AnimGargoyleFly, 12, GargIdle7); AiStand(self); }
    internal static void GargIdle5(Ent self) { SetAnimofs(self, AnimGargoyleFly, 10, GargIdle6); AiStand(self); }
    internal static void GargIdle4(Ent self) { SetAnimofs(self, AnimGargoyleFly, 8, GargIdle5); AiStand(self); }
    internal static void GargIdle3(Ent self) { SetAnimofs(self, AnimGargoyleFly, 6, GargIdle4); Gargoylewings(self); AiStand(self); }
    internal static void GargIdle2(Ent self) { SetAnimofs(self, AnimGargoyleFly, 4, GargIdle3); AiStand(self); }

    internal static void GargIdle1(Ent self)
    {
        SetAnimofs(self, AnimGargoyleFly, 2, GargIdle2);
        if (Random() > 0.8f)
            PlaySound(self, ChVoice, "gargoyle/idle1.wav", 1, AttnIdle);
        AiStand(self);
    }

    internal static void GargWalk10(Ent self) { SetAnimofs(self, AnimGargoyleFly, 19, GargWalk1); AiWalk(self, 8); }
    internal static void GargWalk9(Ent self) { SetAnimofs(self, AnimGargoyleFly, 17, GargWalk10); AiWalk(self, 8); }
    internal static void GargWalk8(Ent self) { SetAnimofs(self, AnimGargoyleFly, 15, GargWalk9); AiWalk(self, 8); }
    internal static void GargWalk7(Ent self) { SetAnimofs(self, AnimGargoyleFly, 13, GargWalk8); AiWalk(self, 8); }
    internal static void GargWalk6(Ent self) { SetAnimofs(self, AnimGargoyleFly, 11, GargWalk7); AiWalk(self, 8); }
    internal static void GargWalk5(Ent self) { SetAnimofs(self, AnimGargoyleFly, 9, GargWalk6); AiWalk(self, 8); }
    internal static void GargWalk4(Ent self) { SetAnimofs(self, AnimGargoyleFly, 7, GargWalk5); AiWalk(self, 8); }
    internal static void GargWalk3(Ent self) { SetAnimofs(self, AnimGargoyleFly, 5, GargWalk4); Gargoylewings(self); AiWalk(self, 8); }
    internal static void GargWalk2(Ent self) { SetAnimofs(self, AnimGargoyleFly, 3, GargWalk3); AiWalk(self, 8); }

    internal static void GargWalk1(Ent self)
    {
        SetAnimofs(self, AnimGargoyleFly, 1, GargWalk2);
        if (Random() > 0.8f)
            PlaySound(self, ChVoice, "gargoyle/idle1.wav", 1, AttnIdle);
        AiWalk(self, 8);
    }

    internal static void GargRun10(Ent self) { SetAnimofs(self, AnimGargoyleFly, 19, GargRun1); AiRun(self, 8); }
    internal static void GargRun9(Ent self) { SetAnimofs(self, AnimGargoyleFly, 17, GargRun10); AiRun(self, 7); }
    internal static void GargRun8(Ent self) { SetAnimofs(self, AnimGargoyleFly, 15, GargRun9); AiRun(self, 6); }
    internal static void GargRun7(Ent self) { SetAnimofs(self, AnimGargoyleFly, 13, GargRun8); AiRun(self, 5); }
    internal static void GargRun6(Ent self) { SetAnimofs(self, AnimGargoyleFly, 11, GargRun7); AiRun(self, 4); }
    internal static void GargRun5(Ent self) { SetAnimofs(self, AnimGargoyleFly, 9, GargRun6); AiRun(self, 8); }
    internal static void GargRun4(Ent self) { SetAnimofs(self, AnimGargoyleFly, 7, GargRun5); AiRun(self, 7); }
    internal static void GargRun3(Ent self) { SetAnimofs(self, AnimGargoyleFly, 5, GargRun4); Gargoylewings(self); AiRun(self, 6); }
    internal static void GargRun2(Ent self) { SetAnimofs(self, AnimGargoyleFly, 3, GargRun3); AiRun(self, 5); }

    internal static void GargRun1(Ent self)
    {
        SetAnimofs(self, AnimGargoyleFly, 1, GargRun2);
        if (Random() > 0.8f)
            PlaySound(self, ChVoice, "gargoyle/idle1.wav", 1, AttnIdle);
        if (self.Attachment && self.Attachment.State != 0)
            GargFbfinish(self);
        if (self.Meleeattack < Time)
        {
            self.Meleeattack = Time + 4 + (Random() + Random() + Random() * 4);
            self.Lefty = Rint(1 - self.Lefty);
        }
        AiRun(self, 4);
    }

    internal static void GargFbthrow(Ent self)
    {
        MakeVectors(self.Angles);
        Vector3 org = self.Origin + AttackVector(V(16, 28, 22));
        Vector3 dir = Normalize(self.Enemy.Origin - org);
        Ent newmis = LaunchSpike(self, org, dir);
        newmis.Poisonous = self.Poisonous;
        newmis.Avelocity = Vector3.Zero;
        newmis.Dmg = 20;
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Velocity = dir * (500 + (Skill * 150));
        SetTouch(newmis, MissileTouch);
        newmis.Projectiledeathtype = DeathType.Gargoyle;
        if (newmis.Poisonous)
            CsqcProjectile(newmis, true, QuakeProjectileId.GargoylePoison, true);
        else
            CsqcProjectile(newmis, true, QuakeProjectileId.Gargoyle, true);
    }

    internal static void GargFbfinish(Ent self)
    {
        SetModel(self.Attachment, "");
        SetSize(self.Attachment, Vector3.Zero, Vector3.Zero);
        self.Attachment.State = 0;
    }

    internal static void GargFbupdate(Ent self, float fbframe, Vector3 fbofs)
    {
        if (self.Health < 1)
            return;
        if (!self.Attachment)
        {
            self.Attachment = SpawnEntity();
            self.Attachment.Owner = self;
            self.Attachment.Classname = "attachment";
            if (self.Poisonous)
                self.Attachment.Mdl = "progs/proj_gargballgrn.mdl";
            else
                self.Attachment.Mdl = "progs/proj_gargball.mdl";
            self.Attachment.Alpha = 0.85f;
        }
        if (fbframe == 0)
        {
            self.Attachment.State = 1;
            self.PainFinished = Time + 1.5f;
            SetOrigin(self.Attachment, self.Origin);
            SetModel(self.Attachment, self.Attachment.Mdl);
            self.Attachment.Solid = SolidNot;
            SetSize(self.Attachment, Vector3.Zero, Vector3.Zero);
            SetMovetype(self.Attachment, MovetypeNone);
            PlaySound(self, ChWeaponSingle, "gargoyle/attack1.wav", 1, AttnNorm);
        }
        AiFace(self);
        MakeVectors(self.Angles);
        self.Attachment.Origin = self.Origin + v_forward * fbofs.X + v_right * fbofs.Y;
        self.Attachment.Origin = self.Attachment.Origin with { Z = self.Attachment.Origin.Z + fbofs.Z };
        SetOrigin(self.Attachment, self.Attachment.Origin);
        self.Attachment.Angles = self.Angles;
        self.Attachment.Frame = fbframe;
    }

    internal static void GargFire10(Ent self)
    {
        SetAnimofs(self, AnimGargoyleAttack, 20, GargRun1);
        AiFace(self);
        if (self.Enemy.Health > 0 && Range(self, self.Enemy) <= RangeMelee)
            SetThink(self, GargFire1);
        else
            self.AttackState = AsStraight;
    }

    internal static void GargFire9(Ent self) { SetAnimofs(self, AnimGargoyleAttack, 18, GargFire10); AiFace(self); }
    internal static void GargFire8(Ent self) { SetAnimofs(self, AnimGargoyleAttack, 16, GargFire9); GargFbfinish(self); GargFbthrow(self); }
    internal static void GargFire7(Ent self) { SetAnimofs(self, AnimGargoyleAttack, 14, GargFire8); GargFbupdate(self, 3, V(-32, 22, 38)); }
    internal static void GargFire6(Ent self) { SetAnimofs(self, AnimGargoyleAttack, 12, GargFire7); GargFbupdate(self, 4, V(-34, 9, 45)); }
    internal static void GargFire5(Ent self) { SetAnimofs(self, AnimGargoyleAttack, 10, GargFire6); GargFbupdate(self, 5, V(-29, 18, 38)); }
    internal static void GargFire4(Ent self) { SetAnimofs(self, AnimGargoyleAttack, 8, GargFire5); GargFbupdate(self, 4, V(-16, 26, 18)); }

    internal static void GargFire3(Ent self)
    {
        SetAnimofs(self, AnimGargoyleAttack, 6, GargFire4);
        GargFbupdate(self, 3, V(-6, 23, 6));
        Gargoylewings(self);
    }

    internal static void GargFire2(Ent self) { SetAnimofs(self, AnimGargoyleAttack, 4, GargFire3); GargFbupdate(self, 2, V(0, 20, -2)); }
    internal static void GargFire1(Ent self) { SetAnimofs(self, AnimGargoyleAttack, 2, GargFire2); GargFbupdate(self, 0, V(10, 16, -2)); }
    internal static void GargPerch12(Ent self) { SetAnimofs(self, AnimGargoylePerch, 24, GargPerch1); AiStand(self); }
    internal static void GargPerch11(Ent self) { SetAnimofs(self, AnimGargoylePerch, 22, GargPerch12); AiStand(self); }
    internal static void GargPerch10(Ent self) { SetAnimofs(self, AnimGargoylePerch, 20, GargPerch11); AiStand(self); }
    internal static void GargPerch9(Ent self) { SetAnimofs(self, AnimGargoylePerch, 18, GargPerch10); AiStand(self); }
    internal static void GargPerch8(Ent self) { SetAnimofs(self, AnimGargoylePerch, 16, GargPerch9); AiStand(self); }
    internal static void GargPerch7(Ent self) { SetAnimofs(self, AnimGargoylePerch, 14, GargPerch8); AiStand(self); }
    internal static void GargPerch6(Ent self) { SetAnimofs(self, AnimGargoylePerch, 12, GargPerch7); AiStand(self); }
    internal static void GargPerch5(Ent self) { SetAnimofs(self, AnimGargoylePerch, 10, GargPerch6); AiStand(self); }
    internal static void GargPerch4(Ent self) { SetAnimofs(self, AnimGargoylePerch, 8, GargPerch5); AiStand(self); }
    internal static void GargPerch3(Ent self) { SetAnimofs(self, AnimGargoylePerch, 6, GargPerch4); AiStand(self); }
    internal static void GargPerch2(Ent self) { SetAnimofs(self, AnimGargoylePerch, 4, GargPerch3); AiStand(self); }

    internal static void GargPerch1(Ent self)
    {
        SetAnimofs(self, AnimGargoylePerch, 2, GargPerch2);
        AiStand(self);
        if (Random() > 0.8f)
            PlaySound(self, ChVoice, "gargoyle/idle1.wav", 1, AttnIdle);
    }

    internal static void GargWakeup6(Ent self) { SetAnimofs(self, AnimGargoyleFlyup, 20, GargRun1); FindTarget(self); self.Nextthink = Time + 0.1f; }
    internal static void GargWakeup5(Ent self) { SetAnimofs(self, AnimGargoyleFlyup, 16, GargWakeup6); AiForward(self, 4); }
    internal static void GargWakeup4(Ent self) { SetAnimofs(self, AnimGargoyleFlyup, 14, GargWakeup5); AiForward(self, 8); Gargoylewings(self); }
    internal static void GargWakeup3(Ent self) { SetAnimofs(self, AnimGargoyleFlyup, 6, GargWakeup4); AiForward(self, 8); }
    internal static void GargWakeup2(Ent self) { SetAnimofs(self, AnimGargoyleFlyup, 4, GargWakeup3); AiForward(self, 4); }
    internal static void GargWakeup1(Ent self) { SetAnimofs(self, AnimGargoyleFlyup, 2, GargWakeup2); AiForward(self, 1); }

    internal static void GargoyleWakeup(Ent self)
    {
        if (self.Health < 1)
            return;
        self.Spawnflags &= ~MonGargoylePerch;
        self.Spawnflags &= ~MonGargoyleStatue;
        self.Takedamage = DamageAim;
        self.Use = null;
        self.ThStand = GargIdle1;
        self.ThWalk = GargWalk1;
        self.ThRun = GargRun1;
        self.ThMissile = GargFire1;
        self.Flags |= FlFly;
        SetMovetype(self, MovetypeStep);
        self.PainFinished = Time + 1.5f;
        self.AttackFinished = 1.5f + Random();
        GargWakeup1(self);
    }

    internal static void GargoyleStatue(Ent self)
    {
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "statue/idle1.wav", 1, AttnNorm);
        SetThink(self, GargoyleStatue);
        self.Nextthink = Time + 5 + Random() * 5;
    }

    internal static void GargoyleGrowangle(Ent self) { self.Angles = self.Angles with { Y = self.Angles.Y + self.Lefty }; }

    internal static void GargoyleGrow10(Ent self)
    {
        SetAnimofs(self, AnimGargoyleGrow, 10, GargRun1);
        if (PointContents(self.Origin) == ContentSolid)
        {
            self.Health = -70;
            Killed(self, self, self, DeathType.Crush);
        }
        else
        {
            self.Angles = self.Angles with { Y = self.Angles.Y + self.Lefty };
            FoundTarget(self);
            self.ThStand = GargIdle1;
            self.ThWalk = GargWalk1;
            self.ThRun = GargRun1;
            self.ThMissile = GargFire1;
            self.ThPain = GargPain;
        }
    }

    internal static void GargoyleGrow9(Ent self) { SetAnimofs(self, AnimGargoyleGrow, 9, GargoyleGrow10); GargoyleGrowangle(self); }
    internal static void GargoyleGrow8(Ent self) { SetAnimofs(self, AnimGargoyleGrow, 8, GargoyleGrow9); GargoyleGrowangle(self); }
    internal static void GargoyleGrow7(Ent self) { SetAnimofs(self, AnimGargoyleGrow, 7, GargoyleGrow8); GargoyleGrowangle(self); }
    internal static void GargoyleGrow6(Ent self) { SetAnimofs(self, AnimGargoyleGrow, 6, GargoyleGrow7); GargoyleGrowangle(self); }
    internal static void GargoyleGrow5(Ent self) { SetAnimofs(self, AnimGargoyleGrow, 5, GargoyleGrow6); GargoyleGrowangle(self); }
    internal static void GargoyleGrow4(Ent self) { SetAnimofs(self, AnimGargoyleGrow, 4, GargoyleGrow5); GargoyleGrowangle(self); }
    internal static void GargoyleGrow3(Ent self) { SetAnimofs(self, AnimGargoyleGrow, 3, GargoyleGrow4); GargoyleGrowangle(self); }
    internal static void GargoyleGrow2(Ent self) { SetAnimofs(self, AnimGargoyleGrow, 2, GargoyleGrow3); GargoyleGrowangle(self); }
    internal static void GargoyleGrow1(Ent self) { SetAnimofs(self, AnimGargoyleGrow, 1, GargoyleGrow2); }

    internal static void GargoyleGrow(Ent self)
    {
        self.ThRun = null;
        self.ThWalk = self.ThRun;
        self.ThStand = self.ThWalk;
        self.ThPain = null;
        if (Random() < 0.5f)
            self.Lefty = 36;
        else
            self.Lefty = -36;
        PlaySound(self, ChVoice, "gargoyle/sight1.wav", 1, AttnNorm);
        GargoyleGrow1(self);
    }

    internal static void GargPain5(Ent self) { SetAnimofs(self, AnimGargoyleDeath, 1, GargRun1); }
    internal static void GargPain4(Ent self) { SetAnimofs(self, AnimGargoyleDeath, 2, GargPain5); }
    internal static void GargPain3(Ent self) { SetAnimofs(self, AnimGargoyleDeath, 3, GargPain4); }
    internal static void GargPain2(Ent self) { SetAnimofs(self, AnimGargoyleDeath, 4, GargPain3); }
    internal static void GargPain1(Ent self) { SetAnimofs(self, AnimGargoyleDeath, 3, GargPain2); }

    internal static void GargPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.Health <= 0)
            return;
        if (self.PainFinished > Time)
            return;
        if (Random() * 200 > damage)
            return;
        if ((self.Spawnflags & MonGargoylePerch) != 0)
            GargoyleWakeup(self);
        else if ((self.Spawnflags & MonGargoyleStatue) != 0)
            return;
        else
        {
            self.PainFinished = Time + 2;
            if (self.Attachment)
                GargFbfinish(self);
            if (Random() < 0.5f)
                PlaySound(self, ChVoice, "gargoyle/pain75.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "gargoyle/pain100.wav", 1, AttnNorm);
            GargPain1(self);
        }
    }

    internal static void GargDeath8(Ent self) { SetAnimofs(self, AnimGargoyleDeath, 14, GargDeath8); CorpseThink(self); }
    internal static void GargDeath7(Ent self) { SetAnimofs(self, AnimGargoyleDeath, 13, GargDeath8); }
    internal static void GargDeath6(Ent self) { SetAnimofs(self, AnimGargoyleDeath, 11, GargDeath7); }
    internal static void GargDeath5(Ent self) { SetAnimofs(self, AnimGargoyleDeath, 9, GargDeath6); }
    internal static void GargDeath4(Ent self) { SetAnimofs(self, AnimGargoyleDeath, 7, GargDeath5); }
    internal static void GargDeath3(Ent self) { SetAnimofs(self, AnimGargoyleDeath, 5, GargDeath4); }
    internal static void GargDeath2(Ent self) { SetAnimofs(self, AnimGargoyleDeath, 3, GargDeath3); }
    internal static void GargDeath1(Ent self) { SetAnimofs(self, AnimGargoyleDeath, 1, GargDeath2); self.Solid = SolidNot; }

    internal static void GargDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        PlaySound(self, ChanItem, "", 1, AttnNorm);
        if ((self.Spawnflags & MonGargoyleStatue) != 0)
            return;
        bool dogib = (self.Spawnflags & MonGargoylePerch) != 0;
        if (self.Attachment)
        {
            if (self.Attachment.State != 0)
            {
                dogib = true;
                SpawnProjectileSmoke(self.Origin, 200, 50, 150);
                SpawnProjectileSmoke(self.Origin, 200, 50, 150);
                float ptype = self.Poisonous ? ParticleBurstGreen : ParticleBurstFire;
                ParticleExplode(self.Origin - V(0, 0, 16), 50 + Random() * 50, 2, ptype, ParticleBurstUpward);
                MakeVectors(self.Angles);
                float explef = ExplodeBig;
                if (self.Poisonous)
                    explef = ExplodePoisonBig;
                SpawnExplosion(explef, self.Origin + v_forward * 8, "weapons/r_exp3b.wav");
            }
            GargFbfinish(self);
        }
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        if (killedType == KilledNormal && dogib)
            killedType = KilledGibbed;
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/h_gargoyle.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                if (Random() < 0.5f)
                    ThrowGib(self, inflictor, "progs/gib_gargwing1.mdl", self.Health);
                if (Random() < 0.5f)
                    ThrowGib(self, inflictor, "progs/gib_gargwing2.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "gargoyle/death1.wav", 1, AttnNorm);
        SetMovetype(self, MovetypeToss);
        self.Velocity = self.Velocity with { X = -200 + 400 * Random() };
        self.Velocity = self.Velocity with { Y = -200 + 400 * Random() };
        self.Velocity = self.Velocity with { Z = 100 + 100 * Random() };
        GargDeath1(self);
    }

    internal static bool GargoyleCheckAttack(Ent self)
    {
        if (Time < self.AttackFinished)
            return false;
        if (!self.EnemyVisible)
            return false;
        if (self.ThMissile is null)
            return false;
        Ent targ = self.Enemy;
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        TraceLine(spot1, spot2, 0, self);
        if (trace_inopen && trace_inwater)
            return false;
        bool drivingCheck = true;
        if (trace_ent != targ && drivingCheck)
            return false;
        if (self.Movespeed < 0)
        {
            self.AttackFinished = Time + 1 + 2 * Random();
            self.AttackState = AsMissile;
            return true;
        }
        if (Time > self.AttackFinished)
        {
            float attackChance = 0;
            if (self.EnemyRange == RangeMelee)
                attackChance = 0.9f;
            else if (self.EnemyRange == RangeNear)
                attackChance = 0.6f;
            else if (self.EnemyRange == RangeMid)
                attackChance = 0.2f;
            if (Random() < attackChance)
            {
                if (self.EnemyRange != RangeMelee)
                    self.AttackFinished = Time + (2 + Random());
                self.AttackState = AsMissile;
                return true;
            }
        }
        if (self.EnemyRange >= RangeMid)
            self.AttackState = AsStraight;
        else
            self.AttackState = AsSliding;
        return true;
    }

    internal static void SpawnMonsterGargoyle(Ent self) { MonsterStart(self, true, Monsters.Gargoyle); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if ((actor.Spawnflags & MonGargoyleStatue) != 0 && (actor.Spawnflags & MonGargoylePerch) != 0)
            actor.Spawnflags &= ~MonGargoylePerch;
        actor.Health = 120;
        actor.Gibhealth = -70;
        actor.ThPain = GargPain;
        actor.ThDie = GargDie;
        if ((actor.Spawnflags & MonGargoylePerch) != 0)
        {
            actor.ThWalk = GargPerch1;
            actor.ThStand = actor.ThWalk;
            actor.ThMissile = GargoyleWakeup;
            actor.ThRun = actor.ThMissile;
            actor.Flags &= ~FlFly;
        }
        else if ((actor.Spawnflags & MonGargoyleStatue) != 0)
        {
            actor.Poisonous = false;
            actor.ThStand = GargoyleStatue;
            actor.Skin = 1;
            float f1 = AnimGargoylePerch;
            float f2 = (AnimGargoylePerch + 24) - 1;
            float f3 = Abs(f2 - f1);
            actor.Frame = Rint(f1 + Random() * f3);
        }
        else if ((actor.Flags & FlClone) != 0)
        {
            actor.ThRun = GargoyleGrow;
            actor.ThWalk = actor.ThRun;
            actor.ThStand = actor.ThWalk;
            actor.ThMissile = null;
        }
        else
        {
            actor.ThStand = GargIdle1;
            actor.ThWalk = GargWalk1;
            actor.ThRun = GargRun1;
            actor.ThMissile = GargFire1;
        }
        actor.Checkattack = GargoyleCheckAttack;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "gargoyle/sight1.wav", 1, AttnNorm);
        return true;
    }
}
