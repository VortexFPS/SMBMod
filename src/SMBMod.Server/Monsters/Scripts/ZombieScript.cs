#nullable disable warnings
// Converted from common/monsters/monster/zombie.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class ZombieScript
{
    internal const int SpawnCrucified = 1 << (0);
    internal const int SpawnLyingdown = 1 << (2);
    internal const int SpawnLying = 1 << (1);
    internal const int SpawnAmbush = 1 << (2);
    internal const int SpawnSneaky = 1 << (3);
    internal const int AnimZombieStand = 0;
    internal const int AnimZombieWalk = 15;
    internal const int AnimZombieRun = 34;
    internal const int AnimZombieAtta = 52;
    internal const int AnimZombieAttb = 65;
    internal const int AnimZombieAttc = 79;
    internal const int AnimZombiePaina = 91;
    internal const int AnimZombiePainb = 103;
    internal const int AnimZombiePainc = 131;
    internal const int AnimZombiePaind = 149;
    internal const int AnimZombiePaine = 162;
    internal const int AnimZombieCruc = 192;

    internal static void ZombieStand1(Ent self)
    {
        SetThink(self, ZombieStand1);
        self.Nextthink = Time + FramePeriod;
        self.Walkframe += 1;
        if (self.Walkframe >= 15)
            self.Walkframe = 0;
        self.Frame = AnimZombieStand + self.Walkframe;
        AiStand(self);
    }

    internal static void ZombieLurk(Ent self)
    {
        if ((self.Spawnflags & SpawnSneaky) != 0)
        {
            if (self.PainFinished == 0)
            {
                if (FindTarget(self))
                    return;
            }
            else
            {
                if (self.PainFinished < Time)
                {
                    SetThink(self, ZombieEscape1);
                    self.Nextthink = Time + 1;
                    return;
                }
            }
        }
        self.Nextthink = Time + 0.1f + Random() * 0.1f;
    }

    internal static void ZombieCruc6(Ent self) { SetAnimofs(self, AnimZombieCruc, 6, ZombieCruc1); ZombieLurk(self); }
    internal static void ZombieCruc5(Ent self) { SetAnimofs(self, AnimZombieCruc, 5, ZombieCruc6); ZombieLurk(self); }
    internal static void ZombieCruc4(Ent self) { SetAnimofs(self, AnimZombieCruc, 4, ZombieCruc5); ZombieLurk(self); }
    internal static void ZombieCruc3(Ent self) { SetAnimofs(self, AnimZombieCruc, 3, ZombieCruc4); ZombieLurk(self); }
    internal static void ZombieCruc2(Ent self) { SetAnimofs(self, AnimZombieCruc, 2, ZombieCruc3); ZombieLurk(self); }

    internal static void ZombieCruc1(Ent self)
    {
        SetAnimofs(self, AnimZombieCruc, 1, ZombieCruc2);
        ZombieLurk(self);
        if (Random() < 0.1f)
            PlaySound(self, ChVoice, "zombie/idle_w2.wav", 1, AttnStatic);
    }

    internal static void ZombieWalk1(Ent self)
    {
        MonsterAnimate(self, AnimZombieWalk, 19, ZombieWalk1, ZombieWalk1);
        float mspeed = 0;
        switch (self.Walkframe + 1)
        {
            case 2:
                mspeed = 2;
                MonsterFootstep(self, true);
                break;
            case 3:
                mspeed = 3;
                break;
            case 4:
                mspeed = 2;
                break;
            case 5:
                mspeed = 1;
                break;
            case 6:
                mspeed = 0;
                break;
            case 7:
                mspeed = 0;
                break;
            case 8:
                mspeed = 0;
                break;
            case 9:
                mspeed = 0;
                break;
            case 10:
                mspeed = 0;
                break;
            case 11:
                mspeed = 2;
                break;
            case 12:
                mspeed = 2;
                MonsterFootstep(self, false);
                break;
            case 13:
                mspeed = 1;
                break;
            case 14:
                mspeed = 0;
                break;
            case 15:
                mspeed = 0;
                break;
            case 16:
                mspeed = 0;
                break;
            case 17:
                mspeed = 0;
                break;
            case 18:
                mspeed = 0;
                break;
            case 19:
                mspeed = 0;
                if (Random() < 0.2f)
                    PlaySound(self, ChVoice, "zombie/z_idle.wav", 1, AttnIdle);
                break;
        }
        AiWalk(self, mspeed);
    }

    internal static void ZombieRun1(Ent self)
    {
        MonsterAnimate(self, AnimZombieRun, 18, ZombieRun1, ZombieRun1);
        float mspeed = 1;
        switch (self.Walkframe + 1)
        {
            case 1:
                mspeed = 1;
                self.Inpain = 0;
                break;
            case 2:
                mspeed = 1;
                break;
            case 3:
                mspeed = 0;
                break;
            case 4:
                mspeed = 1;
                break;
            case 5:
                mspeed = 2;
                break;
            case 6:
                mspeed = 3;
                break;
            case 7:
                mspeed = 4;
                break;
            case 8:
                mspeed = 4;
                break;
            case 9:
                mspeed = 2;
                MonsterFootstep(self, false);
                break;
            case 10:
                mspeed = 0;
                break;
            case 11:
                mspeed = 0;
                break;
            case 12:
                mspeed = 0;
                break;
            case 13:
                mspeed = 2;
                break;
            case 14:
                mspeed = 4;
                break;
            case 15:
                mspeed = 6;
                break;
            case 16:
                mspeed = 7;
                break;
            case 17:
                mspeed = 3;
                MonsterFootstep(self, false);
                break;
            case 18:
                mspeed = 8;
                if (Random() < 0.2f)
                    PlaySound(self, ChVoice, "zombie/z_idle.wav", 1, AttnIdle);
                if (Random() > 0.8f)
                    PlaySound(self, ChVoice, "zombie/z_idle1.wav", 1, AttnIdle);
                break;
        }
        AiRun(self, mspeed);
    }

    internal static void ZombieImpalerFade(Ent self)
    {
        self.Alpha -= 0.025f;
        if (self.Alpha <= 0)
        {
            Delete(self);
            return;
        }
        if (self.State == 0)
        {
            self.Angles = VecToAngles(self.Velocity);
            UnsetOnGround(self);
            self.Oldvelocity = self.Velocity;
        }
        SetThink(self, ZombieImpalerFade);
        self.Nextthink = Time + 0.05f;
    }

    internal static void ZombieImpalerTouch(Ent self, Ent toucher)
    {
        if (toucher.Classname == "func_void")
        {
            SetTouch(self, null);
            SetThink(self, Delete);
            self.Nextthink = Time;
            self.Solid = SolidNot;
            return;
        }
        if (toucher.MoveMovetype == MovetypeNoclip || toucher == self.Realowner || toucher.Solid == SolidTrigger)
            return;
        if (toucher.Takedamage != 0)
            TDamage(toucher, self, self.Owner, 10, self.Projectiledeathtype);
        float chance = Random();
        if (chance < 0.33f)
            PlaySound(self, ChShots, "rebar/pierce1.wav", 0.2f, AttnNorm);
        else if (chance < 0.5f)
            PlaySound(self, ChShots, "rebar/pierce2.wav", 0.2f, AttnNorm);
        else
            PlaySound(self, ChShots, "rebar/pierce3.wav", 0.2f, AttnNorm);
        if ((!toucher || toucher.Solid == SolidBsp) && toucher.Classname != "func_movewall")
        {
            SetMovetype(self, MovetypeNone);
            self.Solid = SolidNot;
            self.Owner = toucher;
            SetTouch(self, null);
            self.Classname = "impaler";
            SetModel(self, "progs/proj_rebar_zom_nosmoke.mdl");
            SetSize(self, Vector3.Zero, Vector3.Zero);
            PlaySound(self, ChShots, "weapons/tink1.wav", 0.5f, AttnNorm);
            TeGunshot(self.Origin);
            SetOrigin(self, self.Origin - 5 * Normalize(self.Velocity));
            if (toucher)
                self.State = 2;
            else
                self.State = 1;
            self.Alpha = 1;
            SetThink(self, ZombieImpalerFade);
            self.Nextthink = Time + 10;
        }
        else
            Delete(self);
    }

    internal static void ZombieImpalerThink(Ent self)
    {
        if (Time > self.LifetimeFinished)
        {
            ZombieImpalerFade(self);
            return;
        }
        self.Angles = VecToAngles(self.Velocity);
        UnsetOnGround(self);
        self.Oldvelocity = self.Velocity;
        self.Nextthink = Time + 0.05f;
    }

    internal static Vector3 LerpVector(Vector3 a, Vector3 b, float mix)
    {
        if (mix <= 0)
            return a;
        if (mix >= 1)
            return b;
        return (b * mix + a * (1 - mix));
    }

    internal static void ZombieFireRebar(Ent self, Vector3 st)
    {
        FixedMakeVectors(self.Angles);
        Vector3 org = self.Origin + st.X * v_forward + st.Y * v_right + st.Z * v_up;
        float dist = VLen(self.Enemy.Origin - org);
        if (dist == 0)
            dist = 1;
        Vector3 goodvel = Normalize(self.Enemy.Origin - org);
        Vector3 badvel = Vec2(goodvel) * 600;
        badvel.Z = 200;
        goodvel.Z *= 1.1f;
        goodvel *= 750;
        Ent missile = LaunchSpike(self, org, v_forward);
        SetTouch(missile, ZombieImpalerTouch);
        SetThink(missile, ZombieImpalerThink);
        missile.LifetimeFinished = Time + 2.5f;
        missile.Nextthink = Time + 0.05f;
        SetModel(missile, "progs/proj_rebar_zom.mdl");
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        missile.Velocity = LerpVector(goodvel, badvel, Bound(0, 0.2f + dist / 400, 1));
        missile.Angles = VecToAngles(missile.Velocity);
        missile.Projectiledeathtype = DeathType.Zombie;
    }

    internal static void ZombieGrenadeTouchRemove(Ent self, Ent toucher) { Delete(self); }

    internal static void ZombieGrenadeTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (toucher.Takedamage != 0)
        {
            TDamage(toucher, self, self.Owner, 10, self.Projectiledeathtype);
            PlaySound(self, ChWeaponSingle, "zombie/z_hit.wav", 1, AttnNorm);
            Delete(self);
            return;
        }
        PlaySound(self, ChWeaponSingle, "zombie/z_miss.wav", 1, AttnNorm);
        self.Velocity = Vector3.Zero;
        self.Avelocity = Vector3.Zero;
        SetTouch(self, ZombieGrenadeTouchRemove);
    }

    internal static void ZombieFireGrenade(Ent self, Vector3 st)
    {
        PlaySound(self, ChWeaponSingle, "zombie/z_shot1.wav", 1, AttnNorm);
        if (IsQBJMap())
        {
            ZombieFireRebar(self, st);
            return;
        }
        Ent missile = SpawnEntity("zombie_grenade");
        missile.Flags = FlProjectile;
        missile.Owner = self;
        SetMovetype(missile, MovetypeBounce);
        missile.Solid = SolidBbox;
        missile.Projectiledeathtype = DeathType.Zombie;
        missile.Clipgroup = self.Clipgroup;
        FixedMakeVectors(self.Angles);
        Vector3 org = self.Origin + st.X * v_forward + st.Y * v_right + (st.Z - 24) * v_up;
        missile.Velocity = Normalize(self.Enemy.Origin - org);
        missile.Velocity = missile.Velocity * 600;
        missile.Velocity = missile.Velocity with { Z = 200 };
        missile.Avelocity = V(3000, 1000, 2000);
        SetTouch(missile, ZombieGrenadeTouch);
        missile.Nextthink = Time + 2.5f;
        SetThink(missile, Delete);
        SetModel(missile, "progs/zom_gib.mdl");
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, org);
        Push(Lists.Projectiles, missile);
    }

    internal static void ZombieAtta1(Ent self)
    {
        MonsterAnimate(self, AnimZombieAtta, 13, ZombieAtta1, ZombieRun1);
        AiFace(self);
        switch (self.Walkframe + 1)
        {
            case 13:
                ZombieFireGrenade(self, V(-10, -22, 30));
                break;
        }
    }

    internal static void ZombieAttb1(Ent self)
    {
        MonsterAnimate(self, AnimZombieAttb, 13, ZombieAttb1, ZombieRun1);
        AiFace(self);
        switch (self.Walkframe + 1)
        {
            case 13:
                ZombieFireGrenade(self, V(-10, -24, 29));
                break;
        }
    }

    internal static void ZombieAttc1(Ent self)
    {
        MonsterAnimate(self, AnimZombieAttc, 12, ZombieAttc1, ZombieRun1);
        AiFace(self);
        switch (self.Walkframe + 1)
        {
            case 12:
                ZombieFireGrenade(self, V(-12, -19, 29));
                break;
        }
    }

    internal static void ZombieMissile(Ent self)
    {
        float r = Random();
        DropToFloorQcDelayedInit(self);
        if (r < 0.3f)
            ZombieAtta1(self);
        else if (r < 0.6f)
            ZombieAttb1(self);
        else
            ZombieAttc1(self);
    }

    internal static void ZombiePaina1(Ent self)
    {
        MonsterAnimate(self, AnimZombiePaina, 12, ZombiePaina1, ZombieRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                PlaySound(self, ChVoice, "zombie/z_pain.wav", 1, AttnNorm);
                break;
            case 2:
                AiPainforward(self, 3);
                break;
            case 3:
                AiPainforward(self, 1);
                break;
            case 4:
                AiPain(self, 1);
                break;
            case 5:
                AiPain(self, 3);
                break;
            case 6:
                AiPain(self, 1);
                break;
        }
    }

    internal static void ZombiePainb1(Ent self)
    {
        MonsterAnimate(self, AnimZombiePainb, 28, ZombiePainb1, ZombieRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                PlaySound(self, ChVoice, "zombie/z_pain1.wav", 1, AttnNorm);
                break;
            case 2:
                AiPain(self, 2);
                break;
            case 3:
                AiPain(self, 8);
                break;
            case 4:
                AiPain(self, 6);
                break;
            case 5:
                AiPain(self, 2);
                break;
            case 9:
                PlaySound(self, ChPlayer, "zombie/z_fall.wav", 1, AttnNorm);
                break;
            case 25:
                AiPainforward(self, 1);
                break;
            case 26:
                MonsterFootstep(self, false);
                break;
        }
    }

    internal static void ZombiePainc1(Ent self)
    {
        MonsterAnimate(self, AnimZombiePainc, 18, ZombiePainc1, ZombieRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                PlaySound(self, ChVoice, "zombie/z_pain1.wav", 1, AttnNorm);
                break;
            case 3:
                AiPain(self, 3);
                break;
            case 4:
                AiPain(self, 1);
                break;
            case 11:
                AiPainforward(self, 1);
                break;
            case 12:
                AiPainforward(self, 1);
                break;
        }
    }

    internal static void ZombiePaind1(Ent self)
    {
        MonsterAnimate(self, AnimZombiePaind, 13, ZombiePaind1, ZombieRun1);
        switch (self.Walkframe + 1)
        {
            case 1:
                PlaySound(self, ChVoice, "zombie/z_pain.wav", 1, AttnNorm);
                break;
            case 9:
                AiPain(self, 1);
                break;
        }
    }

    internal static void ZombiePaine30(Ent self) { SetAnimofs(self, AnimZombiePaine, 30, ZombieRun1); }
    internal static void ZombiePaine29(Ent self) { SetAnimofs(self, AnimZombiePaine, 29, ZombiePaine30); }
    internal static void ZombiePaine28(Ent self) { SetAnimofs(self, AnimZombiePaine, 28, ZombiePaine29); AiPain(self, 1); }
    internal static void ZombiePaine27(Ent self) { SetAnimofs(self, AnimZombiePaine, 27, ZombiePaine28); AiPainforward(self, 1); }
    internal static void ZombiePaine26(Ent self) { SetAnimofs(self, AnimZombiePaine, 26, ZombiePaine27); AiPainforward(self, 3); }
    internal static void ZombiePaine25(Ent self) { SetAnimofs(self, AnimZombiePaine, 25, ZombiePaine26); AiPainforward(self, 5); }
    internal static void ZombiePaine24(Ent self) { SetAnimofs(self, AnimZombiePaine, 24, ZombiePaine25); MonsterFootstep(self, false); }
    internal static void ZombiePaine23(Ent self) { SetAnimofs(self, AnimZombiePaine, 23, ZombiePaine24); }
    internal static void ZombiePaine22(Ent self) { SetAnimofs(self, AnimZombiePaine, 22, ZombiePaine23); }
    internal static void ZombiePaine21(Ent self) { SetAnimofs(self, AnimZombiePaine, 21, ZombiePaine22); }
    internal static void ZombiePaine20(Ent self) { SetAnimofs(self, AnimZombiePaine, 20, ZombiePaine21); }
    internal static void ZombiePaine19(Ent self) { SetAnimofs(self, AnimZombiePaine, 19, ZombiePaine20); }
    internal static void ZombiePaine18(Ent self) { SetAnimofs(self, AnimZombiePaine, 18, ZombiePaine19); }
    internal static void ZombiePaine17(Ent self) { SetAnimofs(self, AnimZombiePaine, 17, ZombiePaine18); }
    internal static void ZombiePaine16(Ent self) { SetAnimofs(self, AnimZombiePaine, 16, ZombiePaine17); }
    internal static void ZombiePaine15(Ent self) { SetAnimofs(self, AnimZombiePaine, 15, ZombiePaine16); }
    internal static void ZombiePaine14(Ent self) { SetAnimofs(self, AnimZombiePaine, 14, ZombiePaine15); }
    internal static void ZombiePaine13(Ent self) { SetAnimofs(self, AnimZombiePaine, 13, ZombiePaine14); }

    internal static void ZombiePaine12(Ent self)
    {
        SetAnimofs(self, AnimZombiePaine, 12, ZombiePaine13);
        self.Health = 60;
        PlaySound(self, ChVoice, "zombie/z_idle.wav", 1, AttnIdle);
        self.Solid = SolidSlidebox;
        SetSize(self, HullMin, HullMax);
        DropToFloorQcDelayedInit(self);
        TraceBox(self.Origin, self.Mins, self.Maxs, self.Origin, MoveNomonsters, self);
        if (trace_startsolid)
        {
            SetThink(self, ZombiePaine11);
            self.Nextthink = Time + 1;
            return;
        }
        self.Phase = QuakeMonsterState.Pain;
    }

    internal static void ZombiePaine11(Ent self)
    {
        SetAnimofs(self, AnimZombiePaine, 11, ZombiePaine12);
        self.Solid = SolidCorpse;
        self.Phase = QuakeMonsterState.Stunned;
        self.Nextthink = Time + 5;
        self.Health = 60;
        if (!IsPlayer(self.Oldenemy))
            self.Oldenemy = World;
        if (!IsPlayer(self.Enemy))
            self.Enemy = World;
    }

    internal static void ZombiePaine10(Ent self)
    {
        SetAnimofs(self, AnimZombiePaine, 10, ZombiePaine11);
        PlaySound(self, ChPlayer, "zombie/z_fall.wav", 1, AttnNorm);
        self.Solid = SolidCorpse;
    }

    internal static void ZombiePaine9(Ent self) { SetAnimofs(self, AnimZombiePaine, 9, ZombiePaine10); AiPain(self, 2); }
    internal static void ZombiePaine8(Ent self) { SetAnimofs(self, AnimZombiePaine, 8, ZombiePaine9); AiPain(self, 1); }
    internal static void ZombiePaine7(Ent self) { SetAnimofs(self, AnimZombiePaine, 7, ZombiePaine8); AiPain(self, 1); }
    internal static void ZombiePaine6(Ent self) { SetAnimofs(self, AnimZombiePaine, 6, ZombiePaine7); AiPain(self, 2); }
    internal static void ZombiePaine5(Ent self) { SetAnimofs(self, AnimZombiePaine, 5, ZombiePaine6); AiPain(self, 1); }
    internal static void ZombiePaine4(Ent self) { SetAnimofs(self, AnimZombiePaine, 4, ZombiePaine5); AiPain(self, 3); }
    internal static void ZombiePaine3(Ent self) { SetAnimofs(self, AnimZombiePaine, 3, ZombiePaine4); AiPain(self, 5); }
    internal static void ZombiePaine2(Ent self) { SetAnimofs(self, AnimZombiePaine, 2, ZombiePaine3); AiPain(self, 8); }

    internal static void ZombiePaine1(Ent self)
    {
        SetAnimofs(self, AnimZombiePaine, 1, ZombiePaine2);
        PlaySound(self, ChVoice, "zombie/z_pain.wav", 1, AttnNorm);
        self.Health = 60;
        self.Solid = SolidCorpse;
    }

    internal static void ZombieGib(Ent self, Ent inflictor)
    {
        self.Phase = QuakeMonsterState.Gib;
        PlaySound(self, ChVoice, "zombie/z_gib.wav", 1, AttnNorm);
        if (IsQBJMap())
            ThrowGib(self, inflictor, "progs/gibs/gibhead_zombie.mdl", self.Health);
        else
            ThrowGib(self, inflictor, "progs/h_zombie.mdl", self.Health);
        ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
        ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
        ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
    }

    internal static void ZombieDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                ZombieGib(self, inflictor);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        ZombieGib(self, inflictor);
        Delete(self);
    }

    internal static void ZombiePain(Ent self, Ent attacker, float take, string deathtype)
    {
        if (attacker.Solid == SolidBsp || !attacker)
            return;
        bool isParried = (DeathIs(deathtype, DeathType.Zombie) && IsPlayer(attacker));
        bool isTransform = (DeathIs(deathtype, DeathType.Fiend) && IsPlayer(attacker));
        QuakeWeaponId deathWeapon = DeathWeaponOf(deathtype);
        if ((WeaponFlags(deathWeapon) & WeaponBit.Hitundead) == 0 && !DeathIs(deathtype, DeathType.Mimeball) && !isTransform && !isParried)
            self.Health = 60;
        if ((self.Spawnflags & SpawnCrucified) != 0)
            return;
        if (take < 9)
            return;
        if (self.Inpain == 2)
            return;
        if (take >= 25)
        {
            self.Inpain = 2;
            SetThink(self, ZombiePaine1);
            self.Nextthink = Time;
            return;
        }
        if (self.Inpain != 0)
        {
            self.PainFinished = Time + 3;
            return;
        }
        if (self.PainFinished > Time)
        {
            self.Inpain = 2;
            SetThink(self, ZombiePaine1);
            self.Nextthink = Time;
            return;
        }
        self.Inpain = 1;
        float r = Random();
        if (r < 0.25f)
            ZombiePaina1(self);
        else if (r < 0.5f)
            ZombiePainb1(self);
        else if (r < 0.75f)
            ZombiePainc1(self);
        else
            ZombiePaind1(self);
    }

    internal static void ZombieLay12(Ent self, Ent attacker, float damage, string deathtype)
    {
        SetAnimofs(self, AnimZombiePaine, 12, ZombiePaine13);
        self.ThPain = ZombiePain;
    }

    internal static void ZombieLay(Ent self)
    {
        SetAnimofs(self, AnimZombiePaine, 11, ZombieLay);
        self.Nextthink += 0.1f;
        self.ThStand = ZombieStand1;
        self.ThPain = ZombieLay12;
        self.Health = 60;
        if (FindTarget(self))
        {
            ZombieLay12(self, World, 0, DeathType.Generic);
            return;
        }
    }

    internal static void ZombieSleep(Ent self) { SetAnimofs(self, AnimZombiePaine, 11, ZombieSleep); AiStand(self); }

    internal static void ZombieWake(Ent self)
    {
        self.ThStand = ZombieStand1;
        self.ThWalk = ZombieWalk1;
        self.ThPain = ZombiePain;
        self.ThRun = ZombieRun1;
        self.ThMissile = ZombieMissile;
        ZombiePaine12(self);
    }

    internal static void ZombieWakePain(Ent self, Ent attacker, float damage, string deathtype) { ZombieWake(self); }

    internal static void ZombieEscape16(Ent self)
    {
        SetAnimofs(self, AnimZombieCruc, 16, ZombieRun1);
        self.Solid = SolidSlidebox;
        SetMovetype(self, MovetypeStep);
        self.Takedamage = DamageAim;
        self.ThStand = ZombieStand1;
        self.ThWalk = ZombieWalk1;
        self.ThPain = ZombiePain;
        self.ThRun = ZombieRun1;
        self.ThMissile = ZombieMissile;
        self.Health = 60;
        PlaySound(self, ChVoice, "zombie/z_idle.wav", 1, AttnIdle);
        DropToFloorQcDelayedInit(self);
    }

    internal static void ZombieEscape15(Ent self)
    {
        SetAnimofs(self, AnimZombieCruc, 15, ZombieEscape16);
        MakeVectors(self.Angles);
        SetOrigin(self, self.Origin + v_forward * 8);
        self.Nextthink = Time + 0.15f;
    }

    internal static void ZombieEscape14(Ent self)
    {
        SetAnimofs(self, AnimZombieCruc, 14, ZombieEscape15);
        MakeVectors(self.Angles);
        SetOrigin(self, self.Origin + v_forward * 8);
        self.Nextthink = Time + 0.15f;
    }

    internal static void ZombieEscape13(Ent self) { SetAnimofs(self, AnimZombieCruc, 13, ZombieEscape14); self.Nextthink = Time + 0.10f; }
    internal static void ZombieEscape12(Ent self) { SetAnimofs(self, AnimZombieCruc, 12, ZombieEscape13); self.Nextthink = Time + 0.10f; }
    internal static void ZombieEscape11(Ent self) { SetAnimofs(self, AnimZombieCruc, 11, ZombieEscape12); self.Nextthink = Time + 0.10f; }
    internal static void ZombieEscape10(Ent self) { SetAnimofs(self, AnimZombieCruc, 10, ZombieEscape11); self.Nextthink = Time + 0.15f; }
    internal static void ZombieEscape9(Ent self) { SetAnimofs(self, AnimZombieCruc, 9, ZombieEscape10); self.Nextthink = Time + 0.15f; }
    internal static void ZombieEscape8(Ent self) { SetAnimofs(self, AnimZombieCruc, 8, ZombieEscape9); self.Nextthink = Time + 0.15f; }
    internal static void ZombieEscape7(Ent self) { SetAnimofs(self, AnimZombieCruc, 7, ZombieEscape8); self.Nextthink = Time + 0.15f; }
    internal static void ZombieEscape6(Ent self) { SetAnimofs(self, AnimZombieCruc, 6, ZombieEscape7); self.Nextthink = Time + 0.15f; }
    internal static void ZombieEscape5(Ent self) { SetAnimofs(self, AnimZombieCruc, 5, ZombieEscape6); self.Nextthink = Time + 0.15f; }
    internal static void ZombieEscape4(Ent self) { SetAnimofs(self, AnimZombieCruc, 4, ZombieEscape5); self.Nextthink = Time + 0.20f; }
    internal static void ZombieEscape3(Ent self) { SetAnimofs(self, AnimZombieCruc, 3, ZombieEscape4); self.Nextthink = Time + 0.20f; }
    internal static void ZombieEscape2(Ent self) { SetAnimofs(self, AnimZombieCruc, 2, ZombieEscape3); self.Nextthink = Time + 0.20f; }
    internal static void ZombieEscape1(Ent self) { SetAnimofs(self, AnimZombieCruc, 1, ZombieEscape2); self.Nextthink = Time + 0.20f; }

    internal static void ZombieEscape(Ent self)
    {
        if (self.PainFinished == 0)
            self.PainFinished = Time + self.Delay;
        SetThink(self, ZombieCruc1);
        self.Nextthink = Time + 0.1f;
    }

    internal static void ZombieEscapePain(Ent self, Ent attacker, float damage, string deathtype) { ZombieEscape(self); }

    internal static void SpawnMonsterZombie(Ent self)
    {
        if (Substring(World.Model, 0, 9) == "maps/mcj_")
        {
            MonsterStart(self, true, Monsters.MCZombie);
            return;
        }
        MonsterStart(self, true, Monsters.Zombie);
    }

    internal static void SpawnMonsterZombie2(Ent self) { MonsterStart(self, true, Monsters.Zombie); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Health = 60;
        actor.ThStand = ZombieStand1;
        actor.ThWalk = ZombieWalk1;
        actor.ThRun = ZombieRun1;
        actor.ThPain = ZombiePain;
        actor.ThDie = ZombieDie;
        actor.ThMissile = ZombieMissile;
        actor.Steptype = FsTypeslow;
        if (IsQBJMap())
        {
            if (Random() < 0.33f)
                SetModel(actor, "progs/zombienm_qbj.mdl");
            else
                SetModel(actor, "progs/zombie_qbj.mdl");
            SetSize(actor, self.Mins, self.Maxs);
        }
        else if (Random() <= 0.1f && FileExists("progs/mon_zombieking.mdl"))
        {
            SetModel(actor, "progs/mon_zombieking.mdl");
            SetSize(actor, self.Mins, self.Maxs);
        }
        if (actor.Charmed)
            actor.Spawnflags &= ~SpawnCrucified;
        if (!IsRogueMap())
            actor.Spawnflags &= ~SpawnLying;
        if ((actor.Spawnflags & SpawnCrucified) != 0)
        {
            actor.Takedamage = DamageAim;
            actor.Solid = SolidCorpse;
            SetMovetype(actor, MovetypeNone);
            actor.ThStand = ZombieCruc1;
            actor.ThWalk = ZombieCruc1;
            actor.ThRun = ZombieCruc1;
            actor.ThPain = ZombiePain;
            actor.ThMissile = null;
            ZombieCruc1(actor);
        }
        else if ((actor.Spawnflags & SpawnLying) != 0)
        {
            actor.Solid = SolidCorpse;
            actor.ThStand = ZombieSleep;
            actor.ThRun = ZombieWake;
            actor.ThWalk = ZombieWake;
            actor.ThPain = ZombieWakePain;
            actor.ThMissile = ZombieWake;
            SetSize(actor, V(-16, -16, -24), V(16, 16, -16));
            if ((actor.Spawnflags & SpawnAmbush) != 0)
                actor.Spawnflags = SpawnLying;
        }
        else if ((actor.Spawnflags & SpawnSneaky) != 0)
        {
            SetMovetype(actor, MovetypeNone);
            actor.Solid = SolidCorpse;
            actor.ThStand = ZombieCruc1;
            actor.ThRun = ZombieEscape;
            actor.ThWalk = ZombieEscape;
            actor.ThPain = ZombieEscapePain;
            actor.ThMissile = ZombieEscape;
            if (actor.Delay == 0)
                actor.Delay = 3;
            actor.IdealYaw = Dot(actor.Angles, V(0, 1, 0));
            if (actor.YawSpeed == 0)
                actor.YawSpeed = 20;
            actor.ViewOfs = V(0, 0, 25);
        }
        else
        {
            if ((actor.Spawnflags & SpawnAmbush) != 0)
                actor.Spawnflags = SpawnLying;
        }
        if ((actor.Spawnflags & SpawnLyingdown) != 0)
            actor.ThStand = ZombieLay;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "zombie/z_idle.wav", 1, AttnNorm);
        return true;
    }
}
