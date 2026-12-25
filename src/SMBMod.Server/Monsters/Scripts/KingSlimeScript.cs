#nullable disable warnings
// Converted from common/monsters/monster/king_slime.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class KingSlimeScript
{
    internal const int AnimKslimeWalk = 0;
    internal const int AnimKslimeRun = 11;
    internal const int AnimKslimeJump = 19;
    internal const int AnimKslimeFly = 21;
    internal const int AnimKslimeExp = 25;
    internal const int ClipgroupKingSlime = 22;

    internal static void KslimeStand1(Ent self) { SetAnimofs(self, AnimKslimeWalk, 1, KslimeStand1); AiStand(self); }
    internal static void KslimeHang1(Ent self) { SetAnimofs(self, AnimKslimeWalk, 1, KslimeHang1); AiStand(self); }
    internal static void KslimeWalk11(Ent self) { SetAnimofs(self, AnimKslimeWalk, 11, KslimeWalk1); AiWalk(self, 4); }
    internal static void KslimeWalk10(Ent self) { SetAnimofs(self, AnimKslimeWalk, 10, KslimeWalk11); AiWalk(self, 4); }
    internal static void KslimeWalk9(Ent self) { SetAnimofs(self, AnimKslimeWalk, 9, KslimeWalk10); AiWalk(self, 4); }
    internal static void KslimeWalk8(Ent self) { SetAnimofs(self, AnimKslimeWalk, 8, KslimeWalk9); AiWalk(self, 4); }
    internal static void KslimeWalk7(Ent self) { SetAnimofs(self, AnimKslimeWalk, 7, KslimeWalk8); AiTurn(self); }
    internal static void KslimeWalk6(Ent self) { SetAnimofs(self, AnimKslimeWalk, 6, KslimeWalk7); AiTurn(self); }
    internal static void KslimeWalk5(Ent self) { SetAnimofs(self, AnimKslimeWalk, 5, KslimeWalk6); AiTurn(self); }
    internal static void KslimeWalk4(Ent self) { SetAnimofs(self, AnimKslimeWalk, 4, KslimeWalk5); AiTurn(self); }
    internal static void KslimeWalk3(Ent self) { SetAnimofs(self, AnimKslimeWalk, 3, KslimeWalk4); AiTurn(self); }
    internal static void KslimeWalk2(Ent self) { SetAnimofs(self, AnimKslimeWalk, 2, KslimeWalk3); AiTurn(self); }
    internal static void KslimeWalk1(Ent self) { SetAnimofs(self, AnimKslimeWalk, 1, KslimeWalk2); AiTurn(self); }
    internal static void KslimeRun8(Ent self) { SetAnimofs(self, AnimKslimeRun, 8, KslimeRun1); AiRun(self, 4); }
    internal static void KslimeRun7(Ent self) { SetAnimofs(self, AnimKslimeRun, 7, KslimeRun8); AiRun(self, 4); }
    internal static void KslimeRun6(Ent self) { SetAnimofs(self, AnimKslimeRun, 6, KslimeRun7); AiRun(self, 4); }
    internal static void KslimeRun5(Ent self) { SetAnimofs(self, AnimKslimeRun, 5, KslimeRun6); AiRun(self, 4); }
    internal static void KslimeRun4(Ent self) { SetAnimofs(self, AnimKslimeRun, 4, KslimeRun5); AiFace(self); }
    internal static void KslimeRun3(Ent self) { SetAnimofs(self, AnimKslimeRun, 3, KslimeRun4); AiFace(self); }
    internal static void KslimeRun2(Ent self) { SetAnimofs(self, AnimKslimeRun, 2, KslimeRun3); AiFace(self); }
    internal static void KslimeRun1(Ent self) { SetAnimofs(self, AnimKslimeRun, 1, KslimeRun2); AiFace(self); }

    internal static void KingSlimeJumpTouch(Ent self, Ent toucher)
    {
        if ((self.Health <= 0 || self.Takedamage == 0))
            return;
        AiJumpbreakable(self, toucher, 40);
        if (toucher.Takedamage != 0 && toucher.Classname != self.Classname)
        {
            if (VLen(self.Velocity) > 400)
            {
                float ldmg = 20 + 10 * Random();
                TDamage(toucher, self, self, ldmg, DeathType.KingSlime);
                PlaySound(self, ChWeaponSingle, "king_slime/hit.wav", 1, AttnNorm);
                self.AttackFinished = Time + 0.5f;
            }
        }
        else
            PlaySound(self, ChWeaponSingle, "king_slime/land.wav", 1, AttnNorm);
        if (!TCheckbottom(self))
        {
            if (IsOnGround(self))
            {
                SetTouch(self, null);
                SetThink(self, KslimeRun1);
                self.Nextthink = Time + 0.1f;
            }
            return;
        }
    }

    internal static void KslimeFly4(Ent self)
    {
        SetAnimofs(self, AnimKslimeFly, 4, KslimeFly1);
        if (self.Exptime != 0)
            return;
        if (IsOnGround(self))
        {
            SetTouch(self, null);
            SetThink(self, KslimeRun1);
        }
    }

    internal static void KslimeFly3(Ent self) { SetAnimofs(self, AnimKslimeFly, 3, KslimeFly4); }
    internal static void KslimeFly2(Ent self) { SetAnimofs(self, AnimKslimeFly, 2, KslimeFly3); }
    internal static void KslimeFly1(Ent self) { SetAnimofs(self, AnimKslimeFly, 1, KslimeFly2); }
    internal static void KslimeJump6(Ent self) { SetAnimofs(self, AnimKslimeJump, 2, KslimeFly1); }

    internal static void KslimeJump5(Ent self)
    {
        SetAnimofs(self, AnimKslimeJump, 2, KslimeJump6);
        SetTouch(self, KingSlimeJumpTouch);
        FixedMakeVectors(self.Angles);
        self.Velocity = v_forward * Max(500, Random() * 1000) + V(0, 0, 300);
        self.Velocity = self.Velocity with { Z = self.Velocity.Z + Random() * 150 };
        UnsetOnGround(self);
    }

    internal static void KslimeJump4(Ent self) { SetAnimofs(self, AnimKslimeJump, 1, KslimeJump5); AiFace(self); }
    internal static void KslimeJump3(Ent self) { SetAnimofs(self, AnimKslimeJump, 1, KslimeJump4); AiFace(self); }
    internal static void KslimeJump2(Ent self) { SetAnimofs(self, AnimKslimeJump, 1, KslimeJump3); AiFace(self); }
    internal static void KslimeJump1(Ent self) { SetAnimofs(self, AnimKslimeJump, 1, KslimeJump2); AiFace(self); }

    internal static void KslimeDie2(Ent self)
    {
        SetAnim(self, AnimKslimeExp, KslimeRun1);
        TRadiusDamage(self, self, 250, DeathType.KingSlime, World);
        PlaySound(self, ChVoice, "king_slime/death.wav", 1, AttnNorm);
        self.Origin = self.Origin - 8 * Normalize(self.Velocity);
        ThrowGib(self, self, "progs/king_slime_crown.mdl", -100);
        SendEffect(QuakeEffectId.ExplosionMedium, self.Origin, Vector3.Zero, 1);
        Ent exp = SpawnEntity();
        exp.Nextthink = Time;
        SetThink(exp, SExplode1);
        SetModel(exp, "progs/s_explod.spr");
        SetSize(exp, Vector3.Zero, Vector3.Zero);
        SetOrigin(exp, self.Origin);
        Delete(self);
    }

    internal static void KslimeDie1(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                break;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        SetAnim(self, AnimKslimeExp, KslimeDie2);
        self.Takedamage = DamageNo;
        self.Solid = SolidNot;
    }

    internal static void KslimeChecknew(Ent self)
    {
        if (!TWalkmove(self, 0, 0))
        {
            Delete(self);
            return;
        }
        self.Enemy = self.Enemy;
        self.ThStand = KslimeStand1;
        self.ThWalk = KslimeWalk1;
        self.ThRun = KslimeRun1;
        self.ThMissile = KslimeJump1;
        self.ThMelee = KslimeJump1;
        self.ThDie = KslimeDie1;
        self.Origin = self.Origin with { Z = self.Origin.Z + 1 };
        DropToFloorQcDelayedInit(self);
        if (!TWalkmove(self, 0, 0))
        {
            Delete(self);
            return;
        }
        self.Takedamage = DamageAim;
        self.IdealYaw = Dot(self.Angles, V(0, 1, 0));
        if (self.YawSpeed == 0)
            self.YawSpeed = 20;
        self.ViewOfs = V(0, 0, 25);
        self.Use = MonsterUse;
        self.Flags |= FlMonster;
        self.Pausetime = -1;
        self.ThStand?.Invoke(self);
        self.Nextthink = self.Nextthink + Random() * 0.5f;
        if (!self.Damagedbycontents)
            Push(Lists.Damagedbycontents, self);
        self.Damagedbycontents = true;
        MonstersTotal += 1;
    }

    internal static void KslimeMakebaby(Ent self)
    {
        MakeVectors(self.Angles);
        Vector3 org = CenterOrViewOfs(self) + v_up * 16;
        bool ksSummonflag = FindMinionspace(org);
        if (ksSummonflag)
        {
            PlaySound(self, ChVoice, "king_slime/mytosis.wav", 1, AttnNorm);
            Ent pet = MinionSpawn(self, org, SpawnEntity("monster"), Monsters.Spawn);
            pet.Velocity = RandomVec() * 400;
            pet.Velocity = pet.Velocity with { Z = 200 };
            pet.Skin = ((Random() > 0.5f) ? 0 : 1);
            pet.Health = Min(pet.Health, 40);
        }
    }

    internal static void KslimeMitosis(Ent targ, Ent attacker, float damage, string deathtype)
    {
        if (Time < targ.PainFinished)
            return;
        targ.PainFinished = Time;
        if (QueryMinionactive(targ) <= 0)
            return;
        if (Random() > 0.35f)
            return;
        KslimeMakebaby(targ);
    }

    internal static void SpawnMonsterKingSlime(Ent self) { MonsterStart(self, true, Monsters.KingSlime); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (actor.Clipgroup is null)
            actor.Clipgroup = ClipgroupKingSlime;
        if (actor.MinionMaxcount == 0)
            actor.MinionMaxcount = 5;
        actor.Health = 2000;
        actor.ThStand = KslimeStand1;
        actor.ThWalk = KslimeWalk1;
        actor.ThRun = KslimeRun1;
        actor.ThMissile = KslimeJump1;
        actor.ThMelee = KslimeJump1;
        actor.ThDie = KslimeDie1;
        actor.ThPain = KslimeMitosis;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "king_slime/sight.wav", 1, AttnNorm);
        return true;
    }
}
