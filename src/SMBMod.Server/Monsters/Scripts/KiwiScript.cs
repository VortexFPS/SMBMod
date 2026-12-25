#nullable disable warnings
// Converted from common/monsters/monster/kiwi.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class KiwiScript
{
    internal static void KiwiStand1(Ent self) { SetAnim(self, 0, KiwiStand1); AiStand(self); }
    internal static void KiwiWalk2(Ent self) { SetAnim(self, 1, KiwiWalk1); AiWalk(self, 3); }
    internal static void KiwiWalk1(Ent self) { SetAnim(self, 0, KiwiWalk2); AiWalk(self, 3); }
    internal static void KiwiRun2(Ent self) { SetAnim(self, 1, KiwiRun1); AiRun(self, 6); }

    internal static void KiwiRun1(Ent self)
    {
        SetAnim(self, 0, KiwiRun2);
        AiRun(self, 6);
        if (Time >= self.IdleFinished)
        {
            self.IdleFinished = Time + 3 + (Random() * 3);
            if (self.Spawnsilent != 0)
            {
                float r = Random() * (Random() * 3);
                PlaySound(self, ChVoice, "kiwi/kiwi.wav", 1, AttnNorm, 100 / r, 0);
            }
            else
                PlaySound(self, ChVoice, "kiwi/kiwi.wav", 1, AttnNorm);
        }
    }

    internal static void KiwiPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (Time < self.PainFinished)
            return;
        SpawnBlood(self.Origin, V(0, 0, -5), 100, self);
        self.PainFinished = Time + 0.2f;
        float sndpitch = 100 / Bound(0.75f, Random() * 2, 1.25f);
        PlaySound(self, ChVoice, "kiwi/kiwi.wav", 1, AttnNorm, sndpitch, 0);
    }

    internal static void KiwiGib(Ent self, Ent inflictor)
    {
        PlaySound(self, ChVoice, "weapons/grape_impact.wav", 1, AttnNorm);
        TeWizspike(CenterOrViewOfs(self));
    }

    internal static void KiwiDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
            case KilledSimplegib:
                KiwiGib(self, inflictor);
                Delete(self);
                return;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        KiwiGib(self, inflictor);
        Delete(self);
    }

    internal static void SpawnMonsterKiwi(Ent self) { MonsterStart(self, true, Monsters.Kiwi); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 120;
        actor.ThStand = KiwiStand1;
        actor.ThWalk = KiwiWalk1;
        actor.ThRun = KiwiRun1;
        actor.ThDie = KiwiDie;
        actor.ThPain = KiwiPain;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "kiwi/kiwi.wav", 1, AttnNorm);
        actor.IdleFinished = Time + 3 + (Random() * 3);
        return true;
    }
}
