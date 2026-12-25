#nullable disable warnings
// Converted from common/monsters/monster/tentacle.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class TentacleScript
{
    internal const int AnimTentacleIdle = 0;
    internal const int AnimTentacleAttack = 6;
    internal const int AnimTentacleDeath = 27;

    internal static void TentacleStand1(Ent self)
    {
        SetThink(self, TentacleStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 6)
            self.Walkframe = 0;
        self.Frame = AnimTentacleIdle + self.Walkframe;
        AiStand(self);
    }

    internal static void TentacleAim6(Ent self) { SetAnimofs(self, AnimTentacleIdle, 6, TentacleAim1); }
    internal static void TentacleAim5(Ent self) { SetAnimofs(self, AnimTentacleIdle, 5, TentacleAim6); }
    internal static void TentacleAim4(Ent self) { SetAnimofs(self, AnimTentacleIdle, 4, TentacleAim5); }
    internal static void TentacleAim3(Ent self) { SetAnimofs(self, AnimTentacleIdle, 3, TentacleAim4); }
    internal static void TentacleAim2(Ent self) { SetAnimofs(self, AnimTentacleIdle, 2, TentacleAim3); }

    internal static void TentacleAim1(Ent self)
    {
        SetAnimofs(self, AnimTentacleIdle, 1, TentacleAim2);
        if (!self.Enemy || self.Enemy.Health < 1 || (self.Enemy.Flags & FlNotarget) != 0)
        {
            SetThink(self, TentacleStand1);
            return;
        }
        if (Random() < 0.4f)
            TentacleAtta1(self);
    }

    internal static void GroundSmash(Ent self)
    {
        foreach (Ent it in InRadius(self.Origin, 550))
        {
            if (!(IsPlayer(it) && IsOnGround(it)))
                continue;
            GugScript.GugScreenShake(self, 0.3f, it);
        }
        PlaySound(self, ChWeaponSingle, "shambler/fall.wav", 1, AttnNorm);
        TRadiusDamage(self, self.Owner, 50, DeathType.Tentacle, self.Owner);
        SetThink(self, Delete);
        self.Nextthink = Time;
        SetTouch(self, null);
    }

    internal static void GroundSmashTouch(Ent self, Ent toucher) { GroundSmash(self); }

    internal static void TentacleAttack(Ent self, Vector3 org, Vector3 vec)
    {
        Vector3 dir = Normalize(vec);
        Ent newmis = SpawnEntity();
        newmis.Classname = "tentacle_groundsmash";
        newmis.Owner = self;
        newmis.Realowner = self;
        SetMovetype(newmis, MovetypeFly);
        newmis.Solid = SolidBbox;
        SetOrigin(newmis, org);
        newmis.Velocity = dir * 3600;
        newmis.Angles = VecToAngles(newmis.Velocity);
        newmis.Velocity = newmis.Velocity with { Z = 0 };
        newmis.Nextthink = Time + 0.05f;
        SetThink(newmis, GroundSmash);
        SetTouch(newmis, GroundSmashTouch);
    }

    internal static void TentacleAtta21(Ent self) { SetAnimofs(self, AnimTentacleAttack, 21, TentacleAim1); AiFace(self); }
    internal static void TentacleAtta20(Ent self) { SetAnimofs(self, AnimTentacleAttack, 20, TentacleAtta21); AiFace(self); self.Solid = SolidBbox; }
    internal static void TentacleAtta19(Ent self) { SetAnimofs(self, AnimTentacleAttack, 19, TentacleAtta20); AiFace(self); }
    internal static void TentacleAtta18(Ent self) { SetAnimofs(self, AnimTentacleAttack, 18, TentacleAtta19); AiFace(self); }
    internal static void TentacleAtta17(Ent self) { SetAnimofs(self, AnimTentacleAttack, 17, TentacleAtta18); }

    internal static void TentacleAtta16(Ent self)
    {
        SetAnimofs(self, AnimTentacleAttack, 16, TentacleAtta17);
        TentacleAttack(self, self.Origin, self.Enemy.Origin - self.Origin);
    }

    internal static void TentacleAtta15(Ent self) { SetAnimofs(self, AnimTentacleAttack, 15, TentacleAtta16); self.Solid = SolidNot; }
    internal static void TentacleAtta14(Ent self) { SetAnimofs(self, AnimTentacleAttack, 14, TentacleAtta15); AiFace(self); }
    internal static void TentacleAtta13(Ent self) { SetAnimofs(self, AnimTentacleAttack, 13, TentacleAtta14); AiFace(self); }
    internal static void TentacleAtta12(Ent self) { SetAnimofs(self, AnimTentacleAttack, 12, TentacleAtta13); AiFace(self); }
    internal static void TentacleAtta11(Ent self) { SetAnimofs(self, AnimTentacleAttack, 11, TentacleAtta12); AiFace(self); }
    internal static void TentacleAtta10(Ent self) { SetAnimofs(self, AnimTentacleAttack, 10, TentacleAtta11); AiFace(self); }
    internal static void TentacleAtta9(Ent self) { SetAnimofs(self, AnimTentacleAttack, 9, TentacleAtta10); AiFace(self); }
    internal static void TentacleAtta8(Ent self) { SetAnimofs(self, AnimTentacleAttack, 8, TentacleAtta9); AiFace(self); }
    internal static void TentacleAtta7(Ent self) { SetAnimofs(self, AnimTentacleAttack, 7, TentacleAtta8); AiFace(self); }
    internal static void TentacleAtta6(Ent self) { SetAnimofs(self, AnimTentacleAttack, 6, TentacleAtta7); AiFace(self); }
    internal static void TentacleAtta5(Ent self) { SetAnimofs(self, AnimTentacleAttack, 5, TentacleAtta6); AiFace(self); }
    internal static void TentacleAtta4(Ent self) { SetAnimofs(self, AnimTentacleAttack, 4, TentacleAtta5); AiFace(self); }
    internal static void TentacleAtta3(Ent self) { SetAnimofs(self, AnimTentacleAttack, 3, TentacleAtta4); AiFace(self); }
    internal static void TentacleAtta2(Ent self) { SetAnimofs(self, AnimTentacleAttack, 2, TentacleAtta3); AiFace(self); }
    internal static void TentacleAtta1(Ent self) { SetAnimofs(self, AnimTentacleAttack, 1, TentacleAtta2); AiFace(self); }
    internal static void TentacleDie17(Ent self) { SetAnimofs(self, AnimTentacleDeath, 17, TentacleDie17); CorpseThink(self); }
    internal static void TentacleDie16(Ent self) { SetAnimofs(self, AnimTentacleDeath, 16, TentacleDie17); }
    internal static void TentacleDie15(Ent self) { SetAnimofs(self, AnimTentacleDeath, 15, TentacleDie16); }
    internal static void TentacleDie14(Ent self) { SetAnimofs(self, AnimTentacleDeath, 14, TentacleDie15); }
    internal static void TentacleDie13(Ent self) { SetAnimofs(self, AnimTentacleDeath, 13, TentacleDie14); }
    internal static void TentacleDie12(Ent self) { SetAnimofs(self, AnimTentacleDeath, 12, TentacleDie13); }
    internal static void TentacleDie11(Ent self) { SetAnimofs(self, AnimTentacleDeath, 11, TentacleDie12); }
    internal static void TentacleDie10(Ent self) { SetAnimofs(self, AnimTentacleDeath, 10, TentacleDie11); }
    internal static void TentacleDie9(Ent self) { SetAnimofs(self, AnimTentacleDeath, 9, TentacleDie10); }
    internal static void TentacleDie8(Ent self) { SetAnimofs(self, AnimTentacleDeath, 8, TentacleDie9); }
    internal static void TentacleDie7(Ent self) { SetAnimofs(self, AnimTentacleDeath, 7, TentacleDie8); }
    internal static void TentacleDie6(Ent self) { SetAnimofs(self, AnimTentacleDeath, 6, TentacleDie7); }
    internal static void TentacleDie5(Ent self) { SetAnimofs(self, AnimTentacleDeath, 5, TentacleDie6); }
    internal static void TentacleDie4(Ent self) { SetAnimofs(self, AnimTentacleDeath, 4, TentacleDie5); }
    internal static void TentacleDie3(Ent self) { SetAnimofs(self, AnimTentacleDeath, 3, TentacleDie4); }
    internal static void TentacleDie2(Ent self) { SetAnimofs(self, AnimTentacleDeath, 2, TentacleDie3); }
    internal static void TentacleDie1(Ent self) { SetAnimofs(self, AnimTentacleDeath, 1, TentacleDie2); }

    internal static void TentaclePain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (Time < self.PainFinished)
            return;
        self.PainFinished = Time;
        PlaySound(self, ChVoice, "boss1/pain.wav", 1, AttnNorm);
    }

    internal static void TentacleDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "boss1/death.wav", 1, AttnNorm);
        self.Solid = SolidNot;
        TentacleDie1(self);
    }

    internal static void TentacleRiseshake(Ent self)
    {
        foreach (Ent it in InRadius(self.Origin, 550))
        {
            if (!(IsPlayer(it) && IsOnGround(it)))
                continue;
            GugScript.GugScreenShake(self, 0.2f, it);
        }
    }

    internal static void TentacleRise6(Ent self) { SetAnimofs(self, AnimTentacleDeath, 12, MonsterStartGo); }
    internal static void TentacleRise5(Ent self) { SetAnimofs(self, AnimTentacleDeath, 13, TentacleRise6); }
    internal static void TentacleRise4(Ent self) { SetAnimofs(self, AnimTentacleDeath, 14, TentacleRise5); }
    internal static void TentacleRise3(Ent self) { SetAnimofs(self, AnimTentacleDeath, 15, TentacleRise4); }
    internal static void TentacleRise2(Ent self) { SetAnimofs(self, AnimTentacleDeath, 16, TentacleRise3); TentacleRiseshake(self); }
    internal static void TentacleRise1(Ent self) { SetAnimofs(self, AnimTentacleDeath, 17, TentacleRise2); self.Solid = SolidBbox; }
    internal static void TentacleRise(Ent self, Ent actor, Ent trigger) { self.Enemy = actor; TentacleRise1(self); self.Use = null; }
    internal static void SpawnMonsterTentacle(Ent self) { MonsterStart(self, true, Monsters.Tentacle); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        SetMovetype(actor, MovetypeNone);
        actor.Health = 135;
        actor.Gibhealth = -135;
        actor.Scale = 0.5f;
        actor.ThRun = TentacleAim1;
        actor.ThPain = TentaclePain;
        actor.ThDie = TentacleDie;
        actor.ThMelee = TentacleAtta1;
        actor.ThStand = TentacleStand1;
        if (actor.Targetname.Length != 0)
        {
            actor.Solid = SolidNot;
            actor.Frame = AnimTentacleDeath + 16;
            actor.Use = TentacleRise;
        }
        else
            TentacleRise(actor, actor.Enemy, World);
        return true;
    }
}
