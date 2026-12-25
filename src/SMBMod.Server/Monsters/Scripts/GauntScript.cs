#nullable disable warnings
// Converted from common/monsters/monster/gaunt.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class GauntScript
{
    internal const int AnimGauntPerch = 0;
    internal const int AnimGauntLaunch = 16;
    internal const int AnimGauntHover = 24;
    internal const int AnimGauntAttack = 44;
    internal const int AnimGauntSwoopStart = 64;
    internal const int AnimGauntSwoop = 72;
    internal const int AnimGauntPainA = 82;
    internal const int AnimGauntPainB = 88;
    internal const int AnimGauntDeathA = 93;
    internal const int AnimGauntDeathB = 101;
    internal const int MonGauntPerch = 4;

    internal static void Gauntwings(Ent self) { PlaySound(self, ChanItem, "gaunt/wings1.wav", 1, AttnIdle); }

    internal static void GauntCreateAttachment(Ent self)
    {
        if (!self.Attachment)
        {
            self.Attachment = SpawnEntity();
            self.Attachment.Owner = self;
            self.Attachment.Classname = "attachment";
            self.Attachment.Mdl = "progs/mon_gaunt_elec.mdl";
            if (self.Poisonous)
                self.Attachment.Skin = 1;
        }
    }

    internal static void GauntFinishAttachment(Ent self)
    {
        if (self.Attachment)
        {
            SetModel(self.Attachment, "");
            self.Attachment.State = 0;
        }
    }

    internal static void GauntRemoveAttachment(Ent self)
    {
        if (self.Attachment)
        {
            SetThink(self.Attachment, Delete);
            self.Attachment.Nextthink = Time + 0.1f;
        }
        self.Attachment = World;
    }

    internal static void GauntUpdateAttachment(Ent self, float elecframe)
    {
        if (self.Health < 1)
            return;
        if (!self.Attachment)
            GauntCreateAttachment(self);
        if (elecframe == 0)
        {
            self.Attachment.State = 1;
            self.PainFinished = Time + 1.2f;
            SetOrigin(self.Attachment, self.Origin);
            SetModel(self.Attachment, self.Attachment.Mdl);
            self.Attachment.Solid = SolidNot;
            SetSize(self.Attachment, Vector3.Zero, Vector3.Zero);
            SetMovetype(self.Attachment, MovetypeNone);
            PlaySound(self, ChWeaponSingle, "gaunt/plasma_start.wav", 1, AttnNorm);
        }
        AiFace(self);
        SetOrigin(self.Attachment, self.Origin);
        self.Attachment.Angles = self.Angles;
        self.Attachment.Frame = elecframe;
    }

    internal static void GauntIdle20(Ent self) { SetAnimofs(self, AnimGauntHover, 20, GauntIdle1); AiStand(self); }
    internal static void GauntIdle19(Ent self) { SetAnimofs(self, AnimGauntHover, 19, GauntIdle20); AiStand(self); }
    internal static void GauntIdle18(Ent self) { SetAnimofs(self, AnimGauntHover, 18, GauntIdle19); AiStand(self); }
    internal static void GauntIdle17(Ent self) { SetAnimofs(self, AnimGauntHover, 17, GauntIdle18); AiStand(self); }
    internal static void GauntIdle16(Ent self) { SetAnimofs(self, AnimGauntHover, 16, GauntIdle17); AiStand(self); }
    internal static void GauntIdle15(Ent self) { SetAnimofs(self, AnimGauntHover, 15, GauntIdle16); Gauntwings(self); AiStand(self); }
    internal static void GauntIdle14(Ent self) { SetAnimofs(self, AnimGauntHover, 14, GauntIdle15); AiStand(self); }
    internal static void GauntIdle13(Ent self) { SetAnimofs(self, AnimGauntHover, 13, GauntIdle14); AiStand(self); }
    internal static void GauntIdle12(Ent self) { SetAnimofs(self, AnimGauntHover, 12, GauntIdle13); AiStand(self); }
    internal static void GauntIdle11(Ent self) { SetAnimofs(self, AnimGauntHover, 11, GauntIdle12); AiStand(self); }
    internal static void GauntIdle10(Ent self) { SetAnimofs(self, AnimGauntHover, 10, GauntIdle11); AiStand(self); }
    internal static void GauntIdle9(Ent self) { SetAnimofs(self, AnimGauntHover, 9, GauntIdle10); AiStand(self); }
    internal static void GauntIdle8(Ent self) { SetAnimofs(self, AnimGauntHover, 8, GauntIdle9); AiStand(self); }
    internal static void GauntIdle7(Ent self) { SetAnimofs(self, AnimGauntHover, 7, GauntIdle8); AiStand(self); }
    internal static void GauntIdle6(Ent self) { SetAnimofs(self, AnimGauntHover, 6, GauntIdle7); AiStand(self); }
    internal static void GauntIdle5(Ent self) { SetAnimofs(self, AnimGauntHover, 5, GauntIdle6); Gauntwings(self); AiStand(self); }
    internal static void GauntIdle4(Ent self) { SetAnimofs(self, AnimGauntHover, 4, GauntIdle5); AiStand(self); }
    internal static void GauntIdle3(Ent self) { SetAnimofs(self, AnimGauntHover, 3, GauntIdle4); AiStand(self); }
    internal static void GauntIdle2(Ent self) { SetAnimofs(self, AnimGauntHover, 2, GauntIdle3); AiStand(self); }

    internal static void GauntIdle1(Ent self)
    {
        SetAnimofs(self, AnimGauntHover, 1, GauntIdle2);
        if (Random() > 0.8f)
        {
            float r = Random();
            if (r > 0.66f)
                PlaySound(self, ChVoice, "gaunt/idle1.wav", 1, AttnIdle);
            else if (r > 0.33f)
                PlaySound(self, ChVoice, "gaunt/idle2.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "gaunt/idle3.wav", 1, AttnIdle);
        }
        AiStand(self);
    }

    internal static void GauntWalk20(Ent self) { SetAnimofs(self, AnimGauntHover, 20, GauntWalk1); AiWalk(self, 8); }
    internal static void GauntWalk19(Ent self) { SetAnimofs(self, AnimGauntHover, 19, GauntWalk20); AiWalk(self, 8); }
    internal static void GauntWalk18(Ent self) { SetAnimofs(self, AnimGauntHover, 18, GauntWalk19); AiWalk(self, 8); }
    internal static void GauntWalk17(Ent self) { SetAnimofs(self, AnimGauntHover, 17, GauntWalk18); AiWalk(self, 8); }
    internal static void GauntWalk16(Ent self) { SetAnimofs(self, AnimGauntHover, 16, GauntWalk17); AiWalk(self, 8); }
    internal static void GauntWalk15(Ent self) { SetAnimofs(self, AnimGauntHover, 15, GauntWalk16); Gauntwings(self); AiWalk(self, 8); }
    internal static void GauntWalk14(Ent self) { SetAnimofs(self, AnimGauntHover, 14, GauntWalk15); AiWalk(self, 8); }
    internal static void GauntWalk13(Ent self) { SetAnimofs(self, AnimGauntHover, 13, GauntWalk14); AiWalk(self, 8); }
    internal static void GauntWalk12(Ent self) { SetAnimofs(self, AnimGauntHover, 12, GauntWalk13); AiWalk(self, 8); }
    internal static void GauntWalk11(Ent self) { SetAnimofs(self, AnimGauntHover, 11, GauntWalk12); AiWalk(self, 8); }
    internal static void GauntWalk10(Ent self) { SetAnimofs(self, AnimGauntHover, 10, GauntWalk11); AiWalk(self, 8); }
    internal static void GauntWalk9(Ent self) { SetAnimofs(self, AnimGauntHover, 9, GauntWalk10); AiWalk(self, 8); }
    internal static void GauntWalk8(Ent self) { SetAnimofs(self, AnimGauntHover, 8, GauntWalk9); AiWalk(self, 8); }
    internal static void GauntWalk7(Ent self) { SetAnimofs(self, AnimGauntHover, 7, GauntWalk8); AiWalk(self, 8); }
    internal static void GauntWalk6(Ent self) { SetAnimofs(self, AnimGauntHover, 6, GauntWalk7); AiWalk(self, 8); }
    internal static void GauntWalk5(Ent self) { SetAnimofs(self, AnimGauntHover, 5, GauntWalk6); AiWalk(self, 8); }
    internal static void GauntWalk4(Ent self) { SetAnimofs(self, AnimGauntHover, 4, GauntWalk5); AiWalk(self, 8); }
    internal static void GauntWalk3(Ent self) { SetAnimofs(self, AnimGauntHover, 3, GauntWalk4); Gauntwings(self); AiWalk(self, 8); }
    internal static void GauntWalk2(Ent self) { SetAnimofs(self, AnimGauntHover, 2, GauntWalk3); AiWalk(self, 8); }

    internal static void GauntWalk1(Ent self)
    {
        SetAnimofs(self, AnimGauntHover, 1, GauntWalk2);
        if (Random() > 0.8f)
        {
            float r = Random();
            if (r > 0.66f)
                PlaySound(self, ChVoice, "gaunt/idle1.wav", 1, AttnIdle);
            else if (r > 0.33f)
                PlaySound(self, ChVoice, "gaunt/idle2.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "gaunt/idle3.wav", 1, AttnIdle);
        }
        AiWalk(self, 8);
    }

    internal static void GauntRun20(Ent self) { SetAnimofs(self, AnimGauntHover, 20, GauntRun1); AiRun(self, 8); }
    internal static void GauntRun19(Ent self) { SetAnimofs(self, AnimGauntHover, 19, GauntRun20); AiRun(self, 8); }
    internal static void GauntRun18(Ent self) { SetAnimofs(self, AnimGauntHover, 18, GauntRun19); AiRun(self, 8); }
    internal static void GauntRun17(Ent self) { SetAnimofs(self, AnimGauntHover, 17, GauntRun18); AiRun(self, 8); }
    internal static void GauntRun16(Ent self) { SetAnimofs(self, AnimGauntHover, 16, GauntRun17); AiRun(self, 8); }
    internal static void GauntRun15(Ent self) { SetAnimofs(self, AnimGauntHover, 15, GauntRun16); Gauntwings(self); AiRun(self, 8); }
    internal static void GauntRun14(Ent self) { SetAnimofs(self, AnimGauntHover, 14, GauntRun15); AiRun(self, 8); }
    internal static void GauntRun13(Ent self) { SetAnimofs(self, AnimGauntHover, 13, GauntRun14); AiRun(self, 8); }
    internal static void GauntRun12(Ent self) { SetAnimofs(self, AnimGauntHover, 12, GauntRun13); AiRun(self, 8); }
    internal static void GauntRun11(Ent self) { SetAnimofs(self, AnimGauntHover, 11, GauntRun12); AiRun(self, 8); }
    internal static void GauntRun10(Ent self) { SetAnimofs(self, AnimGauntHover, 10, GauntRun11); AiRun(self, 8); }
    internal static void GauntRun9(Ent self) { SetAnimofs(self, AnimGauntHover, 9, GauntRun10); AiRun(self, 8); }
    internal static void GauntRun8(Ent self) { SetAnimofs(self, AnimGauntHover, 8, GauntRun9); AiRun(self, 8); }
    internal static void GauntRun7(Ent self) { SetAnimofs(self, AnimGauntHover, 7, GauntRun8); AiRun(self, 8); }
    internal static void GauntRun6(Ent self) { SetAnimofs(self, AnimGauntHover, 6, GauntRun7); AiRun(self, 8); }
    internal static void GauntRun5(Ent self) { SetAnimofs(self, AnimGauntHover, 5, GauntRun6); Gauntwings(self); AiRun(self, 8); }
    internal static void GauntRun4(Ent self) { SetAnimofs(self, AnimGauntHover, 4, GauntRun5); AiRun(self, 8); }
    internal static void GauntRun3(Ent self) { SetAnimofs(self, AnimGauntHover, 3, GauntRun4); AiRun(self, 8); }
    internal static void GauntRun2(Ent self) { SetAnimofs(self, AnimGauntHover, 2, GauntRun3); AiRun(self, 8); }

    internal static void GauntRun1(Ent self)
    {
        SetAnimofs(self, AnimGauntHover, 1, GauntRun2);
        if (Random() > 0.8f)
        {
            float r = Random();
            if (r > 0.66f)
                PlaySound(self, ChVoice, "gaunt/idle1.wav", 1, AttnIdle);
            else if (r > 0.33f)
                PlaySound(self, ChVoice, "gaunt/idle2.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "gaunt/idle3.wav", 1, AttnIdle);
        }
        GauntFinishAttachment(self);
        if (self.Meleeattack < Time)
        {
            self.Meleeattack = Time + 4 + (Random() + Random() + Random() * 4);
            self.Lefty = Rint(1 - self.Lefty);
        }
        AiRun(self, 8);
    }

    internal static void GauntPlasma(Ent self)
    {
        self.Effects |= EfMuzzleflash;
        PlaySound(self, ChWeaponSingle, "gaunt/plasma_fire.wav", 1, AttnNorm);
        FixedMakeVectors(self.Angles);
        Vector3 org = self.Origin + AttackVector(V(8, 0, -4));
        Vector3 dir = Normalize(self.Enemy.Origin - self.Origin);
        Ent newmis = LaunchPlasma(self, org, dir);
        newmis.Velocity = v_forward * 500;
        newmis.Projectiledeathtype = DeathType.Gaunt;
        newmis.Poisonous = self.Poisonous;
        newmis.Dmg = 10;
        newmis.Angles = VecToAngles(newmis.Velocity);
        newmis.Avelocity = Vector3.Zero;
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        if (self.Poisonous)
            CsqcProjectile(newmis, true, QuakeProjectileId.GauntPoison, true);
        else
            CsqcProjectile(newmis, true, QuakeProjectileId.GauntPlasma, true);
    }

    internal static void GauntFire20(Ent self) { SetAnimofs(self, AnimGauntAttack, 20, GauntRun1); }
    internal static void GauntFire19(Ent self) { SetAnimofs(self, AnimGauntAttack, 19, GauntFire20); AiFace(self); }
    internal static void GauntFire18(Ent self) { SetAnimofs(self, AnimGauntAttack, 18, GauntFire19); AiFace(self); }
    internal static void GauntFire17(Ent self) { SetAnimofs(self, AnimGauntAttack, 17, GauntFire18); }
    internal static void GauntFire16(Ent self) { SetAnimofs(self, AnimGauntAttack, 16, GauntFire17); }
    internal static void GauntFire15(Ent self) { SetAnimofs(self, AnimGauntAttack, 15, GauntFire16); Gauntwings(self); }
    internal static void GauntFire14(Ent self) { SetAnimofs(self, AnimGauntAttack, 14, GauntFire15); }
    internal static void GauntFire13(Ent self) { SetAnimofs(self, AnimGauntAttack, 13, GauntFire14); }
    internal static void GauntFire12(Ent self) { SetAnimofs(self, AnimGauntAttack, 12, GauntFire13); }
    internal static void GauntFire11(Ent self) { SetAnimofs(self, AnimGauntAttack, 11, GauntFire12); }

    internal static void GauntFire10(Ent self)
    {
        SetAnimofs(self, AnimGauntAttack, 10, GauntFire11);
        AiFace(self);
        if (Skill > 1)
            GauntPlasma(self);
        GauntFinishAttachment(self);
    }

    internal static void GauntFire9(Ent self) { SetAnimofs(self, AnimGauntAttack, 9, GauntFire10); GauntUpdateAttachment(self, 8); }
    internal static void GauntFire8(Ent self) { SetAnimofs(self, AnimGauntAttack, 8, GauntFire9); GauntUpdateAttachment(self, 7); GauntPlasma(self); }
    internal static void GauntFire7(Ent self) { SetAnimofs(self, AnimGauntAttack, 7, GauntFire8); GauntUpdateAttachment(self, 6); }
    internal static void GauntFire6(Ent self) { SetAnimofs(self, AnimGauntAttack, 6, GauntFire7); GauntUpdateAttachment(self, 5); GauntPlasma(self); }
    internal static void GauntFire5(Ent self) { SetAnimofs(self, AnimGauntAttack, 5, GauntFire6); GauntUpdateAttachment(self, 4); Gauntwings(self); }
    internal static void GauntFire4(Ent self) { SetAnimofs(self, AnimGauntAttack, 4, GauntFire5); GauntUpdateAttachment(self, 3); }
    internal static void GauntFire3(Ent self) { SetAnimofs(self, AnimGauntAttack, 3, GauntFire4); GauntUpdateAttachment(self, 2); }
    internal static void GauntFire2(Ent self) { SetAnimofs(self, AnimGauntAttack, 2, GauntFire3); GauntUpdateAttachment(self, 1); }
    internal static void GauntFire1(Ent self) { SetAnimofs(self, AnimGauntAttack, 1, GauntFire2); GauntUpdateAttachment(self, 0); }
    internal static void GauntPerch16(Ent self) { SetAnimofs(self, AnimGauntPerch, 16, GauntPerch1); AiStand(self); }
    internal static void GauntPerch15(Ent self) { SetAnimofs(self, AnimGauntPerch, 15, GauntPerch16); AiStand(self); }
    internal static void GauntPerch14(Ent self) { SetAnimofs(self, AnimGauntPerch, 14, GauntPerch15); AiStand(self); }
    internal static void GauntPerch13(Ent self) { SetAnimofs(self, AnimGauntPerch, 13, GauntPerch14); AiStand(self); }
    internal static void GauntPerch12(Ent self) { SetAnimofs(self, AnimGauntPerch, 12, GauntPerch13); AiStand(self); }
    internal static void GauntPerch11(Ent self) { SetAnimofs(self, AnimGauntPerch, 11, GauntPerch12); AiStand(self); }
    internal static void GauntPerch10(Ent self) { SetAnimofs(self, AnimGauntPerch, 10, GauntPerch11); AiStand(self); }
    internal static void GauntPerch9(Ent self) { SetAnimofs(self, AnimGauntPerch, 9, GauntPerch10); AiStand(self); }
    internal static void GauntPerch8(Ent self) { SetAnimofs(self, AnimGauntPerch, 8, GauntPerch9); AiStand(self); }
    internal static void GauntPerch7(Ent self) { SetAnimofs(self, AnimGauntPerch, 7, GauntPerch8); AiStand(self); }
    internal static void GauntPerch6(Ent self) { SetAnimofs(self, AnimGauntPerch, 6, GauntPerch7); AiStand(self); }
    internal static void GauntPerch5(Ent self) { SetAnimofs(self, AnimGauntPerch, 5, GauntPerch6); AiStand(self); }
    internal static void GauntPerch4(Ent self) { SetAnimofs(self, AnimGauntPerch, 4, GauntPerch5); AiStand(self); }
    internal static void GauntPerch3(Ent self) { SetAnimofs(self, AnimGauntPerch, 3, GauntPerch4); AiStand(self); }
    internal static void GauntPerch2(Ent self) { SetAnimofs(self, AnimGauntPerch, 2, GauntPerch3); AiStand(self); }

    internal static void GauntPerch1(Ent self)
    {
        SetAnimofs(self, AnimGauntPerch, 1, GauntPerch2);
        PlaySound(self, ChVoice, "gaunt/sight.wav", 1, AttnNorm);
        AiStand(self);
    }

    internal static void GauntWakeup8(Ent self) { SetAnimofs(self, AnimGauntLaunch, 8, GauntRun1); FoundTarget(self); }
    internal static void GauntWakeup7(Ent self) { SetAnimofs(self, AnimGauntLaunch, 7, GauntWakeup8); AiForward(self, 4); }
    internal static void GauntWakeup6(Ent self) { SetAnimofs(self, AnimGauntLaunch, 6, GauntWakeup7); Gauntwings(self); AiForward(self, 4); }
    internal static void GauntWakeup5(Ent self) { SetAnimofs(self, AnimGauntLaunch, 5, GauntWakeup6); AiForward(self, 4); }
    internal static void GauntWakeup4(Ent self) { SetAnimofs(self, AnimGauntLaunch, 4, GauntWakeup5); AiForward(self, 4); }
    internal static void GauntWakeup3(Ent self) { SetAnimofs(self, AnimGauntLaunch, 3, GauntWakeup4); AiForward(self, 4); }
    internal static void GauntWakeup2(Ent self) { SetAnimofs(self, AnimGauntLaunch, 2, GauntWakeup3); AiForward(self, 4); }

    internal static void GauntWakeup1(Ent self)
    {
        SetAnimofs(self, AnimGauntLaunch, 1, GauntWakeup2);
        PlaySound(self, ChVoice, "gaunt/sight.wav", 1, AttnNorm);
    }

    internal static void GauntWakeup(Ent self)
    {
        if (self.Health < 1)
            return;
        self.Spawnflags &= ~MonGauntPerch;
        self.Takedamage = DamageAim;
        self.Use = null;
        self.ThStand = GauntIdle1;
        self.ThWalk = GauntWalk1;
        self.ThRun = GauntRun1;
        self.ThMissile = GauntFire1;
        self.Flags |= FlFly;
        self.PainFinished = Time + 1.5f;
        self.AttackFinished = 1.5f + Random();
        GauntWakeup1(self);
    }

    internal static void GauntMinwake(Ent self)
    {
        SetAnimofs(self, AnimGauntHover, 1, GauntRun1);
        if (PointContents(self.Origin) == ContentSolid)
        {
            self.Health = -70;
            Killed(self, self, self, DeathType.Crush);
        }
        else
        {
            self.ThStand = GauntIdle1;
            self.ThWalk = GauntWalk1;
            self.ThRun = GauntRun1;
            self.ThMissile = GauntFire1;
            FoundTarget(self);
        }
    }

    internal static void GauntPainA6(Ent self) { SetAnimofs(self, AnimGauntPainA, 6, GauntRun1); }
    internal static void GauntPainA5(Ent self) { SetAnimofs(self, AnimGauntPainA, 5, GauntPainA6); }
    internal static void GauntPainA4(Ent self) { SetAnimofs(self, AnimGauntPainA, 4, GauntPainA5); }
    internal static void GauntPainA3(Ent self) { SetAnimofs(self, AnimGauntPainA, 3, GauntPainA4); }
    internal static void GauntPainA2(Ent self) { SetAnimofs(self, AnimGauntPainA, 2, GauntPainA3); }
    internal static void GauntPainA1(Ent self) { SetAnimofs(self, AnimGauntPainA, 1, GauntPainA2); }
    internal static void GauntPainB5(Ent self) { SetAnimofs(self, AnimGauntPainB, 5, GauntRun1); }
    internal static void GauntPainB4(Ent self) { SetAnimofs(self, AnimGauntPainB, 4, GauntPainB5); }
    internal static void GauntPainB3(Ent self) { SetAnimofs(self, AnimGauntPainB, 3, GauntPainB4); }
    internal static void GauntPainB2(Ent self) { SetAnimofs(self, AnimGauntPainB, 2, GauntPainB3); }
    internal static void GauntPainB1(Ent self) { SetAnimofs(self, AnimGauntPainB, 1, GauntPainB2); }

    internal static void GauntPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.Health <= 0)
            return;
        if (self.PainFinished > Time)
            return;
        if (Random() * 200 > damage)
            return;
        if ((self.Spawnflags & MonGauntPerch) != 0)
            GauntWakeup(self);
        else
        {
            self.PainFinished = Time + 2;
            if (self.Attachment)
                GauntFinishAttachment(self);
            PlaySound(self, ChVoice, "gaunt/pain.wav", 1, AttnNorm);
            if (Random() < 0.4f)
                GauntPainB1(self);
            else
                GauntPainA1(self);
        }
    }

    internal static void GauntDeathA8(Ent self) { SetAnimofs(self, AnimGauntDeathA, 8, GauntDeathA8); CorpseThink(self); }
    internal static void GauntDeathA7(Ent self) { SetAnimofs(self, AnimGauntDeathA, 7, GauntDeathA8); }
    internal static void GauntDeathA6(Ent self) { SetAnimofs(self, AnimGauntDeathA, 6, GauntDeathA7); }
    internal static void GauntDeathA5(Ent self) { SetAnimofs(self, AnimGauntDeathA, 5, GauntDeathA6); }
    internal static void GauntDeathA4(Ent self) { SetAnimofs(self, AnimGauntDeathA, 4, GauntDeathA5); }
    internal static void GauntDeathA3(Ent self) { SetAnimofs(self, AnimGauntDeathA, 3, GauntDeathA4); }
    internal static void GauntDeathA2(Ent self) { SetAnimofs(self, AnimGauntDeathA, 2, GauntDeathA3); }
    internal static void GauntDeathA1(Ent self) { SetAnimofs(self, AnimGauntDeathA, 1, GauntDeathA2); self.Solid = SolidNot; }
    internal static void GauntDeathB8(Ent self) { SetAnimofs(self, AnimGauntDeathB, 8, GauntDeathB8); CorpseThink(self); }
    internal static void GauntDeathB7(Ent self) { SetAnimofs(self, AnimGauntDeathB, 7, GauntDeathB8); }
    internal static void GauntDeathB6(Ent self) { SetAnimofs(self, AnimGauntDeathB, 6, GauntDeathB7); }
    internal static void GauntDeathB5(Ent self) { SetAnimofs(self, AnimGauntDeathB, 5, GauntDeathB6); }
    internal static void GauntDeathB4(Ent self) { SetAnimofs(self, AnimGauntDeathB, 4, GauntDeathB5); }
    internal static void GauntDeathB3(Ent self) { SetAnimofs(self, AnimGauntDeathB, 3, GauntDeathB4); }
    internal static void GauntDeathB2(Ent self) { SetAnimofs(self, AnimGauntDeathB, 2, GauntDeathB3); }
    internal static void GauntDeathB1(Ent self) { SetAnimofs(self, AnimGauntDeathB, 1, GauntDeathB2); self.Solid = SolidNot; }

    internal static void GauntDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        bool dogib = (self.Spawnflags & MonGauntPerch) != 0;
        PlaySound(self, ChanItem, "", 1, AttnNorm);
        if (self.Attachment)
        {
            if (self.Attachment.State != 0)
            {
                dogib = true;
                SpawnProjectileSmoke(self.Origin, 200, 50, 150);
                SpawnProjectileSmoke(self.Origin, 200, 50, 150);
                Vector3 partpos = self.Origin - V(0, 0, 16);
                if (self.Poisonous)
                    TeExplosion2(partpos, 50, 20);
                else
                    TeExplosion2(partpos, 225, 10);
                MakeVectors(self.Angles);
                float explef = ExplodePlasmaBig;
                if (self.Poisonous)
                    explef = ExplodePoisonBig;
                SpawnExplosion(explef, self.Origin + v_forward * 8, "weapons/r_exp3b.wav");
            }
            GauntRemoveAttachment(self);
        }
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        if (killedType == KilledNormal && dogib)
            killedType = KilledGibbed;
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                ThrowGib(self, inflictor, "progs/h_gaunt.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "gaunt/death.wav", 1, AttnNorm);
        SetMovetype(self, MovetypeToss);
        self.Velocity = self.Velocity with { X = -200 + 400 * Random() };
        self.Velocity = self.Velocity with { Y = -200 + 400 * Random() };
        self.Velocity = self.Velocity with { Z = 100 + 100 * Random() };
        if (Random() < 0.5f)
            GauntDeathA1(self);
        else
            GauntDeathB1(self);
    }

    internal static bool GauntCheckAttack(Ent self)
    {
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
        if (self.Movespeed < 0)
        {
            self.AttackFinished = Time + 2 + Random();
            self.AttackState = AsMissile;
            return true;
        }
        if (Time > self.AttackFinished)
        {
            float attackChance = 0;
            if (self.EnemyRange == RangeMelee)
                attackChance = 0.9f;
            else if (self.EnemyRange == RangeNear)
                attackChance = 0.6f;
            else if (self.EnemyRange == RangeMid)
                attackChance = 0.2f;
            if (Random() < attackChance)
            {
                if (self.EnemyRange != RangeMelee)
                    self.AttackFinished = Time + (2 + Random());
                self.AttackState = AsMissile;
                return true;
            }
        }
        if (self.EnemyRange >= RangeMid)
            self.AttackState = AsStraight;
        else
            self.AttackState = AsSliding;
        return true;
    }

    internal static void SpawnMonsterGaunt(Ent self) { MonsterStart(self, true, Monsters.Gaunt); }

    internal static void SpawnMonsterPolyp(Ent self)
    {
        if (self.Health <= 0)
            self.Health = 200;
        self.Poisonous = true;
        self.Spawnflags |= SpawnflagNoContentsDamage;
        MonsterStart(self, true, Monsters.Gaunt);
    }

    internal static void SpawnMonsterImpFire(Ent self) { MonsterStart(self, true, Monsters.Gaunt); }
    internal static void SpawnMonsterImpIce(Ent self) { MonsterStart(self, true, Monsters.Gaunt); }
    internal static void SpawnMonsterImpLord(Ent self) { MonsterStart(self, true, Monsters.Gaunt); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 120;
        actor.Gibhealth = -70;
        actor.ThPain = GauntPain;
        actor.ThDie = GauntDie;
        if ((actor.Flags & FlClone) != 0)
            actor.Poisonous = true;
        if ((actor.Spawnflags & MonGauntPerch) != 0)
        {
            actor.ThWalk = GauntPerch1;
            actor.ThStand = actor.ThWalk;
            actor.ThMissile = GauntWakeup;
            actor.ThRun = actor.ThMissile;
            actor.Flags &= ~FlFly;
        }
        else if ((actor.Flags & FlClone) != 0)
        {
            actor.ThMissile = GauntMinwake;
            actor.ThRun = actor.ThMissile;
            actor.ThWalk = actor.ThRun;
            actor.ThStand = actor.ThWalk;
        }
        else
        {
            actor.ThStand = GauntIdle1;
            actor.ThWalk = GauntWalk1;
            actor.ThRun = GauntRun1;
            actor.ThMissile = GauntFire1;
        }
        actor.Checkattack = GauntCheckAttack;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "gaunt/sight.wav", 1, AttnNorm);
        return true;
    }
}
