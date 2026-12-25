#nullable disable warnings
// Converted from common/monsters/monster/justice.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class JusticeScript
{
    internal const int AnimJusticeSmash = 1;
    internal const int AnimJusticeWalk = 11;
    internal const int AnimJusticeTaunt = 24;
    internal const int AnimJusticeSummon = 33;
    internal const int AnimJusticeFlame = 43;
    internal const int AnimJusticeRun = 56;
    internal const int AnimJusticePainA = 63;
    internal const int AnimJusticeFist = 67;
    internal const int AnimJusticeStand = 79;
    internal const int AnimJusticeJump = 96;
    internal const int AnimJusticeDeathB = 103;
    internal const int AnimJusticeDeathA = 112;
    internal const int AnimJusticeDrawA = 122;
    internal const int AnimJusticeDrawB = 127;
    internal const int AnimJusticeSwing = 132;
    internal const int AnimJusticeWalkB = 145;
    internal const int AnimJusticeDrawC = 158;
    internal const int AnimJusticeIdleC = 163;
    internal const int AnimJusticeDrawD = 176;
    internal const int AnimJusticeDrawD5 = 180;
    internal const int AnimJusticeIdleD = 181;
    internal const int AnimJusticeDrawE = 195;
    internal const int AnimJusticeMagicB = 200;
    internal const int AnimJusticeFlameT = 214;
    internal const int AnimJusticeMagicA = 226;
    internal const int AnimJusticeCharge = 234;
    internal const int StateStand = 1;
    internal const int StateTaunt = 3;
    internal const int StateIdlec = 5;
    internal const int StateIdled = 7;
    internal const int StateWalk = 10;
    internal const int StateRun = 15;
    internal const int StateMelee = 20;
    internal const int StateJump = 25;
    internal const int StateMagica = 30;
    internal const int StateMagicb = 32;
    internal const int StateFlame = 34;
    internal const int StateLine = 36;
    internal const int StateSummon = 38;
    internal const int StatePain = 40;
    internal const int StateDead = 42;
    internal const int JusticeSwback = 1;
    internal const int JusticeSwshoulder = 2;
    internal const int JusticeSwhand = 3;
    internal const int JusticeSwfloor = 4;
    internal const int JusticeSfxdef = 0;
    internal const int JusticeSfxdraw = 1;
    internal const int JusticeSfxsheath = 2;
    internal const int JusticeSfxswoosh = 3;
    internal const int JusticeSfxsilent = 4;
    internal const int JusticePhase0 = -1;
    internal const int JusticePhase1 = 1;
    internal const int JusticePhase2 = 2;
    internal const int JusticePhase3 = 3;
    internal const int JusticePhase4 = 4;
    internal const float JusticespdWalk = 5.8f;
    internal const float JusticespdSwing = 24.5f;
    internal const float JusticespdSmash = 22.9f;

    internal static void JusticeSwordSound(Ent self)
    {
        float r = Random();
        if (r < 0.25f)
            PlaySound(self, ChWeaponSingle, "weapons/sword1a.wav", 1, AttnNorm);
        else if (r < 0.5f)
            PlaySound(self, ChWeaponSingle, "weapons/sword2a.wav", 1, AttnNorm);
        else if (r < 0.75f)
            PlaySound(self, ChWeaponSingle, "weapons/sword1b.wav", 1, AttnNorm);
        else
            PlaySound(self, ChWeaponSingle, "weapons/sword2b.wav", 1, AttnNorm);
    }

    internal static void JusticeCreateAttachment(Ent self)
    {
        if (!self.Attachment)
        {
            self.Attachment = SpawnEntity();
            self.Attachment.Owner = self;
            self.Attachment.Classname = "attachment";
        }
    }

    internal static void JusticeFinishAttachment(Ent self)
    {
        if (self.Attachment)
            SetModel(self.Attachment, "");
    }

    internal static void JusticeRemoveAttachment(Ent self)
    {
        if (self.Attachment)
        {
            SetThink(self.Attachment, Delete);
            self.Attachment.Nextthink = Time + 0.1f;
        }
        self.Attachment = World;
    }

    internal static void JusticeUpdateAttachment(Ent self, float attFrame)
    {
        MakeVectors(self.Angles);
        self.Attachment.Origin = self.Origin + AttackVector(V(24, 0, 32));
        SetOrigin(self.Attachment, self.Attachment.Origin);
        self.Attachment.Frame = attFrame;
    }

    internal static void JusticeSetupAttachment(Ent self)
    {
        if (!self.Attachment)
            JusticeCreateAttachment(self);
        SetModel(self.Attachment, "progs/s_judgemagic.spr");
        self.Attachment.Skin = 0;
        JusticeUpdateAttachment(self, 0);
    }

    internal static void JusticeStandframe(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
        self.Nextthink = Time + 0.1f;
        SetThink(self, JusticeStandframe);
        JusticeFinishAttachment(self);
        if (self.Walkframe == 0)
        {
            if (Random() < 0.2f)
                PlaySound(self, ChVoice, "justice/idle1.wav", 1, AttnIdle);
        }
        self.Frame = AnimJusticeStand + self.Walkframe;
        self.Walkframe += 1;
        if (self.Walkframe > 15)
        {
            self.Walkframe = 0;
            float r = 0f;
            if (self.Goalentity && self.Pausetime != -1 && Time > (self.Pausetime + 0.5f))
                r = 0;
            else
                r = Random();
            if (r < 0.2f)
            {
                if (self.Pausetime > 0)
                    self.Pausetime += 0.5f;
                r = self.Lefty;
                while (self.Lefty == r)
                    self.Lefty = Rint(Random() * 3);
                if (self.Lefty <= 1)
                {
                    self.State = StateTaunt;
                    JusticeChecksword(self, JusticeSwshoulder, JusticeSfxswoosh);
                }
                else if (self.Lefty <= 2)
                {
                    self.State = StateIdlec;
                    JusticeChecksword(self, JusticeSwshoulder, JusticeSfxswoosh);
                }
                else
                {
                    if (!self.AttackSwitch)
                    {
                        self.State = StateIdled;
                        self.Cnt = 0;
                        JusticeChecksword(self, JusticeSwfloor, JusticeSfxswoosh);
                    }
                }
            }
        }
        else
            AiStand(self);
    }

    internal static void JusticeTauntframe(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
        self.Nextthink = Time + 0.1f;
        SetThink(self, JusticeTauntframe);
        if (self.Pausetime > 0)
            self.Pausetime += 0.1f;
        if (self.Walkframe == 3 || self.Walkframe == 12)
            JusticeSwordSound(self);
        if (self.Walkframe <= 7)
            self.Frame = AnimJusticeTaunt + self.Walkframe;
        else if (self.Walkframe == 8)
            self.Frame = AnimJusticeTaunt + 8 - 1;
        else
            self.Frame = AnimJusticeTaunt + (16 - self.Walkframe);
        self.Walkframe += 1;
        if (self.Walkframe > 16)
            self.ThStand?.Invoke(self);
        else
            AiStand(self);
    }

    internal static void JusticeIdleCframe(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
        self.Nextthink = Time + 0.1f;
        SetThink(self, JusticeIdleCframe);
        if (self.Pausetime > 0)
            self.Pausetime += 0.1f;
        if (self.Walkframe == 1 || self.Walkframe == 22)
            JusticeSwordSound(self);
        if (self.Walkframe <= 12)
            self.Frame = AnimJusticeIdleC + self.Walkframe;
        else
            self.Frame = AnimJusticeIdleC + (24 - self.Walkframe);
        self.Walkframe += 1;
        if (self.Walkframe > 24)
            self.ThStand?.Invoke(self);
        else
            AiStand(self);
    }

    internal static void JusticeIdleDframe(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
        self.Nextthink = Time + 0.1f;
        SetThink(self, JusticeIdleDframe);
        if (self.Pausetime > 0)
            self.Pausetime += 0.1f;
        self.Frame = AnimJusticeIdleD + self.Walkframe;
        self.Walkframe += 1;
        if (self.Walkframe > 13)
        {
            if (Random() < self.AttackChance)
            {
                self.State = StateStand;
                JusticeChecksword(self, JusticeSwshoulder, JusticeSfxswoosh);
            }
            else
                self.Walkframe = 0;
            self.AttackChance += 0.2f;
        }
        else
            AiStand(self);
    }

    internal static void JusticeWalkframe(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
        self.Nextthink = Time + 0.1f;
        SetThink(self, JusticeWalkframe);
        self.AttackSwitch = true;
        JusticeFinishAttachment(self);
        if (self.Walkframe == 0 || self.Walkframe == 7)
            MonsterFootstep(self, false);
        if (self.Walkframe == 3)
        {
            if (Random() < 0.2f)
                PlaySound(self, ChVoice, "justice/idle1.wav", 1, AttnIdle);
        }
        if ((self.MoveAltwalk ? 1 : 0) > 0)
            self.Frame = AnimJusticeWalkB + self.Walkframe;
        else
            self.Frame = AnimJusticeWalk + self.Walkframe;
        self.Walkframe += 1;
        if (self.Walkframe > 11)
            self.Walkframe = 0;
        AiWalk(self, JusticespdWalk);
    }

    internal static void JusticeRunframe(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
        self.Nextthink = Time + 0.1f;
        SetThink(self, JusticeRunframe);
        JusticeFinishAttachment(self);
        if (self.Walkframe == 0 || self.Walkframe == 4)
            MonsterFootstep(self, false);
        if (self.Walkframe == 2)
        {
            if (Random() < 0.2f)
                PlaySound(self, ChVoice, "justice/idle1.wav", 1, AttnIdle);
        }
        self.Frame = AnimJusticeRun + self.Walkframe;
        self.Walkframe += 1;
        if (self.Walkframe > 5)
            self.Walkframe = 0;
        if (self.Health < (self.MaxHealth * 0.5f))
            AiRun(self, 28);
        else
            AiRun(self, 24);
    }

    internal static void JusticeChargeframe(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
        if (self.Walkframe == 0 || self.Walkframe == 4)
            WParryTrigger(self, 0);
        self.Nextthink = Time + 0.1f;
        SetThink(self, JusticeChargeframe);
        JusticeFinishAttachment(self);
        if (self.Walkframe == 2 || self.Walkframe == 8)
            JusticeSwordSound(self);
        else if (self.Walkframe == 0 || self.Walkframe == 3 || self.Walkframe == 6 || self.Walkframe == 9)
            MonsterFootstep(self, false);
        if (self.Walkframe == 1 || self.Walkframe == 2)
        {
            AiMelee(self, DeathType.Justice, 100, true);
            if (self.State == StatePain)
                return;
        }
        else if (self.Walkframe >= 5 && self.Frame <= 9)
        {
            AiMelee(self, DeathType.Justice, 100, true);
            if (self.State == StatePain)
                return;
        }
        self.Frame = AnimJusticeCharge + self.Walkframe;
        self.Walkframe += 1;
        if (self.Walkframe > 11)
            self.ThRun?.Invoke(self);
        else
        {
            if (self.Health < (self.MaxHealth * 0.5f))
            {
                AiFace(self);
                AiForward(self, 28);
            }
            else
            {
                AiFace(self);
                AiForward(self, 20);
            }
        }
    }

    internal static void JusticeAiMelee(Ent self)
    {
        if (VLen(self.Enemy.Origin - self.Origin) > 100)
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        if (WParry(self, self.Enemy))
            return;
        float ldmg = (Random() + Random() + Random()) * 30;
        TDamage(self.Enemy, self, self, ldmg, DeathType.Justice);
        PlaySound(self, ChVoice, "justice/smash_hitheavy.wav", 1, AttnNorm);
        SpawnMeatSpray(self, self.Origin + v_forward * 16, Crandom() * 100 * v_right);
        SpawnMeatSpray(self, self.Origin + v_forward * 16, Crandom() * 100 * v_right);
    }

    internal static void JusticeSmashframe(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
        if (self.Walkframe == 1)
            WParryTrigger(self, 0);
        self.Nextthink = Time + 0.1f;
        SetThink(self, JusticeSmashframe);
        JusticeFinishAttachment(self);
        AiFace(self);
        if (self.Walkframe >= 1 && self.Walkframe <= 5)
            AiForward(self, JusticespdSmash / 5);
        if (self.Walkframe == 3)
            JusticeSwordSound(self);
        else if (self.Walkframe == 5)
        {
            JusticeAiMelee(self);
            if (self.State == StatePain)
                return;
        }
        self.Frame = AnimJusticeSmash + self.Walkframe;
        self.Walkframe = self.Walkframe + 1;
        if (self.Walkframe > 9)
            self.ThRun?.Invoke(self);
    }

    internal static void JusticeFiremagicA(Ent self, float offset)
    {
        if (!self.Enemy)
            return;
        if (self.Health < 1)
            return;
        self.Effects |= EfMuzzleflash;
        PlaySound(self, ChWeaponSingle, "justice/magic_fire.wav", 1, AttnNorm);
        AiFace(self);
        MakeVectors(self.Angles);
        Vector3 org = self.Origin + AttackVector(V(24, 0, 32));
        Vector3 dir = Normalize(self.Enemy.Origin - org);
        Ent newmis = LaunchSpike(self, org, dir);
        SetModel(newmis, "progs/proj_judger.mdl");
        newmis.Dmg = 20;
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Velocity = dir * 400;
        SetTouch(newmis, MissileTouch);
        newmis.Projectiledeathtype = DeathType.Justice;
    }

    internal static void JusticeMagicAframe(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
        self.Nextthink = Time + 0.1f;
        SetThink(self, JusticeMagicAframe);
        AiFace(self);
        if (self.Walkframe == 0)
        {
            PlaySound(self, ChWeaponSingle, "justice/magic_attack.wav", 1, AttnNorm);
            self.Frame = AnimJusticeMagicA;
            JusticeSetupAttachment(self);
            AiFace(self);
        }
        else if (self.Walkframe >= 1 && self.Walkframe <= 3)
        {
            self.Frame = AnimJusticeMagicA + 2 - 1;
            JusticeUpdateAttachment(self, self.Walkframe);
            Particle(self.Attachment.Origin, V(0, 0, 1) * (20 + Random() * 20), 100, 100);
            AiFace(self);
        }
        else if (self.Walkframe >= 4 && self.Walkframe <= 7)
        {
            self.Frame = (AnimJusticeMagicA + 3 - 1) + (self.Walkframe - 4);
            JusticeUpdateAttachment(self, self.Walkframe);
            JusticeFiremagicA(self, self.Walkframe - 4);
        }
        else if (self.Walkframe == 8)
        {
            self.Frame = AnimJusticeMagicA + 7 - 1;
            SpawnExplosion(ExplodeBurstSmoke, self.Attachment.Origin, "weapons/resist_rocket.wav");
            JusticeFinishAttachment(self);
        }
        else
            self.ThRun?.Invoke(self);
        self.Walkframe += 1;
    }

    internal static void JusticeAnimateFireball(Ent self)
    {
        if (Time > self.Cnt)
        {
            Delete(self);
            return;
        }
        if (self.Noise.Length != 0 && Time > self.Volume)
        {
            self.Volume = Time + 1;
            PlaySound(self, ChVoice, self.Noise, 0.3f, AttnIdle);
        }
        if (Random() < 0.05f)
            SpawnProjectileSmoke(self.Origin, 200, 50, 250);
        self.Walkframe += 1;
        if (self.Walkframe >= 14)
            self.Walkframe = 0;
        self.Frame = self.Walkframe;
        SetThink(self, JusticeAnimateFireball);
        self.Nextthink = Time + 0.1f;
    }

    internal static void JusticeFireflamewall(Ent self, bool fireExplode)
    {
        if (!self.Enemy)
            return;
        AiFace(self);
        FixedMakeVectors(self.Angles);
        Vector3 org = self.Origin + AttackVector(V(32, 0, -16));
        Vector3 eorg = org + AttackVector(V(16, 0, 16));
        if (fireExplode)
        {
            self.ProjAttarc = 1 + Skill;
            if (self.ProjAttarc > 3)
                self.ProjAttarc = 3;
            self.ProjAttarc = -self.ProjAttarc;
            float explType = 0f;
            if (Random() < 0.5f)
                explType = ExplodeMed;
            else
                explType = ExplodeBig;
            SpawnExplosion(explType, eorg, "justice/flame_explode.wav");
        }
        else
        {
            PlaySound(self, ChWeaponSingle, "justice/flame_fire.wav", 1, AttnNorm);
            if (Random() > 0.5f)
                SpawnProjectileSmoke(eorg, 200, 50, 250);
        }
        FixedMakeVectors(self.Angles);
        Vector3 torg = self.Enemy.Origin + (v_right * (self.ProjAttarc * 24));
        float targetang = SubElevation(self, 30, self.Origin, torg, 600);
        Vector3 ang = VecToAngles(torg - org);
        ang.X = -targetang;
        MakeVectors(ang);
        Vector3 dir = (v_forward + (v_up * (Random() * 0.2f))) * 600;
        float fireLife = (5 / 2f) + Random() + Random();
        Ent newmis = LaunchFireball(self, org, dir, 600);
        newmis.Projectiledeathtype = DeathType.Justice;
        newmis.Frame = Floor(Random() * 14);
        newmis.Walkframe = newmis.Frame;
        SetThink(newmis, JusticeAnimateFireball);
        newmis.Nextthink = Time + 0.1f;
        newmis.Cnt = fireLife;
        float r = Random();
        if (r < 0.2f)
        {
            SetModel(newmis, "progs/s_flamemed.spr");
            SetSize(newmis, V(-8, -8, 0), V(8, 8, 32));
        }
        else if (r < 0.5f)
        {
            SetModel(newmis, "progs/s_flamesml.spr");
            SetSize(newmis, V(-6, -6, 0), V(6, 6, 24));
        }
        else
        {
            SetModel(newmis, "progs/s_flametiny.spr");
            SetSize(newmis, V(-4, -4, 0), V(4, 4, 16));
        }
        r = Random();
        if (r < 0.25f)
            newmis.Noise = "ambience/flames1.wav";
        else if (r < 0.5f)
            newmis.Noise = "ambience/flames2.wav";
        else if (r < 0.75f)
            newmis.Noise = "ambience/flames3.wav";
        else
            newmis.Noise = "ambience/flames4.wav";
        PlaySound(newmis, ChVoice, newmis.Noise, 0.3f, AttnIdle);
        newmis.Volume = Time + 1;
        self.ProjAttarc += 1;
    }

    internal static void JusticeFlamewall(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
        self.Nextthink = Time + 0.1f;
        SetThink(self, JusticeFlamewall);
        self.Frame = AnimJusticeFlame + self.Walkframe;
        if (self.Walkframe >= 0 && self.Walkframe <= 6)
            AiFace(self);
        if (self.Walkframe == 0)
        {
            self.AttackRage = 1;
            PlaySound(self, ChWeaponSingle, "justice/flame_attack.wav", 1, AttnNorm);
        }
        else if (self.Walkframe == 6)
        {
            self.AttackCount = 3;
            JusticeFireflamewall(self, true);
        }
        else if (self.Walkframe >= 12)
        {
            AiFace(self);
            self.AttackTimer = Time + 1 + Random();
            self.AttackState = AsStraight;
            SetThink(self, self.ThRun);
        }
        else if (self.Walkframe >= 7 && self.Walkframe <= 10)
        {
            if (VisblockedWide(self, self.Enemy, V(32, 0, -16), Vector3.Zero))
            {
                self.Walkframe = 11;
                self.Frame = AnimJusticeFlame + self.Walkframe;
            }
            else
            {
                self.AttackCount -= 1;
                if (self.AttackCount > 0)
                {
                    if (self.Walkframe == 10)
                        self.Walkframe = 6;
                    JusticeFireflamewall(self, false);
                    self.Nextthink = Time + 0.05f;
                }
                else
                {
                    self.Walkframe = 11;
                    self.Frame = AnimJusticeFlame + self.Walkframe;
                    self.AttackRage += 1;
                    if (self.AttackRage <= 3 - Skill)
                    {
                        self.AttackCount = 3;
                        self.Walkframe = 1;
                    }
                }
            }
        }
        self.Walkframe = self.Walkframe + 1;
    }

    internal static void JusticeMagicBframe(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
    }

    internal static void JusticeFlameline(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
    }

    internal static void JusticeJumpTouch(Ent self, Ent toucher)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
        JusticeFinishAttachment(self);
        AiJumpbreakable(self, toucher, 30);
        SetTouch(self, null);
        self.Count += 1;
        SetThink(self, JusticeJump6);
        self.Nextthink = Time + 0.1f;
        if (self.Jumptouch == toucher)
            self.JumpFlag = Time + 2;
        self.Jumptouch = toucher;
        if (toucher.Monsterdef != self.Monsterdef && toucher.Takedamage != 0)
        {
            if (VLen(self.Velocity) > 300)
            {
                float ldmg = 20 + 10 * Random();
                TDamage(toucher, self, self, ldmg, DeathType.Justice);
                SpawnMeatSpray(self, toucher.Origin, toucher.Velocity);
                SpawnMeatSpray(self, toucher.Origin, toucher.Velocity);
                SpawnMeatSpray(self, toucher.Origin, toucher.Velocity);
            }
        }
        if (!TCheckbottom(self))
        {
            if (IsOnGround(self))
            {
                if (self.Count < 2)
                    SetThink(self, JusticeJump);
            }
        }
        else
            JusticeJump6(self);
    }

    internal static void JusticeJump7(Ent self)
    {
        SetAnimofs(self, AnimJusticeJump, 7, JusticeRun);
        self.AttackState = AsStraight;
        self.Angles = self.Angles with { Z = 0 };
        self.Angles = self.Angles with { X = self.Angles.Z };
        AiFace(self);
    }

    internal static void JusticeJump6(Ent self) { SetAnimofs(self, AnimJusticeJump, 6, JusticeJump7); MonsterFootstep(self, false); }

    internal static void JusticeJump5(Ent self)
    {
        SetAnimofs(self, AnimJusticeJump, 5, JusticeJump5);
        if (self.Velocity == Vector3.Zero || self.Oldorigin == self.Origin)
        {
            self.IdealYaw = Random() * 360;
            SetThink(self, JusticeJump6);
        }
        self.Oldorigin = self.Origin;
    }

    internal static void JusticeJump4(Ent self) { SetAnimofs(self, AnimJusticeJump, 4, JusticeJump5); }
    internal static void JusticeJump3(Ent self) { SetAnimofs(self, AnimJusticeJump, 3, JusticeJump4); }

    internal static void JusticeJump2(Ent self)
    {
        SetAnimofs(self, AnimJusticeJump, 2, JusticeJump3);
        AiFace(self);
        SetTouch(self, JusticeJumpTouch);
        self.JumpFlag = Time + 2;
        PlaySound(self, ChWeaponSingle, "justice/leap1.wav", 1, AttnNorm);
        FixedMakeVectors(self.Angles);
        self.Velocity = (v_forward * 450) + (V(0, 0, 1) * 225);
        UnsetOnGround(self);
        self.Oldorigin = self.Origin;
    }

    internal static void JusticeJump1(Ent self) { SetAnimofs(self, AnimJusticeJump, 1, JusticeJump2); AiFace(self); }

    internal static void JusticeJump(Ent self)
    {
        self.AttackActive = true;
        JusticeFinishAttachment(self);
        self.State = StateJump;
        self.PainFinished = Time + 1;
        JusticeChecksword(self, JusticeSwhand, JusticeSfxdef);
    }

    internal static void JusticeStand(Ent self)
    {
        JusticeFinishAttachment(self);
        if (self.Pausetime > 0 && self.Weaponstate != JusticeSwshoulder)
            self.Pausetime += 0.5f;
        self.State = StateStand;
        JusticeChecksword(self, JusticeSwshoulder, JusticeSfxdef);
    }

    internal static void JusticeWalk(Ent self)
    {
        self.State = StateWalk;
        JusticeFinishAttachment(self);
        if ((self.MoveAltwalk ? 1 : 0) > 0)
            JusticeChecksword(self, JusticeSwhand, JusticeSfxdef);
        else
            JusticeChecksword(self, JusticeSwback, JusticeSfxdef);
    }

    internal static void JusticeRun(Ent self)
    {
        if (!self.AttackActive)
            self.JumpFlag = Time + 2;
        self.AttackActive = true;
        JusticeFinishAttachment(self);
        self.State = StateRun;
        JusticeChecksword(self, JusticeSwhand, JusticeSfxdef);
    }

    internal static void JusticeMelee(Ent self)
    {
        self.AttackActive = true;
        self.AttackSidestep = 0;
        JusticeFinishAttachment(self);
        self.State = StateMelee;
        self.PainFinished = Time + 1;
        JusticeChecksword(self, JusticeSwhand, JusticeSfxdef);
    }

    internal static void JusticeRange(Ent self)
    {
        self.AttackActive = true;
        JusticeFinishAttachment(self);
        if (IsMonster(self.Enemy))
            self.State = StateMagica;
        else
        {
            float achance = 0.6f - (Skill * 0.1f);
            if (Random() > achance)
                self.State = StateFlame;
            else
                self.State = StateMagica;
            if (self.Enemy.Origin.Z > (self.Origin.Z + 32))
                self.State = StateMagica;
            if (self.AttackTimer < Time)
            {
                self.AttackCount = 3;
                self.State = StateMagica;
            }
            else
                self.State = StateMagica;
        }
        self.PainFinished = Time + 1;
        JusticeChecksword(self, JusticeSwhand, JusticeSfxdef);
    }

    internal static void JusticeFinishsword(Ent self)
    {
        self.AttackChance = 0;
        self.Walkframe = self.AttackChance;
        if (self.State == StateStand)
            JusticeStandframe(self);
        else if (self.State == StateTaunt)
            JusticeTauntframe(self);
        else if (self.State == StateIdlec)
            JusticeIdleCframe(self);
        else if (self.State == StateIdled)
            JusticeIdleDframe(self);
        else if (self.State == StateWalk)
            JusticeWalkframe(self);
        else if (self.State == StateMelee)
        {
            if (VLen(Vec2(self.Enemy.Origin - self.Origin)) < 100)
                JusticeSmashframe(self);
            else
                JusticeChargeframe(self);
        }
        else if (self.State == StateJump)
            JusticeJump1(self);
        else if (self.State == StateMagica)
            JusticeMagicAframe(self);
        else if (self.State == StateMagicb)
            JusticeMagicBframe(self);
        else if (self.State == StateLine)
            JusticeFlameline(self);
        else if (self.State == StateFlame)
            JusticeFlamewall(self);
        else
            JusticeRunframe(self);
    }

    internal static void JusticeMovesword(Ent self)
    {
        self.Nextthink = Time + 0.1f;
        SetThink(self, JusticeMovesword);
        if (self.Walkframe == 2)
        {
            if (self.Blendsfx == JusticeSfxdraw)
                PlaySound(self, ChWeaponSingle, "justice/sword_draw.wav", 1, AttnNorm);
            else if (self.Blendsfx == JusticeSfxsheath)
                PlaySound(self, ChWeaponSingle, "justice/sword_sheath.wav", 1, AttnNorm);
            else if (self.Blendsfx == JusticeSfxswoosh)
                JusticeSwordSound(self);
        }
        if (self.Blenddir == 1)
            self.Frame = self.Blendstart + self.Walkframe;
        else
            self.Frame = self.Blendstart + (4 - self.Walkframe);
        self.Walkframe += 1;
        if (self.Walkframe > 4)
            JusticeFinishsword(self);
    }

    internal static void JusticeChecksword(Ent self, float finalstate, float soundtype)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
        JusticeFinishAttachment(self);
        self.Walkframe = 0;
        if (finalstate == self.Weaponstate)
            JusticeFinishsword(self);
        else
        {
            self.Blendstart = AnimJusticeDrawA;
            self.Blenddir = 1;
            self.Blendsfx = soundtype;
            if (self.Weaponstate == JusticeSwback)
            {
                if (finalstate == JusticeSwshoulder)
                {
                    if (soundtype == 0)
                        self.Blendsfx = JusticeSfxdraw;
                    self.Blendstart = AnimJusticeDrawC;
                    self.Blenddir = -1;
                }
                else if (finalstate == JusticeSwhand)
                {
                    if (soundtype == 0)
                        self.Blendsfx = JusticeSfxdraw;
                    self.Blendstart = AnimJusticeDrawA;
                    self.Blenddir = 1;
                }
                else if (finalstate == JusticeSwfloor)
                {
                    if (soundtype == 0)
                        self.Blendsfx = JusticeSfxsheath;
                    self.Blendstart = AnimJusticeDrawD;
                    self.Blenddir = 1;
                }
            }
            else if (self.Weaponstate == JusticeSwshoulder)
            {
                if (finalstate == JusticeSwback)
                {
                    if (soundtype == 0)
                        self.Blendsfx = JusticeSfxsheath;
                    self.Blendstart = AnimJusticeDrawC;
                    self.Blenddir = 1;
                }
                else if (finalstate == JusticeSwhand)
                {
                    if (soundtype == 0)
                        self.Blendsfx = JusticeSfxsheath;
                    self.Blendstart = AnimJusticeDrawB;
                    self.Blenddir = -1;
                }
                else if (finalstate == JusticeSwfloor)
                {
                    if (soundtype == 0)
                        self.Blendsfx = JusticeSfxsheath;
                    self.Blendstart = AnimJusticeDrawD;
                    self.Blenddir = 1;
                }
            }
            else if (self.Weaponstate == JusticeSwhand)
            {
                if (finalstate == JusticeSwback)
                {
                    if (soundtype == 0)
                        self.Blendsfx = JusticeSfxdraw;
                    self.Blendstart = AnimJusticeDrawA;
                    self.Blenddir = -1;
                }
                else if (finalstate == JusticeSwshoulder)
                {
                    if (soundtype == 0)
                        self.Blendsfx = JusticeSfxsheath;
                    self.Blendstart = AnimJusticeDrawB;
                    self.Blenddir = 1;
                }
                else if (finalstate == JusticeSwfloor)
                {
                    if (soundtype == 0)
                        self.Blendsfx = JusticeSfxsheath;
                    self.Blendstart = AnimJusticeDrawE;
                    self.Blenddir = -1;
                }
            }
            else if (self.Weaponstate == JusticeSwfloor)
            {
                if (finalstate == JusticeSwback)
                {
                    if (soundtype == 0)
                        self.Blendsfx = JusticeSfxdraw;
                    self.Blendstart = AnimJusticeDrawD;
                    self.Blenddir = -1;
                }
                else if (finalstate == JusticeSwshoulder)
                {
                    if (soundtype == 0)
                        self.Blendsfx = JusticeSfxsheath;
                    self.Blendstart = AnimJusticeDrawD;
                    self.Blenddir = -1;
                }
                else if (finalstate == JusticeSwhand)
                {
                    if (soundtype == 0)
                        self.Blendsfx = JusticeSfxsheath;
                    self.Blendstart = AnimJusticeDrawE;
                    self.Blenddir = -1;
                }
            }
            self.Weaponstate = finalstate;
            JusticeMovesword(self);
        }
    }

    internal static void JusticePainA1(Ent self) { MonsterAnimate(self, AnimJusticePainA, 4, JusticePainA1, JusticeRun); }

    internal static void JusticePain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (deathtype != DeathType.Generic && (Random() * 200) > damage)
            return;
        if (self.State == StateDead)
            return;
        JusticeFinishAttachment(self);
        self.PainFinished = Time + 2;
        self.State = StatePain;
        JusticePainA1(self);
        PlaySound(self, ChVoice, "justice/pain1.wav", 1, AttnNorm);
    }

    internal static void JusticeDieA1(Ent self)
    {
        MonsterAnimate(self, AnimJusticeDeathA, 10, JusticeDieA1, CorpseThink);
        switch (self.Walkframe + 1)
        {
            case 6:
                PlaySound(self, ChWeaponSingle, "gibs/gibmetala.wav", 1, AttnNorm);
                break;
        }
    }

    internal static void JusticeDieB1(Ent self)
    {
        MonsterAnimate(self, AnimJusticeDeathB, 9, JusticeDieB1, CorpseThink);
        switch (self.Walkframe + 1)
        {
            case 7:
                PlaySound(self, ChWeaponSingle, "gibs/gibmetala.wav", 1, AttnNorm);
                break;
        }
    }

    internal static void JusticeDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        JusticeFinishAttachment(self);
        JusticeRemoveAttachment(self);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/h_justice.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/w_justicesword.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib_justiceboot.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib_justiceshould.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        self.Solid = SolidNot;
        PlaySound(self, ChVoice, "justice/death1.wav", 1, AttnNorm);
        if (Random() < 0.5f)
            JusticeDieA1(self);
        else
            JusticeDieB1(self);
    }

    internal static bool JusticeCheckAttack(Ent self)
    {
        if (IsMonster(self.Enemy))
        {
            if (VLen(self.Enemy.Origin - self.Origin) > 100)
                self.AttackState = AsMissile;
            else
                self.AttackState = AsMelee;
            return true;
        }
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
            if (Time < self.AttackFinished)
                return false;
            self.AttackFinished = Time + 1 + 2 * Random();
            self.AttackState = AsMissile;
            return true;
        }
        if (Time < self.AttackFinished)
            return false;
        if (AiCheckmelee(self, 200, 0))
        {
            if (VLen(self.Enemy.Origin - self.Origin) > 100 && Random() < 0.5f)
            {
                self.AttackState = AsMissile;
                self.AttackFinished = Time + 2 + Random();
                return true;
            }
            self.AttackState = AsMelee;
            return true;
        }
        if (self.JumpFlag < Time && Infront(self, self.Enemy))
        {
            if (self.Enemy.Origin.Z <= self.Origin.Z)
            {
                float edist = VLen2(self.Enemy.Origin - self.Origin);
                if (edist > 200 && edist < 350)
                {
                    self.AttackFinished = Time + Random();
                    self.Jumptouch = World;
                    self.Count = 0;
                    JusticeJump(self);
                    return true;
                }
            }
        }
        if (VLen(self.Enemy.Origin - self.Origin) < 250)
            return false;
        self.AttackState = AsMissile;
        self.AttackFinished = Time + 2 + Random();
        return true;
    }

    internal static void SpawnMonsterJustice(Ent self) { MonsterStart(self, true, Monsters.Justice); }
    internal static void SpawnMonsterBaron(Ent self) { MonsterStart(self, true, Monsters.Justice); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 600;
        actor.Gibhealth = -60;
        actor.ThStand = JusticeStand;
        actor.ThWalk = JusticeWalk;
        actor.ThRun = JusticeRun;
        actor.ThMelee = JusticeMelee;
        actor.ThMissile = JusticeRange;
        actor.ThPain = JusticePain;
        actor.ThDie = JusticeDie;
        actor.Checkattack = JusticeCheckAttack;
        actor.Weaponstate = JusticeSwshoulder;
        actor.State = StateStand;
        actor.Steptype = FsTypelarge;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "justice/sight1.wav", 1, AttnNorm);
        return true;
    }
}
