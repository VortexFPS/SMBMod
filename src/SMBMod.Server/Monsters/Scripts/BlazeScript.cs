#nullable disable warnings
// Converted from common/monsters/monster/blaze.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class BlazeScript
{
    internal const int AnimBlaze = 0;

    internal static void BlazeIdlesound(Ent self)
    {
        if (Time < self.PainFinished)
            return;
        if (Random() < 0.1f && Time >= self.IdleFinished)
        {
            self.IdleFinished = Time + 2;
            float r = Random();
            if (r < 0.25f)
                PlaySound(self, ChVoice, "blaze/breathe1.wav", 1, AttnNorm);
            else if (r < 0.5f)
                PlaySound(self, ChVoice, "blaze/breathe2.wav", 1, AttnNorm);
            else if (r < 0.75f)
                PlaySound(self, ChVoice, "blaze/breathe3.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "blaze/breathe4.wav", 1, AttnNorm);
        }
    }

    internal static void BlazeStand(Ent self) { SetAnim(self, AnimBlaze, BlazeStand); AiStand(self); BlazeIdlesound(self); }
    internal static void BlazeWalk(Ent self) { SetAnim(self, AnimBlaze, BlazeWalk); AiWalk(self, 1); BlazeIdlesound(self); }
    internal static void BlazeRun(Ent self) { SetAnim(self, AnimBlaze, BlazeRun); AiRun(self, 2); BlazeIdlesound(self); }

    internal static void BlazeFireballTouch(Ent self, Ent toucher)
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
            float damg = (self.Dmg != 0 ? self.Dmg : 9);
            TDamage(toucher, self, self.Owner, damg, self.Projectiledeathtype);
            float burntime = Floor(Skill + 3 + 2 * Random());
            float curtime = StatusTime(QuakeStatusEffectId.Burning, toucher);
            if ((Time + burntime) > curtime)
                StatusApply(QuakeStatusEffectId.Burning, toucher, Time + burntime, 0);
        }
        Delete(self);
    }

    internal static void BlazeFireballLaunch(Ent self)
    {
        Vector3 offang = VecToAngles(self.Enemy.Origin - self.Origin);
        PlaySound(self, ChWeaponSingle, "blaze/fireball4.wav", 1, AttnNorm);
        MakeVectors(offang);
        Vector3 org = self.Origin + self.Mins + self.Size * 0.5f + v_forward * 20;
        Vector3 vec = Normalize(v_forward);
        vec.Z = 0 - vec.Z + (Random() - 0.5f) * 0.1f;
        Ent newmis = LaunchSpike(self, org, vec);
        newmis.Projectiledeathtype = DeathType.Blaze;
        newmis.Classname = "knight_spike";
        SetTouch(newmis, BlazeFireballTouch);
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Velocity = vec * 300;
        CsqcProjectile(newmis, true, QuakeProjectileId.BlazeFireball, true);
    }

    internal static void BlazeShoot7(Ent self)
    {
        SetAnim(self, AnimBlaze, BlazeRun);
        AiFace(self);
        BlazeFireballLaunch(self);
        self.AttackFinished = Time + 5;
    }

    internal static void BlazeShoot6(Ent self) { SetAnim(self, AnimBlaze, BlazeShoot7); AiFace(self); }
    internal static void BlazeShoot5(Ent self) { SetAnim(self, AnimBlaze, BlazeShoot6); AiFace(self); }
    internal static void BlazeShoot4(Ent self) { SetAnim(self, AnimBlaze, BlazeShoot5); AiFace(self); BlazeFireballLaunch(self); }
    internal static void BlazeShoot3(Ent self) { SetAnim(self, AnimBlaze, BlazeShoot4); AiFace(self); }
    internal static void BlazeShoot2(Ent self) { SetAnim(self, AnimBlaze, BlazeShoot3); AiFace(self); }
    internal static void BlazeShoot1(Ent self) { SetAnim(self, AnimBlaze, BlazeShoot2); AiFace(self); BlazeFireballLaunch(self); }
    internal static void BlazeShoot(Ent self) { BlazeShoot1(self); }
    internal static void BlazePain6(Ent self) { SetAnim(self, AnimBlaze, BlazeRun); self.Colormod = self.Charmed ? V(0, 1, 0) : V(1, 1, 1); }
    internal static void BlazePain5(Ent self) { SetAnim(self, AnimBlaze, BlazePain6); }
    internal static void BlazePain4(Ent self) { SetAnim(self, AnimBlaze, BlazePain5); self.Colormod = V(1, 0.8f, 0.8f); }
    internal static void BlazePain3(Ent self) { SetAnim(self, AnimBlaze, BlazePain4); }
    internal static void BlazePain2(Ent self) { SetAnim(self, AnimBlaze, BlazePain3); AiPain(self, 6); self.Colormod = V(1, 0.6f, 0.6f); }
    internal static void BlazePain1(Ent self) { SetAnim(self, AnimBlaze, BlazePain2); AiPain(self, 6); }

    internal static void BlazePain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        float r = Random();
        if (r < 0.25f)
            PlaySound(self, ChVoice, "blaze/hit1.wav", 1, AttnNorm);
        else if (r < 0.5f)
            PlaySound(self, ChVoice, "blaze/hit2.wav", 1, AttnNorm);
        else if (r < 0.75f)
            PlaySound(self, ChVoice, "blaze/hit3.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "blaze/hit4.wav", 1, AttnNorm);
        self.PainFinished = Time + 0.5f;
        self.Colormod = V(1, 0.9f, 0.9f);
        SetThink(self, BlazePain1);
        self.Nextthink = Time;
    }

    internal static bool BlazeCheckAttack(Ent self)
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
                BlazeRun(self);
            }
            return false;
        }
        Ent targ = self.Enemy;
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        TraceLine(spot1, spot2, 0, self);
        if (trace_ent != targ)
        {
            if (self.AttackState != AsStraight)
            {
                self.AttackState = AsStraight;
                BlazeRun(self);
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

    internal static void BlazeVanish(Ent self)
    {
        if (self.BlazeBody)
            Delete(self.BlazeBody);
        SendEffect(QuakeEffectId.SmokeRing, self.Origin, V(0, 0, 80), 1);
        Delete(self);
    }

    internal static void BlazeDie1(Ent self)
    {
        SetAnim(self, AnimBlaze, BlazeVanish);
        self.Nextthink = Time + 1;
        self.Solid = SolidNot;
        SetMovetype(self, MovetypeToss);
        self.Velocity = self.Velocity with { X = -200 + 400 * Random() };
        self.Velocity = self.Velocity with { Y = -200 + 400 * Random() };
        self.Velocity = self.Velocity with { Z = 100 + 100 * Random() };
        UnsetOnGround(self);
    }

    internal static void BlazeDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        PlaySound(self, ChVoice, "blaze/death.wav", 1, AttnNorm);
        self.Effects &= ~EfFlame;
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                ThrowGib(self, inflictor, "progs/h_blaze.mdl", self.Health);
                goto default;
            default:
            {
                Ent body = self.BlazeBody;
                self.BlazeBody = World;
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
        BlazeDie1(self);
    }

    internal static void BlazeBodyThink(Ent self)
    {
        if (!self.Owner || self.Owner.BlazeBody != self)
        {
            Delete(self);
            return;
        }
        self.Colormod = self.Owner.Colormod;
        self.Nextthink = Time;
    }

    internal static void BlazeBodyCreate(Ent self)
    {
        if (self.BlazeBody)
            Delete(self.BlazeBody);
        Ent body = SpawnEntity();
        body.Classname = "blaze_body";
        body.Owner = self;
        body.Solid = SolidNot;
        SetModel(body, "progs/blaze_body.mdl");
        SetSize(body, Vector3.Zero, Vector3.Zero);
        SetMovetype(body, MovetypeNone);
        SetAttachment(body, self, "");
        SetThink(body, BlazeBodyThink);
        body.Nextthink = Time;
        self.BlazeBody = body;
    }

    internal static void BlazeTouch(Ent self, Ent toucher)
    {
        if (self.Health <= 0 || (self.Takedamage == 0))
            return;
        if (!DamageValidTarget(toucher, self))
            return;
        if (toucher.Takedamage != 0 && toucher.PainFinished < Time)
        {
            float ldmg = 10 * Random();
            TDamage(toucher, self, self, ldmg, DeathType.Blaze);
        }
    }

    internal static void SpawnMonsterBlaze(Ent self) { MonsterStart(self, true, Monsters.Blaze); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.YawSpeed = 180;
        actor.Health = 200;
        actor.Gibhealth = -55;
        actor.ThStand = BlazeStand;
        actor.ThWalk = BlazeWalk;
        actor.ThRun = BlazeRun;
        actor.ThPain = BlazePain;
        actor.ThDie = BlazeDie;
        actor.ThMissile = BlazeShoot;
        actor.Checkattack = BlazeCheckAttack;
        actor.Effects |= EfFlame;
        SetTouch(actor, BlazeTouch);
        BlazeBodyCreate(actor);
        return true;
    }
}
