#nullable disable warnings
// Converted from common/monsters/monster/mourning_wood.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class MourningWoodScript
{
    internal static void MwAnim(Ent self, Action<Ent>? tnk)
    {
        self.Walkframe += 1;
        if (self.Walkframe > 3)
            self.Walkframe = 0;
        self.Frame = self.Walkframe;
        self.Nextthink = Time + 0.1f;
        SetThink(self, tnk);
    }

    internal static void MwStand1(Ent self) { MwAnim(self, MwStand1); AiStand(self); }
    internal static void MwWalk6(Ent self) { MwAnim(self, MwWalk1); AiWalk(self, 3); }
    internal static void MwWalk5(Ent self) { MwAnim(self, MwWalk6); AiWalk(self, 3); }
    internal static void MwWalk4(Ent self) { MwAnim(self, MwWalk5); AiWalk(self, 4); }
    internal static void MwWalk3(Ent self) { MwAnim(self, MwWalk4); AiWalk(self, 3); }
    internal static void MwWalk2(Ent self) { MwAnim(self, MwWalk3); AiWalk(self, 2); }
    internal static void MwWalk1(Ent self) { MwAnim(self, MwWalk2); AiWalk(self, 3); }

    internal static void MwGreekFireTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (toucher.Solid == SolidTrigger)
            return;
        float contents = PointContents(self.Origin);
        if (contents == ContentSky || contents == ContentWater)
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
    }

    internal static void MwGreekFire(Ent self)
    {
        PlaySound(self, ChWeaponA, "mourning_wood/greek_fire.wav", 1, AttnBoss);
        Vector3 org = CenterOrViewOfs(self);
        float maxflames = 3;
        for (int j = 0; j < maxflames; j += 1)
        {
            Ent newmis = LaunchSpike(self, org, Vector3.Zero);
            newmis.Projectiledeathtype = DeathType.MourningWood;
            newmis.Dmg = 3;
            newmis.Classname = "greek_fire";
            SetTouch(newmis, MwGreekFireTouch);
            SetSize(newmis, Vector3.Zero, Vector3.Zero);
            SetThink(newmis, Delete);
            newmis.Nextthink = Time + 7;
            newmis.Gravity = 0.3f;
            SetMovetype(newmis, MovetypeToss);
            newmis.Angles = Vector3.Zero;
            newmis.Avelocity = Vector3.Zero;
            newmis.Velocity = RandomVec() * 200;
            newmis.Velocity = newmis.Velocity with { Z = 300 };
            CsqcProjectile(newmis, true, QuakeProjectileId.GreekFire, true);
        }
    }

    internal static void MwAtkc6(Ent self) { MwAnim(self, MwRun1); MwGreekFire(self); }
    internal static void MwAtkc5(Ent self) { MwAnim(self, MwAtkc6); MwGreekFire(self); }
    internal static void MwAtkc4(Ent self) { MwAnim(self, MwAtkc5); MwGreekFire(self); }
    internal static void MwAtkc3(Ent self) { MwAnim(self, MwAtkc4); MwGreekFire(self); }
    internal static void MwAtkc2(Ent self) { MwAnim(self, MwAtkc3); MwGreekFire(self); }
    internal static void MwAtkc1(Ent self) { MwAnim(self, MwAtkc2); AiFace(self); self.AttackFinished = Time + 2 + (Random() * 2); }

    internal static void MwFlamewoodFire(Ent self)
    {
        PlaySound(self, ChWeaponA, "mourning_wood/wood_fire.wav", 1, AttnBoss);
        Vector3 org = CenterOrViewOfs(self);
        Vector3 dir = Normalize(CenterOrViewOfs(self.Enemy) - org);
        Ent newmis = LaunchSpike(self, org, dir);
        newmis.Projectiledeathtype = DeathType.MourningWood;
        newmis.Classname = "flamewood";
        newmis.Dmg = 20;
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Velocity = dir * 500;
        CsqcProjectile(newmis, true, QuakeProjectileId.FlameWood, true);
    }

    internal static void MwAtkd15(Ent self) { MwAnim(self, MwRun1); MwFlamewoodFire(self); }
    internal static void MwAtkd14(Ent self) { MwAnim(self, MwAtkd15); }
    internal static void MwAtkd13(Ent self) { MwAnim(self, MwAtkd14); MwFlamewoodFire(self); }
    internal static void MwAtkd12(Ent self) { MwAnim(self, MwAtkd13); }
    internal static void MwAtkd11(Ent self) { MwAnim(self, MwAtkd12); MwFlamewoodFire(self); }
    internal static void MwAtkd10(Ent self) { MwAnim(self, MwAtkd11); }
    internal static void MwAtkd9(Ent self) { MwAnim(self, MwAtkd10); MwFlamewoodFire(self); }
    internal static void MwAtkd8(Ent self) { MwAnim(self, MwAtkd9); }
    internal static void MwAtkd7(Ent self) { MwAnim(self, MwAtkd8); MwFlamewoodFire(self); }
    internal static void MwAtkd6(Ent self) { MwAnim(self, MwAtkd7); }
    internal static void MwAtkd5(Ent self) { MwAnim(self, MwAtkd6); MwFlamewoodFire(self); }
    internal static void MwAtkd4(Ent self) { MwAnim(self, MwAtkd5); }
    internal static void MwAtkd3(Ent self) { MwAnim(self, MwAtkd4); MwFlamewoodFire(self); }
    internal static void MwAtkd2(Ent self) { MwAnim(self, MwAtkd3); }
    internal static void MwAtkd1(Ent self) { MwAnim(self, MwAtkd2); AiFace(self); self.AttackFinished = Time + 2 + (Random() * 2); }
    internal static void MwRun6(Ent self) { MwAnim(self, MwRun1); AiRun(self, 20); }
    internal static void MwRun5(Ent self) { MwAnim(self, MwRun6); AiRun(self, 24); }
    internal static void MwRun4(Ent self) { MwAnim(self, MwRun5); AiRun(self, 22); }
    internal static void MwRun3(Ent self) { MwAnim(self, MwRun4); AiRun(self, 24); }
    internal static void MwRun2(Ent self) { MwAnim(self, MwRun3); AiRun(self, 20); }

    internal static void MwRun1(Ent self)
    {
        MwAnim(self, MwRun2);
        if (Time >= self.AttackFinished && Random() < 0.2f)
        {
            MwAtkd1(self);
            return;
        }
        if (Time >= self.AttackFinished && Random() < 0.3f)
        {
            MwAtkc1(self);
            return;
        }
        AiRun(self, 16);
    }

    internal static void MwSuck(Ent self)
    {
        if (!self.Enemy)
            return;
        AiCharge(self, 0);
        if (VLen(self.Enemy.Origin - self.Origin) > 100)
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        float ldmg = (((Random() + Random()) + Random()) * 10);
        TDamage(self.Enemy, self, self, ldmg, DeathType.MourningWood);
        SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
        SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
        SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
        SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
        SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
        SpawnMeatSpray(self, (self.Origin + (v_forward * 16)), ((Crandom() * 100) * v_right));
    }

    internal static void MwAtk17(Ent self) { MwAnim(self, MwRun1); AiCharge(self, 18); }
    internal static void MwAtk16(Ent self) { MwAnim(self, MwAtk17); AiCharge(self, 19); MwSuck(self); }
    internal static void MwAtk15(Ent self) { MwAnim(self, MwAtk16); AiCharge(self, 20); }
    internal static void MwAtk14(Ent self) { MwAnim(self, MwAtk15); AiCharge(self, 21); }
    internal static void MwAtk13(Ent self) { MwAnim(self, MwAtk14); AiCharge(self, 22); }
    internal static void MwAtk12(Ent self) { MwAnim(self, MwAtk13); AiCharge(self, 23); MwSuck(self); }
    internal static void MwAtk11(Ent self) { MwAnim(self, MwAtk12); AiCharge(self, 24); }
    internal static void MwAtk10(Ent self) { MwAnim(self, MwAtk11); AiCharge(self, 25); }
    internal static void MwAtk9(Ent self) { MwAnim(self, MwAtk10); AiCharge(self, 26); }
    internal static void MwAtk8(Ent self) { MwAnim(self, MwAtk9); AiCharge(self, 27); MwSuck(self); }
    internal static void MwAtk7(Ent self) { MwAnim(self, MwAtk8); AiCharge(self, 26); }
    internal static void MwAtk6(Ent self) { MwAnim(self, MwAtk7); AiCharge(self, 25); }
    internal static void MwAtk5(Ent self) { MwAnim(self, MwAtk6); AiCharge(self, 24); }
    internal static void MwAtk4(Ent self) { MwAnim(self, MwAtk5); AiCharge(self, 23); MwSuck(self); }
    internal static void MwAtk3(Ent self) { MwAnim(self, MwAtk4); AiCharge(self, 22); }
    internal static void MwAtk2(Ent self) { MwAnim(self, MwAtk3); AiCharge(self, 21); }
    internal static void MwAtk1(Ent self) { MwAnim(self, MwAtk2); AiCharge(self, 20); MwSuck(self); }

    internal static void MwPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (self.Health <= 0)
            return;
        PlaySound(self, ChVoice, "mourning_wood/pain.wav", 1, AttnBoss);
        self.PainFinished = Time + 0.2f;
    }

    internal static void GibMw(Ent self)
    {
        PlaySound(self, ChVoice, "mourning_wood/death.wav", 1, AttnBoss);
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

    internal static void MwDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                GibMw(self);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        GibMw(self);
        Delete(self);
    }

    internal static void SpawnMonsterMourningWood(Ent self) { MonsterStart(self, true, Monsters.MourningWood); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 2500;
        actor.ThStand = MwStand1;
        actor.ThWalk = MwWalk1;
        actor.ThRun = MwRun1;
        actor.ThMelee = MwAtk1;
        actor.ThPain = MwPain;
        actor.ThDie = MwDie;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "mourning_wood/death.wav", 1, AttnNorm);
        return true;
    }
}
