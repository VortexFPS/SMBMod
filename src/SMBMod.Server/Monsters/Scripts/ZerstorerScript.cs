#nullable disable warnings
// Converted from common/monsters/monster/zerstorer.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class ZerstorerScript
{
    internal const int AnimZerRize = 0;
    internal const int AnimZerHover = 15;
    internal const int AnimZerWalk = 37;
    internal const int AnimZerRun = 66;
    internal const int AnimZerAtk = 74;
    internal const int AnimZerAtka = 92;
    internal const int AnimZerAtkb = 110;
    internal const int AnimZerPain = 126;
    internal const int AnimZerPaina = 134;
    internal const int AnimZerDie = 144;
    internal const int AnimZerDieb = 165;
    internal const int ZerAttackMissile = 0;
    internal const int ZerAttackVortex = 1;
    internal const int ZerAttackBullet = 2;
    internal const int ZerAttackNone = 3;

    internal static void ZerStand1(Ent self)
    {
        SetThink(self, ZerStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 22)
            self.Walkframe = 0;
        self.Frame = AnimZerHover + self.Walkframe;
        AiStand(self);
        if (self.Walkframe == 0 && Random() < 0.2f)
        {
            if (Random() > 0.5f)
                PlaySound(self, ChVoice, "zer/idle1.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "zer/idle2.wav", 1, AttnIdle);
        }
    }

    internal static void ZerWalk1(Ent self)
    {
        MonsterAnimate(self, AnimZerWalk, 29, ZerWalk1, ZerWalk1);
        float mspeed = 3;
        switch (self.Walkframe + 1)
        {
            case 1:
                if (Random() < 0.2f)
                {
                    if (Random() > 0.5f)
                        PlaySound(self, ChVoice, "zer/idle1.wav", 1, AttnIdle);
                    else
                        PlaySound(self, ChVoice, "zer/idle2.wav", 1, AttnIdle);
                }
                break;
            case 2:
                mspeed = 4;
                break;
            case 3:
                mspeed = 5;
                break;
            case 4:
                mspeed = 4;
                break;
            case 5:
                mspeed = 3;
                break;
            case 6:
                mspeed = 2;
                break;
            case 7:
                mspeed = 3;
                break;
            case 8:
                mspeed = 4;
                break;
            case 9:
                mspeed = 3;
                break;
            case 10:
                mspeed = 3;
                break;
            case 11:
                mspeed = 2;
                break;
            case 12:
                mspeed = 2;
                break;
            case 13:
                mspeed = 5;
                break;
            case 14:
                mspeed = 4;
                break;
            case 15:
                mspeed = 3;
                break;
            case 16:
                mspeed = 2;
                break;
            case 17:
                mspeed = 3;
                break;
            case 18:
                mspeed = 4;
                break;
            case 19:
                mspeed = 3;
                break;
            case 20:
                mspeed = 3;
                break;
            case 21:
                mspeed = 2;
                break;
            case 22:
                mspeed = 2;
                break;
            case 23:
                mspeed = 5;
                break;
            case 24:
                mspeed = 4;
                break;
            case 25:
                mspeed = 3;
                break;
            case 26:
                mspeed = 2;
                break;
            case 27:
                mspeed = 3;
                break;
            case 28:
                mspeed = 4;
                break;
            case 29:
                mspeed = 3;
                break;
        }
        AiWalk(self, mspeed);
    }

    internal static void ZerRun1(Ent self)
    {
        MonsterAnimate(self, AnimZerRun, 8, ZerRun1, ZerRun1);
        float mspeed = 20;
        switch (self.Walkframe + 1)
        {
            case 1:
                if (Random() < 0.2f)
                {
                    if (Random() > 0.5f)
                        PlaySound(self, ChVoice, "zer/idle1.wav", 1, AttnIdle);
                    else
                        PlaySound(self, ChVoice, "zer/fly.wav", 1, AttnIdle);
                }
                break;
            case 2:
                mspeed = 13;
                break;
            case 3:
                mspeed = 9;
                break;
            case 4:
                mspeed = 7;
                break;
            case 5:
                mspeed = 9;
                break;
            case 6:
                mspeed = 14;
                break;
            case 7:
                mspeed = 20;
                break;
            case 8:
                mspeed = 14;
                break;
        }
        AiRun(self, mspeed);
    }

    internal static void ZerAtk18(Ent self) { SetAnimofs(self, AnimZerAtk, 18, ZerRun1); AiFace(self); }
    internal static void ZerAtk17(Ent self) { SetAnimofs(self, AnimZerAtk, 17, ZerAtk18); AiFace(self); }
    internal static void ZerAtk16(Ent self) { SetAnimofs(self, AnimZerAtk, 16, ZerAtk17); AiCharge(self, 10); }
    internal static void ZerAtk15(Ent self) { SetAnimofs(self, AnimZerAtk, 15, ZerAtk16); AiFace(self); }
    internal static void ZerAtk14(Ent self) { SetAnimofs(self, AnimZerAtk, 14, ZerAtk15); AiFace(self); }
    internal static void ZerAtk13(Ent self) { SetAnimofs(self, AnimZerAtk, 13, ZerAtk14); AiCharge(self, 10); }
    internal static void ZerAtk12(Ent self) { SetAnimofs(self, AnimZerAtk, 12, ZerAtk13); AiFace(self); }
    internal static void ZerAtk11(Ent self) { SetAnimofs(self, AnimZerAtk, 11, ZerAtk12); AiFace(self); }
    internal static void ZerAtk10(Ent self) { SetAnimofs(self, AnimZerAtk, 10, ZerAtk11); AiCharge(self, 10); }
    internal static void ZerAtk9(Ent self) { SetAnimofs(self, AnimZerAtk, 9, ZerAtk10); AiFace(self); }
    internal static void ZerAtk8(Ent self) { SetAnimofs(self, AnimZerAtk, 8, ZerAtk9); AiFace(self); }
    internal static void ZerAtk7(Ent self) { SetAnimofs(self, AnimZerAtk, 7, ZerAtk8); AiFace(self); }
    internal static void ZerAtk6(Ent self) { SetAnimofs(self, AnimZerAtk, 6, ZerAtk7); AiCharge(self, 10); }
    internal static void ZerAtk5(Ent self) { SetAnimofs(self, AnimZerAtk, 5, ZerAtk6); AiFace(self); ZerMissile(self); }
    internal static void ZerAtk4(Ent self) { SetAnimofs(self, AnimZerAtk, 4, ZerAtk5); AiFace(self); }
    internal static void ZerAtk3(Ent self) { SetAnimofs(self, AnimZerAtk, 3, ZerAtk4); AiCharge(self, 10); }
    internal static void ZerAtk2(Ent self) { SetAnimofs(self, AnimZerAtk, 2, ZerAtk3); AiFace(self); }
    internal static void ZerAtk1(Ent self) { SetAnimofs(self, AnimZerAtk, 1, ZerAtk2); AiFace(self); }
    internal static void ZerAtkb16(Ent self) { SetAnimofs(self, AnimZerAtkb, 16, ZerRun1); AiCharge(self, 10); ZerVortexSpam(self); }
    internal static void ZerAtkb15(Ent self) { SetAnimofs(self, AnimZerAtkb, 15, ZerAtkb16); AiFace(self); }
    internal static void ZerAtkb14(Ent self) { SetAnimofs(self, AnimZerAtkb, 14, ZerAtkb15); AiFace(self); }
    internal static void ZerAtkb13(Ent self) { SetAnimofs(self, AnimZerAtkb, 13, ZerAtkb14); AiCharge(self, 10); }
    internal static void ZerAtkb12(Ent self) { SetAnimofs(self, AnimZerAtkb, 12, ZerAtkb13); AiFace(self); }
    internal static void ZerAtkb11(Ent self) { SetAnimofs(self, AnimZerAtkb, 11, ZerAtkb12); AiFace(self); }
    internal static void ZerAtkb10(Ent self) { SetAnimofs(self, AnimZerAtkb, 10, ZerAtkb11); AiCharge(self, 10); }
    internal static void ZerAtkb9(Ent self) { SetAnimofs(self, AnimZerAtkb, 9, ZerAtkb10); AiFace(self); }
    internal static void ZerAtkb8(Ent self) { SetAnimofs(self, AnimZerAtkb, 8, ZerAtkb9); AiFace(self); }
    internal static void ZerAtkb7(Ent self) { SetAnimofs(self, AnimZerAtkb, 7, ZerAtkb8); AiFace(self); }
    internal static void ZerAtkb6(Ent self) { SetAnimofs(self, AnimZerAtkb, 6, ZerAtkb7); AiCharge(self, 10); }
    internal static void ZerAtkb5(Ent self) { SetAnimofs(self, AnimZerAtkb, 5, ZerAtkb6); AiFace(self); }
    internal static void ZerAtkb4(Ent self) { SetAnimofs(self, AnimZerAtkb, 4, ZerAtkb5); AiFace(self); }

    internal static void ZerAtkb3(Ent self)
    {
        SetAnimofs(self, AnimZerAtkb, 3, ZerAtkb4);
        AiCharge(self, 10);
        PlaySound(self, ChVoice, "zer/charge.wav", 1, AttnNorm);
    }

    internal static void ZerAtkb2(Ent self) { SetAnimofs(self, AnimZerAtkb, 2, ZerAtkb3); AiFace(self); }
    internal static void ZerAtkb1(Ent self) { SetAnimofs(self, AnimZerAtkb, 1, ZerAtkb2); AiFace(self); }
    internal static void ZerAtkc18(Ent self) { SetAnimofs(self, AnimZerAtk, 18, ZerRun1); AiFace(self); }
    internal static void ZerAtkc17(Ent self) { SetAnimofs(self, AnimZerAtk, 17, ZerAtkc18); AiFace(self); ZerBullet(self); }
    internal static void ZerAtkc16(Ent self) { SetAnimofs(self, AnimZerAtk, 16, ZerAtkc17); AiCharge(self, 10); }
    internal static void ZerAtkc15(Ent self) { SetAnimofs(self, AnimZerAtk, 15, ZerAtkc16); AiFace(self); }
    internal static void ZerAtkc14(Ent self) { SetAnimofs(self, AnimZerAtk, 14, ZerAtkc15); AiFace(self); }
    internal static void ZerAtkc13(Ent self) { SetAnimofs(self, AnimZerAtk, 13, ZerAtkc14); AiCharge(self, 10); }
    internal static void ZerAtkc12(Ent self) { SetAnimofs(self, AnimZerAtk, 12, ZerAtkc13); AiFace(self); ZerBullet(self); }
    internal static void ZerAtkc11(Ent self) { SetAnimofs(self, AnimZerAtk, 11, ZerAtkc12); AiFace(self); }
    internal static void ZerAtkc10(Ent self) { SetAnimofs(self, AnimZerAtk, 10, ZerAtkc11); AiCharge(self, 10); }
    internal static void ZerAtkc9(Ent self) { SetAnimofs(self, AnimZerAtk, 9, ZerAtkc10); AiFace(self); }
    internal static void ZerAtkc8(Ent self) { SetAnimofs(self, AnimZerAtk, 8, ZerAtkc9); AiFace(self); ZerBullet(self); }
    internal static void ZerAtkc7(Ent self) { SetAnimofs(self, AnimZerAtk, 7, ZerAtkc8); AiFace(self); }
    internal static void ZerAtkc6(Ent self) { SetAnimofs(self, AnimZerAtk, 6, ZerAtkc7); AiCharge(self, 10); }
    internal static void ZerAtkc5(Ent self) { SetAnimofs(self, AnimZerAtk, 5, ZerAtkc6); AiFace(self); ZerBullet(self); }
    internal static void ZerAtkc4(Ent self) { SetAnimofs(self, AnimZerAtk, 4, ZerAtkc5); AiFace(self); }
    internal static void ZerAtkc3(Ent self) { SetAnimofs(self, AnimZerAtk, 3, ZerAtkc4); AiCharge(self, 10); }
    internal static void ZerAtkc2(Ent self) { SetAnimofs(self, AnimZerAtk, 2, ZerAtkc3); AiFace(self); }
    internal static void ZerAtkc1(Ent self) { SetAnimofs(self, AnimZerAtk, 1, ZerAtkc2); AiFace(self); }

    internal static void ZerPain1(Ent self)
    {
        MonsterAnimate(self, AnimZerPain, 8, ZerPain1, ZerRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                AiPain(self, 1);
                break;
            case 2:
                AiPainforward(self, 5);
                break;
            case 3:
                AiPain(self, 1);
                break;
            case 4:
                AiPain(self, 1);
                break;
            case 5:
                AiPain(self, 1);
                break;
            case 6:
                AiPainforward(self, 5);
                break;
            case 7:
                AiPain(self, 1);
                break;
            case 8:
                AiPain(self, 1);
                break;
        }
    }

    internal static void ZerPaina1(Ent self)
    {
        MonsterAnimate(self, AnimZerPaina, 10, ZerPaina1, ZerRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                AiPain(self, 1);
                break;
            case 2:
                AiPainforward(self, 5);
                break;
            case 3:
                AiPain(self, 1);
                break;
            case 4:
                AiPain(self, 1);
                break;
            case 5:
                AiPain(self, 1);
                break;
            case 6:
                AiPainforward(self, 5);
                break;
            case 7:
                AiPain(self, 1);
                break;
            case 8:
                AiPain(self, 1);
                break;
            case 9:
                AiPain(self, 1);
                break;
            case 10:
                AiPain(self, 1);
                break;
        }
    }

    internal static void ZerPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (deathtype != DeathType.Void)
            return;
        if (self.PainFinished > Time)
            return;
        self.PainFinished = Time + 1;
        PlaySound(self, ChVoice, "zer/pain1.wav", 1, AttnNorm);
        if (Random() < 0.5f)
            ZerPain1(self);
        else
            ZerPaina1(self);
    }

    internal static void ZerGib(Ent self, Ent inflictor)
    {
        PlaySound(self, ChanBody, "boss2/pop2.wav", 1, AttnNorm);
        Vector3 oldo = self.Origin;
        float posz = 32;
        while (posz <= 80)
        {
            float posx = 0;
            while (posx <= 45)
            {
                float posy = 0;
                while (posy <= 45)
                {
                    self.Origin = self.Origin with { X = oldo.X + (posx * self.Scale) };
                    self.Origin = self.Origin with { Y = oldo.Y + (posy * self.Scale) };
                    self.Origin = self.Origin with { Z = oldo.Z + (posz * self.Scale) };
                    float r = Random();
                    if (r < 0.3f)
                        ThrowGib(self, inflictor, "progs/gib1.mdl", -100);
                    else if (r < 0.6f)
                        ThrowGib(self, inflictor, "progs/gib2.mdl", -100);
                    else
                        ThrowGib(self, inflictor, "progs/gib3.mdl", -100);
                    posy += 15;
                }
                posx += 15;
            }
            posz += 20;
        }
        Delete(self);
    }

    internal static void ZerGibthink(Ent self) { ZerGib(self, self); }
    internal static void ZerDie1(Ent self) { MonsterAnimate(self, AnimZerDie, 21, ZerDie1, ZerGibthink); }
    internal static void ZerDieb1(Ent self) { MonsterAnimate(self, AnimZerDieb, 26, ZerDieb1, ZerGibthink); }

    internal static void ZerDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/h_zer.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        self.Solid = SolidNot;
        if (Random() > 0.5f)
        {
            PlaySound(self, ChVoice, "zer/death1.wav", 1, AttnNorm);
            ZerDie1(self);
        }
        else
        {
            PlaySound(self, ChVoice, "zer/death2.wav", 1, AttnNorm);
            ZerDieb1(self);
        }
    }

    internal static void ZerAttack(Ent self)
    {
        float bossPhase = 0;
        if (self.Health <= (self.MaxHealth * 0.5f))
            bossPhase = 1;
        RandomSelectionInit();
        RandomSelectionAdd(ZerAttackMissile, 1, 1);
        if (bossPhase == 0)
        {
            RandomSelectionAdd(ZerAttackNone, 1, 1);
            RandomSelectionAdd(ZerAttackBullet, 1, 1);
        }
        if (bossPhase >= 1)
            RandomSelectionAdd(ZerAttackVortex, 0.5f, 1);
        switch (RandomSelectionFloat)
        {
            case ZerAttackMissile:
                ZerAtk1(self);
                break;
            case ZerAttackVortex:
                ZerAtkb1(self);
                break;
            case ZerAttackBullet:
                ZerAtkc1(self);
                break;
            case ZerAttackNone:
                break;
        }
    }

    internal static void VortexFade(Ent self) { Particle(self.Origin, V(0, 0, 1) * (20 + Random() * 20), 150, 75); Delete(self); }

    internal static void VortexThink(Ent self)
    {
        self.Nextthink = Time + 0.1f;
        if (Time >= self.Cnt || !self.Owner || self.Owner.Health < 1)
        {
            VortexFade(self);
            return;
        }
        self.Frame += 1;
        if (self.Frame > 23)
            self.Frame = 0;
        if (Time < self.AttackFinished)
            return;
        self.AttackFinished = Time + 0.25f;
        foreach (Ent it in InRadius(self.Origin, self.Distance))
        {
            if (!(it.Classname != self.Classname && it != self.Owner && it.Owner != self.Owner && it.Takedamage != 0 && it.Health > 0))
                continue;
            if (!DamageValidTarget(it, self.Owner))
                continue;
            TDamage(it, self, self.Owner, 20, DeathType.Magic(DeathType.Zerstorer));
        }
    }

    internal static void ZerVortex(Ent self, Ent targ)
    {
        if (!targ || targ.Health < 1)
            return;
        Ent vortex = SpawnEntity("vortex");
        Vector3 targOrg = targ.Origin + V(0, 0, 8);
        vortex.Solid = SolidNot;
        vortex.Owner = self;
        vortex.Realowner = self;
        vortex.Takedamage = DamageNo;
        vortex.Distance = 100;
        SetModel(vortex, "progs/vortex.mdl");
        SetSize(vortex, V(-32, -32, -24), V(32, 32, 32));
        vortex.AttackFinished = Time + 1;
        SetOrigin(vortex, targOrg);
        SetThink(vortex, VortexThink);
        vortex.Nextthink = Time + 0.1f;
        vortex.Cnt = Time + 10;
        vortex.Frame = 0;
        Vector3 extrasize = V(1, 1, 1) * 400;
        if (MoveToRandomLocationWithinBounds(vortex, vortex.Absmin - extrasize, vortex.Absmax + extrasize, DpcontentsSolid | DpcontentsCorpse | DpcontentsPlayerclip, DpcontentsSlime | DpcontentsLava | DpcontentsSky | DpcontentsBody | DpcontentsDonotenter, Q3surfaceflagSky, 20, 64, 256, true))
        {
            vortex.Mangle = V(0, 1, 0) * vortex.Angles.Y;
            vortex.Angles = Vector3.Zero;
            DropToFloorQcDelayedInit(vortex);
            TeTeleport(vortex.Origin);
        }
    }

    internal static void ZerVortexSpam(Ent self)
    {
        if (!self.Enemy || self.Enemy.Health < 1)
            return;
        float shots = Floor(Random() * 4) + 1;
        for (int j = 0; j < shots; j += 1)
            ZerVortex(self, self.Enemy);
    }

    internal static void ZerBullet4(Ent self)
    {
        SetAnim(self, 3, Delete);
        self.Nextthink = Time + 5;
        if (Skill == 0)
            self.Velocity = self.Velocity * 3.5f;
        else
            self.Velocity = self.Velocity * 4.5f;
    }

    internal static void ZerBullet3(Ent self) { SetAnim(self, 3, ZerBullet4); self.Velocity = self.Velocity * 1.5f; }
    internal static void ZerBullet2(Ent self) { SetAnim(self, 2, ZerBullet3); self.Velocity = self.Velocity * 1.5f; }
    internal static void ZerBullet1(Ent self) { SetAnim(self, 1, ZerBullet2); self.Nextthink = Time + 0.2f; }

    internal static void ZerBullet(Ent self)
    {
        if (!self.Enemy)
            return;
        if (self.Health < 1)
            return;
        MakeVectors(self.Angles);
        Vector3 org = Vector3.Zero;
        if (Random() < 0.5f)
            org = self.Origin + AttackVector(V(0, 24, 60));
        else
            org = self.Origin + AttackVector(V(0, -24, 64));
        Vector3 dir = Normalize((self.Enemy.Origin + V(0, 0, -8)) - org);
        Vector3 avel = RandomVec() * 100;
        Ent newmis = LaunchSpike(self, org, dir);
        newmis.Poisonous = self.Poisonous;
        SetModel(newmis, "progs/proj_drole.mdl");
        newmis.Avelocity = avel;
        newmis.Dmg = 15;
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Noise = "drole/r_explode.wav";
        newmis.Nextthink = Time + 0.025f;
        SetThink(newmis, ZerBullet1);
        newmis.Velocity = dir * 80;
        SetTouch(newmis, MissileTouch);
        newmis.Projectiledeathtype = DeathType.Zerstorer;
    }

    internal static void ZerMissile(Ent self)
    {
        Vector3 dir = Normalize((self.Enemy.Origin + V(0, 0, 10)) - self.Origin);
        self.Effects |= EfMuzzleflash;
        PlaySound(self, ChWeaponSingle, "zer/attack.wav", 1, AttnNorm);
        Ent missile = SpawnEntity();
        missile.Flags = FlProjectile;
        missile.Classname = "vore_ball";
        missile.Owner = self;
        missile.Projectiledeathtype = DeathType.Magic(DeathType.Zerstorer);
        missile.Clipgroup = self.Clipgroup;
        missile.Solid = SolidBbox;
        missile.Movetype = MovetypeFlymissile;
        SetModel(missile, "progs/q1_zers_star.mdl");
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        missile.Origin = self.Origin + V(0, 0, 48);
        missile.Velocity = dir * 400;
        missile.Angles = VecToAngles(missile.Velocity);
        missile.Avelocity = Vector3.Zero;
        missile.Nextthink = Time + 0.1f;
        missile.Count = Time + 8;
        SetThink(missile, ZerHome);
        missile.Enemy = self.Enemy;
        SetTouch(missile, ZerMissileTouch);
        missile.Frame = 7;
        Push(Lists.Projectiles, missile);
    }

    internal static void ZerMissileExplode(Ent self)
    {
        TRadiusDamage(self, self.Owner, 40, self.Projectiledeathtype, World);
        PlaySound(self, ChWeaponSingle, "zer/bigboom.wav", 1, AttnNorm);
        SendEffect(QuakeEffectId.Explosion, self.Origin, Vector3.Zero, 1);
        self.Velocity = Vector3.Zero;
        SetTouch(self, null);
        SetModel(self, "progs/s_explod.spr");
        self.Solid = SolidNot;
        SetSize(self, Vector3.Zero, Vector3.Zero);
        SExplode1(self);
    }

    internal static void ZerHome(Ent self)
    {
        Vector3 vtemp = self.Enemy.Origin;
        if (self.Enemy.Health < 1 || (self.Enemy.Flags & FlNotarget) != 0 || Time > self.Count || self.Owner.Health < 1)
        {
            ZerMissileExplode(self);
            return;
        }
        self.Frame += 1;
        if (self.Frame > 11)
            self.Frame = 7;
        Vector3 dir = Normalize(vtemp - self.Origin);
        self.Angles = VecToAngles(dir);
        self.Velocity = dir * 100;
        self.Nextthink = Time + 0.1f;
        SetThink(self, ZerHome);
    }

    internal static void ZerMissileTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if ((toucher.Monsterdef is not null && (toucher.Monsterdef.Spawnflags & MonsterBit.Undead) != 0))
            TDamage(toucher, self, self, 110, self.Projectiledeathtype);
        ZerMissileExplode(self);
    }

    internal static void SpawnMonsterZer(Ent self) { MonsterStart(self, true, Monsters.Zerstorer); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 1500;
        actor.Gibhealth = -150;
        actor.ThStand = ZerStand1;
        actor.ThWalk = ZerWalk1;
        actor.ThRun = ZerRun1;
        actor.ThMissile = ZerAttack;
        actor.ThPain = ZerPain;
        actor.ThDie = ZerDie;
        actor.ResistCells = 0.5f;
        actor.ResistShells = actor.ResistCells;
        actor.ResistRockets = 0.75f;
        actor.ResistNails = actor.ResistRockets;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        if (Random() > 0.5f)
            PlaySound(actor, ChVoice, "zer/sight1.wav", 1, AttnNorm);
        else
            PlaySound(actor, ChVoice, "zer/sight2.wav", 1, AttnNorm);
        return true;
    }
}
