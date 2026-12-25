#nullable disable warnings
// Converted from common/monsters/monster/mczombie.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class MczombieScript
{
    internal const int AnimMczombieStand = 1;
    internal const int AnimMczombieWalk = 2;
    internal const int AnimMczombieDeath = 52;
    internal const int MczombieHusk = 1 << (1);

    internal static void MczombieIdlesound(Ent self)
    {
        if (Time < self.PainFinished)
            return;
        if (Random() < 0.2f && Time >= self.IdleFinished)
        {
            self.IdleFinished = Time + 2 + (Random() * 2);
            if (self.Skin == 1)
            {
                float r = Random();
                if (r < 0.33f)
                    PlaySound(self, ChVoice, "husk/idle1.wav", 1, AttnNorm);
                else if (r < 0.66f)
                    PlaySound(self, ChVoice, "husk/idle2.wav", 1, AttnNorm);
                else
                    PlaySound(self, ChVoice, "husk/idle3.wav", 1, AttnNorm);
            }
            else
            {
                float r = Random();
                if (r < 0.33f)
                    PlaySound(self, ChVoice, "mczombie/say1.wav", 1, AttnNorm);
                else if (r < 0.66f)
                    PlaySound(self, ChVoice, "mczombie/say2.wav", 1, AttnNorm);
                else
                    PlaySound(self, ChVoice, "mczombie/say3.wav", 1, AttnNorm);
            }
        }
    }

    internal static void MczombieStand8(Ent self) { SetAnimofs(self, AnimMczombieStand, 2, MczombieStand1); AiStand(self); }
    internal static void MczombieStand7(Ent self) { SetAnimofs(self, AnimMczombieStand, 2, MczombieStand1); AiStand(self); }
    internal static void MczombieStand6(Ent self) { SetAnimofs(self, AnimMczombieStand, 2, MczombieStand1); AiStand(self); }
    internal static void MczombieStand5(Ent self) { SetAnimofs(self, AnimMczombieStand, 2, MczombieStand1); AiStand(self); }
    internal static void MczombieStand4(Ent self) { SetAnimofs(self, AnimMczombieStand, 2, MczombieStand1); AiStand(self); }
    internal static void MczombieStand3(Ent self) { SetAnimofs(self, AnimMczombieStand, 2, MczombieStand1); AiStand(self); }
    internal static void MczombieStand2(Ent self) { SetAnimofs(self, AnimMczombieStand, 2, MczombieStand1); AiStand(self); }
    internal static void MczombieStand1(Ent self) { SetAnimofs(self, AnimMczombieStand, 1, MczombieStand2); AiStand(self); MczombieIdlesound(self); }

    internal static void MczombieMoveframe(Ent self)
    {
        self.Walkframe += 1;
        if (self.Walkframe <= AnimMczombieWalk || self.Walkframe >= 51)
            self.Walkframe = AnimMczombieWalk;
        if (Time >= self.Footstep && IsOnGround(self))
        {
            self.Footstep = Time + 1 + Random();
            if (self.Skin == 1)
            {
                float r = Random();
                if (r < 0.2f)
                    PlaySound(self, ChVoice, "husk/step1.wav", 1, AttnNorm);
                else if (r < 0.4f)
                    PlaySound(self, ChVoice, "husk/step2.wav", 1, AttnNorm);
                else if (r < 0.6f)
                    PlaySound(self, ChVoice, "husk/step3.wav", 1, AttnNorm);
                else if (r < 0.8f)
                    PlaySound(self, ChVoice, "husk/step4.wav", 1, AttnNorm);
                else
                    PlaySound(self, ChVoice, "husk/step5.wav", 1, AttnNorm);
            }
            else
            {
                float r = Random();
                if (r < 0.2f)
                    PlaySound(self, ChVoice, "mczombie/step1.wav", 1, AttnNorm);
                else if (r < 0.4f)
                    PlaySound(self, ChVoice, "mczombie/step2.wav", 1, AttnNorm);
                else if (r < 0.6f)
                    PlaySound(self, ChVoice, "mczombie/step3.wav", 1, AttnNorm);
                else if (r < 0.8f)
                    PlaySound(self, ChVoice, "mczombie/step4.wav", 1, AttnNorm);
                else
                    PlaySound(self, ChVoice, "mczombie/step5.wav", 1, AttnNorm);
            }
        }
        MczombieIdlesound(self);
    }

    internal static void MczombieWalk(Ent self)
    {
        MczombieMoveframe(self);
        SetAnim(self, self.Walkframe, MczombieWalk);
        self.Nextthink = Time + 0.05f;
        AiWalk(self, 2);
    }

    internal static void MczombieRun(Ent self)
    {
        MczombieMoveframe(self);
        SetAnim(self, self.Walkframe, MczombieRun);
        self.Nextthink = Time + 0.05f;
        AiRun(self, 4);
    }

    internal static void MczombieMelee(Ent self)
    {
        SetAnim(self, AnimMczombieStand, MczombieRun);
        self.Nextthink = Time + 0.5f;
        AiFace(self);
        AiMelee(self, DeathType.Mczombie, 100, false);
        self.AttackFinished = Time + 0.5f;
    }

    internal static void MczombiePain6(Ent self)
    {
        SetAnim(self, AnimMczombieStand, MczombieRun);
        self.Colormod = self.Charmed ? V(0, 1, 0) : V(1, 1, 1);
    }

    internal static void MczombiePain5(Ent self) { SetAnim(self, AnimMczombieStand, MczombiePain6); }
    internal static void MczombiePain4(Ent self) { SetAnim(self, AnimMczombieStand, MczombiePain5); self.Colormod = V(1, 0.8f, 0.8f); }
    internal static void MczombiePain3(Ent self) { SetAnim(self, AnimMczombieStand, MczombiePain4); }
    internal static void MczombiePain2(Ent self) { SetAnim(self, AnimMczombieStand, MczombiePain3); AiPain(self, 6); self.Colormod = V(1, 0.6f, 0.6f); }
    internal static void MczombiePain1(Ent self) { SetAnim(self, AnimMczombieStand, MczombiePain2); AiPain(self, 6); }

    internal static void MczombiePain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (self.Skin == 1)
        {
            if (Random() < 0.5f)
                PlaySound(self, ChVoice, "husk/hurt1.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "husk/hurt2.wav", 1, AttnNorm);
        }
        else
        {
            if (Random() < 0.5f)
                PlaySound(self, ChVoice, "mczombie/hurt1.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "mczombie/hurt2.wav", 1, AttnNorm);
        }
        self.PainFinished = Time + 1.1f;
        self.Colormod = V(1, 0.9f, 0.9f);
        self.Scale = 1;
        SetThink(self, MczombiePain1);
        self.Nextthink = Time;
    }

    internal static void MczombieVanish(Ent self) { SendEffect(QuakeEffectId.SmokeRing, self.Origin, V(0, 0, 80), 1); Delete(self); }
    internal static void MczombieDie13(Ent self) { SetAnimofs(self, AnimMczombieDeath, 13, MczombieVanish); self.Nextthink = Time + 0.7f; }
    internal static void MczombieDie12(Ent self) { SetAnimofs(self, AnimMczombieDeath, 12, MczombieDie13); self.Nextthink = Time + 0.05f; }
    internal static void MczombieDie11(Ent self) { SetAnimofs(self, AnimMczombieDeath, 11, MczombieDie12); self.Nextthink = Time + 0.05f; }
    internal static void MczombieDie10(Ent self) { SetAnimofs(self, AnimMczombieDeath, 10, MczombieDie11); self.Nextthink = Time + 0.05f; }
    internal static void MczombieDie9(Ent self) { SetAnimofs(self, AnimMczombieDeath, 9, MczombieDie10); self.Nextthink = Time + 0.05f; }
    internal static void MczombieDie8(Ent self) { SetAnimofs(self, AnimMczombieDeath, 8, MczombieDie9); self.Nextthink = Time + 0.05f; }
    internal static void MczombieDie7(Ent self) { SetAnimofs(self, AnimMczombieDeath, 7, MczombieDie8); self.Nextthink = Time + 0.05f; }
    internal static void MczombieDie6(Ent self) { SetAnimofs(self, AnimMczombieDeath, 6, MczombieDie7); self.Nextthink = Time + 0.05f; }
    internal static void MczombieDie5(Ent self) { SetAnimofs(self, AnimMczombieDeath, 5, MczombieDie6); self.Nextthink = Time + 0.05f; }
    internal static void MczombieDie4(Ent self) { SetAnimofs(self, AnimMczombieDeath, 4, MczombieDie5); self.Nextthink = Time + 0.05f; }
    internal static void MczombieDie3(Ent self) { SetAnimofs(self, AnimMczombieDeath, 3, MczombieDie4); self.Nextthink = Time + 0.05f; }
    internal static void MczombieDie2(Ent self) { SetAnimofs(self, AnimMczombieDeath, 2, MczombieDie3); self.Nextthink = Time + 0.05f; }

    internal static void MczombieDie1(Ent self)
    {
        SetAnimofs(self, AnimMczombieDeath, 1, MczombieDie2);
        self.Solid = SolidNot;
        self.Nextthink = Time + 0.05f;
    }

    internal static void MczombieDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        if (self.Skin == 1)
        {
            if (Random() < 0.5f)
                PlaySound(self, ChVoice, "husk/death1.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "husk/death2.wav", 1, AttnNorm);
        }
        else
            PlaySound(self, ChVoice, "mczombie/death.wav", 1, AttnNorm);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                self.Colormod = V(1, 1, 1);
                ThrowGib(self, inflictor, "progs/h_mczombie.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        self.Colormod = V(1, 0.6f, 0.6f);
        MczombieDie1(self);
    }

    internal static void SpawnMonsterMczombie(Ent self) { MonsterStart(self, true, Monsters.MCZombie); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Spawnflags |= SpawnflagNearsighted;
        if (Random() < 0.5f)
            actor.Spawnflags |= MczombieHusk;
        actor.YawSpeed = 180;
        actor.Health = 100;
        actor.Gibhealth = -55;
        actor.ThStand = MczombieStand1;
        actor.ThWalk = MczombieWalk;
        actor.ThRun = MczombieRun;
        actor.ThPain = MczombiePain;
        actor.ThDie = MczombieDie;
        actor.ThMelee = MczombieMelee;
        if ((actor.Spawnflags & MczombieHusk) != 0)
            actor.Skin = 1;
        return true;
    }
}
