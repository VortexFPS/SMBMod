#nullable disable warnings
// Converted from common/monsters/monster/ice_golem.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class IceGolemScript
{
    internal const int AnimIcegolemWait = 0;
    internal const int AnimIcegolemTranB = 22;
    internal const int AnimIcegolemBirth = 35;
    internal const int AnimIcegolemWalk = 51;
    internal const int AnimIcegolemRun = 85;
    internal const int AnimIcegolemPunch = 109;
    internal const int AnimIcegolemPound = 133;
    internal const int AnimIcegolemDeath = 157;
    internal const int AnimIcegolemMagic = 179;
    internal const int AnimIcegolemStomp = 203;
    internal const int AnimIcegolemKnock = 227;
    internal const int IcegPhase1 = 1;
    internal const int IcegPhase2 = 2;
    internal const int IcegPhase3 = 3;
    internal const int IcegPhase4 = 4;

    internal static void IcegolemIdleSound(Ent self)
    {
        if (Random() < 0.2f)
        {
            if (self.Enemy)
            {
                if (Random() < 0.5f)
                    PlaySound(self, ChVoice, "golem/idle1a.wav", 1, AttnNorm);
                else
                    PlaySound(self, ChVoice, "golem/idle1b.wav", 1, AttnNorm);
            }
            else
            {
                if (Random() < 0.5f)
                    PlaySound(self, ChVoice, "golem/idle2a.wav", 1, AttnNorm);
                else
                    PlaySound(self, ChVoice, "golem/idle2b.wav", 1, AttnNorm);
            }
        }
    }

    internal static void IcegWaveSetupHP(Ent self)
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

    internal static bool IcegWaveCheck(Ent self)
    {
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
                self.Attachment2 = Find(World, static e => e.Targetname, self.Noise);
                if (self.Attachment2.Classname == "monster_icegolem_wavetrig")
                {
                    if (self.Attachment2.Target != "")
                    {
                        foreach (Ent it in EntitiesWhere(static e => e.Targetname, self.Attachment2.Target))
                        {
                            if (it.Use is not null)
                                it.Use?.Invoke(it, self, self);
                        }
                    }
                    IcegWaveboundary(self);
                }
            }
            self.Bosswave += 1;
            IcegWaveSetupHP(self);
            return true;
        }
        return false;
    }

    internal static bool Visxray(Ent self, Ent targ, Vector3 sOffset, Vector3 tOffset, bool nomonsters)
    {
        Vector3 spot1 = (self.Absmin + self.Absmax) * 0.5f;
        spot1 += sOffset;
        Vector3 spot2 = (targ.Absmin + targ.Absmax) * 0.5f;
        spot2 += tOffset;
        TraceLine(spot1, spot2, (nomonsters ? 1 : 0), self);
        if (trace_inopen && trace_inwater)
            return false;
        if (nomonsters)
            return (trace_fraction == 1);
        else
            return (trace_ent == targ);
    }

    internal static void IcegCheckCombo(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.Enemy.Health < 1)
            return;
        if (Skill < 2)
            return;
        if (Visxray(self, self.Enemy, V(10, 0, 112), self.Enemy.ViewOfs, true))
        {
            self.AttackFinished = Time + (2 * 0.5f) + Random();
            SetThink(self, IcegMagic7);
        }
    }

    internal static bool IcegCheckAttack(Ent self)
    {
        Vector3 targOrg = (self.Enemy.Absmin + self.Enemy.Absmax) * 0.5f;
        if (VLen(targOrg - self.Origin) <= 128)
        {
            self.AttackFinished = Time + 1;
            self.AttackState = AsMelee;
            return true;
        }
        if (Time < self.AttackFinished)
            return false;
        if (VLen(targOrg - self.Origin) <= 400 && Random() < 0.5f)
        {
            self.AttackFinished = Time + (2 * 0.5f) + Random() + Random();
            IcegStomp1(self);
            return true;
        }
        Ent targ = self.Enemy;
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targOrg + targ.ViewOfs;
        if (VLen(spot1 - spot2) > 600)
            return false;
        TraceLine(spot1, spot2, 0, self);
        if (trace_inopen && trace_inwater)
            return false;
        bool drivingCheck = true;
        if (trace_ent != targ && drivingCheck)
            return false;
        self.AttackFinished = Time + (2 * 0.6f) + Random() + Random();
        self.AttackState = AsMissile;
        return true;
    }

    internal static void IcegIdleframe(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.Walkframe == 0)
            IcegolemIdleSound(self);
        self.Walkframe = self.Walkframe + 1;
        if (self.Walkframe > 20)
            self.Walkframe = 0;
        self.Frame = AnimIcegolemWait + self.Walkframe;
        SetThink(self, IcegIdleframe);
        self.Nextthink = Time + 0.1f;
        FindTarget(self);
    }

    internal static void IcegStand1(Ent self) { self.Walkframe = 0; IcegIdleframe(self); }

    internal static void IcegWalkframe(Ent self)
    {
        if (self.Health < 1)
            return;
        float walkspeed = 5;
        if (self.Walkframe == 0 || self.Walkframe == 16)
        {
            walkspeed = 0;
            MonsterFootstep(self, false);
        }
        else if (self.Walkframe == 1 || self.Walkframe == 17)
            walkspeed = 4;
        else if (self.Walkframe == 7 || self.Walkframe == 24)
            IcegolemIdleSound(self);
        self.Walkframe = self.Walkframe + 1;
        if (self.Walkframe > 33)
            self.Walkframe = 0;
        self.Frame = AnimIcegolemWalk + self.Walkframe;
        SetThink(self, IcegWalkframe);
        self.Nextthink = Time + 0.05f;
        FindTarget(self);
        if (walkspeed > 0)
            TMovetogoal(self, walkspeed);
    }

    internal static void IcegWalk1(Ent self) { self.Walkframe = 0; IcegWalkframe(self); }

    internal static void IcegRunframe(Ent self)
    {
        if (self.Style != IcegPhase2)
            return;
        if (self.Health < 1)
            return;
        if (IcegWaveCheck(self))
        {
            IcegWaveboundary(self);
            return;
        }
        float runspeed = 8;
        if (self.Walkframe == 0 || self.Walkframe == 12)
        {
            runspeed = 0;
            MonsterFootstep(self, false);
        }
        else if (self.Walkframe == 1 || self.Walkframe == 13)
            runspeed = 6;
        else if (self.Walkframe == 6 || self.Walkframe == 17)
            IcegolemIdleSound(self);
        self.Walkframe += 1;
        if (self.Walkframe > 23)
            self.Walkframe = 0;
        self.Frame = AnimIcegolemRun + self.Walkframe;
        SetThink(self, IcegRunframe);
        self.Nextthink = Time + 0.05f;
        AiRun(self, runspeed);
    }

    internal static void IcegRun1(Ent self) { self.Walkframe = 0; IcegRunframe(self); }
    internal static void IcegMcharge(Ent self, float dist) { AiCharge(self, dist); self.Nextthink = Time + 0.05f; }
    internal static void IcegKnock24(Ent self) { SetAnimofs(self, AnimIcegolemKnock, 24, IcegRun1); IcegMcharge(self, 5); IcegCheckCombo(self); }
    internal static void IcegKnock23(Ent self) { SetAnimofs(self, AnimIcegolemKnock, 23, IcegKnock24); IcegMcharge(self, 5); }
    internal static void IcegKnock22(Ent self) { SetAnimofs(self, AnimIcegolemKnock, 22, IcegKnock23); IcegMcharge(self, 5); }
    internal static void IcegKnock21(Ent self) { SetAnimofs(self, AnimIcegolemKnock, 21, IcegKnock22); IcegMcharge(self, 5); }
    internal static void IcegKnock20(Ent self) { SetAnimofs(self, AnimIcegolemKnock, 20, IcegKnock21); IcegMcharge(self, 4); }
    internal static void IcegKnock19(Ent self) { SetAnimofs(self, AnimIcegolemKnock, 19, IcegKnock20); IcegMcharge(self, 3); }
    internal static void IcegKnock18(Ent self) { SetAnimofs(self, AnimIcegolemKnock, 18, IcegKnock19); IcegMcharge(self, 2); }
    internal static void IcegKnock17(Ent self) { SetAnimofs(self, AnimIcegolemKnock, 17, IcegKnock18); IcegMcharge(self, 1); }

    internal static void IcegKnock16(Ent self)
    {
        SetAnimofs(self, AnimIcegolemKnock, 16, IcegKnock17);
        IcegMcharge(self, 1);
        if (AiMeleesmash(self, DeathType.IceGolem, 100, 30))
        {
            PlaySound(self, ChWeaponSingle, "golem/melee_punch.wav", 1, AttnNorm);
            Vector3 dir = self.Enemy.Origin - self.Origin;
            dir.Z = 0;
            dir = Normalize(dir);
            self.Enemy.Velocity = self.Enemy.Velocity + dir * 400;
            self.Enemy.Velocity = self.Enemy.Velocity with { Z = self.Enemy.Velocity.Z + 250 };
            UnsetOnGround(self.Enemy);
        }
    }

    internal static void IcegKnock15(Ent self) { SetAnimofs(self, AnimIcegolemKnock, 15, IcegKnock16); IcegMcharge(self, 2); }
    internal static void IcegKnock14(Ent self) { SetAnimofs(self, AnimIcegolemKnock, 14, IcegKnock15); IcegMcharge(self, 3); }
    internal static void IcegKnock13(Ent self) { SetAnimofs(self, AnimIcegolemKnock, 13, IcegKnock14); IcegMcharge(self, 4); }

    internal static void IcegKnock12(Ent self)
    {
        SetAnimofs(self, AnimIcegolemKnock, 12, IcegKnock13);
        IcegMcharge(self, 5);
        PlaySound(self, ChVoice, "golem/melee_swipe.wav", 1, AttnIdle);
    }

    internal static void IcegKnock11(Ent self)
    {
        SetAnimofs(self, AnimIcegolemKnock, 11, IcegKnock12);
        IcegMcharge(self, 5);
        MonsterFootstep(self, false);
    }

    internal static void IcegKnock10(Ent self) { SetAnimofs(self, AnimIcegolemKnock, 10, IcegKnock11); IcegMcharge(self, 6); }
    internal static void IcegKnock9(Ent self) { SetAnimofs(self, AnimIcegolemKnock, 9, IcegKnock10); IcegMcharge(self, 7); }
    internal static void IcegKnock8(Ent self) { SetAnimofs(self, AnimIcegolemKnock, 8, IcegKnock9); IcegMcharge(self, 8); }
    internal static void IcegKnock7(Ent self) { SetAnimofs(self, AnimIcegolemKnock, 6, IcegKnock8); IcegMcharge(self, 9); }
    internal static void IcegKnock6(Ent self) { SetAnimofs(self, AnimIcegolemKnock, 7, IcegKnock7); IcegMcharge(self, 10); }
    internal static void IcegKnock5(Ent self) { SetAnimofs(self, AnimIcegolemKnock, 5, IcegKnock6); IcegMcharge(self, 9); }
    internal static void IcegKnock4(Ent self) { SetAnimofs(self, AnimIcegolemKnock, 4, IcegKnock5); IcegMcharge(self, 8); }
    internal static void IcegKnock3(Ent self) { SetAnimofs(self, AnimIcegolemKnock, 3, IcegKnock4); IcegMcharge(self, 7); }
    internal static void IcegKnock2(Ent self) { SetAnimofs(self, AnimIcegolemKnock, 2, IcegKnock3); IcegMcharge(self, 6); }
    internal static void IcegKnock1(Ent self) { SetAnimofs(self, AnimIcegolemKnock, 1, IcegKnock2); IcegMcharge(self, 5); }

    internal static void IcegShardanimate(Ent self)
    {
        self.Frame = self.Frame + 1;
        self.Lip = 1 - (self.Frame / 11);
        self.Lip = self.Lip * 0.5f;
        self.Alpha = self.Lip;
        if (self.Frame > 10)
        {
            Delete(self);
            return;
        }
        self.Nextthink = Time + 0.1f;
    }

    internal static void IcegShardtrail(Ent self)
    {
        if (Time >= self.Wait)
        {
            Delete(self);
            return;
        }
        Ent oring = SpawnEntity();
        oring.Classname = "icegolem_ringblast";
        oring.Owner = self;
        oring.Solid = SolidNot;
        SetMovetype(oring, MovetypeNone);
        SetModel(oring, "progs/proj_ringblast.mdl");
        SetSize(oring, Vector3.Zero, Vector3.Zero);
        SetOrigin(oring, self.Origin);
        oring.Alpha = 0.5f;
        oring.Skin = 3;
        self.Pos2 = Normalize(self.Velocity);
        oring.Angles = VecToAngles(self.Pos2);
        SetThink(oring, IcegShardanimate);
        oring.Nextthink = Time + 0.1f;
        if (self.PainFinished == 0)
        {
            self.PainFinished = 1;
            self.Traileffectnum = ParticleEffect("TR_NEXUIZPLASMA");
            self.Effects = 0;
        }
        SetThink(self, IcegShardtrail);
        self.Nextthink = Time + 0.05f + Random() * 0.05f;
    }

    internal static void IceGolemMissileTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (toucher.Takedamage != 0)
            TDamage(toucher, self, self, 20, self.Projectiledeathtype);
        if (toucher.Monsterdef is not null && (toucher.Monsterdef.Spawnflags & MonsterBit.Undead) != 0)
            TDamage(toucher, self, self, 110, self.Projectiledeathtype);
        TRadiusDamage(self, self.Owner, 20, self.Projectiledeathtype, toucher);
        SpawnExplosion(ExplodeIceBig, self.Origin, self.Noise);
        Delete(self);
    }

    internal static Ent IcegLaunchMissile(Ent self, Vector3 org, Vector3 dir, Vector3 avel, float pspeed)
    {
        Ent newmis = LaunchSpike(self, org, dir);
        newmis.Classname = "ice_shard";
        SetTouch(newmis, IceGolemMissileTouch);
        newmis.Projectiledeathtype = DeathType.IceGolem;
        newmis.Poisonous = self.Poisonous;
        newmis.Noise = "golem/iceshard_impact.wav";
        SetModel(newmis, "progs/proj_golemshard.mdl");
        SetThink(newmis, IcegShardtrail);
        newmis.Nextthink = Time + 0.1f;
        newmis.Wait = Time + 5;
        return newmis;
    }

    internal static void IcegIcestorm(Ent self, Ent targ)
    {
        if (!targ)
            return;
        if (self.Health < 1)
            return;
        float r = Random();
        if (r < 0.3f)
            PlaySound(self, ChWeaponSingle, "golem/iceshard1.wav", 1, AttnIdle);
        else if (r < 0.6f)
            PlaySound(self, ChWeaponSingle, "golem/iceshard2.wav", 1, AttnIdle);
        else
            PlaySound(self, ChWeaponSingle, "golem/iceshard3.wav", 1, AttnIdle);
        AiFace(self);
        MakeVectors(self.Angles);
        Vector3 targOrg = (self.Enemy.Absmin + self.Enemy.Absmax) * 0.5f;
        Vector3 org = self.Origin + AttackVector(V(20, 0, 64));
        float zpart = 20 + Rint(Random() * 20);
        ParticleExplode(org, zpart, 1 + Random(), ParticleBurstBlue, ParticleBurstUpward);
        Vector3 yrand = (Crandom() * 10) * v_right;
        Vector3 zrand = (Crandom() * 10) * v_up;
        org = self.Origin + AttackVector(V(10, 0, 112)) + yrand + zrand;
        Vector3 dir = (targOrg - org) + (v_right * (Crandom() * 50));
        dir = Normalize(dir);
        IcegLaunchMissile(self, org, dir, Vector3.Zero, 700);
    }

    internal static void IcegMagtime(Ent self) { self.Nextthink = Time + 0.05f; }
    internal static void IcegMagic24(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 24, IcegRun1); IcegMagtime(self); }
    internal static void IcegMagic23(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 23, IcegMagic24); IcegMagtime(self); }
    internal static void IcegMagic22(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 22, IcegMagic23); IcegMagtime(self); }

    internal static void IcegMagic21(Ent self)
    {
        SetAnimofs(self, AnimIcegolemMagic, 21, IcegMagic22);
        IcegMagtime(self);
        AiFace(self);
        if (Skill >= 2)
            IcegIcestorm(self, self.Enemy);
    }

    internal static void IcegMagic20(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 20, IcegMagic21); IcegMagtime(self); AiFace(self); }

    internal static void IcegMagic19(Ent self)
    {
        SetAnimofs(self, AnimIcegolemMagic, 19, IcegMagic20);
        IcegMagtime(self);
        AiFace(self);
        if (Skill >= 1)
            IcegIcestorm(self, self.Enemy);
    }

    internal static void IcegMagic18(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 18, IcegMagic19); IcegMagtime(self); AiFace(self); }

    internal static void IcegMagic17(Ent self)
    {
        SetAnimofs(self, AnimIcegolemMagic, 17, IcegMagic18);
        IcegMagtime(self);
        IcegIcestorm(self, self.Enemy);
    }

    internal static void IcegMagic16(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 16, IcegMagic17); IcegMagtime(self); AiFace(self); }

    internal static void IcegMagic15(Ent self)
    {
        SetAnimofs(self, AnimIcegolemMagic, 15, IcegMagic16);
        IcegMagtime(self);
        IcegIcestorm(self, self.Enemy);
    }

    internal static void IcegMagic14(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 14, IcegMagic15); IcegMagtime(self); AiFace(self); }

    internal static void IcegMagic13(Ent self)
    {
        SetAnimofs(self, AnimIcegolemMagic, 13, IcegMagic14);
        IcegMagtime(self);
        IcegIcestorm(self, self.Enemy);
    }

    internal static void IcegMagic12(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 12, IcegMagic13); IcegMagtime(self); AiFace(self); }
    internal static void IcegMagic11(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 11, IcegMagic12); IcegMagtime(self); AiFace(self); }
    internal static void IcegMagic10(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 10, IcegMagic11); IcegMagtime(self); AiFace(self); }
    internal static void IcegMagic9(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 9, IcegMagic10); IcegMagtime(self); AiFace(self); }
    internal static void IcegMagic8(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 8, IcegMagic9); IcegMagtime(self); }
    internal static void IcegMagic7(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 7, IcegMagic8); IcegMagtime(self); AiFace(self); }
    internal static void IcegMagic6(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 6, IcegMagic7); IcegMagtime(self); AiFace(self); }
    internal static void IcegMagic5(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 5, IcegMagic6); IcegMagtime(self); AiFace(self); }
    internal static void IcegMagic4(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 4, IcegMagic5); IcegMagtime(self); }
    internal static void IcegMagic3(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 3, IcegMagic4); IcegMagtime(self); AiFace(self); }
    internal static void IcegMagic2(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 2, IcegMagic3); IcegMagtime(self); }

    internal static void IcegMagic1(Ent self)
    {
        SetAnimofs(self, AnimIcegolemMagic, 1, IcegMagic2);
        IcegMagtime(self);
        AiFace(self);
        self.PainFinished = Time + 1.5f;
        PlaySound(self, ChWeaponSingle, "golem/icestorm.wav", 1, AttnNorm);
    }

    internal static void FuncbreakableUsethink(Ent self) { UseNow(self); }

    internal static void IcegCeilingrubble(Ent self)
    {
        if (!self.Enemy)
            return;
        if (self.Health < 1)
            return;
        TraceLine(self.Enemy.Origin, self.Enemy.Origin + V(0, 0, 1024), 1, self.Enemy);
        if (VLen(self.Enemy.Origin - trace_endpos) < 64)
            return;
        self.Attachment = SpawnEntity();
        self.Attachment.Classname = "ceiling_rubble";
        self.Attachment.Origin = trace_endpos - self.Dest2;
        self.Attachment.Owner = self;
        self.Attachment.Style = BtypeRock;
        self.Attachment.Brkimpsound = BtypeRock;
        self.Attachment.Brkobjects = BtypeRock;
        self.Attachment.Brkvelbase = self.Brkvelbase;
        self.Attachment.Brkveladd = self.Brkveladd;
        self.Attachment.Brkavel = 200;
        self.Attachment.Brkfade = self.Brkfade;
        self.Attachment.Noise = "break/rock_impact.wav";
        self.Attachment.Noise1 = "break/rock_i1.wav";
        self.Attachment.Noise2 = "break/rock_i2.wav";
        self.Attachment.Brkimpqty = 2;
        self.Attachment.Brkobj1 = self.Brkobj1;
        self.Attachment.Brkobj2 = self.Brkobj2;
        self.Attachment.Brkobjqty = 2;
        self.Attachment.Pos1 = self.Dest1;
        self.Attachment.Cnt = 5 + Random() * 5;
        self.Attachment.Count = 5 + Random() * 5;
        self.Attachment.Movedir = V(0, -2, 0);
        self.Attachment.Angles = Vector3.Zero;
        if (self.Dmg > 0)
            self.Attachment.Spawnflags |= BreakDamage;
        else
            self.Attachment.Spawnflags = BreakMovedir;
        if (self.Dmg > 0)
            self.Attachment.Dmg = self.Dmg;
        else
            self.Attachment.Dmg = 2;
        self.Attachment.Solid = SolidNot;
        SetMovetype(self.Attachment, MovetypeNone);
        self.Attachment.Brkvol = self.Brkvol;
        SetThink(self.Attachment, FuncbreakableUsethink);
        self.Attachment.Nextthink = Time + 0.05f;
    }

    internal static void IcegFootstomp(Ent self) { self.Nextthink = Time + 0.05f; }

    internal static void IcegStomp24(Ent self)
    {
        SetAnimofs(self, AnimIcegolemStomp, 24, IcegRun1);
        IcegFootstomp(self);
        MonsterFootstep(self, false);
        IcegCheckCombo(self);
    }

    internal static void IcegStomp23(Ent self) { SetAnimofs(self, AnimIcegolemStomp, 23, IcegStomp24); IcegFootstomp(self); }
    internal static void IcegStomp22(Ent self) { SetAnimofs(self, AnimIcegolemStomp, 22, IcegStomp23); IcegFootstomp(self); }
    internal static void IcegStomp21(Ent self) { SetAnimofs(self, AnimIcegolemStomp, 21, IcegStomp22); IcegFootstomp(self); }
    internal static void IcegStomp20(Ent self) { SetAnimofs(self, AnimIcegolemStomp, 20, IcegStomp21); IcegFootstomp(self); }
    internal static void IcegStomp19(Ent self) { SetAnimofs(self, AnimIcegolemStomp, 19, IcegStomp20); IcegFootstomp(self); }
    internal static void IcegStomp18(Ent self) { SetAnimofs(self, AnimIcegolemStomp, 18, IcegStomp19); IcegFootstomp(self); }
    internal static void IcegStomp17(Ent self) { SetAnimofs(self, AnimIcegolemStomp, 17, IcegStomp18); IcegFootstomp(self); }
    internal static void IcegStomp16(Ent self) { SetAnimofs(self, AnimIcegolemStomp, 16, IcegStomp17); IcegFootstomp(self); IcegolemIdleSound(self); }
    internal static void IcegStomp15(Ent self) { SetAnimofs(self, AnimIcegolemStomp, 15, IcegStomp16); IcegFootstomp(self); }
    internal static void IcegStomp14(Ent self) { SetAnimofs(self, AnimIcegolemStomp, 14, IcegStomp15); IcegFootstomp(self); }

    internal static void IcegStomp13(Ent self)
    {
        SetAnimofs(self, AnimIcegolemStomp, 13, IcegStomp14);
        IcegFootstomp(self);
        AiShockwave(self, V(12, 8, -22), 30, 640, 300, 600, DeathType.IceGolem, "golem/groundslam.wav");
        IcegCeilingrubble(self);
    }

    internal static void IcegStomp12(Ent self) { SetAnimofs(self, AnimIcegolemStomp, 12, IcegStomp13); IcegFootstomp(self); }
    internal static void IcegStomp11(Ent self) { SetAnimofs(self, AnimIcegolemStomp, 11, IcegStomp12); IcegFootstomp(self); }
    internal static void IcegStomp10(Ent self) { SetAnimofs(self, AnimIcegolemStomp, 10, IcegStomp11); IcegFootstomp(self); }
    internal static void IcegStomp9(Ent self) { SetAnimofs(self, AnimIcegolemStomp, 9, IcegStomp10); IcegFootstomp(self); }
    internal static void IcegStomp8(Ent self) { SetAnimofs(self, AnimIcegolemStomp, 8, IcegStomp9); IcegFootstomp(self); }
    internal static void IcegStomp7(Ent self) { SetAnimofs(self, AnimIcegolemStomp, 7, IcegStomp8); IcegFootstomp(self); }
    internal static void IcegStomp6(Ent self) { SetAnimofs(self, AnimIcegolemStomp, 6, IcegStomp7); IcegFootstomp(self); }
    internal static void IcegStomp5(Ent self) { SetAnimofs(self, AnimIcegolemStomp, 5, IcegStomp6); IcegFootstomp(self); IcegolemIdleSound(self); }
    internal static void IcegStomp4(Ent self) { SetAnimofs(self, AnimIcegolemStomp, 4, IcegStomp5); IcegFootstomp(self); }
    internal static void IcegStomp3(Ent self) { SetAnimofs(self, AnimIcegolemStomp, 3, IcegStomp4); IcegFootstomp(self); }

    internal static void IcegStomp2(Ent self)
    {
        SetAnimofs(self, AnimIcegolemStomp, 2, IcegStomp3);
        IcegFootstomp(self);
        PlaySound(self, ChVoice, "golem/sight.wav", 1, AttnIdle);
    }

    internal static void IcegStomp1(Ent self) { SetAnimofs(self, AnimIcegolemStomp, 1, IcegStomp2); IcegFootstomp(self); self.PainFinished = Time + 1; }

    internal static void IcegAiturn(Ent self)
    {
        if (self.Enemy)
        {
            Vector3 org = (self.Enemy.Absmin + self.Enemy.Absmax) * 0.5f;
            self.IdealYaw = VecToYaw(org - self.Origin);
            Changeyaw(self);
            if ((self.IdealYaw - 10) > self.Angles.Y)
                self.AttackElev = true;
            else if ((self.IdealYaw + 10) < self.Angles.Y)
                self.AttackElev = true;
            else
                self.AttackElev = false;
        }
    }

    internal static void IcegWaveface(Ent self) { self.Nextthink = Time + 0.05f; IcegAiturn(self); }

    internal static void IcegWaveb24(Ent self)
    {
        SetAnimofs(self, AnimIcegolemMagic, 24, IcegRun1);
        self.Style = IcegPhase2;
        ResistChangeType(self, false);
        IcegWaveface(self);
        self.AttackFinished = Time + 2;
        self.PainFinished = self.AttackFinished;
    }

    internal static void IcegWaveb23(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 23, IcegWaveb24); IcegWaveface(self); }
    internal static void IcegWaveb22(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 22, IcegWaveb23); IcegWaveface(self); }
    internal static void IcegWaveb21(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 21, IcegWaveb22); IcegWaveface(self); }

    internal static void IcegWaveb20(Ent self)
    {
        SetAnimofs(self, AnimIcegolemMagic, 20, IcegWaveb21);
        IcegWaveface(self);
        if (self.Enemy)
        {
            IcegIcestorm(self, self.Enemy);
            if (self.Enemy.Use is not null && self.Enemy.Classname == "monster_icegolem_wavetrig")
                self.Enemy.Use?.Invoke(self.Enemy, self, self);
        }
    }

    internal static void IcegWaveb19(Ent self)
    {
        SetAnimofs(self, AnimIcegolemMagic, 19, IcegWaveb20);
        IcegWaveface(self);
        IcegIcestorm(self, self.Enemy);
    }

    internal static void IcegWaveb18(Ent self)
    {
        SetAnimofs(self, AnimIcegolemMagic, 18, IcegWaveb19);
        IcegWaveface(self);
        IcegIcestorm(self, self.Enemy);
    }

    internal static void IcegWaveb17(Ent self)
    {
        SetAnimofs(self, AnimIcegolemMagic, 17, IcegWaveb18);
        IcegWaveface(self);
        IcegIcestorm(self, self.Enemy);
    }

    internal static void IcegWaveb16(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 16, IcegWaveb17); IcegWaveface(self); }
    internal static void IcegWaveb15(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 15, IcegWaveb16); IcegWaveface(self); }
    internal static void IcegWaveb14(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 14, IcegWaveb15); IcegWaveface(self); }

    internal static void IcegWaveb13(Ent self)
    {
        SetAnimofs(self, AnimIcegolemMagic, 13, IcegWaveb14);
        IcegWaveface(self);
        if (self.Enemy)
        {
            IcegIcestorm(self, self.Enemy);
            if (self.Enemy.Classname == "monster_icegolem_wavetrig")
            {
                if (self.Enemy.Use is not null)
                    self.Enemy.Use?.Invoke(self.Enemy, self, self);
                self.Enemy = Find(World, static e => e.Targetname, self.Attachment2.Noise2);
            }
        }
    }

    internal static void IcegWaveb12(Ent self)
    {
        SetAnimofs(self, AnimIcegolemMagic, 12, IcegWaveb13);
        IcegWaveface(self);
        IcegIcestorm(self, self.Enemy);
    }

    internal static void IcegWaveb11(Ent self)
    {
        SetAnimofs(self, AnimIcegolemMagic, 11, IcegWaveb12);
        IcegWaveface(self);
        IcegIcestorm(self, self.Enemy);
    }

    internal static void IcegWaveb10(Ent self)
    {
        SetAnimofs(self, AnimIcegolemMagic, 10, IcegWaveb11);
        IcegWaveface(self);
        IcegIcestorm(self, self.Enemy);
    }

    internal static void IcegWaveb9(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 9, IcegWaveb10); IcegWaveface(self); }
    internal static void IcegWaveb8(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 8, IcegWaveb9); IcegWaveface(self); }
    internal static void IcegWaveb7(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 7, IcegWaveb8); IcegWaveface(self); }
    internal static void IcegWaveb6(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 6, IcegWaveb7); IcegWaveface(self); }
    internal static void IcegWaveb5(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 5, IcegWaveb6); IcegWaveface(self); }
    internal static void IcegWaveb4(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 4, IcegWaveb5); IcegWaveface(self); }
    internal static void IcegWaveb3(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 3, IcegWaveb4); IcegWaveface(self); }
    internal static void IcegWaveb2(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 2, IcegWaveb3); IcegWaveface(self); }
    internal static void IcegWaveb1(Ent self) { SetAnimofs(self, AnimIcegolemMagic, 1, IcegWaveb2); IcegWaveface(self); }

    internal static void IcegTurnframe(Ent self)
    {
        if (self.Health < 1)
            return;
        if (self.Walkframe == 0 || self.Walkframe == 16)
            MonsterFootstep(self, false);
        self.Walkframe = self.Walkframe + 1;
        if (self.Walkframe > 33)
            self.Walkframe = 0;
        self.Frame = AnimIcegolemWalk + self.Walkframe;
        self.Nextthink = Time + 0.05f;
        IcegAiturn(self);
        if (!self.AttackElev)
            SetThink(self, IcegWaveb1);
        else
            SetThink(self, IcegTurnframe);
    }

    internal static void IcegWaveboundary(Ent self)
    {
        Ent targ = Find(World, static e => e.Targetname, self.Attachment2.Noise1);
        if (!targ)
            targ = Find(World, static e => e.Targetname, self.Attachment2.Noise2);
        if (!targ)
            targ = self.Enemy;
        self.Enemy = targ;
        if (!self.Enemy)
        {
            SetThink(self, IcegRun1);
            self.Nextthink = Time + 0.05f;
        }
        else
        {
            self.Style = IcegPhase3;
            ResistChangeType(self, true);
            PlaySound(self, ChWeaponSingle, "golem/icestorm.wav", 1, AttnNorm);
            self.Walkframe = 0;
            IcegTurnframe(self);
        }
    }

    internal static void IcegPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (IcegWaveCheck(self))
        {
            IcegWaveboundary(self);
            return;
        }
        if (Time < self.PainFinished)
            return;
        self.PainFinished = Time;
        if (Random() < 0.5f)
            PlaySound(self, ChVoice, "golem/pain1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "golem/pain2.wav", 1, AttnNorm);
    }

    internal static void IcegFadeout(Ent self)
    {
        self.Origin = self.Origin with { Z = self.Origin.Z - 0.2f };
        self.Alpha = 1 - ((Time - self.Ltime) / 1);
        if (Random() < 0.1f)
            SpawnProjectileSmoke(self.Origin, 200, 100, 100);
        if (self.Alpha <= 0)
        {
            Delete(self);
            return;
        }
        self.Nextthink = Time + 0.01f;
    }

    internal static void IcegStartfade(Ent self)
    {
        if (self.Message2 != "")
        {
            foreach (Ent it in EntitiesWhere(static e => e.Targetname, self.Message2))
            {
                if (it.Use is not null)
                    it.Use?.Invoke(it, World, self);
            }
        }
        self.Frame = AnimIcegolemDeath + 21;
        self.Alpha = 0.99f;
        self.Ltime = Time + 2;
        SetThink(self, IcegFadeout);
        IcegFadeout(self);
    }

    internal static void IcegBrk(Ent self, float fdist)
    {
        if (fdist > 0)
            AiForward(self, fdist);
        if (Random() < 0.2f)
            SpawnProjectileSmoke(self.Origin, 200, 50, 150);
        if (Random() < 0.4f)
            SpawnProjectileSmoke(self.Origin, 300, 50, 150);
        if (Random() < 0.6f)
            SpawnProjectileSmoke(self.Origin, 200, 50, 250);
        if (Random() < 0.3f)
        {
            Ent gib = ThrowGib(self, self, "progs/proj_golemrock1.mdl", 50);
            gib.Frame = Rint(Random() * 9);
        }
    }

    internal static void IcegDeath1(Ent self)
    {
        MonsterAnimate(self, AnimIcegolemDeath, 22, IcegDeath1, IcegStartfade);
        switch (self.Walkframe + 1)
        {
            case 7:
                MonsterFootstep(self, false);
                break;
            case 22:
                self.Nextthink = Time + 4 + Random() * 4;
                self.Velocity = Vector3.Zero;
                SetMovetype(self, MovetypeNone);
                break;
        }
    }

    internal static void IcegDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        self.Effects = 0;
        self.Style = IcegPhase4;
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                SendEffect(QuakeEffectId.SmokeLarge, self.Origin, V(0, 0, 80), 1);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChanBody, "golem/death.wav", 1, AttnNorm);
        self.Solid = SolidNot;
        IcegDeath1(self);
    }

    internal static void IcegBirth(Ent self)
    {
        if (Random() < 0.4f)
            SpawnProjectileSmoke(self.Origin, 200, 100, 100);
        if (Random() < 0.8f)
            SpawnProjectileSmoke(self.Origin, 200, 50, 250);
        if (Random() < 0.1f)
        {
            Ent gib = ThrowGib(self, self, "progs/proj_golemrock1.mdl", 50);
            gib.Frame = Rint(Random() * 9);
        }
        self.Nextthink = Time + 0.05f;
    }

    internal static void IcegWake16(Ent self) { SetAnimofs(self, AnimIcegolemBirth, 16, IcegTranB1); IcegBirth(self); }
    internal static void IcegWake15(Ent self) { SetAnimofs(self, AnimIcegolemBirth, 15, IcegWake16); IcegBirth(self); }
    internal static void IcegWake14(Ent self) { SetAnimofs(self, AnimIcegolemBirth, 14, IcegWake15); IcegBirth(self); }
    internal static void IcegWake13(Ent self) { SetAnimofs(self, AnimIcegolemBirth, 13, IcegWake14); IcegBirth(self); }
    internal static void IcegWake12(Ent self) { SetAnimofs(self, AnimIcegolemBirth, 12, IcegWake13); IcegBirth(self); }
    internal static void IcegWake11(Ent self) { SetAnimofs(self, AnimIcegolemBirth, 11, IcegWake12); IcegBirth(self); IcegolemIdleSound(self); }
    internal static void IcegWake10(Ent self) { SetAnimofs(self, AnimIcegolemBirth, 10, IcegWake11); IcegBirth(self); }
    internal static void IcegWake9(Ent self) { SetAnimofs(self, AnimIcegolemBirth, 9, IcegWake10); IcegBirth(self); }
    internal static void IcegWake8(Ent self) { SetAnimofs(self, AnimIcegolemBirth, 8, IcegWake9); IcegBirth(self); MonsterFootstep(self, false); }
    internal static void IcegWake7(Ent self) { SetAnimofs(self, AnimIcegolemBirth, 7, IcegWake8); IcegBirth(self); AiForward(self, 1); }
    internal static void IcegWake6(Ent self) { SetAnimofs(self, AnimIcegolemBirth, 6, IcegWake7); IcegBirth(self); AiForward(self, 3); }
    internal static void IcegWake5(Ent self) { SetAnimofs(self, AnimIcegolemBirth, 5, IcegWake6); IcegBirth(self); AiForward(self, 3); }
    internal static void IcegWake4(Ent self) { SetAnimofs(self, AnimIcegolemBirth, 4, IcegWake5); IcegBirth(self); AiForward(self, 4); }
    internal static void IcegWake3(Ent self) { SetAnimofs(self, AnimIcegolemBirth, 3, IcegWake4); IcegBirth(self); AiForward(self, 3); }
    internal static void IcegWake2(Ent self) { SetAnimofs(self, AnimIcegolemBirth, 2, IcegWake3); IcegBirth(self); AiForward(self, 2); }

    internal static void IcegWake1(Ent self)
    {
        SetAnimofs(self, AnimIcegolemBirth, 1, IcegWake2);
        self.Use = null;
        self.Style = IcegPhase2;
        self.YawSpeed = 20;
        self.ThStand = IcegStand1;
        self.ThWalk = IcegWalk1;
        self.ThRun = IcegRun1;
        self.ThMelee = IcegKnock1;
        self.ThMissile = IcegMagic1;
        self.ThPain = IcegPain;
        self.ThDie = IcegDie;
        self.PainFinished = Time + 3;
        self.AttackFinished = Time + 2;
        IcegBirth(self);
        PlaySound(self, ChanBody, "golem/wakestatue.wav", 1, AttnNorm);
    }

    internal static void IcegWake(Ent self, Ent actor, Ent trigger)
    {
        if (IsPlayer(actor))
        {
            self.Enemy = actor;
            self.Goalentity = self.Enemy;
        }
        else
            self.Enemy = World;
        IcegWake1(self);
    }

    internal static void IcegTranB13(Ent self)
    {
        SetAnimofs(self, AnimIcegolemTranB, 13, IcegRun1);
        MonsterFootstep(self, false);
        self.Takedamage = DamageYes;
        self.Style = IcegPhase2;
        ResistChangeType(self, false);
        self.Walkframe = 13;
        IcegRunframe(self);
    }

    internal static void IcegTranB12(Ent self) { SetAnimofs(self, AnimIcegolemTranB, 12, IcegTranB13); IcegBirth(self); AiForward(self, 5); }
    internal static void IcegTranB11(Ent self) { SetAnimofs(self, AnimIcegolemTranB, 11, IcegTranB12); IcegBirth(self); AiForward(self, 5); }
    internal static void IcegTranB10(Ent self) { SetAnimofs(self, AnimIcegolemTranB, 10, IcegTranB11); IcegBirth(self); AiForward(self, 5); }
    internal static void IcegTranB9(Ent self) { SetAnimofs(self, AnimIcegolemTranB, 9, IcegTranB10); IcegBirth(self); AiForward(self, 5); }
    internal static void IcegTranB8(Ent self) { SetAnimofs(self, AnimIcegolemTranB, 8, IcegTranB9); IcegBirth(self); AiForward(self, 5); }

    internal static void IcegTranB7(Ent self)
    {
        SetAnimofs(self, AnimIcegolemTranB, 7, IcegTranB8);
        IcegBirth(self);
        AiForward(self, 5);
        IcegolemIdleSound(self);
    }

    internal static void IcegTranB6(Ent self) { SetAnimofs(self, AnimIcegolemTranB, 6, IcegTranB7); IcegBirth(self); AiForward(self, 5); }
    internal static void IcegTranB5(Ent self) { SetAnimofs(self, AnimIcegolemTranB, 5, IcegTranB6); IcegBirth(self); AiForward(self, 5); }
    internal static void IcegTranB4(Ent self) { SetAnimofs(self, AnimIcegolemTranB, 4, IcegTranB5); IcegBirth(self); AiForward(self, 5); }

    internal static void IcegTranB3(Ent self)
    {
        SetAnimofs(self, AnimIcegolemTranB, 3, IcegTranB4);
        IcegBirth(self);
        AiForward(self, 5);
        IcegolemIdleSound(self);
    }

    internal static void IcegTranB2(Ent self) { SetAnimofs(self, AnimIcegolemTranB, 2, IcegTranB3); IcegBirth(self); AiForward(self, 5); }

    internal static void IcegTranB1(Ent self)
    {
        SetAnimofs(self, AnimIcegolemTranB, 1, IcegTranB2);
        PlaySound(self, ChVoice, "golem/sight.wav", 1, AttnNorm);
        IcegBirth(self);
        AiForward(self, 8);
    }

    internal static void IcegSetup(Ent self)
    {
        self.Style = IcegPhase1;
        self.Takedamage = DamageNo;
        self.Skin = 1;
        self.AttackFinished = 999999;
        self.PainFinished = self.AttackFinished;
        self.ResistCells = 0;
        self.ResistShells = self.ResistCells;
        self.ResistRockets = 0.75f;
        self.ResistNails = self.ResistRockets;
        ResistSave(self);
        ResistChangeType(self, true);
        self.Bosswave = 1;
        self.Bosswavetotal = 5;
        self.Bosswaveqty = 500;
        self.MaxHealth = self.Bosswavetotal * self.Bosswaveqty;
        IcegWaveSetupHP(self);
        self.Checkattack = IcegCheckAttack;
        self.ThRun = null;
        self.ThWalk = self.ThRun;
        self.ThStand = self.ThWalk;
        self.ThMissile = null;
        self.ThDie = null;
        self.ThPain = null;
        self.Message2 = self.Target;
        self.Deathtarget = "";
        self.Target2 = self.Deathtarget;
        self.Target = self.Target2;
        self.YawSpeed = 20;
        self.Steptype = FsTypegiant;
        if (self.Targetname.Length != 0)
            self.Use = IcegWake;
        else
            IcegWake1(self);
    }

    internal static void SpawnMonsterIcegolem(Ent self) { MonsterStart(self, true, Monsters.IceGolem); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (actor.Brkobj1 == "")
            actor.Brkobj1 = "maps/ad_brk/rock01.bsp";
        if (actor.Brkobj2 == "")
            actor.Brkobj2 = "maps/ad_brk/rock02.bsp";
        IcegSetup(actor);
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "golem/sight.wav", 1, AttnNorm);
        return true;
    }

    internal static void SpawnMonsterIcegolemWavetrig(Ent self)
    {
        self.Solid = SolidNot;
        SetMovetype(self, MovetypeNone);
        self.Takedamage = DamageNo;
        SetSize(self, Vector3.Zero, Vector3.Zero);
    }
}
