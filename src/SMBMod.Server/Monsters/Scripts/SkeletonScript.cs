#nullable disable warnings
// Converted from common/monsters/monster/skeleton.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class SkeletonScript
{
    internal const int AnimSkeletonShoot = 42;
    internal const int AnimSkeletonStand = 0;
    internal const int AnimSkeletonRun = 1;
    internal const int AnimSkeletonWalk = 1;
    internal const int AnimSkeletonAttack = 0;
    internal const int SkeletonStray = 1 << (1);
    internal const int SkeletonBogged = 1 << (2);

    internal static void SkeletonIdlesound(Ent self)
    {
        if (Time < self.PainFinished)
            return;
        if (Random() < 0.2f && Time >= self.IdleFinished)
        {
            self.IdleFinished = Time + 2 + (Random() * 2);
            if (self.Skin == 1)
            {
                float r = Random();
                if (r < 0.25f)
                    PlaySound(self, ChVoice, "stray/idle1.wav", 1, AttnNorm);
                else if (r < 0.5f)
                    PlaySound(self, ChVoice, "stray/idle2.wav", 1, AttnNorm);
                else if (r < 0.75f)
                    PlaySound(self, ChVoice, "stray/idle3.wav", 1, AttnNorm);
                else
                    PlaySound(self, ChVoice, "stray/idle4.wav", 1, AttnNorm);
            }
            else if (self.Skin == 2)
            {
                float r = Random();
                if (r < 0.25f)
                    PlaySound(self, ChVoice, "bogged/ambient1.wav", 1, AttnNorm);
                else if (r < 0.5f)
                    PlaySound(self, ChVoice, "bogged/ambient2.wav", 1, AttnNorm);
                else if (r < 0.75f)
                    PlaySound(self, ChVoice, "bogged/ambient3.wav", 1, AttnNorm);
                else
                    PlaySound(self, ChVoice, "bogged/ambient4.wav", 1, AttnNorm);
            }
            else
            {
                float r = Random();
                if (r < 0.33f)
                    PlaySound(self, ChVoice, "skeleton/say1.wav", 1, AttnNorm);
                else if (r < 0.66f)
                    PlaySound(self, ChVoice, "skeleton/say2.wav", 1, AttnNorm);
                else
                    PlaySound(self, ChVoice, "skeleton/say3.wav", 1, AttnNorm);
            }
        }
    }

    internal static void SkeletonStand(Ent self)
    {
        self.Walkframe = AnimSkeletonStand;
        SkeletonIdlesound(self);
        SetAnim(self, self.Walkframe, SkeletonStand);
        AiStand(self);
    }

    internal static void SkeletonMoveframe(Ent self, float startframe, float endframe)
    {
        self.Walkframe += 1;
        if (self.Walkframe < startframe || self.Walkframe > endframe)
            self.Walkframe = startframe;
        if (Time >= self.Footstep && IsOnGround(self))
        {
            self.Footstep = Time + 0.6f + Random();
            if (self.Skin == 1)
            {
                float r = Random();
                if (r < 0.25f)
                    PlaySound(self, ChVoice, "stray/step1.wav", 1, AttnNorm);
                else if (r < 0.5f)
                    PlaySound(self, ChVoice, "stray/step2.wav", 1, AttnNorm);
                else if (r < 0.75f)
                    PlaySound(self, ChVoice, "stray/step3.wav", 1, AttnNorm);
                else
                    PlaySound(self, ChVoice, "stray/step4.wav", 1, AttnNorm);
            }
            else if (self.Skin == 2)
            {
                float r = Random();
                if (r < 0.25f)
                    PlaySound(self, ChVoice, "bogged/step1.wav", 1, AttnNorm);
                else if (r < 0.5f)
                    PlaySound(self, ChVoice, "bogged/step2.wav", 1, AttnNorm);
                else if (r < 0.75f)
                    PlaySound(self, ChVoice, "bogged/step3.wav", 1, AttnNorm);
                else
                    PlaySound(self, ChVoice, "bogged/step4.wav", 1, AttnNorm);
            }
            else
            {
                float r = Random();
                if (r < 0.25f)
                    PlaySound(self, ChVoice, "skeleton/step1.wav", 1, AttnNorm);
                else if (r < 0.5f)
                    PlaySound(self, ChVoice, "skeleton/step2.wav", 1, AttnNorm);
                else if (r < 0.75f)
                    PlaySound(self, ChVoice, "skeleton/step3.wav", 1, AttnNorm);
                else
                    PlaySound(self, ChVoice, "skeleton/step4.wav", 1, AttnNorm);
            }
        }
        SkeletonIdlesound(self);
    }

    internal static void SkeletonWalk(Ent self)
    {
        SkeletonMoveframe(self, AnimSkeletonWalk, 22);
        SetAnim(self, self.Walkframe, SkeletonWalk);
        AiWalk(self, 6);
    }

    internal static void SkeletonRun(Ent self)
    {
        SkeletonMoveframe(self, AnimSkeletonRun, 22);
        SetAnim(self, self.Walkframe, SkeletonRun);
        if (Time >= self.AttackFinished && Time >= self.SkeletonMovetime)
        {
            self.SkeletonMovetime = Time + 1 + Random();
            if (Random() < 0.25f)
                self.AttackState = AsDodging;
            else
                self.AttackState = AsSliding;
        }
        AiRun(self, 8);
    }

    internal static void SkeletonArrowStick(Ent self, Ent toucher)
    {
        if (toucher)
        {
            Delete(self);
            return;
        }
        SetTouch(self, null);
        SetMovetype(self, MovetypeNone);
        SubSetFade(self, Time + 3, 1);
    }

    internal static void SkeletonArrowTouch(Ent self, Ent toucher)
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
        if (toucher.Takedamage != 0)
        {
            float damg = (self.Dmg != 0 ? self.Dmg : 20);
            TDamage(toucher, self, self.Owner, damg, self.Projectiledeathtype);
            if (self.Cnt == 1)
            {
                float efftime = 7;
                float curtime = StatusTime(QuakeStatusEffectId.Slowness, toucher);
                if ((Time + efftime) > curtime)
                    StatusApply(QuakeStatusEffectId.Slowness, toucher, Time + efftime, 0);
            }
            else if (self.Cnt == 2)
            {
                float efftime = 7;
                float curtime = StatusTime(QuakeStatusEffectId.Poisoned, toucher);
                if ((Time + efftime) > curtime)
                    StatusApply(QuakeStatusEffectId.Poisoned, toucher, Time + efftime, 0);
            }
        }
        float r = Random();
        if (r < 0.25f)
            PlaySound(self, ChShots, "skeleton/bowhit1.wav", 1, AttnNorm);
        else if (r < 0.5f)
            PlaySound(self, ChShots, "skeleton/bowhit2.wav", 1, AttnNorm);
        else if (r < 0.75f)
            PlaySound(self, ChShots, "skeleton/bowhit3.wav", 1, AttnNorm);
        else
            PlaySound(self, ChShots, "skeleton/bowhit4.wav", 1, AttnNorm);
        SkeletonArrowStick(self, toucher);
    }

    internal static void SkeletonArrowLaunch(Ent self)
    {
        Vector3 offang = VecToAngles(self.Enemy.Origin - self.Origin);
        MakeVectors(offang);
        Vector3 org = self.Origin + self.Mins + self.Size * 0.5f + v_forward * 20;
        Vector3 vec = Normalize(v_forward);
        vec.Z = 0 - vec.Z + (Random() - 0.5f) * 0.1f;
        Ent newmis = LaunchSpike(self, org, vec);
        newmis.Projectiledeathtype = DeathType.Skeleton;
        SetMovetype(newmis, MovetypeToss);
        newmis.Classname = "knight_spike";
        newmis.Scale = 0.6f;
        newmis.Dmg = 20;
        newmis.Cnt = self.Skin;
        SetTouch(newmis, SkeletonArrowTouch);
        SetModel(newmis, "progs/mcarrow.mdl");
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Velocity = vec * 1500 + v_up * 64;
        PlaySound(self, ChWeaponSingle, "skeleton/bow.wav", 1, AttnNorm);
    }

    internal static void SkeletonShoot7(Ent self) { SetAnimofs(self, AnimSkeletonShoot, 7, SkeletonRun); AiFace(self); self.AttackFinished = Time + 2; }
    internal static void SkeletonShoot6(Ent self) { SetAnimofs(self, AnimSkeletonShoot, 6, SkeletonShoot7); AiFace(self); }
    internal static void SkeletonShoot5(Ent self) { SetAnimofs(self, AnimSkeletonShoot, 5, SkeletonShoot6); AiFace(self); }
    internal static void SkeletonShoot4(Ent self) { SetAnimofs(self, AnimSkeletonShoot, 4, SkeletonShoot5); AiFace(self); }
    internal static void SkeletonShoot3(Ent self) { SetAnimofs(self, AnimSkeletonShoot, 3, SkeletonShoot4); AiFace(self); }
    internal static void SkeletonShoot2(Ent self) { SetAnimofs(self, AnimSkeletonShoot, 2, SkeletonShoot3); AiFace(self); }
    internal static void SkeletonShoot1(Ent self) { SetAnimofs(self, AnimSkeletonShoot, 1, SkeletonShoot2); AiFace(self); SkeletonArrowLaunch(self); }
    internal static void SkeletonShoot(Ent self) { SkeletonShoot1(self); }

    internal static void SkeletonMelee(Ent self)
    {
        SetAnim(self, AnimSkeletonAttack, SkeletonRun);
        self.Nextthink = Time + 0.5f;
        AiFace(self);
        AiMelee(self, DeathType.Skeleton, 100, false);
        self.AttackFinished = Time + 0.5f;
    }

    internal static void SkeletonPain6(Ent self)
    {
        SetAnim(self, AnimSkeletonStand, SkeletonRun);
        self.Colormod = self.Charmed ? V(0, 1, 0) : V(1, 1, 1);
    }

    internal static void SkeletonPain5(Ent self) { SetAnim(self, AnimSkeletonStand, SkeletonPain6); }
    internal static void SkeletonPain4(Ent self) { SetAnim(self, AnimSkeletonStand, SkeletonPain5); self.Colormod = V(1, 0.8f, 0.8f); }
    internal static void SkeletonPain3(Ent self) { SetAnim(self, AnimSkeletonStand, SkeletonPain4); }
    internal static void SkeletonPain2(Ent self) { SetAnim(self, AnimSkeletonStand, SkeletonPain3); AiPain(self, 6); self.Colormod = V(1, 0.6f, 0.6f); }
    internal static void SkeletonPain1(Ent self) { SetAnim(self, AnimSkeletonStand, SkeletonPain2); AiPain(self, 6); }

    internal static void SkeletonPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (self.Skin == 1)
        {
            float r = Random();
            if (r < 0.25f)
                PlaySound(self, ChVoice, "stray/hurt1.wav", 1, AttnNorm);
            else if (r < 0.5f)
                PlaySound(self, ChVoice, "stray/hurt2.wav", 1, AttnNorm);
            else if (r < 0.75f)
                PlaySound(self, ChVoice, "stray/hurt3.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "stray/hurt4.wav", 1, AttnNorm);
        }
        else if (self.Skin == 2)
        {
            float r = Random();
            if (r < 0.25f)
                PlaySound(self, ChVoice, "bogged/hurt1.wav", 1, AttnNorm);
            else if (r < 0.5f)
                PlaySound(self, ChVoice, "bogged/hurt2.wav", 1, AttnNorm);
            else if (r < 0.75f)
                PlaySound(self, ChVoice, "bogged/hurt3.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "bogged/hurt4.wav", 1, AttnNorm);
        }
        else
        {
            float r = Random();
            if (r < 0.25f)
                PlaySound(self, ChVoice, "skeleton/hurt1.wav", 1, AttnNorm);
            else if (r < 0.5f)
                PlaySound(self, ChVoice, "skeleton/hurt2.wav", 1, AttnNorm);
            else if (r < 0.75f)
                PlaySound(self, ChVoice, "skeleton/hurt3.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "skeleton/hurt4.wav", 1, AttnNorm);
        }
        self.PainFinished = Time + 1;
        self.Colormod = V(1, 0.9f, 0.9f);
        SetThink(self, SkeletonPain1);
        self.Nextthink = Time;
    }

    internal static void SkeletonDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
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
        if (self.Skin == 1)
        {
            if (Random() < 0.5f)
                PlaySound(self, ChVoice, "stray/death1.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "stray/death2.wav", 1, AttnNorm);
        }
        else if (self.Skin == 2)
            PlaySound(self, ChVoice, "bogged/death.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "skeleton/death.wav", 1, AttnNorm);
        self.Solid = SolidNot;
        McmonsterDie(self, null);
    }

    internal static void SpawnMonsterSkeleton(Ent self) { MonsterStart(self, true, Monsters.Skeleton); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        float r = Random();
        if (r < 0.33f)
            actor.Spawnflags |= SkeletonStray;
        else if (r < 0.66f)
            actor.Spawnflags |= SkeletonBogged;
        actor.YawSpeed = 180;
        actor.Skin = 0;
        if ((actor.Spawnflags & SkeletonStray) != 0)
            actor.Skin = 1;
        else if ((actor.Spawnflags & SkeletonBogged) != 0)
            actor.Skin = 2;
        actor.Health = 100;
        actor.ThStand = SkeletonStand;
        actor.ThWalk = SkeletonWalk;
        actor.ThRun = SkeletonRun;
        actor.ThPain = SkeletonPain;
        actor.ThDie = SkeletonDie;
        actor.ThMelee = SkeletonMelee;
        actor.ThMissile = SkeletonShoot;
        return true;
    }
}
