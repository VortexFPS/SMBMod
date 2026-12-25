#nullable disable warnings
// Converted from common/monsters/monster/eel.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class EelScript
{
    internal const int AnimEelEelswim1 = 0;
    internal const int AnimEelEeldth1 = 6;

    internal static void TEELZap(Ent inflictor, Ent attacker, float damage)
    {
        Ent head = FindRadius(inflictor.Origin, damage + 40);
        while (head)
        {
            if (head.Takedamage != 0)
            {
                Vector3 org = head.Origin + (head.Mins + head.Maxs) * 0.5f;
                float points = 0.5f * VLen(inflictor.Origin - org);
                if (points < 0)
                    points = 0;
                points = damage - points;
                if (head == attacker)
                    points = points * 0.5f;
                if (points > 0)
                {
                    if (CanDamage(head, inflictor))
                    {
                        if (head.Monsterdef != Monsters.Eel && (head.Flags & FlInwater) != 0)
                            TDamage(head, inflictor, attacker, points, DeathType.Eel);
                    }
                }
            }
            head = head.Chain;
        }
    }

    internal static void EelPitchChange(Ent self)
    {
        if (PointContents(self.Origin) != ContentWater)
        {
            DropToFloorQcDelayedInit(self);
            TDamage(self, World, World, 6, DeathType.Drown);
            return;
        }
        if (Time < self.Delay)
            return;
        if (self.Weapon > 10)
            self.Weapon = -10;
        if (self.Weapon < 0)
            self.Angles = self.Angles with { X = self.Angles.X - 1.5f };
        else if (self.Weapon > 0)
            self.Angles = self.Angles with { X = self.Angles.X + 1.5f };
        self.Weapon = self.Weapon + 1;
    }

    internal static void EelStand1(Ent self)
    {
        self.Walkframe += 1;
        if (self.Walkframe >= 6)
            self.Walkframe = 0;
        SetAnim(self, AnimEelEelswim1 + self.Walkframe, EelStand1);
        AiStand(self);
        EelPitchChange(self);
    }

    internal static void EelWalk6(Ent self) { SetAnimofs(self, AnimEelEelswim1, 6, EelWalk1); AiWalk(self, 6); EelPitchChange(self); }
    internal static void EelWalk5(Ent self) { SetAnimofs(self, AnimEelEelswim1, 5, EelWalk6); AiWalk(self, 6); EelPitchChange(self); }
    internal static void EelWalk4(Ent self) { SetAnimofs(self, AnimEelEelswim1, 4, EelWalk5); AiWalk(self, 6); EelPitchChange(self); }
    internal static void EelWalk3(Ent self) { SetAnimofs(self, AnimEelEelswim1, 3, EelWalk4); AiWalk(self, 6); EelPitchChange(self); }
    internal static void EelWalk2(Ent self) { SetAnimofs(self, AnimEelEelswim1, 2, EelWalk3); AiWalk(self, 6); EelPitchChange(self); }

    internal static void EelWalk1(Ent self)
    {
        SetAnimofs(self, AnimEelEelswim1, 1, EelWalk2);
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "eel/eactive1.wav", 1, AttnIdle);
        AiWalk(self, 6);
        EelPitchChange(self);
    }

    internal static void EelRun6(Ent self) { SetAnimofs(self, AnimEelEelswim1, 6, EelRun1); AiRun(self, 10); EelPitchChange(self); }
    internal static void EelRun5(Ent self) { SetAnimofs(self, AnimEelEelswim1, 5, EelRun6); AiRun(self, 10); EelPitchChange(self); }
    internal static void EelRun4(Ent self) { SetAnimofs(self, AnimEelEelswim1, 4, EelRun5); AiRun(self, 10); EelPitchChange(self); }
    internal static void EelRun3(Ent self) { SetAnimofs(self, AnimEelEelswim1, 3, EelRun4); AiRun(self, 10); EelPitchChange(self); }
    internal static void EelRun2(Ent self) { SetAnimofs(self, AnimEelEelswim1, 2, EelRun3); AiRun(self, 10); EelPitchChange(self); }

    internal static void EelRun1(Ent self)
    {
        SetAnimofs(self, AnimEelEelswim1, 1, EelRun2);
        if (Random() < 0.4f)
            PlaySound(self, ChVoice, "eel/eactive1.wav", 1, AttnIdle);
        AiRun(self, 10);
        EelPitchChange(self);
    }

    internal static void EelMelee(Ent self)
    {
        bool attackOK = true;
        Ent targ = self.Enemy;
        TraceLine(self.Origin, targ.Origin, 0, self);
        bool drivingCheck = true;
        if (trace_ent != targ && drivingCheck)
            attackOK = false;
        if (trace_inopen && trace_inwater)
            attackOK = false;
        if (attackOK)
            TEELZap(self, self, 45);
        self.Skin = 0;
        self.Effects = 0;
    }

    internal static void EelAttack12(Ent self) { SetAnimofs(self, AnimEelEelswim1, 6, EelRun1); self.Skin = 5; EelMelee(self); }

    internal static void EelAttack11(Ent self)
    {
        SetAnimofs(self, AnimEelEelswim1, 5, EelAttack12);
        self.Effects = EfBrightlight;
        self.Skin = 4;
        AiCharge(self, 8);
        EelPitchChange(self);
    }

    internal static void EelAttack10(Ent self)
    {
        SetAnimofs(self, AnimEelEelswim1, 4, EelAttack11);
        self.Skin = 3;
        AiCharge(self, 8);
        EelPitchChange(self);
    }

    internal static void EelAttack9(Ent self)
    {
        SetAnimofs(self, AnimEelEelswim1, 3, EelAttack10);
        self.Skin = 2;
        AiCharge(self, 8);
        EelPitchChange(self);
    }

    internal static void EelAttack8(Ent self)
    {
        SetAnimofs(self, AnimEelEelswim1, 2, EelAttack9);
        self.Effects = EfDimlight;
        self.Skin = 1;
        AiCharge(self, 8);
        EelPitchChange(self);
        PlaySound(self, ChWeaponSingle, "eel/eatt1.wav", 1, AttnNorm);
    }

    internal static void EelAttack7(Ent self) { SetAnimofs(self, AnimEelEelswim1, 1, EelAttack8); AiCharge(self, 8); EelPitchChange(self); }
    internal static void EelAttack6(Ent self) { SetAnimofs(self, AnimEelEelswim1, 6, EelAttack7); AiCharge(self, 8); EelPitchChange(self); }
    internal static void EelAttack5(Ent self) { SetAnimofs(self, AnimEelEelswim1, 5, EelAttack6); AiCharge(self, 8); EelPitchChange(self); }
    internal static void EelAttack4(Ent self) { SetAnimofs(self, AnimEelEelswim1, 4, EelAttack5); AiCharge(self, 8); EelPitchChange(self); }
    internal static void EelAttack3(Ent self) { SetAnimofs(self, AnimEelEelswim1, 3, EelAttack4); AiCharge(self, 8); EelPitchChange(self); }
    internal static void EelAttack2(Ent self) { SetAnimofs(self, AnimEelEelswim1, 2, EelAttack3); AiCharge(self, 8); EelPitchChange(self); }
    internal static void EelAttack1(Ent self) { SetAnimofs(self, AnimEelEelswim1, 1, EelAttack2); AiCharge(self, 8); EelPitchChange(self); }
    internal static void EelDeath16(Ent self) { SetAnimofs(self, AnimEelEeldth1, 10, EelDeath16); CorpseThink(self); }
    internal static void EelDeath15(Ent self) { SetAnimofs(self, AnimEelEeldth1, 9, EelDeath16); }
    internal static void EelDeath14(Ent self) { SetAnimofs(self, AnimEelEeldth1, 8, EelDeath15); }
    internal static void EelDeath13(Ent self) { SetAnimofs(self, AnimEelEeldth1, 7, EelDeath14); }
    internal static void EelDeath12(Ent self) { SetAnimofs(self, AnimEelEeldth1, 6, EelDeath13); }
    internal static void EelDeath11(Ent self) { SetAnimofs(self, AnimEelEeldth1, 5, EelDeath12); }
    internal static void EelDeath10(Ent self) { SetAnimofs(self, AnimEelEeldth1, 4, EelDeath11); }
    internal static void EelDeath9(Ent self) { SetAnimofs(self, AnimEelEeldth1, 3, EelDeath10); }
    internal static void EelDeath8(Ent self) { SetAnimofs(self, AnimEelEeldth1, 2, EelDeath9); }
    internal static void EelDeath7(Ent self) { SetAnimofs(self, AnimEelEeldth1, 1, EelDeath8); }
    internal static void EelDeath6(Ent self) { SetAnimofs(self, AnimEelEeldth1, 2, EelDeath7); }
    internal static void EelDeath5(Ent self) { SetAnimofs(self, AnimEelEeldth1, 3, EelDeath6); }
    internal static void EelDeath4(Ent self) { SetAnimofs(self, AnimEelEeldth1, 4, EelDeath5); }
    internal static void EelDeath3(Ent self) { SetAnimofs(self, AnimEelEeldth1, 3, EelDeath4); }
    internal static void EelDeath2(Ent self) { SetAnimofs(self, AnimEelEeldth1, 2, EelDeath3); }

    internal static void EelDeath1(Ent self)
    {
        SetAnimofs(self, AnimEelEeldth1, 1, EelDeath2);
        self.Skin = 0;
        self.Effects = 0;
        PlaySound(self, ChVoice, "eel/edie3r.wav", 1, AttnNorm);
        self.Solid = SolidNot;
    }

    internal static void EelDeath(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        self.Flags |= FlSwim;
        SetSize(self, Vector3.Zero, Vector3.Zero);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                self.Skin = 0;
                self.Effects = 0;
                ThrowGib(self, inflictor, "progs/eelgib.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        EelDeath1(self);
    }

    internal static void EelPain7(Ent self) { SetAnimofs(self, AnimEelEeldth1, 1, EelRun1); }
    internal static void EelPain6(Ent self) { SetAnimofs(self, AnimEelEeldth1, 2, EelPain7); }
    internal static void EelPain5(Ent self) { SetAnimofs(self, AnimEelEeldth1, 3, EelPain6); }
    internal static void EelPain4(Ent self) { SetAnimofs(self, AnimEelEeldth1, 4, EelPain5); }
    internal static void EelPain3(Ent self) { SetAnimofs(self, AnimEelEeldth1, 3, EelPain4); }
    internal static void EelPain2(Ent self) { SetAnimofs(self, AnimEelEeldth1, 2, EelPain3); }

    internal static void EelPain1(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        SetAnimofs(self, AnimEelEeldth1, 1, EelPain2);
        self.PainFinished = Time + 1;
        PlaySound(self, ChVoice, "eel/epain3.wav", 1, AttnNorm);
        self.Skin = 0;
    }

    internal static void SpawnMonsterEel(Ent self) { MonsterStart(self, true, Monsters.Eel); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Delay = Time + Random() * 6;
        actor.Weapon = 0;
        actor.Health = 60;
        actor.Gibhealth = -12;
        actor.ThStand = EelStand1;
        actor.ThWalk = EelWalk1;
        actor.ThRun = EelRun1;
        actor.ThDie = EelDeath;
        actor.ThPain = EelPain1;
        actor.ThMelee = EelAttack1;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "eel/eelc5.wav", 1, AttnNorm);
        return true;
    }
}
