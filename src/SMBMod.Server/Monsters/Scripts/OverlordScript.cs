#nullable disable warnings
// Converted from common/monsters/monster/overlord.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class OverlordScript
{
    internal const int AnimSwrathSWrtfrm = 0;
    internal const int AnimSwrathSWtwk = 1;
    internal const int AnimSwrathSWtaa = 16;
    internal const int AnimSwrathSWtab = 26;
    internal const int AnimSwrathSWtac = 40;
    internal const int AnimSwrathSWtba = 54;
    internal const int AnimSwrathSWtpa = 66;
    internal const int AnimSwrathSWtpb = 80;
    internal const int AnimSwrathSWtdt = 91;

    internal static bool IsSpawnPointEmpty(Ent thePoint)
    {
        Ent neighbors = FindRadius(thePoint.Origin, 64);
        if (neighbors == World)
            return true;
        Ent start = neighbors;
        while (neighbors)
        {
            if (neighbors != thePoint && !IsPure(neighbors))
            {
                if (IsMonster(neighbors))
                    return false;
                else if (IsPlayer(neighbors))
                    return false;
                else if (GetThink(neighbors) is not null && (neighbors.Solid == SolidBbox || neighbors.Solid == SolidBsp || neighbors.Solid == SolidSlidebox))
                    return false;
            }
            neighbors = neighbors.Chain;
            if (neighbors == start)
                return true;
        }
        return true;
    }

    internal static Ent OverlordFindNewdest(Ent self)
    {
        Ent point = SpawnEntity("overlord_tempdest");
        SetThink(point, Delete);
        point.Nextthink = Time + 0.1f;
        SetSize(point, self.Mins, self.Maxs);
        Vector3 extrasize = V(1, 1, 1) * 1200;
        if (MoveToRandomLocationWithinBounds(point, self.Absmin - extrasize, self.Absmax + extrasize, DpcontentsSolid | DpcontentsCorpse | DpcontentsPlayerclip, DpcontentsSlime | DpcontentsLava | DpcontentsSky | DpcontentsBody | DpcontentsDonotenter, Q3surfaceflagSky, 10, 64, 256, true))
        {
            point.Mangle = V(0, 1, 0) * point.Angles.Y;
            point.Angles = Vector3.Zero;
            return point;
        }
        Delete(point);
        return World;
    }

    internal static Ent OverlordFindDest3(Ent self)
    {
        Ent furthestDest = World;
        Ent bestDest = World;
        float theDist = 0;
        Ent thePlayer = World;
        foreach (Ent it in Clients())
        {
            if (!IsPlayer(it))
                continue;
            if (!thePlayer || VLen2(it.Origin - self.Origin) < VLen2(thePlayer.Origin - self.Origin))
                thePlayer = it;
        }
        Ent curDest = World;
        MakeVectors(thePlayer.Angles);
        while (true)
        {
            curDest = Find(curDest, static e => e.Classname, "info_overlord_destination");
            if (!curDest)
            {
                if (bestDest)
                    return bestDest;
                if (furthestDest)
                    return furthestDest;
                if (GameType == GametypeHorde || GameType == GametypeTd)
                    return World;
                return OverlordFindNewdest(self);
            }
            if (IsSpawnPointEmpty(curDest))
            {
                Vector3 curVector = curDest.Origin - thePlayer.Origin;
                float curDist = VLen(curVector);
                curVector = Normalize(curVector);
                float dot = Dot(curVector, v_forward);
                if (dot > 0.6f)
                {
                    if (curDist > 150)
                        bestDest = curDest;
                }
                if (curDist > theDist)
                {
                    furthestDest = curDest;
                    theDist = curDist;
                }
            }
        }
    }

    internal static Ent OverlordFindDest()
    {
        Ent curDest = Find(World, static e => e.Classname, "info_overlord_destination");
        if (curDest != World)
        {
            Ent lastDest = curDest;
            float loopCount = Rint(Random() * 5);
            while (loopCount > 1)
            {
                curDest = Find(curDest, static e => e.Classname, "info_overlord_destination");
                if (curDest != World)
                {
                    if (IsSpawnPointEmpty(curDest))
                    {
                        loopCount = loopCount - 1;
                        lastDest = curDest;
                    }
                    else
                        curDest = World;
                }
                else
                    return lastDest;
            }
            return curDest;
        }
        return curDest;
    }

    internal static void OverlordTeleport(Ent self)
    {
        if ((self.Spawnflags & 2) == 0)
            return;
        float chance = Random();
        if (chance > 0.75f)
            return;
        Ent theDest = OverlordFindDest3(self);
        if (theDest == World)
            return;
        SpawnTfog(self.Origin);
        MakeVectors(self.Angles);
        Vector3 org = theDest.Origin + 32 * v_forward;
        SpawnTfog(org);
        SpawnTdeath(theDest.Origin, self);
        SetOrigin(self, theDest.Origin);
        UnsetOnGround(self);
    }

    internal static void OverlordStand1(Ent self) { SetAnim(self, AnimSwrathSWtwk, OverlordStand1); AiStand(self); }
    internal static void OverlordWalk15(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 15, OverlordWalk01); AiWalk(self, 8); }
    internal static void OverlordWalk14(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 14, OverlordWalk15); AiWalk(self, 8); }
    internal static void OverlordWalk13(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 13, OverlordWalk14); AiWalk(self, 8); }
    internal static void OverlordWalk12(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 12, OverlordWalk13); AiWalk(self, 8); }
    internal static void OverlordWalk11(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 11, OverlordWalk12); AiWalk(self, 8); }
    internal static void OverlordWalk10(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 10, OverlordWalk11); AiWalk(self, 8); }
    internal static void OverlordWalk09(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 9, OverlordWalk10); AiWalk(self, 8); }
    internal static void OverlordWalk08(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 8, OverlordWalk09); AiWalk(self, 8); }
    internal static void OverlordWalk07(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 7, OverlordWalk08); AiWalk(self, 8); }
    internal static void OverlordWalk06(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 6, OverlordWalk07); AiWalk(self, 8); }
    internal static void OverlordWalk05(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 5, OverlordWalk06); AiWalk(self, 8); }
    internal static void OverlordWalk04(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 4, OverlordWalk05); AiWalk(self, 8); }
    internal static void OverlordWalk03(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 3, OverlordWalk04); AiWalk(self, 8); }
    internal static void OverlordWalk02(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 2, OverlordWalk03); AiWalk(self, 8); }
    internal static void OverlordWalk01(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 1, OverlordWalk02); AiWalk(self, 8); }
    internal static void OverlordRun15(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 15, OverlordRun01); AiRun(self, 12); }
    internal static void OverlordRun14(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 14, OverlordRun15); AiRun(self, 12); }
    internal static void OverlordRun13(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 13, OverlordRun14); AiRun(self, 12); }
    internal static void OverlordRun12(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 12, OverlordRun13); AiRun(self, 12); }
    internal static void OverlordRun11(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 11, OverlordRun12); AiRun(self, 12); }
    internal static void OverlordRun10(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 10, OverlordRun11); AiRun(self, 12); }
    internal static void OverlordRun09(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 9, OverlordRun10); AiRun(self, 12); }
    internal static void OverlordRun08(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 8, OverlordRun09); AiRun(self, 12); }
    internal static void OverlordRun07(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 7, OverlordRun08); AiRun(self, 12); }
    internal static void OverlordRun06(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 6, OverlordRun07); AiRun(self, 12); }
    internal static void OverlordRun05(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 5, OverlordRun06); AiRun(self, 12); }
    internal static void OverlordRun04(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 4, OverlordRun05); AiRun(self, 12); }
    internal static void OverlordRun03(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 3, OverlordRun04); AiRun(self, 12); }
    internal static void OverlordRun02(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 2, OverlordRun03); AiRun(self, 12); }
    internal static void OverlordRun01(Ent self) { SetAnimofs(self, AnimSwrathSWtwk, 1, OverlordRun02); AiRun(self, 12); }
    internal static void OverlordAtA10(Ent self) { SetAnimofs(self, AnimSwrathSWtaa, 10, OverlordRun01); AiCharge(self, 12); }
    internal static void OverlordAtA09(Ent self) { SetAnimofs(self, AnimSwrathSWtaa, 9, OverlordAtA10); AiCharge(self, 12); }
    internal static void OverlordAtA08(Ent self) { SetAnimofs(self, AnimSwrathSWtaa, 8, OverlordAtA09); AiCharge(self, 12); }
    internal static void OverlordAtA07(Ent self) { SetAnimofs(self, AnimSwrathSWtaa, 7, OverlordAtA08); OverlordSmash(self); }
    internal static void OverlordAtA06(Ent self) { SetAnimofs(self, AnimSwrathSWtaa, 6, OverlordAtA07); AiCharge(self, 12); }
    internal static void OverlordAtA05(Ent self) { SetAnimofs(self, AnimSwrathSWtaa, 5, OverlordAtA06); AiCharge(self, 12); }
    internal static void OverlordAtA04(Ent self) { SetAnimofs(self, AnimSwrathSWtaa, 4, OverlordAtA05); AiCharge(self, 12); }
    internal static void OverlordAtA03(Ent self) { SetAnimofs(self, AnimSwrathSWtaa, 3, OverlordAtA04); AiCharge(self, 12); }
    internal static void OverlordAtA02(Ent self) { SetAnimofs(self, AnimSwrathSWtaa, 2, OverlordAtA03); AiCharge(self, 12); }
    internal static void OverlordAtA01(Ent self) { SetAnimofs(self, AnimSwrathSWtaa, 1, OverlordAtA02); AiCharge(self, 12); }
    internal static void OverlordAtB14(Ent self) { SetAnimofs(self, AnimSwrathSWtab, 14, OverlordRun01); AiCharge(self, 12); }
    internal static void OverlordAtB13(Ent self) { SetAnimofs(self, AnimSwrathSWtab, 13, OverlordAtB14); AiCharge(self, 12); }
    internal static void OverlordAtB12(Ent self) { SetAnimofs(self, AnimSwrathSWtab, 12, OverlordAtB13); AiCharge(self, 12); }
    internal static void OverlordAtB11(Ent self) { SetAnimofs(self, AnimSwrathSWtab, 11, OverlordAtB12); AiCharge(self, 12); }
    internal static void OverlordAtB10(Ent self) { SetAnimofs(self, AnimSwrathSWtab, 10, OverlordAtB11); AiCharge(self, 12); }
    internal static void OverlordAtB09(Ent self) { SetAnimofs(self, AnimSwrathSWtab, 9, OverlordAtB10); AiCharge(self, 12); }
    internal static void OverlordAtB08(Ent self) { SetAnimofs(self, AnimSwrathSWtab, 8, OverlordAtB09); OverlordSmash(self); }
    internal static void OverlordAtB07(Ent self) { SetAnimofs(self, AnimSwrathSWtab, 7, OverlordAtB08); AiCharge(self, 12); }
    internal static void OverlordAtB06(Ent self) { SetAnimofs(self, AnimSwrathSWtab, 6, OverlordAtB07); AiCharge(self, 12); }
    internal static void OverlordAtB05(Ent self) { SetAnimofs(self, AnimSwrathSWtab, 5, OverlordAtB06); AiCharge(self, 12); }
    internal static void OverlordAtB04(Ent self) { SetAnimofs(self, AnimSwrathSWtab, 4, OverlordAtB05); AiCharge(self, 12); }
    internal static void OverlordAtB03(Ent self) { SetAnimofs(self, AnimSwrathSWtab, 3, OverlordAtB04); AiCharge(self, 12); }
    internal static void OverlordAtB02(Ent self) { SetAnimofs(self, AnimSwrathSWtab, 2, OverlordAtB03); AiCharge(self, 12); }
    internal static void OverlordAtB01(Ent self) { SetAnimofs(self, AnimSwrathSWtab, 1, OverlordAtB02); AiCharge(self, 12); }
    internal static void OverlordAtC14(Ent self) { SetAnimofs(self, AnimSwrathSWtac, 14, OverlordRun01); AiCharge(self, 12); }
    internal static void OverlordAtC13(Ent self) { SetAnimofs(self, AnimSwrathSWtac, 13, OverlordAtC14); AiCharge(self, 12); }
    internal static void OverlordAtC12(Ent self) { SetAnimofs(self, AnimSwrathSWtac, 12, OverlordAtC13); AiCharge(self, 12); }
    internal static void OverlordAtC11(Ent self) { SetAnimofs(self, AnimSwrathSWtac, 11, OverlordAtC12); OverlordSmash(self); }
    internal static void OverlordAtC10(Ent self) { SetAnimofs(self, AnimSwrathSWtac, 10, OverlordAtC11); AiCharge(self, 12); }
    internal static void OverlordAtC09(Ent self) { SetAnimofs(self, AnimSwrathSWtac, 9, OverlordAtC10); AiCharge(self, 12); }
    internal static void OverlordAtC08(Ent self) { SetAnimofs(self, AnimSwrathSWtac, 8, OverlordAtC09); AiCharge(self, 12); }
    internal static void OverlordAtC07(Ent self) { SetAnimofs(self, AnimSwrathSWtac, 7, OverlordAtC08); AiCharge(self, 12); }
    internal static void OverlordAtC06(Ent self) { SetAnimofs(self, AnimSwrathSWtac, 6, OverlordAtC07); OverlordSmash(self); }
    internal static void OverlordAtC05(Ent self) { SetAnimofs(self, AnimSwrathSWtac, 5, OverlordAtC06); AiCharge(self, 12); }
    internal static void OverlordAtC04(Ent self) { SetAnimofs(self, AnimSwrathSWtac, 4, OverlordAtC05); AiCharge(self, 12); }
    internal static void OverlordAtC03(Ent self) { SetAnimofs(self, AnimSwrathSWtac, 3, OverlordAtC04); AiCharge(self, 12); }
    internal static void OverlordAtC02(Ent self) { SetAnimofs(self, AnimSwrathSWtac, 2, OverlordAtC03); AiCharge(self, 12); }
    internal static void OverlordAtC01(Ent self) { SetAnimofs(self, AnimSwrathSWtac, 1, OverlordAtC02); AiCharge(self, 12); }

    internal static void OverlordSmash(Ent self)
    {
        if (!self.Enemy)
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        AiCharge(self, 10);
        if (VLen(self.Enemy.Origin - self.Origin) > 100)
            return;
        float smashDmg = 20 + Random() * 10;
        PlaySound(self, ChWeaponSingle, "s_wrath/smash.wav", 1, AttnNorm);
        TDamage(self.Enemy, self, self, smashDmg, DeathType.Overlord);
        Vector3 delta = Normalize(self.Enemy.Origin - self.Origin + self.Enemy.ViewOfs);
        SpawnBlood(self.Enemy.Origin - delta * 30, delta * -100, smashDmg, self.Enemy);
    }

    internal static void OverlordMelee(Ent self)
    {
        float r = Random();
        if (r < 0.33f)
            OverlordAtA01(self);
        else if (r < 0.66f)
            OverlordAtB01(self);
        else
            OverlordAtC01(self);
    }

    internal static void OverlordMslA12(Ent self) { SetAnimofs(self, AnimSwrathSWtba, 12, OverlordRun01); OverlordTeleport(self); }
    internal static void OverlordMslA11(Ent self) { SetAnimofs(self, AnimSwrathSWtba, 11, OverlordMslA12); AiCharge(self, 12); }
    internal static void OverlordMslA10(Ent self) { SetAnimofs(self, AnimSwrathSWtba, 10, OverlordMslA11); AiCharge(self, 12); }
    internal static void OverlordMslA09(Ent self) { SetAnimofs(self, AnimSwrathSWtba, 9, OverlordMslA10); AiCharge(self, 12); }
    internal static void OverlordMslA08(Ent self) { SetAnimofs(self, AnimSwrathSWtba, 8, OverlordMslA09); AiCharge(self, 12); }
    internal static void OverlordMslA07(Ent self) { SetAnimofs(self, AnimSwrathSWtba, 7, OverlordMslA08); AiCharge(self, 12); }
    internal static void OverlordMslA06(Ent self) { SetAnimofs(self, AnimSwrathSWtba, 6, OverlordMslA07); WrathScript.WrathMissile(self, 4); }
    internal static void OverlordMslA05(Ent self) { SetAnimofs(self, AnimSwrathSWtba, 5, OverlordMslA06); AiCharge(self, 12); }
    internal static void OverlordMslA04(Ent self) { SetAnimofs(self, AnimSwrathSWtba, 4, OverlordMslA05); AiCharge(self, 12); }
    internal static void OverlordMslA03(Ent self) { SetAnimofs(self, AnimSwrathSWtba, 3, OverlordMslA04); AiCharge(self, 12); }
    internal static void OverlordMslA02(Ent self) { SetAnimofs(self, AnimSwrathSWtba, 2, OverlordMslA03); AiCharge(self, 12); }
    internal static void OverlordMslA01(Ent self) { SetAnimofs(self, AnimSwrathSWtba, 1, OverlordMslA02); AiCharge(self, 12); }
    internal static void OverlordMissile(Ent self) { OverlordMslA01(self); }
    internal static void OverlordPnA07(Ent self) { SetAnimofs(self, AnimSwrathSWtpa, 7, OverlordRun01); }
    internal static void OverlordPnA06(Ent self) { SetAnimofs(self, AnimSwrathSWtpa, 6, OverlordPnA07); }
    internal static void OverlordPnA05(Ent self) { SetAnimofs(self, AnimSwrathSWtpa, 5, OverlordPnA06); }
    internal static void OverlordPnA04(Ent self) { SetAnimofs(self, AnimSwrathSWtpa, 4, OverlordPnA05); }
    internal static void OverlordPnA03(Ent self) { SetAnimofs(self, AnimSwrathSWtpa, 3, OverlordPnA04); OverlordTeleport(self); }
    internal static void OverlordPnA02(Ent self) { SetAnimofs(self, AnimSwrathSWtpa, 2, OverlordPnA03); }
    internal static void OverlordPnA01(Ent self) { SetAnimofs(self, AnimSwrathSWtpa, 1, OverlordPnA02); }
    internal static void OverlordPnB07(Ent self) { SetAnimofs(self, AnimSwrathSWtpb, 7, OverlordRun01); }
    internal static void OverlordPnB06(Ent self) { SetAnimofs(self, AnimSwrathSWtpb, 6, OverlordPnB07); }
    internal static void OverlordPnB05(Ent self) { SetAnimofs(self, AnimSwrathSWtpb, 5, OverlordPnB06); }
    internal static void OverlordPnB04(Ent self) { SetAnimofs(self, AnimSwrathSWtpb, 4, OverlordPnB05); }
    internal static void OverlordPnB03(Ent self) { SetAnimofs(self, AnimSwrathSWtpb, 3, OverlordPnB04); OverlordTeleport(self); }
    internal static void OverlordPnB02(Ent self) { SetAnimofs(self, AnimSwrathSWtpb, 2, OverlordPnB03); }
    internal static void OverlordPnB01(Ent self) { SetAnimofs(self, AnimSwrathSWtpb, 1, OverlordPnB02); }

    internal static void OverlordPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        float r = Random();
        if (r > 0.2f)
            return;
        self.PainFinished = Time + 2;
        if (r < 0.15f)
            OverlordPnA01(self);
        else
            OverlordPnB01(self);
        PlaySound(self, ChVoice, "wrath/wpain.wav", 1, AttnNorm);
    }

    internal static void OlToss(Ent self, string gibName)
    {
        MakeVectors(self.Angles);
        Vector3 flingVelocity = v_forward * 250 + v_up * 300;
        flingVelocity += v_up * (Random() * 100 - 50);
        flingVelocity += v_right * (Random() * 200 - 100);
        Ent myGib = ThrowGib(self, self, gibName, 200);
        myGib.Velocity = flingVelocity;
    }

    internal static void OverlordGib(Ent self)
    {
        float counter = 2;
        TeExplosion2(self.Origin, 0, 4);
        while (counter > 0)
        {
            OlToss(self, "progs/gib1.mdl");
            OlToss(self, "progs/gib2.mdl");
            OlToss(self, "progs/gib3.mdl");
            counter -= 1;
        }
    }

    internal static void OverlordDie19(Ent self) { SetAnimofs(self, AnimSwrathSWtdt, 17, OverlordDie19); OverlordGib(self); Delete(self); }

    internal static void OverlordDie18(Ent self)
    {
        SetAnimofs(self, AnimSwrathSWtdt, 17, OverlordDie19);
        float counter = 2;
        TeExplosion2(self.Origin, 0, 4);
        while (counter > 0)
        {
            OlToss(self, "progs/gib1.mdl");
            OlToss(self, "progs/gib2.mdl");
            OlToss(self, "progs/gib3.mdl");
            counter = counter - 1;
        }
        self.Nextthink = Time + 0.1f;
    }

    internal static void OverlordDie17(Ent self)
    {
        SetAnimofs(self, AnimSwrathSWtdt, 16, OverlordDie18);
        self.Model = "";
        TeExplosion2(self.Origin, 0, 4);
        OlToss(self, "progs/s_wrtgb2.mdl");
        OlToss(self, "progs/s_wrtgb3.mdl");
        OlToss(self, "progs/wrthgib1.mdl");
        OlToss(self, "progs/wrthgib2.mdl");
        OlToss(self, "progs/wrthgib3.mdl");
        self.Nextthink = Time + 0.1f;
    }

    internal static void OverlordDie16(Ent self) { SetAnimofs(self, AnimSwrathSWtdt, 15, OverlordDie17); self.Nextthink = Time + 0.05f; }
    internal static void OverlordDie15(Ent self) { SetAnimofs(self, AnimSwrathSWtdt, 14, OverlordDie16); self.Nextthink = Time + 0.05f; }
    internal static void OverlordDie14(Ent self) { SetAnimofs(self, AnimSwrathSWtdt, 13, OverlordDie15); self.Nextthink = Time + 0.05f; }
    internal static void OverlordDie13(Ent self) { SetAnimofs(self, AnimSwrathSWtdt, 12, OverlordDie14); self.Nextthink = Time + 0.05f; }
    internal static void OverlordDie12(Ent self) { SetAnimofs(self, AnimSwrathSWtdt, 11, OverlordDie13); self.Nextthink = Time + 0.05f; }
    internal static void OverlordDie11(Ent self) { SetAnimofs(self, AnimSwrathSWtdt, 10, OverlordDie12); self.Nextthink = Time + 0.05f; }
    internal static void OverlordDie10(Ent self) { SetAnimofs(self, AnimSwrathSWtdt, 9, OverlordDie11); self.Nextthink = Time + 0.05f; }
    internal static void OverlordDie09(Ent self) { SetAnimofs(self, AnimSwrathSWtdt, 9, OverlordDie10); self.Nextthink = Time + 0.05f; }
    internal static void OverlordDie08(Ent self) { SetAnimofs(self, AnimSwrathSWtdt, 8, OverlordDie09); self.Nextthink = Time + 0.05f; }
    internal static void OverlordDie07(Ent self) { SetAnimofs(self, AnimSwrathSWtdt, 7, OverlordDie08); self.Nextthink = Time + 0.05f; }
    internal static void OverlordDie06(Ent self) { SetAnimofs(self, AnimSwrathSWtdt, 6, OverlordDie07); self.Nextthink = Time + 0.05f; }
    internal static void OverlordDie05(Ent self) { SetAnimofs(self, AnimSwrathSWtdt, 5, OverlordDie06); self.Nextthink = Time + 0.05f; }
    internal static void OverlordDie04(Ent self) { SetAnimofs(self, AnimSwrathSWtdt, 4, OverlordDie05); self.Nextthink = Time + 0.05f; }
    internal static void OverlordDie03(Ent self) { SetAnimofs(self, AnimSwrathSWtdt, 3, OverlordDie04); self.Nextthink = Time + 0.05f; }

    internal static void OverlordDie02(Ent self)
    {
        SetAnimofs(self, AnimSwrathSWtdt, 2, OverlordDie03);
        self.Flags |= FlFly;
        self.Nextthink = Time + 0.05f;
    }

    internal static void OverlordDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                OverlordGib(self);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        OverlordDie02(self);
    }

    internal static void SpawnInfoOverlordDestination(Ent self)
    {
        self.Mangle = self.Angles;
        self.Angles = Vector3.Zero;
        self.Model = "";
        SetOrigin(self, self.Origin + V(0, 0, 27));
    }

    internal static void SpawnMonsterSuperWrath(Ent self) { MonsterStart(self, true, Monsters.Overlord); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 1000;
        actor.Gibhealth = -150;
        actor.PainFinished = 0;
        actor.ThStand = OverlordStand1;
        actor.ThWalk = OverlordWalk01;
        actor.ThRun = OverlordRun01;
        actor.ThMissile = OverlordMissile;
        actor.ThMelee = OverlordMelee;
        actor.ThPain = OverlordPain;
        actor.ThDie = OverlordDie;
        return true;
    }
}
