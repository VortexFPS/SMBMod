#nullable disable warnings
// Converted from common/monsters/monster/hell_knight.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class HellKnightScript
{
    internal const int AnimHknightStand = 0;
    internal const int AnimHknightWalk = 9;
    internal const int AnimHknightRun = 29;
    internal const int AnimHknightPain = 37;
    internal const int AnimHknightDeath = 42;
    internal const int AnimHknightDeathb = 54;
    internal const int AnimHknightCharA = 63;
    internal const int AnimHknightMagica = 79;
    internal const int AnimHknightMagicb = 93;
    internal const int AnimHknightCharB = 106;
    internal const int AnimHknightSlice = 112;
    internal const int AnimHknightSmash = 122;
    internal const int AnimHknightWAttack = 133;
    internal const int AnimHknightMagicc = 155;

    internal static void HknightShot(Ent self, float offset)
    {
        Vector3 offang = VecToAngles(self.Enemy.Origin - self.Origin);
        offang.Y = offang.Y + offset * 6;
        MakeVectors(offang);
        Vector3 org = self.Origin + self.Mins + self.Size * 0.5f + v_forward * 20;
        Vector3 vec = Normalize(v_forward);
        vec.Z = 0 - vec.Z + (Random() - 0.5f) * 0.1f;
        Ent newmis = LaunchSpike(self, org, vec);
        newmis.Projectiledeathtype = DeathType.HellKnight;
        newmis.Classname = "knight_spike";
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Velocity = vec * 300;
        PlaySound(self, ChWeaponSingle, "hknight/attack1.wav", 1, AttnNorm);
        CsqcProjectile(newmis, true, QuakeProjectileId.KnightSpike, true);
    }

    internal static void HknightBigshotTouch(Ent self, Ent toucher)
    {
        if (toucher.Solid == SolidTrigger)
            return;
        if (toucher == self.Owner)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        if (!(toucher && toucher.Solid != SolidBsp))
        {
            Vector3 org = Findbetterlocation(self.Origin, 8);
            Particle(org, Vector3.Zero, 16, 64);
            TeGunshot(org);
            Delete(self);
            return;
        }
    }

    internal static void HknightBigshotThink(Ent self)
    {
        if (self.Count < Time)
        {
            Delete(self);
            return;
        }
        self.Nextthink = Time;
        if (Time <= self.HknightBigshotDmgtime)
            return;
        foreach (Ent it in InRadius(self.Origin, self.Cnt))
        {
            if (!(it.Takedamage != 0 && it != self.Owner))
                continue;
            if (SameClipgroup(it, self))
                continue;
            float damg = (self.Dmg != 0 ? self.Dmg : 40);
            if ((it.Monsterdef.Spawnflags & MonsterBit.Undead) != 0)
                damg = 120;
            SpawnTouchblood(self, damg, it);
            TDamage(it, self, self.Owner, damg, self.Projectiledeathtype);
            self.HknightBigshotDmgtime = Time + 0.33f;
        }
    }

    internal static void HknightBigshot(Ent self)
    {
        FixedMakeVectors(self.Angles);
        Vector3 org = self.Origin + V(0, 0, 0.75f) * self.Maxs.Z + v_forward * 20;
        Vector3 dir = Normalize(self.Enemy.Origin - org);
        Ent newmis = LaunchSpike(self, org, dir);
        SetMovetype(newmis, MovetypeFlymissile);
        newmis.Solid = SolidTrigger;
        newmis.Dphitcontentsmask = DpcontentsSolid;
        SetTouch(newmis, HknightBigshotTouch);
        newmis.Projectiledeathtype = DeathType.HellKnight;
        newmis.Classname = "knight_spike";
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Cnt = 32;
        newmis.Count = Time + 10;
        newmis.Dmg = 60;
        newmis.Velocity = dir * 700;
        SetThink(newmis, HknightBigshotThink);
        newmis.Nextthink = Time;
        PlaySound(self, ChWeaponSingle, "hknight/sword_ignite.wav", 1, AttnNorm);
        CsqcProjectile(newmis, true, QuakeProjectileId.HellknightBigshot, true);
    }

    internal static void HknightSpinnerStick(Ent self, Vector3 org, Vector3 dir)
    {
        Ent newmis = SpawnEntity();
        newmis.Flags = FlProjectile;
        newmis.Classname = "hknight_spinner_stick";
        newmis.Owner = self.Owner;
        newmis.Realowner = self.Realowner;
        newmis.Projectiledeathtype = self.Projectiledeathtype;
        newmis.Clipgroup = self.Clipgroup;
        newmis.Effects = EfNomodelflags;
        newmis.Scale = 2;
        SetMovetype(newmis, MovetypeNone);
        newmis.Solid = SolidNot;
        newmis.Angles = VecToAngles(dir);
        Vector3 facing = (-32) * Normalize(dir);
        Vector3 neworg = org + facing;
        newmis.Nextthink = Time + 3;
        SetThink(newmis, Delete);
        SetModel(newmis, "progs/k_spike_cold.mdl");
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        SetOrigin(newmis, neworg);
        newmis.Avelocity = Vector3.Zero;
        newmis.Velocity = Vector3.Zero;
    }

    internal static void HknightSpinnerTouch(Ent self, Ent toucher)
    {
        if (toucher.Solid == SolidTrigger)
            return;
        if (toucher == self.Owner)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        if (toucher.Takedamage != 0)
        {
            float damg = (self.Dmg != 0 ? self.Dmg : 20);
            TDamage(toucher, self, self.Owner, damg, self.Projectiledeathtype);
            TeSpike(self.Origin);
            Delete(self);
            return;
        }
        HknightSpinnerStick(self, self.Origin, self.Velocity);
        TeSpike(self.Origin);
        PlaySound(self, ChWeaponSingle, "enviro/physics/axemet1.wav", 1, AttnNorm);
        Delete(self);
    }

    internal static void HknightSpinner(Ent self)
    {
        FixedMakeVectors(self.Angles);
        Vector3 org = self.Origin + V(0, 0, 1) * self.Maxs.Z + v_forward * 10;
        Vector3 dir = Normalize(self.Enemy.Origin - org);
        Ent newmis = LaunchSpike(self, org, dir);
        SetMovetype(newmis, MovetypeToss);
        SetTouch(newmis, HknightSpinnerTouch);
        newmis.Projectiledeathtype = DeathType.HellKnight;
        newmis.Classname = "hknight_spinner";
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Velocity = dir * 1300 + v_up * 200;
        newmis.Dmg = 30;
        newmis.Gravity = 0.85f;
        PlaySound(self, ChWeaponSingle, "knight/sword1.wav", 1, AttnNorm);
        CsqcProjectile(newmis, true, QuakeProjectileId.HellknightSpinner, true);
    }

    internal static void CheckForCharge(Ent self)
    {
        if (!self.EnemyVisible)
            return;
        if (Time < self.AttackFinished)
            return;
        if (Abs(self.Origin.Z - self.Enemy.Origin.Z) > 20)
            return;
        if (VLen(self.Origin - self.Enemy.Origin) < 80)
            return;
        self.AttackFinished = Time + 2;
        if (Skill >= 2 && (Random() > 0.5f || VLen(self.Origin - self.Enemy.Origin) > 256))
            HknightCharB1(self);
        else
            HknightCharA1(self);
    }

    internal static void CheckContinueCharge(Ent self)
    {
        if (Time > self.AttackFinished)
        {
            self.AttackFinished = Time + 3;
            HknightRun1(self);
            return;
        }
        if (Random() > 0.5f)
            PlaySound(self, ChWeaponSingle, "knight/sword2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChWeaponSingle, "knight/sword1.wav", 1, AttnNorm);
    }

    internal static void HknightStand1(Ent self)
    {
        SetThink(self, HknightStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 9)
            self.Walkframe = 0;
        self.Frame = AnimHknightStand + self.Walkframe;
        AiStand(self);
    }

    internal static void HknightWalk20(Ent self) { SetAnimofs(self, AnimHknightWalk, 20, HknightWalk1); AiWalk(self, 2); }
    internal static void HknightWalk19(Ent self) { SetAnimofs(self, AnimHknightWalk, 19, HknightWalk20); AiWalk(self, 3); }
    internal static void HknightWalk18(Ent self) { SetAnimofs(self, AnimHknightWalk, 18, HknightWalk19); AiWalk(self, 3); }
    internal static void HknightWalk17(Ent self) { SetAnimofs(self, AnimHknightWalk, 17, HknightWalk18); AiWalk(self, 3); }
    internal static void HknightWalk16(Ent self) { SetAnimofs(self, AnimHknightWalk, 16, HknightWalk17); AiWalk(self, 4); }
    internal static void HknightWalk15(Ent self) { SetAnimofs(self, AnimHknightWalk, 15, HknightWalk16); AiWalk(self, 2); }
    internal static void HknightWalk14(Ent self) { SetAnimofs(self, AnimHknightWalk, 14, HknightWalk15); AiWalk(self, 2); }
    internal static void HknightWalk13(Ent self) { SetAnimofs(self, AnimHknightWalk, 13, HknightWalk14); AiWalk(self, 6); }
    internal static void HknightWalk12(Ent self) { SetAnimofs(self, AnimHknightWalk, 12, HknightWalk13); AiWalk(self, 4); }
    internal static void HknightWalk11(Ent self) { SetAnimofs(self, AnimHknightWalk, 11, HknightWalk12); AiWalk(self, 3); MonsterFootstep(self, false); }
    internal static void HknightWalk10(Ent self) { SetAnimofs(self, AnimHknightWalk, 10, HknightWalk11); AiWalk(self, 4); }
    internal static void HknightWalk9(Ent self) { SetAnimofs(self, AnimHknightWalk, 9, HknightWalk10); AiWalk(self, 3); }
    internal static void HknightWalk8(Ent self) { SetAnimofs(self, AnimHknightWalk, 8, HknightWalk9); AiWalk(self, 3); }
    internal static void HknightWalk7(Ent self) { SetAnimofs(self, AnimHknightWalk, 7, HknightWalk8); AiWalk(self, 2); }
    internal static void HknightWalk6(Ent self) { SetAnimofs(self, AnimHknightWalk, 6, HknightWalk7); AiWalk(self, 2); }
    internal static void HknightWalk5(Ent self) { SetAnimofs(self, AnimHknightWalk, 5, HknightWalk6); AiWalk(self, 4); }
    internal static void HknightWalk4(Ent self) { SetAnimofs(self, AnimHknightWalk, 4, HknightWalk5); AiWalk(self, 4); }
    internal static void HknightWalk3(Ent self) { SetAnimofs(self, AnimHknightWalk, 3, HknightWalk4); AiWalk(self, 5); }
    internal static void HknightWalk2(Ent self) { SetAnimofs(self, AnimHknightWalk, 2, HknightWalk3); AiWalk(self, 5); MonsterFootstep(self, false); }
    internal static void HknightWalk1(Ent self) { SetAnimofs(self, AnimHknightWalk, 1, HknightWalk2); HkIdleSound(self); AiWalk(self, 2); }
    internal static void HknightRun8(Ent self) { SetAnimofs(self, AnimHknightRun, 8, HknightRun1); AiRun(self, 13); }
    internal static void HknightRun7(Ent self) { SetAnimofs(self, AnimHknightRun, 7, HknightRun8); AiRun(self, 21); }
    internal static void HknightRun6(Ent self) { SetAnimofs(self, AnimHknightRun, 6, HknightRun7); AiRun(self, 25); MonsterFootstep(self, false); }
    internal static void HknightRun5(Ent self) { SetAnimofs(self, AnimHknightRun, 5, HknightRun6); AiRun(self, 14); }
    internal static void HknightRun4(Ent self) { SetAnimofs(self, AnimHknightRun, 4, HknightRun5); AiRun(self, 16); }
    internal static void HknightRun3(Ent self) { SetAnimofs(self, AnimHknightRun, 3, HknightRun4); AiRun(self, 18); }
    internal static void HknightRun2(Ent self) { SetAnimofs(self, AnimHknightRun, 2, HknightRun3); AiRun(self, 25); MonsterFootstep(self, false); }

    internal static void HknightRun1(Ent self)
    {
        SetAnimofs(self, AnimHknightRun, 1, HknightRun2);
        HkIdleSound(self);
        AiRun(self, 20);
        CheckForCharge(self);
    }

    internal static void HknightPain1(Ent self)
    {
        MonsterAnimate(self, AnimHknightPain, 5, HknightPain1, HknightRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                if ((self.Spawnflags & 2) != 0)
                    PlaySound(self, ChVoice, "statue/pain.wav", 1, AttnNorm);
                else if (IsQBJMap())
                {
                    float r = Random() * 4;
                    if (r < 1)
                        PlaySound(self, ChVoice, "hknight/hknight_pain_1.wav", 1, AttnNorm);
                    else if (r < 2)
                        PlaySound(self, ChVoice, "hknight/hknight_pain_2.wav", 1, AttnNorm);
                    else if (r < 3)
                        PlaySound(self, ChVoice, "hknight/hknight_pain_3.wav", 1, AttnNorm);
                    else
                        PlaySound(self, ChVoice, "hknight/hknight_pain_4.wav", 1, AttnNorm);
                }
                else
                    PlaySound(self, ChVoice, "hknight/pain1.wav", 1, AttnNorm);
                break;
        }
    }

    internal static void HknightDie1(Ent self)
    {
        MonsterAnimate(self, AnimHknightDeath, 12, HknightDie1, CorpseThink);
        switch (self.Walkframe + 1)
        {
            case 1:
                AiForward(self, 10);
                break;
            case 2:
                AiForward(self, 8);
                break;
            case 3:
                AiForward(self, 7);
                break;
            case 8:
                AiForward(self, 10);
                break;
            case 9:
                AiForward(self, 11);
                break;
        }
    }

    internal static void HknightDieb1(Ent self) { MonsterAnimate(self, AnimHknightDeathb, 9, HknightDieb1, CorpseThink); }

    internal static void HknightDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                if ((self.Spawnflags & 2) == 0 && IsQBJMap())
                    ThrowGib(self, inflictor, "progs/gibs/gibhead_hellknight.mdl", self.Health);
                else
                    ThrowGib(self, inflictor, "progs/h_hellkn.mdl", self.Health);
                if ((self.Spawnflags & 2) != 0)
                {
                    ThrowGib(self, inflictor, "progs/statgib1.mdl", self.Health);
                    ThrowGib(self, inflictor, "progs/statgib2.mdl", self.Health);
                    ThrowGib(self, inflictor, "progs/statgib3.mdl", self.Health);
                }
                else
                {
                    ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                    ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                    ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                }
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        self.Solid = SolidNot;
        if ((self.Spawnflags & 2) != 0)
            PlaySound(self, ChVoice, "statue/death.wav", 1, AttnNorm);
        else if (IsQBJMap())
        {
            float r = Random() * 4;
            if (r < 1)
                PlaySound(self, ChVoice, "hknight/hknight_death_1.wav", 1, AttnNorm);
            else if (r < 2)
                PlaySound(self, ChVoice, "hknight/hknight_death_2.wav", 1, AttnNorm);
            else if (r < 3)
                PlaySound(self, ChVoice, "hknight/hknight_death_3.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "hknight/hknight_death_4.wav", 1, AttnNorm);
        }
        else
            PlaySound(self, ChVoice, "hknight/death1.wav", 1, AttnNorm);
        if (Random() > 0.5f)
            SetThink(self, HknightDie1);
        else
            SetThink(self, HknightDieb1);
        self.Nextthink = Time;
    }

    internal static void HknightMagica14(Ent self) { SetAnimofs(self, AnimHknightMagica, 14, HknightRun1); AiFace(self); }
    internal static void HknightMagica13(Ent self) { SetAnimofs(self, AnimHknightMagica, 13, HknightMagica14); AiFace(self); }
    internal static void HknightMagica12(Ent self) { SetAnimofs(self, AnimHknightMagica, 12, HknightMagica13); AiFace(self); }
    internal static void HknightMagica11(Ent self) { SetAnimofs(self, AnimHknightMagica, 11, HknightMagica12); AiFace(self); }
    internal static void HknightMagica10(Ent self) { SetAnimofs(self, AnimHknightMagica, 10, HknightMagica11); AiFace(self); }
    internal static void HknightMagica9(Ent self) { SetAnimofs(self, AnimHknightMagica, 9, HknightMagica10); HknightSpinner(self); }
    internal static void HknightMagica8(Ent self) { SetAnimofs(self, AnimHknightMagica, 8, HknightMagica9); AiFace(self); }
    internal static void HknightMagica7(Ent self) { SetAnimofs(self, AnimHknightMagica, 7, HknightMagica8); AiFace(self); }
    internal static void HknightMagica6(Ent self) { SetAnimofs(self, AnimHknightMagica, 6, HknightMagica7); AiFace(self); }
    internal static void HknightMagica5(Ent self) { SetAnimofs(self, AnimHknightMagica, 5, HknightMagica6); AiFace(self); }
    internal static void HknightMagica4(Ent self) { SetAnimofs(self, AnimHknightMagica, 4, HknightMagica5); AiFace(self); }
    internal static void HknightMagica3(Ent self) { SetAnimofs(self, AnimHknightMagica, 3, HknightMagica4); AiFace(self); }
    internal static void HknightMagica2(Ent self) { SetAnimofs(self, AnimHknightMagica, 2, HknightMagica3); AiFace(self); }
    internal static void HknightMagica1(Ent self) { SetAnimofs(self, AnimHknightMagica, 1, HknightMagica2); AiFace(self); }
    internal static void HknightMagicb13(Ent self) { SetAnimofs(self, AnimHknightMagicb, 13, HknightRun1); AiFace(self); }
    internal static void HknightMagicb12(Ent self) { SetAnimofs(self, AnimHknightMagicb, 12, HknightMagicb13); }
    internal static void HknightMagicb11(Ent self) { SetAnimofs(self, AnimHknightMagicb, 11, HknightMagicb12); }
    internal static void HknightMagicb10(Ent self) { SetAnimofs(self, AnimHknightMagicb, 10, HknightMagicb11); }
    internal static void HknightMagicb9(Ent self) { SetAnimofs(self, AnimHknightMagicb, 9, HknightMagicb10); HknightBigshot(self); }
    internal static void HknightMagicb8(Ent self) { SetAnimofs(self, AnimHknightMagicb, 8, HknightMagicb9); AiFace(self); }
    internal static void HknightMagicb7(Ent self) { SetAnimofs(self, AnimHknightMagicb, 7, HknightMagicb8); AiFace(self); }
    internal static void HknightMagicb6(Ent self) { SetAnimofs(self, AnimHknightMagicb, 6, HknightMagicb7); AiFace(self); }
    internal static void HknightMagicb5(Ent self) { SetAnimofs(self, AnimHknightMagicb, 5, HknightMagicb6); AiFace(self); }
    internal static void HknightMagicb4(Ent self) { SetAnimofs(self, AnimHknightMagicb, 4, HknightMagicb5); AiFace(self); }
    internal static void HknightMagicb3(Ent self) { SetAnimofs(self, AnimHknightMagicb, 3, HknightMagicb4); AiFace(self); }
    internal static void HknightMagicb2(Ent self) { SetAnimofs(self, AnimHknightMagicb, 2, HknightMagicb3); AiFace(self); }
    internal static void HknightMagicb1(Ent self) { SetAnimofs(self, AnimHknightMagicb, 1, HknightMagicb2); AiFace(self); }
    internal static void HknightMagicc11(Ent self) { SetAnimofs(self, AnimHknightMagicc, 11, HknightRun1); HknightShot(self, 3); }
    internal static void HknightMagicc10(Ent self) { SetAnimofs(self, AnimHknightMagicc, 10, HknightMagicc11); HknightShot(self, 2); }
    internal static void HknightMagicc9(Ent self) { SetAnimofs(self, AnimHknightMagicc, 9, HknightMagicc10); HknightShot(self, 1); }
    internal static void HknightMagicc8(Ent self) { SetAnimofs(self, AnimHknightMagicc, 8, HknightMagicc9); HknightShot(self, 0); }
    internal static void HknightMagicc7(Ent self) { SetAnimofs(self, AnimHknightMagicc, 7, HknightMagicc8); HknightShot(self, -1); }
    internal static void HknightMagicc6(Ent self) { SetAnimofs(self, AnimHknightMagicc, 6, HknightMagicc7); HknightShot(self, -2); }
    internal static void HknightMagicc5(Ent self) { SetAnimofs(self, AnimHknightMagicc, 5, HknightMagicc6); AiFace(self); }
    internal static void HknightMagicc4(Ent self) { SetAnimofs(self, AnimHknightMagicc, 4, HknightMagicc5); AiFace(self); }

    internal static void HknightMagicc3(Ent self)
    {
        SetAnimofs(self, AnimHknightMagicc, 3, HknightMagicc4);
        AiFace(self);
        if ((self.Spawnflags & 2) == 0 && IsQBJMap())
            PlaySound(self, ChWeaponSingle, "hknight/sword_ignite.wav", 0.5f, AttnNorm);
    }

    internal static void HknightMagicc2(Ent self) { SetAnimofs(self, AnimHknightMagicc, 2, HknightMagicc3); AiFace(self); }
    internal static void HknightMagicc1(Ent self) { SetAnimofs(self, AnimHknightMagicc, 1, HknightMagicc2); AiFace(self); }

    internal static void HknightMagic(Ent self)
    {
        if (Skill >= 2 && Random() > 0.2f)
        {
            if (Random() > 0.5f)
                HknightMagicb1(self);
            else
                HknightMagica1(self);
        }
        else
            HknightMagicc1(self);
    }

    internal static void HknightCharA16(Ent self) { SetAnimofs(self, AnimHknightCharA, 16, HknightRun1); AiCharge(self, 13); }
    internal static void HknightCharA15(Ent self) { SetAnimofs(self, AnimHknightCharA, 15, HknightCharA16); AiCharge(self, 21); }
    internal static void HknightCharA14(Ent self) { SetAnimofs(self, AnimHknightCharA, 14, HknightCharA15); AiCharge(self, 25); }
    internal static void HknightCharA13(Ent self) { SetAnimofs(self, AnimHknightCharA, 13, HknightCharA14); AiCharge(self, 14); }
    internal static void HknightCharA12(Ent self) { SetAnimofs(self, AnimHknightCharA, 12, HknightCharA13); AiCharge(self, 16); }

    internal static void HknightCharA11(Ent self)
    {
        SetAnimofs(self, AnimHknightCharA, 11, HknightCharA12);
        AiCharge(self, 18);
        AiMelee(self, DeathType.HellKnight, 60, true);
    }

    internal static void HknightCharA10(Ent self)
    {
        SetAnimofs(self, AnimHknightCharA, 10, HknightCharA11);
        AiCharge(self, 20);
        AiMelee(self, DeathType.HellKnight, 60, true);
    }

    internal static void HknightCharA9(Ent self)
    {
        SetAnimofs(self, AnimHknightCharA, 9, HknightCharA10);
        AiCharge(self, 20);
        AiMelee(self, DeathType.HellKnight, 60, true);
    }

    internal static void HknightCharA8(Ent self)
    {
        SetAnimofs(self, AnimHknightCharA, 8, HknightCharA9);
        AiCharge(self, 13);
        AiMelee(self, DeathType.HellKnight, 60, true);
    }

    internal static void HknightCharA7(Ent self)
    {
        SetAnimofs(self, AnimHknightCharA, 7, HknightCharA8);
        AiCharge(self, 21);
        AiMelee(self, DeathType.HellKnight, 60, true);
    }

    internal static void HknightCharA6(Ent self)
    {
        SetAnimofs(self, AnimHknightCharA, 6, HknightCharA7);
        AiCharge(self, 20);
        AiMelee(self, DeathType.HellKnight, 60, true);
    }

    internal static void HknightCharA5(Ent self) { SetAnimofs(self, AnimHknightCharA, 5, HknightCharA6); AiCharge(self, 14); WParryTrigger(self, 0); }
    internal static void HknightCharA4(Ent self) { SetAnimofs(self, AnimHknightCharA, 4, HknightCharA5); AiCharge(self, 16); }
    internal static void HknightCharA3(Ent self) { SetAnimofs(self, AnimHknightCharA, 3, HknightCharA4); AiCharge(self, 18); }
    internal static void HknightCharA2(Ent self) { SetAnimofs(self, AnimHknightCharA, 2, HknightCharA3); AiCharge(self, 25); }
    internal static void HknightCharA1(Ent self) { SetAnimofs(self, AnimHknightCharA, 1, HknightCharA2); AiCharge(self, 20); }

    internal static void HknightCharB6(Ent self)
    {
        SetAnimofs(self, AnimHknightCharB, 6, HknightCharB1);
        AiCharge(self, 28);
        AiMelee(self, DeathType.HellKnight, 60, true);
    }

    internal static void HknightCharB5(Ent self)
    {
        SetAnimofs(self, AnimHknightCharB, 5, HknightCharB6);
        AiCharge(self, 38);
        AiMelee(self, DeathType.HellKnight, 60, true);
    }

    internal static void HknightCharB4(Ent self)
    {
        SetAnimofs(self, AnimHknightCharB, 4, HknightCharB5);
        AiCharge(self, 42);
        AiMelee(self, DeathType.HellKnight, 60, true);
    }

    internal static void HknightCharB3(Ent self)
    {
        SetAnimofs(self, AnimHknightCharB, 3, HknightCharB4);
        AiCharge(self, 32);
        AiMelee(self, DeathType.HellKnight, 60, true);
    }

    internal static void HknightCharB2(Ent self)
    {
        SetAnimofs(self, AnimHknightCharB, 2, HknightCharB3);
        AiCharge(self, 37);
        AiMelee(self, DeathType.HellKnight, 60, true);
    }

    internal static void HknightCharB1(Ent self)
    {
        SetAnimofs(self, AnimHknightCharB, 1, HknightCharB2);
        WParryTrigger(self, 0);
        CheckContinueCharge(self);
        AiCharge(self, 33);
        AiMelee(self, DeathType.HellKnight, 60, true);
    }

    internal static void HknightSlice10(Ent self) { SetAnimofs(self, AnimHknightSlice, 10, HknightRun1); AiCharge(self, 3); }
    internal static void HknightSlice9(Ent self) { SetAnimofs(self, AnimHknightSlice, 9, HknightSlice10); AiMelee(self, DeathType.HellKnight, 60, true); }

    internal static void HknightSlice8(Ent self)
    {
        SetAnimofs(self, AnimHknightSlice, 8, HknightSlice9);
        AiCharge(self, 2);
        AiMelee(self, DeathType.HellKnight, 60, true);
    }

    internal static void HknightSlice7(Ent self)
    {
        SetAnimofs(self, AnimHknightSlice, 7, HknightSlice8);
        AiCharge(self, 8);
        AiMelee(self, DeathType.HellKnight, 60, true);
        MonsterFootstep(self, false);
    }

    internal static void HknightSlice6(Ent self)
    {
        SetAnimofs(self, AnimHknightSlice, 6, HknightSlice7);
        AiCharge(self, 15);
        AiMelee(self, DeathType.HellKnight, 60, true);
    }

    internal static void HknightSlice5(Ent self)
    {
        SetAnimofs(self, AnimHknightSlice, 5, HknightSlice6);
        AiCharge(self, 7);
        AiMelee(self, DeathType.HellKnight, 60, true);
    }

    internal static void HknightSlice4(Ent self) { SetAnimofs(self, AnimHknightSlice, 4, HknightSlice5); AiCharge(self, 4); WParryTrigger(self, 0); }

    internal static void HknightSlice3(Ent self)
    {
        SetAnimofs(self, AnimHknightSlice, 3, HknightSlice4);
        AiCharge(self, 13);
        MonsterFootstep(self, false);
    }

    internal static void HknightSlice2(Ent self) { SetAnimofs(self, AnimHknightSlice, 2, HknightSlice3); AiCharge(self, 6); }
    internal static void HknightSlice1(Ent self) { SetAnimofs(self, AnimHknightSlice, 1, HknightSlice2); AiCharge(self, 9); }
    internal static void HknightSmash11(Ent self) { SetAnimofs(self, AnimHknightSmash, 11, HknightRun1); AiCharge(self, 0); }
    internal static void HknightSmash10(Ent self) { SetAnimofs(self, AnimHknightSmash, 10, HknightSmash11); AiCharge(self, 0); }

    internal static void HknightSmash9(Ent self)
    {
        SetAnimofs(self, AnimHknightSmash, 9, HknightSmash10);
        AiCharge(self, 3);
        AiMelee(self, DeathType.HellKnight, 60, true);
        MonsterFootstep(self, false);
    }

    internal static void HknightSmash8(Ent self)
    {
        SetAnimofs(self, AnimHknightSmash, 8, HknightSmash9);
        AiCharge(self, 2);
        AiMelee(self, DeathType.HellKnight, 60, true);
    }

    internal static void HknightSmash7(Ent self)
    {
        SetAnimofs(self, AnimHknightSmash, 7, HknightSmash8);
        AiCharge(self, 12);
        AiMelee(self, DeathType.HellKnight, 60, true);
    }

    internal static void HknightSmash6(Ent self)
    {
        SetAnimofs(self, AnimHknightSmash, 6, HknightSmash7);
        AiCharge(self, 7);
        AiMelee(self, DeathType.HellKnight, 60, true);
    }

    internal static void HknightSmash5(Ent self)
    {
        SetAnimofs(self, AnimHknightSmash, 5, HknightSmash6);
        AiCharge(self, 10);
        AiMelee(self, DeathType.HellKnight, 60, true);
    }

    internal static void HknightSmash4(Ent self)
    {
        SetAnimofs(self, AnimHknightSmash, 4, HknightSmash5);
        AiCharge(self, 11);
        WParryTrigger(self, 0);
        MonsterFootstep(self, false);
    }

    internal static void HknightSmash3(Ent self) { SetAnimofs(self, AnimHknightSmash, 3, HknightSmash4); AiCharge(self, 9); }
    internal static void HknightSmash2(Ent self) { SetAnimofs(self, AnimHknightSmash, 2, HknightSmash3); AiCharge(self, 13); }
    internal static void HknightSmash1(Ent self) { SetAnimofs(self, AnimHknightSmash, 1, HknightSmash2); AiCharge(self, 1); }

    internal static void HknightWatk22(Ent self)
    {
        SetAnimofs(self, AnimHknightWAttack, 22, HknightRun1);
        AiCharge(self, 3);
        MonsterFootstep(self, false);
    }

    internal static void HknightWatk21(Ent self) { SetAnimofs(self, AnimHknightWAttack, 21, HknightWatk22); AiCharge(self, 7); }
    internal static void HknightWatk20(Ent self) { SetAnimofs(self, AnimHknightWAttack, 20, HknightWatk21); AiCharge(self, 6); }

    internal static void HknightWatk19(Ent self)
    {
        SetAnimofs(self, AnimHknightWAttack, 19, HknightWatk20);
        AiCharge(self, 4);
        AiMelee(self, DeathType.HellKnight, 60, true);
    }

    internal static void HknightWatk18(Ent self)
    {
        SetAnimofs(self, AnimHknightWAttack, 18, HknightWatk19);
        AiCharge(self, 3);
        AiMelee(self, DeathType.HellKnight, 60, true);
    }

    internal static void HknightWatk17(Ent self)
    {
        SetAnimofs(self, AnimHknightWAttack, 17, HknightWatk18);
        AiCharge(self, 1);
        AiMelee(self, DeathType.HellKnight, 60, true);
    }

    internal static void HknightWatk16(Ent self) { SetAnimofs(self, AnimHknightWAttack, 16, HknightWatk17); AiCharge(self, 1); WParryTrigger(self, 0); }
    internal static void HknightWatk15(Ent self) { SetAnimofs(self, AnimHknightWAttack, 15, HknightWatk16); AiCharge(self, 0); }
    internal static void HknightWatk14(Ent self) { SetAnimofs(self, AnimHknightWAttack, 14, HknightWatk15); AiCharge(self, 0); }
    internal static void HknightWatk13(Ent self) { SetAnimofs(self, AnimHknightWAttack, 13, HknightWatk14); AiCharge(self, 0); }

    internal static void HknightWatk12(Ent self)
    {
        SetAnimofs(self, AnimHknightWAttack, 12, HknightWatk13);
        AiCharge(self, 2);
        AiMelee(self, DeathType.HellKnight, 60, true);
    }

    internal static void HknightWatk11(Ent self)
    {
        SetAnimofs(self, AnimHknightWAttack, 11, HknightWatk12);
        AiCharge(self, 2);
        AiMelee(self, DeathType.HellKnight, 60, true);
        MonsterFootstep(self, false);
    }

    internal static void HknightWatk10(Ent self)
    {
        SetAnimofs(self, AnimHknightWAttack, 10, HknightWatk11);
        AiCharge(self, 3);
        AiMelee(self, DeathType.HellKnight, 60, true);
    }

    internal static void HknightWatk9(Ent self) { SetAnimofs(self, AnimHknightWAttack, 9, HknightWatk10); AiCharge(self, 5); WParryTrigger(self, 0); }
    internal static void HknightWatk8(Ent self) { SetAnimofs(self, AnimHknightWAttack, 8, HknightWatk9); AiCharge(self, 4); }
    internal static void HknightWatk7(Ent self) { SetAnimofs(self, AnimHknightWAttack, 7, HknightWatk8); AiCharge(self, 1); }
    internal static void HknightWatk6(Ent self) { SetAnimofs(self, AnimHknightWAttack, 6, HknightWatk7); AiMelee(self, DeathType.HellKnight, 60, true); }
    internal static void HknightWatk5(Ent self) { SetAnimofs(self, AnimHknightWAttack, 5, HknightWatk6); AiMelee(self, DeathType.HellKnight, 60, true); }
    internal static void HknightWatk4(Ent self) { SetAnimofs(self, AnimHknightWAttack, 4, HknightWatk5); AiMelee(self, DeathType.HellKnight, 60, true); }
    internal static void HknightWatk3(Ent self) { SetAnimofs(self, AnimHknightWAttack, 3, HknightWatk4); AiCharge(self, 0); WParryTrigger(self, 0); }
    internal static void HknightWatk2(Ent self) { SetAnimofs(self, AnimHknightWAttack, 2, HknightWatk3); AiCharge(self, 0); }
    internal static void HknightWatk1(Ent self) { SetAnimofs(self, AnimHknightWAttack, 1, HknightWatk2); AiCharge(self, 2); }

    internal static void HkIdleSound(Ent self)
    {
        if (Random() < 0.2f)
        {
            if ((self.Spawnflags & 2) != 0)
                PlaySound(self, ChVoice, "statue/idle.wav", 1, AttnIdle);
            else if (IsQBJMap())
            {
                float r = Random() * 4;
                if (r < 1)
                    PlaySound(self, ChVoice, "hknight/hknight_idle_1.wav", 1, AttnIdle);
                else if (r < 2)
                    PlaySound(self, ChVoice, "hknight/hknight_idle_2.wav", 1, AttnIdle);
                else if (r < 3)
                    PlaySound(self, ChVoice, "hknight/hknight_idle_3.wav", 1, AttnIdle);
                else
                    PlaySound(self, ChVoice, "hknight/hknight_idle_4.wav", 1, AttnIdle);
            }
            else
                PlaySound(self, ChVoice, "hknight/idle.wav", 1, AttnIdle);
        }
    }

    internal static void HknightPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (deathtype != DeathType.Generic && (Random() * 30) > damage)
            return;
        if ((self.Spawnflags & 2) != 0)
            PlaySound(self, ChVoice, "statue/pain.wav", 1, AttnNorm);
        else if (IsQBJMap())
        {
            float r = Random() * 4;
            if (r < 1)
                PlaySound(self, ChVoice, "hknight/sword_woosh1.wav", 1, AttnNorm);
            else if (r < 2)
                PlaySound(self, ChVoice, "hknight/sword_woosh2.wav", 1, AttnNorm);
            else if (r < 3)
                PlaySound(self, ChVoice, "hknight/sword_woosh3.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "hknight/sword_woosh4.wav", 1, AttnNorm);
        }
        else
            PlaySound(self, ChVoice, "hknight/pain1.wav", 1, AttnNorm);
        if (Time - self.PainFinished > 5)
        {
            self.PainFinished = Time + 1;
            HknightPain1(self);
            return;
        }
        self.PainFinished = Time + 2;
        HknightPain1(self);
    }

    internal static void HknightMelee(Ent self)
    {
        self.HknightType = self.HknightType + 1;
        if ((self.Spawnflags & 2) == 0 && IsQBJMap())
        {
            float r = Random() * 4;
            if (r < 1)
                PlaySound(self, ChWeaponSingle, "hknight/sword_woosh1.wav", 1, AttnNorm);
            else if (r < 2)
                PlaySound(self, ChWeaponSingle, "hknight/sword_woosh2.wav", 1, AttnNorm);
            else if (r < 3)
                PlaySound(self, ChWeaponSingle, "hknight/sword_woosh3.wav", 1, AttnNorm);
            else
                PlaySound(self, ChWeaponSingle, "hknight/sword_woosh4.wav", 1, AttnNorm);
        }
        else
            PlaySound(self, ChWeaponSingle, "hknight/slash1.wav", 1, AttnNorm);
        if (self.HknightType == 1)
            HknightSlice1(self);
        else if (self.HknightType == 2)
            HknightSmash1(self);
        else if (self.HknightType == 3)
        {
            HknightWatk1(self);
            self.HknightType = 0;
        }
    }

    internal static void HknightPause(Ent self, Ent actor, Ent trigger)
    {
        PlaySound(self, ChVoice, "statue/see.wav", 1, AttnNorm);
        self.Takedamage = DamageAim;
        self.ThStand = HknightStand1;
        self.ThWalk = HknightWalk1;
        self.ThRun = HknightRun1;
        self.ThMelee = HknightMelee;
        self.ThMissile = HknightMagic;
        self.ThPain = HknightPain;
        self.ThDie = HknightDie;
        self.Use = null;
        self.Enemy = actor;
        self.Nextthink = Time + 0.1f;
        SetThink(self, FoundTarget);
        self.Delay = 0;
    }

    internal static void HknightPause1(Ent self)
    {
        self.Takedamage = DamageNo;
        self.Use = HknightPause;
        SetThink(self, HknightPause1);
        self.Nextthink = Time + 0.1f;
    }

    internal static void SpawnMonsterHellKnight(Ent self)
    {
        if (Substring(World.Model, 0, 9) == "maps/mcj_")
        {
            float r = Random();
            if (r < 0.33f)
                MonsterStart(self, true, Monsters.Blaze);
            else if (r < 0.66f)
                MonsterStart(self, true, Monsters.Piglin);
            else
                MonsterStart(self, true, Monsters.Breeze);
            return;
        }
        if (CoopMode == 2 && Random() < 0.5f)
        {
            MonsterStart(self, true, Monsters.DarkKnight);
            return;
        }
        MonsterStart(self, true, Monsters.HellKnight);
    }

    internal static void SpawnMonsterGolem(Ent self) { MonsterStart(self, true, Monsters.HellKnight); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if ((actor.Spawnflags & 2) != 0 && !IsRogueMap())
        {
            actor.Skin = 0;
            actor.Spawnflags &= ~2;
        }
        if (!((actor.Spawnflags & 2) != 0))
        {
            if (IsQBJMap())
            {
                SetModel(actor, "progs/hknight_qbj.mdl");
                SetSize(actor, self.Mins, self.Maxs);
            }
        }
        actor.Health = 250;
        actor.Gibhealth = -40;
        if ((actor.Spawnflags & 2) != 0)
        {
            if (actor.Frame == 0)
                actor.Frame = 73;
            actor.Skin = 1;
            actor.Use = HknightPause;
            actor.ThStand = HknightPause1;
            actor.ThWalk = HknightPause1;
            actor.ThRun = HknightPause1;
        }
        else
        {
            actor.ThStand = HknightStand1;
            actor.ThWalk = HknightWalk1;
            actor.ThRun = HknightRun1;
            actor.ThMelee = HknightMelee;
            if (Skill > 0)
                actor.ThMissile = HknightMagic;
            actor.ThPain = HknightPain;
            actor.ThDie = HknightDie;
        }
        actor.Steptype = FsTypeheavy;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        if ((actor.Spawnflags & 2) != 0 && actor.Takedamage == DamageNo)
        {
            actor.Enemy = World;
            return false;
        }
        if (actor.Skin == 0)
        {
            if (IsQBJMap())
            {
                float r = Random() * 4;
                if (r < 1)
                    PlaySound(actor, ChVoice, "hknight/hknight_sight_1.wav", 1, AttnNorm);
                else if (r < 2)
                    PlaySound(actor, ChVoice, "hknight/hknight_sight_2.wav", 1, AttnNorm);
                else if (r < 3)
                    PlaySound(actor, ChVoice, "hknight/hknight_sight_3.wav", 1, AttnNorm);
                else
                    PlaySound(actor, ChVoice, "hknight/hknight_sight_4.wav", 1, AttnNorm);
            }
            else
                PlaySound(actor, ChVoice, "hknight/sight1.wav", 1, AttnNorm);
        }
        return true;
    }

    internal static void StarFire(QuakeMonsterScript? self, Ent actor, EntitySlot weaponentity)
    {
        QuakeMonsterScript? mon = Monsters.Knight;
        if (mon.StarFire is not null)
            mon.StarFire?.Invoke(mon, actor, weaponentity);
    }
}
