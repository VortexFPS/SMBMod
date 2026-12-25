#nullable disable warnings
// Converted from common/monsters/monster/golem_head.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class GolemHeadScript
{
    internal const int AnimGolemHead = 0;

    internal static bool GolemHeadCheckAttack(Ent self)
    {
        if (Time < self.AttackFinished)
            return false;
        if (!self.EnemyVisible)
            return false;
        if (self.EnemyRange == RangeFar)
        {
            if (self.AttackState != AsStraight)
            {
                self.AttackState = AsStraight;
                GolemHeadRun1(self);
            }
            return false;
        }
        Ent targ = self.Enemy;
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        TraceLine(spot1, spot2, 0, self);
        bool drivingCheck = true;
        if (trace_ent != targ && drivingCheck)
        {
            if (self.AttackState != AsStraight)
            {
                self.AttackState = AsStraight;
                GolemHeadRun1(self);
            }
            return false;
        }
        float chance = 0f;
        if (self.EnemyRange == RangeMelee)
            chance = 0.9f;
        else if (self.EnemyRange == RangeNear)
            chance = 0.6f;
        else if (self.EnemyRange == RangeMid)
            chance = 0.2f;
        else
            chance = 0;
        if (Random() < chance)
        {
            self.AttackState = AsMissile;
            return true;
        }
        if (self.EnemyRange == RangeMid)
        {
            if (self.AttackState != AsStraight)
            {
                self.AttackState = AsStraight;
                GolemHeadRun1(self);
            }
        }
        else
        {
            if (self.Health <= (self.MaxHealth * 0.5f))
            {
                if (self.AttackState != AsDodging)
                {
                    self.AttackState = AsDodging;
                    GolemHeadSide1(self);
                }
            }
            else
            {
                if (self.AttackState != AsSliding)
                {
                    self.AttackState = AsSliding;
                    GolemHeadSide1(self);
                }
            }
        }
        return false;
    }

    internal static void GolemHeadAttackFinished(Ent self)
    {
        self.Skin = 0;
        if (self.EnemyRange >= RangeMid || !self.EnemyVisible)
        {
            self.AttackState = AsStraight;
            SetThink(self, GolemHeadRun1);
        }
        else
        {
            self.AttackState = AsSliding;
            SetThink(self, GolemHeadSide1);
        }
    }

    internal static void GolemHeadStartFast(Ent self)
    {
        PlaySound(self, ChWeaponSingle, "jungle_golem/laser_fire.wav", 1, AttnNorm);
        FixedMakeVectors(self.Angles);
        Vector3 dir = self.Enemy.Origin - self.Origin;
        Ent newmis = World;
        newmis = HipLaunchLaser(self, self.Origin + v_up * 48 + v_right * 12, dir, 0);
        newmis.Projectiledeathtype = DeathType.GolemHead;
        newmis = HipLaunchLaser(self, self.Origin + v_up * 48 + v_right * -12, dir, 0);
        newmis.Projectiledeathtype = DeathType.GolemHead;
    }

    internal static void GolemHeadStand1(Ent self) { SetAnim(self, AnimGolemHead, GolemHeadStand1); AiStand(self); }
    internal static void GolemHeadWalk1(Ent self) { SetAnim(self, AnimGolemHead, GolemHeadWalk1); AiWalk(self, 8); }
    internal static void GolemHeadSide1(Ent self) { SetAnim(self, AnimGolemHead, GolemHeadSide1); AiRun(self, 8); }
    internal static void GolemHeadRun1(Ent self) { SetAnim(self, AnimGolemHead, GolemHeadRun1); AiRun(self, 16); }
    internal static void GolemHeadFast10(Ent self) { SetAnim(self, AnimGolemHead, GolemHeadRun1); AiFace(self); GolemHeadAttackFinished(self); }
    internal static void GolemHeadFast9(Ent self) { SetAnim(self, AnimGolemHead, GolemHeadFast10); AiFace(self); }
    internal static void GolemHeadFast8(Ent self) { SetAnim(self, AnimGolemHead, GolemHeadFast9); AiFace(self); }
    internal static void GolemHeadFast7(Ent self) { SetAnim(self, AnimGolemHead, GolemHeadFast8); AiFace(self); GolemHeadStartFast(self); }
    internal static void GolemHeadFast6(Ent self) { SetAnim(self, AnimGolemHead, GolemHeadFast7); AiFace(self); }
    internal static void GolemHeadFast5(Ent self) { SetAnim(self, AnimGolemHead, GolemHeadFast6); AiFace(self); GolemHeadStartFast(self); }
    internal static void GolemHeadFast4(Ent self) { SetAnim(self, AnimGolemHead, GolemHeadFast5); AiFace(self); }
    internal static void GolemHeadFast3(Ent self) { SetAnim(self, AnimGolemHead, GolemHeadFast4); AiFace(self); }
    internal static void GolemHeadFast2(Ent self) { SetAnim(self, AnimGolemHead, GolemHeadFast3); AiFace(self); GolemHeadStartFast(self); }
    internal static void GolemHeadFast1(Ent self) { SetAnim(self, AnimGolemHead, GolemHeadFast2); AiFace(self); }

    internal static void GolemHeadExplode(Ent self)
    {
        PlaySound(self, ChVoice, "jungle_golem/explode.wav", 1, 0.5f);
        SendEffect(QuakeEffectId.ExplosionSmall, CenterOrViewOfs(self), Vector3.Zero, 1);
    }

    internal static void GolemHeadDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        if (self.Charmer && self.Charmer.Monsterdef == Monsters.JungleGolem && self.Charmer.GolemHead == self)
            self.Charmer.GolemHead = World;
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                GolemHeadExplode(self);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        GolemHeadExplode(self);
        Delete(self);
    }

    internal static void GolemHeadPain(Ent self, Ent attacker, float damage, string deathtype) { SpamSound(self, ChVoice, "destroyer/hit", 1, AttnNorm); }
    internal static void GolemHeadMissile(Ent self) { self.AttackFinished = Time + 1 + (2 * Random()); GolemHeadFast1(self); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 1000;
        actor.ThStand = GolemHeadStand1;
        actor.ThWalk = GolemHeadWalk1;
        actor.ThRun = GolemHeadRun1;
        actor.ThMissile = GolemHeadMissile;
        actor.ThPain = GolemHeadPain;
        actor.ThDie = GolemHeadDie;
        actor.Checkattack = GolemHeadCheckAttack;
        return true;
    }
}
