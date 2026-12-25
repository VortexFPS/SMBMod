#nullable disable warnings
// Converted from common/monsters/monster/boil.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class BoilScript
{
    internal const int AnimBoilStand = 0;
    internal const int AnimBoilWalk = 16;
    internal const int AnimBoilRun = 32;
    internal const int AnimBoilExplode = 40;
    internal const int AnimBoilHobA = 49;
    internal const int AnimBoilHobB = 59;
    internal const int MonBoilHanging = 2;
    internal const int MonBoilHobbled = 4;

    internal static void BoilIdleSound(Ent self)
    {
        if (Random() < 0.2f)
        {
            if (Random() < 0.5f)
                PlaySound(self, ChVoice, "zombie/boil_idle1.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "zombie/boil_idle2.wav", 1, AttnNorm);
        }
    }

    internal static void BoilStand1(Ent self)
    {
        SetThink(self, BoilStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 16)
            self.Walkframe = 0;
        self.Frame = AnimBoilStand + self.Walkframe;
        AiStand(self);
        if (self.Walkframe == 0)
            BoilIdleSound(self);
    }

    internal static void BoilWalk1(Ent self)
    {
        MonsterAnimate(self, AnimBoilWalk, 16, BoilWalk1, BoilWalk1);
        float mspeed = 0;
        switch (self.Walkframe + 1)
        {
            case 1:
                BoilIdleSound(self);
                break;
            case 2:
                mspeed = 3;
                MonsterFootstep(self, true);
                break;
            case 3:
                mspeed = 4;
                break;
            case 4:
                mspeed = 3;
                break;
            case 5:
                mspeed = 3;
                break;
            case 6:
                mspeed = 2;
                break;
            case 7:
                mspeed = 1;
                break;
            case 8:
                mspeed = 2;
                break;
            case 9:
                mspeed = 0;
                break;
            case 10:
                mspeed = 3;
                MonsterFootstep(self, true);
                break;
            case 11:
                mspeed = 1;
                break;
            case 12:
                mspeed = 2;
                break;
            case 13:
                mspeed = 3;
                break;
            case 14:
                mspeed = 3;
                break;
            case 15:
                mspeed = 2;
                break;
            case 16:
                mspeed = 2;
                break;
        }
        AiWalk(self, mspeed);
    }

    internal static void BoilRun8(Ent self) { SetAnimofs(self, AnimBoilRun, 8, BoilRun1); AiRun(self, 4); }
    internal static void BoilRun7(Ent self) { SetAnimofs(self, AnimBoilRun, 7, BoilRun8); AiRun(self, 8); }
    internal static void BoilRun6(Ent self) { SetAnimofs(self, AnimBoilRun, 6, BoilRun7); AiRun(self, 16); }
    internal static void BoilRun5(Ent self) { SetAnimofs(self, AnimBoilRun, 5, BoilRun6); AiRun(self, 4); MonsterFootstep(self, true); }
    internal static void BoilRun4(Ent self) { SetAnimofs(self, AnimBoilRun, 4, BoilRun5); AiRun(self, 4); }
    internal static void BoilRun3(Ent self) { SetAnimofs(self, AnimBoilRun, 3, BoilRun4); AiRun(self, 8); }
    internal static void BoilRun2(Ent self) { SetAnimofs(self, AnimBoilRun, 2, BoilRun3); BoilIdleSound(self); AiRun(self, 16); }
    internal static void BoilRun1(Ent self) { SetAnimofs(self, AnimBoilRun, 1, BoilRun2); AiRun(self, 4); MonsterFootstep(self, true); }

    internal static void BoilExpl9(Ent self)
    {
        SetAnimofs(self, AnimBoilExplode, 9, BoilExpl9);
        TDamage(self, self, self, self.Health + 1, DeathType.Boil);
    }

    internal static void BoilExpl8(Ent self) { SetAnimofs(self, AnimBoilExplode, 8, BoilExpl9); AiFace(self); }
    internal static void BoilExpl7(Ent self) { SetAnimofs(self, AnimBoilExplode, 7, BoilExpl8); AiFace(self); }
    internal static void BoilExpl6(Ent self) { SetAnimofs(self, AnimBoilExplode, 6, BoilExpl7); AiFace(self); }
    internal static void BoilExpl5(Ent self) { SetAnimofs(self, AnimBoilExplode, 5, BoilExpl6); AiFace(self); }
    internal static void BoilExpl4(Ent self) { SetAnimofs(self, AnimBoilExplode, 4, BoilExpl5); AiFace(self); }
    internal static void BoilExpl3(Ent self) { SetAnimofs(self, AnimBoilExplode, 3, BoilExpl4); AiFace(self); }
    internal static void BoilExpl2(Ent self) { SetAnimofs(self, AnimBoilExplode, 2, BoilExpl3); AiFace(self); }

    internal static void BoilExpl1(Ent self)
    {
        SetAnimofs(self, AnimBoilExplode, 1, BoilExpl2);
        AiFace(self);
        PlaySound(self, ChVoice, "zombie/boil_windup.wav", 1, AttnNorm);
    }

    internal static void BoilChecktarget(Ent self)
    {
        self.Enemy = World;
        if (self.Health < 1 || GameOver)
            return;
        RandomSelectionInit();
        if (self.Charmed)
        {
            foreach (Ent it in EntitiesWithFlags(static e => (int)e.Flags, FlMonster))
            {
                if (it != self && self.Enemy != it && it.Health > 0 && (it.Flags & FlNotarget) == 0 && !StatusActive(QuakeStatusEffectId.Invisibility, it) && !it.Charmed)
                {
                    TraceLine(CenterOrViewOfs(self), it.Origin, 1, self);
                    if (trace_fraction != 1)
                        continue;
                    RandomSelectionAdd(it, 1, 1);
                }
            }
        }
        else
        {
            foreach (Ent it in Clients())
            {
                if (!(IsPlayer(it) && it.Health > 0 && (it.Flags & FlNotarget) == 0 && !StatusActive(QuakeStatusEffectId.Invisibility, it)))
                    continue;
                RandomSelectionAdd(it, 1, 1);
            }
        }
        self.Enemy = RandomSelectionEnt;
        if (self.Enemy && self.ThMelee is not null && VLen(self.Enemy.Origin - self.Origin) < 120)
            self.StartMelee();
    }

    internal static void BoilSquirtblood(Ent self)
    {
        if (self.Waitmin < Time)
        {
            self.Waitmin = Time + self.Wait + Random() * self.Wait;
            PlaySound(self, ChWeaponSingle, "zombie/boil_squirt.wav", 1, AttnIdle);
            SpawnProjectileMeat(self, self.Origin, self.Brkvelbase.X, self.Brkvelbase.Y, self.Brkvelbase.Z);
            if (Random() < 0.25f)
                SpawnProjectileMeat(self, self.Origin, self.Brkvelbase.X, self.Brkvelbase.Y, self.Brkvelbase.Z);
        }
    }

    internal static void BoilHoba4(Ent self) { SetAnimofs(self, AnimBoilHobA, 2, BoilHoba1); BoilChecktarget(self); }
    internal static void BoilHoba3(Ent self) { SetAnimofs(self, AnimBoilHobA, 3, BoilHoba4); self.Nextthink += Random() * 0.2f; BoilChecktarget(self); }
    internal static void BoilHoba2(Ent self) { SetAnimofs(self, AnimBoilHobA, 2, BoilHoba3); BoilChecktarget(self); }

    internal static void BoilHoba1(Ent self)
    {
        SetAnimofs(self, AnimBoilHobA, 1, BoilHoba2);
        self.Nextthink += Random() * 0.2f;
        BoilIdleSound(self);
        BoilSquirtblood(self);
        BoilChecktarget(self);
    }

    internal static void BoilHexpA9(Ent self) { SetAnimofs(self, AnimBoilHobA, 10, BoilHexpA9); BoilSuicide(self, self.Enemy, self.Enemy); }
    internal static void BoilHexpA8(Ent self) { SetAnimofs(self, AnimBoilHobA, 9, BoilHexpA9); }
    internal static void BoilHexpA7(Ent self) { SetAnimofs(self, AnimBoilHobA, 8, BoilHexpA8); }
    internal static void BoilHexpA6(Ent self) { SetAnimofs(self, AnimBoilHobA, 7, BoilHexpA7); }
    internal static void BoilHexpA5(Ent self) { SetAnimofs(self, AnimBoilHobA, 6, BoilHexpA6); }
    internal static void BoilHexpA4(Ent self) { SetAnimofs(self, AnimBoilHobA, 5, BoilHexpA5); }
    internal static void BoilHexpA3(Ent self) { SetAnimofs(self, AnimBoilHobA, 4, BoilHexpA4); }
    internal static void BoilHexpA2(Ent self) { SetAnimofs(self, AnimBoilHobA, 3, BoilHexpA3); }

    internal static void BoilHexpA1(Ent self)
    {
        SetAnimofs(self, AnimBoilHobA, 2, BoilHexpA2);
        PlaySound(self, ChVoice, "zombie/boil_windup.wav", 1, AttnNorm);
    }

    internal static void BoilHobb4(Ent self) { SetAnimofs(self, AnimBoilHobB, 2, BoilHobb1); BoilChecktarget(self); }
    internal static void BoilHobb3(Ent self) { SetAnimofs(self, AnimBoilHobB, 3, BoilHobb4); self.Nextthink += Random() * 0.2f; BoilChecktarget(self); }
    internal static void BoilHobb2(Ent self) { SetAnimofs(self, AnimBoilHobB, 2, BoilHobb3); BoilChecktarget(self); }

    internal static void BoilHobb1(Ent self)
    {
        SetAnimofs(self, AnimBoilHobB, 1, BoilHobb2);
        self.Nextthink += Random() * 0.2f;
        BoilIdleSound(self);
        BoilSquirtblood(self);
        BoilChecktarget(self);
    }

    internal static void BoilHexpB9(Ent self) { SetAnimofs(self, AnimBoilHobB, 10, BoilHexpB9); BoilSuicide(self, self.Enemy, self.Enemy); }
    internal static void BoilHexpB8(Ent self) { SetAnimofs(self, AnimBoilHobB, 9, BoilHexpB9); }
    internal static void BoilHexpB7(Ent self) { SetAnimofs(self, AnimBoilHobB, 8, BoilHexpB8); }
    internal static void BoilHexpB6(Ent self) { SetAnimofs(self, AnimBoilHobB, 7, BoilHexpB7); }
    internal static void BoilHexpB5(Ent self) { SetAnimofs(self, AnimBoilHobB, 6, BoilHexpB6); }
    internal static void BoilHexpB4(Ent self) { SetAnimofs(self, AnimBoilHobB, 5, BoilHexpB5); }
    internal static void BoilHexpB3(Ent self) { SetAnimofs(self, AnimBoilHobB, 4, BoilHexpB4); }
    internal static void BoilHexpB2(Ent self) { SetAnimofs(self, AnimBoilHobB, 3, BoilHexpB3); }

    internal static void BoilHexpB1(Ent self)
    {
        SetAnimofs(self, AnimBoilHobB, 2, BoilHexpB2);
        PlaySound(self, ChVoice, "zombie/boil_windup.wav", 1, AttnNorm);
    }

    internal static void BoilPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (Time < self.PainFinished)
            return;
        self.PainFinished = Time;
        SpawnProjectileSmoke(self.Origin, self.Brkvelbase.X, self.Brkvelbase.Y, self.Brkvelbase.Z);
        SpawnProjectileMeat(self, self.Origin, self.Brkvelbase.X, self.Brkvelbase.Y, self.Brkvelbase.Z);
        if (Random() < 0.5f)
        {
            SpawnProjectileSmoke(self.Origin, self.Brkvelbase.X, self.Brkvelbase.Y, self.Brkvelbase.Z);
            SpawnProjectileMeat(self, self.Origin, self.Brkvelbase.X, self.Brkvelbase.Y, self.Brkvelbase.Z);
        }
    }

    internal static void BoilExplode(Ent self)
    {
        TRadiusDamage(self, self, 75, DeathType.Boil, self);
        if (self.Poisonous)
            TeExplosion2(self.Origin, 51, 8);
        else
            TeExplosion(self.Origin);
        PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
        float gibcnt = 0;
        gibcnt = 1 + Rint(Random() * 2);
        for (int j = 0; j < gibcnt; j += 1)
        {
            if (self.Poisonous)
                ThrowGib(self, self, "progs/gib_p3.mdl", self.Health);
            else
                ThrowGib(self, self, "progs/gib_3.mdl", self.Health);
        }
        gibcnt = 4 + Rint(Random() * 2);
        for (int j = 0; j < gibcnt; j += 1)
        {
            if (self.Poisonous)
                ThrowGib(self, self, "progs/gib_p4.mdl", self.Health);
            else
                ThrowGib(self, self, "progs/gib_4.mdl", self.Health);
        }
        gibcnt = 5 + Rint(Random() * 3);
        for (int j = 0; j < gibcnt; j += 1)
        {
            if (self.Poisonous)
                ThrowGib(self, self, "progs/gib_p4.mdl", self.Health);
            else
                ThrowGib(self, self, "progs/gib_4.mdl", self.Health);
        }
        Delete(self);
    }

    internal static void BoilDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "zombie/boil_explode.wav", 1, AttnNorm);
                SetThink(self, BoilExplode);
                self.Nextthink = Time + 0.1f;
                return;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "zombie/boil_explode.wav", 1, AttnNorm);
        SetThink(self, BoilExplode);
        self.Nextthink = Time + 0.1f;
    }

    internal static void BoilSuicide(Ent self, Ent actor, Ent trigger)
    {
        if (self.Health < 1)
            return;
        self.Use = null;
        TDamage(self, self, self.Enemy, self.Health + 1, DeathType.Boil);
    }

    internal static bool BoilCheckAttack(Ent self)
    {
        Ent targ = self.Enemy;
        if (self.EnemyRange == RangeFar)
            return false;
        if (!self.EnemyVisible)
            return false;
        if (VLen(targ.Origin - self.Origin) <= 80)
        {
            self.AttackState = AsMelee;
            return true;
        }
        return false;
    }

    internal static void SpawnMonsterBoil(Ent self) { MonsterStart(self, true, Monsters.Boil); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Skin = Floor(Random() * 5);
        actor.Brkvelbase = V(200, 50, 150);
        if (actor.Wait < 1)
            actor.Wait = 4;
        actor.Waitmin = Time + actor.Wait + Random() * actor.Wait;
        if (actor.Health < 1)
            actor.Health = 40;
        actor.ThPain = BoilPain;
        actor.ThDie = BoilDie;
        actor.Checkattack = BoilCheckAttack;
        actor.Steptype = FsTypeslow;
        if ((actor.Spawnflags & (MonBoilHobbled | MonBoilHanging)) != 0)
        {
            if (Random() < 0.5f)
            {
                actor.ThRun = BoilHoba1;
                actor.ThWalk = actor.ThRun;
                actor.ThStand = actor.ThWalk;
                actor.ThMelee = BoilHexpA1;
            }
            else
            {
                actor.ThRun = BoilHobb1;
                actor.ThWalk = actor.ThRun;
                actor.ThStand = actor.ThWalk;
                actor.ThMelee = BoilHexpB1;
            }
            actor.Use = BoilSuicide;
        }
        if ((actor.Spawnflags & MonBoilHanging) != 0)
        {
            if (actor.Angles.Y < 0)
                actor.Angles = actor.Angles with { Y = 360 };
            Vector3 dir = Vector3.Zero;
            dir.Y = AngleMod(actor.Angles.Y + 180);
            MakeVectors(actor.Angles);
            actor.Angles = dir + VecToAngles(v_up);
            actor.Origin += v_forward * 10;
            actor.Flags |= FlFly;
            actor.Brkvelbase = V(100, 50, 150);
        }
        else if ((actor.Spawnflags & MonBoilHobbled) != 0)
        {
            if (actor.Angles.Y < 0)
                actor.Angles = actor.Angles with { Y = Rint(Random() * 360) };
            actor.Brkvelbase = V(100, 300, 100);
        }
        else
        {
            actor.ThStand = BoilStand1;
            actor.ThWalk = BoilWalk1;
            actor.ThRun = BoilRun1;
            actor.ThMelee = BoilExpl1;
        }
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "zombie/boil_sight.wav", 1, AttnNorm);
        return true;
    }

    internal static void StarBoilCrashBoom(Ent self)
    {
        TRadiusDamage(self, self.Owner, 120, DeathType.Of(QuakeWeaponId.Star), self.Owner);
        SendEffect(QuakeEffectId.CrashExplosion, self.Origin, Vector3.Zero, 1);
        Delete(self);
    }

    internal static void BoomerBoom(Ent self) { PlaySound(self, ChWeaponSingle, "kirby/crash_boom.wav", 1, 0.5f); Delete(self); }

    internal static void StarBoilCrashFire(Ent actor, EntitySlot weaponentity)
    {
        float boomTime = 2;
        float boomRange = 256;
        float boomLimit = 32;
        float boomMin = 12;
        float maxbooms = Max(boomMin, Floor(Random() * boomLimit));
        for (int j = 0; j < maxbooms; j += 1)
        {
            Vector3 org = actor.Origin + RandomVec() * boomRange;
            Ent boom = SpawnEntity("crash_rubble");
            boom.Owner = actor;
            boom.Realowner = actor;
            SetMovetype(boom, MovetypeNoclip);
            boom.Solid = SolidNot;
            SetOrigin(boom, org);
            boom.Angles = RandomVec() * 360;
            boom.Avelocity = RandomVec() * (Random() * 512);
            boom.Effects = EfFullbright | EfLowprecision;
            float r = Random();
            if (r < 0.25f)
                SetModel(boom, "maps/ad_brk/rock01.bsp");
            else if (r < 0.50f)
                SetModel(boom, "maps/ad_brk/rock02.bsp");
            else if (r < 0.75f)
                SetModel(boom, "maps/ad_brk/rock03.bsp");
            else
                SetModel(boom, "maps/ad_brk/rock04.bsp");
            SetSize(boom, Vector3.Zero, Vector3.Zero);
            SetThink(boom, StarBoilCrashBoom);
            boom.Nextthink = Time + boomTime;
        }
        Ent boomer = SpawnEntity("boomer");
        SetMovetype(boomer, MovetypeNone);
        boomer.Solid = SolidNot;
        SetModel(boomer, "null");
        SetSize(boomer, Vector3.Zero, Vector3.Zero);
        SetOrigin(boomer, CenterOrViewOfs(actor));
        SetThink(boomer, BoomerBoom);
        boomer.Nextthink = Time + boomTime;
        PlaySound(boomer, ChWeaponSingle, "kirby/crash_charge.wav", 1, 0.5f);
    }

    internal static void StarBoilCrash(Ent actor, EntitySlot weaponentity)
    {
        StarBoilCrashFire(actor, weaponentity);
        if (IsPlayer(actor))
            PlayerShot1(actor);
        WepGenericShot1(actor[weaponentity]);
        WeaponPrepareattack(QuakeWeaponId.Star, actor, weaponentity, 3);
    }

    internal static void StarFire(QuakeMonsterScript? self, Ent actor, EntitySlot weaponentity)
    {
        if (actor.StatKirbyState == KirbyFlying)
            actor.StatKirbyState = KirbyNormal;
        StarBoilCrash(actor, weaponentity);
    }
}
