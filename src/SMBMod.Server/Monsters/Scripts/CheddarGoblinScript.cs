#nullable disable warnings
// Converted from common/monsters/monster/cheddar_goblin.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class CheddarGoblinScript
{
    internal const int AnimCheddarStand = 0;
    internal const int AnimCheddarWalk = 16;
    internal const int AnimCheddarRun = 26;
    internal const int AnimCheddarAttack = 33;
    internal const int AnimCheddarPain = 61;
    internal const int AnimCheddarDeath = 71;

    internal static void CheddarIdleSound(Ent self)
    {
        if (Time >= self.IdleFinished && Random() < 0.17f)
        {
            self.IdleFinished = Time + 3;
            if (Random() <= 0.3f)
                PlaySound(self, ChVoice, "cheddar_goblin/idle1.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "cheddar_goblin/idle2.wav", 1, AttnIdle);
        }
    }

    internal static void CheddarStand1(Ent self)
    {
        SetThink(self, CheddarStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 15)
            self.Walkframe = 0;
        self.Frame = AnimCheddarStand + self.Walkframe;
        AiStand(self);
        if (self.Walkframe == 0)
            CheddarIdleSound(self);
    }

    internal static void CheddarWalk1(Ent self)
    {
        MonsterAnimate(self, AnimCheddarWalk, 10, CheddarWalk1, CheddarWalk1);
        float mspeed = 2;
        switch (self.Walkframe + 1)
        {
            case 1:
                CheddarIdleSound(self);
                break;
            case 2:
                mspeed = 3;
                break;
            case 3:
                mspeed = 4;
                break;
            case 4:
                mspeed = 3;
                break;
            case 5:
                mspeed = 3;
                break;
            case 6:
                mspeed = 3;
                break;
            case 7:
                mspeed = 4;
                break;
            case 8:
                mspeed = 3;
                break;
            case 9:
                mspeed = 3;
                break;
            case 10:
                mspeed = 2;
                break;
        }
        AiWalk(self, mspeed);
    }

    internal static void CheddarRun1(Ent self)
    {
        MonsterAnimate(self, AnimCheddarRun, 7, CheddarRun1, CheddarRun1);
        float mspeed = 12;
        switch (self.Walkframe + 1)
        {
            case 1:
                CheddarIdleSound(self);
                break;
            case 2:
                mspeed = 13;
                break;
            case 3:
                mspeed = 10;
                break;
            case 4:
                mspeed = 7;
                break;
            case 6:
                mspeed = 13;
                break;
            case 7:
                mspeed = 11;
                break;
        }
        AiRun(self, mspeed);
    }

    internal static void CheddarPoolTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner || toucher.Solid == SolidTrigger || toucher.Health < 1 || toucher.Takedamage == DamageNo || !DamageValidTarget(toucher, self.Owner))
            return;
        if (!DamageValidTarget(toucher, self.Owner))
            return;
        float poisontime = 7;
        float curtime = StatusTime(QuakeStatusEffectId.Poisoned, toucher);
        if ((Time + poisontime) > curtime)
            StatusApply(QuakeStatusEffectId.Poisoned, toucher, Time + poisontime, 0);
    }

    internal static void CheddarPoolAnim(Ent self)
    {
        SetThink(self, CheddarPoolAnim);
        self.Nextthink = Time + 0.1f;
        self.Walkframe += 1;
        if (self.Walkframe < 10)
            self.Frame = self.Walkframe;
        else
            Delete(self);
    }

    internal static void CheddarSpitTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner || toucher.Solid == SolidTrigger)
            return;
        if (PointContents(self.Origin) < ContentWater)
        {
            Delete(self);
            return;
        }
        if (Time >= self.Spamtime)
        {
            self.Spamtime = Time + 1;
            Particle(self.Origin, Vector3.Zero, 57, 50);
            PlaySound(self, ChWeaponSingle, "blob/land1.wav", 1, AttnNorm);
        }
        if (!self.Silent && (toucher.Takedamage != 0 || IsMonster(toucher)))
        {
            float damage = 15;
            TDamage(toucher, self, self.Owner, damage, self.Projectiledeathtype);
            if (toucher.MoveMovetype != MovetypePush)
                return;
        }
        Vector3 velNorm = Normalize(self.Velocity);
        Vector3 vec = self.Origin - velNorm;
        TraceLine(vec, vec + velNorm * 16, 0, self);
        if (trace_fraction < 1)
        {
            SetMovetype(self, MovetypeNone);
            self.Solid = SolidTrigger;
            SetModel(self, "progs/s_macpool.mdl");
            SetSize(self, V(-12, -12, 0), V(12, 12, 4));
            SetOrigin(self, trace_endpos);
            vec = trace_plane_normal;
            self.Angles = VecToAngles(vec);
            self.Angles = self.Angles with { X = self.Angles.X - 90 };
            if (!self.Silent)
                SetTouch(self, CheddarPoolTouch);
            else
                SetTouch(self, null);
            self.Frame = 0;
            self.Nextthink = Time + 4.1f;
            SetThink(self, CheddarPoolAnim);
        }
    }

    internal static void CheddarSpitAnim(Ent self)
    {
        SetThink(self, CheddarSpitAnim);
        self.Nextthink = Time + 0.1f;
        if (Time >= self.Attack2Finished)
        {
            Particle(self.Origin, Vector3.Zero, 57, 10);
            self.Attack2Finished = Time + 1;
        }
        self.Walkframe += 1;
        if (self.Walkframe > 5)
            self.Walkframe = 0;
        self.Frame = self.Walkframe;
        if (self.Velocity == Vector3.Zero)
            Delete(self);
    }

    internal static void CheddarSpit(Ent self, float offset, bool gibbing)
    {
        Ent newmis = SpawnEntity("acidspit");
        newmis.Flags = FlProjectile;
        newmis.Owner = self;
        newmis.Realowner = self;
        SetMovetype(newmis, MovetypeToss);
        newmis.Solid = SolidCorpse;
        if (gibbing)
            newmis.Dphitcontentsmask = DpcontentsSolid;
        else
            newmis.Dphitcontentsmask = DpcontentsSolid | DpcontentsBody | DpcontentsCorpse;
        FixedMakeVectors(self.Angles);
        if (gibbing)
        {
            newmis.Velocity = RandomVec() * 400;
            newmis.Velocity = newmis.Velocity with { Z = 200 };
        }
        else
        {
            newmis.Velocity = v_forward * 300 + v_right * offset;
            newmis.Velocity = newmis.Velocity with { Z = 20 };
        }
        newmis.Poisonous = true;
        newmis.Silent = gibbing;
        newmis.Projectiledeathtype = DeathType.CheddarGoblin;
        newmis.Clipgroup = self.Clipgroup;
        newmis.Avelocity = V(300, 300, 300);
        newmis.Angles = VecToAngles(newmis.Avelocity);
        SetModel(newmis, "progs/s_macspit.mdl");
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        SetOrigin(newmis, self.Origin + V(0, 0, 6));
        SetThink(newmis, CheddarSpitAnim);
        SetTouch(newmis, CheddarSpitTouch);
        newmis.Nextthink = Time + 0.1f;
        Push(Lists.Projectiles, newmis);
    }

    internal static void CheddarAtk1(Ent self)
    {
        MonsterAnimate(self, AnimCheddarAttack, 28, CheddarAtk1, CheddarRun1);
        switch (self.Walkframe + 1)
        {
            case 12:
                PlaySound(self, ChWeaponSingle, "cheddar_goblin/spit.wav", 1, AttnNorm);
                break;
            case 15:
                CheddarSpit(self, -80, false);
                break;
            case 18:
                CheddarSpit(self, 0, false);
                break;
            case 22:
                CheddarSpit(self, 80, false);
                break;
        }
    }

    internal static void CheddarAttack(Ent self) { self.AttackFinished = Time + 3; AiFace(self); CheddarAtk1(self); }

    internal static void CheddarPain1(Ent self)
    {
        MonsterAnimate(self, AnimCheddarPain, 10, CheddarPain1, CheddarRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                AiPain(self, 0);
                break;
            case 2:
                AiPain(self, 3);
                break;
        }
    }

    internal static void CheddarPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (self.AttackFinished > Time)
            return;
        float r = Random();
        if (r > 0.5f)
            PlaySound(self, ChVoice, "cheddar_goblin/pain1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "cheddar_goblin/pain2.wav", 1, AttnNorm);
        self.PainFinished = Time + 1;
        SetThink(self, CheddarPain1);
        self.Nextthink = Time;
    }

    internal static void CheddarDie1(Ent self) { MonsterAnimate(self, AnimCheddarDeath, 15, CheddarDie1, CorpseThink); }

    internal static void CheddarDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/h_grem.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                if (GameType != GametypeTd)
                {
                    for (int j = 0; j < 4; j += 1)
                        CheddarSpit(self, 0, true);
                }
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        self.Solid = SolidNot;
        PlaySound(self, ChVoice, "cheddar_goblin/death.wav", 1, AttnNorm);
        CheddarDie1(self);
    }

    internal static void SpawnMonsterCheddarGoblin(Ent self) { MonsterStart(self, true, Monsters.CheddarGoblin); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 110;
        actor.Gibhealth = -40;
        actor.ThStand = CheddarStand1;
        actor.ThWalk = CheddarWalk1;
        actor.ThRun = CheddarRun1;
        actor.ThMelee = CheddarAttack;
        actor.ThPain = CheddarPain;
        actor.ThDie = CheddarDie;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "cheddar_goblin/sight.wav", 1, AttnNorm);
        return true;
    }

    internal static void StarCheddarGoblinSpitFire(Ent actor, EntitySlot weaponentity)
    {
        Vector3 org = WShotorg(actor, weaponentity);
        MakeVectors(actor.VAngle);
        Ent newmis = SpawnEntity("acidspit");
        newmis.Flags = FlProjectile;
        newmis.Owner = actor;
        newmis.Realowner = actor;
        SetMovetype(newmis, MovetypeToss);
        newmis.Solid = SolidCorpse;
        newmis.Dphitcontentsmask = DpcontentsSolid | DpcontentsBody | DpcontentsCorpse;
        newmis.Velocity = v_forward * 500;
        newmis.Velocity = newmis.Velocity with { Z = newmis.Velocity.Z + 20 };
        newmis.Poisonous = true;
        newmis.Silent = false;
        newmis.Projectiledeathtype = DeathType.Of(QuakeWeaponId.Star);
        newmis.Clipgroup = actor.Clipgroup;
        newmis.Avelocity = V(300, 300, 300);
        newmis.Angles = VecToAngles(newmis.Avelocity);
        SetModel(newmis, "progs/s_macspit.mdl");
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        SetOrigin(newmis, org);
        SetThink(newmis, CheddarSpitAnim);
        SetTouch(newmis, CheddarSpitTouch);
        newmis.Nextthink = Time + 0.1f;
        Push(Lists.Projectiles, newmis);
    }

    internal static void StarCheddarGoblinSpitFrame(Ent self)
    {
        Ent actor = self.Owner;
        EntitySlot weaponentity = self.WeaponentityFld;
        if (Time > (actor.WeaponAttackFinished - 0.1f))
        {
            WReady(self);
            return;
        }
        WepSetAnim(self, 0, StarCheddarGoblinSpitFrame);
        StarCheddarGoblinSpitFire(actor, weaponentity);
    }

    internal static void StarCheddarGoblinSpit(Ent actor, EntitySlot weaponentity)
    {
        PlaySound(actor, ChWeaponSingle, "kirby/cheddar_spit.wav", 1, AttnNorm);
        if (IsPlayer(actor))
            PlayerShot1(actor);
        actor.WeaponAttackFinished = Time + 2;
        actor[weaponentity].MFrame = 0;
        StarCheddarGoblinSpitFrame(actor[weaponentity]);
    }

    internal static void StarCheddarGoblinEatFrame(Ent self)
    {
        Ent actor = self.Owner;
        EntitySlot weaponentity = self.WeaponentityFld;
        actor.WeaponAttackFinished = Time + 0.2f;
        self.MFrame += 1;
        if (self.MFrame > 6)
        {
            StarCheddarGoblinSpit(actor, weaponentity);
            return;
        }
        WepSetAnim(self, self.MFrame, StarCheddarGoblinEatFrame);
    }

    internal static void StarCheddarGoblinEat(Ent actor, EntitySlot weaponentity)
    {
        PlaySound(actor, ChWeaponSingle, "kirby/cheddar_eat.wav", 1, AttnNorm);
        if (IsPlayer(actor))
            PlayerShot1(actor);
        actor[weaponentity].MFrame = 0;
        StarCheddarGoblinEatFrame(actor[weaponentity]);
    }

    internal static void StarFire(QuakeMonsterScript? self, Ent actor, EntitySlot weaponentity)
    {
        if (actor.StatKirbyState == KirbyFlying)
            actor.StatKirbyState = KirbyNormal;
        StarCheddarGoblinEat(actor, weaponentity);
    }
}
