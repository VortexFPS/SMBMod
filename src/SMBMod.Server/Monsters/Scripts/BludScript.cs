#nullable disable warnings
// Converted from common/monsters/monster/blud.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class BludScript
{
    internal static void BludStand1(Ent self)
    {
        SetThink(self, BludStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 6)
            self.Walkframe = 0;
        self.Frame = 1 + self.Walkframe;
        AiStand(self);
        if (self.Walkframe == 0 && Random() < 0.2f)
            PlaySound(self, ChVoice, "monsters/blud/blidle3.wav", 1, AttnNorm);
    }

    internal static void BludWalk6(Ent self) { SetAnim(self, 12, BludWalk1); AiWalk(self, 3); }
    internal static void BludWalk5(Ent self) { SetAnim(self, 11, BludWalk6); AiWalk(self, 3); }
    internal static void BludWalk4(Ent self) { SetAnim(self, 10, BludWalk5); AiWalk(self, 4); }
    internal static void BludWalk3(Ent self) { SetAnim(self, 9, BludWalk4); AiWalk(self, 3); }
    internal static void BludWalk2(Ent self) { SetAnim(self, 8, BludWalk3); AiWalk(self, 2); }

    internal static void BludWalk1(Ent self)
    {
        SetAnim(self, 7, BludWalk2);
        if (Random() < 0.2f)
            PlaySound(self, ChanAuto, "monsters/blud/blidle4.wav", 1, AttnNorm);
        AiWalk(self, 3);
    }

    internal static void BludJumpTouch(Ent self, Ent toucher)
    {
        if (self.Health <= 0 || self.Takedamage == 0)
            return;
        if (toucher.Takedamage != 0)
        {
            float admg = 20;
            if ((self.Flags & FlFly) != 0)
                admg *= 1.5f;
            float ldmg = ((Random() + Random()) + Random()) * admg;
            TDamage(toucher, self, self, ldmg, DeathType.Blud);
            PlaySound(self, ChanBody, "monsters/blud/blood.wav", 1, AttnNorm);
            SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
            SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
            SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
            SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
            SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
            SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
        }
        SetTouch(self, null);
    }

    internal static void BludAtkc6(Ent self) { SetAnim(self, 28, BludRun1); AiFace(self); SetTouch(self, null); }
    internal static void BludAtkc5(Ent self) { SetAnim(self, 27, BludAtkc6); AiFace(self); }
    internal static void BludAtkc4(Ent self) { SetAnim(self, 26, BludAtkc5); AiFace(self); }
    internal static void BludAtkc3(Ent self) { SetAnim(self, 25, BludAtkc4); AiFace(self); }
    internal static void BludAtkc2(Ent self) { SetAnim(self, 24, BludAtkc3); AiFace(self); }

    internal static void BludAtkc1(Ent self)
    {
        SetAnim(self, 23, BludAtkc2);
        if (self.Health <= 0)
        {
            SetTouch(self, null);
            SetThink(self, BludDie1);
            return;
        }
        AiFace(self);
        PlaySound(self, ChanAuto, "monsters/blud/blatt2.wav", 1, AttnNorm);
        MakeVectors(self.Angles);
        SetTouch(self, BludJumpTouch);
        self.Origin = self.Origin with { Z = self.Origin.Z + 1 };
        SetOrigin(self, self.Origin);
        self.AttackFinished = Time + 1 + (Random() * 2);
        self.Velocity = ((v_forward * 600) + V(0, 0, 250));
        UnsetOnGround(self);
    }

    internal static void BludMovetogoal(Ent self, float dist)
    {
        if (StatusActive(QuakeStatusEffectId.Slowness, self))
            dist *= 0.5f;
        if (StatusActive(QuakeStatusEffectId.JesterSpeed, self))
            dist *= 1.5f;
        self.EnemyRange = Range(self, self.Enemy);
        if (self.Enemy && self.EnemyRange == RangeMelee && GetTouch(self) is not null && AiCheckmelee(self, 100, 0))
            GetTouch(self)?.Invoke(self, self.Enemy);
        if (!TStepdirection(self, self.IdealYaw, dist))
        {
            SetTouch(self, null);
            SetThink(self, BludRun1);
        }
    }

    internal static void BludAtkd15(Ent self) { SetAnim(self, 28, BludRun1); BludMovetogoal(self, 30); SetTouch(self, null); }
    internal static void BludAtkd14(Ent self) { SetAnim(self, 27, BludAtkd15); BludMovetogoal(self, 60); }
    internal static void BludAtkd13(Ent self) { SetAnim(self, 27, BludAtkd14); BludMovetogoal(self, 60); }
    internal static void BludAtkd12(Ent self) { SetAnim(self, 27, BludAtkd13); BludMovetogoal(self, 60); }
    internal static void BludAtkd11(Ent self) { SetAnim(self, 27, BludAtkd12); BludMovetogoal(self, 60); }
    internal static void BludAtkd10(Ent self) { SetAnim(self, 27, BludAtkd11); BludMovetogoal(self, 60); }
    internal static void BludAtkd9(Ent self) { SetAnim(self, 27, BludAtkd10); BludMovetogoal(self, 60); }
    internal static void BludAtkd8(Ent self) { SetAnim(self, 27, BludAtkd9); BludMovetogoal(self, 60); }
    internal static void BludAtkd7(Ent self) { SetAnim(self, 27, BludAtkd8); BludMovetogoal(self, 60); }
    internal static void BludAtkd6(Ent self) { SetAnim(self, 27, BludAtkd7); BludMovetogoal(self, 60); }
    internal static void BludAtkd5(Ent self) { SetAnim(self, 27, BludAtkd6); }
    internal static void BludAtkd4(Ent self) { SetAnim(self, 26, BludAtkd5); }
    internal static void BludAtkd3(Ent self) { SetAnim(self, 25, BludAtkd4); }
    internal static void BludAtkd2(Ent self) { SetAnim(self, 24, BludAtkd3); }

    internal static void BludAtkd1(Ent self)
    {
        SetAnim(self, 23, BludAtkd2);
        if (self.Health <= 0)
        {
            SetTouch(self, null);
            SetThink(self, BludDie1);
            return;
        }
        self.AttackFinished = Time + 2 + (Random() * 2);
        AiFace(self);
        PlaySound(self, ChanAuto, "monsters/blud/blatt2.wav", 1, AttnNorm);
        SetTouch(self, BludJumpTouch);
    }

    internal static void BludRise(Ent self)
    {
        Vector3 neworg = self.Origin + V(0, 0, 8);
        TraceBox(self.Origin, self.Mins, self.Maxs, neworg, MoveNormal, self);
        if (trace_fraction == 1)
        {
            self.Origin = trace_endpos;
            LinkEdict(self, true);
        }
    }

    internal static void BludRise32(Ent self) { SetAnim(self, 51, BludRun1); }
    internal static void BludRise31(Ent self) { SetAnim(self, 50, BludRise32); }
    internal static void BludRise30(Ent self) { SetAnim(self, 51, BludRise31); BludRise(self); }
    internal static void BludRise29(Ent self) { SetAnim(self, 52, BludRise30); BludRise(self); }
    internal static void BludRise28(Ent self) { SetAnim(self, 53, BludRise29); BludRise(self); }
    internal static void BludRise27(Ent self) { SetAnim(self, 54, BludRise28); BludRise(self); }
    internal static void BludRise26(Ent self) { SetAnim(self, 55, BludRise27); BludRise(self); }
    internal static void BludRise25(Ent self) { SetAnim(self, 56, BludRise26); BludRise(self); }
    internal static void BludRise24(Ent self) { SetAnim(self, 57, BludRise25); BludRise(self); }
    internal static void BludRise23(Ent self) { SetAnim(self, 58, BludRise24); BludRise(self); }
    internal static void BludRise22(Ent self) { SetAnim(self, 59, BludRise23); BludRise(self); }
    internal static void BludRise21(Ent self) { SetAnim(self, 60, BludRise22); BludRise(self); }
    internal static void BludRise20(Ent self) { SetAnim(self, 61, BludRise21); }
    internal static void BludRise19(Ent self) { SetAnim(self, 62, BludRise20); }
    internal static void BludRise18(Ent self) { SetAnim(self, 63, BludRise19); }
    internal static void BludRise17(Ent self) { SetAnim(self, 64, BludRise18); }
    internal static void BludRise16(Ent self) { SetAnim(self, 65, BludRise17); }
    internal static void BludRise15(Ent self) { SetAnim(self, 64, BludRise16); }
    internal static void BludRise14(Ent self) { SetAnim(self, 63, BludRise15); }
    internal static void BludRise13(Ent self) { SetAnim(self, 62, BludRise14); }
    internal static void BludRise12(Ent self) { SetAnim(self, 61, BludRise13); }
    internal static void BludRise11(Ent self) { SetAnim(self, 60, BludRise12); }
    internal static void BludRise10(Ent self) { SetAnim(self, 59, BludRise11); }
    internal static void BludRise9(Ent self) { SetAnim(self, 58, BludRise10); }
    internal static void BludRise8(Ent self) { SetAnim(self, 57, BludRise9); }
    internal static void BludRise7(Ent self) { SetAnim(self, 56, BludRise8); }
    internal static void BludRise6(Ent self) { SetAnim(self, 55, BludRise7); }
    internal static void BludRise5(Ent self) { SetAnim(self, 54, BludRise6); }
    internal static void BludRise4(Ent self) { SetAnim(self, 53, BludRise5); }
    internal static void BludRise3(Ent self) { SetAnim(self, 52, BludRise4); }
    internal static void BludRise2(Ent self) { SetAnim(self, 51, BludRise3); }

    internal static void BludRise1(Ent self)
    {
        SetAnim(self, 50, BludRise2);
        self.Flags |= FlFly;
        SetTouch(self, null);
        self.PainFinished = Time + 4;
        PlaySound(self, ChanAuto, "monsters/blud/blidle1.wav", 1, AttnNorm);
        ThrowGib(self, self, "progs/xtragib.mdl", self.Health);
        ThrowGib(self, self, "progs/gib1.mdl", self.Health);
        ThrowGib(self, self, "progs/bone.mdl", self.Health);
        UnsetOnGround(self);
        self.Velocity = Vector3.Zero;
    }

    internal static void BludRun6(Ent self) { SetAnim(self, 12, BludRun1); AiRun(self, 20); }
    internal static void BludRun5(Ent self) { SetAnim(self, 11, BludRun6); AiRun(self, 24); }
    internal static void BludRun4(Ent self) { SetAnim(self, 10, BludRun5); AiRun(self, 22); }
    internal static void BludRun3(Ent self) { SetAnim(self, 9, BludRun4); AiRun(self, 24); }
    internal static void BludRun2(Ent self) { SetAnim(self, 8, BludRun3); AiRun(self, 20); }

    internal static void BludRun1(Ent self)
    {
        if ((self.Flags & FlFly) == 0 && self.Health <= (self.MaxHealth * 0.5f) && Skill >= 2)
        {
            BludRise1(self);
            return;
        }
        SetAnim(self, 7, BludRun2);
        if ((self.Flags & FlFly) != 0)
        {
            if (Random() < 0.2f)
            {
                BludAtkd1(self);
                return;
            }
        }
        else if (Random() < 0.6f)
        {
            if (Random() < 0.1f)
                PlaySound(self, ChanAuto, "monsters/blud/blidle1.wav", 1, AttnNorm);
            else if (Random() < 0.2f)
                PlaySound(self, ChanAuto, "monsters/blud/blidle2.wav", 1, AttnNorm);
            BludAtkc1(self);
            return;
        }
        AiRun(self, 16);
    }

    internal static void BludSuck(Ent self)
    {
        if (!self.Enemy)
            return;
        AiCharge(self, 0);
        if (VLen(self.Enemy.Origin - self.Origin) > 100)
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        float ldmg = (((Random() + Random()) + Random()) * 10);
        TDamage(self.Enemy, self, self, ldmg, DeathType.Blud);
        PlaySound(self, ChanAuto, "monsters/blud/blidle3.wav", 1, AttnNorm);
        SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
        SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
        SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
        SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
        SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
        SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
    }

    internal static void BludAtk17(Ent self) { SetAnim(self, 45, BludRun1); AiCharge(self, 18); }
    internal static void BludAtk16(Ent self) { SetAnim(self, 44, BludAtk17); AiCharge(self, 19); BludSuck(self); }
    internal static void BludAtk15(Ent self) { SetAnim(self, 43, BludAtk16); AiCharge(self, 20); }
    internal static void BludAtk14(Ent self) { SetAnim(self, 42, BludAtk15); AiCharge(self, 21); }
    internal static void BludAtk13(Ent self) { SetAnim(self, 41, BludAtk14); AiCharge(self, 22); }
    internal static void BludAtk12(Ent self) { SetAnim(self, 40, BludAtk13); AiCharge(self, 23); BludSuck(self); }
    internal static void BludAtk11(Ent self) { SetAnim(self, 39, BludAtk12); AiCharge(self, 24); }
    internal static void BludAtk10(Ent self) { SetAnim(self, 38, BludAtk11); AiCharge(self, 25); }
    internal static void BludAtk9(Ent self) { SetAnim(self, 37, BludAtk10); AiCharge(self, 26); }
    internal static void BludAtk8(Ent self) { SetAnim(self, 36, BludAtk9); AiCharge(self, 27); BludSuck(self); }
    internal static void BludAtk7(Ent self) { SetAnim(self, 35, BludAtk8); AiCharge(self, 26); }
    internal static void BludAtk6(Ent self) { SetAnim(self, 34, BludAtk7); AiCharge(self, 25); }
    internal static void BludAtk5(Ent self) { SetAnim(self, 33, BludAtk6); AiCharge(self, 24); }
    internal static void BludAtk4(Ent self) { SetAnim(self, 32, BludAtk5); AiCharge(self, 23); BludSuck(self); }
    internal static void BludAtk3(Ent self) { SetAnim(self, 31, BludAtk4); AiCharge(self, 22); }
    internal static void BludAtk2(Ent self) { SetAnim(self, 30, BludAtk3); AiCharge(self, 21); }
    internal static void BludAtk1(Ent self) { SetAnim(self, 29, BludAtk2); AiCharge(self, 20); BludSuck(self); }

    internal static void BludGrenadeTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (toucher.Takedamage != 0)
        {
            TDamage(toucher, self, self.Owner, 10, DeathType.Blud);
            PlaySound(self, ChanWeapon, "zombie/z_hit.wav", 1, AttnNorm);
            SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
            SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
            SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
            Delete(self);
            return;
        }
        if (self.Velocity == Vector3.Zero)
            self.Avelocity = Vector3.Zero;
        if (self.Cnt != 0)
        {
            PlaySound(self, ChanWeapon, "zombie/z_miss.wav", 1, AttnNorm);
            SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
            SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
            SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
            Delete(self);
            return;
        }
        self.Cnt = 1;
    }

    internal static void BludFireGrenade(Ent self)
    {
        PlaySound(self, ChanAuto, "monsters/blud/blatt1.wav", 1, AttnNorm);
        Ent missile = SpawnEntity();
        missile.Owner = self;
        SetMovetype(missile, MovetypeBounce);
        missile.Solid = SolidBbox;
        Vector3 org = self.Origin;
        MakeVectors(self.Angles);
        missile.Velocity = Normalize(self.Enemy.Origin - org);
        missile.Velocity = missile.Velocity * 900;
        missile.Velocity = missile.Velocity with { Z = 100 };
        missile.Avelocity = V(3000, 1000, 2000);
        SetTouch(missile, BludGrenadeTouch);
        missile.Nextthink = Time + 2.5f;
        SetThink(missile, Delete);
        SetModel(missile, "progs/bone2.mdl");
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, org);
    }

    internal static void BludFireGrenade2(Ent self)
    {
        Ent missile = SpawnEntity();
        missile.Owner = self;
        SetMovetype(missile, MovetypeBounce);
        missile.Solid = SolidBbox;
        Vector3 org = self.Origin;
        MakeVectors(self.Angles);
        missile.Velocity = Normalize(self.Enemy.Origin - org);
        missile.Velocity = missile.Velocity * 700;
        missile.Velocity = missile.Velocity with { Z = 90 };
        missile.Avelocity = V(3000, 1000, 2000);
        SetTouch(missile, BludGrenadeTouch);
        missile.Nextthink = Time + 2.5f;
        SetThink(missile, Delete);
        SetModel(missile, "progs/gib2.mdl");
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, org);
    }

    internal static void BludFireGrenade3(Ent self)
    {
        Ent missile = SpawnEntity();
        missile.Owner = self;
        SetMovetype(missile, MovetypeBounce);
        missile.Solid = SolidBbox;
        Vector3 org = self.Origin;
        MakeVectors(self.Angles);
        missile.Velocity = Normalize(self.Enemy.Origin - org);
        missile.Velocity = missile.Velocity * 500;
        missile.Velocity = missile.Velocity with { Z = 80 };
        missile.Avelocity = V(3000, 1000, 2000);
        SetTouch(missile, BludGrenadeTouch);
        missile.Nextthink = Time + 2.5f;
        SetThink(missile, Delete);
        SetModel(missile, "progs/gib3.mdl");
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, org);
    }

    internal static void BludAtkb10(Ent self) { SetAnim(self, 22, BludRun1); AiFace(self); }
    internal static void BludAtkb9(Ent self) { SetAnim(self, 21, BludAtkb10); AiFace(self); BludFireGrenade3(self); }
    internal static void BludAtkb8(Ent self) { SetAnim(self, 20, BludAtkb9); AiFace(self); }
    internal static void BludAtkb7(Ent self) { SetAnim(self, 19, BludAtkb8); AiFace(self); }
    internal static void BludAtkb6(Ent self) { SetAnim(self, 18, BludAtkb7); AiFace(self); BludFireGrenade2(self); }
    internal static void BludAtkb5(Ent self) { SetAnim(self, 17, BludAtkb6); AiFace(self); }
    internal static void BludAtkb4(Ent self) { SetAnim(self, 16, BludAtkb5); AiFace(self); }
    internal static void BludAtkb3(Ent self) { SetAnim(self, 15, BludAtkb4); AiFace(self); BludFireGrenade(self); }
    internal static void BludAtkb2(Ent self) { SetAnim(self, 14, BludAtkb3); AiFace(self); }
    internal static void BludAtkb1(Ent self) { SetAnim(self, 13, BludAtkb2); AiFace(self); }
    internal static void BludPain4(Ent self) { SetAnim(self, 49, BludRun1); }
    internal static void BludPain3(Ent self) { SetAnim(self, 48, BludPain4); }
    internal static void BludPain2(Ent self) { SetAnim(self, 47, BludPain3); }
    internal static void BludPain1(Ent self) { SetAnim(self, 46, BludPain2); }

    internal static void BludPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if ((Random() * 400) > damage)
            return;
        if (self.Health <= 0)
            return;
        if (Random() < 0.2f)
            PlaySound(self, ChanAuto, "monsters/blud/blhurt2.wav", 1, AttnNorm);
        else if (Random() < 0.4f)
            PlaySound(self, ChanAuto, "monsters/blud/blhurt3.wav", 1, AttnNorm);
        else if (Random() < 0.6f)
            PlaySound(self, ChanAuto, "monsters/blud/blhurt1.wav", 1, AttnNorm);
        self.PainFinished = Time + 2;
        BludPain1(self);
    }

    internal static void GibBlud(Ent self)
    {
        ThrowGib(self, self, "progs/xtragib.mdl", self.Health);
        ThrowGib(self, self, "progs/gib1.mdl", self.Health);
        ThrowGib(self, self, "progs/bone.mdl", self.Health);
        ThrowGib(self, self, "progs/gib2.mdl", self.Health);
        ThrowGib(self, self, "progs/xtragib.mdl", self.Health);
        ThrowGib(self, self, "progs/bone2.mdl", self.Health);
        ThrowGib(self, self, "progs/gib1.mdl", self.Health);
        ThrowGib(self, self, "progs/xtragib.mdl", self.Health);
        ThrowGib(self, self, "progs/gib2.mdl", self.Health);
        ThrowGib(self, self, "progs/xtragib.mdl", self.Health);
        ThrowGib(self, self, "progs/rawbone.mdl", self.Health);
        ThrowGib(self, self, "progs/gib3.mdl", self.Health);
        ThrowGib(self, self, "progs/rawbone.mdl", self.Health);
    }

    internal static void BludDie46(Ent self) { SetAnim(self, 65, BludDie46); GibBlud(self); Delete(self); }
    internal static void BludDie45(Ent self) { SetAnim(self, 64, BludDie46); }

    internal static void BludDie44(Ent self)
    {
        SetAnim(self, 63, BludDie45);
        ThrowGib(self, self, "progs/rawbone.mdl", self.Health);
        ThrowGib(self, self, "progs/xtragib.mdl", self.Health);
    }

    internal static void BludDie43(Ent self) { SetAnim(self, 62, BludDie44); }
    internal static void BludDie42(Ent self) { SetAnim(self, 61, BludDie43); ThrowGib(self, self, "progs/gib1.mdl", self.Health); }
    internal static void BludDie41(Ent self) { SetAnim(self, 60, BludDie42); }

    internal static void BludDie40(Ent self)
    {
        SetAnim(self, 59, BludDie41);
        ThrowGib(self, self, "progs/xtragib.mdl", self.Health);
        ThrowGib(self, self, "progs/bone.mdl", self.Health);
    }

    internal static void BludDie39(Ent self) { SetAnim(self, 58, BludDie40); }
    internal static void BludDie38(Ent self) { SetAnim(self, 57, BludDie39); }

    internal static void BludDie37(Ent self)
    {
        SetAnim(self, 56, BludDie38);
        ThrowGib(self, self, "progs/xtragib.mdl", self.Health);
        ThrowGib(self, self, "progs/gib2.mdl", self.Health);
    }

    internal static void BludDie36(Ent self) { SetAnim(self, 55, BludDie37); }
    internal static void BludDie35(Ent self) { SetAnim(self, 54, BludDie36); }
    internal static void BludDie34(Ent self) { SetAnim(self, 53, BludDie35); }

    internal static void BludDie33(Ent self)
    {
        SetAnim(self, 52, BludDie34);
        ThrowGib(self, self, "progs/xtragib.mdl", self.Health);
        ThrowGib(self, self, "progs/gib2.mdl", self.Health);
    }

    internal static void BludDie32(Ent self) { SetAnim(self, 51, BludDie33); }
    internal static void BludDie31(Ent self) { SetAnim(self, 50, BludDie32); ThrowGib(self, self, "progs/xtragib.mdl", self.Health); }
    internal static void BludDie30(Ent self) { SetAnim(self, 51, BludDie31); }
    internal static void BludDie29(Ent self) { SetAnim(self, 52, BludDie30); }
    internal static void BludDie28(Ent self) { SetAnim(self, 53, BludDie29); ThrowGib(self, self, "progs/xtragib.mdl", self.Health); }
    internal static void BludDie27(Ent self) { SetAnim(self, 54, BludDie28); }
    internal static void BludDie26(Ent self) { SetAnim(self, 55, BludDie27); }
    internal static void BludDie25(Ent self) { SetAnim(self, 56, BludDie26); ThrowGib(self, self, "progs/bone.mdl", self.Health); }
    internal static void BludDie24(Ent self) { SetAnim(self, 57, BludDie25); }
    internal static void BludDie23(Ent self) { SetAnim(self, 58, BludDie24); }

    internal static void BludDie22(Ent self)
    {
        SetAnim(self, 59, BludDie23);
        ThrowGib(self, self, "progs/bone.mdl", self.Health);
        ThrowGib(self, self, "progs/xtragib.mdl", self.Health);
    }

    internal static void BludDie21(Ent self) { SetAnim(self, 60, BludDie22); }
    internal static void BludDie20(Ent self) { SetAnim(self, 61, BludDie21); }
    internal static void BludDie19(Ent self) { SetAnim(self, 62, BludDie20); }
    internal static void BludDie18(Ent self) { SetAnim(self, 63, BludDie19); ThrowGib(self, self, "progs/xtragib.mdl", self.Health); }
    internal static void BludDie17(Ent self) { SetAnim(self, 64, BludDie18); }
    internal static void BludDie16(Ent self) { SetAnim(self, 65, BludDie17); ThrowGib(self, self, "progs/rawbone.mdl", self.Health); }
    internal static void BludDie15(Ent self) { SetAnim(self, 64, BludDie16); }
    internal static void BludDie14(Ent self) { SetAnim(self, 63, BludDie15); ThrowGib(self, self, "progs/xtragib.mdl", self.Health); }
    internal static void BludDie13(Ent self) { SetAnim(self, 62, BludDie14); }
    internal static void BludDie12(Ent self) { SetAnim(self, 61, BludDie13); }

    internal static void BludDie11(Ent self)
    {
        SetAnim(self, 60, BludDie12);
        ThrowGib(self, self, "progs/xtragib.mdl", self.Health);
        ThrowGib(self, self, "progs/gib1.mdl", self.Health);
        ThrowGib(self, self, "progs/xtragib.mdl", self.Health);
        ThrowGib(self, self, "progs/bone.mdl", self.Health);
    }

    internal static void BludDie10(Ent self) { SetAnim(self, 59, BludDie11); }
    internal static void BludDie9(Ent self) { SetAnim(self, 58, BludDie10); }
    internal static void BludDie8(Ent self) { SetAnim(self, 57, BludDie9); }
    internal static void BludDie7(Ent self) { SetAnim(self, 56, BludDie8); ThrowGib(self, self, "progs/xtragib.mdl", self.Health); }
    internal static void BludDie6(Ent self) { SetAnim(self, 55, BludDie7); }
    internal static void BludDie5(Ent self) { SetAnim(self, 54, BludDie6); }
    internal static void BludDie4(Ent self) { SetAnim(self, 53, BludDie5); ThrowGib(self, self, "progs/xtragib.mdl", self.Health); }
    internal static void BludDie3(Ent self) { SetAnim(self, 52, BludDie4); }

    internal static void BludDie2(Ent self)
    {
        SetAnim(self, 51, BludDie3);
        ThrowGib(self, self, "progs/xtragib.mdl", self.Health);
        ThrowGib(self, self, "progs/gib1.mdl", self.Health);
        ThrowGib(self, self, "progs/bone.mdl", self.Health);
    }

    internal static void BludDie1(Ent self)
    {
        SetAnim(self, 50, BludDie2);
        PlaySound(self, ChanAuto, "monsters/blud/bldie.wav", 1, AttnNorm);
        self.ThDie = null;
    }

    internal static void BludDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                GibBlud(self);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        BludDie1(self);
    }

    internal static void SpawnMonsterBlud(Ent self) { MonsterStart(self, true, Monsters.Blud); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 3000;
        actor.Gibhealth = -150;
        actor.ThStand = BludStand1;
        actor.ThWalk = BludWalk1;
        actor.ThRun = BludRun1;
        actor.ThMelee = BludAtk1;
        actor.ThMissile = BludAtkb1;
        actor.ThPain = BludPain;
        actor.ThDie = BludDie;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "monsters/blud/blsight.wav", 1, AttnNorm);
        return true;
    }
}
