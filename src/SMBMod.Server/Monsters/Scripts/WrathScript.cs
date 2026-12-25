#nullable disable warnings
// Converted from common/monsters/monster/wrath.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class WrathScript
{
    internal const int AnimWrathWrthwk01 = 1;
    internal const int AnimWrathWrthaa01 = 13;
    internal const int AnimWrathWrthab01 = 27;
    internal const int AnimWrathWrthac01 = 40;
    internal const int AnimWrathWrthpa01 = 55;
    internal const int AnimWrathWrthpb01 = 61;
    internal const int AnimWrathWrthdt01 = 72;

    internal static void WrathStand1(Ent self) { SetAnimofs(self, AnimWrathWrthwk01, 1, WrathStand1); AiStand(self); }
    internal static void WrathWalk12(Ent self) { SetAnimofs(self, AnimWrathWrthwk01, 12, WrathWalk01); AiWalk(self, 8); }
    internal static void WrathWalk11(Ent self) { SetAnimofs(self, AnimWrathWrthwk01, 11, WrathWalk12); AiWalk(self, 8); }
    internal static void WrathWalk10(Ent self) { SetAnimofs(self, AnimWrathWrthwk01, 10, WrathWalk11); AiWalk(self, 8); }
    internal static void WrathWalk09(Ent self) { SetAnimofs(self, AnimWrathWrthwk01, 9, WrathWalk10); AiWalk(self, 8); }
    internal static void WrathWalk08(Ent self) { SetAnimofs(self, AnimWrathWrthwk01, 8, WrathWalk09); AiWalk(self, 8); }
    internal static void WrathWalk07(Ent self) { SetAnimofs(self, AnimWrathWrthwk01, 7, WrathWalk08); AiWalk(self, 8); }
    internal static void WrathWalk06(Ent self) { SetAnimofs(self, AnimWrathWrthwk01, 6, WrathWalk07); AiWalk(self, 8); }
    internal static void WrathWalk05(Ent self) { SetAnimofs(self, AnimWrathWrthwk01, 5, WrathWalk06); AiWalk(self, 8); }
    internal static void WrathWalk04(Ent self) { SetAnimofs(self, AnimWrathWrthwk01, 4, WrathWalk05); AiWalk(self, 8); }
    internal static void WrathWalk03(Ent self) { SetAnimofs(self, AnimWrathWrthwk01, 3, WrathWalk04); AiWalk(self, 8); }
    internal static void WrathWalk02(Ent self) { SetAnimofs(self, AnimWrathWrthwk01, 2, WrathWalk03); AiWalk(self, 8); }
    internal static void WrathWalk01(Ent self) { SetAnimofs(self, AnimWrathWrthwk01, 1, WrathWalk02); AiWalk(self, 8); }
    internal static void WrathRun12(Ent self) { SetAnimofs(self, AnimWrathWrthwk01, 12, WrathRun01); AiRun(self, 12); }
    internal static void WrathRun11(Ent self) { SetAnimofs(self, AnimWrathWrthwk01, 11, WrathRun12); AiRun(self, 12); }
    internal static void WrathRun10(Ent self) { SetAnimofs(self, AnimWrathWrthwk01, 10, WrathRun11); AiRun(self, 12); }
    internal static void WrathRun09(Ent self) { SetAnimofs(self, AnimWrathWrthwk01, 9, WrathRun10); AiRun(self, 12); }
    internal static void WrathRun08(Ent self) { SetAnimofs(self, AnimWrathWrthwk01, 8, WrathRun09); AiRun(self, 12); }
    internal static void WrathRun07(Ent self) { SetAnimofs(self, AnimWrathWrthwk01, 7, WrathRun08); AiRun(self, 12); }
    internal static void WrathRun06(Ent self) { SetAnimofs(self, AnimWrathWrthwk01, 6, WrathRun07); AiRun(self, 12); }
    internal static void WrathRun05(Ent self) { SetAnimofs(self, AnimWrathWrthwk01, 5, WrathRun06); AiRun(self, 12); }
    internal static void WrathRun04(Ent self) { SetAnimofs(self, AnimWrathWrthwk01, 4, WrathRun05); AiRun(self, 12); }
    internal static void WrathRun03(Ent self) { SetAnimofs(self, AnimWrathWrthwk01, 3, WrathRun04); AiRun(self, 12); }
    internal static void WrathRun02(Ent self) { SetAnimofs(self, AnimWrathWrthwk01, 2, WrathRun03); AiRun(self, 12); }
    internal static void WrathRun01(Ent self) { SetAnimofs(self, AnimWrathWrthwk01, 1, WrathRun02); AiRun(self, 12); }
    internal static void WrathAtA14(Ent self) { SetAnimofs(self, AnimWrathWrthaa01, 14, WrathRun01); AiCharge(self, 12); }
    internal static void WrathAtA13(Ent self) { SetAnimofs(self, AnimWrathWrthaa01, 13, WrathAtA14); AiCharge(self, 12); }
    internal static void WrathAtA12(Ent self) { SetAnimofs(self, AnimWrathWrthaa01, 12, WrathAtA13); AiCharge(self, 12); }
    internal static void WrathAtA11(Ent self) { SetAnimofs(self, AnimWrathWrthaa01, 11, WrathAtA12); WrathMissile(self, 1); }
    internal static void WrathAtA10(Ent self) { SetAnimofs(self, AnimWrathWrthaa01, 10, WrathAtA11); AiCharge(self, 12); }
    internal static void WrathAtA09(Ent self) { SetAnimofs(self, AnimWrathWrthaa01, 9, WrathAtA10); AiCharge(self, 12); }
    internal static void WrathAtA08(Ent self) { SetAnimofs(self, AnimWrathWrthaa01, 8, WrathAtA09); AiCharge(self, 12); }
    internal static void WrathAtA07(Ent self) { SetAnimofs(self, AnimWrathWrthaa01, 7, WrathAtA08); AiCharge(self, 12); }
    internal static void WrathAtA06(Ent self) { SetAnimofs(self, AnimWrathWrthaa01, 6, WrathAtA07); AiCharge(self, 12); }
    internal static void WrathAtA05(Ent self) { SetAnimofs(self, AnimWrathWrthaa01, 5, WrathAtA06); AiCharge(self, 12); }
    internal static void WrathAtA04(Ent self) { SetAnimofs(self, AnimWrathWrthaa01, 4, WrathAtA05); AiCharge(self, 12); }
    internal static void WrathAtA03(Ent self) { SetAnimofs(self, AnimWrathWrthaa01, 3, WrathAtA04); AiCharge(self, 12); }
    internal static void WrathAtA02(Ent self) { SetAnimofs(self, AnimWrathWrthaa01, 2, WrathAtA03); AiCharge(self, 12); }
    internal static void WrathAtA01(Ent self) { SetAnimofs(self, AnimWrathWrthaa01, 1, WrathAtA02); AiCharge(self, 12); }
    internal static void WrathAtB13(Ent self) { SetAnimofs(self, AnimWrathWrthab01, 13, WrathRun01); AiCharge(self, 12); }
    internal static void WrathAtB12(Ent self) { SetAnimofs(self, AnimWrathWrthab01, 12, WrathAtB13); AiCharge(self, 12); }
    internal static void WrathAtB11(Ent self) { SetAnimofs(self, AnimWrathWrthab01, 11, WrathAtB12); AiCharge(self, 12); }
    internal static void WrathAtB10(Ent self) { SetAnimofs(self, AnimWrathWrthab01, 10, WrathAtB11); AiCharge(self, 12); }
    internal static void WrathAtB09(Ent self) { SetAnimofs(self, AnimWrathWrthab01, 9, WrathAtB10); AiCharge(self, 12); }
    internal static void WrathAtB08(Ent self) { SetAnimofs(self, AnimWrathWrthab01, 8, WrathAtB09); AiCharge(self, 12); }
    internal static void WrathAtB07(Ent self) { SetAnimofs(self, AnimWrathWrthab01, 7, WrathAtB08); AiCharge(self, 12); }
    internal static void WrathAtB06(Ent self) { SetAnimofs(self, AnimWrathWrthab01, 6, WrathAtB07); WrathMissile(self, 2); }
    internal static void WrathAtB05(Ent self) { SetAnimofs(self, AnimWrathWrthab01, 5, WrathAtB06); AiCharge(self, 12); }
    internal static void WrathAtB04(Ent self) { SetAnimofs(self, AnimWrathWrthab01, 4, WrathAtB05); AiCharge(self, 12); }
    internal static void WrathAtB03(Ent self) { SetAnimofs(self, AnimWrathWrthab01, 3, WrathAtB04); AiCharge(self, 12); }
    internal static void WrathAtB02(Ent self) { SetAnimofs(self, AnimWrathWrthab01, 2, WrathAtB03); AiCharge(self, 12); }
    internal static void WrathAtB01(Ent self) { SetAnimofs(self, AnimWrathWrthab01, 1, WrathAtB02); AiCharge(self, 12); }
    internal static void WrathAtC15(Ent self) { SetAnimofs(self, AnimWrathWrthac01, 15, WrathRun01); AiCharge(self, 12); }
    internal static void WrathAtC14(Ent self) { SetAnimofs(self, AnimWrathWrthac01, 14, WrathAtC15); AiCharge(self, 12); }
    internal static void WrathAtC13(Ent self) { SetAnimofs(self, AnimWrathWrthac01, 13, WrathAtC14); AiCharge(self, 12); }
    internal static void WrathAtC12(Ent self) { SetAnimofs(self, AnimWrathWrthac01, 12, WrathAtC13); AiCharge(self, 12); }
    internal static void WrathAtC11(Ent self) { SetAnimofs(self, AnimWrathWrthac01, 11, WrathAtC12); AiCharge(self, 12); }
    internal static void WrathAtC10(Ent self) { SetAnimofs(self, AnimWrathWrthac01, 10, WrathAtC11); AiCharge(self, 12); }
    internal static void WrathAtC09(Ent self) { SetAnimofs(self, AnimWrathWrthac01, 9, WrathAtC10); AiCharge(self, 12); }
    internal static void WrathAtC08(Ent self) { SetAnimofs(self, AnimWrathWrthac01, 8, WrathAtC09); AiCharge(self, 12); }
    internal static void WrathAtC07(Ent self) { SetAnimofs(self, AnimWrathWrthac01, 7, WrathAtC08); WrathMissile(self, 3); }
    internal static void WrathAtC06(Ent self) { SetAnimofs(self, AnimWrathWrthac01, 6, WrathAtC07); AiCharge(self, 12); }
    internal static void WrathAtC05(Ent self) { SetAnimofs(self, AnimWrathWrthac01, 5, WrathAtC06); AiCharge(self, 12); }
    internal static void WrathAtC04(Ent self) { SetAnimofs(self, AnimWrathWrthac01, 4, WrathAtC05); AiCharge(self, 12); }
    internal static void WrathAtC03(Ent self) { SetAnimofs(self, AnimWrathWrthac01, 3, WrathAtC04); AiCharge(self, 12); }
    internal static void WrathAtC02(Ent self) { SetAnimofs(self, AnimWrathWrthac01, 2, WrathAtC03); AiCharge(self, 12); }
    internal static void WrathAtC01(Ent self) { SetAnimofs(self, AnimWrathWrthac01, 1, WrathAtC02); AiCharge(self, 12); }

    internal static void WrathAttack(Ent self)
    {
        float r = Random();
        if (r < 0.25f)
            WrathAtA01(self);
        else if (r < 0.65f)
            WrathAtB01(self);
        else
            WrathAtC01(self);
        PlaySound(self, ChVoice, "wrath/watt.wav", 1, AttnNorm);
    }

    internal static void WrathPnA06(Ent self) { SetAnimofs(self, AnimWrathWrthpa01, 6, WrathRun01); }
    internal static void WrathPnA05(Ent self) { SetAnimofs(self, AnimWrathWrthpa01, 5, WrathPnA06); }
    internal static void WrathPnA04(Ent self) { SetAnimofs(self, AnimWrathWrthpa01, 4, WrathPnA05); }
    internal static void WrathPnA03(Ent self) { SetAnimofs(self, AnimWrathWrthpa01, 3, WrathPnA04); }
    internal static void WrathPnA02(Ent self) { SetAnimofs(self, AnimWrathWrthpa01, 2, WrathPnA03); }
    internal static void WrathPnA01(Ent self) { SetAnimofs(self, AnimWrathWrthpa01, 1, WrathPnA02); }
    internal static void WrathPnB11(Ent self) { SetAnimofs(self, AnimWrathWrthpb01, 11, WrathRun01); }
    internal static void WrathPnB10(Ent self) { SetAnimofs(self, AnimWrathWrthpb01, 10, WrathPnB11); }
    internal static void WrathPnB09(Ent self) { SetAnimofs(self, AnimWrathWrthpb01, 9, WrathPnB10); }
    internal static void WrathPnB08(Ent self) { SetAnimofs(self, AnimWrathWrthpb01, 8, WrathPnB09); }
    internal static void WrathPnB07(Ent self) { SetAnimofs(self, AnimWrathWrthpb01, 7, WrathPnB08); }
    internal static void WrathPnB06(Ent self) { SetAnimofs(self, AnimWrathWrthpb01, 6, WrathPnB07); }
    internal static void WrathPnB05(Ent self) { SetAnimofs(self, AnimWrathWrthpb01, 5, WrathPnB06); }
    internal static void WrathPnB04(Ent self) { SetAnimofs(self, AnimWrathWrthpb01, 4, WrathPnB05); }
    internal static void WrathPnB03(Ent self) { SetAnimofs(self, AnimWrathWrthpb01, 3, WrathPnB04); }
    internal static void WrathPnB02(Ent self) { SetAnimofs(self, AnimWrathWrthpb01, 2, WrathPnB03); }
    internal static void WrathPnB01(Ent self) { SetAnimofs(self, AnimWrathWrthpb01, 1, WrathPnB02); }

    internal static void WrathPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        float r = Random();
        if (r > 0.1f)
        {
            self.PainFinished = Time + 0.5f;
            return;
        }
        self.PainFinished = Time + 3;
        if (r < 0.07f)
            WrathPnA01(self);
        else
            WrathPnB01(self);
        PlaySound(self, ChVoice, "wrath/wpain.wav", 1, AttnNorm);
    }

    internal static void WrathExplode(Ent self)
    {
        ThrowGib(self, self, "progs/wrthgib1.mdl", self.Health);
        ThrowGib(self, self, "progs/wrthgib2.mdl", self.Health);
        ThrowGib(self, self, "progs/wrthgib3.mdl", self.Health);
        TRadiusDamage(self, self, 80, DeathType.Wrath, self);
        TeExplosion2(self.Origin + V(0, 0, 24), 0, 4);
        Delete(self);
    }

    internal static void WrathDie15(Ent self) { SetAnimofs(self, AnimWrathWrthdt01, 15, WrathDie15); WrathExplode(self); }
    internal static void WrathDie13(Ent self) { SetAnimofs(self, AnimWrathWrthdt01, 13, WrathDie15); }
    internal static void WrathDie11(Ent self) { SetAnimofs(self, AnimWrathWrthdt01, 11, WrathDie13); }
    internal static void WrathDie09(Ent self) { SetAnimofs(self, AnimWrathWrthdt01, 9, WrathDie11); }
    internal static void WrathDie07(Ent self) { SetAnimofs(self, AnimWrathWrthdt01, 7, WrathDie09); }
    internal static void WrathDie05(Ent self) { SetAnimofs(self, AnimWrathWrthdt01, 5, WrathDie07); }
    internal static void WrathDie04(Ent self) { SetAnimofs(self, AnimWrathWrthdt01, 4, WrathDie05); }
    internal static void WrathDie03(Ent self) { SetAnimofs(self, AnimWrathWrthdt01, 3, WrathDie04); }
    internal static void WrathDie02(Ent self) { SetAnimofs(self, AnimWrathWrthdt01, 2, WrathDie03); }

    internal static void WrathDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                SetTouch(self, null);
                self.Solid = SolidNot;
                SetThink(self, WrathExplode);
                self.Nextthink = Time;
                return;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "wrath/wdthc.wav", 1, AttnNorm);
        self.Solid = SolidNot;
        SetThink(self, WrathDie02);
        self.Nextthink = Time;
    }

    internal static void WrathMissile(Ent self, float attackNumber)
    {
        Vector3 dir = Normalize((self.Enemy.Origin + V(0, 0, 10)) - self.Origin);
        float dist = VLen(self.Enemy.Origin - self.Origin);
        float flytime = dist * 0.002f;
        if (flytime < 0.1f)
            flytime = 0.1f;
        self.Effects |= EfMuzzleflash;
        MakeVectors(self.Angles);
        Ent missile = SpawnEntity();
        missile.Flags = FlProjectile;
        missile.Classname = "wrath_missile";
        missile.Solid = SolidCorpse;
        missile.Dphitcontentsmask = DpcontentsSolid | DpcontentsBody | DpcontentsCorpse;
        missile.Owner = self;
        SetMovetype(missile, MovetypeFlymissile);
        SetModel(missile, "progs/w_ball.mdl");
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        Vector3 org = self.Origin + v_forward * 20 + v_up * 12;
        if (attackNumber == 1)
            org = self.Origin + v_forward * 20 + v_up * 12;
        else if (attackNumber == 2)
            org = self.Origin + v_forward * 18 + v_up * 10;
        else if (attackNumber == 3)
            org = self.Origin + v_forward * 12 + v_up * 12 + v_right * 20;
        else if (attackNumber == 4)
            org = self.Origin + v_forward * 20 + v_up * 16;
        SetOrigin(missile, org);
        missile.Velocity = dir * 400;
        missile.Avelocity = V(300, 300, 300);
        missile.Enemy = self.Enemy;
        missile.Projectiledeathtype = DeathType.Wrath;
        missile.Clipgroup = self.Clipgroup;
        SetTouch(missile, WrathMissileTouch);
        missile.Nextthink = Time + 0.1f;
        SetThink(missile, WrathHome);
        missile.Cnt = Time + 10;
        Push(Lists.Projectiles, missile);
        self.AttackFinished = Time + 2;
    }

    internal static void WrathHome(Ent self)
    {
        if (self.Enemy.Health < 1 || Time > self.Cnt)
        {
            Delete(self);
            return;
        }
        if (Skill == 3)
            AiTrack(self, self.Enemy, 550);
        else
            AiTrack(self, self.Enemy, 400);
        self.Nextthink = Time + 0.1f;
        SetThink(self, WrathHome);
    }

    internal static void WrathMissileTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (toucher.Monsterdef is not null && (toucher.Monsterdef.Spawnflags & MonsterBit.Undead) != 0)
            TDamage(toucher, self, self, 110, self.Projectiledeathtype);
        TRadiusDamage(self, self.Owner, 20, self.Projectiledeathtype, World);
        PlaySound(self, ChWeaponSingle, "weapons/r_exp3", 1, AttnNorm);
        SendEffect(QuakeEffectId.Explosion, self.Origin, Vector3.Zero, 1);
        self.Velocity = Vector3.Zero;
        SetTouch(self, null);
        SetModel(self, "progs/s_explod.spr");
        self.Solid = SolidNot;
        SetSize(self, Vector3.Zero, Vector3.Zero);
        SExplode1(self);
    }

    internal static void SpawnMonsterWrath(Ent self) { MonsterStart(self, true, Monsters.Wrath); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 400;
        actor.Gibhealth = -100;
        actor.YawSpeed = 35;
        actor.ThStand = WrathStand1;
        actor.ThWalk = WrathWalk01;
        actor.ThRun = WrathRun01;
        actor.ThMissile = WrathAttack;
        actor.ThPain = WrathPain;
        actor.ThDie = WrathDie;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "wrath/wsee.wav", 1, AttnNorm);
        return true;
    }
}
