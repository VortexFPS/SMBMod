#nullable disable warnings
// Converted from common/monsters/monster/ithagnal.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class IthagnalScript
{
    internal const int AnimIthagnalStand = 0;
    internal const int AnimIthagnalWalk = 30;
    internal const int AnimIthagnalWallwalk = 38;
    internal const int AnimIthagnalCeilwalk = 46;
    internal const int AnimIthagnalCeilstand = 54;
    internal const int AnimIthagnalVoreball = 84;
    internal const int AnimIthagnalVomit = 108;
    internal const int AnimIthagnalTeletouch = 129;
    internal const int AnimIthagnalTelethrow = 139;
    internal const int AnimIthagnalDeath = 149;
    internal const float AttnIthagnal = 0.2f;

    internal static Vector3 QccRotatePointYaw(Vector3 point, float ang)
    {
        Vector3 vec = V(0, 1, 0) * ang;
        MakeVectors(vec);
        vec = point;
        float dx = vec.X * v_forward.X - vec.Y * v_forward.Y;
        float dy = vec.X * v_forward.Y + vec.Y * v_forward.X;
        vec.X = dx;
        vec.Y = dy;
        return vec;
    }

    internal static void IthagnalTaunt(Ent self)
    {
        if (self.QccTauntTimer > Time)
            return;
        float r = Random();
        if (r < 0.33f)
        {
            PlaySound(self, ChVoice, "ithagnal/ithtaunt1.wav", 1, AttnIthagnal);
            self.QccTauntTimer = Time + 11;
        }
        if (r >= 0.33f && r < 0.66f)
        {
            PlaySound(self, ChVoice, "ithagnal/ithtaunt2.wav", 1, AttnIthagnal);
            self.QccTauntTimer = Time + 9;
        }
        if (r >= 0.66f)
        {
            PlaySound(self, ChVoice, "ithagnal/ithtaunt3.wav", 1, AttnIthagnal);
            self.QccTauntTimer = Time + 10;
        }
    }

    internal static void IthagnalStep(Ent self) { PlaySound(self, ChVoice, "hknight/hit.wav", 0.7f, AttnIthagnal); }

    internal static void IthagnalMagicHand(Ent self, Vector3 pos, float sz)
    {
        float dx = 0f;
        float dy = 0f;
        float dz = 0f;
        pos *= self.Scale;
        Vector3 vec = QccRotatePointYaw(pos, self.Angles.Y);
        vec = self.Origin + vec;
        if (sz > 0)
        {
            dz = -1;
            while (dz <= 1)
            {
                dx = -1;
                while (dx <= 1)
                {
                    dy = -1;
                    while (dy <= 1)
                    {
                        Vector3 dir = Vector3.Zero;
                        dir.X = dx;
                        dir.Y = dy;
                        dir.Z = dz;
                        dir = Normalize(dir);
                        Particle(vec + dir * 8, dir * 32, 155, 100 * sz);
                        dy += 1;
                    }
                    dx += 1;
                }
                dz += 1;
            }
        }
        else
            Particle(vec, V(0, 0, -32), 148, 100);
    }

    internal static void IthStandLoop(Ent self)
    {
        self.Nextthink = Time + FramePeriod;
        SetThink(self, IthStandLoop);
        self.Frame = self.Walkframe;
        if (self.Walkframe < AnimIthagnalStand + 29)
            self.Walkframe += 1;
        else
        {
            self.Walkframe = AnimIthagnalStand;
            if (Random() < 0.2f)
                PlaySound(self, ChVoice, "ithagnal/ithidle.wav", 1, AttnIthagnal);
        }
        AiStand(self);
    }

    internal static void IthStand(Ent self) { self.Walkframe = AnimIthagnalStand; IthStandLoop(self); }

    internal static void IthWalkLoop(Ent self)
    {
        self.Nextthink = Time + FramePeriod;
        SetThink(self, IthWalkLoop);
        self.Frame = self.Walkframe;
        if (self.Walkframe < AnimIthagnalWalk + 7)
        {
            self.Walkframe += 1;
            if (Mod(self.Walkframe, 2) != 0)
                IthagnalStep(self);
        }
        else
        {
            self.Walkframe = AnimIthagnalWalk;
            if (Random() < 0.2f)
                PlaySound(self, ChVoice, "ithagnal/ithidle.wav", 1, AttnIthagnal);
        }
        AiWalk(self, 8);
    }

    internal static void IthWalk(Ent self) { self.Walkframe = AnimIthagnalWalk; IthWalkLoop(self); }

    internal static void IthRunLoop(Ent self)
    {
        self.Nextthink = Time + FramePeriod;
        SetThink(self, IthRunLoop);
        self.Frame = self.Walkframe;
        if (self.Walkframe < AnimIthagnalWalk + 7)
        {
            self.Walkframe += 1;
            if (Mod(self.Walkframe, 2) != 0)
                IthagnalStep(self);
        }
        else
            self.Walkframe = AnimIthagnalWalk;
        AiRun(self, 20);
    }

    internal static void IthRun(Ent self) { self.Walkframe = AnimIthagnalWalk; IthRunLoop(self); }

    internal static void IthWake(Ent self, Ent actor, Ent trigger)
    {
        PlaySound(self, ChVoice, "ithagnal/ithwake.wav", 1, AttnIthagnal);
        self.QccTauntTimer = Time + 10;
    }

    internal static void IthMissile(Ent self, Vector3 pos)
    {
        pos *= self.Scale;
        Vector3 org = QccRotatePointYaw(pos, self.Angles.Y);
        org = self.Origin + org;
        Vector3 dir = Normalize((self.Enemy.Origin + V(0, 0, 10)) - org);
        self.Effects |= EfMuzzleflash;
        PlaySound(self, ChWeaponSingle, "shalrath/attack2.wav", 1, AttnIthagnal);
        Ent missile = SpawnEntity();
        missile.Flags = FlProjectile;
        missile.Classname = "vore_ball";
        missile.Owner = self;
        missile.Clipgroup = self.Clipgroup;
        missile.Projectiledeathtype = DeathType.Ithagnal;
        missile.Solid = SolidBbox;
        SetMovetype(missile, MovetypeFlymissile);
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, org);
        missile.Velocity = dir * 200;
        missile.Count = Time + 7;
        missile.Avelocity = V(300, 300, 300);
        missile.Nextthink = Time;
        SetThink(missile, VoreScript.ShalHome);
        missile.Enemy = self.Enemy;
        SetTouch(missile, VoreScript.ShalMissileTouch);
        Push(Lists.Projectiles, missile);
        CsqcProjectile(missile, false, QuakeProjectileId.VoreSpike, true);
    }

    internal static void IthVoreball24(Ent self)
    {
        SetAnimofs(self, AnimIthagnalVoreball, 24, IthRun);
        self.AttackFinished = Time + 1.5f;
        IthagnalTaunt(self);
    }

    internal static void IthVoreball23(Ent self) { SetAnimofs(self, AnimIthagnalVoreball, 23, IthVoreball24); }
    internal static void IthVoreball22(Ent self) { SetAnimofs(self, AnimIthagnalVoreball, 22, IthVoreball23); }
    internal static void IthVoreball21(Ent self) { SetAnimofs(self, AnimIthagnalVoreball, 21, IthVoreball22); }
    internal static void IthVoreball20(Ent self) { SetAnimofs(self, AnimIthagnalVoreball, 20, IthVoreball21); }
    internal static void IthVoreball19(Ent self) { SetAnimofs(self, AnimIthagnalVoreball, 19, IthVoreball20); }
    internal static void IthVoreball18(Ent self) { SetAnimofs(self, AnimIthagnalVoreball, 18, IthVoreball19); }
    internal static void IthVoreball17(Ent self) { SetAnimofs(self, AnimIthagnalVoreball, 17, IthVoreball18); }

    internal static void IthVoreball16(Ent self)
    {
        SetAnimofs(self, AnimIthagnalVoreball, 16, IthVoreball17);
        IthagnalMagicHand(self, V(357, 47, 195), 0);
    }

    internal static void IthVoreballAtk1c(Ent self)
    {
        SetAnimofs(self, AnimIthagnalVoreball, 15, IthVoreball16);
        IthagnalMagicHand(self, V(330, 37, 208), 0);
        IthMissile(self, V(330, 37, 208));
    }

    internal static void IthVoreballAtk1b(Ent self)
    {
        SetAnimofs(self, AnimIthagnalVoreball, 14, IthVoreballAtk1c);
        IthagnalMagicHand(self, V(241, -145, 451), 0);
        IthMissile(self, V(241, -145, 451));
    }

    internal static void IthVoreballAtk1a(Ent self)
    {
        SetAnimofs(self, AnimIthagnalVoreball, 13, IthVoreballAtk1b);
        IthagnalMagicHand(self, V(-63, -76, 741), 0);
        IthMissile(self, V(-63, -76, 741));
    }

    internal static void IthVoreball12(Ent self)
    {
        SetAnimofs(self, AnimIthagnalVoreball, 12, IthVoreballAtk1a);
        IthagnalMagicHand(self, V(-56, -76, 742), 0);
        AiFace(self);
    }

    internal static void IthVoreball11(Ent self)
    {
        SetAnimofs(self, AnimIthagnalVoreball, 11, IthVoreball12);
        IthagnalMagicHand(self, V(-42, -76, 742), 0);
        AiFace(self);
    }

    internal static void IthVoreball10(Ent self)
    {
        SetAnimofs(self, AnimIthagnalVoreball, 10, IthVoreball11);
        IthagnalMagicHand(self, V(-37, -83, 745), 0);
        AiFace(self);
    }

    internal static void IthVoreball9(Ent self)
    {
        SetAnimofs(self, AnimIthagnalVoreball, 9, IthVoreball10);
        IthagnalMagicHand(self, V(-18, -83, 726), 0);
        AiFace(self);
    }

    internal static void IthVoreball8(Ent self)
    {
        SetAnimofs(self, AnimIthagnalVoreball, 8, IthVoreball9);
        IthagnalMagicHand(self, V(-6, -93, 703), 0);
        AiFace(self);
    }

    internal static void IthVoreball7(Ent self)
    {
        SetAnimofs(self, AnimIthagnalVoreball, 7, IthVoreball8);
        IthagnalMagicHand(self, V(0, -98, 663), 0);
        AiFace(self);
    }

    internal static void IthVoreball6(Ent self)
    {
        SetAnimofs(self, AnimIthagnalVoreball, 6, IthVoreball7);
        IthagnalMagicHand(self, V(20, -101, 634), 0);
        AiFace(self);
    }

    internal static void IthVoreball5(Ent self)
    {
        SetAnimofs(self, AnimIthagnalVoreball, 5, IthVoreball6);
        IthagnalMagicHand(self, V(58, -123, 597), 0);
        AiFace(self);
    }

    internal static void IthVoreball4(Ent self)
    {
        SetAnimofs(self, AnimIthagnalVoreball, 4, IthVoreball5);
        IthagnalMagicHand(self, V(94, -139, 524), 0);
        AiFace(self);
    }

    internal static void IthVoreball3(Ent self)
    {
        SetAnimofs(self, AnimIthagnalVoreball, 3, IthVoreball4);
        IthagnalMagicHand(self, V(125, -150, 452), 0);
        AiFace(self);
    }

    internal static void IthVoreball2(Ent self)
    {
        SetAnimofs(self, AnimIthagnalVoreball, 2, IthVoreball3);
        IthagnalMagicHand(self, V(154, -150, 376), 0);
        AiFace(self);
    }

    internal static void IthVoreball1(Ent self)
    {
        SetAnimofs(self, AnimIthagnalVoreball, 1, IthVoreball2);
        IthagnalMagicHand(self, V(170, 143, 304), 0);
        AiFace(self);
        if (Random() < 0.5f)
            PlaySound(self, ChWeaponSingle, "ithagnal/ithball1.wav", 1, AttnIthagnal);
        else
            PlaySound(self, ChWeaponSingle, "ithagnal/ithball2.wav", 1, AttnIthagnal);
    }

    internal static void IthVomitAnim2(Ent self)
    {
        self.Nextthink = Time + FramePeriod;
        SetThink(self, IthVomitAnim2);
        self.Walkframe += 1;
        if (self.Walkframe < 30)
        {
            self.Frame = self.Walkframe;
            float ofs = (30 - self.Frame) / 30;
            SetSize(self, V(-80, -80, 0) * ofs, V(80, 80, 4) * ofs);
            SetOrigin(self, self.Origin);
        }
        else
            Delete(self);
    }

    internal static void IthVomitAnim1(Ent self)
    {
        self.Nextthink = Time + FramePeriod;
        SetThink(self, IthVomitAnim1);
        self.Walkframe -= 1;
        if (self.Walkframe < 0)
        {
            SetThink(self, IthVomitAnim2);
            self.Nextthink = Time + 15;
        }
        else
        {
            self.Frame = self.Walkframe;
            float ofs = (30 - self.Frame) / 30;
            SetSize(self, V(-80, -80, 0) * ofs, V(80, 80, 4) * ofs);
            SetOrigin(self, self.Origin);
        }
    }

    internal static void IthAcidPoolTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner || toucher.Solid == SolidTrigger || toucher.Health < 1 || toucher.Takedamage == DamageNo || !DamageValidTarget(toucher, self.Owner))
            return;
        if (toucher.MChampion == "Sorlag")
            return;
        if (!DamageValidTarget(toucher, self.Owner))
            return;
        float poisontime = 7;
        float curtime = StatusTime(QuakeStatusEffectId.Poisoned, toucher);
        if ((Time + poisontime) > curtime)
            StatusApply(QuakeStatusEffectId.Poisoned, toucher, Time + poisontime, 0);
    }

    internal static void IthVomitTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (PointContents(self.Origin) < ContentWater)
        {
            Delete(self);
            return;
        }
        Particle(self.Origin, Vector3.Zero, 57, 50);
        PlaySound(self, ChWeaponSingle, "blob/land1.wav", 1, AttnNorm);
        if (toucher.Takedamage != 0)
        {
            TDamage(toucher, self, self.Owner, 100 * self.Owner.Scale, self.Projectiledeathtype);
            return;
        }
        Vector3 vec = self.Origin - Normalize(self.Velocity);
        TraceLine(vec, vec + Normalize(self.Velocity) * 16, 0, self);
        if (trace_fraction < 1)
        {
            SetMovetype(self, MovetypeNone);
            self.Solid = SolidTrigger;
            SetModel(self, "progs/ithvomit2.mdl");
            SetSize(self, V(-80, -80, 0), V(80, 80, 4));
            SetOrigin(self, trace_endpos);
            vec = trace_plane_normal;
            self.Angles = VecToAngles(vec);
            self.Angles = self.Angles with { X = self.Angles.X - 90 };
            SetTouch(self, IthAcidPoolTouch);
            self.Frame = 20;
            self.Nextthink = Time + 0.1f;
            SetThink(self, IthVomitAnim1);
        }
    }

    internal static void IthAcidSpitAnim(Ent self)
    {
        self.Nextthink = Time + FramePeriod;
        SetThink(self, IthAcidSpitAnim);
        Particle(self.Origin, Vector3.Zero, 57, 10);
        self.Walkframe += 1;
        if (self.Walkframe < 5)
            self.Walkframe = 0;
        self.Frame = self.Walkframe;
        if (self.Velocity == Vector3.Zero)
            Delete(self);
    }

    internal static void IthVomit(Ent self, Vector3 pos)
    {
        pos *= self.Scale;
        Vector3 org = QccRotatePointYaw(pos, self.Angles.Y);
        org = org + self.Origin;
        FixedMakeVectors(self.Angles);
        Ent vomit = SpawnEntity();
        vomit.Flags = FlProjectile;
        vomit.Classname = "acidspit";
        SetModel(vomit, "progs/ithvomit.mdl");
        vomit.Owner = self;
        SetMovetype(vomit, MovetypeToss);
        vomit.Clipgroup = self.Clipgroup;
        vomit.Projectiledeathtype = DeathType.Ithagnal;
        vomit.Solid = SolidBbox;
        vomit.Poisonous = true;
        SetTouch(vomit, IthVomitTouch);
        vomit.Velocity = Normalize(self.Enemy.Origin - org);
        vomit.Velocity *= 200;
        vomit.Velocity = vomit.Velocity with { X = vomit.Velocity.X + Crandom() * 200 };
        vomit.Velocity = vomit.Velocity with { Y = vomit.Velocity.Y + Crandom() * 200 };
        vomit.Velocity = vomit.Velocity with { Z = -200 };
        vomit.Avelocity = V(300, 300, 300);
        vomit.Angles = VecToAngles(vomit.Velocity);
        SetSize(vomit, Vector3.Zero, Vector3.Zero);
        SetOrigin(vomit, org);
        SetThink(vomit, IthAcidSpitAnim);
        vomit.Nextthink = Time + 0.1f;
        Push(Lists.Projectiles, vomit);
    }

    internal static void IthVomit20(Ent self) { SetAnimofs(self, AnimIthagnalVomit, 20, IthRun); self.AttackFinished = Time + 1.5f; IthagnalTaunt(self); }
    internal static void IthVomit19(Ent self) { SetAnimofs(self, AnimIthagnalVomit, 19, IthVomit20); AiFace(self); }
    internal static void IthVomit18(Ent self) { SetAnimofs(self, AnimIthagnalVomit, 18, IthVomit19); AiFace(self); }
    internal static void IthVomit17(Ent self) { SetAnimofs(self, AnimIthagnalVomit, 17, IthVomit18); AiFace(self); }
    internal static void IthVomit16(Ent self) { SetAnimofs(self, AnimIthagnalVomit, 16, IthVomit17); AiFace(self); }
    internal static void IthVomit15(Ent self) { SetAnimofs(self, AnimIthagnalVomit, 15, IthVomit16); AiFace(self); IthVomit(self, V(159, 0, 307)); }
    internal static void IthVomit14(Ent self) { SetAnimofs(self, AnimIthagnalVomit, 14, IthVomit15); AiFace(self); }
    internal static void IthVomit13(Ent self) { SetAnimofs(self, AnimIthagnalVomit, 13, IthVomit14); AiFace(self); }
    internal static void IthVomit12(Ent self) { SetAnimofs(self, AnimIthagnalVomit, 12, IthVomit13); AiFace(self); }
    internal static void IthVomit11(Ent self) { SetAnimofs(self, AnimIthagnalVomit, 11, IthVomit12); AiFace(self); }
    internal static void IthVomit10(Ent self) { SetAnimofs(self, AnimIthagnalVomit, 10, IthVomit11); AiFace(self); IthVomit(self, V(158, 0, 265)); }
    internal static void IthVomit9(Ent self) { SetAnimofs(self, AnimIthagnalVomit, 9, IthVomit10); AiFace(self); }
    internal static void IthVomit8(Ent self) { SetAnimofs(self, AnimIthagnalVomit, 8, IthVomit9); AiFace(self); }
    internal static void IthVomit7(Ent self) { SetAnimofs(self, AnimIthagnalVomit, 7, IthVomit8); AiFace(self); }
    internal static void IthVomit6(Ent self) { SetAnimofs(self, AnimIthagnalVomit, 6, IthVomit7); AiFace(self); IthVomit(self, V(155, 0, 231)); }
    internal static void IthVomit5(Ent self) { SetAnimofs(self, AnimIthagnalVomit, 5, IthVomit6); AiFace(self); }
    internal static void IthVomit4(Ent self) { SetAnimofs(self, AnimIthagnalVomit, 4, IthVomit5); AiFace(self); }
    internal static void IthVomit3(Ent self) { SetAnimofs(self, AnimIthagnalVomit, 3, IthVomit4); AiFace(self); }
    internal static void IthVomit2(Ent self) { SetAnimofs(self, AnimIthagnalVomit, 2, IthVomit3); AiFace(self); }

    internal static void IthVomit1(Ent self)
    {
        SetAnimofs(self, AnimIthagnalVomit, 1, IthVomit2);
        AiFace(self);
        if (Random() < 0.5f)
            PlaySound(self, ChVoice, "ithagnal/ithvomit1.wav", 1, AttnIthagnal);
        else
            PlaySound(self, ChVoice, "ithagnal/ithvomit2.wav", 1, AttnIthagnal);
        self.QccTauntTimer = Time;
    }

    internal static void IthTelethrow10(Ent self)
    {
        SetAnimofs(self, AnimIthagnalTelethrow, 10, IthRun);
        self.AttackFinished = Time + 1.5f;
        IthagnalTaunt(self);
    }

    internal static void IthTelethrow9(Ent self) { SetAnimofs(self, AnimIthagnalTelethrow, 9, IthTelethrow10); }
    internal static void IthTelethrow8(Ent self) { SetAnimofs(self, AnimIthagnalTelethrow, 8, IthTelethrow9); }
    internal static void IthTelethrow7(Ent self) { SetAnimofs(self, AnimIthagnalTelethrow, 7, IthTelethrow8); }

    internal static void IthTelethrow6(Ent self)
    {
        SetAnimofs(self, AnimIthagnalTelethrow, 6, IthTelethrow7);
        MakeVectors(self.Angles);
        Vector3 org = QccRotatePointYaw(V(360, 0, 300) * self.Scale, self.Angles.Y);
        org = self.Origin + org;
        foreach (Ent it in InRadius(org, 800))
        {
            if (!(it != self && it.Owner != self && (it.Flags & FlProjectile) != 0))
                continue;
            it.Velocity = Normalize(self.Enemy.Origin - it.Origin) * 800 + v_right * Crandom() * 300;
            it.Owner = self;
            it.Clipgroup = self.Clipgroup;
            it.Projectiledeathtype = DeathType.Ithagnal;
            it.Dmg *= 0.5f;
            SetMovetype(it, MovetypeFlymissile);
            SetOrigin(it, it.Origin);
            if (it.Classname == "grenade")
                SetTouch(it, MissileTouch);
            it.Angles = VecToAngles(it.Velocity);
        }
    }

    internal static void IthTelethrow5(Ent self) { SetAnimofs(self, AnimIthagnalTelethrow, 5, IthTelethrow6); }
    internal static void IthTelethrow4(Ent self) { SetAnimofs(self, AnimIthagnalTelethrow, 4, IthTelethrow5); }
    internal static void IthTelethrow3(Ent self) { SetAnimofs(self, AnimIthagnalTelethrow, 3, IthTelethrow4); }
    internal static void IthTelethrow2(Ent self) { SetAnimofs(self, AnimIthagnalTelethrow, 2, IthTelethrow3); }

    internal static void IthTelethrow1(Ent self)
    {
        SetAnimofs(self, AnimIthagnalTelethrow, 1, IthTelethrow2);
        if (Random() < 0.5f)
            PlaySound(self, ChWeaponSingle, "ithagnal/ithtelet1.wav", 1, AttnIthagnal);
        else
            PlaySound(self, ChWeaponSingle, "ithagnal/ithtelet2.wav", 1, AttnIthagnal);
    }

    internal static void IthagnalGrab(Ent self)
    {
        Vector3 org = QccRotatePointYaw(V(360, 0, 300) * self.Scale, self.Angles.Y);
        org = self.Origin + org;
        foreach (Ent it in InRadius(org, 800))
        {
            if (!(it != self && it.Owner != self && (it.Flags & FlProjectile) != 0))
                continue;
            it.Velocity = Vector3.Zero;
            SetMovetype(it, MovetypeFlymissile);
            SetOrigin(it, it.Origin);
        }
    }

    internal static void IthTeletouch10(Ent self)
    {
        SetAnimofs(self, AnimIthagnalTeletouch, 10, IthRun);
        float thr = 0;
        Vector3 org = QccRotatePointYaw(V(359, 0, 300) * self.Scale, self.Angles.Y);
        org = self.Origin + org;
        foreach (Ent it in InRadius(org, 666))
        {
            if ((it.Flags & FlProjectile) == 0)
                continue;
            thr = 1;
            break;
        }
        if (thr != 0)
            SetThink(self, IthTelethrow1);
        else
            self.AttackFinished = Time + 1.5f;
    }

    internal static void IthTeletouch9(Ent self) { SetAnimofs(self, AnimIthagnalTeletouch, 9, IthTeletouch10); AiFace(self); IthagnalGrab(self); }
    internal static void IthTeletouch8(Ent self) { SetAnimofs(self, AnimIthagnalTeletouch, 8, IthTeletouch9); AiFace(self); IthagnalGrab(self); }
    internal static void IthTeletouch7(Ent self) { SetAnimofs(self, AnimIthagnalTeletouch, 7, IthTeletouch8); AiFace(self); IthagnalGrab(self); }
    internal static void IthTeletouch6(Ent self) { SetAnimofs(self, AnimIthagnalTeletouch, 6, IthTeletouch7); AiFace(self); IthagnalGrab(self); }
    internal static void IthTeletouch5(Ent self) { SetAnimofs(self, AnimIthagnalTeletouch, 5, IthTeletouch6); AiFace(self); IthagnalGrab(self); }
    internal static void IthTeletouch4(Ent self) { SetAnimofs(self, AnimIthagnalTeletouch, 4, IthTeletouch5); AiFace(self); }
    internal static void IthTeletouch3(Ent self) { SetAnimofs(self, AnimIthagnalTeletouch, 3, IthTeletouch4); AiFace(self); }
    internal static void IthTeletouch2(Ent self) { SetAnimofs(self, AnimIthagnalTeletouch, 2, IthTeletouch3); AiFace(self); }

    internal static void IthTeletouch1(Ent self)
    {
        SetAnimofs(self, AnimIthagnalTeletouch, 1, IthTeletouch2);
        AiFace(self);
        if (Random() < 0.5f)
            PlaySound(self, ChWeaponSingle, "ithagnal/ithteleg1.wav", 1, AttnIthagnal);
        else
            PlaySound(self, ChWeaponSingle, "ithagnal/ithteleg2.wav", 1, AttnIthagnal);
    }

    internal static void IthAttack(Ent self)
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
        if (self.AttackFinished > Time)
        {
            if (self.Walkframe > AnimIthagnalWalk + 7)
                self.Walkframe = AnimIthagnalWalk;
            IthRunLoop(self);
            return;
        }
        if (VLen(self.Enemy.Origin - self.Origin) < 64)
        {
            IthVomit1(self);
            return;
        }
        EntitySlot weaponentity = WeaponEntity;
        if (Skill >= 2 && IsPlayer(self.Enemy) && (self.Enemy[weaponentity].Spawnflags & WeaponBit.Melee) == 0)
        {
            if (Random() < 0.6f)
            {
                IthTeletouch1(self);
                return;
            }
        }
        float r = Random();
        if (r < 0.333f)
            IthVoreball1(self);
        else if (r < 0.666f)
            IthVomit1(self);
        else if (Skill >= 2)
            IthTeletouch1(self);
    }

    internal static void IthPain(Ent self, Ent attacker, float damage, string deathtype) { }

    internal static void IthHitboxProc(Ent self)
    {
        if (self.Owner.Health < 1 || !self.Owner || WasFreed(self.Owner))
        {
            Delete(self);
            return;
        }
        SetThink(self, IthHitboxProc);
        self.Nextthink = Time + 0.05f;
        if (self.IthOffset.X == 0)
        {
            self.Angles = self.Owner.Angles;
            SetOrigin(self, self.Owner.Origin);
            return;
        }
        Vector3 vec = Vector3.Zero;
        vec.X = self.IthOffset.X * 208;
        vec.Y = self.IthOffset.Y * 264;
        vec = QccRotatePointYaw(vec, self.Owner.Angles.Y);
        SetOrigin(self, self.Owner.Origin + vec);
    }

    internal static void IthHitboxTouch(Ent self, Ent toucher)
    {
        if (toucher.Takedamage == 0 || !DamageValidTarget(toucher, self.Owner))
            return;
        if (toucher == self.Owner || toucher.Owner == self.Owner)
            return;
        if (Time < self.AttackFinished)
            return;
        self.AttackFinished = Time + 0.5f;
        TDamage(toucher, self, self.Owner, 100 * self.Owner.Scale, DeathType.Ithagnal);
    }

    internal static void IthSpawnHitboxes(Ent self)
    {
        Ent ent = World;
        float dx = 0f;
        float dy = 0f;
        Vector3 ofs = V(208, 264, 0);
        dx = -1;
        while (dx <= 1)
        {
            dy = -1;
            ofs.X = dx * 208;
            while (dy <= 1)
            {
                ent = SpawnEntity();
                ent.Classname = "monster_hitbox";
                ent.Owner = self;
                ent.Realowner = self;
                ent.Clipgroup = self.Clipgroup;
                ent.IthOffset = Vec2(dx * self.Scale, dy * self.Scale);
                ent.Takedamage = DamageAim;
                ent.Solid = SolidBbox;
                SetSize(ent, V(-50, -50, -24) * self.Scale, V(50, 50, 436) * self.Scale);
                ofs.Y = dy * 264;
                ofs = QccRotatePointYaw(ofs, self.Angles.Y);
                SetOrigin(ent, self.Origin + ofs);
                SetTouch(ent, IthHitboxTouch);
                SetThink(ent, IthHitboxProc);
                ent.Nextthink = Time + 0.05f;
                dy += 2;
            }
            dx += 2;
        }
        ent = SpawnEntity();
        ent.Classname = "monster_hitbox";
        ent.Owner = self;
        ent.Realowner = self;
        ent.Clipgroup = self.Clipgroup;
        ent.Takedamage = DamageAim;
        ent.Solid = SolidBbox;
        SetSize(ent, V(-70, -70, 135) * self.Scale, V(70, 70, 422) * self.Scale);
        ent.Angles = self.Angles;
        SetOrigin(ent, self.Origin);
        SetThink(ent, IthHitboxProc);
        ent.Nextthink = Time + 0.05f;
    }

    internal static void IthHeadPop(Ent self)
    {
        float dx = 0f;
        float dy = 0f;
        float dz = 0f;
        PlaySound(self, ChanBody, "player/udeath.wav", 1, AttnIthagnal);
        Vector3 oldo = self.Origin;
        dz = 470;
        while (dz <= 524)
        {
            dx = 0;
            while (dx <= -52)
            {
                dy = 0;
                while (dy <= 8)
                {
                    Vector3 vec = Vector3.Zero;
                    vec.X = dx;
                    vec.Y = dy;
                    vec.Z = dz;
                    vec = QccRotatePointYaw(vec, self.Angles.Y);
                    self.Origin = oldo + (vec * self.Scale);
                    float r = Random();
                    if (r < 0.3f)
                        ThrowGib(self, self, "progs/gib1.mdl", -100);
                    else if (r < 0.6f)
                        ThrowGib(self, self, "progs/gib2.mdl", -100);
                    else
                        ThrowGib(self, self, "progs/gib3.mdl", -100);
                    dy += 8;
                }
                dx += 8;
            }
            dz += 18;
        }
        SetOrigin(self, oldo);
    }

    internal static void IthGib(Ent self)
    {
        Broadcast("ithagnal_gibsplash", self.Origin, self.Scale, CompressShortVector(Normalize(self.Origin - self.Origin)), CompressShortVector(self.Velocity));
        Delete(self);
    }

    internal static void IthDeathProc(Ent self)
    {
        self.Nextthink = Time + FramePeriod;
        SetThink(self, IthDeathProc);
        self.Frame = self.Walkframe;
        if (self.Frame == AnimIthagnalDeath + 2)
        {
            self.Solid = SolidNot;
            SetOrigin(self, self.Origin);
        }
        else if (self.Frame == AnimIthagnalDeath + 25)
            IthHeadPop(self);
        else if (self.Frame == AnimIthagnalDeath + 35)
            SetThink(self, IthGib);
        self.Walkframe += 1;
    }

    internal static void IthDeath(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        foreach (Ent it in EntitiesOfClass("monster_hitbox"))
        {
            if (!(it.Realowner == self))
                continue;
            SetThink(it, Delete);
            it.Nextthink = Time;
            SetTouch(it, null);
            it.Solid = SolidNot;
        }
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                SetThink(self, IthGib);
                self.Nextthink = Time + 0.1f;
                return;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        self.Walkframe = AnimIthagnalDeath;
        PlaySound(self, ChVoice, "ithagnal/ithpain2.wav", 1, AttnIthagnal);
        IthDeathProc(self);
    }

    internal static void SpawnMonsterIthagnal(Ent self) { MonsterStart(self, true, Monsters.Ithagnal); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 3000;
        if (GameType == GametypeHorde || GameType == GametypeTd || actor.Charmed)
            actor.Scale = 0.2f;
        else
            actor.Scale = 0.75f;
        actor.ThStand = IthStand;
        actor.ThWalk = IthWalk;
        actor.ThRun = IthRun;
        actor.ThDie = IthDeath;
        actor.ThPain = IthPain;
        actor.ThMissile = IthAttack;
        actor.Solid = SolidNot;
        IthSpawnHitboxes(actor);
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "ithagnal/ithwake.wav", 1, AttnNorm);
        return true;
    }
}
