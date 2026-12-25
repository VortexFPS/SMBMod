#nullable disable warnings
// Converted from common/monsters/monster/piglin.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class PiglinScript
{
    internal const int AnimPiglinShoot = 89;
    internal const int AnimPiglinStand = 0;
    internal const int AnimPiglinDeath = 0;
    internal const int AnimPiglinRun = 18;
    internal const int AnimPiglinWalk = 18;
    internal const int AnimPiglinAttack = 71;

    internal static void PiglinIdlesound(Ent self)
    {
        if (Time < self.PainFinished)
            return;
        if (Random() < 0.2f && Time >= self.IdleFinished)
        {
            self.IdleFinished = Time + 2;
            float r = Random();
            if (r < 0.25f)
                PlaySound(self, ChVoice, "piglin/idle1.wav", 1, AttnNorm);
            else if (r < 0.5f)
                PlaySound(self, ChVoice, "piglin/idle2.wav", 1, AttnNorm);
            else if (r < 0.75f)
                PlaySound(self, ChVoice, "piglin/idle3.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "piglin/idle4.wav", 1, AttnNorm);
        }
    }

    internal static void PiglinStand(Ent self)
    {
        self.Walkframe += 1;
        if (self.Walkframe < AnimPiglinStand || self.Walkframe > 17)
            self.Walkframe = AnimPiglinStand;
        PiglinIdlesound(self);
        SetAnim(self, self.Walkframe, PiglinStand);
        AiStand(self);
    }

    internal static void PiglinMoveframe(Ent self, float startframe, float endframe)
    {
        self.Walkframe += 1;
        if (self.Walkframe < startframe || self.Walkframe > endframe)
            self.Walkframe = startframe;
        if (Time >= self.Footstep && IsOnGround(self))
        {
            self.Footstep = Time + 0.6f + Random();
            float r = Random();
            if (r < 0.2f)
                PlaySound(self, ChVoice, "piglin/step1.wav", 1, AttnNorm);
            else if (r < 0.4f)
                PlaySound(self, ChVoice, "piglin/step2.wav", 1, AttnNorm);
            else if (r < 0.6f)
                PlaySound(self, ChVoice, "piglin/step3.wav", 1, AttnNorm);
            else if (r < 0.8f)
                PlaySound(self, ChVoice, "piglin/step4.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "piglin/step5.wav", 1, AttnNorm);
        }
        PiglinIdlesound(self);
    }

    internal static void PiglinWalk(Ent self)
    {
        PiglinMoveframe(self, AnimPiglinWalk, 56);
        SetAnim(self, self.Walkframe, PiglinWalk);
        self.Nextthink = Time + 0.05f;
        AiWalk(self, 3);
    }

    internal static void PiglinRun(Ent self)
    {
        PiglinMoveframe(self, AnimPiglinRun, 56);
        SetAnim(self, self.Walkframe, PiglinRun);
        self.Nextthink = Time + 0.05f;
        if (Time >= self.AttackFinished && Time >= self.PiglinMovetime)
        {
            self.PiglinMovetime = Time + 1 + Random();
            if (Random() < 0.25f)
                self.AttackState = AsDodging;
            else
                self.AttackState = AsSliding;
        }
        AiRun(self, 5);
    }

    internal static void PiglinMissile(Ent self)
    {
        Vector3 dir = Normalize((self.Enemy.Origin + V(0, 0, 10)) - self.Origin);
        float dist = VLen(self.Enemy.Origin - self.Origin);
        float flytime = dist * 0.002f;
        if (flytime < 0.1f)
            flytime = 0.1f;
        self.Effects |= EfMuzzleflash;
        PlaySound(self, ChWeaponSingle, "shalrath/attack2.wav", 1, AttnNorm);
        Ent missile = SpawnEntity();
        missile.Flags = FlProjectile;
        missile.Classname = "vore_ball";
        missile.Owner = self;
        missile.Projectiledeathtype = DeathType.Piglin;
        missile.Clipgroup = self.Clipgroup;
        missile.Solid = SolidBbox;
        SetMovetype(missile, MovetypeFlymissile);
        SetModel(missile, "progs/v_spike.mdl");
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        missile.Origin = self.Origin + V(0, 0, 10);
        missile.Velocity = dir * 400;
        missile.Avelocity = V(300, 300, 300);
        missile.Nextthink = flytime + Time;
        missile.Count = Time + 10;
        SetThink(missile, PiglinHome);
        missile.Enemy = self.Enemy;
        SetTouch(missile, PiglinMissileTouch);
        Push(Lists.Projectiles, missile);
    }

    internal static void PiglinHome(Ent self)
    {
        Vector3 vtemp = self.Enemy.Origin + V(0, 0, 10);
        if (self.Enemy.Health < 1 || (self.Enemy.Flags & FlNotarget) != 0 || Time > self.Count)
        {
            Delete(self);
            return;
        }
        Vector3 dir = Normalize(vtemp - self.Origin);
        self.Velocity = dir * 250;
        self.Nextthink = Time + 0.2f;
        SetThink(self, PiglinHome);
    }

    internal static void PiglinMissileTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (toucher.Monsterdef is not null && (toucher.Monsterdef.Spawnflags & MonsterBit.Undead) != 0)
            TDamage(toucher, self, self, 110, self.Projectiledeathtype);
        TRadiusDamage(self, self.Owner, 40, self.Projectiledeathtype, World);
        PlaySound(self, ChWeaponSingle, "weapons/r_exp3", 1, AttnNorm);
        SendEffect(QuakeEffectId.Explosion, self.Origin, Vector3.Zero, 1);
        self.Velocity = Vector3.Zero;
        SetTouch(self, null);
        SetModel(self, "progs/s_explod.spr");
        self.Solid = SolidNot;
        SetSize(self, Vector3.Zero, Vector3.Zero);
        SExplode1(self);
    }

    internal static void PiglinShoot(Ent self)
    {
        if (self.Walkframe <= AnimPiglinShoot)
        {
            float r = Random();
            if (r < 0.25f)
                PlaySound(self, ChVoice, "piglin/retreat1.wav", 1, AttnNorm);
            else if (r < 0.5f)
                PlaySound(self, ChVoice, "piglin/retreat2.wav", 1, AttnNorm);
            else if (r < 0.75f)
                PlaySound(self, ChVoice, "piglin/retreat3.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "piglin/retreat4.wav", 1, AttnNorm);
            self.Walkframe = AnimPiglinShoot;
        }
        if (self.Walkframe == AnimPiglinShoot + 1)
            self.AttackFinished = Time + 5;
        self.Walkframe += 1;
        if (self.Walkframe == 125)
            PiglinMissile(self);
        SetAnim(self, self.Walkframe, PiglinShoot);
        self.Nextthink = Time + 0.05f;
        if (self.Walkframe >= 132)
        {
            self.AttackFinished = Time + 3;
            SetThink(self, PiglinRun);
        }
    }

    internal static void PiglinMelee(Ent self)
    {
        SetAnim(self, AnimPiglinAttack, PiglinRun);
        self.Nextthink = Time + 0.5f;
        AiFace(self);
        AiMelee(self, DeathType.Piglin, 100, false);
        self.AttackFinished = Time + 0.5f;
    }

    internal static void PiglinPain6(Ent self) { SetAnim(self, AnimPiglinStand, PiglinRun); self.Colormod = self.Charmed ? V(0, 1, 0) : V(1, 1, 1); }
    internal static void PiglinPain5(Ent self) { SetAnim(self, AnimPiglinStand, PiglinPain6); }
    internal static void PiglinPain4(Ent self) { SetAnim(self, AnimPiglinStand, PiglinPain5); self.Colormod = V(1, 0.8f, 0.8f); }
    internal static void PiglinPain3(Ent self) { SetAnim(self, AnimPiglinStand, PiglinPain4); }
    internal static void PiglinPain2(Ent self) { SetAnim(self, AnimPiglinStand, PiglinPain3); AiPain(self, 6); self.Colormod = V(1, 0.6f, 0.6f); }
    internal static void PiglinPain1(Ent self) { SetAnim(self, AnimPiglinStand, PiglinPain2); AiPain(self, 6); }

    internal static void PiglinPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (self.AttackFinished > Time)
            return;
        float r = Random();
        if (r < 0.33f)
            PlaySound(self, ChVoice, "piglin/hurt1.wav", 1, AttnNorm);
        else if (r < 0.66f)
            PlaySound(self, ChVoice, "piglin/hurt2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "piglin/hurt3.wav", 1, AttnNorm);
        self.PainFinished = Time + 1;
        self.Colormod = V(1, 0.9f, 0.9f);
        SetThink(self, PiglinPain1);
        self.Nextthink = Time;
    }

    internal static void PiglinDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float r = Random();
        if (r < 0.25f)
            PlaySound(self, ChVoice, "piglin/death1.wav", 1, AttnNorm);
        else if (r < 0.50f)
            PlaySound(self, ChVoice, "piglin/death2.wav", 1, AttnNorm);
        else if (r < 0.75f)
            PlaySound(self, ChVoice, "piglin/death3.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "piglin/death4.wav", 1, AttnNorm);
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

    internal static void SpawnMonsterPiglin(Ent self) { MonsterStart(self, true, Monsters.Piglin); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.YawSpeed = 180;
        actor.Health = 100;
        actor.ThStand = PiglinStand;
        actor.ThWalk = PiglinWalk;
        actor.ThRun = PiglinRun;
        actor.ThPain = PiglinPain;
        actor.ThDie = PiglinDie;
        actor.ThMelee = PiglinMelee;
        actor.ThMissile = PiglinShoot;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        float r = Random();
        if (r < 0.25f)
            PlaySound(actor, ChVoice, "piglin/angry1.wav", 1, AttnNorm);
        else if (r < 0.5f)
            PlaySound(actor, ChVoice, "piglin/angry2.wav", 1, AttnNorm);
        else if (r < 0.75f)
            PlaySound(actor, ChVoice, "piglin/angry3.wav", 1, AttnNorm);
        else
            PlaySound(actor, ChVoice, "piglin/angry4.wav", 1, AttnNorm);
        return true;
    }
}
