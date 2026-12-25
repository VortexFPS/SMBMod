#nullable disable warnings
// Converted from common/monsters/monster/cthulhu.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class CthulhuScript
{
    internal const int AnimCthulhuStand = 0;
    internal const int AnimCthulhuRoar = 14;
    internal const int AnimCthulhuLook = 44;
    internal const int AnimCthulhuWalk = 70;
    internal const int AnimCthulhuRun = 83;
    internal const int AnimCthulhuSmash = 103;
    internal const int AnimCthulhuMagic = 122;
    internal const int AnimCthulhuPaina = 129;
    internal const int AnimCthulhuPainb = 134;
    internal const int AnimCthulhuDeath = 144;
    internal const float AttnCthulhu = 0.1f;
    internal const int MonCthulhuZoid = 1 << (1);

    internal static void CthulhuScreenShake(Ent self, float stime, float rad)
    {
        if (self.Charmed)
            return;
        foreach (Ent it in InRadius(self.Origin, rad))
        {
            if (!(IsPlayer(it) && IsOnGround(it)))
                continue;
            GugScript.GugScreenShake(self, stime, it);
        }
    }

    internal static void CthulhuFootstep(Ent self, bool altframe) { MonsterFootstep(self, altframe); CthulhuScreenShake(self, 0.2f, 400); }

    internal static void CthRun(Ent self)
    {
        if (self.Enemy.Health <= 0 || (Coop && Random() < 0.02f))
            self.Enemy = World;
        if (!self.Enemy)
        {
            RandomSelectionInit();
            if (self.Charmed)
            {
                float checked_ = 0;
                foreach (Ent it in EntitiesWithFlags(static e => (int)e.Flags, FlMonster))
                {
                    if (it != self && self.Enemy != it && it.Health > 0 && (it.Flags & FlNotarget) == 0 && !it.Charmed)
                    {
                        TraceLine(CenterOrViewOfs(self), it.Origin, 1, self);
                        if (trace_fraction != 1)
                            continue;
                        RandomSelectionAdd(it, 1, 1);
                        checked_ += 1;
                        if (checked_ >= 16)
                            break;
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
            SetThink(self, CthRun1);
        }
        AiRun(self, 10);
    }

    internal static void CthulhuTaunt(Ent self)
    {
        float r = Random();
        if (r < 0.33f)
        {
            if ((self.Spawnflags & MonCthulhuZoid) != 0)
                PlaySound(self, ChVoice, "zoidberg/breathe1.wav", 1, AttnCthulhu);
            else
                PlaySound(self, ChVoice, "cthulhu/breathe1.wav", 1, AttnCthulhu);
            self.CthtauntTimer = Time + 5;
        }
        if (r >= 0.33f && r < 0.66f)
        {
            if ((self.Spawnflags & MonCthulhuZoid) != 0)
                PlaySound(self, ChVoice, "zoidberg/breathe2.wav", 1, AttnCthulhu);
            else
                PlaySound(self, ChVoice, "cthulhu/breathe2.wav", 1, AttnCthulhu);
            self.CthtauntTimer = Time + 10;
        }
        if (r >= 0.66f)
        {
            if ((self.Spawnflags & MonCthulhuZoid) != 0)
                PlaySound(self, ChVoice, "zoidberg/breathe3.wav", 1, AttnCthulhu);
            else
                PlaySound(self, ChVoice, "cthulhu/breathe3.wav", 1, AttnCthulhu);
            self.CthtauntTimer = Time + 7;
        }
    }

    internal static void CthStand1(Ent self)
    {
        SetThink(self, CthStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 14)
            self.Walkframe = 0;
        self.Frame = AnimCthulhuStand + self.Walkframe;
        AiStand(self);
    }

    internal static void CthWalk1(Ent self)
    {
        MonsterAnimate(self, AnimCthulhuWalk, 13, CthWalk1, CthWalk1);
        switch (self.Walkframe + 1)
        {
            case 1:
            case 7:
                CthulhuFootstep(self, false);
                break;
        }
        AiWalk(self, 16);
    }

    internal static void CthRun1(Ent self)
    {
        MonsterAnimate(self, AnimCthulhuRun, 20, CthRun1, CthRun1);
        switch (self.Walkframe + 1)
        {
            case 7:
                if (Time > self.CthtauntTimer)
                    CthulhuTaunt(self);
                break;
            case 10:
            case 20:
                CthulhuFootstep(self, false);
                break;
        }
        CthRun(self);
    }

    internal static void CthSmash19(Ent self) { SetAnimofs(self, AnimCthulhuSmash, 19, CthRun1); }
    internal static void CthSmash18(Ent self) { SetAnimofs(self, AnimCthulhuSmash, 18, CthSmash19); }
    internal static void CthSmash17(Ent self) { SetAnimofs(self, AnimCthulhuSmash, 17, CthSmash18); }
    internal static void CthSmash16(Ent self) { SetAnimofs(self, AnimCthulhuSmash, 16, CthSmash17); }
    internal static void CthSmash15(Ent self) { SetAnimofs(self, AnimCthulhuSmash, 15, CthSmash16); }
    internal static void CthSmash14(Ent self) { SetAnimofs(self, AnimCthulhuSmash, 14, CthSmash15); }

    internal static void CthSmash13(Ent self)
    {
        SetAnimofs(self, AnimCthulhuSmash, 13, CthSmash14);
        self.Enemy.Punchangle = self.Enemy.Punchangle with { X = -2 };
        float myscale = self.Scale != 0 ? self.Scale : 1;
        TRadiusDamage(self, self, 80 * myscale, DeathType.Cthulhu, self);
        CthulhuScreenShake(self, 0.4f, 550);
        PlaySound(self, ChVoice, "cthulhu/stomp.wav", 1, AttnCthulhu);
        AiShockwave(self, V(200, 0, -34) * myscale, 150, 512, 300, 100, DeathType.Cthulhu, "misc/null");
    }

    internal static void CthSmash12(Ent self) { SetAnimofs(self, AnimCthulhuSmash, 12, CthSmash13); AiCharge(self, 2); }
    internal static void CthSmash11(Ent self) { SetAnimofs(self, AnimCthulhuSmash, 11, CthSmash12); AiCharge(self, 2); }
    internal static void CthSmash10(Ent self) { SetAnimofs(self, AnimCthulhuSmash, 10, CthSmash11); AiCharge(self, 2); }
    internal static void CthSmash9(Ent self) { SetAnimofs(self, AnimCthulhuSmash, 9, CthSmash10); AiCharge(self, 2); }
    internal static void CthSmash8(Ent self) { SetAnimofs(self, AnimCthulhuSmash, 8, CthSmash9); AiCharge(self, 2); }
    internal static void CthSmash7(Ent self) { SetAnimofs(self, AnimCthulhuSmash, 7, CthSmash8); AiCharge(self, 2); }
    internal static void CthSmash6(Ent self) { SetAnimofs(self, AnimCthulhuSmash, 6, CthSmash7); AiCharge(self, 2); }
    internal static void CthSmash5(Ent self) { SetAnimofs(self, AnimCthulhuSmash, 5, CthSmash6); AiCharge(self, 2); }
    internal static void CthSmash4(Ent self) { SetAnimofs(self, AnimCthulhuSmash, 4, CthSmash5); AiCharge(self, 2); }
    internal static void CthSmash3(Ent self) { SetAnimofs(self, AnimCthulhuSmash, 3, CthSmash4); AiCharge(self, 2); }
    internal static void CthSmash2(Ent self) { SetAnimofs(self, AnimCthulhuSmash, 2, CthSmash3); AiCharge(self, 2); }

    internal static void CthSmash1(Ent self)
    {
        SetAnimofs(self, AnimCthulhuSmash, 1, CthSmash2);
        if ((self.Spawnflags & MonCthulhuZoid) != 0)
            PlaySound(self, ChVoice, "zoidberg/stomp.wav", 1, AttnCthulhu);
        else
            PlaySound(self, ChVoice, "cthulhu/smash.wav", 1, AttnCthulhu);
        self.CthtauntTimer = Time + 4;
        AiCharge(self, 2);
    }

    internal static void CthTentacleTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (toucher.Solid == SolidTrigger)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        float damg = (self.Dmg != 0 ? self.Dmg : 30);
        PlaySound(self, ChWeaponSingle, "cthulhu/tentacle_impact.wav", 1, AttnNorm);
        if (toucher.Takedamage != 0)
        {
            SpawnTouchblood(self, damg, toucher);
            TDamage(toucher, self, self.Owner, damg, self.Projectiledeathtype);
        }
        else
        {
            Vector3 vel = WallVelocity(self) * 0.2f;
            Vector3 org = self.Origin + vel * 0.01f;
            Particle(org, vel * 0.1f, 79, damg * 1);
            Particle(org, vel * 0.25f, 74, damg * 5);
            Particle(org, vel * 0.15f, 69, damg * 2);
        }
        Delete(self);
    }

    internal static void CthulhuLaunchMissile(Ent self, Ent targ, Vector3 offset)
    {
        Vector3 vec = Vector3.Zero;
        Vector3 d = Vector3.Zero;
        Vector3 offang = VecToAngles(targ.Origin - self.Origin);
        MakeVectors(offang);
        Vector3 org = self.Origin + offset.X * v_forward + offset.Y * v_right + offset.Z * V(0, 0, 1);
        if (Skill > 1)
        {
            float t = VLen(targ.Origin - org) / 700;
            vec = targ.Velocity;
            vec.Z = 0;
            d = targ.Origin + t * vec;
        }
        else
            d = targ.Origin;
        vec = Normalize(d - org);
        Ent newmis = LaunchSpike(self, org, vec);
        newmis.Projectiledeathtype = DeathType.Cthulhu;
        newmis.Classname = "cthulhu_tentacle";
        SetModel(newmis, "progs/proj_tentacle.mdl");
        if ((self.Spawnflags & MonCthulhuZoid) != 0)
            newmis.Skin = 1;
        newmis.Scale = 0.25f;
        newmis.Owner = self;
        newmis.Dmg = 80;
        newmis.Avelocity = V(0, 0, 100);
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Velocity = vec * 700;
        newmis.Angles = VecToAngles(newmis.Velocity);
        SetTouch(newmis, CthTentacleTouch);
    }

    internal static void CthulhuMissile(Ent self, Vector3 p)
    {
        if (Coop && Skill >= 1 && !self.Charmed)
        {
            foreach (Ent it in Clients())
            {
                if (!(IsPlayer(it) && it.Health > 0 && (it.Flags & FlNotarget) == 0))
                    continue;
                if (Infront(self, it))
                    CthulhuLaunchMissile(self, it, p);
            }
        }
        else
            CthulhuLaunchMissile(self, self.Enemy, p);
        PlaySound(self, ChShots, "boss1/throw.wav", 1, AttnNorm);
    }

    internal static void CthMagic1(Ent self)
    {
        MonsterAnimate(self, AnimCthulhuMagic, 7, CthMagic1, CthRun1);
        switch (self.Walkframe + 1)
        {
            case 6:
                CthulhuMissile(self, V(100, -100, 200));
                break;
        }
    }

    internal static void EyeFace(Ent self)
    {
        if (!self.Enemy)
            return;
        Vector3 myorg = CenterOrViewOfs(self);
        Vector3 targorg = CenterOrViewOfs(self.Enemy);
        Vector3 ideal = VecToAngles(Normalize(targorg - myorg));
        if (self.Angles == ideal)
            return;
        float angspeed = self.YawSpeed;
        ideal -= self.Angles;
        self.Angles = self.Angles with { X = self.Angles.X + Bound(-angspeed, AngleMods(ideal.X), angspeed) };
        self.Angles = self.Angles with { Y = self.Angles.Y + Bound(-angspeed, AngleMods(ideal.Y), angspeed) };
        self.Angles = self.Angles with { Z = self.Angles.Z + Bound(-angspeed, AngleMods(ideal.Z), angspeed) };
    }

    internal static void EyeThink(Ent self)
    {
        self.Nextthink = Time;
        if (Time >= self.Count || !self.Owner || self.Owner.Health <= 0 || !self.Enemy || self.Enemy.Health <= 0)
        {
            StopSound(self, ChWeaponSingle);
            Delete(self);
            return;
        }
        if (Time < self.Cnt)
            return;
        if (self.State == 0)
        {
            self.State = 1;
            PlaySound(self, ChWeaponSingle, "cthulhu/laser.wav", 1, 0.4f);
        }
        EyeFace(self);
        if (Time < self.EyeLastframe)
            return;
        self.Frame += 1;
        if (self.Frame > 19)
            self.Frame = 0;
        self.EyeLastframe = Time + 0.1f;
        Vector3 ang = self.Angles;
        ang.X = -ang.X;
        MakeVectors(ang);
        Vector3 myorg = CenterOrViewOfs(self);
        TraceLine(myorg, myorg + v_forward * 1500, 1, self);
        SendCSQCLightningBeam(myorg, trace_endpos);
        LightningDamage(myorg, trace_endpos, self.Owner, 10, DeathType.Cthulhu);
    }

    internal static void EyeSpawn(Ent self)
    {
        Ent eye = SpawnEntity("cthulhu_eye");
        SetMovetype(eye, MovetypeNone);
        eye.Owner = self.Owner;
        eye.Realowner = self.Realowner;
        eye.Enemy = self.Enemy;
        eye.Solid = SolidCorpse;
        SetOrigin(eye, self.Origin);
        eye.Angles = self.Angles;
        SetModel(eye, "progs/cthulhu_eye.mdl");
        SetSize(eye, V(-32, -32, -32), V(32, 32, 32));
        SetThink(eye, EyeThink);
        eye.Nextthink = Time;
        eye.Cnt = Time + 1;
        eye.Count = Time + 7.5f;
        eye.State = 0;
        eye.YawSpeed = Cvars.EyeSpeed;
        Delete(self);
    }

    internal static void EyeRemove(Ent self, Ent toucher) { Delete(self); }

    internal static void CthulhuSummoneye(Ent self, Ent targ)
    {
        Vector3 offang = VecToAngles(targ.Origin - self.Origin);
        MakeVectors(offang);
        Vector3 offset = RandomVec() * 12 + (V(0, 0, 360) * self.Scale);
        Vector3 org = self.Origin + offset.X * v_forward + offset.Y * v_right + offset.Z * V(0, 0, 1);
        Vector3 dir = Normalize(targ.Origin - org);
        Ent newmis = SpawnEntity();
        newmis.Owner = self;
        newmis.Realowner = self;
        newmis.Enemy = targ;
        SetOrigin(newmis, org);
        SetMovetype(newmis, MovetypeFlymissile);
        newmis.Classname = "eye_projectile";
        newmis.Solid = SolidCorpse;
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Scale = 0.2f;
        newmis.Velocity = dir * 200;
        newmis.Angles = VecToAngles(newmis.Velocity);
        SetThink(newmis, EyeSpawn);
        newmis.Nextthink = Time + 1 + Random();
        SetTouch(newmis, EyeRemove);
    }

    internal static void CthulhuSummoneyes(Ent self)
    {
        if (Coop && Skill >= 1 && !self.Charmed)
        {
            foreach (Ent it in Clients())
            {
                if (!(IsPlayer(it) && it.Health > 0 && (it.Flags & FlNotarget) == 0))
                    continue;
                CthulhuSummoneye(self, it);
            }
        }
        else
            CthulhuSummoneye(self, self.Enemy);
    }

    internal static void CthBall7(Ent self) { SetAnimofs(self, AnimCthulhuMagic, 7, CthRun1); AiFace(self); }

    internal static void CthBall6(Ent self)
    {
        SetAnimofs(self, AnimCthulhuMagic, 6, CthBall7);
        AiFace(self);
        CthulhuSummoneyes(self);
        PlaySound(self, ChWeaponSingle, "boss1/throw.wav", 1, AttnCthulhu);
    }

    internal static void CthBall5(Ent self) { SetAnimofs(self, AnimCthulhuMagic, 5, CthBall6); AiFace(self); }
    internal static void CthBall4(Ent self) { SetAnimofs(self, AnimCthulhuMagic, 4, CthBall5); AiFace(self); }
    internal static void CthBall3(Ent self) { SetAnimofs(self, AnimCthulhuMagic, 3, CthBall4); AiFace(self); }
    internal static void CthBall2(Ent self) { SetAnimofs(self, AnimCthulhuMagic, 2, CthBall3); AiFace(self); }
    internal static void CthBall1(Ent self) { SetAnimofs(self, AnimCthulhuMagic, 1, CthBall2); self.CthtauntTimer = Time + 4; }

    internal static void CthulhuAttack(Ent self)
    {
        self.AttackFinished = Time + 3;
        if (VLen(self.Enemy.Origin - self.Origin) <= 400)
        {
            CthSmash1(self);
            return;
        }
        if (Random() < 0.2f)
            CthBall1(self);
        else if (Random() < 0.8f)
            CthMagic1(self);
    }

    internal static void CthPaina5(Ent self) { SetAnimofs(self, AnimCthulhuPaina, 5, CthRun1); }
    internal static void CthPaina4(Ent self) { SetAnimofs(self, AnimCthulhuPaina, 4, CthPaina5); }
    internal static void CthPaina3(Ent self) { SetAnimofs(self, AnimCthulhuPaina, 3, CthPaina4); }
    internal static void CthPaina2(Ent self) { SetAnimofs(self, AnimCthulhuPaina, 2, CthPaina3); }
    internal static void CthPaina1(Ent self) { SetAnimofs(self, AnimCthulhuPaina, 1, CthPaina2); }
    internal static void CthPainb10(Ent self) { SetAnimofs(self, AnimCthulhuPainb, 10, CthRun1); }
    internal static void CthPainb9(Ent self) { SetAnimofs(self, AnimCthulhuPainb, 9, CthPainb10); }
    internal static void CthPainb8(Ent self) { SetAnimofs(self, AnimCthulhuPainb, 8, CthPainb9); }
    internal static void CthPainb7(Ent self) { SetAnimofs(self, AnimCthulhuPainb, 7, CthPainb8); }
    internal static void CthPainb6(Ent self) { SetAnimofs(self, AnimCthulhuPainb, 6, CthPainb7); }
    internal static void CthPainb5(Ent self) { SetAnimofs(self, AnimCthulhuPainb, 5, CthPainb6); }
    internal static void CthPainb4(Ent self) { SetAnimofs(self, AnimCthulhuPainb, 4, CthPainb5); }
    internal static void CthPainb3(Ent self) { SetAnimofs(self, AnimCthulhuPainb, 3, CthPainb4); }
    internal static void CthPainb2(Ent self) { SetAnimofs(self, AnimCthulhuPainb, 2, CthPainb3); }
    internal static void CthPainb1(Ent self) { SetAnimofs(self, AnimCthulhuPainb, 1, CthPainb2); }

    internal static void CthPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (Random() * 200 > damage)
            return;
        self.PainFinished = Time + 5 + Random() * 2;
        self.CthtauntTimer = Time + 4;
        if ((self.Spawnflags & MonCthulhuZoid) != 0)
        {
            float r = Random();
            if (r < 0.33f)
                PlaySound(self, ChVoice, "zoidberg/pain1.wav", 1, AttnCthulhu);
            else if (r < 0.66f)
                PlaySound(self, ChVoice, "zoidberg/pain2.wav", 1, AttnCthulhu);
            else
                PlaySound(self, ChVoice, "zoidberg/pain3.wav", 1, AttnCthulhu);
        }
        else
        {
            float r = Random();
            if (r < 0.33f)
                PlaySound(self, ChVoice, "cthulhu/pain1.wav", 1, AttnCthulhu);
            else if (r < 0.66f)
                PlaySound(self, ChVoice, "cthulhu/pain2.wav", 1, AttnCthulhu);
            else
                PlaySound(self, ChVoice, "cthulhu/pain3.wav", 1, AttnCthulhu);
        }
        if (Random() < 0.5f)
            SetThink(self, CthPaina1);
        else
            SetThink(self, CthPainb1);
        self.Nextthink = Time;
    }

    internal static void CthGib(Ent self, Ent inflictor)
    {
        PlaySound(self, ChanBody, "boss2/pop2.wav", 1, AttnCthulhu);
        Vector3 oldo = self.Origin;
        float posz = 0;
        while (posz <= 256)
        {
            float posx = 0;
            while (posx <= 256)
            {
                float posy = 0;
                while (posy <= 96)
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
                    posy += 48;
                }
                posx += 64;
            }
            posz += 64;
        }
    }

    internal static void CthGibthink(Ent self) { CthGib(self, self); Delete(self); }

    internal static void CthFadethink(Ent self)
    {
        PlaySound(self, ChVoice, "cthulhu/fade.wav", 1, AttnCthulhu);
        SendEffect(QuakeEffectId.CthulhuFade, self.Origin, Vector3.Zero, 1);
        SubSetFade(self, Time, 3);
    }

    internal static void CthDeath1(Ent self)
    {
        MonsterAnimate(self, AnimCthulhuMagic, 7, CthDeath1, CthFadethink);
        switch (self.Walkframe + 1)
        {
            case 22:
                PlaySound(self, ChVoice, "cthulhu/step1.wav", 1, AttnCthulhu);
                CthulhuScreenShake(self, 0.6f, 700);
                break;
            case 26:
                self.Nextthink = Time + 3;
                break;
        }
    }

    internal static void CthDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                CthGib(self, inflictor);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        self.Solid = SolidNot;
        if ((self.Spawnflags & MonCthulhuZoid) != 0)
        {
            float r = Random();
            if (r < 0.33f)
                PlaySound(self, ChVoice, "zoidberg/die1.wav", 1, AttnCthulhu);
            else if (r < 0.66f)
                PlaySound(self, ChVoice, "zoidberg/die2.wav", 1, AttnCthulhu);
            else
                PlaySound(self, ChVoice, "zoidberg/die3.wav", 1, AttnCthulhu);
        }
        else
        {
            float r = Random();
            if (r < 0.33f)
                PlaySound(self, ChVoice, "cthulhu/die1.wav", 1, AttnCthulhu);
            else if (r < 0.66f)
                PlaySound(self, ChVoice, "cthulhu/die2.wav", 1, AttnCthulhu);
            else
                PlaySound(self, ChVoice, "cthulhu/die3.wav", 1, AttnCthulhu);
        }
        CthDeath1(self);
    }

    internal static void CthWakeframe(Ent self)
    {
        self.Walkframe += 1;
        self.Frame = self.Walkframe;
        if (self.Walkframe >= 43)
        {
            SetThink(self, MonsterStartGo);
            self.Nextthink = Time + 0.1f;
            return;
        }
        if (self.Walkframe == AnimCthulhuRoar + 4)
            CthulhuScreenShake(self, 1, 700);
        self.Nextthink = Time + 0.1f;
    }

    internal static void CthWake(Ent self, Ent actor, Ent trigger)
    {
        if ((self.Spawnflags & MonCthulhuZoid) != 0)
        {
            float r = Random();
            if (r < 0.33f)
                PlaySound(self, ChVoice, "zoidberg/alert1.wav", 1, AttnCthulhu);
            else if (r < 0.66f)
                PlaySound(self, ChVoice, "zoidberg/alert2.wav", 1, AttnCthulhu);
            else
                PlaySound(self, ChVoice, "zoidberg/alert3.wav", 1, AttnCthulhu);
        }
        else
        {
            float r = Random();
            if (r < 0.33f)
                PlaySound(self, ChVoice, "cthulhu/alert1.wav", 1, AttnCthulhu);
            else if (r < 0.66f)
                PlaySound(self, ChVoice, "cthulhu/alert2.wav", 1, AttnCthulhu);
            else
                PlaySound(self, ChVoice, "cthulhu/alert3.wav", 1, AttnCthulhu);
        }
        self.CthtauntTimer = Time + 10;
        self.Enemy = actor;
        self.Use = null;
        self.Frame = AnimCthulhuRoar;
        self.Walkframe = self.Frame;
        SetThink(self, CthWakeframe);
        self.Nextthink = Time;
    }

    internal static void SpawnMonsterCthulhu(Ent self) { MonsterStart(self, true, Monsters.Cthulhu); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (Cvars.CthulhuZoidberg || Random() < 0.15f)
            actor.Spawnflags |= MonCthulhuZoid;
        actor.Skin = 0;
        if ((actor.Spawnflags & MonCthulhuZoid) != 0)
        {
            if (!actor.Charmed)
                actor.Skin = 1;
        }
        actor.Health = 4000;
        actor.Gibhealth = -150;
        if (GameType == GametypeHorde || GameType == GametypeTd || actor.Charmed)
            actor.Scale = 0.5f;
        else if (actor.Scale == 0)
            actor.Scale = 1;
        actor.ThStand = CthStand1;
        actor.ThWalk = CthWalk1;
        actor.ThRun = CthRun1;
        actor.ThDie = CthDie;
        actor.ThMelee = CthulhuAttack;
        actor.ThMissile = CthulhuAttack;
        actor.ThPain = CthPain;
        actor.Use = CthWake;
        SetSize(actor, self.Mins * actor.Scale, self.Maxs * actor.Scale);
        actor.Stepc1 = "cthulhu/step1.wav";
        actor.Stepc2 = "cthulhu/step2.wav";
        actor.Stepc3 = "cthulhu/step1.wav";
        actor.Stepc4 = "cthulhu/step2.wav";
        actor.Stepc5 = "cthulhu/step1.wav";
        actor.Steptype = FsTypecustom;
        if (actor.Targetname.Length == 0)
        {
            if (GameType != GametypeHorde && !actor.Charmed)
                CthWake(actor, actor.Enemy, World);
        }
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        if (Time <= actor.CthtauntTimer)
            return true;
        if ((actor.Spawnflags & MonCthulhuZoid) != 0)
        {
            float r = Random();
            if (r < 0.33f)
                PlaySound(actor, ChVoice, "zoidberg/alert1.wav", 1, AttnCthulhu);
            else if (r < 0.66f)
                PlaySound(actor, ChVoice, "zoidberg/alert2.wav", 1, AttnCthulhu);
            else
                PlaySound(actor, ChVoice, "zoidberg/alert3.wav", 1, AttnCthulhu);
        }
        else
        {
            float r = Random();
            if (r < 0.33f)
                PlaySound(actor, ChVoice, "cthulhu/alert1.wav", 1, AttnCthulhu);
            else if (r < 0.66f)
                PlaySound(actor, ChVoice, "cthulhu/alert2.wav", 1, AttnCthulhu);
            else
                PlaySound(actor, ChVoice, "cthulhu/alert3.wav", 1, AttnCthulhu);
        }
        actor.CthtauntTimer = Time + 10;
        return true;
    }
}
