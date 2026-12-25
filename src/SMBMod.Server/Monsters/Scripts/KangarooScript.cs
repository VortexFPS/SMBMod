#nullable disable warnings
// Converted from common/monsters/monster/kangaroo.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class KangarooScript
{
    internal static float MoveToAngle(float sAngle, float eAngle, float rate)
    {
        float result = 0;
        if (sAngle > eAngle && sAngle - eAngle > 180)
            eAngle += 360;
        else if (eAngle > sAngle && eAngle - sAngle > 180)
            sAngle += 360;
        if (sAngle > eAngle)
        {
            result = sAngle - rate * FrameTime;
            if (result < eAngle)
                result = eAngle;
        }
        else
        {
            result = sAngle + rate * FrameTime;
            if (result > eAngle)
                result = eAngle;
        }
        if (result >= 360)
            result -= 360;
        if (result < 0)
            result += 360;
        return result;
    }

    internal static void RooStand5(Ent self) { SetAnim(self, 5, RooStand1); }
    internal static void RooStand4(Ent self) { SetAnim(self, 4, RooStand5); }
    internal static void RooStand3(Ent self) { SetAnim(self, 3, RooStand4); }
    internal static void RooStand2(Ent self) { SetAnim(self, 2, RooStand3); }
    internal static void RooStand1(Ent self) { SetAnim(self, 1, RooStand2); RooStand(self); }
    internal static void RooHurt5(Ent self) { SetAnim(self, 1, RooRun1); }
    internal static void RooHurt4(Ent self) { SetAnim(self, 1, RooHurt5); }
    internal static void RooHurt3(Ent self) { SetAnim(self, 1, RooHurt4); }
    internal static void RooHurt2(Ent self) { SetAnim(self, 1, RooHurt3); }
    internal static void RooHurt1(Ent self) { SetAnim(self, 1, RooHurt2); }

    internal static void RooRun10(Ent self)
    {
        SetAnim(self, 14, RooRun1);
        RooRun(self, 16);
        if (VLen(self.Enemy.Origin - self.Origin) < 128)
            self.Angles = self.Angles with { Y = MoveToAngle(self.Angles.Y, self.Angles.Y + (((Random() < 0.5f) ? 1 : 0) * 2 - 1) * 40, 1000) };
        else
            self.Angles = self.Angles with { Y = MoveToAngle(self.Angles.Y, self.Angles.Y + Random() * 40 - 20, 1000) };
    }

    internal static void RooRun9(Ent self) { SetAnim(self, 13, RooRun10); RooRun(self, 18); }
    internal static void RooRun8(Ent self) { SetAnim(self, 12, RooRun9); RooRun(self, 22); }
    internal static void RooRun7(Ent self) { SetAnim(self, 12, RooRun8); RooRun(self, 26); }
    internal static void RooRun6(Ent self) { SetAnim(self, 11, RooRun7); RooRun(self, 26); }
    internal static void RooRun5(Ent self) { SetAnim(self, 10, RooRun6); RooRun(self, 24); }
    internal static void RooRun4(Ent self) { SetAnim(self, 9, RooRun5); RooRun(self, 20); }
    internal static void RooRun3(Ent self) { SetAnim(self, 8, RooRun4); RooRun(self, 18); }
    internal static void RooRun2(Ent self) { SetAnim(self, 7, RooRun3); RooRun(self, 16); }
    internal static void RooRun1(Ent self) { SetAnim(self, 6, RooRun2); RooRun(self, 12); }
    internal static void RooStand(Ent self) { FindTarget(self); }

    internal static void RooPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (Time < self.PainFinished)
            return;
        SpawnBlood(self.Origin, V(0, 0, -5), 100, self);
        if (Random() > 0.6f)
            return;
        self.PainFinished = Time + 0.5f;
        RooHurt1(self);
    }

    internal static void RooRun(Ent self, float dist)
    {
        if (self.Enemy)
            AiRun(self, dist);
        else
            AiWalk(self, dist);
        self.Nextthink = Time + 0.05f;
    }

    internal static void RooGib(Ent self, Ent inflictor)
    {
        PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
        ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
        ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
        ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
        ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
        ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
        ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
    }

    internal static void RooDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                RooGib(self, inflictor);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        RooGib(self, inflictor);
        Delete(self);
    }

    internal static void RooTouch(Ent self, Ent toucher)
    {
        if (self.Health <= 0 || (self.Takedamage == 0))
            return;
        if (!DamageValidTarget(toucher, self))
            return;
        if (toucher.Takedamage != 0 && self.AttackFinished < Time && toucher.PainFinished < Time)
        {
            float ldmg = 40 + 10 * Random();
            TDamage(toucher, self, self, ldmg, DeathType.Kangaroo);
            self.AttackFinished = Time + 1;
        }
    }

    internal static void SpawnMonsterKangaroo(Ent self) { MonsterStart(self, true, Monsters.Kangaroo); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 120;
        actor.ThStand = RooStand1;
        actor.ThWalk = RooStand1;
        actor.ThRun = RooRun1;
        actor.ThDie = RooDie;
        actor.ThPain = RooPain;
        actor.Scale = 2;
        SetTouch(actor, RooTouch);
        return true;
    }

    internal static void WepBoomerangShot4(Ent self) { WepSetAnim(self, 4, WReady); }
    internal static void WepBoomerangShot3(Ent self) { WepSetAnim(self, 3, WepBoomerangShot4); }
    internal static void WepBoomerangShot2(Ent self) { WepSetAnim(self, 2, WepBoomerangShot3); }
    internal static void WepBoomerangShot1(Ent self) { WepSetAnim(self, 1, WepBoomerangShot2); }

    internal static void StarKangarooSlamTrace(Ent actor, EntitySlot weaponentity)
    {
        Vector3 padding = V(4, 4, 4);
        TraceBox(actor.Origin, actor.Mins - padding, actor.Maxs + padding, actor.Origin - (V(0, 0, 1) * (actor.Maxs.Z + 5)), MoveNormal, actor);
        if (!trace_ent || trace_ent.Takedamage == 0 || trace_ent.StarKangarooSliced > Time || !DamageValidTarget(trace_ent, actor))
            return;
        trace_ent.Axhitme = true;
        trace_ent.StarKangarooSliced = Time + 0.4f;
        if ((trace_ent.Monsterdef.Spawnflags & MonsterBit.Boss) == 0 && (trace_ent.Monsterdef.Spawnflags & MonsterBit.Stationary) == 0)
        {
            float pushforce = 100 / VLen(trace_ent.Maxs - trace_ent.Mins);
            MakeVectors(actor.Angles);
            trace_ent.Velocity = v_forward * (100 * pushforce);
            trace_ent.Velocity = trace_ent.Velocity with { Z = (-600 * pushforce) };
            UnsetOnGround(trace_ent);
        }
        float damage = 50;
        TDamage(trace_ent, actor, actor, damage, DeathType.Of(QuakeWeaponId.Star));
        PlaySound(actor, ChShots, "kirby/slam_hit.wav", 1, AttnNorm);
    }

    internal static void StarKangarooSlamImpact(Ent actor)
    {
        PlaySound(actor, ChShots, "kirby/cutter_impact.wav", 1, AttnNorm);
        MakeVectors(actor.Angles);
        Vector3 org = actor.Origin + (V(0, 0, 1) * actor.Mins.Z) + v_forward * 24;
        TRadiusDamage(actor, actor, 80, DeathType.Of(QuakeWeaponId.Star), actor);
        Ent swave = SpawnEntity();
        swave.Mdl = "progs/proj_ringshock.mdl";
        SetModel(swave, swave.Mdl);
        SetSize(swave, Vector3.Zero, Vector3.Zero);
        SetOrigin(swave, org);
        swave.Solid = SolidNot;
        SetMovetype(swave, MovetypeNone);
        SetThink(swave, AiShockwaveThink);
        swave.Nextthink = Time + 0.01f;
        swave.Ltime = swave.Nextthink;
        float vpart = 64 + Rint(Random() * 64);
        ParticleExplode(org, vpart, 0.5f, ParticleBurstFire, ParticleBurstShockwave);
    }

    internal static void StarKangarooSlamFrame(Ent self)
    {
        Ent actor = self.Owner;
        EntitySlot weaponentity = self.WeaponentityFld;
        if (IsOnGround(actor) || actor.Waterlevel > 1)
        {
            if (IsOnGround(actor))
                StarKangarooSlamImpact(actor);
            self.MFrame = 0;
            WReady(self);
            return;
        }
        if (IsPlayer(actor))
            PlayerShot1(actor);
        actor.WeaponAttackFinished = Time + 0.5f;
        WepSetAnim(self, 13, StarKangarooSlamFrame);
        self.WeaponNextthink = Time;
        StarKangarooSlamTrace(actor, weaponentity);
    }

    internal static void StarKangarooSlam(Ent actor, EntitySlot weaponentity)
    {
        PlaySound(actor, ChWeaponSingle, "kirby/cutter_slam.wav", 1, AttnNorm);
        MakeVectors(actor.Angles);
        actor.Velocity = v_forward * 500;
        if (actor.Velocity.Z > -800)
            actor.Velocity = actor.Velocity with { Z = actor.Velocity.Z - 800 };
        actor.Oldvelocity = actor.Velocity;
        actor.WeaponAttackFinished = Time + 0.5f;
        StarKangarooSlamFrame(actor[weaponentity]);
    }

    internal static void StarKangarooUppercutTrace(Ent actor, EntitySlot weaponentity)
    {
        MakeVectors(actor.Angles);
        Vector3 org = actor.Origin + v_forward * 64;
        TraceBox(org, V(-32, -32, -32), V(32, 32, 32), org + (V(0, 0, 1) * (actor.Maxs.Z + 5)), MoveNormal, actor);
        if (!trace_ent || trace_ent.StarKangarooSliced > Time || trace_ent.Takedamage == 0 || !DamageValidTarget(trace_ent, actor))
            return;
        trace_ent.Axhitme = true;
        trace_ent.StarKangarooSliced = Time + 0.4f;
        if ((trace_ent.Monsterdef.Spawnflags & MonsterBit.Boss) == 0 && (trace_ent.Monsterdef.Spawnflags & MonsterBit.Stationary) == 0)
        {
            float pushforce = 100 / VLen(trace_ent.Maxs - trace_ent.Mins);
            trace_ent.Velocity = trace_ent.Velocity with { Z = (750 * pushforce) };
            UnsetOnGround(trace_ent);
        }
        float damage = 50;
        TDamage(trace_ent, actor, actor, damage, DeathType.Of(QuakeWeaponId.Star));
        PlaySound(trace_ent, ChShots, "kirby/slam_hit.wav", 1, AttnNorm);
    }

    internal static void StarKangarooUppercutFrame(Ent self)
    {
        Ent actor = self.Owner;
        EntitySlot weaponentity = self.WeaponentityFld;
        if (IsOnGround(actor) || actor.Waterlevel > 1 || actor.StatKirbyState == KirbyFlying)
        {
            self.MFrame = 0;
            WReady(self);
            return;
        }
        if (Time + 0.1f >= actor.WeaponAttackFinished)
        {
            StarKangarooSlam(actor, weaponentity);
            return;
        }
        if (IsPlayer(actor))
            PlayerShot1(actor);
        WepSetAnim(self, 7, StarKangarooUppercutFrame);
        self.WeaponNextthink = Time;
        StarKangarooUppercutTrace(actor, weaponentity);
    }

    internal static void StarKangarooUppercut(Ent actor, EntitySlot weaponentity)
    {
        PlaySound(actor, ChWeaponSingle, "kirby/cutter_slam.wav", 1, AttnNorm);
        actor.Velocity = actor.Velocity with { Z = Max(actor.Velocity.Z + 800, 800) };
        actor.WeaponAttackFinished = Time + 0.4f;
        UnsetOnGround(actor);
        actor[weaponentity].StarKangarooInair = true;
        StarKangarooUppercutFrame(actor[weaponentity]);
    }

    internal static void BoomerangTouch(Ent self, Ent toucher)
    {
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        if (toucher.Takedamage != 0)
        {
            if (Time >= self.PainFinished)
            {
                PlaySound(self, ChWeaponSingle, "break/flesh_impact.wav", 1, AttnNorm);
                float damg = self.Dmg != 0 ? self.Dmg : 40;
                SpawnTouchblood(self, damg, toucher);
                TDamage(toucher, self, self.Realowner, damg, self.Projectiledeathtype);
                self.PainFinished = Time + 0.1f;
            }
            self.Count = Time;
            return;
        }
        if (Time > self.Spamtime)
        {
            self.Spamtime = Time + 0.1f;
            PlaySound(self, ChWeaponSingle, "weapons/impaler/impwall.wav", 1, AttnNorm);
            TeGunshot(self.Origin);
        }
    }

    internal static void BoomerangThink(Ent self)
    {
        self.Nextthink = Time;
        if (self.Cnt < Time || !self.Owner || self.Owner.Health < 1)
        {
            Delete(self);
            return;
        }
        if (Time >= self.Count)
        {
            Vector3 vtemp = self.Owner.Origin + V(0, 0, 10);
            if (VLen(vtemp - self.Origin) <= 24)
            {
                PlaySound(self, ChWeaponSingle, "weapons/disc_catch.wav", 1, AttnNorm);
                Delete(self);
                return;
            }
            Vector3 dir = Normalize(vtemp - self.Origin);
            self.Velocity = dir * self.Speed;
            self.Dphitcontentsmask &= ~DpcontentsSolid;
        }
    }

    internal static void BoomerangThrow(Ent self, EntitySlot weaponentity)
    {
        PlaySound(self, ChWeaponSingle, "weapons/sword_swing.wav", 1, AttnNorm);
        Ent boomerang = SpawnEntity();
        boomerang.Flags = FlProjectile;
        boomerang.Projectiledeathtype = DeathType.Of(QuakeWeaponId.Star);
        boomerang.Clipgroup = self.Clipgroup;
        boomerang.Realowner = self;
        boomerang.Owner = boomerang.Realowner;
        SetMovetype(boomerang, MovetypeBouncemissile);
        boomerang.Solid = SolidBbox;
        boomerang.Dphitcontentsmask = DpcontentsSolid | DpcontentsBody | DpcontentsCorpse;
        boomerang.Classname = "boomerang";
        boomerang.Effects = EfFullbright;
        MakeVectors(self.VAngle);
        boomerang.Speed = 700;
        Vector3 dir = QcAim(self, boomerang.Speed);
        boomerang.Velocity = dir * boomerang.Speed;
        boomerang.Oldvelocity = boomerang.Velocity;
        boomerang.Angles = VecToAngles(boomerang.Velocity);
        boomerang.Avelocity = V(0, 512, 0);
        SetTouch(boomerang, BoomerangTouch);
        boomerang.Cnt = Time + 8;
        boomerang.Count = Time + 0.7f;
        boomerang.Dmg = 40;
        boomerang.Nextthink = Time;
        SetThink(boomerang, BoomerangThink);
        SetModel(boomerang, "progs/boomerang.mdl");
        SetSize(boomerang, Vector3.Zero, Vector3.Zero);
        Vector3 org = WShotorg(self, weaponentity);
        SetOrigin(boomerang, org);
        Push(Lists.Projectiles, boomerang);
    }

    internal static void StarKangarooThrow(Ent actor, EntitySlot weaponentity)
    {
        if (IsPlayer(actor))
            PlayerShot1(actor);
        WepBoomerangShot1(actor[weaponentity]);
        BoomerangThrow(actor, weaponentity);
        WeaponPrepareattack(QuakeWeaponId.Star, actor, weaponentity, 0.3f);
    }

    internal static void StarFire(QuakeMonsterScript? self, Ent actor, EntitySlot weaponentity)
    {
        if (actor.StatKirbyState == KirbyFlying)
            actor.StatKirbyState = KirbyNormal;
        bool swimming = (actor.Waterlevel > 1);
        if (!swimming && actor.VAngle.X >= 55 && actor.VAngle.X <= 110)
        {
            StarKangarooSlam(actor, weaponentity);
            return;
        }
        if (!actor[weaponentity].StarKangarooInair && !swimming && actor.VAngle.X <= -55 && actor.VAngle.X >= -110)
        {
            StarKangarooUppercut(actor, weaponentity);
            return;
        }
        StarKangarooThrow(actor, weaponentity);
    }
}
