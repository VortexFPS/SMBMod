#nullable disable warnings
// Converted from common/monsters/monster/tortoise.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class TortoiseScript
{
    internal const int AnimTortoiseStand = 0;
    internal const int AnimTortoiseWalk = 20;
    internal const int AnimTortoiseRun = 56;
    internal const int AnimTortoiseLeap = 76;
    internal const int AnimTortoiseLand = 81;
    internal const int MonTortoiseIce = 1 << (1);

    internal static void TortoiseIdlesound(Ent self)
    {
        if (Time < self.PainFinished)
            return;
        if (Random() < 0.2f && Time >= self.IdleFinished)
        {
            self.IdleFinished = Time + 2 + (Random() * 2);
            PlaySound(self, ChVoice, "tortoise/idle.wav", 1, AttnIdle);
        }
    }

    internal static void TortoiseMoveframe(Ent self, float startframe, float endframe)
    {
        self.Walkframe += 1;
        if (self.Walkframe < startframe || self.Walkframe > endframe)
            self.Walkframe = startframe;
        TortoiseIdlesound(self);
    }

    internal static void TortoiseStand(Ent self)
    {
        TortoiseMoveframe(self, AnimTortoiseStand, 19);
        SetAnim(self, self.Walkframe, TortoiseStand);
        AiStand(self);
    }

    internal static void TortoiseWalk(Ent self)
    {
        TortoiseMoveframe(self, AnimTortoiseWalk, 55);
        SetAnim(self, self.Walkframe, TortoiseWalk);
        AiWalk(self, 4);
    }

    internal static void TortoiseRun(Ent self)
    {
        TortoiseMoveframe(self, AnimTortoiseRun, 75);
        SetAnim(self, self.Walkframe, TortoiseRun);
        AiRun(self, 6);
    }

    internal static void TortoiseLand7(Ent self) { SetAnimofs(self, AnimTortoiseLand, 7, TortoiseRun); }
    internal static void TortoiseLand6(Ent self) { SetAnimofs(self, AnimTortoiseLand, 6, TortoiseLand7); }
    internal static void TortoiseLand5(Ent self) { SetAnimofs(self, AnimTortoiseLand, 5, TortoiseLand6); }
    internal static void TortoiseLand4(Ent self) { SetAnimofs(self, AnimTortoiseLand, 4, TortoiseLand5); }
    internal static void TortoiseLand3(Ent self) { SetAnimofs(self, AnimTortoiseLand, 3, TortoiseLand4); }
    internal static void TortoiseLand2(Ent self) { SetAnimofs(self, AnimTortoiseLand, 2, TortoiseLand3); }
    internal static void TortoiseLand1(Ent self) { SetAnimofs(self, AnimTortoiseLand, 1, TortoiseLand2); self.Angles = self.Angles with { X = 0 }; }

    internal static void TortoiseJump5(Ent self)
    {
        SetAnimofs(self, AnimTortoiseLeap, 5, TortoiseJump1);
        if (self.Exptime != 0)
        {
            self.Angles = self.Angles with { X = 0 };
            return;
        }
        if (IsOnGround(self))
        {
            self.Angles = self.Angles with { X = 0 };
            SetTouch(self, null);
            SetThink(self, TortoiseLand1);
            return;
        }
        self.Nextthink = Time;
        self.Angles = self.Angles with { X = self.Angles.X - 360 * SysFrametime };
        SetThink(self, TortoiseJump5);
    }

    internal static void TortoiseJump4(Ent self)
    {
        SetAnimofs(self, AnimTortoiseLeap, 4, TortoiseJump5);
        if (self.Health <= 0)
        {
            SetTouch(self, null);
            return;
        }
        self.Angles = self.Angles with { X = 0 };
        AiFace(self);
        SetTouch(self, TortoiseJumpTouch);
        self.Origin = self.Origin with { Z = self.Origin.Z + 1 };
        Vector3 dir = Normalize(self.Enemy.Origin - self.Origin);
        float jspeed = Bound(600, VLen(self.Enemy.Origin - self.Origin) * 2, 5000);
        self.Velocity = dir * jspeed + V(0, 0, 300);
        UnsetOnGround(self);
    }

    internal static void TortoiseJump3(Ent self) { SetAnimofs(self, AnimTortoiseLeap, 3, TortoiseJump4); AiFace(self); }
    internal static void TortoiseJump2(Ent self) { SetAnimofs(self, AnimTortoiseLeap, 2, TortoiseJump3); AiFace(self); }
    internal static void TortoiseJump1(Ent self) { SetAnimofs(self, AnimTortoiseLeap, 1, TortoiseJump2); AiFace(self); }

    internal static void TortoiseMelee(Ent self)
    {
        SetAnim(self, self.Frame, TortoiseRun);
        AiFace(self);
        AiMelee(self, DeathType.Tortoise, 120, false);
        self.AttackFinished = Time + 0.5f;
    }

    internal static void TortoisePain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        self.PainFinished = Time + 0.2f;
        PlaySound(self, ChVoice, "tortoise/hurt.wav", 1, AttnNorm);
        if (GetTouch(self) == TortoiseJumpTouch)
            return;
        if (Random() * 200 > damage)
            return;
        SetThink(self, TortoiseRun);
        self.Nextthink = Time;
        self.AttackFinished = Time + 0.5f;
    }

    internal static void TortoiseGib(Ent self, Ent inflictor)
    {
        Particle(self.Origin + (self.Absmin + self.Absmax) * 0.5f, Vector3.Zero, 73, 70);
        ThrowGib(self, inflictor, "progs/h_tortoise.mdl", self.Health);
        ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
        ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
        ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
    }

    internal static void TortoiseDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        PlaySound(self, ChVoice, "tortoise/death.wav", 1, AttnNorm);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                TortoiseGib(self, inflictor);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        TortoiseGib(self, inflictor);
        Delete(self);
    }

    internal static bool CheckTortoiseMelee(Ent self)
    {
        if (self.EnemyRange == RangeMelee)
        {
            self.AttackState = AsMelee;
            return true;
        }
        return false;
    }

    internal static bool CheckTortoiseJump(Ent self)
    {
        if (self.Origin.Z + self.Mins.Z > self.Enemy.Origin.Z + self.Enemy.Mins.Z + 0.75f * self.Enemy.Size.Z)
            return false;
        if (self.Origin.Z + self.Maxs.Z < self.Enemy.Origin.Z + self.Enemy.Mins.Z + 0.25f * self.Enemy.Size.Z)
            return false;
        Vector3 dist = Vec2(self.Enemy.Origin - self.Origin);
        if (VLen(dist) < 100)
            return false;
        if (VLen(dist) > 200)
        {
            if (Random() < 0.9f)
                return false;
        }
        return true;
    }

    internal static bool TortoiseCheckAttack(Ent self)
    {
        if (CheckTortoiseMelee(self))
        {
            self.AttackState = AsMelee;
            return true;
        }
        if (CheckTortoiseJump(self))
        {
            self.AttackState = AsMissile;
            return true;
        }
        return false;
    }

    internal static void TortoiseJumpTouch(Ent self, Ent toucher)
    {
        if (self.Health <= 0 || (self.Takedamage == 0))
            return;
        AiJumpbreakable(self, toucher, 50);
        if (toucher.Takedamage != 0 && self.AttackFinished < Time)
        {
            if (VLen(self.Velocity) > 400)
            {
                float ldmg = 40 + 10 * Random();
                TDamage(toucher, self, self, ldmg, DeathType.Tortoise);
                self.AttackFinished = Time + 0.5f;
            }
        }
        if (!TCheckbottom(self))
        {
            if (IsOnGround(self) && self.Exptime == 0)
            {
                self.Angles = self.Angles with { X = 0 };
                SetTouch(self, null);
                SetThink(self, TortoiseJump1);
                self.Nextthink = Time + 0.1f;
            }
            return;
        }
    }

    internal static void SpawnMonsterTortoise(Ent self) { MonsterStart(self, true, Monsters.Tortoise); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (Random() < 0.25f)
            actor.Spawnflags |= MonTortoiseIce;
        if ((actor.Spawnflags & MonTortoiseIce) != 0)
            actor.Skin = 1;
        actor.Health = 350;
        actor.ThStand = TortoiseStand;
        actor.ThWalk = TortoiseWalk;
        actor.ThRun = TortoiseRun;
        actor.ThDie = TortoiseDie;
        actor.ThMelee = TortoiseMelee;
        actor.ThMissile = TortoiseJump1;
        actor.ThPain = TortoisePain;
        actor.Checkattack = TortoiseCheckAttack;
        return true;
    }
}
