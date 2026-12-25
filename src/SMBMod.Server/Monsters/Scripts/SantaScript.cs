#nullable disable warnings
// Converted from common/monsters/monster/santa.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class SantaScript
{
    internal const int AnimSantaStand = 0;
    internal const int AnimSantaRun = 6;
    internal const int AnimSantaLounge = 12;
    internal const int AnimSantaVictory = 18;
    internal const int AnimSantaAttack = 28;
    internal const int AnimSantaSack = 32;
    internal const int AnimSantaPainA = 42;
    internal const int AnimSantaPainB = 47;
    internal const int AnimSantaDeath = 52;
    internal const int AnimSantaBdeath = 62;
    internal const int AnimSantaSitA = 71;
    internal const int AnimSantaSitB = 78;
    internal const int MonSantaGood = 2;

    internal static void SantaSeatA7(Ent self)
    {
        SetAnimofs(self, AnimSantaSitA, 7, SantaSeatA1);
        if (self.ThStand is not null)
            self.ThStand?.Invoke(self);
    }

    internal static void SantaSeatA6(Ent self) { SetAnimofs(self, AnimSantaSitA, 6, SantaSeatA7); }
    internal static void SantaSeatA5(Ent self) { SetAnimofs(self, AnimSantaSitA, 5, SantaSeatA6); }
    internal static void SantaSeatA4(Ent self) { SetAnimofs(self, AnimSantaSitA, 4, SantaSeatA5); }
    internal static void SantaSeatA3(Ent self) { SetAnimofs(self, AnimSantaSitA, 3, SantaSeatA4); }
    internal static void SantaSeatA2(Ent self) { SetAnimofs(self, AnimSantaSitA, 2, SantaSeatA3); }
    internal static void SantaSeatA1(Ent self) { SetAnimofs(self, AnimSantaSitA, 1, SantaSeatA2); }

    internal static void SantaSeatB6(Ent self)
    {
        SetAnimofs(self, AnimSantaSitB, 6, SantaSeatB1);
        if (self.ThStand is not null)
            self.ThStand?.Invoke(self);
    }

    internal static void SantaSeatB5(Ent self) { SetAnimofs(self, AnimSantaSitB, 5, SantaSeatB6); }
    internal static void SantaSeatB4(Ent self) { SetAnimofs(self, AnimSantaSitB, 4, SantaSeatB5); }
    internal static void SantaSeatB3(Ent self) { SetAnimofs(self, AnimSantaSitB, 3, SantaSeatB4); }
    internal static void SantaSeatB2(Ent self) { SetAnimofs(self, AnimSantaSitB, 2, SantaSeatB3); }
    internal static void SantaSeatB1(Ent self) { SetAnimofs(self, AnimSantaSitB, 1, SantaSeatB2); }

    internal static void SantaTrigger(Ent self, Ent actor, Ent trigger)
    {
        if (self.Waitmin < 0 || self.Waitmin > Time)
            return;
        self.Waitmin = -1;
        self.Use = null;
        PlaySound(self, ChWeaponSingle, "xmas/santa/good_saved.wav", 1, AttnNorm);
        SubUseTargets(self, actor, trigger);
        if (self.Alpha == 0)
            self.Alpha = 1;
        SetThink(self, MonsterFade2);
        self.Nextthink = Time + 2 + Random();
        SetTouch(self, null);
        self.ThPain = null;
        if ((self.Flags & FlClone) == 0)
            MonstersKilled += 1;
    }

    internal static void SantaFreetouch(Ent self, Ent toucher)
    {
        SetTouch(self, null);
        self.Use = null;
        self.ThPain = null;
        PlaySound(self, ChWeaponSingle, "xmas/santa/good_saved.wav", 1, AttnNorm);
        SubUseTargets(self, toucher, World);
        if (self.Alpha == 0)
            self.Alpha = 1;
        SetThink(self, MonsterFade2);
        self.Nextthink = Time + 2 + Random();
        if ((self.Flags & FlClone) == 0)
            MonstersKilled += 1;
    }

    internal static void SantaSeated(Ent self)
    {
        self.Health = self.MaxHealth;
        self.Use = SantaTrigger;
        if (Random() < 0.5f)
            SantaSeatA1(self);
        else
            SantaSeatB1(self);
    }

    internal static void SantaIdlesound(Ent self)
    {
        if (Random() < 0.2f)
        {
            if ((self.Spawnflags & MonSantaGood) != 0)
                PlaySound(self, ChVoice, "xmas/santa/good_hohoho.wav", 1, AttnIdle);
            else
            {
                float r = Random();
                if (r < 0.333f)
                    PlaySound(self, ChVoice, "xmas/santa/hohoho.wav", 1, AttnIdle);
                else if (r < 0.666f)
                    PlaySound(self, ChVoice, "xmas/santa/laugh1.wav", 1, AttnIdle);
                else
                    PlaySound(self, ChVoice, "xmas/santa/laugh3_com.wav", 1, AttnIdle);
            }
        }
    }

    internal static void SantaStand1(Ent self)
    {
        SetThink(self, SantaStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 6)
            self.Walkframe = 0;
        self.Frame = AnimSantaStand + self.Walkframe;
        AiStand(self);
        if (self.Walkframe == 0)
            SantaIdlesound(self);
    }

    internal static void SantaWalk6(Ent self) { SetAnimofs(self, AnimSantaRun, 6, SantaWalk1); AiWalk(self, 15); MonsterFootstep(self, false); }
    internal static void SantaWalk5(Ent self) { SetAnimofs(self, AnimSantaRun, 5, SantaWalk6); AiWalk(self, 17); }
    internal static void SantaWalk4(Ent self) { SetAnimofs(self, AnimSantaRun, 4, SantaWalk5); AiWalk(self, 15); }
    internal static void SantaWalk3(Ent self) { SetAnimofs(self, AnimSantaRun, 3, SantaWalk4); AiWalk(self, 15); MonsterFootstep(self, false); }
    internal static void SantaWalk2(Ent self) { SetAnimofs(self, AnimSantaRun, 2, SantaWalk3); AiWalk(self, 17); }
    internal static void SantaWalk1(Ent self) { SetAnimofs(self, AnimSantaRun, 1, SantaWalk2); SantaIdlesound(self); AiWalk(self, 15); }
    internal static void SantaRun6(Ent self) { SetAnimofs(self, AnimSantaRun, 6, SantaRun1); AiRun(self, 20); MonsterFootstep(self, false); }
    internal static void SantaRun5(Ent self) { SetAnimofs(self, AnimSantaRun, 5, SantaRun6); AiRun(self, 24); }
    internal static void SantaRun4(Ent self) { SetAnimofs(self, AnimSantaRun, 4, SantaRun5); AiRun(self, 20); }
    internal static void SantaRun3(Ent self) { SetAnimofs(self, AnimSantaRun, 3, SantaRun4); AiRun(self, 20); MonsterFootstep(self, false); }
    internal static void SantaRun2(Ent self) { SetAnimofs(self, AnimSantaRun, 2, SantaRun3); AiRun(self, 24); }
    internal static void SantaRun1(Ent self) { SetAnimofs(self, AnimSantaRun, 1, SantaRun2); SantaIdlesound(self); AiRun(self, 20); }

    internal static void SantaMelee(Ent self)
    {
        if (!self.Enemy)
            return;
        if (self.Health < 1)
            return;
        if (self.Enemy.Takedamage == 0)
            return;
        AiCharge(self, 10);
        AiDamagebreakable(self, 50);
        if (!AiCheckmelee(self, 100, 0))
            return;
        PlaySound(self, ChWeaponSingle, "xmas/santa/sack_hit.wav", 1, AttnNorm);
        float ldmg = Max(1, (Random() + Random() + Random()) * 20);
        TDamage(self.Enemy, self, self, ldmg, DeathType.Santa);
        SpawnTouchblood(self, ldmg * 3, self.Enemy);
        SpawnMeatSpray(self, self.Enemy.Origin, V(1, 1, 1) * (Crandom() * 100));
        SpawnMeatSpray(self, self.Enemy.Origin, V(1, 1, 1) * (Crandom() * 100));
    }

    internal static void SantaSack10(Ent self)
    {
        SetAnimofs(self, AnimSantaSack, 10, SantaRun1);
        if (AiCheckmelee(self, 100, 0) && self.Enemy.Health > 0)
        {
            if (self.Health > 0)
                SetThink(self, SantaSack3);
        }
    }

    internal static void SantaSack9(Ent self) { SetAnimofs(self, AnimSantaSack, 9, SantaSack10); }
    internal static void SantaSack8(Ent self) { SetAnimofs(self, AnimSantaSack, 8, SantaSack9); SantaMelee(self); }
    internal static void SantaSack7(Ent self) { SetAnimofs(self, AnimSantaSack, 7, SantaSack8); AiCharge(self, 10); }
    internal static void SantaSack6(Ent self) { SetAnimofs(self, AnimSantaSack, 6, SantaSack7); AiCharge(self, 10); }
    internal static void SantaSack5(Ent self) { SetAnimofs(self, AnimSantaSack, 5, SantaSack6); AiCharge(self, 10); }

    internal static void SantaSack4(Ent self)
    {
        SetAnimofs(self, AnimSantaSack, 4, SantaSack5);
        AiFace(self);
        PlaySound(self, ChWeaponSingle, "xmas/santa/sack_swing.wav", 1, AttnNorm);
    }

    internal static void SantaSack3(Ent self) { SetAnimofs(self, AnimSantaSack, 3, SantaSack4); AiFace(self); }
    internal static void SantaSack2(Ent self) { SetAnimofs(self, AnimSantaSack, 2, SantaSack3); }
    internal static void SantaSack1(Ent self) { SetAnimofs(self, AnimSantaSack, 1, SantaSack2); AiFace(self); }

    internal static void SantaLaunchProjectile(Ent self, Vector3 org, Vector3 dir)
    {
        Ent newmis = LaunchSpike(self, org, dir);
        SetModel(newmis, "progs/xmas/proj_snowball.mdl");
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Dmg = 15;
        newmis.Velocity = dir * 600;
        newmis.Projectiledeathtype = DeathType.Santa;
    }

    internal static void SantaFireSnow(Ent self)
    {
        Vector3 spot1 = Vector3.Zero;
        Vector3 spot2 = Vector3.Zero;
        self.AttackChance += 1;
        self.Effects |= EfMuzzleflash;
        PlaySound(self, ChWeaponSingle, "xmas/santa/fire.wav", 1, AttnNorm);
        AiFace(self);
        FixedMakeVectors(self.Angles);
        Vector3 org = self.Origin + AttackVector(V(28, 22, 26));
        spot1 = org + v_right * 6;
        spot2 = Normalize((self.Enemy.Origin + v_right * 6) - spot1);
        SantaLaunchProjectile(self, spot1, spot2);
        spot1 = org - v_right * 6;
        spot2 = Normalize((self.Enemy.Origin + -v_right * 6) - spot1);
        SantaLaunchProjectile(self, spot1, spot2);
    }

    internal static void SantaSnow4(Ent self)
    {
        SetAnimofs(self, AnimSantaAttack, 4, SantaRun1);
        AiFace(self);
        if (self.AttackChance < 30)
        {
            if (self.Enemy && self.Enemy.Health > 0 && Visible(self, self.Enemy))
                self.AttackTimer = Time + 0.8f;
            if (self.AttackTimer > Time)
                SetThink(self, SantaSnow1);
        }
    }

    internal static void SantaSnow3(Ent self) { SetAnimofs(self, AnimSantaAttack, 3, SantaSnow4); SantaFireSnow(self); }
    internal static void SantaSnow2(Ent self) { SetAnimofs(self, AnimSantaAttack, 2, SantaSnow3); AiFace(self); }

    internal static void SantaSnow1(Ent self)
    {
        SetAnimofs(self, AnimSantaAttack, 1, SantaSnow2);
        AiFace(self);
        PlaySound(self, ChWeaponSingle, "xmas/santa/fire.wav", 1, AttnNorm);
    }

    internal static void SantaSnowstart(Ent self) { SantaSnow1(self); }
    internal static void SantaPainA5(Ent self) { SetAnimofs(self, AnimSantaPainA, 5, SantaRun1); }
    internal static void SantaPainA4(Ent self) { SetAnimofs(self, AnimSantaPainA, 4, SantaPainA5); }
    internal static void SantaPainA3(Ent self) { SetAnimofs(self, AnimSantaPainA, 3, SantaPainA4); }
    internal static void SantaPainA2(Ent self) { SetAnimofs(self, AnimSantaPainA, 2, SantaPainA3); }
    internal static void SantaPainA1(Ent self) { SetAnimofs(self, AnimSantaPainA, 1, SantaPainA2); }
    internal static void SantaPainB5(Ent self) { SetAnimofs(self, AnimSantaPainB, 5, SantaRun1); }
    internal static void SantaPainB4(Ent self) { SetAnimofs(self, AnimSantaPainB, 4, SantaPainB5); }
    internal static void SantaPainB3(Ent self) { SetAnimofs(self, AnimSantaPainB, 3, SantaPainB4); }
    internal static void SantaPainB2(Ent self) { SetAnimofs(self, AnimSantaPainB, 2, SantaPainB3); }
    internal static void SantaPainB1(Ent self) { SetAnimofs(self, AnimSantaPainB, 1, SantaPainB2); }

    internal static void SantaPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if ((self.Spawnflags & MonSantaGood) != 0)
            return;
        if (self.PainFinished > Time)
            return;
        if (Random() * 200 > damage)
            return;
        if (Random() < 0.5f)
            PlaySound(self, ChVoice, "xmas/santa/pain1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "xmas/santa/pain2.wav", 1, AttnNorm);
        if (Random() < 0.5f)
        {
            self.PainFinished = Time + 1;
            SantaPainA1(self);
        }
        else
        {
            self.PainFinished = Time + 2;
            SantaPainB1(self);
        }
    }

    internal static void SantaDie10(Ent self) { SetAnimofs(self, AnimSantaDeath, 10, SantaDie10); CorpseThink(self); }
    internal static void SantaDie9(Ent self) { SetAnimofs(self, AnimSantaDeath, 9, SantaDie10); }
    internal static void SantaDie8(Ent self) { SetAnimofs(self, AnimSantaDeath, 8, SantaDie9); }
    internal static void SantaDie7(Ent self) { SetAnimofs(self, AnimSantaDeath, 7, SantaDie8); }
    internal static void SantaDie6(Ent self) { SetAnimofs(self, AnimSantaDeath, 6, SantaDie7); }
    internal static void SantaDie5(Ent self) { SetAnimofs(self, AnimSantaDeath, 5, SantaDie6); }
    internal static void SantaDie4(Ent self) { SetAnimofs(self, AnimSantaDeath, 4, SantaDie5); }
    internal static void SantaDie3(Ent self) { SetAnimofs(self, AnimSantaDeath, 3, SantaDie4); }
    internal static void SantaDie2(Ent self) { SetAnimofs(self, AnimSantaDeath, 2, SantaDie3); }
    internal static void SantaDie1(Ent self) { SetAnimofs(self, AnimSantaDeath, 1, SantaDie2); self.Solid = SolidNot; }
    internal static void SantaDieb9(Ent self) { SetAnimofs(self, AnimSantaBdeath, 9, SantaDieb9); CorpseThink(self); }
    internal static void SantaDieb8(Ent self) { SetAnimofs(self, AnimSantaBdeath, 8, SantaDieb9); AiBack(self, 4); }
    internal static void SantaDieb7(Ent self) { SetAnimofs(self, AnimSantaBdeath, 7, SantaDieb8); }
    internal static void SantaDieb6(Ent self) { SetAnimofs(self, AnimSantaBdeath, 6, SantaDieb7); }
    internal static void SantaDieb5(Ent self) { SetAnimofs(self, AnimSantaBdeath, 5, SantaDieb6); }
    internal static void SantaDieb4(Ent self) { SetAnimofs(self, AnimSantaBdeath, 4, SantaDieb5); }
    internal static void SantaDieb3(Ent self) { SetAnimofs(self, AnimSantaBdeath, 3, SantaDieb4); }
    internal static void SantaDieb2(Ent self) { SetAnimofs(self, AnimSantaBdeath, 2, SantaDieb3); }
    internal static void SantaDieb1(Ent self) { SetAnimofs(self, AnimSantaBdeath, 1, SantaDieb2); self.Solid = SolidNot; }

    internal static void SantaDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        if ((self.Spawnflags & MonSantaGood) != 0)
            return;
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/xmas/h_santa.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/xmas/gib_santagun.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/xmas/gib_santasack.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/xmas/gib_snowball.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "xmas/santa/death2.wav", 1, AttnNorm);
        if (Random() < 0.5f)
            SantaDie1(self);
        else
            SantaDieb1(self);
    }

    internal static bool SantaCheckAttack(Ent self)
    {
        Ent targ = self.Enemy;
        if (self.EnemyRange == RangeFar)
            return false;
        if (Time < self.AttackFinished)
            return false;
        if (AiCheckmelee(self, 100, 0))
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
        if (self.Movespeed < 0)
        {
            self.AttackFinished = Time + 1 + 2 * Random();
            self.AttackState = AsMissile;
            return true;
        }
        float chance = 0;
        if (self.EnemyRange == RangeMelee)
            chance = 0.9f;
        else if (self.EnemyRange == RangeNear)
            chance = 0.4f;
        else if (self.EnemyRange == RangeMid)
            chance = 0.05f;
        if (Random() < chance && self.ThMissile is not null)
        {
            self.StartMissile();
            self.AttackFinished = Time + (2 + 2 * Random());
            return true;
        }
        return false;
    }

    internal static void SpawnMonsterXmasSanta(Ent self) { MonsterStart(self, true, Monsters.Santa); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (actor.Charmed)
            actor.Spawnflags &= ~MonSantaGood;
        actor.ResistCells = 0.5f;
        actor.ResistRockets = actor.ResistCells;
        actor.Reflectlightning = true;
        actor.Reflectplasma = true;
        actor.Health = 600;
        actor.Gibhealth = -60;
        actor.ThPain = SantaPain;
        actor.ThDie = SantaDie;
        actor.Steptype = FsTypeheavy;
        if ((actor.Spawnflags & MonSantaGood) != 0)
        {
            if (actor.Message.Length == 0)
                actor.Message = "You have rescued Santa!\nfrom the claws of hell!\n";
            if (actor.Targetname.Length == 0)
                SetTouch(actor, SantaFreetouch);
            else
                actor.Health = 2000;
            actor.ResistNails = 1;
            actor.ResistShells = actor.ResistNails;
            actor.ResistCells = 1;
            actor.ResistRockets = actor.ResistCells;
            actor.Skin = 1;
            actor.ThStand = SantaSeated;
            actor.ThWalk = SantaSeated;
            actor.ThRun = SantaSeated;
            actor.Waitmin = 0;
        }
        else
        {
            actor.Checkattack = SantaCheckAttack;
            actor.ThStand = SantaStand1;
            actor.ThWalk = SantaWalk1;
            actor.ThRun = SantaRun1;
            actor.ThMelee = SantaSack1;
            actor.ThMissile = SantaSnowstart;
        }
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        if ((actor.Spawnflags & MonSantaGood) != 0)
            PlaySound(actor, ChVoice, "xmas/santa/hohoho.wav", 1, AttnNorm);
        else
            PlaySound(actor, ChVoice, "xmas/santa/sight.wav", 1, AttnNorm);
        return true;
    }
}
