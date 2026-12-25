#nullable disable warnings
// Converted from common/monsters/monster/dark_knight.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class DarkKnightScript
{
    internal static void DknightStand1(Ent self)
    {
        SetThink(self, DknightStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe > 8)
            self.Walkframe = 0;
        self.Frame = 0 + self.Walkframe;
        AiStand(self);
    }

    internal static void DknightWalk14(Ent self) { SetAnim(self, 66, DknightWalk1); AiWalk(self, 3); }
    internal static void DknightWalk13(Ent self) { SetAnim(self, 65, DknightWalk14); AiWalk(self, 4); }
    internal static void DknightWalk12(Ent self) { SetAnim(self, 64, DknightWalk13); AiWalk(self, 3); }
    internal static void DknightWalk11(Ent self) { SetAnim(self, 63, DknightWalk12); AiWalk(self, 2); }
    internal static void DknightWalk10(Ent self) { SetAnim(self, 62, DknightWalk11); AiWalk(self, 3); }
    internal static void DknightWalk9(Ent self) { SetAnim(self, 61, DknightWalk10); AiWalk(self, 3); }
    internal static void DknightWalk8(Ent self) { SetAnim(self, 60, DknightWalk9); AiWalk(self, 4); }
    internal static void DknightWalk7(Ent self) { SetAnim(self, 59, DknightWalk8); AiWalk(self, 3); }
    internal static void DknightWalk6(Ent self) { SetAnim(self, 58, DknightWalk7); AiWalk(self, 3); }
    internal static void DknightWalk5(Ent self) { SetAnim(self, 57, DknightWalk6); AiWalk(self, 3); }
    internal static void DknightWalk4(Ent self) { SetAnim(self, 56, DknightWalk5); AiWalk(self, 4); }
    internal static void DknightWalk3(Ent self) { SetAnim(self, 55, DknightWalk4); AiWalk(self, 3); }
    internal static void DknightWalk2(Ent self) { SetAnim(self, 54, DknightWalk3); AiWalk(self, 2); }

    internal static void DknightWalk1(Ent self)
    {
        SetAnim(self, 53, DknightWalk2);
        float r = Random();
        if (r <= 0.2f)
            PlaySound(self, ChVoice, "monsters/dknight/dkidle1.wav", 1, AttnIdle);
        else if (r <= 0.4f)
            PlaySound(self, ChVoice, "monsters/dknight/dkidle2.wav", 1, AttnIdle);
        else
            PlaySound(self, ChVoice, "monsters/dknight/dkidle3.wav", 1, AttnIdle);
        AiWalk(self, 8);
    }

    internal static void DknightRun8(Ent self) { SetAnim(self, 16, DknightRun1); AiRun(self, 30); }
    internal static void DknightRun7(Ent self) { SetAnim(self, 15, DknightRun8); AiRun(self, 30); }
    internal static void DknightRun6(Ent self) { SetAnim(self, 14, DknightRun7); AiRun(self, 30); }
    internal static void DknightRun5(Ent self) { SetAnim(self, 13, DknightRun6); AiRun(self, 30); }
    internal static void DknightRun4(Ent self) { SetAnim(self, 12, DknightRun5); AiRun(self, 30); }
    internal static void DknightRun3(Ent self) { SetAnim(self, 11, DknightRun4); AiRun(self, 30); }
    internal static void DknightRun2(Ent self) { SetAnim(self, 10, DknightRun3); AiRun(self, 30); }

    internal static void DknightRun1(Ent self)
    {
        SetAnim(self, 9, DknightRun2);
        float r = Random();
        if (r <= 0.2f)
            PlaySound(self, ChVoice, "monsters/dknight/dkidle1.wav", 1, AttnIdle);
        else if (r <= 0.4f)
            PlaySound(self, ChVoice, "monsters/dknight/dkidle2.wav", 1, AttnIdle);
        else
            PlaySound(self, ChVoice, "monsters/dknight/dkidle3.wav", 1, AttnIdle);
        AiRun(self, 30);
    }

    internal static void DknightBow11(Ent self) { SetAnim(self, 53, DknightRun1); AiFace(self); }
    internal static void DknightBow10(Ent self) { SetAnim(self, 26, DknightBow11); AiTurn(self); }
    internal static void DknightBow9(Ent self) { SetAnim(self, 25, DknightBow10); AiTurn(self); }
    internal static void DknightBow8(Ent self) { SetAnim(self, 50, DknightBow9); AiTurn(self); }
    internal static void DknightBow7(Ent self) { SetAnim(self, 49, DknightBow8); AiTurn(self); }
    internal static void DknightBow6(Ent self) { SetAnim(self, 48, DknightBow7); AiTurn(self); }
    internal static void DknightBow5(Ent self) { SetAnim(self, 47, DknightBow6); AiFace(self); }
    internal static void DknightBow4(Ent self) { SetAnim(self, 46, DknightBow5); AiTurn(self); }
    internal static void DknightBow3(Ent self) { SetAnim(self, 45, DknightBow4); AiTurn(self); }
    internal static void DknightBow2(Ent self) { SetAnim(self, 44, DknightBow3); AiTurn(self); }

    internal static void DknightBow1(Ent self)
    {
        SetAnim(self, 17, DknightBow2);
        AiFace(self);
        MakeVectors(self.Angles);
        self.Origin = self.Origin with { Z = self.Origin.Z + 1 };
        SetOrigin(self, self.Origin);
        self.Velocity = V(0, 0, 200) + (v_forward * 500);
        UnsetOnGround(self);
    }

    internal static void DknightStartfire(Ent self)
    {
        float cont = ModQ1bspSuperContentsFromNativeContents(PointContents(self.Origin));
        if (((int)cont & DpcontentsLiquidsmask) != 0)
        {
            TRadiusDamage(self, self, 35 * 4, DeathType.Discharge, World);
            return;
        }
        float rand = Random();
        float r = Random();
        Vector3 org = self.Origin;
        Vector3 emy = Vector3.Zero;
        if (r >= 0.5f)
            emy = self.Enemy.Origin + (v_right * (rand * 48));
        else
            emy = self.Enemy.Origin - (v_right * (rand * 48));
        TraceLine(org, emy, 1, self);
        PlaySound(self, ChanWeapon, "monsters/dknight/dklight.wav", 1, AttnNorm);
        SendCSQCLightningBeam(org, trace_endpos);
        LightningDamage(org, trace_endpos, self, 3, DeathType.DarkKnight);
    }

    internal static void DknightShoot12(Ent self) { SetAnim(self, 53, DknightRun1); AiFace(self); }
    internal static void DknightShoot11(Ent self) { SetAnim(self, 52, DknightShoot12); AiFace(self); DknightStartfire(self); }
    internal static void DknightShoot10(Ent self) { SetAnim(self, 51, DknightShoot11); AiFace(self); DknightStartfire(self); }
    internal static void DknightShoot9(Ent self) { SetAnim(self, 52, DknightShoot10); AiFace(self); DknightStartfire(self); }
    internal static void DknightShoot8(Ent self) { SetAnim(self, 51, DknightShoot9); AiFace(self); DknightStartfire(self); }
    internal static void DknightShoot7(Ent self) { SetAnim(self, 50, DknightShoot8); AiFace(self); DknightStartfire(self); }
    internal static void DknightShoot6(Ent self) { SetAnim(self, 49, DknightShoot7); AiFace(self); DknightStartfire(self); }
    internal static void DknightShoot5(Ent self) { SetAnim(self, 48, DknightShoot6); AiFace(self); }
    internal static void DknightShoot4(Ent self) { SetAnim(self, 47, DknightShoot5); AiFace(self); }
    internal static void DknightShoot3(Ent self) { SetAnim(self, 46, DknightShoot4); AiFace(self); }
    internal static void DknightShoot2(Ent self) { SetAnim(self, 45, DknightShoot3); AiFace(self); }
    internal static void DknightShoot1(Ent self) { SetAnim(self, 44, DknightShoot2); AiFace(self); }
    internal static void DknightRunatk11(Ent self) { SetAnim(self, 27, DknightRun1); AiCharge(self, 10); }
    internal static void DknightRunatk10(Ent self) { SetAnim(self, 26, DknightRunatk11); AiChargeSide(self); }
    internal static void DknightRunatk9(Ent self) { SetAnim(self, 25, DknightRunatk10); AiMeleeSide(self, DeathType.DarkKnight, 60, true); }
    internal static void DknightRunatk8(Ent self) { SetAnim(self, 24, DknightRunatk9); AiMeleeSide(self, DeathType.DarkKnight, 60, true); }
    internal static void DknightRunatk7(Ent self) { SetAnim(self, 23, DknightRunatk8); AiMeleeSide(self, DeathType.DarkKnight, 60, true); }
    internal static void DknightRunatk6(Ent self) { SetAnim(self, 22, DknightRunatk7); AiMeleeSide(self, DeathType.DarkKnight, 60, true); }

    internal static void DknightRunatk5(Ent self)
    {
        SetAnim(self, 21, DknightRunatk6);
        float r = Random();
        if (r < 0.5f)
            PlaySound(self, ChanBody, "monsters/dknight/dkswzap1.wav", 1, AttnIdle);
        else
            PlaySound(self, ChanBody, "monsters/dknight/dkswzap2.wav", 1, AttnIdle);
        AiMeleeSide(self, DeathType.DarkKnight, 60, true);
    }

    internal static void DknightRunatk4(Ent self) { SetAnim(self, 20, DknightRunatk5); AiChargeSide(self); WParryTrigger(self, 0); }
    internal static void DknightRunatk3(Ent self) { SetAnim(self, 19, DknightRunatk4); AiChargeSide(self); }
    internal static void DknightRunatk2(Ent self) { SetAnim(self, 18, DknightRunatk3); AiChargeSide(self); }
    internal static void DknightRunatk1(Ent self) { SetAnim(self, 17, DknightRunatk2); AiCharge(self, 20); }
    internal static void DknightAtk10(Ent self) { SetAnim(self, 52, DknightRun1); AiCharge(self, 5); }
    internal static void DknightAtk9(Ent self) { SetAnim(self, 51, DknightAtk10); AiCharge(self, 1); }
    internal static void DknightAtk8(Ent self) { SetAnim(self, 50, DknightAtk9); AiCharge(self, 3); AiMelee(self, DeathType.DarkKnight, 60, true); }
    internal static void DknightAtk7(Ent self) { SetAnim(self, 49, DknightAtk8); AiCharge(self, 1); AiMelee(self, DeathType.DarkKnight, 60, true); }
    internal static void DknightAtk6(Ent self) { SetAnim(self, 48, DknightAtk7); AiCharge(self, 4); AiMelee(self, DeathType.DarkKnight, 60, true); }

    internal static void DknightAtk5(Ent self)
    {
        SetAnim(self, 47, DknightAtk6);
        float r = Random();
        if (r < 0.5f)
            PlaySound(self, ChanBody, "monsters/dknight/dkswzap1.wav", 1, AttnIdle);
        else
            PlaySound(self, ChanBody, "monsters/dknight/dkswzap2.wav", 1, AttnIdle);
        AiCharge(self, 3);
        WParryTrigger(self, 0);
    }

    internal static void DknightAtk4(Ent self) { SetAnim(self, 46, DknightAtk5); AiCharge(self, 0); }
    internal static void DknightAtk3(Ent self) { SetAnim(self, 45, DknightAtk4); AiCharge(self, 4); }
    internal static void DknightAtk2(Ent self) { SetAnim(self, 44, DknightAtk3); AiCharge(self, 7); }
    internal static void DknightAtk1(Ent self) { SetAnim(self, 42, DknightAtk2); AiCharge(self, 0); }

    internal static void DknightAttack(Ent self)
    {
        if (VLen((self.Enemy.Origin + self.Enemy.ViewOfs) - (self.Origin + self.ViewOfs)) < 80)
            DknightAtk1(self);
        else
            DknightRunatk1(self);
    }

    internal static void DknightPain3(Ent self) { SetAnim(self, 30, DknightRun1); }
    internal static void DknightPain2(Ent self) { SetAnim(self, 29, DknightPain3); }
    internal static void DknightPain1(Ent self) { SetAnim(self, 28, DknightPain2); }
    internal static void DknightPainb11(Ent self) { SetAnim(self, 41, DknightRun1); }
    internal static void DknightPainb10(Ent self) { SetAnim(self, 40, DknightPainb11); AiPainforward(self, 0); }
    internal static void DknightPainb9(Ent self) { SetAnim(self, 39, DknightPainb10); AiPainforward(self, 5); }
    internal static void DknightPainb8(Ent self) { SetAnim(self, 38, DknightPainb9); AiPainforward(self, 5); }
    internal static void DknightPainb7(Ent self) { SetAnim(self, 37, DknightPainb8); AiPainforward(self, 2); }
    internal static void DknightPainb6(Ent self) { SetAnim(self, 36, DknightPainb7); AiPainforward(self, 4); }
    internal static void DknightPainb5(Ent self) { SetAnim(self, 35, DknightPainb6); AiPainforward(self, 2); }
    internal static void DknightPainb4(Ent self) { SetAnim(self, 34, DknightPainb5); }
    internal static void DknightPainb3(Ent self) { SetAnim(self, 33, DknightPainb4); }
    internal static void DknightPainb2(Ent self) { SetAnim(self, 32, DknightPainb3); AiPainforward(self, 3); }
    internal static void DknightPainb1(Ent self) { SetAnim(self, 31, DknightPainb2); AiPainforward(self, 0); }

    internal static void DknightPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        float r = Random();
        if (r <= 0.5f)
            PlaySound(self, ChVoice, "monsters/dknight/dkhurt1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "monsters/dknight/dkhurt2.wav", 1, AttnNorm);
        if (r < 0.85f)
        {
            self.PainFinished = Time + 1;
            SetThink(self, DknightPain1);
            self.Nextthink = Time;
        }
        else
        {
            self.PainFinished = Time + 1;
            SetThink(self, DknightPainb1);
            self.Nextthink = Time;
        }
    }

    internal static void DknightDie10(Ent self) { SetAnim(self, 85, DknightDie10); CorpseThink(self); }
    internal static void DknightDie9(Ent self) { SetAnim(self, 84, DknightDie10); }
    internal static void DknightDie8(Ent self) { SetAnim(self, 83, DknightDie9); }
    internal static void DknightDie7(Ent self) { SetAnim(self, 82, DknightDie8); }
    internal static void DknightDie6(Ent self) { SetAnim(self, 81, DknightDie7); }
    internal static void DknightDie5(Ent self) { SetAnim(self, 80, DknightDie6); }
    internal static void DknightDie4(Ent self) { SetAnim(self, 79, DknightDie5); }
    internal static void DknightDie3(Ent self) { SetAnim(self, 78, DknightDie4); }
    internal static void DknightDie2(Ent self) { SetAnim(self, 77, DknightDie3); }
    internal static void DknightDie1(Ent self) { SetAnim(self, 76, DknightDie2); self.Solid = SolidNot; }
    internal static void DknightDieb11(Ent self) { SetAnim(self, 96, DknightDieb11); CorpseThink(self); }
    internal static void DknightDieb10(Ent self) { SetAnim(self, 95, DknightDieb11); }
    internal static void DknightDieb9(Ent self) { SetAnim(self, 94, DknightDieb10); }
    internal static void DknightDieb8(Ent self) { SetAnim(self, 93, DknightDieb9); }
    internal static void DknightDieb7(Ent self) { SetAnim(self, 92, DknightDieb8); }
    internal static void DknightDieb6(Ent self) { SetAnim(self, 91, DknightDieb7); }
    internal static void DknightDieb5(Ent self) { SetAnim(self, 90, DknightDieb6); }
    internal static void DknightDieb4(Ent self) { SetAnim(self, 89, DknightDieb5); }
    internal static void DknightDieb3(Ent self) { SetAnim(self, 88, DknightDieb4); }
    internal static void DknightDieb2(Ent self) { SetAnim(self, 87, DknightDieb3); }
    internal static void DknightDieb1(Ent self) { SetAnim(self, 86, DknightDieb2); self.Solid = SolidNot; }

    internal static void DknightDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChanItem, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/h_dkni.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        float r = Random();
        if (r <= 0.5f)
            PlaySound(self, ChanItem, "monsters/dknight/dkdeath1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChanItem, "monsters/dknight/dkdeath2.wav", 1, AttnNorm);
        if (Random() < 0.5f)
            DknightDie1(self);
        else
            DknightDieb1(self);
    }

    internal static void Dknightattack(Ent self)
    {
        if (Random() < 0.25f)
        {
            PlaySound(self, ChanWeapon, "shalrath/attack2.wav", 1, AttnNorm);
            DknightBow1(self);
        }
        else
        {
            PlaySound(self, ChanWeapon, "monsters/dknight/dkzap.wav", 1, AttnNorm);
            DknightShoot1(self);
        }
    }

    internal static void SpawnMonsterDknight(Ent self) { MonsterStart(self, true, Monsters.DarkKnight); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 200;
        actor.Gibhealth = -40;
        actor.ThStand = DknightStand1;
        actor.ThWalk = DknightWalk1;
        actor.ThRun = DknightRun1;
        actor.ThMelee = DknightAtk1;
        actor.ThPain = DknightPain;
        actor.ThMelee = DknightAttack;
        actor.ThDie = DknightDie;
        actor.ThMissile = Dknightattack;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        float r = Random();
        if (r < 0.33f)
            PlaySound(actor, ChVoice, "monsters/dknight/dksight1.wav", 1, AttnNorm);
        else if (r < 0.66f)
            PlaySound(actor, ChVoice, "monsters/dknight/dksight2.wav", 1, AttnNorm);
        else
            PlaySound(actor, ChVoice, "monsters/dknight/dksight3.wav", 1, AttnNorm);
        return true;
    }

    internal static void StarFire(QuakeMonsterScript? self, Ent actor, EntitySlot weaponentity)
    {
        QuakeMonsterScript? mon = Monsters.Knight;
        if (mon.StarFire is not null)
            mon.StarFire?.Invoke(mon, actor, weaponentity);
    }
}
