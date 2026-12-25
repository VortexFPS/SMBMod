#nullable disable warnings
// Converted from common/monsters/monster/skull_wizard.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class SkullWizardScript
{
    internal const int AnimSkullwizDeath = 0;
    internal const int AnimSkullwizSummon = 15;
    internal const int AnimSkullwizPaina = 45;
    internal const int AnimSkullwizTransa = 57;
    internal const int AnimSkullwizSpella = 69;
    internal const int AnimSkullwizSpellb = 85;
    internal const int AnimSkullwizTransb = 100;
    internal const int AnimSkullwizStand = 107;
    internal const int AnimSkullwizWalk = 126;
    internal const int AnimSkullwizTele = 150;
    internal const int MonaiSkullwsolid = 1;
    internal const int MonaiSkullwinvis = 2;
    internal const int MonSkullwizGuardian = 2;
    internal const int MonSkullwizMinions = 4;
    internal const int MonSkullwizShadow = 8;
    internal const int StateStand = 1;
    internal const int StateWalk = 2;
    internal const int SkullwHeight = 96;
    internal const int SkullwDistmin = 256;
    internal const int SkullwDistmax = 512;

    internal static void SkullwStand14(Ent self) { SetAnimofs(self, AnimSkullwizStand, 19, SkullwStand1); AiStand(self); }
    internal static void SkullwStand13(Ent self) { SetAnimofs(self, AnimSkullwizStand, 17, SkullwStand14); AiStand(self); }
    internal static void SkullwStand12(Ent self) { SetAnimofs(self, AnimSkullwizStand, 15, SkullwStand13); AiStand(self); }
    internal static void SkullwStand11(Ent self) { SetAnimofs(self, AnimSkullwizStand, 13, SkullwStand12); AiStand(self); }
    internal static void SkullwStand10(Ent self) { SetAnimofs(self, AnimSkullwizStand, 11, SkullwStand11); AiStand(self); }
    internal static void SkullwStand9(Ent self) { SetAnimofs(self, AnimSkullwizStand, 9, SkullwStand10); AiStand(self); }
    internal static void SkullwStand8(Ent self) { SetAnimofs(self, AnimSkullwizStand, 7, SkullwStand9); AiStand(self); }
    internal static void SkullwStand7(Ent self) { SetAnimofs(self, AnimSkullwizStand, 5, SkullwStand8); AiStand(self); }
    internal static void SkullwStand6(Ent self) { SetAnimofs(self, AnimSkullwizStand, 3, SkullwStand7); AiStand(self); }
    internal static void SkullwStand5(Ent self) { SetAnimofs(self, AnimSkullwizStand, 12, SkullwStand6); AiStand(self); }
    internal static void SkullwStand4(Ent self) { SetAnimofs(self, AnimSkullwizStand, 14, SkullwStand5); AiStand(self); }
    internal static void SkullwStand3(Ent self) { SetAnimofs(self, AnimSkullwizStand, 16, SkullwStand4); AiStand(self); }
    internal static void SkullwStand2(Ent self) { SetAnimofs(self, AnimSkullwizStand, 18, SkullwStand3); AiStand(self); }

    internal static void SkullwStand1(Ent self)
    {
        SetAnimofs(self, AnimSkullwizStand, 1, SkullwStand2);
        self.Idlebusy = StateStand;
        if (Random() > 0.8f)
            PlaySound(self, ChVoice, ((Random() > 0.5f) ? "skullwiz/idle1.wav" : "skullwiz/idle2.wav"), 1, AttnIdle);
        AiStand(self);
    }

    internal static void SkullwWalk16(Ent self) { SetAnimofs(self, AnimSkullwizWalk, 22, SkullwWalk1); AiWalk(self, 3); }
    internal static void SkullwWalk15(Ent self) { SetAnimofs(self, AnimSkullwizWalk, 20, SkullwWalk16); AiWalk(self, 2); }
    internal static void SkullwWalk14(Ent self) { SetAnimofs(self, AnimSkullwizWalk, 19, SkullwWalk15); AiWalk(self, 2); }
    internal static void SkullwWalk13(Ent self) { SetAnimofs(self, AnimSkullwizWalk, 17, SkullwWalk14); AiWalk(self, 4); }
    internal static void SkullwWalk12(Ent self) { SetAnimofs(self, AnimSkullwizWalk, 16, SkullwWalk13); AiWalk(self, 4); }
    internal static void SkullwWalk11(Ent self) { SetAnimofs(self, AnimSkullwizWalk, 15, SkullwWalk12); AiWalk(self, 5); }
    internal static void SkullwWalk10(Ent self) { SetAnimofs(self, AnimSkullwizWalk, 13, SkullwWalk11); AiWalk(self, 5); }
    internal static void SkullwWalk9(Ent self) { SetAnimofs(self, AnimSkullwizWalk, 12, SkullwWalk10); AiWalk(self, 2); }
    internal static void SkullwWalk8(Ent self) { SetAnimofs(self, AnimSkullwizWalk, 11, SkullwWalk9); AiWalk(self, 2); }
    internal static void SkullwWalk7(Ent self) { SetAnimofs(self, AnimSkullwizWalk, 9, SkullwWalk8); AiWalk(self, 2); }
    internal static void SkullwWalk6(Ent self) { SetAnimofs(self, AnimSkullwizWalk, 8, SkullwWalk7); AiWalk(self, 2); }
    internal static void SkullwWalk5(Ent self) { SetAnimofs(self, AnimSkullwizWalk, 7, SkullwWalk6); AiWalk(self, 4); }
    internal static void SkullwWalk4(Ent self) { SetAnimofs(self, AnimSkullwizWalk, 5, SkullwWalk5); AiWalk(self, 4); }
    internal static void SkullwWalk3(Ent self) { SetAnimofs(self, AnimSkullwizWalk, 4, SkullwWalk4); AiWalk(self, 5); }
    internal static void SkullwWalk2(Ent self) { SetAnimofs(self, AnimSkullwizWalk, 3, SkullwWalk3); AiWalk(self, 5); }

    internal static void SkullwWalk1(Ent self)
    {
        SetAnimofs(self, AnimSkullwizWalk, 1, SkullwWalk2);
        self.Idlebusy = StateWalk;
        if (Random() > 0.8f)
            PlaySound(self, ChVoice, ((Random() > 0.5f) ? "skullwiz/idle1.wav" : "skullwiz/idle2.wav"), 1, AttnIdle);
        AiWalk(self, 2);
    }

    internal static void SkullwTransA4(Ent self) { SetAnimofs(self, AnimSkullwizTransa, 11, SkullwStand1); }
    internal static void SkullwTransA3(Ent self) { SetAnimofs(self, AnimSkullwizTransa, 9, SkullwTransA4); }
    internal static void SkullwTransA2(Ent self) { SetAnimofs(self, AnimSkullwizTransa, 7, SkullwTransA3); }
    internal static void SkullwTransA1(Ent self) { SetAnimofs(self, AnimSkullwizTransa, 5, SkullwTransA2); }
    internal static void SkullwTransB3(Ent self) { SetAnimofs(self, AnimSkullwizTransb, 7, SkullwWalk1); }
    internal static void SkullwTransB2(Ent self) { SetAnimofs(self, AnimSkullwizTransb, 5, SkullwTransB3); }
    internal static void SkullwTransB1(Ent self) { SetAnimofs(self, AnimSkullwizTransb, 3, SkullwTransB2); }

    internal static void SkullwStand(Ent self)
    {
        if (self.Idlebusy == StateWalk)
            SkullwTransA1(self);
        else
            SkullwStand1(self);
    }

    internal static void SkullwWalk(Ent self)
    {
        if (self.Idlebusy == StateStand)
            SkullwTransB1(self);
        else
            SkullwWalk1(self);
    }

    internal static void SkullwRun14(Ent self) { SetAnimofs(self, AnimSkullwizStand, 19, SkullwRun1); AiRun(self, 3); }
    internal static void SkullwRun13(Ent self) { SetAnimofs(self, AnimSkullwizStand, 17, SkullwRun14); AiRun(self, 3); }
    internal static void SkullwRun12(Ent self) { SetAnimofs(self, AnimSkullwizStand, 15, SkullwRun13); AiRun(self, 4); }
    internal static void SkullwRun11(Ent self) { SetAnimofs(self, AnimSkullwizStand, 13, SkullwRun12); AiRun(self, 5); }
    internal static void SkullwRun10(Ent self) { SetAnimofs(self, AnimSkullwizStand, 11, SkullwRun11); AiFace(self); AiRun(self, 5); }
    internal static void SkullwRun9(Ent self) { SetAnimofs(self, AnimSkullwizStand, 9, SkullwRun10); AiFace(self); AiRun(self, 2); }
    internal static void SkullwRun8(Ent self) { SetAnimofs(self, AnimSkullwizStand, 7, SkullwRun9); AiRun(self, 2); }
    internal static void SkullwRun7(Ent self) { SetAnimofs(self, AnimSkullwizStand, 5, SkullwRun8); AiRun(self, 2); }
    internal static void SkullwRun6(Ent self) { SetAnimofs(self, AnimSkullwizStand, 3, SkullwRun7); AiFace(self); AiRun(self, 2); }
    internal static void SkullwRun5(Ent self) { SetAnimofs(self, AnimSkullwizStand, 12, SkullwRun6); AiFace(self); AiRun(self, 4); }
    internal static void SkullwRun4(Ent self) { SetAnimofs(self, AnimSkullwizStand, 14, SkullwRun5); AiRun(self, 4); }
    internal static void SkullwRun3(Ent self) { SetAnimofs(self, AnimSkullwizStand, 16, SkullwRun4); AiRun(self, 5); }
    internal static void SkullwRun2(Ent self) { SetAnimofs(self, AnimSkullwizStand, 18, SkullwRun3); AiFace(self); AiRun(self, 5); }

    internal static void SkullwRun1(Ent self)
    {
        SetAnimofs(self, AnimSkullwizStand, 1, SkullwRun2);
        AiFace(self);
        if (Random() > 0.8f)
            PlaySound(self, ChVoice, ((Random() > 0.5f) ? "skullwiz/idle1.wav" : "skullwiz/idle2.wav"), 1, AttnIdle);
        AiRun(self, 5);
    }

    internal static void SkullwTfin5(Ent self)
    {
        SetAnimofs(self, AnimSkullwizTele, 1, SkullwRun1);
        AiFace(self);
        self.Bodyphased = MonaiSkullwsolid;
        self.Takedamage = DamageAim;
    }

    internal static void SkullwTfin4(Ent self) { SetAnimofs(self, AnimSkullwizTele, 3, SkullwTfin5); AiFace(self); }
    internal static void SkullwTfin3(Ent self) { SetAnimofs(self, AnimSkullwizTele, 5, SkullwTfin4); AiFace(self); }
    internal static void SkullwTfin2(Ent self) { SetAnimofs(self, AnimSkullwizTele, 7, SkullwTfin3); AiFace(self); }

    internal static void SkullwTfin1(Ent self)
    {
        SetAnimofs(self, AnimSkullwizTele, 9, SkullwTfin2);
        self.Velocity = Vector3.Zero;
        self.Effects &= ~EfNodraw;
        self.Solid = SolidSlidebox;
        self.IdealYaw = VecToYaw(self.Enemy.Origin - self.Origin);
        self.Angles = self.Angles with { Y = self.IdealYaw };
        PlaySound(self, ChTriggerSingle, "skullwiz/blinkin.wav", 1, AttnNorm);
    }

    internal static void SkullwBlink(Ent self)
    {
        Vector3 oldpos = self.Origin;
        Ent targ = self.Enemy;
        if (!targ || WasFreed(targ))
            targ = self;
        MakeVectors(targ.Angles);
        TraceBox(CenterOrViewOfs(targ), self.Mins, self.Maxs, CenterOrViewOfs(targ) + ((v_forward * -1) * 200), MoveNomonsters, self);
        Vector3 newpos = trace_endpos;
        if (trace_fraction < 1)
        {
            self.BlinkFails += 1;
            self.Solid = SolidNot;
            self.Effects |= EfNodraw;
            newpos = oldpos;
            if (self.BlinkFails < 3)
            {
                self.Nextthink = Time + 1;
                SetThink(self, SkullwBlink);
                return;
            }
        }
        TraceBox(newpos, self.Mins, self.Maxs, newpos - V(0, 0, 1024), MoveNormal, self);
        newpos = trace_endpos;
        SetOrigin(self, newpos);
        Vector3 a = VecToAngles(targ.Origin - self.Origin);
        self.Angles = self.Angles with { X = 0 };
        self.Angles = self.Angles with { Y = a.Y };
        self.Angles = self.Angles with { Z = 0 };
        self.Fixangle = 1f;
        self.Effects &= ~EfNodraw;
        self.BlinkFails = 0;
        TeExplosion2(self.Origin, 100, 1);
        SkullwTfin1(self);
    }

    internal static void SkullwWaitforlink(Ent self)
    {
        self.Nextthink = Time + 0.5f + Random();
        SetThink(self, SkullwWaitforlink);
        SetOrigin(self, self.Movelast.Origin);
        if (VLen(self.Enemy.Origin - self.Origin) > self.Movelast.Distance || self.Enemy.Health < 1 || (self.Enemy.Flags & FlNotarget) != 0 || !DamageValidTarget(self.Enemy, self))
        {
            TraceBox(self.Origin, self.Mins, self.Maxs, self.Origin, MoveNomonsters, self);
            if (trace_startsolid)
            {
                self.Solid = SolidNot;
                self.Effects |= EfNodraw;
            }
            else
            {
                self.Effects &= ~EfNodraw;
                SkullwTfin1(self);
            }
        }
    }

    internal static void SkullwCheckblinklist(Ent self)
    {
        if (self.Movelast.Classname != "info_skullwiz_destination")
        {
            self.Movelast = Find(World, static e => e.Targetname, self.Target2);
            if (self.Movelast.Classname == "info_skullwiz_destination")
                SkullwWaitforlink(self);
            else
            {
                self.Target2 = "";
                SkullwBlink(self);
            }
        }
        else
        {
            self.Movelast = self.Movelast.Enemy;
            SkullwWaitforlink(self);
        }
    }

    internal static void SkullwTele13(Ent self)
    {
        self.Effects |= EfNodraw;
        if (self.Target2.Length != 0)
            SkullwCheckblinklist(self);
        else
            SkullwBlink(self);
    }

    internal static void SkullwTele12(Ent self) { SetAnimofs(self, AnimSkullwizTele, 9, SkullwTele13); }
    internal static void SkullwTele11(Ent self) { SetAnimofs(self, AnimSkullwizTele, 7, SkullwTele12); }
    internal static void SkullwTele10(Ent self) { SetAnimofs(self, AnimSkullwizTele, 5, SkullwTele11); }
    internal static void SkullwTele9(Ent self) { SetAnimofs(self, AnimSkullwizTele, 3, SkullwTele10); }

    internal static void SkullwTele8(Ent self)
    {
        SetAnimofs(self, AnimSkullwizTele, 1, SkullwTele9);
        self.Takedamage = DamageNo;
        self.Solid = SolidNot;
        self.Bodyphased = MonaiSkullwinvis;
        TeExplosion2(self.Origin, 100, 1);
        PlaySound(self, ChVoice, "skullwiz/blinkout.wav", 1, AttnNorm);
    }

    internal static void SkullwTele6(Ent self) { SetAnimofs(self, AnimSkullwizSpellb, 13, SkullwTele8); }
    internal static void SkullwTele4(Ent self) { SetAnimofs(self, AnimSkullwizSpellb, 9, SkullwTele6); }
    internal static void SkullwTele3(Ent self) { SetAnimofs(self, AnimSkullwizSpellb, 7, SkullwTele4); }
    internal static void SkullwTele2(Ent self) { SetAnimofs(self, AnimSkullwizSpellb, 5, SkullwTele3); }

    internal static void SkullwTele1(Ent self)
    {
        SetAnimofs(self, AnimSkullwizSpellb, 3, SkullwTele2);
        self.PainFinished = Time + 1;
        self.LastTeleport = Time + 5;
        if (Random() < 0.5f)
            PlaySound(self, ChVoice, "skullwiz/blinkspk1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "skullwiz/blinkspk2.wav", 1, AttnNorm);
    }

    internal static void SkullwFire(Ent self, Vector3 orgofs)
    {
        if (!self.Enemy)
            return;
        if (self.Health < 1)
            return;
        self.Effects |= EfMuzzleflash;
        if (Random() < 0.5f)
            PlaySound(self, ChWeaponSingle, "skullwiz/skull1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChWeaponSingle, "skullwiz/skull2.wav", 1, AttnNorm);
        AiFace(self);
        MakeVectors(self.Angles);
        Vector3 org = self.Origin + AttackVector(orgofs);
        Vector3 dir = Normalize(self.Enemy.Origin - org);
        Ent newmis = LaunchSpike(self, org, dir);
        newmis.Poisonous = self.Poisonous;
        if (newmis.Poisonous)
        {
            SetModel(newmis, "progs/proj_skullwizp.mdl");
            SetTouch(newmis, SkullwGuardian);
        }
        else
        {
            SetModel(newmis, "progs/proj_skullwiz.mdl");
            SetTouch(newmis, MissileTouch);
        }
        newmis.Avelocity = Vector3.Zero;
        newmis.Dmg = 20;
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Velocity = dir * (525 + (Skill * 75));
        newmis.Effects = EfDimlight;
        newmis.Projectiledeathtype = DeathType.Magic(DeathType.Skullwizard);
    }

    internal static void SkullwAttack8(Ent self) { SetAnimofs(self, AnimSkullwizSpella, 15, SkullwRun1); }
    internal static void SkullwAttack7(Ent self) { SetAnimofs(self, AnimSkullwizSpella, 13, SkullwAttack8); }
    internal static void SkullwAttack6(Ent self) { SetAnimofs(self, AnimSkullwizSpella, 12, SkullwAttack7); SkullwFire(self, V(30, 0, 16)); }
    internal static void SkullwAttack5(Ent self) { SetAnimofs(self, AnimSkullwizSpella, 11, SkullwAttack6); AiFace(self); }
    internal static void SkullwAttack4(Ent self) { SetAnimofs(self, AnimSkullwizSpella, 10, SkullwAttack5); AiFace(self); }
    internal static void SkullwAttack3(Ent self) { SetAnimofs(self, AnimSkullwizSpella, 7, SkullwAttack4); AiFace(self); }
    internal static void SkullwAttack2(Ent self) { SetAnimofs(self, AnimSkullwizSpella, 5, SkullwAttack3); AiFace(self); }

    internal static void SkullwAttack1(Ent self)
    {
        SetAnimofs(self, AnimSkullwizSpella, 3, SkullwAttack2);
        PlaySound(self, ChVoice, "skullwiz/attack.wav", 1, AttnNorm);
    }

    internal static void SkullwFireshadow(Ent self)
    {
        Vector3 spread = V(0.3f, 1.4f, 0);
        Vector3 dir = Normalize(self.Enemy.Origin - self.Origin);
        dir += (Crandom() * spread.X) * v_right + (Crandom() * spread.Y) * v_up;
        ShadowbeamFire(self, self.Origin + V(0, 0, 16), dir, 70, DeathType.Skullwizard);
    }

    internal static void SkullwShadow8(Ent self) { SetAnimofs(self, AnimSkullwizSpella, 15, SkullwRun1); }
    internal static void SkullwShadow7(Ent self) { SetAnimofs(self, AnimSkullwizSpella, 13, SkullwShadow8); }
    internal static void SkullwShadow6(Ent self) { SetAnimofs(self, AnimSkullwizSpella, 12, SkullwShadow7); SkullwFireshadow(self); }
    internal static void SkullwShadow5(Ent self) { SetAnimofs(self, AnimSkullwizSpella, 11, SkullwShadow6); AiFace(self); }
    internal static void SkullwShadow4(Ent self) { SetAnimofs(self, AnimSkullwizSpella, 10, SkullwShadow5); AiFace(self); }
    internal static void SkullwShadow3(Ent self) { SetAnimofs(self, AnimSkullwizSpella, 7, SkullwShadow4); AiFace(self); }
    internal static void SkullwShadow2(Ent self) { SetAnimofs(self, AnimSkullwizSpella, 5, SkullwShadow3); AiFace(self); }

    internal static void SkullwShadow1(Ent self)
    {
        SetAnimofs(self, AnimSkullwizSpella, 3, SkullwShadow2);
        PlaySound(self, ChVoice, "skullwiz/attack.wav", 1, AttnNorm);
    }

    internal static void SkullwPoisonTouch(Ent self, Ent toucher)
    {
        if (toucher.Solid == SolidTrigger)
            return;
        if (toucher.Classname == self.Classname)
            return;
        if (toucher.Health > 0)
            return;
        if (self.AttackFinished > Time)
            return;
        self.AttackFinished = Time + 1;
        self.Modelindex = 0;
        self.Model = "";
        SetThink(self, Delete);
        self.Nextthink = Time;
    }

    internal static void SkullwPoisonThink(Ent self)
    {
        self.Velocity = self.Velocity with { Z = self.Velocity.Z + 10 + (Random() * 20) };
        self.Velocity = self.Velocity - (self.Velocity * 0.125f);
        self.Frame = self.Frame + 1;
        if (self.Frame > self.Count)
            Delete(self);
        else
            self.Nextthink = Time + 0.1f;
    }

    internal static void SkullwGuardian(Ent self, Ent toucher)
    {
        if (!self.Poisonous)
            return;
        PlaySound(self, ChWeaponSingle, "skullwiz/poison_hit.wav", 1, AttnNorm);
        if (toucher.Takedamage != 0)
            TDamage(toucher, self, self.Owner, 30, self.Projectiledeathtype);
        float poisonLoop = 0;
        Vector3 poisonAngles = Vector3.Zero;
        while (poisonLoop < 360)
        {
            Ent newmis = SpawnEntity();
            newmis.Classname = "skullwiz_poison";
            SetMovetype(newmis, MovetypeFly);
            newmis.Solid = SolidTrigger;
            SetModel(newmis, "progs/s_burst_poison.spr");
            Vector3 org = self.Origin;
            org.Z += (Crandom() * 24);
            SetOrigin(newmis, org);
            SetSize(newmis, Vector3.Zero, Vector3.Zero);
            poisonAngles.Y = poisonLoop;
            MakeVectors(poisonAngles);
            Vector3 dir = RandomVec() * 50;
            dir += (v_forward * (400 + Random() * 50));
            newmis.Velocity = dir;
            newmis.Count = 6;
            newmis.Frame = Rint(Random() * 2);
            newmis.Effects |= EfNoshadow;
            SetThink(newmis, SkullwPoisonThink);
            SetTouch(newmis, SkullwPoisonTouch);
            newmis.Nextthink = Time + 0.1f;
            poisonLoop += Rint(Random() * 15);
        }
        Delete(self);
    }

    internal static void SkullwCreateAttachment(Ent self)
    {
        if (!self.Attachment)
        {
            self.Attachment = SpawnEntity();
            self.Attachment.Owner = self;
            self.Attachment.Classname = "attachment";
            self.Attachment.Mdl = "progs/proj_skullball.mdl";
        }
    }

    internal static void SkullwFinishAttachment(Ent self)
    {
        if (self.Attachment)
            SetModel(self.Attachment, "");
    }

    internal static void SkullwRemoveAttachment(Ent self)
    {
        if (self.Attachment)
        {
            SetThink(self.Attachment, Delete);
            self.Attachment.Nextthink = Time + 0.1f;
        }
        self.Attachment = World;
    }

    internal static void SkullwSumball(Ent self, Vector3 orgofs, float dbframe)
    {
        if (dbframe == 0)
        {
            SetOrigin(self.Attachment, self.Pos2);
            SetModel(self.Attachment, self.Attachment.Mdl);
            SetSize(self.Attachment, Vector3.Zero, Vector3.Zero);
            SetMovetype(self.Attachment, MovetypeNone);
            self.Attachment.Solid = SolidNot;
            self.Attachment.Skin = 0;
            self.Attachment.Alpha = 0.85f;
        }
        MakeVectors(self.Angles);
        Vector3 org = self.Origin + AttackVector(orgofs);
        SetOrigin(self.Attachment, org);
        self.Attachment.Angles = self.Attachment.Angles with { Y = Rint(Random() * 359) };
        self.Attachment.Frame = dbframe;
        if (self.SkullwizardSummonflag != 0)
            TeExplosion2(self.Pos2, 3, 1);
    }

    internal static void SkullwSummon15(Ent self)
    {
        SetAnimofs(self, AnimSkullwizSummon, 29, SkullwRun1);
        AiFace(self);
        self.AttackFinished = Time + (1 + 2 * Random());
    }

    internal static void SkullwSummon14(Ent self) { SetAnimofs(self, AnimSkullwizSummon, 27, SkullwSummon15); AiFace(self); }

    internal static void SkullwSummon13(Ent self)
    {
        SetAnimofs(self, AnimSkullwizSummon, 25, SkullwSummon14);
        SkullwFinishAttachment(self);
        if (self.SkullwizardSummonflag != 0)
            TeExplosion2(self.Pos1, 15, 2);
    }

    internal static void SkullwSummon12(Ent self) { SetAnimofs(self, AnimSkullwizSummon, 23, SkullwSummon13); SkullwSumball(self, V(19, -7, 32), 1); }
    internal static void SkullwSummon11(Ent self) { SetAnimofs(self, AnimSkullwizSummon, 21, SkullwSummon12); SkullwSumball(self, V(26, -6, 30), 3); }
    internal static void SkullwSummon10(Ent self) { SetAnimofs(self, AnimSkullwizSummon, 19, SkullwSummon11); SkullwSumball(self, V(26, -5, 23), 4); }
    internal static void SkullwSummon9(Ent self) { SetAnimofs(self, AnimSkullwizSummon, 17, SkullwSummon10); SkullwSumball(self, V(26, -4, 19), 4); }
    internal static void SkullwSummon8(Ent self) { SetAnimofs(self, AnimSkullwizSummon, 15, SkullwSummon9); SkullwSumball(self, V(26, -4, 16), 4); }

    internal static void SkullwSummon7(Ent self)
    {
        SetAnimofs(self, AnimSkullwizSummon, 13, SkullwSummon8);
        MakeVectors(self.Angles);
        self.Pos1 = self.Origin + self.ViewOfs + v_forward * 64 + v_up * 16;
        self.SkullwizardSummonflag = (FindMinionspace(self.Pos1) ? 1 : 0);
        if (self.SkullwizardSummonflag != 0)
        {
            MinionSpawn(self, self.Pos1, SpawnEntity("monster"), Monsters.LostSoul);
            self.Pos2 = self.Pos1 - V(0, 0, 16);
            SkullwSumball(self, V(26, -4, 14), 4);
        }
    }

    internal static void SkullwSummon6(Ent self) { SetAnimofs(self, AnimSkullwizSummon, 11, SkullwSummon7); SkullwSumball(self, V(26, -4, 12), 3); }
    internal static void SkullwSummon5(Ent self) { SetAnimofs(self, AnimSkullwizSummon, 9, SkullwSummon6); SkullwSumball(self, V(26, -4, 10), 3); }
    internal static void SkullwSummon4(Ent self) { SetAnimofs(self, AnimSkullwizSummon, 7, SkullwSummon5); SkullwSumball(self, V(24, -4, 9), 2); }

    internal static void SkullwSummon3(Ent self)
    {
        SetAnimofs(self, AnimSkullwizSummon, 5, SkullwSummon4);
        AiFace(self);
        SkullwSumball(self, V(23, -3, 7), 1);
        PlaySound(self, ChanBody, "skullwiz/summon.wav", 1, AttnNorm);
    }

    internal static void SkullwSummon2(Ent self)
    {
        SetAnimofs(self, AnimSkullwizSummon, 3, SkullwSummon3);
        AiFace(self);
        SkullwSumball(self, V(22, -2, 6), 0);
    }

    internal static void SkullwSummon1(Ent self) { SetAnimofs(self, AnimSkullwizSummon, 1, SkullwSummon2); AiFace(self); self.PainFinished = Time + 2; }

    internal static void SkullwMagic(Ent self)
    {
        SkullwCreateAttachment(self);
        if (IsPlayer(self.Enemy))
        {
            if ((self.Spawnflags & MonSkullwizMinions) != 0)
            {
                if (QueryMinionactive(self) > 0)
                    SkullwSummon1(self);
                else
                    SkullwAttack1(self);
            }
            else if ((self.Spawnflags & MonSkullwizShadow) != 0)
                SkullwShadow1(self);
            else
                SkullwAttack1(self);
        }
        else if ((self.Spawnflags & MonSkullwizShadow) != 0)
            SkullwShadow1(self);
        else
            SkullwAttack1(self);
    }

    internal static void SkullwPhased(Ent self)
    {
        self.Nextthink = Time + 0.1f;
        SetThink(self, SkullwPhased);
        if (Random() < 0.02f)
            TeExplosion2(self.Origin, Rint(10 + Random() * 10), 1);
        if (Random() > 0.8f)
            PlaySound(self, ChVoice, ((Random() > 0.5f) ? "skullwiz/idle1.wav" : "skullwiz/idle2.wav"), 1, AttnIdle);
        AiStand(self);
    }

    internal static void SkullwWakeup(Ent self)
    {
        self.ThStand = SkullwStand;
        self.ThWalk = SkullwWalk;
        self.ThRun = SkullwRun1;
        self.ThMissile = SkullwMagic;
        self.ThMelee = SkullwTele1;
        SkullwTfin1(self);
    }

    internal static void SkullwPainA6(Ent self) { SetAnimofs(self, AnimSkullwizPaina, 12, SkullwRun1); }
    internal static void SkullwPainA5(Ent self) { SetAnimofs(self, AnimSkullwizPaina, 10, SkullwPainA6); }
    internal static void SkullwPainA4(Ent self) { SetAnimofs(self, AnimSkullwizPaina, 8, SkullwPainA5); }
    internal static void SkullwPainA3(Ent self) { SetAnimofs(self, AnimSkullwizPaina, 6, SkullwPainA4); }
    internal static void SkullwPainA2(Ent self) { SetAnimofs(self, AnimSkullwizPaina, 4, SkullwPainA3); }
    internal static void SkullwPainA1(Ent self) { SetAnimofs(self, AnimSkullwizPaina, 2, SkullwPainA2); }
    internal static void SkullwPainB11(Ent self) { SetAnimofs(self, AnimSkullwizPaina, 11, SkullwRun1); }
    internal static void SkullwPainB10(Ent self) { SetAnimofs(self, AnimSkullwizPaina, 10, SkullwPainB11); }
    internal static void SkullwPainB9(Ent self) { SetAnimofs(self, AnimSkullwizPaina, 9, SkullwPainB10); }
    internal static void SkullwPainB8(Ent self) { SetAnimofs(self, AnimSkullwizPaina, 8, SkullwPainB9); }
    internal static void SkullwPainB7(Ent self) { SetAnimofs(self, AnimSkullwizPaina, 7, SkullwPainB8); }
    internal static void SkullwPainB6(Ent self) { SetAnimofs(self, AnimSkullwizPaina, 6, SkullwPainB7); }
    internal static void SkullwPainB5(Ent self) { SetAnimofs(self, AnimSkullwizPaina, 5, SkullwPainB6); }
    internal static void SkullwPainB4(Ent self) { SetAnimofs(self, AnimSkullwizPaina, 4, SkullwPainB5); }
    internal static void SkullwPainB3(Ent self) { SetAnimofs(self, AnimSkullwizPaina, 3, SkullwPainB4); }
    internal static void SkullwPainB1(Ent self) { SetAnimofs(self, AnimSkullwizPaina, 2, SkullwPainB3); }

    internal static void SkullwPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.Health <= 0)
            return;
        if (self.Bodyphased == MonaiSkullwinvis)
            return;
        if (self.PainFinished > Time)
            return;
        if (Random() * 100 > damage)
            return;
        self.PainFinished = Time + 2;
        SkullwFinishAttachment(self);
        float r = Random();
        if (r < 0.5f)
            PlaySound(self, ChVoice, "skullwiz/pain1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "skullwiz/pain2.wav", 1, AttnNorm);
        if (Random() < 0.85f)
            SkullwPainA1(self);
        else
            SkullwPainB1(self);
    }

    internal static void SkullwFadeaway(Ent self)
    {
        TeExplosion2(self.Origin, 100, 3);
        if (self.Alpha == 0)
            self.Alpha = 1;
        SetThink(self, MonsterFade2);
        self.Nextthink = Time + 0.1f;
    }

    internal static void SkullwExplode(Ent self)
    {
        TeExplosion2(self.Origin, 100, 3);
        ThrowGib(self, self, "progs/h_skullwiz.mdl", -1);
        Ent gib = ThrowGib(self, self, "progs/w_skullbook.mdl", -1);
        gib.Skin = self.Skin;
    }

    internal static void SkullwDeath14(Ent self)
    {
        SetAnimofs(self, AnimSkullwizDeath, 15, SkullwDeath14);
        SetThink(self, SkullwFadeaway);
        self.Nextthink = Time + 8 + Random() * 8;
    }

    internal static void SkullwDeath13(Ent self) { SetAnimofs(self, AnimSkullwizDeath, 14, SkullwDeath14); }
    internal static void SkullwDeath12(Ent self) { SetAnimofs(self, AnimSkullwizDeath, 13, SkullwDeath13); }
    internal static void SkullwDeath11(Ent self) { SetAnimofs(self, AnimSkullwizDeath, 12, SkullwDeath12); }
    internal static void SkullwDeath10(Ent self) { SetAnimofs(self, AnimSkullwizDeath, 11, SkullwDeath11); }
    internal static void SkullwDeath9(Ent self) { SetAnimofs(self, AnimSkullwizDeath, 10, SkullwDeath10); }
    internal static void SkullwDeath8(Ent self) { SetAnimofs(self, AnimSkullwizDeath, 9, SkullwDeath9); }
    internal static void SkullwDeath7(Ent self) { SetAnimofs(self, AnimSkullwizDeath, 8, SkullwDeath8); }
    internal static void SkullwDeath6(Ent self) { SetAnimofs(self, AnimSkullwizDeath, 7, SkullwDeath7); }
    internal static void SkullwDeath5(Ent self) { SetAnimofs(self, AnimSkullwizDeath, 6, SkullwDeath6); SkullwExplode(self); }
    internal static void SkullwDeath4(Ent self) { SetAnimofs(self, AnimSkullwizDeath, 5, SkullwDeath5); AiFace(self); }
    internal static void SkullwDeath3(Ent self) { SetAnimofs(self, AnimSkullwizDeath, 4, SkullwDeath4); AiFace(self); }
    internal static void SkullwDeath2(Ent self) { SetAnimofs(self, AnimSkullwizDeath, 3, SkullwDeath3); AiFace(self); }
    internal static void SkullwDeath1(Ent self) { SetAnimofs(self, AnimSkullwizDeath, 2, SkullwDeath2); AiFace(self); self.Solid = SolidNot; }

    internal static void SkullwDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        if ((self.Spawnflags & MonSkullwizShadow) != 0)
            InventoryAdd(QuakeWeaponId.Shadowbeam, self, ItemOwned);
        else
            InventoryAdd(QuakeWeaponId.Spellbook, self, ItemOwned);
        DropBackpack(self);
        PlaySound(self, ChVoice, "skullwiz/death.wav", 1, AttnNorm);
        SkullwRemoveAttachment(self);
        self.Effects &= ~EfNodraw;
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
            {
                TeExplosion(self.Origin);
                SpawnExplosion(ExplodeMed, self.Origin, "weapons/r_exp3b.wav");
                ThrowGib(self, inflictor, "progs/h_skullwiz.mdl", -1);
                Ent gib = ThrowGib(self, inflictor, "progs/w_skullbook.mdl", -1);
                gib.Skin = self.Skin;
                goto default;
            }
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        TeExplosion2(self.Origin, 100, 3);
        SkullwDeath1(self);
    }

    internal static bool SkullWizCheckAttack(Ent self)
    {
        if (self.EnemyRange == RangeFar)
            return false;
        if (Time < self.AttackFinished)
            return false;
        if (self.EnemyRange <= RangeNear && !self.Bodystatic && Time > self.LastTeleport)
        {
            self.AttackState = AsMelee;
            return true;
        }
        Ent targ = self.Enemy;
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        TraceLine(spot1, spot2, MoveNormal, self);
        if (trace_inopen && trace_inwater)
            return false;
        bool drivingCheck = true;
        if (trace_ent != targ && drivingCheck)
            return false;
        if (!self.EnemyVisible)
            return false;
        self.AttackState = AsMissile;
        self.StartMissile();
        self.AttackFinished = Time + 1 + (2 * Random());
        return true;
    }

    internal static void SpawnMonsterSkullwiz(Ent self) { MonsterStart(self, true, Monsters.SkullWizard); }
    internal static void SpawnMonsterNecromancer(Ent self) { MonsterStart(self, true, Monsters.SkullWizard); }
    internal static void SpawnMonsterAcolyte(Ent self) { MonsterStart(self, true, Monsters.SkullWizard); }
    internal static void SpawnMonsterSorcerer(Ent self) { MonsterStart(self, true, Monsters.SkullWizard); }
    internal static void SpawnMonsterWarlock(Ent self) { MonsterStart(self, true, Monsters.SkullWizard); }
    internal static void SpawnMonsterFragwiz(Ent self) { MonsterStart(self, true, Monsters.SkullWizard); }
    internal static void SpawnMonsterSorceror(Ent self) { MonsterStart(self, true, Monsters.SkullWizard); }
    internal static void SpawnMonsterSkullWizardBoss(Ent self) { MonsterStart(self, true, Monsters.SkullWizard); }
    internal static void SpawnMonsterSkullWizardLord(Ent self) { MonsterStart(self, true, Monsters.SkullWizard); }
    internal static void SpawnMonsterNemesant(Ent self) { MonsterStart(self, true, Monsters.SkullWizard); }
    internal static void SpawnMonsterTrogboss(Ent self) { MonsterStart(self, true, Monsters.SkullWizard); }
    internal static void SpawnMonsterTroglodyte(Ent self) { MonsterStart(self, true, Monsters.SkullWizard); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (actor.Bodyphased == 0)
            actor.Bodyphased = MonaiSkullwsolid;
        else
            actor.Bodyphased = MonaiSkullwinvis;
        actor.Health = 120;
        actor.Gibhealth = -40;
        actor.ThPain = SkullwPain;
        actor.ThDie = SkullwDie;
        if (actor.Height <= 0)
            actor.Height = SkullwHeight;
        if (actor.Bodyphased == MonaiSkullwinvis)
        {
            actor.ThStand = SkullwPhased;
            actor.ThWalk = SkullwPhased;
            actor.ThRun = SkullwWakeup;
            actor.ThMissile = SkullwWakeup;
            actor.ThMelee = SkullwWakeup;
        }
        else
        {
            actor.ThStand = SkullwStand;
            actor.ThWalk = SkullwWalk;
            actor.ThRun = SkullwRun1;
            actor.ThMissile = SkullwMagic;
            actor.ThMelee = SkullwTele1;
        }
        if ((actor.Spawnflags & MonSkullwizMinions) != 0)
        {
            actor.Health *= 1.5f;
            actor.Skin = 2;
            if (actor.MinionMaxcount == 0)
                actor.MinionMaxcount = 3;
        }
        else if ((actor.Spawnflags & MonSkullwizGuardian) != 0)
        {
            actor.Health *= 2;
            actor.Skin = 3;
            actor.Poisonous = true;
        }
        else
        {
            if (Random() < 0.5f)
            {
                actor.Spawnflags |= MonSkullwizShadow;
                actor.Health *= 2;
                actor.Skin = 4;
            }
        }
        actor.Checkattack = SkullWizCheckAttack;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "skullwiz/sight.wav", 1, AttnNorm);
        return true;
    }

    internal static void InfoSkullwizLink(Ent self)
    {
        if (self.Enemy)
            return;
        Ent master = self;
        bool loopcondition = true;
        Ent ent = self;
        while (loopcondition)
        {
            ent.Enemy = master;
            Ent currlink = Find(World, static e => e.Targetname, ent.Target);
            if (!currlink || currlink == master)
                loopcondition = false;
            else
            {
                ent.Enemy = currlink;
                ent = currlink;
            }
        }
    }

    internal static void SpawnInfoSkullwizDestination(Ent self)
    {
        if (self.Targetname.Length == 0 || self.Target.Length == 0)
        {
            Delete(self);
            return;
        }
        self.Mangle = self.Angles;
        if (self.Distance <= 0)
            self.Distance = 192;
        self.State = 0;
        if (self.Targetname == self.Target)
        {
            self.Enemy = self;
            self.Owner = self;
        }
        else
        {
            SetThink(self, InfoSkullwizLink);
            self.Nextthink = Time + 0.2f + Random();
        }
    }
}
