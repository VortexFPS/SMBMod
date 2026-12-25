#nullable disable warnings
// Converted from common/monsters/monster/juggernaut.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class JuggernautScript
{
    internal static void JuggernautPain6(Ent self) { SetAnim(self, 95, JuggernautRun1); AiPainforward(self, 1); }
    internal static void JuggernautPain5(Ent self) { SetAnim(self, 94, JuggernautPain6); AiPainforward(self, 1); }
    internal static void JuggernautPain4(Ent self) { SetAnim(self, 93, JuggernautPain5); AiPainforward(self, 1); }
    internal static void JuggernautPain3(Ent self) { SetAnim(self, 92, JuggernautPain4); AiPain(self, 1); }
    internal static void JuggernautPain2(Ent self) { SetAnim(self, 91, JuggernautPain3); AiPain(self, 1); }
    internal static void JuggernautPain1(Ent self) { SetAnim(self, 90, JuggernautPain2); AiPain(self, 1); }

    internal static void JuggernautPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (Time < self.PainFinished)
            return;
        float r = Random();
        if (r <= 0.3f)
            PlaySound(self, ChVoice, "monsters/juggers/jshort2.wav", 1, AttnNorm);
        else if (r <= 0.6f)
            PlaySound(self, ChVoice, "monsters/juggers/jshort3.wav", 1, AttnNorm);
        else if (r <= 0.9f)
            PlaySound(self, ChVoice, "monsters/juggers/jshort4.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "monsters/juggers/jshort1.wav", 1, AttnNorm);
        if (Random() < 0.2f)
            PlaySound(self, ChanBody, "monsters/juggers/jbent.wav", 1, AttnNorm);
        if (damage < ((self.Health + damage) * 0.2f))
            return;
        self.PainFinished = Time + 1;
        SetThink(self, JuggernautPain1);
        self.Nextthink = Time;
    }

    internal static void JuggerCheckWater(Ent self)
    {
        if (Time < self.PainFinished)
            return;
        if (self.Watertype == ContentWater)
        {
            self.Effects = EfDimlight;
            TDamage(self, World, World, 50 * self.Waterlevel, DeathType.Drown);
            JuggernautPain(self, World, 50 * self.Waterlevel, DeathType.Drown);
            self.Effects &= ~EfDimlight;
        }
        else if (self.Watertype == ContentSlime)
        {
            self.Effects = EfDimlight;
            TDamage(self, World, World, 50 * self.Waterlevel, DeathType.SlimeLiquid);
            JuggernautPain(self, World, 50 * self.Waterlevel, DeathType.SlimeLiquid);
            self.Effects &= ~EfDimlight;
        }
        else if (self.Watertype == ContentLava)
        {
            self.Effects = EfDimlight;
            TDamage(self, World, World, 50 * self.Waterlevel, DeathType.Lava);
            JuggernautPain(self, World, 50 * self.Waterlevel, DeathType.Lava);
            self.Effects &= ~EfDimlight;
        }
    }

    internal static void JuggernautDeath11(Ent self) { SetAnim(self, 106, JuggernautDeath11); CorpseThink(self); }

    internal static void JuggernautDeath10(Ent self)
    {
        SetAnim(self, 105, JuggernautDeath11);
        PlaySound(self, ChanItem, "monsters/juggers/jfalls.wav", 1, AttnNorm);
    }

    internal static void JuggernautDeath9(Ent self) { SetAnim(self, 104, JuggernautDeath10); }
    internal static void JuggernautDeath8(Ent self) { SetAnim(self, 103, JuggernautDeath9); }
    internal static void JuggernautDeath7(Ent self) { SetAnim(self, 102, JuggernautDeath8); }
    internal static void JuggernautDeath6(Ent self) { SetAnim(self, 101, JuggernautDeath7); }
    internal static void JuggernautDeath5(Ent self) { SetAnim(self, 100, JuggernautDeath6); }
    internal static void JuggernautDeath4(Ent self) { SetAnim(self, 99, JuggernautDeath5); AiBack(self, 4); }
    internal static void JuggernautDeath3(Ent self) { SetAnim(self, 98, JuggernautDeath4); }
    internal static void JuggernautDeath2(Ent self) { SetAnim(self, 97, JuggernautDeath3); AiBack(self, 4); }
    internal static void JuggernautDeath1(Ent self) { SetAnim(self, 96, JuggernautDeath2); self.Solid = SolidNot; }

    internal static void JuggernautDie2(Ent self)
    {
        if (self.Mdl == "progs/jugg.mdl")
        {
            ThrowGib(self, self, "progs/h_jugg.mdl", self.Health);
            ThrowGib(self, self, "progs/a_jugg.mdl", self.Health);
        }
        else if (self.Mdl == "progs/jugg2.mdl")
        {
            ThrowGib(self, self, "progs/h_jugg2.mdl", self.Health);
            ThrowGib(self, self, "progs/a_jugg2.mdl", self.Health);
        }
        TRadiusDamage(self, self, 120, DeathType.Juggernaut, self);
        PlaySound(self, ChanItem, "monsters/juggers/jgib.wav", 1, AttnNorm);
        SetOrigin(self, self.Origin + V(0, 0, 24));
        SendEffect(QuakeEffectId.Explosion, self.Origin, Vector3.Zero, 1);
        Delete(self);
    }

    internal static void JuggernautDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        DropBackpack(self);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                SetThink(self, JuggernautDie2);
                self.Nextthink = Time;
                return;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        JuggernautDeath1(self);
    }

    internal static void JuggernautIdlea16(Ent self) { SetAnim(self, 15, JuggernautIdlea1); AiStand(self); }
    internal static void JuggernautIdlea15(Ent self) { SetAnim(self, 14, JuggernautIdlea16); AiStand(self); }
    internal static void JuggernautIdlea14(Ent self) { SetAnim(self, 13, JuggernautIdlea15); AiStand(self); }
    internal static void JuggernautIdlea13(Ent self) { SetAnim(self, 12, JuggernautIdlea14); AiStand(self); }
    internal static void JuggernautIdlea12(Ent self) { SetAnim(self, 11, JuggernautIdlea13); AiStand(self); }
    internal static void JuggernautIdlea11(Ent self) { SetAnim(self, 10, JuggernautIdlea12); AiStand(self); }
    internal static void JuggernautIdlea10(Ent self) { SetAnim(self, 9, JuggernautIdlea11); AiStand(self); }
    internal static void JuggernautIdlea9(Ent self) { SetAnim(self, 8, JuggernautIdlea10); AiStand(self); }
    internal static void JuggernautIdlea8(Ent self) { SetAnim(self, 7, JuggernautIdlea9); AiStand(self); }
    internal static void JuggernautIdlea7(Ent self) { SetAnim(self, 6, JuggernautIdlea8); AiStand(self); }
    internal static void JuggernautIdlea6(Ent self) { SetAnim(self, 5, JuggernautIdlea7); AiStand(self); }
    internal static void JuggernautIdlea5(Ent self) { SetAnim(self, 4, JuggernautIdlea6); AiStand(self); }
    internal static void JuggernautIdlea4(Ent self) { SetAnim(self, 3, JuggernautIdlea5); AiStand(self); }
    internal static void JuggernautIdlea3(Ent self) { SetAnim(self, 2, JuggernautIdlea4); AiStand(self); }
    internal static void JuggernautIdlea2(Ent self) { SetAnim(self, 1, JuggernautIdlea3); AiStand(self); }

    internal static void JuggernautIdlea1(Ent self)
    {
        SetAnim(self, 0, JuggernautIdlea2);
        AiStand(self);
        if (Random() < 0.2f)
            PlaySound(self, ChanAuto, "monsters/juggers/jidle.wav", 1, AttnNorm);
    }

    internal static void JuggernautIdleb16(Ent self) { SetAnim(self, 31, JuggernautIdleb1); AiStand(self); }
    internal static void JuggernautIdleb15(Ent self) { SetAnim(self, 30, JuggernautIdleb16); AiStand(self); }
    internal static void JuggernautIdleb14(Ent self) { SetAnim(self, 29, JuggernautIdleb15); AiStand(self); }
    internal static void JuggernautIdleb13(Ent self) { SetAnim(self, 28, JuggernautIdleb14); AiStand(self); }
    internal static void JuggernautIdleb12(Ent self) { SetAnim(self, 27, JuggernautIdleb13); AiStand(self); }
    internal static void JuggernautIdleb11(Ent self) { SetAnim(self, 26, JuggernautIdleb12); AiStand(self); }
    internal static void JuggernautIdleb10(Ent self) { SetAnim(self, 25, JuggernautIdleb11); AiStand(self); }
    internal static void JuggernautIdleb9(Ent self) { SetAnim(self, 24, JuggernautIdleb10); AiStand(self); }
    internal static void JuggernautIdleb8(Ent self) { SetAnim(self, 23, JuggernautIdleb9); AiStand(self); }
    internal static void JuggernautIdleb7(Ent self) { SetAnim(self, 22, JuggernautIdleb8); AiStand(self); }
    internal static void JuggernautIdleb6(Ent self) { SetAnim(self, 21, JuggernautIdleb7); AiStand(self); }
    internal static void JuggernautIdleb5(Ent self) { SetAnim(self, 20, JuggernautIdleb6); AiStand(self); }
    internal static void JuggernautIdleb4(Ent self) { SetAnim(self, 19, JuggernautIdleb5); AiStand(self); }
    internal static void JuggernautIdleb3(Ent self) { SetAnim(self, 18, JuggernautIdleb4); AiStand(self); }
    internal static void JuggernautIdleb2(Ent self) { SetAnim(self, 17, JuggernautIdleb3); AiStand(self); }

    internal static void JuggernautIdleb1(Ent self)
    {
        SetAnim(self, 16, JuggernautIdleb2);
        AiStand(self);
        if (Random() < 0.2f)
            PlaySound(self, ChanAuto, "monsters/juggers/jidle.wav", 1, AttnNorm);
    }

    internal static void JuggernautIdle(Ent self)
    {
        if (Random() < 0.5f)
            JuggernautIdlea1(self);
        else
            JuggernautIdleb1(self);
    }

    internal static void JuggernautWalk10(Ent self) { SetAnim(self, 41, JuggernautWalk1); AiWalk(self, 8); JuggerCheckWater(self); }
    internal static void JuggernautWalk9(Ent self) { SetAnim(self, 40, JuggernautWalk10); AiWalk(self, 4); JuggerCheckWater(self); }
    internal static void JuggernautWalk8(Ent self) { SetAnim(self, 39, JuggernautWalk9); AiWalk(self, 0); JuggerCheckWater(self); }
    internal static void JuggernautWalk7(Ent self) { SetAnim(self, 38, JuggernautWalk8); AiWalk(self, 0); JuggerCheckWater(self); }

    internal static void JuggernautWalk6(Ent self)
    {
        SetAnim(self, 37, JuggernautWalk7);
        AiWalk(self, 4);
        JuggerCheckWater(self);
        PlaySound(self, ChanItem, "monsters/juggers/jstep2.wav", 0.25f, AttnNorm);
        if (Random() <= 0.2f && self.Health < (self.MaxHealth * 0.4f))
        {
            if (Random() <= 0.2f)
                PlaySound(self, ChanAuto, "monsters/juggers/jshort3.wav", 1, AttnNorm);
            else
                PlaySound(self, ChanAuto, "monsters/juggers/jshort2.wav", 1, AttnNorm);
        }
    }

    internal static void JuggernautWalk5(Ent self) { SetAnim(self, 36, JuggernautWalk6); AiWalk(self, 8); JuggerCheckWater(self); }
    internal static void JuggernautWalk4(Ent self) { SetAnim(self, 35, JuggernautWalk5); AiWalk(self, 4); JuggerCheckWater(self); }
    internal static void JuggernautWalk3(Ent self) { SetAnim(self, 34, JuggernautWalk4); AiWalk(self, 0); JuggerCheckWater(self); }
    internal static void JuggernautWalk2(Ent self) { SetAnim(self, 33, JuggernautWalk3); AiWalk(self, 0); JuggerCheckWater(self); }

    internal static void JuggernautWalk1(Ent self)
    {
        SetAnim(self, 32, JuggernautWalk2);
        AiWalk(self, 8);
        JuggerCheckWater(self);
        PlaySound(self, ChanItem, "monsters/juggers/jstep1.wav", 0.5f, AttnNorm);
        if (Random() <= 0.4f)
            PlaySound(self, ChanAuto, "monsters/juggers/jwhir.wav", 1, AttnNorm);
        if (Random() <= 0.3f)
            PlaySound(self, ChanAuto, "monsters/juggers/jidle.wav", 1, AttnNorm);
    }

    internal static void JuggernautRun10(Ent self) { SetAnim(self, 41, JuggernautRun1); AiRun(self, 16); JuggerCheckWater(self); }
    internal static void JuggernautRun9(Ent self) { SetAnim(self, 40, JuggernautRun10); AiRun(self, 8); JuggerCheckWater(self); }
    internal static void JuggernautRun8(Ent self) { SetAnim(self, 39, JuggernautRun9); AiRun(self, 0); JuggerCheckWater(self); }
    internal static void JuggernautRun7(Ent self) { SetAnim(self, 38, JuggernautRun8); AiRun(self, 4); JuggerCheckWater(self); }

    internal static void JuggernautRun6(Ent self)
    {
        SetAnim(self, 37, JuggernautRun7);
        AiRun(self, 0);
        PlaySound(self, ChanItem, "monsters/juggers/jstep1.wav", 0.25f, AttnNorm);
        if (Random() <= 0.2f && self.Health < (self.MaxHealth * 0.4f))
            PlaySound(self, ChanAuto, "monsters/juggers/jshort4.wav", 1, AttnNorm);
    }

    internal static void JuggernautRun5(Ent self) { SetAnim(self, 36, JuggernautRun6); AiRun(self, 8); JuggerCheckWater(self); }
    internal static void JuggernautRun4(Ent self) { SetAnim(self, 35, JuggernautRun5); AiRun(self, 16); JuggerCheckWater(self); }
    internal static void JuggernautRun3(Ent self) { SetAnim(self, 34, JuggernautRun4); AiRun(self, 8); JuggerCheckWater(self); }
    internal static void JuggernautRun2(Ent self) { SetAnim(self, 33, JuggernautRun3); AiRun(self, 0); JuggerCheckWater(self); }

    internal static void JuggernautRun1(Ent self)
    {
        SetAnim(self, 32, JuggernautRun2);
        AiRun(self, 0);
        if (Random() <= 0.5f)
            PlaySound(self, ChanItem, "monsters/juggers/jstep3.wav", 0.5f, AttnNorm);
        else
            PlaySound(self, ChanItem, "monsters/juggers/jstep2.wav", 0.5f, AttnNorm);
    }

    internal static void JuggernautRocketTouch(Ent self, Ent toucher)
    {
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        float damg = (50 + (Random() * 10));
        if (toucher.Health != 0)
        {
            if (ResistExplosions(toucher))
                damg *= 0.5f;
            TDamage(toucher, self, self.Owner, damg, self.Projectiledeathtype);
        }
        TRadiusDamage(self, self.Owner, 60, self.Projectiledeathtype, toucher);
        SetOrigin(self, self.Origin - (8 * Normalize(self.Velocity)));
        SendEffect(QuakeEffectId.Explosion, self.Origin, Vector3.Zero, 1);
        BecomeExplosion(self);
    }

    internal static void JuggernautLaunchRocket(Ent self)
    {
        AiFace(self);
        PlaySound(self, ChanWeapon, "weapons/sgun1.wav", 1, AttnNorm);
        Ent newmis = SpawnEntity();
        newmis.Flags = FlProjectile;
        newmis.Owner = self;
        SetMovetype(newmis, MovetypeFlymissile);
        newmis.Solid = SolidBbox;
        newmis.Classname = "juggy_rocket";
        newmis.Projectiledeathtype = DeathType.Juggernaut;
        newmis.Clipgroup = self.Clipgroup;
        MakeVectors(self.Angles);
        float ammo = self.AmmoRockets;
        Vector3 forward = (v_forward * 30);
        Vector3 right = Vector3.Zero;
        Vector3 up = Vector3.Zero;
        if ((ammo / 3) == Floor(ammo / 3))
            right = v_right * 35;
        else if (((ammo + 1) / 3) == Floor((ammo + 1) / 3))
            right = v_right * 31;
        else
            right = v_right * 27;
        if ((Ceil((ammo / 3)) / 2) == Floor((Ceil((ammo / 3)) / 2)))
            up = V(0, 0, 40);
        else
            up = V(0, 0, 32);
        Vector3 org = self.Origin + forward + right + up;
        Vector3 vec = (self.Enemy.Origin + V(0, 0, 16)) - (self.Origin + forward + (v_right * 31) + V(0, 0, 36));
        vec = Normalize(vec);
        newmis.Velocity = (vec * 1000);
        newmis.Angles = VecToAngles(newmis.Velocity);
        SetTouch(newmis, JuggernautRocketTouch);
        newmis.Nextthink = Time + 5;
        SetThink(newmis, Delete);
        SetModel(newmis, "progs/missile.mdl");
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        SetOrigin(newmis, org);
        newmis.Effects = EfMuzzleflash;
        Push(Lists.Projectiles, newmis);
        self.AmmoRockets = (self.AmmoRockets - 1);
        self.Count = (self.Count + 1);
        if (self.Count < Floor(((Random() * (Skill + 1)) * 1.5f)) && self.AmmoRockets > 0)
            JuggernautFirea6(self);
    }

    internal static void JuggernautLaserTouch(Ent self, Ent toucher)
    {
        if (toucher.Solid == SolidTrigger)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        if (toucher.Takedamage != 0)
        {
            SpawnTouchblood(self, 15, toucher);
            TDamage(toucher, self, self.Owner, 15, self.Projectiledeathtype);
        }
        PlaySound(self, ChanBody, "enforcer/enfstop.wav", 1, AttnStatic);
        Delete(self);
    }

    internal static void JuggernautFireChain(Ent self)
    {
        AiFace(self);
        if (self.AmmoCells < 1)
        {
            PlaySound(self, ChanWeapon, "monsters/juggers/jwhir.wav", 1, AttnNorm);
            return;
        }
        if (Random() <= 0.2f)
            PlaySound(self, ChanAuto, "monsters/juggers/jwhir.wav", 1, AttnNorm);
        PlaySound(self, ChanWeapon, "monsters/juggers/jshot.wav", 1, AttnNorm);
        MakeVectors(self.Angles);
        Vector3 org = (((self.Origin + (v_forward * 10)) - (v_right * 30)) + V(0, 0, 60));
        Vector3 dir = ((self.Enemy.Origin + V(0, 0, 16)) - (self.Enemy.Velocity * 0.2f));
        dir = Normalize(dir - org);
        Ent newmis = LaunchSpike(self, org, dir);
        newmis.Projectiledeathtype = DeathType.Juggernaut;
        SetTouch(newmis, JuggernautLaserTouch);
        self.AmmoCells -= 1;
        CsqcProjectile(newmis, true, QuakeProjectileId.Laser, true);
    }

    internal static void JuggernautFirea14(Ent self) { SetAnim(self, 53, JuggernautRun1); AiFace(self); JuggerCheckWater(self); }
    internal static void JuggernautFirea13(Ent self) { SetAnim(self, 52, JuggernautFirea14); AiFace(self); }
    internal static void JuggernautFirea12(Ent self) { SetAnim(self, 52, JuggernautFirea13); AiFace(self); }
    internal static void JuggernautFirea11(Ent self) { SetAnim(self, 52, JuggernautFirea12); AiFace(self); }
    internal static void JuggernautFirea10(Ent self) { SetAnim(self, 51, JuggernautFirea11); AiFace(self); }
    internal static void JuggernautFirea9(Ent self) { SetAnim(self, 50, JuggernautFirea10); AiFace(self); }
    internal static void JuggernautFirea8(Ent self) { SetAnim(self, 49, JuggernautFirea9); AiFace(self); JuggernautLaunchRocket(self); }
    internal static void JuggernautFirea7(Ent self) { SetAnim(self, 48, JuggernautFirea8); AiFace(self); }
    internal static void JuggernautFirea6(Ent self) { SetAnim(self, 47, JuggernautFirea7); AiFace(self); JuggerCheckWater(self); }
    internal static void JuggernautFirea5(Ent self) { SetAnim(self, 46, JuggernautFirea6); AiFace(self); }

    internal static void JuggernautFirea4(Ent self)
    {
        SetAnim(self, 45, JuggernautFirea5);
        AiFace(self);
        PlaySound(self, ChanVoice, "monsters/juggers/jlocked.wav", 1, AttnNorm);
    }

    internal static void JuggernautFirea3(Ent self) { SetAnim(self, 44, JuggernautFirea4); AiFace(self); }
    internal static void JuggernautFirea2(Ent self) { SetAnim(self, 43, JuggernautFirea3); AiFace(self); }
    internal static void JuggernautFirea1(Ent self) { SetAnim(self, 42, JuggernautFirea2); AiFace(self); JuggerCheckWater(self); self.Count = 0; }

    internal static void JuggernautFireb4(Ent self)
    {
        SetAnim(self, 59, JuggernautFireb1);
        JuggernautFireChain(self);
        Ent targ = self.Enemy;
        Vector3 spot1 = (self.Origin + self.ViewOfs);
        Vector3 spot2 = (targ.Origin + targ.ViewOfs);
        TraceLine(spot1, spot2, 0, self);
        if (trace_ent != targ || (trace_inopen && trace_inwater) || Random() < 0.3f)
        {
            JuggernautRun1(self);
            return;
        }
    }

    internal static void JuggernautFireb3(Ent self) { SetAnim(self, 58, JuggernautFireb4); AiFace(self); }
    internal static void JuggernautFireb2(Ent self) { SetAnim(self, 57, JuggernautFireb3); JuggernautFireChain(self); }
    internal static void JuggernautFireb1(Ent self) { SetAnim(self, 56, JuggernautFireb2); AiFace(self); }

    internal static void JuggernautWalkfire10(Ent self)
    {
        SetAnim(self, 69, JuggernautWalkfire1);
        AiWalk(self, 4);
        JuggernautFireChain(self);
        Ent targ = self.Enemy;
        Vector3 spot1 = (self.Origin + self.ViewOfs);
        Vector3 spot2 = (targ.Origin + targ.ViewOfs);
        TraceLine(spot1, spot2, 0, self);
        if (trace_ent != targ || (trace_inopen && trace_inwater) || Random() < 0.5f)
        {
            JuggernautRun1(self);
            return;
        }
    }

    internal static void JuggernautWalkfire9(Ent self) { SetAnim(self, 68, JuggernautWalkfire10); AiWalk(self, 8); JuggerCheckWater(self); }
    internal static void JuggernautWalkfire8(Ent self) { SetAnim(self, 67, JuggernautWalkfire9); AiWalk(self, 4); JuggernautFireChain(self); }
    internal static void JuggernautWalkfire7(Ent self) { SetAnim(self, 66, JuggernautWalkfire8); AiWalk(self, 0); }

    internal static void JuggernautWalkfire6(Ent self)
    {
        SetAnim(self, 65, JuggernautWalkfire7);
        AiWalk(self, 0);
        JuggernautFireChain(self);
        if (Random() <= 0.5f)
            PlaySound(self, ChanItem, "monsters/juggers/jstep3.wav", 0.25f, AttnNorm);
        else
            PlaySound(self, ChanItem, "monsters/juggers/jstep1.wav", 0.25f, AttnNorm);
    }

    internal static void JuggernautWalkfire5(Ent self) { SetAnim(self, 64, JuggernautWalkfire6); AiWalk(self, 4); JuggerCheckWater(self); }
    internal static void JuggernautWalkfire4(Ent self) { SetAnim(self, 63, JuggernautWalkfire5); AiWalk(self, 8); JuggernautFireChain(self); }
    internal static void JuggernautWalkfire3(Ent self) { SetAnim(self, 62, JuggernautWalkfire4); AiWalk(self, 4); }

    internal static void JuggernautWalkfire2(Ent self)
    {
        SetAnim(self, 61, JuggernautWalkfire3);
        AiWalk(self, 0);
        JuggerCheckWater(self);
        JuggernautFireChain(self);
    }

    internal static void JuggernautWalkfire1(Ent self)
    {
        SetAnim(self, 60, JuggernautWalkfire2);
        AiWalk(self, 0);
        if (Random() <= 0.5f)
            PlaySound(self, ChanItem, "monsters/juggers/jstep1.wav", 0.25f, AttnNorm);
        else
            PlaySound(self, ChanItem, "monsters/juggers/jstep2.wav", 0.25f, AttnNorm);
    }

    internal static void JuggernautFire(Ent self)
    {
        if (Random() < 0.2f)
        {
            if (Random() < 0.65f && self.AmmoRockets > 0)
            {
                if (self.Health < (self.MaxHealth * 0.5f))
                    PlaySound(self, ChanBody, "monsters/juggers/jhydro2.wav", 1, AttnNorm);
                else
                    PlaySound(self, ChanBody, "monsters/juggers/jhydro3.wav", 1, AttnNorm);
                JuggernautFirea1(self);
            }
            else if (self.AmmoCells > 0)
            {
                PlaySound(self, ChanBody, "monsters/juggers/jhydro1.wav", 1, AttnNorm);
                if (self.Frame == 32)
                    JuggernautWalkfire1(self);
                else if (self.Frame == 33)
                    JuggernautWalkfire2(self);
                else if (self.Frame == 34)
                    JuggernautWalkfire3(self);
                else if (self.Frame == 35)
                    JuggernautWalkfire4(self);
                else if (self.Frame == 36)
                    JuggernautWalkfire5(self);
                else if (self.Frame == 37)
                    JuggernautWalkfire6(self);
                else if (self.Frame == 38)
                    JuggernautWalkfire7(self);
                else if (self.Frame == 39)
                    JuggernautWalkfire8(self);
                else if (self.Frame == 40)
                    JuggernautWalkfire9(self);
                else if (self.Frame == 41)
                    JuggernautWalkfire10(self);
            }
        }
    }

    internal static void JuggernautAiMelee(Ent self, string deathtype)
    {
        if (!self.Enemy)
            return;
        float r = Random();
        if (VLen(self.Enemy.Origin - self.Origin) <= 80)
        {
            float ldmg = (((Random() + Random()) + Random()) * 15);
            TDamage(self.Enemy, self, self, ldmg, deathtype);
            if (r <= 0.3f)
                PlaySound(self, ChanWeapon, "monsters/juggers/jwhap1.wav", 1, AttnNorm);
            else if (r <= 0.6f)
                PlaySound(self, ChanWeapon, "monsters/juggers/jwhap2.wav", 1, AttnNorm);
            else
                PlaySound(self, ChanWeapon, "monsters/juggers/jwhap3.wav", 1, AttnNorm);
        }
        else if (r <= 0.3f)
            PlaySound(self, ChanWeapon, "monsters/juggers/jswipe1.wav", 1, AttnNorm);
        else if (r <= 0.6f)
            PlaySound(self, ChanWeapon, "monsters/juggers/jswipe2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChanWeapon, "monsters/juggers/jswipe3.wav", 1, AttnNorm);
    }

    internal static void JuggernautMelee12(Ent self) { SetAnim(self, 81, JuggernautRun1); AiCharge(self, 0); }
    internal static void JuggernautMelee11(Ent self) { SetAnim(self, 80, JuggernautMelee12); AiCharge(self, 0); }
    internal static void JuggernautMelee10(Ent self) { SetAnim(self, 79, JuggernautMelee11); AiCharge(self, 4); }

    internal static void JuggernautMelee9(Ent self)
    {
        SetAnim(self, 78, JuggernautMelee10);
        AiCharge(self, 4);
        JuggernautAiMelee(self, DeathType.Juggernaut);
    }

    internal static void JuggernautMelee8(Ent self)
    {
        SetAnim(self, 77, JuggernautMelee9);
        AiCharge(self, 8);
        JuggernautAiMelee(self, DeathType.Juggernaut);
    }

    internal static void JuggernautMelee7(Ent self) { SetAnim(self, 76, JuggernautMelee8); AiCharge(self, 8); }
    internal static void JuggernautMelee6(Ent self) { SetAnim(self, 75, JuggernautMelee7); AiCharge(self, 4); }
    internal static void JuggernautMelee5(Ent self) { SetAnim(self, 74, JuggernautMelee6); AiCharge(self, 0); JuggerCheckWater(self); }
    internal static void JuggernautMelee4(Ent self) { SetAnim(self, 73, JuggernautMelee5); AiCharge(self, 0); JuggerCheckWater(self); }
    internal static void JuggernautMelee3(Ent self) { SetAnim(self, 72, JuggernautMelee4); AiCharge(self, 0); JuggerCheckWater(self); }
    internal static void JuggernautMelee2(Ent self) { SetAnim(self, 71, JuggernautMelee3); AiCharge(self, 0); JuggerCheckWater(self); }
    internal static void JuggernautMelee1(Ent self) { SetAnim(self, 70, JuggernautMelee2); AiCharge(self, 0); JuggerCheckWater(self); }
    internal static void JuggernautMeleeb8(Ent self) { SetAnim(self, 89, JuggernautRun1); AiCharge(self, 0); }
    internal static void JuggernautMeleeb7(Ent self) { SetAnim(self, 88, JuggernautMeleeb8); AiCharge(self, 0); }

    internal static void JuggernautMeleeb6(Ent self)
    {
        SetAnim(self, 87, JuggernautMeleeb7);
        AiCharge(self, 0);
        JuggernautAiMelee(self, DeathType.Juggernaut);
        JuggernautAiMelee(self, DeathType.Juggernaut);
    }

    internal static void JuggernautMeleeb5(Ent self) { SetAnim(self, 86, JuggernautMeleeb6); AiCharge(self, 0); }
    internal static void JuggernautMeleeb4(Ent self) { SetAnim(self, 85, JuggernautMeleeb5); AiCharge(self, 0); }
    internal static void JuggernautMeleeb3(Ent self) { SetAnim(self, 84, JuggernautMeleeb4); AiCharge(self, 0); }
    internal static void JuggernautMeleeb2(Ent self) { SetAnim(self, 83, JuggernautMeleeb3); AiCharge(self, 0); }
    internal static void JuggernautMeleeb1(Ent self) { SetAnim(self, 82, JuggernautMeleeb2); AiCharge(self, 0); }

    internal static void JuggernautMelee(Ent self)
    {
        if (VLen((self.Enemy.Origin + self.Enemy.ViewOfs) - (self.Origin + self.ViewOfs)) < 80)
            JuggernautMeleeb1(self);
        else
            JuggernautMelee1(self);
    }

    internal static void SpawnMonsterJuggernaut(Ent self) { MonsterStart(self, true, Monsters.Juggernaut); }
    internal static void SpawnMonsterJuggernaut2(Ent self) { MonsterStart(self, true, Monsters.Juggernaut); }
    internal static void SpawnMonsterHunter(Ent self) { MonsterStart(self, true, Monsters.Juggernaut); }
    internal static void SpawnMonsterTormentor(Ent self) { MonsterStart(self, true, Monsters.Juggernaut); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        float r = Random();
        if (r <= 0.5f)
            actor.Mdl = "progs/jugg.mdl";
        else
            actor.Mdl = "progs/jugg2.mdl";
        SetModel(actor, actor.Mdl);
        SetSize(actor, self.Mins, self.Maxs);
        actor.Health = 1000;
        actor.Gibhealth = -50;
        actor.ThStand = JuggernautIdle;
        actor.ThWalk = JuggernautWalk1;
        actor.ThRun = JuggernautRun1;
        actor.ThDie = JuggernautDie;
        actor.ThMelee = JuggernautMelee;
        actor.ThMissile = JuggernautFire;
        actor.ThPain = JuggernautPain;
        actor.AmmoRockets = 18;
        actor.AmmoCells = 30;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "monsters/juggers/jlocked.wav", 1, AttnNorm);
        return true;
    }
}
