#nullable disable warnings
// Converted from common/monsters/monster/pumpking.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class PumpkingScript
{
    internal const int AnimPumpking = 0;

    internal static bool PumpkingCheckAttack(Ent self)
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
                PumpkingRun1(self);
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
                PumpkingRun1(self);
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
        if (Time > self.Attack2Finished && Random() < chance)
        {
            self.Attack2Finished = Time + 3 + (Random() * 3);
            PumpkingAttack(self);
        }
        if (self.EnemyRange == RangeMid)
        {
            if (self.AttackState != AsStraight)
            {
                self.AttackState = AsStraight;
                PumpkingRun1(self);
            }
        }
        else
        {
            if (VLen(targ.Origin - self.Origin) > 300)
            {
                if (self.AttackState != AsDodging)
                {
                    self.AttackState = AsDodging;
                    PumpkingSide1(self);
                }
            }
            else
            {
                if (self.AttackState != AsSliding)
                {
                    self.AttackState = AsSliding;
                    PumpkingSide1(self);
                }
            }
        }
        return false;
    }

    internal static void PumpkinExplode(Ent self)
    {
        float damg = self.Dmg != 0 ? self.Dmg : 40;
        TRadiusDamage(self, self.Owner, damg, self.Projectiledeathtype, World);
        SendEffect(QuakeEffectId.Explosion, self.Origin, Vector3.Zero, 1);
        BecomeExplosion(self);
    }

    internal static void PumpkinTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (toucher.Takedamage == DamageAim)
        {
            PumpkinExplode(self);
            return;
        }
        PlaySound(self, ChVoice, "blob/land1.wav", 1, AttnNorm);
        if (self.Velocity == Vector3.Zero)
            self.Avelocity = Vector3.Zero;
    }

    internal static void PumpkingAttack(Ent self)
    {
        PlaySound(self, ChWeaponSingle, "weapons/grenade.wav", 1, AttnNorm);
        Ent missile = SpawnEntity();
        missile.Flags = FlProjectile;
        missile.Owner = self;
        SetMovetype(missile, MovetypeBounce);
        missile.Solid = SolidBbox;
        missile.Projectiledeathtype = DeathType.Pumpking;
        missile.Clipgroup = self.Clipgroup;
        missile.Classname = "pumpkin_grenade";
        missile.Dmg = 50;
        missile.Noise = "weapons/grape_impact.wav";
        Vector3 dir = Normalize(self.Enemy.Origin - self.Origin);
        missile.Velocity = dir * 600;
        missile.Velocity = missile.Velocity with { Z = 200 };
        missile.Avelocity = V(300, 300, 300);
        missile.Angles = VecToAngles(missile.Velocity);
        SetTouch(missile, PumpkinTouch);
        missile.Nextthink = Time + 2.5f;
        SetThink(missile, PumpkinExplode);
        SetModel(missile, "progs/pumpking_pumpkin.mdl");
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, self.Origin + V(0, 0, 70));
        Push(Lists.Projectiles, missile);
    }

    internal static void PumpkingIdlesound(Ent self)
    {
        if (Time > self.PumpkingIdleTimer && Random() < 0.2f)
        {
            self.PumpkingIdleTimer = Time + 3 + (Random() * 10);
            float r = Random();
            if (r < 0.33f)
                PlaySound(self, ChVoice, "pumpking/laugh1.wav", 1, AttnBoss);
            else if (r < 0.66f)
                PlaySound(self, ChVoice, "pumpking/laugh2.wav", 1, AttnBoss);
            else
                PlaySound(self, ChVoice, "pumpking/laugh3.wav", 1, AttnBoss);
        }
    }

    internal static void PumpkingStopSide(Ent self) { self.AttackState = AsStraight; SetThink(self, PumpkingRun1); }
    internal static void PumpkingStand1(Ent self) { SetAnim(self, AnimPumpking, PumpkingStand1); AiStand(self); PumpkingIdlesound(self); }
    internal static void PumpkingWalk1(Ent self) { SetAnim(self, AnimPumpking, PumpkingWalk1); AiWalk(self, 8); PumpkingIdlesound(self); }
    internal static void PumpkingSide8(Ent self) { SetAnim(self, AnimPumpking, PumpkingRun1); AiRun(self, 12); PumpkingStopSide(self); }
    internal static void PumpkingSide7(Ent self) { SetAnim(self, AnimPumpking, PumpkingSide8); AiRun(self, 12); }
    internal static void PumpkingSide6(Ent self) { SetAnim(self, AnimPumpking, PumpkingSide7); AiRun(self, 12); }
    internal static void PumpkingSide5(Ent self) { SetAnim(self, AnimPumpking, PumpkingSide6); AiRun(self, 12); }
    internal static void PumpkingSide4(Ent self) { SetAnim(self, AnimPumpking, PumpkingSide5); AiRun(self, 12); }
    internal static void PumpkingSide3(Ent self) { SetAnim(self, AnimPumpking, PumpkingSide4); AiRun(self, 12); }
    internal static void PumpkingSide2(Ent self) { SetAnim(self, AnimPumpking, PumpkingSide3); AiRun(self, 12); }
    internal static void PumpkingSide1(Ent self) { SetAnim(self, AnimPumpking, PumpkingSide2); AiRun(self, 12); PumpkingIdlesound(self); }
    internal static void PumpkingRun1(Ent self) { SetAnim(self, AnimPumpking, PumpkingRun1); AiRun(self, 12); PumpkingIdlesound(self); }

    internal static void PumpkingPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (Time < self.PainFinished)
            return;
        self.PainFinished = Time + 0.1f;
        SpamSound(self, ChVoice, "pumpking/pain", 1, AttnBoss);
    }

    internal static void PumpkingClearparts(Ent self)
    {
        if (self[Slot.PumpkingVinel1])
            Delete(self[Slot.PumpkingVinel1]);
        if (self[Slot.PumpkingVinel2])
            Delete(self[Slot.PumpkingVinel2]);
        if (self[Slot.PumpkingViner1])
            Delete(self[Slot.PumpkingViner1]);
        if (self[Slot.PumpkingViner2])
            Delete(self[Slot.PumpkingViner2]);
        if (self[Slot.PumpkingSwordl])
            Delete(self[Slot.PumpkingSwordl]);
        if (self[Slot.PumpkingSwordr])
            Delete(self[Slot.PumpkingSwordr]);
        if (self[Slot.PumpkingHead])
            Delete(self[Slot.PumpkingHead]);
    }

    internal static void PumpkingGib(Ent self)
    {
        PlaySound(self, ChVoice, "pumpking/death.wav", 1, AttnBoss);
        SpawnTouchblood(self, 60, self.Enemy);
        ThrowGib(self, self, "progs/gib1.mdl", -100);
        ThrowGib(self, self, "progs/gib2.mdl", -100);
        ThrowGib(self, self, "progs/gib3.mdl", -100);
        ThrowGib(self, self, "progs/gib1.mdl", -100);
        ThrowGib(self, self, "progs/gib2.mdl", -100);
        ThrowGib(self, self, "progs/gib3.mdl", -100);
        ThrowGib(self, self, "progs/gib1.mdl", -100);
        ThrowGib(self, self, "progs/gib2.mdl", -100);
        ThrowGib(self, self, "progs/gib3.mdl", -100);
    }

    internal static void PumpkingDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        self.Enemy = inflictor;
        PumpkingClearparts(self);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PumpkingGib(self);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PumpkingGib(self);
        Delete(self);
    }

    internal static Vector3 VecDrag(Vector3 v1, Vector3 v2, float increment)
    {
        if (v1.X < v2.X)
            v1.X += increment;
        if (v1.Y < v2.Y)
            v1.Y += increment;
        if (v1.Z < v2.Z)
            v1.Z += increment;
        if (v1.X > v2.X)
            v1.X -= increment;
        if (v1.Y > v2.Y)
            v1.Y -= increment;
        if (v1.Z > v2.Z)
            v1.Z -= increment;
        return v1;
    }

    internal static Vector3 PumpkingRandomangle(Ent self)
    {
        Vector3 ang = Vector3.Zero;
        ang.Y = Crandom() * 70;
        ang.Z = Crandom() * 70;
        return ang;
    }

    internal static void PumpkingSwordTouch(Ent self, Ent toucher)
    {
        Ent own = self.Realowner;
        if ((toucher.Flags & FlProjectile) != 0)
            return;
        if (Time < toucher.HurtAntispam)
            return;
        if (toucher.Takedamage == 0 || !DamageValidTarget(toucher, own))
            return;
        if (toucher == self.Owner || toucher.Owner == own)
            return;
        toucher.HurtAntispam = Time + 0.2f;
        float damage = self.Dmg != 0 ? self.Dmg : 40;
        TDamage(toucher, own, own, damage, DeathType.Pumpking);
    }

    internal static void PumpkingBladeTouch(Ent self, Ent toucher)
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
        if (!(toucher && toucher.Solid != SolidBsp))
        {
            Particle(Findbetterlocation(self.Origin, 8), Vector3.Zero, 30, 128);
            Delete(self);
            return;
        }
    }

    internal static void PumpkingBladeThink(Ent self)
    {
        if (Time > self.Count)
        {
            Delete(self);
            return;
        }
        self.Nextthink = Time;
        float velmax = 2000;
        float vel = VLen(self.Velocity);
        if (vel == 0)
            vel = 1;
        self.Avelocity = self.Avelocity with { X = -480 * (vel / Bound(100, velmax, 1000)) };
        if (vel < velmax)
        {
            float wishspeed = velmax;
            Vector3 wishdir = self.Movedir;
            float currentspeed = Dot(self.Velocity, wishdir);
            float addspeed = wishspeed - currentspeed;
            if (addspeed > 0)
            {
                float accelspeed = 1 * FrameTime * wishspeed;
                if (accelspeed > addspeed)
                    accelspeed = addspeed;
                self.Velocity += accelspeed * wishdir;
            }
        }
        if (Time <= self.PumpkingBladeDmgtime)
            return;
        foreach (Ent it in InRadius(self.Origin, self.Cnt))
        {
            if (!(it.Takedamage != 0 && it != self.Owner))
                continue;
            if (SameClipgroup(it, self))
                continue;
            float damg = (self.Dmg != 0 ? self.Dmg : 30);
            if ((it.Monsterdef.Spawnflags & MonsterBit.Undead) != 0)
                damg = 120;
            SpawnTouchblood(self, damg, it);
            TDamage(it, self, self.Owner, damg, self.Projectiledeathtype);
            self.PumpkingBladeDmgtime = Time + 0.2f;
        }
    }

    internal static void PumpkingBladeAttack(Ent self, Vector3 org)
    {
        Ent missile = SpawnEntity("pumpking_blade");
        missile.Flags = FlProjectile;
        missile.Owner = self;
        missile.Realowner = self;
        missile.Clipgroup = self.Clipgroup;
        SetMovetype(missile, MovetypeFlymissile);
        missile.Solid = SolidTrigger;
        missile.Dphitcontentsmask = DpcontentsSolid;
        missile.Projectiledeathtype = DeathType.Pumpking;
        missile.Cnt = 64;
        missile.Dmg = 50;
        missile.Bouncefactor = 1;
        missile.Bouncestop = 0.1f;
        Vector3 dir = Normalize(self.Enemy.Origin - self.Origin);
        missile.Movedir = dir;
        missile.Velocity = missile.Movedir * 50;
        missile.Angles = VecToAngles(missile.Velocity);
        SetTouch(missile, PumpkingBladeTouch);
        missile.Count = Time + 8;
        missile.Nextthink = Time;
        SetThink(missile, PumpkingBladeThink);
        SetModel(missile, "progs/pumpking_blade.mdl");
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, org);
        Push(Lists.Projectiles, missile);
    }

    internal static void PumpkingPartThink(Ent self)
    {
        self.Nextthink = Time;
        if (self.Owner.Health <= 0 || WasFreed(self.Owner))
        {
            Delete(self);
            return;
        }
        if (self.Model == "progs/pumpking_head.mdl")
        {
            if (Time < self.Delay)
                return;
            self.Delay = Time + 0.1f;
            if (Time >= self.AttackFinished)
            {
                self.Cnt = ((Random() > 0.5f) ? -4 : 4);
                self.AttackFinished = Time + 5 + (Random() * 5);
            }
            else if (self.Cnt < 0)
            {
                self.Cnt += 1;
                self.Angles = self.Angles with { Y = AngleMods(self.Angles.Y - 30) };
            }
            else if (self.Cnt > 0)
            {
                self.Cnt -= 1;
                self.Angles = self.Angles with { Y = AngleMods(self.Angles.Y + 30) };
            }
        }
        else if (self.Model == "progs/pumpking_sword.mdl")
        {
            Vector3 org = GetTagInfo(self, 0);
            if (self.Owner.Enemy && Time > self.AttackFinished)
            {
                self.AttackFinished = Time + 3 + (Random() * 3);
                PumpkingBladeAttack(self.Owner, org);
            }
            foreach (Ent it in InRadius(org, 64))
            {
                if (it == self)
                    continue;
                if (it.MoveNomonsters != MoveNomonsters && it.MoveNomonsters != MoveWorldonly)
                    PumpkingSwordTouch(self, it);
            }
        }
        else if (self.Count != 0)
        {
            Vector3 ideal = self.IdealAngle;
            ideal *= self.Angle;
            float aspeed = (self.AttackState != 0 ? 3 : 1);
            self.Angles = VecDrag(self.Angles, ideal, aspeed);
            if (Time >= self.AttackFinished)
            {
                if (Random() < 0.3f)
                {
                    self.AttackFinished = Time + 1;
                    self.IdealAngle = V(0, 90, 0);
                    self.AttackState = 1;
                }
                else
                {
                    self.AttackFinished = Time + 0.5f + Random();
                    self.IdealAngle = PumpkingRandomangle(self);
                    self.AttackState = 0;
                }
            }
        }
    }

    internal static void PumpkingPartDelete(Ent self)
    {
        if (self.Owner)
            self.Owner[self.PumpkingField] = World;
        Delete(self);
    }

    internal static void PumpkingSetmover(Ent self, float direction)
    {
        self.Angle = direction;
        self.Count = 1;
        self.Angles = PumpkingRandomangle(self);
        self.IdealAngle = self.Angles;
    }

    internal static Ent PumpkingSpawnpart(Ent self, Ent attach, string partmdl, Vector3 offset, EntitySlot fld, bool domove, float moveangle)
    {
        Ent fist = SpawnEntity("pumpking_part");
        fist.Solid = SolidBbox;
        SetModel(fist, partmdl);
        SetSize(fist, V(-24, -24, -16), V(24, 24, 24));
        SetMovetype(fist, MovetypeNone);
        fist.Dphitcontentsmask = DpcontentsSolid | DpcontentsBody | DpcontentsCorpse;
        fist.Pos1 = offset;
        fist.Clipgroup = self.Clipgroup;
        fist.Projectiledeathtype = DeathType.Pumpking;
        fist.Owner = self;
        fist.Realowner = self;
        SetThink(fist, PumpkingPartThink);
        fist.Nextthink = Time;
        fist.Dmg = 40;
        fist.PumpkingField = fld;
        fist.AttackFinished = Time + 1 + (2 * Random());
        fist.Cnt = 0;
        fist.Dtor = PumpkingPartDelete;
        fist.Goalentity = attach;
        SetAttachment(fist, attach, "");
        SetOrigin(fist, offset);
        if (domove)
            PumpkingSetmover(fist, moveangle);
        self[fld] = fist;
        return fist;
    }

    internal static void PumpkingSpawnparts(Ent self)
    {
        Ent part = World;
        part = PumpkingSpawnpart(self, self, "progs/pumpking_vinel.mdl", V(20, -60, 80), Slot.PumpkingVinel1, true, 1);
        part = PumpkingSpawnpart(self, part, "progs/pumpking_vinel.mdl", V(0, -120, 0), Slot.PumpkingVinel2, true, 1);
        PumpkingSpawnpart(self, part, "progs/pumpking_sword.mdl", V(0, -120, 0), Slot.PumpkingSwordl, false, 0);
        part = PumpkingSpawnpart(self, self, "progs/pumpking_viner.mdl", V(20, 60, 80), Slot.PumpkingViner1, true, -1);
        part = PumpkingSpawnpart(self, part, "progs/pumpking_viner.mdl", V(0, 120, 0), Slot.PumpkingViner2, true, -1);
        PumpkingSpawnpart(self, part, "progs/pumpking_sword.mdl", V(0, 120, 0), Slot.PumpkingSwordr, false, 0);
        PumpkingSpawnpart(self, self, "progs/pumpking_head.mdl", V(20, 0, 112), Slot.PumpkingHead, false, 0);
    }

    internal static void SpawnMonsterPumpking(Ent self) { MonsterStart(self, true, Monsters.Pumpking); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 4000;
        actor.ThStand = PumpkingStand1;
        actor.ThWalk = PumpkingWalk1;
        actor.ThRun = PumpkingRun1;
        actor.ThPain = PumpkingPain;
        actor.ThDie = PumpkingDie;
        actor.Checkattack = PumpkingCheckAttack;
        PumpkingSpawnparts(actor);
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        if (Time <= actor.PumpkingIdleTimer)
            return true;
        float r = Random();
        if (r < 0.33f)
            PlaySound(actor, ChVoice, "pumpking/laugh1.wav", 1, AttnBoss);
        else if (r < 0.66f)
            PlaySound(actor, ChVoice, "pumpking/laugh2.wav", 1, AttnBoss);
        else
            PlaySound(actor, ChVoice, "pumpking/laugh3.wav", 1, AttnBoss);
        actor.PumpkingIdleTimer = Time + 10;
        return true;
    }
}
