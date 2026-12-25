#nullable disable warnings
// Converted from common/monsters/monster/breeze.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class BreezeScript
{
    internal const int AnimBreeze = 0;

    internal static void BreezeIdlesound(Ent self)
    {
        if (Time < self.PainFinished)
            return;
        if (Random() < 0.1f && Time >= self.IdleFinished)
        {
            self.IdleFinished = Time + 2;
            if (!IsOnGround(self))
            {
                float r = Random();
                if (r < 0.25f)
                    PlaySound(self, ChVoice, "breeze/idle_air1.wav", 1, AttnNorm);
                else if (r < 0.50f)
                    PlaySound(self, ChVoice, "breeze/idle_air2.wav", 1, AttnNorm);
                else if (r < 0.75f)
                    PlaySound(self, ChVoice, "breeze/idle_air3.wav", 1, AttnNorm);
                else
                    PlaySound(self, ChVoice, "breeze/idle_air4.wav", 1, AttnNorm);
            }
            else
            {
                float r = Random();
                if (r < 0.25f)
                    PlaySound(self, ChVoice, "breeze/idle1.wav", 1, AttnNorm);
                else if (r < 0.50f)
                    PlaySound(self, ChVoice, "breeze/idle2.wav", 1, AttnNorm);
                else if (r < 0.75f)
                    PlaySound(self, ChVoice, "breeze/idle3.wav", 1, AttnNorm);
                else
                    PlaySound(self, ChVoice, "breeze/idle4.wav", 1, AttnNorm);
            }
        }
    }

    internal static void BreezeStand(Ent self) { SetAnim(self, AnimBreeze, BreezeStand); AiStand(self); BreezeIdlesound(self); }
    internal static void BreezeWalk(Ent self) { SetAnim(self, AnimBreeze, BreezeWalk); AiWalk(self, 1); BreezeIdlesound(self); }
    internal static void BreezeRun(Ent self) { SetAnim(self, AnimBreeze, BreezeRun); AiRun(self, 2); BreezeIdlesound(self); }

    internal static void BreezeGustTouch(Ent self, Ent toucher)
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
        float r = Random();
        if (r < 0.33f)
            PlaySound(self, ChVoice, "breeze/wind_burst1.wav", 1, AttnNorm);
        else if (r < 0.66f)
            PlaySound(self, ChVoice, "breeze/wind_burst2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "breeze/wind_burst3.wav", 1, AttnNorm);
        SendEffect(QuakeEffectId.ExplosionMedium, self.Origin, Vector3.Zero, 1);
        TRadiusDamage(self, self, 500, DeathType.Breeze, self);
        Delete(self);
    }

    internal static void BreezeGustLaunch(Ent self)
    {
        Vector3 offang = VecToAngles(self.Enemy.Origin - self.Origin);
        MakeVectors(offang);
        Vector3 org = self.Origin + self.Mins + self.Size * 0.5f + v_forward * 20;
        Vector3 vec = Normalize(v_forward);
        vec.Z = 0 - vec.Z + (Random() - 0.5f) * 0.1f;
        Ent newmis = LaunchSpike(self, org, vec);
        newmis.Projectiledeathtype = DeathType.Breeze;
        newmis.Classname = "knight_spike";
        newmis.Scale = 2;
        newmis.Avelocity = RandomVec() * 30;
        newmis.Modelflags |= MfTracer2;
        SetTouch(newmis, BreezeGustTouch);
        SetModel(newmis, "progs/v_spike.mdl");
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Velocity = vec * 500;
        PlaySound(self, ChWeaponSingle, "breeze/shoot.wav", 1, AttnNorm);
    }

    internal static void BreezeShoot7(Ent self)
    {
        SetAnim(self, AnimBreeze, BreezeRun);
        AiFace(self);
        BreezeGustLaunch(self);
        self.AttackFinished = Time + 5;
    }

    internal static void BreezeShoot6(Ent self) { SetAnim(self, AnimBreeze, BreezeShoot7); AiFace(self); }
    internal static void BreezeShoot5(Ent self) { SetAnim(self, AnimBreeze, BreezeShoot6); AiFace(self); }
    internal static void BreezeShoot4(Ent self) { SetAnim(self, AnimBreeze, BreezeShoot5); AiFace(self); }
    internal static void BreezeShoot3(Ent self) { SetAnim(self, AnimBreeze, BreezeShoot4); AiFace(self); }
    internal static void BreezeShoot2(Ent self) { SetAnim(self, AnimBreeze, BreezeShoot3); AiFace(self); }
    internal static void BreezeShoot1(Ent self) { SetAnim(self, AnimBreeze, BreezeShoot2); AiFace(self); }
    internal static void BreezeJump4(Ent self) { SetAnim(self, AnimBreeze, BreezeRun); }

    internal static void BreezeJump3(Ent self)
    {
        SetAnim(self, AnimBreeze, BreezeJump3);
        if (IsOnGround(self))
            SetThink(self, BreezeJump4);
    }

    internal static void BreezeJump2(Ent self)
    {
        SetAnim(self, AnimBreeze, BreezeJump3);
        if (Random() < 0.5f)
            PlaySound(self, ChVoice, "breeze/jump1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "breeze/jump2.wav", 1, AttnNorm);
        FixedMakeVectors(self.Angles);
        self.Velocity = v_forward * Max(100, Random() * 400) + v_up * Max(200, Random() * 600);
        UnsetOnGround(self);
    }

    internal static void BreezeJump1(Ent self)
    {
        SetAnim(self, AnimBreeze, BreezeJump2);
        if (Random() < 0.5f)
            PlaySound(self, ChVoice, "breeze/inhale1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "breeze/inhale2.wav", 1, AttnNorm);
        self.IdealYaw = Random() * 180;
        Changeyaw(self);
        self.AttackFinished = Time + 2;
    }

    internal static void BreezeShoot(Ent self)
    {
        if (Random() < 0.5f)
        {
            BreezeJump1(self);
            return;
        }
        float r = Random();
        if (r < 0.33f)
            PlaySound(self, ChWeaponSingle, "breeze/charge1.wav", 1, AttnNorm);
        else if (r < 0.66f)
            PlaySound(self, ChWeaponSingle, "breeze/charge2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChWeaponSingle, "breeze/charge3.wav", 1, AttnNorm);
        BreezeShoot1(self);
    }

    internal static void BreezePain6(Ent self) { SetAnim(self, AnimBreeze, BreezeRun); self.Colormod = self.Charmed ? V(0, 1, 0) : V(1, 1, 1); }
    internal static void BreezePain5(Ent self) { SetAnim(self, AnimBreeze, BreezePain6); }
    internal static void BreezePain4(Ent self) { SetAnim(self, AnimBreeze, BreezePain5); self.Colormod = V(1, 0.8f, 0.8f); }
    internal static void BreezePain3(Ent self) { SetAnim(self, AnimBreeze, BreezePain4); }
    internal static void BreezePain2(Ent self) { SetAnim(self, AnimBreeze, BreezePain3); AiPain(self, 6); self.Colormod = V(1, 0.6f, 0.6f); }
    internal static void BreezePain1(Ent self) { SetAnim(self, AnimBreeze, BreezePain2); AiPain(self, 6); }

    internal static void BreezePain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        float r = Random();
        if (r < 0.33f)
            PlaySound(self, ChVoice, "breeze/hurt1.wav", 1, AttnNorm);
        else if (r < 0.66f)
            PlaySound(self, ChVoice, "breeze/hurt2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "breeze/hurt3.wav", 1, AttnNorm);
        self.PainFinished = Time + 0.5f;
        self.Colormod = V(1, 0.9f, 0.9f);
        SetThink(self, BreezePain1);
        self.Nextthink = Time;
    }

    internal static bool BreezeCheckAttack(Ent self)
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
                BreezeRun(self);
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
                BreezeRun(self);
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
        return false;
    }

    internal static void BreezeVanish(Ent self)
    {
        if (self.BreezeBody)
            Delete(self.BreezeBody);
        SendEffect(QuakeEffectId.SmokeRing, self.Origin, V(0, 0, 80), 1);
        Delete(self);
    }

    internal static void BreezeDie1(Ent self)
    {
        SetAnim(self, AnimBreeze, BreezeVanish);
        self.Nextthink = Time + 1;
        self.Solid = SolidNot;
        SetMovetype(self, MovetypeToss);
        self.Velocity = self.Velocity with { X = -200 + 400 * Random() };
        self.Velocity = self.Velocity with { Y = -200 + 400 * Random() };
        self.Velocity = self.Velocity with { Z = 100 + 100 * Random() };
        UnsetOnGround(self);
    }

    internal static void BreezeDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        if (Random() < 0.5f)
            PlaySound(self, ChVoice, "breeze/death1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "breeze/death2.wav", 1, AttnNorm);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                SendEffect(QuakeEffectId.SmokeRing, self.Origin, V(0, 0, 80), 1);
                goto default;
            default:
            {
                Ent body = self.BreezeBody;
                self.BreezeBody = World;
                DeathSpecialHandle(self, attacker, killedType);
                if (body)
                {
                    SetAttachment(body, World, "");
                    SetOrigin(body, self.Origin);
                    DeathSpecialHandle(body, attacker, killedType);
                }
                return;
            }
        }
        self.Colormod = V(1, 0.6f, 0.6f);
        BreezeDie1(self);
    }

    internal static void BreezeBodyThink(Ent self)
    {
        if (!self.Owner || self.Owner.BreezeBody != self)
        {
            Delete(self);
            return;
        }
        self.Colormod = self.Owner.Colormod;
        self.Nextthink = Time;
        if (Time >= self.Delay)
        {
            self.Cnt = (Random() < 0.5f) ? 1 : -1;
            self.Delay = Time + 3;
        }
        Vector3 dir = V(0, 360, 0) * self.Cnt;
        self.Angles = dir * Fmod(Time, 3.6f);
    }

    internal static void BreezeBodyCreate(Ent self)
    {
        if (self.BreezeBody)
            Delete(self.BreezeBody);
        Ent body = SpawnEntity();
        body.Classname = "breeze_body";
        body.Owner = self;
        body.Solid = SolidNot;
        SetModel(body, "progs/breeze_body.mdl");
        SetSize(body, Vector3.Zero, Vector3.Zero);
        SetMovetype(body, MovetypeNone);
        SetAttachment(body, self, "");
        SetThink(body, BreezeBodyThink);
        body.Nextthink = Time;
        body.Cnt = 1;
        self.BreezeBody = body;
    }

    internal static void BreezeTouch(Ent self, Ent toucher)
    {
        if (self.Health <= 0 || (self.Takedamage == 0))
            return;
        if (!DamageValidTarget(toucher, self))
            return;
        if (toucher.Takedamage != 0 && toucher.PainFinished < Time)
        {
            float ldmg = 10 * Random();
            TDamage(toucher, self, self, ldmg, DeathType.Breeze);
        }
    }

    internal static void SpawnMonsterBreeze(Ent self) { MonsterStart(self, true, Monsters.Breeze); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.YawSpeed = 180;
        actor.Health = 200;
        actor.ThStand = BreezeStand;
        actor.ThWalk = BreezeWalk;
        actor.ThRun = BreezeRun;
        actor.ThPain = BreezePain;
        actor.ThDie = BreezeDie;
        actor.ThMissile = BreezeShoot;
        actor.Checkattack = BreezeCheckAttack;
        SetTouch(actor, BreezeTouch);
        BreezeBodyCreate(actor);
        return true;
    }
}
