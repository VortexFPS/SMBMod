#nullable disable warnings
// Converted from common/monsters/monster/warden.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class WardenScript
{
    internal const int AnimWardenStand = 1;
    internal const int AnimWardenWalk = 182;
    internal const int AnimWardenMelee = 243;
    internal const int AnimWardenSonic = 243;
    internal const int AnimWardenDeath = 0;
    internal const float AttnWarden = 0.2f;

    internal static void WardenDarkness(Ent self)
    {
        float drange = 250;
        if (self.Enemy)
            drange = 600;
        foreach (Ent it in InRadius(self.Origin, drange))
        {
            if (!(IsPlayer(it) && DamageValidTarget(it, self)))
                continue;
            float efftime = 6;
            float curtime = StatusTime(QuakeStatusEffectId.Darkness, it);
            if ((Time + efftime) > curtime)
                StatusApply(QuakeStatusEffectId.Darkness, it, Time + efftime, 0);
        }
    }

    internal static void WardenIdlesound(Ent self)
    {
        WardenDarkness(self);
        if (Time >= self.WardenHeartbeat)
        {
            self.WardenHeartbeat = Time + 2 + Random();
            float r = Floor(Random() * 4) + 1;
            switch (r)
            {
                default:
                case 1:
                    PlaySound(self, ChVoice, "warden/heartbeat_1.wav", 1, 0.2f);
                    break;
                case 2:
                    PlaySound(self, ChVoice, "warden/heartbeat_2.wav", 1, 0.2f);
                    break;
                case 3:
                    PlaySound(self, ChVoice, "warden/heartbeat_3.wav", 1, 0.2f);
                    break;
                case 4:
                    PlaySound(self, ChVoice, "warden/heartbeat_4.wav", 1, 0.2f);
                    break;
            }
        }
        if (Time < self.PainFinished)
            return;
        if (Random() < 0.2f && Time >= self.IdleFinished)
        {
            self.IdleFinished = Time + 2 + (Random() * 2);
            if (self.Enemy)
            {
                float r = Floor(Random() * 5) + 1;
                switch (r)
                {
                    default:
                    case 1:
                        PlaySound(self, ChVoice, "warden/angry_1.wav", 1, AttnWarden);
                        break;
                    case 2:
                        PlaySound(self, ChVoice, "warden/angry_2.wav", 1, AttnWarden);
                        break;
                    case 3:
                        PlaySound(self, ChVoice, "warden/angry_3.wav", 1, AttnWarden);
                        break;
                    case 4:
                        PlaySound(self, ChVoice, "warden/angry_4.wav", 1, AttnWarden);
                        break;
                    case 5:
                        PlaySound(self, ChVoice, "warden/angry_5.wav", 1, AttnWarden);
                        break;
                }
            }
            else if (Random() < 0.5f)
            {
                float r = Floor(Random() * 5) + 1;
                switch (r)
                {
                    default:
                    case 1:
                        PlaySound(self, ChVoice, "warden/listening_1.wav", 1, AttnWarden);
                        break;
                    case 2:
                        PlaySound(self, ChVoice, "warden/listening_2.wav", 1, AttnWarden);
                        break;
                    case 3:
                        PlaySound(self, ChVoice, "warden/listening_3.wav", 1, AttnWarden);
                        break;
                    case 4:
                        PlaySound(self, ChVoice, "warden/listening_4.wav", 1, AttnWarden);
                        break;
                    case 5:
                        PlaySound(self, ChVoice, "warden/listening_5.wav", 1, AttnWarden);
                        break;
                }
            }
            else
            {
                float r = Floor(Random() * 6) + 1;
                switch (r)
                {
                    default:
                    case 1:
                        PlaySound(self, ChVoice, "warden/tendril_clicks_1.wav", 1, AttnWarden);
                        break;
                    case 2:
                        PlaySound(self, ChVoice, "warden/tendril_clicks_2.wav", 1, AttnWarden);
                        break;
                    case 3:
                        PlaySound(self, ChVoice, "warden/tendril_clicks_3.wav", 1, AttnWarden);
                        break;
                    case 4:
                        PlaySound(self, ChVoice, "warden/tendril_clicks_4.wav", 1, AttnWarden);
                        break;
                    case 5:
                        PlaySound(self, ChVoice, "warden/tendril_clicks_5.wav", 1, AttnWarden);
                        break;
                    case 6:
                        PlaySound(self, ChVoice, "warden/tendril_clicks_6.wav", 1, AttnWarden);
                        break;
                }
            }
        }
    }

    internal static void WardenStand(Ent self)
    {
        self.Walkframe += 1;
        if (self.Walkframe < AnimWardenStand || self.Walkframe > 181)
            self.Walkframe = AnimWardenStand;
        SetAnim(self, self.Walkframe, WardenStand);
        AiStand(self);
        WardenIdlesound(self);
    }

    internal static void WardenMoveframe(Ent self)
    {
        if (self.Enemy)
            self.Walkframe += 10;
        else
            self.Walkframe += 1;
        if (self.Walkframe <= AnimWardenWalk || self.Walkframe > 242)
            self.Walkframe = AnimWardenWalk;
        if (Time >= self.Footstep && IsOnGround(self))
        {
            self.Footstep = Time + 1 + Random();
            float r = Floor(Random() * 4) + 1;
            switch (r)
            {
                default:
                case 1:
                    PlaySound(self, ChVoice, "warden/step_1.wav", 1, AttnWarden);
                    break;
                case 2:
                    PlaySound(self, ChVoice, "warden/step_2.wav", 1, AttnWarden);
                    break;
                case 3:
                    PlaySound(self, ChVoice, "warden/step_3.wav", 1, AttnWarden);
                    break;
                case 4:
                    PlaySound(self, ChVoice, "warden/step_4.wav", 1, AttnWarden);
                    break;
            }
        }
        WardenIdlesound(self);
    }

    internal static void WardenWalk(Ent self) { WardenMoveframe(self); SetAnim(self, self.Walkframe, WardenWalk); AiWalk(self, 4); }

    internal static void WardenRun(Ent self)
    {
        WardenMoveframe(self);
        SetAnim(self, self.Walkframe, WardenRun);
        self.Nextthink = Time + 0.05f;
        AiRun(self, 6);
    }

    internal static void AiMeleeWarden(Ent self, string deathtype, float meleeRange, bool checkParry)
    {
        if (!self.Enemy)
            return;
        if (!AiCheckmelee(self, meleeRange, 0))
            return;
        float ldmg = (Random() + Random() + Random()) * 20;
        TDamage(self.Enemy, self, self, ldmg, deathtype);
        if (Random() < 0.5f)
            PlaySound(self, ChVoice, "warden/attack_impact_1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "warden/attack_impact_2.wav", 1, AttnNorm);
    }

    internal static void WardenMelee10(Ent self)
    {
        SetAnimofs(self, AnimWardenMelee, 2, WardenRun);
        AiCharge(self, 3);
        self.AttackFinished = Time + 1.5f;
    }

    internal static void WardenMelee9(Ent self) { SetAnimofs(self, AnimWardenMelee, 3, WardenMelee10); AiCharge(self, 3); }
    internal static void WardenMelee8(Ent self) { SetAnimofs(self, AnimWardenMelee, 4, WardenMelee9); AiCharge(self, 3); }
    internal static void WardenMelee7(Ent self) { SetAnimofs(self, AnimWardenMelee, 5, WardenMelee8); AiCharge(self, 3); }
    internal static void WardenMelee6(Ent self) { SetAnimofs(self, AnimWardenMelee, 6, WardenMelee7); AiCharge(self, 3); }

    internal static void WardenMelee5(Ent self)
    {
        SetAnimofs(self, AnimWardenMelee, 5, WardenMelee6);
        AiCharge(self, 3);
        AiMeleeWarden(self, DeathType.Warden, 100, false);
    }

    internal static void WardenMelee4(Ent self) { SetAnimofs(self, AnimWardenMelee, 4, WardenMelee5); AiCharge(self, 3); }
    internal static void WardenMelee3(Ent self) { SetAnimofs(self, AnimWardenMelee, 3, WardenMelee4); AiCharge(self, 3); }
    internal static void WardenMelee2(Ent self) { SetAnimofs(self, AnimWardenMelee, 2, WardenMelee3); AiCharge(self, 3); }
    internal static void WardenMelee1(Ent self) { SetAnimofs(self, AnimWardenMelee, 1, WardenMelee2); AiCharge(self, 3); }

    internal static void WardenShriekTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner || toucher.Solid == SolidTrigger || toucher.Health < 1 || toucher.Takedamage == DamageNo)
            return;
        if (toucher.Monsterdef == self.Owner.Monsterdef)
            return;
        if (Time < self.AttackFinished)
            return;
        self.AttackFinished = Time + 1;
        if (toucher)
            TDamage(toucher, self, self.Owner, 20, self.Projectiledeathtype);
    }

    internal static void WardenShriekThink(Ent self)
    {
        if (Time > self.Cnt)
        {
            Delete(self);
            return;
        }
        Ent newmis = SpawnEntity();
        newmis.Classname = "sonic_boom";
        newmis.Owner = self;
        newmis.Solid = SolidNot;
        SetMovetype(newmis, MovetypeNone);
        float roll = 350 + Random() * 20;
        newmis.Angles = self.Angles;
        newmis.Angles = newmis.Angles with { Z = AngleMod(roll) };
        newmis.Effects |= EfNoshadow;
        SetModel(newmis, "progs/sonic_boom.spr");
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        SetOrigin(newmis, self.Origin);
        SubSetFade(newmis, Time, 0.5f);
        newmis.Scale = self.Scale;
        self.Scale += 0.1f;
        SetSize(self, -self.Pos1 * self.Scale, self.Pos1 * self.Scale);
        self.Nextthink = Time + 0.1f;
    }

    internal static void WardenShriekSpawn(Ent self, Vector3 org, Vector3 dir)
    {
        Ent newmis = SpawnEntity();
        newmis.Classname = "sonic_shriek";
        newmis.Owner = self;
        SetMovetype(newmis, MovetypeNoclip);
        newmis.Dphitcontentsmask = DpcontentsBody | DpcontentsCorpse;
        newmis.Solid = SolidTrigger;
        newmis.Pos1 = V(48, 48, 48);
        newmis.Projectiledeathtype = DeathType.Warden;
        newmis.Clipgroup = self.Clipgroup;
        newmis.Cnt = Time + 1.5f;
        newmis.Scale = 0.2f;
        SetSize(newmis, -newmis.Pos1 * newmis.Scale, newmis.Pos1 * newmis.Scale);
        SetOrigin(newmis, org);
        float aspeed = 500;
        newmis.Velocity = dir * aspeed;
        newmis.Nextthink = Time + 0.1f;
        SetThink(newmis, WardenShriekThink);
        SetTouch(newmis, WardenShriekTouch);
    }

    internal static void WardenSonicboom(Ent self)
    {
        if (!self.Enemy)
            return;
        float r = Floor(Random() * 4) + 1;
        switch (r)
        {
            default:
            case 1:
                PlaySound(self, ChVoice, "warden/sonic_boom1.wav", 1, AttnWarden);
                break;
            case 2:
                PlaySound(self, ChVoice, "warden/sonic_boom2.wav", 1, AttnWarden);
                break;
            case 3:
                PlaySound(self, ChVoice, "warden/sonic_boom3.wav", 1, AttnWarden);
                break;
            case 4:
                PlaySound(self, ChVoice, "warden/sonic_boom4.wav", 1, AttnWarden);
                break;
        }
        Vector3 org = self.Origin + V(0, 0, 32);
        Vector3 dir = Normalize(self.Enemy.Origin - self.Origin);
        WardenShriekSpawn(self, org, dir);
    }

    internal static void WardenSonicframe(Ent self)
    {
        self.Walkframe += 1;
        if (self.Walkframe > 288)
        {
            WardenRun(self);
            self.AttackFinished = Time + 3 + Random();
            return;
        }
        if (self.Walkframe == 257)
            WardenSonicboom(self);
        SetAnim(self, self.Walkframe, WardenSonicframe);
    }

    internal static void WardenSonic(Ent self)
    {
        self.Walkframe = AnimWardenSonic;
        SetAnim(self, self.Walkframe, WardenSonicframe);
        float r = Floor(Random() * 4) + 1;
        switch (r)
        {
            default:
            case 1:
                PlaySound(self, ChVoice, "warden/sonic_charge1.wav", 1, AttnWarden);
                break;
            case 2:
                PlaySound(self, ChVoice, "warden/sonic_charge2.wav", 1, AttnWarden);
                break;
            case 3:
                PlaySound(self, ChVoice, "warden/sonic_charge3.wav", 1, AttnWarden);
                break;
            case 4:
                PlaySound(self, ChVoice, "warden/sonic_charge4.wav", 1, AttnWarden);
                break;
        }
    }

    internal static bool WardenCheckAttack(Ent self)
    {
        if (self.EnemyRange == RangeMelee)
        {
            if (CanDamage(self.Enemy, self))
            {
                self.AttackState = AsMelee;
                return true;
            }
        }
        if (self.EnemyRange == RangeFar)
            return false;
        if (Time < self.AttackFinished)
            return false;
        if (Random() < 0.9f)
            return false;
        Ent targ = self.Enemy;
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        if (VLen(spot1 - spot2) > 600)
            return false;
        self.AttackState = AsMissile;
        self.AttackFinished = Time + (2 * 2 * Random());
        return true;
    }

    internal static void WardenPain6(Ent self) { SetAnim(self, AnimWardenStand, WardenRun); self.Colormod = self.Charmed ? V(0, 1, 0) : V(1, 1, 1); }
    internal static void WardenPain5(Ent self) { SetAnim(self, AnimWardenStand, WardenPain6); }
    internal static void WardenPain4(Ent self) { SetAnim(self, AnimWardenStand, WardenPain5); self.Colormod = V(1, 0.8f, 0.8f); }
    internal static void WardenPain3(Ent self) { SetAnim(self, AnimWardenStand, WardenPain4); }
    internal static void WardenPain2(Ent self) { SetAnim(self, AnimWardenStand, WardenPain3); AiPain(self, 6); self.Colormod = V(1, 0.6f, 0.6f); }
    internal static void WardenPain1(Ent self) { SetAnim(self, AnimWardenStand, WardenPain2); AiPain(self, 6); }

    internal static void WardenPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (Random() * 400 > damage)
            return;
        float r = Floor(Random() * 4) + 1;
        switch (r)
        {
            default:
            case 1:
                PlaySound(self, ChVoice, "warden/hurt_1.wav", 1, AttnWarden);
                break;
            case 2:
                PlaySound(self, ChVoice, "warden/hurt_2.wav", 1, AttnWarden);
                break;
            case 3:
                PlaySound(self, ChVoice, "warden/hurt_3.wav", 1, AttnWarden);
                break;
            case 4:
                PlaySound(self, ChVoice, "warden/hurt_4.wav", 1, AttnWarden);
                break;
        }
        self.PainFinished = Time + 2;
        self.Colormod = V(1, 0.9f, 0.9f);
        WardenPain1(self);
    }

    internal static void WardenDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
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
        if (Random() < 0.5f)
            PlaySound(self, ChVoice, "warden/death_1.wav", 1, AttnWarden);
        else
            PlaySound(self, ChVoice, "warden/death_2.wav", 1, AttnWarden);
        self.Solid = SolidNot;
        McmonsterDie(self, null);
    }

    internal static void SpawnMonsterWarden(Ent self) { MonsterStart(self, true, Monsters.Warden); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.YawSpeed = 70;
        actor.Health = 600;
        actor.ThStand = WardenStand;
        actor.ThWalk = WardenWalk;
        actor.ThRun = WardenRun;
        actor.ThPain = WardenPain;
        actor.ThDie = WardenDie;
        actor.ThMelee = WardenMelee1;
        actor.ThMissile = WardenSonic;
        actor.Checkattack = WardenCheckAttack;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        float r = Floor(Random() * 5) + 1;
        switch (r)
        {
            default:
            case 1:
                PlaySound(actor, ChVoice, "warden/roar_1.wav", 1, AttnWarden);
                break;
            case 2:
                PlaySound(actor, ChVoice, "warden/roar_2.wav", 1, AttnWarden);
                break;
            case 3:
                PlaySound(actor, ChVoice, "warden/roar_3.wav", 1, AttnWarden);
                break;
            case 4:
                PlaySound(actor, ChVoice, "warden/roar_4.wav", 1, AttnWarden);
                break;
            case 5:
                PlaySound(actor, ChVoice, "warden/roar_5.wav", 1, AttnWarden);
                break;
        }
        return true;
    }
}
