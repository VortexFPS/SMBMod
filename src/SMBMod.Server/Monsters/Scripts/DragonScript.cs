#nullable disable warnings
// Converted from common/monsters/monster/dragon.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class DragonScript
{
    internal const int AnimDragonDrgfly01 = 1;
    internal const int AnimDragonDrgslh01 = 20;
    internal const int AnimDragonDrgfix1a = 43;
    internal const int AnimDragonDrgfix1b = 44;
    internal const int AnimDragonDrgfix1c = 45;
    internal const int AnimDragonDrgfix2a = 46;
    internal const int AnimDragonDrgfix2b = 47;
    internal const int AnimDragonDrgfix2c = 48;
    internal const int AnimDragonDrgfix3a = 49;
    internal const int AnimDragonDrgfix3b = 50;
    internal const int AnimDragonDrgfix3c = 51;
    internal const int AnimDragonDrgfix4a = 52;
    internal const int AnimDragonDrgfix4b = 53;
    internal const int AnimDragonDrgfix4c = 54;
    internal const int AnimDragonDrgfix5a = 55;
    internal const int AnimDragonDrgfix5b = 56;
    internal const int AnimDragonDrgfix5c = 57;
    internal const int AnimDragonDrgfix6a = 58;
    internal const int AnimDragonDrgfix6b = 59;
    internal const int AnimDragonDrgfix6c = 60;
    internal const int AnimDragonDrgfix6d = 61;
    internal const int AnimDragonDrgpan1a = 62;
    internal const int AnimDragonDrgpan1b = 63;
    internal const int AnimDragonDrgpan1c = 64;
    internal const int AnimDragonDrgpan2a = 65;
    internal const int AnimDragonDrgpan2b = 66;
    internal const int AnimDragonDrgpan2c = 67;
    internal const int AnimDragonDrgpan3a = 68;
    internal const int AnimDragonDrgpan3b = 69;
    internal const int AnimDragonDrgpan3c = 70;
    internal const int AnimDragonDrgpan4a = 71;
    internal const int AnimDragonDrgpan4b = 72;
    internal const int AnimDragonDrgpan4c = 73;
    internal const int AnimDragonDrgpan5a = 74;
    internal const int AnimDragonDrgpan5b = 75;
    internal const int AnimDragonDrgpan5c = 76;
    internal const int AnimDragonDrgpan6a = 77;
    internal const int AnimDragonDrgpan6b = 78;
    internal const int AnimDragonDrgpan6c = 79;
    internal const int AnimDragonDrgdth01 = 80;
    internal const int DdieFalling = 1;
    internal const int DdieStopped = 2;
    internal const int DdieExploded = 3;
    internal const int DtRoomA = 1;
    internal const int DtRoomB = 2;
    internal const int DtRoomC = 4;
    internal const int FirePlasma = 1;
    internal const int FireFireball = 2;

    internal static void DragonStopAttack(Ent self)
    {
        if (self.DragonAttacking == 0)
            return;
        self.AttackFinished = Time + (Random() * 2) + 4;
        self.AttackFinished = self.AttackFinished - Skill;
        self.DragonAttacking = 0;
    }

    internal static void DragonCheckAttack(Ent self)
    {
        if (self.DragonAttacking == 1)
            return;
        if (self.ThMissile is null)
            return;
        if (self.AttackFinished > Time)
            return;
        if (self.Enemy.Health < 0)
            self.Enemy = World;
        if ((self.Enemy.Flags & FlNotarget) != 0)
            return;
        if (!self.Enemy)
            FindTarget(self);
        else
        {
            MakeVectors(self.Angles);
            Vector3 vec = Normalize(self.Enemy.Origin - self.Origin);
            float dot = Dot(vec, v_forward);
            if (dot > 0.3f)
            {
                TraceLine(self.Origin, self.Enemy.Origin, 1, World);
                if (trace_fraction == 1)
                {
                    if (VLen(self.Enemy.Origin - self.Origin) < 350)
                    {
                        self.DragonAttacking = 1;
                        SetThink(self, DragonMelee1);
                        return;
                    }
                    else
                    {
                        self.DragonAttacking = 1;
                        SetThink(self, static e => e.StartMissile());
                    }
                }
            }
        }
    }

    internal static void DragonMove(Ent self, float dist)
    {
        if (self.Health < 1)
        {
            Delete(self);
            return;
        }
        if (self.DragonAttacking == 0)
            DragonCheckAttack(self);
        Ent oldEnemy = self.Enemy;
        Vector3 moveDir = Vector3.Zero;
        Vector3 moveAngles = Vector3.Zero;
        if (self.DragonAttacking == 0)
        {
            if (!self.Movetarget || IsPlayer(self.Movetarget))
                self.Movetarget = self.Enemy ? self.Enemy : World;
            moveDir = self.Movetarget.Origin - self.Origin;
            moveAngles = VecToAngles(moveDir);
            self.Enemy = self.Movetarget;
        }
        else
        {
            moveDir = self.Enemy.Origin - self.Origin;
            moveAngles = VecToAngles(moveDir);
        }
        float turnOffset = self.Angles.Y - moveAngles.Y;
        if (turnOffset != 0)
        {
            float turnOffset2 = 180 - self.Angles.Y;
            float leftTurn = AngleMods(moveAngles.Y + turnOffset2) - 180;
            float rightTurn = 180 - AngleMods(moveAngles.Y + turnOffset2);
            if (leftTurn < 0)
                leftTurn = 360;
            else if (rightTurn < 0)
                rightTurn = 360;
            self.YawSpeed = 10;
            if (rightTurn < 180)
            {
                if (self.YawSpeed < rightTurn)
                    self.Angles = self.Angles with { Y = self.Angles.Y - self.YawSpeed };
                else
                    self.Angles = self.Angles with { Y = moveAngles.Y };
                if (rightTurn > 5)
                {
                    self.Angles = self.Angles with { Z = self.Angles.Z + 5 };
                    if (self.Angles.Z > 30)
                        self.Angles = self.Angles with { Z = 30 };
                }
                turnOffset2 = rightTurn;
            }
            else
            {
                if (self.YawSpeed < rightTurn)
                    self.Angles = self.Angles with { Y = self.Angles.Y + self.YawSpeed };
                else
                    self.Angles = self.Angles with { Y = moveAngles.Y };
                if (leftTurn > 5)
                {
                    self.Angles = self.Angles with { Z = self.Angles.Z - 5 };
                    if (self.Angles.Z < -30)
                        self.Angles = self.Angles with { Z = -30 };
                }
                turnOffset2 = leftTurn;
            }
        }
        else if (self.Angles.Z != 0)
        {
            if (self.Angles.Z < -5)
                self.Angles = self.Angles with { Z = self.Angles.Z + 5 };
            else if (self.Angles.Z < 5)
                self.Angles = self.Angles with { Z = 0 };
            else if (self.Angles.Z > 5)
                self.Angles = self.Angles with { Z = self.Angles.Z - 5 };
        }
        if (moveDir.Z > 5)
            SetOrigin(self, self.Origin + V(0, 0, 5));
        else if (moveDir.Z < -5)
            SetOrigin(self, self.Origin - V(0, 0, 5));
        moveAngles = self.Origin;
        TWalkmove(self, self.Angles.Y, dist);
        if (moveAngles == self.Origin)
            TMovetogoal(self, dist);
        self.Enemy = oldEnemy;
    }

    internal static void DragonStand1(Ent self) { SetAnim(self, AnimDragonDrgfly01, DragonWalk1); }
    internal static void DragonAtkA3(Ent self) { SetAnim(self, AnimDragonDrgfix1c, DragonWalk5); DragonMove(self, 17); DragonStopAttack(self); }
    internal static void DragonAtkA2(Ent self) { SetAnim(self, AnimDragonDrgfix1b, DragonAtkA3); DragonMove(self, 17); DragonFireball(self); }
    internal static void DragonAtkA1(Ent self) { SetAnim(self, AnimDragonDrgfix1a, DragonAtkA2); DragonMove(self, 17); }
    internal static void DragonAtkB3(Ent self) { SetAnim(self, AnimDragonDrgfix2c, DragonWalk7); DragonMove(self, 17); DragonStopAttack(self); }
    internal static void DragonAtkB2(Ent self) { SetAnim(self, AnimDragonDrgfix2b, DragonAtkB3); DragonMove(self, 17); DragonFireball(self); }
    internal static void DragonAtkB1(Ent self) { SetAnim(self, AnimDragonDrgfix2a, DragonAtkB2); DragonMove(self, 17); }
    internal static void DragonAtkC3(Ent self) { SetAnim(self, AnimDragonDrgfix3c, DragonWalk9); DragonMove(self, 17); DragonStopAttack(self); }
    internal static void DragonAtkC2(Ent self) { SetAnim(self, AnimDragonDrgfix3b, DragonAtkC3); DragonMove(self, 17); DragonFireball(self); }
    internal static void DragonAtkC1(Ent self) { SetAnim(self, AnimDragonDrgfix3a, DragonAtkC2); DragonMove(self, 17); }
    internal static void DragonAtkD3(Ent self) { SetAnim(self, AnimDragonDrgfix4c, DragonWalk11); DragonMove(self, 17); DragonStopAttack(self); }
    internal static void DragonAtkD2(Ent self) { SetAnim(self, AnimDragonDrgfix4b, DragonAtkD3); DragonMove(self, 17); DragonFireball(self); }
    internal static void DragonAtkD1(Ent self) { SetAnim(self, AnimDragonDrgfix4a, DragonAtkD2); DragonMove(self, 17); }
    internal static void DragonAtkE3(Ent self) { SetAnim(self, AnimDragonDrgfix5c, DragonWalk13); DragonMove(self, 17); DragonStopAttack(self); }
    internal static void DragonAtkE2(Ent self) { SetAnim(self, AnimDragonDrgfix5b, DragonAtkE3); DragonMove(self, 17); DragonFireball(self); }
    internal static void DragonAtkE1(Ent self) { SetAnim(self, AnimDragonDrgfix5a, DragonAtkE2); DragonMove(self, 17); }
    internal static void DragonAtkF4(Ent self) { SetAnim(self, AnimDragonDrgfix6c, DragonWalk3); DragonMove(self, 17); DragonStopAttack(self); }
    internal static void DragonAtkF3(Ent self) { SetAnim(self, AnimDragonDrgfix6c, DragonAtkF4); DragonMove(self, 17); }
    internal static void DragonAtkF2(Ent self) { SetAnim(self, AnimDragonDrgfix6b, DragonAtkF3); DragonMove(self, 17); DragonFireball(self); }
    internal static void DragonAtkF1(Ent self) { SetAnim(self, AnimDragonDrgfix6a, DragonAtkF2); DragonMove(self, 17); }

    internal static void DragonWalk13(Ent self)
    {
        SetAnimofs(self, AnimDragonDrgfly01, 13, DragonWalk1);
        self.ThMissile = null;
        DragonMove(self, 17);
        self.DragonPainSequence = 1;
    }

    internal static void DragonWalk12(Ent self) { SetAnimofs(self, AnimDragonDrgfly01, 12, DragonWalk13); self.ThMissile = null; DragonMove(self, 17); }

    internal static void DragonWalk11(Ent self)
    {
        SetAnimofs(self, AnimDragonDrgfly01, 11, DragonWalk12);
        self.ThMissile = DragonAtkF1;
        DragonMove(self, 17);
        self.DragonPainSequence = 6;
    }

    internal static void DragonWalk10(Ent self) { SetAnimofs(self, AnimDragonDrgfly01, 10, DragonWalk11); self.ThMissile = null; DragonMove(self, 17); }

    internal static void DragonWalk9(Ent self)
    {
        SetAnimofs(self, AnimDragonDrgfly01, 9, DragonWalk10);
        self.ThMissile = DragonAtkE1;
        DragonMove(self, 17);
        self.DragonPainSequence = 5;
    }

    internal static void DragonWalk8(Ent self) { SetAnimofs(self, AnimDragonDrgfly01, 8, DragonWalk9); self.ThMissile = null; DragonMove(self, 17); }

    internal static void DragonWalk7(Ent self)
    {
        SetAnimofs(self, AnimDragonDrgfly01, 7, DragonWalk8);
        self.ThMissile = DragonAtkD1;
        DragonMove(self, 17);
        self.DragonPainSequence = 4;
    }

    internal static void DragonWalk6(Ent self) { SetAnimofs(self, AnimDragonDrgfly01, 6, DragonWalk7); self.ThMissile = null; DragonMove(self, 17); }

    internal static void DragonWalk5(Ent self)
    {
        SetAnimofs(self, AnimDragonDrgfly01, 5, DragonWalk6);
        self.ThMissile = DragonAtkC1;
        DragonMove(self, 17);
        self.DragonPainSequence = 3;
    }

    internal static void DragonWalk4(Ent self) { SetAnimofs(self, AnimDragonDrgfly01, 4, DragonWalk5); self.ThMissile = null; DragonMove(self, 17); }

    internal static void DragonWalk3(Ent self)
    {
        SetAnimofs(self, AnimDragonDrgfly01, 3, DragonWalk4);
        self.ThMissile = DragonAtkB1;
        DragonMove(self, 17);
        self.DragonPainSequence = 2;
    }

    internal static void DragonWalk2(Ent self) { SetAnimofs(self, AnimDragonDrgfly01, 2, DragonWalk3); self.ThMissile = null; DragonMove(self, 17); }

    internal static void DragonWalk1(Ent self)
    {
        SetAnim(self, AnimDragonDrgfly01, DragonWalk2);
        if (self.DragonAttacking != 0)
            DragonStopAttack(self);
        self.ThMissile = DragonAtkA1;
        self.DragonPainSequence = 1;
        DragonMove(self, 17);
        if (Random() < 0.2f)
            PlaySound(self, ChTriggerSingle, "dragon/active.wav", 0.6f, AttnIdle);
    }

    internal static void FireballTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (self.Owner.Monsterdef == Monsters.Dragon)
            TRadiusDamage(self, self.Owner, 90, self.Projectiledeathtype, self.Owner);
        else
            TRadiusDamage(self, self.Owner, 30, self.Projectiledeathtype, World);
        PlaySound(self, ChWeaponSingle, "weapons/r_exp3", 1, AttnNorm);
        TeExplosion2(self.Origin, 228, 5);
        Delete(self);
    }

    internal static Ent LaunchFireball(Ent self, Vector3 org, Vector3 dir)
    {
        self.Effects |= EfMuzzleflash;
        Ent fireball = SpawnEntity("fireball");
        fireball.Flags = FlProjectile;
        fireball.Owner = self;
        fireball.Realowner = self;
        SetMovetype(fireball, MovetypeFlymissile);
        fireball.Solid = SolidBbox;
        fireball.Projectiledeathtype = DeathType.Dragon;
        fireball.Clipgroup = self.Clipgroup;
        fireball.Classname = "fireball";
        SetModel(fireball, "progs/fireball.mdl");
        SetOrigin(fireball, org);
        SetSize(fireball, Vector3.Zero, Vector3.Zero);
        float fireSpeed = Random() * 300 + 900;
        fireball.Velocity = dir * fireSpeed;
        fireball.Avelocity = V(0, 0, 300);
        fireball.Angles = VecToAngles(fireball.Velocity);
        fireball.Enemy = self.Enemy;
        SetTouch(fireball, FireballTouch);
        fireball.Nextthink = Time + 6;
        SetThink(fireball, Delete);
        Push(Lists.Projectiles, fireball);
        return fireball;
    }

    internal static void DragonFireball(Ent self)
    {
        PlaySound(self, ChTriggerSingle, "dragon/attack.wav", 1, AttnNorm);
        MakeVectors(self.Angles);
        Vector3 org = self.Origin + v_forward * 112 + v_up * 32;
        float fireCount = 0f;
        float fireType = 0f;
        if (Random() > 0.66f)
        {
            fireCount = 1;
            if (Skill > 1)
                fireCount = 2;
            fireType = FirePlasma;
        }
        else
        {
            fireType = FireFireball;
            fireCount = Random() * Skill;
            fireCount = Rint(fireCount) + 1;
        }
        while (fireCount > 0)
        {
            float distortion = (Random() - 0.5f) * 0.25f;
            Vector3 dir = Normalize(self.Enemy.Origin - org);
            MakeVectors(dir);
            dir = dir + v_right * distortion;
            if (fireType == FireFireball)
            {
                Ent newmis = LaunchFireball(self, org, dir);
                CsqcProjectile(newmis, true, QuakeProjectileId.Lavaball, true);
            }
            else
            {
                Ent newmis = LaunchPlasma(self, org, dir);
                CsqcProjectile(newmis, true, QuakeProjectileId.Plasma, true);
            }
            fireCount = fireCount - 1;
        }
    }

    internal static void DragonTailTouch(Ent self, Ent toucher)
    {
        if (!self.Enemy)
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        AiCharge(self, 10);
        Vector3 delta = self.Enemy.Origin - self.Origin;
        float tailDamage = VLen(delta);
        if (VLen(delta) > 150)
            return;
        tailDamage = (Random() * 30) + 30;
        TDamage(self.Enemy, self, self, tailDamage, DeathType.Dragon);
    }

    internal static void DragonTail(Ent self)
    {
        if (!self.Enemy)
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        DragonMove(self, 10);
        Vector3 dir = self.Enemy.Origin - self.Origin;
        if (VLen(dir) < 250)
        {
            TDamage(self.Enemy, self, self, 30, DeathType.Dragon);
            dir = Normalize(dir);
            self.Enemy.Velocity = dir * 500;
            self.Enemy.Velocity = self.Enemy.Velocity with { Z = 350 };
        }
        DragonStopAttack(self);
    }

    internal static void DragonMelee13(Ent self) { SetAnimofs(self, AnimDragonDrgslh01, 13, DragonWalk1); DragonMove(self, 10); }
    internal static void DragonMelee12(Ent self) { SetAnimofs(self, AnimDragonDrgslh01, 12, DragonMelee13); DragonMove(self, 10); }
    internal static void DragonMelee11(Ent self) { SetAnimofs(self, AnimDragonDrgslh01, 11, DragonMelee12); DragonMove(self, 10); }
    internal static void DragonMelee10(Ent self) { SetAnimofs(self, AnimDragonDrgslh01, 10, DragonMelee11); DragonTail(self); }
    internal static void DragonMelee9(Ent self) { SetAnimofs(self, AnimDragonDrgslh01, 9, DragonMelee10); DragonMove(self, 12); }
    internal static void DragonMelee8(Ent self) { SetAnimofs(self, AnimDragonDrgslh01, 8, DragonMelee9); DragonMove(self, 12); }
    internal static void DragonMelee7(Ent self) { SetAnimofs(self, AnimDragonDrgslh01, 7, DragonMelee8); DragonMove(self, 12); }
    internal static void DragonMelee6(Ent self) { SetAnimofs(self, AnimDragonDrgslh01, 6, DragonMelee7); DragonMove(self, 12); }
    internal static void DragonMelee5(Ent self) { SetAnimofs(self, AnimDragonDrgslh01, 5, DragonMelee6); DragonMove(self, 12); }
    internal static void DragonMelee4(Ent self) { SetAnimofs(self, AnimDragonDrgslh01, 4, DragonMelee5); DragonMove(self, 12); }
    internal static void DragonMelee3(Ent self) { SetAnimofs(self, AnimDragonDrgslh01, 3, DragonMelee4); DragonMove(self, 12); }
    internal static void DragonMelee2(Ent self) { SetAnimofs(self, AnimDragonDrgslh01, 2, DragonMelee3); DragonMove(self, 12); }
    internal static void DragonMelee1(Ent self) { SetAnimofs(self, AnimDragonDrgslh01, 1, DragonMelee2); DragonMove(self, 12); }
    internal static void DragonPainA3(Ent self) { SetAnim(self, AnimDragonDrgpan1c, DragonWalk5); DragonMove(self, 12); }
    internal static void DragonPainA2(Ent self) { SetAnim(self, AnimDragonDrgpan1b, DragonPainA3); DragonMove(self, 12); }
    internal static void DragonPainA1(Ent self) { SetAnim(self, AnimDragonDrgpan1a, DragonPainA2); DragonMove(self, 12); }
    internal static void DragonPainB3(Ent self) { SetAnim(self, AnimDragonDrgpan2c, DragonWalk7); DragonMove(self, 12); }
    internal static void DragonPainB2(Ent self) { SetAnim(self, AnimDragonDrgpan2b, DragonPainB3); DragonMove(self, 12); }
    internal static void DragonPainB1(Ent self) { SetAnim(self, AnimDragonDrgpan2a, DragonPainB2); DragonMove(self, 12); }
    internal static void DragonPainC3(Ent self) { SetAnim(self, AnimDragonDrgpan3c, DragonWalk9); DragonMove(self, 12); }
    internal static void DragonPainC2(Ent self) { SetAnim(self, AnimDragonDrgpan3b, DragonPainC3); DragonMove(self, 12); }
    internal static void DragonPainC1(Ent self) { SetAnim(self, AnimDragonDrgpan3a, DragonPainC2); DragonMove(self, 12); }
    internal static void DragonPainD3(Ent self) { SetAnim(self, AnimDragonDrgpan4c, DragonWalk11); DragonMove(self, 12); }
    internal static void DragonPainD2(Ent self) { SetAnim(self, AnimDragonDrgpan4b, DragonPainD3); DragonMove(self, 12); }
    internal static void DragonPainD1(Ent self) { SetAnim(self, AnimDragonDrgpan4a, DragonPainD2); DragonMove(self, 12); }
    internal static void DragonPainE3(Ent self) { SetAnim(self, AnimDragonDrgpan5c, DragonWalk13); DragonMove(self, 12); }
    internal static void DragonPainE2(Ent self) { SetAnim(self, AnimDragonDrgpan5b, DragonPainE3); DragonMove(self, 12); }
    internal static void DragonPainE1(Ent self) { SetAnim(self, AnimDragonDrgpan5a, DragonPainE2); DragonMove(self, 12); }
    internal static void DragonPainF3(Ent self) { SetAnim(self, AnimDragonDrgpan6c, DragonWalk2); DragonMove(self, 12); }
    internal static void DragonPainF2(Ent self) { SetAnim(self, AnimDragonDrgpan6b, DragonPainF3); DragonMove(self, 12); }
    internal static void DragonPainF1(Ent self) { SetAnim(self, AnimDragonDrgpan6a, DragonPainF2); DragonMove(self, 12); }

    internal static void DragonPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        float r = Random();
        if (r < 0.25f)
        {
            DragonStopAttack(self);
            PlaySound(self, ChTriggerSingle, "dragon/pain.wav", 1, AttnNorm);
            self.PainFinished = Time + 2;
            if (self.DragonPainSequence == 1)
                SetThink(self, DragonPainA1);
            else if (self.DragonPainSequence == 2)
                SetThink(self, DragonPainF1);
            else if (self.DragonPainSequence == 3)
                SetThink(self, DragonPainE1);
            else if (self.DragonPainSequence == 4)
                SetThink(self, DragonPainD1);
            else if (self.DragonPainSequence == 5)
                SetThink(self, DragonPainC1);
            else if (self.DragonPainSequence == 6)
                SetThink(self, DragonPainB1);
        }
    }

    internal static void DragonBoom2(Ent self)
    {
        self.Velocity = self.DragonLastVelocity;
        ViolentDeath(self, 15);
        self.Target = "dragondoor";
        SubUseTargets(self, World, World);
        Delete(self);
    }

    internal static void DragonBoom1(Ent self)
    {
        if (self.DragonDeathState > DdieStopped)
            return;
        self.DragonDeathState = DdieExploded;
        ThrowGib(self, self, "progs/drggib01.mdl", -100);
        ThrowGib(self, self, "progs/drggib02.mdl", -100);
        ThrowGib(self, self, "progs/drggib03.mdl", -100);
        PlaySound(self, ChPlayer, "player/udeath.wav", 1, AttnBoss);
        SetThink(self, DragonBoom2);
        self.Nextthink = Time + 0.1f;
        self.Solid = SolidNot;
    }

    internal static void DragonExplode(Ent self)
    {
        if (self.DragonDeathState > DdieFalling)
            return;
        if (VLen(self.Velocity) < 100 || (self.Flags & FlInwater) != 0)
        {
            self.DragonDeathState = DdieStopped;
            DragonBoom1(self);
        }
        else
        {
            MakeVectors(self.Angles);
            self.Velocity = self.Velocity - 40 * v_up;
            self.DragonLastVelocity = self.Velocity;
        }
    }

    internal static void DragonSquish(Ent self, Ent toucher)
    {
        if (IsPlayer(toucher))
        {
            self.Classname = "monster_dragon_dead";
            TDamage(toucher, self, self, 200, DeathType.DragonCrush);
        }
        if (!toucher)
        {
            self.Velocity = Vector3.Zero;
            DragonExplode(self);
        }
    }

    internal static void DragonDeath21(Ent self)
    {
        SetAnimofs(self, AnimDragonDrgdth01, 21, DragonDeath21);
        ViolentDeath(self, 39);
        self.Target = "dragondoor";
        SubUseTargets(self, World, World);
        Delete(self);
    }

    internal static void DragonDeath20(Ent self) { SetAnimofs(self, AnimDragonDrgdth01, 20, DragonDeath21); DragonExplode(self); }
    internal static void DragonDeath19(Ent self) { SetAnimofs(self, AnimDragonDrgdth01, 19, DragonDeath20); DragonExplode(self); }
    internal static void DragonDeath18(Ent self) { SetAnimofs(self, AnimDragonDrgdth01, 18, DragonDeath19); DragonExplode(self); }
    internal static void DragonDeath17(Ent self) { SetAnimofs(self, AnimDragonDrgdth01, 17, DragonDeath18); DragonExplode(self); }
    internal static void DragonDeath16(Ent self) { SetAnimofs(self, AnimDragonDrgdth01, 16, DragonDeath17); DragonExplode(self); }
    internal static void DragonDeath15(Ent self) { SetAnimofs(self, AnimDragonDrgdth01, 15, DragonDeath16); DragonExplode(self); }
    internal static void DragonDeath14(Ent self) { SetAnimofs(self, AnimDragonDrgdth01, 14, DragonDeath15); DragonExplode(self); }
    internal static void DragonDeath13(Ent self) { SetAnimofs(self, AnimDragonDrgdth01, 13, DragonDeath14); DragonExplode(self); }
    internal static void DragonDeath12(Ent self) { SetAnimofs(self, AnimDragonDrgdth01, 12, DragonDeath13); DragonExplode(self); }
    internal static void DragonDeath11(Ent self) { SetAnimofs(self, AnimDragonDrgdth01, 11, DragonDeath12); DragonExplode(self); }
    internal static void DragonDeath10(Ent self) { SetAnimofs(self, AnimDragonDrgdth01, 10, DragonDeath11); DragonExplode(self); }
    internal static void DragonDeath9(Ent self) { SetAnimofs(self, AnimDragonDrgdth01, 9, DragonDeath10); DragonExplode(self); }
    internal static void DragonDeath8(Ent self) { SetAnimofs(self, AnimDragonDrgdth01, 8, DragonDeath9); DragonExplode(self); }
    internal static void DragonDeath7(Ent self) { SetAnimofs(self, AnimDragonDrgdth01, 7, DragonDeath8); DragonExplode(self); }
    internal static void DragonDeath6(Ent self) { SetAnimofs(self, AnimDragonDrgdth01, 6, DragonDeath7); DragonExplode(self); }
    internal static void DragonDeath5(Ent self) { SetAnimofs(self, AnimDragonDrgdth01, 5, DragonDeath6); DragonExplode(self); }
    internal static void DragonDeath4(Ent self) { SetAnimofs(self, AnimDragonDrgdth01, 4, DragonDeath5); DragonExplode(self); }
    internal static void DragonDeath3(Ent self) { SetAnimofs(self, AnimDragonDrgdth01, 3, DragonDeath4); DragonExplode(self); }
    internal static void DragonDeath2(Ent self) { SetAnimofs(self, AnimDragonDrgdth01, 2, DragonDeath3); DragonExplode(self); }

    internal static void DragonDeath1(Ent self)
    {
        SetAnim(self, AnimDragonDrgdth01, DragonDeath2);
        if (self.DragonDeathState > 0)
            return;
        self.DragonDeathState = DdieFalling;
        self.Use = null;
        self.Gravity = 0.25f;
        SetMovetype(self, MovetypeToss);
        MakeVectors(self.Angles);
        self.Velocity = 300 * v_forward - 40 * v_up;
        UnsetOnGround(self);
        SetSize(self, HullMin, HullMax);
        SetTouch(self, DragonSquish);
        PlaySound(self, ChTriggerSingle, "dragon/death.wav", 1, AttnBoss);
        self.DragonAttacking = 0;
    }

    internal static void DragonDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                DragonBoom1(self);
                goto default;
            default:
                self.Target = "dragondoor";
                SubUseTargets(self, World, World);
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        DragonDeath1(self);
    }

    internal static void DragonUse(Ent self, Ent actor, Ent trigger)
    {
        if (self.Health < 1)
        {
            self.Use = null;
            return;
        }
        self.ThStand = DragonWalk1;
        self.ThWalk = DragonWalk1;
        SetThink(self, DragonWalk1);
        self.Nextthink = Time + 0.1f;
    }

    internal static void DragonActivate(Ent self)
    {
        if (self.Target.Length != 0)
        {
            self.Movetarget = Find(World, static e => e.Targetname, self.Target);
            self.Goalentity = self.Movetarget;
        }
        if (self.Targetname.Length != 0)
            self.Use = DragonUse;
        else
            DragonUse(self, World, World);
    }

    internal static void SpawnMonsterDragon(Ent self)
    {
        if (Deathmatch != 0)
        {
            Delete(self);
            return;
        }
        MonsterStart(self, true, Monsters.Dragon);
    }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Classname = "monster_dragon";
        actor.DragonInRoom = DtRoomA;
        actor.DragonInTransit = 0;
        actor.DragonAttacking = 0;
        actor.PlayerInRoom = DtRoomA;
        actor.PlayerInTransit = 0;
        actor.Gibhealth = -200;
        actor.ThStand = DragonActivate;
        actor.ThWalk = DragonActivate;
        actor.ThRun = DragonWalk1;
        actor.ThPain = DragonPain;
        actor.ThDie = DragonDie;
        actor.DragonPainSequence = 1;
        actor.Health = 2000 + (500 * Skill);
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "dragon/see.wav", 1, AttnNorm);
        return true;
    }

    internal static void SpawnTriggerDragon(Ent self) { Delete(self); }

    internal static void DragonCornerTouch(Ent self, Ent toucher)
    {
        if (toucher.Movetarget != self)
            return;
        if (toucher.Monsterdef != Monsters.Dragon)
            return;
        if (toucher.DragonDeathState > 0)
            return;
        toucher.Movetarget = Find(World, static e => e.Targetname, self.Target);
        toucher.Goalentity = toucher.Movetarget;
        toucher.Target = self.Target;
        if (!toucher.Movetarget)
            ObjError(self, "dragon_corner: no target found");
    }

    internal static void SpawnDragonCorner(Ent self)
    {
        if (self.Targetname.Length == 0)
            ObjError(self, "dragon_corner: no targetname");
        self.Solid = SolidTrigger;
        SetMovetype(self, MovetypeNone);
        SetTouch(self, DragonCornerTouch);
        self.Modelindex = 0;
        self.Model = "";
        SetSize(self, V(-16, -16, -16), V(16, 16, 16));
    }
}
