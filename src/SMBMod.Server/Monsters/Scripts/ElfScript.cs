#nullable disable warnings
// Converted from common/monsters/monster/elf.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class ElfScript
{
    internal const int AnimElfStand = 0;
    internal const int AnimElfSkip = 8;
    internal const int AnimElfWalk = 18;
    internal const int AnimElfSurprise = 30;
    internal const int AnimElfMagic = 37;
    internal const int AnimElfJump = 49;
    internal const int AnimElfAttack = 57;
    internal const int AnimElfPain = 62;
    internal const int AnimElfAmbush = 67;
    internal const int AnimElfBdeath = 79;
    internal const int AnimElfDeath = 94;
    internal const int MonElfMagic = 2;

    internal static void ElfIdlesound(Ent self)
    {
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "xmas/elf/idle.wav", 1, AttnIdle);
    }

    internal static void ElfStand8(Ent self) { SetAnimofs(self, AnimElfStand, 8, ElfStand1); AiStand(self); }
    internal static void ElfStand7(Ent self) { SetAnimofs(self, AnimElfStand, 7, ElfStand8); AiStand(self); }
    internal static void ElfStand6(Ent self) { SetAnimofs(self, AnimElfStand, 6, ElfStand7); AiStand(self); }
    internal static void ElfStand5(Ent self) { SetAnimofs(self, AnimElfStand, 5, ElfStand6); AiStand(self); }
    internal static void ElfStand4(Ent self) { SetAnimofs(self, AnimElfStand, 4, ElfStand5); AiStand(self); }
    internal static void ElfStand3(Ent self) { SetAnimofs(self, AnimElfStand, 3, ElfStand4); AiStand(self); }
    internal static void ElfStand2(Ent self) { SetAnimofs(self, AnimElfStand, 2, ElfStand3); AiStand(self); }
    internal static void ElfStand1(Ent self) { SetAnimofs(self, AnimElfStand, 1, ElfStand2); ElfIdlesound(self); AiStand(self); }
    internal static void ElfWalk12(Ent self) { SetAnimofs(self, AnimElfWalk, 12, ElfWalk1); AiWalk(self, 3); }
    internal static void ElfWalk11(Ent self) { SetAnimofs(self, AnimElfWalk, 11, ElfWalk12); AiWalk(self, 2); }
    internal static void ElfWalk10(Ent self) { SetAnimofs(self, AnimElfWalk, 10, ElfWalk11); AiWalk(self, 0); }
    internal static void ElfWalk9(Ent self) { SetAnimofs(self, AnimElfWalk, 9, ElfWalk10); AiWalk(self, 4); MonsterFootstep(self, false); }
    internal static void ElfWalk8(Ent self) { SetAnimofs(self, AnimElfWalk, 8, ElfWalk9); AiWalk(self, 6); }
    internal static void ElfWalk7(Ent self) { SetAnimofs(self, AnimElfWalk, 7, ElfWalk8); AiWalk(self, 10); }
    internal static void ElfWalk6(Ent self) { SetAnimofs(self, AnimElfWalk, 6, ElfWalk7); AiWalk(self, 3); }
    internal static void ElfWalk5(Ent self) { SetAnimofs(self, AnimElfWalk, 5, ElfWalk6); AiWalk(self, 2); }
    internal static void ElfWalk4(Ent self) { SetAnimofs(self, AnimElfWalk, 4, ElfWalk5); AiWalk(self, 0); }
    internal static void ElfWalk3(Ent self) { SetAnimofs(self, AnimElfWalk, 3, ElfWalk4); AiWalk(self, 4); MonsterFootstep(self, false); }
    internal static void ElfWalk2(Ent self) { SetAnimofs(self, AnimElfWalk, 2, ElfWalk3); AiWalk(self, 6); }
    internal static void ElfWalk1(Ent self) { SetAnimofs(self, AnimElfWalk, 1, ElfWalk2); ElfIdlesound(self); AiWalk(self, 10); }
    internal static void ElfRun10(Ent self) { SetAnimofs(self, AnimElfSkip, 10, ElfRun1); AiRun(self, 8); }
    internal static void ElfRun9(Ent self) { SetAnimofs(self, AnimElfSkip, 9, ElfRun10); AiRun(self, 12); MonsterFootstep(self, false); }
    internal static void ElfRun8(Ent self) { SetAnimofs(self, AnimElfSkip, 8, ElfRun9); AiRun(self, 20); }
    internal static void ElfRun7(Ent self) { SetAnimofs(self, AnimElfSkip, 7, ElfRun8); AiRun(self, 6); }
    internal static void ElfRun6(Ent self) { SetAnimofs(self, AnimElfSkip, 6, ElfRun7); AiRun(self, 1); }
    internal static void ElfRun5(Ent self) { SetAnimofs(self, AnimElfSkip, 5, ElfRun6); AiRun(self, 8); }
    internal static void ElfRun4(Ent self) { SetAnimofs(self, AnimElfSkip, 4, ElfRun5); AiRun(self, 12); MonsterFootstep(self, false); }
    internal static void ElfRun3(Ent self) { SetAnimofs(self, AnimElfSkip, 3, ElfRun4); AiRun(self, 20); }
    internal static void ElfRun2(Ent self) { SetAnimofs(self, AnimElfSkip, 2, ElfRun3); AiRun(self, 6); }
    internal static void ElfRun1(Ent self) { SetAnimofs(self, AnimElfSkip, 1, ElfRun2); ElfIdlesound(self); AiRun(self, 1); }
    internal static void ElfSlide7(Ent self) { SetAnimofs(self, AnimElfSurprise, 7, ElfRun1); AiRun(self, 2); }
    internal static void ElfSlide6(Ent self) { SetAnimofs(self, AnimElfSurprise, 6, ElfSlide7); AiRunSlide(self, 3); }
    internal static void ElfSlide5(Ent self) { SetAnimofs(self, AnimElfSurprise, 5, ElfSlide6); AiRunSlide(self, 4); }
    internal static void ElfSlide4(Ent self) { SetAnimofs(self, AnimElfSurprise, 4, ElfSlide5); AiRunSlide(self, 6); }
    internal static void ElfSlide3(Ent self) { SetAnimofs(self, AnimElfSurprise, 3, ElfSlide4); AiRunSlide(self, 6); }
    internal static void ElfSlide2(Ent self) { SetAnimofs(self, AnimElfSurprise, 2, ElfSlide3); AiRunSlide(self, 4); }
    internal static void ElfSlide1(Ent self) { SetAnimofs(self, AnimElfSurprise, 1, ElfSlide2); AiRunSlide(self, 2); ElfIdlesound(self); }

    internal static void ElfLaunchProjectile(Ent self, Vector3 org, Vector3 dir)
    {
        Ent newmis = LaunchSpike(self, org, dir);
        SetModel(newmis, "progs/xmas/proj_elfsnow.mdl");
        SetMovetype(newmis, MovetypeToss);
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Frame = Rint((Random() * 9));
        newmis.Dmg = 12;
        newmis.Velocity = dir * 600;
        newmis.Velocity = newmis.Velocity with { Z = 200 };
        newmis.Avelocity = RandomVec() * 200;
        newmis.Projectiledeathtype = DeathType.Elf;
    }

    internal static void ElfShot(Ent self, float sideang)
    {
        if (!self.Enemy || self.Health < 1)
            return;
        self.Effects |= EfMuzzleflash;
        if (sideang < 0)
            PlaySound(self, ChWeaponSingle, "xmas/elf/attack1.wav", 1, AttnNorm);
        FixedMakeVectors(self.Angles);
        Vector3 org = self.Origin + AttackVector(V(10, 0, 4));
        Vector3 vec = v_right * (sideang + (Random() * 10));
        Vector3 dir = Normalize((self.Enemy.Origin + vec) - org);
        ElfLaunchProjectile(self, org, dir);
    }

    internal static void ElfMagic12(Ent self) { SetAnimofs(self, AnimElfMagic, 1, ElfRun1); }
    internal static void ElfMagic11(Ent self) { SetAnimofs(self, AnimElfMagic, 2, ElfMagic12); }
    internal static void ElfMagic10(Ent self) { SetAnimofs(self, AnimElfMagic, 3, ElfMagic11); ElfShot(self, 0.1f); }
    internal static void ElfMagic9(Ent self) { SetAnimofs(self, AnimElfMagic, 4, ElfMagic10); ElfShot(self, 0); }
    internal static void ElfMagic8(Ent self) { SetAnimofs(self, AnimElfMagic, 5, ElfMagic9); ElfShot(self, -0.1f); }
    internal static void ElfMagic7(Ent self) { SetAnimofs(self, AnimElfMagic, 6, ElfMagic8); AiFace(self); }
    internal static void ElfMagic6(Ent self) { SetAnimofs(self, AnimElfMagic, 7, ElfMagic7); AiFace(self); }
    internal static void ElfMagic5(Ent self) { SetAnimofs(self, AnimElfMagic, 8, ElfMagic6); AiFace(self); }
    internal static void ElfMagic4(Ent self) { SetAnimofs(self, AnimElfMagic, 9, ElfMagic5); AiFace(self); }
    internal static void ElfMagic3(Ent self) { SetAnimofs(self, AnimElfMagic, 10, ElfMagic4); AiFace(self); }
    internal static void ElfMagic2(Ent self) { SetAnimofs(self, AnimElfMagic, 11, ElfMagic3); AiFace(self); }

    internal static void ElfMagic1(Ent self)
    {
        SetAnimofs(self, AnimElfMagic, 12, ElfMagic2);
        PlaySound(self, ChWeaponSingle, "xmas/elf/magic.wav", 1, AttnNorm);
    }

    internal static void ElfMelee(Ent self)
    {
        if (!self.Enemy)
            return;
        if (self.Health < 1)
            return;
        if (self.Enemy.Takedamage == 0)
            return;
        AiCharge(self, 10);
        if (!AiCheckmelee(self, 60, 0))
            return;
        if (Random() < 0.5f)
            PlaySound(self, ChWeaponSingle, "xmas/elf/cane_hit1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChWeaponSingle, "xmas/elf/cane_hit2.wav", 1, AttnNorm);
        float ldmg = Max(1, (Random() + Random() + Random()) * 3);
        TDamage(self.Enemy, self, self, ldmg, DeathType.Elf);
        SpawnTouchblood(self, ldmg * 3, self.Enemy);
    }

    internal static void ElfCane5(Ent self)
    {
        SetAnimofs(self, AnimElfAttack, 5, ElfRun1);
        if (AiCheckmelee(self, 60, 0) && self.Enemy.Health > 0)
        {
            if (self.Health > 0)
                SetThink(self, ElfCane1);
        }
    }

    internal static void ElfCane4(Ent self) { SetAnimofs(self, AnimElfAttack, 4, ElfCane5); }
    internal static void ElfCane3(Ent self) { SetAnimofs(self, AnimElfAttack, 3, ElfCane4); ElfMelee(self); }
    internal static void ElfCane2(Ent self) { SetAnimofs(self, AnimElfAttack, 2, ElfCane3); AiCharge(self, 5); }

    internal static void ElfCane1(Ent self)
    {
        SetAnimofs(self, AnimElfAttack, 1, ElfCane2);
        AiCharge(self, 5);
        if (Random() < 0.5f)
            PlaySound(self, ChWeaponSingle, "xmas/elf/cane_swipe1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChWeaponSingle, "xmas/elf/cane_swipe2.wav", 1, AttnNorm);
    }

    internal static void ElfJumpTouch(Ent self, Ent toucher)
    {
        if (self.Health <= 0)
            return;
        AiJumpbreakable(self, toucher, 20);
        SetTouch(self, null);
        self.Count += 1;
        SetThink(self, ElfLeap7);
        if (self.Classname != toucher.Classname && toucher.Takedamage != 0)
        {
            if (VLen(self.Velocity) > 300)
            {
                float ldmg = 5 + 5 * Random();
                TDamage(toucher, self, self, ldmg, DeathType.Elf);
                SpawnTouchblood(self.Enemy, ldmg * 3, self.Enemy);
            }
        }
        if (!TCheckbottom(self))
        {
            if (IsOnGround(self))
            {
                if (self.Count < 2)
                    SetThink(self, ElfLeap1);
            }
        }
        self.Nextthink = Time + 0.1f;
    }

    internal static void ElfLeap8(Ent self)
    {
        SetAnimofs(self, AnimElfJump, 8, ElfRun1);
        self.Angles = self.Angles with { Z = 0 };
        self.Angles = self.Angles with { X = self.Angles.Z };
    }

    internal static void ElfLeap7(Ent self) { SetAnimofs(self, AnimElfJump, 7, ElfLeap8); MonsterFootstep(self, false); }

    internal static void ElfLeap6(Ent self)
    {
        SetAnimofs(self, AnimElfJump, 6, ElfLeap7);
        if (self.Velocity == Vector3.Zero || self.Oldorigin == self.Origin)
        {
            self.IdealYaw = Random() * 360;
            SetThink(self, ElfLeap3);
        }
        self.Oldorigin = self.Origin;
    }

    internal static void ElfLeap5(Ent self) { SetAnimofs(self, AnimElfJump, 5, ElfLeap6); }
    internal static void ElfLeap4(Ent self) { SetAnimofs(self, AnimElfJump, 4, ElfLeap5); }

    internal static void ElfLeap3(Ent self)
    {
        SetAnimofs(self, AnimElfJump, 3, ElfLeap4);
        AiFace(self);
        self.JumpFlag = Time + 2;
        SetTouch(self, ElfJumpTouch);
        FixedMakeVectors(self.Angles);
        self.Velocity = (v_forward * 400) + (V(0, 0, 1) * 200);
        SetOrigin(self, self.Origin + V(0, 0, 4));
        UnsetOnGround(self);
        self.Oldorigin = self.Origin;
    }

    internal static void ElfLeap2(Ent self) { SetAnimofs(self, AnimElfJump, 2, ElfLeap3); AiFace(self); }

    internal static void ElfLeap1(Ent self)
    {
        SetAnimofs(self, AnimElfJump, 1, ElfLeap2);
        AiFace(self);
        self.JumpFlag = Time + 2;
        if (Random() < 0.5f)
            PlaySound(self, ChWeaponSingle, "xmas/elf/jump1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChWeaponSingle, "xmas/elf/jump2.wav", 1, AttnNorm);
    }

    internal static void ElfPain5(Ent self) { SetAnimofs(self, AnimElfPain, 5, ElfRun1); }
    internal static void ElfPain4(Ent self) { SetAnimofs(self, AnimElfPain, 4, ElfPain5); }
    internal static void ElfPain3(Ent self) { SetAnimofs(self, AnimElfPain, 3, ElfPain4); }
    internal static void ElfPain2(Ent self) { SetAnimofs(self, AnimElfPain, 2, ElfPain3); }
    internal static void ElfPain1(Ent self) { SetAnimofs(self, AnimElfPain, 1, ElfPain2); }

    internal static void ElfPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        PlaySound(self, ChVoice, "xmas/elf/pain.wav", 1, AttnNorm);
        if (Random() < 0.5f)
        {
            self.PainFinished = Time + 1;
            ElfPain1(self);
        }
        else
        {
            self.Axhitme = false;
            self.PainFinished = Time + 1;
            ElfPain1(self);
        }
    }

    internal static void ElfDie9(Ent self) { SetAnimofs(self, AnimElfDeath, 9, ElfDie9); CorpseThink(self); }
    internal static void ElfDie8(Ent self) { SetAnimofs(self, AnimElfDeath, 8, ElfDie9); }
    internal static void ElfDie7(Ent self) { SetAnimofs(self, AnimElfDeath, 7, ElfDie8); }

    internal static void ElfDie6(Ent self)
    {
        SetAnimofs(self, AnimElfDeath, 6, ElfDie7);
        PlaySound(self, ChWeaponSingle, "gibs/gibmetala.wav", 1, AttnNorm);
    }

    internal static void ElfDie5(Ent self) { SetAnimofs(self, AnimElfDeath, 5, ElfDie6); }
    internal static void ElfDie4(Ent self) { SetAnimofs(self, AnimElfDeath, 4, ElfDie5); }
    internal static void ElfDie3(Ent self) { SetAnimofs(self, AnimElfDeath, 3, ElfDie4); }
    internal static void ElfDie2(Ent self) { SetAnimofs(self, AnimElfDeath, 2, ElfDie3); }
    internal static void ElfDie1(Ent self) { SetAnimofs(self, AnimElfDeath, 1, ElfDie2); self.Solid = SolidNot; }
    internal static void ElfDieb9(Ent self) { SetAnimofs(self, AnimElfBdeath, 9, ElfDieb9); CorpseThink(self); }
    internal static void ElfDieb8(Ent self) { SetAnimofs(self, AnimElfBdeath, 8, ElfDieb9); AiBack(self, 4); }
    internal static void ElfDieb7(Ent self) { SetAnimofs(self, AnimElfBdeath, 7, ElfDieb8); }
    internal static void ElfDieb6(Ent self) { SetAnimofs(self, AnimElfBdeath, 6, ElfDieb7); }
    internal static void ElfDieb5(Ent self) { SetAnimofs(self, AnimElfBdeath, 5, ElfDieb6); }
    internal static void ElfDieb4(Ent self) { SetAnimofs(self, AnimElfBdeath, 4, ElfDieb5); }
    internal static void ElfDieb3(Ent self) { SetAnimofs(self, AnimElfBdeath, 3, ElfDieb4); }
    internal static void ElfDieb2(Ent self) { SetAnimofs(self, AnimElfBdeath, 2, ElfDieb3); }
    internal static void ElfDieb1(Ent self) { SetAnimofs(self, AnimElfBdeath, 1, ElfDieb2); self.Solid = SolidNot; }

    internal static void ElfDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/xmas/h_elf.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/xmas/gib_elfcane.mdl", self.Health);
                for (int j = 0; j < Floor(Random() * 6); j += 1)
                    ThrowGib(self, inflictor, "progs/xmas/gib_snowball.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        if (Random() < 0.5f)
            PlaySound(self, ChanBody, "xmas/elf/death1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChanBody, "xmas/elf/death2.wav", 1, AttnNorm);
        if (Random() > 0.5f)
            ElfDie1(self);
        else
            ElfDieb1(self);
    }

    internal static bool ElfCheckAttack(Ent self)
    {
        Ent targ = self.Enemy;
        if (self.EnemyRange == RangeFar)
            return false;
        if (Time < self.AttackFinished)
            return false;
        if (AiCheckmelee(self, 60, 0))
        {
            self.AttackState = AsMelee;
            return true;
        }
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        TraceLine(spot1, spot2, MoveNormal, self);
        if (trace_inopen && trace_inwater)
            return false;
        bool drivingCheck = true;
        if (trace_ent != targ && drivingCheck)
            return false;
        if ((self.Spawnflags & MonElfMagic) != 0)
        {
            float chance = 0;
            if (self.EnemyRange == RangeMelee)
                chance = 0.9f;
            else if (self.EnemyRange == RangeNear)
                chance = 0.6f;
            else if (self.EnemyRange == RangeMid)
                chance = 0.2f;
            if (Random() < chance && self.ThMissile is not null)
            {
                self.StartMissile();
                self.AttackFinished = Time + (2 + 2 * Random());
                return true;
            }
            else if (self.EnemyRange == RangeMid)
            {
                if (self.AttackState != AsStraight)
                {
                    self.AttackState = AsStraight;
                    if (self.ThRun is not null)
                        self.ThRun?.Invoke(self);
                }
            }
            else if (self.AttackState != AsSliding)
            {
                self.AttackState = AsSliding;
                ElfSlide1(self);
            }
        }
        else
        {
            if (self.JumpFlag < Time)
            {
                if (self.Origin.Z + self.Mins.Z > self.Enemy.Origin.Z + self.Enemy.Mins.Z + 0.75f * self.Enemy.Size.Z)
                    return false;
                if (self.Origin.Z + self.Maxs.Z < self.Enemy.Origin.Z + self.Enemy.Mins.Z + 0.25f * self.Enemy.Size.Z)
                    return false;
                if (VLen(self.Enemy.Origin - self.Origin) < 80)
                    return false;
                if (VLen(self.Enemy.Origin - self.Origin) > 200)
                    return false;
                if (self.Enemy.Origin.Z > self.Origin.Z)
                    return false;
                ElfLeap1(self);
                return true;
            }
        }
        return false;
    }

    internal static void SpawnMonsterXmasElf(Ent self) { MonsterStart(self, true, Monsters.Elf); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (Random() <= 0.33f)
            actor.Spawnflags |= MonElfMagic;
        if ((actor.Spawnflags & MonElfMagic) != 0)
        {
            actor.Health = 75;
            actor.ThMissile = ElfMagic1;
            actor.Skin = 2;
        }
        else
        {
            actor.Health = 30;
            if (Random() < 0.5f)
                actor.Skin = 1;
            else
                actor.Skin = 0;
        }
        actor.Gibhealth = -20;
        actor.Checkattack = ElfCheckAttack;
        actor.ThStand = ElfStand1;
        actor.ThWalk = ElfWalk1;
        actor.ThRun = ElfRun1;
        actor.ThMelee = ElfCane1;
        actor.ThPain = ElfPain;
        actor.ThDie = ElfDie;
        actor.Steptype = FsTypelight;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        float r = Random();
        if (r < 0.25f)
            PlaySound(actor, ChVoice, "xmas/elf/sight1.wav", 1, AttnNorm);
        else if (r < 0.5f)
            PlaySound(actor, ChVoice, "xmas/elf/sight2.wav", 1, AttnNorm);
        else if (r < 0.75f)
            PlaySound(actor, ChVoice, "xmas/elf/sight3.wav", 1, AttnNorm);
        else
            PlaySound(actor, ChVoice, "xmas/elf/sight4.wav", 1, AttnNorm);
        return true;
    }
}
