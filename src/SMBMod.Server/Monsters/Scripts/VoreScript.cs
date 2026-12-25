#nullable disable warnings
// Converted from common/monsters/monster/vore.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class VoreScript
{
    internal const int AnimShalAttack = 0;
    internal const int AnimShalPain = 11;
    internal const int AnimShalDeath = 16;
    internal const int AnimShalWalk = 23;

    internal static void ShalStand(Ent self) { SetAnimofs(self, AnimShalWalk, 1, ShalStand); AiStand(self); }
    internal static void ShalWalk12(Ent self) { SetAnimofs(self, AnimShalWalk, 1, ShalWalk1); AiWalk(self, 5); }
    internal static void ShalWalk11(Ent self) { SetAnimofs(self, AnimShalWalk, 12, ShalWalk12); AiWalk(self, 4); }
    internal static void ShalWalk10(Ent self) { SetAnimofs(self, AnimShalWalk, 11, ShalWalk11); AiWalk(self, 0); MonsterFootstep(self, false); }
    internal static void ShalWalk9(Ent self) { SetAnimofs(self, AnimShalWalk, 10, ShalWalk10); AiWalk(self, 5); }
    internal static void ShalWalk8(Ent self) { SetAnimofs(self, AnimShalWalk, 9, ShalWalk9); AiWalk(self, 6); }
    internal static void ShalWalk7(Ent self) { SetAnimofs(self, AnimShalWalk, 8, ShalWalk8); AiWalk(self, 5); }
    internal static void ShalWalk6(Ent self) { SetAnimofs(self, AnimShalWalk, 7, ShalWalk7); AiWalk(self, 0); MonsterFootstep(self, false); }
    internal static void ShalWalk5(Ent self) { SetAnimofs(self, AnimShalWalk, 6, ShalWalk6); AiWalk(self, 0); }
    internal static void ShalWalk4(Ent self) { SetAnimofs(self, AnimShalWalk, 5, ShalWalk5); AiWalk(self, 0); }
    internal static void ShalWalk3(Ent self) { SetAnimofs(self, AnimShalWalk, 4, ShalWalk4); AiWalk(self, 0); MonsterFootstep(self, false); }
    internal static void ShalWalk2(Ent self) { SetAnimofs(self, AnimShalWalk, 3, ShalWalk3); AiWalk(self, 4); }

    internal static void ShalWalk1(Ent self)
    {
        SetAnimofs(self, AnimShalWalk, 2, ShalWalk2);
        if (Random() < 0.2f)
        {
            if (IsQBJMap())
                PlaySound(self, ChVoice, "shalrath/shalrath_idle.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "shalrath/idle.wav", 1, AttnIdle);
        }
        AiWalk(self, 6);
    }

    internal static void ShalRun12(Ent self) { SetAnimofs(self, AnimShalWalk, 1, ShalRun1); AiRun(self, 5); }
    internal static void ShalRun11(Ent self) { SetAnimofs(self, AnimShalWalk, 12, ShalRun12); AiRun(self, 4); }
    internal static void ShalRun10(Ent self) { SetAnimofs(self, AnimShalWalk, 11, ShalRun11); AiRun(self, 0); }
    internal static void ShalRun9(Ent self) { SetAnimofs(self, AnimShalWalk, 10, ShalRun10); AiRun(self, 5); MonsterFootstep(self, false); }
    internal static void ShalRun8(Ent self) { SetAnimofs(self, AnimShalWalk, 9, ShalRun9); AiRun(self, 6); }
    internal static void ShalRun7(Ent self) { SetAnimofs(self, AnimShalWalk, 8, ShalRun8); AiRun(self, 5); }
    internal static void ShalRun6(Ent self) { SetAnimofs(self, AnimShalWalk, 7, ShalRun7); AiRun(self, 0); MonsterFootstep(self, false); }
    internal static void ShalRun5(Ent self) { SetAnimofs(self, AnimShalWalk, 6, ShalRun6); AiRun(self, 0); }
    internal static void ShalRun4(Ent self) { SetAnimofs(self, AnimShalWalk, 5, ShalRun5); AiRun(self, 0); }
    internal static void ShalRun3(Ent self) { SetAnimofs(self, AnimShalWalk, 4, ShalRun4); AiRun(self, 0); MonsterFootstep(self, false); }
    internal static void ShalRun2(Ent self) { SetAnimofs(self, AnimShalWalk, 3, ShalRun3); AiRun(self, 4); }

    internal static void ShalRun1(Ent self)
    {
        SetAnimofs(self, AnimShalWalk, 2, ShalRun2);
        if (Random() < 0.2f)
        {
            if (IsQBJMap())
                PlaySound(self, ChVoice, "shalrath/shalrath_idle.wav", 1, AttnIdle);
            else
                PlaySound(self, ChVoice, "shalrath/idle.wav", 1, AttnIdle);
        }
        AiRun(self, 6);
    }

    internal static void ShalAttack11(Ent self) { SetAnimofs(self, AnimShalAttack, 11, ShalRun1); AiFace(self); }
    internal static void ShalAttack10(Ent self) { SetAnimofs(self, AnimShalAttack, 10, ShalAttack11); AiFace(self); }
    internal static void ShalAttack9(Ent self) { SetAnimofs(self, AnimShalAttack, 9, ShalAttack10); ShalMissile(self); }
    internal static void ShalAttack8(Ent self) { SetAnimofs(self, AnimShalAttack, 8, ShalAttack9); AiFace(self); }
    internal static void ShalAttack7(Ent self) { SetAnimofs(self, AnimShalAttack, 7, ShalAttack8); AiFace(self); }
    internal static void ShalAttack6(Ent self) { SetAnimofs(self, AnimShalAttack, 6, ShalAttack7); AiFace(self); }
    internal static void ShalAttack5(Ent self) { SetAnimofs(self, AnimShalAttack, 5, ShalAttack6); AiFace(self); }
    internal static void ShalAttack4(Ent self) { SetAnimofs(self, AnimShalAttack, 4, ShalAttack5); AiFace(self); }
    internal static void ShalAttack3(Ent self) { SetAnimofs(self, AnimShalAttack, 3, ShalAttack4); AiFace(self); }
    internal static void ShalAttack2(Ent self) { SetAnimofs(self, AnimShalAttack, 2, ShalAttack3); AiFace(self); }

    internal static void ShalAttack1(Ent self)
    {
        SetAnimofs(self, AnimShalAttack, 1, ShalAttack2);
        if (IsQBJMap())
            PlaySound(self, ChVoice, "shalrath/shalrath_attack.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "shalrath/attack.wav", 1, AttnNorm);
        AiFace(self);
    }

    internal static void ShalPain5(Ent self) { SetAnimofs(self, AnimShalPain, 5, ShalRun1); }
    internal static void ShalPain4(Ent self) { SetAnimofs(self, AnimShalPain, 4, ShalPain5); }
    internal static void ShalPain3(Ent self) { SetAnimofs(self, AnimShalPain, 3, ShalPain4); }
    internal static void ShalPain2(Ent self) { SetAnimofs(self, AnimShalPain, 2, ShalPain3); }
    internal static void ShalPain1(Ent self) { SetAnimofs(self, AnimShalPain, 1, ShalPain2); }
    internal static void ShalDeath7(Ent self) { SetAnimofs(self, AnimShalDeath, 7, ShalDeath7); CorpseThink(self); }
    internal static void ShalDeath6(Ent self) { SetAnimofs(self, AnimShalDeath, 6, ShalDeath7); }
    internal static void ShalDeath5(Ent self) { SetAnimofs(self, AnimShalDeath, 5, ShalDeath6); }
    internal static void ShalDeath4(Ent self) { SetAnimofs(self, AnimShalDeath, 4, ShalDeath5); }
    internal static void ShalDeath3(Ent self) { SetAnimofs(self, AnimShalDeath, 3, ShalDeath4); }
    internal static void ShalDeath2(Ent self) { SetAnimofs(self, AnimShalDeath, 2, ShalDeath3); }
    internal static void ShalDeath1(Ent self) { SetAnimofs(self, AnimShalDeath, 1, ShalDeath2); }

    internal static void ShalrathPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (IsQBJMap())
            PlaySound(self, ChVoice, "shalrath/shalrath_pain.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "shalrath/pain.wav", 1, AttnNorm);
        self.PainFinished = Time + 3;
        ShalPain1(self);
    }

    internal static void ShalrathDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                if (IsQBJMap())
                    ThrowGib(self, inflictor, "progs/gibs/gibhead_vore.mdl", self.Health);
                else
                    ThrowGib(self, inflictor, "progs/h_shal.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        if (IsQBJMap())
            PlaySound(self, ChVoice, "shalrath/shalrath_death.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "shalrath/death.wav", 1, AttnNorm);
        ShalDeath1(self);
        self.Solid = SolidNot;
    }

    internal static void ShalMissile(Ent self)
    {
        Vector3 dir = Normalize((self.Enemy.Origin + V(0, 0, 10)) - self.Origin);
        self.Effects |= EfMuzzleflash;
        PlaySound(self, ChWeaponSingle, "shalrath/attack2.wav", 1, AttnNorm);
        Ent missile = SpawnEntity();
        missile.Flags = FlProjectile;
        missile.Classname = "vore_ball";
        missile.Owner = self;
        missile.Projectiledeathtype = DeathType.Magic(DeathType.Vore);
        missile.Clipgroup = self.Clipgroup;
        missile.Solid = SolidBbox;
        SetMovetype(missile, MovetypeFlymissile);
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        missile.Origin = self.Origin + V(0, 0, 10);
        missile.Velocity = dir * 400;
        missile.Avelocity = V(300, 300, 300);
        missile.Nextthink = Time;
        missile.Count = Time + 10;
        SetThink(missile, ShalHome);
        missile.Enemy = self.Enemy;
        SetTouch(missile, ShalMissileTouch);
        Push(Lists.Projectiles, missile);
        CsqcProjectile(missile, false, QuakeProjectileId.VoreSpike, true);
    }

    internal static void ShalHome(Ent self)
    {
        Vector3 vtemp = self.Enemy.Origin + V(0, 0, 10);
        if (self.Enemy.Health < 1 || (self.Enemy.Flags & FlNotarget) != 0 || Time > self.Count)
        {
            Delete(self);
            return;
        }
        Vector3 dir = Normalize(vtemp - self.Origin);
        self.Velocity = dir * 250;
        self.Nextthink = Time;
        SetThink(self, ShalHome);
    }

    internal static void ShalMissileTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (toucher.Monsterdef is not null && (toucher.Monsterdef.Spawnflags & MonsterBit.Undead) != 0)
            TDamage(toucher, self, self, 110, self.Projectiledeathtype);
        TRadiusDamage(self, self.Owner, 40, self.Projectiledeathtype, World);
        PlaySound(self, ChWeaponSingle, "weapons/r_exp3", 1, AttnNorm);
        SendEffect(QuakeEffectId.Explosion, self.Origin, Vector3.Zero, 1);
        Ent newmis = SpawnEntity();
        SetMovetype(newmis, MovetypeNone);
        newmis.Solid = SolidNot;
        SetModel(newmis, "progs/s_explod.spr");
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        SetOrigin(newmis, Findbetterlocation(self.Origin, 8));
        SExplode1(newmis);
        Delete(self);
    }

    internal static void SpawnMonsterShalrath(Ent self)
    {
        if (Substring(World.Model, 0, 9) == "maps/mcj_")
        {
            MonsterStart(self, true, Monsters.Enderman);
            return;
        }
        if (CoopMode == 2 && Random() < 0.2f)
        {
            MonsterStart(self, true, Monsters.Legond);
            return;
        }
        MonsterStart(self, true, Monsters.Vore);
    }

    internal static void SpawnMonsterRider(Ent self) { MonsterStart(self, true, Monsters.Vore); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (IsQBJMap())
        {
            SetModel(actor, "progs/shalrath_qbj.mdl");
            SetSize(actor, self.Mins, self.Maxs);
        }
        actor.Health = 400;
        actor.Gibhealth = -90;
        actor.ThStand = ShalStand;
        actor.ThWalk = ShalWalk1;
        actor.ThRun = ShalRun1;
        actor.ThDie = ShalrathDie;
        actor.ThPain = ShalrathPain;
        actor.ThMissile = ShalAttack1;
        actor.Steptype = FsTypelight;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        if (IsQBJMap())
            PlaySound(actor, ChVoice, "shalrath/shalrath_sight.wav", 1, AttnNorm);
        else
            PlaySound(actor, ChVoice, "shalrath/sight.wav", 1, AttnNorm);
        return true;
    }

    internal static void SendCSQCStarBeam(Vector3 start, Vector3 end, Vector3 ang) { Broadcast("starbeam", start, end, ang); }

    internal static void StarVoreWhipAttack(Ent actor, EntitySlot weaponentity, float offset)
    {
        MakeVectors(actor.Angles);
        Vector3 org = WShotorg(actor, weaponentity) + v_right * 8;
        Vector3 end = org + v_forward * 140 + v_up * (18 * offset);
        TraceLine(org, end, MoveNormal, actor);
        SendCSQCStarBeam(org, trace_endpos, actor.Angles);
        if (trace_ent.Takedamage != 0)
            TDamage(trace_ent, actor, actor, 30, DeathType.Of(QuakeWeaponId.Star));
    }

    internal static void StarVoreWhipAnim(Ent self)
    {
        Ent actor = self.Owner;
        EntitySlot weaponentity = self.WeaponentityFld;
        float offset = 5 - self.MFrame;
        StarVoreWhipAttack(actor, weaponentity, offset);
        self.MFrame += 1;
        WepSetAnim(self, self.MFrame, StarVoreWhipAnim);
        if (self.MFrame > 5)
        {
            self.MFrame = 0;
            WReady(self);
            return;
        }
    }

    internal static void StarVoreWhip(Ent actor, EntitySlot weaponentity)
    {
        if (IsPlayer(actor))
            PlayerShot1(actor);
        PlaySound(actor, ChWeaponSingle, "kirby/beam_whip.wav", 1, AttnNorm);
        actor[weaponentity].MFrame = 0;
        StarVoreWhipAnim(actor[weaponentity]);
        WeaponPrepareattack(QuakeWeaponId.Star, actor, weaponentity, 1.2f);
    }

    internal static void StarFire(QuakeMonsterScript? self, Ent actor, EntitySlot weaponentity)
    {
        if (actor.StatKirbyState == KirbyFlying)
            actor.StatKirbyState = KirbyNormal;
        StarVoreWhip(actor, weaponentity);
    }
}
