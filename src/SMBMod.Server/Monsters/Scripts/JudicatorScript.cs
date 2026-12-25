#nullable disable warnings
// Converted from common/monsters/monster/judicator.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class JudicatorScript
{
    internal const int AnimJudgeSmash = 1;
    internal const int AnimJudgeWalk = 11;
    internal const int AnimJudgeTaunt = 24;
    internal const int AnimJudgeSummon = 33;
    internal const int AnimJudgeFlame = 43;
    internal const int AnimJudgeRun = 56;
    internal const int AnimJudgePainA = 63;
    internal const int AnimJudgeFist = 67;
    internal const int AnimJudgeStand = 79;
    internal const int AnimJudgeJump = 96;
    internal const int AnimJudgeDeathB = 103;
    internal const int AnimJudgeDeathA = 112;
    internal const int AnimJudgeDrawA = 122;
    internal const int AnimJudgeDrawB = 127;
    internal const int AnimJudgeSwing = 132;
    internal const int AnimJudgeWalkB = 145;
    internal const int AnimJudgeDrawC = 158;
    internal const int AnimJudgeIdleC = 163;
    internal const int AnimJudgeDrawD = 176;
    internal const int AnimJudgeDrawD5 = 180;
    internal const int AnimJudgeIdleD = 181;
    internal const int AnimJudgeDrawE = 195;
    internal const int AnimJudgeMagicB = 200;
    internal const int AnimJudgeFlameT = 214;
    internal const int AnimJudgeMagicA = 226;
    internal const int AnimJudgeCharge = 234;
    internal const int MonJudgeBlue = 4;
    internal const int JudgeSpawnNogfx = 32;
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
    internal const int JudgeSwback = 1;
    internal const int JudgeSwshoulder = 2;
    internal const int JudgeSwhand = 3;
    internal const int JudgeSwfloor = 4;
    internal const int JudgeSfxdef = 0;
    internal const int JudgeSfxdraw = 1;
    internal const int JudgeSfxsheath = 2;
    internal const int JudgeSfxswoosh = 3;
    internal const int JudgeSfxsilent = 4;
    internal const int JudgePhase0 = -1;
    internal const int JudgePhase1 = 1;
    internal const int JudgePhase2 = 2;
    internal const int JudgePhase3 = 3;
    internal const int JudgePhase4 = 4;
    internal const float JudgespdWalk = 7.4f;
    internal const float JudgespdSwing = 31.4f;
    internal const float JudgespdSmash = 29.3f;

    internal static void JudgeSwordSound(Ent self)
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

    internal static void JudgeWaveSetupHP(Ent self)
    {
        if (self.Bosswave >= self.Bosswavetotal)
        {
            self.Health = self.Bosswaveqty;
            self.Bosswavetrig = -1000;
        }
        else
        {
            self.Health = ((self.Bosswavetotal - self.Bosswave) + 1) * self.Bosswaveqty;
            self.Bosswavetrig = self.Health - self.Bosswaveqty;
        }
    }

    internal static bool JudgeWaveCheck(Ent self)
    {
        if (self.Style == JudgePhase3)
            return true;
        if (self.Health > 1 && self.Health < self.Bosswavetrig)
        {
            self.Noise = "";
            if (self.Bosswave == 1)
                self.Noise = self.Noise1;
            else if (self.Bosswave == 2)
                self.Noise = self.Noise2;
            else if (self.Bosswave == 3)
                self.Noise = self.Noise3;
            else if (self.Bosswave == 4)
                self.Noise = self.Noise4;
            if (self.Noise != "")
            {
                foreach (Ent it in EntitiesWhere(static e => e.Targetname, self.Noise))
                {
                    if (it.Use is not null)
                        it.Use?.Invoke(it, World, self);
                }
            }
            self.Bosswave += 1;
            JudgeWaveSetupHP(self);
            self.Style = JudgePhase3;
            return true;
        }
        return false;
    }

    internal static bool JudgeCheckTether(Ent self)
    {
        if (VLen(self.Origin - self.Movelast.Origin) < self.Tetherrange)
            return false;
        else
        {
            if (Infront(self, self.Movelast) && Infront(self, self.Enemy))
                return false;
            else
                return true;
        }
    }

    internal static void JudgeStandframe(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
        self.Nextthink = Time + 0.1f;
        SetThink(self, JudgeStandframe);
        if (self.Walkframe == 0)
        {
            if (Random() < 0.2f)
                PlaySound(self, ChVoice, "judge/idle1.wav", 1, AttnIdle);
        }
        self.Frame = AnimJudgeStand + self.Walkframe;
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
                    JudgeChecksword(self, JudgeSwshoulder, JudgeSfxswoosh);
                }
                else if (self.Lefty <= 2)
                {
                    self.State = StateIdlec;
                    JudgeChecksword(self, JudgeSwshoulder, JudgeSfxswoosh);
                }
                else
                {
                    if (!self.AttackSwitch)
                    {
                        self.State = StateIdled;
                        self.Cnt = 0;
                        JudgeChecksword(self, JudgeSwfloor, JudgeSfxswoosh);
                    }
                }
            }
        }
        else
            AiStand(self);
    }

    internal static void JudgeTauntframe(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
        self.Nextthink = Time + 0.1f;
        SetThink(self, JudgeTauntframe);
        if (self.Pausetime > 0)
            self.Pausetime += 0.1f;
        if (self.Walkframe == 3 || self.Walkframe == 12)
            JudgeSwordSound(self);
        if (self.Walkframe <= 7)
            self.Frame = AnimJudgeTaunt + self.Walkframe;
        else if (self.Walkframe == 8)
            self.Frame = AnimJudgeTaunt + 8 - 1;
        else
            self.Frame = AnimJudgeTaunt + (16 - self.Walkframe);
        self.Walkframe += 1;
        if (self.Walkframe > 16)
            self.ThStand?.Invoke(self);
        else
            AiStand(self);
    }

    internal static void JudgeIdleCframe(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
        self.Nextthink = Time + 0.1f;
        SetThink(self, JudgeIdleCframe);
        if (self.Pausetime > 0)
            self.Pausetime += 0.1f;
        if (self.Walkframe == 1 || self.Walkframe == 22)
            JudgeSwordSound(self);
        if (self.Walkframe <= 12)
            self.Frame = AnimJudgeIdleC + self.Walkframe;
        else
            self.Frame = AnimJudgeIdleC + (24 - self.Walkframe);
        self.Walkframe += 1;
        if (self.Walkframe > 24)
            self.ThStand?.Invoke(self);
        else
            AiStand(self);
    }

    internal static void JudgeIdleDframe(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
        self.Nextthink = Time + 0.1f;
        SetThink(self, JudgeIdleDframe);
        if (self.Pausetime > 0)
            self.Pausetime += 0.1f;
        self.Frame = AnimJudgeIdleD + self.Walkframe;
        self.Walkframe += 1;
        if (self.Walkframe > 13)
        {
            if (Random() < self.AttackChance)
            {
                self.State = StateStand;
                JudgeChecksword(self, JudgeSwshoulder, JudgeSfxswoosh);
            }
            else
                self.Walkframe = 0;
            self.AttackChance += 0.2f;
        }
        else
            AiStand(self);
    }

    internal static void JudgeWalkframe(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
        self.Nextthink = Time + 0.1f;
        SetThink(self, JudgeWalkframe);
        self.AttackSwitch = true;
        if (self.Walkframe == 0 || self.Walkframe == 7)
            MonsterFootstep(self, false);
        if (self.Walkframe == 3)
        {
            if (Random() < 0.2f)
                PlaySound(self, ChVoice, "judge/idle1.wav", 1, AttnIdle);
        }
        if ((self.MoveAltwalk ? 1 : 0) > 0)
            self.Frame = AnimJudgeWalkB + self.Walkframe;
        else
            self.Frame = AnimJudgeWalk + self.Walkframe;
        self.Walkframe += 1;
        if (self.Walkframe > 11)
            self.Walkframe = 0;
        AiWalk(self, JudgespdWalk);
    }

    internal static void JudgeRunframe(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
        if (JudgeWaveCheck(self))
        {
            JudgeSummon(self);
            return;
        }
        self.Nextthink = Time + 0.1f;
        SetThink(self, JudgeRunframe);
        if (self.Walkframe == 0 || self.Walkframe == 4)
            MonsterFootstep(self, false);
        if (self.Walkframe == 2)
        {
            if (Random() < 0.2f)
                PlaySound(self, ChVoice, "judge/idle1.wav", 1, AttnIdle);
        }
        self.Frame = AnimJudgeRun + self.Walkframe;
        self.Walkframe += 1;
        if (self.Walkframe > 5)
            self.Walkframe = 0;
        if (JudgeCheckTether(self))
            AiRun(self, 0);
        else
            AiRun(self, 24);
    }

    internal static void JudgeFistframe(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
        if (JudgeWaveCheck(self))
        {
            JudgeSummon(self);
            return;
        }
        self.Nextthink = Time + 0.1f;
        SetThink(self, JudgeFistframe);
        if (self.Walkframe >= 0 && self.Walkframe <= 7)
            AiFace(self);
        self.Frame = AnimJudgeFist + self.Walkframe;
        if (self.Walkframe == 0)
            PlaySound(self, ChWeaponSingle, "judge/smash_roar.wav", 1, AttnNorm);
        else if (self.Walkframe == 6 && self.Enemy)
        {
            if (VLen(self.Enemy.Origin - self.Origin) > 200)
                self.AttackSidestep = 1;
        }
        else if (self.Walkframe == 7)
        {
            AiChargenoturn(self, 4);
            AiShockwave(self, V(24, 8, -22), 30, 512, 250, 500, DeathType.Judicator, "judge/smash_ground.wav");
        }
        if (self.AttackSidestep != 0)
        {
            self.Walkframe = 0;
            if (Random() < 0.7f)
                JudgeJump(self);
            else
                self.StartMissile();
        }
        else
        {
            self.Walkframe += 1;
            if (self.Walkframe > 11)
                self.ThRun?.Invoke(self);
        }
    }

    internal static void JudgeChargeframe(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
    }

    internal static void JudgeAiMelee(Ent self)
    {
        if (VLen(self.Enemy.Origin - self.Origin) > 100)
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        float ldmg = (Random() + Random() + Random()) * 30;
        TDamage(self.Enemy, self, self, ldmg, DeathType.Judicator);
        PlaySound(self, ChVoice, "judge/smash_hitheavy.wav", 1, AttnNorm);
        SpawnMeatSpray(self, self.Origin + v_forward * 16, Crandom() * 100 * v_right);
        SpawnMeatSpray(self, self.Origin + v_forward * 16, Crandom() * 100 * v_right);
    }

    internal static void JudgeSwingframe(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
        if (JudgeWaveCheck(self))
        {
            JudgeSummon(self);
            return;
        }
        self.Nextthink = Time + 0.1f;
        SetThink(self, JudgeSwingframe);
        AiFace(self);
        if (self.Walkframe >= 1 && self.Walkframe <= 4)
            AiForward(self, JudgespdSwing / 4);
        if (self.Walkframe == 2 || self.Walkframe == 7)
            JudgeSwordSound(self);
        else if (self.Walkframe == 3 || self.Walkframe == 8)
            JudgeAiMelee(self);
        self.Frame = AnimJudgeSwing + self.Walkframe;
        self.Walkframe = self.Walkframe + 1;
        if (self.Walkframe > 11)
            self.ThRun?.Invoke(self);
    }

    internal static void JudgeSmashframe(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
        if (JudgeWaveCheck(self))
        {
            JudgeSummon(self);
            return;
        }
        self.Nextthink = Time + 0.1f;
        SetThink(self, JudgeSmashframe);
        AiFace(self);
        if (self.Walkframe >= 1 && self.Walkframe <= 5)
            AiForward(self, JudgespdSmash / 5);
        if (self.Walkframe == 3)
            JudgeSwordSound(self);
        else if (self.Walkframe == 5)
            JudgeAiMelee(self);
        self.Frame = AnimJudgeSmash + self.Walkframe;
        self.Walkframe = self.Walkframe + 1;
        if (self.Walkframe > 9)
            self.ThRun?.Invoke(self);
    }

    internal static void JudgeAnimateFireball(Ent self)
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
        SetThink(self, JudgeAnimateFireball);
        self.Nextthink = Time + 0.1f;
    }

    internal static void JudgeFlamewall(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
    }

    internal static void JudgeMagicAframe(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
    }

    internal static void JudgeFiremagicB(Ent self, float offset)
    {
        if (!self.Enemy)
            return;
        if (self.Health < 1)
            return;
        self.Effects |= EfMuzzleflash;
        PlaySound(self, ChWeaponSingle, "judge/magic_fire.wav", 1, AttnNorm);
        AiFace(self);
        FixedMakeVectors(self.Angles);
        Vector3 org = self.Origin + AttackVector(V(24, 0, 32));
        Vector3 firePat = Vector3.Zero;
        firePat.Y = -2 + offset;
        org += AttackVector(firePat * 16);
        Vector3 dir = v_forward + (v_right * (firePat.Y * 0.2f));
        if (offset <= Skill)
        {
            Ent proj = LaunchSpike(self, org, dir);
            proj.Projectiledeathtype = DeathType.Judicator;
            proj.Classname = "judge_spike";
            proj.Dmg = 25;
            proj.Avelocity = Vector3.Zero;
            SetModel(proj, "progs/proj_judger.mdl");
            SetSize(proj, Vector3.Zero, Vector3.Zero);
            proj.Velocity = dir * 600;
        }
        if (offset == 0)
        {
            if (Random() < 0.1f)
            {
                dir = v_forward;
                Ent newmis = LaunchFireball(self, org, dir, (100 + (100 * Random())));
                newmis.Projectiledeathtype = DeathType.Judicator;
                newmis.Frame = Floor(Random() * 14);
                newmis.Walkframe = newmis.Frame;
                SetThink(newmis, JudgeAnimateFireball);
                newmis.Nextthink = Time + 0.1f;
                newmis.Cnt = Time + 10;
                SetModel(newmis, "progs/s_flametiny.spr");
                SetSize(newmis, V(-4, -4, 0), V(4, 4, 16));
                float r = Random();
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
            }
            else
                SpawnVelocitySmoke(org, dir + v_up, 200, 50);
        }
        else
            SpawnVelocitySmoke(org, dir + v_up, 200, 50);
    }

    internal static void JudgeMagicBframe(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
        if (JudgeWaveCheck(self))
        {
            JudgeSummon(self);
            return;
        }
        self.Nextthink = Time + 0.1f;
        SetThink(self, JudgeMagicBframe);
        AiFace(self);
        self.Frame = AnimJudgeMagicB + self.Walkframe;
        if (self.Walkframe == 0)
            PlaySound(self, ChWeaponSingle, "judge/magic_attack.wav", 1, AttnNorm);
        else if (self.Walkframe >= 1 && self.Walkframe <= 4)
            AiFace(self);
        else if (self.Walkframe >= 5 && self.Walkframe <= 8)
            JudgeFiremagicB(self, self.Walkframe - 5);
        self.Walkframe += 1;
        if (self.Walkframe > 13)
            self.ThRun?.Invoke(self);
    }

    internal static void LaunchTrail(Ent self, Vector3 org, Vector3 dir)
    {
        Ent newmis = LaunchFireball(self, org, dir, 600);
        newmis.Projectiledeathtype = DeathType.Judicator;
        newmis.Frame = Floor(Random() * 14);
        newmis.Walkframe = newmis.Frame;
        SetThink(newmis, JudgeAnimateFireball);
        newmis.Nextthink = Time + 0.1f;
        newmis.Cnt = Time + 10;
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
    }

    internal static void JudgeFireflameline(Ent self)
    {
        if (!self.Enemy)
            return;
        AiFace(self);
        FixedMakeVectors(self.Angles);
        Vector3 org = self.Origin + AttackVector(V(48, 0, 0));
        Vector3 dir = v_forward;
        LaunchTrail(self, org, dir);
    }

    internal static void JudgeFlameline(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
        if (JudgeWaveCheck(self))
        {
            JudgeSummon(self);
            return;
        }
        self.Nextthink = Time + 0.1f;
        SetThink(self, JudgeFlameline);
        if (self.Walkframe <= 6)
            AiFace(self);
        self.Frame = AnimJudgeFlameT + self.Walkframe;
        if (self.Walkframe == 0)
            PlaySound(self, ChWeaponSingle, "judge/flame_attack.wav", 1, AttnNorm);
        else if (self.Walkframe == 6)
            JudgeFireflameline(self);
        else if (self.Walkframe > 11)
        {
            self.AttackTimer = Time + 1 + Random();
            self.AttackState = AsStraight;
            SetThink(self, self.ThRun);
        }
        self.Walkframe += 1;
    }

    internal static void JudgeJumpTouch(Ent self, Ent toucher)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
        AiJumpbreakable(self, toucher, 30);
        SetTouch(self, null);
        self.Count += 1;
        SetThink(self, JudgeJump6);
        self.Nextthink = Time + 0.1f;
        if (self.Jumptouch == toucher)
            self.JumpFlag = Time + 2;
        self.Jumptouch = toucher;
        if (toucher.Monsterdef != self.Monsterdef && toucher.Takedamage != 0)
        {
            if (VLen(self.Velocity) > 300)
            {
                float ldmg = 20 + 10 * Random();
                TDamage(toucher, self, self, ldmg, DeathType.Judicator);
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
                    SetThink(self, JudgeJump);
            }
        }
        else
            JudgeJump6(self);
    }

    internal static void JudgeJump7(Ent self)
    {
        SetAnimofs(self, AnimJudgeJump, 7, JudgeRun);
        self.AttackState = AsStraight;
        self.Angles = self.Angles with { Z = 0 };
        self.Angles = self.Angles with { X = self.Angles.Z };
        AiFace(self);
    }

    internal static void JudgeJump6(Ent self) { SetAnimofs(self, AnimJudgeJump, 6, JudgeJump7); MonsterFootstep(self, false); }

    internal static void JudgeJump5(Ent self)
    {
        SetAnimofs(self, AnimJudgeJump, 5, JudgeJump5);
        if (self.Velocity == Vector3.Zero || self.Oldorigin == self.Origin)
        {
            self.IdealYaw = Random() * 360;
            SetThink(self, JudgeJump6);
        }
        self.Oldorigin = self.Origin;
    }

    internal static void JudgeJump4(Ent self) { SetAnimofs(self, AnimJudgeJump, 4, JudgeJump5); }
    internal static void JudgeJump3(Ent self) { SetAnimofs(self, AnimJudgeJump, 3, JudgeJump4); }

    internal static void JudgeJump2(Ent self)
    {
        SetAnimofs(self, AnimJudgeJump, 2, JudgeJump3);
        AiFace(self);
        SetTouch(self, JudgeJumpTouch);
        self.JumpFlag = Time + 2;
        PlaySound(self, ChWeaponSingle, "judge/leap1.wav", 1, AttnNorm);
        FixedMakeVectors(self.Angles);
        self.Velocity = (v_forward * 450) + (V(0, 0, 1) * 225);
        UnsetOnGround(self);
        self.Oldorigin = self.Origin;
    }

    internal static void JudgeJump1(Ent self) { SetAnimofs(self, AnimJudgeJump, 1, JudgeJump2); AiFace(self); }

    internal static void JudgeJump(Ent self)
    {
        self.AttackActive = true;
        if (JudgeWaveCheck(self))
        {
            JudgeSummon(self);
            return;
        }
        self.State = StateJump;
        self.PainFinished = Time + 1;
        JudgeChecksword(self, JudgeSwhand, JudgeSfxdef);
    }

    internal static void JudgeStand(Ent self)
    {
        if (self.Pausetime > 0 && self.Weaponstate != JudgeSwshoulder)
            self.Pausetime += 0.5f;
        self.State = StateStand;
        JudgeChecksword(self, JudgeSwshoulder, JudgeSfxdef);
    }

    internal static void JudgeWalk(Ent self)
    {
        self.State = StateWalk;
        if ((self.MoveAltwalk ? 1 : 0) > 0)
            JudgeChecksword(self, JudgeSwhand, JudgeSfxdef);
        else
            JudgeChecksword(self, JudgeSwback, JudgeSfxdef);
    }

    internal static void JudgeRun(Ent self)
    {
        if (!self.AttackActive)
            self.JumpFlag = Time + 2;
        self.AttackActive = true;
        if (JudgeWaveCheck(self))
        {
            JudgeSummon(self);
            return;
        }
        self.State = StateRun;
        JudgeChecksword(self, JudgeSwhand, JudgeSfxdef);
    }

    internal static void JudgeMelee(Ent self)
    {
        self.AttackActive = true;
        self.AttackSidestep = 0;
        if (JudgeWaveCheck(self))
        {
            JudgeSummon(self);
            return;
        }
        self.State = StateMelee;
        self.PainFinished = Time + 1;
        JudgeChecksword(self, JudgeSwhand, JudgeSfxdef);
    }

    internal static void JudgeRange(Ent self)
    {
        self.AttackActive = true;
        if (JudgeWaveCheck(self))
        {
            JudgeSummon(self);
            return;
        }
        if (IsMonster(self.Enemy))
            self.State = StateMagicb;
        else
        {
            if (VLen(self.Enemy.Origin - self.Origin) < 400)
                self.State = StateLine;
            else
                self.State = StateMagicb;
            if (self.AttackTimer < Time)
                self.State = StateMagicb;
            else
                self.State = StateMagicb;
        }
        self.PainFinished = Time + 1;
        JudgeChecksword(self, JudgeSwhand, JudgeSfxdef);
    }

    internal static void JudgeFinishsword(Ent self)
    {
        self.AttackChance = 0;
        self.Walkframe = self.AttackChance;
        if (self.State == StateStand)
            JudgeStandframe(self);
        else if (self.State == StateTaunt)
            JudgeTauntframe(self);
        else if (self.State == StateIdlec)
            JudgeIdleCframe(self);
        else if (self.State == StateIdled)
            JudgeIdleDframe(self);
        else if (self.State == StateWalk)
            JudgeWalkframe(self);
        else if (self.State == StateMelee)
        {
            if (IsMonster(self.Enemy))
                JudgeSmashframe(self);
            else if (AiCheckmelee(self, 100, 64))
                JudgeSwingframe(self);
            else
                JudgeFistframe(self);
        }
        else if (self.State == StateJump)
            JudgeJump1(self);
        else if (self.State == StateMagica)
            JudgeMagicAframe(self);
        else if (self.State == StateMagicb)
            JudgeMagicBframe(self);
        else if (self.State == StateLine)
            JudgeFlameline(self);
        else if (self.State == StateFlame)
            JudgeFlamewall(self);
        else
            JudgeRunframe(self);
    }

    internal static void JudgeMovesword(Ent self)
    {
        if (JudgeWaveCheck(self))
        {
            JudgeSummon(self);
            return;
        }
        self.Nextthink = Time + 0.1f;
        SetThink(self, JudgeMovesword);
        if (self.Walkframe == 2)
        {
            if (self.Blendsfx == JudgeSfxdraw)
                PlaySound(self, ChWeaponSingle, "judge/sword_draw.wav", 1, AttnNorm);
            else if (self.Blendsfx == JudgeSfxsheath)
                PlaySound(self, ChWeaponSingle, "judge/sword_sheath.wav", 1, AttnNorm);
            else if (self.Blendsfx == JudgeSfxswoosh)
                JudgeSwordSound(self);
        }
        if (self.Blenddir == 1)
            self.Frame = self.Blendstart + self.Walkframe;
        else
            self.Frame = self.Blendstart + (4 - self.Walkframe);
        self.Walkframe += 1;
        if (self.Walkframe > 4)
            JudgeFinishsword(self);
    }

    internal static void JudgeChecksword(Ent self, float finalstate, float soundtype)
    {
        if (self.Health < 1)
            return;
        if (self.State == StateDead)
            return;
        self.Walkframe = 0;
        if (finalstate == self.Weaponstate)
            JudgeFinishsword(self);
        else
        {
            self.Blendstart = AnimJudgeDrawA;
            self.Blenddir = 1;
            self.Blendsfx = soundtype;
            if (self.Weaponstate == JudgeSwback)
            {
                if (finalstate == JudgeSwshoulder)
                {
                    if (soundtype == 0)
                        self.Blendsfx = JudgeSfxdraw;
                    self.Blendstart = AnimJudgeDrawC;
                    self.Blenddir = -1;
                }
                else if (finalstate == JudgeSwhand)
                {
                    if (soundtype == 0)
                        self.Blendsfx = JudgeSfxdraw;
                    self.Blendstart = AnimJudgeDrawA;
                    self.Blenddir = 1;
                }
                else if (finalstate == JudgeSwfloor)
                {
                    if (soundtype == 0)
                        self.Blendsfx = JudgeSfxsheath;
                    self.Blendstart = AnimJudgeDrawD;
                    self.Blenddir = 1;
                }
            }
            else if (self.Weaponstate == JudgeSwshoulder)
            {
                if (finalstate == JudgeSwback)
                {
                    if (soundtype == 0)
                        self.Blendsfx = JudgeSfxsheath;
                    self.Blendstart = AnimJudgeDrawC;
                    self.Blenddir = 1;
                }
                else if (finalstate == JudgeSwhand)
                {
                    if (soundtype == 0)
                        self.Blendsfx = JudgeSfxsheath;
                    self.Blendstart = AnimJudgeDrawB;
                    self.Blenddir = -1;
                }
                else if (finalstate == JudgeSwfloor)
                {
                    if (soundtype == 0)
                        self.Blendsfx = JudgeSfxsheath;
                    self.Blendstart = AnimJudgeDrawD;
                    self.Blenddir = 1;
                }
            }
            else if (self.Weaponstate == JudgeSwhand)
            {
                if (finalstate == JudgeSwback)
                {
                    if (soundtype == 0)
                        self.Blendsfx = JudgeSfxdraw;
                    self.Blendstart = AnimJudgeDrawA;
                    self.Blenddir = -1;
                }
                else if (finalstate == JudgeSwshoulder)
                {
                    if (soundtype == 0)
                        self.Blendsfx = JudgeSfxsheath;
                    self.Blendstart = AnimJudgeDrawB;
                    self.Blenddir = 1;
                }
                else if (finalstate == JudgeSwfloor)
                {
                    if (soundtype == 0)
                        self.Blendsfx = JudgeSfxsheath;
                    self.Blendstart = AnimJudgeDrawE;
                    self.Blenddir = -1;
                }
            }
            else if (self.Weaponstate == JudgeSwfloor)
            {
                if (finalstate == JudgeSwback)
                {
                    if (soundtype == 0)
                        self.Blendsfx = JudgeSfxdraw;
                    self.Blendstart = AnimJudgeDrawD;
                    self.Blenddir = -1;
                }
                else if (finalstate == JudgeSwshoulder)
                {
                    if (soundtype == 0)
                        self.Blendsfx = JudgeSfxsheath;
                    self.Blendstart = AnimJudgeDrawD;
                    self.Blenddir = -1;
                }
                else if (finalstate == JudgeSwhand)
                {
                    if (soundtype == 0)
                        self.Blendsfx = JudgeSfxsheath;
                    self.Blendstart = AnimJudgeDrawE;
                    self.Blenddir = -1;
                }
            }
            self.Weaponstate = finalstate;
            JudgeMovesword(self);
        }
    }

    internal static void SpawnJudgeMinFX(Ent self)
    {
        float r = Random() * 5;
        string snd = "";
        if (r < 1)
            snd = "misc/r_tele1.wav";
        else if (r < 2)
            snd = "misc/r_tele2.wav";
        else if (r < 3)
            snd = "misc/r_tele3.wav";
        else if (r < 4)
            snd = "misc/r_tele4.wav";
        else
            snd = "misc/r_tele5.wav";
        PlaySound(self, ChVoice, snd, 1, AttnNorm);
        TeTeleport(self.Origin);
    }

    internal static void FireJudgePlasma(Ent self)
    {
        MakeVectors(self.Angles);
        Vector3 ovec = V(24, 8, 112) + (Random() * V(-16, -12, 32));
        Vector3 org = self.Origin + AttackVector(ovec);
        Vector3 rndvec = RandomVec() * 50;
        Vector3 destvec = Normalize(rndvec);
        Ent plasma = LaunchPlasma(self, org, destvec);
        SetModel(plasma, "progs/proj_lightning2.mdl");
        SetSize(plasma, Vector3.Zero, Vector3.Zero);
        plasma.Projectiledeathtype = DeathType.Judicator;
        plasma.Velocity = v_forward + destvec * 600;
    }

    internal static void SpawnJudgeMin(Ent self)
    {
        FireJudgePlasma(self);
        float scount = self.AttackSummon;
        while (scount > 0)
        {
            SetThink(self.Bossminchain, SpawnJudgeMinFX);
            self.Bossminchain.Nextthink = Time + 0.01f + Random() * 0.3f;
            self.Pos1 = self.Bossminchain.Origin;
            self.JudgeSummonflag = FindMinionspace(self.Pos1);
            if (self.JudgeSummonflag)
                MinionSpawn(self, self.Pos1, SpawnEntity("monster"), Monsters.Gaunt);
            self.Bossminchain = self.Bossminchain.Entchain;
            scount -= 1;
        }
    }

    internal static void SetupJudgeMin(Ent self)
    {
        FixedMakeVectors(self.Angles);
        Vector3 ovec = V(24, 8, 112) + (Random() * V(-16, -12, 32));
        Vector3 org = self.Origin + AttackVector(ovec);
        Particle(org, V(0, 0, 1) * (20 + Random() * 20), 75, 75);
        FireJudgePlasma(self);
        float scount = self.AttackSummon;
        while (scount > 0)
        {
            Vector3 start = self.Bossminchain.Origin - org;
            Vector3 offset = RandomVec() * 50;
            Vector3 targpos = Normalize(start + offset);
            TraceLine(org, org + targpos * 600, 0, self);
            SendCSQCLightningBeam(org, trace_endpos);
            if (Random() < 0.5f)
            {
                if (Random() < 0.5f)
                    PlaySound(self.Bossminchain, ChanBody, "judge/elec_arch1.wav", 1, AttnNorm);
                else
                    PlaySound(self.Bossminchain, ChanBody, "judge/elec_arch2.wav", 1, AttnNorm);
            }
            self.Bossminchain = self.Bossminchain.Entchain;
            scount -= 1;
        }
    }

    internal static void JudgeSummonframe(Ent self)
    {
        self.Nextthink = Time + 0.1f;
        SetThink(self, JudgeSummonframe);
        if (self.Walkframe < 4 || self.Walkframe > 9)
            AiFace(self);
        if (self.Walkframe >= 0 && self.Walkframe <= 3)
        {
            self.Frame = AnimJudgeSummon + self.Walkframe;
            if (self.Walkframe == 0)
                PlaySound(self, ChWeaponSingle, "judge/summon.wav", 1, AttnNorm);
        }
        else if (self.Walkframe >= 4 && self.Walkframe <= 9)
        {
            self.Frame = AnimJudgeSummon + self.Walkframe;
            if (self.Walkframe == 9 && self.AttackCount == 1)
                SpawnJudgeMin(self);
            else
                SetupJudgeMin(self);
        }
        if (self.Walkframe > 8)
        {
            self.AttackCount -= 1;
            if (self.AttackCount > 0)
                self.Walkframe = 3;
            else
                self.Frame = AnimJudgeSummon + (13 - self.Walkframe);
        }
        self.Walkframe += 1;
        if (self.Walkframe > 13)
        {
            self.Walkframe = 0;
            ResistChangeType(self, false);
            self.Style = JudgePhase2;
            self.ThRun?.Invoke(self);
        }
    }

    internal static void JudgeSummon(Ent self)
    {
        self.Nextthink = Time + 0.1f;
        SetThink(self, JudgeSummonframe);
        ResistChangeType(self, true);
        self.AttackState = AsStraight;
        float scount = self.AttackSummon;
        while (scount > 0)
        {
            float tries = 4;
            while (tries > 0)
            {
                self.Pos2 = RandomVec() + V(1, 1, 1) * (self.Bossminbase * self.Bossminrnd);
                if (self.Pos2.Z < self.Maxs.Z)
                    self.Pos2.Z = self.Maxs.Z;
                self.Pos1 = self.Origin + self.Pos2;
                self.JudgeSummonflag = FindMinionspace(self.Pos1);
                tries -= 1;
                if (self.JudgeSummonflag)
                    tries = -10;
            }
            if (tries == -10)
                self.Bossminchain.Origin = self.Pos1;
            else
                self.Bossminchain.Origin = self.Origin;
            self.Bossminchain = self.Bossminchain.Entchain;
            scount -= 1;
        }
        self.PainFinished = Time + 5;
        self.Walkframe = 0;
        self.AttackCount = 2;
        JudgeSummonframe(self);
    }

    internal static void JudgePainA4(Ent self) { SetAnimofs(self, AnimJudgePainA, 4, JudgeRun); }
    internal static void JudgePainA3(Ent self) { SetAnimofs(self, AnimJudgePainA, 3, JudgePainA4); }
    internal static void JudgePainA2(Ent self) { SetAnimofs(self, AnimJudgePainA, 2, JudgePainA3); }
    internal static void JudgePainA1(Ent self) { SetAnimofs(self, AnimJudgePainA, 1, JudgePainA2); }

    internal static void JudgePain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if ((Random() * 200) > damage)
            return;
        if (self.State == StateDead)
            return;
        self.PainFinished = Time + 2;
        if (JudgeWaveCheck(self))
        {
            JudgeSummon(self);
            return;
        }
        JudgePainA1(self);
        PlaySound(self, ChVoice, "judge/pain1.wav", 1, AttnNorm);
    }

    internal static void JudgeDieA10(Ent self) { SetAnimofs(self, AnimJudgeDeathA, 10, JudgeDieA10); CorpseThink(self); }
    internal static void JudgeDieA9(Ent self) { SetAnimofs(self, AnimJudgeDeathA, 9, JudgeDieA10); }
    internal static void JudgeDieA8(Ent self) { SetAnimofs(self, AnimJudgeDeathA, 8, JudgeDieA9); }
    internal static void JudgeDieA7(Ent self) { SetAnimofs(self, AnimJudgeDeathA, 7, JudgeDieA8); }

    internal static void JudgeDieA6(Ent self)
    {
        SetAnimofs(self, AnimJudgeDeathA, 6, JudgeDieA7);
        PlaySound(self, ChWeaponSingle, "gibs/gibmetala.wav", 1, AttnNorm);
    }

    internal static void JudgeDieA5(Ent self) { SetAnimofs(self, AnimJudgeDeathA, 5, JudgeDieA6); }
    internal static void JudgeDieA4(Ent self) { SetAnimofs(self, AnimJudgeDeathA, 4, JudgeDieA5); }
    internal static void JudgeDieA3(Ent self) { SetAnimofs(self, AnimJudgeDeathA, 3, JudgeDieA4); }
    internal static void JudgeDieA2(Ent self) { SetAnimofs(self, AnimJudgeDeathA, 2, JudgeDieA3); }
    internal static void JudgeDieA1(Ent self) { SetAnimofs(self, AnimJudgeDeathA, 1, JudgeDieA2); self.Solid = SolidNot; }
    internal static void JudgeDieB9(Ent self) { SetAnimofs(self, AnimJudgeDeathB, 9, JudgeDieB9); CorpseThink(self); }
    internal static void JudgeDieB8(Ent self) { SetAnimofs(self, AnimJudgeDeathB, 8, JudgeDieB9); }

    internal static void JudgeDieB7(Ent self)
    {
        SetAnimofs(self, AnimJudgeDeathB, 7, JudgeDieB8);
        PlaySound(self, ChWeaponSingle, "gibs/gibmetala.wav", 1, AttnNorm);
    }

    internal static void JudgeDieB6(Ent self) { SetAnimofs(self, AnimJudgeDeathB, 6, JudgeDieB7); }
    internal static void JudgeDieB5(Ent self) { SetAnimofs(self, AnimJudgeDeathB, 5, JudgeDieB6); }
    internal static void JudgeDieB4(Ent self) { SetAnimofs(self, AnimJudgeDeathB, 4, JudgeDieB5); }
    internal static void JudgeDieB3(Ent self) { SetAnimofs(self, AnimJudgeDeathB, 3, JudgeDieB4); }
    internal static void JudgeDieB2(Ent self) { SetAnimofs(self, AnimJudgeDeathB, 2, JudgeDieB3); }
    internal static void JudgeDieB1(Ent self) { SetAnimofs(self, AnimJudgeDeathB, 1, JudgeDieB2); self.Solid = SolidNot; }

    internal static void JudgeDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        if (self.Message2.Length != 0)
        {
            foreach (Ent it in EntitiesWhere(static e => e.Targetname, self.Message2))
            {
                if (it.Use is not null)
                    it.Use?.Invoke(it, World, self);
            }
        }
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/h_judge.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/w_judgesword.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib_judgeboot.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib_judgeshould.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "judge/death1.wav", 1, AttnNorm);
        if (Random() < 0.5f)
            JudgeDieA1(self);
        else
            JudgeDieB1(self);
    }

    internal static bool JudgeMinionsetup(Ent self)
    {
        Ent minPrev = World;
        Ent minFirst = World;
        float scount = self.AttackSummon;
        Ent newmis = World;
        while (scount > 0)
        {
            newmis = SpawnEntity();
            newmis.Origin = self.Origin;
            newmis.Owner = self;
            if (!minFirst)
                minFirst = newmis;
            if (!minPrev)
                minPrev = newmis;
            else
            {
                minPrev.Entchain = newmis;
                minPrev = newmis;
            }
            scount -= 1;
        }
        if (minFirst)
        {
            newmis.Entchain = minFirst;
            self.Bossminchain = minFirst;
            return false;
        }
        return true;
    }

    internal static void JudgeSpawntether(Ent self)
    {
        self.Movelast = SpawnEntity();
        self.Movelast.Owner = self;
        self.Movelast.Classname = "tether";
        SetMovetype(self.Movelast, MovetypeNone);
        self.Movelast.Solid = SolidNot;
        self.Movelast.Origin = self.Origin;
        SetSize(self.Movelast, Vector3.Zero, Vector3.Zero);
    }

    internal static void JudgeReadyframe(Ent self) { self.Takedamage = DamageAim; self.Style = JudgePhase2; ResistChangeType(self, false); }

    internal static bool JudgeCheckAttack(Ent self)
    {
        if (Random() < 0.5f && AiCheckmelee(self, 200, 64))
        {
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
        if (self.JumpFlag < Time && Infront(self, self.Enemy))
        {
            if (self.Enemy.Origin.Z <= self.Origin.Z)
            {
                float edist = VLen2(self.Enemy.Origin - self.Origin);
                if (edist > 200 && edist < 300)
                {
                    self.AttackFinished = Time + Random();
                    self.Jumptouch = World;
                    self.Count = 0;
                    JudgeJump(self);
                    return true;
                }
            }
        }
        if (Time < self.AttackFinished)
            return false;
        self.AttackState = AsMissile;
        self.AttackFinished = Time + 2 + Random();
        return true;
    }

    internal static void JudgeAwake(Ent self, Ent actor, Ent trigger)
    {
        self.Use = null;
        self.Style = JudgePhase1;
        self.Frame = AnimJudgeStand;
        self.Takedamage = DamageNo;
        self.YawSpeed = 20;
        self.Velocity = Vector3.Zero;
        self.Walkframe = 0;
        self.AttackSummon = Skill + 1;
        if (self.Tetherrange < 32)
            self.Tetherrange = 500;
        if (self.Bossminbase <= 64)
            self.Bossminbase = 128;
        if (self.Bossminrnd <= 64)
            self.Bossminrnd = 128;
        if (self.AttackSummon > 3)
            self.AttackSummon = 3;
        if (self.Tethertarget.Length == 0)
            JudgeSpawntether(self);
        else
            self.Movelast = Find(World, static e => e.Targetname, self.Tethertarget);
        if (!self.Movelast)
        {
            Delete(self);
            return;
        }
        if (JudgeMinionsetup(self))
        {
            Delete(self);
            return;
        }
        if (!self.Nospawndamage)
            SpawnTdeath(self.Origin, self);
        if ((self.Spawnflags & JudgeSpawnNogfx) == 0)
            SpawnTfog(self.Origin);
        ResistSave(self);
        ResistChangeType(self, true);
        self.Deadflag = DeadNo;
        if (self.Bosswave < 1)
            self.Bosswavetotal = 4;
        else
            self.Bosswavetotal = self.Bosswave;
        self.Bosswave = 1;
        if (self.Bosswaveqty < 1)
            self.Bosswaveqty = 500;
        self.MaxHealth = self.Bosswavetotal * self.Bosswaveqty;
        JudgeWaveSetupHP(self);
        self.PainFinished = Time + 3;
        self.AttackFinished = Time + 2;
        self.Movetarget = World;
        self.Goalentity = self.Movetarget;
        self.Enemy = self.Goalentity;
        if (self.Message.Length != 0)
        {
            foreach (Ent it in EntitiesWhere(static e => e.Targetname, self.Message))
            {
                if (it.Use is not null)
                    it.Use?.Invoke(it, World, self);
            }
            self.Message = "";
        }
        self.Message2 = self.Target;
        self.Deathtarget = "";
        self.Target2 = self.Deathtarget;
        self.Target = self.Target2;
        JudgeReadyframe(self);
    }

    internal static void SpawnMonsterJudicator(Ent self) { MonsterStart(self, true, Monsters.Judicator); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (Random() < 0.5f || (actor.Spawnflags & MonJudgeBlue) != 0)
            actor.Skin = 1;
        else
            actor.Skin = 0;
        actor.Health = 50000;
        actor.Gibhealth = -60;
        actor.ThStand = JudgeStand;
        actor.ThWalk = JudgeWalk;
        actor.ThRun = JudgeRun;
        actor.ThMelee = JudgeMelee;
        actor.ThMissile = JudgeRange;
        actor.ThPain = JudgePain;
        actor.ThDie = JudgeDie;
        actor.Checkattack = JudgeCheckAttack;
        actor.Weaponstate = JudgeSwshoulder;
        actor.State = StateStand;
        actor.Style = JudgePhase0;
        actor.ResistCells = 0.75f;
        actor.ResistRockets = actor.ResistCells;
        actor.Reflectlightning = true;
        actor.Reflectplasma = true;
        actor.Steptype = FsTypelarge;
        JudgeAwake(actor, World, World);
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "judge/sight1.wav", 1, AttnNorm);
        return true;
    }
}
