#nullable disable warnings
// Converted from common/monsters/monster/chthon.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class ChthonScript
{
    internal const int AnimBossRise = 0;
    internal const int AnimBossWalk = 17;
    internal const int AnimBossDeath = 48;
    internal const int AnimBossAttack = 57;
    internal const int AnimBossShocka = 80;
    internal const int AnimBossShockb = 90;
    internal const int AnimBossShockc = 96;
    internal const int BossKillable = 2;
    [MapState] internal static Ent Le1 = World;
    [MapState] internal static Ent Le2 = World;
    [MapState] internal static float LightningEnd = 0f;

    internal static void BossFace(Ent self)
    {
        if (self.Enemy.Health <= 0 || (Coop && Random() < 0.02f))
            self.Enemy = World;
        if (!self.Enemy)
        {
            RandomSelectionInit();
            if (self.Charmed)
            {
                foreach (Ent it in EntitiesWithFlags(static e => (int)e.Flags, FlMonster))
                {
                    if (it != self && self.Enemy != it && it.Health > 0 && (it.Flags & FlNotarget) == 0 && !it.Charmed)
                    {
                        TraceLine(CenterOrViewOfs(self), it.Origin, 1, self);
                        if (trace_fraction != 1)
                            continue;
                        RandomSelectionAdd(it, 1, 1);
                    }
                }
            }
            else
            {
                foreach (Ent it in Clients())
                {
                    if (!(IsPlayer(it) && it.Health > 0 && (it.Flags & FlNotarget) == 0))
                        continue;
                    RandomSelectionAdd(it, 1, 1);
                }
            }
            self.Enemy = RandomSelectionEnt;
            SetThink(self, BossMissile1);
        }
        if (self.Enemy && self.Enemy.Health > 0)
            AiFace(self);
    }

    internal static void BossRise17(Ent self) { SetAnimofs(self, AnimBossRise, 17, MonsterStartGo); }
    internal static void BossRise16(Ent self) { SetAnimofs(self, AnimBossRise, 16, BossRise17); }
    internal static void BossRise15(Ent self) { SetAnimofs(self, AnimBossRise, 15, BossRise16); }
    internal static void BossRise14(Ent self) { SetAnimofs(self, AnimBossRise, 14, BossRise15); }
    internal static void BossRise13(Ent self) { SetAnimofs(self, AnimBossRise, 13, BossRise14); }
    internal static void BossRise12(Ent self) { SetAnimofs(self, AnimBossRise, 12, BossRise13); }
    internal static void BossRise11(Ent self) { SetAnimofs(self, AnimBossRise, 11, BossRise12); }
    internal static void BossRise10(Ent self) { SetAnimofs(self, AnimBossRise, 10, BossRise11); }
    internal static void BossRise9(Ent self) { SetAnimofs(self, AnimBossRise, 9, BossRise10); }
    internal static void BossRise8(Ent self) { SetAnimofs(self, AnimBossRise, 8, BossRise9); }
    internal static void BossRise7(Ent self) { SetAnimofs(self, AnimBossRise, 7, BossRise8); }
    internal static void BossRise6(Ent self) { SetAnimofs(self, AnimBossRise, 6, BossRise7); }
    internal static void BossRise5(Ent self) { SetAnimofs(self, AnimBossRise, 5, BossRise6); }
    internal static void BossRise4(Ent self) { SetAnimofs(self, AnimBossRise, 4, BossRise5); }
    internal static void BossRise3(Ent self) { SetAnimofs(self, AnimBossRise, 3, BossRise4); }
    internal static void BossRise2(Ent self) { SetAnimofs(self, AnimBossRise, 2, BossRise3); PlaySound(self, ChVoice, "boss1/sight1.wav", 1, AttnNorm); }
    internal static void BossRise1(Ent self) { SetAnimofs(self, AnimBossRise, 1, BossRise2); PlaySound(self, ChShots, "boss1/out1.wav", 1, AttnNorm); }

    internal static void BossIdle1(Ent self)
    {
        MonsterAnimate(self, AnimBossWalk, 31, BossIdle1, BossIdle1);
        self.Phase = QuakeMonsterState.Idle;
        BossFace(self);
        switch (self.Walkframe + 1)
        {
            case 31:
                if (self.Enemy && self.Enemy.Health > 0)
                    BossMissile1(self);
                else
                    BossIdle1(self);
                break;
        }
    }

    internal static void BossMissile1(Ent self)
    {
        MonsterAnimate(self, AnimBossAttack, 23, BossMissile1, BossMissile1);
        self.Phase = QuakeMonsterState.Missile;
        float myframe = self.Walkframe + 1;
        if (myframe != 9 && myframe != 20)
            BossFace(self);
        switch (self.Walkframe + 1)
        {
            case 9:
                BossMissile(self, V(100, 100, 200));
                break;
            case 20:
                BossMissile(self, V(100, -100, 200));
                break;
        }
    }

    internal static void BossShockz10(Ent self) { SetAnimofs(self, AnimBossShocka, 10, BossMissile1); }
    internal static void BossShockz9(Ent self) { SetAnimofs(self, AnimBossShocka, 9, BossShockz10); }
    internal static void BossShockz8(Ent self) { SetAnimofs(self, AnimBossShocka, 8, BossShockz9); }
    internal static void BossShockz7(Ent self) { SetAnimofs(self, AnimBossShocka, 7, BossShockz8); }
    internal static void BossShockz6(Ent self) { SetAnimofs(self, AnimBossShocka, 6, BossShockz7); }
    internal static void BossShockz5(Ent self) { SetAnimofs(self, AnimBossShocka, 5, BossShockz6); }
    internal static void BossShockz4(Ent self) { SetAnimofs(self, AnimBossShocka, 4, BossShockz5); }
    internal static void BossShockz3(Ent self) { SetAnimofs(self, AnimBossShocka, 3, BossShockz4); }
    internal static void BossShockz2(Ent self) { SetAnimofs(self, AnimBossShocka, 2, BossShockz3); }
    internal static void BossShockz1(Ent self) { SetAnimofs(self, AnimBossShocka, 1, BossShockz2); self.Phase = QuakeMonsterState.Pain; }

    internal static void BossShocka10(Ent self)
    {
        SetAnimofs(self, AnimBossShocka, 10, BossMissile1);
        if ((self.Spawnflags & BossKillable) != 0)
        {
            SubFreeze(self);
            self.Use = SubUnfreezeUse;
        }
    }

    internal static void BossShocka9(Ent self) { SetAnimofs(self, AnimBossShocka, 9, BossShocka10); }
    internal static void BossShocka8(Ent self) { SetAnimofs(self, AnimBossShocka, 8, BossShocka9); }
    internal static void BossShocka7(Ent self) { SetAnimofs(self, AnimBossShocka, 7, BossShocka8); }
    internal static void BossShocka6(Ent self) { SetAnimofs(self, AnimBossShocka, 6, BossShocka7); }
    internal static void BossShocka5(Ent self) { SetAnimofs(self, AnimBossShocka, 5, BossShocka6); }
    internal static void BossShocka4(Ent self) { SetAnimofs(self, AnimBossShocka, 4, BossShocka5); }
    internal static void BossShocka3(Ent self) { SetAnimofs(self, AnimBossShocka, 3, BossShocka4); }
    internal static void BossShocka2(Ent self) { SetAnimofs(self, AnimBossShocka, 2, BossShocka3); }

    internal static void BossShocka1(Ent self)
    {
        SetAnimofs(self, AnimBossShocka, 1, BossShocka2);
        self.Phase = QuakeMonsterState.Pain;
        if ((self.Spawnflags & BossKillable) != 0)
            self.IsFrozen = true;
    }

    internal static void BossShockb10(Ent self)
    {
        SetAnimofs(self, AnimBossShockb, 4, BossMissile1);
        if ((self.Spawnflags & BossKillable) != 0)
        {
            SubFreeze(self);
            self.Use = SubUnfreezeUse;
        }
    }

    internal static void BossShockb9(Ent self) { SetAnimofs(self, AnimBossShockb, 3, BossShockb10); }
    internal static void BossShockb8(Ent self) { SetAnimofs(self, AnimBossShockb, 2, BossShockb9); }
    internal static void BossShockb7(Ent self) { SetAnimofs(self, AnimBossShockb, 1, BossShockb8); }
    internal static void BossShockb6(Ent self) { SetAnimofs(self, AnimBossShockb, 6, BossShockb7); }
    internal static void BossShockb5(Ent self) { SetAnimofs(self, AnimBossShockb, 5, BossShockb6); }
    internal static void BossShockb4(Ent self) { SetAnimofs(self, AnimBossShockb, 4, BossShockb5); }
    internal static void BossShockb3(Ent self) { SetAnimofs(self, AnimBossShockb, 3, BossShockb4); }
    internal static void BossShockb2(Ent self) { SetAnimofs(self, AnimBossShockb, 2, BossShockb3); }

    internal static void BossShockb1(Ent self)
    {
        SetAnimofs(self, AnimBossShockb, 1, BossShockb2);
        self.Phase = QuakeMonsterState.Pain;
        if ((self.Spawnflags & BossKillable) != 0)
            self.IsFrozen = true;
    }

    internal static void BossShockc10(Ent self)
    {
        SetAnimofs(self, AnimBossShockc, 10, BossDeath1);
        Killed(self, self.Enemy, self.Enemy, DeathType.Crush);
    }

    internal static void BossShockc9(Ent self) { SetAnimofs(self, AnimBossShockc, 9, BossShockc10); }
    internal static void BossShockc8(Ent self) { SetAnimofs(self, AnimBossShockc, 8, BossShockc9); }
    internal static void BossShockc7(Ent self) { SetAnimofs(self, AnimBossShockc, 7, BossShockc8); }
    internal static void BossShockc6(Ent self) { SetAnimofs(self, AnimBossShockc, 6, BossShockc7); }
    internal static void BossShockc5(Ent self) { SetAnimofs(self, AnimBossShockc, 5, BossShockc6); }
    internal static void BossShockc4(Ent self) { SetAnimofs(self, AnimBossShockc, 4, BossShockc5); }
    internal static void BossShockc3(Ent self) { SetAnimofs(self, AnimBossShockc, 3, BossShockc4); }
    internal static void BossShockc2(Ent self) { SetAnimofs(self, AnimBossShockc, 2, BossShockc3); }
    internal static void BossShockc1(Ent self) { SetAnimofs(self, AnimBossShockc, 1, BossShockc2); }

    internal static void GibBoss(Ent self)
    {
        PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
        Vector3 boss = self.Origin;
        float dx = 0;
        float dy = 0;
        float dz = 0;
        dz = 16;
        while (dz <= 144)
        {
            dx = -64;
            while (dx <= 64)
            {
                dy = -64;
                while (dy <= 64)
                {
                    self.Origin = self.Origin with { X = boss.X + dx };
                    self.Origin = self.Origin with { Y = boss.Y + dy };
                    self.Origin = self.Origin with { Z = boss.Z + dz };
                    float r = Random();
                    if (r < 0.3f)
                        ThrowGib(self, self, "progs/gib1.mdl", -300);
                    else if (r < 0.6f)
                        ThrowGib(self, self, "progs/gib2.mdl", -300);
                    else
                        ThrowGib(self, self, "progs/gib3.mdl", -300);
                    dy = dy + 32;
                }
                dx = dx + 32;
            }
            dz = dz + 96;
        }
        TeLavasplash(boss);
    }

    internal static void BossDeath10(Ent self) { Delete(self); }

    internal static void BossDeath9(Ent self)
    {
        SetAnimofs(self, AnimBossDeath, 9, BossDeath10);
        PlaySound(self, ChPain, "boss1/out1.wav", 1, AttnNorm);
        TeLavasplash(self.Origin);
    }

    internal static void BossDeath8(Ent self) { SetAnimofs(self, AnimBossDeath, 8, BossDeath9); }
    internal static void BossDeath7(Ent self) { SetAnimofs(self, AnimBossDeath, 7, BossDeath8); }
    internal static void BossDeath6(Ent self) { SetAnimofs(self, AnimBossDeath, 6, BossDeath7); }
    internal static void BossDeath5(Ent self) { SetAnimofs(self, AnimBossDeath, 5, BossDeath6); }
    internal static void BossDeath4(Ent self) { SetAnimofs(self, AnimBossDeath, 4, BossDeath5); }
    internal static void BossDeath3(Ent self) { SetAnimofs(self, AnimBossDeath, 3, BossDeath4); }
    internal static void BossDeath2(Ent self) { SetAnimofs(self, AnimBossDeath, 2, BossDeath3); }

    internal static void BossDeath1(Ent self)
    {
        SetAnimofs(self, AnimBossDeath, 1, BossDeath2);
        PlaySound(self, ChVoice, "boss1/death.wav", 1, AttnNorm);
        self.Solid = SolidNot;
    }

    internal static void BossDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                GibBoss(self);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        BossDeath1(self);
    }

    internal static void BossLaunchMissile(Ent self, Ent targ, Vector3 offset)
    {
        Vector3 offang = VecToAngles(targ.Origin - self.Origin);
        MakeVectors(offang);
        Vector3 org = self.Origin + offset.X * v_forward + offset.Y * v_right + offset.Z * V(0, 0, 1);
        Vector3 d = AiShotlead(org, targ.Origin, targ.Velocity, 300);
        Vector3 vec = Normalize(d - org);
        Ent newmis = LaunchSpike(self, org, vec);
        newmis.Projectiledeathtype = DeathType.Magic(DeathType.Chthon);
        newmis.Classname = "chthon_lavaball";
        newmis.Owner = self;
        newmis.Dmg = 100;
        newmis.Avelocity = V(200, 100, 300);
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Velocity = vec * 300;
        SetTouch(newmis, MissileTouch);
        if (World.Model == "maps/ee6.bsp")
            CsqcProjectile(newmis, true, QuakeProjectileId.EePSphere, true);
        else
            CsqcProjectile(newmis, true, QuakeProjectileId.Lavaball, true);
    }

    internal static void BossMissile(Ent self, Vector3 p)
    {
        if (Coop && Skill >= 1 && !self.Charmed)
        {
            foreach (Ent it in Clients())
            {
                if (!(IsPlayer(it) && it.Health > 0 && (it.Flags & FlNotarget) == 0))
                    continue;
                if (Infront(self, it))
                    BossLaunchMissile(self, it, p);
            }
        }
        else
            BossLaunchMissile(self, self.Enemy, p);
        PlaySound(self, ChShots, "boss1/throw.wav", 1, AttnNorm);
        if (!self.Enemy || self.Enemy.Health <= 0)
            BossIdle1(self);
    }

    internal static void BossAwake(Ent self)
    {
        self.Takedamage = DamageAim;
        self.ThDie = BossDie;
        self.ThStand = BossIdle1;
        self.Health = 3000;
        self.Gibhealth = -150;
        self.MaxHealth = self.Health;
        self.Use = null;
        if (World.Model == "maps/mgend.bsp" && !self.Charmed)
        {
            self.Bosswave = 0;
            self.Bosswavetotal = 3;
            self.ThPain = BossPain;
        }
        TeLavasplash(self.Origin);
        self.YawSpeed = 20;
        BossRise1(self);
    }

    internal static void SpawnMonsterBoss(Ent self) { MonsterStart(self, true, Monsters.Chthon); }
    internal static void SpawnMonsterFiretopboss(Ent self) { MonsterStart(self, true, Monsters.Chthon); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        if (World.Model == "maps/ee6.bsp")
        {
            SetModel(actor, "progs/ee-boss.mdl");
            SetSize(actor, self.Mins, self.Maxs);
        }
        BossAwake(actor);
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "boss1/sight1.wav", 1, AttnNorm);
        return true;
    }

    internal static void LightningFire(Ent self)
    {
        if (Time >= LightningEnd)
        {
            ReleaseDoor(Le1);
            ReleaseDoor(Le2);
            return;
        }
        Vector3 p1 = (Le1.Absmin + Le1.Absmax) * 0.5f;
        p1.Z = Le1.Absmin.Z + 16;
        Vector3 p2 = (Le2.Absmin + Le2.Absmax) * 0.5f;
        p2.Z = Le2.Absmin.Z + 16;
        self.Nextthink = Time + 0.1f;
        SetThink(self, LightningFire);
        SendCSQCLightningBeam(p1, p2);
    }

    internal static void LightningUse(Ent self, Ent actor, Ent trigger)
    {
        if (LightningEnd >= Time + 1)
            return;
        Le1 = Find(World, static e => e.Target, "lightning");
        Le2 = Find(Le1, static e => e.Target, "lightning");
        if (!Le1 || !Le2)
            return;
        float state = DoorState(Le1);
        if ((state != StateTop && state != StateBottom) || state != DoorState(Le2))
            return;
        HoldDoor(Le1);
        HoldDoor(Le2);
        LightningEnd = Time + 2;
        PlaySound(self, ChVoice, "misc/power.wav", 1, AttnNorm);
        LightningFire(self);
        Ent e = World;
        foreach (Ent it in EntitiesWithFlags(static e => (int)e.Flags, FlMonster))
        {
            if (it.Monsterdef == Monsters.Chthon && it.Health > 0 && !it.Charmed)
            {
                e = it;
                break;
            }
        }
        if (!e)
        {
            foreach (Ent it in EntitiesWithFlags(static e => (int)e.Flags, FlMonster))
            {
                if (it.Monsterdef == Monsters.Shub && it.Health > 0 && !it.Charmed)
                {
                    e = it;
                    break;
                }
            }
        }
        if (!e)
            return;
        e.Enemy = actor;
        if (state == StateTop && e.Health > 0)
        {
            PlaySound(e, ChVoice, "boss1/pain.wav", 1, AttnNorm);
            if (e.Monsterdef == Monsters.Chthon)
            {
                if (Skill == 0)
                    e.Health -= 3000;
                else
                    e.Health -= 1000;
            }
            else if (e.Monsterdef == Monsters.Shub)
                e.Health -= e.MaxHealth;
            if (e.Monsterdef == Monsters.Chthon)
            {
                if (e.Health >= 2000)
                    BossShocka1(e);
                else if (e.Health > 0)
                    BossShockb1(e);
                else
                    BossShockc1(e);
            }
        }
    }

    internal static void SpawnEventLightning(Ent self) { self.Use = LightningUse; }

    internal static void BossPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if ((self.Spawnflags & BossKillable) == 0)
            return;
        if (self.Health < self.MaxHealth && self.Bosswave == 0)
        {
            BossShockz1(self);
            self.Bosswave += 1;
            SubUseTargets(self, World, World);
            return;
        }
        if (self.Health < (self.MaxHealth * 0.666f) && self.Bosswave <= 1)
        {
            BossShocka1(self);
            self.Bosswave = 2;
            SubUseTargets(self, World, World);
            return;
        }
        if (self.Health < (self.MaxHealth * 0.333f) && self.Bosswave <= 2)
        {
            BossShockb1(self);
            self.Bosswave = 3;
            SubUseTargets(self, World, World);
            return;
        }
    }

    internal static void StarChthonDragonThink(Ent self)
    {
        self.Nextthink = Time;
        if (self.Alpha == 0)
            self.Alpha = 1;
        if (Time >= self.Delay)
            self.Alpha -= FrameTime * self.FadeRate;
        if (self.Alpha < 0.01f || Time >= self.Wait)
        {
            TeLavasplash(self.Origin);
            Delete(self);
            return;
        }
        foreach (Ent it in InRadius(self.Origin, self.Cnt))
        {
            if (!(it != self.Owner && it.Takedamage != 0 && DamageValidTarget(it, self.Owner)))
                continue;
            if (Time < it.StarDragonDmgtime)
                continue;
            it.StarDragonDmgtime = Time + 0.5f;
            float damage = (IsPlayer(it) ? 40 : 100);
            TDamage(it, self, self.Owner, damage, DeathType.Of(QuakeWeaponId.Star));
            float burntime = Floor(1 + 2 + 2 * Random());
            float curtime = StatusTime(QuakeStatusEffectId.Burning, it);
            if ((Time + burntime) > curtime)
                StatusApply(QuakeStatusEffectId.Burning, it, Time + burntime, 0);
        }
    }

    internal static void StarChthonDragonFire(Ent actor, EntitySlot weaponentity)
    {
        MakeVectors(V(0, 1, 0) * actor.Angles.Y);
        Vector3 org = actor.Origin - v_forward * 250 + v_up * 84;
        Ent dragon = SpawnEntity("dragon");
        dragon.Owner = actor;
        SetOrigin(dragon, org);
        SetMovetype(dragon, MovetypeNoclip);
        dragon.Angles = dragon.Angles with { Y = actor.Angles.Y };
        SetModel(dragon, "progs/star_chthon_dragon.mdl");
        dragon.Cnt = 144;
        SetSize(dragon, V(-72, -72, 0), V(72, 72, 72));
        dragon.FadeRate = 0.4f;
        SetThink(dragon, StarChthonDragonThink);
        dragon.Nextthink = Time;
        dragon.Delay = Time + 1;
        dragon.Wait = Time + 2;
        dragon.Velocity = v_forward * 650;
        dragon.Effects = EfFlame | EfAdditive;
        dragon.Colormod = V(1, 0, 0);
        PlaySound(dragon, ChShots, "kirby/dragon_fire.wav", 1, AttnNorm);
        PlaySound(dragon, ChWeaponSingle, "kirby/dragon_fly.wav", 1, AttnNorm);
    }

    internal static void StarChthonDragon(Ent actor, EntitySlot weaponentity)
    {
        if (Random() > 0.5f)
            PlaySound(actor, ChVoice, "player_kirby/ability_super1.wav", 1, AttnNorm);
        else
            PlaySound(actor, ChVoice, "player_kirby/ability_super2.wav", 1, AttnNorm);
        StarChthonDragonFire(actor, weaponentity);
        if (IsPlayer(actor))
            PlayerShot1(actor);
        WepGenericShot1(actor[weaponentity]);
        WeaponPrepareattack(QuakeWeaponId.Star, actor, weaponentity, 2);
    }

    internal static void StarFire(QuakeMonsterScript? self, Ent actor, EntitySlot weaponentity)
    {
        if (actor.StatKirbyState == KirbyFlying)
            actor.StatKirbyState = KirbyNormal;
        StarChthonDragon(actor, weaponentity);
    }
}
