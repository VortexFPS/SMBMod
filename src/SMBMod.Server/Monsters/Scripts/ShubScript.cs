#nullable disable warnings
// Converted from common/monsters/monster/shub.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class ShubScript
{
    internal const int AnimOldOld = 0;
    internal const int AnimOldShake = 46;
    internal const float AttnShub = 0.05f;

    internal static void ShubLightstyle(Ent self, float lightnum, string lightid)
    {
        if (self.Charmed || (self.Target.Length == 0) || (World.Model != "maps/end.bsp" && World.Model != "maps/udobend.bsp"))
            return;
        LightStyle(lightnum, lightid);
    }

    internal static void OldIdle1(Ent self)
    {
        SetThink(self, OldIdle1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 46)
            self.Walkframe = 0;
        self.Frame = AnimOldOld + self.Walkframe;
    }

    internal static void OldThrash20(Ent self)
    {
        SetAnimofs(self, AnimOldShake, 20, OldThrash20);
        PlaySound(self, ChTriggerSingle, "misc/null", 1, AttnShub);
        if (self.Strength > 0 && self.Health > 0)
        {
            ShubLightstyle(self, 0, "m");
            SetThink(self, OldIdle1);
            return;
        }
        Finale4(self);
    }

    internal static void OldThrash19(Ent self) { SetAnimofs(self, AnimOldShake, 19, OldThrash20); ShubLightstyle(self, 0, "a"); }
    internal static void OldThrash18(Ent self) { SetAnimofs(self, AnimOldShake, 18, OldThrash19); ShubLightstyle(self, 0, "b"); }
    internal static void OldThrash17(Ent self) { SetAnimofs(self, AnimOldShake, 17, OldThrash18); ShubLightstyle(self, 0, "c"); }
    internal static void OldThrash16(Ent self) { SetAnimofs(self, AnimOldShake, 16, OldThrash17); ShubLightstyle(self, 0, "g"); }

    internal static void OldThrash15(Ent self)
    {
        SetAnimofs(self, AnimOldShake, 15, OldThrash16);
        ShubLightstyle(self, 0, "m");
        if ((self.Spawnflags & 1) == 0 && self.Health <= 0)
        {
            self.Cnt += 1;
            if (self.Cnt < 3)
                SetThink(self, OldThrash1);
        }
    }

    internal static void OldThrash14(Ent self) { SetAnimofs(self, AnimOldShake, 14, OldThrash15); ShubLightstyle(self, 0, "m"); }
    internal static void OldThrash13(Ent self) { SetAnimofs(self, AnimOldShake, 13, OldThrash14); ShubLightstyle(self, 0, "k"); }
    internal static void OldThrash12(Ent self) { SetAnimofs(self, AnimOldShake, 12, OldThrash13); ShubLightstyle(self, 0, "i"); }
    internal static void OldThrash11(Ent self) { SetAnimofs(self, AnimOldShake, 11, OldThrash12); ShubLightstyle(self, 0, "g"); }
    internal static void OldThrash10(Ent self) { SetAnimofs(self, AnimOldShake, 10, OldThrash11); ShubLightstyle(self, 0, "e"); }
    internal static void OldThrash9(Ent self) { SetAnimofs(self, AnimOldShake, 9, OldThrash10); ShubLightstyle(self, 0, "c"); }
    internal static void OldThrash8(Ent self) { SetAnimofs(self, AnimOldShake, 8, OldThrash9); ShubLightstyle(self, 0, "a"); }
    internal static void OldThrash7(Ent self) { SetAnimofs(self, AnimOldShake, 7, OldThrash8); ShubLightstyle(self, 0, "c"); }
    internal static void OldThrash6(Ent self) { SetAnimofs(self, AnimOldShake, 6, OldThrash7); ShubLightstyle(self, 0, "e"); }
    internal static void OldThrash5(Ent self) { SetAnimofs(self, AnimOldShake, 5, OldThrash6); ShubLightstyle(self, 0, "g"); }
    internal static void OldThrash4(Ent self) { SetAnimofs(self, AnimOldShake, 4, OldThrash5); ShubLightstyle(self, 0, "i"); }
    internal static void OldThrash3(Ent self) { SetAnimofs(self, AnimOldShake, 3, OldThrash4); ShubLightstyle(self, 0, "k"); }
    internal static void OldThrash2(Ent self) { SetAnimofs(self, AnimOldShake, 2, OldThrash3); ShubLightstyle(self, 0, "k"); }

    internal static void OldThrash1(Ent self)
    {
        SetAnimofs(self, AnimOldShake, 1, OldThrash2);
        ShubLightstyle(self, 0, "m");
        PlaySound(self, ChTriggerSingle, "boss2/death.wav", 1, AttnShub);
        if (World.Model == "maps/end.bsp" || World.Model == "maps/udobend.bsp")
            ScreenshakeOneshot(self, 0.2f, 0.8f, 0.8f, 1.5f);
    }

    internal static void ShubDudecycle(Ent self)
    {
        self.Frame += 1;
        if (Skill > 2)
        {
            if (self.Frame > 28)
                self.Frame = 17;
        }
        else
        {
            if (self.Frame > 16)
                self.Frame = 12;
        }
        self.Nextthink = Time + 0.1f;
    }

    internal static void FinaleIntermission(Ent self)
    {
        Ent pl = Find(World, static e => e.Classname, "misc_teleporttrain");
        if (pl)
        {
            if (pl.Buddy)
            {
                StopSound(pl.Buddy, ChTriggerSingle);
                Delete(pl.Buddy);
            }
            StopSound(pl, ChTriggerSingle);
            Delete(pl);
        }
        Broadcast("finale", "");
        StartFinale();
    }

    internal static void Finale1(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        bool noEnd = !Find(World, static e => e.Classname, "trigger_changelevel");
        if (!self.Charmed && ((self.Target.Length != 0) || noEnd))
            FinaleIntermission(self);
        self.Count = ((!self.Charmed && ((self.Target.Length != 0) || noEnd) && DeathIs(deathtype, DeathType.Telefrag)) ? 1 : 0);
        Ent timer = SpawnEntity();
        timer.Owner = self;
        timer.Enemy = attacker;
        timer.Nextthink = Time + 1;
        SetThink(timer, Finale2);
    }

    internal static void Finale2(Ent self)
    {
        Ent shub = self.Owner;
        Vector3 org = shub.Origin - V(0, 100, 0);
        SetOrigin(self, org);
        if (self.Count != 0)
        {
            TeTeleport(org);
            PlaySound(shub, ChVoice, "misc/r_tele1", 1, AttnNorm);
        }
        self.Nextthink = Time + 2;
        SetThink(self, Finale3);
    }

    internal static void Finale3(Ent self)
    {
        Ent shub = self.Owner;
        shub.Enemy = self.Enemy;
        SetThink(shub, OldThrash1);
        ShubLightstyle(self, 0, "abcdefghijklmlkjihgfedcb");
        Delete(self);
    }

    internal static void Finale4(Ent self)
    {
        PlaySound(self, ChTriggerSingle, "boss2/pop2.wav", 1, AttnShub);
        Vector3 oldo = self.Origin;
        float zz = 16;
        while (zz <= 144)
        {
            float xx = -64;
            while (xx <= 64)
            {
                float yy = -64;
                while (yy <= 64)
                {
                    self.Origin = self.Origin with { X = oldo.X + xx };
                    self.Origin = self.Origin with { Y = oldo.Y + yy };
                    self.Origin = self.Origin with { Z = oldo.Z + zz };
                    float r = Random();
                    if (r < 0.3f)
                        ThrowGib(self, self, "progs/gib1.mdl", -999);
                    else if (r < 0.6f)
                        ThrowGib(self, self, "progs/gib2.mdl", -999);
                    else
                        ThrowGib(self, self, "progs/gib3.mdl", -999);
                    yy = yy + 32;
                }
                xx = xx + 32;
            }
            zz = zz + 96;
        }
        if (!self.Charmed && self.Target.Length != 0)
        {
            if (!GameOver)
                FinaleIntermission(self);
            Broadcast("finale", "Congratulations and well done! You have\nbeaten the hideous Shub-Niggurath, and\nher hundreds of ugly changelings and\nmonsters. You have proven that your\nskill and your cunning are greater than\nall the powers of Quake. You are the\nmaster now. The Goat salutes you.");
            if (self.Count != 0)
            {
                Ent n = SpawnEntity();
                if (self.Enemy)
                {
                    SetModel(n, GetPlayermodel(self.Enemy));
                    n.Colormap = self.Enemy.Colormap;
                }
                else
                {
                    SetModel(n, "progs/player.mdl");
                    n.Colormap = 1024;
                }
                if (Skill > 2)
                {
                    n.Angles = n.Angles with { Y = n.Angles.Y - 35 };
                    n.Frame = 17 + Floor(Random() * 9.9f);
                }
                else
                {
                    n.Angles = n.Angles with { Y = n.Angles.Y + 25 };
                    n.Frame = 12 + Floor(Random() * 2.9f);
                }
                MakeVectors(self.Angles);
                n.Angles = self.Angles;
                SetOrigin(n, oldo + v_forward * 128);
                SetThink(n, ShubDudecycle);
                n.Nextthink = Time + 0.1f;
                n.Frame = 1;
            }
        }
        ShubLightstyle(self, 0, "m");
        Delete(self);
    }

    internal static void ShubDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        if (GameOver)
            return;
        if ((self.Spawnflags & 1) != 0 && !self.Charmed)
            Finale4(self);
        else
            Finale1(self, inflictor, attacker, deathtype);
    }

    internal static void ShubUse(Ent self, Ent actor, Ent trigger)
    {
        if (self.Health <= 0 || self.Strength <= 0)
            return;
        self.Strength -= 1;
        self.Enemy = actor;
        if (self.Strength <= 0 && IsPlayer(actor))
            self.Count = 1;
        OldThrash1(self);
    }

    internal static void SpawnMonsterOldone(Ent self) { MonsterStart(self, true, Monsters.Shub); }
    internal static void SpawnMonsterNewone(Ent self) { MonsterStart(self, true, Monsters.Shub); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (actor.Strength == 0)
            actor.Strength = 3;
        actor.Health = 4000;
        actor.ThStand = OldIdle1;
        actor.ThWalk = OldIdle1;
        actor.ThRun = OldIdle1;
        actor.Nextthink = Time + 0.1f;
        actor.Takedamage = DamageYes;
        actor.ThPain = null;
        actor.ThDie = ShubDie;
        actor.Use = ShubUse;
        return true;
    }
}
