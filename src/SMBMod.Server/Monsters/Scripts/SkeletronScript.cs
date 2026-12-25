#nullable disable warnings
// Converted from common/monsters/monster/skeletron.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class SkeletronScript
{
    internal const int AnimSkeletron = 0;
    internal const int AnimSkeletronSpin = 1;
    internal const int ClipgroupSkeletron = 24;

    internal static bool SkeletronCheckAttack(Ent self)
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
                SkeletronRun1(self);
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
                SkeletronRun1(self);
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
        float hands = 0;
        if (self[Slot.SkeletronHandr])
            hands += 1;
        if (self[Slot.SkeletronHandl])
            hands += 1;
        if (Skill >= 2 && hands < 2 && Time > self.Attack2Finished && Random() < chance)
        {
            self.Attack2Finished = Time + (Random() * ((hands == 0) ? 0.6f : 1.3f));
            SkeletronSkullAttack(self, self.Origin + V(0, 0, 16));
        }
        if (Time > self.SkeletronSpindelay && Random() < chance)
        {
            self.SkeletronSpindelay = Time + 20;
            if (Skill >= 2)
                self.AttackFinished = Time + 5;
            else
                self.AttackFinished = Time + 7;
            SkeletronUpdateresist(self, true);
            self.AttackState = AsStraight;
            SetTouch(self, SkeletronSpinTouch);
            PlaySound(self, ChVoice, "skeletron/sight.wav", 1, AttnBoss);
            SkeletronSpin1(self);
            return true;
        }
        if (self.EnemyRange == RangeMid)
        {
            if (self.AttackState != AsStraight)
            {
                self.AttackState = AsStraight;
                SkeletronRun1(self);
            }
        }
        else
        {
            if (VLen(targ.Origin - self.Origin) > 300)
            {
                if (self.AttackState != AsDodging)
                {
                    self.AttackState = AsDodging;
                    SkeletronSide1(self);
                }
            }
            else
            {
                if (self.AttackState != AsSliding)
                {
                    self.AttackState = AsSliding;
                    SkeletronSide1(self);
                }
            }
        }
        return false;
    }

    internal static void SkeletronSpinTouch(Ent self, Ent toucher)
    {
        if (self.Health <= 0 || self.Takedamage == 0)
            return;
        if (toucher.Takedamage != 0 && self.SkeletronDmgtime < Time)
        {
            float damage = (Time > self.AttackFinished) ? 20 : 40;
            float ldmg = damage + 10 * Random();
            TDamage(toucher, self, self, ldmg, DeathType.Skeletron);
            self.SkeletronDmgtime = Time + 0.5f;
        }
    }

    internal static void SkeletronStopSide(Ent self) { self.AttackState = AsStraight; SetThink(self, SkeletronRun1); }
    internal static void SkeletronStand6(Ent self) { SetAnim(self, AnimSkeletron, SkeletronStand1); AiStand(self); }
    internal static void SkeletronStand5(Ent self) { SetAnim(self, AnimSkeletron, SkeletronStand6); AiStand(self); }
    internal static void SkeletronStand4(Ent self) { SetAnim(self, AnimSkeletron, SkeletronStand5); AiStand(self); }
    internal static void SkeletronStand3(Ent self) { SetAnim(self, AnimSkeletron, SkeletronStand4); AiStand(self); }
    internal static void SkeletronStand2(Ent self) { SetAnim(self, AnimSkeletron, SkeletronStand3); AiStand(self); }
    internal static void SkeletronStand1(Ent self) { SetAnim(self, AnimSkeletron, SkeletronStand2); AiStand(self); }
    internal static void SkeletronWalk8(Ent self) { SetAnim(self, AnimSkeletron, SkeletronWalk1); AiWalk(self, 8); }
    internal static void SkeletronWalk7(Ent self) { SetAnim(self, AnimSkeletron, SkeletronWalk8); AiWalk(self, 8); }
    internal static void SkeletronWalk6(Ent self) { SetAnim(self, AnimSkeletron, SkeletronWalk7); AiWalk(self, 8); }
    internal static void SkeletronWalk5(Ent self) { SetAnim(self, AnimSkeletron, SkeletronWalk6); AiWalk(self, 8); }
    internal static void SkeletronWalk4(Ent self) { SetAnim(self, AnimSkeletron, SkeletronWalk5); AiWalk(self, 8); }
    internal static void SkeletronWalk3(Ent self) { SetAnim(self, AnimSkeletron, SkeletronWalk4); AiWalk(self, 8); }
    internal static void SkeletronWalk2(Ent self) { SetAnim(self, AnimSkeletron, SkeletronWalk3); AiWalk(self, 8); }
    internal static void SkeletronWalk1(Ent self) { SetAnim(self, AnimSkeletron, SkeletronWalk2); AiWalk(self, 8); }
    internal static void SkeletronSide8(Ent self) { SetAnim(self, AnimSkeletron, SkeletronRun1); AiRun(self, 12); SkeletronStopSide(self); }
    internal static void SkeletronSide7(Ent self) { SetAnim(self, AnimSkeletron, SkeletronSide8); AiRun(self, 12); }
    internal static void SkeletronSide6(Ent self) { SetAnim(self, AnimSkeletron, SkeletronSide7); AiRun(self, 12); }
    internal static void SkeletronSide5(Ent self) { SetAnim(self, AnimSkeletron, SkeletronSide6); AiRun(self, 12); }
    internal static void SkeletronSide4(Ent self) { SetAnim(self, AnimSkeletron, SkeletronSide5); AiRun(self, 12); }
    internal static void SkeletronSide3(Ent self) { SetAnim(self, AnimSkeletron, SkeletronSide4); AiRun(self, 12); }
    internal static void SkeletronSide2(Ent self) { SetAnim(self, AnimSkeletron, SkeletronSide3); AiRun(self, 12); }
    internal static void SkeletronSide1(Ent self) { SetAnim(self, AnimSkeletron, SkeletronSide2); AiRun(self, 12); }

    internal static void SkeletronCheckspin(Ent self)
    {
        if (Time >= self.AttackFinished)
        {
            SkeletronUpdateresist(self, false);
            SetTouch(self, null);
            SetAnim(self, AnimSkeletron, SkeletronRun1);
        }
    }

    internal static float SkelSpinspeed(Ent self)
    {
        return (Skill >= 2) ? 32 : 22;
    }

    internal static void SkeletronSpin8(Ent self)
    {
        SetAnimofs(self, AnimSkeletronSpin, 8, SkeletronSpin1);
        AiCharge(self, SkelSpinspeed(self));
        SkeletronCheckspin(self);
    }

    internal static void SkeletronSpin7(Ent self)
    {
        SetAnimofs(self, AnimSkeletronSpin, 7, SkeletronSpin8);
        AiCharge(self, SkelSpinspeed(self));
        SkeletronCheckspin(self);
    }

    internal static void SkeletronSpin6(Ent self)
    {
        SetAnimofs(self, AnimSkeletronSpin, 6, SkeletronSpin7);
        AiCharge(self, SkelSpinspeed(self));
        SkeletronCheckspin(self);
    }

    internal static void SkeletronSpin5(Ent self)
    {
        SetAnimofs(self, AnimSkeletronSpin, 5, SkeletronSpin6);
        AiCharge(self, SkelSpinspeed(self));
        SkeletronCheckspin(self);
    }

    internal static void SkeletronSpin4(Ent self)
    {
        SetAnimofs(self, AnimSkeletronSpin, 4, SkeletronSpin5);
        AiCharge(self, SkelSpinspeed(self));
        SkeletronCheckspin(self);
    }

    internal static void SkeletronSpin3(Ent self)
    {
        SetAnimofs(self, AnimSkeletronSpin, 3, SkeletronSpin4);
        AiCharge(self, SkelSpinspeed(self));
        SkeletronCheckspin(self);
    }

    internal static void SkeletronSpin2(Ent self)
    {
        SetAnimofs(self, AnimSkeletronSpin, 2, SkeletronSpin3);
        AiCharge(self, SkelSpinspeed(self));
        SkeletronCheckspin(self);
    }

    internal static void SkeletronSpin1(Ent self)
    {
        SetAnimofs(self, AnimSkeletronSpin, 1, SkeletronSpin2);
        AiCharge(self, SkelSpinspeed(self));
        SkeletronCheckspin(self);
    }

    internal static void SkeletronRun6(Ent self) { SetAnim(self, AnimSkeletron, SkeletronRun1); AiRun(self, 12); }
    internal static void SkeletronRun5(Ent self) { SetAnim(self, AnimSkeletron, SkeletronRun6); AiRun(self, 12); }
    internal static void SkeletronRun4(Ent self) { SetAnim(self, AnimSkeletron, SkeletronRun5); AiRun(self, 12); }
    internal static void SkeletronRun3(Ent self) { SetAnim(self, AnimSkeletron, SkeletronRun4); AiRun(self, 12); }
    internal static void SkeletronRun2(Ent self) { SetAnim(self, AnimSkeletron, SkeletronRun3); AiRun(self, 12); }
    internal static void SkeletronRun1(Ent self) { SetAnim(self, AnimSkeletron, SkeletronRun2); AiRun(self, 12); }

    internal static void SkeletronPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (Time < self.PainFinished)
            return;
        self.PainFinished = Time + 0.1f;
        SpamSound(self, ChVoice, "skeletron/pain", 1, AttnBoss);
    }

    internal static void SkeletronUpdateresist(Ent self, bool spinning)
    {
        float resistAmount = 0;
        if (!spinning && Skill >= 2)
        {
            if (self[Slot.SkeletronHandr])
                resistAmount += 0.33f;
            if (self[Slot.SkeletronHandl])
                resistAmount += 0.33f;
        }
        self.ResistNails = resistAmount;
        self.ResistShells = self.ResistNails;
        self.ResistCells = resistAmount;
        self.ResistRockets = self.ResistCells;
    }

    internal static void SkeletronClearhitboxes(Ent self)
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

    internal static void SkeletronCleararm(Ent self, bool right)
    {
        if (right)
        {
            if (self[Slot.SkeletronElbowr])
                Delete(self[Slot.SkeletronElbowr]);
            if (self[Slot.SkeletronForearmr])
                Delete(self[Slot.SkeletronForearmr]);
            if (self[Slot.SkeletronHandr])
                Delete(self[Slot.SkeletronHandr]);
        }
        else
        {
            if (self[Slot.SkeletronElbowl])
                Delete(self[Slot.SkeletronElbowl]);
            if (self[Slot.SkeletronForearml])
                Delete(self[Slot.SkeletronForearml]);
            if (self[Slot.SkeletronHandl])
                Delete(self[Slot.SkeletronHandl]);
        }
        SkeletronUpdateresist(self, (Time < self.AttackFinished));
    }

    internal static void SkeletronGib(Ent self)
    {
        PlaySound(self, ChVoice, "skeletron/death.wav", 1, AttnBoss);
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

    internal static void SkeletronDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        self.Enemy = inflictor;
        SkeletronCleararm(self, true);
        SkeletronCleararm(self, false);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                SkeletronGib(self);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        SkeletronGib(self);
        Delete(self);
    }

    internal static Vector3 SkeletronRandomangle(Ent self)
    {
        Vector3 ang = Vector3.Zero;
        ang.Y = Crandom() * 70;
        ang.Z = Crandom() * 70;
        return ang;
    }

    internal static void SkeletronHandDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        PlaySound(self, ChVoice, "skeletron/death.wav", 1, AttnBoss);
        SpawnTouchblood(self, 60, inflictor);
        if (self.Model == "progs/skeletron_handr.mdl")
            SkeletronCleararm(self.Owner, true);
        else
            SkeletronCleararm(self.Owner, false);
    }

    internal static void SkeletronHandTouch(Ent self, Ent toucher)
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
        TDamage(toucher, own, own, damage, DeathType.Skeletron);
    }

    internal static void SkeletronSkullTouch(Ent self, Ent toucher)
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
            float damage = self.Dmg != 0 ? self.Dmg : 40;
            TDamage(toucher, self, self.Owner, damage, DeathType.Skeletron);
        }
        TeExplosion2(Findbetterlocation(self.Origin, 8), 240, 5);
        Delete(self);
    }

    internal static void SkeletronSkullThink(Ent self)
    {
        if (Time > self.Count)
        {
            Delete(self);
            return;
        }
        self.Nextthink = Time;
        float velmax = 1200;
        float vel = VLen(self.Velocity);
        if (vel == 0)
            vel = 1;
        Ent targ = self.Owner.Enemy;
        if (targ && Time < self.Cnt)
        {
            Vector3 newdir = AiSteerto(self, CenterOrViewOfs(targ), 0.2f);
            self.Velocity = newdir * vel;
        }
        AiAccelerate(self, FrameTime, Normalize(self.Velocity), vel, velmax, 0.25f);
        if (VLen(self.Velocity) > 0)
            self.Angles = VecToAngles(self.Velocity);
    }

    internal static void SkeletronSkullAttack(Ent self, Vector3 org)
    {
        Ent missile = SpawnEntity("cursed_skull");
        missile.Solid = SolidBbox;
        missile.Flags = FlProjectile;
        missile.Owner = self;
        missile.Realowner = self;
        missile.Clipgroup = self.Clipgroup;
        SetMovetype(missile, MovetypeFlymissile);
        missile.Projectiledeathtype = DeathType.Skeletron;
        missile.Dmg = 50;
        Vector3 dir = Normalize(self.Enemy.Origin - self.Origin);
        missile.Velocity = dir * 100;
        missile.Angles = VecToAngles(missile.Velocity);
        SetTouch(missile, SkeletronSkullTouch);
        missile.Cnt = Time + 1.25f;
        missile.Count = Time + 8;
        missile.Nextthink = Time;
        SetThink(missile, SkeletronSkullThink);
        SetModel(missile, "progs/cursed_skull.mdl");
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, org);
        Push(Lists.Projectiles, missile);
    }

    internal static void SkeletronPartThink(Ent self)
    {
        self.Nextthink = Time;
        if (self.Owner.Health <= 0 || WasFreed(self.Owner))
        {
            Delete(self);
            return;
        }
        if (self.Model == "progs/skeletron_handr.mdl" || self.Model == "progs/skeletron_handl.mdl")
        {
            Vector3 org = GetTagInfo(self, 0);
            foreach (Ent it in InRadius(org, 64))
            {
                if (it == self)
                    continue;
                if (it.MoveNomonsters != MoveNomonsters && it.MoveNomonsters != MoveWorldonly)
                    SkeletronHandTouch(self, it);
            }
        }
        else if (self.Count != 0)
        {
            Vector3 ideal = self.IdealAngle;
            ideal *= self.Angle;
            float aspeed = (self.AttackState != 0 ? 3 : 1);
            self.Angles = PumpkingScript.VecDrag(self.Angles, ideal, aspeed);
            if (Time >= self.AttackFinished)
            {
                if (!self.Owner.Enemy || Time < self.Owner.AttackFinished || Random() < 0.4f)
                {
                    self.AttackFinished = Time + 1;
                    self.IdealAngle = V(0, 0, -45);
                    self.AttackState = 1;
                }
                else
                {
                    self.AttackFinished = Time + 0.5f + Random();
                    self.IdealAngle = V(0, 90, 0);
                    self.AttackState = 0;
                }
            }
        }
    }

    internal static void SkeletronPartDelete(Ent self)
    {
        SkeletronClearhitboxes(self);
        if (self.Owner)
            self.Owner[self.SkeletronField] = World;
        Delete(self);
    }

    internal static void SkeletronSetmover(Ent self, float direction)
    {
        self.Angle = direction;
        self.Count = 1;
        self.Angles = SkeletronRandomangle(self);
        self.IdealAngle = self.Angles;
    }

    internal static void SkeletronHitboxProc(Ent self)
    {
        if (self.Owner.Health < 1 || !self.Owner || WasFreed(self.Owner))
        {
            Delete(self);
            return;
        }
        SetThink(self, SkeletronHitboxProc);
        self.Nextthink = Time;
        Vector3 org = GetTagInfo(self.Owner, 0);
        SetOrigin(self, org);
        self.Angles = self.Owner.Angles;
    }

    internal static void SkeletronSpawnhitbox(Ent self)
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
        SetThink(ent, SkeletronHitboxProc);
        ent.Nextthink = Time;
    }

    internal static Ent SkeletronSpawnpart(Ent self, Ent attach, string partmdl, Vector3 offset, EntitySlot fld, bool isarm, float moveangle)
    {
        Ent fist = SpawnEntity("skeletron_part");
        fist.Solid = SolidNot;
        SetModel(fist, partmdl);
        SetSize(fist, V(-24, -24, -16), V(24, 24, 24));
        SetMovetype(fist, MovetypeNone);
        fist.Dphitcontentsmask = DpcontentsSolid | DpcontentsBody | DpcontentsCorpse;
        fist.Pos1 = offset;
        fist.Clipgroup = self.Clipgroup;
        fist.Projectiledeathtype = DeathType.Skeletron;
        fist.Owner = self;
        fist.Realowner = self;
        SetThink(fist, SkeletronPartThink);
        fist.Nextthink = Time;
        fist.Dmg = 40;
        fist.SkeletronField = fld;
        fist.AttackFinished = Time + 1 + (2 * Random());
        fist.Cnt = 0;
        fist.Dtor = SkeletronPartDelete;
        fist.Goalentity = attach;
        fist.Colormod = self.Colormod;
        SetAttachment(fist, attach, "");
        SetOrigin(fist, offset);
        if (isarm)
            SkeletronSetmover(fist, moveangle);
        else
        {
            fist.Takedamage = DamageAim;
            fist.Health = 500;
            fist.MaxHealth = fist.Health;
            fist.ThPain = SkeletronPain;
            fist.ThDie = SkeletronHandDie;
            SkeletronSpawnhitbox(fist);
        }
        self[fld] = fist;
        return fist;
    }

    internal static void SkeletronSpawnparts(Ent self)
    {
        Ent part = World;
        part = SkeletronSpawnpart(self, self, "progs/skeletron_elbowr.mdl", V(20, -60, -16), Slot.SkeletronElbowr, true, 1);
        part = SkeletronSpawnpart(self, part, "progs/skeletron_forearmr.mdl", V(0, -120, 0), Slot.SkeletronForearmr, true, 1);
        SkeletronSpawnpart(self, part, "progs/skeletron_handr.mdl", V(0, -120, 0), Slot.SkeletronHandr, false, 0);
        part = SkeletronSpawnpart(self, self, "progs/skeletron_elbowl.mdl", V(20, 60, -16), Slot.SkeletronElbowl, true, -1);
        part = SkeletronSpawnpart(self, part, "progs/skeletron_forearml.mdl", V(0, 120, 0), Slot.SkeletronForearml, true, -1);
        SkeletronSpawnpart(self, part, "progs/skeletron_handl.mdl", V(0, 120, 0), Slot.SkeletronHandl, false, 0);
    }

    internal static void SpawnMonsterSkeletron(Ent self) { MonsterStart(self, true, Monsters.Skeletron); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (actor.Clipgroup is null)
            actor.Clipgroup = ClipgroupSkeletron;
        actor.Health = 5000;
        actor.ThStand = SkeletronStand1;
        actor.ThWalk = SkeletronWalk1;
        actor.ThRun = SkeletronRun1;
        actor.ThPain = SkeletronPain;
        actor.ThDie = SkeletronDie;
        actor.Checkattack = SkeletronCheckAttack;
        SkeletronSpawnparts(actor);
        SkeletronUpdateresist(actor, false);
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "skeletron/sight.wav", 1, AttnBoss);
        return true;
    }
}
