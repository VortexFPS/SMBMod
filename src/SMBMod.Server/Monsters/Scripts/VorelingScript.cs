#nullable disable warnings
// Converted from common/monsters/monster/voreling.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class VorelingScript
{
    internal const int AnimVorelingIdle = 0;
    internal const int AnimVorelingIdleup = 13;
    internal const int AnimVorelingDrop = 19;
    internal const int AnimVorelingGrow = 24;
    internal const int AnimVorelingWalk = 34;
    internal const int AnimVorelingRun = 39;
    internal const int AnimVorelingJump = 43;
    internal const int AnimVorelingBite = 49;
    internal const int AnimVorelingPain = 56;
    internal const int AnimVorelingDeath = 58;
    internal const int AnimVorelingDeathB = 64;
    internal const int MonVorelingCeiling = 4;

    internal static void VorelingIdleSound(Ent self)
    {
        if (Random() < 0.05f)
            PlaySound(self, ChVoice, "voreling/idle.wav", 1, AttnNorm);
    }

    internal static void VorelingIdle1(Ent self)
    {
        SetThink(self, VorelingIdle1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 13)
            self.Walkframe = 0;
        self.Frame = AnimVorelingIdle + self.Walkframe;
        AiStand(self);
        if (self.Walkframe == 0)
            VorelingIdleSound(self);
    }

    internal static void VorelingWalk5(Ent self) { SetAnimofs(self, AnimVorelingWalk, 5, VorelingWalk1); AiWalk(self, 5); }
    internal static void VorelingWalk4(Ent self) { SetAnimofs(self, AnimVorelingWalk, 4, VorelingWalk5); AiWalk(self, 5); }
    internal static void VorelingWalk3(Ent self) { SetAnimofs(self, AnimVorelingWalk, 3, VorelingWalk4); AiWalk(self, 4); }
    internal static void VorelingWalk2(Ent self) { SetAnimofs(self, AnimVorelingWalk, 2, VorelingWalk3); AiWalk(self, 3); MonsterFootstep(self, false); }
    internal static void VorelingWalk1(Ent self) { SetAnimofs(self, AnimVorelingWalk, 1, VorelingWalk2); VorelingIdleSound(self); AiWalk(self, 4); }
    internal static void VorelingDiethink(Ent self) { Killed(self, World, World, DeathType.Crush); }

    internal static void VorelingJumpTouch(Ent self, Ent toucher)
    {
        if (self.Health <= 0)
        {
            VorelingDiethink(self);
            return;
        }
        AiJumpbreakable(self, toucher, 20);
        if (toucher.Takedamage != 0)
        {
            if (VLen(self.Velocity) > 300)
            {
                float ldmg = 20;
                TDamage(toucher, self, self, ldmg, DeathType.Voreling);
                SetThink(self, VorelingDiethink);
                self.Nextthink = Time + 0.1f;
                return;
            }
        }
        if (!TCheckbottom(self))
        {
            if (IsOnGround(self))
            {
                SetTouch(self, null);
                SetThink(self, VorelingJump1);
                self.Nextthink = Time + 0.1f;
            }
            return;
        }
        SetTouch(self, null);
        SetThink(self, VorelingRun1);
        self.Nextthink = Time + 0.1f;
        MonsterFootstep(self, false);
    }

    internal static void VorelingJump6(Ent self) { SetAnimofs(self, AnimVorelingJump, 6, VorelingRun1); }
    internal static void VorelingJump5(Ent self) { SetAnimofs(self, AnimVorelingJump, 5, VorelingJump6); }
    internal static void VorelingJump4(Ent self) { SetAnimofs(self, AnimVorelingJump, 4, VorelingJump5); }
    internal static void VorelingJump3(Ent self) { SetAnimofs(self, AnimVorelingJump, 3, VorelingJump4); }

    internal static void VorelingJump2(Ent self)
    {
        SetAnimofs(self, AnimVorelingJump, 2, VorelingJump3);
        AiFace(self);
        SetTouch(self, VorelingJumpTouch);
        MakeVectors(self.Angles);
        self.Origin = self.Origin with { Z = self.Origin.Z + 1 };
        self.Velocity = v_forward * 300 + V(0, 0, 200);
        UnsetOnGround(self);
    }

    internal static void VorelingJump1(Ent self) { SetAnimofs(self, AnimVorelingJump, 1, VorelingJump2); VorelingIdleSound(self); }

    internal static void VorelingIdleup1(Ent self)
    {
        SetThink(self, VorelingIdleup1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 6)
            self.Walkframe = 0;
        self.Frame = AnimVorelingIdleup + self.Walkframe;
        AiStand(self);
        if (self.Walkframe == 0)
            VorelingIdleSound(self);
    }

    internal static void VorelingDroptouch(Ent self, Ent toucher)
    {
        if (!TCheckbottom(self))
        {
            if (IsOnGround(self))
            {
                UnsetOnGround(self);
                SetOrigin(self, self.Origin + V(0, 0, 8));
                self.AttackTimer = Time + 1;
                MakeVectors(self.Angles);
                self.Velocity = v_forward * 100 + V(0, 0, 200);
            }
            return;
        }
        self.Solid = SolidSlidebox;
        SetMovetype(self, MovetypeStep);
        self.ViewOfs = Vector3.Zero;
        self.ViewOfs = self.ViewOfs with { Z = self.Maxs.Z * 0.5f };
        SetTouch(self, null);
        HuntTarget(self);
        self.ThStand = VorelingIdle1;
        self.ThWalk = VorelingWalk1;
        self.ThRun = VorelingRun1;
        self.ThMissile = VorelingJump1;
        if (!self.Enemy)
            SetThink(self, self.ThStand);
        else
            SetThink(self, self.ThRun);
        self.Nextthink = Time + 0.1f;
    }

    internal static void VorelingDrop5(Ent self)
    {
        SetAnimofs(self, AnimVorelingDrop, 5, VorelingDrop5);
        if (self.AttackTimer < Time || self.Velocity.Z == 0)
            VorelingDroptouch(self, World);
    }

    internal static void VorelingDrop4(Ent self) { SetAnimofs(self, AnimVorelingDrop, 4, VorelingDrop5); }
    internal static void VorelingDrop3(Ent self) { SetAnimofs(self, AnimVorelingDrop, 3, VorelingDrop4); }
    internal static void VorelingDrop2(Ent self) { SetAnimofs(self, AnimVorelingDrop, 2, VorelingDrop3); }
    internal static void VorelingDrop1(Ent self) { SetAnimofs(self, AnimVorelingDrop, 1, VorelingDrop2); }

    internal static void VorelingWakeup(Ent self)
    {
        if (self.Health < 1)
            return;
        self.ThWalk = null;
        self.ThRun = null;
        self.Spawnflags &= ~MonVorelingCeiling;
        self.Flags &= ~FlFly;
        SetOrigin(self, self.Origin - V(0, 0, 32));
        UnsetOnGround(self);
        SetMovetype(self, MovetypeToss);
        self.Solid = SolidSlidebox;
        self.AttackTimer = Time + 1;
        self.PainFinished = Time + 1.5f;
        self.AttackFinished = Time + (2 + Random());
        MakeVectors(self.Angles);
        self.Velocity = v_forward * 50;
        SetTouch(self, VorelingDroptouch);
        VorelingDrop1(self);
    }

    internal static void VorelingRun8(Ent self) { SetAnimofs(self, AnimVorelingRun, 4, VorelingRun1); AiRun(self, 10); }
    internal static void VorelingRun7(Ent self) { SetAnimofs(self, AnimVorelingRun, 3, VorelingRun8); AiRun(self, 8); }
    internal static void VorelingRun6(Ent self) { SetAnimofs(self, AnimVorelingRun, 2, VorelingRun7); AiRun(self, 6); MonsterFootstep(self, false); }
    internal static void VorelingRun5(Ent self) { SetAnimofs(self, AnimVorelingRun, 1, VorelingRun6); AiRun(self, 8); }
    internal static void VorelingRun4(Ent self) { SetAnimofs(self, AnimVorelingRun, 4, VorelingRun5); AiRun(self, 10); }
    internal static void VorelingRun3(Ent self) { SetAnimofs(self, AnimVorelingRun, 3, VorelingRun4); AiRun(self, 8); }
    internal static void VorelingRun2(Ent self) { SetAnimofs(self, AnimVorelingRun, 2, VorelingRun3); AiRun(self, 6); MonsterFootstep(self, false); }
    internal static void VorelingRun1(Ent self) { SetAnimofs(self, AnimVorelingRun, 1, VorelingRun2); VorelingIdleSound(self); AiFace(self); }
    internal static void VorelingSlide5(Ent self) { SetAnimofs(self, AnimVorelingWalk, 5, VorelingRun1); AiRun(self, 4); }
    internal static void VorelingSlide4(Ent self) { SetAnimofs(self, AnimVorelingWalk, 4, VorelingSlide5); AiRunSlide(self, 4); }
    internal static void VorelingSlide3(Ent self) { SetAnimofs(self, AnimVorelingWalk, 3, VorelingSlide4); AiRunSlide(self, 4); }
    internal static void VorelingSlide2(Ent self) { SetAnimofs(self, AnimVorelingWalk, 2, VorelingSlide3); AiRunSlide(self, 4); }
    internal static void VorelingSlide1(Ent self) { SetAnimofs(self, AnimVorelingWalk, 1, VorelingSlide2); AiRunSlide(self, 4); VorelingIdleSound(self); }
    internal static void VorelingPain2(Ent self) { SetAnimofs(self, AnimVorelingPain, 2, VorelingRun1); }
    internal static void VorelingPain1(Ent self) { SetAnimofs(self, AnimVorelingPain, 1, VorelingPain2); }

    internal static void VorelingPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (Time < self.PainFinished)
            return;
        PlaySound(self, ChVoice, "voreling/pain.wav", 1, AttnNorm);
        self.PainFinished = Time + 1;
        VorelingPain1(self);
    }

    internal static void VorelingDie6(Ent self) { SetAnimofs(self, AnimVorelingDeath, 6, VorelingDie6); self.Health = 0; Delete(self); }
    internal static void VorelingDie5(Ent self) { SetAnimofs(self, AnimVorelingDeath, 5, VorelingDie6); }
    internal static void VorelingDie4(Ent self) { SetAnimofs(self, AnimVorelingDeath, 4, VorelingDie5); }
    internal static void VorelingDie3(Ent self) { SetAnimofs(self, AnimVorelingDeath, 3, VorelingDie4); }
    internal static void VorelingDie2(Ent self) { SetAnimofs(self, AnimVorelingDeath, 2, VorelingDie3); }
    internal static void VorelingDie1(Ent self) { SetAnimofs(self, AnimVorelingDeath, 1, VorelingDie2); self.Solid = SolidNot; }
    internal static void VorelingDieB7(Ent self) { SetAnimofs(self, AnimVorelingDeathB, 7, VorelingDieB7); self.Health = 0; Delete(self); }
    internal static void VorelingDieB6(Ent self) { SetAnimofs(self, AnimVorelingDeathB, 6, VorelingDieB7); }
    internal static void VorelingDieB5(Ent self) { SetAnimofs(self, AnimVorelingDeathB, 5, VorelingDieB6); }
    internal static void VorelingDieB4(Ent self) { SetAnimofs(self, AnimVorelingDeathB, 4, VorelingDieB5); }
    internal static void VorelingDieB3(Ent self) { SetAnimofs(self, AnimVorelingDeathB, 3, VorelingDieB4); }
    internal static void VorelingDieB2(Ent self) { SetAnimofs(self, AnimVorelingDeathB, 2, VorelingDieB3); }
    internal static void VorelingDieB1(Ent self) { SetAnimofs(self, AnimVorelingDeathB, 1, VorelingDieB2); self.Solid = SolidNot; }

    internal static void VorelingDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        SetTouch(self, null);
        PlaySound(self, ChVoice, "voreling/death.wav", 1, AttnNorm);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                self.Colormod = V(1, 1, 1);
                SendEffect(QuakeEffectId.SmokeRing, self.Origin, V(0, 0, 80), 1);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        if (Random() < 0.6f)
            VorelingDie1(self);
        else
            VorelingDieB1(self);
    }

    internal static void SpawnMonsterVoreling(Ent self) { MonsterStart(self, true, Monsters.Voreling); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (actor.Dangle)
            actor.Spawnflags |= MonVorelingCeiling;
        actor.Health = 10;
        actor.ThPain = VorelingPain;
        actor.ThDie = VorelingDie;
        actor.Steptype = FsTypelight;
        if ((actor.Spawnflags & MonVorelingCeiling) != 0)
        {
            actor.ThStand = VorelingIdleup1;
            actor.ThWalk = VorelingIdleup1;
            actor.ThRun = VorelingWakeup;
            actor.ThMissile = VorelingWakeup;
            actor.Flags |= FlFly;
        }
        else
        {
            actor.ThStand = VorelingIdle1;
            actor.ThWalk = VorelingWalk1;
            actor.ThRun = VorelingRun1;
            actor.ThMissile = VorelingJump1;
        }
        return true;
    }
}
