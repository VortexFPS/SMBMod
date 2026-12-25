#nullable disable warnings
// Converted from common/monsters/monster/decoy.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class DecoyScript
{
    internal const int AnimDecoyAxrun1 = 0;
    internal const int AnimDecoyRockrun1 = 6;
    internal const int AnimDecoyStand1 = 12;
    internal const int AnimDecoyAxstnd1 = 17;

    internal static void DecoyStand1(Ent self)
    {
        SetAnim(self, AnimDecoyAxstnd1, DecoyStand1);
        Changeyaw(self);
        if (self.Walkframe >= 5)
            self.Walkframe = 0;
        self.Frame = AnimDecoyStand1 + self.Walkframe;
        self.Walkframe = self.Walkframe + 1;
        if (self.Pausetime != -1 && Time > self.Pausetime)
            self.ThWalk?.Invoke(self);
    }

    internal static void DecoyPain(Ent self, Ent attacker, float damage, string deathtype) { DecoyStand1(self); }
    internal static void DecoyDie(Ent self, Ent inflictor, Ent attacker, string deathtype) { DecoyStand1(self); }

    internal static void DecoyWalk1(Ent self)
    {
        SetAnim(self, AnimDecoyRockrun1, DecoyWalk1);
        TMovetogoal(self, 12);
        if (self.Walkframe == 6)
            self.Walkframe = 0;
        if (self.Walkframe == 2 || self.Walkframe == 5)
        {
            float r = Random();
            if (r < 0.14f)
                PlaySound(self, ChVoice, "misc/foot1.wav", 0.5f, AttnNorm);
            else if (r < 0.29f)
                PlaySound(self, ChVoice, "misc/foot2.wav", 0.5f, AttnNorm);
            else if (r < 0.43f)
                PlaySound(self, ChVoice, "misc/foot3.wav", 0.5f, AttnNorm);
            else if (r < 0.58f)
                PlaySound(self, ChVoice, "misc/foot4.wav", 0.5f, AttnNorm);
            else if (r < 0.72f)
                PlaySound(self, ChVoice, "misc/foot5.wav", 0.5f, AttnNorm);
            else if (r < 0.86f)
                PlaySound(self, ChVoice, "misc/foot6.wav", 0.5f, AttnNorm);
            else
                PlaySound(self, ChVoice, "misc/foot7.wav", 0.5f, AttnNorm);
        }
        self.Frame = self.Frame + self.Walkframe;
        self.Walkframe = self.Walkframe + 1;
    }

    internal static void BecomeDecoy(string targ, Vector3 orig, Ent player)
    {
        Ent decoy = SpawnEntity("monster_decoy");
        SetOrigin(decoy, orig);
        decoy.Target = targ;
        decoy.Realowner = player;
        MonsterStart(decoy, true, Monsters.Decoy);
    }

    internal static void SpawnMonsterDecoy(Ent self) { MonsterStart(self, true, Monsters.Decoy); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        SetModel(actor, "progs/player.mdl");
        actor.Solid = SolidSlidebox;
        SetSize(actor, HullMin, HullMax);
        actor.ViewOfs = V(0, 0, 22);
        SetMovetype(actor, MovetypeStep);
        actor.Health = 3000000;
        actor.Takedamage = DamageNo;
        actor.ThStand = DecoyStand1;
        actor.ThWalk = DecoyWalk1;
        actor.ThRun = DecoyWalk1;
        actor.ThMissile = DecoyStand1;
        actor.ThPain = DecoyPain;
        actor.ThDie = DecoyDie;
        Ent pl = actor.Realowner;
        if (!pl)
        {
            RandomSelectionInit();
            foreach (Ent it in Clients())
            {
                if (!IsPlayer(it))
                    continue;
                RandomSelectionAdd(it, 1, 1);
            }
            pl = RandomSelectionEnt;
        }
        if (pl)
        {
            SetModel(actor, GetPlayermodel(pl));
            SetSize(actor, HullMin, HullMax);
            actor.Colormap = pl.Colormap;
        }
        return true;
    }
}
