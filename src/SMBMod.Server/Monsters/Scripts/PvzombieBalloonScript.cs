#nullable disable warnings
// Converted from common/monsters/monster/pvzombie_balloon.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class PvzombieBalloonScript
{
    internal const int AnimPvzBalloonFly = 0;
    internal const int AnimPvzBalloonDrop = 16;
    internal const int AnimPvzBalloonPain = 31;
    internal const int AnimPvzBalloonDeath = 41;

    internal static void PvzBalloonStand(Ent self)
    {
        self.Walkframe += 1;
        if (self.Walkframe > 15)
            self.Walkframe = 0;
        SetAnimofs(self, AnimPvzBalloonFly, self.Walkframe + 1, PvzBalloonStand);
        AiStand(self);
    }

    internal static void PvzBalloonWalk(Ent self)
    {
        self.Walkframe += 1;
        if (self.Walkframe > 15)
            self.Walkframe = 0;
        SetAnimofs(self, AnimPvzBalloonFly, self.Walkframe + 1, PvzBalloonWalk);
        AiWalk(self, 4);
        if (Random() < 0.075f)
        {
            if (Random() > 0.5f)
                PlaySound(self, ChVoice, "pvz/groan.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "pvz/groan3.wav", 1, AttnIdle);
        }
    }

    internal static void PvzBalloonRun(Ent self)
    {
        self.Walkframe += 1;
        if (self.Walkframe > 15)
            self.Walkframe = 0;
        SetAnimofs(self, AnimPvzBalloonFly, self.Walkframe + 1, PvzBalloonRun);
        AiRun(self, 4);
        if (Random() < 0.075f)
        {
            if (Random() > 0.5f)
                PlaySound(self, ChVoice, "pvz/groan.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "pvz/groan3.wav", 1, AttnIdle);
        }
    }

    internal static void PvzBalloonPain10(Ent self) { SetAnimofs(self, AnimPvzBalloonPain, 10, PvzBalloonRun); AiPainforward(self, 4); }
    internal static void PvzBalloonPain9(Ent self) { SetAnimofs(self, AnimPvzBalloonPain, 9, PvzBalloonPain10); AiPainforward(self, 4); }
    internal static void PvzBalloonPain8(Ent self) { SetAnimofs(self, AnimPvzBalloonPain, 8, PvzBalloonPain9); AiPainforward(self, 4); }
    internal static void PvzBalloonPain7(Ent self) { SetAnimofs(self, AnimPvzBalloonPain, 7, PvzBalloonPain8); AiPainforward(self, 4); }
    internal static void PvzBalloonPain6(Ent self) { SetAnimofs(self, AnimPvzBalloonPain, 6, PvzBalloonPain7); AiPainforward(self, 4); }
    internal static void PvzBalloonPain5(Ent self) { SetAnimofs(self, AnimPvzBalloonPain, 5, PvzBalloonPain6); AiPainforward(self, 4); }
    internal static void PvzBalloonPain4(Ent self) { SetAnimofs(self, AnimPvzBalloonPain, 4, PvzBalloonPain5); AiPainforward(self, 4); }
    internal static void PvzBalloonPain3(Ent self) { SetAnimofs(self, AnimPvzBalloonPain, 3, PvzBalloonPain4); AiPainforward(self, 4); }
    internal static void PvzBalloonPain2(Ent self) { SetAnimofs(self, AnimPvzBalloonPain, 2, PvzBalloonPain3); AiPainforward(self, 4); }
    internal static void PvzBalloonPain1(Ent self) { SetAnimofs(self, AnimPvzBalloonPain, 1, PvzBalloonPain2); AiPainforward(self, 4); }

    internal static void PvzBalloonPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        PlaySound(self, ChVoice, "pvz/groan2.wav", 1, AttnNorm);
        self.PainFinished = Time + 1;
    }

    internal static void PvzBalloonDeath(Ent self)
    {
        SetAnimofs(self, AnimPvzBalloonDeath, self.Walkframe + 1, PvzBalloonDeath);
        self.Walkframe += 1;
        if ((self.Walkframe + 1) == 34)
        {
            SetMovetype(self, MovetypeToss);
            self.Velocity = V(0, 0, -12);
            UnsetOnGround(self);
        }
        if (self.Walkframe >= 45)
        {
            self.Walkframe = 45;
            self.Nextthink = 0;
            SetThink(self, null);
            CorpseThink(self);
        }
    }

    internal static void PvzBalloonDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/grenbone.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/grenbone.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/grenbone.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/h_pvz_worker.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "pvz/groan4.wav", 1, AttnNorm);
        self.Solid = SolidNot;
        self.Flags |= FlFly;
        self.Walkframe = 0;
        PvzBalloonDeath(self);
    }

    internal static void PvzBalloonDrop15(Ent self)
    {
        SetAnimofs(self, AnimPvzBalloonDrop, 15, PvzBalloonDrop15);
        if (!IsOnGround(self))
            return;
        Ent body = SpawnEntity("monster");
        body.Skin = 1;
        body.Variant = PvzombieScript.PvzBalloon;
        MinionSpawn(self, self.Origin, body, Monsters.PvZombie);
        body.Flags &= ~FlClone;
        body.Flags &= ~FlMinion;
        Delete(self);
    }

    internal static void PvzBalloonDrop14(Ent self)
    {
        SetAnimofs(self, AnimPvzBalloonDrop, 14, PvzBalloonDrop15);
        UnsetOnGround(self);
        SetMovetype(self, MovetypeToss);
    }

    internal static void PvzBalloonDrop13(Ent self) { SetAnimofs(self, AnimPvzBalloonDrop, 13, PvzBalloonDrop14); }
    internal static void PvzBalloonDrop12(Ent self) { SetAnimofs(self, AnimPvzBalloonDrop, 12, PvzBalloonDrop13); }
    internal static void PvzBalloonDrop11(Ent self) { SetAnimofs(self, AnimPvzBalloonDrop, 11, PvzBalloonDrop12); }
    internal static void PvzBalloonDrop10(Ent self) { SetAnimofs(self, AnimPvzBalloonDrop, 10, PvzBalloonDrop11); }
    internal static void PvzBalloonDrop9(Ent self) { SetAnimofs(self, AnimPvzBalloonDrop, 9, PvzBalloonDrop10); }
    internal static void PvzBalloonDrop8(Ent self) { SetAnimofs(self, AnimPvzBalloonDrop, 8, PvzBalloonDrop9); }
    internal static void PvzBalloonDrop7(Ent self) { SetAnimofs(self, AnimPvzBalloonDrop, 7, PvzBalloonDrop8); }
    internal static void PvzBalloonDrop6(Ent self) { SetAnimofs(self, AnimPvzBalloonDrop, 6, PvzBalloonDrop7); }
    internal static void PvzBalloonDrop5(Ent self) { SetAnimofs(self, AnimPvzBalloonDrop, 5, PvzBalloonDrop6); }
    internal static void PvzBalloonDrop4(Ent self) { SetAnimofs(self, AnimPvzBalloonDrop, 4, PvzBalloonDrop5); }
    internal static void PvzBalloonDrop3(Ent self) { SetAnimofs(self, AnimPvzBalloonDrop, 3, PvzBalloonDrop4); }
    internal static void PvzBalloonDrop2(Ent self) { SetAnimofs(self, AnimPvzBalloonDrop, 2, PvzBalloonDrop3); }
    internal static void PvzBalloonDrop1(Ent self) { SetAnimofs(self, AnimPvzBalloonDrop, 1, PvzBalloonDrop2); }

    internal static bool PvZombieBalloonCheckAttack(Ent self)
    {
        Vector3 dist = Vec2(self.Enemy.Origin - self.Origin);
        if (VLen(dist) <= 200)
        {
            SetThink(self, PvzBalloonDrop1);
            self.Nextthink = Time;
            return true;
        }
        return false;
    }

    internal static void SpawnMonsterPvzombieBalloon(Ent self) { MonsterStart(self, true, Monsters.PvZombie); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (actor.Health == 0)
            actor.Health = 110;
        actor.Gibhealth = -40;
        actor.ThStand = PvzBalloonStand;
        actor.ThWalk = PvzBalloonWalk;
        actor.ThRun = PvzBalloonRun;
        actor.ThPain = PvzBalloonPain;
        actor.ThDie = PvzBalloonDie;
        actor.Checkattack = PvZombieBalloonCheckAttack;
        return true;
    }
}
