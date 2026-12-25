#nullable disable warnings
// Converted from common/monsters/monster/scrag.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class ScragScript
{
    internal const int AnimWizHover = 0;
    internal const int AnimWizFly = 15;
    internal const int AnimWizMagatt = 29;
    internal const int AnimWizPain = 42;
    internal const int AnimWizDeath = 46;

    internal static void LaunchMissile(Ent self, Ent missile, float mspeed, float accuracy)
    {
        FixedMakeVectors(self.Angles);
        Vector3 vec = self.Enemy.Origin + self.Enemy.Mins + self.Enemy.Size * 0.7f - missile.Origin;
        float fly = VLen(vec) / mspeed;
        Vector3 move = Vec2(self.Enemy.Velocity);
        vec = vec + move * fly;
        vec = Normalize(vec);
        vec = vec + accuracy * v_up * (Random() - 0.5f) + accuracy * v_right * (Random() - 0.5f);
        missile.Velocity = vec * mspeed;
        missile.Angles = Vector3.Zero;
        missile.Angles = missile.Angles with { Y = VecToYaw(missile.Velocity) };
        missile.Nextthink = Time + 5;
        SetThink(missile, Delete);
    }

    internal static bool WizardCheckAttack(Ent self)
    {
        if (Time < self.AttackFinished)
            return false;
        if (!self.EnemyVisible)
            return false;
        if (self.EnemyRange == RangeFar)
        {
            if (self.AttackState != AsStraight)
            {
                self.AttackState = AsStraight;
                WizRun1(self);
            }
            return false;
        }
        Ent targ = self.Enemy;
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        TraceLine(spot1, spot2, 0, self);
        bool drivingCheck = true;
        if (trace_ent != targ && drivingCheck)
        {
            if (self.AttackState != AsStraight)
            {
                self.AttackState = AsStraight;
                WizRun1(self);
            }
            return false;
        }
        float chance = 0f;
        if (self.EnemyRange == RangeMelee)
            chance = 0.9f;
        else if (self.EnemyRange == RangeNear)
            chance = 0.6f;
        else if (self.EnemyRange == RangeMid)
            chance = 0.2f;
        else
            chance = 0;
        if (Random() < chance)
        {
            self.AttackState = AsMissile;
            return true;
        }
        if (self.EnemyRange == RangeMid)
        {
            if (self.AttackState != AsStraight)
            {
                self.AttackState = AsStraight;
                WizRun1(self);
            }
        }
        else
        {
            if (self.AttackState != AsSliding)
            {
                self.AttackState = AsSliding;
                WizSide1(self);
            }
        }
        return false;
    }

    internal static void WizardAttackFinished(Ent self)
    {
        if (self.EnemyRange >= RangeMid || !self.EnemyVisible)
        {
            self.AttackState = AsStraight;
            SetThink(self, WizRun1);
        }
        else
        {
            self.AttackState = AsSliding;
            SetThink(self, WizSide1);
        }
    }

    internal static void WizFastFire(Ent self)
    {
        if (self.Owner && self.Owner.Health > 0)
        {
            self.Owner.Effects |= EfMuzzleflash;
            FixedMakeVectors(self.Enemy.Angles);
            Vector3 dst = self.Enemy.Origin - 13 * self.Movedir;
            Vector3 vec = Normalize(dst - self.Origin);
            PlaySound(self.Owner, ChWeaponSingle, "wizard/wattack.wav", 1, AttnNorm);
            Ent newmis = LaunchSpike(self, self.Origin, vec);
            newmis.Projectiledeathtype = DeathType.Scrag;
            newmis.Velocity = vec * 600;
            newmis.Owner = self.Owner;
            newmis.Classname = "wizard_spike";
            SetSize(newmis, Vector3.Zero, Vector3.Zero);
            CsqcProjectile(newmis, true, QuakeProjectileId.ScragSpike, true);
        }
        Delete(self);
    }

    internal static void WizStartFast(Ent self)
    {
        PlaySound(self, ChWeaponSingle, "wizard/wattack.wav", 1, AttnNorm);
        self.VAngle = self.Angles;
        FixedMakeVectors(self.Angles);
        Ent missile = SpawnEntity();
        missile.Owner = self;
        missile.Nextthink = Time + 0.6f;
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, self.Origin + V(0, 0, 30) + v_forward * 14 + v_right * 14);
        missile.Enemy = self.Enemy;
        missile.Nextthink = Time + 0.8f;
        SetThink(missile, WizFastFire);
        missile.Movedir = v_right;
        missile = SpawnEntity();
        missile.Owner = self;
        missile.Nextthink = Time + 1;
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, self.Origin + V(0, 0, 30) + v_forward * 14 + v_right * -14);
        missile.Enemy = self.Enemy;
        missile.Nextthink = Time + 0.3f;
        SetThink(missile, WizFastFire);
        missile.Movedir = Vector3.Zero - v_right;
    }

    internal static void WizIdleSound(Ent self)
    {
        float wr = Random() * 5;
        if (self.Waitmin < Time)
        {
            self.Waitmin = Time + 2;
            if (wr > 4.5f)
                PlaySound(self, ChVoice, "wizard/widle1.wav", 1, AttnIdle);
            if (wr < 1.5f)
                PlaySound(self, ChVoice, "wizard/widle2.wav", 1, AttnIdle);
        }
        return;
    }

    internal static void WizStand1(Ent self)
    {
        SetThink(self, WizStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 8)
            self.Walkframe = 0;
        self.Frame = AnimWizHover + self.Walkframe;
        AiStand(self);
    }

    internal static void WizWalk1(Ent self)
    {
        SetThink(self, WizWalk1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 8)
            self.Walkframe = 0;
        self.Frame = AnimWizHover + self.Walkframe;
        AiWalk(self, 8);
        if (self.Walkframe == 0)
            WizIdleSound(self);
    }

    internal static void WizSide1(Ent self)
    {
        SetThink(self, WizSide1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 8)
            self.Walkframe = 0;
        self.Frame = AnimWizHover + self.Walkframe;
        AiRun(self, 8);
        if (self.Walkframe == 0)
            WizIdleSound(self);
    }

    internal static void WizRun1(Ent self)
    {
        SetThink(self, WizRun1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 14)
            self.Walkframe = 0;
        self.Frame = AnimWizFly + self.Walkframe;
        AiRun(self, 16);
        if (self.Walkframe == 0)
            WizIdleSound(self);
    }

    internal static void WizFast10(Ent self)
    {
        SetAnimofs(self, AnimWizMagatt, 10, WizRun1);
        AiFace(self);
        self.AttackFinished = Time + 2;
        WizardAttackFinished(self);
    }

    internal static void WizFast9(Ent self) { SetAnimofs(self, AnimWizMagatt, 9, WizFast10); AiFace(self); }
    internal static void WizFast8(Ent self) { SetAnimofs(self, AnimWizMagatt, 8, WizFast9); AiFace(self); }
    internal static void WizFast7(Ent self) { SetAnimofs(self, AnimWizMagatt, 7, WizFast8); AiFace(self); }
    internal static void WizFast6(Ent self) { SetAnimofs(self, AnimWizMagatt, 6, WizFast7); AiFace(self); }
    internal static void WizFast5(Ent self) { SetAnimofs(self, AnimWizMagatt, 5, WizFast6); AiFace(self); }
    internal static void WizFast4(Ent self) { SetAnimofs(self, AnimWizMagatt, 4, WizFast5); AiFace(self); }
    internal static void WizFast3(Ent self) { SetAnimofs(self, AnimWizMagatt, 3, WizFast4); AiFace(self); }
    internal static void WizFast2(Ent self) { SetAnimofs(self, AnimWizMagatt, 2, WizFast3); AiFace(self); }
    internal static void WizFast1(Ent self) { SetAnimofs(self, AnimWizMagatt, 1, WizFast2); AiFace(self); WizStartFast(self); }
    internal static void WizPain4(Ent self) { SetAnimofs(self, AnimWizPain, 4, WizRun1); }
    internal static void WizPain3(Ent self) { SetAnimofs(self, AnimWizPain, 3, WizPain4); }
    internal static void WizPain2(Ent self) { SetAnimofs(self, AnimWizPain, 2, WizPain3); }
    internal static void WizPain1(Ent self) { SetAnimofs(self, AnimWizPain, 1, WizPain2); }
    internal static void WizDeath8(Ent self) { SetAnimofs(self, AnimWizDeath, 8, WizDeath8); CorpseThink(self); }
    internal static void WizDeath7(Ent self) { SetAnimofs(self, AnimWizDeath, 7, WizDeath8); }
    internal static void WizDeath6(Ent self) { SetAnimofs(self, AnimWizDeath, 6, WizDeath7); }
    internal static void WizDeath5(Ent self) { SetAnimofs(self, AnimWizDeath, 5, WizDeath6); }
    internal static void WizDeath4(Ent self) { SetAnimofs(self, AnimWizDeath, 4, WizDeath5); }
    internal static void WizDeath3(Ent self) { SetAnimofs(self, AnimWizDeath, 3, WizDeath4); }
    internal static void WizDeath2(Ent self) { SetAnimofs(self, AnimWizDeath, 2, WizDeath3); }

    internal static void WizDeath1(Ent self)
    {
        SetAnimofs(self, AnimWizDeath, 1, WizDeath2);
        SetMovetype(self, MovetypeToss);
        self.Velocity = self.Velocity with { X = -200 + 400 * Random() };
        self.Velocity = self.Velocity with { Y = -200 + 400 * Random() };
        self.Velocity = self.Velocity with { Z = 100 + 100 * Random() };
        UnsetOnGround(self);
        PlaySound(self, ChVoice, "wizard/wdeath.wav", 1, AttnNorm);
        self.Solid = SolidNot;
    }

    internal static void WizDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                if (IsQBJMap())
                    ThrowGib(self, inflictor, "progs/gibs/gibhead_scrag.mdl", self.Health);
                else
                    ThrowGib(self, inflictor, "progs/h_wizard.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/grenbone.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/grenbone.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/grenbone.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/grenbone.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        WizDeath1(self);
    }

    internal static void WizPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (Random() * 70 > damage)
            return;
        PlaySound(self, ChVoice, "wizard/wpain.wav", 1, AttnNorm);
        self.PainFinished = Time + 1;
        WizPain1(self);
    }

    internal static void WizMissile(Ent self) { WizFast1(self); }

    internal static void SpawnMonsterWizard(Ent self)
    {
        if (Substring(World.Model, 0, 9) == "maps/mcj_")
        {
            QuakeMonsterScript? mon = Monsters.Phantom;
            float r = Random();
            if (r < 0.33f)
            {
                mon = Monsters.Ghast;
                TraceBox(self.Origin, mon.Mins, mon.Maxs, self.Origin, MoveNomonsters, self);
                if (trace_startsolid)
                    mon = Monsters.Phantom;
            }
            else if (r < 66)
                mon = Monsters.Vex;
            MonsterStart(self, true, mon);
            return;
        }
        if (CoopMode == 2 && Random() < 0.5f)
        {
            MonsterStart(self, true, Monsters.Grenling);
            return;
        }
        MonsterStart(self, true, Monsters.Scrag);
    }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (IsQBJMap())
        {
            SetModel(actor, "progs/wizard_qbj.mdl");
            SetSize(actor, self.Mins, self.Maxs);
        }
        actor.Health = 80;
        actor.Gibhealth = -40;
        actor.ThStand = WizStand1;
        actor.ThWalk = WizWalk1;
        actor.ThRun = WizRun1;
        actor.ThMissile = WizMissile;
        actor.ThPain = WizPain;
        actor.ThDie = WizDie;
        actor.Checkattack = WizardCheckAttack;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "wizard/wsight.wav", 1, AttnNorm);
        return true;
    }
}
