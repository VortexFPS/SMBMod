#nullable disable warnings
// Converted from common/monsters/monster/shambler.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class ShamblerScript
{
    internal const int AnimShamStand = 0;
    internal const int AnimShamWalk = 17;
    internal const int AnimShamRun = 29;
    internal const int AnimShamSmash = 35;
    internal const int AnimShamSwingr = 47;
    internal const int AnimShamSwingl = 56;
    internal const int AnimShamMagic = 65;
    internal const int AnimShamPain = 77;
    internal const int AnimShamDeath = 83;
    internal const int MonShamblerCookie = 1 << (1);

    internal static void ShamStand1(Ent self)
    {
        SetThink(self, ShamStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 17)
            self.Walkframe = 0;
        self.Frame = AnimShamStand + self.Walkframe;
        AiStand(self);
    }

    internal static void ShamWalk12(Ent self)
    {
        SetAnimofs(self, AnimShamWalk, 12, ShamWalk1);
        AiWalk(self, 7);
        if (Random() > 0.8f)
            PlaySound(self, ChVoice, "shambler/sidle.wav", 1, AttnIdle);
    }

    internal static void ShamWalk11(Ent self) { SetAnimofs(self, AnimShamWalk, 11, ShamWalk12); AiWalk(self, 7); }
    internal static void ShamWalk10(Ent self) { SetAnimofs(self, AnimShamWalk, 10, ShamWalk11); AiWalk(self, 9); }
    internal static void ShamWalk9(Ent self) { SetAnimofs(self, AnimShamWalk, 9, ShamWalk10); AiWalk(self, 13); }
    internal static void ShamWalk8(Ent self) { SetAnimofs(self, AnimShamWalk, 8, ShamWalk9); AiWalk(self, 3); }
    internal static void ShamWalk7(Ent self) { SetAnimofs(self, AnimShamWalk, 7, ShamWalk8); AiWalk(self, 8); MonsterFootstep(self, false); }
    internal static void ShamWalk6(Ent self) { SetAnimofs(self, AnimShamWalk, 6, ShamWalk7); AiWalk(self, 12); }
    internal static void ShamWalk5(Ent self) { SetAnimofs(self, AnimShamWalk, 5, ShamWalk6); AiWalk(self, 6); }
    internal static void ShamWalk4(Ent self) { SetAnimofs(self, AnimShamWalk, 4, ShamWalk5); AiWalk(self, 5); }
    internal static void ShamWalk3(Ent self) { SetAnimofs(self, AnimShamWalk, 3, ShamWalk4); AiWalk(self, 9); }
    internal static void ShamWalk2(Ent self) { SetAnimofs(self, AnimShamWalk, 2, ShamWalk3); AiWalk(self, 9); MonsterFootstep(self, false); }
    internal static void ShamWalk1(Ent self) { SetAnimofs(self, AnimShamWalk, 1, ShamWalk2); AiWalk(self, 10); }

    internal static void ShamRun6(Ent self)
    {
        SetAnimofs(self, AnimShamRun, 6, ShamRun1);
        AiRun(self, 20);
        if (Random() > 0.8f)
            PlaySound(self, ChVoice, "shambler/sidle.wav", 1, AttnIdle);
    }

    internal static void ShamRun5(Ent self) { SetAnimofs(self, AnimShamRun, 5, ShamRun6); AiRun(self, 24); MonsterFootstep(self, false); }
    internal static void ShamRun4(Ent self) { SetAnimofs(self, AnimShamRun, 4, ShamRun5); AiRun(self, 20); }
    internal static void ShamRun3(Ent self) { SetAnimofs(self, AnimShamRun, 3, ShamRun4); AiRun(self, 20); }
    internal static void ShamRun2(Ent self) { SetAnimofs(self, AnimShamRun, 2, ShamRun3); AiRun(self, 24); MonsterFootstep(self, false); }
    internal static void ShamRun1(Ent self) { SetAnimofs(self, AnimShamRun, 1, ShamRun2); AiRun(self, 20); }
    internal static void ShamSmash12(Ent self) { SetAnimofs(self, AnimShamSmash, 12, ShamRun1); AiCharge(self, 4); }
    internal static void ShamSmash11(Ent self) { SetAnimofs(self, AnimShamSmash, 11, ShamSmash12); AiCharge(self, 5); }

    internal static void ShamSmash10(Ent self)
    {
        SetAnimofs(self, AnimShamSmash, 10, ShamSmash11);
        if (!self.Enemy)
            return;
        AiCharge(self, 0);
        if (VLen(self.Enemy.Origin - self.Origin) > 100)
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        float ldmg = (Random() + Random() + Random()) * 40;
        TDamage(self.Enemy, self, self, ldmg, DeathType.Shambler);
        if ((self.Spawnflags & MonShamblerCookie) != 0)
            PlaySound(self, ChVoice, "shambler/nomnom.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "shambler/smack.wav", 1, AttnNorm);
        SpawnMeatSpray(self, self.Enemy.Origin + V(0, 0, 16) + v_forward * -16, Crandom() * 100 * v_right);
        SpawnMeatSpray(self, self.Enemy.Origin + V(0, 0, 16) + v_forward * -16, Crandom() * 100 * v_right);
    }

    internal static void ShamSmash9(Ent self) { SetAnimofs(self, AnimShamSmash, 9, ShamSmash10); AiCharge(self, 0); }
    internal static void ShamSmash8(Ent self) { SetAnimofs(self, AnimShamSmash, 8, ShamSmash9); AiCharge(self, 0); }
    internal static void ShamSmash7(Ent self) { SetAnimofs(self, AnimShamSmash, 7, ShamSmash8); AiCharge(self, 0); }
    internal static void ShamSmash6(Ent self) { SetAnimofs(self, AnimShamSmash, 6, ShamSmash7); AiCharge(self, 1); }
    internal static void ShamSmash5(Ent self) { SetAnimofs(self, AnimShamSmash, 5, ShamSmash6); AiCharge(self, 4); }
    internal static void ShamSmash4(Ent self) { SetAnimofs(self, AnimShamSmash, 4, ShamSmash5); AiCharge(self, 5); }
    internal static void ShamSmash3(Ent self) { SetAnimofs(self, AnimShamSmash, 3, ShamSmash4); AiCharge(self, 6); }
    internal static void ShamSmash2(Ent self) { SetAnimofs(self, AnimShamSmash, 2, ShamSmash3); AiCharge(self, 6); MonsterFootstep(self, false); }

    internal static void ShamSmash1(Ent self)
    {
        SetAnimofs(self, AnimShamSmash, 1, ShamSmash2);
        PlaySound(self, ChVoice, "shambler/melee1.wav", 1, AttnNorm);
        AiCharge(self, 2);
    }

    internal static void ShamClaw(Ent self, float side)
    {
        if (!self.Enemy)
            return;
        AiCharge(self, 10);
        if (VLen(self.Enemy.Origin - self.Origin) > 100)
            return;
        float ldmg = (Random() + Random() + Random()) * 20;
        TDamage(self.Enemy, self, self, ldmg, DeathType.Shambler);
        if ((self.Spawnflags & MonShamblerCookie) != 0)
            PlaySound(self, ChVoice, "shambler/nomnom.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "shambler/smack.wav", 1, AttnNorm);
        if (side != 0)
        {
            FixedMakeVectors(self.Angles);
            SpawnMeatSpray(self, self.Enemy.Origin + V(0, 0, 16) + v_forward * -16, side * v_right);
        }
    }

    internal static void ShamSwingl9(Ent self)
    {
        SetAnimofs(self, AnimShamSwingl, 9, ShamRun1);
        AiCharge(self, 8);
        if (Random() < 0.5f)
            SetThink(self, ShamSwingr1);
    }

    internal static void ShamSwingl8(Ent self) { SetAnimofs(self, AnimShamSwingl, 8, ShamSwingl9); AiCharge(self, 4); }
    internal static void ShamSwingl7(Ent self) { SetAnimofs(self, AnimShamSwingl, 7, ShamSwingl8); AiCharge(self, 5); ShamClaw(self, 250); }
    internal static void ShamSwingl6(Ent self) { SetAnimofs(self, AnimShamSwingl, 6, ShamSwingl7); AiCharge(self, 9); }
    internal static void ShamSwingl5(Ent self) { SetAnimofs(self, AnimShamSwingl, 5, ShamSwingl6); AiCharge(self, 7); }
    internal static void ShamSwingl4(Ent self) { SetAnimofs(self, AnimShamSwingl, 4, ShamSwingl5); AiCharge(self, 3); }
    internal static void ShamSwingl3(Ent self) { SetAnimofs(self, AnimShamSwingl, 3, ShamSwingl4); AiCharge(self, 7); }
    internal static void ShamSwingl2(Ent self) { SetAnimofs(self, AnimShamSwingl, 2, ShamSwingl3); AiCharge(self, 3); MonsterFootstep(self, false); }

    internal static void ShamSwingl1(Ent self)
    {
        SetAnimofs(self, AnimShamSwingl, 1, ShamSwingl2);
        PlaySound(self, ChVoice, "shambler/melee2.wav", 1, AttnNorm);
        AiCharge(self, 5);
    }

    internal static void ShamSwingr9(Ent self)
    {
        SetAnimofs(self, AnimShamSwingr, 9, ShamRun1);
        AiCharge(self, 10);
        if (Random() < 0.5f)
            SetThink(self, ShamSwingl1);
    }

    internal static void ShamSwingr8(Ent self) { SetAnimofs(self, AnimShamSwingr, 8, ShamSwingr9); AiCharge(self, 3); }
    internal static void ShamSwingr7(Ent self) { SetAnimofs(self, AnimShamSwingr, 7, ShamSwingr8); AiCharge(self, 6); ShamClaw(self, -250); }
    internal static void ShamSwingr6(Ent self) { SetAnimofs(self, AnimShamSwingr, 6, ShamSwingr7); AiCharge(self, 6); }
    internal static void ShamSwingr5(Ent self) { SetAnimofs(self, AnimShamSwingr, 5, ShamSwingr6); AiCharge(self, 3); }
    internal static void ShamSwingr4(Ent self) { SetAnimofs(self, AnimShamSwingr, 4, ShamSwingr5); AiCharge(self, 7); }
    internal static void ShamSwingr3(Ent self) { SetAnimofs(self, AnimShamSwingr, 3, ShamSwingr4); AiCharge(self, 14); }
    internal static void ShamSwingr2(Ent self) { SetAnimofs(self, AnimShamSwingr, 2, ShamSwingr3); AiCharge(self, 8); MonsterFootstep(self, false); }

    internal static void ShamSwingr1(Ent self)
    {
        SetAnimofs(self, AnimShamSwingr, 1, ShamSwingr2);
        PlaySound(self, ChVoice, "shambler/melee1.wav", 1, AttnNorm);
        AiCharge(self, 1);
    }

    internal static void ShamMelee(Ent self)
    {
        float chance = Random();
        if (chance > 0.6f || self.Health == 600)
            ShamSmash1(self);
        else if (chance > 0.3f)
            ShamSwingr1(self);
        else
            ShamSwingl1(self);
    }

    internal static void CastCookie(Ent self)
    {
        Vector3 offang = VecToAngles(self.Enemy.Origin - self.Origin);
        MakeVectors(offang);
        Vector3 org = self.Origin + v_up * 30 + v_forward * 30 + v_right * 8.5f + V(0, 0, 1);
        Vector3 vec = Normalize(v_forward);
        vec.Z = 0 - vec.Z + (Random() - 0.5f) * 0.1f;
        Ent newmis = LaunchSpike(self, org, vec);
        SetTouch(newmis, MissileTouch);
        newmis.Dmg = 20;
        newmis.Projectiledeathtype = DeathType.Shambler;
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Velocity = vec * 300;
        PlaySound(self, ChWeaponSingle, "hknight/attack1.wav", 1, AttnNorm);
        CsqcProjectile(newmis, true, QuakeProjectileId.Cookie, true);
    }

    internal static void CastLightning(Ent self)
    {
        if ((self.Spawnflags & MonShamblerCookie) != 0)
        {
            CastCookie(self);
            return;
        }
        float cont = ModQ1bspSuperContentsFromNativeContents(PointContents(self.Origin));
        if (((int)cont & DpcontentsLiquidsmask) != 0)
        {
            TRadiusDamage(self, self, 35 * 10, DeathType.Discharge, World);
            return;
        }
        self.Effects |= EfMuzzleflash;
        AiFace(self);
        Vector3 org = self.Origin + V(0, 0, 40);
        Vector3 dir = self.Enemy.Origin + V(0, 0, 16) - org;
        dir = Normalize(dir);
        TraceLine(org, self.Origin + dir * 600, 1, self);
        SendCSQCLightningBeam(org, trace_endpos);
        if (AiFoundbreakable(self, trace_ent, false))
            TDamage(trace_ent, self, self, 80, DeathType.Shambler);
        else
            LightningDamage(org, trace_endpos, self, 10, DeathType.Shambler);
    }

    internal static void ShamMagic12(Ent self) { SetAnimofs(self, AnimShamMagic, 12, ShamRun1); }
    internal static void ShamMagic11(Ent self) { SetAnimofs(self, AnimShamMagic, 11, ShamMagic12); }
    internal static void ShamMagic10(Ent self) { SetAnimofs(self, AnimShamMagic, 10, ShamMagic11); CastLightning(self); MonsterFootstep(self, false); }
    internal static void ShamMagic9(Ent self) { SetAnimofs(self, AnimShamMagic, 9, ShamMagic10); CastLightning(self); }

    internal static void ShamMagic6(Ent self)
    {
        SetAnimofs(self, AnimShamMagic, 6, ShamMagic9);
        if (self.Attachment)
            Delete(self.Attachment);
        self.Attachment = World;
        CastLightning(self);
        if (Season != SeasonXmas && (self.Spawnflags & MonShamblerCookie) == 0 && IsQBJMap())
            PlaySound(self, ChWeaponSingle, "shambler/shambler_sboom.wav", 1, AttnNorm);
        else
            PlaySound(self, ChWeaponSingle, "shambler/sboom.wav", 1, AttnNorm);
    }

    internal static void ShamMagic5(Ent self)
    {
        SetAnimofs(self, AnimShamMagic, 5, ShamMagic6);
        self.Effects |= EfMuzzleflash;
        self.Attachment.Frame = 2;
    }

    internal static void ShamMagic4(Ent self)
    {
        SetAnimofs(self, AnimShamMagic, 4, ShamMagic5);
        self.Effects |= EfMuzzleflash;
        self.Attachment.Frame = 1;
        MonsterFootstep(self, false);
    }

    internal static void ShamMagic3(Ent self)
    {
        SetAnimofs(self, AnimShamMagic, 3, ShamMagic4);
        AiFace(self);
        self.Nextthink = self.Nextthink + 0.2f;
        self.Effects |= EfMuzzleflash;
        Ent o = SpawnEntity();
        self.Attachment = o;
        SetModel(o, "progs/s_light.mdl");
        SetOrigin(o, self.Origin);
        o.Angles = self.Angles;
        o.Nextthink = Time + 0.7f;
        SetThink(o, Delete);
    }

    internal static void ShamMagic2(Ent self) { SetAnimofs(self, AnimShamMagic, 2, ShamMagic3); AiFace(self); }

    internal static void ShamMagic1(Ent self)
    {
        SetAnimofs(self, AnimShamMagic, 1, ShamMagic2);
        AiFace(self);
        if (Season != SeasonXmas && (self.Spawnflags & MonShamblerCookie) == 0 && IsQBJMap())
            PlaySound(self, ChWeaponSingle, "shambler/shambler_sattck1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChWeaponSingle, "shambler/sattck1.wav", 1, AttnNorm);
    }

    internal static void ShamPain6(Ent self) { SetAnimofs(self, AnimShamPain, 6, ShamRun1); }
    internal static void ShamPain5(Ent self) { SetAnimofs(self, AnimShamPain, 5, ShamPain6); }
    internal static void ShamPain4(Ent self) { SetAnimofs(self, AnimShamPain, 4, ShamPain5); }
    internal static void ShamPain3(Ent self) { SetAnimofs(self, AnimShamPain, 3, ShamPain4); }
    internal static void ShamPain2(Ent self) { SetAnimofs(self, AnimShamPain, 2, ShamPain3); }
    internal static void ShamPain1(Ent self) { SetAnimofs(self, AnimShamPain, 1, ShamPain2); }

    internal static void ShamPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.Health <= 0)
            return;
        if (self.PainFinished > Time)
            return;
        self.PainFinished = Time;
        if ((self.Spawnflags & MonShamblerCookie) != 0)
            PlaySound(self, ChVoice, "shambler/cookie_hurt.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "shambler/shurt2.wav", 1, AttnNorm);
        if (Random() * 400 > damage)
            return;
        self.PainFinished = Time + 2;
        ShamPain1(self);
    }

    internal static void ShamDeath11(Ent self) { SetAnimofs(self, AnimShamDeath, 11, ShamDeath11); CorpseThink(self); }
    internal static void ShamDeath10(Ent self) { SetAnimofs(self, AnimShamDeath, 10, ShamDeath11); }
    internal static void ShamDeath9(Ent self) { SetAnimofs(self, AnimShamDeath, 9, ShamDeath10); }
    internal static void ShamDeath8(Ent self) { SetAnimofs(self, AnimShamDeath, 8, ShamDeath9); }
    internal static void ShamDeath7(Ent self) { SetAnimofs(self, AnimShamDeath, 7, ShamDeath8); }
    internal static void ShamDeath6(Ent self) { SetAnimofs(self, AnimShamDeath, 6, ShamDeath7); }
    internal static void ShamDeath5(Ent self) { SetAnimofs(self, AnimShamDeath, 5, ShamDeath6); }
    internal static void ShamDeath4(Ent self) { SetAnimofs(self, AnimShamDeath, 4, ShamDeath5); }
    internal static void ShamDeath3(Ent self) { SetAnimofs(self, AnimShamDeath, 3, ShamDeath4); }
    internal static void ShamDeath2(Ent self) { SetAnimofs(self, AnimShamDeath, 2, ShamDeath3); }
    internal static void ShamDeath1(Ent self) { SetAnimofs(self, AnimShamDeath, 1, ShamDeath2); self.Solid = SolidNot; }

    internal static void ShamDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        if (killedType == KilledNormal && self.DmgTake > (self.MaxHealth * 0.6f))
            killedType = KilledGibbed;
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
            {
                bool isQbj3sham = (Season != SeasonXmas && (self.Spawnflags & MonShamblerCookie) == 0 && IsQBJMap());
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                if (Season == SeasonXmas)
                    ThrowGib(self, inflictor, "progs/h_shams_xmas.mdl", self.Health);
                else if (isQbj3sham)
                {
                    if (Random() <= 0.05f)
                        ThrowGib(self, inflictor, "progs/gibs/gib_shambler_6.mdl", self.Health);
                    else
                        ThrowGib(self, inflictor, "progs/gibs/gibhead_shambler.mdl", self.Health);
                }
                else
                    ThrowGib(self, inflictor, "progs/h_shams.mdl", self.Health);
                if (isQbj3sham)
                {
                    ThrowGib(self, inflictor, "progs/gibs/gib_shambler_1.mdl", self.Health);
                    ThrowGib(self, inflictor, "progs/gibs/gib_shambler_3.mdl", self.Health);
                    float r = Random();
                    if (r < 0.2f)
                        ThrowGib(self, inflictor, "progs/gibs/gib_shambler_2.mdl", self.Health);
                    else if (r < 0.6f)
                        ThrowGib(self, inflictor, "progs/gibs/gib_shambler_4.mdl", self.Health);
                    else
                        ThrowGib(self, inflictor, "progs/gibs/gib_shambler_5.mdl", self.Health);
                }
                else
                {
                    ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                    ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                    ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                }
                goto default;
            }
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        if (Season == SeasonXmas)
            PlaySound(self, ChVoice, "shambler/sdeath_xmas.wav", 1, AttnNorm);
        else if ((self.Spawnflags & MonShamblerCookie) != 0)
            PlaySound(self, ChVoice, "shambler/cookie_die.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "shambler/sdeath.wav", 1, AttnNorm);
        ShamDeath1(self);
    }

    internal static bool ShamCheckAttack(Ent self)
    {
        if (self.EnemyRange == RangeMelee)
        {
            if (CanDamage(self.Enemy, self))
            {
                self.AttackState = AsMelee;
                return true;
            }
        }
        if (self.EnemyRange == RangeFar)
            return false;
        if (Time < self.AttackFinished)
            return false;
        Ent targ = self.Enemy;
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        if (VLen(spot1 - spot2) > 600)
            return false;
        TraceLine(spot1, spot2, 0, self);
        if (trace_inopen && trace_inwater)
            return false;
        bool drivingCheck = true;
        if (trace_ent != targ && drivingCheck)
            return false;
        self.AttackState = AsMissile;
        self.AttackFinished = Time + (2 * 2 * Random());
        return true;
    }

    internal static void SpawnMonsterShambler(Ent self)
    {
        if (Substring(World.Model, 0, 9) == "maps/mcj_")
        {
            MonsterStart(self, true, Monsters.Warden);
            return;
        }
        if (CoopMode == 2 && Random() < 0.2f)
        {
            if (Random() < 0.1f)
                MonsterStart(self, true, Monsters.Blud);
            else
                MonsterStart(self, true, Monsters.Juggernaut);
            return;
        }
        MonsterStart(self, true, Monsters.Shambler);
    }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (Skill == 3 && Random() <= 0.25f)
            actor.Spawnflags |= MonShamblerCookie;
        if (Season == SeasonXmas)
        {
            actor.Spawnflags &= ~MonShamblerCookie;
            SetModel(actor, "progs/shambler_xmas.mdl");
            SetSize(actor, self.Mins, self.Maxs);
        }
        else if ((actor.Spawnflags & MonShamblerCookie) != 0)
        {
            SetModel(actor, "progs/shambler_cookie_creature.mdl");
            SetSize(actor, self.Mins, self.Maxs);
        }
        else if (IsQBJMap())
        {
            SetModel(actor, "progs/shambler_qbj.mdl");
            SetSize(actor, self.Mins, self.Maxs);
        }
        actor.Health = 600;
        actor.Gibhealth = -60;
        actor.ThStand = ShamStand1;
        actor.ThWalk = ShamWalk1;
        actor.ThRun = ShamRun1;
        actor.ThDie = ShamDie;
        actor.ThMelee = ShamMelee;
        actor.ThMissile = ShamMagic1;
        actor.ThPain = ShamPain;
        actor.Checkattack = ShamCheckAttack;
        actor.Steptype = FsTypelarge;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        if (Season == SeasonXmas)
            PlaySound(actor, ChVoice, "shambler/ssight_xmas.wav", 1, AttnNorm);
        else if ((actor.Spawnflags & MonShamblerCookie) != 0)
            PlaySound(actor, ChVoice, "shambler/cookie.wav", 1, AttnNorm);
        else
            PlaySound(actor, ChVoice, "shambler/ssight.wav", 1, AttnNorm);
        return true;
    }

    internal static void StarShamblerDownzapTrace(Ent actor, EntitySlot weaponentity)
    {
        Vector3 myorg = CenterOrViewOfs(actor);
        TraceLine(myorg, myorg - V(0, 0, 1024), 1, actor);
        SendCSQCLightningBeam(myorg, trace_endpos);
        LightningDamage(myorg, trace_endpos, actor, 20, DeathType.Of(QuakeWeaponId.Star));
    }

    internal static void StarShamblerDownzapFrame(Ent self)
    {
        Ent actor = self.Owner;
        EntitySlot weaponentity = self.WeaponentityFld;
        if (IsOnGround(actor) || actor.Waterlevel > 1 || Time > actor.StatKirbyZaptime)
        {
            self.MFrame = 0;
            WReady(self);
            return;
        }
        if (IsPlayer(actor))
            PlayerShot1(actor);
        WepSetAnim(self, 1, StarShamblerDownzapFrame);
        StarShamblerDownzapTrace(actor, weaponentity);
    }

    internal static void StarShamblerDownzap(Ent actor, EntitySlot weaponentity)
    {
        PlaySound(actor, ChWeaponA, "kirby/spark_downzap.wav", 1, AttnNorm);
        actor.Velocity = actor.Velocity with { Z = 0 };
        actor.Oldvelocity.Z = 0;
        actor.StatKirbyZaptime = Time + 1.5f;
        actor.WeaponAttackFinished = Time + 2;
        StarShamblerDownzapFrame(actor[weaponentity]);
    }

    internal static void SparkChargezapWatercheck(Ent self)
    {
        float pc = PointContents(self.Origin);
        if ((pc == ContentWater) || (pc == ContentSlime) || (pc == ContentLava))
        {
            PlaySound(self, ChWeaponSingle, "enforcer/enfstop.wav", 1, AttnNorm);
            TRadiusDamage(self, self.Owner, 60, DeathType.Discharge, World);
            ShockExplosion(self);
            return;
        }
        self.Nextthink = Time;
    }

    internal static void SparkChargezapTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        float damg = self.Dmg;
        if (damg == 0)
            damg = 10 + Random() * 50;
        if (toucher.Takedamage != 0)
            TDamage(toucher, self, self.Owner, damg, self.Projectiledeathtype);
        self.Origin = self.Origin - 8 * Normalize(self.Velocity);
        PlaySound(self, ChWeaponSingle, "weapons/dsfirxpl.wav", 1, AttnNorm);
        Ent newmis = SpawnEntity();
        SetMovetype(newmis, MovetypeNone);
        newmis.Solid = SolidNot;
        SetModel(newmis, "progs/s_explod.spr");
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        SetOrigin(newmis, self.Origin);
        ShockExplosion(newmis);
        Delete(self);
    }

    internal static void StarShamblerChargeFire(Ent actor, EntitySlot weaponentity, float dmgscale)
    {
        PlaySound(actor, ChShotsSingle, "kirby/spark_upzap.wav", 1, AttnNorm);
        MakeVectors(actor.VAngle);
        float bulletSpeed = 1000;
        Vector3 org = CenterOrViewOfs(actor);
        Vector3 dir = QcAimFromorg(actor, org, bulletSpeed);
        Ent missile = SpawnEntity();
        missile.Flags = FlProjectile;
        missile.Owner = actor;
        missile.Realowner = actor;
        SetMovetype(missile, MovetypeFlymissile);
        missile.Solid = SolidBbox;
        missile.Classname = "spark";
        missile.Projectiledeathtype = DeathType.Of(QuakeWeaponId.ShockGun);
        missile.Clipgroup = actor.Clipgroup;
        missile.Dmg = 150 * dmgscale;
        missile.Velocity = dir * bulletSpeed;
        missile.Angles = VecToAngles(missile.Velocity);
        missile.Avelocity = V(300, 300, 300);
        missile.Nextthink = Time;
        SetThink(missile, SparkChargezapWatercheck);
        SetTouch(missile, SparkChargezapTouch);
        missile.Effects = EfFullbright | EfDimlight;
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, org);
        Push(Lists.Projectiles, missile);
        CsqcProjectile(missile, true, QuakeProjectileId.SparkUpzap, true);
    }

    internal static void StarSparkClear(Ent actor)
    {
        if (actor.KirbySpark)
            Delete(actor.KirbySpark);
        actor.KirbySpark = World;
    }

    internal static void StarSparkZapnearby(Ent self)
    {
        float hitenemy = 0;
        foreach (Ent it in InRadius(self.Origin, 200))
        {
            if (!(hitenemy < 3))
                continue;
            if (it.Takedamage == 0 || it == self.Owner || !DamageValidTarget(it, self.Owner))
                continue;
            SendCSQCLightningBeam(self.Origin, it.Origin);
            TDamage(it, self, self.Owner, 10, DeathType.Of(QuakeWeaponId.Star));
            hitenemy += 1;
        }
    }

    internal static void StarSparkThink(Ent self)
    {
        Ent actor = self.Owner;
        self.Nextthink = Time;
        if (!actor || actor.KirbySpark != self || (self.Wait != 0 && Time >= self.Wait) || actor.MChampion != "Kirby" || actor.Health < 1 || GameOver)
        {
            if (actor && actor.KirbySpark == self)
                actor.KirbySpark = World;
            Delete(self);
            return;
        }
        self.Count = Bound(0.01f, self.Count + 0.5f * FrameTime, 1);
        self.Scale = self.Count * 7;
        if (self.Count >= 1 && self.State == 0)
        {
            self.State = 1;
            self.Wait = Time + 6;
        }
        if (self.State != 0 && Time >= self.Delay)
        {
            self.Delay = Time + 0.1f;
            StarSparkZapnearby(self);
        }
    }

    internal static void StarSparkSpawn(Ent actor)
    {
        Ent spark = SpawnEntity();
        spark.Classname = "kirby_spark";
        spark.Owner = actor;
        spark.Realowner = actor;
        spark.Solid = SolidNot;
        SetModel(spark, "models/ebomb.mdl");
        SetSize(spark, Vector3.Zero, Vector3.Zero);
        SetOrigin(spark, actor.Origin);
        SetMovetypeFollow(spark, actor);
        spark.Effects = EfLowprecision | EfNoshadow | EfDoublesided;
        spark.Count = 0;
        spark.State = 0;
        spark.Wait = 0;
        spark.Delay = 0;
        spark.Alpha = 0.5f;
        SetThink(spark, StarSparkThink);
        spark.Nextthink = Time;
        actor.KirbySpark = spark;
    }

    internal static void StarShamblerChargeFrame(Ent self)
    {
        Ent actor = self.Owner;
        EntitySlot weaponentity = self.WeaponentityFld;
        if ((actor.KirbySpark && actor.KirbySpark.Count >= 1) || !AttackPressed(actor))
        {
            if (actor.KirbySpark && actor.KirbySpark.Count < 1)
            {
                StarShamblerChargeFire(actor, weaponentity, actor.KirbySpark.Count);
                WeaponPrepareattack(QuakeWeaponId.Star, actor, weaponentity, 1);
                StarSparkClear(actor);
            }
            else
                PlaySound(actor, ChShotsSingle, "kirby/spark_passive.wav", 0.5f, AttnNorm);
            actor.WeaponAttackFinished = Time + 0.5f;
            self.MFrame = 0;
            WReady(self);
            return;
        }
        actor.WeaponAttackFinished = Time + 0.2f;
        if (IsPlayer(actor))
            PlayerShot1(actor);
        WepSetAnim(self, 4, StarShamblerChargeFrame);
    }

    internal static void StarShamblerCharge(Ent actor, EntitySlot weaponentity)
    {
        PlaySound(actor, ChShotsSingle, "kirby/spark_charge.wav", 1, AttnNorm);
        actor.WeaponAttackFinished = Time + 0.2f;
        StarSparkSpawn(actor);
        StarShamblerChargeFrame(actor[weaponentity]);
    }

    internal static void WStarShamblerClear(Ent actor)
    {
        if (actor.KirbySpark)
            Delete(actor.KirbySpark);
        actor.KirbySpark = World;
    }

    internal static void StarFire(QuakeMonsterScript? self, Ent actor, EntitySlot weaponentity)
    {
        if (actor.StatKirbyState == KirbyFlying)
            actor.StatKirbyState = KirbyNormal;
        bool swimming = (actor.Waterlevel > 1);
        if (!IsOnGround(actor) && !swimming && actor.VAngle.X >= 55 && actor.VAngle.X <= 110)
        {
            StarShamblerDownzap(actor, weaponentity);
            return;
        }
        if (!actor.KirbySpark)
            StarShamblerCharge(actor, weaponentity);
    }
}
