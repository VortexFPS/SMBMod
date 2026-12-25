#nullable disable warnings
// Converted from common/monsters/monster/enforcer.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class EnforcerScript
{
    internal const int AnimEnfStand = 0;
    internal const int AnimEnfWalk = 7;
    internal const int AnimEnfRun = 23;
    internal const int AnimEnfAttack = 31;
    internal const int AnimEnfDeath = 41;
    internal const int AnimEnfFdeath = 55;
    internal const int AnimEnfPaina = 66;
    internal const int AnimEnfPainb = 70;
    internal const int AnimEnfPainc = 75;
    internal const int AnimEnfPaind = 83;

    internal static void LaserTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        if ((self.Spawnflags & SpawnflagSilent) == 0)
            PlaySound(self, ChWeaponSingle, "enforcer/enfstop.wav", 1, AttnStatic);
        Vector3 org = self.Origin - 8 * Normalize(self.Velocity);
        if (toucher.Health != 0)
        {
            float damage = self.Dmg != 0 ? self.Dmg : 15;
            SpawnBlood(org, self.Velocity * 0.2f, damage, toucher);
            TDamage(toucher, self, self.Owner, damage, self.Projectiledeathtype);
        }
        else
            TeGunshot(org);
        Delete(self);
    }

    internal static Ent LaunchLaser(Ent self, Vector3 org, Vector3 vec)
    {
        if (self.Monsterdef == Monsters.Enforcer)
        {
            if (IsQBJMap())
                PlaySound(self, ChWeaponSingle, "enforcer/enf_enfire.wav", 1, AttnNorm);
            else
                PlaySound(self, ChWeaponSingle, "enforcer/enfire.wav", 1, AttnNorm);
        }
        Vector3 dir = Normalize(vec);
        Ent newmis = SpawnEntity("enforcer_laser");
        newmis.Flags = FlProjectile;
        newmis.Owner = self;
        newmis.Realowner = self;
        newmis.Projectiledeathtype = DeathType.Enforcer;
        newmis.Clipgroup = self.Clipgroup;
        SetMovetype(newmis, MovetypeFly);
        newmis.Solid = SolidBbox;
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        SetOrigin(newmis, org);
        newmis.Velocity = dir * 600;
        newmis.Angles = VecToAngles(newmis.Velocity);
        newmis.Nextthink = Time + 5;
        SetThink(newmis, Delete);
        SetTouch(newmis, LaserTouch);
        Push(Lists.Projectiles, newmis);
        CsqcProjectile(newmis, true, QuakeProjectileId.Laser, true);
        return newmis;
    }

    internal static void EnforcerFire(Ent self)
    {
        self.Effects |= EfMuzzleflash;
        FixedMakeVectors(self.Angles);
        Vector3 org = self.Origin + v_right * 8.5f + V(0, 0, 16);
        Vector3 targOrg = (self.Enemy.Absmin + self.Enemy.Absmax) * 0.5f;
        Vector3 enemyOrg = AiShotlead(org, targOrg, self.Enemy.Velocity, 600);
        LaunchLaser(self, org, enemyOrg - org);
    }

    internal static void EnfIdleSound(Ent self)
    {
        if (IsQBJMap())
        {
            self.LmgRof += 1;
            if (self.LmgRof < 3)
                return;
            if (Random() < 0.2f)
            {
                float rs = Rint((Random() * 6) + 1);
                switch (rs)
                {
                    case 1:
                        PlaySound(self, ChVoice, "enforcer/enf_idle_allunitsradio.wav", 1, AttnIdle);
                        break;
                    case 2:
                        PlaySound(self, ChVoice, "enforcer/enf_idle_radiocheck.wav", 1, AttnIdle);
                        break;
                    case 3:
                        PlaySound(self, ChVoice, "enforcer/enf_idle_standbyradio.wav", 1, AttnIdle);
                        break;
                    case 4:
                        PlaySound(self, ChVoice, "enforcer/enf_idle_statuscheck.wav", 1, AttnIdle);
                        break;
                    case 5:
                        PlaySound(self, ChVoice, "enforcer/enf_idle_unit7.wav", 1, AttnIdle);
                        break;
                    case 6:
                        PlaySound(self, ChVoice, "enforcer/enf_idle_unit10.wav", 1, AttnIdle);
                        break;
                    default:
                        PlaySound(self, ChVoice, "enforcer/enf_idle_unit12.wav", 1, AttnIdle);
                        break;
                }
                self.LmgRof = 0;
            }
            return;
        }
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "enforcer/idle1.wav", 1, AttnIdle);
    }

    internal static void EnfStand1(Ent self) { MonsterAnimate(self, AnimEnfStand, 7, EnfStand1, EnfStand1); AiStand(self); }
    internal static void EnfWalk16(Ent self) { SetAnimofs(self, AnimEnfWalk, 16, EnfWalk1); AiWalk(self, 2); }
    internal static void EnfWalk15(Ent self) { SetAnimofs(self, AnimEnfWalk, 15, EnfWalk16); AiWalk(self, 4); }
    internal static void EnfWalk14(Ent self) { SetAnimofs(self, AnimEnfWalk, 14, EnfWalk15); AiWalk(self, 3); }
    internal static void EnfWalk13(Ent self) { SetAnimofs(self, AnimEnfWalk, 13, EnfWalk14); AiWalk(self, 2); }
    internal static void EnfWalk12(Ent self) { SetAnimofs(self, AnimEnfWalk, 12, EnfWalk13); AiWalk(self, 1); }
    internal static void EnfWalk11(Ent self) { SetAnimofs(self, AnimEnfWalk, 11, EnfWalk12); AiWalk(self, 4); }
    internal static void EnfWalk10(Ent self) { SetAnimofs(self, AnimEnfWalk, 10, EnfWalk11); AiWalk(self, 4); MonsterFootstep(self, false); }
    internal static void EnfWalk9(Ent self) { SetAnimofs(self, AnimEnfWalk, 9, EnfWalk10); AiWalk(self, 2); }
    internal static void EnfWalk8(Ent self) { SetAnimofs(self, AnimEnfWalk, 8, EnfWalk9); AiWalk(self, 1); }
    internal static void EnfWalk7(Ent self) { SetAnimofs(self, AnimEnfWalk, 7, EnfWalk8); AiWalk(self, 2); }
    internal static void EnfWalk6(Ent self) { SetAnimofs(self, AnimEnfWalk, 6, EnfWalk7); AiWalk(self, 2); }
    internal static void EnfWalk5(Ent self) { SetAnimofs(self, AnimEnfWalk, 5, EnfWalk6); AiWalk(self, 1); }
    internal static void EnfWalk4(Ent self) { SetAnimofs(self, AnimEnfWalk, 4, EnfWalk5); AiWalk(self, 3); }
    internal static void EnfWalk3(Ent self) { SetAnimofs(self, AnimEnfWalk, 3, EnfWalk4); AiWalk(self, 4); }
    internal static void EnfWalk2(Ent self) { SetAnimofs(self, AnimEnfWalk, 2, EnfWalk3); AiWalk(self, 4); MonsterFootstep(self, false); }
    internal static void EnfWalk1(Ent self) { SetAnimofs(self, AnimEnfWalk, 1, EnfWalk2); EnfIdleSound(self); AiWalk(self, 2); }
    internal static void EnfRun8(Ent self) { SetAnimofs(self, AnimEnfRun, 8, EnfRun1); AiRun(self, 11); }
    internal static void EnfRun7(Ent self) { SetAnimofs(self, AnimEnfRun, 7, EnfRun8); AiRun(self, 7); MonsterFootstep(self, false); }
    internal static void EnfRun6(Ent self) { SetAnimofs(self, AnimEnfRun, 6, EnfRun7); AiRun(self, 14); }
    internal static void EnfRun5(Ent self) { SetAnimofs(self, AnimEnfRun, 5, EnfRun6); AiRun(self, 14); }
    internal static void EnfRun4(Ent self) { SetAnimofs(self, AnimEnfRun, 4, EnfRun5); AiRun(self, 12); MonsterFootstep(self, false); }
    internal static void EnfRun3(Ent self) { SetAnimofs(self, AnimEnfRun, 3, EnfRun4); AiRun(self, 7); }
    internal static void EnfRun2(Ent self) { SetAnimofs(self, AnimEnfRun, 2, EnfRun3); AiRun(self, 14); }
    internal static void EnfRun1(Ent self) { SetAnimofs(self, AnimEnfRun, 1, EnfRun2); EnfIdleSound(self); AiRun(self, 18); }
    internal static void EnfAtk14(Ent self) { SetAnimofs(self, AnimEnfAttack, 10, EnfRun1); AiFace(self); }
    internal static void EnfAtk13(Ent self) { SetAnimofs(self, AnimEnfAttack, 9, EnfAtk14); AiFace(self); }
    internal static void EnfAtk12(Ent self) { SetAnimofs(self, AnimEnfAttack, 8, EnfAtk13); AiFace(self); }
    internal static void EnfAtk11(Ent self) { SetAnimofs(self, AnimEnfAttack, 7, EnfAtk12); AiFace(self); }
    internal static void EnfAtk10(Ent self) { SetAnimofs(self, AnimEnfAttack, 6, EnfAtk11); EnforcerFire(self); }
    internal static void EnfAtk9(Ent self) { SetAnimofs(self, AnimEnfAttack, 5, EnfAtk10); AiFace(self); }
    internal static void EnfAtk8(Ent self) { SetAnimofs(self, AnimEnfAttack, 8, EnfAtk9); AiFace(self); }
    internal static void EnfAtk7(Ent self) { SetAnimofs(self, AnimEnfAttack, 7, EnfAtk8); AiFace(self); }
    internal static void EnfAtk6(Ent self) { SetAnimofs(self, AnimEnfAttack, 6, EnfAtk7); EnforcerFire(self); }
    internal static void EnfAtk5(Ent self) { SetAnimofs(self, AnimEnfAttack, 5, EnfAtk6); AiFace(self); }
    internal static void EnfAtk4(Ent self) { SetAnimofs(self, AnimEnfAttack, 4, EnfAtk5); AiFace(self); }
    internal static void EnfAtk3(Ent self) { SetAnimofs(self, AnimEnfAttack, 3, EnfAtk4); AiFace(self); }
    internal static void EnfAtk2(Ent self) { SetAnimofs(self, AnimEnfAttack, 2, EnfAtk3); AiFace(self); MonsterFootstep(self, false); }
    internal static void EnfAtk1(Ent self) { SetAnimofs(self, AnimEnfAttack, 1, EnfAtk2); AiFace(self); }
    internal static void EnfPaina4(Ent self) { SetAnimofs(self, AnimEnfPaina, 4, EnfRun1); }
    internal static void EnfPaina3(Ent self) { SetAnimofs(self, AnimEnfPaina, 3, EnfPaina4); }
    internal static void EnfPaina2(Ent self) { SetAnimofs(self, AnimEnfPaina, 2, EnfPaina3); }
    internal static void EnfPaina1(Ent self) { SetAnimofs(self, AnimEnfPaina, 1, EnfPaina2); }
    internal static void EnfPainb5(Ent self) { SetAnimofs(self, AnimEnfPainb, 5, EnfRun1); }
    internal static void EnfPainb4(Ent self) { SetAnimofs(self, AnimEnfPainb, 4, EnfPainb5); }
    internal static void EnfPainb3(Ent self) { SetAnimofs(self, AnimEnfPainb, 3, EnfPainb4); }
    internal static void EnfPainb2(Ent self) { SetAnimofs(self, AnimEnfPainb, 2, EnfPainb3); }
    internal static void EnfPainb1(Ent self) { SetAnimofs(self, AnimEnfPainb, 1, EnfPainb2); }
    internal static void EnfPainc8(Ent self) { SetAnimofs(self, AnimEnfPainc, 8, EnfRun1); }
    internal static void EnfPainc7(Ent self) { SetAnimofs(self, AnimEnfPainc, 7, EnfPainc8); }
    internal static void EnfPainc6(Ent self) { SetAnimofs(self, AnimEnfPainc, 6, EnfPainc7); }
    internal static void EnfPainc5(Ent self) { SetAnimofs(self, AnimEnfPainc, 5, EnfPainc6); }
    internal static void EnfPainc4(Ent self) { SetAnimofs(self, AnimEnfPainc, 4, EnfPainc5); }
    internal static void EnfPainc3(Ent self) { SetAnimofs(self, AnimEnfPainc, 3, EnfPainc4); }
    internal static void EnfPainc2(Ent self) { SetAnimofs(self, AnimEnfPainc, 2, EnfPainc3); MonsterFootstep(self, false); }
    internal static void EnfPainc1(Ent self) { SetAnimofs(self, AnimEnfPainc, 1, EnfPainc2); }
    internal static void EnfPaind19(Ent self) { SetAnimofs(self, AnimEnfPaind, 19, EnfRun1); }
    internal static void EnfPaind18(Ent self) { SetAnimofs(self, AnimEnfPaind, 18, EnfPaind19); }
    internal static void EnfPaind17(Ent self) { SetAnimofs(self, AnimEnfPaind, 17, EnfPaind18); AiPain(self, 1); }
    internal static void EnfPaind16(Ent self) { SetAnimofs(self, AnimEnfPaind, 16, EnfPaind17); AiPain(self, 1); }
    internal static void EnfPaind15(Ent self) { SetAnimofs(self, AnimEnfPaind, 15, EnfPaind16); }
    internal static void EnfPaind14(Ent self) { SetAnimofs(self, AnimEnfPaind, 14, EnfPaind15); }
    internal static void EnfPaind13(Ent self) { SetAnimofs(self, AnimEnfPaind, 13, EnfPaind14); AiPainforward(self, 1); }
    internal static void EnfPaind12(Ent self) { SetAnimofs(self, AnimEnfPaind, 12, EnfPaind13); AiPainforward(self, 1); }
    internal static void EnfPaind11(Ent self) { SetAnimofs(self, AnimEnfPaind, 11, EnfPaind12); AiPainforward(self, 1); }
    internal static void EnfPaind10(Ent self) { SetAnimofs(self, AnimEnfPaind, 10, EnfPaind11); }
    internal static void EnfPaind9(Ent self) { SetAnimofs(self, AnimEnfPaind, 9, EnfPaind10); }
    internal static void EnfPaind8(Ent self) { SetAnimofs(self, AnimEnfPaind, 8, EnfPaind9); }
    internal static void EnfPaind7(Ent self) { SetAnimofs(self, AnimEnfPaind, 7, EnfPaind8); }
    internal static void EnfPaind6(Ent self) { SetAnimofs(self, AnimEnfPaind, 6, EnfPaind7); }
    internal static void EnfPaind5(Ent self) { SetAnimofs(self, AnimEnfPaind, 5, EnfPaind6); AiPainforward(self, 1); }
    internal static void EnfPaind4(Ent self) { SetAnimofs(self, AnimEnfPaind, 4, EnfPaind5); AiPainforward(self, 2); }
    internal static void EnfPaind3(Ent self) { SetAnimofs(self, AnimEnfPaind, 3, EnfPaind4); MonsterFootstep(self, false); }
    internal static void EnfPaind2(Ent self) { SetAnimofs(self, AnimEnfPaind, 2, EnfPaind3); }
    internal static void EnfPaind1(Ent self) { SetAnimofs(self, AnimEnfPaind, 1, EnfPaind2); }

    internal static void EnfPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        float r = Random();
        if (IsQBJMap())
        {
            float rs = Rint((Random() * 5) + 1);
            switch (rs)
            {
                case 1:
                    PlaySound(self, ChVoice, "enforcer/enf_pain_1.wav", 1, AttnNorm);
                    break;
                case 2:
                    PlaySound(self, ChVoice, "enforcer/enf_pain_2.wav", 1, AttnNorm);
                    break;
                case 3:
                    PlaySound(self, ChVoice, "enforcer/enf_pain_3.wav", 1, AttnNorm);
                    break;
                case 4:
                    PlaySound(self, ChVoice, "enforcer/enf_pain_4.wav", 1, AttnNorm);
                    break;
                default:
                    PlaySound(self, ChVoice, "enforcer/enf_pain_5.wav", 1, AttnNorm);
                    break;
            }
        }
        else
        {
            if (r < 0.5f)
                PlaySound(self, ChVoice, "enforcer/pain1.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "enforcer/pain2.wav", 1, AttnNorm);
        }
        if (r < 0.2f)
        {
            self.PainFinished = Time + 1;
            EnfPaina1(self);
        }
        else if (r < 0.4f)
        {
            self.PainFinished = Time + 1;
            EnfPainb1(self);
        }
        else if (r < 0.7f)
        {
            self.PainFinished = Time + 1;
            EnfPainc1(self);
        }
        else
        {
            self.PainFinished = Time + 2;
            EnfPaind1(self);
        }
    }

    internal static void EnfDie14(Ent self) { SetAnimofs(self, AnimEnfDeath, 14, EnfDie14); CorpseThink(self); }
    internal static void EnfDie13(Ent self) { SetAnimofs(self, AnimEnfDeath, 13, EnfDie14); }
    internal static void EnfDie12(Ent self) { SetAnimofs(self, AnimEnfDeath, 12, EnfDie13); AiForward(self, 5); }
    internal static void EnfDie11(Ent self) { SetAnimofs(self, AnimEnfDeath, 11, EnfDie12); AiForward(self, 5); }
    internal static void EnfDie10(Ent self) { SetAnimofs(self, AnimEnfDeath, 10, EnfDie11); AiForward(self, 5); }
    internal static void EnfDie9(Ent self) { SetAnimofs(self, AnimEnfDeath, 9, EnfDie10); AiForward(self, 3); }
    internal static void EnfDie8(Ent self) { SetAnimofs(self, AnimEnfDeath, 8, EnfDie9); }
    internal static void EnfDie7(Ent self) { SetAnimofs(self, AnimEnfDeath, 7, EnfDie8); }
    internal static void EnfDie6(Ent self) { SetAnimofs(self, AnimEnfDeath, 6, EnfDie7); }
    internal static void EnfDie5(Ent self) { SetAnimofs(self, AnimEnfDeath, 5, EnfDie6); AiForward(self, 2); }
    internal static void EnfDie4(Ent self) { SetAnimofs(self, AnimEnfDeath, 4, EnfDie5); AiForward(self, 14); }
    internal static void EnfDie3(Ent self) { SetAnimofs(self, AnimEnfDeath, 3, EnfDie4); }
    internal static void EnfDie2(Ent self) { SetAnimofs(self, AnimEnfDeath, 2, EnfDie3); }
    internal static void EnfDie1(Ent self) { SetAnimofs(self, AnimEnfDeath, 1, EnfDie2); self.Solid = SolidNot; }
    internal static void EnfFdie11(Ent self) { SetAnimofs(self, AnimEnfFdeath, 11, EnfFdie11); CorpseThink(self); }
    internal static void EnfFdie10(Ent self) { SetAnimofs(self, AnimEnfFdeath, 10, EnfFdie11); }
    internal static void EnfFdie9(Ent self) { SetAnimofs(self, AnimEnfFdeath, 9, EnfFdie10); }
    internal static void EnfFdie8(Ent self) { SetAnimofs(self, AnimEnfFdeath, 8, EnfFdie9); }
    internal static void EnfFdie7(Ent self) { SetAnimofs(self, AnimEnfFdeath, 7, EnfFdie8); }
    internal static void EnfFdie6(Ent self) { SetAnimofs(self, AnimEnfFdeath, 6, EnfFdie7); }
    internal static void EnfFdie5(Ent self) { SetAnimofs(self, AnimEnfFdeath, 5, EnfFdie6); }
    internal static void EnfFdie4(Ent self) { SetAnimofs(self, AnimEnfFdeath, 4, EnfFdie5); }
    internal static void EnfFdie3(Ent self) { SetAnimofs(self, AnimEnfFdeath, 3, EnfFdie4); }
    internal static void EnfFdie2(Ent self) { SetAnimofs(self, AnimEnfFdeath, 2, EnfFdie3); }
    internal static void EnfFdie1(Ent self) { SetAnimofs(self, AnimEnfFdeath, 1, EnfFdie2); self.Solid = SolidNot; }

    internal static void EnfDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        self.AmmoCells = 5;
        DropBackpack(self);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                if (IsQBJMap())
                    ThrowGib(self, inflictor, "progs/gibs/gibhead_enforcer.mdl", self.Health);
                else
                    ThrowGib(self, inflictor, "progs/h_mega.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        if (IsQBJMap())
        {
            float rs = Rint((Random() * 5) + 1);
            switch (rs)
            {
                case 1:
                    PlaySound(self, ChVoice, "enforcer/enf_death_1.wav", 1, AttnNorm);
                    break;
                case 2:
                    PlaySound(self, ChVoice, "enforcer/enf_death_2.wav", 1, AttnNorm);
                    break;
                case 3:
                    PlaySound(self, ChVoice, "enforcer/enf_death_3.wav", 1, AttnNorm);
                    break;
                case 4:
                    PlaySound(self, ChVoice, "enforcer/enf_death_4.wav", 1, AttnNorm);
                    break;
                case 5:
                    PlaySound(self, ChVoice, "enforcer/enf_death_5.wav", 1, AttnNorm);
                    break;
                default:
                    PlaySound(self, ChVoice, "enforcer/enf_death_6.wav", 1, AttnNorm);
                    break;
            }
        }
        else
            PlaySound(self, ChVoice, "enforcer/death1.wav", 1, AttnNorm);
        if (Random() > 0.5f)
            EnfDie1(self);
        else
            EnfFdie1(self);
    }

    internal static void SpawnMonsterEnforcer(Ent self)
    {
        if (Substring(World.Model, 0, 9) == "maps/mcj_")
        {
            MonsterStart(self, true, Monsters.Skeleton);
            return;
        }
        if (World.Model == "maps/aop2m2.bsp")
        {
            MonsterStart(self, true, Monsters.DarkKnight);
            return;
        }
        if (CoopMode == 2 && Random() < 0.5f)
        {
            MonsterStart(self, true, Monsters.LightningEnforcer);
            return;
        }
        MonsterStart(self, true, Monsters.Enforcer);
    }

    internal static void SpawnMonsterDreadnaught(Ent self) { MonsterStart(self, true, Monsters.Enforcer); }
    internal static void SpawnMonsterCenturion(Ent self) { MonsterStart(self, true, Monsters.Enforcer); }
    internal static void SpawnMonsterMe(Ent self) { MonsterStart(self, true, Monsters.Enforcer); }
    internal static void SpawnMonsterSuperEnforcer(Ent self) { MonsterStart(self, true, Monsters.Enforcer); }
    internal static void SpawnMonsterShotgunguy(Ent self) { MonsterStart(self, true, Monsters.Enforcer); }
    internal static void SpawnMonsterImp(Ent self) { MonsterStart(self, true, Monsters.Enforcer); }
    internal static void SpawnMonsterArcher(Ent self) { MonsterStart(self, true, Monsters.Enforcer); }
    internal static void SpawnMonsterArcherLord(Ent self) { MonsterStart(self, true, Monsters.Enforcer); }
    internal static void SpawnMonsterNuker(Ent self) { MonsterStart(self, true, Monsters.Enforcer); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (IsQBJMap())
        {
            SetModel(actor, "progs/enforcer_qbj.mdl");
            SetSize(actor, self.Mins, self.Maxs);
        }
        actor.Health = 80;
        actor.Gibhealth = -35;
        actor.ThStand = EnfStand1;
        actor.ThWalk = EnfWalk1;
        actor.ThRun = EnfRun1;
        actor.ThPain = EnfPain;
        actor.ThDie = EnfDie;
        actor.ThMissile = EnfAtk1;
        actor.Steptype = FsTypeheavy;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        if (IsQBJMap())
        {
            float rs = Rint((Random() * 4) + 1);
            switch (rs)
            {
                case 1:
                    PlaySound(actor, ChanVoice, "enforcer/enf_sight_target.wav", 1, AttnNorm);
                    break;
                case 2:
                    PlaySound(actor, ChanVoice, "enforcer/enf_sight_targetsighted.wav", 1, AttnNorm);
                    break;
                case 3:
                    PlaySound(actor, ChanVoice, "enforcer/enf_sight_theresheis_1.wav", 1, AttnNorm);
                    break;
                default:
                case 4:
                    PlaySound(actor, ChanVoice, "enforcer/enf_sight_theresheis_2.wav", 1, AttnNorm);
                    break;
            }
            return true;
        }
        float r = Random();
        if (r < 0.25f)
            PlaySound(actor, ChVoice, "enforcer/sight1.wav", 1, AttnNorm);
        else if (r < 0.50f)
            PlaySound(actor, ChVoice, "enforcer/sight2.wav", 1, AttnNorm);
        else if (r < 0.75f)
            PlaySound(actor, ChVoice, "enforcer/sight3.wav", 1, AttnNorm);
        else
            PlaySound(actor, ChVoice, "enforcer/sight4.wav", 1, AttnNorm);
        return true;
    }
}
