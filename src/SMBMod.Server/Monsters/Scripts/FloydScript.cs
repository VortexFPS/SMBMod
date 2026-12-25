#nullable disable warnings
// Converted from common/monsters/monster/floyd.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class FloydScript
{
    internal const int FloydRolling = 1 << (1);
    internal const int FloydAsleep = 1 << (2);
    internal const int AnimFloydIdle1 = 0;
    internal const int AnimFloydWalk1 = 1;
    internal const int AnimFloydRun1 = 17;
    internal const int AnimFloydAttack1 = 25;
    internal const int AnimFloydPaina1 = 34;
    internal const int AnimFloydPainb1 = 40;
    internal const int AnimFloydPainc1 = 50;
    internal const int AnimFloydDeath1 = 64;

    internal static void FloydSleep(Ent self) { SetAnim(self, AnimFloydIdle1, FloydSleep); AiStand(self); }

    internal static void FloydIdle1(Ent self)
    {
        SetAnim(self, AnimFloydIdle1, FloydIdle1);
        if (Random() < 0.02f && !self.Enemy)
            PlaySound(self, ChVoice, "floyd/idle.wav", 1, AttnIdle);
        AiStand(self);
    }

    internal static void FloydWalk16(Ent self) { SetAnimofs(self, AnimFloydWalk1, 16, FloydWalk1); AiWalk(self, 1.875f); }
    internal static void FloydWalk15(Ent self) { SetAnimofs(self, AnimFloydWalk1, 15, FloydWalk16); AiWalk(self, 1.875f); }
    internal static void FloydWalk14(Ent self) { SetAnimofs(self, AnimFloydWalk1, 14, FloydWalk15); AiWalk(self, 1.875f); }
    internal static void FloydWalk13(Ent self) { SetAnimofs(self, AnimFloydWalk1, 13, FloydWalk14); AiWalk(self, 1.875f); }
    internal static void FloydWalk12(Ent self) { SetAnimofs(self, AnimFloydWalk1, 12, FloydWalk13); AiWalk(self, 1.875f); }
    internal static void FloydWalk11(Ent self) { SetAnimofs(self, AnimFloydWalk1, 11, FloydWalk12); AiWalk(self, 1.875f); MonsterFootstep(self, false); }
    internal static void FloydWalk10(Ent self) { SetAnimofs(self, AnimFloydWalk1, 10, FloydWalk11); AiWalk(self, 1.875f); }
    internal static void FloydWalk9(Ent self) { SetAnimofs(self, AnimFloydWalk1, 9, FloydWalk10); AiWalk(self, 1.875f); }
    internal static void FloydWalk8(Ent self) { SetAnimofs(self, AnimFloydWalk1, 8, FloydWalk9); AiWalk(self, 1.875f); }
    internal static void FloydWalk7(Ent self) { SetAnimofs(self, AnimFloydWalk1, 7, FloydWalk8); AiWalk(self, 1.875f); }
    internal static void FloydWalk6(Ent self) { SetAnimofs(self, AnimFloydWalk1, 6, FloydWalk7); AiWalk(self, 1.875f); }
    internal static void FloydWalk5(Ent self) { SetAnimofs(self, AnimFloydWalk1, 5, FloydWalk6); AiWalk(self, 1.875f); }
    internal static void FloydWalk4(Ent self) { SetAnimofs(self, AnimFloydWalk1, 4, FloydWalk5); AiWalk(self, 1.875f); }
    internal static void FloydWalk3(Ent self) { SetAnimofs(self, AnimFloydWalk1, 3, FloydWalk4); AiWalk(self, 1.875f); MonsterFootstep(self, false); }
    internal static void FloydWalk2(Ent self) { SetAnimofs(self, AnimFloydWalk1, 2, FloydWalk3); AiWalk(self, 1.875f); }

    internal static void FloydWalk1(Ent self)
    {
        SetAnimofs(self, AnimFloydWalk1, 1, FloydWalk2);
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "floyd/idle.wav", 1, AttnIdle);
        AiWalk(self, 1.875f);
    }

    internal static void FloydRun8(Ent self) { SetAnimofs(self, AnimFloydRun1, 8, FloydRun1); AiRun(self, 3.75f); }
    internal static void FloydRun7(Ent self) { SetAnimofs(self, AnimFloydRun1, 7, FloydRun8); AiRun(self, 3.75f); }
    internal static void FloydRun6(Ent self) { SetAnimofs(self, AnimFloydRun1, 6, FloydRun7); AiRun(self, 3.75f); }
    internal static void FloydRun5(Ent self) { SetAnimofs(self, AnimFloydRun1, 5, FloydRun6); AiRun(self, 3.75f); MonsterFootstep(self, false); }
    internal static void FloydRun4(Ent self) { SetAnimofs(self, AnimFloydRun1, 4, FloydRun5); AiRun(self, 3.75f); }
    internal static void FloydRun3(Ent self) { SetAnimofs(self, AnimFloydRun1, 3, FloydRun4); AiRun(self, 3.75f); }
    internal static void FloydRun2(Ent self) { SetAnimofs(self, AnimFloydRun1, 2, FloydRun3); AiRun(self, 3.75f); }
    internal static void FloydRun1(Ent self) { SetAnimofs(self, AnimFloydRun1, 1, FloydRun2); AiRun(self, 3.75f); MonsterFootstep(self, false); }

    internal static void FLaserTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        PlaySound(self, ChanWeapon, "enforcer/enfstop.wav", 1, AttnStatic);
        Vector3 org = self.Origin - 10 * Normalize(self.Velocity);
        if (toucher.Health != 0)
        {
            SpawnBlood(org, self.Velocity * 0.2f, 15, trace_ent);
            TDamage(toucher, self, self.Owner, 15, self.Projectiledeathtype);
        }
        else
            TeGunshot(org);
        Delete(self);
    }

    internal static void FLaunchLaser(Ent self, Vector3 org, Vector3 vec)
    {
        if (self.Monsterdef == Monsters.Floyd && self.Classname != "gib")
            PlaySound(self, ChanWeapon, "floyd/fire.wav", 1, AttnNorm);
        Ent newmis = SpawnEntity();
        newmis.Owner = self;
        newmis.Realowner = self;
        SetMovetype(newmis, MovetypeFly);
        newmis.Solid = SolidBbox;
        newmis.Effects = EfDimlight;
        newmis.Flags = FlProjectile;
        newmis.Projectiledeathtype = DeathType.Floyd;
        newmis.Clipgroup = self.Clipgroup;
        SetModel(newmis, "progs/flaser.mdl");
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        SetOrigin(newmis, org);
        vec = Normalize(vec);
        newmis.Velocity = vec * 800;
        newmis.Angles = VecToAngles(newmis.Velocity);
        newmis.Nextthink = Time + 5;
        SetThink(newmis, Delete);
        SetTouch(newmis, FLaserTouch);
        Push(Lists.Projectiles, newmis);
    }

    internal static void FloydFire(Ent self, float muzzle)
    {
        self.Effects |= EfMuzzleflash;
        MakeVectors(self.Angles);
        Vector3 org = self.Origin + v_forward * 30 + V(0, 0, 28) + v_right * muzzle;
        FLaunchLaser(self, org, self.Enemy.Origin - self.Origin - V(0, 0, 12));
    }

    internal static void FloydReady4(Ent self)
    {
        SetAnimofs(self, AnimFloydRun1, 4, FloydAttack1);
        AiFace(self);
        if (!Visible(self, self.Enemy))
            SetThink(self, FloydRun5);
    }

    internal static void FloydReady3(Ent self) { SetAnimofs(self, AnimFloydRun1, 3, FloydReady4); AiFace(self); }
    internal static void FloydReady2(Ent self) { SetAnimofs(self, AnimFloydRun1, 2, FloydReady3); AiFace(self); }
    internal static void FloydReady1(Ent self) { SetAnimofs(self, AnimFloydRun1, 1, FloydReady2); AiFace(self); }
    internal static void FloydAttack9(Ent self) { SetAnimofs(self, AnimFloydAttack1, 9, FloydRun1); AiFace(self); }
    internal static void FloydAttack8(Ent self) { SetAnimofs(self, AnimFloydAttack1, 8, FloydAttack9); AiFace(self); }
    internal static void FloydAttack7(Ent self) { SetAnimofs(self, AnimFloydAttack1, 7, FloydAttack8); FloydFire(self, -6); }
    internal static void FloydAttack6(Ent self) { SetAnimofs(self, AnimFloydAttack1, 6, FloydAttack7); AiFace(self); }
    internal static void FloydAttack5(Ent self) { SetAnimofs(self, AnimFloydAttack1, 5, FloydAttack6); AiFace(self); }
    internal static void FloydAttack4(Ent self) { SetAnimofs(self, AnimFloydAttack1, 4, FloydAttack5); FloydFire(self, 0); }
    internal static void FloydAttack3(Ent self) { SetAnimofs(self, AnimFloydAttack1, 3, FloydAttack4); AiFace(self); }
    internal static void FloydAttack2(Ent self) { SetAnimofs(self, AnimFloydAttack1, 2, FloydAttack3); AiFace(self); }
    internal static void FloydAttack1(Ent self) { SetAnimofs(self, AnimFloydAttack1, 1, FloydAttack2); FloydFire(self, 6); }
    internal static void FloydPaina6(Ent self) { SetAnimofs(self, AnimFloydPaina1, 6, FloydRun1); }
    internal static void FloydPaina5(Ent self) { SetAnimofs(self, AnimFloydPaina1, 5, FloydPaina6); }
    internal static void FloydPaina4(Ent self) { SetAnimofs(self, AnimFloydPaina1, 4, FloydPaina5); }
    internal static void FloydPaina3(Ent self) { SetAnimofs(self, AnimFloydPaina1, 3, FloydPaina4); }
    internal static void FloydPaina2(Ent self) { SetAnimofs(self, AnimFloydPaina1, 2, FloydPaina3); }
    internal static void FloydPaina1(Ent self) { SetAnimofs(self, AnimFloydPaina1, 1, FloydPaina2); }
    internal static void FloydPainb10(Ent self) { SetAnimofs(self, AnimFloydPainb1, 10, FloydRun1); }
    internal static void FloydPainb9(Ent self) { SetAnimofs(self, AnimFloydPainb1, 9, FloydPainb10); }
    internal static void FloydPainb8(Ent self) { SetAnimofs(self, AnimFloydPainb1, 8, FloydPainb9); }
    internal static void FloydPainb7(Ent self) { SetAnimofs(self, AnimFloydPainb1, 7, FloydPainb8); }
    internal static void FloydPainb6(Ent self) { SetAnimofs(self, AnimFloydPainb1, 6, FloydPainb7); }
    internal static void FloydPainb5(Ent self) { SetAnimofs(self, AnimFloydPainb1, 5, FloydPainb6); }
    internal static void FloydPainb4(Ent self) { SetAnimofs(self, AnimFloydPainb1, 4, FloydPainb5); }
    internal static void FloydPainb3(Ent self) { SetAnimofs(self, AnimFloydPainb1, 3, FloydPainb4); }
    internal static void FloydPainb2(Ent self) { SetAnimofs(self, AnimFloydPainb1, 2, FloydPainb3); }
    internal static void FloydPainb1(Ent self) { SetAnimofs(self, AnimFloydPainb1, 1, FloydPainb2); }
    internal static void FloydPainc14(Ent self) { SetAnimofs(self, AnimFloydPainc1, 14, FloydRun1); AiPainforward(self, 1.25f); }
    internal static void FloydPainc13(Ent self) { SetAnimofs(self, AnimFloydPainc1, 13, FloydPainc14); AiPainforward(self, 1.25f); }
    internal static void FloydPainc12(Ent self) { SetAnimofs(self, AnimFloydPainc1, 12, FloydPainc13); AiPainforward(self, 1.25f); }
    internal static void FloydPainc11(Ent self) { SetAnimofs(self, AnimFloydPainc1, 11, FloydPainc12); AiPainforward(self, 1.25f); }
    internal static void FloydPainc10(Ent self) { SetAnimofs(self, AnimFloydPainc1, 10, FloydPainc11); AiPainforward(self, 1.25f); }
    internal static void FloydPainc9(Ent self) { SetAnimofs(self, AnimFloydPainc1, 9, FloydPainc10); AiPainforward(self, 1.25f); }
    internal static void FloydPainc8(Ent self) { SetAnimofs(self, AnimFloydPainc1, 8, FloydPainc9); AiPainforward(self, 1.25f); }
    internal static void FloydPainc7(Ent self) { SetAnimofs(self, AnimFloydPainc1, 7, FloydPainc8); AiPainforward(self, 1.25f); }
    internal static void FloydPainc6(Ent self) { SetAnimofs(self, AnimFloydPainc1, 6, FloydPainc7); }
    internal static void FloydPainc5(Ent self) { SetAnimofs(self, AnimFloydPainc1, 5, FloydPainc6); }
    internal static void FloydPainc4(Ent self) { SetAnimofs(self, AnimFloydPainc1, 4, FloydPainc5); }
    internal static void FloydPainc3(Ent self) { SetAnimofs(self, AnimFloydPainc1, 3, FloydPainc4); }
    internal static void FloydPainc2(Ent self) { SetAnimofs(self, AnimFloydPainc1, 2, FloydPainc3); }
    internal static void FloydPainc1(Ent self) { SetAnimofs(self, AnimFloydPainc1, 1, FloydPainc2); }

    internal static void FloydPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (Random() * 150 > damage)
            return;
        PlaySound(self, ChVoice, "floyd/pain.wav", 1, AttnNorm);
        if ((self.Spawnflags & FloydRolling) != 0)
            return;
        float d = AngleMod(self.Angles.Y - self.IdealYaw);
        if (d > 90 && d < 270)
        {
            self.PainFinished = Time + 2;
            FloydPainc1(self);
        }
        else if (Random() < 0.4f)
        {
            self.PainFinished = Time + 1;
            FloydPaina1(self);
        }
        else
        {
            self.PainFinished = Time + 2;
            FloydPainb1(self);
        }
    }

    internal static void ThrowFloydHead(Ent self, string gibname, float dm)
    {
        Ent head = self;
        SetOrigin(head, self.Origin);
        head.Skin = 0;
        SetModel(head, gibname);
        head.Frame = 0;
        SetMovetype(head, MovetypeBounce);
        head.Takedamage = DamageNo;
        head.Solid = SolidTrigger;
        SetOrigin(head, head.Origin);
        SetSize(head, V(-16, -16, 0), V(16, 16, 32));
        head.Velocity = VelocityForDamage(self, self, dm);
        head.Origin = head.Origin with { Z = self.Origin.Z + 32 };
        head.Angles = head.Angles with { Y = self.Angles.Y };
        UnsetOnGround(head);
        head.Avelocity = Crandom() * V(0, 600, 0);
        head.Classname = "gib";
        SetThink(head, CorpseThink);
        head.Nextthink = Time + 2;
    }

    internal static void ThrowFloydGib(Ent self, string gibname, float dm)
    {
        Ent gib = SpawnEntity();
        gib.Origin = gib.Origin with { X = self.Origin.X - 16 + Random() * 32 };
        gib.Origin = gib.Origin with { Y = self.Origin.Y - 16 + Random() * 32 };
        gib.Origin = gib.Origin with { Z = self.Origin.Z - 32 + Random() * 64 };
        SetModel(gib, gibname);
        gib.Solid = SolidTrigger;
        SetSize(gib, Vector3.Zero, Vector3.Zero);
        gib.Velocity = gib.Velocity with { X = Crandom() * 400 };
        gib.Velocity = gib.Velocity with { Y = Crandom() * 400 };
        gib.Velocity = gib.Velocity with { Z = 200 + Random() * 400 };
        SetMovetype(gib, MovetypeBounce);
        SetOrigin(gib, gib.Origin);
        gib.Avelocity = gib.Avelocity with { X = Random() * 600 };
        gib.Avelocity = gib.Avelocity with { Y = Random() * 600 };
        gib.Avelocity = gib.Avelocity with { Z = Random() * 600 };
        SetThink(gib, Delete);
        gib.Ltime = Time;
        gib.Nextthink = Time + 10 + Random() * 10;
        gib.Flags = 0;
        gib.Classname = "gib";
    }

    internal static void FloydExplode(Ent self)
    {
        TRadiusDamage(self, self, 100, DeathType.Floyd, World);
        if (self.Health > -50)
            self.Health = -50;
        float gibs = 8;
        while (gibs > 0)
        {
            ThrowFloydGib(self, "progs/fgib1.mdl", self.Health);
            gibs -= 1;
        }
        SendEffect(QuakeEffectId.Explosion, self.Origin, Vector3.Zero, 1);
        if ((self.Spawnflags & FloydRolling) == 0)
            ThrowFloydHead(self, "progs/h_floyd.mdl", self.Health);
        else
            BecomeExplosion(self);
    }

    internal static void FloydDeath15(Ent self)
    {
        SetAnimofs(self, AnimFloydDeath1, 15, FloydExplode);
        self.Spawnflags |= FloydRolling;
        self.Takedamage = DamageNo;
    }

    internal static void FloydDeath14(Ent self) { SetAnimofs(self, AnimFloydDeath1, 14, FloydDeath15); }
    internal static void FloydDeath13(Ent self) { SetAnimofs(self, AnimFloydDeath1, 13, FloydDeath14); }
    internal static void FloydDeath12(Ent self) { SetAnimofs(self, AnimFloydDeath1, 12, FloydDeath13); }
    internal static void FloydDeath11(Ent self) { SetAnimofs(self, AnimFloydDeath1, 11, FloydDeath12); }
    internal static void FloydDeath10(Ent self) { SetAnimofs(self, AnimFloydDeath1, 10, FloydDeath11); AiPainforward(self, -8); }
    internal static void FloydDeath9(Ent self) { SetAnimofs(self, AnimFloydDeath1, 9, FloydDeath10); AiPainforward(self, -8); }
    internal static void FloydDeath8(Ent self) { SetAnimofs(self, AnimFloydDeath1, 8, FloydDeath9); AiPainforward(self, -8); }
    internal static void FloydDeath7(Ent self) { SetAnimofs(self, AnimFloydDeath1, 7, FloydDeath8); AiPainforward(self, -8); }
    internal static void FloydDeath6(Ent self) { SetAnimofs(self, AnimFloydDeath1, 6, FloydDeath7); AiPainforward(self, -5); }
    internal static void FloydDeath5(Ent self) { SetAnimofs(self, AnimFloydDeath1, 5, FloydDeath6); AiPainforward(self, -5); }
    internal static void FloydDeath4(Ent self) { SetAnimofs(self, AnimFloydDeath1, 4, FloydDeath5); AiPainforward(self, -3.33f); }
    internal static void FloydDeath3(Ent self) { SetAnimofs(self, AnimFloydDeath1, 3, FloydDeath4); AiPainforward(self, -3.34f); }
    internal static void FloydDeath2(Ent self) { SetAnimofs(self, AnimFloydDeath1, 2, FloydDeath3); AiPainforward(self, -3.33f); }

    internal static void FloydDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        if (killedType == KilledNormal && (Random() > 0.75f || (self.Spawnflags & FloydRolling) != 0))
            killedType = KilledGibbed;
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                self.Takedamage = DamageNo;
                SetThink(self, FloydExplode);
                self.Nextthink = Time;
                return;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "floyd/death.wav", 1, AttnNorm);
        SetThink(self, FloydDeath2);
        self.Nextthink = Time;
    }

    internal static void FloydRoll(Ent self)
    {
        self.Frame += 1;
        if (self.Frame > (AnimFloydDeath1 + 15 - 1) || self.Frame < (AnimFloydDeath1 + 10 - 1))
            self.Frame = (AnimFloydDeath1 + 10 - 1);
        SetThink(self, FloydRoll);
        self.Nextthink = Time + 0.1f;
    }

    internal static Vector3 TestMoosAngle(Vector3 testmoos, float testang, float testradius, float minmax)
    {
        Vector3 floydMoos = testmoos;
        Vector3 testangs = Vector3.Zero;
        testangs.Y = testang;
        MakeVectors(testangs);
        v_forward.Y = v_forward.Y * testradius;
        v_forward.X = v_forward.X * testradius;
        if (minmax == 1)
        {
            if (v_forward.Y > floydMoos.Y)
                floydMoos.Y = v_forward.Y;
            if (v_forward.X > floydMoos.X)
                floydMoos.X = v_forward.X;
        }
        else
        {
            if (v_forward.Y < floydMoos.Y)
                floydMoos.Y = v_forward.Y;
            if (v_forward.X < floydMoos.X)
                floydMoos.X = v_forward.X;
        }
        return floydMoos;
    }

    internal static Vector3 GetFloydMins(Ent self)
    {
        Vector3 floydMins = V(0, 0, -24);
        float feetyaw = AngleMod(self.Angles.Y);
        floydMins = TestMoosAngle(floydMins, feetyaw + 17.4f, 38, 0);
        floydMins = TestMoosAngle(floydMins, feetyaw + 180 - 17.4f, 38, 0);
        floydMins = TestMoosAngle(floydMins, feetyaw + 180, 40, 0);
        floydMins = TestMoosAngle(floydMins, feetyaw + 180 + 17.4f, 38, 0);
        floydMins = TestMoosAngle(floydMins, feetyaw + 360 - 17.4f, 38, 0);
        return floydMins;
    }

    internal static Vector3 GetFloydMaxs(Ent self)
    {
        Vector3 floydMaxs = V(0, 0, 12);
        float feetyaw = AngleMod(self.Angles.Y);
        floydMaxs = TestMoosAngle(floydMaxs, feetyaw + 17.4f, 38, 1);
        floydMaxs = TestMoosAngle(floydMaxs, feetyaw + 180 - 17.4f, 38, 1);
        floydMaxs = TestMoosAngle(floydMaxs, feetyaw + 180, 40, 1);
        floydMaxs = TestMoosAngle(floydMaxs, feetyaw + 180 + 17.4f, 38, 1);
        floydMaxs = TestMoosAngle(floydMaxs, feetyaw + 360 - 17.4f, 38, 1);
        return floydMaxs;
    }

    internal static void FloydAwakeGo(Ent self)
    {
        if (self.Health <= 0)
            return;
        self.Spawnflags &= ~FloydAsleep;
        self.Skin = 0;
        self.ThStand = FloydIdle1;
        self.ThWalk = FloydWalk1;
        self.ThRun = FloydRun1;
        self.ThPain = FloydPain;
        self.ThDie = FloydDie;
        self.ThMissile = FloydReady1;
        self.Nextthink = Time + 0.1f;
        SetThink(self, FoundTarget);
        self.Use = MonsterUse;
        FloydReady1(self);
    }

    internal static void FloydPainawake(Ent self, Ent attacker, float damage, string deathtype)
    {
        FloydAwakeGo(self);
        self.Enemy = attacker;
        self.Nextthink = Time + 0.1f;
        SetThink(self, FoundTarget);
    }

    internal static void FloydAwake(Ent self, Ent actor, Ent trigger)
    {
        FloydAwakeGo(self);
        self.Enemy = actor;
        self.Nextthink = Time + 0.1f;
        SetThink(self, FoundTarget);
    }

    internal static void SpawnMonsterFloyd(Ent self) { MonsterStart(self, true, Monsters.Floyd); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (GameType != GametypeHorde && actor.Spawnflags == 0 && Random() <= 0.1f)
        {
            if (Random() > 0.5f)
                actor.Spawnflags |= FloydRolling;
            else
                actor.Spawnflags |= FloydAsleep;
        }
        if ((actor.Spawnflags & FloydRolling) != 0)
        {
            SetSize(actor, GetFloydMins(actor), GetFloydMaxs(actor));
            actor.Health = 75;
            actor.Skin = 0;
            actor.ThStand = FloydRoll;
            actor.ThWalk = FloydRoll;
            actor.ThRun = FloydRoll;
            actor.ThPain = FloydPain;
            actor.ThDie = FloydDie;
        }
        else if ((actor.Spawnflags & FloydAsleep) != 0)
        {
            SetSize(actor, self.Mins, self.Maxs);
            actor.Health = 200;
            actor.Skin = 1;
            actor.ThStand = FloydSleep;
            actor.ThRun = FloydSleep;
            actor.ThPain = FloydPainawake;
            actor.ThDie = FloydDie;
            actor.Use = FloydAwake;
            SetOrigin(actor, actor.Origin + V(0, 0, 10));
            DropToFloorQcDelayedInit(actor);
            actor.IdealYaw = Dot(actor.Angles, V(0, 1, 0));
            if (actor.YawSpeed == 0)
                actor.YawSpeed = 20;
            actor.ViewOfs = V(0, 0, 25);
        }
        else
        {
            SetSize(actor, self.Mins, self.Maxs);
            actor.Health = 200;
            actor.Skin = 0;
            actor.ThStand = FloydIdle1;
            actor.ThWalk = FloydWalk1;
            actor.ThRun = FloydRun1;
            actor.ThPain = FloydPain;
            actor.ThDie = FloydDie;
            actor.ThMissile = FloydReady1;
        }
        actor.Gibhealth = -35;
        actor.Steptype = FsTypelarge;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        if ((actor.Spawnflags & FloydAsleep) == 0 || (actor.Spawnflags & FloydRolling) != 0)
            PlaySound(actor, ChVoice, "floyd/sight.wav", 1, AttnNorm);
        return true;
    }
}
