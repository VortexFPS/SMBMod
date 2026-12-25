#nullable disable warnings
// Converted from common/monsters/monster/bender.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class BenderScript
{
    internal const int AnimBenderStand = 0;
    internal const int AnimBenderWalk = 7;
    internal const int AnimBenderRun = 21;
    internal const int AnimBenderAtk = 29;
    internal const int AnimBenderRunatk = 37;
    internal const int AnimBenderNuts = 45;
    internal const int AnimBenderPain = 56;
    internal const int AnimBenderPaina = 63;
    internal const int AnimBenderDie = 72;
    internal const int AnimBenderDiea = 85;
    internal const int BenderQuotes = 16;

    internal static void BendTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        PlaySound(self, ChWeaponSingle, "enforcer/enfstop.wav", 1, AttnStatic);
        Vector3 org = self.Origin - 8 * Normalize(self.Velocity);
        if (toucher.Health != 0)
        {
            SpawnBlood(org, self.Velocity * 0.2f, 15, toucher);
            TDamage(toucher, self, self.Owner, 8, self.Projectiledeathtype);
        }
        else
            TeGunshot(org);
        Delete(self);
    }

    internal static void BendShot(Ent self, float offset)
    {
        Vector3 offang = VecToAngles(self.Enemy.Origin - self.Origin);
        offang.Y = offang.Y + offset * 6;
        PlaySound(self, ChWeaponSingle, "hknight/attack1.wav", 1, AttnNorm);
        MakeVectors(offang);
        Vector3 org = self.Origin + self.Mins + self.Size * 0.4f + v_forward * 30 + v_right * 8.5f + V(0, 0, 1);
        Vector3 vec = Normalize(v_forward);
        vec.Z = 0 - vec.Z + (Random() - 0.5f) * 0.1f;
        Ent newmis = LaunchSpike(self, org, vec);
        newmis.Classname = "knightspike";
        SetTouch(newmis, BendTouch);
        newmis.Projectiledeathtype = DeathType.Bender;
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Velocity = vec * 300;
        CsqcProjectile(newmis, true, QuakeProjectileId.Laser, true);
    }

    internal static void BendStand1(Ent self)
    {
        SetThink(self, BendStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 7)
            self.Walkframe = 0;
        self.Frame = AnimBenderStand + self.Walkframe;
        AiStand(self);
        if (self.Walkframe == 0 && Random() < 0.2f)
            PlaySound(self, ChVoice, "bend/idle.wav", 1, AttnNorm);
    }

    internal static void BendWalk1(Ent self)
    {
        MonsterAnimate(self, AnimBenderWalk, 14, BendWalk1, BendWalk1);
        float mspeed = 3;
        switch (self.Walkframe + 1)
        {
            case 1:
                if (Random() < 0.2f)
                    PlaySound(self, ChVoice, "bend/idle0.wav", 1, AttnNorm);
                break;
            case 2:
                mspeed = 4;
                break;
            case 3:
                mspeed = 5;
                break;
            case 4:
                mspeed = 6;
                break;
            case 5:
                mspeed = 5;
                break;
            case 6:
                mspeed = 4;
                break;
            case 7:
                mspeed = 3;
                break;
            case 8:
                mspeed = 3;
                break;
            case 9:
                mspeed = 4;
                break;
            case 10:
                mspeed = 5;
                break;
            case 11:
                mspeed = 6;
                break;
            case 12:
                mspeed = 5;
                break;
            case 13:
                mspeed = 4;
                break;
            case 14:
                mspeed = 3;
                break;
        }
        AiWalk(self, mspeed);
    }

    internal static void BendRun8(Ent self) { SetAnimofs(self, AnimBenderRun, 8, BendRun1); AiRun(self, 9); }
    internal static void BendRun7(Ent self) { SetAnimofs(self, AnimBenderRun, 7, BendRun8); AiRun(self, 14); }
    internal static void BendRun6(Ent self) { SetAnimofs(self, AnimBenderRun, 6, BendRun7); AiRun(self, 20); }
    internal static void BendRun5(Ent self) { SetAnimofs(self, AnimBenderRun, 5, BendRun6); AiRun(self, 14); }
    internal static void BendRun4(Ent self) { SetAnimofs(self, AnimBenderRun, 4, BendRun5); AiRun(self, 9); }
    internal static void BendRun3(Ent self) { SetAnimofs(self, AnimBenderRun, 3, BendRun4); AiRun(self, 14); }
    internal static void BendRun2(Ent self) { SetAnimofs(self, AnimBenderRun, 2, BendRun3); AiRun(self, 20); }

    internal static void BendRun1(Ent self)
    {
        SetAnimofs(self, AnimBenderRun, 1, BendRun2);
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "bend/idle2.wav", 1, AttnNorm);
        AiRun(self, 9);
    }

    internal static void BendAtk8(Ent self) { SetAnimofs(self, AnimBenderAtk, 8, BendRun1); AiFace(self); }
    internal static void BendAtk7(Ent self) { SetAnimofs(self, AnimBenderAtk, 7, BendAtk8); AiFace(self); BendShot(self, 0); }
    internal static void BendAtk6(Ent self) { SetAnimofs(self, AnimBenderAtk, 6, BendAtk7); AiFace(self); }
    internal static void BendAtk5(Ent self) { SetAnimofs(self, AnimBenderAtk, 5, BendAtk6); AiFace(self); BendShot(self, 0); }
    internal static void BendAtk4(Ent self) { SetAnimofs(self, AnimBenderAtk, 4, BendAtk5); AiFace(self); }
    internal static void BendAtk3(Ent self) { SetAnimofs(self, AnimBenderAtk, 3, BendAtk4); AiFace(self); BendShot(self, 0); }
    internal static void BendAtk2(Ent self) { SetAnimofs(self, AnimBenderAtk, 2, BendAtk3); AiFace(self); }

    internal static void BendAtk1(Ent self)
    {
        SetAnimofs(self, AnimBenderAtk, 1, BendAtk2);
        PlaySound(self, ChWeaponSingle, "bend/atk1.wav", 1, AttnNorm);
        AiFace(self);
        BendShot(self, 0);
    }

    internal static void BendAtka8(Ent self) { SetAnimofs(self, AnimBenderRunatk, 8, BendRun1); AiFace(self); }
    internal static void BendAtka7(Ent self) { SetAnimofs(self, AnimBenderRunatk, 7, BendAtka8); AiRun(self, 15); BendShot(self, 0); }
    internal static void BendAtka6(Ent self) { SetAnimofs(self, AnimBenderRunatk, 6, BendAtka7); AiRun(self, 18); }
    internal static void BendAtka5(Ent self) { SetAnimofs(self, AnimBenderRunatk, 5, BendAtka6); AiRun(self, 12); BendShot(self, 0); }
    internal static void BendAtka4(Ent self) { SetAnimofs(self, AnimBenderRunatk, 4, BendAtka5); AiFace(self); }
    internal static void BendAtka3(Ent self) { SetAnimofs(self, AnimBenderRunatk, 3, BendAtka4); AiRun(self, 15); BendShot(self, 0); }
    internal static void BendAtka2(Ent self) { SetAnimofs(self, AnimBenderRunatk, 2, BendAtka3); AiRun(self, 9); }

    internal static void BendAtka1(Ent self)
    {
        SetAnimofs(self, AnimBenderRunatk, 1, BendAtka2);
        PlaySound(self, ChWeaponSingle, "bend/beat.wav", 1, AttnNorm);
        AiFace(self);
    }

    internal static void BendNatk11(Ent self) { SetAnimofs(self, AnimBenderNuts, 11, BendRun1); AiFace(self); BendShot(self, 2); }
    internal static void BendNatk10(Ent self) { SetAnimofs(self, AnimBenderNuts, 10, BendNatk11); AiFace(self); }
    internal static void BendNatk9(Ent self) { SetAnimofs(self, AnimBenderNuts, 9, BendNatk10); AiFace(self); BendShot(self, 1); }
    internal static void BendNatk8(Ent self) { SetAnimofs(self, AnimBenderNuts, 8, BendNatk9); AiFace(self); }
    internal static void BendNatk7(Ent self) { SetAnimofs(self, AnimBenderNuts, 7, BendNatk8); AiFace(self); BendShot(self, 0); }
    internal static void BendNatk6(Ent self) { SetAnimofs(self, AnimBenderNuts, 6, BendNatk7); AiFace(self); }
    internal static void BendNatk5(Ent self) { SetAnimofs(self, AnimBenderNuts, 5, BendNatk6); AiFace(self); BendShot(self, -1); }
    internal static void BendNatk4(Ent self) { SetAnimofs(self, AnimBenderNuts, 4, BendNatk5); AiFace(self); }
    internal static void BendNatk3(Ent self) { SetAnimofs(self, AnimBenderNuts, 3, BendNatk4); AiFace(self); BendShot(self, -2); }
    internal static void BendNatk2(Ent self) { SetAnimofs(self, AnimBenderNuts, 2, BendNatk3); AiFace(self); }

    internal static void BendNatk1(Ent self)
    {
        SetAnimofs(self, AnimBenderNuts, 1, BendNatk2);
        PlaySound(self, ChWeaponSingle, "bend/gun.wav", 1, AttnNorm);
        AiFace(self);
        BendShot(self, 0);
    }

    internal static void BendPain1(Ent self)
    {
        MonsterAnimate(self, AnimBenderPain, 7, BendPain1, BendRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                PlaySound(self, ChWeaponSingle, "bend/auw.wav", 1, AttnNorm);
                break;
            case 5:
                AiPain(self, 4);
                break;
            case 6:
                AiPain(self, 6);
                break;
        }
    }

    internal static void BendPaina1(Ent self)
    {
        MonsterAnimate(self, AnimBenderPaina, 9, BendPaina1, BendRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                PlaySound(self, ChWeaponSingle, "bend/auw2.wav", 1, AttnNorm);
                break;
            case 6:
                AiPain(self, 4);
                break;
            case 7:
                AiPain(self, 6);
                break;
        }
    }

    internal static void BendPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        float r = Random();
        if (r < 0.5f)
        {
            self.PainFinished = Time + 1;
            BendPain1(self);
        }
        else
        {
            self.PainFinished = Time + 1;
            BendPaina1(self);
        }
    }

    internal static void BendDie1(Ent self)
    {
        MonsterAnimate(self, AnimBenderDie, 13, BendDie1, CorpseThink);
        switch (self.Walkframe + 1)
        {
            case 1:
                PlaySound(self, ChWeaponSingle, "bend/die.wav", 1, AttnNorm);
                break;
        }
    }

    internal static void BendDiea1(Ent self)
    {
        MonsterAnimate(self, AnimBenderDiea, 14, BendDiea1, CorpseThink);
        switch (self.Walkframe + 1)
        {
            case 1:
                PlaySound(self, ChWeaponSingle, "bend/die1.wav", 1, AttnNorm);
                break;
        }
    }

    internal static void BendDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        self.AmmoNails = 5;
        DropBackpack(self);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/h_bender.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        self.Solid = SolidNot;
        if (Random() < 0.5f)
            BendDie1(self);
        else
            BendDiea1(self);
    }

    internal static void BendMelee(Ent self)
    {
        if (Random() > 0.5f)
            BendAtka1(self);
        else
            BendAtk1(self);
    }

    internal static void BendMissile(Ent self)
    {
        if (self.AttackFinished > Time)
            return;
        if (Random() > 0.33f)
        {
            BendNatk1(self);
            self.PainFinished = Time + 1;
        }
    }

    internal static void SpawnMonsterBender(Ent self) { MonsterStart(self, true, Monsters.Bender); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 250;
        actor.Gibhealth = -40;
        actor.ThStand = BendStand1;
        actor.ThWalk = BendWalk1;
        actor.ThRun = BendRun1;
        actor.ThMelee = BendMelee;
        actor.ThPain = BendPain;
        actor.ThDie = BendDie;
        actor.ThMissile = BendMissile;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "bend/idle2.wav", 1, AttnNorm);
        return true;
    }

    internal static string BenderQuote(float bnum)
    {
        switch (bnum)
        {
            case 1:
                return "kirby/bender_quote_dookie.wav";
            case 2:
                return "kirby/bender_quote_hot.wav";
            case 3:
                return "kirby/bender_quote_tramp.wav";
            case 4:
                return "kirby/bender_quote_beep.wav";
            case 5:
                return "kirby/bender_quote_aboutyou.wav";
            case 6:
                return "kirby/bender_quote_beepboom.wav";
            case 7:
                return "kirby/bender_quote_dundun.wav";
            case 8:
                return "kirby/bender_quote_feelbad.wav";
            case 9:
                return "kirby/bender_quote_free.wav";
            case 10:
                return "kirby/bender_quote_head.wav";
            case 11:
                return "kirby/bender_quote_inpain.wav";
            case 12:
                return "kirby/bender_quote_mumble.wav";
            case 13:
                return "kirby/bender_quote_rumbling.wav";
            case 14:
                return "kirby/bender_quote_toilet.wav";
            case 15:
                return "kirby/bender_quote_touching.wav";
            case 16:
                return "kirby/bender_quote_uhoh.wav";
        }
        return "kirby/bender_quote_bite.wav";
    }

    internal static void StarBenderExplode(Ent self)
    {
        TRadiusDamage(self, self.Owner, 120, self.Projectiledeathtype, self.Owner);
        SendEffect(QuakeEffectId.Explosion, self.Origin, Vector3.Zero, 1);
        PlaySound(self, ChWeaponSingle, "weapons/r_exp3", 1, AttnNorm);
        Ent exp = SpawnEntity();
        exp.Nextthink = Time;
        SetThink(exp, SExplode1);
        SetModel(exp, "progs/s_explod.spr");
        SetSize(exp, Vector3.Zero, Vector3.Zero);
        SetOrigin(exp, self.Origin);
        Delete(self);
    }

    internal static void StarBenderTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (toucher.Solid == SolidTrigger)
            return;
        StarBenderExplode(self);
    }

    internal static void StarBenderThrowFire(Ent actor, EntitySlot weaponentity)
    {
        MakeVectors(actor.VAngle);
        float bulletSpeed = 1000;
        Vector3 org = CenterOrViewOfs(actor);
        Vector3 dir = QcAimFromorg(actor, org, bulletSpeed);
        Vector3 spread = V(0.04f, 0.04f, 0);
        Vector3 spreadDir = dir + (Crandom() * spread.X) * v_right + (Crandom() * spread.Y) * v_up;
        Ent head = LaunchSpike(actor, org, spreadDir);
        head.Solid = SolidBbox;
        SetMovetype(head, MovetypeToss);
        head.Classname = "bender_head";
        head.Projectiledeathtype = DeathType.Of(QuakeWeaponId.Star);
        head.Velocity = dir * bulletSpeed + v_up * 50;
        SetTouch(head, StarBenderTouch);
        SetModel(head, "progs/h_bender.mdl");
        head.Dmg = 50;
        SetSize(head, Vector3.Zero, Vector3.Zero);
        Vector3 headSpin = Vector3.Zero;
        headSpin.Y = (300 + Random() * 600);
        head.Avelocity = headSpin;
        SetThink(head, Delete);
        head.Nextthink = Time + 7;
        if (Random() <= 0.2f)
            PlaySound(head, ChWeaponSingle, "kirby/bender_scream2.wav", 1, AttnNorm);
        else
            PlaySound(head, ChWeaponSingle, "kirby/bender_scream.wav", 1, AttnNorm);
    }

    internal static void StarBenderThrow(Ent actor, EntitySlot weaponentity)
    {
        PlaySound(actor, ChWeaponSingle, "weapons/sword_swing", 1, AttnNorm);
        StarBenderThrowFire(actor, weaponentity);
        if (IsPlayer(actor))
            PlayerShot1(actor);
        WepGenericShot1(actor[weaponentity]);
        WeaponPrepareattack(QuakeWeaponId.Star, actor, weaponentity, 1);
    }

    internal static void StarBenderFrame(Ent actor, EntitySlot weaponentity, float fire)
    {
        if (((int)fire & 1) == 0 && Time >= actor.StarLastbend && !(Time < actor.WeaponAttackFinished))
        {
            QuakeMonsterScript? mon = Monsters.ById(actor.StatKirbyType);
            if (mon == Monsters.Bender)
            {
                if (Random() < 0.8f)
                {
                    actor.StarLastbend = Time + 1;
                    return;
                }
                float bnum = Floor(Random() * (BenderQuotes + 1));
                PlaySound(actor, ChWeaponSingle, BenderQuote(bnum), 1, AttnNorm);
                actor.StarLastbend = Time + 5 + (Random() * 4);
            }
        }
    }

    internal static void StarFire(QuakeMonsterScript? self, Ent actor, EntitySlot weaponentity)
    {
        if (actor.StatKirbyState == KirbyFlying)
            actor.StatKirbyState = KirbyNormal;
        StarBenderThrow(actor, weaponentity);
    }
}
