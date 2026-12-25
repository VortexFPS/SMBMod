#nullable disable warnings
// Converted from common/monsters/monster/kamikaze_grunt.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class KamikazeGruntScript
{
    internal const int AnimKamikazeStand = 0;
    internal const int AnimKamikazeDeath = 8;
    internal const int AnimKamikazeDeathc = 18;
    internal const int AnimKamikazeLoad = 29;
    internal const int AnimKamikazePain = 40;
    internal const int AnimKamikazePainb = 46;
    internal const int AnimKamikazePainc = 60;
    internal const int AnimKamikazeRun = 73;
    internal const int AnimKamikazeShoot = 81;
    internal const int AnimKamikazeProwl = 90;
    internal const float Kamispd = 0.08f;

    internal static void KamiStand1(Ent self)
    {
        SetThink(self, KamiStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 8)
            self.Walkframe = 0;
        self.Frame = AnimKamikazeStand + self.Walkframe;
        self.Pos1 = V(8, 2, 32);
        AiStand(self);
    }

    internal static void KamiWalk1(Ent self)
    {
        MonsterAnimate(self, AnimKamikazeProwl, 24, KamiWalk1, KamiWalk1);
        float mspeed = 1;
        switch (self.Walkframe + 1)
        {
            case 1:
                self.Pos1 = V(6, -2, 36);
                mspeed = 1;
                if (Random() < 0.2f)
                    PlaySound(self, ChVoice, "soldier/idle.wav", 1, AttnIdle);
                break;
            case 2:
                self.Pos1 = V(6, -2, 34);
                mspeed = 1;
                break;
            case 3:
                self.Pos1 = V(8, -2, 32);
                mspeed = 1;
                break;
            case 4:
                self.Pos1 = V(10, -2, 32);
                mspeed = 1;
                break;
            case 5:
                self.Pos1 = V(10, -4, 32);
                mspeed = 2;
                break;
            case 6:
                self.Pos1 = V(12, -4, 34);
                mspeed = 3;
                break;
            case 7:
                self.Pos1 = V(12, -4, 34);
                mspeed = 4;
                break;
            case 8:
                self.Pos1 = V(10, -4, 34);
                mspeed = 4;
                break;
            case 9:
                self.Pos1 = V(10, -4, 34);
                mspeed = 2;
                break;
            case 10:
                self.Pos1 = V(8, -4, 34);
                mspeed = 2;
                break;
            case 11:
                self.Pos1 = V(8, -4, 34);
                mspeed = 2;
                break;
            case 12:
                self.Pos1 = V(6, -4, 34);
                mspeed = 1;
                break;
            case 13:
                self.Pos1 = V(6, -2, 34);
                mspeed = 0;
                break;
            case 14:
                self.Pos1 = V(6, -2, 34);
                mspeed = 1;
                break;
            case 15:
                self.Pos1 = V(6, -2, 34);
                mspeed = 1;
                break;
            case 16:
                self.Pos1 = V(6, 0, 34);
                mspeed = 1;
                break;
            case 17:
                self.Pos1 = V(8, 0, 34);
                mspeed = 3;
                break;
            case 18:
                self.Pos1 = V(8, 0, 36);
                mspeed = 3;
                break;
            case 19:
                self.Pos1 = V(8, 0, 38);
                mspeed = 3;
                break;
            case 20:
                self.Pos1 = V(8, 0, 38);
                mspeed = 3;
                break;
            case 21:
                self.Pos1 = V(6, 0, 38);
                mspeed = 2;
                break;
            case 22:
                self.Pos1 = V(4, 0, 38);
                mspeed = 1;
                break;
            case 23:
                self.Pos1 = V(2, 0, 36);
                mspeed = 1;
                break;
            case 24:
                self.Pos1 = V(4, -2, 36);
                mspeed = 1;
                break;
        }
        AiWalk(self, mspeed);
    }

    internal static void KamiRun(Ent self, float dist)
    {
        if (VLen(self.Origin - self.Enemy.Origin) <= 100 && Visible(self, self.Enemy) && Infront(self, self.Enemy))
        {
            PlaySound(self, ChVoice, "kamikaze/load.wav", 1, AttnNorm);
            KamiLoad1(self);
            return;
        }
        AiRun(self, dist);
    }

    internal static void KamiRun8(Ent self)
    {
        SetAnimofs(self, AnimKamikazeRun, 8, KamiRun1);
        self.Pos1 = V(0, 0, 34);
        self.Nextthink = Time + Kamispd;
        KamiRun(self, 12);
    }

    internal static void KamiRun7(Ent self)
    {
        SetAnimofs(self, AnimKamikazeRun, 7, KamiRun8);
        self.Pos1 = V(0, 2, 34);
        self.Nextthink = Time + Kamispd;
        KamiRun(self, 18);
    }

    internal static void KamiRun6(Ent self)
    {
        SetAnimofs(self, AnimKamikazeRun, 6, KamiRun7);
        self.Pos1 = V(0, 4, 34);
        self.Nextthink = Time + Kamispd;
        KamiRun(self, 25);
    }

    internal static void KamiRun5(Ent self)
    {
        SetAnimofs(self, AnimKamikazeRun, 5, KamiRun6);
        self.Pos1 = V(0, 6, 34);
        self.Nextthink = Time + Kamispd;
        KamiRun(self, 12);
    }

    internal static void KamiRun4(Ent self)
    {
        SetAnimofs(self, AnimKamikazeRun, 4, KamiRun5);
        self.Pos1 = V(0, 6, 34);
        self.Nextthink = Time + Kamispd;
        KamiRun(self, 18);
    }

    internal static void KamiRun3(Ent self)
    {
        SetAnimofs(self, AnimKamikazeRun, 3, KamiRun4);
        self.Pos1 = V(0, 4, 34);
        self.Nextthink = Time + Kamispd;
        KamiRun(self, 18);
    }

    internal static void KamiRun2(Ent self)
    {
        SetAnimofs(self, AnimKamikazeRun, 2, KamiRun3);
        self.Pos1 = V(0, 0, 34);
        self.Nextthink = Time + Kamispd;
        KamiRun(self, 25);
    }

    internal static void KamiRun1(Ent self)
    {
        SetAnimofs(self, AnimKamikazeRun, 1, KamiRun2);
        self.Pos1 = V(0, 0, 34);
        self.Nextthink = Time + Kamispd;
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "soldier/idle.wav", 1, AttnIdle);
        KamiRun(self, 14);
    }

    internal static void KamiPain1(Ent self)
    {
        MonsterAnimate(self, AnimKamikazePain, 6, KamiPain1, KamiRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                self.Pos1 = V(4, 4, 30);
                break;
            case 2:
                self.Pos1 = V(-6, 10, 34);
                break;
            case 3:
                self.Pos1 = V(-8, 14, 32);
                break;
            case 4:
                self.Pos1 = V(0, 10, 32);
                break;
            case 5:
                self.Pos1 = V(6, 8, 34);
                break;
            case 6:
                self.Pos1 = V(2, 2, 34);
                AiPain(self, 1);
                break;
        }
    }

    internal static void KamiPainb1(Ent self)
    {
        MonsterAnimate(self, AnimKamikazePainb, 14, KamiPainb1, KamiRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                self.Pos1 = V(4, 8, 32);
                break;
            case 2:
                self.Pos1 = V(2, 8, 28);
                AiPainforward(self, 13);
                break;
            case 3:
                self.Pos1 = V(-2, 8, 22);
                AiPainforward(self, 9);
                break;
            case 4:
                self.Pos1 = V(6, 8, 20);
                break;
            case 5:
                self.Pos1 = V(22, 12, 4);
                break;
            case 6:
                self.Pos1 = V(18, 14, -8);
                break;
            case 7:
                self.Pos1 = V(16, 16, -6);
                break;
            case 8:
                self.Pos1 = V(16, 16, -6);
                break;
            case 9:
                self.Pos1 = V(16, 14, -6);
                break;
            case 10:
                self.Pos1 = V(20, 10, -4);
                break;
            case 11:
                self.Pos1 = V(20, 10, 2);
                break;
            case 12:
                self.Pos1 = V(22, 6, 12);
                AiPain(self, 2);
                break;
            case 13:
                self.Pos1 = V(14, 8, 24);
                break;
            case 14:
                self.Pos1 = V(8, 6, 30);
                break;
        }
    }

    internal static void KamiPainc1(Ent self)
    {
        MonsterAnimate(self, AnimKamikazePainc, 13, KamiPainc1, KamiRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                self.Pos1 = V(0, 2, 34);
                break;
            case 2:
                self.Pos1 = V(-4, -4, 36);
                AiPain(self, 1);
                break;
            case 3:
                self.Pos1 = V(0, -2, 34);
                break;
            case 4:
                self.Pos1 = V(12, 2, 28);
                break;
            case 5:
                self.Pos1 = V(22, 6, 16);
                AiPainforward(self, 1);
                break;
            case 6:
                self.Pos1 = V(22, 6, 20);
                AiPainforward(self, 1);
                break;
            case 7:
                self.Pos1 = V(24, 6, 16);
                break;
            case 8:
                self.Pos1 = V(24, 6, 20);
                AiPain(self, 1);
                break;
            case 9:
                self.Pos1 = V(24, 0, 20);
                AiPainforward(self, 4);
                break;
            case 10:
                self.Pos1 = V(22, 0, 24);
                AiPainforward(self, 3);
                break;
            case 11:
                self.Pos1 = V(20, 0, 24);
                AiPainforward(self, 6);
                break;
            case 12:
                self.Pos1 = V(14, 2, 30);
                AiPainforward(self, 8);
                break;
            case 13:
                self.Pos1 = V(12, 2, 30);
                break;
        }
    }

    internal static void KamiPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        float r = Random();
        if (r < 0.2f)
        {
            self.PainFinished = Time + 0.6f;
            KamiPain1(self);
            PlaySound(self, ChVoice, "soldier/pain1.wav", 1, AttnNorm);
        }
        else if (r < 0.6f)
        {
            self.PainFinished = Time + 1.1f;
            KamiPainb1(self);
            PlaySound(self, ChVoice, "soldier/pain2.wav", 1, AttnNorm);
        }
        else
        {
            self.PainFinished = Time + 1.1f;
            KamiPainc1(self);
            PlaySound(self, ChVoice, "soldier/pain2.wav", 1, AttnNorm);
        }
    }

    internal static void KamiDie1(Ent self)
    {
        MonsterAnimate(self, AnimKamikazeDeath, 10, KamiDie1, CorpseThink);
        switch (self.Walkframe + 1)
        {
            case 1:
                self.Pos1 = V(-6, 4, 40);
                break;
            case 2:
                self.Pos1 = V(-14, 4, 40);
                break;
            case 3:
                self.Pos1 = V(-20, 4, 38);
                break;
            case 4:
                self.Pos1 = V(-28, 6, 32);
                break;
            case 5:
                self.Pos1 = V(-36, 4, 20);
                break;
            case 6:
                self.Pos1 = V(-42, 4, 4);
                break;
            case 7:
                self.Pos1 = V(-46, 4, -10);
                break;
            case 8:
                self.Pos1 = V(-48, -6, -16);
                break;
            case 9:
                self.Pos1 = V(-48, -4, -16);
                break;
            case 10:
                self.Pos1 = V(-48, -6, -16);
                break;
        }
    }

    internal static void KamiCdie1(Ent self)
    {
        MonsterAnimate(self, AnimKamikazeDeathc, 11, KamiCdie1, CorpseThink);
        switch (self.Walkframe + 1)
        {
            case 1:
                self.Pos1 = V(-26, -4, 32);
                break;
            case 2:
                self.Pos1 = V(-34, -2, 26);
                AiBack(self, 5);
                break;
            case 3:
                self.Pos1 = V(-36, -6, 22);
                AiBack(self, 4);
                break;
            case 4:
                self.Pos1 = V(-34, -10, 18);
                AiBack(self, 13);
                break;
            case 5:
                self.Pos1 = V(-32, -12, 16);
                AiBack(self, 3);
                break;
            case 6:
                self.Pos1 = V(-26, -8, 14);
                AiBack(self, 4);
                break;
            case 7:
                self.Pos1 = V(-30, 0, 6);
                break;
            case 8:
                self.Pos1 = V(-40, 6, -4);
                break;
            case 9:
                self.Pos1 = V(-50, 8, -16);
                break;
            case 10:
                self.Pos1 = V(-50, 8, -16);
                break;
            case 11:
                self.Pos1 = V(-50, 8, -16);
                break;
        }
    }

    internal static void KamiGib(Ent self, Ent inflictor)
    {
        PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
        ThrowGib(self, inflictor, "progs/h_guard.mdl", self.Health);
        ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
        ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
        ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
        ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
        if (Random() < 0.2f)
            ThrowGib(self, inflictor, "progs/arm_foot.mdl", self.Health);
    }

    internal static void KamiDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                KamiGib(self, inflictor);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                if (self.KamikazeBox && !WasFreed(self.KamikazeBox))
                {
                    SetThink(self.KamikazeBox, KamikazeDetonate);
                    self.KamikazeBox.Nextthink = Time;
                }
                return;
        }
        self.Solid = SolidNot;
        PlaySound(self, ChVoice, "soldier/death1.wav", 1, AttnNorm);
        if (Random() < 0.5f)
            KamiDie1(self);
        else
            KamiCdie1(self);
    }

    internal static void KamikazeExplosivethink(Ent self)
    {
        if (!self.Owner || WasFreed(self.Owner) || self.Owner.KamikazeBox != self)
        {
            Delete(self);
            return;
        }
        self.Nextthink = Time + 0.05f;
        if (self.Owner.Pos1 == self.Pos1)
            return;
        self.Pos1 = self.Owner.Pos1;
        Vector3 ang = Vector3.Zero;
        ang.X = -self.Owner.Angles.X;
        ang.Y = self.Owner.Angles.Y;
        ang.Z = self.Owner.Angles.Z;
        MakeVectors(ang);
        Vector3 offset = self.Owner.Pos1;
        SetOrigin(self, self.Owner.Origin + v_forward * offset.X - v_right * offset.Y + v_up * offset.Z);
    }

    internal static void KamikazeExplodethink(Ent self)
    {
        TRadiusDamage(self, self.Enemy, 160, DeathType.Kamikazegrunt, self.Owner);
        SendEffect(QuakeEffectId.Explosion, self.Origin, Vector3.Zero, 1);
        BecomeExplosion(self);
    }

    internal static void KamikazeExplosiveboom(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        if (self.State == 1)
            return;
        self.State = 1;
        self.Solid = SolidNot;
        if (self.Owner && !WasFreed(self.Owner))
        {
            if (self.Owner.MoveMovetype != MovetypeBounce)
            {
                if (self.Owner.Health <= 0 && self.Owner.Health > -35)
                {
                    self.Owner.Health = -50;
                    KamiGib(self.Owner, inflictor);
                    Delete(self.Owner);
                }
                else if (self.Owner.Health > 0)
                {
                    self.Owner.Health = -50;
                    Killed(self.Owner, self, self.Enemy, DeathType.Crush);
                }
            }
        }
        self.Enemy = attacker;
        SetThink(self, KamikazeExplodethink);
        self.Nextthink = Time;
    }

    internal static void KamikazeDetonate(Ent self)
    {
        if (self && !WasFreed(self))
            KamikazeExplosiveboom(self, self.Owner, self.Owner.Enemy, DeathType.Kamikazegrunt);
    }

    internal static void KamiLoad8(Ent self) { SetAnimofs(self, AnimKamikazeLoad, 8, KamiLoad8); }
    internal static void KamiLoad7(Ent self) { SetAnimofs(self, AnimKamikazeLoad, 7, KamiLoad8); }
    internal static void KamiLoad6(Ent self) { SetAnimofs(self, AnimKamikazeLoad, 6, KamiLoad7); }
    internal static void KamiLoad5(Ent self) { SetAnimofs(self, AnimKamikazeLoad, 5, KamiLoad6); KamikazeDetonate(self.KamikazeBox); }
    internal static void KamiLoad4(Ent self) { SetAnimofs(self, AnimKamikazeLoad, 4, KamiLoad5); }
    internal static void KamiLoad3(Ent self) { SetAnimofs(self, AnimKamikazeLoad, 3, KamiLoad4); }
    internal static void KamiLoad2(Ent self) { SetAnimofs(self, AnimKamikazeLoad, 2, KamiLoad3); }
    internal static void KamiLoad1(Ent self) { SetAnimofs(self, AnimKamikazeLoad, 1, KamiLoad2); self.State = 0; self.AttackFinished = Time + 2; }

    internal static void KamiSpawnbox(Ent self)
    {
        if (self.KamikazeBox)
            Delete(self.KamikazeBox);
        Ent box = SpawnEntity();
        box.Classname = "kamikaze_explosive";
        box.Solid = SolidBbox;
        SetMovetype(box, MovetypeNoclip);
        SetSize(box, V(-8, -8, -8), V(8, 8, 8));
        box.Owner = self;
        box.Health = 15;
        box.Takedamage = DamageYes;
        SetThink(box, KamikazeExplosivethink);
        box.Nextthink = Time + 0.05f;
        box.ThDie = KamikazeExplosiveboom;
        self.KamikazeBox = box;
    }

    internal static void SpawnMonsterKamikaze(Ent self) { MonsterStart(self, true, Monsters.KamikazeGrunt); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Pos1 = V(8, 0, 32);
        actor.Health = 40;
        actor.Gibhealth = -35;
        actor.ThStand = KamiStand1;
        actor.ThWalk = KamiWalk1;
        actor.ThRun = KamiRun1;
        actor.ThPain = KamiPain;
        actor.ThDie = KamiDie;
        KamiSpawnbox(actor);
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "soldier/sight1.wav", 1, AttnNorm);
        return true;
    }
}
