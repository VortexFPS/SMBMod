#nullable disable warnings
// Converted from common/monsters/monster/goat.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class GoatScript
{
    internal const int AnimGoatStand = 28;
    internal const int AnimGoatWalk = 1;
    internal const int AnimGoatDeath = 4;
    internal const int AnimGoatJump = 18;
    internal const int AnimGoatRam = 18;

    internal static void GoatIdlesound(Ent self)
    {
        if (Time < self.PainFinished)
            return;
        if (Random() < 0.2f && Time >= self.IdleFinished)
        {
            self.IdleFinished = Time + 2;
            float r = Floor(Random() * 9) + 1;
            switch (r)
            {
                default:
                case 1:
                    PlaySound(self, ChVoice, "goat/scream1.wav", 1, AttnNorm);
                    break;
                case 2:
                    PlaySound(self, ChVoice, "goat/scream2.wav", 1, AttnNorm);
                    break;
                case 3:
                    PlaySound(self, ChVoice, "goat/scream3.wav", 1, AttnNorm);
                    break;
                case 4:
                    PlaySound(self, ChVoice, "goat/scream4.wav", 1, AttnNorm);
                    break;
                case 5:
                    PlaySound(self, ChVoice, "goat/scream5.wav", 1, AttnNorm);
                    break;
                case 6:
                    PlaySound(self, ChVoice, "goat/scream6.wav", 1, AttnNorm);
                    break;
                case 7:
                    PlaySound(self, ChVoice, "goat/scream7.wav", 1, AttnNorm);
                    break;
                case 8:
                    PlaySound(self, ChVoice, "goat/scream8.wav", 1, AttnNorm);
                    break;
                case 9:
                    PlaySound(self, ChVoice, "goat/scream9.wav", 1, AttnNorm);
                    break;
            }
        }
    }

    internal static void GoatStand(Ent self)
    {
        self.Walkframe += 1;
        if (self.Walkframe < AnimGoatStand || self.Walkframe > 117)
            self.Walkframe = AnimGoatStand;
        SetAnim(self, self.Walkframe, GoatStand);
        AiStand(self);
        GoatIdlesound(self);
    }

    internal static void GoatMoveframe(Ent self)
    {
        self.Walkframe += 1;
        if (self.Walkframe < AnimGoatWalk || self.Walkframe > 16)
            self.Walkframe = AnimGoatWalk;
        if (Time >= self.Footstep && IsOnGround(self) && self.Origin != self.Oldorigin)
        {
            self.Oldorigin = self.Origin;
            self.Footstep = Time + 0.6f * Random();
            float r = Floor(Random() * 6) + 1;
            switch (r)
            {
                default:
                case 1:
                    PlaySound(self, ChVoice, "goat/step1.wav", 1, AttnNorm);
                    break;
                case 2:
                    PlaySound(self, ChVoice, "goat/step2.wav", 1, AttnNorm);
                    break;
                case 3:
                    PlaySound(self, ChVoice, "goat/step3.wav", 1, AttnNorm);
                    break;
                case 4:
                    PlaySound(self, ChVoice, "goat/step4.wav", 1, AttnNorm);
                    break;
                case 5:
                    PlaySound(self, ChVoice, "goat/step5.wav", 1, AttnNorm);
                    break;
                case 6:
                    PlaySound(self, ChVoice, "goat/step6.wav", 1, AttnNorm);
                    break;
            }
        }
        GoatIdlesound(self);
    }

    internal static void GoatWalk(Ent self) { GoatMoveframe(self); SetAnim(self, self.Walkframe, GoatWalk); AiWalk(self, 6); }
    internal static void GoatRun(Ent self) { GoatMoveframe(self); SetAnim(self, self.Walkframe, GoatRun); AiRun(self, 10); }
    internal static void GoatJump9(Ent self) { SetAnimofs(self, AnimGoatJump, 10, GoatRun); }
    internal static void GoatJump8(Ent self) { SetAnimofs(self, AnimGoatJump, 9, GoatJump9); }
    internal static void GoatJump7(Ent self) { SetAnimofs(self, AnimGoatJump, 8, GoatJump8); }
    internal static void GoatJump6(Ent self) { SetAnimofs(self, AnimGoatJump, 7, GoatJump7); }
    internal static void GoatJump5(Ent self) { SetAnimofs(self, AnimGoatJump, 6, GoatJump6); }
    internal static void GoatJump4(Ent self) { SetAnimofs(self, AnimGoatJump, 5, GoatJump5); }

    internal static void GoatJump3(Ent self)
    {
        SetAnimofs(self, AnimGoatJump, 4, GoatJump3);
        if (IsOnGround(self))
            SetThink(self, GoatJump4);
    }

    internal static void GoatJump2(Ent self)
    {
        SetAnimofs(self, AnimGoatJump, 3, GoatJump3);
        if (Random() < 0.5f)
            PlaySound(self, ChVoice, "goat/jump1.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "goat/jump2.wav", 1, AttnNorm);
        FixedMakeVectors(self.Angles);
        self.Velocity = v_forward * (Random() * 200) + v_up * (Random() * 200);
        if (Random() < 0.333f)
            self.Velocity = self.Velocity with { Z = self.Velocity.Z + (Random() * 400) };
        UnsetOnGround(self);
    }

    internal static void GoatJump1(Ent self) { SetAnimofs(self, AnimGoatJump, 2, GoatJump2); }

    internal static void GoatMelee(Ent self)
    {
        SetAnimofs(self, AnimGoatJump, 1, GoatJump1);
        self.IdealYaw = Random() * 180;
        Changeyaw(self);
        self.AttackFinished = Time + 2;
    }

    internal static void GoatBonk(Ent self, Ent toucher)
    {
        if (Time < self.GoatBashTime)
            return;
        if (self.Velocity == Vector3.Zero)
            return;
        MakeVectors(self.Angles);
        Vector3 vec = Normalize(toucher.Origin - self.Origin);
        float dot = Dot(vec, v_forward);
        if (dot < 0.3f)
            return;
        if ((toucher.Monsterdef.Spawnflags & MonsterBit.Boss) == 0 && (toucher.Monsterdef.Spawnflags & MonsterBit.Stationary) == 0)
        {
            float pushforce = 100 / VLen(toucher.Maxs - toucher.Mins);
            MakeVectors(self.Angles);
            toucher.Velocity = v_forward * (300 * pushforce);
            toucher.Velocity = toucher.Velocity with { Z = (125 * pushforce) };
        }
        TeExplosion2(toucher.Origin, 230, 5);
        float ldmg = 15 + 10 * Random();
        if ((toucher.Monsterdef.Spawnflags & MonsterBit.Undead) != 0)
            ldmg = 120;
        TDamage(toucher, self, self, ldmg, DeathType.Goat);
        PlaySound(self, ChVoice, "player_goat/bonk.wav", 1, AttnNorm);
        self.GoatBashTime = Time + 0.5f;
    }

    internal static void GoatRamTouch(Ent self, Ent toucher)
    {
        if (self.Health <= 0 || (self.Takedamage == 0))
            return;
        if (toucher.Takedamage != 0)
            GoatBonk(self, toucher);
    }

    internal static void GoatRam7(Ent self) { SetAnim(self, AnimGoatRam, GoatRun); SetTouch(self, null); }

    internal static void GoatRam6(Ent self)
    {
        SetAnim(self, AnimGoatRam, GoatRam7);
        self.AttackFinished = Time + 3;
        self.Nextthink = Time + 1;
        SetTouch(self, GoatRamTouch);
        AiFace(self);
        UnsetOnGround(self);
        FixedMakeVectors(self.Angles);
        self.Velocity = v_forward * 1200;
        self.Velocity = self.Velocity with { Z = self.Velocity.Z + 150 };
    }

    internal static void GoatRam5(Ent self) { SetAnim(self, AnimGoatRam, GoatRam6); AiFace(self); }
    internal static void GoatRam4(Ent self) { SetAnim(self, AnimGoatRam, GoatRam5); AiFace(self); }
    internal static void GoatRam3(Ent self) { SetAnim(self, AnimGoatRam, GoatRam4); AiFace(self); }
    internal static void GoatRam2(Ent self) { SetAnim(self, AnimGoatRam, GoatRam3); AiFace(self); }

    internal static void GoatRam1(Ent self)
    {
        SetAnim(self, AnimGoatRam, GoatRam2);
        if (self.Enemy.MChampion == "Goat" && Random() < 0.5f)
        {
            GoatMelee(self);
            if (Random() < 0.5f)
                PlaySound(self, ChVoice, "player_goat/death2.wav", 1, AttnNorm);
            return;
        }
        AiFace(self);
        float r = Random();
        if (r < 0.2f)
            PlaySound(self, ChVoice, "goat/screaming_pre_ram1.wav", 1, AttnNorm);
        else if (r < 0.4f)
            PlaySound(self, ChVoice, "goat/screaming_pre_ram2.wav", 1, AttnNorm);
        else if (r < 0.6f)
            PlaySound(self, ChVoice, "goat/screaming_pre_ram3.wav", 1, AttnNorm);
        else if (r < 0.8f)
            PlaySound(self, ChVoice, "goat/screaming_pre_ram4.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "goat/screaming_pre_ram5.wav", 1, AttnNorm);
    }

    internal static void GoatPain6(Ent self) { SetAnim(self, AnimGoatStand, GoatRun); self.Colormod = self.Charmed ? V(0, 1, 0) : V(1, 1, 1); }
    internal static void GoatPain5(Ent self) { SetAnim(self, AnimGoatStand, GoatPain6); }
    internal static void GoatPain4(Ent self) { SetAnim(self, AnimGoatStand, GoatPain5); self.Colormod = V(1, 0.8f, 0.8f); }
    internal static void GoatPain3(Ent self) { SetAnim(self, AnimGoatStand, GoatPain4); }
    internal static void GoatPain2(Ent self) { SetAnim(self, AnimGoatStand, GoatPain3); AiPain(self, 6); self.Colormod = V(1, 0.6f, 0.6f); }
    internal static void GoatPain1(Ent self) { SetAnim(self, AnimGoatStand, GoatPain2); AiPain(self, 6); }

    internal static void GoatPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (GetTouch(self) == GoatRamTouch)
            return;
        float r = Random();
        if (r < 0.33f)
            PlaySound(self, ChVoice, "goat/screaming_hurt1.wav", 1, AttnNorm);
        else if (r < 0.66f)
            PlaySound(self, ChVoice, "goat/screaming_hurt2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "goat/screaming_hurt3.wav", 1, AttnNorm);
        self.PainFinished = Time + 1.1f;
        self.Colormod = V(1, 0.9f, 0.9f);
        self.Scale = 1;
        SetThink(self, GoatPain1);
        self.Nextthink = Time;
    }

    internal static void GoatDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float r = Random();
        if (r < 0.33f)
            PlaySound(self, ChVoice, "goat/screaming_death1.wav", 1, AttnNorm);
        else if (r < 0.66f)
            PlaySound(self, ChVoice, "goat/screaming_death2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "goat/screaming_death3.wav", 1, AttnNorm);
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
        self.Solid = SolidNot;
        McmonsterDie(self, null);
    }

    internal static void SpawnMonsterGoat(Ent self) { MonsterStart(self, true, Monsters.MCGoat); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.Spawnflags |= SpawnflagNearsighted;
        actor.YawSpeed = 90;
        if (Random() < 0.15f)
        {
            actor.Colormap = 255;
            actor.Colormap = (int)actor.Colormap | Bit(10);
        }
        actor.Health = 100;
        actor.ThStand = GoatStand;
        actor.ThWalk = GoatWalk;
        actor.ThRun = GoatRun;
        actor.ThPain = GoatPain;
        actor.ThDie = GoatDie;
        actor.ThMelee = GoatMelee;
        actor.ThMissile = GoatRam1;
        return true;
    }
}
