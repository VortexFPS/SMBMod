#nullable disable warnings
// Converted from common/monsters/monster/dalek.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class DalekScript
{
    internal const int AnimDalekStand = 0;
    internal const int AnimDalekDie = 9;

    internal static void DalekDoShot(Ent self)
    {
        self.Effects |= EfMuzzleflash;
        FixedMakeVectors(self.Angles);
        Vector3 org = self.Origin + v_forward * 30 + v_right * (-8.5f) + V(0, 0, 16);
        Vector3 targOrg = AiShotlead(org, self.Enemy.Origin, self.Enemy.Velocity, 600);
        Ent newmis = EnforcerScript.LaunchLaser(self, org, targOrg - org);
        newmis.Projectiledeathtype = DeathType.Dalek;
        PlaySound(self, ChWeaponSingle, "enforcer/enfire.wav", 1, AttnNorm);
    }

    internal static void AiDalekWalk(Ent self)
    {
        if (self.Movetarget.Classname != "path_corner")
            AiWalk(self, 3);
        else
            TMovetogoal(self, 3);
    }

    internal static void DalekStand16(Ent self) { SetAnimofs(self, AnimDalekStand, 6, DalekStand1); AiStand(self); }
    internal static void DalekStand15(Ent self) { SetAnimofs(self, AnimDalekStand, 7, DalekStand16); AiStand(self); }
    internal static void DalekStand14(Ent self) { SetAnimofs(self, AnimDalekStand, 8, DalekStand15); AiStand(self); }
    internal static void DalekStand13(Ent self) { SetAnimofs(self, AnimDalekStand, 9, DalekStand14); AiStand(self); }
    internal static void DalekStand12(Ent self) { SetAnimofs(self, AnimDalekStand, 8, DalekStand13); AiStand(self); }
    internal static void DalekStand11(Ent self) { SetAnimofs(self, AnimDalekStand, 7, DalekStand12); AiStand(self); }
    internal static void DalekStand10(Ent self) { SetAnimofs(self, AnimDalekStand, 6, DalekStand11); AiStand(self); }
    internal static void DalekStand9(Ent self) { SetAnimofs(self, AnimDalekStand, 1, DalekStand10); AiStand(self); }
    internal static void DalekStand8(Ent self) { SetAnimofs(self, AnimDalekStand, 2, DalekStand9); AiStand(self); }
    internal static void DalekStand7(Ent self) { SetAnimofs(self, AnimDalekStand, 3, DalekStand8); AiStand(self); }
    internal static void DalekStand6(Ent self) { SetAnimofs(self, AnimDalekStand, 4, DalekStand7); AiStand(self); }
    internal static void DalekStand5(Ent self) { SetAnimofs(self, AnimDalekStand, 5, DalekStand6); AiStand(self); }
    internal static void DalekStand4(Ent self) { SetAnimofs(self, AnimDalekStand, 4, DalekStand5); AiStand(self); }
    internal static void DalekStand3(Ent self) { SetAnimofs(self, AnimDalekStand, 3, DalekStand4); AiStand(self); }
    internal static void DalekStand2(Ent self) { SetAnimofs(self, AnimDalekStand, 2, DalekStand3); AiStand(self); }
    internal static void DalekStand1(Ent self) { SetAnimofs(self, AnimDalekStand, 1, DalekStand2); AiStand(self); }
    internal static void DalekWalk16(Ent self) { SetAnimofs(self, AnimDalekStand, 6, DalekWalk1); AiDalekWalk(self); }
    internal static void DalekWalk15(Ent self) { SetAnimofs(self, AnimDalekStand, 7, DalekWalk16); AiDalekWalk(self); }
    internal static void DalekWalk14(Ent self) { SetAnimofs(self, AnimDalekStand, 8, DalekWalk15); AiDalekWalk(self); }
    internal static void DalekWalk13(Ent self) { SetAnimofs(self, AnimDalekStand, 9, DalekWalk14); AiDalekWalk(self); }
    internal static void DalekWalk12(Ent self) { SetAnimofs(self, AnimDalekStand, 8, DalekWalk13); AiDalekWalk(self); }
    internal static void DalekWalk11(Ent self) { SetAnimofs(self, AnimDalekStand, 7, DalekWalk12); AiDalekWalk(self); }
    internal static void DalekWalk10(Ent self) { SetAnimofs(self, AnimDalekStand, 6, DalekWalk11); AiDalekWalk(self); }
    internal static void DalekWalk9(Ent self) { SetAnimofs(self, AnimDalekStand, 1, DalekWalk10); AiDalekWalk(self); }
    internal static void DalekWalk8(Ent self) { SetAnimofs(self, AnimDalekStand, 2, DalekWalk9); AiDalekWalk(self); }
    internal static void DalekWalk7(Ent self) { SetAnimofs(self, AnimDalekStand, 3, DalekWalk8); AiDalekWalk(self); }
    internal static void DalekWalk6(Ent self) { SetAnimofs(self, AnimDalekStand, 4, DalekWalk7); AiDalekWalk(self); }
    internal static void DalekWalk5(Ent self) { SetAnimofs(self, AnimDalekStand, 5, DalekWalk6); AiDalekWalk(self); }
    internal static void DalekWalk4(Ent self) { SetAnimofs(self, AnimDalekStand, 4, DalekWalk5); AiDalekWalk(self); }
    internal static void DalekWalk3(Ent self) { SetAnimofs(self, AnimDalekStand, 3, DalekWalk4); AiDalekWalk(self); }
    internal static void DalekWalk2(Ent self) { SetAnimofs(self, AnimDalekStand, 2, DalekWalk3); AiDalekWalk(self); }
    internal static void DalekWalk1(Ent self) { SetAnimofs(self, AnimDalekStand, 1, DalekWalk2); AiDalekWalk(self); }
    internal static void DalekRun16(Ent self) { SetAnimofs(self, AnimDalekStand, 6, DalekRun1); AiRun(self, 5); }
    internal static void DalekRun15(Ent self) { SetAnimofs(self, AnimDalekStand, 7, DalekRun16); AiRun(self, 5); }
    internal static void DalekRun14(Ent self) { SetAnimofs(self, AnimDalekStand, 8, DalekRun15); AiRun(self, 5); }
    internal static void DalekRun13(Ent self) { SetAnimofs(self, AnimDalekStand, 9, DalekRun14); AiRun(self, 5); }
    internal static void DalekRun12(Ent self) { SetAnimofs(self, AnimDalekStand, 8, DalekRun13); AiRun(self, 5); }
    internal static void DalekRun11(Ent self) { SetAnimofs(self, AnimDalekStand, 7, DalekRun12); AiRun(self, 5); }
    internal static void DalekRun10(Ent self) { SetAnimofs(self, AnimDalekStand, 6, DalekRun11); AiRun(self, 5); }
    internal static void DalekRun9(Ent self) { SetAnimofs(self, AnimDalekStand, 1, DalekRun10); AiRun(self, 5); }
    internal static void DalekRun8(Ent self) { SetAnimofs(self, AnimDalekStand, 2, DalekRun9); AiRun(self, 5); }
    internal static void DalekRun7(Ent self) { SetAnimofs(self, AnimDalekStand, 3, DalekRun8); AiRun(self, 5); }
    internal static void DalekRun6(Ent self) { SetAnimofs(self, AnimDalekStand, 4, DalekRun7); AiRun(self, 5); }
    internal static void DalekRun5(Ent self) { SetAnimofs(self, AnimDalekStand, 5, DalekRun6); AiRun(self, 5); }
    internal static void DalekRun4(Ent self) { SetAnimofs(self, AnimDalekStand, 4, DalekRun5); AiRun(self, 5); }
    internal static void DalekRun3(Ent self) { SetAnimofs(self, AnimDalekStand, 3, DalekRun4); AiRun(self, 5); }
    internal static void DalekRun2(Ent self) { SetAnimofs(self, AnimDalekStand, 2, DalekRun3); AiRun(self, 5); }
    internal static void DalekRun1(Ent self) { SetAnimofs(self, AnimDalekStand, 1, DalekRun2); AiRun(self, 5); }
    internal static void DalekFire3(Ent self) { AiFace(self); DalekDoShot(self); self.Nextthink = Time + 0.1f; SetThink(self, DalekRun1); }
    internal static void DalekFire2(Ent self) { AiFace(self); DalekDoShot(self); self.Nextthink = Time + 0.5f; SetThink(self, DalekFire3); }
    internal static void DalekFire1(Ent self) { AiFace(self); DalekDoShot(self); self.Nextthink = Time + 0.5f; SetThink(self, DalekFire2); }

    internal static void DalekFire(Ent self)
    {
        PlaySound(self, ChVoice, "dalek/dalek.wav", 1, AttnNorm);
        self.Frame = 1;
        AiFace(self);
        self.Nextthink = Time + 0.5f;
        SetThink(self, DalekFire1);
    }

    internal static void DalekDie5(Ent self) { SetAnimofs(self, AnimDalekDie, 4, DalekDie5); CorpseThink(self); }
    internal static void DalekDie4(Ent self) { SetAnimofs(self, AnimDalekDie, 4, DalekDie5); AiBack(self, 9); }
    internal static void DalekDie3(Ent self) { SetAnimofs(self, AnimDalekDie, 3, DalekDie4); AiBack(self, 14); }
    internal static void DalekDie2(Ent self) { SetAnimofs(self, AnimDalekDie, 2, DalekDie3); AiBack(self, 16); }
    internal static void DalekDie1(Ent self) { SetAnimofs(self, AnimDalekDie, 1, DalekDie2); AiBack(self, 14); self.Solid = SolidNot; }

    internal static void DalekExplode(Ent self, Ent inflictor)
    {
        Ent boom = SpawnEntity();
        SetOrigin(boom, self.Origin + V(0, 0, 30));
        SetMovetype(boom, MovetypeNone);
        boom.Velocity = Vector3.Zero;
        SetTouch(boom, null);
        SetModel(boom, "progs/s_explod.spr");
        boom.Solid = SolidNot;
        boom.Nextthink = Time + 0.1f;
        SetThink(boom, SExplode1);
        TeExplosion(self.Origin);
        PlaySound(self, ChVoice, "weapons/r_exp3.wav", 1, AttnNorm);
        ThrowGib(self, inflictor, "progs/daltop.mdl", -50);
        ThrowGib(self, inflictor, "progs/dalmid.mdl", -48);
    }

    internal static void DalekDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                DalekExplode(self, inflictor);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        if (Random() < 0.5f)
        {
            PlaySound(self, ChVoice, "dalek/daldie.wav", 1, AttnNorm);
            DalekDie1(self);
        }
        else
        {
            DalekExplode(self, inflictor);
            self.Frame = 0;
            self.Nextthink = 0;
            SetThink(self, null);
            SetMovetype(self, MovetypeNone);
            self.Takedamage = DamageNo;
            self.Solid = SolidNot;
            self.ViewOfs = V(0, 0, 8);
            SetModel(self, "progs/dalskrt.mdl");
            SetSize(self, V(-16, -16, -24), V(16, 16, 20));
            self.Velocity = Vector3.Zero;
            UnsetOnGround(self);
            CorpseThink(self);
        }
    }

    internal static void SpawnMonsterDalek(Ent self) { MonsterStart(self, true, Monsters.Dalek); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 200;
        actor.ThStand = DalekStand1;
        actor.ThWalk = DalekWalk1;
        actor.ThRun = DalekRun1;
        actor.ThMissile = DalekFire;
        actor.ThDie = DalekDie;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "dalek/dalek.wav", 1, AttnNorm);
        return true;
    }
}
