#nullable disable warnings
// Converted from common/monsters/monster/jim.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class JimScript
{
    internal const int AnimJimIdle = 0;
    internal const int AnimJimIdleleft = 18;
    internal const int AnimJimIdleright = 24;
    internal const int AnimJimIdleturnl = 30;
    internal const int AnimJimIdleturnr = 36;
    internal const int AnimJimMovedn = 42;
    internal const int AnimJimMoveup = 48;
    internal const int AnimJimPain = 54;
    internal const int AnimJimZdeath = 60;
    internal const int JsIdle = 0;
    internal const int JsIdle2 = 1;
    internal const int JsIdle3 = 2;
    internal const int JsIdleleft = 3;
    internal const int JsIdleright = 4;
    internal const int JsTurnleft = 5;
    internal const int JsTurnright = 6;
    internal const int JsDown = 7;
    internal const int JsUp = 8;
    internal const int JsPain = 9;
    internal const int JsDying = 10;
    internal const int JsAnimblock = 6;
    internal const int MonJimRocket = 4;

    internal static bool JimCheckAttack(Ent self)
    {
        if (Time < self.AttackFinished)
            return false;
        if (!self.EnemyVisible)
            return false;
        if (self.EnemyRange == RangeFar)
        {
            if (self.AttackState != AsStraight)
                self.AttackState = AsStraight;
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
                self.AttackState = AsStraight;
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
                self.AttackState = AsStraight;
        }
        else
        {
            if (self.AttackState != AsSliding)
                self.AttackState = AsSliding;
        }
        return false;
    }

    internal static void JimUpdate(Ent self, float fstate)
    {
        if (self.Health < 1)
            return;
        if (self.TWidth < Time)
        {
            self.TWidth = Time + 0.9f;
            PlaySound(self, ChanBody, "jim/gunidle2.wav", 0.3f, 2.3f);
        }
        if (self.Idletimer < Time && Random() < 0.2f)
        {
            if (Random() > 0.5f)
                PlaySound(self, ChVoice, "jim/idle1.wav", 1, AttnNorm);
            else
            {
                if ((self.Spawnflags & MonJimRocket) != 0)
                    PlaySound(self, ChVoice, "jim/idle3.wav", 1, AttnNorm);
                else
                    PlaySound(self, ChVoice, "jim/idle2.wav", 1, AttnNorm);
            }
            self.Idletimer = Time + 5 + (Random() * 3);
        }
        if (self.TLength < Time)
        {
            self.TLength = Time + 0.2f;
            self.Skin += 1;
            if (self.Skin > 2)
                self.Skin = 0;
        }
        if (self.Enemy)
        {
            self.Idlebusy = 0f;
            if (fstate == JsIdle)
            {
                if (self.Origin.Z > self.Oldorigin.Z)
                    fstate = JsUp;
                else if (self.Origin.Z < self.Oldorigin.Z)
                    fstate = JsDown;
            }
        }
        else
        {
            if (self.Count == 0 && self.Idlereverse != 0)
            {
                if (self.Idlebusy == JsTurnleft || self.Idlebusy == JsTurnright)
                {
                    self.Idlebusy = JsIdle;
                    self.Idlereverse = 0;
                    self.Waitmin = Time + 2 + Random() * 4;
                }
            }
            else if (self.Count == JsAnimblock - 1 && self.Idlereverse == 0)
            {
                if (self.Idlebusy == JsIdle && self.Waitmin < Time)
                {
                    if (self.Velocity.X == 0 && self.Velocity.Y == 0)
                    {
                        if (self.Idletimer < Time)
                        {
                            if (Random() > 0.5f)
                                PlaySound(self, ChVoice, "jim/idle1.wav", 1, AttnNorm);
                            else
                            {
                                if ((self.Spawnflags & MonJimRocket) != 0)
                                    PlaySound(self, ChVoice, "jim/idle3.wav", 1, AttnNorm);
                                else
                                    PlaySound(self, ChVoice, "jim/idle2.wav", 1, AttnNorm);
                            }
                            self.Idletimer = Time + 5 + (Random() * 3);
                        }
                        self.Lip = Random();
                        if (self.Lip < 0.3f)
                            self.Idlebusy = JsTurnleft;
                        else if (self.Lip < 0.6f)
                            self.Idlebusy = JsTurnright;
                        else if (self.Lip < 0.8f)
                            self.Idlebusy = JsIdle2;
                        else
                            self.Idlebusy = JsIdle3;
                    }
                }
                else if (self.Idlebusy == JsIdle2 || self.Idlebusy == JsIdle3)
                {
                    self.Idlebusy = JsIdle;
                    self.Waitmin = Time + 2 + Random() * 4;
                }
                else if (self.Idlebusy == JsTurnleft)
                {
                    self.Idlebusy = JsIdleleft;
                    self.Waitmin = Time + 2 + Random() * 4;
                }
                else if (self.Idlebusy == JsTurnright)
                {
                    self.Idlebusy = JsIdleright;
                    self.Waitmin = Time + 2 + Random() * 4;
                }
                else if (self.Idlebusy == JsIdleleft)
                {
                    if (self.Waitmin < Time && Random() < 0.5f)
                    {
                        self.Idlebusy = JsTurnleft;
                        self.Idlereverse = 1;
                    }
                }
                else if (self.Idlebusy == JsIdleright)
                {
                    if (self.Waitmin < Time && Random() < 0.5f)
                    {
                        self.Idlebusy = JsTurnright;
                        self.Idlereverse = 1;
                    }
                }
            }
            if (self.Velocity.X == 0 && self.Velocity.Y == 0)
            {
                if (self.AttackTimer < Time)
                {
                    self.AttackTimer = Time + 1;
                    if (self.Lip < 1)
                        self.Lip = 1;
                    else
                        self.Lip = -1;
                    self.Velocity = self.Velocity with { Z = 2 * self.Lip };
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
                self.AttackFinished = Time + 0.5f;
            }
        }
        if (self.Idlereverse != 0)
            self.Count -= 1;
        else
            self.Count += 1;
        if (self.Count >= JsAnimblock)
            self.Count = 0;
        if (self.Count < 0)
            self.Count = JsAnimblock - 1;
        if (self.Idlebusy > 0)
            fstate = self.Idlebusy;
        self.Frame = fstate * JsAnimblock + self.Count;
        self.Oldorigin = self.Origin;
    }

    internal static void JimStand1(Ent self)
    {
        SetAnimofs(self, AnimJimIdle, 1, JimStand1);
        self.Solid = SolidSlidebox;
        SetMovetype(self, MovetypeFly);
        JimUpdate(self, JsIdle);
        AiStand(self);
    }

    internal static void JimWalk1(Ent self)
    {
        SetAnimofs(self, AnimJimIdle, 1, JimWalk1);
        self.Solid = SolidSlidebox;
        SetMovetype(self, MovetypeStep);
        self.Velocity = Vector3.Zero;
        JimUpdate(self, JsIdle);
        AiWalk(self, 8);
    }

    internal static void JimRun1(Ent self)
    {
        SetAnimofs(self, AnimJimIdle, 1, JimRun1);
        self.Solid = SolidSlidebox;
        SetMovetype(self, MovetypeStep);
        self.Velocity = Vector3.Zero;
        JimUpdate(self, JsIdle);
        AiRun(self, 16);
        if (self.Movespeed != 0)
            AiFace(self);
    }

    internal static void JLaserTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        PlaySound(self, ChWeaponSingle, "weapons/laser_hit.wav", 1, AttnStatic);
        Vector3 org = self.Origin - 10 * Normalize(self.Velocity);
        if (toucher.Health != 0)
        {
            SpawnBlood(org, self.Velocity * 0.2f, 15, trace_ent);
            TDamage(toucher, self, self.Owner, 15, self.Projectiledeathtype);
        }
        else
            TeKnightspike(org);
        Delete(self);
    }

    internal static void JLaunchLaser(Ent self, Vector3 org, Vector3 vec)
    {
        Ent newmis = SpawnEntity();
        newmis.Owner = self;
        SetMovetype(newmis, MovetypeFly);
        newmis.Solid = SolidBbox;
        newmis.Effects = EfDimlight;
        newmis.Flags = FlProjectile;
        newmis.Projectiledeathtype = DeathType.Jim;
        newmis.Clipgroup = self.Clipgroup;
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        SetOrigin(newmis, org);
        vec = Normalize(vec);
        newmis.Velocity = vec * 575;
        newmis.Angles = VecToAngles(newmis.Velocity);
        newmis.Nextthink = Time + 5;
        SetThink(newmis, Delete);
        SetTouch(newmis, JLaserTouch);
        Push(Lists.Projectiles, newmis);
        CsqcProjectile(newmis, true, QuakeProjectileId.JimLaser, true);
    }

    internal static void JimLaser(Ent self)
    {
        if (!self.Enemy)
            return;
        if (self.Health < 1)
            return;
        if (!Visible(self, self.Enemy))
            return;
        self.Effects |= EfMuzzleflash;
        PlaySound(self, ChWeaponSingle, "weapons/laser_fire.wav", 1, AttnNorm);
        FixedMakeVectors(self.Angles);
        Vector3 org = self.Origin + AttackVector(V(20, 0, -10));
        Vector3 dir = self.Enemy.Origin + V(0, 0, 12);
        Vector3 vec = Normalize(dir - org);
        JLaunchLaser(self, org, vec);
    }

    internal static void JimRocket(Ent self)
    {
        if (!self.Enemy)
            return;
        if (self.Health < 1)
            return;
        if (!Visible(self, self.Enemy))
            return;
        self.Effects |= EfMuzzleflash;
        PlaySound(self, ChWeaponSingle, "jim/rocket_fire.wav", 1, AttnNorm);
        FixedMakeVectors(self.Angles);
        Vector3 org = self.Origin + AttackVector(V(20, 0, -10));
        Vector3 dir = self.Enemy.Origin - V(0, 0, 12);
        Vector3 vec = Normalize(dir - org);
        Ent newmis = LaunchSpike(self, org, vec);
        newmis.Noise = "jim/rocket_hit.wav";
        newmis.Dmg = 25;
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Velocity = vec * 575;
        SetTouch(newmis, MissileTouch);
        newmis.Projectiledeathtype = DeathType.Jim;
        CsqcProjectile(newmis, true, QuakeProjectileId.JimRocket, true);
    }

    internal static void JimVel(Ent self, float vspeed)
    {
        AiFace(self);
        if (self.Movespeed == 0)
            self.Velocity = self.AttackTrack * vspeed;
    }

    internal static void JimAttack(Ent self)
    {
        self.Solid = SolidSlidebox;
        if (self.Movespeed == 0)
            SetMovetype(self, MovetypeFly);
        FixedMakeVectors(self.Angles);
        self.Pos1 = v_up * (50 + Random() * 100);
        self.Pos2 = v_right * (Crandom() * 200);
        self.Pos3 = v_forward * (Random() * 100);
        self.AttackTrack = self.Pos1 + self.Pos2 + self.Pos3;
        TraceLine(self.Origin, self.Origin + self.AttackTrack, 0, self);
    }

    internal static void JimFire11(Ent self)
    {
        SetAnimofs(self, AnimJimIdle, 1, JimRun1);
        JimUpdate(self, JsIdle);
        if (Random() < 0.8f)
            self.AttackFinished = Time + 1 + Random();
        else
            self.AttackFinished = Time + 1 + Random() * 0.5f;
    }

    internal static void JimFire10(Ent self) { SetAnimofs(self, AnimJimIdle, 1, JimFire11); JimUpdate(self, JsIdle); JimVel(self, 0.5f); }

    internal static void JimFire9(Ent self)
    {
        SetAnimofs(self, AnimJimIdle, 1, JimFire10);
        JimUpdate(self, JsIdle);
        if (Skill < 2)
            JimVel(self, 1.1f);
        if ((self.Spawnflags & MonJimRocket) == 0 && Skill >= 2)
            JimLaser(self);
    }

    internal static void JimFire8(Ent self)
    {
        SetAnimofs(self, AnimJimIdle, 1, JimFire9);
        JimUpdate(self, JsIdle);
        if (Skill < 2)
            JimVel(self, 1.3f);
        if ((self.Spawnflags & MonJimRocket) == 0 && Skill >= 1)
            JimLaser(self);
    }

    internal static void JimFire7(Ent self)
    {
        SetAnimofs(self, AnimJimIdle, 1, JimFire8);
        JimUpdate(self, JsIdle);
        if (Skill < 2)
            JimVel(self, 1.4f);
        if ((self.Spawnflags & MonJimRocket) == 0)
            JimLaser(self);
    }

    internal static void JimFire6(Ent self)
    {
        SetAnimofs(self, AnimJimIdle, 1, JimFire7);
        JimUpdate(self, JsIdle);
        if (Skill < 2)
            JimVel(self, 1.2f);
        if ((self.Spawnflags & MonJimRocket) == 0)
            JimLaser(self);
        else
            JimRocket(self);
    }

    internal static void JimFire5(Ent self) { SetAnimofs(self, AnimJimIdle, 1, JimFire6); JimUpdate(self, JsIdle); JimVel(self, 1f); }

    internal static void JimFire4(Ent self)
    {
        SetAnimofs(self, AnimJimIdle, 1, JimFire5);
        JimUpdate(self, JsIdle);
        if (Skill < 2)
            JimVel(self, 0.8f);
    }

    internal static void JimFire3(Ent self)
    {
        SetAnimofs(self, AnimJimIdle, 1, JimFire4);
        JimUpdate(self, JsIdle);
        if (Skill < 2)
            JimVel(self, 0.6f);
    }

    internal static void JimFire2(Ent self)
    {
        SetAnimofs(self, AnimJimIdle, 1, JimFire3);
        JimUpdate(self, JsIdle);
        JimAttack(self);
        if (Skill < 2)
            JimVel(self, 0.4f);
        else
            JimVel(self, 1.5f);
    }

    internal static void JimFire1(Ent self)
    {
        SetAnimofs(self, AnimJimIdle, 1, JimFire2);
        JimUpdate(self, JsIdle);
        if ((self.Spawnflags & MonJimRocket) == 0)
            PlaySound(self, ChWeaponSingle, "jim/laser_load.wav", 1, AttnNorm);
        else
            PlaySound(self, ChWeaponSingle, "jim/rocket_load.wav", 1, AttnNorm);
    }

    internal static void JimInpain(Ent self)
    {
        SetThink(self, JimInpain);
        self.Nextthink = Time + 0.1f;
        if (self.Inpain == 0)
        {
            Particle(self.Origin, V(0, 0, 1) * (10 + Random() * 10), 16, 16);
            self.Pos1 = Vector3.Zero;
            self.Pos1.X = Random() * self.Lefty;
            self.Pos1.Z = Crandom() * -10;
        }
        else if (self.Inpain >= 5)
        {
            self.Angles = self.Angles with { Z = 0 };
            self.Angles = self.Angles with { X = self.Angles.Z };
            SetThink(self, self.ThRun);
        }
        else
        {
            self.Pos1 = self.Pos1 * 1.2f;
            self.Angles = self.Angles + self.Pos1;
        }
        JimUpdate(self, JsPain);
        self.Inpain += 1;
    }

    internal static void JimPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (Time < self.PainFinished)
            return;
        if ((Random() * 30) > damage)
            return;
        self.Velocity = Vector3.Zero;
        self.Solid = SolidSlidebox;
        SetMovetype(self, MovetypeStep);
        if (Random() < 0.5f)
            PlaySound(self, ChVoice, "jim/pain1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "jim/pain2.wav", 1, AttnNorm);
        self.Inpain = 0;
        self.PainFinished = Time;
        if (Infront(self, attacker))
            self.Lefty = 10;
        else
            self.Lefty = -10;
        JimInpain(self);
    }

    internal static void JimDying1(Ent self)
    {
        self.Frame = JsDying + self.Cnt;
        self.Cnt = self.Cnt + 1;
        MakeVectors(self.Angles);
        self.Velocity = (v_forward * 300) + (v_up * -30);
        if (self.Lefty == 1)
            self.Angles = self.Angles with { Y = (self.Angles.Y + 10) };
        else
            self.Angles = self.Angles with { Y = (self.Angles.Y - 10) };
        if (Random() < 0.3f)
            SpawnProjectileSmoke(self.Origin, 150, 50, 150);
        SetThink(self, JimDying1);
        self.Nextthink = Time + 0.1f;
        if (self.Cnt > 3)
        {
            SetThink(self, JimDying2);
            self.Waitmin = Time + 1;
            self.Cnt = 0;
        }
    }

    internal static void JimDying2(Ent self)
    {
        self.Frame = JsDying + self.Cnt;
        self.Cnt += 1;
        if (self.Cnt > 5)
            self.Cnt = 0;
        if (Random() > 0.7f)
            SpawnExplosion(ExplodeMed, self.Origin, "jim/explode_minor.wav");
        else if (Random() < 0.3f)
            SpawnProjectileSmoke(self.Origin, 150, 50, 150);
        MakeVectors(self.Angles);
        self.Solid = SolidBbox;
        self.Velocity = (self.Velocity * 0.2f) + ((v_forward * 100) * 0.8f);
        self.Velocity = Normalize(self.Velocity) * 300;
        self.Velocity = self.Velocity with { Z = self.Velocity.Z - 200 };
        if (self.Lefty == 1)
            self.Angles = self.Angles with { Y = (self.Angles.Y + 10) };
        else
            self.Angles = self.Angles with { Y = (self.Angles.Y - 10) };
        self.Nextthink = Time + 0.1f;
        if (self.Waitmin < Time)
            SetThink(self, JimIsDead);
        else
            SetThink(self, JimDying2);
    }

    internal static void JimIsDead(Ent self)
    {
        SetThink(self, null);
        self.Nextthink = 0;
        SetTouch(self, null);
        Particle(self.Origin, V(0, 0, 1) * (10 + Random() * 10), 16, 16);
        SpawnProjectileSmoke(self.Origin, 150, 50, 150);
        SpawnProjectileSmoke(self.Origin, 150, 50, 150);
        SpawnExplosion(ExplodeBig, self.Origin, "jim/explode_major.wav");
        Delete(self);
    }

    internal static void JimIsDeadTouch(Ent self, Ent toucher) { JimIsDead(self); }

    internal static void JimDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        StopSound(self, ChanBody);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                SetThink(self, JimIsDead);
                self.Nextthink = Time;
                self.Solid = SolidNot;
                return;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "jim/death1.wav", 1, AttnNorm);
        self.Solid = SolidNot;
        SetMovetype(self, MovetypeFly);
        SetTouch(self, JimIsDeadTouch);
        self.Cnt = 0;
        self.Movespeed = 0;
        self.Avelocity = self.Avelocity with { X = (Random() * 50) - 100 };
        self.Avelocity = self.Avelocity with { Y = (Random() * 50) - 100 };
        self.Avelocity = self.Avelocity with { Z = (Random() * 50) - 100 };
        if (Random() < 0.5f)
            self.Lefty = 1;
        else
            self.Lefty = 0;
        Particle(self.Origin, V(0, 0, 1) * (10 + Random() * 10), 16, 16);
        SpawnExplosion(ExplodeBig, self.Origin, "jim/explode_minor.wav");
        SpawnProjectileSmoke(self.Origin, 150, 50, 150);
        SetThink(self, JimDying1);
        self.Nextthink = Time;
    }

    internal static void SpawnMonsterJim(Ent self) { MonsterStart(self, true, Monsters.Jim); }
    internal static void SpawnMonsterBob(Ent self) { MonsterStart(self, true, Monsters.Jim); }
    internal static void SpawnMonsterDrone(Ent self) { MonsterStart(self, true, Monsters.Jim); }
    internal static void SpawnMonsterTurret(Ent self) { MonsterStart(self, true, Monsters.Jim); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (Random() < 0.2f)
            actor.Spawnflags |= MonJimRocket;
        if (actor.Mdl.Length != 0)
            SetModel(actor, actor.Mdl);
        else if ((actor.Spawnflags & MonJimRocket) != 0)
            SetModel(actor, "progs/mon_jimrock.mdl");
        SetSize(actor, self.Mins, self.Maxs);
        if ((actor.Spawnflags & MonJimRocket) != 0)
            actor.Health = 50;
        else
            actor.Health = 100;
        if (actor.Velocityfriction <= 0)
            actor.Velocityfriction = 0.8f + (Random() * 0.1f);
        actor.ThStand = JimStand1;
        actor.ThWalk = JimWalk1;
        actor.ThRun = JimRun1;
        actor.ThMissile = JimFire1;
        actor.ThPain = JimPain;
        actor.ThDie = JimDie;
        actor.Checkattack = JimCheckAttack;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "jim/sight1.wav", 1, AttnNorm);
        return true;
    }
}
