#nullable disable warnings
// Converted from common/monsters/monster/wither.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class WitherScript
{
    internal const int AnimWitherHover = 1;
    internal const int AnimWitherFly = 96;
    internal const int AnimWitherMagatt = 96;
    internal const int AnimWitherPain = 15;
    internal const int AnimWitherDeath = 0;
    internal const int MonWitherFriendly = 1 << (1);

    internal static bool WitherCheckAttack(Ent self)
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
                WitherRun1(self);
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
                WitherRun1(self);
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
                WitherRun1(self);
            }
        }
        else
        {
            if (self.Health <= (self.MaxHealth * 0.5f))
            {
                if (self.AttackState != AsDodging)
                {
                    self.AttackState = AsDodging;
                    WitherSide1(self);
                }
            }
            else
            {
                if (self.AttackState != AsSliding)
                {
                    self.AttackState = AsSliding;
                    WitherSide1(self);
                }
            }
        }
        return false;
    }

    internal static void WitherAttackFinished(Ent self)
    {
        if (self.EnemyRange >= RangeMid || !self.EnemyVisible)
        {
            self.AttackState = AsStraight;
            SetThink(self, WitherRun1);
        }
        else if (self.Health <= (self.MaxHealth * 0.5f))
        {
            self.AttackState = AsDodging;
            SetThink(self, WitherSide1);
        }
        else
        {
            self.AttackState = AsSliding;
            SetThink(self, WitherSide1);
        }
    }

    internal static void WitherSkullTouch(Ent self, Ent toucher)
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
            float damg = (self.Dmg != 0 ? self.Dmg : 10);
            TDamage(toucher, self, self.Owner, damg, self.Projectiledeathtype);
            float withertime = 20;
            float curtime = StatusTime(QuakeStatusEffectId.Withering, toucher);
            if ((Time + withertime) > curtime)
                StatusApply(QuakeStatusEffectId.Withering, toucher, Time + withertime, 0);
        }
        float r = Random();
        if (r < 0.25f)
            PlaySound(self, ChShots, "wither/explode1.wav", 1, AttnNorm);
        else if (r < 0.50f)
            PlaySound(self, ChShots, "wither/explode2.wav", 1, AttnNorm);
        else if (r < 0.75f)
            PlaySound(self, ChShots, "wither/explode3.wav", 1, AttnNorm);
        else
            PlaySound(self, ChShots, "wither/explode4.wav", 1, AttnNorm);
        Ent own = toucher ? toucher : self.Owner;
        TRadiusDamage(self, self.Owner, 40, self.Projectiledeathtype, own);
        TeExplosion2(self.Origin, 3, 10);
        Delete(self);
    }

    internal static void WitherFastFire(Ent self)
    {
        if (self.Owner && self.Owner.Health > 0)
        {
            self.Owner.Effects |= EfMuzzleflash;
            FixedMakeVectors(self.Enemy.Angles);
            Vector3 dst = self.Enemy.Origin - 13 * self.Movedir;
            Vector3 vec = Normalize(dst - self.Origin);
            PlaySound(self.Owner, ChWeaponSingle, "wither/shoot.wav", 1, AttnNorm);
            Ent newmis = LaunchSpike(self, self.Origin, vec);
            newmis.Projectiledeathtype = DeathType.Wither;
            newmis.Velocity = vec * 600;
            if ((self.Owner.Spawnflags & MonWitherFriendly) != 0)
            {
                Vector3 mycolor = Vector3.Zero;
                mycolor.X = Max(0.25f, Random() * 5);
                mycolor.Y = Max(0.25f, Random() * 5);
                mycolor.Z = Max(0.25f, Random() * 5);
                newmis.Colormod = mycolor;
            }
            newmis.Owner = self.Owner;
            SetTouch(newmis, WitherSkullTouch);
            newmis.Classname = "wizard_spike";
            SetModel(newmis, "progs/wither_skull.mdl");
            SetSize(newmis, Vector3.Zero, Vector3.Zero);
        }
        Delete(self);
    }

    internal static void WitherStartFast(Ent self)
    {
        self.VAngle = self.Angles;
        FixedMakeVectors(self.Angles);
        Ent missile = SpawnEntity();
        missile.Owner = self;
        missile.Nextthink = Time + 0.6f;
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, self.Origin + V(0, 0, 30) + v_forward * 14 + v_right * 32);
        missile.Enemy = self.Enemy;
        missile.Nextthink = Time + 0.8f;
        SetThink(missile, WitherFastFire);
        missile.Movedir = v_right;
        missile = SpawnEntity();
        missile.Owner = self;
        missile.Nextthink = Time + 1;
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, self.Origin + V(0, 0, 30) + v_forward * 14 + v_right * -32);
        missile.Enemy = self.Enemy;
        missile.Nextthink = Time + 0.3f;
        SetThink(missile, WitherFastFire);
        missile.Movedir = Vector3.Zero - v_right;
        if (self.Health > (self.MaxHealth * 0.5f))
            return;
        missile = SpawnEntity();
        missile.Owner = self;
        missile.Nextthink = Time + 0.6f;
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, self.Origin + V(0, 0, 30) + v_forward * 14 + v_right * 32);
        missile.Enemy = self.Enemy;
        missile.Nextthink = Time + 0.8f;
        SetThink(missile, WitherFastFire);
        missile.Movedir = v_right;
    }

    internal static void WitherIdleSound(Ent self)
    {
        if (self.Waitmin < Time)
        {
            self.Waitmin = Time + 2 + (Random() * 3);
            float r = Random();
            if (r < 0.25f)
                PlaySound(self, ChVoice, "wither/idle1.wav", 1, 0.5f);
            else if (r < 0.50f)
                PlaySound(self, ChVoice, "wither/idle2.wav", 1, 0.5f);
            else if (r < 0.75f)
                PlaySound(self, ChVoice, "wither/idle3.wav", 1, 0.5f);
            else
                PlaySound(self, ChVoice, "wither/idle4.wav", 1, 0.5f);
        }
        bool isLow = (self.Health <= (self.MaxHealth * 0.5f));
        if (isLow)
            self.Skin = 1;
        else
            self.Skin = (self.Spawnflags & MonWitherFriendly) != 0 ? 2 : 0;
    }

    internal static void WitherStand8(Ent self) { SetAnimofs(self, AnimWitherHover, 1, WitherStand1); AiStand(self); }
    internal static void WitherStand7(Ent self) { SetAnimofs(self, AnimWitherHover, 2, WitherStand8); AiStand(self); }
    internal static void WitherStand6(Ent self) { SetAnimofs(self, AnimWitherHover, 3, WitherStand7); AiStand(self); }
    internal static void WitherStand5(Ent self) { SetAnimofs(self, AnimWitherHover, 4, WitherStand6); AiStand(self); }
    internal static void WitherStand4(Ent self) { SetAnimofs(self, AnimWitherHover, 4, WitherStand5); AiStand(self); }
    internal static void WitherStand3(Ent self) { SetAnimofs(self, AnimWitherHover, 3, WitherStand4); AiStand(self); }
    internal static void WitherStand2(Ent self) { SetAnimofs(self, AnimWitherHover, 2, WitherStand3); AiStand(self); }
    internal static void WitherStand1(Ent self) { SetAnimofs(self, AnimWitherHover, 1, WitherStand2); AiStand(self); WitherIdleSound(self); }
    internal static void WitherWalk8(Ent self) { SetAnimofs(self, AnimWitherHover, 1, WitherWalk1); AiWalk(self, 8); }
    internal static void WitherWalk7(Ent self) { SetAnimofs(self, AnimWitherHover, 2, WitherWalk8); AiWalk(self, 8); }
    internal static void WitherWalk6(Ent self) { SetAnimofs(self, AnimWitherHover, 3, WitherWalk7); AiWalk(self, 8); }
    internal static void WitherWalk5(Ent self) { SetAnimofs(self, AnimWitherHover, 4, WitherWalk6); AiWalk(self, 8); }
    internal static void WitherWalk4(Ent self) { SetAnimofs(self, AnimWitherHover, 4, WitherWalk5); AiWalk(self, 8); }
    internal static void WitherWalk3(Ent self) { SetAnimofs(self, AnimWitherHover, 3, WitherWalk4); AiWalk(self, 8); }
    internal static void WitherWalk2(Ent self) { SetAnimofs(self, AnimWitherHover, 2, WitherWalk3); AiWalk(self, 8); }
    internal static void WitherWalk1(Ent self) { SetAnimofs(self, AnimWitherHover, 1, WitherWalk2); AiWalk(self, 8); WitherIdleSound(self); }
    internal static void WitherSide8(Ent self) { SetAnimofs(self, AnimWitherHover, 1, WitherSide1); AiRun(self, 8); }
    internal static void WitherSide7(Ent self) { SetAnimofs(self, AnimWitherHover, 2, WitherSide8); AiRun(self, 8); }
    internal static void WitherSide6(Ent self) { SetAnimofs(self, AnimWitherHover, 3, WitherSide7); AiRun(self, 8); }
    internal static void WitherSide5(Ent self) { SetAnimofs(self, AnimWitherHover, 4, WitherSide6); AiRun(self, 8); }
    internal static void WitherSide4(Ent self) { SetAnimofs(self, AnimWitherHover, 4, WitherSide5); AiRun(self, 8); }
    internal static void WitherSide3(Ent self) { SetAnimofs(self, AnimWitherHover, 3, WitherSide4); AiRun(self, 8); }
    internal static void WitherSide2(Ent self) { SetAnimofs(self, AnimWitherHover, 2, WitherSide3); AiRun(self, 8); }
    internal static void WitherSide1(Ent self) { SetAnimofs(self, AnimWitherHover, 1, WitherSide2); AiRun(self, 8); WitherIdleSound(self); }
    internal static void WitherRun14(Ent self) { SetAnimofs(self, AnimWitherFly, 14, WitherRun1); AiRun(self, 16); }
    internal static void WitherRun13(Ent self) { SetAnimofs(self, AnimWitherFly, 13, WitherRun14); AiRun(self, 16); }
    internal static void WitherRun12(Ent self) { SetAnimofs(self, AnimWitherFly, 12, WitherRun13); AiRun(self, 16); }
    internal static void WitherRun11(Ent self) { SetAnimofs(self, AnimWitherFly, 11, WitherRun12); AiRun(self, 16); }
    internal static void WitherRun10(Ent self) { SetAnimofs(self, AnimWitherFly, 10, WitherRun11); AiRun(self, 16); }
    internal static void WitherRun9(Ent self) { SetAnimofs(self, AnimWitherFly, 9, WitherRun10); AiRun(self, 16); }
    internal static void WitherRun8(Ent self) { SetAnimofs(self, AnimWitherFly, 8, WitherRun9); AiRun(self, 16); }
    internal static void WitherRun7(Ent self) { SetAnimofs(self, AnimWitherFly, 7, WitherRun8); AiRun(self, 16); }
    internal static void WitherRun6(Ent self) { SetAnimofs(self, AnimWitherFly, 6, WitherRun7); AiRun(self, 16); }
    internal static void WitherRun5(Ent self) { SetAnimofs(self, AnimWitherFly, 5, WitherRun6); AiRun(self, 16); }
    internal static void WitherRun4(Ent self) { SetAnimofs(self, AnimWitherFly, 4, WitherRun5); AiRun(self, 16); }
    internal static void WitherRun3(Ent self) { SetAnimofs(self, AnimWitherFly, 3, WitherRun4); AiRun(self, 16); }
    internal static void WitherRun2(Ent self) { SetAnimofs(self, AnimWitherFly, 2, WitherRun3); AiRun(self, 16); }
    internal static void WitherRun1(Ent self) { SetAnimofs(self, AnimWitherFly, 1, WitherRun2); AiRun(self, 16); WitherIdleSound(self); }

    internal static void WitherFast10(Ent self)
    {
        SetAnimofs(self, AnimWitherMagatt, 10, WitherRun1);
        AiFace(self);
        self.AttackFinished = Time + 2;
        WitherAttackFinished(self);
    }

    internal static void WitherFast9(Ent self) { SetAnimofs(self, AnimWitherMagatt, 9, WitherFast10); AiFace(self); }
    internal static void WitherFast8(Ent self) { SetAnimofs(self, AnimWitherMagatt, 8, WitherFast9); AiFace(self); }
    internal static void WitherFast7(Ent self) { SetAnimofs(self, AnimWitherMagatt, 7, WitherFast8); AiFace(self); }
    internal static void WitherFast6(Ent self) { SetAnimofs(self, AnimWitherMagatt, 6, WitherFast7); AiFace(self); }
    internal static void WitherFast5(Ent self) { SetAnimofs(self, AnimWitherMagatt, 5, WitherFast6); AiFace(self); }
    internal static void WitherFast4(Ent self) { SetAnimofs(self, AnimWitherMagatt, 4, WitherFast5); AiFace(self); }
    internal static void WitherFast3(Ent self) { SetAnimofs(self, AnimWitherMagatt, 3, WitherFast4); AiFace(self); }
    internal static void WitherFast2(Ent self) { SetAnimofs(self, AnimWitherMagatt, 2, WitherFast3); AiFace(self); }
    internal static void WitherFast1(Ent self) { SetAnimofs(self, AnimWitherMagatt, 1, WitherFast2); AiFace(self); WitherStartFast(self); }

    internal static void WitherPain4(Ent self)
    {
        SetAnimofs(self, AnimWitherPain, 4, WitherRun1);
        self.Colormod = self.Charmed ? V(0, 1, 0) : V(1, 1, 1);
    }

    internal static void WitherPain3(Ent self) { SetAnimofs(self, AnimWitherPain, 3, WitherPain4); self.Colormod = V(1, 0.8f, 0.8f); }
    internal static void WitherPain2(Ent self) { SetAnimofs(self, AnimWitherPain, 2, WitherPain3); self.Colormod = V(1, 0.6f, 0.6f); }
    internal static void WitherPain1(Ent self) { SetAnimofs(self, AnimWitherPain, 1, WitherPain2); }

    internal static void WitherDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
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
        PlaySound(self, ChVoice, "wither/death.wav", 1, AttnNorm);
        self.Solid = SolidNot;
        self.Skin = (self.Spawnflags & MonWitherFriendly) != 0 ? 2 : 0;
        McmonsterDie(self, null);
    }

    internal static void WitherPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        float r = Random();
        if (r < 0.25f)
            PlaySound(self, ChVoice, "wither/hurt1.wav", 1, AttnNorm);
        else if (r < 0.50f)
            PlaySound(self, ChVoice, "wither/hurt2.wav", 1, AttnNorm);
        else if (r < 0.75f)
            PlaySound(self, ChVoice, "wither/hurt3.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "wither/hurt4.wav", 1, AttnNorm);
        self.Colormod = V(1, 0.9f, 0.9f);
        self.PainFinished = Time + 1;
        WitherPain1(self);
    }

    internal static void WitherMissile(Ent self) { WitherFast1(self); }

    internal static void WitherTouch(Ent self, Ent toucher)
    {
        if (self.Health <= 0 || (self.Takedamage == 0))
            return;
        if (!DamageValidTarget(toucher, self))
            return;
        if (toucher.Takedamage != 0 && toucher.PainFinished < Time)
        {
            float ldmg = 60 * Random();
            TDamage(toucher, self, self, ldmg, DeathType.Wither);
        }
    }

    internal static void SpawnMonsterWither(Ent self) { MonsterStart(self, true, Monsters.Wither); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (Random() < 0.2f)
            actor.Spawnflags |= MonWitherFriendly;
        actor.Health = 1200;
        actor.ThStand = WitherStand1;
        actor.ThWalk = WitherWalk1;
        actor.ThRun = WitherRun1;
        actor.ThMissile = WitherMissile;
        actor.ThPain = WitherPain;
        actor.ThDie = WitherDie;
        actor.ResistCells = 0;
        actor.ResistShells = actor.ResistCells;
        actor.ResistRockets = 0;
        actor.ResistNails = actor.ResistRockets;
        if ((actor.Spawnflags & MonWitherFriendly) != 0)
            actor.Skin = 2;
        SetTouch(actor, WitherTouch);
        actor.Checkattack = WitherCheckAttack;
        return true;
    }
}
