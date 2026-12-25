#nullable disable warnings
// Converted from common/monsters/monster/raindeer.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class RaindeerScript
{
    internal const int AnimRaindeerRattack = 0;
    internal const int AnimRaindeerIdlefeet = 4;
    internal const int AnimRaindeerStand = 11;
    internal const int AnimRaindeerRun = 15;
    internal const int AnimRaindeerAltar = 23;

    internal static void RaindeerIdlesound(Ent self)
    {
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "xmas/raindeer/idle.wav", 1, AttnIdle);
    }

    internal static void RaindIdlefeet7(Ent self) { SetAnimofs(self, AnimRaindeerIdlefeet, 7, RaindStand1); AiStand(self); }
    internal static void RaindIdlefeet6(Ent self) { SetAnimofs(self, AnimRaindeerIdlefeet, 6, RaindIdlefeet7); AiStand(self); }
    internal static void RaindIdlefeet5(Ent self) { SetAnimofs(self, AnimRaindeerIdlefeet, 5, RaindIdlefeet6); AiStand(self); }
    internal static void RaindIdlefeet4(Ent self) { SetAnimofs(self, AnimRaindeerIdlefeet, 4, RaindIdlefeet5); AiStand(self); }

    internal static void RaindIdlefeet3(Ent self)
    {
        SetAnimofs(self, AnimRaindeerIdlefeet, 3, RaindIdlefeet4);
        AiStand(self);
        MonsterFootstep(self, false);
    }

    internal static void RaindIdlefeet2(Ent self) { SetAnimofs(self, AnimRaindeerIdlefeet, 2, RaindIdlefeet3); AiStand(self); }

    internal static void RaindIdlefeet1(Ent self)
    {
        SetAnimofs(self, AnimRaindeerIdlefeet, 1, RaindIdlefeet2);
        AiStand(self);
        MonsterFootstep(self, false);
    }

    internal static void RaindStand8(Ent self)
    {
        SetAnimofs(self, AnimRaindeerStand, 4, RaindStand1);
        if (Random() < 0.2f)
            SetThink(self, RaindIdlefeet1);
    }

    internal static void RaindStand7(Ent self) { SetAnimofs(self, AnimRaindeerStand, 4, RaindStand8); AiStand(self); }
    internal static void RaindStand6(Ent self) { SetAnimofs(self, AnimRaindeerStand, 3, RaindStand7); AiStand(self); }
    internal static void RaindStand5(Ent self) { SetAnimofs(self, AnimRaindeerStand, 3, RaindStand6); AiStand(self); }
    internal static void RaindStand4(Ent self) { SetAnimofs(self, AnimRaindeerStand, 2, RaindStand5); AiStand(self); }
    internal static void RaindStand3(Ent self) { SetAnimofs(self, AnimRaindeerStand, 2, RaindStand4); AiStand(self); }
    internal static void RaindStand2(Ent self) { SetAnimofs(self, AnimRaindeerStand, 1, RaindStand3); AiStand(self); }
    internal static void RaindStand1(Ent self) { SetAnimofs(self, AnimRaindeerStand, 1, RaindStand2); RaindeerIdlesound(self); AiStand(self); }
    internal static void RaindWalk8(Ent self) { SetAnimofs(self, AnimRaindeerRun, 4, RaindWalk1); AiWalk(self, 8); MonsterFootstep(self, false); }
    internal static void RaindWalk7(Ent self) { SetAnimofs(self, AnimRaindeerRun, 3, RaindWalk8); AiWalk(self, 5); }
    internal static void RaindWalk6(Ent self) { SetAnimofs(self, AnimRaindeerRun, 2, RaindWalk7); AiWalk(self, 13); }
    internal static void RaindWalk5(Ent self) { SetAnimofs(self, AnimRaindeerRun, 1, RaindWalk6); AiWalk(self, 8); }
    internal static void RaindWalk4(Ent self) { SetAnimofs(self, AnimRaindeerRun, 8, RaindWalk5); AiWalk(self, 5); MonsterFootstep(self, false); }
    internal static void RaindWalk3(Ent self) { SetAnimofs(self, AnimRaindeerRun, 7, RaindWalk4); AiWalk(self, 10); }
    internal static void RaindWalk2(Ent self) { SetAnimofs(self, AnimRaindeerRun, 6, RaindWalk3); AiWalk(self, 5); }
    internal static void RaindWalk1(Ent self) { SetAnimofs(self, AnimRaindeerRun, 5, RaindWalk2); RaindeerIdlesound(self); AiWalk(self, 8); }
    internal static void RaindRun8(Ent self) { SetAnimofs(self, AnimRaindeerRun, 4, RaindRun1); AiRun(self, 15); MonsterFootstep(self, false); }
    internal static void RaindRun7(Ent self) { SetAnimofs(self, AnimRaindeerRun, 3, RaindRun8); AiRun(self, 10); }
    internal static void RaindRun6(Ent self) { SetAnimofs(self, AnimRaindeerRun, 2, RaindRun7); AiRun(self, 25); }
    internal static void RaindRun5(Ent self) { SetAnimofs(self, AnimRaindeerRun, 1, RaindRun6); AiRun(self, 15); }
    internal static void RaindRun4(Ent self) { SetAnimofs(self, AnimRaindeerRun, 8, RaindRun5); AiRun(self, 10); MonsterFootstep(self, false); }
    internal static void RaindRun3(Ent self) { SetAnimofs(self, AnimRaindeerRun, 7, RaindRun4); AiRun(self, 20); }
    internal static void RaindRun2(Ent self) { SetAnimofs(self, AnimRaindeerRun, 6, RaindRun3); AiRun(self, 10); }
    internal static void RaindRun1(Ent self) { SetAnimofs(self, AnimRaindeerRun, 5, RaindRun2); RaindeerIdlesound(self); AiRun(self, 15); }

    internal static void RaindMelee(Ent self)
    {
        if (!self.Enemy)
            return;
        if (self.Health < 1)
            return;
        if (self.Enemy.Takedamage == 0)
            return;
        AiCharge(self, 10);
        if (!AiCheckmelee(self, 80, 0))
            return;
        PlaySound(self, ChWeaponSingle, "xmas/raindeer/hit.wav", 1, AttnNorm);
        float ldmg = Max(1, (Random() + Random() + Random()) * 3);
        TDamage(self.Enemy, self, self, ldmg, DeathType.Raindeer);
        SpawnTouchblood(self, ldmg * 3, self.Enemy);
    }

    internal static void RaindRam4(Ent self)
    {
        SetAnimofs(self, AnimRaindeerRattack, 4, RaindRun1);
        if (AiCheckmelee(self, 80, 0) && self.Enemy.Health > 0)
        {
            if (self.Health > 0)
                SetThink(self, RaindRam1);
        }
    }

    internal static void RaindRam3(Ent self) { SetAnimofs(self, AnimRaindeerRattack, 3, RaindRam4); AiCharge(self, 5); }
    internal static void RaindRam2(Ent self) { SetAnimofs(self, AnimRaindeerRattack, 2, RaindRam3); RaindMelee(self); }
    internal static void RaindRam1(Ent self) { SetAnimofs(self, AnimRaindeerRattack, 1, RaindRam2); AiCharge(self, 10); }

    internal static void RaindeerLaunchProjectile(Ent self, Vector3 org, Vector3 dir)
    {
        Ent newmis = LaunchSpike(self, org, dir);
        SetModel(newmis, "progs/xmas/proj_rdrocket.mdl");
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Dmg = 20;
        newmis.Velocity = dir * 575;
        newmis.Projectiledeathtype = DeathType.Raindeer;
        newmis.Noise = "xmas/raindeer/hit.wav";
        SetTouch(newmis, MissileTouch);
    }

    internal static void RaindAttack(Ent self, Vector3 sideofs)
    {
        if (!self.Enemy)
            return;
        if (self.Health < 1)
            return;
        self.Effects |= EfMuzzleflash;
        if (self.Lefty == 0)
            PlaySound(self, ChWeaponSingle, "xmas/raindeer/attack1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChWeaponSingle, "xmas/raindeer/attack2.wav", 1, AttnNorm);
        self.Lefty = 1 - self.Lefty;
        AiFace(self);
        FixedMakeVectors(self.Angles);
        Vector3 org = self.Origin + AttackVector(sideofs);
        Vector3 vec = v_right * (sideofs.X + (Random() * 10));
        Vector3 dir = Normalize((self.Enemy.Origin + vec) - org);
        RaindeerLaunchProjectile(self, org, dir);
    }

    internal static void RaindShoot8(Ent self) { SetAnimofs(self, AnimRaindeerRattack, 4, RaindRun1); RaindAttack(self, V(-2, 12, 12)); }
    internal static void RaindShoot7(Ent self) { SetAnimofs(self, AnimRaindeerRattack, 3, RaindShoot8); AiFace(self); }
    internal static void RaindShoot6(Ent self) { SetAnimofs(self, AnimRaindeerRattack, 2, RaindShoot7); }
    internal static void RaindShoot5(Ent self) { SetAnimofs(self, AnimRaindeerRattack, 1, RaindShoot6); AiFace(self); }

    internal static void RaindShoot4(Ent self)
    {
        SetAnimofs(self, AnimRaindeerRattack, 4, RaindShoot5);
        if (Skill < 2)
        {
            SetThink(self, RaindRun1);
            if (Random() < 0.5f)
                RaindAttack(self, V(-2, -12, 12));
            else
                RaindAttack(self, V(-2, 12, 12));
        }
        else
            RaindAttack(self, V(-2, -12, 12));
    }

    internal static void RaindShoot3(Ent self) { SetAnimofs(self, AnimRaindeerRattack, 3, RaindShoot4); AiFace(self); }
    internal static void RaindShoot2(Ent self) { SetAnimofs(self, AnimRaindeerRattack, 2, RaindShoot3); }
    internal static void RaindShoot1(Ent self) { SetAnimofs(self, AnimRaindeerRattack, 1, RaindShoot2); AiFace(self); }
    internal static void RaindPain4(Ent self) { SetAnimofs(self, AnimRaindeerRattack, 4, RaindRun1); }
    internal static void RaindPain3(Ent self) { SetAnimofs(self, AnimRaindeerRattack, 3, RaindPain4); }
    internal static void RaindPain2(Ent self) { SetAnimofs(self, AnimRaindeerRattack, 2, RaindPain3); AiPain(self, 4); }
    internal static void RaindPain1(Ent self) { SetAnimofs(self, AnimRaindeerRattack, 1, RaindPain2); }

    internal static void RaindPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (Random() * 100 > damage)
            return;
        PlaySound(self, ChVoice, "xmas/raindeer/hit.wav", 1, AttnNorm);
        if (Random() < 0.5f)
        {
            self.PainFinished = Time + 1;
            RaindPain1(self);
        }
        else
        {
            self.Axhitme = false;
            self.PainFinished = Time + 0.6f;
            RaindPain1(self);
        }
    }

    internal static void RaindExplode(Ent self)
    {
        self.Health = -100;
        TeExplosion(self.Origin);
        TRadiusDamage(self, self, 40, DeathType.Raindeer, World);
        SpawnExplosion(ExplodeBig, self.Origin, "xmas/raindeer/death.wav");
        SpawnProjectileSmoke(self.Origin, 200, 250, 100);
        SpawnProjectileSmoke(self.Origin, 200, 250, 100);
        ThrowGib(self, self, "progs/xmas/h_raindeer.mdl", self.Health);
        ThrowGib(self, self, "progs/xmas/gib_rdleg1.mdl", self.Health);
        ThrowGib(self, self, "progs/xmas/gib_rdrockpack.mdl", self.Health);
        for (int j = 0; j < Floor(Random() * 8); j += 1)
            ThrowGib(self, self, "progs/xmas/gib_snowball.mdl", self.Health);
        Delete(self);
    }

    internal static void RaindDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                SetThink(self, RaindExplode);
                self.Nextthink = Time;
                self.Solid = SolidNot;
                return;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChanBody, "xmas/raindeer/death.wav", 1, AttnNorm);
        SetThink(self, RaindExplode);
        self.Nextthink = Time;
    }

    internal static bool RaindeerCheckAttack(Ent self)
    {
        Ent targ = self.Enemy;
        if (self.EnemyRange == RangeFar)
            return false;
        if (Time < self.AttackFinished)
            return false;
        if (AiCheckmelee(self, 80, 0))
        {
            self.AttackState = AsMelee;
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

    internal static void SpawnMonsterXmasRaindeer(Ent self) { MonsterStart(self, true, Monsters.Raindeer); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 200;
        actor.Checkattack = RaindeerCheckAttack;
        actor.ThStand = RaindStand1;
        actor.ThWalk = RaindWalk1;
        actor.ThRun = RaindRun1;
        actor.ThMelee = RaindRam1;
        actor.ThMissile = RaindShoot1;
        actor.ThPain = RaindPain;
        actor.ThDie = RaindDie;
        actor.Steptype = FsTypeslow;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "xmas/raindeer/sight.wav", 1, AttnNorm);
        return true;
    }
}
