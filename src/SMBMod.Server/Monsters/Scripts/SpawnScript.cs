#nullable disable warnings
// Converted from common/monsters/monster/spawn.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class SpawnScript
{
    internal const int AnimTbabyWalk = 0;
    internal const int AnimTbabyRun = 25;
    internal const int AnimTbabyJump = 50;
    internal const int AnimTbabyFly = 56;
    internal const int AnimTbabyExp = 60;

    internal static void TbabyStand1(Ent self) { SetAnimofs(self, AnimTbabyWalk, 1, TbabyStand1); AiStand(self); }
    internal static void TbabyHang1(Ent self) { SetAnimofs(self, AnimTbabyWalk, 1, TbabyHang1); AiStand(self); }
    internal static void TbabyWalk25(Ent self) { SetAnimofs(self, AnimTbabyWalk, 25, TbabyWalk1); AiWalk(self, 2); }
    internal static void TbabyWalk24(Ent self) { SetAnimofs(self, AnimTbabyWalk, 24, TbabyWalk25); AiWalk(self, 2); }
    internal static void TbabyWalk23(Ent self) { SetAnimofs(self, AnimTbabyWalk, 23, TbabyWalk24); AiWalk(self, 2); }
    internal static void TbabyWalk22(Ent self) { SetAnimofs(self, AnimTbabyWalk, 22, TbabyWalk23); AiWalk(self, 2); }
    internal static void TbabyWalk21(Ent self) { SetAnimofs(self, AnimTbabyWalk, 21, TbabyWalk22); AiWalk(self, 2); }
    internal static void TbabyWalk20(Ent self) { SetAnimofs(self, AnimTbabyWalk, 20, TbabyWalk21); AiWalk(self, 2); }
    internal static void TbabyWalk19(Ent self) { SetAnimofs(self, AnimTbabyWalk, 19, TbabyWalk20); AiWalk(self, 2); }
    internal static void TbabyWalk18(Ent self) { SetAnimofs(self, AnimTbabyWalk, 18, TbabyWalk19); AiWalk(self, 2); }
    internal static void TbabyWalk17(Ent self) { SetAnimofs(self, AnimTbabyWalk, 17, TbabyWalk18); AiWalk(self, 2); }
    internal static void TbabyWalk16(Ent self) { SetAnimofs(self, AnimTbabyWalk, 16, TbabyWalk17); AiWalk(self, 2); }
    internal static void TbabyWalk15(Ent self) { SetAnimofs(self, AnimTbabyWalk, 15, TbabyWalk16); AiWalk(self, 2); }
    internal static void TbabyWalk14(Ent self) { SetAnimofs(self, AnimTbabyWalk, 14, TbabyWalk15); AiWalk(self, 2); }
    internal static void TbabyWalk13(Ent self) { SetAnimofs(self, AnimTbabyWalk, 13, TbabyWalk14); AiWalk(self, 2); }
    internal static void TbabyWalk12(Ent self) { SetAnimofs(self, AnimTbabyWalk, 12, TbabyWalk13); AiWalk(self, 2); }
    internal static void TbabyWalk11(Ent self) { SetAnimofs(self, AnimTbabyWalk, 11, TbabyWalk12); AiWalk(self, 2); }
    internal static void TbabyWalk10(Ent self) { SetAnimofs(self, AnimTbabyWalk, 10, TbabyWalk11); AiTurn(self); }
    internal static void TbabyWalk9(Ent self) { SetAnimofs(self, AnimTbabyWalk, 9, TbabyWalk10); AiTurn(self); }
    internal static void TbabyWalk8(Ent self) { SetAnimofs(self, AnimTbabyWalk, 8, TbabyWalk9); AiTurn(self); }
    internal static void TbabyWalk7(Ent self) { SetAnimofs(self, AnimTbabyWalk, 7, TbabyWalk8); AiTurn(self); }
    internal static void TbabyWalk6(Ent self) { SetAnimofs(self, AnimTbabyWalk, 6, TbabyWalk7); AiTurn(self); }
    internal static void TbabyWalk5(Ent self) { SetAnimofs(self, AnimTbabyWalk, 5, TbabyWalk6); AiTurn(self); }
    internal static void TbabyWalk4(Ent self) { SetAnimofs(self, AnimTbabyWalk, 4, TbabyWalk5); AiTurn(self); }
    internal static void TbabyWalk3(Ent self) { SetAnimofs(self, AnimTbabyWalk, 3, TbabyWalk4); AiTurn(self); }
    internal static void TbabyWalk2(Ent self) { SetAnimofs(self, AnimTbabyWalk, 2, TbabyWalk3); AiTurn(self); }
    internal static void TbabyWalk1(Ent self) { SetAnimofs(self, AnimTbabyWalk, 1, TbabyWalk2); AiTurn(self); }
    internal static void TbabyRun25(Ent self) { SetAnimofs(self, AnimTbabyRun, 25, TbabyRun1); AiRun(self, 2); }
    internal static void TbabyRun24(Ent self) { SetAnimofs(self, AnimTbabyRun, 24, TbabyRun25); AiRun(self, 2); }
    internal static void TbabyRun23(Ent self) { SetAnimofs(self, AnimTbabyRun, 23, TbabyRun24); AiRun(self, 2); }
    internal static void TbabyRun22(Ent self) { SetAnimofs(self, AnimTbabyRun, 22, TbabyRun23); AiRun(self, 2); }
    internal static void TbabyRun21(Ent self) { SetAnimofs(self, AnimTbabyRun, 21, TbabyRun22); AiRun(self, 2); }
    internal static void TbabyRun20(Ent self) { SetAnimofs(self, AnimTbabyRun, 20, TbabyRun21); AiRun(self, 2); }
    internal static void TbabyRun19(Ent self) { SetAnimofs(self, AnimTbabyRun, 19, TbabyRun20); AiRun(self, 2); }
    internal static void TbabyRun18(Ent self) { SetAnimofs(self, AnimTbabyRun, 18, TbabyRun19); AiRun(self, 2); }
    internal static void TbabyRun17(Ent self) { SetAnimofs(self, AnimTbabyRun, 17, TbabyRun18); AiRun(self, 2); }
    internal static void TbabyRun16(Ent self) { SetAnimofs(self, AnimTbabyRun, 16, TbabyRun17); AiRun(self, 2); }
    internal static void TbabyRun15(Ent self) { SetAnimofs(self, AnimTbabyRun, 15, TbabyRun16); AiRun(self, 2); }
    internal static void TbabyRun14(Ent self) { SetAnimofs(self, AnimTbabyRun, 14, TbabyRun15); AiRun(self, 2); }
    internal static void TbabyRun13(Ent self) { SetAnimofs(self, AnimTbabyRun, 13, TbabyRun14); AiRun(self, 2); }
    internal static void TbabyRun12(Ent self) { SetAnimofs(self, AnimTbabyRun, 12, TbabyRun13); AiRun(self, 2); }
    internal static void TbabyRun11(Ent self) { SetAnimofs(self, AnimTbabyRun, 11, TbabyRun12); AiRun(self, 2); }
    internal static void TbabyRun10(Ent self) { SetAnimofs(self, AnimTbabyRun, 10, TbabyRun11); AiFace(self); }
    internal static void TbabyRun9(Ent self) { SetAnimofs(self, AnimTbabyRun, 9, TbabyRun10); AiFace(self); }
    internal static void TbabyRun8(Ent self) { SetAnimofs(self, AnimTbabyRun, 8, TbabyRun9); AiFace(self); }
    internal static void TbabyRun7(Ent self) { SetAnimofs(self, AnimTbabyRun, 7, TbabyRun8); AiFace(self); }
    internal static void TbabyRun6(Ent self) { SetAnimofs(self, AnimTbabyRun, 6, TbabyRun7); AiFace(self); }
    internal static void TbabyRun5(Ent self) { SetAnimofs(self, AnimTbabyRun, 5, TbabyRun6); AiFace(self); }
    internal static void TbabyRun4(Ent self) { SetAnimofs(self, AnimTbabyRun, 4, TbabyRun5); AiFace(self); }
    internal static void TbabyRun3(Ent self) { SetAnimofs(self, AnimTbabyRun, 3, TbabyRun4); AiFace(self); }
    internal static void TbabyRun2(Ent self) { SetAnimofs(self, AnimTbabyRun, 2, TbabyRun3); AiFace(self); }
    internal static void TbabyRun1(Ent self) { SetAnimofs(self, AnimTbabyRun, 1, TbabyRun2); AiFace(self); }

    internal static void TarJumpTouch(Ent self, Ent toucher)
    {
        if ((self.Health <= 0 || self.Takedamage == 0))
            return;
        AiJumpbreakable(self, toucher, 20);
        if (toucher.Takedamage != 0 && toucher.Classname != self.Classname)
        {
            if (VLen(self.Velocity) > 400)
            {
                float ldmg = 10 + 10 * Random();
                TDamage(toucher, self, self, ldmg, DeathType.Spawn);
                PlaySound(self, ChWeaponSingle, "blob/hit1.wav", 1, AttnNorm);
                self.AttackFinished = Time + 0.5f;
            }
        }
        else
            PlaySound(self, ChWeaponSingle, "blob/land1.wav", 1, AttnNorm);
        if (!TCheckbottom(self))
        {
            if (IsOnGround(self))
            {
                SetTouch(self, null);
                SetThink(self, TbabyRun1);
                SetMovetype(self, MovetypeStep);
                self.Nextthink = Time + 0.1f;
            }
            return;
        }
    }

    internal static void TbabyFly4(Ent self)
    {
        SetAnimofs(self, AnimTbabyFly, 4, TbabyFly1);
        if (self.Exptime != 0)
            return;
        if (IsOnGround(self))
        {
            SetTouch(self, null);
            SetThink(self, TbabyRun1);
            SetMovetype(self, MovetypeStep);
            return;
        }
        self.Cnt += 1;
        if (self.Cnt >= 4)
            TbabyJump5(self);
    }

    internal static void TbabyFly3(Ent self) { SetAnimofs(self, AnimTbabyFly, 3, TbabyFly4); }
    internal static void TbabyFly2(Ent self) { SetAnimofs(self, AnimTbabyFly, 2, TbabyFly3); }
    internal static void TbabyFly1(Ent self) { SetAnimofs(self, AnimTbabyFly, 1, TbabyFly2); }
    internal static void TbabyJump6(Ent self) { SetAnimofs(self, AnimTbabyJump, 6, TbabyFly1); }

    internal static void TbabyJump5(Ent self)
    {
        SetAnimofs(self, AnimTbabyJump, 5, TbabyJump6);
        SetMovetype(self, MovetypeBounce);
        SetTouch(self, TarJumpTouch);
        FixedMakeVectors(self.Angles);
        self.Origin = self.Origin with { Z = self.Origin.Z + 1 };
        self.Velocity = v_forward * 600 + V(0, 0, 200);
        self.Velocity = self.Velocity with { Z = self.Velocity.Z + Random() * 150 };
        UnsetOnGround(self);
        self.Cnt = 0;
    }

    internal static void TbabyJump4(Ent self) { SetAnimofs(self, AnimTbabyJump, 4, TbabyJump5); AiFace(self); }
    internal static void TbabyJump3(Ent self) { SetAnimofs(self, AnimTbabyJump, 3, TbabyJump4); AiFace(self); }
    internal static void TbabyJump2(Ent self) { SetAnimofs(self, AnimTbabyJump, 2, TbabyJump3); AiFace(self); }
    internal static void TbabyJump1(Ent self) { SetAnimofs(self, AnimTbabyJump, 1, TbabyJump2); AiFace(self); }

    internal static void TbabyDie2(Ent self)
    {
        SetAnim(self, AnimTbabyExp, TbabyRun1);
        TRadiusDamage(self, self, 120, DeathType.Spawn, World);
        PlaySound(self, ChVoice, "blob/death1.wav", 1, AttnNorm);
        self.Origin = self.Origin - 8 * Normalize(self.Velocity);
        TeTarexplosion(self.Origin);
        Ent exp = SpawnEntity();
        exp.Nextthink = Time;
        SetThink(exp, SExplode1);
        SetModel(exp, "progs/s_explod.spr");
        SetSize(exp, Vector3.Zero, Vector3.Zero);
        SetOrigin(exp, self.Origin);
        Delete(self);
    }

    internal static void TbabyDie1(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                break;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        SetAnim(self, AnimTbabyExp, TbabyDie2);
        self.Takedamage = DamageNo;
        self.Solid = SolidNot;
    }

    internal static void TbabyChecknew(Ent self)
    {
        if (!TWalkmove(self, 0, 0))
        {
            Delete(self);
            return;
        }
        self.Enemy = self.Enemy;
        self.ThStand = TbabyStand1;
        self.ThWalk = TbabyWalk1;
        self.ThRun = TbabyRun1;
        self.ThMissile = TbabyJump1;
        self.ThMelee = TbabyJump1;
        self.ThDie = TbabyDie1;
        self.Origin = self.Origin with { Z = self.Origin.Z + 1 };
        DropToFloorQcDelayedInit(self);
        if (!TWalkmove(self, 0, 0))
        {
            self.Owner.ThPain = TbabyMitosis;
            Delete(self);
            return;
        }
        self.Takedamage = DamageAim;
        self.IdealYaw = Dot(self.Angles, V(0, 1, 0));
        if (self.YawSpeed == 0)
            self.YawSpeed = 20;
        self.ViewOfs = V(0, 0, 25);
        self.Use = MonsterUse;
        self.Flags |= FlMonster;
        self.Pausetime = -1;
        self.ThStand?.Invoke(self);
        self.Nextthink = self.Nextthink + Random() * 0.5f;
        if (!self.Damagedbycontents)
            Push(Lists.Damagedbycontents, self);
        self.Damagedbycontents = true;
    }

    internal static void TbabyMitosis(Ent targ, Ent attacker, float damage, string deathtype)
    {
        if (Time < targ.PainFinished)
            return;
        targ.PainFinished = Time;
        if (Random() < 0.35f)
        {
            Ent newSpawn = SpawnEntity();
            newSpawn.Flags = FlClone;
            newSpawn.Classname = targ.Classname;
            newSpawn.Monsterdef = targ.Monsterdef;
            SetMovetype(newSpawn, MovetypeStep);
            newSpawn.Health = 80;
            if (targ.Skin == 1)
                newSpawn.Health = 60;
            else if (targ.Skin == 2)
                newSpawn.Health = 100;
            newSpawn.Owner = targ;
            targ.ThPain = null;
            SetModel(newSpawn, targ.Model);
            SetSize(newSpawn, targ.Mins, targ.Maxs);
            newSpawn.Solid = SolidSlidebox;
            newSpawn.Skin = targ.Skin;
            newSpawn.Category = targ.Category;
            newSpawn.Movetarget = targ.Movetarget;
            SetOrigin(newSpawn, targ.Origin);
            SetThink(newSpawn, TbabyChecknew);
            newSpawn.Nextthink = Time + 0.5f;
            PlaySound(newSpawn, ChVoice, "blob/mytosis.wav", 1, AttnNorm);
        }
    }

    internal static void SpawnMonsterTarbaby(Ent self)
    {
        if (Substring(World.Model, 0, 9) == "maps/mcj_")
        {
            if (Random() < 0.33f)
                MonsterStart(self, true, Monsters.Shulker);
            else
            {
                if (Random() < 0.5f)
                    MonsterStart(self, true, Monsters.MCSlime);
                else
                    MonsterStart(self, true, Monsters.MagmaCube);
            }
            return;
        }
        MonsterStart(self, true, Monsters.Spawn);
    }

    internal static void SpawnMonsterVomit(Ent self) { MonsterStart(self, true, Monsters.Spawn); }
    internal static void SpawnMonsterVomitus(Ent self) { MonsterStart(self, true, Monsters.Spawn); }
    internal static void SpawnMonsterMeatwad(Ent self) { MonsterStart(self, true, Monsters.Spawn); }
    internal static void SpawnMonsterSpawn(Ent self) { MonsterStart(self, true, Monsters.Spawn); }
    internal static void SpawnMonsterFlyer(Ent self) { MonsterStart(self, true, Monsters.Spawn); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (IsQBJMap())
        {
            SetModel(actor, "progs/spawn_qbj.mdl");
            SetSize(actor, self.Mins, self.Maxs);
        }
        actor.Health = 80;
        actor.ThStand = TbabyStand1;
        actor.ThWalk = TbabyWalk1;
        actor.ThRun = TbabyRun1;
        actor.ThMissile = TbabyJump1;
        actor.ThMelee = TbabyJump1;
        actor.ThDie = TbabyDie1;
        if ((actor.Spawnflags & 8) != 0)
        {
            actor.ThPain = TbabyMitosis;
            actor.Skin = 2;
            actor.Health = 100;
        }
        else if ((actor.Spawnflags & 4) != 0)
        {
            actor.ThPain = TbabyMitosis;
            actor.Skin = 1;
            actor.Health = 60;
        }
        else if ((actor.Spawnflags & 2) != 0)
            actor.Skin = 0;
        else
        {
            float myskill = Skill;
            float r = myskill * 0.2f;
            r += Random();
            if (r > 0.8f && myskill > 1)
            {
                actor.ThPain = TbabyMitosis;
                actor.Skin = 2;
                actor.Health = 100;
            }
            else if (r > 0.5f)
            {
                actor.ThPain = TbabyMitosis;
                actor.Skin = 1;
                actor.Health = 60;
            }
            else
                actor.Skin = 0;
        }
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "blob/sight1.wav", 1, AttnNorm);
        return true;
    }

    internal static void StarFire(QuakeMonsterScript? self, Ent actor, EntitySlot weaponentity)
    {
        QuakeMonsterScript? mon = Monsters.Boil;
        if (mon.StarFire is not null)
            mon.StarFire?.Invoke(mon, actor, weaponentity);
    }
}
