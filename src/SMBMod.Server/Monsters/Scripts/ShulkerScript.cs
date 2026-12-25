#nullable disable warnings
// Converted from common/monsters/monster/shulker.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class ShulkerScript
{
    internal const int AnimShulkerLoop = 0;
    internal const int AnimShulkerOpen = 1;
    internal const int AnimShulkerClose = 54;

    internal static void ShulkerFrame(Ent self)
    {
        self.Walkframe += 1;
        if (self.Walkframe < AnimShulkerLoop || self.Walkframe > 95)
            self.Walkframe = AnimShulkerLoop;
        switch (self.Walkframe)
        {
            case 2:
            case 65:
                self.ResistCells = 0.9f;
                self.ResistShells = self.ResistCells;
                self.ResistRockets = 0.9f;
                self.ResistNails = self.ResistRockets;
                break;
            case 16:
                self.ResistCells = 0;
                self.ResistShells = self.ResistCells;
                self.ResistRockets = 0;
                self.ResistNails = self.ResistRockets;
                break;
            case 26:
                if (self.Enemy)
                {
                    float r = Floor(Random() * 7) + 1;
                    switch (r)
                    {
                        default:
                        case 1:
                            PlaySound(self, ChWeaponSingle, "shulker/ambient1.wav", 1, AttnNorm);
                            break;
                        case 2:
                            PlaySound(self, ChWeaponSingle, "shulker/ambient2.wav", 1, AttnNorm);
                            break;
                        case 3:
                            PlaySound(self, ChWeaponSingle, "shulker/ambient3.wav", 1, AttnNorm);
                            break;
                        case 4:
                            PlaySound(self, ChWeaponSingle, "shulker/ambient4.wav", 1, AttnNorm);
                            break;
                        case 5:
                            PlaySound(self, ChWeaponSingle, "shulker/ambient5.wav", 1, AttnNorm);
                            break;
                        case 6:
                            PlaySound(self, ChWeaponSingle, "shulker/ambient6.wav", 1, AttnNorm);
                            break;
                        case 7:
                            PlaySound(self, ChWeaponSingle, "shulker/ambient7.wav", 1, AttnNorm);
                            break;
                    }
                }
                break;
            case 32:
                if (self.Enemy)
                    ShulkerShoot(self);
                break;
        }
        SetAnim(self, self.Walkframe, ShulkerFrame);
        self.Nextthink = Time + 0.05f;
        if (self.Enemy)
            AiRun(self, 0);
        else
            AiWalk(self, 0);
    }

    internal static void ShulkerMissile(Ent self)
    {
        Vector3 dir = Normalize((self.Enemy.Origin + V(0, 0, 10)) - self.Origin);
        float dist = VLen(self.Enemy.Origin - self.Origin);
        float flytime = dist * 0.002f;
        if (flytime < 0.1f)
            flytime = 0.1f;
        self.Effects |= EfMuzzleflash;
        Ent missile = SpawnEntity();
        missile.Flags = FlProjectile;
        missile.Classname = "vore_ball";
        missile.Owner = self;
        missile.Projectiledeathtype = DeathType.Shulker;
        missile.Clipgroup = self.Clipgroup;
        missile.Solid = SolidBbox;
        SetMovetype(missile, MovetypeFlymissile);
        SetModel(missile, "progs/v_spike.mdl");
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        missile.Origin = self.Origin;
        missile.Velocity = dir * 200;
        missile.Colormod = V(1, 0.99f, 0.81f);
        missile.Avelocity = V(300, 300, 300);
        missile.Nextthink = flytime + Time;
        missile.Count = Time + 10;
        SetThink(missile, ShulkerHome);
        missile.Enemy = self.Enemy;
        SetTouch(missile, ShulkerMissileTouch);
        Push(Lists.Projectiles, missile);
    }

    internal static void ShulkerHome(Ent self)
    {
        Vector3 vtemp = self.Enemy.Origin + V(0, 0, 10);
        if (self.Enemy.Health < 1 || (self.Enemy.Flags & FlNotarget) != 0 || Time > self.Count)
        {
            Delete(self);
            return;
        }
        Vector3 dir = Normalize(vtemp - self.Origin);
        self.Velocity = dir * 250;
        self.Nextthink = Time + 0.2f;
        SetThink(self, ShulkerHome);
    }

    internal static void ShulkerMissileTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (toucher.Takedamage != 0)
        {
            float efftime = 7;
            float curtime = StatusTime(QuakeStatusEffectId.Levitation, toucher);
            if ((Time + efftime) > curtime)
                StatusApply(QuakeStatusEffectId.Levitation, toucher, Time + efftime, 0);
        }
        if (toucher.Monsterdef is not null && (toucher.Monsterdef.Spawnflags & MonsterBit.Undead) != 0)
            TDamage(toucher, self, self, 110, self.Projectiledeathtype);
        TRadiusDamage(self, self.Owner, 15, self.Projectiledeathtype, World);
        float r = Random();
        if (r < 0.25f)
            PlaySound(self, ChShots, "shulker/hit1.wav", 1, AttnNorm);
        else if (r < 0.50f)
            PlaySound(self, ChShots, "shulker/hit2.wav", 1, AttnNorm);
        else if (r < 0.75f)
            PlaySound(self, ChShots, "shulker/hit3.wav", 1, AttnNorm);
        else
            PlaySound(self, ChShots, "shulker/hit4.wav", 1, AttnNorm);
        TeExplosion2(self.Origin, 10, 5);
        Delete(self);
    }

    internal static void ShulkerShoot(Ent self)
    {
        float r = Random();
        if (r < 0.25f)
            PlaySound(self, ChVoice, "shulker/shoot1.wav", 1, AttnNorm);
        else if (r < 0.50f)
            PlaySound(self, ChVoice, "shulker/shoot2.wav", 1, AttnNorm);
        else if (r < 0.75f)
            PlaySound(self, ChVoice, "shulker/shoot3.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "shulker/shoot4.wav", 1, AttnNorm);
        ShulkerMissile(self);
    }

    internal static void ShulkerTeleport(Ent self)
    {
        Vector3 extrasize = V(1, 1, 1) * 400;
        Vector3 from = self.Origin;
        if (MoveToRandomLocationWithinBounds(self, self.Absmin - extrasize, self.Absmax + extrasize, DpcontentsSolid | DpcontentsCorpse | DpcontentsPlayerclip, DpcontentsSlime | DpcontentsLava | DpcontentsSky | DpcontentsBody | DpcontentsDonotenter, Q3surfaceflagSky, 20, 64, 256, true))
        {
            self.Mangle = V(0, 1, 0) * self.Angles.Y;
            self.Angles = Vector3.Zero;
            PlaySoundAt(World, from, ChTrigger, "shulker/portal.wav", 1, AttnNorm);
            PlaySoundAt(World, self.Origin, ChTrigger, "shulker/portal2.wav", 1, AttnNorm);
            TeTeleport(self.Origin);
            TeTeleport(from);
            UnsetOnGround(self);
        }
    }

    internal static void ShulkerPain6(Ent self) { SetAnim(self, self.Walkframe, ShulkerFrame); self.Colormod = self.Charmed ? V(0, 1, 0) : V(1, 1, 1); }
    internal static void ShulkerPain5(Ent self) { SetAnim(self, self.Walkframe, ShulkerPain6); }
    internal static void ShulkerPain4(Ent self) { SetAnim(self, self.Walkframe, ShulkerPain5); self.Colormod = V(1, 0.8f, 0.8f); }
    internal static void ShulkerPain3(Ent self) { SetAnim(self, self.Walkframe, ShulkerPain4); }
    internal static void ShulkerPain2(Ent self) { SetAnim(self, self.Walkframe, ShulkerPain3); self.Colormod = V(1, 0.6f, 0.6f); }
    internal static void ShulkerPain1(Ent self) { SetAnim(self, self.Walkframe, ShulkerPain2); }

    internal static void ShulkerPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        bool isClosed = (self.Walkframe > 64 || self.Walkframe < 10);
        if (isClosed)
        {
            float r = Random();
            if (r < 0.2f)
                PlaySound(self, ChVoice, "shulker/hurt_closed1.wav", 1, AttnNorm);
            else if (r < 0.4f)
                PlaySound(self, ChVoice, "shulker/hurt_closed2.wav", 1, AttnNorm);
            else if (r < 0.6f)
                PlaySound(self, ChVoice, "shulker/hurt_closed3.wav", 1, AttnNorm);
            else if (r < 0.8f)
                PlaySound(self, ChVoice, "shulker/hurt_closed4.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "shulker/hurt_closed5.wav", 1, AttnNorm);
        }
        else
        {
            float r = Random();
            if (r < 0.33f)
                PlaySound(self, ChVoice, "shulker/hurt1.wav", 1, AttnNorm);
            else if (r < 0.66f)
                PlaySound(self, ChVoice, "shulker/hurt2.wav", 1, AttnNorm);
            else
                PlaySound(self, ChVoice, "shulker/hurt3.wav", 1, AttnNorm);
        }
        self.PainFinished = Time + 0.6f;
        self.Colormod = V(1, 0.9f, 0.9f);
        if (Random() < 0.80f)
            ShulkerTeleport(self);
        ShulkerPain1(self);
    }

    internal static void ShulkerDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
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
        float r = Random();
        if (r < 0.25f)
            PlaySound(self, ChVoice, "shulker/death1.wav", 1, AttnNorm);
        else if (r < 0.50f)
            PlaySound(self, ChVoice, "shulker/death2.wav", 1, AttnNorm);
        else if (r < 0.75f)
            PlaySound(self, ChVoice, "shulker/death3.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "shulker/death4.wav", 1, AttnNorm);
        self.Solid = SolidNot;
        McmonsterDie(self, null);
    }

    internal static void SpawnMonsterShulker(Ent self) { MonsterStart(self, true, Monsters.Shulker); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.YawSpeed = 90;
        actor.Health = 100;
        actor.ThStand = ShulkerFrame;
        actor.ThWalk = ShulkerFrame;
        actor.ThRun = ShulkerFrame;
        actor.ThPain = ShulkerPain;
        actor.ThDie = ShulkerDie;
        return true;
    }
}
