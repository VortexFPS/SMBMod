#nullable disable warnings
// Converted from common/monsters/monster/mancubus.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class MancubusScript
{
    internal const int AnimMancubusStand = 0;
    internal const int AnimMancubusWalk = 9;
    internal const int AnimMancubusRun = 25;
    internal const int AnimMancubusSwing = 33;
    internal const int AnimMancubusSmash = 47;
    internal const int AnimMancubusShoot = 61;
    internal const int AnimMancubusPain = 67;
    internal const int AnimMancubusPainb = 72;
    internal const int AnimMancubusPainc = 75;
    internal const int AnimMancubusPaind = 81;
    internal const int AnimMancubusPaine = 97;
    internal const int AnimMancubusDeath = 112;
    internal const int AnimMancubusBdeath = 126;
    internal const int AnimMancubusPull = 136;
    internal const int MancubusBoss = 1 << (1);

    internal static void MancubusLaserTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner || toucher.Solid == SolidTrigger)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        float mydmg = self.Dmg != 0 ? self.Dmg : 15;
        float damg = mydmg + Random() * (mydmg * 0.2f);
        if (toucher.Takedamage != 0)
        {
            if (ResistExplosions(toucher))
                damg *= 0.5f;
            if (toucher.ResistRockets != 0)
            {
                damg = ResistDamage(toucher, ItRockets, damg);
                ResistRockets(toucher, self.Origin);
            }
            TDamage(toucher, self, self.Owner, damg, self.Projectiledeathtype);
        }
        TRadiusDamage(self, self.Owner, mydmg * 1.2f, self.Projectiledeathtype, toucher);
        self.Origin = self.Origin - 8 * Normalize(self.Velocity);
        PlaySound(self, ChShots, "mancubus/fireball_impact.wav", 1, AttnNorm);
        BecomeMiniBlast(self, 0);
    }

    internal static void MancubusLaunchLaser(Ent self, float offset)
    {
        Vector3 org = self.Origin + V(0, 0, 8) + v_right * offset;
        Vector3 enemyOrg = (self.Enemy.Absmin + self.Enemy.Absmax) * 0.5f;
        Vector3 dir = Normalize(enemyOrg - org);
        Ent newmis = LaunchSpike(self, org, dir);
        newmis.Projectiledeathtype = DeathType.Mancubus;
        newmis.Dmg = 15;
        newmis.Velocity = dir * 600;
        newmis.Angles = VecToAngles(newmis.Velocity);
        SetTouch(newmis, MancubusLaserTouch);
        CsqcProjectile(newmis, true, QuakeProjectileId.MancubusBolt, true);
    }

    internal static void MancubusFireShot(Ent self)
    {
        self.Effects |= EfMuzzleflash;
        PlaySound(self, ChWeaponSingle, "hipweap/laserg.wav", 1, AttnNorm);
        FixedMakeVectors(self.Angles);
        MancubusLaunchLaser(self, 30);
        MancubusLaunchLaser(self, -30);
    }

    internal static void MancubusChainsaw(Ent self, float side)
    {
        if (!self.Enemy)
            return;
        AiDamagebreakable(self, 20);
        if (!CanDamage(self.Enemy, self))
            return;
        AiCharge(self, 10);
        if (VLen(self.Enemy.Origin - self.Origin) > 100)
            return;
        float ldmg = (Random() + Random() + Random()) * 4;
        TDamage(self.Enemy, self, self, ldmg, DeathType.Mancubus);
        if (side != 0)
        {
            FixedMakeVectors(self.Angles);
            if (side == 1)
                SpawnMeatSpray(self, self.Origin + v_forward * 16, Crandom() * 100 * v_right);
            else
                SpawnMeatSpray(self, self.Origin + v_forward * 16, side * v_right);
        }
    }

    internal static void MancubusStand9(Ent self) { SetAnimofs(self, AnimMancubusStand, 9, MancubusStand1); AiStand(self); }
    internal static void MancubusStand8(Ent self) { SetAnimofs(self, AnimMancubusStand, 8, MancubusStand9); AiStand(self); }
    internal static void MancubusStand7(Ent self) { SetAnimofs(self, AnimMancubusStand, 7, MancubusStand8); AiStand(self); }
    internal static void MancubusStand6(Ent self) { SetAnimofs(self, AnimMancubusStand, 6, MancubusStand7); AiStand(self); }

    internal static void MancubusStand5(Ent self)
    {
        SetAnimofs(self, AnimMancubusStand, 5, MancubusStand6);
        if (Random() < 0.2f)
        {
            if ((self.Spawnflags & MancubusBoss) != 0)
                PlaySound(self, ChVoice, "mancubus/idle2.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "mancubus/idle.wav", 1, AttnIdle);
        }
        AiStand(self);
    }

    internal static void MancubusStand4(Ent self) { SetAnimofs(self, AnimMancubusStand, 4, MancubusStand5); AiStand(self); }
    internal static void MancubusStand3(Ent self) { SetAnimofs(self, AnimMancubusStand, 3, MancubusStand4); AiStand(self); }
    internal static void MancubusStand2(Ent self) { SetAnimofs(self, AnimMancubusStand, 2, MancubusStand3); AiStand(self); }
    internal static void MancubusStand1(Ent self) { SetAnimofs(self, AnimMancubusStand, 1, MancubusStand2); AiStand(self); }
    internal static void MancubusWalk16(Ent self) { SetAnimofs(self, AnimMancubusWalk, 16, MancubusWalk1); AiWalk(self, 4); }
    internal static void MancubusWalk15(Ent self) { SetAnimofs(self, AnimMancubusWalk, 15, MancubusWalk16); AiWalk(self, 3); }
    internal static void MancubusWalk14(Ent self) { SetAnimofs(self, AnimMancubusWalk, 14, MancubusWalk15); AiWalk(self, 3); }
    internal static void MancubusWalk13(Ent self) { SetAnimofs(self, AnimMancubusWalk, 13, MancubusWalk14); AiWalk(self, 3); }
    internal static void MancubusWalk12(Ent self) { SetAnimofs(self, AnimMancubusWalk, 12, MancubusWalk13); AiWalk(self, 3); }
    internal static void MancubusWalk11(Ent self) { SetAnimofs(self, AnimMancubusWalk, 11, MancubusWalk12); AiWalk(self, 2); }
    internal static void MancubusWalk10(Ent self) { SetAnimofs(self, AnimMancubusWalk, 10, MancubusWalk11); AiWalk(self, 1); }
    internal static void MancubusWalk9(Ent self) { SetAnimofs(self, AnimMancubusWalk, 9, MancubusWalk10); AiWalk(self, 3); MonsterFootstep(self, false); }
    internal static void MancubusWalk8(Ent self) { SetAnimofs(self, AnimMancubusWalk, 8, MancubusWalk9); AiWalk(self, 2); }
    internal static void MancubusWalk7(Ent self) { SetAnimofs(self, AnimMancubusWalk, 7, MancubusWalk8); AiWalk(self, 3); }
    internal static void MancubusWalk6(Ent self) { SetAnimofs(self, AnimMancubusWalk, 6, MancubusWalk7); AiWalk(self, 5); }
    internal static void MancubusWalk5(Ent self) { SetAnimofs(self, AnimMancubusWalk, 5, MancubusWalk6); AiWalk(self, 2); }
    internal static void MancubusWalk4(Ent self) { SetAnimofs(self, AnimMancubusWalk, 4, MancubusWalk5); AiWalk(self, 2); }

    internal static void MancubusWalk3(Ent self)
    {
        SetAnimofs(self, AnimMancubusWalk, 3, MancubusWalk4);
        AiWalk(self, 2);
        if (Random() < 0.2f)
        {
            if ((self.Spawnflags & MancubusBoss) != 0)
                PlaySound(self, ChVoice, "mancubus/idle2.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "mancubus/idle.wav", 1, AttnIdle);
        }
    }

    internal static void MancubusWalk2(Ent self) { SetAnimofs(self, AnimMancubusWalk, 2, MancubusWalk3); AiWalk(self, 2); }
    internal static void MancubusWalk1(Ent self) { SetAnimofs(self, AnimMancubusWalk, 1, MancubusWalk2); AiWalk(self, 3); MonsterFootstep(self, false); }
    internal static void MancubusRun8(Ent self) { SetAnimofs(self, AnimMancubusRun, 8, MancubusRun1); AiRun(self, 9); }
    internal static void MancubusRun7(Ent self) { SetAnimofs(self, AnimMancubusRun, 7, MancubusRun8); AiRun(self, 12); }
    internal static void MancubusRun6(Ent self) { SetAnimofs(self, AnimMancubusRun, 6, MancubusRun7); AiRun(self, 8); MonsterFootstep(self, false); }
    internal static void MancubusRun5(Ent self) { SetAnimofs(self, AnimMancubusRun, 5, MancubusRun6); AiRun(self, 22); }
    internal static void MancubusRun4(Ent self) { SetAnimofs(self, AnimMancubusRun, 4, MancubusRun5); AiRun(self, 16); }
    internal static void MancubusRun3(Ent self) { SetAnimofs(self, AnimMancubusRun, 3, MancubusRun4); AiRun(self, 4); }
    internal static void MancubusRun2(Ent self) { SetAnimofs(self, AnimMancubusRun, 2, MancubusRun3); AiRun(self, 13); MonsterFootstep(self, false); }

    internal static void MancubusRun1(Ent self)
    {
        SetAnimofs(self, AnimMancubusRun, 1, MancubusRun2);
        AiRun(self, 24);
        if (Random() < 0.2f)
        {
            if ((self.Spawnflags & MancubusBoss) != 0)
                PlaySound(self, ChVoice, "mancubus/idle2.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "mancubus/idle.wav", 1, AttnIdle);
        }
    }

    internal static void MancubusSwing14(Ent self) { SetAnimofs(self, AnimMancubusSwing, 14, MancubusRun1); AiCharge(self, 9); }
    internal static void MancubusSwing13(Ent self) { SetAnimofs(self, AnimMancubusSwing, 13, MancubusSwing14); AiCharge(self, 8); }
    internal static void MancubusSwing12(Ent self) { SetAnimofs(self, AnimMancubusSwing, 12, MancubusSwing13); AiCharge(self, 3); }

    internal static void MancubusSwing11(Ent self)
    {
        SetAnimofs(self, AnimMancubusSwing, 11, MancubusSwing12);
        MancubusChainsaw(self, 0);
        self.Angles = self.Angles with { Y = self.Angles.Y + Random() * 25 };
    }

    internal static void MancubusSwing10(Ent self)
    {
        SetAnimofs(self, AnimMancubusSwing, 10, MancubusSwing11);
        MancubusChainsaw(self, -200);
        self.Angles = self.Angles with { Y = self.Angles.Y + Random() * 25 };
    }

    internal static void MancubusSwing9(Ent self)
    {
        SetAnimofs(self, AnimMancubusSwing, 9, MancubusSwing10);
        MancubusChainsaw(self, 0);
        self.Angles = self.Angles with { Y = self.Angles.Y + Random() * 25 };
    }

    internal static void MancubusSwing8(Ent self)
    {
        SetAnimofs(self, AnimMancubusSwing, 8, MancubusSwing9);
        MancubusChainsaw(self, 0);
        self.Angles = self.Angles with { Y = self.Angles.Y + Random() * 25 };
    }

    internal static void MancubusSwing7(Ent self)
    {
        SetAnimofs(self, AnimMancubusSwing, 7, MancubusSwing8);
        MancubusChainsaw(self, 0);
        self.Angles = self.Angles with { Y = self.Angles.Y + Random() * 25 };
    }

    internal static void MancubusSwing6(Ent self)
    {
        SetAnimofs(self, AnimMancubusSwing, 6, MancubusSwing7);
        MancubusChainsaw(self, 200);
        self.Angles = self.Angles with { Y = self.Angles.Y + Random() * 25 };
    }

    internal static void MancubusSwing5(Ent self)
    {
        SetAnimofs(self, AnimMancubusSwing, 5, MancubusSwing6);
        AiCharge(self, 9);
        MancubusChainsaw(self, 0);
        self.Angles = self.Angles with { Y = self.Angles.Y + Random() * 25 };
        MonsterFootstep(self, false);
    }

    internal static void MancubusSwing4(Ent self) { SetAnimofs(self, AnimMancubusSwing, 4, MancubusSwing5); AiCharge(self, 13); }
    internal static void MancubusSwing3(Ent self) { SetAnimofs(self, AnimMancubusSwing, 3, MancubusSwing4); AiCharge(self, 4); }
    internal static void MancubusSwing2(Ent self) { SetAnimofs(self, AnimMancubusSwing, 2, MancubusSwing3); AiCharge(self, 1); }

    internal static void MancubusSwing1(Ent self)
    {
        SetAnimofs(self, AnimMancubusSwing, 1, MancubusSwing2);
        AiCharge(self, 11);
        if ((self.Spawnflags & MancubusBoss) != 0)
            PlaySound(self, ChWeaponSingle, "mancubus/attack2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChWeaponSingle, "mancubus/attack.wav", 1, AttnNorm);
    }

    internal static void MancubusSmash14(Ent self) { SetAnimofs(self, AnimMancubusSmash, 14, MancubusRun1); AiCharge(self, 12); }
    internal static void MancubusSmash13(Ent self) { SetAnimofs(self, AnimMancubusSmash, 13, MancubusSmash14); AiCharge(self, 4); }
    internal static void MancubusSmash12(Ent self) { SetAnimofs(self, AnimMancubusSmash, 12, MancubusSmash13); AiCharge(self, 0); }

    internal static void MancubusSmash11(Ent self)
    {
        SetAnimofs(self, AnimMancubusSmash, 11, MancubusSmash12);
        MancubusChainsaw(self, 2);
        self.Nextthink = self.Nextthink + Random() * 0.2f;
    }

    internal static void MancubusSmash10(Ent self) { SetAnimofs(self, AnimMancubusSmash, 10, MancubusSmash11); MancubusChainsaw(self, 1); }

    internal static void MancubusSmash9(Ent self)
    {
        SetAnimofs(self, AnimMancubusSmash, 9, MancubusSmash10);
        AiCharge(self, 13);
        MancubusChainsaw(self, 0);
        MonsterFootstep(self, false);
    }

    internal static void MancubusSmash8(Ent self)
    {
        SetAnimofs(self, AnimMancubusSmash, 8, MancubusSmash9);
        AiCharge(self, 10);
        MancubusChainsaw(self, 0);
    }

    internal static void MancubusSmash7(Ent self)
    {
        SetAnimofs(self, AnimMancubusSmash, 7, MancubusSmash8);
        AiCharge(self, 4);
        MancubusChainsaw(self, 0);
    }

    internal static void MancubusSmash6(Ent self)
    {
        SetAnimofs(self, AnimMancubusSmash, 6, MancubusSmash7);
        AiCharge(self, 4);
        MancubusChainsaw(self, 0);
    }

    internal static void MancubusSmash5(Ent self) { SetAnimofs(self, AnimMancubusSmash, 5, MancubusSmash6); AiCharge(self, 4); }
    internal static void MancubusSmash4(Ent self) { SetAnimofs(self, AnimMancubusSmash, 4, MancubusSmash5); AiCharge(self, 1); }
    internal static void MancubusSmash3(Ent self) { SetAnimofs(self, AnimMancubusSmash, 3, MancubusSmash4); AiCharge(self, 0); }
    internal static void MancubusSmash2(Ent self) { SetAnimofs(self, AnimMancubusSmash, 2, MancubusSmash3); AiCharge(self, 0); }

    internal static void MancubusSmash1(Ent self)
    {
        SetAnimofs(self, AnimMancubusSmash, 1, MancubusSmash2);
        AiCharge(self, 6);
        if ((self.Spawnflags & MancubusBoss) != 0)
            PlaySound(self, ChWeaponSingle, "mancubus/attack2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChWeaponSingle, "mancubus/attack.wav", 1, AttnNorm);
    }

    internal static void MancubusNail7(Ent self) { SetAnimofs(self, AnimMancubusShoot, 6, MancubusRun1); AiFace(self); }
    internal static void MancubusNail6(Ent self) { SetAnimofs(self, AnimMancubusShoot, 5, MancubusNail7); AiFace(self); }
    internal static void MancubusNail5(Ent self) { SetAnimofs(self, AnimMancubusShoot, 4, MancubusNail6); AiFace(self); }
    internal static void MancubusNail4(Ent self) { SetAnimofs(self, AnimMancubusShoot, 3, MancubusNail5); AiFace(self); MancubusFireShot(self); }
    internal static void MancubusNail3(Ent self) { SetAnimofs(self, AnimMancubusShoot, 2, MancubusNail4); AiFace(self); }
    internal static void MancubusNail2(Ent self) { SetAnimofs(self, AnimMancubusShoot, 2, MancubusNail3); AiFace(self); }
    internal static void MancubusNail1(Ent self) { SetAnimofs(self, AnimMancubusShoot, 1, MancubusNail2); AiFace(self); }
    internal static void MancubusPain5(Ent self) { SetAnimofs(self, AnimMancubusPain, 5, MancubusRun1); }
    internal static void MancubusPain4(Ent self) { SetAnimofs(self, AnimMancubusPain, 4, MancubusPain5); }
    internal static void MancubusPain3(Ent self) { SetAnimofs(self, AnimMancubusPain, 3, MancubusPain4); }
    internal static void MancubusPain2(Ent self) { SetAnimofs(self, AnimMancubusPain, 2, MancubusPain3); }
    internal static void MancubusPain1(Ent self) { SetAnimofs(self, AnimMancubusPain, 1, MancubusPain2); }
    internal static void MancubusPainb3(Ent self) { SetAnimofs(self, AnimMancubusPainb, 3, MancubusRun1); }
    internal static void MancubusPainb2(Ent self) { SetAnimofs(self, AnimMancubusPainb, 2, MancubusPainb3); }
    internal static void MancubusPainb1(Ent self) { SetAnimofs(self, AnimMancubusPainb, 1, MancubusPainb2); }
    internal static void MancubusPainc6(Ent self) { SetAnimofs(self, AnimMancubusPainc, 6, MancubusRun1); }
    internal static void MancubusPainc5(Ent self) { SetAnimofs(self, AnimMancubusPainc, 5, MancubusPainc6); }
    internal static void MancubusPainc4(Ent self) { SetAnimofs(self, AnimMancubusPainc, 4, MancubusPainc5); }
    internal static void MancubusPainc3(Ent self) { SetAnimofs(self, AnimMancubusPainc, 3, MancubusPainc4); }
    internal static void MancubusPainc2(Ent self) { SetAnimofs(self, AnimMancubusPainc, 2, MancubusPainc3); }
    internal static void MancubusPainc1(Ent self) { SetAnimofs(self, AnimMancubusPainc, 1, MancubusPainc2); }
    internal static void MancubusPaind16(Ent self) { SetAnimofs(self, AnimMancubusPaind, 16, MancubusRun1); }
    internal static void MancubusPaind15(Ent self) { SetAnimofs(self, AnimMancubusPaind, 15, MancubusPaind16); }
    internal static void MancubusPaind14(Ent self) { SetAnimofs(self, AnimMancubusPaind, 14, MancubusPaind15); }
    internal static void MancubusPaind13(Ent self) { SetAnimofs(self, AnimMancubusPaind, 13, MancubusPaind14); }
    internal static void MancubusPaind12(Ent self) { SetAnimofs(self, AnimMancubusPaind, 12, MancubusPaind13); MonsterFootstep(self, false); }
    internal static void MancubusPaind11(Ent self) { SetAnimofs(self, AnimMancubusPaind, 11, MancubusPaind12); }
    internal static void MancubusPaind10(Ent self) { SetAnimofs(self, AnimMancubusPaind, 10, MancubusPaind11); MonsterFootstep(self, false); }
    internal static void MancubusPaind9(Ent self) { SetAnimofs(self, AnimMancubusPaind, 9, MancubusPaind10); }
    internal static void MancubusPaind8(Ent self) { SetAnimofs(self, AnimMancubusPaind, 8, MancubusPaind9); }
    internal static void MancubusPaind7(Ent self) { SetAnimofs(self, AnimMancubusPaind, 7, MancubusPaind8); }
    internal static void MancubusPaind6(Ent self) { SetAnimofs(self, AnimMancubusPaind, 6, MancubusPaind7); }
    internal static void MancubusPaind5(Ent self) { SetAnimofs(self, AnimMancubusPaind, 5, MancubusPaind6); }

    internal static void MancubusPaind4(Ent self)
    {
        SetAnimofs(self, AnimMancubusPaind, 4, MancubusPaind5);
        AiPain(self, 4);
        MonsterFootstep(self, false);
    }

    internal static void MancubusPaind3(Ent self) { SetAnimofs(self, AnimMancubusPaind, 3, MancubusPaind4); AiPain(self, 9); }
    internal static void MancubusPaind2(Ent self) { SetAnimofs(self, AnimMancubusPaind, 2, MancubusPaind3); AiPain(self, 10); }
    internal static void MancubusPaind1(Ent self) { SetAnimofs(self, AnimMancubusPaind, 1, MancubusPaind2); }
    internal static void MancubusPaine15(Ent self) { SetAnimofs(self, AnimMancubusPaine, 15, MancubusRun1); }
    internal static void MancubusPaine14(Ent self) { SetAnimofs(self, AnimMancubusPaine, 14, MancubusPaine15); }
    internal static void MancubusPaine13(Ent self) { SetAnimofs(self, AnimMancubusPaine, 13, MancubusPaine14); }
    internal static void MancubusPaine12(Ent self) { SetAnimofs(self, AnimMancubusPaine, 12, MancubusPaine13); }
    internal static void MancubusPaine11(Ent self) { SetAnimofs(self, AnimMancubusPaine, 11, MancubusPaine12); }
    internal static void MancubusPaine10(Ent self) { SetAnimofs(self, AnimMancubusPaine, 10, MancubusPaine11); }
    internal static void MancubusPaine9(Ent self) { SetAnimofs(self, AnimMancubusPaine, 9, MancubusPaine10); }
    internal static void MancubusPaine8(Ent self) { SetAnimofs(self, AnimMancubusPaine, 8, MancubusPaine9); }
    internal static void MancubusPaine7(Ent self) { SetAnimofs(self, AnimMancubusPaine, 7, MancubusPaine8); }
    internal static void MancubusPaine6(Ent self) { SetAnimofs(self, AnimMancubusPaine, 6, MancubusPaine7); }
    internal static void MancubusPaine5(Ent self) { SetAnimofs(self, AnimMancubusPaine, 5, MancubusPaine6); }
    internal static void MancubusPaine4(Ent self) { SetAnimofs(self, AnimMancubusPaine, 4, MancubusPaine5); AiPain(self, 4); }

    internal static void MancubusPaine3(Ent self)
    {
        SetAnimofs(self, AnimMancubusPaine, 3, MancubusPaine4);
        AiPain(self, 9);
        MonsterFootstep(self, false);
    }

    internal static void MancubusPaine2(Ent self) { SetAnimofs(self, AnimMancubusPaine, 2, MancubusPaine3); AiPain(self, 10); }
    internal static void MancubusPaine1(Ent self) { SetAnimofs(self, AnimMancubusPaine, 1, MancubusPaine2); }

    internal static void MancubusPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if ((self.Spawnflags & MancubusBoss) != 0)
            PlaySound(self, ChVoice, "mancubus/pain2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "mancubus/pain.wav", 1, AttnNorm);
        float r = Random();
        if (r < 0.25f)
        {
            self.PainFinished = Time + 1;
            MancubusPain1(self);
        }
        else if (r < 0.5f)
        {
            self.PainFinished = Time + 1;
            MancubusPainb1(self);
        }
        else if (r < 0.75f)
        {
            self.PainFinished = Time + 1;
            MancubusPainc1(self);
        }
        else if (r < 0.88f)
        {
            self.PainFinished = Time + 2;
            MancubusPaind1(self);
        }
        else
        {
            self.PainFinished = Time + 2;
            MancubusPaine1(self);
        }
    }

    internal static void MancubusDie14(Ent self) { SetAnimofs(self, AnimMancubusDeath, 14, MancubusDie14); CorpseThink(self); }
    internal static void MancubusDie13(Ent self) { SetAnimofs(self, AnimMancubusDeath, 13, MancubusDie14); }
    internal static void MancubusDie12(Ent self) { SetAnimofs(self, AnimMancubusDeath, 12, MancubusDie13); }
    internal static void MancubusDie11(Ent self) { SetAnimofs(self, AnimMancubusDeath, 11, MancubusDie12); }
    internal static void MancubusDie10(Ent self) { SetAnimofs(self, AnimMancubusDeath, 10, MancubusDie11); }
    internal static void MancubusDie9(Ent self) { SetAnimofs(self, AnimMancubusDeath, 9, MancubusDie10); }
    internal static void MancubusDie8(Ent self) { SetAnimofs(self, AnimMancubusDeath, 8, MancubusDie9); }
    internal static void MancubusDie7(Ent self) { SetAnimofs(self, AnimMancubusDeath, 7, MancubusDie8); }
    internal static void MancubusDie6(Ent self) { SetAnimofs(self, AnimMancubusDeath, 6, MancubusDie7); }
    internal static void MancubusDie5(Ent self) { SetAnimofs(self, AnimMancubusDeath, 5, MancubusDie6); }
    internal static void MancubusDie4(Ent self) { SetAnimofs(self, AnimMancubusDeath, 4, MancubusDie5); }
    internal static void MancubusDie3(Ent self) { SetAnimofs(self, AnimMancubusDeath, 3, MancubusDie4); }
    internal static void MancubusDie2(Ent self) { SetAnimofs(self, AnimMancubusDeath, 2, MancubusDie3); }
    internal static void MancubusDie1(Ent self) { SetAnimofs(self, AnimMancubusDeath, 1, MancubusDie2); self.Solid = SolidNot; }
    internal static void MancubusBdie10(Ent self) { SetAnimofs(self, AnimMancubusBdeath, 10, MancubusBdie10); CorpseThink(self); }
    internal static void MancubusBdie9(Ent self) { SetAnimofs(self, AnimMancubusBdeath, 9, MancubusBdie10); }
    internal static void MancubusBdie8(Ent self) { SetAnimofs(self, AnimMancubusBdeath, 8, MancubusBdie9); }
    internal static void MancubusBdie7(Ent self) { SetAnimofs(self, AnimMancubusBdeath, 7, MancubusBdie8); AiForward(self, 25); }
    internal static void MancubusBdie6(Ent self) { SetAnimofs(self, AnimMancubusBdeath, 6, MancubusBdie7); AiForward(self, 7); }
    internal static void MancubusBdie5(Ent self) { SetAnimofs(self, AnimMancubusBdeath, 5, MancubusBdie6); AiForward(self, 3); }
    internal static void MancubusBdie4(Ent self) { SetAnimofs(self, AnimMancubusBdeath, 4, MancubusBdie5); AiForward(self, 1); }
    internal static void MancubusBdie3(Ent self) { SetAnimofs(self, AnimMancubusBdeath, 3, MancubusBdie4); }
    internal static void MancubusBdie2(Ent self) { SetAnimofs(self, AnimMancubusBdeath, 2, MancubusBdie3); AiForward(self, 5); }
    internal static void MancubusBdie1(Ent self) { SetAnimofs(self, AnimMancubusBdeath, 1, MancubusBdie2); self.Solid = SolidNot; }

    internal static void MancubusThrowGib(Ent self, string gibmdl)
    {
        Ent gib = ThrowGib(self, World, gibmdl, 20);
        gib.Velocity = v_forward * 100 + RandomVec() * 40;
    }

    internal static void MancubusDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/h_mancubus.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1_mancubus.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2_mancubus.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3_mancubus.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        if ((self.Spawnflags & MancubusBoss) != 0)
            PlaySound(self, ChVoice, "mancubus/death2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "mancubus/death.wav", 1, AttnNorm);
        MakeVectors(self.Angles);
        MancubusThrowGib(self, "progs/gib1.mdl");
        MancubusThrowGib(self, "progs/gib2.mdl");
        MancubusThrowGib(self, "progs/gib3_mancubus.mdl");
        SpawnBlood(self.Origin, v_forward * 150, 14, self);
        if (Random() < 0.5f)
            MancubusDie1(self);
        else
            MancubusBdie1(self);
    }

    internal static void MancubusMelee(Ent self)
    {
        if (Random() > 0.5f)
            MancubusSmash1(self);
        else
            MancubusSwing1(self);
    }

    internal static bool MancubusCheckAttack(Ent self)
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
        if (!self.EnemyVisible)
            return false;
        Ent targ = self.Enemy;
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        TraceLine(spot1, spot2, 0, self);
        if (trace_inopen && trace_inwater)
            return false;
        bool drivingCheck = true;
        if (trace_ent != targ && drivingCheck)
            return false;
        self.AttackState = AsMissile;
        float extraDelay = 3;
        self.AttackFinished = Time + (1 * extraDelay * Random());
        return true;
    }

    internal static void SpawnMonsterMancubus(Ent self) { MonsterStart(self, true, Monsters.Mancubus); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if ((actor.Spawnflags & MancubusBoss) == 0 && Skill > 0 && Random() <= 0.25f)
            actor.Spawnflags |= MancubusBoss;
        actor.Effects |= EfNomodelflags;
        if ((actor.Spawnflags & MancubusBoss) != 0)
            actor.Skin = 0;
        else
            actor.Skin = 0;
        actor.Health = 300;
        actor.Gibhealth = -80;
        actor.ThStand = MancubusStand1;
        actor.ThWalk = MancubusWalk1;
        actor.ThRun = MancubusRun1;
        actor.ThDie = MancubusDie;
        actor.ThMelee = MancubusMelee;
        actor.ThMissile = MancubusNail1;
        actor.ThPain = MancubusPain;
        actor.Checkattack = MancubusCheckAttack;
        actor.Steptype = FsTypeslow;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        if ((actor.Spawnflags & MancubusBoss) != 0)
            PlaySound(actor, ChVoice, "mancubus/sight2.wav", 1, AttnNorm);
        else
            PlaySound(actor, ChVoice, "mancubus/sight.wav", 1, AttnNorm);
        return true;
    }
}
