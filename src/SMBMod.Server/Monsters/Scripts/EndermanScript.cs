#nullable disable warnings
// Converted from common/monsters/monster/enderman.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class EndermanScript
{
    internal const int AnimEndermanStand = 1;
    internal const int AnimEndermanWalk = 57;
    internal const int AnimEndermanAttack = 71;
    internal const int AnimEndermanDeath = 85;

    internal static void EndermanIdlesound(Ent self)
    {
        if (Time >= self.EndermanParticletime)
        {
            self.EndermanParticletime = Time + 0.1f;
            Vector3 offset = V(0, 0, 1);
            offset.Z *= (Random() * 64);
            if (self.Enemy)
                SendEffect(QuakeEffectId.EndermanAngry, self.Origin + offset + RandomVec() * 12, V(0, 0, 64), 1);
            else
                SendEffect(QuakeEffectId.Enderman, self.Origin + offset + RandomVec() * 12, Vector3.Zero, 1);
        }
        if (Time < self.PainFinished)
            return;
        if (Random() < 0.2f && Time >= self.IdleFinished)
        {
            self.IdleFinished = Time + 2;
            if (self.Enemy)
            {
                float r = Random();
                if (r < 0.25f)
                    PlaySound(self, ChVoice, "enderman/scream1.wav", 1, AttnNorm);
                else if (r < 0.5f)
                    PlaySound(self, ChVoice, "enderman/scream2.wav", 1, AttnNorm);
                else if (r < 0.75f)
                    PlaySound(self, ChVoice, "enderman/scream3.wav", 1, AttnNorm);
                else
                    PlaySound(self, ChVoice, "enderman/scream4.wav", 1, AttnNorm);
            }
            else
            {
                float r = Random();
                if (r < 0.25f)
                    PlaySound(self, ChVoice, "enderman/idle1.wav", 1, AttnIdle);
                else if (r < 0.5f)
                    PlaySound(self, ChVoice, "enderman/idle2.wav", 1, AttnIdle);
                else if (r < 0.75f)
                    PlaySound(self, ChVoice, "enderman/idle3.wav", 1, AttnIdle);
                else
                    PlaySound(self, ChVoice, "enderman/idle4.wav", 1, AttnIdle);
            }
        }
    }

    internal static void EndermanStand(Ent self)
    {
        self.Walkframe += 1;
        if (self.Walkframe < AnimEndermanStand || self.Walkframe > 54)
            self.Walkframe = AnimEndermanStand;
        EndermanIdlesound(self);
        SetAnim(self, self.Walkframe, EndermanStand);
        AiStand(self);
    }

    internal static void EndermanMoveframe(Ent self)
    {
        self.Walkframe += 1;
        if (self.Walkframe < AnimEndermanWalk || self.Walkframe >= 70)
            self.Walkframe = AnimEndermanWalk;
        EndermanIdlesound(self);
    }

    internal static void EndermanWalk(Ent self) { EndermanMoveframe(self); SetAnim(self, self.Walkframe, EndermanWalk); AiWalk(self, 8); }

    internal static void EndermanRun(Ent self)
    {
        EndermanMoveframe(self);
        SetAnim(self, self.Walkframe, EndermanRun);
        self.Nextthink = Time + 0.05f;
        AiRun(self, 15);
    }

    internal static void EndermanMelee(Ent self)
    {
        SetAnim(self, AnimEndermanAttack, EndermanRun);
        self.Nextthink = Time + 0.5f;
        AiFace(self);
        AiMelee(self, DeathType.Enderman, 110, false);
        self.AttackFinished = Time + 0.5f;
    }

    internal static void EndermanTeleport(Ent self)
    {
        Vector3 extrasize = V(1, 1, 1) * 600;
        Vector3 from = self.Origin;
        if (MoveToRandomLocationWithinBounds(self, self.Absmin - extrasize, self.Absmax + extrasize, DpcontentsSolid | DpcontentsCorpse | DpcontentsPlayerclip, DpcontentsSlime | DpcontentsLava | DpcontentsSky | DpcontentsBody | DpcontentsDonotenter, Q3surfaceflagSky, 20, 64, 256, true))
        {
            self.Mangle = V(0, 1, 0) * self.Angles.Y;
            self.Angles = Vector3.Zero;
            PlaySoundAt(World, from, ChTrigger, "enderman/portal.wav", 1, AttenNorm);
            PlaySoundAt(World, self.Origin, ChTrigger, "enderman/portal2.wav", 1, AttenNorm);
            TeTeleport(self.Origin);
            TeTeleport(from);
            UnsetOnGround(self);
            if (Random() < 0.5f)
                MinionSpawn(self, from, SpawnEntity("monster"), Monsters.Endermite);
        }
    }

    internal static void EndermanPain6(Ent self)
    {
        SetAnim(self, AnimEndermanStand, EndermanRun);
        self.Colormod = self.Charmed ? V(0, 1, 0) : V(1, 1, 1);
    }

    internal static void EndermanPain5(Ent self) { SetAnim(self, AnimEndermanStand, EndermanPain6); }
    internal static void EndermanPain4(Ent self) { SetAnim(self, AnimEndermanStand, EndermanPain5); self.Colormod = V(1, 0.8f, 0.8f); }
    internal static void EndermanPain3(Ent self) { SetAnim(self, AnimEndermanStand, EndermanPain4); }
    internal static void EndermanPain2(Ent self) { SetAnim(self, AnimEndermanStand, EndermanPain3); AiPain(self, 6); self.Colormod = V(1, 0.6f, 0.6f); }
    internal static void EndermanPain1(Ent self) { SetAnim(self, AnimEndermanStand, EndermanPain2); AiPain(self, 6); }

    internal static void EndermanPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        float r = Random();
        if (r < 0.25f)
            PlaySound(self, ChVoice, "enderman/hit1.wav", 1, AttnNorm);
        else if (r < 0.5f)
            PlaySound(self, ChVoice, "enderman/hit2.wav", 1, AttnNorm);
        else if (r < 0.75f)
            PlaySound(self, ChVoice, "enderman/hit3.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "enderman/hit4.wav", 1, AttnNorm);
        self.PainFinished = Time + 1;
        self.Colormod = V(1, 0.9f, 0.9f);
        EndermanTeleport(self);
        SetThink(self, EndermanPain1);
        self.Nextthink = Time;
    }

    internal static void EndermanVanish(Ent self) { SendEffect(QuakeEffectId.SmokeRing, self.Origin, V(0, 0, 80), 1); Delete(self); }
    internal static void EndermanDie7(Ent self) { SetAnimofs(self, AnimEndermanDeath, 7, EndermanVanish); self.Nextthink = Time + 0.7f; }
    internal static void EndermanDie6(Ent self) { SetAnimofs(self, AnimEndermanDeath, 6, EndermanDie7); }
    internal static void EndermanDie5(Ent self) { SetAnimofs(self, AnimEndermanDeath, 5, EndermanDie6); }
    internal static void EndermanDie4(Ent self) { SetAnimofs(self, AnimEndermanDeath, 4, EndermanDie5); }
    internal static void EndermanDie3(Ent self) { SetAnimofs(self, AnimEndermanDeath, 3, EndermanDie4); }
    internal static void EndermanDie2(Ent self) { SetAnimofs(self, AnimEndermanDeath, 2, EndermanDie3); }
    internal static void EndermanDie1(Ent self) { SetAnimofs(self, AnimEndermanDeath, 1, EndermanDie2); self.Solid = SolidNot; }

    internal static void EndermanDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        PlaySound(self, ChVoice, "enderman/death.wav", 1, AttnNorm);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                self.Colormod = V(1, 1, 1);
                ThrowGib(self, inflictor, "progs/h_enderman.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        self.Colormod = V(1, 0.6f, 0.6f);
        EndermanDie1(self);
    }

    internal static void SpawnMonsterEnderman(Ent self) { MonsterStart(self, true, Monsters.Enderman); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Spawnflags |= SpawnflagNearsighted;
        actor.YawSpeed = 90;
        actor.Health = 200;
        actor.Gibhealth = -55;
        actor.ThStand = EndermanStand;
        actor.ThWalk = EndermanWalk;
        actor.ThRun = EndermanRun;
        actor.ThPain = EndermanPain;
        actor.ThDie = EndermanDie;
        actor.ThMelee = EndermanMelee;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        if (Random() < 0.25f)
            PlaySound(actor, ChVoice, "enderman/stare.wav", 1, AttnNorm);
        return true;
    }
}
