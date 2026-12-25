#nullable disable warnings
// Converted from common/monsters/monster/volkerh.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class VolkerhScript
{
    internal const int AnimVolkerhHover = 0;
    internal const int AnimVolkerhFly = 30;
    internal const int AnimVolkerhMagica = 50;
    internal const int AnimVolkerhMagicb = 79;
    internal const int AnimVolkerhMagicc = 99;
    internal const int AnimVolkerhDeath = 134;

    internal static Vector3 VolRotatePointYaw(Ent self, Vector3 point, float ang)
    {
        point *= self.Scale;
        Vector3 vec = V(0, 1, 0) * self.Angles.Y;
        MakeVectors(vec);
        vec = point;
        float posx = vec.X * v_forward.X - vec.Y * v_forward.Y;
        float posy = vec.X * v_forward.Y + vec.Y * v_forward.X;
        vec.X = posx;
        vec.Y = posy;
        return vec;
    }

    internal static void VolFace(Ent self)
    {
        if (self.Enemy.Health <= 0 || (Coop && Random() < 0.02f))
            self.Enemy = World;
        if (!self.Enemy)
        {
            RandomSelectionInit();
            if (self.Charmed)
            {
                foreach (Ent it in EntitiesWithFlags(static e => (int)e.Flags, FlMonster))
                {
                    if (it != self && self.Enemy != it && it.Health > 0 && (it.Flags & FlNotarget) == 0 && !it.Charmed)
                    {
                        TraceLine(CenterOrViewOfs(self), it.Origin, 1, self);
                        if (trace_fraction != 1)
                            continue;
                        RandomSelectionAdd(it, 1, 1);
                    }
                }
            }
            else
            {
                foreach (Ent it in Clients())
                {
                    if (!(IsPlayer(it) && it.Health > 0 && (it.Flags & FlNotarget) == 0))
                        continue;
                    RandomSelectionAdd(it, 1, 1);
                }
            }
            self.Enemy = RandomSelectionEnt;
        }
        AiFace(self);
    }

    internal static void VolkerhTaunt(Ent self)
    {
        if (self.VoltauntTimer > Time)
            return;
        float r = Random();
        if (r < 0.33f)
        {
            PlaySound(self, ChVoice, "volkerh/voltaunt1.wav", 1, AttnNorm);
            self.VoltauntTimer = Time + 12;
        }
        if (r >= 0.33f && r < 0.66f)
        {
            PlaySound(self, ChVoice, "volkerh/voltaunt2.wav", 1, AttnNorm);
            self.VoltauntTimer = Time + 8;
        }
        if (r >= 0.66f)
        {
            PlaySound(self, ChVoice, "volkerh/voltaunt3.wav", 1, AttnNorm);
            self.VoltauntTimer = Time + 8;
        }
    }

    internal static void VolkerhBloodFist(Ent self, Vector3 bloodpos, float bloodsz)
    {
        Vector3 vec = VolRotatePointYaw(self, bloodpos, self.Angles.Y);
        vec = self.Origin + vec;
        if (bloodsz > 0)
        {
            float posz = -1;
            while (posz <= 1)
            {
                float posx = -1;
                while (posx <= 1)
                {
                    float posy = -1;
                    while (posy <= 1)
                    {
                        Vector3 dir = Vector3.Zero;
                        dir.X = posx;
                        dir.Y = posy;
                        dir.Z = posz;
                        dir = Normalize(dir);
                        Particle(vec + dir * 8, dir * 32, 73, 100 * bloodsz);
                        posy += 1;
                    }
                    posx += 1;
                }
                posz += 1;
            }
        }
        else
            Particle(vec, V(0, 0, -32), 73, 100);
    }

    internal static void VolStand1(Ent self)
    {
        SetThink(self, VolStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 30)
            self.Walkframe = 0;
        self.Frame = AnimVolkerhHover + self.Walkframe;
        AiStand(self);
    }

    internal static void VolWalk20(Ent self) { SetAnimofs(self, AnimVolkerhFly, 20, VolWalk1); AiWalk(self, 3); }
    internal static void VolWalk19(Ent self) { SetAnimofs(self, AnimVolkerhFly, 19, VolWalk20); AiWalk(self, 3); }
    internal static void VolWalk18(Ent self) { SetAnimofs(self, AnimVolkerhFly, 18, VolWalk19); AiWalk(self, 3); }
    internal static void VolWalk17(Ent self) { SetAnimofs(self, AnimVolkerhFly, 17, VolWalk18); AiWalk(self, 3); }
    internal static void VolWalk16(Ent self) { SetAnimofs(self, AnimVolkerhFly, 16, VolWalk17); AiWalk(self, 3); }
    internal static void VolWalk15(Ent self) { SetAnimofs(self, AnimVolkerhFly, 15, VolWalk16); AiWalk(self, 3); }
    internal static void VolWalk14(Ent self) { SetAnimofs(self, AnimVolkerhFly, 14, VolWalk15); AiWalk(self, 3); }
    internal static void VolWalk13(Ent self) { SetAnimofs(self, AnimVolkerhFly, 13, VolWalk14); AiWalk(self, 3); }
    internal static void VolWalk12(Ent self) { SetAnimofs(self, AnimVolkerhFly, 12, VolWalk13); AiWalk(self, 3); }
    internal static void VolWalk11(Ent self) { SetAnimofs(self, AnimVolkerhFly, 11, VolWalk12); AiWalk(self, 3); }
    internal static void VolWalk10(Ent self) { SetAnimofs(self, AnimVolkerhFly, 10, VolWalk11); AiWalk(self, 3); }
    internal static void VolWalk9(Ent self) { SetAnimofs(self, AnimVolkerhFly, 9, VolWalk10); AiWalk(self, 3); }
    internal static void VolWalk8(Ent self) { SetAnimofs(self, AnimVolkerhFly, 8, VolWalk9); AiWalk(self, 3); }
    internal static void VolWalk7(Ent self) { SetAnimofs(self, AnimVolkerhFly, 7, VolWalk8); AiWalk(self, 3); }
    internal static void VolWalk6(Ent self) { SetAnimofs(self, AnimVolkerhFly, 6, VolWalk7); AiWalk(self, 3); }
    internal static void VolWalk5(Ent self) { SetAnimofs(self, AnimVolkerhFly, 5, VolWalk6); AiWalk(self, 3); }
    internal static void VolWalk4(Ent self) { SetAnimofs(self, AnimVolkerhFly, 4, VolWalk5); AiWalk(self, 3); }
    internal static void VolWalk3(Ent self) { SetAnimofs(self, AnimVolkerhFly, 3, VolWalk4); AiWalk(self, 3); }
    internal static void VolWalk2(Ent self) { SetAnimofs(self, AnimVolkerhFly, 2, VolWalk3); AiWalk(self, 3); }
    internal static void VolWalk1(Ent self) { SetAnimofs(self, AnimVolkerhFly, 1, VolWalk2); AiWalk(self, 3); }

    internal static void VolRun20(Ent self)
    {
        SetAnimofs(self, AnimVolkerhFly, 20, VolRun1);
        if (Time > self.VoltauntTimer)
            VolkerhTaunt(self);
        AiRun(self, 7);
    }

    internal static void VolRun19(Ent self) { SetAnimofs(self, AnimVolkerhFly, 19, VolRun20); AiRun(self, 7); }
    internal static void VolRun18(Ent self) { SetAnimofs(self, AnimVolkerhFly, 18, VolRun19); AiRun(self, 7); }
    internal static void VolRun17(Ent self) { SetAnimofs(self, AnimVolkerhFly, 17, VolRun18); AiRun(self, 7); }
    internal static void VolRun16(Ent self) { SetAnimofs(self, AnimVolkerhFly, 16, VolRun17); AiRun(self, 7); }
    internal static void VolRun15(Ent self) { SetAnimofs(self, AnimVolkerhFly, 15, VolRun16); AiRun(self, 7); }
    internal static void VolRun14(Ent self) { SetAnimofs(self, AnimVolkerhFly, 14, VolRun15); AiRun(self, 7); }
    internal static void VolRun13(Ent self) { SetAnimofs(self, AnimVolkerhFly, 13, VolRun14); AiRun(self, 7); }
    internal static void VolRun12(Ent self) { SetAnimofs(self, AnimVolkerhFly, 12, VolRun13); AiRun(self, 7); }
    internal static void VolRun11(Ent self) { SetAnimofs(self, AnimVolkerhFly, 11, VolRun12); AiRun(self, 7); }
    internal static void VolRun10(Ent self) { SetAnimofs(self, AnimVolkerhFly, 10, VolRun11); AiRun(self, 7); }
    internal static void VolRun9(Ent self) { SetAnimofs(self, AnimVolkerhFly, 9, VolRun10); AiRun(self, 7); }
    internal static void VolRun8(Ent self) { SetAnimofs(self, AnimVolkerhFly, 8, VolRun9); AiRun(self, 7); }
    internal static void VolRun7(Ent self) { SetAnimofs(self, AnimVolkerhFly, 7, VolRun8); AiRun(self, 7); }
    internal static void VolRun6(Ent self) { SetAnimofs(self, AnimVolkerhFly, 6, VolRun7); AiRun(self, 7); }
    internal static void VolRun5(Ent self) { SetAnimofs(self, AnimVolkerhFly, 5, VolRun6); AiRun(self, 7); }
    internal static void VolRun4(Ent self) { SetAnimofs(self, AnimVolkerhFly, 4, VolRun5); AiRun(self, 7); }
    internal static void VolRun3(Ent self) { SetAnimofs(self, AnimVolkerhFly, 3, VolRun4); AiRun(self, 7); }
    internal static void VolRun2(Ent self) { SetAnimofs(self, AnimVolkerhFly, 2, VolRun3); AiRun(self, 7); }
    internal static void VolRun1(Ent self) { SetAnimofs(self, AnimVolkerhFly, 1, VolRun2); AiRun(self, 7); }

    internal static void VolMisTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        if (toucher.Health != 0)
        {
            SpawnBlood(self.Origin, self.Velocity * 0.2f, 50, toucher);
            TDamage(toucher, self, self.Owner, 80, DeathType.Volkerh);
        }
        TRadiusDamage(self, self.Owner, 80, DeathType.Volkerh, toucher);
        PlaySound(self, ChWeaponSingle, "weapons/r_exp3.wav", 1, AttnNorm);
        TeExplosion(self.Origin);
        self.Velocity = Vector3.Zero;
        SetTouch(self, null);
        SetModel(self, "progs/s_explod.spr");
        self.Solid = SolidNot;
        SetSize(self, Vector3.Zero, Vector3.Zero);
        SExplode1(self);
    }

    internal static void VolMisFly(Ent self) { Particle(self.Origin, Vector3.Zero, 220, 100); self.Nextthink = Time + 0.1f; SetThink(self, VolMisFly); }

    internal static void VolkerhMissile(Ent self)
    {
        Vector3 org = VolRotatePointYaw(self, V(243, 4, 270), self.Angles.Y);
        org += self.Origin;
        Vector3 vec = Vector3.Zero;
        float t = 0f;
        if (Skill > 0)
        {
            t = VLen(self.Enemy.Origin - org) / 666;
            vec = self.Enemy.Velocity;
            vec.Z = 0;
            vec = self.Enemy.Origin + t * vec;
        }
        else
            vec = self.Enemy.Origin;
        vec = Normalize((vec + V(0, 0, 10)) - org);
        self.Effects |= EfMuzzleflash;
        Ent missile = SpawnEntity();
        missile.Owner = self;
        SetModel(missile, "progs/volball.mdl");
        missile.Scale = self.Scale;
        missile.Solid = SolidBbox;
        SetMovetype(missile, MovetypeFlymissile);
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        missile.Origin = org;
        missile.Velocity = vec * (666 * missile.Scale);
        missile.Avelocity = V(300, 300, 300);
        missile.Enemy = self.Enemy;
        SetTouch(missile, VolMisTouch);
        missile.Nextthink = Time + 0.1f;
        SetThink(missile, VolMisFly);
        PlaySound(self, ChWeaponSingle, "blob/death1.wav", 1, AttnNorm);
    }

    internal static void VolMagica29(Ent self) { SetAnimofs(self, AnimVolkerhMagica, 29, VolRun1); }
    internal static void VolMagica28(Ent self) { SetAnimofs(self, AnimVolkerhMagica, 28, VolMagica29); }
    internal static void VolMagica27(Ent self) { SetAnimofs(self, AnimVolkerhMagica, 27, VolMagica28); }
    internal static void VolMagica26(Ent self) { SetAnimofs(self, AnimVolkerhMagica, 26, VolMagica27); }
    internal static void VolMagica25(Ent self) { SetAnimofs(self, AnimVolkerhMagica, 25, VolMagica26); }
    internal static void VolMagica24(Ent self) { SetAnimofs(self, AnimVolkerhMagica, 24, VolMagica25); }
    internal static void VolMagica23(Ent self) { SetAnimofs(self, AnimVolkerhMagica, 23, VolMagica24); }
    internal static void VolMagica22(Ent self) { SetAnimofs(self, AnimVolkerhMagica, 22, VolMagica23); }
    internal static void VolMagica21(Ent self) { SetAnimofs(self, AnimVolkerhMagica, 21, VolMagica22); }

    internal static void VolMagica20(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagica, 20, VolMagica21);
        Vector3 vec = VolRotatePointYaw(self, V(243, 4, 270), self.Angles.Y);
        vec = self.Origin + vec;
        float posz = -1;
        while (posz <= 1)
        {
            float posx = -1;
            while (posx <= 1)
            {
                float posy = -1;
                while (posy <= 1)
                {
                    Vector3 dir = Vector3.Zero;
                    dir.X = posx;
                    dir.Y = posy;
                    dir.Z = posz;
                    dir = Normalize(dir);
                    Particle(vec + dir * 8, dir * 32, 220, 100);
                    posy += 1;
                }
                posx += 1;
            }
            posz += 1;
        }
        VolkerhMissile(self);
        VolFace(self);
    }

    internal static void VolMagica19(Ent self) { SetAnimofs(self, AnimVolkerhMagica, 19, VolMagica20); VolFace(self); }
    internal static void VolMagica18(Ent self) { SetAnimofs(self, AnimVolkerhMagica, 18, VolMagica19); VolFace(self); }
    internal static void VolMagica17(Ent self) { SetAnimofs(self, AnimVolkerhMagica, 17, VolMagica18); VolFace(self); }
    internal static void VolMagica16(Ent self) { SetAnimofs(self, AnimVolkerhMagica, 16, VolMagica17); VolFace(self); }

    internal static void VolMagica15(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagica, 15, VolMagica16);
        VolkerhBloodFist(self, V(-66, -178, 556), 1);
        VolFace(self);
    }

    internal static void VolMagica14(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagica, 14, VolMagica15);
        VolkerhBloodFist(self, V(-62, -170, 575), 0);
        VolFace(self);
    }

    internal static void VolMagica13(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagica, 13, VolMagica14);
        VolkerhBloodFist(self, V(-64, -163, 588), 0);
        VolFace(self);
    }

    internal static void VolMagica12(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagica, 12, VolMagica13);
        VolkerhBloodFist(self, V(-64, -161, 579), 0);
        VolFace(self);
    }

    internal static void VolMagica11(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagica, 11, VolMagica12);
        VolkerhBloodFist(self, V(-57, -177, 555), 0);
        VolFace(self);
    }

    internal static void VolMagica10(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagica, 10, VolMagica11);
        VolkerhBloodFist(self, V(-44, -179, 512), 0);
        VolFace(self);
    }

    internal static void VolMagica9(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagica, 9, VolMagica10);
        VolkerhBloodFist(self, V(-39, -188, 460), 0);
        VolFace(self);
    }

    internal static void VolMagica8(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagica, 8, VolMagica9);
        VolkerhBloodFist(self, V(-39, -187, 397), 0);
        VolFace(self);
    }

    internal static void VolMagica7(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagica, 7, VolMagica8);
        VolkerhBloodFist(self, V(-38, -186, 338), 0);
        VolFace(self);
    }

    internal static void VolMagica6(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagica, 6, VolMagica7);
        VolkerhBloodFist(self, V(-39, -182, 296), 0);
        VolFace(self);
    }

    internal static void VolMagica5(Ent self) { SetAnimofs(self, AnimVolkerhMagica, 5, VolMagica6); VolFace(self); }
    internal static void VolMagica4(Ent self) { SetAnimofs(self, AnimVolkerhMagica, 4, VolMagica5); VolFace(self); }
    internal static void VolMagica3(Ent self) { SetAnimofs(self, AnimVolkerhMagica, 3, VolMagica4); VolFace(self); }
    internal static void VolMagica2(Ent self) { SetAnimofs(self, AnimVolkerhMagica, 2, VolMagica3); VolFace(self); }

    internal static void VolMagica1(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagica, 1, VolMagica2);
        if (Time > self.VoltauntTimer)
        {
            PlaySound(self, ChVoice, "volkerh/volmag1.wav", 1, AttnNorm);
            self.VoltauntTimer = Time + 4;
        }
        VolFace(self);
    }

    internal static void VolkerhLightning(Ent self)
    {
        float cont = ModQ1bspSuperContentsFromNativeContents(PointContents(self.Origin));
        if (((int)cont & DpcontentsLiquidsmask) != 0)
        {
            TRadiusDamage(self, self, 35 * 10, DeathType.Discharge, World);
            return;
        }
        self.Effects |= EfMuzzleflash;
        VolFace(self);
        Vector3 org = VolRotatePointYaw(self, V(297, 0, 320), self.Angles.Y);
        org += self.Origin;
        Vector3 dir = Normalize((self.Enemy.Origin + V(0, 0, 16)) - org);
        TraceLine(org, org + dir * 1000, 1, self);
        SendCSQCLightningBeam(org, trace_endpos);
        LightningDamage(org, trace_endpos, self, 15, DeathType.Volkerh);
    }

    internal static void VolMagicb20(Ent self) { SetAnimofs(self, AnimVolkerhMagicb, 20, VolRun1); }
    internal static void VolMagicb19(Ent self) { SetAnimofs(self, AnimVolkerhMagicb, 19, VolMagicb20); }
    internal static void VolMagicb18(Ent self) { SetAnimofs(self, AnimVolkerhMagicb, 18, VolMagicb19); }
    internal static void VolMagicb17(Ent self) { SetAnimofs(self, AnimVolkerhMagicb, 17, VolMagicb18); }
    internal static void VolMagicb16(Ent self) { SetAnimofs(self, AnimVolkerhMagicb, 16, VolMagicb17); VolkerhLightning(self); }
    internal static void VolMagicb15(Ent self) { SetAnimofs(self, AnimVolkerhMagicb, 15, VolMagicb16); VolkerhLightning(self); }

    internal static void VolMagicb14(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagicb, 14, VolMagicb15);
        VolkerhLightning(self);
        PlaySound(self, ChWeaponSingle, "shambler/sboom.wav", 1, AttnNorm);
    }

    internal static void VolMagicb13(Ent self) { SetAnimofs(self, AnimVolkerhMagicb, 13, VolMagicb14); VolFace(self); }
    internal static void VolMagicb12(Ent self) { SetAnimofs(self, AnimVolkerhMagicb, 12, VolMagicb13); VolFace(self); }

    internal static void VolMagicb11(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagicb, 11, VolMagicb12);
        VolkerhBloodFist(self, V(140, 0, 371), 1);
        VolkerhBloodFist(self, V(151, 0, 394), 1);
        VolFace(self);
    }

    internal static void VolMagicb10(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagicb, 10, VolMagicb11);
        VolkerhBloodFist(self, V(114, -9, 365), 0);
        VolkerhBloodFist(self, V(114, 7, 368), 0);
        VolFace(self);
    }

    internal static void VolMagicb9(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagicb, 9, VolMagicb10);
        VolkerhBloodFist(self, V(104, -25, 360), 0);
        VolkerhBloodFist(self, V(103, 13, 352), 0);
        VolFace(self);
    }

    internal static void VolMagicb8(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagicb, 8, VolMagicb9);
        VolkerhBloodFist(self, V(79, -43, 345), 0);
        VolkerhBloodFist(self, V(82, 34, 346), 0);
        VolFace(self);
    }

    internal static void VolMagicb7(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagicb, 7, VolMagicb8);
        VolkerhBloodFist(self, V(43, -62, 319), 0);
        VolkerhBloodFist(self, V(44, 56, 333), 0);
        VolFace(self);
    }

    internal static void VolMagicb6(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagicb, 6, VolMagicb7);
        VolkerhBloodFist(self, V(0, -79, 321), 0);
        VolkerhBloodFist(self, V(13, 75, 333), 0);
        VolFace(self);
    }

    internal static void VolMagicb5(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagicb, 5, VolMagicb6);
        VolkerhBloodFist(self, V(-3, -99, 312), 0);
        VolkerhBloodFist(self, V(4, 96, 328), 0);
        VolFace(self);
    }

    internal static void VolMagicb4(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagicb, 4, VolMagicb5);
        VolkerhBloodFist(self, V(-3, -117, 296), 0);
        VolkerhBloodFist(self, V(4, 118, 311), 0);
        VolFace(self);
    }

    internal static void VolMagicb3(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagicb, 3, VolMagicb4);
        VolkerhBloodFist(self, V(-2, -100, 206), 0);
        VolkerhBloodFist(self, V(2, 106, 222), 0);
        VolFace(self);
    }

    internal static void VolMagicb2(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagicb, 2, VolMagicb3);
        VolkerhBloodFist(self, V(-4, -144, 246), 0);
        VolkerhBloodFist(self, V(4, 150, 281), 0);
        VolFace(self);
    }

    internal static void VolMagicb1(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagicb, 1, VolMagicb2);
        if (Time > self.VoltauntTimer)
        {
            PlaySound(self, ChVoice, "volkerh/volmag2.wav", 1, AttnNorm);
            self.VoltauntTimer = Time + 4;
        }
        VolkerhBloodFist(self, V(9, -150, 242), 0);
        VolkerhBloodFist(self, V(1, 168, 267), 0);
        VolFace(self);
    }

    internal static void VolSpireTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        Vector3 dir = V(0, 0, 1);
        if (toucher.Health != 0)
        {
            TDamage(toucher, self, self.Owner, 30, DeathType.Volkerh);
            toucher.Velocity += dir * 333;
            UnsetOnGround(toucher);
            Particle(toucher.Origin, toucher.Velocity, 73, 100);
        }
        SetTouch(self, null);
    }

    internal static void Volspire16(Ent self) { Delete(self); }
    internal static void Volspire15(Ent self) { SetAnim(self, 14, Volspire16); }
    internal static void Volspire14(Ent self) { SetAnim(self, 13, Volspire15); }
    internal static void Volspire13(Ent self) { SetAnim(self, 12, Volspire14); }
    internal static void Volspire12(Ent self) { SetAnim(self, 11, Volspire13); }
    internal static void Volspire11(Ent self) { SetAnim(self, 10, Volspire12); }
    internal static void Volspire10(Ent self) { SetAnim(self, 9, Volspire11); }
    internal static void Volspire9(Ent self) { SetAnim(self, 8, Volspire10); }
    internal static void Volspire8(Ent self) { SetAnim(self, 7, Volspire9); }
    internal static void Volspire7(Ent self) { SetAnim(self, 6, Volspire8); }
    internal static void Volspire6(Ent self) { SetAnim(self, 5, Volspire7); }
    internal static void Volspire5(Ent self) { SetAnim(self, 4, Volspire6); }
    internal static void Volspire4(Ent self) { SetAnim(self, 3, Volspire5); SetTouch(self, VolSpireTouch); }
    internal static void Volspire3(Ent self) { SetAnim(self, 2, Volspire4); }
    internal static void Volspire2(Ent self) { SetAnim(self, 1, Volspire3); }
    internal static void Volspire1(Ent self) { SetAnim(self, 0, Volspire2); }

    internal static void VolkerhBloodspire(Ent self)
    {
        Ent spire = SpawnEntity();
        SetMovetype(spire, MovetypeNone);
        spire.Solid = SolidTrigger;
        SetModel(spire, "progs/volspire.mdl");
        spire.Scale = self.Scale;
        spire.Owner = self;
        SetSize(spire, V(-32, -32, -32) * spire.Scale, V(32, 32, 256) * spire.Scale);
        SetOrigin(spire, self.Enemy.Origin);
        Particle(spire.Origin + V(0, 0, 24), Vector3.Zero, 73, 100);
        PlaySound(spire, ChWeaponSingle, "player/inlava.wav", 1, AttnNorm);
        spire.Nextthink = Time;
        SetThink(spire, Volspire1);
    }

    internal static void VolMagicc35(Ent self) { SetAnimofs(self, AnimVolkerhMagicc, 35, VolRun1); }
    internal static void VolMagicc34(Ent self) { SetAnimofs(self, AnimVolkerhMagicc, 34, VolMagicc35); }
    internal static void VolMagicc33(Ent self) { SetAnimofs(self, AnimVolkerhMagicc, 33, VolMagicc34); }
    internal static void VolMagicc32(Ent self) { SetAnimofs(self, AnimVolkerhMagicc, 32, VolMagicc33); }
    internal static void VolMagicc31(Ent self) { SetAnimofs(self, AnimVolkerhMagicc, 31, VolMagicc32); }
    internal static void VolMagicc30(Ent self) { SetAnimofs(self, AnimVolkerhMagicc, 30, VolMagicc31); }
    internal static void VolMagicc29(Ent self) { SetAnimofs(self, AnimVolkerhMagicc, 29, VolMagicc30); }
    internal static void VolMagicc28(Ent self) { SetAnimofs(self, AnimVolkerhMagicc, 28, VolMagicc29); }
    internal static void VolMagicc27(Ent self) { SetAnimofs(self, AnimVolkerhMagicc, 27, VolMagicc28); }
    internal static void VolMagicc26(Ent self) { SetAnimofs(self, AnimVolkerhMagicc, 26, VolMagicc27); }
    internal static void VolMagicc25(Ent self) { SetAnimofs(self, AnimVolkerhMagicc, 25, VolMagicc26); VolkerhBloodspire(self); }
    internal static void VolMagicc24(Ent self) { SetAnimofs(self, AnimVolkerhMagicc, 24, VolMagicc25); }
    internal static void VolMagicc23(Ent self) { SetAnimofs(self, AnimVolkerhMagicc, 23, VolMagicc24); VolkerhBloodspire(self); }
    internal static void VolMagicc22(Ent self) { SetAnimofs(self, AnimVolkerhMagicc, 22, VolMagicc23); }
    internal static void VolMagicc21(Ent self) { SetAnimofs(self, AnimVolkerhMagicc, 21, VolMagicc22); VolkerhBloodspire(self); }
    internal static void VolMagicc20(Ent self) { SetAnimofs(self, AnimVolkerhMagicc, 20, VolMagicc21); }
    internal static void VolMagicc19(Ent self) { SetAnimofs(self, AnimVolkerhMagicc, 19, VolMagicc20); VolkerhBloodspire(self); }

    internal static void VolMagicc18(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagicc, 18, VolMagicc19);
        VolkerhBloodFist(self, V(48, -283, 465), 0.5f);
        VolkerhBloodFist(self, V(48, 277, 472), 0.5f);
    }

    internal static void VolMagicc17(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagicc, 17, VolMagicc18);
        VolkerhBloodFist(self, V(130, -139, 410), 0);
        VolkerhBloodFist(self, V(126, 137, 407), 0);
    }

    internal static void VolMagicc16(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagicc, 16, VolMagicc17);
        VolkerhBloodFist(self, V(178, -44, 346), 0);
        VolkerhBloodFist(self, V(174, 48, 335), 0);
    }

    internal static void VolMagicc15(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagicc, 15, VolMagicc16);
        VolkerhBloodFist(self, V(166, -39, 285), 0);
        VolkerhBloodFist(self, V(172, 38, 280), 0);
    }

    internal static void VolMagicc14(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagicc, 14, VolMagicc15);
        VolkerhBloodFist(self, V(164, -35, 226), 0);
        VolkerhBloodFist(self, V(168, 27, 220), 0);
    }

    internal static void VolMagicc13(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagicc, 13, VolMagicc14);
        VolkerhBloodFist(self, V(148, -38, 178), 0);
        VolkerhBloodFist(self, V(151, 29, 174), 0);
    }

    internal static void VolMagicc12(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagicc, 12, VolMagicc13);
        VolkerhBloodFist(self, V(125, -42, 143), 0);
        VolkerhBloodFist(self, V(133, 34, 143), 0);
    }

    internal static void VolMagicc11(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagicc, 11, VolMagicc12);
        VolkerhBloodFist(self, V(96, -44, 126), 0);
        VolkerhBloodFist(self, V(101, 42, 126), 0);
    }

    internal static void VolMagicc10(Ent self) { SetAnimofs(self, AnimVolkerhMagicc, 10, VolMagicc11); }
    internal static void VolMagicc9(Ent self) { SetAnimofs(self, AnimVolkerhMagicc, 9, VolMagicc10); }
    internal static void VolMagicc8(Ent self) { SetAnimofs(self, AnimVolkerhMagicc, 8, VolMagicc9); }
    internal static void VolMagicc7(Ent self) { SetAnimofs(self, AnimVolkerhMagicc, 7, VolMagicc8); }
    internal static void VolMagicc6(Ent self) { SetAnimofs(self, AnimVolkerhMagicc, 6, VolMagicc7); }
    internal static void VolMagicc5(Ent self) { SetAnimofs(self, AnimVolkerhMagicc, 5, VolMagicc6); }
    internal static void VolMagicc4(Ent self) { SetAnimofs(self, AnimVolkerhMagicc, 4, VolMagicc5); }
    internal static void VolMagicc3(Ent self) { SetAnimofs(self, AnimVolkerhMagicc, 3, VolMagicc4); }
    internal static void VolMagicc2(Ent self) { SetAnimofs(self, AnimVolkerhMagicc, 2, VolMagicc3); }

    internal static void VolMagicc1(Ent self)
    {
        SetAnimofs(self, AnimVolkerhMagicc, 1, VolMagicc2);
        if (Time > self.VoltauntTimer)
        {
            PlaySound(self, ChVoice, "volkerh/volmag3.wav", 1, AttnNorm);
            self.VoltauntTimer = Time + 5.5f;
        }
    }

    internal static void VolkerhAttack(Ent self)
    {
        float r = Random();
        if (r < 0.33f)
            VolMagicc1(self);
        else if (r < 0.66f)
            VolMagicb1(self);
        else
            VolMagica1(self);
    }

    internal static void VolPain(Ent self, Ent attacker, float damage, string deathtype) { }

    internal static void VolGib(Ent self, Ent inflictor)
    {
        PlaySound(self, ChanBody, "boss2/pop2.wav", 1, AttnNorm);
        Broadcast("volkerh_gibsplash", self.Origin, self.Scale, CompressShortVector(Normalize(self.Origin - inflictor.Origin)), CompressShortVector(inflictor.Velocity));
    }

    internal static void VolGibthink(Ent self) { VolGib(self, self); Delete(self); }
    internal static void VolDeath26(Ent self) { SetAnimofs(self, AnimVolkerhDeath, 26, VolGibthink); }
    internal static void VolDeath25(Ent self) { SetAnimofs(self, AnimVolkerhDeath, 25, VolDeath26); }
    internal static void VolDeath24(Ent self) { SetAnimofs(self, AnimVolkerhDeath, 24, VolDeath25); }
    internal static void VolDeath23(Ent self) { SetAnimofs(self, AnimVolkerhDeath, 23, VolDeath24); }

    internal static void VolDeath22(Ent self)
    {
        SetAnimofs(self, AnimVolkerhDeath, 22, VolDeath23);
        VolkerhBloodFist(self, V(143, 0, 373), 1);
        VolkerhBloodFist(self, V(87, 0, 299), 1);
    }

    internal static void VolDeath21(Ent self) { SetAnimofs(self, AnimVolkerhDeath, 21, VolDeath22); }
    internal static void VolDeath20(Ent self) { SetAnimofs(self, AnimVolkerhDeath, 20, VolDeath21); }
    internal static void VolDeath19(Ent self) { SetAnimofs(self, AnimVolkerhDeath, 19, VolDeath20); }
    internal static void VolDeath18(Ent self) { SetAnimofs(self, AnimVolkerhDeath, 18, VolDeath19); }
    internal static void VolDeath17(Ent self) { SetAnimofs(self, AnimVolkerhDeath, 17, VolDeath18); }
    internal static void VolDeath16(Ent self) { SetAnimofs(self, AnimVolkerhDeath, 16, VolDeath17); }
    internal static void VolDeath15(Ent self) { SetAnimofs(self, AnimVolkerhDeath, 15, VolDeath16); }
    internal static void VolDeath14(Ent self) { SetAnimofs(self, AnimVolkerhDeath, 14, VolDeath15); }
    internal static void VolDeath13(Ent self) { SetAnimofs(self, AnimVolkerhDeath, 13, VolDeath14); }
    internal static void VolDeath12(Ent self) { SetAnimofs(self, AnimVolkerhDeath, 12, VolDeath13); }
    internal static void VolDeath11(Ent self) { SetAnimofs(self, AnimVolkerhDeath, 11, VolDeath12); }
    internal static void VolDeath10(Ent self) { SetAnimofs(self, AnimVolkerhDeath, 10, VolDeath11); }
    internal static void VolDeath9(Ent self) { SetAnimofs(self, AnimVolkerhDeath, 9, VolDeath10); }
    internal static void VolDeath8(Ent self) { SetAnimofs(self, AnimVolkerhDeath, 8, VolDeath9); }
    internal static void VolDeath7(Ent self) { SetAnimofs(self, AnimVolkerhDeath, 7, VolDeath8); }
    internal static void VolDeath6(Ent self) { SetAnimofs(self, AnimVolkerhDeath, 6, VolDeath7); }
    internal static void VolDeath5(Ent self) { SetAnimofs(self, AnimVolkerhDeath, 5, VolDeath6); }
    internal static void VolDeath4(Ent self) { SetAnimofs(self, AnimVolkerhDeath, 4, VolDeath5); }
    internal static void VolDeath3(Ent self) { SetAnimofs(self, AnimVolkerhDeath, 3, VolDeath4); }
    internal static void VolDeath2(Ent self) { SetAnimofs(self, AnimVolkerhDeath, 2, VolDeath3); }

    internal static void VolDeath1(Ent self)
    {
        SetAnimofs(self, AnimVolkerhDeath, 1, VolDeath2);
        PlaySound(self, ChVoice, "volkerh/voldie.wav", 1, AttnNorm);
        self.Solid = SolidNot;
    }

    internal static void VolDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                VolGib(self, inflictor);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        VolDeath1(self);
    }

    internal static void VolWake(Ent self, Ent actor, Ent trigger)
    {
        PlaySound(self, ChVoice, "volkerh/volwake.wav", 1, AttnNorm);
        self.VoltauntTimer = Time + 12;
        self.Enemy = actor;
    }

    internal static void SpawnMonsterVolkerh(Ent self) { MonsterStart(self, true, Monsters.Volkerh); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 3000;
        actor.Gibhealth = -150;
        if (GameType == GametypeHorde || GameType == GametypeTd || actor.Charmed)
            actor.Scale = 0.2f;
        else
            actor.Scale = 0.75f;
        actor.ThStand = VolStand1;
        actor.ThWalk = VolWalk1;
        actor.ThRun = VolRun1;
        actor.ThDie = VolDie;
        actor.ThMissile = VolkerhAttack;
        actor.ThPain = VolPain;
        actor.Use = VolWake;
        SetSize(actor, self.Mins * actor.Scale, self.Maxs * actor.Scale);
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "volkerh/volwake.wav", 1, AttnNorm);
        return true;
    }
}
