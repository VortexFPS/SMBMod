#nullable disable warnings
// Converted from common/monsters/monster/armagon.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class ArmagonScript
{
    internal const int AnimArmagonLwalk = 0;
    internal const int AnimArmagonLw0fir = 12;
    internal const int AnimArmagonLw1fir = 25;
    internal const int AnimArmagonLw2fir = 40;
    internal const int AnimArmagonLsfire = 52;
    internal const int AnimArmagonLstand = 64;
    internal const int AnimArmagonTranl = 84;
    internal const int AnimArmagonLdie = 86;
    internal const float AttnArmagon = 0.5f;
    internal const float ServoVolume = 0.5f;

    internal static void ArmagonShockwaveSend(Vector3 org) { Broadcast("armagon_shockwave", org); }

    internal static void ArmagonLaunchMissile(Ent self, float ofs, float turn)
    {
        float dist = 0f;
        Vector3 ang = self.Angles;
        ang.Y = ang.Y + self.Fixangle;
        if (turn == 1)
            ang.Y = ang.Y + 165;
        else if (turn == 2)
            ang.Y = ang.Y - 165;
        MakeVectors(ang);
        Vector3 src = self.Origin + V(0, 0, 66) + v_right * ofs + v_forward * 84;
        Vector3 targ = self.Enemy.Origin + self.Enemy.ViewOfs;
        if (Skill != 0)
        {
            dist = VLen(targ - src);
            targ = targ + (self.Enemy.Velocity * (dist / 1000));
        }
        Vector3 vec = (targ - src);
        vec = Normalize(vec);
        dist = Dot(vec, v_forward);
        if (dist < self.Worldtype)
            vec = v_forward;
        self.Effects = self.Effects | EfMuzzleflash;
        PlaySound(self, ChWeaponSingle, "weapons/sgun1.wav", 1, AttnNorm);
        self.Punchangle = self.Punchangle with { X = -2 * Cvars.Recoil };
        Ent missile = SpawnEntity("missile");
        missile.Flags = FlProjectile;
        missile.Owner = self;
        missile.Realowner = self;
        SetMovetype(missile, MovetypeFlymissile);
        missile.Solid = SolidBbox;
        missile.Projectiledeathtype = DeathType.Armagon;
        missile.Clipgroup = self.Clipgroup;
        missile.Velocity = vec * 1000;
        missile.Angles = VecToAngles(vec);
        SetTouch(missile, MissileTouch);
        missile.Nextthink = Time + 5;
        SetThink(missile, Delete);
        SetModel(missile, "progs/missile.mdl");
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, src);
        Push(Lists.Projectiles, missile);
    }

    internal static void ArmagonLaunchLaser(Ent self, float ofs)
    {
        float dist = 0f;
        Vector3 ang = self.Angles;
        ang.Y = ang.Y + self.Fixangle;
        MakeVectors(ang);
        Vector3 src = self.Origin + V(0, 0, 66) + v_right * ofs + v_forward * 84;
        Vector3 targ = self.Enemy.Origin + self.Enemy.ViewOfs;
        if (Skill != 0)
        {
            dist = VLen(targ - src);
            targ = targ + (self.Enemy.Velocity * (dist / 1000));
        }
        Vector3 vec = (targ - src);
        vec = Normalize(vec);
        dist = Dot(vec, v_forward);
        if (dist < self.Worldtype)
            vec = v_forward;
        self.Effects = self.Effects | EfMuzzleflash;
        Ent newmis = HipLaunchLaser(self, src, vec, 0);
        newmis.Projectiledeathtype = DeathType.Armagon;
    }

    internal static void ArmagonTurn(Ent self, float angdelta, float delta)
    {
        if (Abs(angdelta) < 10)
            self.Fixangle = delta;
        else
        {
            if (angdelta > 5)
                self.Fixangle = self.Fixangle + 9;
            else if (angdelta < -5)
                self.Fixangle = self.Fixangle - 9;
            else
                self.Fixangle = delta;
        }
    }

    internal static void ArmagonThink(Ent self)
    {
        SetOrigin(self.Attachment, self.Origin);
        self.Attachment.Colormod = self.Colormod;
        self.Attachment.Angles = self.Angles;
        self.Attachment.Frame = self.Frame;
        self.Attachment.Angles = self.Attachment.Angles with { Y = self.Attachment.Angles.Y + self.Fixangle };
        self.EnemyYaw = VecToYaw(self.Enemy.Origin - self.Origin);
        self.IdealYaw = self.EnemyYaw;
        float delta = self.IdealYaw - self.Angles.Y;
        self.Cnt = 0;
        if (delta > 180)
            delta = delta - 360;
        if (delta < -180)
            delta = delta + 360;
        if (Abs(delta) > 90)
        {
            delta = 0;
            self.Cnt = 1;
        }
        float angdelta = delta - self.Fixangle;
        ArmagonTurn(self, angdelta, delta);
        if (self.Health < 0)
            return;
        if (Time > self.ArmagonSuperTime)
        {
            self.ArmagonSuperTime = Time + 3;
            if (Random() < 0.5f)
            {
                float r = Random();
                if (r < 0.25f)
                    PlaySound(self, ChVoice, "armagon/idle1.wav", 1, AttnArmagon);
                else if (r < 0.5f)
                    PlaySound(self, ChVoice, "armagon/idle2.wav", 1, AttnArmagon);
                else if (r < 0.75f)
                    PlaySound(self, ChVoice, "armagon/idle3.wav", 1, AttnArmagon);
                else
                    PlaySound(self, ChVoice, "armagon/idle4.wav", 1, AttnArmagon);
            }
        }
    }

    internal static void ArmagonWalkthink(Ent self)
    {
        SetOrigin(self.Attachment, self.Origin);
        self.Attachment.Angles = self.Angles;
        self.Attachment.Colormod = self.Colormod;
        self.Attachment.Frame = self.Frame;
        self.Attachment.Angles = self.Attachment.Angles with { Y = self.Attachment.Angles.Y + self.Fixangle };
        Changeyaw(self);
        float delta = 0;
        self.Cnt = 0;
        if (delta > 180)
            delta = delta - 360;
        if (delta < -180)
            delta = delta + 360;
        if (Abs(delta) > 90)
        {
            delta = 0;
            self.Cnt = 1;
        }
        float angdelta = delta - self.Fixangle;
        ArmagonTurn(self, angdelta, delta);
        if (self.Health < 0)
            return;
        if (Time > self.ArmagonSuperTime)
        {
            self.ArmagonSuperTime = Time + 3;
            if (Random() < 0.5f)
            {
                float r = Random();
                if (r < 0.25f)
                    PlaySound(self, ChVoice, "armagon/idle1.wav", 1, AttnArmagon);
                else if (r < 0.5f)
                    PlaySound(self, ChVoice, "armagon/idle2.wav", 1, AttnArmagon);
                else if (r < 0.75f)
                    PlaySound(self, ChVoice, "armagon/idle3.wav", 1, AttnArmagon);
                else
                    PlaySound(self, ChVoice, "armagon/idle4.wav", 1, AttnArmagon);
            }
        }
        if (self.Charmed)
        {
            FindTarget(self);
            return;
        }
        Ent client = TCheckclient(self);
        if (!client)
            return;
        if (Visible(self, client))
        {
            self.Enemy = client;
            FoundTarget(self);
        }
    }

    internal static void ArmagonOverleftThink(Ent self)
    {
        float delta = 0f;
        float angdelta = 0f;
        Changeyaw(self);
        TWalkmove(self, self.Angles.Y, 14);
        SetOrigin(self.Attachment, self.Origin);
        self.Attachment.Colormod = self.Colormod;
        self.Attachment.Angles = self.Angles;
        self.Attachment.Frame = self.Frame;
        self.Attachment.Angles = self.Attachment.Angles with { Y = self.Attachment.Angles.Y + self.Fixangle };
        if (self.Count == 0)
        {
            self.EnemyYaw = VecToYaw(self.Enemy.Origin - self.Origin);
            self.IdealYaw = self.EnemyYaw;
            delta = self.IdealYaw - self.Angles.Y - 165;
            if (delta > 180)
                delta = delta - 360;
            if (delta < -180)
                delta = delta + 360;
            angdelta = delta - self.Fixangle;
        }
        else if (self.Count == 1)
        {
            ArmagonLaunchMissile(self, 40, 1);
            return;
        }
        else
        {
            delta = 0;
            angdelta = delta - self.Fixangle;
        }
        ArmagonTurn(self, angdelta, delta);
    }

    internal static void ArmagonOverrightThink(Ent self)
    {
        float delta = 0f;
        float angdelta = 0f;
        Changeyaw(self);
        TWalkmove(self, self.Angles.Y, 14);
        SetOrigin(self.Attachment, self.Origin);
        self.Attachment.Colormod = self.Colormod;
        self.Attachment.Angles = self.Angles;
        self.Attachment.Frame = self.Frame;
        self.Attachment.Angles = self.Attachment.Angles with { Y = self.Attachment.Angles.Y + self.Fixangle };
        if (self.Count == 0)
        {
            self.EnemyYaw = VecToYaw(self.Enemy.Origin - self.Origin);
            self.IdealYaw = self.EnemyYaw;
            delta = self.IdealYaw - self.Angles.Y + 165;
            if (delta > 180)
                delta = delta - 360;
            if (delta < -180)
                delta = delta + 360;
            angdelta = delta - self.Fixangle;
        }
        else if (self.Count == 1)
        {
            ArmagonLaunchMissile(self, -40, 2);
            return;
        }
        else
        {
            delta = 0;
            angdelta = delta - self.Fixangle;
        }
        ArmagonTurn(self, angdelta, delta);
    }

    internal static void ArmagonShockwaveBoom(Ent self)
    {
        self.Cnt -= 1;
        self.Nextthink = Time + 0.1f;
        if (self.Cnt > 0 && VLen(self.Velocity) >= 200)
            SetThink(self, ArmagonShockwaveBoom);
        else
            SetThink(self, Delete);
        TRadiusDamage(self, self.Owner, 30, DeathType.Armagon, self.Owner);
        TraceLine(self.Origin, self.Origin - V(0, 0, 48), 1, self);
        if (trace_fraction == 1)
        {
            Delete(self);
            return;
        }
    }

    internal static void ArmagonShockwaveMissile(Ent self, Vector3 dir, float rmvT)
    {
        Ent gmis = SpawnEntity();
        gmis.Owner = self;
        gmis.Solid = SolidNot;
        gmis.Projectiledeathtype = DeathType.Armagon;
        gmis.Clipgroup = self.Clipgroup;
        SetMovetype(gmis, MovetypeWalk);
        gmis.Effects = EfDimlight;
        SetSize(gmis, Vector3.Zero, Vector3.Zero);
        Vector3 org = self.Origin - V(0, 0, 24);
        SetOrigin(gmis, org);
        gmis.Velocity = dir * 300;
        gmis.Angles = VecToAngles(gmis.Velocity);
        gmis.Cnt = rmvT;
        gmis.Nextthink = Time;
        SetThink(gmis, ArmagonShockwaveBoom);
    }

    internal static void ArmagonShockwave(Ent self)
    {
        PlaySound(self, ChWeaponSingle, "weapons/r_exp3", 1, AttnNorm);
        TRadiusDamage(self, self, 80, DeathType.Armagon, self);
        TeExplosion(self.Origin - V(0, 0, 24));
        foreach (Ent it in InRadius(self.Origin, 550))
        {
            if (!(IsPlayer(it) && IsOnGround(it)))
                continue;
            GugScript.GugScreenShake(self, 0.4f, it);
        }
        float ang = 0;
        while (ang <= 360)
        {
            Vector3 vec = self.VAngle;
            vec.Y += ang;
            MakeVectors(vec);
            ArmagonShockwaveMissile(self, v_forward, 31);
            ang += 10;
        }
        ArmagonShockwaveSend(self.Origin);
    }

    internal static void ArmagonStand(Ent self)
    {
        if (self.ArmaFrame >= 20)
            self.ArmaFrame = 0;
        SetAnimofs(self, AnimArmagonLstand, self.ArmaFrame + 1, ArmagonStand);
        float frm = self.ArmaFrame + 1;
        if (frm == 1 || frm == 10 || frm == 20)
            AiStand(self);
        ArmagonThink(self);
        self.Nextthink = Time + 0.2f;
        self.ArmaFrame += 1;
    }

    internal static void ArmagonWalk(Ent self)
    {
        if (self.ArmaFrame >= 12)
            self.ArmaFrame = 0;
        SetAnimofs(self, AnimArmagonLwalk, self.ArmaFrame + 1, ArmagonWalk);
        float frm = self.ArmaFrame + 1;
        if (frm == 3 || frm == 9)
            PlaySound(self, 7, "armagon/servo.wav", ServoVolume, AttnArmagon);
        else if (frm == 5 || frm == 11)
            PlaySound(self, 6, "armagon/footfall.wav", 1, AttnArmagon);
        TMovetogoal(self, 14);
        ArmagonWalkthink(self);
        self.ArmaFrame += 1;
    }

    internal static void ArmagonRun(Ent self)
    {
        if (self.ArmaFrame >= 12)
            self.ArmaFrame = 0;
        SetAnimofs(self, AnimArmagonLwalk, self.ArmaFrame + 1, ArmagonRun);
        float frm = self.ArmaFrame + 1;
        if (frm == 3 || frm == 9)
            PlaySound(self, 7, "armagon/servo.wav", ServoVolume, AttnArmagon);
        else if (frm == 5 || frm == 11)
            PlaySound(self, 6, "armagon/footfall.wav", 1, AttnArmagon);
        Changeyaw(self);
        self.RunStraight = true;
        AiRun(self, 14);
        ArmagonThink(self);
        if (frm == 12)
        {
            if ((self.Cnt == 1) && (Time > self.AttackFinished))
            {
                float delta = 0f;
                delta = self.IdealYaw - self.Angles.Y;
                if (delta > 180)
                    delta = delta - 360;
                if (delta < -180)
                    delta = delta + 360;
                if (delta > 0)
                    SetThink(self, ArmagonOverleft1);
                else
                    SetThink(self, ArmagonOverright1);
                return;
            }
            if (self.Lefty == 1)
            {
                self.Lefty = 0;
                SetThink(self, static e => e.StartMissile());
            }
        }
        self.ArmaFrame += 1;
    }

    internal static void ArmagonWatk13(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw0fir, 12, ArmagonRun);
        Changeyaw(self);
        TWalkmove(self, self.Angles.Y, 14);
        ArmagonThink(self);
        self.AttackFinished = Time + 1;
    }

    internal static void ArmagonWatk11(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw0fir, 11, ArmagonWatk13);
        Changeyaw(self);
        TWalkmove(self, self.Angles.Y, 14);
        ArmagonThink(self);
        ArmagonLaunchMissile(self, -40, 0);
    }

    internal static void ArmagonWatk10(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw0fir, 10, ArmagonWatk11);
        PlaySound(self, 6, "armagon/footfall.wav", 1, AttnArmagon);
        Changeyaw(self);
        TWalkmove(self, self.Angles.Y, 14);
        ArmagonThink(self);
    }

    internal static void ArmagonWatk9(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw0fir, 9, ArmagonWatk10);
        Changeyaw(self);
        TWalkmove(self, self.Angles.Y, 14);
        ArmagonThink(self);
    }

    internal static void ArmagonWatk8(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw0fir, 8, ArmagonWatk9);
        PlaySound(self, 7, "armagon/servo.wav", ServoVolume, AttnArmagon);
        Changeyaw(self);
        TWalkmove(self, self.Angles.Y, 14);
        ArmagonThink(self);
    }

    internal static void ArmagonWatk7(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw0fir, 7, ArmagonWatk8);
        Changeyaw(self);
        TWalkmove(self, self.Angles.Y, 14);
        ArmagonThink(self);
    }

    internal static void ArmagonWatk6(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw0fir, 6, ArmagonWatk7);
        Changeyaw(self);
        TWalkmove(self, self.Angles.Y, 14);
        ArmagonThink(self);
        ArmagonLaunchMissile(self, 40, 0);
    }

    internal static void ArmagonWatk5(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw0fir, 5, ArmagonWatk6);
        Changeyaw(self);
        TWalkmove(self, self.Angles.Y, 14);
        ArmagonThink(self);
    }

    internal static void ArmagonWatk4(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw0fir, 4, ArmagonWatk5);
        PlaySound(self, 6, "armagon/footfall.wav", 1, AttnArmagon);
        Changeyaw(self);
        TWalkmove(self, self.Angles.Y, 14);
        ArmagonThink(self);
    }

    internal static void ArmagonWatk3(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw0fir, 3, ArmagonWatk4);
        Changeyaw(self);
        TWalkmove(self, self.Angles.Y, 14);
        ArmagonThink(self);
    }

    internal static void ArmagonWatk2(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw0fir, 2, ArmagonWatk3);
        PlaySound(self, 7, "armagon/servo.wav", ServoVolume, AttnArmagon);
        Changeyaw(self);
        TWalkmove(self, self.Angles.Y, 14);
        ArmagonThink(self);
    }

    internal static void ArmagonWatk1(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw0fir, 1, ArmagonWatk2);
        Changeyaw(self);
        TWalkmove(self, self.Angles.Y, 14);
        ArmagonThink(self);
    }

    internal static void ArmagonWlaseratk13(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw0fir, 12, ArmagonRun);
        Changeyaw(self);
        TWalkmove(self, self.Angles.Y, 14);
        ArmagonThink(self);
        self.AttackFinished = Time + 1;
    }

    internal static void ArmagonWlaseratk11(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw0fir, 11, ArmagonWlaseratk13);
        Changeyaw(self);
        TWalkmove(self, self.Angles.Y, 14);
        ArmagonThink(self);
        ArmagonLaunchLaser(self, -40);
    }

    internal static void ArmagonWlaseratk10(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw0fir, 10, ArmagonWlaseratk11);
        PlaySound(self, 6, "armagon/footfall.wav", 1, AttnArmagon);
        Changeyaw(self);
        TWalkmove(self, self.Angles.Y, 14);
        ArmagonThink(self);
    }

    internal static void ArmagonWlaseratk9(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw0fir, 9, ArmagonWlaseratk10);
        Changeyaw(self);
        TWalkmove(self, self.Angles.Y, 14);
        ArmagonThink(self);
    }

    internal static void ArmagonWlaseratk8(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw0fir, 8, ArmagonWlaseratk9);
        PlaySound(self, 7, "armagon/servo.wav", ServoVolume, AttnArmagon);
        Changeyaw(self);
        TWalkmove(self, self.Angles.Y, 14);
        ArmagonThink(self);
    }

    internal static void ArmagonWlaseratk7(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw0fir, 7, ArmagonWlaseratk8);
        Changeyaw(self);
        TWalkmove(self, self.Angles.Y, 14);
        ArmagonThink(self);
    }

    internal static void ArmagonWlaseratk6(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw0fir, 6, ArmagonWlaseratk7);
        Changeyaw(self);
        TWalkmove(self, self.Angles.Y, 14);
        ArmagonThink(self);
        ArmagonLaunchLaser(self, 40);
    }

    internal static void ArmagonWlaseratk5(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw0fir, 5, ArmagonWlaseratk6);
        Changeyaw(self);
        TWalkmove(self, self.Angles.Y, 14);
        ArmagonThink(self);
    }

    internal static void ArmagonWlaseratk4(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw0fir, 4, ArmagonWlaseratk5);
        PlaySound(self, 6, "armagon/footfall.wav", 1, AttnArmagon);
        Changeyaw(self);
        TWalkmove(self, self.Angles.Y, 14);
        ArmagonThink(self);
    }

    internal static void ArmagonWlaseratk3(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw0fir, 3, ArmagonWlaseratk4);
        Changeyaw(self);
        TWalkmove(self, self.Angles.Y, 14);
        ArmagonThink(self);
    }

    internal static void ArmagonWlaseratk2(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw0fir, 2, ArmagonWlaseratk3);
        PlaySound(self, 7, "armagon/servo.wav", ServoVolume, AttnArmagon);
        Changeyaw(self);
        TWalkmove(self, self.Angles.Y, 14);
        ArmagonThink(self);
    }

    internal static void ArmagonWlaseratk1(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw0fir, 1, ArmagonWlaseratk2);
        Changeyaw(self);
        TWalkmove(self, self.Angles.Y, 14);
        ArmagonThink(self);
    }

    internal static void ArmagonOverleft15(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw1fir, 15, ArmagonRun);
        ArmagonOverleftThink(self);
        self.AttackFinished = Time + 1;
    }

    internal static void ArmagonOverleft14(Ent self) { SetAnimofs(self, AnimArmagonLw1fir, 14, ArmagonOverleft15); ArmagonOverleftThink(self); }
    internal static void ArmagonOverleft13(Ent self) { SetAnimofs(self, AnimArmagonLw1fir, 13, ArmagonOverleft14); ArmagonOverleftThink(self); }

    internal static void ArmagonOverleft12(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw1fir, 12, ArmagonOverleft13);
        self.Count = 2;
        ArmagonOverleftThink(self);
    }

    internal static void ArmagonOverleft11(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw1fir, 11, ArmagonOverleft12);
        self.Count = 1;
        ArmagonOverleftThink(self);
    }

    internal static void ArmagonOverleft10(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw1fir, 10, ArmagonOverleft11);
        PlaySound(self, 6, "armagon/footfall.wav", 1, AttnArmagon);
        ArmagonOverleftThink(self);
    }

    internal static void ArmagonOverleft9(Ent self) { SetAnimofs(self, AnimArmagonLw1fir, 9, ArmagonOverleft10); ArmagonOverleftThink(self); }

    internal static void ArmagonOverleft8(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw1fir, 8, ArmagonOverleft9);
        PlaySound(self, 7, "armagon/servo.wav", ServoVolume, AttnArmagon);
        ArmagonOverleftThink(self);
    }

    internal static void ArmagonOverleft7(Ent self) { SetAnimofs(self, AnimArmagonLw1fir, 7, ArmagonOverleft8); ArmagonOverleftThink(self); }
    internal static void ArmagonOverleft6(Ent self) { SetAnimofs(self, AnimArmagonLw1fir, 6, ArmagonOverleft7); ArmagonOverleftThink(self); }

    internal static void ArmagonOverleft5(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw1fir, 5, ArmagonOverleft6);
        PlaySound(self, 6, "armagon/footfall.wav", 1, AttnArmagon);
        ArmagonOverleftThink(self);
    }

    internal static void ArmagonOverleft4(Ent self) { SetAnimofs(self, AnimArmagonLw1fir, 4, ArmagonOverleft5); ArmagonOverleftThink(self); }

    internal static void ArmagonOverleft3(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw1fir, 3, ArmagonOverleft4);
        PlaySound(self, 7, "armagon/servo.wav", ServoVolume, AttnArmagon);
        ArmagonOverleftThink(self);
    }

    internal static void ArmagonOverleft2(Ent self) { SetAnimofs(self, AnimArmagonLw1fir, 2, ArmagonOverleft3); ArmagonOverleftThink(self); }

    internal static void ArmagonOverleft1(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw1fir, 1, ArmagonOverleft2);
        self.Count = 0;
        ArmagonOverleftThink(self);
    }

    internal static void ArmagonOverright12(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw2fir, 12, ArmagonRun);
        ArmagonOverrightThink(self);
        self.AttackFinished = Time + 1;
    }

    internal static void ArmagonOverright11(Ent self) { SetAnimofs(self, AnimArmagonLw2fir, 11, ArmagonOverright12); ArmagonOverrightThink(self); }

    internal static void ArmagonOverright10(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw2fir, 10, ArmagonOverright11);
        PlaySound(self, 6, "armagon/footfall.wav", 1, AttnArmagon);
        ArmagonOverrightThink(self);
    }

    internal static void ArmagonOverright9(Ent self) { SetAnimofs(self, AnimArmagonLw2fir, 9, ArmagonOverright10); ArmagonOverrightThink(self); }

    internal static void ArmagonOverright8(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw2fir, 8, ArmagonOverright9);
        PlaySound(self, 7, "armagon/servo.wav", ServoVolume, AttnArmagon);
        ArmagonOverrightThink(self);
    }

    internal static void ArmagonOverright7(Ent self) { SetAnimofs(self, AnimArmagonLw2fir, 7, ArmagonOverright8); ArmagonOverrightThink(self); }

    internal static void ArmagonOverright6(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw2fir, 6, ArmagonOverright7);
        self.Count = 2;
        ArmagonOverrightThink(self);
    }

    internal static void ArmagonOverright5(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw2fir, 5, ArmagonOverright6);
        PlaySound(self, 6, "armagon/footfall.wav", 1, AttnArmagon);
        self.Count = 1;
        ArmagonOverrightThink(self);
    }

    internal static void ArmagonOverright4(Ent self) { SetAnimofs(self, AnimArmagonLw2fir, 4, ArmagonOverright5); ArmagonOverrightThink(self); }

    internal static void ArmagonOverright3(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw2fir, 3, ArmagonOverright4);
        PlaySound(self, 7, "armagon/servo.wav", ServoVolume, AttnArmagon);
        ArmagonOverrightThink(self);
    }

    internal static void ArmagonOverright2(Ent self) { SetAnimofs(self, AnimArmagonLw2fir, 2, ArmagonOverright3); ArmagonOverrightThink(self); }

    internal static void ArmagonOverright1(Ent self)
    {
        SetAnimofs(self, AnimArmagonLw2fir, 1, ArmagonOverright2);
        self.Count = 0;
        ArmagonOverrightThink(self);
    }

    internal static void ArmagonShockwave12(Ent self)
    {
        SetAnim(self, AnimArmagonLstand, ArmagonRun);
        ArmagonThink(self);
        self.AttackFinished = Time + 1;
    }

    internal static void ArmagonShockwave11(Ent self) { SetAnim(self, AnimArmagonLstand, ArmagonShockwave12); ArmagonThink(self); }
    internal static void ArmagonShockwave10(Ent self) { SetAnim(self, AnimArmagonLstand, ArmagonShockwave11); ArmagonThink(self); }
    internal static void ArmagonShockwave9(Ent self) { SetAnim(self, AnimArmagonLstand, ArmagonShockwave10); ArmagonThink(self); }
    internal static void ArmagonShockwave8(Ent self) { SetAnim(self, AnimArmagonLstand, ArmagonShockwave9); ArmagonThink(self); }
    internal static void ArmagonShockwave7(Ent self) { SetAnim(self, AnimArmagonLstand, ArmagonShockwave8); ArmagonShockwave(self); ArmagonThink(self); }

    internal static void ArmagonShockwave6(Ent self)
    {
        SetAnimofs(self, AnimArmagonLwalk, 3, ArmagonShockwave7);
        PlaySound(self, 6, "armagon/footfall.wav", 1, AttnArmagon);
        ArmagonThink(self);
    }

    internal static void ArmagonShockwave5(Ent self) { SetAnimofs(self, AnimArmagonLwalk, 3, ArmagonShockwave6); ArmagonThink(self); }
    internal static void ArmagonShockwave4(Ent self) { SetAnimofs(self, AnimArmagonLwalk, 3, ArmagonShockwave5); ArmagonThink(self); }
    internal static void ArmagonShockwave3(Ent self) { SetAnimofs(self, AnimArmagonLwalk, 3, ArmagonShockwave4); ArmagonThink(self); }
    internal static void ArmagonShockwave2(Ent self) { SetAnimofs(self, AnimArmagonLwalk, 2, ArmagonShockwave3); ArmagonThink(self); }
    internal static void ArmagonShockwave1(Ent self) { SetAnimofs(self, AnimArmagonLwalk, 1, ArmagonShockwave2); ArmagonThink(self); }
    internal static void ArmagonPlant1(Ent self) { SetAnim(self, AnimArmagonLstand, ArmagonPlant1); ArmagonStandAttack(self); ArmagonThink(self); }

    internal static void ArmagonStop2(Ent self)
    {
        SetAnimofs(self, AnimArmagonTranl, 2, ArmagonPlant1);
        PlaySound(self, 6, "armagon/footfall.wav", 1, AttnArmagon);
        ArmagonThink(self);
    }

    internal static void ArmagonStop1(Ent self) { SetAnimofs(self, AnimArmagonTranl, 1, ArmagonStop2); ArmagonThink(self); }

    internal static void ArmagonSatk16(Ent self)
    {
        SetAnimofs(self, AnimArmagonLsfire, 12, ArmagonPlant1);
        ArmagonThink(self);
        self.AttackFinished = Time + 0.3f;
    }

    internal static void ArmagonSatk15(Ent self) { SetAnimofs(self, AnimArmagonLsfire, 11, ArmagonSatk16); ArmagonThink(self); }
    internal static void ArmagonSatk14(Ent self) { SetAnimofs(self, AnimArmagonLsfire, 10, ArmagonSatk15); ArmagonThink(self); }

    internal static void ArmagonSatk13(Ent self)
    {
        SetAnimofs(self, AnimArmagonLsfire, 9, ArmagonSatk14);
        ArmagonThink(self);
        ArmagonLaunchMissile(self, 40, 0);
        ArmagonLaunchMissile(self, -40, 0);
    }

    internal static void ArmagonSatk12(Ent self) { SetAnimofs(self, AnimArmagonLsfire, 10, ArmagonSatk13); ArmagonThink(self); }

    internal static void ArmagonSatk11(Ent self)
    {
        SetAnimofs(self, AnimArmagonLsfire, 9, ArmagonSatk12);
        ArmagonThink(self);
        ArmagonLaunchMissile(self, 40, 0);
        ArmagonLaunchMissile(self, -40, 0);
    }

    internal static void ArmagonSatk10(Ent self) { SetAnimofs(self, AnimArmagonLsfire, 10, ArmagonSatk11); ArmagonThink(self); }

    internal static void ArmagonSatk9(Ent self)
    {
        SetAnimofs(self, AnimArmagonLsfire, 9, ArmagonSatk10);
        ArmagonThink(self);
        ArmagonLaunchMissile(self, 40, 0);
        ArmagonLaunchMissile(self, -40, 0);
    }

    internal static void ArmagonSatk8(Ent self) { SetAnimofs(self, AnimArmagonLsfire, 8, ArmagonSatk9); ArmagonThink(self); }
    internal static void ArmagonSatk7(Ent self) { SetAnimofs(self, AnimArmagonLsfire, 7, ArmagonSatk8); ArmagonThink(self); }

    internal static void ArmagonSatk6(Ent self)
    {
        SetAnimofs(self, AnimArmagonLsfire, 6, ArmagonSatk7);
        PlaySound(self, 6, "armagon/footfall.wav", 1, AttnArmagon);
        ArmagonThink(self);
    }

    internal static void ArmagonSatk5(Ent self) { SetAnimofs(self, AnimArmagonLsfire, 5, ArmagonSatk6); ArmagonThink(self); }
    internal static void ArmagonSatk4(Ent self) { SetAnimofs(self, AnimArmagonLsfire, 4, ArmagonSatk5); ArmagonThink(self); }
    internal static void ArmagonSatk3(Ent self) { SetAnimofs(self, AnimArmagonLsfire, 3, ArmagonSatk4); ArmagonThink(self); }
    internal static void ArmagonSatk2(Ent self) { SetAnimofs(self, AnimArmagonLsfire, 2, ArmagonSatk3); ArmagonThink(self); }
    internal static void ArmagonSatk1(Ent self) { SetAnimofs(self, AnimArmagonLsfire, 1, ArmagonSatk2); ArmagonThink(self); }

    internal static void ArmagonSlaser20(Ent self)
    {
        SetAnimofs(self, AnimArmagonLsfire, 12, ArmagonPlant1);
        ArmagonThink(self);
        self.AttackFinished = Time + 0.3f;
    }

    internal static void ArmagonSlaser19(Ent self) { SetAnimofs(self, AnimArmagonLsfire, 11, ArmagonSlaser20); ArmagonThink(self); }
    internal static void ArmagonSlaser18(Ent self) { SetAnimofs(self, AnimArmagonLsfire, 10, ArmagonSlaser19); ArmagonThink(self); }

    internal static void ArmagonSlaser17(Ent self)
    {
        SetAnimofs(self, AnimArmagonLsfire, 9, ArmagonSlaser18);
        ArmagonThink(self);
        ArmagonLaunchLaser(self, 40);
        ArmagonLaunchLaser(self, -40);
    }

    internal static void ArmagonSlaser16(Ent self) { SetAnimofs(self, AnimArmagonLsfire, 10, ArmagonSlaser17); ArmagonThink(self); }

    internal static void ArmagonSlaser15(Ent self)
    {
        SetAnimofs(self, AnimArmagonLsfire, 9, ArmagonSlaser16);
        ArmagonThink(self);
        ArmagonLaunchLaser(self, 40);
        ArmagonLaunchLaser(self, -40);
    }

    internal static void ArmagonSlaser14(Ent self) { SetAnimofs(self, AnimArmagonLsfire, 10, ArmagonSlaser15); ArmagonThink(self); }

    internal static void ArmagonSlaser13(Ent self)
    {
        SetAnimofs(self, AnimArmagonLsfire, 9, ArmagonSlaser14);
        ArmagonThink(self);
        ArmagonLaunchLaser(self, 40);
        ArmagonLaunchLaser(self, -40);
    }

    internal static void ArmagonSlaser12(Ent self) { SetAnimofs(self, AnimArmagonLsfire, 10, ArmagonSlaser13); ArmagonThink(self); }

    internal static void ArmagonSlaser11(Ent self)
    {
        SetAnimofs(self, AnimArmagonLsfire, 9, ArmagonSlaser12);
        ArmagonThink(self);
        ArmagonLaunchLaser(self, 40);
        ArmagonLaunchLaser(self, -40);
    }

    internal static void ArmagonSlaser10(Ent self) { SetAnimofs(self, AnimArmagonLsfire, 10, ArmagonSlaser11); ArmagonThink(self); }

    internal static void ArmagonSlaser9(Ent self)
    {
        SetAnimofs(self, AnimArmagonLsfire, 9, ArmagonSlaser10);
        ArmagonThink(self);
        ArmagonLaunchLaser(self, 40);
        ArmagonLaunchLaser(self, -40);
    }

    internal static void ArmagonSlaser8(Ent self) { SetAnimofs(self, AnimArmagonLsfire, 8, ArmagonSlaser9); ArmagonThink(self); }
    internal static void ArmagonSlaser7(Ent self) { SetAnimofs(self, AnimArmagonLsfire, 7, ArmagonSlaser8); ArmagonThink(self); }

    internal static void ArmagonSlaser6(Ent self)
    {
        SetAnimofs(self, AnimArmagonLsfire, 6, ArmagonSlaser7);
        PlaySound(self, 6, "armagon/footfall.wav", 1, AttnArmagon);
        ArmagonThink(self);
    }

    internal static void ArmagonSlaser5(Ent self) { SetAnimofs(self, AnimArmagonLsfire, 5, ArmagonSlaser6); ArmagonThink(self); }
    internal static void ArmagonSlaser4(Ent self) { SetAnimofs(self, AnimArmagonLsfire, 4, ArmagonSlaser5); ArmagonThink(self); }
    internal static void ArmagonSlaser3(Ent self) { SetAnimofs(self, AnimArmagonLsfire, 3, ArmagonSlaser4); ArmagonThink(self); }
    internal static void ArmagonSlaser2(Ent self) { SetAnimofs(self, AnimArmagonLsfire, 2, ArmagonSlaser3); ArmagonThink(self); }
    internal static void ArmagonSlaser1(Ent self) { SetAnimofs(self, AnimArmagonLsfire, 1, ArmagonSlaser2); ArmagonThink(self); }

    internal static void ArmagonDie14(Ent self)
    {
        SetAnimofs(self, AnimArmagonLdie, 12, ArmagonDie14);
        ArmagonThink(self);
        MultiExplosion(self.Origin + V(0, 0, 80), 20, 10, 3, 0.1f, 0.5f);
        self.Nextthink = -1;
        SetMovetype(self, MovetypeNone);
        self.Takedamage = DamageNo;
        self.Solid = SolidNot;
        SetSize(self, V(-32, -32, -24), V(32, 32, 32));
        CorpseThink(self);
        self.Flags = 0;
        self.Gorging = 1;
        self.Wait = Time + 5;
        Ent body = self.Attachment;
        body.Nextthink = -1;
        SetMovetype(self, MovetypeNone);
        body.Takedamage = DamageNo;
        body.Solid = SolidNot;
        SetThink(body, ArmagonBodyExplode1);
        body.Nextthink = Time + 0.1f;
        body.Gorging = 1;
    }

    internal static void ArmagonDie13(Ent self) { SetAnimofs(self, AnimArmagonLdie, 11, ArmagonDie14); ArmagonThink(self); self.Nextthink = Time + 0.2f; }
    internal static void ArmagonDie12(Ent self) { SetAnimofs(self, AnimArmagonLdie, 10, ArmagonDie13); ArmagonThink(self); self.Nextthink = Time + 0.2f; }
    internal static void ArmagonDie11(Ent self) { SetAnimofs(self, AnimArmagonLdie, 9, ArmagonDie12); ArmagonThink(self); self.Nextthink = Time + 0.2f; }
    internal static void ArmagonDie10(Ent self) { SetAnimofs(self, AnimArmagonLdie, 8, ArmagonDie11); ArmagonThink(self); self.Nextthink = Time + 0.2f; }
    internal static void ArmagonDie9(Ent self) { SetAnimofs(self, AnimArmagonLdie, 7, ArmagonDie10); ArmagonThink(self); self.Nextthink = Time + 0.2f; }
    internal static void ArmagonDie8(Ent self) { SetAnimofs(self, AnimArmagonLdie, 6, ArmagonDie9); ArmagonThink(self); self.Nextthink = Time + 2; }
    internal static void ArmagonDie7(Ent self) { SetAnimofs(self, AnimArmagonLdie, 5, ArmagonDie8); ArmagonThink(self); self.Nextthink = Time + 0.2f; }
    internal static void ArmagonDie6(Ent self) { SetAnimofs(self, AnimArmagonLdie, 4, ArmagonDie7); ArmagonThink(self); self.Nextthink = Time + 0.2f; }
    internal static void ArmagonDie5(Ent self) { SetAnimofs(self, AnimArmagonLdie, 3, ArmagonDie6); ArmagonThink(self); self.Nextthink = Time + 0.2f; }

    internal static void ArmagonDie4(Ent self)
    {
        SetAnimofs(self, AnimArmagonLdie, 2, ArmagonDie5);
        ArmagonThink(self);
        MultiExplosion(self.Origin + V(0, 0, 48), 48, 10, 6, 0.3f, 0.3f);
        PlaySound(self, ChTrigger, "armagon/death.wav", 1, 0.1f);
        self.Nextthink = Time + 0.2f;
    }

    internal static void ArmagonDie3(Ent self) { SetAnimofs(self, AnimArmagonLdie, 1, ArmagonDie4); ArmagonThink(self); self.Nextthink = Time + 0.2f; }
    internal static void ArmagonDie2(Ent self) { SetAnimofs(self, AnimArmagonTranl, 2, ArmagonDie3); ArmagonThink(self); self.Nextthink = Time + 0.2f; }
    internal static void ArmagonDie1(Ent self) { SetAnimofs(self, AnimArmagonTranl, 1, ArmagonDie2); ArmagonThink(self); self.Nextthink = Time + 0.2f; }

    internal static void ArmagonDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                ArmagonDie14(self);
                return;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                DeathSpecialHandle(self.Attachment, attacker, killedType);
                return;
        }
        ArmagonDie1(self);
    }

    internal static void ArmagonBodyExplode2(Ent self)
    {
        PlaySound(self, ChTrigger, "misc/longexpl.wav", 1, AttnArmagon);
        SetThink(self, ArmagonBodyExplode2);
        ThrowGib(self, self, "progs/gib1.mdl", -200);
        ThrowGib(self, self, "progs/gib2.mdl", -200);
        ThrowGib(self, self, "progs/gib3.mdl", -200);
        ThrowGib(self, self, "progs/gib1.mdl", -200);
        ThrowGib(self, self, "progs/gib2.mdl", -200);
        ThrowGib(self, self, "progs/gib3.mdl", -200);
        ThrowGib(self, self, "progs/gib1.mdl", -200);
        ThrowGib(self, self, "progs/gib2.mdl", -200);
        ThrowGib(self, self, "progs/gib3.mdl", -200);
        SetMovetype(self, MovetypeNone);
        SetModel(self, "progs/s_explod.spr");
        self.Solid = SolidNot;
        SetSize(self, Vector3.Zero, Vector3.Zero);
        self.Nextthink = Time + 0.1f;
        SExplode1(self);
    }

    internal static void ArmagonBodyExplode1(Ent self)
    {
        SetThink(self, ArmagonBodyExplode1);
        self.Nextthink = Time + 0.1f;
        if (self.Cnt == 0)
            self.Count = 0;
        if (self.Cnt < 25)
        {
            if (self.Cnt > self.Count)
            {
                ThrowGib(self, self, "progs/gib1.mdl", -100);
                ThrowGib(self, self, "progs/gib2.mdl", -100);
                ThrowGib(self, self, "progs/gib3.mdl", -100);
                self.Count = self.Cnt + 1;
            }
            self.Cnt = self.Cnt + 1;
        }
        else
        {
            self.Cnt = 0;
            SetThink(self, ArmagonBodyExplode2);
        }
    }

    internal static void ArmagonPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.Health <= 0)
            return;
        if (damage < 25)
            return;
        if (self.PainFinished > Time)
            return;
        self.PainFinished = Time + 2;
        PlaySound(self, ChVoice, "armagon/pain.wav", 1, AttnNorm);
    }

    internal static void ArmagonMissileAttack(Ent self)
    {
        float r = Random();
        if (r < 0.25f)
            ArmagonShockwave1(self);
        else if (r < 0.5f)
            ArmagonWatk1(self);
        else
            ArmagonWlaseratk1(self);
    }

    internal static void ArmagonRepulseAttack(Ent self)
    {
        ArmagonThink(self);
        if (self.State == 0)
        {
            self.AttackFinished = Time + 0.5f;
            PlaySound(self, ChPlayer, "armagon/repel.wav", 1, AttnNorm);
            self.State = 1;
            return;
        }
        else if (self.State == 1)
        {
            Ent head = FindRadius(self.Origin, 300);
            while (head)
            {
                if (head != self && (head.Flags & FlNotarget) == 0 && head.Health > 0 && DamageValidTarget(head, self))
                {
                    if (Visible(self, head))
                    {
                        Vector3 dir = head.Origin - (self.Origin - V(0, 0, 24));
                        dir = Normalize(dir);
                        head.Velocity = head.Velocity + dir * 1500;
                    }
                }
                head = head.Chain;
            }
            TRadiusDamage(self, self, 60, DeathType.Armagon, self);
            self.State = 0;
            self.AttackFinished = Time + 0.1f;
        }
    }

    internal static void ArmagonStandAttack(Ent self)
    {
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = self.Enemy.Origin + self.Enemy.ViewOfs;
        TraceLine(spot1, spot2, 0, self);
        if (trace_ent != self.Enemy)
        {
            ArmagonRun(self);
            return;
        }
        if (trace_inopen && trace_inwater)
        {
            ArmagonRun(self);
            return;
        }
        if (Time < self.AttackFinished)
            return;
        if (VLen(spot2 - spot1) < 200 && DamageValidTarget(self.Enemy, self))
        {
            ArmagonRepulseAttack(self);
            return;
        }
        self.State = 0;
        if (VLen(spot2 - spot1) > 450)
        {
            ArmagonRun(self);
            return;
        }
        float r = Random();
        if (r < 0.25f)
            ArmagonShockwave1(self);
        else if (r < 0.5f)
            ArmagonSatk1(self);
        else
            ArmagonSlaser1(self);
        if (self.Cnt == 1)
        {
            ArmagonRun(self);
            return;
        }
    }

    internal static bool ArmagonCheckAttack(Ent self)
    {
        self.Lefty = 0;
        Ent targ = self.Enemy;
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        TraceLine(spot1, spot2, 0, self);
        bool drivingCheck = true;
        if ((trace_ent != targ) && (!self.Charmed) && drivingCheck)
            return false;
        if (trace_inopen && trace_inwater)
            return false;
        if (Time < self.AttackFinished)
            return false;
        float ang = self.Angles.Y + self.Fixangle;
        float delta = self.IdealYaw - ang;
        if ((Abs(delta) > 10 && VLen(spot2 - spot1) > 200) || !DamageValidTarget(self.Enemy, self))
            return false;
        if (VLen(spot2 - spot1) < 400)
        {
            self.StartMelee();
            return true;
        }
        self.Lefty = 1;
        return false;
    }

    internal static string ArmagonSight(Ent self)
    {
        return "armagon/sight.wav";
    }

    internal static void SpawnMonsterArmagon(Ent self) { MonsterStart(self, true, Monsters.Armagon); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        Ent body = SpawnEntity("armagon_body");
        SetOrigin(body, actor.Origin - V(0, 0, 64));
        body.Solid = SolidNot;
        body.Colormod = actor.Colormod;
        SetMovetype(body, MovetypeStep);
        actor.Attachment = body;
        body.Attachment = actor;
        SetModel(body, "progs/armabody.mdl");
        actor.Fixangle = 0f;
        if (Skill == 0)
        {
            actor.YawSpeed = 5;
            actor.Health = 3000;
            actor.Worldtype = 0.9f;
        }
        else if (Skill == 1)
        {
            actor.YawSpeed = 9;
            actor.Health = 3500;
            actor.Worldtype = 0.85f;
        }
        else
        {
            actor.YawSpeed = 12;
            actor.Health = 4500;
            actor.Worldtype = 0.75f;
        }
        actor.Gibhealth = -150;
        actor.State = 0;
        actor.ArmagonSuperTime = 0;
        actor.Endtime = 0;
        actor.ThStand = ArmagonStand;
        actor.ThWalk = ArmagonWalk;
        actor.ThRun = ArmagonRun;
        actor.ThDie = ArmagonDie;
        actor.ThMissile = ArmagonMissileAttack;
        actor.ThMelee = ArmagonStop1;
        actor.ThPain = ArmagonPain;
        actor.Checkattack = ArmagonCheckAttack;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "armagon/sight.wav", 1, 0.1f);
        return true;
    }
}
