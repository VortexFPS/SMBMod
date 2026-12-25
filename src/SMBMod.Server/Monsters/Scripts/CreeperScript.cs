#nullable disable warnings
// Converted from common/monsters/monster/creeper.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class CreeperScript
{
    internal const int AnimCreeperStand = 0;
    internal const int AnimCreeperWalk = 2;
    internal const int AnimCreeperDeath = 41;
    internal const int MonCreeperNerd = 1 << (1);

    internal static void CreeperStand1(Ent self) { SetAnimofs(self, AnimCreeperStand, 1, CreeperStand1); AiStand(self); }

    internal static void CreeperMoveframe(Ent self)
    {
        self.Walkframe += 1;
        if (self.Walkframe <= AnimCreeperWalk || self.Walkframe >= 41)
            self.Walkframe = AnimCreeperWalk;
    }

    internal static void CreeperWalk(Ent self)
    {
        CreeperMoveframe(self);
        SetAnim(self, self.Walkframe, CreeperWalk);
        self.Nextthink = Time + 0.05f;
        AiWalk(self, 4);
    }

    internal static void CreeperRun(Ent self)
    {
        CreeperMoveframe(self);
        SetAnim(self, self.Walkframe, CreeperRun);
        self.Nextthink = Time + 0.05f;
        AiRun(self, 6);
    }

    internal static void CreeperPrimecolor(Ent self, float colorscale)
    {
        self.Colormod = V(1, 1, 1);
        if (colorscale != 0)
        {
            self.Colormod = self.Colormod with { X = self.Colormod.X * colorscale };
            self.Colormod = self.Colormod with { Y = self.Colormod.Y / colorscale };
            self.Colormod = self.Colormod with { Z = self.Colormod.Z / colorscale };
        }
        self.Scale = colorscale;
    }

    internal static void CreeperDetonate(Ent self)
    {
        float r = Random();
        if (r < 0.25f)
            PlaySound(self, ChVoice, "creeper/explode1.wav", 1, AttnNorm);
        else if (r < 0.50f)
            PlaySound(self, ChVoice, "creeper/explode2.wav", 1, AttnNorm);
        else if (r < 0.75f)
            PlaySound(self, ChVoice, "creeper/explode3.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "creeper/explode4.wav", 1, AttnNorm);
        SendEffect(QuakeEffectId.SmokeLarge, self.Origin, Vector3.Zero, 1);
        TRadiusDamage(self, self, 160, DeathType.Creeper, self);
        Killed(self, self, self, DeathType.Creeper);
    }

    internal static void CreeperExplode20(Ent self) { SetAnim(self, AnimCreeperStand, CreeperRun); }
    internal static void CreeperExplode19(Ent self) { SetAnim(self, AnimCreeperStand, CreeperExplode20); }
    internal static void CreeperExplode18(Ent self) { SetAnim(self, AnimCreeperStand, CreeperExplode19); }
    internal static void CreeperExplode17(Ent self) { SetAnim(self, AnimCreeperStand, CreeperExplode18); }
    internal static void CreeperExplode16(Ent self) { SetAnim(self, AnimCreeperStand, CreeperExplode17); CreeperPrimecolor(self, 1); }
    internal static void CreeperExplode15(Ent self) { SetAnim(self, AnimCreeperStand, CreeperExplode16); CreeperPrimecolor(self, 1.05f); }
    internal static void CreeperExplode14(Ent self) { SetAnim(self, AnimCreeperStand, CreeperExplode15); CreeperPrimecolor(self, 1.10f); }
    internal static void CreeperExplode13(Ent self) { SetAnim(self, AnimCreeperStand, CreeperExplode14); CreeperPrimecolor(self, 1.15f); }
    internal static void CreeperExplode12(Ent self) { SetAnim(self, AnimCreeperStand, CreeperExplode13); CreeperPrimecolor(self, 1.20f); }

    internal static void CreeperExplode11(Ent self)
    {
        SetAnim(self, AnimCreeperStand, CreeperExplode12);
        if (VLen(self.Origin - self.Enemy.Origin) <= 200)
            CreeperDetonate(self);
    }

    internal static void CreeperExplode10(Ent self)
    {
        SetAnim(self, AnimCreeperStand, CreeperExplode11);
        self.Nextthink = Time + 1;
        if (VLen(self.Origin - self.Enemy.Origin) <= 200)
            CreeperDetonate(self);
    }

    internal static void CreeperExplode9(Ent self) { SetAnim(self, AnimCreeperStand, CreeperExplode10); }
    internal static void CreeperExplode8(Ent self) { SetAnim(self, AnimCreeperStand, CreeperExplode9); }
    internal static void CreeperExplode7(Ent self) { SetAnim(self, AnimCreeperStand, CreeperExplode8); }
    internal static void CreeperExplode6(Ent self) { SetAnim(self, AnimCreeperStand, CreeperExplode7); CreeperPrimecolor(self, 1.25f); }
    internal static void CreeperExplode5(Ent self) { SetAnim(self, AnimCreeperStand, CreeperExplode6); CreeperPrimecolor(self, 1.20f); }
    internal static void CreeperExplode4(Ent self) { SetAnim(self, AnimCreeperStand, CreeperExplode5); CreeperPrimecolor(self, 1.15f); }
    internal static void CreeperExplode3(Ent self) { SetAnim(self, AnimCreeperStand, CreeperExplode4); CreeperPrimecolor(self, 1.10f); }
    internal static void CreeperExplode2(Ent self) { SetAnim(self, AnimCreeperStand, CreeperExplode3); CreeperPrimecolor(self, 1.05f); }

    internal static void CreeperExplode1(Ent self)
    {
        SetAnim(self, AnimCreeperStand, CreeperExplode2);
        PlaySound(self, ChVoice, "creeper/ranged.wav", 1, AttnNorm);
        self.AttackFinished = Time + 2;
        self.PainFinished = Time + 2;
        CreeperPrimecolor(self, 1);
    }

    internal static void CreeperPain6(Ent self) { SetAnim(self, AnimCreeperStand, CreeperRun); self.Colormod = self.Charmed ? V(0, 1, 0) : V(1, 1, 1); }
    internal static void CreeperPain5(Ent self) { SetAnim(self, AnimCreeperStand, CreeperPain6); }
    internal static void CreeperPain4(Ent self) { SetAnim(self, AnimCreeperStand, CreeperPain5); self.Colormod = V(1, 0.8f, 0.8f); }
    internal static void CreeperPain3(Ent self) { SetAnim(self, AnimCreeperStand, CreeperPain4); }
    internal static void CreeperPain2(Ent self) { SetAnim(self, AnimCreeperStand, CreeperPain3); AiPain(self, 6); self.Colormod = V(1, 0.6f, 0.6f); }
    internal static void CreeperPain1(Ent self) { SetAnim(self, AnimCreeperStand, CreeperPain2); AiPain(self, 6); }

    internal static void CreeperPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        float r = Random();
        if (r < 0.25f)
            PlaySound(self, ChVoice, "creeper/pain1.wav", 1, AttnNorm);
        else if (r < 0.50f)
            PlaySound(self, ChVoice, "creeper/pain2.wav", 1, AttnNorm);
        else if (r < 0.75f)
            PlaySound(self, ChVoice, "creeper/pain3.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "creeper/pain4.wav", 1, AttnNorm);
        self.PainFinished = Time + 1.1f;
        self.Colormod = V(1, 0.9f, 0.9f);
        self.Scale = 1;
        SetThink(self, CreeperPain1);
        self.Nextthink = Time;
    }

    internal static void CreeperDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        if (DeathIs(deathtype, DeathType.Creeper) && attacker == self)
        {
            Delete(self);
            return;
        }
        if (DeathIs(deathtype, DeathType.Skeleton))
        {
            RandomSelectionInit();
            foreach (QuakeWeaponId it in AllWeapons)
            {
                if ((WeaponFlags(it) & WeaponBit.Music) != 0)
                    RandomSelectionAdd((int)it, 1, 1);
            }
            InventoryAdd((QuakeWeaponId)(int)RandomSelectionFloat, self, ItemOwned);
            DropBackpack(self);
        }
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
        PlaySound(self, ChVoice, "creeper/death.wav", 1, AttnNorm);
        self.Solid = SolidNot;
        McmonsterDie(self, null);
    }

    internal static void SpawnMonsterCreeper(Ent self) { MonsterStart(self, true, Monsters.Creeper); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (Random() < 0.2f)
            actor.Spawnflags |= MonCreeperNerd;
        actor.YawSpeed = 180;
        if ((actor.Spawnflags & MonCreeperNerd) != 0)
            actor.Skin = 1;
        else
            actor.Skin = 0;
        actor.Health = 100;
        actor.ThStand = CreeperStand1;
        actor.ThWalk = CreeperWalk;
        actor.ThRun = CreeperRun;
        actor.ThPain = CreeperPain;
        actor.ThDie = CreeperDie;
        actor.ThMelee = CreeperExplode1;
        return true;
    }

    internal static void StarFire(QuakeMonsterScript? self, Ent actor, EntitySlot weaponentity)
    {
        QuakeMonsterScript? mon = Monsters.Boil;
        if (mon.StarFire is not null)
            mon.StarFire?.Invoke(mon, actor, weaponentity);
    }
}
