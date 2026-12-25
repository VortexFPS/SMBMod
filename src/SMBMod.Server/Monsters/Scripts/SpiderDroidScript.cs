#nullable disable warnings
// Converted from common/monsters/monster/spider_droid.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class SpiderDroidScript
{
    internal static void SpiderStand1(Ent self) { SetAnim(self, 0, SpiderStand1); AiStand(self); }
    internal static void SpiderWake10(Ent self) { SetAnim(self, 9, SpiderRun1); AiStand(self); HuntTarget(self); }
    internal static void SpiderWake9(Ent self) { SetAnim(self, 8, SpiderWake10); AiStand(self); }
    internal static void SpiderWake8(Ent self) { SetAnim(self, 7, SpiderWake9); AiStand(self); }
    internal static void SpiderWake7(Ent self) { SetAnim(self, 6, SpiderWake8); AiStand(self); }
    internal static void SpiderWake6(Ent self) { SetAnim(self, 5, SpiderWake7); AiStand(self); }
    internal static void SpiderWake5(Ent self) { SetAnim(self, 4, SpiderWake6); AiStand(self); }
    internal static void SpiderWake4(Ent self) { SetAnim(self, 3, SpiderWake5); AiStand(self); }
    internal static void SpiderWake3(Ent self) { SetAnim(self, 2, SpiderWake4); AiStand(self); }
    internal static void SpiderWake2(Ent self) { SetAnim(self, 1, SpiderWake3); AiStand(self); }

    internal static void SpiderWake1(Ent self)
    {
        SetAnim(self, 0, SpiderWake2);
        PlaySound(self, ChanAuto, "monsters/spider/sactiv.wav", 1, AttnNorm);
        AiStand(self);
    }

    internal static void SpiderWalk8(Ent self) { SetAnim(self, 17, SpiderWalk1); AiWalk(self, 12); }
    internal static void SpiderWalk7(Ent self) { SetAnim(self, 16, SpiderWalk8); AiWalk(self, 9); }
    internal static void SpiderWalk6(Ent self) { SetAnim(self, 15, SpiderWalk7); AiWalk(self, 9); }

    internal static void SpiderWalk5(Ent self)
    {
        SetAnim(self, 14, SpiderWalk6);
        PlaySound(self, ChanBody, "monsters/spider/swalk.wav", 1, AttnNorm);
        AiWalk(self, 9);
    }

    internal static void SpiderWalk4(Ent self) { SetAnim(self, 13, SpiderWalk5); AiWalk(self, 12); }
    internal static void SpiderWalk3(Ent self) { SetAnim(self, 12, SpiderWalk4); AiWalk(self, 9); }
    internal static void SpiderWalk2(Ent self) { SetAnim(self, 11, SpiderWalk3); AiWalk(self, 6); }

    internal static void SpiderWalk1(Ent self)
    {
        SetAnim(self, 10, SpiderWalk2);
        PlaySound(self, ChanBody, "monsters/spider/swalk.wav", 1, AttnNorm);
        AiWalk(self, 9);
    }

    internal static void SpiderRun8(Ent self) { SetAnim(self, 17, SpiderRun1); AiRun(self, 15); }

    internal static void SpiderRun7(Ent self)
    {
        SetAnim(self, 16, SpiderRun8);
        PlaySound(self, ChanItem, "monsters/spider/sactiv.wav", 1, AttnNorm);
        AiRun(self, 14);
    }

    internal static void SpiderRun6(Ent self) { SetAnim(self, 15, SpiderRun7); AiRun(self, 20); }
    internal static void SpiderRun5(Ent self) { SetAnim(self, 14, SpiderRun6); AiRun(self, 16); }

    internal static void SpiderRun4(Ent self)
    {
        SetAnim(self, 13, SpiderRun5);
        PlaySound(self, ChanBody, "monsters/spider/swalk.wav", 1, AttnNorm);
        AiRun(self, 18);
    }

    internal static void SpiderRun3(Ent self) { SetAnim(self, 12, SpiderRun4); AiRun(self, 16); }
    internal static void SpiderRun2(Ent self) { SetAnim(self, 11, SpiderRun3); AiRun(self, 20); }

    internal static void SpiderRun1(Ent self)
    {
        SetAnim(self, 10, SpiderRun2);
        PlaySound(self, ChanBody, "monsters/spider/swalk.wav", 1, AttnNorm);
        AiRun(self, 16);
    }

    internal static void SpiderDie2(Ent self)
    {
        TRadiusDamage(self, self, 80, DeathType.SpiderDroid, self);
        ThrowGib(self, self, "progs/spidgib.mdl", ((self.Health - 40) - (Random() * 40)));
        ThrowGib(self, self, "progs/spidgib.mdl", ((self.Health - 40) - (Random() * 40)));
        ThrowGib(self, self, "progs/spidgib.mdl", ((self.Health - 40) - (Random() * 40)));
        SendEffect(QuakeEffectId.Explosion, self.Origin, Vector3.Zero, 1);
        Ent exp = SpawnEntity();
        exp.Nextthink = Time;
        SetThink(exp, SExplode1);
        SetModel(exp, "progs/s_explod.spr");
        SetSize(exp, Vector3.Zero, Vector3.Zero);
        SetOrigin(exp, self.Origin);
        Delete(self);
    }

    internal static void SpiderDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                SetThink(self, SpiderDie2);
                self.Nextthink = Time;
                self.Solid = SolidNot;
                return;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        SetThink(self, SpiderDie2);
        self.Nextthink = Time;
    }

    internal static void SpiderBlowup(Ent self) { TDamage(self, self, self, self.Health, DeathType.SpiderDroid); }

    internal static void SpiderMelee(Ent self)
    {
        PlaySound(self, ChanItem, "monsters/spider/sactiv.wav", 1, AttnNorm);
        self.Nextthink = Time + 0.5f;
        SetThink(self, SpiderBlowup);
    }

    internal static void SpawnMonsterSpider(Ent self)
    {
        if (IsImpelMap())
            MonsterStart(self, true, Monsters.SpiderDroid);
        else
            MonsterStart(self, true, Monsters.Voreling);
    }

    internal static void SpawnMonsterSpiderbot(Ent self) { MonsterStart(self, true, Monsters.SpiderDroid); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 50;
        actor.ThStand = SpiderStand1;
        actor.ThWalk = SpiderWalk1;
        actor.ThRun = SpiderRun1;
        actor.ThMelee = SpiderMelee;
        actor.ThDie = SpiderDie;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        if (actor.Target.Length == 0)
        {
            SpiderWake1(actor);
            PlaySound(actor, ChVoice, "monsters/spider/sactiv.wav", 1, AttnNorm);
            return false;
        }
        return true;
    }
}
