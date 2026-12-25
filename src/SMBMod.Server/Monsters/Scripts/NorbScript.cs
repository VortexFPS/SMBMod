#nullable disable warnings
// Converted from common/monsters/monster/norb.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class NorbScript
{
    internal const int AnimNorbStand = 0;
    internal const int AnimNorbWalk = 21;
    internal const int AnimNorbRun = 33;
    internal const int AnimNorbBckrun = 42;
    internal const int AnimNorbRoll = 51;
    internal const int AnimNorbSneak = 62;
    internal const int AnimNorbJump = 70;
    internal const int AnimNorbDie = 94;
    internal const int AnimNorbDiea = 127;
    internal const int AnimNorbDieb = 157;

    internal static void OrbTouch(Ent self, Ent toucher)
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
            TDamage(toucher, self, self.Owner, 10, self.Projectiledeathtype);
        else
            TeGunshot(org);
        Delete(self);
    }

    internal static Ent OrbLaunch(Ent self, Vector3 org, Vector3 vec)
    {
        if (self.Monsterdef == Monsters.Norb)
            PlaySound(self, ChWeaponSingle, "enforcer/enfire.wav", 1, AttnNorm);
        Vector3 vec2 = Normalize(vec);
        Ent newmis = SpawnEntity("enforcer_laser");
        newmis.Flags = FlProjectile;
        newmis.Owner = self;
        newmis.Projectiledeathtype = DeathType.Norb;
        newmis.Clipgroup = self.Clipgroup;
        SetMovetype(newmis, MovetypeFly);
        newmis.Solid = SolidBbox;
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        SetOrigin(newmis, org);
        newmis.Velocity = vec2 * 600;
        newmis.Angles = VecToAngles(newmis.Velocity);
        newmis.Nextthink = Time + 5;
        SetThink(newmis, Delete);
        SetTouch(newmis, OrbTouch);
        Push(Lists.Projectiles, newmis);
        CsqcProjectile(newmis, true, QuakeProjectileId.Laser, true);
        return newmis;
    }

    internal static void OrbFire(Ent self)
    {
        self.Effects |= EfMuzzleflash;
        FixedMakeVectors(self.Angles);
        Vector3 org = self.Origin + V(0, 0, 16);
        OrbLaunch(self, org, self.Enemy.Origin - self.Origin);
    }

    internal static void OrbStand1(Ent self)
    {
        if (self.Walkframe == 0 && Random() < 0.2f)
            PlaySound(self, ChVoice, "orb/sight2.wav", 1, AttnIdle);
        self.Walkframe += 1;
        if (self.Walkframe >= 21)
            self.Walkframe = 0;
        SetAnimofs(self, AnimNorbStand, self.Walkframe + 1, OrbStand1);
        AiStand(self);
    }

    internal static void OrbWalk12(Ent self) { SetAnimofs(self, AnimNorbWalk, 12, OrbWalk1); AiWalk(self, 2); }
    internal static void OrbWalk11(Ent self) { SetAnimofs(self, AnimNorbWalk, 11, OrbWalk12); AiWalk(self, 2); }
    internal static void OrbWalk10(Ent self) { SetAnimofs(self, AnimNorbWalk, 10, OrbWalk11); AiWalk(self, 3); }
    internal static void OrbWalk9(Ent self) { SetAnimofs(self, AnimNorbWalk, 9, OrbWalk10); AiWalk(self, 3); }
    internal static void OrbWalk8(Ent self) { SetAnimofs(self, AnimNorbWalk, 8, OrbWalk9); AiWalk(self, 4); }
    internal static void OrbWalk7(Ent self) { SetAnimofs(self, AnimNorbWalk, 7, OrbWalk8); AiWalk(self, 3); }
    internal static void OrbWalk6(Ent self) { SetAnimofs(self, AnimNorbWalk, 6, OrbWalk7); AiWalk(self, 2); }
    internal static void OrbWalk5(Ent self) { SetAnimofs(self, AnimNorbWalk, 5, OrbWalk6); AiWalk(self, 3); }
    internal static void OrbWalk4(Ent self) { SetAnimofs(self, AnimNorbWalk, 4, OrbWalk5); AiWalk(self, 4); }
    internal static void OrbWalk3(Ent self) { SetAnimofs(self, AnimNorbWalk, 3, OrbWalk4); AiWalk(self, 5); }
    internal static void OrbWalk2(Ent self) { SetAnimofs(self, AnimNorbWalk, 2, OrbWalk3); AiWalk(self, 4); }

    internal static void OrbWalk1(Ent self)
    {
        SetAnimofs(self, AnimNorbWalk, 1, OrbWalk2);
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "orb/idle1.wav", 1, AttnIdle);
        AiWalk(self, 3);
    }

    internal static void OrbRun9(Ent self) { SetAnimofs(self, AnimNorbRun, 9, OrbRun1); AiRun(self, 9); }
    internal static void OrbRun8(Ent self) { SetAnimofs(self, AnimNorbRun, 8, OrbRun9); AiRun(self, 14); }
    internal static void OrbRun7(Ent self) { SetAnimofs(self, AnimNorbRun, 7, OrbRun8); AiRun(self, 20); }
    internal static void OrbRun6(Ent self) { SetAnimofs(self, AnimNorbRun, 6, OrbRun7); AiRun(self, 14); }
    internal static void OrbRun5(Ent self) { SetAnimofs(self, AnimNorbRun, 5, OrbRun6); AiRun(self, 9); }
    internal static void OrbRun4(Ent self) { SetAnimofs(self, AnimNorbRun, 4, OrbRun5); AiRun(self, 7); }
    internal static void OrbRun3(Ent self) { SetAnimofs(self, AnimNorbRun, 3, OrbRun4); AiRun(self, 9); }
    internal static void OrbRun2(Ent self) { SetAnimofs(self, AnimNorbRun, 2, OrbRun3); AiRun(self, 13); }

    internal static void OrbRun1(Ent self)
    {
        SetAnimofs(self, AnimNorbRun, 1, OrbRun2);
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "orb/sight4.wav", 1, AttnIdle);
        AiRun(self, 20);
    }

    internal static void OrbBkrun5(Ent self) { SetAnimofs(self, AnimNorbBckrun, 5, OrbRun1); AiPain(self, 4); }
    internal static void OrbBkrun4(Ent self) { SetAnimofs(self, AnimNorbBckrun, 4, OrbBkrun5); AiPain(self, 5); }
    internal static void OrbBkrun3(Ent self) { SetAnimofs(self, AnimNorbBckrun, 3, OrbBkrun4); AiPain(self, 8); }
    internal static void OrbBkrun2(Ent self) { SetAnimofs(self, AnimNorbBckrun, 2, OrbBkrun3); AiPain(self, 5); }
    internal static void OrbBkrun1(Ent self) { SetAnimofs(self, AnimNorbBckrun, 1, OrbBkrun2); AiPain(self, 4); }
    internal static void OrbBckrun9(Ent self) { SetAnimofs(self, AnimNorbBckrun, 9, OrbRun1); AiFace(self); }
    internal static void OrbBckrun8(Ent self) { SetAnimofs(self, AnimNorbBckrun, 8, OrbBckrun9); AiPain(self, 8); }
    internal static void OrbBckrun7(Ent self) { SetAnimofs(self, AnimNorbBckrun, 7, OrbBckrun8); AiPain(self, 16); }
    internal static void OrbBckrun6(Ent self) { SetAnimofs(self, AnimNorbBckrun, 6, OrbBckrun7); AiPain(self, 10); }
    internal static void OrbBckrun5(Ent self) { SetAnimofs(self, AnimNorbBckrun, 5, OrbBckrun6); AiPain(self, 8); }
    internal static void OrbBckrun4(Ent self) { SetAnimofs(self, AnimNorbBckrun, 4, OrbBckrun5); AiPain(self, 10); }
    internal static void OrbBckrun3(Ent self) { SetAnimofs(self, AnimNorbBckrun, 3, OrbBckrun4); AiPain(self, 16); }
    internal static void OrbBckrun2(Ent self) { SetAnimofs(self, AnimNorbBckrun, 2, OrbBckrun3); AiPain(self, 10); }
    internal static void OrbBckrun1(Ent self) { SetAnimofs(self, AnimNorbBckrun, 1, OrbBckrun2); AiPain(self, 8); }
    internal static void OrbRoll11(Ent self) { SetAnimofs(self, AnimNorbRoll, 11, OrbRun1); AiPainforward(self, 7); }
    internal static void OrbRoll10(Ent self) { SetAnimofs(self, AnimNorbRoll, 10, OrbRoll11); AiPainforward(self, 6); }
    internal static void OrbRoll9(Ent self) { SetAnimofs(self, AnimNorbRoll, 9, OrbRoll10); AiPainforward(self, 8); }
    internal static void OrbRoll8(Ent self) { SetAnimofs(self, AnimNorbRoll, 8, OrbRoll9); AiPainforward(self, 10); }
    internal static void OrbRoll7(Ent self) { SetAnimofs(self, AnimNorbRoll, 7, OrbRoll8); AiPainforward(self, 12); }
    internal static void OrbRoll6(Ent self) { SetAnimofs(self, AnimNorbRoll, 6, OrbRoll7); AiPainforward(self, 14); }
    internal static void OrbRoll5(Ent self) { SetAnimofs(self, AnimNorbRoll, 5, OrbRoll6); AiPainforward(self, 18); }
    internal static void OrbRoll4(Ent self) { SetAnimofs(self, AnimNorbRoll, 4, OrbRoll5); AiPainforward(self, 16); }
    internal static void OrbRoll3(Ent self) { SetAnimofs(self, AnimNorbRoll, 3, OrbRoll4); AiPainforward(self, 14); }
    internal static void OrbRoll2(Ent self) { SetAnimofs(self, AnimNorbRoll, 2, OrbRoll3); AiPainforward(self, 12); }
    internal static void OrbRoll1(Ent self) { SetAnimofs(self, AnimNorbRoll, 1, OrbRoll2); AiPainforward(self, 8); }

    internal static void OrbPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        float r = Random();
        if (r < 0.33f)
            PlaySound(self, ChVoice, "orb/pain1.wav", 1, AttnNorm);
        else if (r < 0.66f)
            PlaySound(self, ChVoice, "orb/pain2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "orb/pain3.wav", 1, AttnNorm);
        if (r < 0.4f)
        {
            self.PainFinished = Time + 1;
            SetThink(self, OrbBkrun1);
            self.Nextthink = Time;
        }
        else if (r < 0.7f)
        {
            self.PainFinished = Time + 1;
            SetThink(self, OrbBckrun1);
            self.Nextthink = Time;
        }
        else
        {
            self.PainFinished = Time + 1;
            SetThink(self, OrbRoll1);
            self.Nextthink = Time;
        }
    }

    internal static void OrbSneak8(Ent self) { SetAnimofs(self, AnimNorbSneak, 8, OrbRun1); AiFace(self); }
    internal static void OrbSneak7(Ent self) { SetAnimofs(self, AnimNorbSneak, 7, OrbSneak8); OrbFire(self); self.Effects |= EfMuzzleflash; }
    internal static void OrbSneak6(Ent self) { SetAnimofs(self, AnimNorbSneak, 6, OrbSneak7); AiFace(self); }
    internal static void OrbSneak5(Ent self) { SetAnimofs(self, AnimNorbSneak, 5, OrbSneak6); AiFace(self); }
    internal static void OrbSneak4(Ent self) { SetAnimofs(self, AnimNorbSneak, 4, OrbSneak5); OrbFire(self); self.Effects |= EfMuzzleflash; }
    internal static void OrbSneak3(Ent self) { SetAnimofs(self, AnimNorbSneak, 3, OrbSneak4); AiFace(self); }
    internal static void OrbSneak2(Ent self) { SetAnimofs(self, AnimNorbSneak, 2, OrbSneak3); AiFace(self); }
    internal static void OrbSneak1(Ent self) { SetAnimofs(self, AnimNorbSneak, 1, OrbSneak2); AiFace(self); }
    internal static void OrbRunatk9(Ent self) { SetAnimofs(self, AnimNorbRun, 9, OrbRun1); AiFace(self); }
    internal static void OrbRunatk8(Ent self) { SetAnimofs(self, AnimNorbRun, 8, OrbRunatk9); OrbFire(self); self.Effects |= EfMuzzleflash; }
    internal static void OrbRunatk7(Ent self) { SetAnimofs(self, AnimNorbRun, 7, OrbRunatk8); AiFace(self); }
    internal static void OrbRunatk6(Ent self) { SetAnimofs(self, AnimNorbRun, 6, OrbRunatk7); AiFace(self); }
    internal static void OrbRunatk5(Ent self) { SetAnimofs(self, AnimNorbRun, 5, OrbRunatk6); AiFace(self); }
    internal static void OrbRunatk4(Ent self) { SetAnimofs(self, AnimNorbRun, 4, OrbRunatk5); OrbFire(self); self.Effects |= EfMuzzleflash; }
    internal static void OrbRunatk3(Ent self) { SetAnimofs(self, AnimNorbRun, 3, OrbRunatk4); AiFace(self); }
    internal static void OrbRunatk2(Ent self) { SetAnimofs(self, AnimNorbRun, 2, OrbRunatk3); AiFace(self); }

    internal static void OrbRunatk1(Ent self)
    {
        SetAnimofs(self, AnimNorbRun, 1, OrbRunatk2);
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "orb/sight4.wav", 1, AttnIdle);
        AiFace(self);
    }

    internal static void OrbAttack(Ent self)
    {
        float r = Random();
        if (r < 0.65f)
            OrbSneak1(self);
        else
        {
            if (r < 0.90f)
                OrbRunatk1(self);
            else
                OrbJump1(self);
        }
    }

    internal static void OrbJumpTouch(Ent self, Ent toucher)
    {
        if (self.Health <= 0 || (self.Takedamage == 0))
            return;
        if (toucher.Takedamage != 0 && self.AttackFinished < Time)
        {
            if (VLen(self.Velocity) > 400)
            {
                float ldmg = 20 + 10 * Random();
                TDamage(toucher, self, self, ldmg, DeathType.Norb);
                self.AttackFinished = Time + 0.5f;
            }
        }
        if (!TCheckbottom(self))
        {
            if (IsOnGround(self) && self.Exptime == 0)
            {
                SetTouch(self, null);
                SetThink(self, OrbJump1);
                self.Nextthink = Time + 0.1f;
            }
            return;
        }
    }

    internal static void OrbJump24(Ent self) { SetAnimofs(self, AnimNorbJump, 24, OrbRun1); AiFace(self); }
    internal static void OrbJump23(Ent self) { SetAnimofs(self, AnimNorbJump, 23, OrbJump24); AiFace(self); }
    internal static void OrbJump22(Ent self) { SetAnimofs(self, AnimNorbJump, 22, OrbJump23); AiFace(self); }
    internal static void OrbJump21(Ent self) { SetAnimofs(self, AnimNorbJump, 21, OrbJump22); AiFace(self); }
    internal static void OrbJump20(Ent self) { SetAnimofs(self, AnimNorbJump, 20, OrbJump21); AiFace(self); }
    internal static void OrbJump19(Ent self) { SetAnimofs(self, AnimNorbJump, 19, OrbJump20); AiFace(self); }
    internal static void OrbJump18(Ent self) { SetAnimofs(self, AnimNorbJump, 18, OrbJump19); AiFace(self); }
    internal static void OrbJump17(Ent self) { SetAnimofs(self, AnimNorbJump, 17, OrbJump18); AiFace(self); }
    internal static void OrbJump16(Ent self) { SetAnimofs(self, AnimNorbJump, 16, OrbJump17); AiFace(self); }
    internal static void OrbJump15(Ent self) { SetAnimofs(self, AnimNorbJump, 15, OrbJump16); AiFace(self); }
    internal static void OrbJump14(Ent self) { SetAnimofs(self, AnimNorbJump, 14, OrbJump15); AiFace(self); }
    internal static void OrbJump13(Ent self) { SetAnimofs(self, AnimNorbJump, 13, OrbJump14); AiFace(self); }
    internal static void OrbJump12(Ent self) { SetAnimofs(self, AnimNorbJump, 12, OrbJump13); AiFace(self); }
    internal static void OrbJump11(Ent self) { SetAnimofs(self, AnimNorbJump, 11, OrbJump12); AiFace(self); }

    internal static void OrbJump10(Ent self)
    {
        SetAnimofs(self, AnimNorbJump, 10, OrbJump1);
        if (self.Exptime != 0)
            return;
        if (IsOnGround(self))
        {
            SetTouch(self, null);
            SetThink(self, OrbJump11);
            return;
        }
        SetThink(self, OrbJump1);
    }

    internal static void OrbJump9(Ent self) { SetAnimofs(self, AnimNorbJump, 9, OrbJump10); AiFace(self); }
    internal static void OrbJump8(Ent self) { SetAnimofs(self, AnimNorbJump, 8, OrbJump9); AiFace(self); }
    internal static void OrbJump7(Ent self) { SetAnimofs(self, AnimNorbJump, 7, OrbJump8); AiFace(self); }
    internal static void OrbJump6(Ent self) { SetAnimofs(self, AnimNorbJump, 6, OrbJump7); AiFace(self); }

    internal static void OrbJump5(Ent self)
    {
        SetAnimofs(self, AnimNorbJump, 5, OrbJump6);
        AiFace(self);
        SetTouch(self, OrbJumpTouch);
        MakeVectors(self.Angles);
        self.Origin = self.Origin with { Z = self.Origin.Z + 1 };
        self.Velocity = v_forward * 200 + V(0, 0, 200);
        UnsetOnGround(self);
    }

    internal static void OrbJump4(Ent self) { SetAnimofs(self, AnimNorbJump, 4, OrbJump5); AiFace(self); }
    internal static void OrbJump3(Ent self) { SetAnimofs(self, AnimNorbJump, 3, OrbJump4); AiFace(self); }
    internal static void OrbJump2(Ent self) { SetAnimofs(self, AnimNorbJump, 2, OrbJump3); AiFace(self); }

    internal static void OrbJump1(Ent self)
    {
        SetAnimofs(self, AnimNorbJump, 1, OrbJump2);
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "orb/sight1.wav", 1, AttnIdle);
        AiFace(self);
    }

    internal static void OrbDie33(Ent self) { SetAnimofs(self, AnimNorbDie, 33, OrbDie33); CorpseThink(self); }
    internal static void OrbDie32(Ent self) { SetAnimofs(self, AnimNorbDie, 32, OrbDie33); }
    internal static void OrbDie31(Ent self) { SetAnimofs(self, AnimNorbDie, 31, OrbDie32); }
    internal static void OrbDie30(Ent self) { SetAnimofs(self, AnimNorbDie, 30, OrbDie31); }
    internal static void OrbDie29(Ent self) { SetAnimofs(self, AnimNorbDie, 29, OrbDie30); }
    internal static void OrbDie28(Ent self) { SetAnimofs(self, AnimNorbDie, 28, OrbDie29); }
    internal static void OrbDie27(Ent self) { SetAnimofs(self, AnimNorbDie, 27, OrbDie28); }
    internal static void OrbDie26(Ent self) { SetAnimofs(self, AnimNorbDie, 26, OrbDie27); }
    internal static void OrbDie25(Ent self) { SetAnimofs(self, AnimNorbDie, 25, OrbDie26); }
    internal static void OrbDie24(Ent self) { SetAnimofs(self, AnimNorbDie, 24, OrbDie25); }
    internal static void OrbDie23(Ent self) { SetAnimofs(self, AnimNorbDie, 23, OrbDie24); }
    internal static void OrbDie22(Ent self) { SetAnimofs(self, AnimNorbDie, 22, OrbDie23); }
    internal static void OrbDie21(Ent self) { SetAnimofs(self, AnimNorbDie, 21, OrbDie22); }
    internal static void OrbDie20(Ent self) { SetAnimofs(self, AnimNorbDie, 20, OrbDie21); }
    internal static void OrbDie19(Ent self) { SetAnimofs(self, AnimNorbDie, 19, OrbDie20); }
    internal static void OrbDie18(Ent self) { SetAnimofs(self, AnimNorbDie, 18, OrbDie19); }
    internal static void OrbDie17(Ent self) { SetAnimofs(self, AnimNorbDie, 17, OrbDie18); }
    internal static void OrbDie16(Ent self) { SetAnimofs(self, AnimNorbDie, 16, OrbDie17); }
    internal static void OrbDie15(Ent self) { SetAnimofs(self, AnimNorbDie, 15, OrbDie16); }
    internal static void OrbDie14(Ent self) { SetAnimofs(self, AnimNorbDie, 14, OrbDie15); }
    internal static void OrbDie13(Ent self) { SetAnimofs(self, AnimNorbDie, 13, OrbDie14); }
    internal static void OrbDie12(Ent self) { SetAnimofs(self, AnimNorbDie, 12, OrbDie13); }
    internal static void OrbDie11(Ent self) { SetAnimofs(self, AnimNorbDie, 11, OrbDie12); }
    internal static void OrbDie10(Ent self) { SetAnimofs(self, AnimNorbDie, 10, OrbDie11); }
    internal static void OrbDie9(Ent self) { SetAnimofs(self, AnimNorbDie, 9, OrbDie10); }
    internal static void OrbDie8(Ent self) { SetAnimofs(self, AnimNorbDie, 8, OrbDie9); }
    internal static void OrbDie7(Ent self) { SetAnimofs(self, AnimNorbDie, 7, OrbDie8); }
    internal static void OrbDie6(Ent self) { SetAnimofs(self, AnimNorbDie, 6, OrbDie7); }
    internal static void OrbDie5(Ent self) { SetAnimofs(self, AnimNorbDie, 5, OrbDie6); }
    internal static void OrbDie4(Ent self) { SetAnimofs(self, AnimNorbDie, 4, OrbDie5); }
    internal static void OrbDie3(Ent self) { SetAnimofs(self, AnimNorbDie, 3, OrbDie4); }
    internal static void OrbDie2(Ent self) { SetAnimofs(self, AnimNorbDie, 2, OrbDie3); }
    internal static void OrbDie1(Ent self) { SetAnimofs(self, AnimNorbDie, 1, OrbDie2); self.Solid = SolidNot; }
    internal static void OrbDiea30(Ent self) { SetAnimofs(self, AnimNorbDiea, 30, OrbDiea30); CorpseThink(self); }
    internal static void OrbDiea29(Ent self) { SetAnimofs(self, AnimNorbDiea, 29, OrbDiea30); }
    internal static void OrbDiea28(Ent self) { SetAnimofs(self, AnimNorbDiea, 28, OrbDiea29); }
    internal static void OrbDiea27(Ent self) { SetAnimofs(self, AnimNorbDiea, 27, OrbDiea28); }
    internal static void OrbDiea26(Ent self) { SetAnimofs(self, AnimNorbDiea, 26, OrbDiea27); }
    internal static void OrbDiea25(Ent self) { SetAnimofs(self, AnimNorbDiea, 25, OrbDiea26); }
    internal static void OrbDiea24(Ent self) { SetAnimofs(self, AnimNorbDiea, 24, OrbDiea25); }
    internal static void OrbDiea23(Ent self) { SetAnimofs(self, AnimNorbDiea, 23, OrbDiea24); }
    internal static void OrbDiea22(Ent self) { SetAnimofs(self, AnimNorbDiea, 22, OrbDiea23); }
    internal static void OrbDiea21(Ent self) { SetAnimofs(self, AnimNorbDiea, 21, OrbDiea22); }
    internal static void OrbDiea20(Ent self) { SetAnimofs(self, AnimNorbDiea, 20, OrbDiea21); }
    internal static void OrbDiea19(Ent self) { SetAnimofs(self, AnimNorbDiea, 19, OrbDiea20); }
    internal static void OrbDiea18(Ent self) { SetAnimofs(self, AnimNorbDiea, 18, OrbDiea19); }
    internal static void OrbDiea17(Ent self) { SetAnimofs(self, AnimNorbDiea, 17, OrbDiea18); }
    internal static void OrbDiea16(Ent self) { SetAnimofs(self, AnimNorbDiea, 16, OrbDiea17); }
    internal static void OrbDiea15(Ent self) { SetAnimofs(self, AnimNorbDiea, 15, OrbDiea16); }
    internal static void OrbDiea14(Ent self) { SetAnimofs(self, AnimNorbDiea, 14, OrbDiea15); }
    internal static void OrbDiea13(Ent self) { SetAnimofs(self, AnimNorbDiea, 13, OrbDiea14); }
    internal static void OrbDiea12(Ent self) { SetAnimofs(self, AnimNorbDiea, 12, OrbDiea13); }
    internal static void OrbDiea11(Ent self) { SetAnimofs(self, AnimNorbDiea, 11, OrbDiea12); }
    internal static void OrbDiea10(Ent self) { SetAnimofs(self, AnimNorbDiea, 10, OrbDiea11); }
    internal static void OrbDiea9(Ent self) { SetAnimofs(self, AnimNorbDiea, 9, OrbDiea10); }
    internal static void OrbDiea8(Ent self) { SetAnimofs(self, AnimNorbDiea, 8, OrbDiea9); }
    internal static void OrbDiea7(Ent self) { SetAnimofs(self, AnimNorbDiea, 7, OrbDiea8); }
    internal static void OrbDiea6(Ent self) { SetAnimofs(self, AnimNorbDiea, 6, OrbDiea7); }
    internal static void OrbDiea5(Ent self) { SetAnimofs(self, AnimNorbDiea, 5, OrbDiea6); }
    internal static void OrbDiea4(Ent self) { SetAnimofs(self, AnimNorbDiea, 4, OrbDiea5); }
    internal static void OrbDiea3(Ent self) { SetAnimofs(self, AnimNorbDiea, 3, OrbDiea4); }
    internal static void OrbDiea2(Ent self) { SetAnimofs(self, AnimNorbDiea, 2, OrbDiea3); }
    internal static void OrbDiea1(Ent self) { SetAnimofs(self, AnimNorbDiea, 1, OrbDiea2); self.Solid = SolidNot; }
    internal static void OrbDieb30(Ent self) { SetAnimofs(self, AnimNorbDieb, 30, OrbDieb30); CorpseThink(self); }
    internal static void OrbDieb29(Ent self) { SetAnimofs(self, AnimNorbDieb, 29, OrbDieb30); }
    internal static void OrbDieb28(Ent self) { SetAnimofs(self, AnimNorbDieb, 28, OrbDieb29); }
    internal static void OrbDieb27(Ent self) { SetAnimofs(self, AnimNorbDieb, 27, OrbDieb28); }
    internal static void OrbDieb26(Ent self) { SetAnimofs(self, AnimNorbDieb, 26, OrbDieb27); }
    internal static void OrbDieb25(Ent self) { SetAnimofs(self, AnimNorbDieb, 25, OrbDieb26); }
    internal static void OrbDieb24(Ent self) { SetAnimofs(self, AnimNorbDieb, 24, OrbDieb25); }
    internal static void OrbDieb23(Ent self) { SetAnimofs(self, AnimNorbDieb, 23, OrbDieb24); }
    internal static void OrbDieb22(Ent self) { SetAnimofs(self, AnimNorbDieb, 22, OrbDieb23); }
    internal static void OrbDieb21(Ent self) { SetAnimofs(self, AnimNorbDieb, 21, OrbDieb22); }
    internal static void OrbDieb20(Ent self) { SetAnimofs(self, AnimNorbDieb, 20, OrbDieb21); }
    internal static void OrbDieb19(Ent self) { SetAnimofs(self, AnimNorbDieb, 19, OrbDieb20); }
    internal static void OrbDieb18(Ent self) { SetAnimofs(self, AnimNorbDieb, 18, OrbDieb19); }
    internal static void OrbDieb17(Ent self) { SetAnimofs(self, AnimNorbDieb, 17, OrbDieb18); }
    internal static void OrbDieb16(Ent self) { SetAnimofs(self, AnimNorbDieb, 16, OrbDieb17); }
    internal static void OrbDieb15(Ent self) { SetAnimofs(self, AnimNorbDieb, 15, OrbDieb16); }
    internal static void OrbDieb14(Ent self) { SetAnimofs(self, AnimNorbDieb, 14, OrbDieb15); }
    internal static void OrbDieb13(Ent self) { SetAnimofs(self, AnimNorbDieb, 13, OrbDieb14); }
    internal static void OrbDieb12(Ent self) { SetAnimofs(self, AnimNorbDieb, 12, OrbDieb13); }
    internal static void OrbDieb11(Ent self) { SetAnimofs(self, AnimNorbDieb, 11, OrbDieb12); }
    internal static void OrbDieb10(Ent self) { SetAnimofs(self, AnimNorbDieb, 10, OrbDieb11); }
    internal static void OrbDieb9(Ent self) { SetAnimofs(self, AnimNorbDieb, 9, OrbDieb10); }
    internal static void OrbDieb8(Ent self) { SetAnimofs(self, AnimNorbDieb, 8, OrbDieb9); }
    internal static void OrbDieb7(Ent self) { SetAnimofs(self, AnimNorbDieb, 7, OrbDieb8); }
    internal static void OrbDieb6(Ent self) { SetAnimofs(self, AnimNorbDieb, 6, OrbDieb7); }
    internal static void OrbDieb5(Ent self) { SetAnimofs(self, AnimNorbDieb, 5, OrbDieb6); }
    internal static void OrbDieb4(Ent self) { SetAnimofs(self, AnimNorbDieb, 4, OrbDieb5); }
    internal static void OrbDieb3(Ent self) { SetAnimofs(self, AnimNorbDieb, 3, OrbDieb4); }
    internal static void OrbDieb2(Ent self) { SetAnimofs(self, AnimNorbDieb, 2, OrbDieb3); }
    internal static void OrbDieb1(Ent self) { SetAnimofs(self, AnimNorbDieb, 1, OrbDieb2); self.Solid = SolidNot; }

    internal static void OrbDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/h_mega.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/h_orb.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "orb/death1.wav", 1, AttnNorm);
        if (Random() > 0.65f)
            OrbDie1(self);
        else if (Random() > 0.9f)
            OrbDiea1(self);
        else
            OrbDieb1(self);
    }

    internal static void OrbMelee(Ent self)
    {
        if (self.AttackFinished > Time)
            return;
        if (Random() > 0.5f)
        {
            OrbSneak1(self);
            self.PainFinished = Time + 1;
        }
        else
        {
            OrbRunatk1(self);
            self.PainFinished = Time + 1;
        }
    }

    internal static void SpawnMonsterOrb(Ent self) { MonsterStart(self, true, Monsters.Norb); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 150;
        actor.Gibhealth = -35;
        actor.ThStand = OrbStand1;
        actor.ThWalk = OrbWalk1;
        actor.ThRun = OrbRun1;
        actor.ThPain = OrbPain;
        actor.ThDie = OrbDie;
        actor.ThMissile = OrbAttack;
        actor.ThMelee = OrbMelee;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        float r = Random();
        if (r < 0.25f)
            PlaySound(actor, ChVoice, "orb/sight1.wav", 1, AttnNorm);
        else if (r < 0.50f)
            PlaySound(actor, ChVoice, "orb/sight2.wav", 1, AttnNorm);
        else if (r < 0.75f)
            PlaySound(actor, ChVoice, "orb/sight3.wav", 1, AttnNorm);
        else
            PlaySound(actor, ChVoice, "orb/sight4.wav", 1, AttnNorm);
        return true;
    }
}
