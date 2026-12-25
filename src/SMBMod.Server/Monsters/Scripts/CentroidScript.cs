#nullable disable warnings
// Converted from common/monsters/monster/centroid.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class CentroidScript
{
    internal const int AnimScourgeStand = 0;
    internal const int AnimScourgeWalk = 12;
    internal const int AnimScourgeShoot = 18;
    internal const int AnimScourgeSting = 20;
    internal const int AnimScourgePain = 31;
    internal const int AnimScourgeDeath = 36;

    internal static bool ScourgeCheckAttack(Ent self)
    {
        Ent targ = self.Enemy;
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        if (VLen(spot1 - spot2) <= 100)
        {
            if (CanDamage(self.Enemy, self))
            {
                self.AttackState = AsMelee;
                return true;
            }
        }
        if (Time < self.AttackFinished)
            return false;
        if (!self.EnemyVisible)
            return false;
        float chance = spot2.Z - spot1.Z;
        if (chance > 64)
            return false;
        else if (chance < -200)
            return false;
        if (VLen(spot1 - spot2) > 1000)
            return false;
        if (VLen(spot1 - spot2) < 150)
            return false;
        TraceLine(spot1, spot2, 0, self);
        if (trace_inopen && trace_inwater)
            return false;
        bool drivingCheck = true;
        if (trace_ent != targ && drivingCheck)
            return false;
        self.AttackState = AsMissile;
        self.AttackFinished = Time + (2 + 2 * Random());
        return true;
    }

    internal static void ScourgeFireSpikes(Ent self, float ox)
    {
        AiFace(self);
        MakeVectors(self.Angles);
        Vector3 src = self.Origin - V(0, 0, 19) + v_right * ox + v_forward * 14;
        Vector3 vec = (self.Enemy.Origin + (200 * v_forward)) - src;
        vec = Normalize(vec);
        PlaySound(self, ChWeaponSingle, "weapons/rocket1i.wav", 1, AttnNorm);
        Ent missile = LaunchSpike(self, src, vec);
        missile.Projectiledeathtype = DeathType.Centroid;
        CsqcProjectile(missile, true, QuakeProjectileId.Bullet, true);
        self.AttackFinished = Time + 0.2f;
    }

    internal static void AttackWithTail(Ent self)
    {
        AiFace(self);
        Vector3 delta = self.Enemy.Origin - self.Origin;
        if (VLen(delta) > 100)
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        float ldmg = (Random() + Random() + Random()) * 40;
        TDamage(self.Enemy, self, self, ldmg, DeathType.Centroid);
        PlaySound(self, ChWeaponSingle, "shambler/smack.wav", 1, AttnNorm);
        SpawnMeatSpray(self, self.Origin + v_forward * 16, Crandom() * 50 * v_right);
    }

    internal static void ScourgeThink(Ent self)
    {
        if (self.State == 0 && self.Health > 0)
        {
            Ent trig = SpawnEntity();
            trig.Angles = Vector3.Zero;
            trig.Solid = SolidTrigger;
            SetSize(trig, V(-64, -64, -24), V(64, 64, 64));
            trig.Takedamage = DamageNo;
            SetMovetype(trig, MovetypeNone);
            trig.Modelindex = 0;
            trig.Model = "";
            trig.Lastvictim = self;
            SetThink(trig, ScourgeTriggerThink);
            SetTouch(trig, ScourgeTriggerTouch);
            trig.Nextthink = Time + 0.1f + Random();
            SetOrigin(trig, self.Origin);
            self.Lastvictim = trig;
            self.State = 1;
        }
        if ((self.Spawnsilent == 0) && (self.Spawnmulti == 1))
            PlaySound(self, ChPlayerSingle, "misc/null", 1, AttenIdle);
        else if ((self.Spawnsilent == 1) && (self.Spawnmulti == 0))
            PlaySound(self, ChPlayerSingle, "scourge/walk.wav", 1, AttenIdle);
        self.Spawnmulti = self.Spawnsilent;
    }

    internal static void AiRight(Ent self, float dist) { TWalkmove(self, (self.Angles.Y + 90), dist); }
    internal static void AiLeft(Ent self, float dist) { TWalkmove(self, (self.Angles.Y + 270), dist); }

    internal static void ScourgeStand1(Ent self)
    {
        SetThink(self, ScourgeStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 12)
            self.Walkframe = 0;
        self.Frame = AnimScourgeStand + self.Walkframe;
        self.Spawnsilent = 0;
        AiStand(self);
        ScourgeThink(self);
    }

    internal static void ScourgeWalk6(Ent self) { SetAnimofs(self, AnimScourgeWalk, 6, ScourgeWalk1); AiWalk(self, 8); }
    internal static void ScourgeWalk5(Ent self) { SetAnimofs(self, AnimScourgeWalk, 5, ScourgeWalk6); AiWalk(self, 8); }
    internal static void ScourgeWalk4(Ent self) { SetAnimofs(self, AnimScourgeWalk, 4, ScourgeWalk5); AiWalk(self, 8); }
    internal static void ScourgeWalk3(Ent self) { SetAnimofs(self, AnimScourgeWalk, 3, ScourgeWalk4); AiWalk(self, 8); }
    internal static void ScourgeWalk2(Ent self) { SetAnimofs(self, AnimScourgeWalk, 2, ScourgeWalk3); AiWalk(self, 8); }

    internal static void ScourgeWalk1(Ent self)
    {
        SetAnimofs(self, AnimScourgeWalk, 1, ScourgeWalk2);
        if (Random() < 0.1f)
            PlaySound(self, ChVoice, "scourge/idle.wav", 1, AttenIdle);
        self.Spawnsilent = 1;
        ScourgeThink(self);
        AiWalk(self, 8);
    }

    internal static void ScourgeRun6(Ent self) { SetAnimofs(self, AnimScourgeWalk, 6, ScourgeRun1); AiRun(self, 14); }
    internal static void ScourgeRun5(Ent self) { SetAnimofs(self, AnimScourgeWalk, 5, ScourgeRun6); AiRun(self, 14); }
    internal static void ScourgeRun4(Ent self) { SetAnimofs(self, AnimScourgeWalk, 4, ScourgeRun5); AiRun(self, 14); }
    internal static void ScourgeRun3(Ent self) { SetAnimofs(self, AnimScourgeWalk, 3, ScourgeRun4); AiRun(self, 14); }
    internal static void ScourgeRun2(Ent self) { SetAnimofs(self, AnimScourgeWalk, 2, ScourgeRun3); ScourgeThink(self); AiRun(self, 14); }

    internal static void ScourgeRun1(Ent self)
    {
        SetAnimofs(self, AnimScourgeWalk, 1, ScourgeRun2);
        if (Random() < 0.1f)
            PlaySound(self, ChVoice, "scourge/idle.wav", 1, AttenIdle);
        self.Spawnsilent = 1;
        ScourgeThink(self);
        AiRun(self, 18);
    }

    internal static void ScourgeStrafeleft6(Ent self) { SetAnimofs(self, AnimScourgeWalk, 6, ScourgeRun1); AiLeft(self, 14); }
    internal static void ScourgeStrafeleft5(Ent self) { SetAnimofs(self, AnimScourgeWalk, 5, ScourgeStrafeleft6); AiLeft(self, 14); }
    internal static void ScourgeStrafeleft4(Ent self) { SetAnimofs(self, AnimScourgeWalk, 4, ScourgeStrafeleft5); AiLeft(self, 14); }
    internal static void ScourgeStrafeleft3(Ent self) { SetAnimofs(self, AnimScourgeWalk, 3, ScourgeStrafeleft4); AiLeft(self, 20); }
    internal static void ScourgeStrafeleft2(Ent self) { SetAnimofs(self, AnimScourgeWalk, 2, ScourgeStrafeleft3); AiLeft(self, 20); }

    internal static void ScourgeStrafeleft1(Ent self)
    {
        SetAnimofs(self, AnimScourgeWalk, 1, ScourgeStrafeleft2);
        self.Spawnsilent = 1;
        ScourgeThink(self);
        AiLeft(self, 20);
    }

    internal static void ScourgeStraferight6(Ent self) { SetAnimofs(self, AnimScourgeWalk, 6, ScourgeRun1); AiRight(self, 14); }
    internal static void ScourgeStraferight5(Ent self) { SetAnimofs(self, AnimScourgeWalk, 5, ScourgeStraferight6); AiRight(self, 14); }
    internal static void ScourgeStraferight4(Ent self) { SetAnimofs(self, AnimScourgeWalk, 4, ScourgeStraferight5); AiRight(self, 14); }
    internal static void ScourgeStraferight3(Ent self) { SetAnimofs(self, AnimScourgeWalk, 3, ScourgeStraferight4); AiRight(self, 20); }
    internal static void ScourgeStraferight2(Ent self) { SetAnimofs(self, AnimScourgeWalk, 2, ScourgeStraferight3); AiRight(self, 20); }

    internal static void ScourgeStraferight1(Ent self)
    {
        SetAnimofs(self, AnimScourgeWalk, 1, ScourgeStraferight2);
        self.Spawnsilent = 1;
        ScourgeThink(self);
        AiRight(self, 20);
    }

    internal static void ScourgeTurn6(Ent self) { SetAnimofs(self, AnimScourgeWalk, 6, ScourgeTurn1); AiTurnInPlace(self); }
    internal static void ScourgeTurn5(Ent self) { SetAnimofs(self, AnimScourgeWalk, 5, ScourgeTurn6); AiTurnInPlace(self); }
    internal static void ScourgeTurn4(Ent self) { SetAnimofs(self, AnimScourgeWalk, 4, ScourgeTurn5); AiTurnInPlace(self); }
    internal static void ScourgeTurn3(Ent self) { SetAnimofs(self, AnimScourgeWalk, 3, ScourgeTurn4); AiTurnInPlace(self); }
    internal static void ScourgeTurn2(Ent self) { SetAnimofs(self, AnimScourgeWalk, 2, ScourgeTurn3); AiTurnInPlace(self); }

    internal static void ScourgeTurn1(Ent self)
    {
        SetAnimofs(self, AnimScourgeWalk, 1, ScourgeTurn2);
        self.Spawnsilent = 1;
        ScourgeThink(self);
        AiTurnInPlace(self);
    }

    internal static void ScourgeAtk8(Ent self)
    {
        SetAnimofs(self, AnimScourgeShoot, 2, ScourgeRun1);
        self.Effects |= EfMuzzleflash;
        ScourgeFireSpikes(self, 56);
        self.AttackFinished = Time + (4 * Random());
    }

    internal static void ScourgeAtk7(Ent self)
    {
        SetAnimofs(self, AnimScourgeShoot, 1, ScourgeAtk8);
        self.Effects |= EfMuzzleflash;
        ScourgeFireSpikes(self, -40);
    }

    internal static void ScourgeAtk6(Ent self)
    {
        SetAnimofs(self, AnimScourgeShoot, 2, ScourgeAtk7);
        self.Effects |= EfMuzzleflash;
        ScourgeFireSpikes(self, -56);
    }

    internal static void ScourgeAtk5(Ent self)
    {
        SetAnimofs(self, AnimScourgeShoot, 1, ScourgeAtk6);
        self.Effects |= EfMuzzleflash;
        ScourgeFireSpikes(self, 40);
    }

    internal static void ScourgeAtk4(Ent self)
    {
        SetAnimofs(self, AnimScourgeShoot, 2, ScourgeAtk5);
        self.Effects |= EfMuzzleflash;
        ScourgeFireSpikes(self, 56);
    }

    internal static void ScourgeAtk3(Ent self)
    {
        SetAnimofs(self, AnimScourgeShoot, 1, ScourgeAtk4);
        self.Effects |= EfMuzzleflash;
        ScourgeFireSpikes(self, -40);
    }

    internal static void ScourgeAtk2(Ent self)
    {
        SetAnimofs(self, AnimScourgeShoot, 2, ScourgeAtk3);
        self.Effects |= EfMuzzleflash;
        ScourgeFireSpikes(self, -56);
    }

    internal static void ScourgeAtk1(Ent self)
    {
        SetAnimofs(self, AnimScourgeShoot, 1, ScourgeAtk2);
        self.Spawnsilent = 0;
        ScourgeThink(self);
        self.Effects |= EfMuzzleflash;
        ScourgeFireSpikes(self, 40);
    }

    internal static void ScourgeMelee1(Ent self)
    {
        MonsterAnimate(self, AnimScourgeSting, 11, ScourgeMelee1, BulletkinScript.BulletkinRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                self.Spawnsilent = 0;
                ScourgeThink(self);
                AiCharge(self, 3);
                break;
            case 2:
                AiCharge(self, 3);
                break;
            case 3:
                AiCharge(self, 2);
                break;
            case 4:
                AiCharge(self, 2);
                break;
            case 5:
                PlaySound(self, ChWeaponSingle, "scourge/tailswng.wav", 1, AttnNorm);
                AiCharge(self, 3);
                break;
            case 6:
                AiCharge(self, 1);
                break;
            case 7:
                AttackWithTail(self);
                break;
            case 8:
                AiFace(self);
                break;
            case 9:
                AiFace(self);
                break;
            case 10:
                AiFace(self);
                break;
            case 11:
                AiFace(self);
                break;
        }
    }

    internal static void ScourgePain1(Ent self)
    {
        MonsterAnimate(self, AnimScourgePain, 5, ScourgePain1, ScourgeRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                self.Spawnsilent = 0;
                ScourgeThink(self);
                break;
        }
    }

    internal static void ScourgePain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (Random() * 50 > damage)
            return;
        PlaySound(self, ChVoice, "scourge/pain.wav", 1, AttnNorm);
        self.PainFinished = Time + 2f;
        ScourgePain1(self);
    }

    internal static void ScourgeDie1(Ent self)
    {
        MonsterAnimate(self, AnimScourgeDeath, 5, ScourgeDie1, CorpseThink);
        switch (self.Walkframe + 1)
        {
            case 1:
                self.Spawnsilent = 0;
                ScourgeThink(self);
                break;
        }
    }

    internal static void ScourgeDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        if (self.Lastvictim)
        {
            Delete(self.Lastvictim);
            self.Lastvictim = World;
        }
        self.Spawnsilent = 0;
        ScourgeThink(self);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/h_scourg.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        self.Solid = SolidNot;
        PlaySound(self, ChVoice, "scourge/pain2.wav", 1, AttnNorm);
        ScourgeDie1(self);
    }

    internal static void ScourgeMelee(Ent self) { ScourgeMelee1(self); self.AttackFinished = Time + (2 * Random()); }

    internal static void ScourgeTriggerThink(Ent self)
    {
        if (!self.Lastvictim || self.Lastvictim.Health <= 0 || WasFreed(self.Lastvictim))
        {
            Delete(self);
            return;
        }
        Ent targ = self.Lastvictim;
        MakeVectors(targ.Angles);
        SetOrigin(self, targ.Origin + (v_forward * 300));
        self.Nextthink = Time + 0.1f;
    }

    internal static void ScourgeTriggerTouch(Ent self, Ent toucher)
    {
        if (toucher.Owner == self || toucher.Monsterdef == self.Monsterdef)
            return;
        if ((toucher.Flags & FlProjectile) == 0)
            return;
        Ent targ = self.Lastvictim;
        if (targ.Health <= 0)
        {
            Delete(self);
            return;
        }
        Vector3 dir = targ.Origin - toucher.Origin;
        dir = Normalize(dir);
        if (Dot(dir, Normalize(toucher.Velocity)) < 0.8f)
            return;
        if (Time > targ.Duration)
        {
            if (Random() < 0.5f)
                SetThink(targ, ScourgeStrafeleft1);
            else
                SetThink(targ, ScourgeStraferight1);
            targ.Nextthink = Time;
            targ.Duration = Time + 1.5f;
        }
    }

    internal static void SpawnMonsterScourge(Ent self) { MonsterStart(self, true, Monsters.Centroid); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.YawSpeed = 60;
        actor.AttackState = AsDodging;
        actor.State = 0;
        actor.Health = 300;
        actor.Gibhealth = -35;
        actor.ThStand = ScourgeStand1;
        actor.ThWalk = ScourgeWalk1;
        actor.ThRun = ScourgeRun1;
        actor.ThPain = ScourgePain;
        actor.ThDie = ScourgeDie;
        actor.ThMelee = ScourgeMelee;
        actor.ThMissile = ScourgeAtk1;
        actor.Checkattack = ScourgeCheckAttack;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "scourge/sight.wav", 1, AttnNorm);
        return true;
    }
}
