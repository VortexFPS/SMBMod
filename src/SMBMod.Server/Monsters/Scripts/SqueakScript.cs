#nullable disable warnings
// Converted from common/monsters/monster/squeak.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class SqueakScript
{
    internal const int AnimSqueakWalk = 0;

    internal static void SqueakIdleSound(Ent self)
    {
        if (Time >= self.IdleFinished && Random() < 0.05f)
        {
            self.IdleFinished = Time + 2;
            float r = Random();
            if (r < 0.33f)
                PlaySound(self, ChVoice, "squeak/hunt1.wav", 1, AttnNorm);
            else if (r < 0.66f)
                PlaySound(self, ChVoice, "squeak/hunt2.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "squeak/hunt3.wav", 1, AttnNorm);
        }
    }

    internal static void SqueakMoveframe(Ent self)
    {
        self.Walkframe += 1;
        if (self.Walkframe < AnimSqueakWalk || self.Walkframe > 8)
            self.Walkframe = AnimSqueakWalk;
        if (Mod(self.Walkframe, 3) != 0)
            MonsterFootstep(self, false);
        SqueakIdleSound(self);
    }

    internal static void SqueakIdle1(Ent self) { SetAnim(self, AnimSqueakWalk, SqueakIdle1); SqueakIdleSound(self); AiStand(self); }
    internal static void SqueakWalk1(Ent self) { SqueakMoveframe(self); SetAnim(self, self.Walkframe, SqueakWalk1); AiWalk(self, 4); }
    internal static void SqueakRun1(Ent self) { SqueakMoveframe(self); SetAnim(self, self.Walkframe, SqueakRun1); AiRun(self, 14); }

    internal static void SqueakPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (Time < self.PainFinished)
            return;
        PlaySound(self, ChVoice, "squeak/hunt1.wav", 1, AttnNorm);
        self.PainFinished = Time + 1;
    }

    internal static void SqueakDie6(Ent self) { SetAnim(self, AnimSqueakWalk, SqueakDie6); TeWizspike(self.Origin); self.Health = 0; Delete(self); }
    internal static void SqueakDie5(Ent self) { SetAnim(self, AnimSqueakWalk, SqueakDie6); }
    internal static void SqueakDie4(Ent self) { SetAnim(self, AnimSqueakWalk, SqueakDie5); }
    internal static void SqueakDie3(Ent self) { SetAnim(self, AnimSqueakWalk, SqueakDie4); }
    internal static void SqueakDie2(Ent self) { SetAnim(self, AnimSqueakWalk, SqueakDie3); }
    internal static void SqueakDie1(Ent self) { SetAnim(self, AnimSqueakWalk, SqueakDie2); self.Solid = SolidNot; }

    internal static void SqueakDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        if (inflictor == self)
            return;
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "squeak/die.wav", 1, AttnNorm);
                TeWizspike(self.Origin);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "squeak/die.wav", 1, AttnNorm);
        SqueakDie1(self);
    }

    internal static void SSqueakexplode12(Ent self) { SetAnim(self, 11, Delete); }
    internal static void SSqueakexplode11(Ent self) { SetAnim(self, 10, SSqueakexplode12); }
    internal static void SSqueakexplode10(Ent self) { SetAnim(self, 9, SSqueakexplode11); }
    internal static void SSqueakexplode9(Ent self) { SetAnim(self, 8, SSqueakexplode10); }
    internal static void SSqueakexplode8(Ent self) { SetAnim(self, 7, SSqueakexplode9); }
    internal static void SSqueakexplode7(Ent self) { SetAnim(self, 6, SSqueakexplode8); }
    internal static void SSqueakexplode6(Ent self) { SetAnim(self, 5, SSqueakexplode7); }
    internal static void SSqueakexplode5(Ent self) { SetAnim(self, 4, SSqueakexplode6); }
    internal static void SSqueakexplode4(Ent self) { SetAnim(self, 3, SSqueakexplode5); }
    internal static void SSqueakexplode3(Ent self) { SetAnim(self, 2, SSqueakexplode4); }
    internal static void SSqueakexplode2(Ent self) { SetAnim(self, 1, SSqueakexplode3); }
    internal static void SSqueakexplode1(Ent self) { SetAnim(self, 0, SSqueakexplode2); }

    internal static void SqueakExplode(Ent self)
    {
        Ent attacker = self.Owner ? self.Owner : self;
        TRadiusDamage(self, attacker, 130, DeathType.Squeak, self);
        PlaySound(self, ChVoice, "squeak/blast.wav", 1, AttnNorm);
        Ent newmis = SpawnEntity();
        SetMovetype(newmis, MovetypeNone);
        newmis.Solid = SolidNot;
        SetModel(newmis, "progs/s_squeak_explode.spr");
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        SetOrigin(newmis, Findbetterlocation(self.Origin, 8));
        SSqueakexplode1(newmis);
        Killed(self, self, self, DeathType.Squeak);
        SetThink(self, Delete);
        self.Nextthink = Time;
    }

    internal static void SpawnMonsterSqueak(Ent self) { MonsterStart(self, true, Monsters.Squeak); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 50;
        actor.ThPain = SqueakPain;
        actor.ThDie = SqueakDie;
        actor.Steptype = FsTypelight;
        actor.ThStand = SqueakIdle1;
        actor.ThWalk = SqueakWalk1;
        actor.ThRun = SqueakRun1;
        actor.ThMelee = SqueakExplode;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "squeak/deploy.wav", 1, AttnNorm);
        return true;
    }
}
