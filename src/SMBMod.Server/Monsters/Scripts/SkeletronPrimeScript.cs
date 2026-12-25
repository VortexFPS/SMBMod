#nullable disable warnings
// Converted from common/monsters/monster/skeletron_prime.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class SkeletronPrimeScript
{
    internal const int AnimSkeletronPrime = 0;
    internal const int AnimSkeletronPrimeSpin = 2;
    internal const int ClipgroupSkeletronPrime = 24;
    internal const int PrimeArmUpr = 0;
    internal const int PrimeArmDownr = 1;
    internal const int PrimeArmUpl = 2;
    internal const int PrimeArmDownl = 3;
    internal const int PrimeElbow = 0;
    internal const int PrimeForearm = 1;
    internal const int PrimeCannon = 2;
    internal const int PrimeSaw = 3;
    internal const int PrimeVice = 4;
    internal const int PrimeLaser = 5;

    internal static bool SkeletronPrimeCheckAttack(Ent self)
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
                SkeletronPrimeRun1(self);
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
            if (self.AttackState != AsDodging)
            {
                self.AttackState = AsDodging;
                SkeletronPrimeRun1(self);
            }
            return false;
        }
        float chance = 0;
        if (self.EnemyRange == RangeMelee)
            chance = 0;
        else if (self.EnemyRange == RangeNear)
            chance = 0.2f;
        else if (self.EnemyRange == RangeMid)
            chance = 0.6f;
        if (Time > self.SkeletronPrimeSpindelay && Random() < chance)
        {
            self.SkeletronPrimeSpindelay = Time + 20;
            if (Skill >= 2)
                self.AttackFinished = Time + 5;
            else
                self.AttackFinished = Time + 7;
            SkeletronPrimeUpdateresist(self, true);
            self.AttackState = AsStraight;
            SetTouch(self, SkeletronPrimeSpinTouch);
            PlaySound(self, ChVoice, "skeletron_prime/sight.wav", 1, AttnBoss);
            SkeletronPrimeSpin1(self);
            return true;
        }
        if (self.EnemyRange == RangeMid)
        {
            if (self.AttackState != AsStraight)
            {
                self.AttackState = AsStraight;
                SkeletronPrimeRun1(self);
            }
        }
        else
        {
            if (VLen(targ.Origin - self.Origin) > 300)
            {
                if (self.AttackState != AsDodging)
                {
                    self.AttackState = AsDodging;
                    SkeletronPrimeSide1(self);
                }
            }
            else
            {
                if (self.AttackState != AsSliding)
                {
                    self.AttackState = AsSliding;
                    SkeletronPrimeSide1(self);
                }
            }
        }
        return false;
    }

    internal static void SkeletronPrimeSpinTouch(Ent self, Ent toucher)
    {
        if (self.Health <= 0 || self.Takedamage == 0)
            return;
        if (toucher.Takedamage != 0 && self.SkeletronPrimeDmgtime < Time)
        {
            float damage = (Time > self.AttackFinished) ? 30 : 80;
            float ldmg = damage + 10 * Random();
            TDamage(toucher, self, self, ldmg, DeathType.SkeletronPrime);
            self.SkeletronPrimeDmgtime = Time + 0.5f;
        }
    }

    internal static void SkeletronPrimeStopSide(Ent self) { self.AttackState = AsStraight; SetThink(self, SkeletronPrimeRun1); }
    internal static void PrimeAnim(Ent self) { self.Walkframe = (self.Walkframe == 1) ? 0 : 1; self.Frame = self.Walkframe; }
    internal static void SkeletronPrimeStand1(Ent self) { SetAnim(self, AnimSkeletronPrime, SkeletronPrimeStand1); AiStand(self); }
    internal static void SkeletronPrimeWalk1(Ent self) { SetAnim(self, AnimSkeletronPrime, SkeletronPrimeWalk1); PrimeAnim(self); AiWalk(self, 8); }

    internal static void SkeletronPrimeSide8(Ent self)
    {
        SetAnim(self, AnimSkeletronPrime, SkeletronPrimeRun1);
        PrimeAnim(self);
        AiRun(self, 12);
        SkeletronPrimeStopSide(self);
    }

    internal static void SkeletronPrimeSide7(Ent self) { SetAnim(self, AnimSkeletronPrime, SkeletronPrimeSide8); PrimeAnim(self); AiRun(self, 12); }
    internal static void SkeletronPrimeSide6(Ent self) { SetAnim(self, AnimSkeletronPrime, SkeletronPrimeSide7); PrimeAnim(self); AiRun(self, 12); }
    internal static void SkeletronPrimeSide5(Ent self) { SetAnim(self, AnimSkeletronPrime, SkeletronPrimeSide6); PrimeAnim(self); AiRun(self, 12); }
    internal static void SkeletronPrimeSide4(Ent self) { SetAnim(self, AnimSkeletronPrime, SkeletronPrimeSide5); PrimeAnim(self); AiRun(self, 12); }
    internal static void SkeletronPrimeSide3(Ent self) { SetAnim(self, AnimSkeletronPrime, SkeletronPrimeSide4); PrimeAnim(self); AiRun(self, 12); }
    internal static void SkeletronPrimeSide2(Ent self) { SetAnim(self, AnimSkeletronPrime, SkeletronPrimeSide3); PrimeAnim(self); AiRun(self, 12); }
    internal static void SkeletronPrimeSide1(Ent self) { SetAnim(self, AnimSkeletronPrime, SkeletronPrimeSide2); PrimeAnim(self); AiRun(self, 12); }

    internal static void SkeletronPrimeCheckspin(Ent self)
    {
        if (Time >= self.AttackFinished)
        {
            SkeletronPrimeUpdateresist(self, false);
            SetTouch(self, null);
            SetAnim(self, AnimSkeletronPrime, SkeletronPrimeRun1);
        }
    }

    internal static float PrimeSpinspeed(Ent self)
    {
        return 32;
    }

    internal static void SkeletronPrimeSpin1(Ent self)
    {
        SetAnimofs(self, AnimSkeletronPrimeSpin, 1, SkeletronPrimeSpin1);
        AiCharge(self, PrimeSpinspeed(self));
        SkeletronPrimeCheckspin(self);
    }

    internal static void SkeletronPrimeRun1(Ent self) { SetAnim(self, AnimSkeletronPrime, SkeletronPrimeRun1); PrimeAnim(self); AiRun(self, 12); }

    internal static void SkeletronPrimePain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (Time < self.PainFinished)
            return;
        self.PainFinished = Time + 0.1f;
        SpamSound(self, ChVoice, "skeletron_prime/hit", 1, AttnBoss);
    }

    internal static void SkeletronPrimeUpdateresist(Ent self, bool spinning)
    {
        float resistAmount = spinning ? 0.75f : 0;
        self.ResistNails = resistAmount;
        self.ResistShells = self.ResistNails;
        self.ResistCells = resistAmount;
        self.ResistRockets = self.ResistCells;
    }

    internal static void SkeletronPrimeClearhitboxes(Ent self)
    {
        foreach (Ent it in EntitiesOfClass("monster_hitbox"))
        {
            if (!(it.Realowner == self))
                continue;
            SetThink(it, Delete);
            it.Nextthink = Time;
            SetTouch(it, null);
            it.Solid = SolidNot;
        }
    }

    internal static void SkeletronPrimeCleararm(Ent self, float arm)
    {
        foreach (Ent it in Each(Lists.Primeparts))
        {
            if (!(it.Realowner == self && it.PrimeArm == arm))
                continue;
            SkeletronPrimeClearhitboxes(it);
            Delete(it);
        }
    }

    internal static void SkeletronPrimeGib(Ent self)
    {
        PlaySound(self, ChVoice, "skeletron_prime/explode.wav", 1, AttnBoss);
        SetTouch(self, null);
        SendEffect(QuakeEffectId.ExplosionSmall, CenterOrViewOfs(self), Vector3.Zero, 1);
        ThrowGib(self, self, "progs/rawbone.mdl", self.Health);
    }

    internal static void SkeletronPrimeDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        self.Enemy = inflictor;
        SkeletronPrimeCleararm(self, PrimeArmUpr);
        SkeletronPrimeCleararm(self, PrimeArmDownr);
        SkeletronPrimeCleararm(self, PrimeArmUpl);
        SkeletronPrimeCleararm(self, PrimeArmDownl);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                SkeletronPrimeGib(self);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        SkeletronPrimeGib(self);
        Delete(self);
    }

    internal static Vector3 SkeletronPrimeRandomangle(Ent self)
    {
        Vector3 ang = Vector3.Zero;
        ang.Y = Crandom() * 70;
        ang.Z = Crandom() * 70;
        return ang;
    }

    internal static void SkeletronPrimeHandDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        PlaySound(self, ChVoice, "skeletron_prime/explode.wav", 1, AttnBoss);
        SpawnTouchblood(self, 60, inflictor);
        SkeletronPrimeCleararm(self.Owner, self.PrimeArm);
    }

    internal static void SkeletronPrimeWeaponTouch(Ent self, Ent toucher)
    {
        Ent own = self.Realowner;
        if (toucher.Classname == "monster_hitbox")
            toucher = toucher.Realowner;
        if ((toucher.Flags & FlProjectile) != 0)
            return;
        if (Time < toucher.HurtAntispam)
            return;
        if (toucher.Takedamage == 0 || !DamageValidTarget(toucher, own))
            return;
        if (toucher == self.Owner || toucher.Owner == own || toucher.Owner == self)
            return;
        toucher.HurtAntispam = Time + 0.2f;
        float damage = self.Dmg != 0 ? self.Dmg : 40;
        TDamage(toucher, own, own, damage, DeathType.SkeletronPrime);
    }

    internal static void PrimeMineExplode(Ent self)
    {
        float damage = self.Dmg != 0 ? self.Dmg * 1.2f : 100;
        TRadiusDamage(self, self.Owner, damage, DeathType.SkeletronPrime, self.Enemy);
        PlaySound(self, ChShots, "weapons/r_exp3b.wav", 1, AttnNorm);
        SendEffect(QuakeEffectId.Explosion, self.Origin, Vector3.Zero, 1);
        Ent exp = SpawnEntity();
        exp.Nextthink = Time;
        SetThink(exp, SExplode1);
        SetModel(exp, "progs/s_explod.spr");
        SetSize(exp, Vector3.Zero, Vector3.Zero);
        SetOrigin(exp, self.Origin);
        Delete(self);
    }

    internal static void PrimeMineTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (toucher.Solid == SolidTrigger)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        if (toucher.Takedamage != 0)
        {
            float damage = self.Dmg != 0 ? self.Dmg : 80;
            TDamage(toucher, self, self.Owner, damage, DeathType.SkeletronPrime);
            self.Enemy = toucher;
            SetTouch(self, null);
            SetThink(self, PrimeMineExplode);
            self.Nextthink = Time;
        }
        else if (Time >= self.PainFinished)
        {
            self.PainFinished = Time;
            PlaySound(self, ChVoice, "weapons/bounce.wav", 1, AttnNorm);
        }
    }

    internal static void PrimeMineFire(Ent self, Vector3 org)
    {
        PlaySound(self, ChWeaponSingle, "weapons/grenade.wav", 1, AttnBoss);
        Ent missile = SpawnEntity("prime_mine");
        missile.Solid = SolidBbox;
        missile.Flags = FlProjectile;
        missile.Owner = self;
        missile.Realowner = self;
        missile.Clipgroup = self.Clipgroup;
        SetMovetype(missile, MovetypeBounce);
        missile.Projectiledeathtype = DeathType.SkeletronPrime;
        missile.Dmg = 80;
        missile.Bouncefactor = 0.7f;
        missile.Bouncestop = 0.01f;
        missile.Gravity = 1;
        Vector3 dir = Normalize(Vec2(self.Owner.Enemy.Origin - org));
        missile.Velocity = dir * 200;
        missile.Velocity = missile.Velocity with { Z = 300 };
        missile.Angles = VecToAngles(missile.Velocity);
        missile.Avelocity = V(300, 300, 300);
        SetTouch(missile, PrimeMineTouch);
        missile.Nextthink = Time + 4;
        SetThink(missile, PrimeMineExplode);
        SetModel(missile, "progs/prime_mine.mdl");
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, org);
        Push(Lists.Projectiles, missile);
    }

    internal static void PrimeLaserFire(Ent self, Vector3 org)
    {
        Ent targ = self.Owner.Enemy;
        Vector3 targOrg = (targ.Absmin + targ.Absmax) * 0.5f;
        Vector3 enemyOrg = AiShotlead(org, targOrg, targ.Velocity, 600);
        Ent newmis = EnforcerScript.LaunchLaser(self, org, enemyOrg - org);
        newmis.Projectiledeathtype = DeathType.SkeletronPrime;
        PlaySound(self, ChWeaponSingle, "skeletron_prime/laser_fire.wav", 1, AttnNorm);
    }

    internal static void SkeletronPrimePartThink(Ent self)
    {
        self.Nextthink = Time;
        if (self.Owner.Health <= 0 || WasFreed(self.Owner))
        {
            SkeletronPrimeClearhitboxes(self);
            Delete(self);
            return;
        }
        switch (self.PrimeType)
        {
            case PrimeCannon:
            case PrimeSaw:
            case PrimeVice:
            case PrimeLaser:
            {
                if ((self.PrimeType == PrimeVice || self.PrimeType == PrimeSaw) && Time >= self.IdleFinished)
                {
                    self.IdleFinished = Time + 0.1f;
                    self.Frame = (self.Frame == 1) ? 0 : 1;
                }
                self.IdealAngle = Vector3.Zero;
                if (self.PrimeType == PrimeLaser)
                    self.IdealAngle.Y = 90 * self.Angle;
                Vector3 org = GetTagInfo(self, 0);
                if (self.Owner.Enemy && Time >= self.AttackFinished)
                {
                    if (self.PrimeType == PrimeCannon)
                    {
                        PrimeMineFire(self, org);
                        self.AttackFinished = Time + 1 + Random();
                    }
                    else if (self.PrimeType == PrimeLaser)
                    {
                        PrimeLaserFire(self, org);
                        self.AttackFinished = Time + 1.5f + (Random() * 1.5f);
                    }
                }
                foreach (Ent it in InRadius(org, 64))
                {
                    if (it == self)
                        continue;
                    if (it.MoveNomonsters != MoveNomonsters && it.MoveNomonsters != MoveWorldonly)
                        SkeletronPrimeWeaponTouch(self, it);
                }
                break;
            }
            case PrimeElbow:
            case PrimeForearm:
                if (Time >= self.AttackFinished)
                {
                    if (!self.Owner.Enemy || (self.PrimeArm == PrimeArmUpr || self.PrimeArm == PrimeArmUpl) || Time > self.Owner.AttackFinished || Random() < 0.4f)
                    {
                        self.AttackFinished = Time + 1;
                        self.IdealAngle = V(0, 45, -35);
                        if (self.PrimeType == PrimeForearm)
                            self.IdealAngle.X = -45 * self.Angle;
                        self.AttackState = 1;
                    }
                    else
                    {
                        self.AttackFinished = Time + 0.5f + Random();
                        self.IdealAngle = V(0, 90, 0);
                        self.AttackState = 0;
                    }
                }
                break;
        }
        Vector3 ideal = self.IdealAngle * self.Angle;
        if (self.PrimeArm == PrimeArmDownr || self.PrimeArm == PrimeArmDownl)
            ideal.Z *= -1;
        float aspeed = (self.AttackState != 0 ? 3 : 1);
        self.Angles = PumpkingScript.VecDrag(self.Angles, ideal, aspeed);
    }

    internal static void SkeletronPrimeSetmover(Ent self, float direction)
    {
        self.Angle = direction;
        self.Angles = SkeletronPrimeRandomangle(self);
        self.IdealAngle = self.Angles;
    }

    internal static void SkeletronPrimeHitboxProc(Ent self)
    {
        if (self.Owner.Health < 1 || !self.Owner || WasFreed(self.Owner))
        {
            Delete(self);
            return;
        }
        SetThink(self, SkeletronPrimeHitboxProc);
        self.Nextthink = Time;
        Vector3 org = GetTagInfo(self.Owner, 0);
        SetOrigin(self, org);
        self.Angles = self.Owner.Angles;
    }

    internal static void SkeletronPrimeSpawnhitbox(Ent self)
    {
        Ent ent = SpawnEntity();
        ent.Classname = "monster_hitbox";
        ent.Owner = self;
        ent.Realowner = self;
        ent.Clipgroup = self.Clipgroup;
        ent.Takedamage = DamageAim;
        ent.Solid = SolidBbox;
        SetSize(ent, V(-24, -24, 0), V(24, 24, 64));
        ent.Angles = self.Angles;
        SetOrigin(ent, self.Origin);
        SetThink(ent, SkeletronPrimeHitboxProc);
        ent.Nextthink = Time;
    }

    internal static Ent SkeletronPrimeSpawnpart(Ent self, Ent attach, string partmdl, Vector3 offset, float parm, float ptype, float moveangle)
    {
        Ent fist = SpawnEntity("skeletron_prime_part");
        fist.Solid = SolidNot;
        SetModel(fist, partmdl);
        SetSize(fist, V(-24, -24, -16), V(24, 24, 24));
        SetMovetype(fist, MovetypeNone);
        fist.Dphitcontentsmask = DpcontentsSolid | DpcontentsBody | DpcontentsCorpse;
        fist.Pos1 = offset;
        fist.Clipgroup = self.Clipgroup;
        fist.Projectiledeathtype = DeathType.SkeletronPrime;
        fist.Owner = self;
        fist.Realowner = self;
        SetThink(fist, SkeletronPrimePartThink);
        fist.Nextthink = Time;
        fist.Dmg = 40;
        fist.AttackFinished = Time + 1 + (2 * Random());
        fist.Cnt = 0;
        fist.Goalentity = attach;
        fist.PrimeArm = parm;
        fist.PrimeType = ptype;
        fist.Colormod = self.Colormod;
        SetAttachment(fist, attach, "");
        SetOrigin(fist, offset);
        SkeletronPrimeSetmover(fist, moveangle);
        switch (ptype)
        {
            case PrimeCannon:
            case PrimeSaw:
            case PrimeVice:
            case PrimeLaser:
                fist.Takedamage = DamageAim;
                fist.Health = 700;
                fist.MaxHealth = fist.Health;
                fist.ThPain = SkeletronPrimePain;
                fist.ThDie = SkeletronPrimeHandDie;
                SkeletronPrimeSpawnhitbox(fist);
                break;
        }
        Push(Lists.Primeparts, fist);
        return fist;
    }

    internal static void SkeletronPrimeSpawnparts(Ent self)
    {
        Ent part = World;
        part = SkeletronPrimeSpawnpart(self, self, "progs/skeletron_prime_elbowr.mdl", V(-20, -60, -16), PrimeArmUpr, PrimeElbow, 1);
        part = SkeletronPrimeSpawnpart(self, part, "progs/skeletron_prime_forearmr.mdl", V(0, -120, 0), PrimeArmUpr, PrimeForearm, 1);
        SkeletronPrimeSpawnpart(self, part, "progs/skeletron_prime_laser.mdl", V(0, -120, 0), PrimeArmUpr, PrimeLaser, 1);
        part = SkeletronPrimeSpawnpart(self, self, "progs/skeletron_prime_elbowr.mdl", V(-20, -60, -32), PrimeArmDownr, PrimeElbow, 1);
        part = SkeletronPrimeSpawnpart(self, part, "progs/skeletron_prime_forearmr.mdl", V(0, -120, 0), PrimeArmDownr, PrimeForearm, 1);
        SkeletronPrimeSpawnpart(self, part, "progs/skeletron_prime_saw.mdl", V(0, -120, 0), PrimeArmDownr, PrimeSaw, 1);
        part = SkeletronPrimeSpawnpart(self, self, "progs/skeletron_prime_elbowl.mdl", V(-20, 60, -16), PrimeArmUpl, PrimeElbow, -1);
        part = SkeletronPrimeSpawnpart(self, part, "progs/skeletron_prime_forearml.mdl", V(0, 120, 0), PrimeArmUpl, PrimeForearm, -1);
        SkeletronPrimeSpawnpart(self, part, "progs/skeletron_prime_cannon.mdl", V(0, 120, 0), PrimeArmUpl, PrimeCannon, -1);
        part = SkeletronPrimeSpawnpart(self, self, "progs/skeletron_prime_elbowl.mdl", V(-20, 60, -32), PrimeArmDownl, PrimeElbow, -1);
        part = SkeletronPrimeSpawnpart(self, part, "progs/skeletron_prime_forearml.mdl", V(0, 120, 0), PrimeArmDownl, PrimeForearm, -1);
        SkeletronPrimeSpawnpart(self, part, "progs/skeletron_prime_vice.mdl", V(0, 120, 0), PrimeArmDownl, PrimeVice, -1);
    }

    internal static void SpawnMonsterSkeletronPrime(Ent self) { MonsterStart(self, true, Monsters.SkeletronPrime); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (actor.Clipgroup is null)
            actor.Clipgroup = ClipgroupSkeletronPrime;
        actor.Health = 6000;
        actor.ThStand = SkeletronPrimeStand1;
        actor.ThWalk = SkeletronPrimeWalk1;
        actor.ThRun = SkeletronPrimeRun1;
        actor.ThPain = SkeletronPrimePain;
        actor.ThDie = SkeletronPrimeDie;
        actor.Checkattack = SkeletronPrimeCheckAttack;
        SkeletronPrimeSpawnparts(actor);
        SkeletronPrimeUpdateresist(actor, false);
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "skeletron_prime/sight.wav", 1, AttnBoss);
        return true;
    }
}
