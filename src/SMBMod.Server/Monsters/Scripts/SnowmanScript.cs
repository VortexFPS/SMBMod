#nullable disable warnings
// Converted from common/monsters/monster/snowman.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class SnowmanScript
{
    internal const int AnimSnowmanStand = 0;
    internal const int AnimSnowmanClaw = 1;
    internal const int AnimSnowmanAttack = 6;

    internal static void SnowmanIdlesound(Ent self)
    {
        if (Time >= self.IdleFinished && Random() < 0.2f)
        {
            self.IdleFinished = Time + 1;
            PlaySound(self, ChVoice, "xmas/snowman/idle.wav", 1, AttnIdle);
        }
    }

    internal static void SnowmStand1(Ent self) { SetAnimofs(self, AnimSnowmanStand, 1, SnowmStand1); SnowmanIdlesound(self); AiStand(self); }
    internal static void SnowmWalk1(Ent self) { SetAnimofs(self, AnimSnowmanStand, 1, SnowmWalk1); SnowmanIdlesound(self); AiWalk(self, 0); }
    internal static void SnowmRun1(Ent self) { SetAnimofs(self, AnimSnowmanStand, 1, SnowmRun1); SnowmanIdlesound(self); AiRun(self, 0); }

    internal static void SnowmMelee(Ent self)
    {
        if (!self.Enemy)
            return;
        if (self.Health < 1)
            return;
        AiDamagebreakable(self, 10);
        if (self.Enemy.Takedamage == 0)
            return;
        AiCharge(self, 10);
        if (!AiCheckmelee(self, 80, 0))
            return;
        PlaySound(self, ChWeaponSingle, "xmas/snowman/claw.wav", 1, AttnNorm);
        float ldmg = Max(1, (Random() + Random() + Random()) * 5);
        TDamage(self.Enemy, self, self, ldmg, DeathType.Snowman);
        SpawnTouchblood(self, ldmg * 3, self.Enemy);
    }

    internal static void SnowmClaw5(Ent self)
    {
        SetAnimofs(self, AnimSnowmanClaw, 5, SnowmRun1);
        if (AiCheckmelee(self, 80, 0) && self.Enemy.Health > 0)
        {
            if (self.Health > 0)
                SetThink(self, SnowmClaw1);
        }
    }

    internal static void SnowmClaw4(Ent self) { SetAnimofs(self, AnimSnowmanClaw, 4, SnowmClaw5); }
    internal static void SnowmClaw3(Ent self) { SetAnimofs(self, AnimSnowmanClaw, 3, SnowmClaw4); AiFace(self); SnowmMelee(self); }
    internal static void SnowmClaw2(Ent self) { SetAnimofs(self, AnimSnowmanClaw, 2, SnowmClaw3); AiFace(self); }
    internal static void SnowmClaw1(Ent self) { SetAnimofs(self, AnimSnowmanClaw, 1, SnowmClaw2); AiFace(self); }

    internal static void SnowmanLaunchProjectile(Ent self, Vector3 org, Vector3 dir)
    {
        Ent newmis = LaunchSpike(self, org, dir);
        SetModel(newmis, "progs/xmas/proj_elfsnow.mdl");
        SetMovetype(newmis, MovetypeToss);
        newmis.Gravity = 0.25f;
        newmis.Scale = 1.5f;
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Dmg = 15;
        newmis.Velocity = dir * 800;
        newmis.Velocity = newmis.Velocity with { Z = 50 };
        newmis.Avelocity = RandomVec() * 200;
        newmis.Projectiledeathtype = DeathType.Snowman;
    }

    internal static void SnowmFireNails(Ent self)
    {
        if (self.Health < 1)
            return;
        self.Effects |= EfMuzzleflash;
        PlaySound(self, ChWeaponSingle, "xmas/snowman/nail_fire.wav", 1, AttnNorm);
        FixedMakeVectors(self.Angles);
        Vector3 org = self.Origin + AttackVector(V(24, 0, 20));
        float projcount = 1;
        for (int j = 0; j < projcount; j += 1)
        {
            Vector3 vec = (Crandom() * 20) * v_right + (Crandom() * 20) * v_up;
            Vector3 dir = Normalize((self.Enemy.Origin + vec) - org);
            SnowmanLaunchProjectile(self, org, dir);
        }
    }

    internal static void SnowmNail5(Ent self) { SetAnimofs(self, AnimSnowmanAttack, 1, SnowmRun1); AiFace(self); SnowmFireNails(self); }
    internal static void SnowmNail4(Ent self) { SetAnimofs(self, AnimSnowmanAttack, 2, SnowmNail5); SnowmFireNails(self); }
    internal static void SnowmNail3(Ent self) { SetAnimofs(self, AnimSnowmanAttack, 3, SnowmNail4); AiFace(self); SnowmFireNails(self); }
    internal static void SnowmNail2(Ent self) { SetAnimofs(self, AnimSnowmanAttack, 2, SnowmNail3); AiFace(self); SnowmFireNails(self); }
    internal static void SnowmNail1(Ent self) { SetAnimofs(self, AnimSnowmanAttack, 1, SnowmNail2); AiFace(self); SnowmFireNails(self); }
    internal static void SnowmPain4(Ent self) { SetAnimofs(self, AnimSnowmanClaw, 1, SnowmRun1); }
    internal static void SnowmPain3(Ent self) { SetAnimofs(self, AnimSnowmanClaw, 2, SnowmPain4); }
    internal static void SnowmPain2(Ent self) { SetAnimofs(self, AnimSnowmanClaw, 3, SnowmPain3); }
    internal static void SnowmPain1(Ent self) { SetAnimofs(self, AnimSnowmanClaw, 4, SnowmPain2); }

    internal static void SnowmPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (Random() * 100 > damage)
            return;
        if (Random() < 0.5f)
            PlaySound(self, ChVoice, "xmas/snowman/pain1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "xmas/snowman/pain2.wav", 1, AttnNorm);
        if (Random() < 0.5f)
        {
            self.PainFinished = Time + 1;
            SnowmPain1(self);
        }
        else
        {
            self.Axhitme = false;
            self.PainFinished = Time + 0.6f;
            SnowmPain1(self);
        }
    }

    internal static void SnowmExplode(Ent self)
    {
        self.Health = -100;
        TeExplosion(self.Origin);
        TRadiusDamage(self, self, 40, DeathType.Snowman, World);
        SpawnExplosion(ExplodeBig, self.Origin, "xmas/snowman/death1.wav");
        SpawnProjectileSmoke(self.Origin, 200, 250, 100);
        SpawnProjectileSmoke(self.Origin, 200, 250, 100);
        ThrowGib(self, self, "progs/xmas/h_snowman.mdl", self.Health);
        ThrowGib(self, self, "progs/xmas/gib_snowclaw.mdl", self.Health);
        ThrowGib(self, self, "progs/xmas/gib_snowgun.mdl", self.Health);
        for (int j = 0; j < Floor(Random() * 8); j += 1)
            ThrowGib(self, self, "progs/xmas/gib_snowball.mdl", self.Health);
        Delete(self);
    }

    internal static void SnowmDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                SetThink(self, SnowmExplode);
                self.Nextthink = Time;
                self.Solid = SolidNot;
                return;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        if (Random() < 0.5f)
            PlaySound(self, ChanBody, "xmas/snowman/death1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChanBody, "xmas/snowman/death2.wav", 1, AttnNorm);
        SetThink(self, SnowmExplode);
        self.Nextthink = Time;
    }

    internal static bool SnowmanCheckAttack(Ent self)
    {
        Ent targ = self.Enemy;
        if (Time < self.AttackFinished)
            return false;
        if (AiCheckmelee(self, 80, 0))
        {
            self.AttackState = AsMelee;
            self.AttackFinished = 0;
            return true;
        }
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        TraceLine(spot1, spot2, MoveNormal, self);
        if (trace_inopen && trace_inwater)
            return false;
        bool drivingCheck = true;
        if (trace_ent != targ && drivingCheck)
            return false;
        float chance = 0;
        if (self.EnemyRange == RangeMelee)
            chance = 0.9f;
        else if (self.EnemyRange == RangeNear)
            chance = 0.4f;
        else if (self.EnemyRange == RangeMid)
            chance = 0.05f;
        if (Random() < chance && self.ThMissile is not null)
        {
            self.StartMissile();
            self.AttackFinished = Time + (2 + 2 * Random());
            return true;
        }
        return false;
    }

    internal static void SpawnMonsterXmasSnowman(Ent self) { MonsterStart(self, true, Monsters.Snowman); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 125;
        actor.Checkattack = SnowmanCheckAttack;
        actor.ThStand = SnowmStand1;
        actor.ThWalk = SnowmWalk1;
        actor.ThRun = SnowmRun1;
        actor.ThMelee = SnowmClaw1;
        actor.ThMissile = SnowmNail1;
        actor.ThPain = SnowmPain;
        actor.ThDie = SnowmDie;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        if (Random() < 0.5f)
            PlaySound(actor, ChVoice, "xmas/snowman/sight1.wav", 1, AttnNorm);
        else
            PlaySound(actor, ChVoice, "xmas/snowman/sight2.wav", 1, AttnNorm);
        return true;
    }
}
