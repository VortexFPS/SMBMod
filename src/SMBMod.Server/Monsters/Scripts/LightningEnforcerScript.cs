#nullable disable warnings
// Converted from common/monsters/monster/lightning_enforcer.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class LightningEnforcerScript
{
    internal static void LenforcerFire(Ent self)
    {
        float cont = ModQ1bspSuperContentsFromNativeContents(PointContents(self.Origin));
        if (((int)cont & DpcontentsLiquidsmask) != 0)
        {
            TRadiusDamage(self, self, 35 * 4, DeathType.Discharge, World);
            return;
        }
        self.Effects |= EfMuzzleflash;
        AiFace(self);
        PlaySound(self, ChanWeapon, "weapons/light2/lghit2.wav", 1, AttnNorm);
        Vector3 org = ((self.Origin + V(0, 0, 12)) - (v_right * 8));
        Vector3 dir = Normalize((self.Enemy.Origin + V(0, 0, 16)) - org);
        TraceLine(org, (self.Origin + (dir * 350)), 1, self);
        SendCSQCLightningBeam(org, trace_endpos);
        LightningDamage(self.Origin, trace_endpos + (v_forward * 4), self, 3, DeathType.Lenforcer);
    }

    internal static void LenfStand1(Ent self)
    {
        SetThink(self, LenfStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe > 6)
            self.Walkframe = 0;
        self.Frame = 0 + self.Walkframe;
        AiStand(self);
    }

    internal static void LenfWalk16(Ent self) { SetAnim(self, 22, LenfWalk1); AiWalk(self, 2); }
    internal static void LenfWalk15(Ent self) { SetAnim(self, 21, LenfWalk16); AiWalk(self, 4); }
    internal static void LenfWalk14(Ent self) { SetAnim(self, 20, LenfWalk15); AiWalk(self, 3); }
    internal static void LenfWalk13(Ent self) { SetAnim(self, 19, LenfWalk14); AiWalk(self, 2); }
    internal static void LenfWalk12(Ent self) { SetAnim(self, 18, LenfWalk13); AiWalk(self, 1); }
    internal static void LenfWalk11(Ent self) { SetAnim(self, 17, LenfWalk12); AiWalk(self, 4); }
    internal static void LenfWalk10(Ent self) { SetAnim(self, 16, LenfWalk11); AiWalk(self, 4); }
    internal static void LenfWalk9(Ent self) { SetAnim(self, 15, LenfWalk10); AiWalk(self, 2); }
    internal static void LenfWalk8(Ent self) { SetAnim(self, 14, LenfWalk9); AiWalk(self, 1); }
    internal static void LenfWalk7(Ent self) { SetAnim(self, 13, LenfWalk8); AiWalk(self, 2); }
    internal static void LenfWalk6(Ent self) { SetAnim(self, 12, LenfWalk7); AiWalk(self, 2); }
    internal static void LenfWalk5(Ent self) { SetAnim(self, 11, LenfWalk6); AiWalk(self, 1); }
    internal static void LenfWalk4(Ent self) { SetAnim(self, 10, LenfWalk5); AiWalk(self, 3); }
    internal static void LenfWalk3(Ent self) { SetAnim(self, 9, LenfWalk4); AiWalk(self, 4); }
    internal static void LenfWalk2(Ent self) { SetAnim(self, 8, LenfWalk3); AiWalk(self, 4); }

    internal static void LenfWalk1(Ent self)
    {
        SetAnim(self, 7, LenfWalk2);
        if (Random() < 0.2f)
            PlaySound(self, ChanAuto, "monsters/lenforce/leidle1.wav", 1, AttnIdle);
        AiWalk(self, 2);
    }

    internal static void LenfAtk14(Ent self) { SetAnim(self, 40, LenfRun1); AiFace(self); }
    internal static void LenfAtk13(Ent self) { SetAnim(self, 39, LenfAtk14); AiFace(self); }
    internal static void LenfAtk12(Ent self) { SetAnim(self, 38, LenfAtk13); AiFace(self); }
    internal static void LenfAtk11(Ent self) { SetAnim(self, 37, LenfAtk12); AiFace(self); }
    internal static void LenfAtk10(Ent self) { SetAnim(self, 36, LenfAtk11); LenforcerFire(self); }
    internal static void LenfAtk9(Ent self) { SetAnim(self, 35, LenfAtk10); LenforcerFire(self); }
    internal static void LenfAtk8(Ent self) { SetAnim(self, 38, LenfAtk9); LenforcerFire(self); }
    internal static void LenfAtk7(Ent self) { SetAnim(self, 37, LenfAtk8); LenforcerFire(self); }
    internal static void LenfAtk6(Ent self) { SetAnim(self, 36, LenfAtk7); LenforcerFire(self); }
    internal static void LenfAtk5(Ent self) { SetAnim(self, 35, LenfAtk6); AiFace(self); }
    internal static void LenfAtk4(Ent self) { SetAnim(self, 34, LenfAtk5); AiFace(self); }
    internal static void LenfAtk3(Ent self) { SetAnim(self, 33, LenfAtk4); AiFace(self); }
    internal static void LenfAtk2(Ent self) { SetAnim(self, 32, LenfAtk3); AiFace(self); }
    internal static void LenfAtk1(Ent self) { SetAnim(self, 31, LenfAtk2); AiFace(self); }
    internal static void LenfRun8(Ent self) { SetAnim(self, 30, LenfRun1); AiRun(self, 11); }
    internal static void LenfRun7(Ent self) { SetAnim(self, 29, LenfRun8); AiRun(self, 7); }
    internal static void LenfRun6(Ent self) { SetAnim(self, 28, LenfRun7); AiRun(self, 14); }
    internal static void LenfRun5(Ent self) { SetAnim(self, 27, LenfRun6); AiRun(self, 14); }
    internal static void LenfRun4(Ent self) { SetAnim(self, 26, LenfRun5); AiRun(self, 12); }
    internal static void LenfRun3(Ent self) { SetAnim(self, 25, LenfRun4); AiRun(self, 7); }
    internal static void LenfRun2(Ent self) { SetAnim(self, 24, LenfRun3); AiRun(self, 14); }

    internal static void LenfRun1(Ent self)
    {
        SetAnim(self, 23, LenfRun2);
        if (Random() < 0.2f)
            PlaySound(self, ChanAuto, "monsters/lenforce/leidle1.wav", 1, AttnIdle);
        AiRun(self, 18);
    }

    internal static void LenfPaina4(Ent self) { SetAnim(self, 69, LenfRun1); }
    internal static void LenfPaina3(Ent self) { SetAnim(self, 68, LenfPaina4); }
    internal static void LenfPaina2(Ent self) { SetAnim(self, 67, LenfPaina3); }
    internal static void LenfPaina1(Ent self) { SetAnim(self, 66, LenfPaina2); }
    internal static void LenfPainb5(Ent self) { SetAnim(self, 74, LenfRun1); }
    internal static void LenfPainb4(Ent self) { SetAnim(self, 73, LenfPainb5); }
    internal static void LenfPainb3(Ent self) { SetAnim(self, 72, LenfPainb4); }
    internal static void LenfPainb2(Ent self) { SetAnim(self, 71, LenfPainb3); }
    internal static void LenfPainb1(Ent self) { SetAnim(self, 70, LenfPainb2); }
    internal static void LenfPainc8(Ent self) { SetAnim(self, 82, LenfRun1); }
    internal static void LenfPainc7(Ent self) { SetAnim(self, 81, LenfPainc8); }
    internal static void LenfPainc6(Ent self) { SetAnim(self, 80, LenfPainc7); }
    internal static void LenfPainc5(Ent self) { SetAnim(self, 79, LenfPainc6); }
    internal static void LenfPainc4(Ent self) { SetAnim(self, 78, LenfPainc5); }
    internal static void LenfPainc3(Ent self) { SetAnim(self, 77, LenfPainc4); }
    internal static void LenfPainc2(Ent self) { SetAnim(self, 76, LenfPainc3); }
    internal static void LenfPainc1(Ent self) { SetAnim(self, 75, LenfPainc2); }
    internal static void LenfPaind19(Ent self) { SetAnim(self, 101, LenfRun1); }
    internal static void LenfPaind18(Ent self) { SetAnim(self, 100, LenfPaind19); }
    internal static void LenfPaind17(Ent self) { SetAnim(self, 99, LenfPaind18); AiPain(self, 1); }
    internal static void LenfPaind16(Ent self) { SetAnim(self, 98, LenfPaind17); AiPain(self, 1); }
    internal static void LenfPaind15(Ent self) { SetAnim(self, 97, LenfPaind16); }
    internal static void LenfPaind14(Ent self) { SetAnim(self, 96, LenfPaind15); }
    internal static void LenfPaind13(Ent self) { SetAnim(self, 95, LenfPaind14); AiPainforward(self, 1); }
    internal static void LenfPaind12(Ent self) { SetAnim(self, 94, LenfPaind13); AiPainforward(self, 1); }
    internal static void LenfPaind11(Ent self) { SetAnim(self, 93, LenfPaind12); AiPainforward(self, 1); }
    internal static void LenfPaind10(Ent self) { SetAnim(self, 92, LenfPaind11); }
    internal static void LenfPaind9(Ent self) { SetAnim(self, 91, LenfPaind10); }
    internal static void LenfPaind8(Ent self) { SetAnim(self, 90, LenfPaind9); }
    internal static void LenfPaind7(Ent self) { SetAnim(self, 89, LenfPaind8); }
    internal static void LenfPaind6(Ent self) { SetAnim(self, 88, LenfPaind7); }
    internal static void LenfPaind5(Ent self) { SetAnim(self, 87, LenfPaind6); AiPainforward(self, 1); }
    internal static void LenfPaind4(Ent self) { SetAnim(self, 86, LenfPaind5); AiPainforward(self, 2); }
    internal static void LenfPaind3(Ent self) { SetAnim(self, 85, LenfPaind4); }
    internal static void LenfPaind2(Ent self) { SetAnim(self, 84, LenfPaind3); }
    internal static void LenfPaind1(Ent self) { SetAnim(self, 83, LenfPaind2); }

    internal static void LenfPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        float r = Random();
        if (r < 0.2f)
        {
            PlaySound(self, ChanBody, "monsters/lenforce/lepain1.wav", 1, AttnNorm);
            self.PainFinished = Time + 1;
            LenfPaina1(self);
        }
        else if (r < 0.4f)
        {
            PlaySound(self, ChanBody, "monsters/lenforce/lepain2.wav", 1, AttnNorm);
            self.PainFinished = Time + 1;
            LenfPainb1(self);
        }
        else if (r < 0.7f)
        {
            PlaySound(self, ChanBody, "monsters/lenforce/lepain3.wav", 1, AttnNorm);
            self.PainFinished = Time + 1;
            LenfPainc1(self);
        }
        else
        {
            PlaySound(self, ChanBody, "monsters/lenforce/lepain4.wav", 1, AttnNorm);
            self.PainFinished = Time + 2;
            LenfPaind1(self);
        }
    }

    internal static void LenfDie14(Ent self) { SetAnim(self, 54, LenfDie14); CorpseThink(self); }
    internal static void LenfDie13(Ent self) { SetAnim(self, 53, LenfDie14); }
    internal static void LenfDie12(Ent self) { SetAnim(self, 52, LenfDie13); AiForward(self, 5); }
    internal static void LenfDie11(Ent self) { SetAnim(self, 51, LenfDie12); AiForward(self, 5); }
    internal static void LenfDie10(Ent self) { SetAnim(self, 50, LenfDie11); AiForward(self, 5); }
    internal static void LenfDie9(Ent self) { SetAnim(self, 49, LenfDie10); AiForward(self, 3); }
    internal static void LenfDie8(Ent self) { SetAnim(self, 48, LenfDie9); }
    internal static void LenfDie7(Ent self) { SetAnim(self, 47, LenfDie8); }
    internal static void LenfDie6(Ent self) { SetAnim(self, 46, LenfDie7); }
    internal static void LenfDie5(Ent self) { SetAnim(self, 45, LenfDie6); AiForward(self, 2); }
    internal static void LenfDie4(Ent self) { SetAnim(self, 44, LenfDie5); AiForward(self, 14); }
    internal static void LenfDie3(Ent self) { SetAnim(self, 43, LenfDie4); }
    internal static void LenfDie2(Ent self) { SetAnim(self, 42, LenfDie3); }
    internal static void LenfDie1(Ent self) { SetAnim(self, 41, LenfDie2); self.Solid = SolidNot; }
    internal static void LenfFdie11(Ent self) { SetAnim(self, 65, LenfFdie11); CorpseThink(self); }
    internal static void LenfFdie10(Ent self) { SetAnim(self, 64, LenfFdie11); }
    internal static void LenfFdie9(Ent self) { SetAnim(self, 63, LenfFdie10); }
    internal static void LenfFdie8(Ent self) { SetAnim(self, 62, LenfFdie9); }
    internal static void LenfFdie7(Ent self) { SetAnim(self, 61, LenfFdie8); }
    internal static void LenfFdie6(Ent self) { SetAnim(self, 60, LenfFdie7); }
    internal static void LenfFdie5(Ent self) { SetAnim(self, 59, LenfFdie6); }
    internal static void LenfFdie4(Ent self) { SetAnim(self, 58, LenfFdie5); }
    internal static void LenfFdie3(Ent self) { SetAnim(self, 57, LenfFdie4); }
    internal static void LenfFdie2(Ent self) { SetAnim(self, 56, LenfFdie3); }
    internal static void LenfFdie1(Ent self) { SetAnim(self, 55, LenfFdie2); self.Solid = SolidNot; }

    internal static void LenfDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        self.AmmoCells = 5;
        DropBackpack(self);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChanVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/h_mega.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        if (Random() > 0.5f)
        {
            PlaySound(self, ChanAuto, "monsters/lenforce/ledeath1.wav", 1, AttnNorm);
            LenfDie1(self);
        }
        else
        {
            PlaySound(self, ChanAuto, "monsters/lenforce/ledeath2.wav", 1, AttnNorm);
            LenfFdie1(self);
        }
    }

    internal static void SpawnMonsterLenforcer(Ent self) { MonsterStart(self, true, Monsters.LightningEnforcer); }

    internal static void SpawnMonsterX(Ent self)
    {
        Delete(self);
        return;
    }

    internal static void SpawnMonsterNukermad(Ent self) { MonsterStart(self, true, Monsters.LightningEnforcer); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 120;
        actor.Gibhealth = -35;
        actor.ThStand = LenfStand1;
        actor.ThWalk = LenfWalk1;
        actor.ThRun = LenfRun1;
        actor.ThPain = LenfPain;
        actor.ThDie = LenfDie;
        actor.ThMissile = LenfAtk1;
        actor.Skin = 1;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        float r = Random();
        if (r < 0.25f)
            PlaySound(actor, ChVoice, "monsters/lenforce/lesight1.wav", 1, AttnNorm);
        else if (r < 0.50f)
            PlaySound(actor, ChVoice, "monsters/lenforce/lesight2.wav", 1, AttnNorm);
        else if (r < 0.75f)
            PlaySound(actor, ChVoice, "monsters/lenforce/lesight3.wav", 1, AttnNorm);
        else
            PlaySound(actor, ChVoice, "monsters/lenforce/lesight4.wav", 1, AttnNorm);
        return true;
    }
}
