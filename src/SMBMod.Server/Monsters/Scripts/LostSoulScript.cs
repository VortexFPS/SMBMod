#nullable disable warnings
// Converted from common/monsters/monster/lost_soul.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class LostSoulScript
{
    internal const int AnimLostIdle = 0;
    internal const int AnimLostIdleB = 6;
    internal const int AnimLostIdleF = 12;
    internal const int AnimLostIdleleft = 18;
    internal const int AnimLostIdleright = 24;
    internal const int AnimLostIdleturnl = 30;
    internal const int AnimLostIdleturnr = 36;
    internal const int AnimLostCharge = 42;
    internal const int AnimLostChew = 48;
    internal const int AnimLostPain = 54;
    internal const int AnimLostGrow = 66;
    internal const int LostIdle = 0;
    internal const int LostIdleb = 1;
    internal const int LostIdlef = 2;
    internal const int LostIdleleft = 3;
    internal const int LostIdleright = 4;
    internal const int LostTurnleft = 5;
    internal const int LostTurnright = 6;
    internal const int LostCharge = 7;
    internal const int LostMelee = 8;
    internal const int LostPainb = 9;
    internal const int LostPainf = 10;
    internal const int LostAnimblock = 6;
    internal const int LostStateStand = 2;
    internal const int LostStateWalk = 4;
    internal const int LostStateGuard = 3;
    internal const int LostStateRun = 5;
    internal const int LostStatePain = 6;

    internal static void LostUpdate(Ent self, float fstate)
    {
        if (self.Health < 1)
            return;
        if (self.State == LostStateRun && Random() > 0.8f)
            PlaySound(self, ChVoice, ((Random() > 0.5f) ? "lostsoul/idle1.wav" : "lostsoul/idle2.wav"), 1, AttnIdle);
        if (self.TLength < Time)
        {
            TeExplosion2(self.Origin + V(0, 0, 12), self.State, 1);
            self.TLength = Time + 0.2f;
            self.Exactskin += 1;
            if (self.Exactskin > 5)
                self.Exactskin = 0;
            self.Skin = self.Exactskin;
        }
        if (self.State == LostStateStand || self.State == LostStateGuard)
        {
            if (self.Velocity.X == 0 && self.Velocity.Y == 0)
            {
                if (self.AttackTimer < Time)
                {
                    self.AttackTimer = Time + 1;
                    if (self.LostsoulBob < 1)
                        self.LostsoulBob = 1;
                    else
                        self.LostsoulBob = -1;
                    self.Velocity = self.Velocity with { Z = 2 * self.LostsoulBob };
                }
            }
            else
            {
                self.Velocity = self.Velocity * self.Velocityfriction;
                if (self.Velocity.X > -5 && self.Velocity.X < 5)
                    self.Velocity = self.Velocity with { X = 0 };
                if (self.Velocity.Y > -5 && self.Velocity.Y < 5)
                    self.Velocity = self.Velocity with { Y = 0 };
                if (self.Velocity.Z > -5 && self.Velocity.Z < 5)
                    self.Velocity = self.Velocity with { Z = 0 };
            }
        }
        if (self.State == LostStateGuard)
        {
            if (self.Meleeattack < Time)
            {
                self.Meleeattack = Time + 4 + (Random() + Random() + Random() * 4);
                if (Random() < 0.5f)
                    self.Lefty = 1;
                else
                    self.Lefty = -1;
                self.Avelocity = Vector3.Zero;
                self.Avelocity = self.Avelocity with { Y = self.Lefty * 50 };
                self.AttackSidestep = 0;
                self.AttackSidedeny = Rint(4 + Random() * 4);
            }
            self.AttackSidestep += 1;
            if (self.AttackSidestep > self.AttackSidedeny)
                self.Avelocity = Vector3.Zero;
            else
                self.Avelocity = self.Avelocity with { Y = self.Avelocity.Y * 1.25f };
            if (self.Lostenemy && self.Losttimer < Time && self.Losttimer != -1)
            {
                self.Losttimer = -1;
                if (self.Lostenemy.Health < 1)
                    self.Lostenemy = World;
                else
                {
                    self.Enemy = self.Lostenemy;
                    self.State = LostStateRun;
                    HuntTarget(self);
                }
            }
        }
        if (self.State == LostStateStand || self.State == LostStateWalk)
        {
            if (self.Count == 0 && self.Idlereverse != 0)
            {
                if (self.Idlebusy == LostTurnleft || self.Idlebusy == LostTurnright)
                {
                    self.Idlebusy = LostIdle;
                    self.Idlereverse = 0;
                    self.Waitmin = Time + 2 + Random() * 4;
                }
            }
            else if (self.Count == LostAnimblock - 1 && self.Idlereverse == 0)
            {
                if (self.State == LostStateWalk)
                {
                    if (self.Idlebusy == LostIdleleft)
                    {
                        self.Idlebusy = LostTurnleft;
                        self.Idlereverse = 1;
                    }
                    else if (self.Idlebusy == LostIdleright)
                    {
                        self.Idlebusy = LostTurnright;
                        self.Idlereverse = 1;
                    }
                    else
                    {
                        self.Idlebusy = LostIdle;
                        self.Waitmin = Time + 2 + Random() * 4;
                    }
                }
                else
                {
                    if (self.Idlebusy == LostIdle && self.Waitmin < Time)
                    {
                        float busyanim = Random();
                        if (busyanim < 0.4f)
                            self.Idlebusy = LostTurnleft;
                        else if (busyanim < 0.6f)
                            self.Idlebusy = LostTurnright;
                        else if (busyanim < 0.8f)
                            self.Idlebusy = LostIdleb;
                        else
                            self.Idlebusy = LostIdlef;
                    }
                    else if (self.Idlebusy == LostIdleb || self.Idlebusy == LostIdlef)
                    {
                        self.Idlebusy = LostIdle;
                        self.Waitmin = Time + 2 + Random() * 4;
                    }
                    else if (self.Idlebusy == LostTurnleft)
                    {
                        self.Idlebusy = LostIdleleft;
                        self.Waitmin = Time + 2 + Random() * 4;
                    }
                    else if (self.Idlebusy == LostTurnright)
                    {
                        self.Idlebusy = LostIdleright;
                        self.Waitmin = Time + 2 + Random() * 4;
                    }
                    else if (self.Idlebusy == LostIdleleft)
                    {
                        if (self.Waitmin < Time && Random() < 0.5f)
                        {
                            self.Idlebusy = LostTurnleft;
                            self.Idlereverse = 1;
                        }
                    }
                    else if (self.Idlebusy == LostIdleright)
                    {
                        if (self.Waitmin < Time && Random() < 0.5f)
                        {
                            self.Idlebusy = LostTurnright;
                            self.Idlereverse = 1;
                        }
                    }
                }
            }
        }
        else
        {
            self.Idlereverse = 0;
            self.Idlebusy = 0f;
        }
        if (self.Idlereverse != 0)
            self.Count -= 1;
        else
            self.Count += 1;
        if (self.Count >= LostAnimblock)
            self.Count = 0;
        if (self.Count < 0)
            self.Count = LostAnimblock - 1;
        if (self.Idlebusy > 0)
            fstate = self.Idlebusy;
        self.Frame = fstate * LostAnimblock + self.Count;
        self.Oldorigin = self.Origin;
    }

    internal static void LostFlymode(Ent self) { self.Solid = SolidSlidebox; SetMovetype(self, MovetypeFly); UnsetOnGround(self); }

    internal static void LostStepmode(Ent self)
    {
        self.Velocity = Vector3.Zero;
        self.Avelocity = Vector3.Zero;
        self.Angles = self.Angles with { Z = 0 };
        self.Angles = self.Angles with { X = self.Angles.Z };
        self.Solid = SolidSlidebox;
        SetMovetype(self, MovetypeStep);
    }

    internal static void LostStand1(Ent self)
    {
        SetAnimofs(self, AnimLostIdle, 1, LostStand1);
        if (self.State != LostStateGuard)
            self.State = LostStateStand;
        LostFlymode(self);
        LostUpdate(self, LostIdle);
        AiStand(self);
    }

    internal static void LostGuard1(Ent self) { self.State = LostStateGuard; LostStand1(self); }

    internal static void LostWalk1(Ent self)
    {
        SetAnimofs(self, AnimLostIdle, 1, LostWalk1);
        self.State = LostStateWalk;
        LostStepmode(self);
        LostUpdate(self, LostIdle);
        AiWalk(self, 8);
    }

    internal static void LostRun1(Ent self)
    {
        SetAnimofs(self, AnimLostIdle, 1, LostRun1);
        self.State = LostStateRun;
        LostStepmode(self);
        LostUpdate(self, LostIdle);
        AiRun(self, 8);
    }

    internal static void LostChargeTouch(Ent self, Ent toucher)
    {
        SetTouch(self, null);
        SetThink(self, self.ThRun);
        self.Nextthink = Time + 0.1f;
        if (toucher.Monsterdef != self.Monsterdef && toucher.Takedamage != 0)
        {
            TDamage(toucher, self, self, 10, DeathType.Lostsoul);
            SpawnTouchblood(self, 10 * 3, toucher);
            if (IsPlayer(toucher))
            {
                self.Lostsearch = 0;
                MakeVectors(self.Angles);
                toucher.Velocity = toucher.Velocity + (v_forward * 200 + V(0, 0, 50));
            }
        }
    }

    internal static void LostCharge1(Ent self)
    {
        PlaySound(self, ChWeaponSingle, "lostsoul/charge.wav", 1, AttnNorm);
        self.Count = 0;
        LostFlymode(self);
        LostUpdate(self, LostCharge);
        if (Skill < 2)
            self.Lostsearch = 0;
        self.Cnt = 0;
        self.Pos1 = self.Enemy.Origin + V(0, 0, 12);
        self.Pos2 = Normalize(self.Pos1 - self.Origin);
        SetTouch(self, LostChargeTouch);
        self.Velocity = self.Pos2 * 400;
        self.Angles = VecToAngles(self.Velocity);
        SetThink(self, LostCharge2);
        self.Nextthink = Time + 0.1f;
    }

    internal static void LostCharge2(Ent self)
    {
        if (self.Health < 1)
            return;
        LostUpdate(self, LostCharge);
        self.Nextthink = Time + 0.1f;
        self.Cnt = self.Cnt + 1;
        if (self.Cnt > 12)
            SetThink(self, self.ThRun);
        else
        {
            float myspeed = VLen(self.Velocity);
            if (myspeed < 800)
                myspeed += 50;
            self.Velocity = self.Pos2 * myspeed;
            SetThink(self, LostCharge2);
        }
    }

    internal static void LostBite(Ent self)
    {
        if (!self.Enemy)
            return;
        if (self.Health < 1)
            return;
        AiCharge(self, 10);
        AiDamagebreakable(self, 10);
        if (!AiCheckmelee(self, 60, 0))
            return;
        if (self.Enemy.Takedamage == 0)
            return;
        PlaySound(self, ChWeaponSingle, "lostsoul/bite.wav", 1, AttnNorm);
        float ldmg = (Random() + Random() + Random()) * 3;
        TDamage(self.Enemy, self, self, ldmg, DeathType.Lostsoul);
        SpawnTouchblood(self, ldmg * 3, self.Enemy);
    }

    internal static void LostMelee2(Ent self)
    {
        if (self.Health < 1)
            return;
        LostUpdate(self, LostMelee);
        self.Cnt += 1;
        if (self.Cnt == 3)
            LostBite(self);
        if (self.Cnt >= 5)
            SetThink(self, self.ThRun);
        else
            SetThink(self, LostMelee2);
        self.Nextthink = Time + 0.1f;
    }

    internal static void LostMelee1(Ent self)
    {
        self.Count = 0;
        self.Cnt = 0;
        LostFlymode(self);
        LostUpdate(self, LostMelee);
        SetThink(self, LostMelee2);
        self.Nextthink = Time + 0.1f;
    }

    internal static void LostGrowangle(Ent self) { self.Angles = self.Angles with { Y = self.Angles.Y + self.Lefty }; }

    internal static void LostGrow10(Ent self)
    {
        SetAnimofs(self, AnimLostGrow, 10, LostRun1);
        if (PointContents(self.Origin) == ContentSolid)
        {
            self.Health = -30;
            Killed(self, self, self, DeathType.Crush);
        }
        else
        {
            self.State = LostStateRun;
            self.Count = 0;
            LostUpdate(self, LostIdle);
            self.Angles = self.Angles with { Y = self.Angles.Y + self.Lefty };
            if (self.Enemy)
                FoundTarget(self);
            self.ThStand = LostStand1;
            self.ThWalk = LostWalk1;
            self.ThRun = LostRun1;
            self.ThMelee = LostMelee1;
            self.ThMissile = LostCharge1;
            self.ThPain = LostPain;
            if (self.Health > 0 && self.Enemy)
            {
                AiFace(self);
                SetThink(self, static e => e.StartMissile());
            }
        }
    }

    internal static void LostGrow9(Ent self) { SetAnimofs(self, AnimLostGrow, 9, LostGrow10); LostGrowangle(self); }
    internal static void LostGrow8(Ent self) { SetAnimofs(self, AnimLostGrow, 8, LostGrow9); LostGrowangle(self); }
    internal static void LostGrow7(Ent self) { SetAnimofs(self, AnimLostGrow, 7, LostGrow8); LostGrowangle(self); }
    internal static void LostGrow6(Ent self) { SetAnimofs(self, AnimLostGrow, 6, LostGrow7); LostGrowangle(self); }
    internal static void LostGrow5(Ent self) { SetAnimofs(self, AnimLostGrow, 5, LostGrow6); LostGrowangle(self); }
    internal static void LostGrow4(Ent self) { SetAnimofs(self, AnimLostGrow, 4, LostGrow5); LostGrowangle(self); }
    internal static void LostGrow3(Ent self) { SetAnimofs(self, AnimLostGrow, 3, LostGrow4); LostGrowangle(self); }
    internal static void LostGrow2(Ent self) { SetAnimofs(self, AnimLostGrow, 2, LostGrow3); LostGrowangle(self); }
    internal static void LostGrow1(Ent self) { SetAnimofs(self, AnimLostGrow, 1, LostGrow2); }

    internal static void LostGrow(Ent self)
    {
        self.ThRun = null;
        self.ThWalk = self.ThRun;
        self.ThStand = self.ThWalk;
        self.ThPain = null;
        if (Random() < 0.5f)
            self.Lefty = 36;
        else
            self.Lefty = -36;
        LostStepmode(self);
        LostGrow1(self);
    }

    internal static void LostInpain(Ent self)
    {
        LostUpdate(self, self.AttackRage);
        self.Inpain += 1;
        if (self.Inpain >= 5)
            SetThink(self, self.ThRun);
        else
            SetThink(self, LostInpain);
        self.Nextthink = Time + 0.1f;
    }

    internal static void LostPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (Time < self.PainFinished)
            return;
        self.PainFinished = Time;
        if (self.State != LostStatePain)
        {
            LostStepmode(self);
            PlaySound(self, ChVoice, "lostsoul/pain1.wav", 1, AttnNorm);
        }
        if (Infront(self, attacker))
            self.AttackRage = LostPainb;
        else
            self.AttackRage = LostPainf;
        self.State = LostStatePain;
        self.Count = 0;
        self.Inpain = self.Count;
        LostInpain(self);
    }

    internal static void LostExplode(Ent self)
    {
        TRadiusDamage(self, self, 40, DeathType.Lostsoul, self);
        float expl = ExplodeBig;
        if (Random() < 0.5f)
            expl = ExplodeSmall;
        else if (Random() < 0.9f)
            expl = ExplodeMed;
        SpawnExplosion(expl, self.Origin, "lostsoul/death.wav");
        Delete(self);
    }

    internal static void LostDie2(Ent self) { LostExplode(self); }
    internal static void LostDie1(Ent self) { SetAnimofs(self, AnimLostPain, 1, LostDie2); }

    internal static void LostDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                SetThink(self, LostExplode);
                self.Nextthink = Time;
                self.Solid = SolidNot;
                return;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        self.Flags |= FlFly;
        self.Takedamage = DamageNo;
        self.Solid = SolidNot;
        SetThink(self, LostDie1);
        self.Nextthink = Time;
    }

    internal static bool LostCheckAttack(Ent self)
    {
        if (AiCheckmelee(self, 60, 0))
        {
            self.AttackState = AsMelee;
            return true;
        }
        if (Time < self.AttackFinished)
            return false;
        if (!self.EnemyVisible)
        {
            if (self.Lostsearch == 0 && (self.Flags & FlClone) == 0)
            {
                self.Lostsearch = 1;
                self.Lostenemy = self.Enemy;
                self.Losttimer = Time + 15 + Random() * 5;
                self.Movetarget = World;
                self.Goalentity = self.Movetarget;
                self.Enemy = self.Goalentity;
                LostGuard1(self);
            }
            return false;
        }
        Ent targ = self.Enemy;
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        TraceLine(spot1, spot2, 0, self);
        if (trace_inopen && trace_inwater)
            return false;
        bool drivingCheck = true;
        if (trace_ent != targ && drivingCheck)
            return false;
        if (Time > self.AttackFinished)
        {
            if (self.EnemyRange != RangeMelee)
                self.AttackFinished = Time + (2 + Random());
            self.AttackState = AsMissile;
            return true;
        }
        if (self.EnemyRange >= RangeMid)
            self.AttackState = AsStraight;
        else
            self.AttackState = AsSliding;
        return true;
    }

    internal static void SpawnMonsterLostsoul(Ent self) { MonsterStart(self, true, Monsters.LostSoul); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 30;
        actor.ThPain = LostPain;
        actor.ThDie = LostDie;
        if (actor.Velocityfriction <= 0)
            actor.Velocityfriction = 0.8f + (Random() * 0.1f);
        if ((actor.Flags & FlClone) != 0)
        {
            actor.ThRun = LostGrow;
            actor.ThWalk = actor.ThRun;
            actor.ThStand = actor.ThWalk;
            actor.ThMissile = null;
        }
        else
        {
            // The modpack gives these to the definition instead of the monster, and its lost souls never wake up.
            actor.ThStand = LostStand1;
            actor.ThWalk = LostWalk1;
            actor.ThRun = LostRun1;
            actor.ThMelee = LostMelee1;
            actor.ThMissile = LostCharge1;
        }
        actor.Checkattack = LostCheckAttack;
        return true;
    }
}
