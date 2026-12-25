#nullable disable warnings
// Converted from common/monsters/monster/mcslime.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class McslimeScript
{
    internal const int AnimSlime = 0;

    internal static void McslimeHop(Ent self, float dist, float distz)
    {
        FixedMakeVectors(self.Angles);
        Vector3 dir = v_forward * dist + v_up * distz;
        UnsetOnGround(self);
        self.Velocity = dir;
        if (self.SlimeSize >= 3)
        {
            float r = Random();
            if (r < 0.2f)
                PlaySound(self, ChVoice, "slime/small1.wav", 1, AttnNorm);
            else if (r < 0.4f)
                PlaySound(self, ChVoice, "slime/small2.wav", 1, AttnNorm);
            else if (r < 0.6f)
                PlaySound(self, ChVoice, "slime/small3.wav", 1, AttnNorm);
            else if (r < 0.8f)
                PlaySound(self, ChVoice, "slime/small4.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "slime/small5.wav", 1, AttnNorm);
        }
        else
        {
            float r = Random();
            if (r < 0.25f)
                PlaySound(self, ChVoice, "slime/big1.wav", 1, AttnNorm);
            else if (r < 0.5f)
                PlaySound(self, ChVoice, "slime/big2.wav", 1, AttnNorm);
            else if (r < 0.75f)
                PlaySound(self, ChVoice, "slime/big3.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "slime/big4.wav", 1, AttnNorm);
        }
    }

    internal static void SlimeStand(Ent self) { SetAnim(self, AnimSlime, SlimeStand); AiStand(self); }

    internal static void SlimeWalk3(Ent self)
    {
        SetAnim(self, AnimSlime, SlimeWalk3);
        if (IsOnGround(self))
            SetThink(self, SlimeWalk1);
    }

    internal static void SlimeWalk2(Ent self) { SetAnim(self, AnimSlime, SlimeWalk3); McslimeHop(self, 150, 150); }
    internal static void SlimeWalk1(Ent self) { SetAnim(self, AnimSlime, SlimeWalk2); AiWalk(self, 0); self.Nextthink = Time + 1 * self.Scale; }

    internal static void SlimeRun3(Ent self)
    {
        SetAnim(self, AnimSlime, SlimeRun3);
        if (IsOnGround(self))
            SetThink(self, SlimeRun1);
    }

    internal static void SlimeRun2(Ent self) { SetAnim(self, AnimSlime, SlimeRun3); McslimeHop(self, 200, 150); }

    internal static void SlimeRun1(Ent self)
    {
        SetAnim(self, AnimSlime, SlimeRun2);
        AiRun(self, 0);
        AiFace(self);
        self.Nextthink = Time + 1 * self.Scale;
    }

    internal static void SlimePain6(Ent self) { SetAnim(self, AnimSlime, SlimeRun1); self.Colormod = self.Charmed ? V(0, 1, 0) : V(1, 1, 1); }
    internal static void SlimePain5(Ent self) { SetAnim(self, AnimSlime, SlimePain6); }
    internal static void SlimePain4(Ent self) { SetAnim(self, AnimSlime, SlimePain5); self.Colormod = V(1, 0.8f, 0.8f); }
    internal static void SlimePain3(Ent self) { SetAnim(self, AnimSlime, SlimePain4); }
    internal static void SlimePain2(Ent self) { SetAnim(self, AnimSlime, SlimePain3); AiPain(self, 6); self.Colormod = V(1, 0.6f, 0.6f); }
    internal static void SlimePain1(Ent self) { SetAnim(self, AnimSlime, SlimePain2); AiPain(self, 6); }

    internal static void McslimePain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (self.SlimeSize >= 3)
        {
            float r = Random();
            if (r < 0.2f)
                PlaySound(self, ChVoice, "slime/small1.wav", 1, AttnNorm);
            else if (r < 0.4f)
                PlaySound(self, ChVoice, "slime/small2.wav", 1, AttnNorm);
            else if (r < 0.6f)
                PlaySound(self, ChVoice, "slime/small3.wav", 1, AttnNorm);
            else if (r < 0.8f)
                PlaySound(self, ChVoice, "slime/small4.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "slime/small5.wav", 1, AttnNorm);
        }
        else
        {
            float r = Random();
            if (r < 0.25f)
                PlaySound(self, ChVoice, "slime/big1.wav", 1, AttnNorm);
            else if (r < 0.5f)
                PlaySound(self, ChVoice, "slime/big2.wav", 1, AttnNorm);
            else if (r < 0.75f)
                PlaySound(self, ChVoice, "slime/big3.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "slime/big4.wav", 1, AttnNorm);
        }
        self.PainFinished = Time + 0.5f;
        self.Colormod = V(1, 0.9f, 0.9f);
        SetThink(self, SlimePain1);
        self.Nextthink = Time;
    }

    internal static void McslimeSplit(Ent self, Vector3 org)
    {
        QuakeMonsterScript? mon = self.Monsterdef is not null ? self.Monsterdef : Monsters.MCSlime;
        Ent monster = SpawnEntity("monster");
        monster.SlimeSize = self.SlimeSize + 1;
        MinionSpawn(self, org, monster, mon);
        monster.Nextthink = Time + Random() * 1;
    }

    internal static Vector3 McslimeRandompos(Ent self)
    {
        Vector3 mypos = self.Origin + RandomVec() * 16;
        mypos.Z = self.Origin.Z;
        TraceLine(self.Origin, mypos, MoveNomonsters, self);
        return trace_endpos;
    }

    internal static void McslimeDeadsplit(Ent self)
    {
        if (self.SlimeSize > 0 && self.SlimeSize < 3)
        {
            self.Colormod = V(1, 1, 1);
            McslimeSplit(self, McslimeRandompos(self));
            McslimeSplit(self, McslimeRandompos(self));
            if (Random() < 0.5f)
                McslimeSplit(self, McslimeRandompos(self));
        }
    }

    internal static void McslimeDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        if (killedType == KilledNormal && IsWorldDeath(deathtype))
            killedType = KilledGibbed;
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                SendEffect(QuakeEffectId.SmokeRing, self.Origin, V(0, 0, 80), 1);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        if (self.SlimeSize >= 3)
        {
            float r = Random();
            if (r < 0.2f)
                PlaySound(self, ChVoice, "slime/small1.wav", 1, AttnNorm);
            else if (r < 0.4f)
                PlaySound(self, ChVoice, "slime/small2.wav", 1, AttnNorm);
            else if (r < 0.6f)
                PlaySound(self, ChVoice, "slime/small3.wav", 1, AttnNorm);
            else if (r < 0.8f)
                PlaySound(self, ChVoice, "slime/small4.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "slime/small5.wav", 1, AttnNorm);
        }
        else
        {
            float r = Random();
            if (r < 0.25f)
                PlaySound(self, ChVoice, "slime/big1.wav", 1, AttnNorm);
            else if (r < 0.5f)
                PlaySound(self, ChVoice, "slime/big2.wav", 1, AttnNorm);
            else if (r < 0.75f)
                PlaySound(self, ChVoice, "slime/big3.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "slime/big4.wav", 1, AttnNorm);
        }
        self.Solid = SolidNot;
        McmonsterDie(self, McslimeDeadsplit);
    }

    internal static void McslimeTouch(Ent self, Ent toucher)
    {
        if (self.Health <= 0 || (self.Takedamage == 0))
            return;
        if (self.SlimeSize >= 3)
            return;
        if (toucher.Monsterdef == self.Monsterdef)
            return;
        if (!DamageValidTarget(toucher, self))
            return;
        if (toucher.Takedamage != 0 && toucher.PainFinished < Time)
        {
            float ldmg = (20 * self.Scale) * Random();
            TDamage(toucher, self, self, ldmg, DeathType.Mcslime);
            if (Random() < 0.5f)
                PlaySound(self, ChWeaponSingle, "slime/attack1.wav", 1, AttnNorm);
            else
                PlaySound(self, ChWeaponSingle, "slime/attack2.wav", 1, AttnNorm);
        }
    }

    internal static void SpawnMonsterMcslime(Ent self) { MonsterStart(self, true, Monsters.MCSlime); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.YawSpeed = 90;
        if (actor.SlimeSize == 0)
        {
            float r = Random();
            if (r < 0.33f)
                actor.SlimeSize = 1;
            else if (r < 0.66f)
                actor.SlimeSize = 2;
            else
                actor.SlimeSize = 3;
        }
        actor.Scale = 1 / actor.SlimeSize;
        SetSize(actor, self.Mins * actor.Scale, self.Maxs * actor.Scale);
        actor.Solid = SolidCorpse;
        actor.Health = 70 * actor.Scale;
        actor.ThStand = SlimeStand;
        actor.ThWalk = SlimeWalk1;
        actor.ThRun = SlimeRun1;
        actor.ThPain = McslimePain;
        actor.ThDie = McslimeDie;
        SetTouch(actor, McslimeTouch);
        return true;
    }
}
