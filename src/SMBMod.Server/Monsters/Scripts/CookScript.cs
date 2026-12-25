#nullable disable warnings
// Converted from common/monsters/monster/cook.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class CookScript
{
    internal static bool CookAiChecksmalldist(Ent self)
    {
        if (!self.CookTarget || !Visible(self, self.CookTarget))
            return false;
        return (VLen(self.CookTarget.Origin - self.Origin) < 100);
    }

    internal static void CookAiJump(Ent self, Vector3 vec, float num, Vector3 dave)
    {
        if ((self.Flags & FlSwim) != 0)
            return;
        if (!IsOnGround(self))
            return;
        MakeVectors(V(0, 1, 0) * vec.Y);
        SetOrigin(self, self.Origin + V(0, 0, 1));
        self.Velocity = v_forward * num + dave;
        UnsetOnGround(self);
    }

    internal static void CookAiFace(Ent self) { self.IdealYaw = VecToYaw(self.CookTarget.Origin - self.Origin); Changeyaw(self); }

    internal static void CookAiMelee(Ent self, string deathtype)
    {
        if (!self.Enemy || self.Enemy.Health <= 0)
            return;
        if (VLen(self.Enemy.Origin - self.Origin) > 120)
            return;
        if (WParry(self, self.Enemy))
            return;
        float ldmg = (Random() + Random() + Random()) * 3;
        float num = Random();
        ldmg += 3;
        if (ldmg >= self.Enemy.Health)
            PlaySound(self, ChVoice, "cook/dpong.wav", 1, AttnIdle);
        else if (num < 0.3f)
            PlaySound(self, ChPain, "cook/ping1.wav", 1, AttnIdle);
        else if (num < 0.7f)
            PlaySound(self, ChVoice, "cook/ping2.wav", 1, AttnIdle);
        else
            PlaySound(self, ChPain, "cook/pong1.wav", 1, AttnIdle);
        TDamage(self.Enemy, self, self, ldmg, deathtype);
    }

    internal static void CookFindTarget(Ent self)
    {
        if (self.Charmed)
        {
            FindTarget(self);
            return;
        }
        Ent client = TCheckclient(self);
        if (!client || client == self.CookTarget)
            return;
        if ((client.Flags & FlNotarget) != 0 || StatusActive(QuakeStatusEffectId.Invisibility, client))
            return;
        float r = Range(self, client);
        if (r == RangeFar || !Visible(self, client))
            return;
        if (r == RangeMid && !Infront(self, client))
            return;
        self.CookTarget = client;
    }

    internal static void CookNowalk(Ent self) { self.Goalentity = World; SetThink(self, self.ThStand); self.Nextthink = Time + 0.1f; }

    internal static void CookThink(Ent self)
    {
        if (self.CookTarget.Health <= 0 || (self.Charmed && (self.Charmer == self.CookTarget)) || (self.CookTarget.Flags & FlNotarget) != 0)
            self.CookTarget = World;
        if (self.CookTarget)
        {
            if (Visible(self, self.CookTarget))
                self.SearchTime = Time + 5;
        }
        if (!self.CookTarget || self.SearchTime < Time)
            CookFindTarget(self);
        if (!self.Enemy && CookAiChecksmalldist(self))
            CookNotice(self);
    }

    internal static void CookControl1(Ent self)
    {
        PlaySound(self, ChVoice, "cook/pansiz1.wav", 1, AttnIdle);
        float num = Random();
        if (num < 0.5f)
        {
            CookCook(self);
            return;
        }
        if (num < 0.8f)
        {
            CookOshake(self);
            return;
        }
        CookFlip1(self);
    }

    internal static void CookCook(Ent self)
    {
        if (self.Walkframe >= 8)
        {
            self.Walkframe = 0;
            CookControl1(self);
            return;
        }
        SetAnim(self, 0, CookCook);
        self.Frame = 0 + self.Walkframe;
        self.Walkframe += 1;
        CookThink(self);
    }

    internal static void CookFlip1(Ent self)
    {
        if (self.Walkframe >= 11)
        {
            self.Walkframe = 0;
            CookControl1(self);
            return;
        }
        SetAnim(self, 64, CookFlip1);
        self.Frame = 18 + self.Walkframe;
        self.Walkframe += 1;
    }

    internal static void CookControl2(Ent self)
    {
        CookAiFace(self);
        CookCheckcooks(self);
        if (self.Walkframe >= 21)
        {
            self.Walkframe = 0;
            if (Visible(self, self.CookTarget))
            {
                if (self.Aflag == 0)
                {
                    if (Random() > 0.4f)
                    {
                        self.Cnt += 1;
                        if (CookWavs(self, self.Cnt))
                        {
                            SetAnim(self, 34, CookRun1);
                            return;
                        }
                        self.Aflag = 444;
                    }
                    else if (!CookAiChecksmalldist(self))
                    {
                        self.Goalentity = self.CookTarget;
                        CookScoot1(self);
                        return;
                    }
                }
                else if (self.Aflag == 444)
                    self.Aflag = 0;
            }
        }
        SetAnim(self, 34, CookControl2);
        float num = self.Walkframe;
        if (num >= 7)
            num -= 7;
        if (num >= 7)
            num -= 7;
        self.Frame = 34 + num;
        self.Walkframe += 1;
        if (self.Aflag == 444 && self.Skin == 0)
        {
            self.Skin = 1;
            return;
        }
        self.Skin = 0;
    }

    internal static void CookCheckcooks(Ent self)
    {
        foreach (Ent it in EntitiesOfClass("monster_cook"))
        {
            if (!(it.Health > 0 && it.Cnt > 8 && it.CookTarget))
                continue;
            if (Visible(it, self.CookTarget))
            {
                self.Cnt = 10;
                break;
            }
        }
    }

    internal static void CookWins(Ent self)
    {
        self.Enemy = World;
        self.Goalentity = World;
        self.CookTarget = World;
        self.Walkframe = 0;
        float r = Random();
        if (r < 0.25f)
            PlaySound(self, ChVoice, "cook/daddy.wav", 1, AttnIdle);
        else if (r < 0.50f)
            PlaySound(self, ChVoice, "cook/cannot.wav", 1, AttnIdle);
        else if (r < 0.75f)
            PlaySound(self, ChVoice, "cook/mademe.wav", 1, AttnIdle);
        else
            PlaySound(self, ChVoice, "cook/pity01.wav", 1, AttnIdle);
        CookStand(self);
    }

    internal static void CookStand(Ent self)
    {
        if (self.Walkframe >= 7)
            self.Walkframe = 0;
        SetAnim(self, 34, CookStand);
        self.Frame = 34 + self.Walkframe;
        self.Walkframe = self.Walkframe + 1;
        AiStand(self);
    }

    internal static void CookShake(Ent self)
    {
        if (self.Walkframe >= 6)
        {
            self.Walkframe = 0;
            CookControl1(self);
            return;
        }
        SetAnim(self, 8, CookShake);
        self.Frame = 8 + self.Walkframe;
        self.Walkframe += 1;
    }

    internal static void CookOshake4(Ent self)
    {
        float num = Random();
        if (num < 0.4f)
        {
            SetAnim(self, 17, CookOshake3);
            return;
        }
        else if (num < 0.7f)
        {
            SetAnim(self, 17, CookOshake);
            return;
        }
        SetAnim(self, 17, CookControl1);
    }

    internal static void CookOshake3(Ent self) { SetAnim(self, 16, CookOshake4); }

    internal static void CookOshake2(Ent self)
    {
        if (Random() < 0.5f)
        {
            SetAnim(self, 15, CookOshake);
            PlaySound(self, ChWeaponSingle, "cook/pansiz2.wav", 1, AttnIdle);
            return;
        }
        SetAnim(self, 15, CookOshake3);
    }

    internal static void CookOshake(Ent self) { SetAnim(self, 14, CookOshake2); }
    internal static void CookRun8(Ent self) { SetAnim(self, 48, CookRun1); AiRun(self, 24); }
    internal static void CookRun7(Ent self) { SetAnim(self, 47, CookRun8); AiRun(self, 13); }
    internal static void CookRun6(Ent self) { SetAnim(self, 46, CookRun7); AiRun(self, 4); }

    internal static void CookRun5(Ent self)
    {
        SetAnim(self, 45, CookRun6);
        AiRun(self, 16);
        if (Random() < 0.1f && !Visible(self, self.Enemy))
            PlaySound(self, ChVoice, "ogre/ogidle2.wav", 1, AttnIdle);
    }

    internal static void CookRun4(Ent self) { SetAnim(self, 44, CookRun5); AiRun(self, 22); }
    internal static void CookRun3(Ent self) { SetAnim(self, 43, CookRun4); AiRun(self, 8); }
    internal static void CookRun2(Ent self) { SetAnim(self, 42, CookRun3); AiRun(self, 12); }

    internal static void CookRun1(Ent self)
    {
        if (self.Enemy && self.Enemy.Health <= 0 && IsPlayer(self.Enemy) && Visible(self, self.Enemy))
        {
            CookWins(self);
            return;
        }
        SetAnim(self, 41, CookRun2);
        AiRun(self, 9);
        if (Random() < 0.2f)
        {
            if (Random() < 0.66f)
                CookWavs(self, Floor(Random() * 8) + 1);
            else
                PlaySound(self, ChVoice, "ogre/ogidle2.wav", 1, AttnIdle);
        }
        self.CookTarget = World;
    }

    internal static void CookScoot8(Ent self) { SetAnim(self, 48, CookControl2); TMovetogoal(self, 24); }
    internal static void CookScoot7(Ent self) { SetAnim(self, 47, CookScoot8); TMovetogoal(self, 13); }
    internal static void CookScoot6(Ent self) { SetAnim(self, 46, CookScoot7); TMovetogoal(self, 4); }
    internal static void CookScoot5(Ent self) { SetAnim(self, 45, CookScoot6); TMovetogoal(self, 16); }
    internal static void CookScoot4(Ent self) { SetAnim(self, 44, CookScoot5); TMovetogoal(self, 22); }
    internal static void CookScoot3(Ent self) { SetAnim(self, 43, CookScoot4); TMovetogoal(self, 8); }
    internal static void CookScoot2(Ent self) { SetAnim(self, 42, CookScoot3); TMovetogoal(self, 12); }

    internal static void CookScoot1(Ent self)
    {
        SetAnim(self, 41, CookScoot2);
        TMovetogoal(self, 9);
        if (Random() < 0.2f)
            PlaySound(self, ChVoice, "ogre/ogidle2.wav", 1, AttnIdle);
    }

    internal static void CookNotice5(Ent self) { self.Cnt = 0; self.Aflag = 0; SetAnim(self, 33, CookControl2); }
    internal static void CookNotice4(Ent self) { SetAnim(self, 32, CookNotice5); CookAiFace(self); }
    internal static void CookNotice3(Ent self) { SetAnim(self, 31, CookNotice4); CookAiFace(self); }

    internal static void CookNotice2(Ent self)
    {
        SetAnim(self, 30, CookNotice3);
        CookAiFace(self);
        PlaySound(self, ChVoice, "cook/panup.wav", 1, AttnIdle);
    }

    internal static void CookNotice(Ent self) { SetAnim(self, 29, CookNotice2); CookAiFace(self); self.ThStand = CookStand; }
    internal static void CookPaina2(Ent self) { SetAnim(self, 64, CookRun1); }
    internal static void CookPaina1(Ent self) { SetAnim(self, 63, CookPaina2); }
    internal static void CookPainb5(Ent self) { SetAnim(self, 70, CookRun1); }
    internal static void CookPainb4(Ent self) { SetAnim(self, 69, CookPainb5); }
    internal static void CookPainb3(Ent self) { SetAnim(self, 68, CookPainb4); }
    internal static void CookPainb2(Ent self) { SetAnim(self, 67, CookPainb3); }
    internal static void CookPainb1(Ent self) { SetAnim(self, 66, CookPainb2); }

    internal static void CookPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        PlaySound(self, ChVoice, "ogre/ogpain1.wav", 1, AttnIdle);
        self.PainFinished = Time + 0.9f;
        self.ThStand = CookStand;
        if (Random() < 0.5f)
            SetAnim(self, 62, CookPaina1);
        else
            SetAnim(self, 65, CookPainb1);
    }

    internal static void CookDie7(Ent self) { SetAnim(self, 77, CookDie7); CorpseThink(self); }
    internal static void CookDie6(Ent self) { SetAnim(self, 76, CookDie7); }
    internal static void CookDie5(Ent self) { SetAnim(self, 75, CookDie6); }
    internal static void CookDie4(Ent self) { SetAnim(self, 74, CookDie5); }
    internal static void CookDie3(Ent self) { SetAnim(self, 73, CookDie4); }
    internal static void CookDie2(Ent self) { SetAnim(self, 72, CookDie3); }

    internal static void CookDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        InventoryAdd(QuakeWeaponId.Pan, self, ItemOwned);
        DropBackpack(self);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/h_ogre.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        if (Random() <= 0.2f)
            PlaySound(self, ChVoice, "cook/cannot.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "ogre/ogdth.wav", 1, AttnNorm);
        SetAnim(self, 71, CookDie2);
        self.Solid = SolidNot;
    }

    internal static void CookPong(Ent self)
    {
        if (self.Walkframe >= 7)
        {
            self.Walkframe = 0;
            CookRun1(self);
            return;
        }
        SetAnim(self, 55, CookPong);
        self.Frame = 55 + self.Walkframe;
        self.Walkframe += 1;
        AiCharge(self, 10);
        if (self.Walkframe == 1 || self.Walkframe == 4)
        {
            WParryTrigger(self, 0);
            PlaySound(self, ChWeaponSingle, "knight/sword1.wav", 1, AttnIdle);
        }
        if (self.Walkframe == 3 || self.Walkframe == 6)
            CookAiMelee(self, DeathType.Cook);
    }

    internal static void CookPing5(Ent self) { SetAnim(self, 52, CookRun1); }
    internal static void CookPing4(Ent self) { SetAnim(self, 53, CookPing5); AiCharge(self, 8); CookAiMelee(self, DeathType.Cook); }
    internal static void CookPing3(Ent self) { WParryTrigger(self, 0); SetAnim(self, 52, CookPing4); AiCharge(self, 8); }
    internal static void CookPing2(Ent self) { SetAnim(self, 51, CookPing3); AiCharge(self, 8); }

    internal static void CookPing(Ent self)
    {
        SetAnim(self, 50, CookPing2);
        AiCharge(self, 8);
        PlaySound(self, ChWeaponSingle, "knight/sword1.wav", 1, AttnIdle);
    }

    internal static void CookMelee(Ent self)
    {
        self.Walkframe = 0;
        if (Random() < 0.4f)
            CookAiJump(self, self.Angles, 225, V(0, 0, 250));
        if (Random() < 0.5f)
            SetAnim(self, 49, CookPing);
        else
            SetAnim(self, 54, CookPong);
    }

    internal static bool CookCheckAttack(Ent self)
    {
        if (self.EnemyRange == RangeMelee)
        {
            if (CanDamage(self.Enemy, self))
            {
                self.AttackState = AsMelee;
                return true;
            }
        }
        return false;
    }

    internal static bool CookWavs4(Ent self, float index)
    {
        switch (index)
        {
            case 1:
                PlaySound(self, ChVoice, "cook/comm3.wav", 1, AttnIdle);
                break;
            case 2:
                PlaySound(self, ChVoice, "cook/idiot.wav", 1, AttnIdle);
                break;
            case 3:
                PlaySound(self, ChVoice, "cook/you.wav", 1, AttnIdle);
                break;
            case 4:
                PlaySound(self, ChVoice, "cook/idiot.wav", 1, AttnIdle);
                break;
            case 5:
                PlaySound(self, ChVoice, "cook/skull2.wav", 1, AttnIdle);
                break;
            case 6:
                PlaySound(self, ChVoice, "cook/makemad.wav", 1, AttnIdle);
                CookAiJump(self, self.Angles, 200, V(0, 0, 230));
                break;
            case 7:
                PlaySound(self, ChVoice, "ogre/ogwake.wav", 1, AttnIdle);
                break;
            case 8:
                PlaySound(self, ChVoice, "cook/comm1.wav", 1, AttnIdle);
                break;
        }
        return (index > 8);
    }

    internal static bool CookWavs3(Ent self, float index)
    {
        switch (index)
        {
            case 1:
                PlaySound(self, ChVoice, "cook/goway.wav", 1, AttnIdle);
                break;
            case 2:
                PlaySound(self, ChVoice, "cook/comm2.wav", 1, AttnIdle);
                break;
            case 3:
                PlaySound(self, ChVoice, "cook/you.wav", 1, AttnIdle);
                break;
            case 4:
                PlaySound(self, ChVoice, "cook/idiot.wav", 1, AttnIdle);
                break;
            case 5:
                PlaySound(self, ChVoice, "cook/listen.wav", 1, AttnIdle);
                break;
            case 6:
                PlaySound(self, ChVoice, "cook/comm5.wav", 1, AttnIdle);
                CookAiJump(self, self.Angles, 200, V(0, 0, 230));
                break;
            case 7:
                PlaySound(self, ChVoice, "ogre/ogwake.wav", 1, AttnIdle);
                break;
            case 8:
                PlaySound(self, ChVoice, "cook/moron.wav", 1, AttnIdle);
                break;
        }
        return (index > 8);
    }

    internal static bool CookWavs2(Ent self, float index)
    {
        switch (index)
        {
            case 1:
                PlaySound(self, ChVoice, "cook/whatu.wav", 1, AttnIdle);
                break;
            case 2:
                PlaySound(self, ChVoice, "cook/you.wav", 1, AttnIdle);
                break;
            case 3:
                PlaySound(self, ChVoice, "cook/moron.wav", 1, AttnIdle);
                break;
            case 4:
                PlaySound(self, ChVoice, "ogre/ogidle.wav", 1, AttnIdle);
                break;
            case 5:
                PlaySound(self, ChVoice, "cook/skull.wav", 1, AttnIdle);
                break;
            case 6:
                PlaySound(self, ChVoice, "cook/makemad.wav", 1, AttnIdle);
                CookAiJump(self, self.Angles, 200, V(0, 0, 240));
                break;
            case 7:
                PlaySound(self, ChVoice, "ogre/ogwake.wav", 1, AttnIdle);
                break;
            case 8:
                PlaySound(self, ChVoice, "cook/skull2.wav", 1, AttnIdle);
                break;
        }
        return (index > 8);
    }

    internal static bool CookWavs(Ent self, float index)
    {
        float mysounds = Floor(Random() * 4);
        switch (mysounds)
        {
            case 1:
                return CookWavs2(self, index);
            case 2:
                return CookWavs3(self, index);
            case 3:
                return CookWavs4(self, index);
        }
        switch (index)
        {
            case 1:
                PlaySound(self, ChVoice, "cook/comm3.wav", 1, AttnIdle);
                break;
            case 2:
                PlaySound(self, ChVoice, "cook/comm1.wav", 1, AttnIdle);
                break;
            case 3:
                PlaySound(self, ChVoice, "cook/comm2.wav", 1, AttnIdle);
                break;
            case 4:
                PlaySound(self, ChVoice, "ogre/ogidle2.wav", 1, AttnIdle);
                break;
            case 5:
                PlaySound(self, ChVoice, "cook/comm4.wav", 1, AttnIdle);
                break;
            case 6:
                PlaySound(self, ChVoice, "cook/makemad.wav", 1, AttnIdle);
                CookAiJump(self, self.Angles, 200, V(0, 0, 225));
                break;
            case 7:
                PlaySound(self, ChVoice, "ogre/ogwake.wav", 1, AttnIdle);
                break;
            case 8:
                PlaySound(self, ChVoice, "cook/comm5.wav", 1, AttnIdle);
                break;
        }
        return (index > 8);
    }

    internal static void SpawnMonsterCook(Ent self) { MonsterStart(self, true, Monsters.Cook); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Cnt = 0;
        actor.Aflag = 0;
        actor.Health = 280;
        actor.Gibhealth = -80;
        actor.ThStand = CookControl1;
        actor.ThWalk = CookNowalk;
        actor.ThRun = CookRun1;
        actor.ThDie = CookDie;
        actor.ThMelee = CookMelee;
        actor.ThPain = CookPain;
        actor.Checkattack = CookCheckAttack;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "ogre/ogwake.wav", 1, AttnNorm);
        return true;
    }

    internal static void CauldronSpawnfood(Ent self, Vector3 org, bool btype)
    {
        Ent item = SpawnEntity();
        item.Classname = "item_health";
        SetTouch(item, HordeHealthTouch);
        SetModel(item, "progs/goofygib_burger.mdl");
        SetSize(item, V(0, 0, -8), V(32, 32, 48));
        item.Noise = "kirby/bite.wav";
        item.Healamount = 25;
        item.Healtype = 2;
        SetOrigin(item, org);
        SetMovetype(item, MovetypeToss);
        item.Solid = SolidTrigger;
        item.Flags = FlItem;
        item.Modelflags = MfRotate;
        item.Effects = EfFullbright;
        if (btype)
        {
            item.Scale = 3;
            item.Healamount = 50;
            SetSize(item, V(0, 0, -16), V(32, 32, 48));
        }
        item.Velocity = RandomVec() * 250;
        item.Velocity = item.Velocity with { Z = 320 };
        SetThink(item, Delete);
        item.Nextthink = Time + 10;
    }

    internal static void CauldronThink(Ent self)
    {
        self.Nextthink = Time;
        if (Time > self.Wait || !self.Owner || self.Owner.StarCauldron != self || self.Owner.Health < 1)
        {
            SendEffect(QuakeEffectId.Explosion, self.Origin + V(0, 0, 16), Vector3.Zero, 1);
            StopSound(self, ChWeaponSingle);
            if (self.Owner.StarCauldron == self)
                self.Owner.StarCauldron = World;
            Delete(self);
            return;
        }
        if (self.State == 0)
            return;
        if (Time < self.Delay)
            return;
        self.Delay = Time + 0.5f;
        if (self.Count > 0)
        {
            bool superburger = false;
            if (self.Count >= 10)
            {
                superburger = true;
                self.Count -= 10;
            }
            else
                self.Count -= 1;
            Vector3 org = (self.Absmin + self.Absmax) * 0.5f;
            CauldronSpawnfood(self, org + V(0, 0, 12), superburger);
            PlaySound(self, ChShots, "enviro/pinhead/pinback.wav", 1, AttnNorm);
        }
        foreach (Ent it in InRadius(self.Origin, 200))
        {
            if (it == self)
                continue;
            if (it.Takedamage != 0 && it.Health > 0 && it != self.Owner && DamageValidTarget(it, self.Owner))
                TDamage(it, self, self.Owner, 40, DeathType.Of(QuakeWeaponId.Star));
        }
    }

    internal static void CauldronSetup(Ent self)
    {
        self.Owner.StarCauldron = self;
        self.Classname = "cauldron";
        SetThink(self, CauldronThink);
        self.Nextthink = Time + 0.1f;
        self.Solid = SolidTrigger;
        SetTouch(self, null);
        self.Candrag = true;
        SetOrigin(self, self.Origin);
        self.Delay = Time + 0.1f;
        self.MonsterAttack = true;
        self.Health = 200;
        self.MaxHealth = self.Health;
        self.Takedamage = DamageNo;
        self.Count = 0;
        self.State = 0;
        self.Wait = Time + 10;
    }

    internal static void CauldronProjectileTouch(Ent self, Ent toucher)
    {
        if (toucher && toucher.Solid != SolidBsp)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
    }

    internal static void CauldronProjectileThink(Ent self)
    {
        self.Nextthink = Time;
        if (Time >= self.Wait)
        {
            Delete(self);
            return;
        }
        if (!IsOnGround(self))
            return;
        PlaySound(self, ChWeaponB, "misc/clang", 1, AttnNorm);
        CauldronSetup(self);
    }

    internal static void StarCookCauldronDrop(Ent actor, EntitySlot weaponentity)
    {
        Ent cauldron = SpawnEntity();
        cauldron.Classname = "cauldron_projectile";
        cauldron.Owner = actor;
        cauldron.Realowner = actor;
        SetMovetype(cauldron, MovetypeToss);
        cauldron.Solid = SolidBbox;
        SetModel(cauldron, "progs/cauldron.mdl");
        Vector3 cmin = actor.Mins;
        Vector3 cmax = actor.Maxs;
        cmin.Z = 0;
        cmax.Z = 16;
        SetSize(cauldron, cmin, cmax);
        SetTouch(cauldron, CauldronProjectileTouch);
        SetThink(cauldron, CauldronProjectileThink);
        cauldron.Wait = Time + 3;
        cauldron.Nextthink = Time;
        Vector3 org = actor.Origin + (actor.ViewOfs * 0.75f);
        SetOrigin(cauldron, org);
        cauldron.Angles = actor.Angles;
        cauldron.Pos2 = cauldron.Angles;
        MakeVectors(actor.Angles);
        cauldron.Velocity = v_forward * 200 + v_up * 20;
    }

    internal static void StarCookAggro(Ent actor)
    {
        Ent self2 = actor.StarCauldron;
        foreach (Ent it in InRadius(self2.Origin, 512))
        {
            if (IsMonster(it) && it.Health > 0 && it.Enemy && !it.Charmed && (it.Effects & EfNodraw) == 0 && !it.IsFrozen && !it.Elec && it.Enemy.Classname != self2.Classname && !WasFreed(it.Enemy))
            {
                if ((it.Monsterdef.Spawnflags & MonsterBit.Boss) != 0)
                    continue;
                if (!CheckPvs(self2.Origin, it))
                    continue;
                it.AggroTime = Time;
                if (IsPlayer(it.Enemy))
                    it.Oldenemy = it.Enemy;
                it.Enemy = self2;
                FoundTarget(it);
            }
        }
    }

    internal static void StarCookClackFrame(Ent self)
    {
        Ent actor = self.Owner;
        if (self.MFrame == 2 && actor.StarCauldron)
        {
            PlaySound(actor.StarCauldron, ChWeaponSingle, "ambient/runwater.wav", 1, AttnNorm, 75, 0);
            actor.StarCauldron.State = 1;
        }
        switch (self.MFrame)
        {
            case 2:
            case 4:
            case 6:
                if (actor.StarCauldron)
                    StarCookAggro(actor);
                PlaySound(actor, ChWeaponA, "enviro/pinhead/pindef.wav", 1, AttnNorm);
                break;
        }
        if (self.MFrame >= 8)
        {
            self.MFrame = 0;
            WReady(self);
            return;
        }
        self.MFrame += 1;
        WepSetAnim(self, self.MFrame, StarCookClackFrame);
    }

    internal static void StarCookClack(Ent actor, EntitySlot weaponentity)
    {
        actor[weaponentity].MFrame = 0;
        WepSetAnim(actor[weaponentity], actor[weaponentity].MFrame, StarCookClackFrame);
        if (IsPlayer(actor))
            PlayerShot1(actor);
        WeaponPrepareattack(QuakeWeaponId.Star, actor, weaponentity, 1);
    }

    internal static void StarCookThrow(Ent actor, EntitySlot weaponentity)
    {
        PlaySound(actor, ChWeaponB, "weapons/sword_swing", 1, AttnNorm);
        actor[weaponentity].MFrame = 0;
        if (IsPlayer(actor))
            PlayerShot1(actor);
        StarCookCauldronDrop(actor, weaponentity);
        WeaponPrepareattack(QuakeWeaponId.Star, actor, weaponentity, 1);
    }

    internal static void StarFire(QuakeMonsterScript? self, Ent actor, EntitySlot weaponentity)
    {
        if (actor.StatKirbyState == KirbyFlying)
            actor.StatKirbyState = KirbyNormal;
        if (actor.StarCauldron)
        {
            StarCookClack(actor, weaponentity);
            return;
        }
        StarCookThrow(actor, weaponentity);
    }
}
