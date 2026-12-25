#nullable disable warnings
// Converted from common/monsters/monster/magmacube.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class MagmacubeScript
{
    internal const int AnimMagmacubePain = 32;

    internal static void MagmacubeHop(Ent self, float dist, float distz)
    {
        FixedMakeVectors(self.Angles);
        if (self.Enemy)
        {
            if (VLen(self.Enemy.Origin - self.Origin) >= 150)
            {
                dist *= Max(0.33f, (Random() * self.Scale));
                distz *= Max(0.33f, (Random() * self.Scale));
            }
            else
            {
                dist *= 0.33f;
                distz *= 0.33f;
            }
        }
        Vector3 dir = v_forward * dist + v_up * distz;
        UnsetOnGround(self);
        self.Velocity = dir;
        if (self.MagmacubeSize >= 3)
        {
            float r = Random();
            if (r < 0.2f)
                PlaySound(self, ChVoice, "magmacube/small1.wav", 1, AttnNorm);
            else if (r < 0.4f)
                PlaySound(self, ChVoice, "magmacube/small2.wav", 1, AttnNorm);
            else if (r < 0.6f)
                PlaySound(self, ChVoice, "magmacube/small3.wav", 1, AttnNorm);
            else if (r < 0.8f)
                PlaySound(self, ChVoice, "magmacube/small4.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "magmacube/small5.wav", 1, AttnNorm);
        }
        else
        {
            float r = Random();
            if (r < 0.25f)
                PlaySound(self, ChVoice, "magmacube/big1.wav", 1, AttnNorm);
            else if (r < 0.5f)
                PlaySound(self, ChVoice, "magmacube/big2.wav", 1, AttnNorm);
            else if (r < 0.75f)
                PlaySound(self, ChVoice, "magmacube/big3.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "magmacube/big4.wav", 1, AttnNorm);
        }
    }

    internal static void MagmacubeStand(Ent self) { SetAnim(self, 0, MagmacubeStand); AiStand(self); }

    internal static void MagmacubeWalk3(Ent self)
    {
        SetAnim(self, 5, MagmacubeWalk3);
        if (IsOnGround(self))
            SetThink(self, MagmacubeWalk1);
    }

    internal static void MagmacubeWalk2(Ent self) { SetAnim(self, 3, MagmacubeWalk3); MagmacubeHop(self, 150, 150); }
    internal static void MagmacubeWalk1(Ent self) { SetAnim(self, 0, MagmacubeWalk2); AiWalk(self, 0); self.Nextthink = Time + 1 * self.Scale; }

    internal static void MagmacubeRun3(Ent self)
    {
        SetAnim(self, 5, MagmacubeRun3);
        if (IsOnGround(self))
            SetThink(self, MagmacubeRun1);
    }

    internal static void MagmacubeRun2(Ent self) { SetAnim(self, 3, MagmacubeRun3); MagmacubeHop(self, 400, 500); }

    internal static void MagmacubeRun1(Ent self)
    {
        SetAnim(self, 0, MagmacubeRun2);
        AiRun(self, 0);
        AiFace(self);
        self.Nextthink = Time + 1 * self.Scale;
    }

    internal static void MagmacubePain6(Ent self)
    {
        SetAnimofs(self, AnimMagmacubePain, 5, MagmacubeRun1);
        self.Colormod = self.Charmed ? V(0, 1, 0) : V(1, 1, 1);
        self.Glowmod = self.Colormod;
    }

    internal static void MagmacubePain5(Ent self) { SetAnimofs(self, AnimMagmacubePain, 5, MagmacubePain6); }

    internal static void MagmacubePain4(Ent self)
    {
        SetAnimofs(self, AnimMagmacubePain, 4, MagmacubePain5);
        self.Colormod = V(1, 0.8f, 0.8f);
        self.Glowmod = self.Colormod;
    }

    internal static void MagmacubePain3(Ent self) { SetAnimofs(self, AnimMagmacubePain, 3, MagmacubePain4); }

    internal static void MagmacubePain2(Ent self)
    {
        SetAnimofs(self, AnimMagmacubePain, 2, MagmacubePain3);
        AiPain(self, 6);
        self.Colormod = V(1, 0.6f, 0.6f);
        self.Glowmod = self.Colormod;
    }

    internal static void MagmacubePain1(Ent self) { SetAnimofs(self, AnimMagmacubePain, 1, MagmacubePain2); AiPain(self, 6); }

    internal static void MagmacubePain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (self.MagmacubeSize >= 3)
        {
            float r = Random();
            if (r < 0.2f)
                PlaySound(self, ChVoice, "magmacube/small1.wav", 1, AttnNorm);
            else if (r < 0.4f)
                PlaySound(self, ChVoice, "magmacube/small2.wav", 1, AttnNorm);
            else if (r < 0.6f)
                PlaySound(self, ChVoice, "magmacube/small3.wav", 1, AttnNorm);
            else if (r < 0.8f)
                PlaySound(self, ChVoice, "magmacube/small4.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "magmacube/small5.wav", 1, AttnNorm);
        }
        else
        {
            float r = Random();
            if (r < 0.25f)
                PlaySound(self, ChVoice, "magmacube/big1.wav", 1, AttnNorm);
            else if (r < 0.5f)
                PlaySound(self, ChVoice, "magmacube/big2.wav", 1, AttnNorm);
            else if (r < 0.75f)
                PlaySound(self, ChVoice, "magmacube/big3.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "magmacube/big4.wav", 1, AttnNorm);
        }
        self.PainFinished = Time + 0.5f;
        self.Colormod = V(1, 0.9f, 0.9f);
        self.Glowmod = self.Colormod;
        SetThink(self, MagmacubePain1);
        self.Nextthink = Time;
    }

    internal static void MagmacubeSplit(Ent self, Vector3 org)
    {
        QuakeMonsterScript? mon = self.Monsterdef is not null ? self.Monsterdef : Monsters.MagmaCube;
        Ent monster = SpawnEntity("monster");
        monster.MagmacubeSize = self.MagmacubeSize + 1;
        MinionSpawn(self, org, monster, mon);
        monster.Nextthink = Time + Random() * 1;
    }

    internal static Vector3 MagmacubeRandompos(Ent self)
    {
        Vector3 mypos = self.Origin + RandomVec() * 16;
        mypos.Z = self.Origin.Z;
        TraceLine(self.Origin, mypos, MoveNomonsters, self);
        return trace_endpos;
    }

    internal static void MagmacubeVanish(Ent self)
    {
        if (self.MagmacubeSize > 0 && self.MagmacubeSize < 3)
        {
            self.Colormod = V(1, 1, 1);
            self.Glowmod = self.Colormod;
            MagmacubeSplit(self, MagmacubeRandompos(self));
            MagmacubeSplit(self, MagmacubeRandompos(self));
            if (Random() < 0.5f)
                MagmacubeSplit(self, MagmacubeRandompos(self));
        }
        SendEffect(QuakeEffectId.SmokeRing, self.Origin, V(0, 0, 80), 1);
        Delete(self);
    }

    internal static void MagmacubeDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        if (self.MagmacubeSize >= 3)
        {
            float r = Random();
            if (r < 0.2f)
                PlaySound(self, ChVoice, "magmacube/small1.wav", 1, AttnNorm);
            else if (r < 0.4f)
                PlaySound(self, ChVoice, "magmacube/small2.wav", 1, AttnNorm);
            else if (r < 0.6f)
                PlaySound(self, ChVoice, "magmacube/small3.wav", 1, AttnNorm);
            else if (r < 0.8f)
                PlaySound(self, ChVoice, "magmacube/small4.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "magmacube/small5.wav", 1, AttnNorm);
        }
        else
        {
            float r = Random();
            if (r < 0.25f)
                PlaySound(self, ChVoice, "magmacube/big1.wav", 1, AttnNorm);
            else if (r < 0.5f)
                PlaySound(self, ChVoice, "magmacube/big2.wav", 1, AttnNorm);
            else if (r < 0.75f)
                PlaySound(self, ChVoice, "magmacube/big3.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "magmacube/big4.wav", 1, AttnNorm);
        }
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
        self.Solid = SolidNot;
        McmonsterDie(self, null);
    }

    internal static void MagmacubeTouch(Ent self, Ent toucher)
    {
        if (self.Health <= 0 || (self.Takedamage == 0))
            return;
        if (toucher.Monsterdef == self.Monsterdef)
            return;
        if (!DamageValidTarget(toucher, self))
            return;
        if (toucher.Takedamage != 0 && toucher.PainFinished < Time)
        {
            float ldmg = (20 * self.Scale) * Random();
            TDamage(toucher, self, self, ldmg, DeathType.Magmacube);
            float burntime = Floor(self.Scale + 2 + 2 * Random());
            float curtime = StatusTime(QuakeStatusEffectId.Burning, toucher);
            if ((Time + burntime) > curtime)
                StatusApply(QuakeStatusEffectId.Burning, toucher, Time + burntime, 0);
        }
    }

    internal static void SpawnMonsterMagmacube(Ent self) { MonsterStart(self, true, Monsters.MagmaCube); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.YawSpeed = 90;
        if (actor.MagmacubeSize == 0)
        {
            float r = Random();
            if (r < 0.33f)
                actor.MagmacubeSize = 1;
            else if (r < 0.66f)
                actor.MagmacubeSize = 2;
            else
                actor.MagmacubeSize = 3;
        }
        actor.Scale = 1 / actor.MagmacubeSize;
        SetSize(actor, self.Mins * actor.Scale, self.Maxs * actor.Scale);
        actor.Solid = SolidCorpse;
        actor.Glowmod = actor.Colormod;
        actor.Health = 70 * actor.Scale;
        actor.ThStand = MagmacubeStand;
        actor.ThWalk = MagmacubeWalk1;
        actor.ThRun = MagmacubeRun1;
        actor.ThPain = MagmacubePain;
        actor.ThDie = MagmacubeDie;
        SetTouch(actor, MagmacubeTouch);
        return true;
    }
}
