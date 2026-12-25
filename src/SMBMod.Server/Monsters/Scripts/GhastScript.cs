#nullable disable warnings
// Converted from common/monsters/monster/ghast.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class GhastScript
{
    internal const int AnimGhast = 0;
    internal const int AnimGhastFly = 1;

    internal static bool GhastCheckAttack(Ent self)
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
                GhastRun1(self);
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
                GhastRun1(self);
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
                GhastRun1(self);
            }
        }
        else
        {
            if (self.Health <= (self.MaxHealth * 0.5f))
            {
                if (self.AttackState != AsDodging)
                {
                    self.AttackState = AsDodging;
                    GhastSide1(self);
                }
            }
            else
            {
                if (self.AttackState != AsSliding)
                {
                    self.AttackState = AsSliding;
                    GhastSide1(self);
                }
            }
        }
        return false;
    }

    internal static void GhastAttackFinished(Ent self)
    {
        self.Skin = 0;
        if (self.EnemyRange >= RangeMid || !self.EnemyVisible)
        {
            self.AttackState = AsStraight;
            SetThink(self, GhastRun1);
        }
        else
        {
            self.AttackState = AsSliding;
            SetThink(self, GhastSide1);
        }
    }

    internal static void GhastFireballTouch(Ent self, Ent toucher)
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
            if (toucher.Monsterdef == Monsters.Ghast && toucher.Owner.Monsterdef != Monsters.Ghast)
                damg *= 10;
            TDamage(toucher, self, self.Owner, damg, self.Projectiledeathtype);
        }
        float r = Random();
        if (r < 0.25f)
            PlaySound(self, ChShots, "ghast/explode1.wav", 1, AttnNorm);
        else if (r < 0.50f)
            PlaySound(self, ChShots, "ghast/explode2.wav", 1, AttnNorm);
        else if (r < 0.75f)
            PlaySound(self, ChShots, "ghast/explode3.wav", 1, AttnNorm);
        else
            PlaySound(self, ChShots, "ghast/explode4.wav", 1, AttnNorm);
        Ent ignore = toucher ? toucher : self.Owner;
        TRadiusDamage(self, self.Owner, 60, self.Projectiledeathtype, ignore);
        TeExplosion2(self.Origin, 3, 10);
        Delete(self);
    }

    internal static void GhastFastFire(Ent self)
    {
        if (self.Owner && self.Owner.Health > 0)
        {
            self.Owner.Effects |= EfMuzzleflash;
            FixedMakeVectors(self.Enemy.Angles);
            Vector3 dst = self.Enemy.Origin - 13 * self.Movedir;
            Vector3 vec = Normalize(dst - self.Origin);
            PlaySound(self.Owner, ChWeaponSingle, "ghast/fireball4.wav", 1, AttnNorm);
            Ent newmis = LaunchSpike(self, self.Origin, vec);
            newmis.Projectiledeathtype = DeathType.Ghast;
            newmis.Velocity = vec * 400;
            newmis.Owner = self.Owner;
            SetTouch(newmis, GhastFireballTouch);
            newmis.Classname = "ghast_fireball";
            SetSize(newmis, Vector3.Zero, Vector3.Zero);
            CsqcProjectile(newmis, true, QuakeProjectileId.Lavaball, true);
        }
        Delete(self);
    }

    internal static void GhastStartFast(Ent self)
    {
        PlaySound(self, ChWeaponSingle, "ghast/charge.wav", 1, AttnNorm);
        self.VAngle = self.Angles;
        FixedMakeVectors(self.Angles);
        Ent missile = SpawnEntity();
        missile.Owner = self;
        missile.Nextthink = Time + 0.6f;
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, self.Origin + V(0, 0, 8));
        missile.Enemy = self.Enemy;
        missile.Nextthink = Time + 0.35f;
        SetThink(missile, GhastFastFire);
        missile.Movedir = v_right;
    }

    internal static void GhastIdleSound(Ent self)
    {
        if (self.Waitmin < Time)
        {
            self.Waitmin = Time + 2 + (Random() * 3);
            float r = Floor(Random() * 7) + 1;
            switch (r)
            {
                default:
                case 1:
                    PlaySound(self, ChVoice, "ghast/moan1.wav", 1, 0.5f);
                    break;
                case 2:
                    PlaySound(self, ChVoice, "ghast/moan2.wav", 1, 0.5f);
                    break;
                case 3:
                    PlaySound(self, ChVoice, "ghast/moan3.wav", 1, 0.5f);
                    break;
                case 4:
                    PlaySound(self, ChVoice, "ghast/moan4.wav", 1, 0.5f);
                    break;
                case 5:
                    PlaySound(self, ChVoice, "ghast/moan5.wav", 1, 0.5f);
                    break;
                case 6:
                    PlaySound(self, ChVoice, "ghast/moan6.wav", 1, 0.5f);
                    break;
                case 7:
                    PlaySound(self, ChVoice, "ghast/moan7.wav", 1, 0.5f);
                    break;
            }
        }
    }

    internal static void GhastStand8(Ent self) { SetAnimofs(self, AnimGhastFly, 2, GhastStand1); AiStand(self); }
    internal static void GhastStand7(Ent self) { SetAnimofs(self, AnimGhastFly, 1, GhastStand8); AiStand(self); }
    internal static void GhastStand6(Ent self) { SetAnimofs(self, AnimGhastFly, 2, GhastStand7); AiStand(self); }
    internal static void GhastStand5(Ent self) { SetAnimofs(self, AnimGhastFly, 3, GhastStand6); AiStand(self); }
    internal static void GhastStand4(Ent self) { SetAnimofs(self, AnimGhastFly, 4, GhastStand5); AiStand(self); }
    internal static void GhastStand3(Ent self) { SetAnimofs(self, AnimGhastFly, 3, GhastStand4); AiStand(self); }
    internal static void GhastStand2(Ent self) { SetAnimofs(self, AnimGhastFly, 2, GhastStand3); AiStand(self); }
    internal static void GhastStand1(Ent self) { SetAnimofs(self, AnimGhastFly, 1, GhastStand2); AiStand(self); GhastIdleSound(self); }
    internal static void GhastWalk8(Ent self) { SetAnimofs(self, AnimGhastFly, 1, GhastWalk1); AiWalk(self, 8); }
    internal static void GhastWalk7(Ent self) { SetAnimofs(self, AnimGhastFly, 2, GhastWalk8); AiWalk(self, 8); }
    internal static void GhastWalk6(Ent self) { SetAnimofs(self, AnimGhastFly, 3, GhastWalk7); AiWalk(self, 8); }
    internal static void GhastWalk5(Ent self) { SetAnimofs(self, AnimGhastFly, 4, GhastWalk6); AiWalk(self, 8); }
    internal static void GhastWalk4(Ent self) { SetAnimofs(self, AnimGhastFly, 4, GhastWalk5); AiWalk(self, 8); }
    internal static void GhastWalk3(Ent self) { SetAnimofs(self, AnimGhastFly, 3, GhastWalk4); AiWalk(self, 8); }
    internal static void GhastWalk2(Ent self) { SetAnimofs(self, AnimGhastFly, 2, GhastWalk3); AiWalk(self, 8); }
    internal static void GhastWalk1(Ent self) { SetAnimofs(self, AnimGhastFly, 1, GhastWalk2); AiWalk(self, 8); GhastIdleSound(self); }
    internal static void GhastSide8(Ent self) { SetAnimofs(self, AnimGhastFly, 1, GhastSide1); AiRun(self, 8); }
    internal static void GhastSide7(Ent self) { SetAnimofs(self, AnimGhastFly, 2, GhastSide8); AiRun(self, 8); }
    internal static void GhastSide6(Ent self) { SetAnimofs(self, AnimGhastFly, 3, GhastSide7); AiRun(self, 8); }
    internal static void GhastSide5(Ent self) { SetAnimofs(self, AnimGhastFly, 4, GhastSide6); AiRun(self, 8); }
    internal static void GhastSide4(Ent self) { SetAnimofs(self, AnimGhastFly, 4, GhastSide5); AiRun(self, 8); }
    internal static void GhastSide3(Ent self) { SetAnimofs(self, AnimGhastFly, 3, GhastSide4); AiRun(self, 8); }
    internal static void GhastSide2(Ent self) { SetAnimofs(self, AnimGhastFly, 2, GhastSide3); AiRun(self, 8); }
    internal static void GhastSide1(Ent self) { SetAnimofs(self, AnimGhastFly, 1, GhastSide2); AiRun(self, 8); GhastIdleSound(self); }
    internal static void GhastRun14(Ent self) { SetAnimofs(self, AnimGhastFly, 2, GhastRun1); AiRun(self, 16); }
    internal static void GhastRun13(Ent self) { SetAnimofs(self, AnimGhastFly, 1, GhastRun14); AiRun(self, 16); }
    internal static void GhastRun12(Ent self) { SetAnimofs(self, AnimGhastFly, 2, GhastRun13); AiRun(self, 16); }
    internal static void GhastRun11(Ent self) { SetAnimofs(self, AnimGhastFly, 3, GhastRun12); AiRun(self, 16); }
    internal static void GhastRun10(Ent self) { SetAnimofs(self, AnimGhastFly, 4, GhastRun11); AiRun(self, 16); }
    internal static void GhastRun9(Ent self) { SetAnimofs(self, AnimGhastFly, 3, GhastRun10); AiRun(self, 16); }
    internal static void GhastRun8(Ent self) { SetAnimofs(self, AnimGhastFly, 2, GhastRun9); AiRun(self, 16); }
    internal static void GhastRun7(Ent self) { SetAnimofs(self, AnimGhastFly, 1, GhastRun8); AiRun(self, 16); }
    internal static void GhastRun6(Ent self) { SetAnimofs(self, AnimGhastFly, 2, GhastRun7); AiRun(self, 16); }
    internal static void GhastRun5(Ent self) { SetAnimofs(self, AnimGhastFly, 3, GhastRun6); AiRun(self, 16); }
    internal static void GhastRun4(Ent self) { SetAnimofs(self, AnimGhastFly, 4, GhastRun5); AiRun(self, 16); }
    internal static void GhastRun3(Ent self) { SetAnimofs(self, AnimGhastFly, 3, GhastRun4); AiRun(self, 16); }
    internal static void GhastRun2(Ent self) { SetAnimofs(self, AnimGhastFly, 2, GhastRun3); AiRun(self, 16); }
    internal static void GhastRun1(Ent self) { SetAnimofs(self, AnimGhastFly, 1, GhastRun2); AiRun(self, 16); GhastIdleSound(self); }

    internal static void GhastFast10(Ent self)
    {
        SetAnimofs(self, AnimGhastFly, 2, GhastRun1);
        AiFace(self);
        self.AttackFinished = Time + 2;
        GhastAttackFinished(self);
    }

    internal static void GhastFast9(Ent self) { SetAnimofs(self, AnimGhastFly, 3, GhastFast10); AiFace(self); }
    internal static void GhastFast8(Ent self) { SetAnimofs(self, AnimGhastFly, 2, GhastFast9); AiFace(self); }
    internal static void GhastFast7(Ent self) { SetAnimofs(self, AnimGhastFly, 1, GhastFast8); AiFace(self); }
    internal static void GhastFast6(Ent self) { SetAnimofs(self, AnimGhastFly, 2, GhastFast7); AiFace(self); }
    internal static void GhastFast5(Ent self) { SetAnimofs(self, AnimGhastFly, 3, GhastFast6); AiFace(self); }
    internal static void GhastFast4(Ent self) { SetAnimofs(self, AnimGhastFly, 4, GhastFast5); AiFace(self); }
    internal static void GhastFast3(Ent self) { SetAnimofs(self, AnimGhastFly, 3, GhastFast4); AiFace(self); }
    internal static void GhastFast2(Ent self) { SetAnimofs(self, AnimGhastFly, 2, GhastFast3); AiFace(self); }
    internal static void GhastFast1(Ent self) { SetAnimofs(self, AnimGhastFly, 1, GhastFast2); AiFace(self); self.Skin = 1; GhastStartFast(self); }
    internal static void GhastPain4(Ent self) { SetAnim(self, AnimGhast, GhastRun1); self.Colormod = self.Charmed ? V(0, 1, 0) : V(1, 1, 1); }
    internal static void GhastPain3(Ent self) { SetAnim(self, AnimGhast, GhastPain4); self.Colormod = V(1, 0.8f, 0.8f); }
    internal static void GhastPain2(Ent self) { SetAnim(self, AnimGhast, GhastPain3); self.Colormod = V(1, 0.6f, 0.6f); }
    internal static void GhastPain1(Ent self) { SetAnim(self, AnimGhast, GhastPain2); }

    internal static void GhastDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        PlaySound(self, ChVoice, "ghast/death.wav", 1, AttnNorm);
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
        self.Solid = SolidNot;
        McmonsterDie(self, null);
    }

    internal static void GhastPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        float r = Random();
        if (r < 0.2f)
            PlaySound(self, ChVoice, "ghast/scream1.wav", 1, AttnNorm);
        else if (r < 0.4f)
            PlaySound(self, ChVoice, "ghast/scream2.wav", 1, AttnNorm);
        else if (r < 0.6f)
            PlaySound(self, ChVoice, "ghast/scream3.wav", 1, AttnNorm);
        else if (r < 0.8f)
            PlaySound(self, ChVoice, "ghast/scream4.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "ghast/scream5.wav", 1, AttnNorm);
        self.Colormod = V(1, 0.9f, 0.9f);
        self.PainFinished = Time + 1;
        GhastPain1(self);
    }

    internal static void GhastMissile(Ent self) { GhastFast1(self); }
    internal static void SpawnMonsterGhast(Ent self) { MonsterStart(self, true, Monsters.Ghast); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Skin = 0;
        actor.Health = 80;
        actor.ThStand = GhastStand1;
        actor.ThWalk = GhastWalk1;
        actor.ThRun = GhastRun1;
        actor.ThMissile = GhastMissile;
        actor.ThPain = GhastPain;
        actor.ThDie = GhastDie;
        actor.Checkattack = GhastCheckAttack;
        return true;
    }
}
