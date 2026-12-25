#nullable disable warnings
// Converted from common/monsters/monster/octa.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class OctaScript
{
    internal const int AnimOctaStand = 0;
    internal const int AnimOctaWalk = 20;
    internal const int AnimOctaRun = 44;
    internal const int AnimOctaAtk = 53;
    internal const int AnimOctaRush = 63;
    internal const int AnimOctaPain = 76;
    internal const int AnimOctaPaina = 85;
    internal const int AnimOctaPainc = 91;
    internal const int AnimOctaDie = 99;
    internal const int AnimOctaDieb = 115;

    internal static void OctaInkTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner || toucher.Solid == SolidTrigger || toucher.Health < 1 || toucher.Takedamage == DamageNo || toucher.Tank)
            return;
        if (toucher.Monsterdef == self.Owner.Monsterdef)
            return;
        if (Time < self.AttackFinished)
            return;
        if (!toucher)
            self.Velocity = Vector3.Zero;
        self.AttackFinished = Time + 1;
        if (IsPlayer(toucher))
        {
            if (StatusActive(QuakeStatusEffectId.Inked, toucher))
                TDamage(toucher, self, self.Owner, 2, self.Projectiledeathtype);
            else
            {
                float poisontime = Floor(8 + 2 * Random());
                StatusApply(QuakeStatusEffectId.Inked, toucher, Time + poisontime, 0);
            }
        }
        else
            TDamage(toucher, self, self.Owner, 20, self.Projectiledeathtype);
    }

    internal static void OctaInkThink(Ent self)
    {
        self.Cnt += 1;
        if (self.Cnt > 6)
        {
            Delete(self);
            return;
        }
        self.Frame = self.Cnt;
        if (self.Velocity != Vector3.Zero)
        {
            self.Velocity = self.Velocity with { Z = self.Velocity.Z + (10 + (Random() * 20)) };
            self.Velocity -= (self.Movedir * 0.125f);
        }
        self.Nextthink = Time + 0.1f;
    }

    internal static void OctaInkSpawn(Ent self, Vector3 org, Vector3 dir)
    {
        Ent newmis = SpawnEntity();
        newmis.Classname = "PBurst";
        newmis.Owner = self;
        SetMovetype(newmis, MovetypeFlymissile);
        newmis.Solid = SolidTrigger;
        newmis.Projectiledeathtype = DeathType.Octa;
        newmis.Clipgroup = self.Clipgroup;
        SetModel(newmis, "progs/madfox/wink.spr");
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        SetOrigin(newmis, org);
        Vector3 variance = RandomVec() * 10;
        float aspeed = 250 + 3 * 50;
        newmis.Movedir = (dir * aspeed) + V(0, 0, -50) + variance;
        newmis.Velocity = newmis.Movedir;
        float roll = 350 + Random() * 20;
        newmis.Angles = newmis.Angles with { Z = AngleMod(roll) };
        newmis.Effects |= EfNoshadow;
        newmis.Alpha = 0.75f;
        float inkColor = 0.25f;
        newmis.Colormod = V(1, 1, 1) * inkColor;
        newmis.Nextthink = Time + 0.1f;
        SetThink(newmis, OctaInkThink);
        SetTouch(newmis, OctaInkTouch);
    }

    internal static void OctaFire(Ent self)
    {
        if (self.Health < 1)
            return;
        FixedMakeVectors(self.Angles);
        Vector3 org = self.Origin + AttackVector(Vector3.Zero);
        Vector3 targOrg = self.Enemy.Origin;
        Vector3 dir = Normalize(targOrg - self.Origin);
        OctaInkSpawn(self, org, dir);
    }

    internal static void OctaStand1(Ent self)
    {
        SetThink(self, OctaStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 20)
            self.Walkframe = 0;
        self.Frame = AnimOctaStand + self.Walkframe;
        AiStand(self);
        if (self.Walkframe == 0 && Random() < 0.2f)
        {
            if (Random() < 0.5f)
                PlaySound(self, ChVoice, "tronyn/mon_seahorse_swim1.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "tronyn/mon_seahorse_swim2.wav", 1, AttnIdle);
        }
    }

    internal static void OctaWalk24(Ent self) { SetAnimofs(self, AnimOctaWalk, 24, OctaWalk1); AiWalk(self, 3); }
    internal static void OctaWalk23(Ent self) { SetAnimofs(self, AnimOctaWalk, 23, OctaWalk24); AiWalk(self, 2); }
    internal static void OctaWalk22(Ent self) { SetAnimofs(self, AnimOctaWalk, 22, OctaWalk23); AiWalk(self, 1); }
    internal static void OctaWalk21(Ent self) { SetAnimofs(self, AnimOctaWalk, 21, OctaWalk22); AiWalk(self, 4); }
    internal static void OctaWalk20(Ent self) { SetAnimofs(self, AnimOctaWalk, 20, OctaWalk21); AiWalk(self, 4); }
    internal static void OctaWalk19(Ent self) { SetAnimofs(self, AnimOctaWalk, 19, OctaWalk20); AiWalk(self, 2); }
    internal static void OctaWalk18(Ent self) { SetAnimofs(self, AnimOctaWalk, 18, OctaWalk19); AiWalk(self, 1); }
    internal static void OctaWalk17(Ent self) { SetAnimofs(self, AnimOctaWalk, 17, OctaWalk18); AiWalk(self, 2); }
    internal static void OctaWalk16(Ent self) { SetAnimofs(self, AnimOctaWalk, 16, OctaWalk17); AiWalk(self, 2); }
    internal static void OctaWalk15(Ent self) { SetAnimofs(self, AnimOctaWalk, 15, OctaWalk16); AiWalk(self, 4); }
    internal static void OctaWalk14(Ent self) { SetAnimofs(self, AnimOctaWalk, 14, OctaWalk15); AiWalk(self, 3); }
    internal static void OctaWalk13(Ent self) { SetAnimofs(self, AnimOctaWalk, 13, OctaWalk14); AiWalk(self, 2); }
    internal static void OctaWalk12(Ent self) { SetAnimofs(self, AnimOctaWalk, 12, OctaWalk13); AiWalk(self, 1); }
    internal static void OctaWalk11(Ent self) { SetAnimofs(self, AnimOctaWalk, 11, OctaWalk12); AiWalk(self, 4); }
    internal static void OctaWalk10(Ent self) { SetAnimofs(self, AnimOctaWalk, 10, OctaWalk11); AiWalk(self, 4); }
    internal static void OctaWalk9(Ent self) { SetAnimofs(self, AnimOctaWalk, 9, OctaWalk10); AiWalk(self, 2); }
    internal static void OctaWalk8(Ent self) { SetAnimofs(self, AnimOctaWalk, 8, OctaWalk9); AiWalk(self, 1); }
    internal static void OctaWalk7(Ent self) { SetAnimofs(self, AnimOctaWalk, 7, OctaWalk8); AiWalk(self, 2); }
    internal static void OctaWalk6(Ent self) { SetAnimofs(self, AnimOctaWalk, 6, OctaWalk7); AiWalk(self, 2); }
    internal static void OctaWalk5(Ent self) { SetAnimofs(self, AnimOctaWalk, 5, OctaWalk6); AiWalk(self, 1); }
    internal static void OctaWalk4(Ent self) { SetAnimofs(self, AnimOctaWalk, 4, OctaWalk5); AiWalk(self, 3); }
    internal static void OctaWalk3(Ent self) { SetAnimofs(self, AnimOctaWalk, 3, OctaWalk4); AiWalk(self, 4); }
    internal static void OctaWalk2(Ent self) { SetAnimofs(self, AnimOctaWalk, 2, OctaWalk3); AiWalk(self, 4); }

    internal static void OctaWalk1(Ent self)
    {
        SetAnimofs(self, AnimOctaWalk, 1, OctaWalk2);
        AiWalk(self, 2);
        if (Random() < 0.2f)
        {
            if (Random() < 0.5f)
                PlaySound(self, ChVoice, "tronyn/mon_seahorse_swim1.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "tronyn/mon_seahorse_swim2.wav", 1, AttnIdle);
        }
    }

    internal static void OctaRun9(Ent self)
    {
        SetAnimofs(self, AnimOctaRun, 9, OctaRun1);
        AiRun(self, 12);
        PlaySound(self, ChVoice, "tronyn/mon_bigfish_swim1.wav", 1, AttnNorm);
    }

    internal static void OctaRun8(Ent self)
    {
        SetAnimofs(self, AnimOctaRun, 8, OctaRun9);
        AiRun(self, 11);
        if (Random() < 0.2f)
        {
            if (VLen(self.Enemy.Origin - self.Origin) > 256)
                OctaAtk6(self);
        }
    }

    internal static void OctaRun7(Ent self) { SetAnimofs(self, AnimOctaRun, 7, OctaRun8); AiRun(self, 7); }
    internal static void OctaRun6(Ent self) { SetAnimofs(self, AnimOctaRun, 6, OctaRun7); AiRun(self, 14); }
    internal static void OctaRun5(Ent self) { SetAnimofs(self, AnimOctaRun, 5, OctaRun6); AiRun(self, 14); }
    internal static void OctaRun4(Ent self) { SetAnimofs(self, AnimOctaRun, 4, OctaRun5); AiRun(self, 12); }
    internal static void OctaRun3(Ent self) { SetAnimofs(self, AnimOctaRun, 3, OctaRun4); AiRun(self, 7); }
    internal static void OctaRun2(Ent self) { SetAnimofs(self, AnimOctaRun, 2, OctaRun3); AiRun(self, 14); }

    internal static void OctaRun1(Ent self)
    {
        SetAnimofs(self, AnimOctaRun, 1, OctaRun2);
        AiRun(self, 18);
        if (Random() < 0.2f)
        {
            if (Random() < 0.5f)
                PlaySound(self, ChVoice, "tronyn/mon_seahorse_swim1.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "tronyn/mon_seahorse_swim2.wav", 1, AttnIdle);
        }
    }

    internal static void OctaAtk10(Ent self) { SetAnimofs(self, AnimOctaAtk, 10, OctaRun1); AiFace(self); }
    internal static void OctaAtk9(Ent self) { SetAnimofs(self, AnimOctaAtk, 9, OctaAtk10); AiFace(self); }
    internal static void OctaAtk8(Ent self) { SetAnimofs(self, AnimOctaAtk, 8, OctaAtk9); AiFace(self); }

    internal static void OctaAtk7(Ent self)
    {
        SetAnimofs(self, AnimOctaAtk, 7, OctaAtk8);
        AiFace(self);
        if (VLen(self.Enemy.Origin - self.Origin) <= 100)
            AiMelee(self, DeathType.Octa, 100, false);
    }

    internal static void OctaAtk5(Ent self)
    {
        SetAnimofs(self, AnimOctaAtk, 5, OctaAtk6);
        AiFace(self);
        if (VLen(self.Enemy.Origin - self.Origin) <= 100)
            AiMelee(self, DeathType.Octa, 100, false);
        else if (VLen(self.Enemy.Origin - self.Origin) < 384)
            OctaFire(self);
    }

    internal static void OctaAtk6(Ent self)
    {
        SetAnimofs(self, AnimOctaAtk, 6, OctaAtk7);
        AiFace(self);
        if (VLen(self.Enemy.Origin - self.Origin) <= 100)
            AiMelee(self, DeathType.Octa, 100, false);
    }

    internal static void OctaAtk4(Ent self) { SetAnimofs(self, AnimOctaAtk, 4, OctaAtk5); AiFace(self); }
    internal static void OctaAtk3(Ent self) { SetAnimofs(self, AnimOctaAtk, 3, OctaAtk4); AiFace(self); }
    internal static void OctaAtk2(Ent self) { SetAnimofs(self, AnimOctaAtk, 2, OctaAtk3); AiFace(self); }
    internal static void OctaAtk1(Ent self) { SetAnimofs(self, AnimOctaAtk, 1, OctaAtk2); AiFace(self); }

    internal static void OctaAtka13(Ent self)
    {
        SetAnimofs(self, AnimOctaRush, 13, OctaRun1);
        AiRun(self, 22);
        if (VLen(self.Enemy.Origin - self.Origin) <= 100)
            AiMelee(self, DeathType.Octa, 100, false);
        PlaySound(self, ChVoice, "tronyn/mon_bigfish_swim2.wav", 1, AttnNorm);
    }

    internal static void OctaAtka12(Ent self)
    {
        SetAnimofs(self, AnimOctaRush, 12, OctaAtka13);
        AiRun(self, 16);
        if (VLen(self.Enemy.Origin - self.Origin) <= 100)
            AiMelee(self, DeathType.Octa, 100, false);
    }

    internal static void OctaAtka11(Ent self) { SetAnimofs(self, AnimOctaRush, 11, OctaAtka12); AiRun(self, 8); }
    internal static void OctaAtka10(Ent self) { SetAnimofs(self, AnimOctaRush, 10, OctaAtka11); AiRun(self, 8); }
    internal static void OctaAtka9(Ent self) { SetAnimofs(self, AnimOctaRush, 9, OctaAtka10); AiRun(self, 6); }
    internal static void OctaAtka8(Ent self) { SetAnimofs(self, AnimOctaRush, 8, OctaAtka9); AiRun(self, 4); }
    internal static void OctaAtka7(Ent self) { SetAnimofs(self, AnimOctaRush, 7, OctaAtka8); AiRun(self, 2); }
    internal static void OctaAtka6(Ent self) { SetAnimofs(self, AnimOctaRush, 6, OctaAtka7); AiRun(self, 2); }

    internal static void OctaAtka5(Ent self)
    {
        SetAnimofs(self, AnimOctaRush, 5, OctaAtka6);
        AiRun(self, 2);
        if (VLen(self.Enemy.Origin - self.Origin) < 256)
            OctaRun8(self);
    }

    internal static void OctaAtka4(Ent self) { SetAnimofs(self, AnimOctaRush, 4, OctaAtka5); AiRun(self, 6); }

    internal static void OctaAtka3(Ent self)
    {
        SetAnimofs(self, AnimOctaRush, 3, OctaAtka4);
        AiRun(self, 8);
        if (VLen(self.Enemy.Origin - self.Origin) <= 100)
            AiMelee(self, DeathType.Octa, 100, false);
    }

    internal static void OctaAtka2(Ent self)
    {
        SetAnimofs(self, AnimOctaRush, 2, OctaAtka3);
        AiRun(self, 16);
        if (VLen(self.Enemy.Origin - self.Origin) <= 100)
            AiMelee(self, DeathType.Octa, 100, false);
    }

    internal static void OctaAtka1(Ent self)
    {
        SetAnimofs(self, AnimOctaRush, 1, OctaAtka2);
        AiRun(self, 18);
        if (VLen(self.Enemy.Origin - self.Origin) <= 100)
            AiMelee(self, DeathType.Octa, 100, false);
    }

    internal static void OctaAttack(Ent self) { PlaySound(self, ChWeaponSingle, "tronyn/mon_anglerfish_bite.wav", 1, AttnNorm); OctaAtk1(self); }
    internal static void OctaPain9(Ent self) { SetAnimofs(self, AnimOctaPain, 9, OctaRun1); }
    internal static void OctaPain8(Ent self) { SetAnimofs(self, AnimOctaPain, 8, OctaPain9); }
    internal static void OctaPain7(Ent self) { SetAnimofs(self, AnimOctaPain, 7, OctaPain8); }
    internal static void OctaPain6(Ent self) { SetAnimofs(self, AnimOctaPain, 6, OctaPain7); }
    internal static void OctaPain5(Ent self) { SetAnimofs(self, AnimOctaPain, 5, OctaPain6); }
    internal static void OctaPain4(Ent self) { SetAnimofs(self, AnimOctaPain, 4, OctaPain5); }
    internal static void OctaPain3(Ent self) { SetAnimofs(self, AnimOctaPain, 3, OctaPain4); }
    internal static void OctaPain2(Ent self) { SetAnimofs(self, AnimOctaPain, 2, OctaPain3); }
    internal static void OctaPain1(Ent self) { SetAnimofs(self, AnimOctaPain, 1, OctaPain2); }
    internal static void OctaPaina6(Ent self) { SetAnimofs(self, AnimOctaPaina, 6, OctaRun1); }
    internal static void OctaPaina5(Ent self) { SetAnimofs(self, AnimOctaPaina, 5, OctaPaina6); }
    internal static void OctaPaina4(Ent self) { SetAnimofs(self, AnimOctaPaina, 4, OctaPaina5); }
    internal static void OctaPaina3(Ent self) { SetAnimofs(self, AnimOctaPaina, 3, OctaPaina4); }
    internal static void OctaPaina2(Ent self) { SetAnimofs(self, AnimOctaPaina, 2, OctaPaina3); }
    internal static void OctaPaina1(Ent self) { SetAnimofs(self, AnimOctaPaina, 1, OctaPaina2); }
    internal static void OctaPainc8(Ent self) { SetAnimofs(self, AnimOctaPainc, 8, OctaRun1); }
    internal static void OctaPainc7(Ent self) { SetAnimofs(self, AnimOctaPainc, 7, OctaPainc8); }
    internal static void OctaPainc6(Ent self) { SetAnimofs(self, AnimOctaPainc, 6, OctaPainc7); }
    internal static void OctaPainc5(Ent self) { SetAnimofs(self, AnimOctaPainc, 5, OctaPainc6); }
    internal static void OctaPainc4(Ent self) { SetAnimofs(self, AnimOctaPainc, 4, OctaPainc5); }
    internal static void OctaPainc3(Ent self) { SetAnimofs(self, AnimOctaPainc, 3, OctaPainc4); }
    internal static void OctaPainc2(Ent self) { SetAnimofs(self, AnimOctaPainc, 2, OctaPainc3); }
    internal static void OctaPainc1(Ent self) { SetAnimofs(self, AnimOctaPainc, 1, OctaPainc2); }

    internal static void OctaPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        PlaySound(self, ChVoice, "tronyn/mon_bigfish_pain.wav", 1, AttnNorm);
        self.PainFinished = Time + 1.5f;
        float r = Random();
        if (r < 0.333f)
            OctaPain1(self);
        else if (r < 0.666f)
            OctaPaina1(self);
        else
            OctaPainc1(self);
    }

    internal static void OctaDie16(Ent self) { SetAnimofs(self, AnimOctaDie, 16, OctaDie16); CorpseThink(self); }
    internal static void OctaDie15(Ent self) { SetAnimofs(self, AnimOctaDie, 15, OctaDie16); }
    internal static void OctaDie14(Ent self) { SetAnimofs(self, AnimOctaDie, 14, OctaDie15); }
    internal static void OctaDie13(Ent self) { SetAnimofs(self, AnimOctaDie, 13, OctaDie14); }
    internal static void OctaDie12(Ent self) { SetAnimofs(self, AnimOctaDie, 12, OctaDie13); AiForward(self, 5); }
    internal static void OctaDie11(Ent self) { SetAnimofs(self, AnimOctaDie, 11, OctaDie12); AiForward(self, 5); }
    internal static void OctaDie10(Ent self) { SetAnimofs(self, AnimOctaDie, 10, OctaDie11); AiForward(self, 5); }
    internal static void OctaDie9(Ent self) { SetAnimofs(self, AnimOctaDie, 9, OctaDie10); AiForward(self, 3); }
    internal static void OctaDie8(Ent self) { SetAnimofs(self, AnimOctaDie, 8, OctaDie9); }
    internal static void OctaDie7(Ent self) { SetAnimofs(self, AnimOctaDie, 7, OctaDie8); }
    internal static void OctaDie6(Ent self) { SetAnimofs(self, AnimOctaDie, 6, OctaDie7); }
    internal static void OctaDie5(Ent self) { SetAnimofs(self, AnimOctaDie, 5, OctaDie6); AiForward(self, 2); }
    internal static void OctaDie4(Ent self) { SetAnimofs(self, AnimOctaDie, 4, OctaDie5); AiForward(self, 14); }
    internal static void OctaDie3(Ent self) { SetAnimofs(self, AnimOctaDie, 3, OctaDie4); }
    internal static void OctaDie2(Ent self) { SetAnimofs(self, AnimOctaDie, 2, OctaDie3); }
    internal static void OctaDie1(Ent self) { SetAnimofs(self, AnimOctaDie, 1, OctaDie2); self.Solid = SolidNot; }
    internal static void OctaDieb16(Ent self) { SetAnimofs(self, AnimOctaDieb, 16, OctaDieb16); CorpseThink(self); }
    internal static void OctaDieb15(Ent self) { SetAnimofs(self, AnimOctaDieb, 15, OctaDieb16); }
    internal static void OctaDieb14(Ent self) { SetAnimofs(self, AnimOctaDieb, 14, OctaDieb15); }
    internal static void OctaDieb13(Ent self) { SetAnimofs(self, AnimOctaDieb, 13, OctaDieb14); }
    internal static void OctaDieb12(Ent self) { SetAnimofs(self, AnimOctaDieb, 12, OctaDieb13); AiForward(self, 5); }
    internal static void OctaDieb11(Ent self) { SetAnimofs(self, AnimOctaDieb, 11, OctaDieb12); AiForward(self, 5); }
    internal static void OctaDieb10(Ent self) { SetAnimofs(self, AnimOctaDieb, 10, OctaDieb11); AiForward(self, 5); }
    internal static void OctaDieb9(Ent self) { SetAnimofs(self, AnimOctaDieb, 9, OctaDieb10); AiForward(self, 3); }
    internal static void OctaDieb8(Ent self) { SetAnimofs(self, AnimOctaDieb, 8, OctaDieb9); }
    internal static void OctaDieb7(Ent self) { SetAnimofs(self, AnimOctaDieb, 7, OctaDieb8); }
    internal static void OctaDieb6(Ent self) { SetAnimofs(self, AnimOctaDieb, 6, OctaDieb7); }
    internal static void OctaDieb5(Ent self) { SetAnimofs(self, AnimOctaDieb, 5, OctaDieb6); AiForward(self, 2); }
    internal static void OctaDieb4(Ent self) { SetAnimofs(self, AnimOctaDieb, 4, OctaDieb5); AiForward(self, 14); }
    internal static void OctaDieb3(Ent self) { SetAnimofs(self, AnimOctaDieb, 3, OctaDieb4); }
    internal static void OctaDieb2(Ent self) { SetAnimofs(self, AnimOctaDieb, 2, OctaDieb3); }
    internal static void OctaDieb1(Ent self) { SetAnimofs(self, AnimOctaDieb, 1, OctaDieb2); self.Solid = SolidNot; }

    internal static void OctaDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        SetMovetype(self, MovetypeToss);
        self.Velocity = self.Velocity with { X = -200 + 400 * Random() };
        self.Velocity = self.Velocity with { Y = -200 + 400 * Random() };
        self.Velocity = self.Velocity with { Z = 100 + 100 * Random() };
        UnsetOnGround(self);
        PlaySound(self, ChVoice, "tronyn/mon_bigfish_death.wav", 1, AttnNorm);
        if (Random() < 0.5f)
            OctaDie1(self);
        else
            OctaDieb1(self);
    }

    internal static void SpawnMonsterOcta(Ent self) { MonsterStart(self, true, Monsters.Octa); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 120;
        actor.Gibhealth = -35;
        actor.ThStand = OctaStand1;
        actor.ThWalk = OctaWalk1;
        actor.ThRun = OctaRun1;
        actor.ThMelee = OctaAttack;
        actor.ThMissile = OctaAttack;
        actor.ThPain = OctaPain;
        actor.ThDie = OctaDie;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "tronyn/mon_bigfish_bite.wav", 1, AttnNorm);
        return true;
    }
}
