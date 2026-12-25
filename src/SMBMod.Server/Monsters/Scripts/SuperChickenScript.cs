#nullable disable warnings
// Converted from common/monsters/monster/super_chicken.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class SuperChickenScript
{
    internal static void AiFaceReverse(Ent self)
    {
        if (!self.Enemy)
            return;
        MakeVectors(self.Enemy.Origin - self.Origin);
        self.IdealYaw = VecToYaw(v_forward * -1);
        Changeyaw(self);
    }

    internal static void ChickenIdlesound(Ent self)
    {
        float r = Floor(Random() * 6) + 1;
        switch (r)
        {
            default:
            case 1:
                PlaySound(self, ChVoice, "chicken/fire.wav", 1, AttenMin);
                break;
            case 2:
                PlaySound(self, ChVoice, "chicken/random1.wav", 1, AttenMin);
                break;
            case 3:
                PlaySound(self, ChVoice, "chicken/random2.wav", 1, AttenMin);
                break;
            case 4:
                PlaySound(self, ChVoice, "chicken/random3.wav", 1, AttenMin);
                break;
            case 5:
                PlaySound(self, ChVoice, "chicken/sight.wav", 1, AttenMin);
                break;
            case 6:
                PlaySound(self, ChVoice, "chicken/pickup.wav", 1, AttenMin);
                break;
        }
    }

    internal static void SuperchickenStand(Ent self) { SetAnim(self, 0, SuperchickenStand); AiStand(self); }
    internal static void SuperchickenWalk7(Ent self) { SetAnim(self, 17, SuperchickenWalk1); AiWalk(self, 8); }
    internal static void SuperchickenWalk6(Ent self) { SetAnim(self, 16, SuperchickenWalk7); AiWalk(self, 8); }
    internal static void SuperchickenWalk5(Ent self) { SetAnim(self, 15, SuperchickenWalk6); AiWalk(self, 8); }
    internal static void SuperchickenWalk4(Ent self) { SetAnim(self, 14, SuperchickenWalk5); AiWalk(self, 8); }
    internal static void SuperchickenWalk3(Ent self) { SetAnim(self, 13, SuperchickenWalk4); AiWalk(self, 8); }
    internal static void SuperchickenWalk2(Ent self) { SetAnim(self, 12, SuperchickenWalk3); AiWalk(self, 8); }
    internal static void SuperchickenWalk1(Ent self) { SetAnim(self, 11, SuperchickenWalk2); AiWalk(self, 8); }
    internal static void SuperchickenPeck10(Ent self) { SetAnim(self, 10, SuperchickenRun1); }
    internal static void SuperchickenPeck9(Ent self) { SetAnim(self, 9, SuperchickenPeck10); }

    internal static void SuperchickenPeck8(Ent self)
    {
        SetAnim(self, 8, SuperchickenPeck9);
        AiMelee(self, DeathType.SuperChicken, 128, false);
        AiFace(self);
    }

    internal static void SuperchickenPeck7(Ent self)
    {
        SetAnim(self, 7, SuperchickenPeck8);
        AiMelee(self, DeathType.SuperChicken, 128, false);
        AiFace(self);
    }

    internal static void SuperchickenPeck6(Ent self)
    {
        SetAnim(self, 6, SuperchickenPeck7);
        AiMelee(self, DeathType.SuperChicken, 128, false);
        AiFace(self);
        PlaySound(self, ChVoice, "chicken/peck.wav", 1, AttenMin);
    }

    internal static void SuperchickenPeck5(Ent self)
    {
        SetAnim(self, 5, SuperchickenPeck6);
        AiMelee(self, DeathType.SuperChicken, 128, false);
        AiFace(self);
    }

    internal static void SuperchickenPeck4(Ent self)
    {
        SetAnim(self, 4, SuperchickenPeck5);
        AiMelee(self, DeathType.SuperChicken, 128, false);
        AiFace(self);
    }

    internal static void SuperchickenPeck3(Ent self)
    {
        SetAnim(self, 3, SuperchickenPeck4);
        AiMelee(self, DeathType.SuperChicken, 128, false);
        PlaySound(self, ChVoice, "chicken/peck.wav", 1, AttenMin);
    }

    internal static void SuperchickenPeck2(Ent self) { SetAnim(self, 2, SuperchickenPeck3); AiFace(self); }
    internal static void SuperchickenPeck1(Ent self) { SetAnim(self, 1, SuperchickenPeck2); AiFace(self); }
    internal static void SuperchickenLayegg10(Ent self) { SetAnim(self, 10, SuperchickenRun1); AiFace(self); }
    internal static void SuperchickenLayegg9(Ent self) { SetAnim(self, 9, SuperchickenLayegg10); AiFaceReverse(self); }
    internal static void SuperchickenLayegg8(Ent self) { SetAnim(self, 8, SuperchickenLayegg9); AiFaceReverse(self); }
    internal static void SuperchickenLayegg7(Ent self) { SetAnim(self, 7, SuperchickenLayegg8); AiFaceReverse(self); }

    internal static void SuperchickenLayegg6(Ent self)
    {
        SetAnim(self, 6, SuperchickenLayegg7);
        SuperchickenLayegg(self);
        AiFaceReverse(self);
        PlaySound(self, ChVoice, "chicken/peck.wav", 1, AttenMin);
    }

    internal static void SuperchickenLayegg5(Ent self) { SetAnim(self, 5, SuperchickenLayegg6); AiFaceReverse(self); }
    internal static void SuperchickenLayegg4(Ent self) { SetAnim(self, 4, SuperchickenLayegg5); AiFaceReverse(self); }
    internal static void SuperchickenLayegg3(Ent self) { SetAnim(self, 3, SuperchickenLayegg4); AiFaceReverse(self); }
    internal static void SuperchickenLayegg2(Ent self) { SetAnim(self, 2, SuperchickenLayegg3); AiFaceReverse(self); }
    internal static void SuperchickenLayegg1(Ent self) { SetAnim(self, 1, SuperchickenLayegg2); AiFaceReverse(self); }

    internal static void SuperchickenGib(Ent self, Ent inflictor, bool dropgibs)
    {
        PlaySound(self, ChVoice, "chicken/chickdie.wav", 1, AttenMin);
        if (dropgibs)
        {
            float dm = -50;
            ThrowGib(self, inflictor, "progs/gib1.mdl", dm);
            ThrowGib(self, inflictor, "progs/mangib1.mdl", dm);
            ThrowGib(self, inflictor, "progs/mangib2.mdl", dm);
            ThrowGib(self, inflictor, "progs/mangib3.mdl", dm);
            ThrowGib(self, inflictor, "progs/gib1.mdl", dm);
            ThrowGib(self, inflictor, "progs/gib2.mdl", dm);
            ThrowGib(self, inflictor, "progs/gib3.mdl", dm);
            ThrowGib(self, inflictor, "progs/gib2.mdl", dm);
            ThrowGib(self, inflictor, "progs/gib1.mdl", dm);
            ThrowGib(self, inflictor, "progs/gib2.mdl", dm);
            ThrowGib(self, inflictor, "progs/gib3.mdl", dm);
            ThrowGib(self, inflictor, "progs/gib1.mdl", dm);
            ThrowGib(self, inflictor, "progs/gib2.mdl", dm);
            ThrowGib(self, inflictor, "progs/gib3.mdl", dm);
        }
        SendEffect(QuakeEffectId.SuperchickenDie, self.Origin + V(0, 0, 24), Vector3.Zero, 1);
    }

    internal static void SuperchickenDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledSimplegib:
            case KilledGibbed:
                SuperchickenGib(self, inflictor, (killedType == KilledGibbed));
                Delete(self);
                return;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        SuperchickenGib(self, inflictor, true);
        Delete(self);
    }

    internal static void SuperchickenRun7(Ent self) { SetAnim(self, 17, SuperchickenRun1); AiRun(self, 32); }
    internal static void SuperchickenRun6(Ent self) { SetAnim(self, 16, SuperchickenRun7); AiRun(self, 32); }
    internal static void SuperchickenRun5(Ent self) { SetAnim(self, 15, SuperchickenRun6); AiRun(self, 32); }
    internal static void SuperchickenRun4(Ent self) { SetAnim(self, 14, SuperchickenRun5); AiRun(self, 32); }
    internal static void SuperchickenRun3(Ent self) { SetAnim(self, 13, SuperchickenRun4); AiRun(self, 32); }
    internal static void SuperchickenRun2(Ent self) { SetAnim(self, 12, SuperchickenRun3); AiRun(self, 32); }

    internal static void SuperchickenRun1(Ent self)
    {
        SetAnim(self, 11, SuperchickenRun2);
        AiRun(self, 32);
        if (Random() < 0.2f)
            ChickenIdlesound(self);
    }

    internal static void LaunchLaserbeam(Ent self)
    {
        float cont = ModQ1bspSuperContentsFromNativeContents(PointContents(self.Origin));
        if (((int)cont & DpcontentsLiquidsmask) != 0)
        {
            TRadiusDamage(self, self, 35 * 10, DeathType.Discharge, World);
            return;
        }
        self.Effects |= EfMuzzleflash;
        FixedMakeVectors(self.Angles);
        Vector3 org = (self.Origin + (v_forward * 32) + V(0, 0, 112));
        Vector3 dir = self.Enemy.Origin + V(0, 0, 16) - org;
        dir = Normalize(dir);
        TraceLine(org, self.Origin + dir * 600, 1, self);
        SendCSQCLightningBeam(org, trace_endpos);
        LightningDamage(org, trace_endpos, self, 25, DeathType.SuperChicken);
    }

    internal static void SuperchickenLaser(Ent self)
    {
        if (self.TWidth < Time)
        {
            PlaySound(self, ChVoice, "enforcer/enfire.wav", 1, AttenMin);
            self.TWidth = (Time + 0.600f);
        }
        LaunchLaserbeam(self);
    }

    internal static void SuperchickenLaser6(Ent self) { SetAnim(self, 0, SuperchickenRun1); AiFace(self); }
    internal static void SuperchickenLaser5(Ent self) { SetAnim(self, 0, SuperchickenLaser6); AiFace(self); SuperchickenLaser(self); }
    internal static void SuperchickenLaser4(Ent self) { SetAnim(self, 0, SuperchickenLaser5); AiFace(self); }
    internal static void SuperchickenLaser3(Ent self) { SetAnim(self, 0, SuperchickenLaser4); AiFace(self); SuperchickenLaser(self); }
    internal static void SuperchickenLaser2(Ent self) { SetAnim(self, 0, SuperchickenLaser3); AiFace(self); }

    internal static void SuperchickenLaser1(Ent self)
    {
        if (QueryMinionactive(self) > 0 && Random() <= 0.5f)
        {
            SuperchickenLayegg1(self);
            return;
        }
        SetAnim(self, 0, SuperchickenLaser2);
        if (Random() < 0.2f)
            ChickenIdlesound(self);
        AiFace(self);
        SuperchickenLaser(self);
    }

    internal static void EggThink(Ent self)
    {
        SetThink(self, EggThink);
        self.Nextthink = Time;
        if (!self.Realowner || WasFreed(self.Realowner))
        {
            SendEffect(QuakeEffectId.Explosion, self.Origin + V(0, 0, 16), Vector3.Zero, 1);
            Delete(self);
            return;
        }
        if (self.Wait != 0 && Time > self.Wait)
        {
            SendEffect(QuakeEffectId.Explosion, self.Origin + V(0, 0, 16), Vector3.Zero, 1);
            MinionSpawn(self.Realowner, self.Origin + V(0, 0, 16), SpawnEntity("monster"), Monsters.Chicken);
            Delete(self);
            return;
        }
    }

    internal static void EggDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        self.Solid = SolidNot;
        self.Takedamage = DamageNo;
        SetThink(self, Delete);
        self.Nextthink = Time;
        SendEffect(QuakeEffectId.SmokeRing, self.Origin + V(0, 0, 8), V(0, 0, 50), 1);
        PlaySound(self, ChWeaponSingle, "weapons/r_exp3", 1, AttnNorm);
    }

    internal static void EggPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        self.PainFinished = Time + 1;
        PlaySound(self, ChVoice, "chicken/peck.wav", 1, AttnNorm);
    }

    internal static void EggSetup(Ent self)
    {
        self.Classname = "chicken_egg";
        self.Owner = World;
        SetThink(self, EggThink);
        self.Nextthink = Time + 0.1f;
        self.Solid = SolidCorpse;
        SetTouch(self, null);
        self.Nextthink = Time + 0.1f;
        self.Health = 100;
        self.Takedamage = DamageAim;
        self.ThDie = EggDie;
        self.ThPain = EggPain;
        self.Candrag = true;
    }

    internal static void EggProjectileTouch(Ent self, Ent toucher)
    {
        if (toucher && toucher.Solid != SolidBsp)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
    }

    internal static void EggProjectileThink(Ent self)
    {
        self.Nextthink = Time;
        if (Time >= self.Wait)
        {
            Delete(self);
            return;
        }
        if (!IsOnGround(self))
            return;
        PlaySound(self, ChWeaponB, "misc/clang", 1, AttnNorm);
        EggSetup(self);
        self.AttackFinished = Time + 0.5f;
        self.Wait = Time + 3;
    }

    internal static void SuperchickenLayegg(Ent self)
    {
        PlaySound(self, ChWeaponB, "chicken/chickdie.wav", 1, AttnNorm);
        Ent egg = SpawnEntity("egg_projectile");
        egg.Realowner = self;
        egg.Owner = self;
        SetMovetype(egg, MovetypeToss);
        egg.Solid = SolidBbox;
        SetModel(egg, "progs/egg.mdl");
        SetSize(egg, V(-16, -16, 0), V(16, 16, 24));
        SetTouch(egg, EggProjectileTouch);
        SetThink(egg, EggProjectileThink);
        egg.Wait = Time + 3;
        egg.Nextthink = Time;
        Vector3 org = self.Origin + (self.ViewOfs * 0.75f);
        SetOrigin(egg, org);
        egg.Angles = self.Angles;
        egg.Pos2 = egg.Angles;
        MakeVectors(self.Angles);
        egg.Velocity = v_forward * -350 + v_up * 60;
    }

    internal static void SpawnMonsterSuperChicken(Ent self) { MonsterStart(self, true, Monsters.SuperChicken); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.YawSpeed = 45;
        if (actor.MinionMaxcount == 0)
            actor.MinionMaxcount = 10;
        actor.Health = 1500;
        actor.ThStand = SuperchickenStand;
        actor.ThWalk = SuperchickenWalk1;
        actor.ThRun = SuperchickenRun1;
        actor.ThDie = SuperchickenDie;
        actor.ThMelee = SuperchickenPeck1;
        actor.ThMissile = SuperchickenLaser1;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "chicken/sight.wav", 1, AttnNorm);
        return true;
    }
}
