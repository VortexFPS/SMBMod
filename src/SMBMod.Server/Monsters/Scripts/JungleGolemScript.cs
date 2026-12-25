#nullable disable warnings
// Converted from common/monsters/monster/jungle_golem.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class JungleGolemScript
{
    internal const int AnimJungleGolem = 0;

    internal static void JungleGolemHop(Ent self, float dist, float distz)
    {
        FixedMakeVectors(self.Angles);
        Vector3 dir = v_forward * dist + v_up * distz;
        UnsetOnGround(self);
        self.Velocity = dir;
    }

    internal static void JungleGolemFireball(Ent self)
    {
        if (self.Bosswave >= 1)
            return;
        Ent targ = self.Enemy;
        PlaySound(self, ChWeaponB, "items/fireball_fire.wav", 1, AttnNorm);
        Vector3 org = self.Origin + V(0, 0, 75);
        Vector3 dir = Normalize(targ.Origin - org);
        Ent proj = LaunchFireball(self, org, dir, 500);
        proj.Projectiledeathtype = DeathType.JungleGolem;
    }

    internal static void JungleGolemStomp(Ent self)
    {
        PlaySound(self, ChWeaponSingle, "weapons/r_exp3", 1, AttnNorm);
        SendEffect(QuakeEffectId.SmokeLarge, self.Origin, Vector3.Zero, 1);
        TRadiusDamage(self, self, 150, DeathType.JungleGolem, self);
    }

    internal static float JungleGolemThinkrate(Ent self)
    {
        return (self.Bosswave >= 1) ? 0.5f : 1;
    }

    internal static void JungleGolemStand(Ent self) { SetAnim(self, AnimJungleGolem, JungleGolemStand); AiStand(self); }

    internal static void JungleGolemWalk4(Ent self)
    {
        SetAnim(self, AnimJungleGolem, JungleGolemWalk4);
        if (IsOnGround(self))
        {
            JungleGolemStomp(self);
            SetThink(self, JungleGolemWalk1);
        }
    }

    internal static void JungleGolemWalk3(Ent self) { SetAnim(self, AnimJungleGolem, JungleGolemWalk4); JungleGolemHop(self, 400, 500); }

    internal static void JungleGolemWalk2(Ent self)
    {
        SetAnim(self, AnimJungleGolem, JungleGolemWalk3);
        self.Nextthink = Time + JungleGolemThinkrate(self);
    }

    internal static void JungleGolemWalk1(Ent self)
    {
        SetAnim(self, AnimJungleGolem, JungleGolemWalk2);
        AiWalk(self, 0);
        self.Nextthink = Time + JungleGolemThinkrate(self);
    }

    internal static void JungleGolemRun4(Ent self)
    {
        SetAnim(self, AnimJungleGolem, JungleGolemRun4);
        if (IsOnGround(self))
        {
            JungleGolemStomp(self);
            SetThink(self, JungleGolemRun1);
        }
    }

    internal static void JungleGolemRun3(Ent self)
    {
        SetAnim(self, AnimJungleGolem, JungleGolemRun4);
        JungleGolemHop(self, Bound(200, VLen(self.Enemy.Origin - self.Origin) * 1.2f, 600), 600);
    }

    internal static void JungleGolemRun2(Ent self)
    {
        SetAnim(self, AnimJungleGolem, JungleGolemRun3);
        JungleGolemFireball(self);
        self.Nextthink = Time + JungleGolemThinkrate(self);
    }

    internal static void JungleGolemRun1(Ent self)
    {
        SetAnim(self, AnimJungleGolem, JungleGolemRun2);
        AiRun(self, 0);
        AiFace(self);
        self.Nextthink = Time + JungleGolemThinkrate(self);
    }

    internal static void JungleGolemPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        SpamSound(self, ChVoice, "destroyer/hit", 1, AttnNorm);
        if (self.Bosswave < 1 && self.Health <= (self.MaxHealth * 0.5f))
        {
            self.Bosswave = 1;
            Vector3 cmin = self.Mins;
            Vector3 cmax = self.Maxs;
            SetModel(self, "progs/golem_phase2.mdl");
            SetSize(self, cmin, cmax);
            self.GolemHead = MinionSpawn(self, self.Origin + V(0, 0, 78), SpawnEntity("monster"), Monsters.GolemHead);
        }
    }

    internal static void JungleGolemClearparts(Ent self)
    {
        if (self.GolemFistl)
            Delete(self.GolemFistl);
        if (self.GolemFistr)
            Delete(self.GolemFistr);
        self.GolemFistl = World;
        self.GolemFistr = World;
    }

    internal static void JungleGolemExplode(Ent self)
    {
        PlaySound(self, ChVoice, "jungle_golem/explode.wav", 1, 0.5f);
        SendEffect(QuakeEffectId.ExplosionMedium, CenterOrViewOfs(self), Vector3.Zero, 1);
    }

    internal static void JungleGolemDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        if (self.GolemHead && self.GolemHead.Health > 0)
            TDamage(self.GolemHead, self, self, self.GolemHead.MaxHealth, DeathType.Generic);
        JungleGolemClearparts(self);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                JungleGolemExplode(self);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        JungleGolemExplode(self);
        Delete(self);
    }

    internal static void FistTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            self.Count = Time;
            return;
        }
        if (toucher.Takedamage != 0)
        {
            if (Time >= self.PainFinished)
            {
                if (Time < self.Count)
                    PlaySound(self, ChWeaponSingle, "player_goat/bonk.wav", 1, AttnNorm);
                float damg = self.Dmg != 0 ? self.Dmg : 40;
                SpawnTouchblood(self, damg, toucher);
                TDamage(toucher, self, self.Realowner, damg, self.Projectiledeathtype);
                self.PainFinished = Time + 0.1f;
            }
            self.Count = Time;
        }
    }

    internal static void FistLaunch(Ent self, Ent targ)
    {
        MakeVectors(self.Owner.Angles);
        Vector3 offset = v_forward * self.Pos1.X + v_right * -self.Pos1.Y + v_up * self.Pos1.Z;
        Vector3 org = self.Owner.Origin + offset;
        Vector3 dir = Normalize(targ.Origin - org);
        SetMovetype(self, MovetypeFlymissile);
        SetAttachment(self, World, "");
        SetOrigin(self, org);
        SetTouch(self, FistTouch);
        self.Count = Time + 1;
        self.Velocity = dir * 1000;
        self.Angles = VecToAngles(self.Velocity);
        self.Cnt = 1;
    }

    internal static void FistReattach(Ent self)
    {
        SetMovetype(self, MovetypeNone);
        SetAttachment(self, self.Owner, "");
        SetOrigin(self, self.Pos1);
        SetTouch(self, null);
        self.Velocity = Vector3.Zero;
        self.Angles = Vector3.Zero;
        self.Cnt = 0;
    }

    internal static void FistThink(Ent self)
    {
        self.Nextthink = Time;
        if (self.Owner.Health <= 0 || WasFreed(self.Owner))
        {
            Delete(self);
            return;
        }
        if (self.Cnt != 0)
        {
            MakeVectors(self.Owner.Angles);
            Vector3 offset = v_forward * self.Pos1.X + v_right * -self.Pos1.Y + v_up * self.Pos1.Z;
            TeBeam(self, self.Origin, self.Owner.Origin + offset);
            if (Time >= self.Count)
            {
                Vector3 vtemp = self.Owner.Origin + offset;
                if (VLen(vtemp - self.Origin) <= 32)
                {
                    self.AttackFinished = Time + 1 + (2 * Random());
                    FistReattach(self);
                    return;
                }
                Vector3 dir = Normalize(vtemp - self.Origin);
                self.Velocity = dir * 1000;
                self.Dphitcontentsmask &= ~DpcontentsSolid;
            }
        }
        else if (Time > self.AttackFinished && self.Owner.Enemy)
        {
            self.AttackFinished = Time + 2 + (2 * Random());
            FistLaunch(self, self.Owner.Enemy);
        }
    }

    internal static void FistDelete(Ent self)
    {
        if (self.Owner)
            self.Owner[self.GolemField] = World;
        Delete(self);
    }

    internal static Ent JungleGolemSpawnfist(Ent self, string fistmdl, Vector3 offset, EntitySlot fld)
    {
        Ent fist = SpawnEntity("golem_fist");
        fist.Solid = SolidBbox;
        SetModel(fist, fistmdl);
        SetSize(fist, V(-24, -24, -16), V(24, 24, 24));
        SetMovetype(fist, MovetypeNone);
        fist.Dphitcontentsmask = DpcontentsSolid | DpcontentsBody | DpcontentsCorpse;
        fist.Pos1 = offset;
        fist.Clipgroup = self.Clipgroup;
        fist.Projectiledeathtype = DeathType.JungleGolem;
        fist.Owner = self;
        fist.Realowner = self;
        SetThink(fist, FistThink);
        fist.Nextthink = Time;
        fist.Dmg = 30;
        fist.GolemField = fld;
        fist.AttackFinished = Time + 1 + (2 * Random());
        fist.Cnt = 0;
        fist.Dtor = FistDelete;
        SetAttachment(fist, self, "");
        SetOrigin(fist, offset);
        self[fld] = fist;
        return fist;
    }

    internal static void JungleGolemSpawnparts(Ent self)
    {
        JungleGolemSpawnfist(self, "progs/golem_fist_l.mdl", V(20, 50, 50), Slot.GolemFistl);
        JungleGolemSpawnfist(self, "progs/golem_fist_r.mdl", V(20, -50, 50), Slot.GolemFistr);
    }

    internal static void SpawnMonsterJungleGolem(Ent self) { MonsterStart(self, true, Monsters.JungleGolem); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.YawSpeed = 90;
        actor.Health = 2000;
        actor.ThStand = JungleGolemStand;
        actor.ThWalk = JungleGolemWalk1;
        actor.ThRun = JungleGolemRun1;
        actor.ThPain = JungleGolemPain;
        actor.ThDie = JungleGolemDie;
        JungleGolemSpawnparts(actor);
        return true;
    }
}
