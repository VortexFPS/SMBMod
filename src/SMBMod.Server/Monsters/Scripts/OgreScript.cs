#nullable disable warnings
// Converted from common/monsters/monster/ogre.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class OgreScript
{
    internal const int AnimOgreStand = 0;
    internal const int AnimOgreWalk = 9;
    internal const int AnimOgreRun = 25;
    internal const int AnimOgreSwing = 33;
    internal const int AnimOgreSmash = 47;
    internal const int AnimOgreShoot = 61;
    internal const int AnimOgrePain = 67;
    internal const int AnimOgrePainb = 72;
    internal const int AnimOgrePainc = 75;
    internal const int AnimOgrePaind = 81;
    internal const int AnimOgrePaine = 97;
    internal const int AnimOgreDeath = 112;
    internal const int AnimOgreBdeath = 126;
    internal const int AnimOgrePull = 136;
    internal const int OgreBoss = 1 << (1);
    internal const int OgreNormal = 1 << (2);
    internal const int BadTheta = -666;

    internal static void OgreGrenadeExplodeDo(Ent self)
    {
        float damg = self.Dmg != 0 ? self.Dmg : 40;
        TRadiusDamage(self, self.Owner, damg, self.Projectiledeathtype, World);
        SendEffect(QuakeEffectId.Explosion, self.Origin, Vector3.Zero, 1);
        BecomeExplosion(self);
    }

    internal static void OgreGrenadeExplode(Ent self) { SetTouch(self, null); SetThink(self, OgreGrenadeExplodeDo); self.Nextthink = Time; }

    internal static void OgreGrenadeTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (toucher.Takedamage == DamageAim)
        {
            OgreGrenadeExplode(self);
            return;
        }
        if (Time >= self.PainFinished)
        {
            self.PainFinished = Time;
            PlaySound(self, ChVoice, "weapons/bounce.wav", 1, AttnNorm);
        }
        if (self.Velocity == Vector3.Zero)
            self.Avelocity = Vector3.Zero;
    }

    internal static float BallisticTheta(Vector3 dest, float pspeed, float th)
    {
        float oldtheta = 0;
        float theta = th;
        float dz = dest.Z;
        dest.Z = 0;
        float dy = VLen(dest);
        float a = 0.5f * Cvars.SvGravity * dy * dy / (pspeed * pspeed);
        float b = -dy;
        float c = a + dz;
        if (b * b >= 4 * a * c)
        {
            dy = 0;
            while (Abs(oldtheta - theta) > 1 && dy < 4)
            {
                oldtheta = theta;
                float tanTheta = Tan(theta);
                theta = Atan2(a * tanTheta * tanTheta - c, 2 * a * tanTheta + b);
                dy += 1;
            }
            while (theta > 90)
                theta = theta - 180;
        }
        else
            theta = BadTheta;
        return theta;
    }

    internal static Vector3 OgreAimGrenade(Vector3 dest, float pspeed)
    {
        float theta = BallisticTheta(dest, pspeed, 18);
        if (theta == BadTheta)
            theta = 18;
        float a = VecToYaw(dest);
        Vector3 angs = Vector3.Zero;
        angs.Y = a;
        if (VLen(dest) < 160)
            theta = Bound(-80, theta, 70);
        else
            theta = Bound(-60, theta, 60);
        theta = (theta + theta + 18) / 3;
        angs.X = -theta;
        MakeVectors(angs);
        return v_forward * pspeed;
    }

    internal static void OgreFireGrenade(Ent self)
    {
        self.Effects |= EfMuzzleflash;
        PlaySound(self, ChWeaponSingle, "weapons/grenade.wav", 1, AttnNorm);
        Ent missile = SpawnEntity();
        missile.Flags = FlProjectile;
        missile.Owner = self;
        SetMovetype(missile, MovetypeBounce);
        missile.Solid = SolidBbox;
        missile.Projectiledeathtype = DeathType.Ogre;
        missile.Clipgroup = self.Clipgroup;
        missile.Classname = "ogre_grenade";
        missile.Dmg = 40;
        missile.Noise = "weapons/r_exp3b.wav";
        FixedMakeVectors(self.Angles);
        Vector3 myorg = self.Origin + V(0, 0, 16);
        missile.Velocity = OgreAimGrenade(self.Enemy.Origin - myorg, 632);
        missile.Avelocity = V(300, 300, 300);
        missile.Angles = VecToAngles(missile.Velocity);
        if ((self.Spawnflags & OgreBoss) != 0)
        {
            SetTouch(missile, MultiGrenadeTouch);
            missile.Nextthink = Time + 2.5f;
            SetThink(missile, MultiGrenadeExplode);
            SetModel(missile, "progs/mervup.mdl");
            SetSize(missile, Vector3.Zero, Vector3.Zero);
            missile.Classname = "MultiGrenade";
            SetOrigin(missile, self.Origin);
        }
        else
        {
            SetTouch(missile, OgreGrenadeTouch);
            missile.Nextthink = Time + 2.5f;
            SetThink(missile, OgreGrenadeExplode);
            SetSize(missile, Vector3.Zero, Vector3.Zero);
            SetOrigin(missile, self.Origin);
            CsqcProjectile(missile, true, QuakeProjectileId.Grenade, true);
        }
        Push(Lists.Projectiles, missile);
    }

    internal static void Chainsaw(Ent self, float side)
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
        TDamage(self.Enemy, self, self, ldmg, DeathType.Ogre);
        if (side != 0)
        {
            FixedMakeVectors(self.Angles);
            if (side == 1)
                SpawnMeatSpray(self, self.Origin + v_forward * 16, Crandom() * 100 * v_right);
            else
                SpawnMeatSpray(self, self.Origin + v_forward * 16, side * v_right);
        }
    }

    internal static void OgreIdleSound(Ent self)
    {
        if (IsQBJMap())
        {
            float rs = Random() * 10;
            if (rs < 1)
                PlaySound(self, ChVoice, "ogre/ogre_idle_allclear.wav", 1, AttnIdle);
            else if (rs < 5)
                PlaySound(self, ChVoice, "ogre/ogre_idle_breathing_1.wav", 1, AttnIdle);
            else if (rs < 9)
                PlaySound(self, ChVoice, "ogre/ogre_idle_breathing_2.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "ogre/ogre_idle_gettingpaid.wav", 1, AttnIdle);
            return;
        }
        PlaySound(self, ChVoice, "ogre/ogidle.wav", 1, AttnIdle);
    }

    internal static void OgreStand9(Ent self) { SetAnimofs(self, AnimOgreStand, 9, OgreStand1); AiStand(self); }
    internal static void OgreStand8(Ent self) { SetAnimofs(self, AnimOgreStand, 8, OgreStand9); AiStand(self); }
    internal static void OgreStand7(Ent self) { SetAnimofs(self, AnimOgreStand, 7, OgreStand8); AiStand(self); }
    internal static void OgreStand6(Ent self) { SetAnimofs(self, AnimOgreStand, 6, OgreStand7); AiStand(self); }

    internal static void OgreStand5(Ent self)
    {
        SetAnimofs(self, AnimOgreStand, 5, OgreStand6);
        if (Random() < 0.2f)
            OgreIdleSound(self);
        AiStand(self);
    }

    internal static void OgreStand4(Ent self) { SetAnimofs(self, AnimOgreStand, 4, OgreStand5); AiStand(self); }
    internal static void OgreStand3(Ent self) { SetAnimofs(self, AnimOgreStand, 3, OgreStand4); AiStand(self); }
    internal static void OgreStand2(Ent self) { SetAnimofs(self, AnimOgreStand, 2, OgreStand3); AiStand(self); }
    internal static void OgreStand1(Ent self) { SetAnimofs(self, AnimOgreStand, 1, OgreStand2); AiStand(self); }
    internal static void OgreWalk16(Ent self) { SetAnimofs(self, AnimOgreWalk, 16, OgreWalk1); AiWalk(self, 4); }
    internal static void OgreWalk15(Ent self) { SetAnimofs(self, AnimOgreWalk, 15, OgreWalk16); AiWalk(self, 3); }
    internal static void OgreWalk14(Ent self) { SetAnimofs(self, AnimOgreWalk, 14, OgreWalk15); AiWalk(self, 3); }
    internal static void OgreWalk13(Ent self) { SetAnimofs(self, AnimOgreWalk, 13, OgreWalk14); AiWalk(self, 3); }
    internal static void OgreWalk12(Ent self) { SetAnimofs(self, AnimOgreWalk, 12, OgreWalk13); AiWalk(self, 3); }
    internal static void OgreWalk11(Ent self) { SetAnimofs(self, AnimOgreWalk, 11, OgreWalk12); AiWalk(self, 2); }
    internal static void OgreWalk10(Ent self) { SetAnimofs(self, AnimOgreWalk, 10, OgreWalk11); AiWalk(self, 1); }
    internal static void OgreWalk9(Ent self) { SetAnimofs(self, AnimOgreWalk, 9, OgreWalk10); AiWalk(self, 3); MonsterFootstep(self, false); }
    internal static void OgreWalk8(Ent self) { SetAnimofs(self, AnimOgreWalk, 8, OgreWalk9); AiWalk(self, 2); }
    internal static void OgreWalk7(Ent self) { SetAnimofs(self, AnimOgreWalk, 7, OgreWalk8); AiWalk(self, 3); }

    internal static void OgreWalk6(Ent self)
    {
        SetAnimofs(self, AnimOgreWalk, 6, OgreWalk7);
        AiWalk(self, 5);
        if (Random() < 0.2f && !IsQBJMap())
            PlaySound(self, ChVoice, "ogre/ogdrag.wav", 1, AttnIdle);
    }

    internal static void OgreWalk5(Ent self) { SetAnimofs(self, AnimOgreWalk, 5, OgreWalk6); AiWalk(self, 2); }
    internal static void OgreWalk4(Ent self) { SetAnimofs(self, AnimOgreWalk, 4, OgreWalk5); AiWalk(self, 2); }

    internal static void OgreWalk3(Ent self)
    {
        SetAnimofs(self, AnimOgreWalk, 3, OgreWalk4);
        AiWalk(self, 2);
        if (Random() < 0.2f)
            OgreIdleSound(self);
    }

    internal static void OgreWalk2(Ent self) { SetAnimofs(self, AnimOgreWalk, 2, OgreWalk3); AiWalk(self, 2); }
    internal static void OgreWalk1(Ent self) { SetAnimofs(self, AnimOgreWalk, 1, OgreWalk2); AiWalk(self, 3); MonsterFootstep(self, false); }
    internal static void OgreRun8(Ent self) { SetAnimofs(self, AnimOgreRun, 8, OgreRun1); AiRun(self, 9); }
    internal static void OgreRun7(Ent self) { SetAnimofs(self, AnimOgreRun, 7, OgreRun8); AiRun(self, 12); }
    internal static void OgreRun6(Ent self) { SetAnimofs(self, AnimOgreRun, 6, OgreRun7); AiRun(self, 8); MonsterFootstep(self, false); }
    internal static void OgreRun5(Ent self) { SetAnimofs(self, AnimOgreRun, 5, OgreRun6); AiRun(self, 22); }
    internal static void OgreRun4(Ent self) { SetAnimofs(self, AnimOgreRun, 4, OgreRun5); AiRun(self, 16); }
    internal static void OgreRun3(Ent self) { SetAnimofs(self, AnimOgreRun, 3, OgreRun4); AiRun(self, 4); }
    internal static void OgreRun2(Ent self) { SetAnimofs(self, AnimOgreRun, 2, OgreRun3); AiRun(self, 13); MonsterFootstep(self, false); }

    internal static void OgreRun1(Ent self)
    {
        SetAnimofs(self, AnimOgreRun, 1, OgreRun2);
        AiRun(self, 24);
        if (Random() < 0.2f && !IsQBJMap())
            PlaySound(self, ChVoice, "ogre/ogidle2.wav", 1, AttnIdle);
    }

    internal static void OgreSwing14(Ent self) { SetAnimofs(self, AnimOgreSwing, 14, OgreRun1); AiCharge(self, 9); }
    internal static void OgreSwing13(Ent self) { SetAnimofs(self, AnimOgreSwing, 13, OgreSwing14); AiCharge(self, 8); }
    internal static void OgreSwing12(Ent self) { SetAnimofs(self, AnimOgreSwing, 12, OgreSwing13); AiCharge(self, 3); }

    internal static void OgreSwing11(Ent self)
    {
        SetAnimofs(self, AnimOgreSwing, 11, OgreSwing12);
        Chainsaw(self, 0);
        self.Angles = self.Angles with { Y = self.Angles.Y + Random() * 25 };
    }

    internal static void OgreSwing10(Ent self)
    {
        SetAnimofs(self, AnimOgreSwing, 10, OgreSwing11);
        Chainsaw(self, -200);
        self.Angles = self.Angles with { Y = self.Angles.Y + Random() * 25 };
    }

    internal static void OgreSwing9(Ent self)
    {
        SetAnimofs(self, AnimOgreSwing, 9, OgreSwing10);
        Chainsaw(self, 0);
        self.Angles = self.Angles with { Y = self.Angles.Y + Random() * 25 };
    }

    internal static void OgreSwing8(Ent self)
    {
        SetAnimofs(self, AnimOgreSwing, 8, OgreSwing9);
        Chainsaw(self, 0);
        self.Angles = self.Angles with { Y = self.Angles.Y + Random() * 25 };
    }

    internal static void OgreSwing7(Ent self)
    {
        SetAnimofs(self, AnimOgreSwing, 7, OgreSwing8);
        Chainsaw(self, 0);
        self.Angles = self.Angles with { Y = self.Angles.Y + Random() * 25 };
    }

    internal static void OgreSwing6(Ent self)
    {
        SetAnimofs(self, AnimOgreSwing, 6, OgreSwing7);
        Chainsaw(self, 200);
        self.Angles = self.Angles with { Y = self.Angles.Y + Random() * 25 };
    }

    internal static void OgreSwing5(Ent self)
    {
        SetAnimofs(self, AnimOgreSwing, 5, OgreSwing6);
        AiCharge(self, 9);
        Chainsaw(self, 0);
        self.Angles = self.Angles with { Y = self.Angles.Y + Random() * 25 };
        MonsterFootstep(self, false);
    }

    internal static void OgreSwing4(Ent self) { SetAnimofs(self, AnimOgreSwing, 4, OgreSwing5); AiCharge(self, 13); }
    internal static void OgreSwing3(Ent self) { SetAnimofs(self, AnimOgreSwing, 3, OgreSwing4); AiCharge(self, 4); }
    internal static void OgreSwing2(Ent self) { SetAnimofs(self, AnimOgreSwing, 2, OgreSwing3); AiCharge(self, 1); }

    internal static void OgreSwing1(Ent self)
    {
        SetAnimofs(self, AnimOgreSwing, 1, OgreSwing2);
        AiCharge(self, 11);
        if (!IsQBJMap())
            PlaySound(self, ChWeaponSingle, "ogre/ogsawatk.wav", 1, AttnNorm);
    }

    internal static void OgreSmash14(Ent self) { SetAnimofs(self, AnimOgreSmash, 14, OgreRun1); AiCharge(self, 12); }
    internal static void OgreSmash13(Ent self) { SetAnimofs(self, AnimOgreSmash, 13, OgreSmash14); AiCharge(self, 4); }
    internal static void OgreSmash12(Ent self) { SetAnimofs(self, AnimOgreSmash, 12, OgreSmash13); AiCharge(self, 0); }

    internal static void OgreSmash11(Ent self)
    {
        SetAnimofs(self, AnimOgreSmash, 11, OgreSmash12);
        Chainsaw(self, 2);
        self.Nextthink = self.Nextthink + Random() * 0.2f;
    }

    internal static void OgreSmash10(Ent self) { SetAnimofs(self, AnimOgreSmash, 10, OgreSmash11); Chainsaw(self, 1); }

    internal static void OgreSmash9(Ent self)
    {
        SetAnimofs(self, AnimOgreSmash, 9, OgreSmash10);
        AiCharge(self, 13);
        Chainsaw(self, 0);
        MonsterFootstep(self, false);
    }

    internal static void OgreSmash8(Ent self) { SetAnimofs(self, AnimOgreSmash, 8, OgreSmash9); AiCharge(self, 10); Chainsaw(self, 0); }
    internal static void OgreSmash7(Ent self) { SetAnimofs(self, AnimOgreSmash, 7, OgreSmash8); AiCharge(self, 4); Chainsaw(self, 0); }
    internal static void OgreSmash6(Ent self) { SetAnimofs(self, AnimOgreSmash, 6, OgreSmash7); AiCharge(self, 4); Chainsaw(self, 0); }
    internal static void OgreSmash5(Ent self) { SetAnimofs(self, AnimOgreSmash, 5, OgreSmash6); AiCharge(self, 4); }
    internal static void OgreSmash4(Ent self) { SetAnimofs(self, AnimOgreSmash, 4, OgreSmash5); AiCharge(self, 1); }
    internal static void OgreSmash3(Ent self) { SetAnimofs(self, AnimOgreSmash, 3, OgreSmash4); AiCharge(self, 0); }
    internal static void OgreSmash2(Ent self) { SetAnimofs(self, AnimOgreSmash, 2, OgreSmash3); AiCharge(self, 0); }

    internal static void OgreSmash1(Ent self)
    {
        SetAnimofs(self, AnimOgreSmash, 1, OgreSmash2);
        AiCharge(self, 6);
        if (!IsQBJMap())
            PlaySound(self, ChWeaponSingle, "ogre/ogsawatk.wav", 1, AttnNorm);
    }

    internal static void OgreNail7(Ent self) { SetAnimofs(self, AnimOgreShoot, 6, OgreRun1); AiFace(self); }
    internal static void OgreNail6(Ent self) { SetAnimofs(self, AnimOgreShoot, 5, OgreNail7); AiFace(self); }
    internal static void OgreNail5(Ent self) { SetAnimofs(self, AnimOgreShoot, 4, OgreNail6); AiFace(self); }
    internal static void OgreNail4(Ent self) { SetAnimofs(self, AnimOgreShoot, 3, OgreNail5); AiFace(self); OgreFireGrenade(self); }
    internal static void OgreNail3(Ent self) { SetAnimofs(self, AnimOgreShoot, 2, OgreNail4); AiFace(self); }
    internal static void OgreNail2(Ent self) { SetAnimofs(self, AnimOgreShoot, 2, OgreNail3); AiFace(self); }
    internal static void OgreNail1(Ent self) { SetAnimofs(self, AnimOgreShoot, 1, OgreNail2); AiFace(self); }
    internal static void OgrePain5(Ent self) { SetAnimofs(self, AnimOgrePain, 5, OgreRun1); }
    internal static void OgrePain4(Ent self) { SetAnimofs(self, AnimOgrePain, 4, OgrePain5); }
    internal static void OgrePain3(Ent self) { SetAnimofs(self, AnimOgrePain, 3, OgrePain4); }
    internal static void OgrePain2(Ent self) { SetAnimofs(self, AnimOgrePain, 2, OgrePain3); }
    internal static void OgrePain1(Ent self) { SetAnimofs(self, AnimOgrePain, 1, OgrePain2); }
    internal static void OgrePainb3(Ent self) { SetAnimofs(self, AnimOgrePainb, 3, OgreRun1); }
    internal static void OgrePainb2(Ent self) { SetAnimofs(self, AnimOgrePainb, 2, OgrePainb3); }
    internal static void OgrePainb1(Ent self) { SetAnimofs(self, AnimOgrePainb, 1, OgrePainb2); }
    internal static void OgrePainc6(Ent self) { SetAnimofs(self, AnimOgrePainc, 6, OgreRun1); }
    internal static void OgrePainc5(Ent self) { SetAnimofs(self, AnimOgrePainc, 5, OgrePainc6); }
    internal static void OgrePainc4(Ent self) { SetAnimofs(self, AnimOgrePainc, 4, OgrePainc5); }
    internal static void OgrePainc3(Ent self) { SetAnimofs(self, AnimOgrePainc, 3, OgrePainc4); }
    internal static void OgrePainc2(Ent self) { SetAnimofs(self, AnimOgrePainc, 2, OgrePainc3); }
    internal static void OgrePainc1(Ent self) { SetAnimofs(self, AnimOgrePainc, 1, OgrePainc2); }
    internal static void OgrePaind16(Ent self) { SetAnimofs(self, AnimOgrePaind, 16, OgreRun1); }
    internal static void OgrePaind15(Ent self) { SetAnimofs(self, AnimOgrePaind, 15, OgrePaind16); }
    internal static void OgrePaind14(Ent self) { SetAnimofs(self, AnimOgrePaind, 14, OgrePaind15); }
    internal static void OgrePaind13(Ent self) { SetAnimofs(self, AnimOgrePaind, 13, OgrePaind14); }
    internal static void OgrePaind12(Ent self) { SetAnimofs(self, AnimOgrePaind, 12, OgrePaind13); MonsterFootstep(self, false); }
    internal static void OgrePaind11(Ent self) { SetAnimofs(self, AnimOgrePaind, 11, OgrePaind12); }
    internal static void OgrePaind10(Ent self) { SetAnimofs(self, AnimOgrePaind, 10, OgrePaind11); MonsterFootstep(self, false); }
    internal static void OgrePaind9(Ent self) { SetAnimofs(self, AnimOgrePaind, 9, OgrePaind10); }
    internal static void OgrePaind8(Ent self) { SetAnimofs(self, AnimOgrePaind, 8, OgrePaind9); }
    internal static void OgrePaind7(Ent self) { SetAnimofs(self, AnimOgrePaind, 7, OgrePaind8); }
    internal static void OgrePaind6(Ent self) { SetAnimofs(self, AnimOgrePaind, 6, OgrePaind7); }
    internal static void OgrePaind5(Ent self) { SetAnimofs(self, AnimOgrePaind, 5, OgrePaind6); }
    internal static void OgrePaind4(Ent self) { SetAnimofs(self, AnimOgrePaind, 4, OgrePaind5); AiPain(self, 4); MonsterFootstep(self, false); }
    internal static void OgrePaind3(Ent self) { SetAnimofs(self, AnimOgrePaind, 3, OgrePaind4); AiPain(self, 9); }
    internal static void OgrePaind2(Ent self) { SetAnimofs(self, AnimOgrePaind, 2, OgrePaind3); AiPain(self, 10); }
    internal static void OgrePaind1(Ent self) { SetAnimofs(self, AnimOgrePaind, 1, OgrePaind2); }
    internal static void OgrePaine15(Ent self) { SetAnimofs(self, AnimOgrePaine, 15, OgreRun1); }
    internal static void OgrePaine14(Ent self) { SetAnimofs(self, AnimOgrePaine, 14, OgrePaine15); }
    internal static void OgrePaine13(Ent self) { SetAnimofs(self, AnimOgrePaine, 13, OgrePaine14); }
    internal static void OgrePaine12(Ent self) { SetAnimofs(self, AnimOgrePaine, 12, OgrePaine13); }
    internal static void OgrePaine11(Ent self) { SetAnimofs(self, AnimOgrePaine, 11, OgrePaine12); }
    internal static void OgrePaine10(Ent self) { SetAnimofs(self, AnimOgrePaine, 10, OgrePaine11); }
    internal static void OgrePaine9(Ent self) { SetAnimofs(self, AnimOgrePaine, 9, OgrePaine10); }
    internal static void OgrePaine8(Ent self) { SetAnimofs(self, AnimOgrePaine, 8, OgrePaine9); }
    internal static void OgrePaine7(Ent self) { SetAnimofs(self, AnimOgrePaine, 7, OgrePaine8); }
    internal static void OgrePaine6(Ent self) { SetAnimofs(self, AnimOgrePaine, 6, OgrePaine7); }
    internal static void OgrePaine5(Ent self) { SetAnimofs(self, AnimOgrePaine, 5, OgrePaine6); }
    internal static void OgrePaine4(Ent self) { SetAnimofs(self, AnimOgrePaine, 4, OgrePaine5); AiPain(self, 4); }
    internal static void OgrePaine3(Ent self) { SetAnimofs(self, AnimOgrePaine, 3, OgrePaine4); AiPain(self, 9); MonsterFootstep(self, false); }
    internal static void OgrePaine2(Ent self) { SetAnimofs(self, AnimOgrePaine, 2, OgrePaine3); AiPain(self, 10); }
    internal static void OgrePaine1(Ent self) { SetAnimofs(self, AnimOgrePaine, 1, OgrePaine2); }

    internal static void OgrePain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (IsQBJMap())
        {
            if (Random() < 0.66f)
                PlaySound(self, ChVoice, "ogre/ogre_pain_1.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "ogre/ogre_pain_3.wav", 1, AttnNorm);
        }
        else
            PlaySound(self, ChVoice, "ogre/ogpain1.wav", 1, AttnNorm);
        float r = Random();
        if (r < 0.25f)
        {
            self.PainFinished = Time + 1;
            OgrePain1(self);
        }
        else if (r < 0.5f)
        {
            self.PainFinished = Time + 1;
            OgrePainb1(self);
        }
        else if (r < 0.75f)
        {
            self.PainFinished = Time + 1;
            OgrePainc1(self);
        }
        else if (r < 0.88f)
        {
            self.PainFinished = Time + 2;
            OgrePaind1(self);
        }
        else
        {
            self.PainFinished = Time + 2;
            OgrePaine1(self);
        }
    }

    internal static void OgreDie14(Ent self) { SetAnimofs(self, AnimOgreDeath, 14, OgreDie14); CorpseThink(self); }
    internal static void OgreDie13(Ent self) { SetAnimofs(self, AnimOgreDeath, 13, OgreDie14); }
    internal static void OgreDie12(Ent self) { SetAnimofs(self, AnimOgreDeath, 12, OgreDie13); }
    internal static void OgreDie11(Ent self) { SetAnimofs(self, AnimOgreDeath, 11, OgreDie12); }
    internal static void OgreDie10(Ent self) { SetAnimofs(self, AnimOgreDeath, 10, OgreDie11); }
    internal static void OgreDie9(Ent self) { SetAnimofs(self, AnimOgreDeath, 9, OgreDie10); }
    internal static void OgreDie8(Ent self) { SetAnimofs(self, AnimOgreDeath, 8, OgreDie9); }
    internal static void OgreDie7(Ent self) { SetAnimofs(self, AnimOgreDeath, 7, OgreDie8); }
    internal static void OgreDie6(Ent self) { SetAnimofs(self, AnimOgreDeath, 6, OgreDie7); }
    internal static void OgreDie5(Ent self) { SetAnimofs(self, AnimOgreDeath, 5, OgreDie6); }
    internal static void OgreDie4(Ent self) { SetAnimofs(self, AnimOgreDeath, 4, OgreDie5); }
    internal static void OgreDie3(Ent self) { SetAnimofs(self, AnimOgreDeath, 3, OgreDie4); }
    internal static void OgreDie2(Ent self) { SetAnimofs(self, AnimOgreDeath, 2, OgreDie3); }
    internal static void OgreDie1(Ent self) { SetAnimofs(self, AnimOgreDeath, 1, OgreDie2); self.Solid = SolidNot; }
    internal static void OgreBdie10(Ent self) { SetAnimofs(self, AnimOgreBdeath, 10, OgreBdie10); CorpseThink(self); }
    internal static void OgreBdie9(Ent self) { SetAnimofs(self, AnimOgreBdeath, 9, OgreBdie10); }
    internal static void OgreBdie8(Ent self) { SetAnimofs(self, AnimOgreBdeath, 8, OgreBdie9); }
    internal static void OgreBdie7(Ent self) { SetAnimofs(self, AnimOgreBdeath, 7, OgreBdie8); AiForward(self, 25); }
    internal static void OgreBdie6(Ent self) { SetAnimofs(self, AnimOgreBdeath, 6, OgreBdie7); AiForward(self, 7); }
    internal static void OgreBdie5(Ent self) { SetAnimofs(self, AnimOgreBdeath, 5, OgreBdie6); AiForward(self, 3); }
    internal static void OgreBdie4(Ent self) { SetAnimofs(self, AnimOgreBdeath, 4, OgreBdie5); AiForward(self, 1); }
    internal static void OgreBdie3(Ent self) { SetAnimofs(self, AnimOgreBdeath, 3, OgreBdie4); }
    internal static void OgreBdie2(Ent self) { SetAnimofs(self, AnimOgreBdeath, 2, OgreBdie3); AiForward(self, 5); }
    internal static void OgreBdie1(Ent self) { SetAnimofs(self, AnimOgreBdeath, 1, OgreBdie2); self.Solid = SolidNot; }

    internal static void OgreDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        if ((self.Spawnflags & OgreBoss) != 0)
            self.AmmoMultiRockets = 2;
        else
            self.AmmoRockets = 2;
        if (!IsQBJMap())
            InventoryAdd(QuakeWeaponId.Chainsaw, self, ItemOwned);
        DropBackpack(self);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                if (IsQBJMap())
                    ThrowGib(self, inflictor, "progs/gibs/gibhead_ogre.mdl", self.Health);
                else
                    ThrowGib(self, inflictor, "progs/h_ogre.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        if (IsQBJMap())
        {
            if (Random() > 0.5f)
                PlaySound(self, ChVoice, "ogre/ogre_death_1.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "ogre/ogre_death_2.wav", 1, AttnNorm);
        }
        else
            PlaySound(self, ChVoice, "ogre/ogdth.wav", 1, AttnNorm);
        if (Random() < 0.5f)
            OgreDie1(self);
        else
            OgreBdie1(self);
    }

    internal static void OgreAttackingSound(Ent self)
    {
        float rs = Random() * 4;
        if (rs < 1)
            PlaySound(self, ChVoice, "ogre/ogre_aggro_killher.wav", 1, AttnNorm);
        else if (rs < 2)
            PlaySound(self, ChVoice, "ogre/ogre_aggro_pathetic.wav", 1, AttnNorm);
        else if (rs < 3)
            PlaySound(self, ChVoice, "ogre/ogre_attacking_submit.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "ogre/ogre_attacking_diealready.wav", 1, AttnNorm);
    }

    internal static void TaserEffectThink(Ent self)
    {
        self.Angles = self.Owner.Angles;
        SetOrigin(self, self.Owner.Origin);
        if (!self.Owner || self.Owner.Health <= 0 || self.Owner.Exptime != 0 || self.Owner.Frame < 32 || self.Owner.Frame > 61)
        {
            PlaySound(self.Owner, ChanWeapon, "ogre/electric_spark.wav", 1, AttnNorm);
            Delete(self);
            return;
        }
        if (Time >= self.AttackFinished)
        {
            self.Frame += 1;
            self.AttackFinished = Time + 0.1f;
            self.Effects |= EfMuzzleflash;
        }
        if (self.Frame > 14)
        {
            Delete(self);
            return;
        }
        SetThink(self, TaserEffectThink);
        self.Nextthink = Time + 0.001f;
    }

    internal static void TaserEffect(Ent self, bool taserSwing)
    {
        Ent zap = SpawnEntity();
        zap.Owner = self;
        zap.Realowner = self;
        if (taserSwing)
        {
            SetModel(zap, "progs/effect_taser_swing.mdl");
            PlaySound(self, ChWeaponB, "ogre/electric_zap.wav", 1, AttnNorm);
        }
        else
        {
            SetModel(zap, "progs/effect_taser_smash.mdl");
            PlaySound(self, ChWeaponB, "ogre/electric_buzz.wav", 1, AttnNorm);
        }
        SetSize(zap, Vector3.Zero, Vector3.Zero);
        SetOrigin(zap, self.Origin);
        zap.Angles = self.Angles;
        zap.Nextthink = Time + 0.001f;
        SetThink(zap, TaserEffectThink);
        zap.AttackFinished = Time + 0.05f;
        zap.Alpha = 0.6f;
        PlaySound(self, ChWeaponSingle, "ogre/electric_shock.wav", 0.6f, AttnNorm);
    }

    internal static void OgreMelee(Ent self)
    {
        if (Random() < 0.5f && IsQBJMap())
            OgreAttackingSound(self);
        if (Random() > 0.5f)
        {
            OgreSmash1(self);
            if (IsQBJMap())
                TaserEffect(self, false);
        }
        else
        {
            OgreSwing1(self);
            if (IsQBJMap())
                TaserEffect(self, true);
        }
    }

    internal static bool OgreCheckAttack(Ent self)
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

    internal static void SpawnMonsterOgre(Ent self)
    {
        if (Substring(World.Model, 0, 9) == "maps/mcj_")
        {
            MonsterStart(self, true, Monsters.MCSpider);
            return;
        }
        if (Random() < 0.2f && !IsQBJMap() && FileExists("progs/cook.mdl"))
        {
            MonsterStart(self, true, Monsters.Cook);
            return;
        }
        MonsterStart(self, true, Monsters.Ogre);
    }

    internal static void SpawnMonsterOgreMarksman(Ent self) { self.Classname = "monster_ogre_marksman"; MonsterStart(self, true, Monsters.Ogre); }
    internal static void SpawnMonsterOgreb(Ent self) { MonsterStart(self, true, Monsters.Ogre); }
    internal static void SpawnMonsterHogre(Ent self) { MonsterStart(self, true, Monsters.Ogre); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (IsQBJMap())
        {
            SetModel(actor, "progs/ogre_qbj.mdl");
            SetSize(actor, self.Mins, self.Maxs);
        }
        if ((actor.Spawnflags <= 1) && Skill > 0 && Random() <= 0.25f && IsRogueMap())
            actor.Spawnflags |= OgreBoss;
        if ((actor.Spawnflags & OgreBoss) != 0)
            actor.Skin = 1;
        actor.Health = 200;
        actor.Gibhealth = -80;
        actor.ThStand = OgreStand1;
        actor.ThWalk = OgreWalk1;
        actor.ThRun = OgreRun1;
        actor.ThDie = OgreDie;
        actor.ThMelee = OgreMelee;
        actor.ThMissile = OgreNail1;
        actor.ThPain = OgrePain;
        actor.Checkattack = OgreCheckAttack;
        actor.Steptype = FsTypeslow;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        if (IsQBJMap())
        {
            float r = Random();
            if (r < 0.33f)
                PlaySound(actor, ChVoice, "ogre/ogre_sight_contact.wav", 1, AttnNorm);
            else if (r < 0.66f)
                PlaySound(actor, ChVoice, "ogre/ogre_sight_hey.wav", 1, AttnNorm);
            else
                PlaySound(actor, ChVoice, "ogre/ogre_sight_securearea.wav", 1, AttnNorm);
            return true;
        }
        PlaySound(actor, ChVoice, "ogre/ogwake.wav", 1, AttnNorm);
        return true;
    }

    internal static void StarOgreBombExplode(Ent self, Ent directhitentity)
    {
        float mydmg = self.Dmg != 0 ? self.Dmg : 100;
        TRadiusDamage(self, self.Owner, mydmg * 1.2f, self.Projectiledeathtype, self.Owner);
        PlaySound(self, ChWeaponSingle, "weapons/r_exp3", 1, AttnNorm);
        self.Origin = self.Origin - 8 * Normalize(self.Velocity);
        SendEffect(QuakeEffectId.Explosion, self.Origin, Vector3.Zero, 1);
        Ent exp = SpawnEntity();
        exp.Nextthink = Time;
        SetThink(exp, SExplode1);
        SetModel(exp, "progs/s_explod.spr");
        SetSize(exp, Vector3.Zero, Vector3.Zero);
        SetOrigin(exp, self.Origin);
        Delete(self);
    }

    internal static void StarOgreBombExplodethink(Ent self) { StarOgreBombExplode(self, self.Enemy); }

    internal static void StarOgreBombTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        if (toucher.Takedamage != 0)
        {
            self.Enemy = toucher;
            SetTouch(self, null);
            SetThink(self, StarOgreBombExplodethink);
            self.Nextthink = Time;
        }
    }

    internal static void StarOgreBombAttack(Ent actor, EntitySlot weaponentity)
    {
        MakeVectors(actor.VAngle);
        Vector3 org = WShotorg(actor, weaponentity);
        Ent missile = SpawnEntity();
        missile.Flags = FlProjectile;
        missile.Owner = actor;
        missile.Realowner = actor;
        SetMovetype(missile, MovetypeBounce);
        missile.Bouncefactor = 0.25f;
        missile.Bouncestop = 0.001f;
        missile.Solid = SolidBbox;
        missile.Projectiledeathtype = DeathType.Of(QuakeWeaponId.Star);
        missile.Clipgroup = actor.Clipgroup;
        missile.Classname = "bomb";
        missile.Dmg = 120;
        missile.Velocity = v_forward * 500 + v_up * 20;
        missile.Angles = Vector3.Zero;
        SetTouch(missile, StarOgreBombTouch);
        missile.Nextthink = Time + 1;
        SetThink(missile, StarOgreBombExplodethink);
        SetModel(missile, "progs/star_bomb.mdl");
        SetSize(missile, V(-14, -14, -14), V(14, 14, 14));
        SetOrigin(missile, org);
        Push(Lists.Projectiles, missile);
        CsqcProjectile(missile, true, QuakeProjectileId.StarBomb, true);
    }

    internal static void StarOgreBombAnim(Ent self)
    {
        Ent actor = self.Owner;
        EntitySlot weaponentity = self.WeaponentityFld;
        self.MFrame += 1;
        if (self.MFrame > 3)
        {
            StarOgreBombAttack(actor, weaponentity);
            self.MFrame = 0;
            WReady(self);
            return;
        }
        WepSetAnim(self, self.MFrame, StarOgreBombAnim);
    }

    internal static void StarOgreBomb(Ent actor, EntitySlot weaponentity)
    {
        if (IsPlayer(actor))
            PlayerShot1(actor);
        PlaySound(actor, ChWeaponSingle, "weapons/sword_swing.wav", 1, AttnNorm);
        actor[weaponentity].MFrame = 0;
        StarOgreBombAnim(actor[weaponentity]);
        WeaponPrepareattack(QuakeWeaponId.Star, actor, weaponentity, 0.7f);
    }

    internal static void StarFire(QuakeMonsterScript? self, Ent actor, EntitySlot weaponentity)
    {
        if (actor.StatKirbyState == KirbyFlying)
            actor.StatKirbyState = KirbyNormal;
        StarOgreBomb(actor, weaponentity);
    }
}
