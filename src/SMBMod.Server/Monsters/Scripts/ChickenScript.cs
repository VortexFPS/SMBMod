#nullable disable warnings
// Converted from common/monsters/monster/chicken.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class ChickenScript
{
    internal const int ChickenPitch = 150;

    internal static void ChickenBock(Ent self)
    {
        float n = Ceil(Random() * 6);
        switch (n)
        {
            case 1:
                PlaySound(self, ChVoice, "chicken/fire.wav", 1, AttnNorm, ChickenPitch, 0);
                break;
            case 2:
                PlaySound(self, ChVoice, "chicken/random1.wav", 1, AttnNorm, ChickenPitch, 0);
                break;
            case 3:
                PlaySound(self, ChVoice, "chicken/random2.wav", 1, AttnNorm, ChickenPitch, 0);
                break;
            case 4:
                PlaySound(self, ChVoice, "chicken/random3.wav", 1, AttnNorm, ChickenPitch, 0);
                break;
            case 5:
                PlaySound(self, ChVoice, "chicken/sight.wav", 1, AttnNorm, ChickenPitch, 0);
                break;
            default:
            case 6:
                PlaySound(self, ChVoice, "chicken/pickup.wav", 1, AttnNorm, ChickenPitch, 0);
                break;
        }
    }

    internal static void ChickenStand(Ent self) { SetAnim(self, 0, ChickenStand); AiStand(self); }
    internal static void ChickenWalk7(Ent self) { SetAnim(self, 17, ChickenWalk1); AiWalk(self, 8); }
    internal static void ChickenWalk6(Ent self) { SetAnim(self, 16, ChickenWalk7); AiWalk(self, 8); }
    internal static void ChickenWalk5(Ent self) { SetAnim(self, 15, ChickenWalk6); AiWalk(self, 8); }
    internal static void ChickenWalk4(Ent self) { SetAnim(self, 14, ChickenWalk5); AiWalk(self, 8); }
    internal static void ChickenWalk3(Ent self) { SetAnim(self, 13, ChickenWalk4); AiWalk(self, 8); }
    internal static void ChickenWalk2(Ent self) { SetAnim(self, 12, ChickenWalk3); AiWalk(self, 8); }

    internal static void ChickenWalk1(Ent self)
    {
        SetAnim(self, 11, ChickenWalk2);
        AiWalk(self, 8);
        if (Random() < 0.2f)
            ChickenBock(self);
    }

    internal static void ChickenPeck10(Ent self) { SetAnim(self, 10, ChickenRun1); }
    internal static void ChickenPeck9(Ent self) { SetAnim(self, 9, ChickenPeck10); }
    internal static void ChickenPeck8(Ent self) { SetAnim(self, 8, ChickenPeck9); AiMelee(self, DeathType.Chicken, 60, false); AiFace(self); }
    internal static void ChickenPeck7(Ent self) { SetAnim(self, 7, ChickenPeck8); AiMelee(self, DeathType.Chicken, 60, false); AiFace(self); }

    internal static void ChickenPeck6(Ent self)
    {
        SetAnim(self, 6, ChickenPeck7);
        AiMelee(self, DeathType.Chicken, 60, false);
        AiFace(self);
        PlaySound(self, ChVoice, "chicken/peck.wav", 1, AttenNorm);
    }

    internal static void ChickenPeck5(Ent self) { SetAnim(self, 5, ChickenPeck6); AiMelee(self, DeathType.Chicken, 60, false); AiFace(self); }
    internal static void ChickenPeck4(Ent self) { SetAnim(self, 4, ChickenPeck5); AiMelee(self, DeathType.Chicken, 60, false); AiFace(self); }

    internal static void ChickenPeck3(Ent self)
    {
        SetAnim(self, 3, ChickenPeck4);
        AiMelee(self, DeathType.Chicken, 60, false);
        PlaySound(self, ChVoice, "chicken/peck.wav", 1, AttenNorm);
    }

    internal static void ChickenPeck2(Ent self) { SetAnim(self, 2, ChickenPeck3); AiFace(self); }
    internal static void ChickenPeck1(Ent self) { SetAnim(self, 1, ChickenPeck2); AiFace(self); }

    internal static void ChickenGib(Ent self, Ent inflictor, bool dropgibs)
    {
        PlaySound(self, ChVoice, "chicken/chickdie.wav", 1, AttnNorm, ChickenPitch, 0);
        if (dropgibs)
        {
            float dm = -15;
            ThrowGib(self, inflictor, "progs/gib1.mdl", dm);
            ThrowGib(self, inflictor, "progs/gib1.mdl", dm);
            ThrowGib(self, inflictor, "progs/gib2.mdl", dm);
            ThrowGib(self, inflictor, "progs/gib3.mdl", dm);
        }
        SendEffect(QuakeEffectId.ChickenDie, self.Origin + V(0, 0, 16), Vector3.Zero, 1);
    }

    internal static void ChickenDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledSimplegib:
            case KilledGibbed:
                ChickenGib(self, inflictor, (killedType == KilledGibbed));
                Delete(self);
                return;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        ChickenGib(self, inflictor, true);
        Delete(self);
    }

    internal static void ChickenRun7(Ent self) { SetAnim(self, 17, ChickenRun1); AiRun(self, 15); }
    internal static void ChickenRun6(Ent self) { SetAnim(self, 16, ChickenRun7); AiRun(self, 15); }
    internal static void ChickenRun5(Ent self) { SetAnim(self, 15, ChickenRun6); AiRun(self, 15); }
    internal static void ChickenRun4(Ent self) { SetAnim(self, 14, ChickenRun5); AiRun(self, 15); }
    internal static void ChickenRun3(Ent self) { SetAnim(self, 13, ChickenRun4); AiRun(self, 15); }
    internal static void ChickenRun2(Ent self) { SetAnim(self, 12, ChickenRun3); AiRun(self, 15); }

    internal static void ChickenRun1(Ent self)
    {
        SetAnim(self, 11, ChickenRun2);
        AiRun(self, 15);
        if (Random() < 0.2f)
            ChickenBock(self);
    }

    internal static void SpawnMonsterChicken(Ent self) { MonsterStart(self, true, Monsters.Chicken); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 60;
        actor.ThStand = ChickenStand;
        actor.ThWalk = ChickenWalk1;
        actor.ThRun = ChickenRun1;
        actor.ThDie = ChickenDie;
        actor.ThMelee = ChickenPeck1;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "chicken/sight.wav", 1, AttnNorm, ChickenPitch, 0);
        return true;
    }
}
