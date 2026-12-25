#nullable disable warnings
// Converted from common/monsters/monster/cacodemon.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class CacodemonScript
{
    internal const int AnimCacoHover = 0;
    internal const int AnimCacoFly = 15;
    internal const int AnimCacoMagatt = 29;
    internal const int AnimCacoPain = 42;
    internal const int AnimCacoDeath = 46;

    internal static bool CacodemonCheckAttack(Ent self)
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
                CacoRun1(self);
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
                CacoRun1(self);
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
                CacoRun1(self);
            }
        }
        else
        {
            if (self.AttackState != AsSliding)
            {
                self.AttackState = AsSliding;
                CacoSide1(self);
            }
        }
        return false;
    }

    internal static void CacodemonAttackFinished(Ent self)
    {
        if (self.EnemyRange >= RangeMid || !self.EnemyVisible)
        {
            self.AttackState = AsStraight;
            SetThink(self, CacoRun1);
        }
        else
        {
            self.AttackState = AsSliding;
            SetThink(self, CacoSide1);
        }
    }

    internal static void CacoFastFire(Ent self)
    {
        Ent actor = self.Owner;
        if (actor && actor.Health > 0 && actor.Exptime == 0)
        {
            actor.Effects |= EfMuzzleflash;
            FixedMakeVectors(self.Enemy.Angles);
            Vector3 dst = self.Enemy.Origin - 13 * self.Movedir;
            Vector3 vec = Normalize(dst - self.Origin);
            PlaySound(actor, ChWeaponSingle, "cacodemon/attack.wav", 1, AttnNorm);
            Ent newmis = LaunchSpike(self, self.Origin, vec);
            newmis.Projectiledeathtype = DeathType.Cacodemon;
            newmis.Velocity = vec * 600;
            newmis.Owner = actor;
            newmis.Classname = "cacodemon_spike";
            newmis.Dmg = 40;
            newmis.Noise = "cacodemon/hit.wav";
            SetTouch(newmis, MissileTouch);
            SetSize(newmis, Vector3.Zero, Vector3.Zero);
            CsqcProjectile(newmis, true, QuakeProjectileId.CacodemonFireball, true);
        }
        Delete(self);
    }

    internal static void CacoStartFast(Ent self)
    {
        self.VAngle = self.Angles;
        FixedMakeVectors(self.Angles);
        Ent missile = SpawnEntity();
        missile.Owner = self;
        missile.Nextthink = Time + 1;
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, self.Origin + v_forward * 14);
        missile.Enemy = self.Enemy;
        missile.Nextthink = Time + 0.3f;
        SetThink(missile, CacoFastFire);
        missile.Movedir = Vector3.Zero - v_right;
    }

    internal static void CacoIdleSound(Ent self)
    {
        float wr = Random() * 5;
        if (self.Waitmin < Time)
        {
            self.Waitmin = Time + 2;
            if (wr > 4.5f)
                PlaySound(self, ChVoice, "cacodemon/idle1.wav", 1, AttnIdle);
            if (wr < 1.5f)
                PlaySound(self, ChVoice, "cacodemon/idle2.wav", 1, AttnIdle);
        }
    }

    internal static void CacoStand1(Ent self)
    {
        SetThink(self, CacoStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 8)
            self.Walkframe = 0;
        self.Frame = AnimCacoHover + self.Walkframe;
        AiStand(self);
    }

    internal static void CacoWalk1(Ent self)
    {
        MonsterAnimate(self, AnimCacoHover, 8, CacoWalk1, CacoWalk1);
        AiWalk(self, 8);
        switch (self.Walkframe + 1)
        {
            case 1:
                CacoIdleSound(self);
                break;
        }
    }

    internal static void CacoSide1(Ent self)
    {
        MonsterAnimate(self, AnimCacoHover, 8, CacoSide1, CacoSide1);
        AiRun(self, 8);
        switch (self.Walkframe + 1)
        {
            case 1:
                CacoIdleSound(self);
                break;
        }
    }

    internal static void CacoRun1(Ent self)
    {
        MonsterAnimate(self, AnimCacoFly, 14, CacoRun1, CacoRun1);
        AiRun(self, 16);
        switch (self.Walkframe + 1)
        {
            case 1:
                CacoIdleSound(self);
                break;
        }
    }

    internal static void CacoFast1(Ent self)
    {
        MonsterAnimate(self, AnimCacoMagatt, 10, CacoFast1, CacoRun1);
        AiFace(self);
        switch (self.Walkframe + 1)
        {
            case 1:
                CacoStartFast(self);
                break;
            case 10:
                self.AttackFinished = Time + 2;
                CacodemonAttackFinished(self);
                break;
        }
    }

    internal static void CacoPain1(Ent self) { MonsterAnimate(self, AnimCacoPain, 4, CacoPain1, CacoRun1); }

    internal static void CacoDeath1(Ent self)
    {
        MonsterAnimate(self, AnimCacoDeath, 8, CacoDeath1, CorpseThink);
        switch (self.Walkframe + 1)
        {
            case 1:
                SetMovetype(self, MovetypeToss);
                self.Velocity = self.Velocity with { X = -200 + 400 * Random() };
                self.Velocity = self.Velocity with { Y = -200 + 400 * Random() };
                self.Velocity = self.Velocity with { Z = 100 + 100 * Random() };
                UnsetOnGround(self);
                PlaySound(self, ChVoice, "cacodemon/death.wav", 1, AttnNorm);
                break;
        }
    }

    internal static void CacoDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/h_cacodemon.mdl", self.Health);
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
        self.Solid = SolidNot;
        CacoDeath1(self);
    }

    internal static void CacoPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (Random() * 70 > damage)
            return;
        PlaySound(self, ChVoice, "cacodemon/pain.wav", 1, AttnNorm);
        self.PainFinished = Time + 1;
        CacoPain1(self);
    }

    internal static void CacoMissile(Ent self) { CacoFast1(self); }
    internal static void SpawnMonsterCacodemon(Ent self) { MonsterStart(self, true, Monsters.Cacodemon); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 120;
        actor.Gibhealth = -40;
        actor.ThStand = CacoStand1;
        actor.ThWalk = CacoWalk1;
        actor.ThRun = CacoRun1;
        actor.ThMissile = CacoMissile;
        actor.ThPain = CacoPain;
        actor.ThDie = CacoDie;
        actor.Checkattack = CacodemonCheckAttack;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "cacodemon/sight.wav", 1, AttnNorm);
        return true;
    }
}
