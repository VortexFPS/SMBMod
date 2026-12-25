#nullable disable warnings
// Converted from common/monsters/monster/goroth.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class GorothScript
{
    internal const int AnimGorothStand = 0;
    internal const int AnimGorothWalk = 20;
    internal const int AnimGorothSmash = 32;
    internal const int AnimGorothMagic = 59;
    internal const int AnimGorothDeath = 85;
    internal const int AnimGorothBall = 107;

    internal static Vector3 GorRotatePointYaw(Ent self, Vector3 point, float ang)
    {
        point *= self.Scale;
        Vector3 vec = V(0, 1, 0) * self.Angles.Y;
        MakeVectors(vec);
        vec = point;
        float vecx = vec.X * v_forward.X - vec.Y * v_forward.Y;
        float vecy = vec.X * v_forward.Y + vec.Y * v_forward.X;
        vec.X = vecx;
        vec.Y = vecy;
        return vec;
    }

    internal static void GorRun(Ent self)
    {
        if (self.Enemy.Health <= 0 || Random() < 0.02f)
        {
            self.Enemy = Find(self.Enemy, static e => e.Classname, "player");
            if (!self.Enemy)
                self.Enemy = Find(self.Enemy, static e => e.Classname, "player");
        }
        AiRun(self, 10);
    }

    internal static void GorothTaunt(Ent self)
    {
        float r = Random();
        if (r < 0.33f)
        {
            PlaySound(self, ChVoice, "goroth/gortaunt1.wav", 1, AttnNorm);
            self.GortauntTimer = Time + 5;
        }
        if (r >= 0.33f && r < 0.66f)
        {
            PlaySound(self, ChVoice, "goroth/gortaunt2.wav", 1, AttnNorm);
            self.GortauntTimer = Time + 10;
        }
        if (r >= 0.66f)
        {
            PlaySound(self, ChVoice, "goroth/gortaunt3.wav", 1, AttnNorm);
            self.GortauntTimer = Time + 7;
        }
    }

    internal static void GorStand1(Ent self)
    {
        SetThink(self, GorStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 20)
            self.Walkframe = 0;
        self.Frame = AnimGorothStand + self.Walkframe;
        AiStand(self);
    }

    internal static void GorWalk12(Ent self) { SetAnimofs(self, AnimGorothWalk, 12, GorWalk1); AiWalk(self, 16); }
    internal static void GorWalk11(Ent self) { SetAnimofs(self, AnimGorothWalk, 11, GorWalk12); AiWalk(self, 16); }
    internal static void GorWalk10(Ent self) { SetAnimofs(self, AnimGorothWalk, 10, GorWalk11); AiWalk(self, 16); }
    internal static void GorWalk9(Ent self) { SetAnimofs(self, AnimGorothWalk, 9, GorWalk10); AiWalk(self, 16); }
    internal static void GorWalk8(Ent self) { SetAnimofs(self, AnimGorothWalk, 8, GorWalk9); AiWalk(self, 16); }
    internal static void GorWalk7(Ent self) { SetAnimofs(self, AnimGorothWalk, 7, GorWalk8); AiWalk(self, 16); }
    internal static void GorWalk6(Ent self) { SetAnimofs(self, AnimGorothWalk, 6, GorWalk7); AiWalk(self, 16); }
    internal static void GorWalk5(Ent self) { SetAnimofs(self, AnimGorothWalk, 5, GorWalk6); AiWalk(self, 16); }
    internal static void GorWalk4(Ent self) { SetAnimofs(self, AnimGorothWalk, 4, GorWalk5); AiWalk(self, 16); }
    internal static void GorWalk3(Ent self) { SetAnimofs(self, AnimGorothWalk, 3, GorWalk4); AiWalk(self, 16); }
    internal static void GorWalk2(Ent self) { SetAnimofs(self, AnimGorothWalk, 2, GorWalk3); AiWalk(self, 16); }
    internal static void GorWalk1(Ent self) { SetAnimofs(self, AnimGorothWalk, 1, GorWalk2); AiWalk(self, 16); }

    internal static void GorRun12(Ent self)
    {
        SetAnimofs(self, AnimGorothWalk, 12, GorRun1);
        if (Time > self.GortauntTimer)
            GorothTaunt(self);
        AiRun(self, 40);
    }

    internal static void GorRun11(Ent self) { SetAnimofs(self, AnimGorothWalk, 11, GorRun12); GorRun(self); }
    internal static void GorRun10(Ent self) { SetAnimofs(self, AnimGorothWalk, 10, GorRun11); GorRun(self); }
    internal static void GorRun9(Ent self) { SetAnimofs(self, AnimGorothWalk, 9, GorRun10); GorRun(self); }
    internal static void GorRun8(Ent self) { SetAnimofs(self, AnimGorothWalk, 8, GorRun9); GorRun(self); }
    internal static void GorRun7(Ent self) { SetAnimofs(self, AnimGorothWalk, 7, GorRun8); GorRun(self); }
    internal static void GorRun6(Ent self) { SetAnimofs(self, AnimGorothWalk, 6, GorRun7); GorRun(self); }
    internal static void GorRun5(Ent self) { SetAnimofs(self, AnimGorothWalk, 5, GorRun6); GorRun(self); }
    internal static void GorRun4(Ent self) { SetAnimofs(self, AnimGorothWalk, 4, GorRun5); GorRun(self); }
    internal static void GorRun3(Ent self) { SetAnimofs(self, AnimGorothWalk, 3, GorRun4); GorRun(self); }
    internal static void GorRun2(Ent self) { SetAnimofs(self, AnimGorothWalk, 2, GorRun3); GorRun(self); }
    internal static void GorRun1(Ent self) { SetAnimofs(self, AnimGorothWalk, 1, GorRun2); GorRun(self); }

    internal static void GorothLavaSplash(Ent self, Vector3 lavapos)
    {
        Vector3 vec = GorRotatePointYaw(self, lavapos, self.Angles.Y);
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
                    Particle(vec + dir * 8, dir * 32, 232, 50);
                    posy += 1;
                }
                posx += 1;
            }
            posz += 1;
        }
    }

    internal static void GorothSmashBoom(Ent self)
    {
        self.GortauntTimer -= 1;
        self.Nextthink = Time + 0.1f;
        if (self.GortauntTimer > 0)
            SetThink(self, GorothSmashBoom);
        else
            SetThink(self, Delete);
        TRadiusDamage(self, self.Owner, 30, DeathType.Goroth, self.Owner);
        float r = Random() * 2 - 1;
        MakeVectors(self.Angles);
        Ent expl = SpawnEntity();
        expl.Origin = self.Origin + r * 32 * v_right;
        SetMovetype(expl, MovetypeToss);
        expl.Velocity = V(0, 0, 200);
        expl.Avelocity = expl.Avelocity with { X = Random() * 600 };
        expl.Avelocity = expl.Avelocity with { Y = Random() * 600 };
        expl.Avelocity = expl.Avelocity with { Z = Random() * 600 };
        SetTouch(expl, null);
        SetModel(expl, "progs/s_explod.spr");
        expl.Solid = SolidNot;
        SetSize(expl, Vector3.Zero, Vector3.Zero);
        expl.Nextthink = Time;
        SetThink(expl, SExplode1);
        TeExplosion(self.Origin);
        TraceLine(self.Origin, self.Origin - V(0, 0, 48), 1, self);
        if (trace_fraction == 1)
        {
            Delete(self);
            return;
        }
    }

    internal static void GorothSmashMissile(Ent self, Vector3 dir, float rmvT)
    {
        Ent gmis = SpawnEntity();
        gmis.Owner = self;
        gmis.Solid = SolidNot;
        gmis.Projectiledeathtype = DeathType.Goroth;
        gmis.Clipgroup = self.Clipgroup;
        SetMovetype(gmis, MovetypeFly);
        gmis.Effects = EfDimlight;
        SetSize(gmis, Vector3.Zero, Vector3.Zero);
        MakeVectors(self.Angles);
        Vector3 org = self.Origin + v_forward * (256 * self.Scale) - V(0, 0, 32);
        SetOrigin(gmis, org);
        gmis.Velocity = dir * 500;
        gmis.Angles = VecToAngles(gmis.Velocity);
        gmis.GortauntTimer = rmvT;
        gmis.Nextthink = Time;
        SetThink(gmis, GorothSmashBoom);
    }

    internal static void GorSmash27(Ent self) { SetAnimofs(self, AnimGorothSmash, 27, GorRun1); }
    internal static void GorSmash26(Ent self) { SetAnimofs(self, AnimGorothSmash, 26, GorSmash27); }
    internal static void GorSmash25(Ent self) { SetAnimofs(self, AnimGorothSmash, 25, GorSmash26); }
    internal static void GorSmash24(Ent self) { SetAnimofs(self, AnimGorothSmash, 24, GorSmash25); }
    internal static void GorSmash23(Ent self) { SetAnimofs(self, AnimGorothSmash, 23, GorSmash24); }
    internal static void GorSmash22(Ent self) { SetAnimofs(self, AnimGorothSmash, 22, GorSmash23); }
    internal static void GorSmash21(Ent self) { SetAnimofs(self, AnimGorothSmash, 21, GorSmash22); }
    internal static void GorSmash20(Ent self) { SetAnimofs(self, AnimGorothSmash, 20, GorSmash21); }
    internal static void GorSmash19(Ent self) { SetAnimofs(self, AnimGorothSmash, 19, GorSmash20); }
    internal static void GorSmash18(Ent self) { SetAnimofs(self, AnimGorothSmash, 18, GorSmash19); }
    internal static void GorSmash17(Ent self) { SetAnimofs(self, AnimGorothSmash, 17, GorSmash18); }

    internal static void GorSmash16(Ent self)
    {
        SetAnimofs(self, AnimGorothSmash, 16, GorSmash17);
        self.Enemy.Punchangle = self.Enemy.Punchangle with { X = -2 };
        TRadiusDamage(self, self, 80 * self.Scale, DeathType.Goroth, self);
        GorothLavaSplash(self, V(454, 18, -40));
        float ang = 0;
        while (ang <= 315)
        {
            Vector3 vec = self.VAngle;
            vec.Y += (ang * self.Scale);
            MakeVectors(vec);
            GorothSmashMissile(self, v_forward, 31);
            ang += 110;
        }
    }

    internal static void GorSmash15(Ent self) { SetAnimofs(self, AnimGorothSmash, 15, GorSmash16); }
    internal static void GorSmash14(Ent self) { SetAnimofs(self, AnimGorothSmash, 14, GorSmash15); }
    internal static void GorSmash13(Ent self) { SetAnimofs(self, AnimGorothSmash, 13, GorSmash14); }
    internal static void GorSmash12(Ent self) { SetAnimofs(self, AnimGorothSmash, 12, GorSmash13); AiCharge(self, 2); }
    internal static void GorSmash11(Ent self) { SetAnimofs(self, AnimGorothSmash, 11, GorSmash12); AiCharge(self, 2); }
    internal static void GorSmash10(Ent self) { SetAnimofs(self, AnimGorothSmash, 10, GorSmash11); AiCharge(self, 2); }
    internal static void GorSmash9(Ent self) { SetAnimofs(self, AnimGorothSmash, 9, GorSmash10); AiCharge(self, 2); }
    internal static void GorSmash8(Ent self) { SetAnimofs(self, AnimGorothSmash, 8, GorSmash9); AiCharge(self, 2); }
    internal static void GorSmash7(Ent self) { SetAnimofs(self, AnimGorothSmash, 7, GorSmash8); AiCharge(self, 2); }
    internal static void GorSmash6(Ent self) { SetAnimofs(self, AnimGorothSmash, 6, GorSmash7); AiCharge(self, 2); }
    internal static void GorSmash5(Ent self) { SetAnimofs(self, AnimGorothSmash, 5, GorSmash6); AiCharge(self, 2); }
    internal static void GorSmash4(Ent self) { SetAnimofs(self, AnimGorothSmash, 4, GorSmash5); AiCharge(self, 2); }
    internal static void GorSmash3(Ent self) { SetAnimofs(self, AnimGorothSmash, 3, GorSmash4); AiCharge(self, 2); }
    internal static void GorSmash2(Ent self) { SetAnimofs(self, AnimGorothSmash, 2, GorSmash3); AiCharge(self, 2); }

    internal static void GorSmash1(Ent self)
    {
        SetAnimofs(self, AnimGorothSmash, 1, GorSmash2);
        if (Time > self.GortauntTimer)
        {
            PlaySound(self, ChVoice, "goroth/gorsmash.wav", 1, AttnNorm);
            self.GortauntTimer = Time + 4;
        }
        AiCharge(self, 2);
    }

    internal static void GorothRockExplode(Ent self) { TeExplosion(self.Origin); BecomeExplosion(self); }
    internal static void Gorrock10(Ent self) { SetAnim(self, 5, GorothRockExplode); TRadiusDamage(self, self.Owner, 20, DeathType.Goroth, self.Owner); }
    internal static void Gorrock9(Ent self) { SetAnim(self, 5, Gorrock10); TRadiusDamage(self, self.Owner, 20, DeathType.Goroth, self.Owner); }
    internal static void Gorrock8(Ent self) { SetAnim(self, 5, Gorrock9); TRadiusDamage(self, self.Owner, 20, DeathType.Goroth, self.Owner); }
    internal static void Gorrock7(Ent self) { SetAnim(self, 5, Gorrock8); TRadiusDamage(self, self.Owner, 20, DeathType.Goroth, self.Owner); }
    internal static void Gorrock6(Ent self) { SetAnim(self, 5, Gorrock7); TRadiusDamage(self, self.Owner, 20, DeathType.Goroth, self.Owner); }
    internal static void Gorrock5(Ent self) { SetAnim(self, 4, Gorrock6); TRadiusDamage(self, self.Owner, 20, DeathType.Goroth, self.Owner); }
    internal static void Gorrock4(Ent self) { SetAnim(self, 3, Gorrock5); }
    internal static void Gorrock3(Ent self) { SetAnim(self, 2, Gorrock4); }
    internal static void Gorrock2(Ent self) { SetAnim(self, 1, Gorrock3); }
    internal static void Gorrock1(Ent self) { SetAnim(self, 0, Gorrock2); PlaySound(self, ChVoice, "goroth/gorrock.wav", 1, AttnNorm); }

    internal static void GorothRock(Ent self)
    {
        Ent rock = SpawnEntity();
        SetMovetype(rock, MovetypeNone);
        rock.Solid = SolidNot;
        SetModel(rock, "progs/gorrock.mdl");
        rock.Scale = self.Scale;
        rock.Owner = self;
        SetSize(rock, V(-48, -48, -24) * rock.Scale, V(48, 48, 192) * rock.Scale);
        Vector3 org = self.Enemy.Origin - V(0, 0, 2048);
        TraceLine(self.Enemy.Origin, org, 1, self.Enemy);
        org = trace_endpos;
        SetOrigin(rock, org);
        rock.Nextthink = Time + 1.5f;
        SetThink(rock, Gorrock1);
    }

    internal static void GorMagic26(Ent self) { SetAnimofs(self, AnimGorothMagic, 26, GorRun1); }
    internal static void GorMagic25(Ent self) { SetAnimofs(self, AnimGorothMagic, 25, GorMagic26); }
    internal static void GorMagic24(Ent self) { SetAnimofs(self, AnimGorothMagic, 24, GorMagic25); }
    internal static void GorMagic23(Ent self) { SetAnimofs(self, AnimGorothMagic, 23, GorMagic24); }
    internal static void GorMagic22(Ent self) { SetAnimofs(self, AnimGorothMagic, 22, GorMagic23); }

    internal static void GorMagic21(Ent self)
    {
        SetAnimofs(self, AnimGorothMagic, 21, GorMagic22);
        self.Enemy.Punchangle = self.Enemy.Punchangle with { X = -2 };
        TRadiusDamage(self, self, 120, DeathType.Goroth, self);
        GorothLavaSplash(self, V(454, 0, -40));
        float ang = -15;
        while (ang <= 15)
        {
            Vector3 vec = QcAim(self, 500);
            vec.Y += ang;
            GorothSmashMissile(self, vec, 31);
            ang += 5;
        }
    }

    internal static void GorMagic20(Ent self) { SetAnimofs(self, AnimGorothMagic, 20, GorMagic21); AiCharge(self, 2); }
    internal static void GorMagic19(Ent self) { SetAnimofs(self, AnimGorothMagic, 19, GorMagic20); AiCharge(self, 2); }
    internal static void GorMagic18(Ent self) { SetAnimofs(self, AnimGorothMagic, 18, GorMagic19); AiCharge(self, 2); }
    internal static void GorMagic17(Ent self) { SetAnimofs(self, AnimGorothMagic, 17, GorMagic18); AiCharge(self, 2); }
    internal static void GorMagic16(Ent self) { SetAnimofs(self, AnimGorothMagic, 16, GorMagic17); GorothRock(self); }
    internal static void GorMagic15(Ent self) { SetAnimofs(self, AnimGorothMagic, 15, GorMagic16); }
    internal static void GorMagic14(Ent self) { SetAnimofs(self, AnimGorothMagic, 14, GorMagic15); GorothRock(self); }
    internal static void GorMagic13(Ent self) { SetAnimofs(self, AnimGorothMagic, 13, GorMagic14); }
    internal static void GorMagic12(Ent self) { SetAnimofs(self, AnimGorothMagic, 12, GorMagic13); GorothRock(self); }
    internal static void GorMagic11(Ent self) { SetAnimofs(self, AnimGorothMagic, 11, GorMagic12); }
    internal static void GorMagic10(Ent self) { SetAnimofs(self, AnimGorothMagic, 10, GorMagic11); }
    internal static void GorMagic9(Ent self) { SetAnimofs(self, AnimGorothMagic, 9, GorMagic10); }
    internal static void GorMagic8(Ent self) { SetAnimofs(self, AnimGorothMagic, 8, GorMagic9); }
    internal static void GorMagic7(Ent self) { SetAnimofs(self, AnimGorothMagic, 7, GorMagic8); }
    internal static void GorMagic6(Ent self) { SetAnimofs(self, AnimGorothMagic, 6, GorMagic7); }
    internal static void GorMagic5(Ent self) { SetAnimofs(self, AnimGorothMagic, 5, GorMagic6); }
    internal static void GorMagic4(Ent self) { SetAnimofs(self, AnimGorothMagic, 4, GorMagic5); }
    internal static void GorMagic3(Ent self) { SetAnimofs(self, AnimGorothMagic, 3, GorMagic4); }
    internal static void GorMagic2(Ent self) { SetAnimofs(self, AnimGorothMagic, 2, GorMagic3); }

    internal static void GorMagic1(Ent self)
    {
        SetAnimofs(self, AnimGorothMagic, 1, GorMagic2);
        if (Time > self.GortauntTimer)
        {
            PlaySound(self, ChVoice, "goroth/gormagic.wav", 1, AttnNorm);
            self.GortauntTimer = Time + 5;
        }
    }

    internal static void GorBall20(Ent self) { SetAnimofs(self, AnimGorothBall, 20, GorRun1); }
    internal static void GorBall19(Ent self) { SetAnimofs(self, AnimGorothBall, 19, GorBall20); }
    internal static void GorBall18(Ent self) { SetAnimofs(self, AnimGorothBall, 18, GorBall19); }
    internal static void GorBall17(Ent self) { SetAnimofs(self, AnimGorothBall, 17, GorBall18); }
    internal static void GorBall16(Ent self) { SetAnimofs(self, AnimGorothBall, 16, GorBall17); }
    internal static void GorBall15(Ent self) { SetAnimofs(self, AnimGorothBall, 15, GorBall16); AiFace(self); }
    internal static void GorBall14(Ent self) { SetAnimofs(self, AnimGorothBall, 14, GorBall15); AiFace(self); }

    internal static void GorBall13(Ent self)
    {
        SetAnimofs(self, AnimGorothBall, 13, GorBall14);
        if (Time > self.GortauntTimer)
            GorothTaunt(self);
        AiFace(self);
    }

    internal static void GorBall12(Ent self) { SetAnimofs(self, AnimGorothBall, 12, GorBall13); AiFace(self); }
    internal static void GorBall11(Ent self) { SetAnimofs(self, AnimGorothBall, 11, GorBall12); AiFace(self); }
    internal static void GorBall10(Ent self) { SetAnimofs(self, AnimGorothBall, 10, GorBall11); AiFace(self); }
    internal static void GorBall9(Ent self) { SetAnimofs(self, AnimGorothBall, 9, GorBall10); AiFace(self); }
    internal static void GorBall8(Ent self) { SetAnimofs(self, AnimGorothBall, 8, GorBall9); AiFace(self); }
    internal static void GorBall7(Ent self) { SetAnimofs(self, AnimGorothBall, 7, GorBall8); AiFace(self); }

    internal static void GorBall6(Ent self)
    {
        SetAnimofs(self, AnimGorothBall, 6, GorBall7);
        AiFace(self);
        Vector3 org = GorRotatePointYaw(self, V(466, 118, 286), self.Angles.Y);
        org += self.Origin;
        Vector3 vec = Normalize(self.Enemy.Origin - org);
        Ent newmis = LaunchSpike(self, org, vec);
        newmis.Projectiledeathtype = DeathType.Goroth;
        SetModel(newmis, "progs/gorball.mdl");
        newmis.Scale = self.Scale;
        newmis.Avelocity = V(200, 100, 300);
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Velocity = vec * (666 * newmis.Scale);
        SetTouch(newmis, MissileTouch);
        newmis.Effects = EfDimlight;
        PlaySound(self, ChWeaponSingle, "boss1/throw.wav", 1, AttnNorm);
    }

    internal static void GorBall5(Ent self) { SetAnimofs(self, AnimGorothBall, 5, GorBall6); AiFace(self); }
    internal static void GorBall4(Ent self) { SetAnimofs(self, AnimGorothBall, 4, GorBall5); GorothLavaSplash(self, V(-88, 87, 430)); AiFace(self); }
    internal static void GorBall3(Ent self) { SetAnimofs(self, AnimGorothBall, 3, GorBall4); AiFace(self); }
    internal static void GorBall2(Ent self) { SetAnimofs(self, AnimGorothBall, 2, GorBall3); AiFace(self); }

    internal static void GorBall1(Ent self)
    {
        SetAnimofs(self, AnimGorothBall, 1, GorBall2);
        if (Time > self.GortauntTimer)
        {
            PlaySound(self, ChVoice, "goroth/gorsmash.wav", 1, AttnNorm);
            self.GortauntTimer = Time + 4;
        }
    }

    internal static void GorothAttack(Ent self)
    {
        float r = Random();
        if (r < 0.33f)
            GorMagic1(self);
        else if (r < 0.66f)
            GorSmash1(self);
        else
            GorBall1(self);
    }

    internal static void GorPain(Ent self, Ent attacker, float damage, string deathtype) { }

    internal static void GorGib(Ent self, Ent inflictor)
    {
        PlaySound(self, ChanBody, "boss2/pop2.wav", 1, AttnNorm);
        Broadcast("goroth_gibsplash", self.Origin, self.Scale, CompressShortVector(Normalize(self.Origin - inflictor.Origin)), CompressShortVector(inflictor.Velocity));
        TeLavasplash(self.Origin - V(320, 0, 256));
    }

    internal static void GorGibthink(Ent self) { GorGib(self, self); Delete(self); }
    internal static void GorDeath21(Ent self) { SetAnimofs(self, AnimGorothDeath, 21, GorGibthink); }
    internal static void GorDeath20(Ent self) { SetAnimofs(self, AnimGorothDeath, 20, GorDeath21); }
    internal static void GorDeath19(Ent self) { SetAnimofs(self, AnimGorothDeath, 19, GorDeath20); }
    internal static void GorDeath18(Ent self) { SetAnimofs(self, AnimGorothDeath, 18, GorDeath19); }
    internal static void GorDeath17(Ent self) { SetAnimofs(self, AnimGorothDeath, 17, GorDeath18); }
    internal static void GorDeath16(Ent self) { SetAnimofs(self, AnimGorothDeath, 16, GorDeath17); }
    internal static void GorDeath15(Ent self) { SetAnimofs(self, AnimGorothDeath, 15, GorDeath16); }
    internal static void GorDeath14(Ent self) { SetAnimofs(self, AnimGorothDeath, 14, GorDeath15); }
    internal static void GorDeath13(Ent self) { SetAnimofs(self, AnimGorothDeath, 13, GorDeath14); }
    internal static void GorDeath12(Ent self) { SetAnimofs(self, AnimGorothDeath, 12, GorDeath13); }
    internal static void GorDeath11(Ent self) { SetAnimofs(self, AnimGorothDeath, 11, GorDeath12); }
    internal static void GorDeath10(Ent self) { SetAnimofs(self, AnimGorothDeath, 10, GorDeath11); }
    internal static void GorDeath9(Ent self) { SetAnimofs(self, AnimGorothDeath, 9, GorDeath10); }
    internal static void GorDeath8(Ent self) { SetAnimofs(self, AnimGorothDeath, 8, GorDeath9); }
    internal static void GorDeath7(Ent self) { SetAnimofs(self, AnimGorothDeath, 7, GorDeath8); }
    internal static void GorDeath6(Ent self) { SetAnimofs(self, AnimGorothDeath, 6, GorDeath7); }
    internal static void GorDeath5(Ent self) { SetAnimofs(self, AnimGorothDeath, 5, GorDeath6); }
    internal static void GorDeath4(Ent self) { SetAnimofs(self, AnimGorothDeath, 4, GorDeath5); }
    internal static void GorDeath3(Ent self) { SetAnimofs(self, AnimGorothDeath, 3, GorDeath4); }
    internal static void GorDeath2(Ent self) { SetAnimofs(self, AnimGorothDeath, 2, GorDeath3); }

    internal static void GorDeath1(Ent self)
    {
        SetAnimofs(self, AnimGorothDeath, 1, GorDeath2);
        PlaySound(self, ChVoice, "goroth/gordie.wav", 1, AttnNorm);
        self.Solid = SolidNot;
    }

    internal static void GorDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                GorGib(self, inflictor);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        GorDeath1(self);
    }

    internal static void GorWake(Ent self, Ent actor, Ent trigger)
    {
        PlaySound(self, ChVoice, "goroth/gorwake.wav", 1, AttnNorm);
        self.GortauntTimer = Time + 10;
        self.Enemy = actor;
    }

    internal static void SpawnMonsterGoroth(Ent self) { MonsterStart(self, true, Monsters.Goroth); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 2000;
        actor.Gibhealth = -150;
        if (GameType == GametypeHorde || GameType == GametypeTd || actor.Charmed)
            actor.Scale = 0.18f;
        else if (actor.Scale == 0)
            actor.Scale = 0.75f;
        actor.ThStand = GorStand1;
        actor.ThWalk = GorWalk1;
        actor.ThRun = GorRun1;
        actor.ThDie = GorDie;
        actor.ThMelee = GorothAttack;
        actor.ThMissile = GorothAttack;
        actor.ThPain = GorPain;
        actor.Use = GorWake;
        SetSize(actor, self.Mins * actor.Scale, self.Maxs * actor.Scale);
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "goroth/gorwake.wav", 1, AttnNorm);
        return true;
    }
}
