#nullable disable warnings
// Converted from common/monsters/monster/slime.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class SlimeScript
{
    internal const int ClipgroupSlime = 25;
    internal const int MonSlimeUmbrella = 1 << (1);
    internal const int SlimeNormal = 0;
    internal const int SlimeUmbrella = 1;
    internal const int SlimeRainbow = 2;
    internal const int SlimeMother = 3;
    internal const int SlimeBaby = 4;
    internal const int SlimePinky = 5;

    internal static void SlimeHop(Ent self)
    {
        float dist = Bound(100, Random() * 700, 500);
        FixedMakeVectors(self.Angles);
        Vector3 dir = v_forward * dist + v_up * (dist * 0.6f);
        UnsetOnGround(self);
        self.Velocity = dir;
    }

    internal static void SlimeFrame(Ent self)
    {
        self.Nextthink = Time + 0.1f;
        float cont = PointContents(self.Origin);
        if (cont == ContentWater || cont == ContentLava || cont == ContentSlime)
        {
            float uforce = 15;
            self.Velocity = self.Velocity with { Z = self.Velocity.Z + 100 };
            if (self.Velocity.Z > 0)
                self.Velocity = self.Velocity with { Z = self.Velocity.Z * (1 - uforce * FrameTime) };
            if (Random() < 0.1f)
            {
                UnsetOnGround(self);
                float oldz = self.Velocity.Z;
                self.Velocity = RandomVec() * 75;
                self.Velocity = self.Velocity with { Z = oldz + (Random() * 300) };
            }
        }
        if (self.State == 2)
        {
            self.Frame = 76;
            if (!IsOnGround(self))
                return;
            self.State = 1;
            if (self.Variant == SlimeRainbow)
                self.Frame = 100;
        }
        Vector3 anim = Vector3.Zero;
        if (self.State == 1)
            anim = V(30, 108, 0);
        else if (self.State == 3)
            anim = V(62, 108, 0);
        else if (self.Enemy)
            anim = V(109, 127, 0);
        else
            anim = V(0, 29, 0);
        self.Frame += 1;
        if (self.State != 0 && self.Frame == 76)
        {
            SlimeHop(self);
            self.State = 2;
            return;
        }
        if (self.Frame < anim.X)
            self.Frame = anim.X;
        else if (self.Frame > anim.Y)
        {
            self.Frame = anim.X;
            if (self.State == 1)
                self.State = 3;
            else
                self.State = 1;
        }
        if (self.Enemy)
            AiRun(self, 0);
        else
            AiWalk(self, 0);
    }

    internal static void SlimePain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        self.PainFinished = Time + 0.1f;
        PlaySound(self, ChVoice, "eoc/pain.wav", 1, AttnNorm);
    }

    internal static void SlimeSplit(Ent self, Vector3 org)
    {
        QuakeMonsterScript? mon = self.Monsterdef is not null ? self.Monsterdef : Monsters.Slime;
        Ent monster = SpawnEntity("monster");
        monster.Variant = SlimeBaby;
        MinionSpawn(self, org, monster, mon);
        monster.Nextthink = Time + Random() * 1;
        UnsetOnGround(monster);
        monster.Velocity = RandomVec() * 150;
        monster.Velocity = monster.Velocity with { Z = 25 + (Random() * 75) };
    }

    internal static Vector3 SlimeRandompos(Ent self)
    {
        Vector3 mypos = self.Origin + RandomVec() * 16;
        mypos.Z = self.Origin.Z;
        TraceLine(self.Origin, mypos, MoveNomonsters, self);
        return trace_endpos;
    }

    internal static void SlimeDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                break;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        if (self.Variant == SlimeMother)
        {
            SlimeSplit(self, SlimeRandompos(self));
            if (Random() < 0.5f)
                SlimeSplit(self, SlimeRandompos(self));
            if (Random() < 0.5f)
                SlimeSplit(self, SlimeRandompos(self));
        }
        PlaySound(self, ChVoice, "eoc/death.wav", 1, AttnNorm);
        SendEffect(QuakeEffectId.SmokeRing, self.Origin, V(0, 0, 80), 1);
        Delete(self);
    }

    internal static void SlimeTouch(Ent self, Ent toucher)
    {
        if (self.Health <= 0 || (self.Takedamage == 0))
            return;
        if (toucher.Monsterdef == self.Monsterdef)
            return;
        if (!DamageValidTarget(toucher, self))
            return;
        if (toucher.Takedamage != 0 && toucher.PainFinished < Time)
        {
            float ldmg = 20 * Random();
            TDamage(toucher, self, self, ldmg, DeathType.Slime);
        }
    }

    internal static void SpawnMonsterSlime(Ent self) { MonsterStart(self, true, Monsters.Slime); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if ((actor.Spawnflags & MonSlimeUmbrella) != 0)
            actor.Variant = SlimeUmbrella;
        if (actor.Variant == 0)
        {
            RandomSelectionInit();
            RandomSelectionAdd(SlimeNormal, 1, 1);
            RandomSelectionAdd(SlimeUmbrella, 0.2f, 1);
            RandomSelectionAdd(SlimeMother, 0.2f, 1);
            RandomSelectionAdd(SlimeRainbow, 0.05f, 1);
            RandomSelectionAdd(SlimePinky, 0.05f, 1);
            actor.Variant = RandomSelectionFloat;
        }
        if (actor.Clipgroup is null)
            actor.Clipgroup = ClipgroupSlime;
        actor.Health = 90;
        actor.ThStand = SlimeFrame;
        actor.ThWalk = SlimeFrame;
        actor.ThRun = SlimeFrame;
        actor.ThPain = SlimePain;
        actor.ThDie = SlimeDie;
        SetTouch(actor, SlimeTouch);
        switch (actor.Variant)
        {
            case SlimeNormal:
            {
                float r = Random();
                if (r < 0.2f)
                    actor.Skin = 0;
                else if (r < 0.4f)
                    actor.Skin = 1;
                else if (r < 0.6f)
                    actor.Skin = 5;
                else if (r < 0.8f)
                    actor.Skin = 6;
                else
                    actor.Skin = 7;
                actor.Scale = Bound(0.8f, Random() * 2, 1.5f);
                break;
            }
            case SlimeRainbow:
                actor.Skin = 2;
                actor.Scale = 3;
                SetSize(actor, self.Mins * 3, self.Maxs * 3);
                actor.Colormap = 1024 + 255;
                actor.Health = 500;
                break;
            case SlimeUmbrella:
                SetModel(actor, "progs/mon_slime_umbrella.mdl");
                SetSize(actor, self.Mins * 1.5f, self.Maxs * 1.5f);
                actor.Gravity = 0.5f;
                actor.Health = 150;
                actor.Scale = 1.5f;
                break;
            case SlimeBaby:
                actor.Skin = 8;
                actor.Scale = Bound(0.75f, Random() * 2, 1.2f);
                SetSize(actor, self.Mins * actor.Scale, self.Maxs * actor.Scale);
                break;
            case SlimeMother:
                actor.Skin = 3;
                actor.Scale = 2;
                actor.Health = 200;
                SetSize(actor, self.Mins * actor.Scale, self.Maxs * actor.Scale);
                break;
            case SlimePinky:
                actor.Skin = 4;
                actor.Scale = 0.5f;
                SetSize(actor, self.Mins * 0.5f, self.Maxs * 0.5f);
                actor.Health = 800;
                break;
        }
        return true;
    }
}
