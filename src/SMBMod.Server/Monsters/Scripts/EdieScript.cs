#nullable disable warnings
// Converted from common/monsters/monster/edie.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class EdieScript
{
    internal const int AnimEdieRun = 0;
    internal const int AnimEdieRunfire = 16;
    internal const int AnimEdieFiresitstart = 32;
    internal const int AnimEdieFiresit = 40;
    internal const int AnimEdieFiresitend = 56;
    internal const int AnimEdiePain = 60;
    internal const int AnimEdiePainb = 72;
    internal const int AnimEdieFswing = 77;
    internal const int AnimEdieFswingend = 88;
    internal const int AnimEdieBswing = 98;
    internal const int AnimEdieDeath = 112;

    internal static void EdieSpikeTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        float damg = 10;
        if (toucher.Health != 0)
        {
            TDamage(toucher, self, self.Owner, damg, self.Projectiledeathtype);
            SpawnTouchblood(self, 18, toucher);
        }
        else
        {
            SetOrigin(self, self.Origin - 8 * Normalize(self.Velocity));
            TeSuperspike(self.Origin);
        }
        Delete(self);
    }

    internal static void BreakToNormalRun(Ent self, float frm)
    {
        switch (frm)
        {
            case 1:
                SetThink(self, EdieRun2);
                break;
            case 2:
                SetThink(self, EdieRun3);
                break;
            case 3:
                SetThink(self, EdieRun4);
                break;
            case 4:
                SetThink(self, EdieRun5);
                break;
            case 5:
                SetThink(self, EdieRun6);
                break;
            case 6:
                SetThink(self, EdieRun7);
                break;
            case 7:
                SetThink(self, EdieRun8);
                break;
            case 8:
                SetThink(self, EdieRun9);
                break;
            case 9:
                SetThink(self, EdieRun10);
                break;
            case 10:
                SetThink(self, EdieRun11);
                break;
            case 11:
                SetThink(self, EdieRun12);
                break;
            case 12:
                SetThink(self, EdieRun13);
                break;
            case 13:
                SetThink(self, EdieRun14);
                break;
            case 14:
                SetThink(self, EdieRun15);
                break;
            case 15:
                SetThink(self, EdieRun16);
                break;
            case 16:
                SetThink(self, EdieRun1);
                break;
        }
    }

    internal static void EdieFire(Ent self, float valx, float valy, float valz, bool moving)
    {
        MakeVectors(self.Angles);
        Vector3 org = self.Origin - v_right * valx + v_forward * valy + v_up * valz;
        bool noLoS = !(EdieCheckLoS(self) > 0.6f);
        if (!moving)
        {
            if (noLoS)
            {
                SetThink(self, EdieRun1);
                self.Endtime = Time + 2;
                return;
            }
        }
        if (moving)
        {
            self.Endtime = self.Endtime + 1;
            float frm = self.Frame - 16;
            TraceLine(org, self.Enemy.Origin, 0, self);
            if (self.Endtime > (Random() * 6 + 10))
            {
                BreakToNormalRun(self, frm);
                self.Endtime = Time + 2;
                return;
            }
            else if (trace_ent != self.Enemy)
            {
                if (self.Count > 10)
                {
                    BreakToNormalRun(self, frm);
                    self.Endtime = Time + 2;
                    return;
                }
                self.Count = self.Count + 1;
            }
            else if ((noLoS ? 1 : 0) == 1)
            {
                BreakToNormalRun(self, frm);
                self.Endtime = Time + 2;
                return;
            }
            if (Visible(self, self.Enemy) && self.Count != 0)
                self.Count = 0;
        }
        Ent missile = SpawnEntity();
        missile.Flags = FlProjectile;
        missile.Owner = self;
        missile.Realowner = self;
        SetMovetype(missile, MovetypeFlymissile);
        missile.Solid = SolidBbox;
        missile.Classname = "edie_nail";
        missile.Projectiledeathtype = DeathType.Edie;
        missile.Clipgroup = self.Clipgroup;
        PlaySound(self, ChWeaponSingle, "weapons/spike2.wav", 0.8f, 1.2f);
        if (!moving && Random() < 0.2f)
            moving = true;
        if (!moving)
        {
            if (Visible(self, self.Enemy))
            {
                Vector3 vec = AiShotlead(org, self.Enemy.Origin, self.Enemy.Velocity, 800);
                vec = Normalize(vec - org);
                missile.Velocity = vec * 800;
            }
            else
            {
                missile.Velocity = (self.Enemy.Origin + V(0, 0, 8));
                missile.Velocity = Normalize(missile.Velocity - org);
                missile.Velocity = missile.Velocity * 800;
            }
            missile.Angles = VecToAngles(missile.Velocity);
        }
        else
        {
            missile.Velocity = (self.Enemy.Origin - org);
            missile.Velocity = Normalize(missile.Velocity);
            missile.Velocity = missile.Velocity * 800;
            float dist = 50;
            missile.Velocity = missile.Velocity with { X = missile.Velocity.X + (((Random() * dist * 2) - dist) * 1) };
            missile.Velocity = missile.Velocity with { Y = missile.Velocity.Y + (((Random() * dist * 2) - dist) * 1) };
            missile.Velocity = missile.Velocity with { Z = missile.Velocity.Z + (((Random() * dist * 2) - dist) * 0.5f) };
            missile.Velocity = Normalize(missile.Velocity);
            missile.Velocity = missile.Velocity * 800;
            missile.Angles = VecToAngles(missile.Velocity);
        }
        SetTouch(missile, EdieSpikeTouch);
        missile.Nextthink = Time + 5;
        SetThink(missile, Delete);
        SetModel(missile, "progs/s_spike.mdl");
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, org);
        Push(Lists.Projectiles, missile);
    }

    internal static void EdieStand8(Ent self) { SetAnim(self, 156, EdieStand1); AiStand(self); }
    internal static void EdieStand7(Ent self) { SetAnim(self, 155, EdieStand8); AiStand(self); }
    internal static void EdieStand6(Ent self) { SetAnim(self, 154, EdieStand7); AiStand(self); }
    internal static void EdieStand5(Ent self) { SetAnim(self, 153, EdieStand6); AiStand(self); }
    internal static void EdieStand4(Ent self) { SetAnim(self, 152, EdieStand5); AiStand(self); }
    internal static void EdieStand3(Ent self) { SetAnim(self, 151, EdieStand4); AiStand(self); }
    internal static void EdieStand2(Ent self) { SetAnim(self, 150, EdieStand3); AiStand(self); }

    internal static void EdieStand1(Ent self)
    {
        SetAnim(self, 149, EdieStand2);
        AiStand(self);
        if ((self.Waitmin < Time))
        {
            if (Random() < 0.15f)
            {
                PlaySound(self, ChVoice, "edie/idle1.wav", 1, AttnIdle);
                self.Waitmin = (Time + 3);
            }
        }
    }

    internal static void EdieWalk1(Ent self)
    {
        MonsterAnimate(self, BlisterScript.AnimBlisterStand, 16, EdieWalk1, EdieWalk1);
        float mspeed = 20;
        switch (self.Walkframe + 1)
        {
            case 2:
            case 10:
                MonsterFootstep(self, false);
                break;
        }
        AiWalk(self, mspeed);
    }

    internal static void AiEdieRunFiring(Ent self, float dist, float frm) { self.State = 1; AiFace(self); AiForward(self, dist); }

    internal static void EdieRunFire16(Ent self)
    {
        SetAnimofs(self, AnimEdieRunfire, 16, EdieRunFire1);
        AiEdieRunFiring(self, self.Multiplier * 4, 16);
        EdieFire(self, 16, 44, 34, true);
    }

    internal static void EdieRunFire15(Ent self)
    {
        SetAnimofs(self, AnimEdieRunfire, 15, EdieRunFire16);
        AiEdieRunFiring(self, self.Multiplier * 4, 15);
        EdieFire(self, 16, 52, 34, true);
    }

    internal static void EdieRunFire14(Ent self)
    {
        SetAnimofs(self, AnimEdieRunfire, 14, EdieRunFire15);
        AiEdieRunFiring(self, self.Multiplier * 8, 14);
        EdieFire(self, 16, 46, 37, true);
    }

    internal static void EdieRunFire13(Ent self)
    {
        SetAnimofs(self, AnimEdieRunfire, 13, EdieRunFire14);
        AiEdieRunFiring(self, self.Multiplier * 4, 13);
        EdieFire(self, 15, 53, 35, true);
    }

    internal static void EdieRunFire12(Ent self)
    {
        SetAnimofs(self, AnimEdieRunfire, 12, EdieRunFire13);
        AiEdieRunFiring(self, self.Multiplier * 2, 12);
        EdieFire(self, 16, 44, 36, true);
    }

    internal static void EdieRunFire11(Ent self)
    {
        SetAnimofs(self, AnimEdieRunfire, 11, EdieRunFire12);
        AiEdieRunFiring(self, self.Multiplier * 1, 11);
        EdieFire(self, 13, 52, 35, true);
    }

    internal static void EdieRunFire10(Ent self)
    {
        SetAnimofs(self, AnimEdieRunfire, 10, EdieRunFire11);
        AiEdieRunFiring(self, self.Multiplier * 16, 10);
        EdieFire(self, 15, 42, 37, true);
        PlaySound(self, ChVoice, "edie/step.wav", 1, AttnIdle);
    }

    internal static void EdieRunFire9(Ent self)
    {
        SetAnimofs(self, AnimEdieRunfire, 9, EdieRunFire10);
        AiEdieRunFiring(self, self.Multiplier * 20, 9);
        EdieFire(self, 12, 50, 34, true);
    }

    internal static void EdieRunFire8(Ent self)
    {
        SetAnimofs(self, AnimEdieRunfire, 8, EdieRunFire9);
        AiEdieRunFiring(self, self.Multiplier * 4, 8);
        EdieFire(self, 15, 42, 40, true);
    }

    internal static void EdieRunFire7(Ent self)
    {
        SetAnimofs(self, AnimEdieRunfire, 7, EdieRunFire8);
        AiEdieRunFiring(self, self.Multiplier * 4, 7);
        EdieFire(self, 14, 53, 37, true);
    }

    internal static void EdieRunFire6(Ent self)
    {
        SetAnimofs(self, AnimEdieRunfire, 6, EdieRunFire7);
        AiEdieRunFiring(self, self.Multiplier * 8, 6);
        EdieFire(self, 18, 44, 40, true);
    }

    internal static void EdieRunFire5(Ent self)
    {
        SetAnimofs(self, AnimEdieRunfire, 5, EdieRunFire6);
        AiEdieRunFiring(self, self.Multiplier * 4, 5);
        EdieFire(self, 16, 53, 34, true);
    }

    internal static void EdieRunFire4(Ent self)
    {
        SetAnimofs(self, AnimEdieRunfire, 4, EdieRunFire5);
        AiEdieRunFiring(self, self.Multiplier * 2, 4);
        EdieFire(self, 19, 43, 35, true);
    }

    internal static void EdieRunFire3(Ent self)
    {
        SetAnimofs(self, AnimEdieRunfire, 3, EdieRunFire4);
        AiEdieRunFiring(self, self.Multiplier * 1, 3);
        EdieFire(self, 17, 53, 31, true);
    }

    internal static void EdieRunFire2(Ent self)
    {
        SetAnimofs(self, AnimEdieRunfire, 2, EdieRunFire3);
        AiEdieRunFiring(self, self.Multiplier * 16, 2);
        EdieFire(self, 18, 43, 33, true);
        PlaySound(self, ChVoice, "edie/step.wav", 1, AttnIdle);
    }

    internal static void EdieRunFire1(Ent self)
    {
        SetAnimofs(self, AnimEdieRunfire, 1, EdieRunFire2);
        AiEdieRunFiring(self, self.Multiplier * 20, 1);
        EdieFire(self, 20, 50, 32, true);
    }

    internal static void AiEdieRun(Ent self, float dist, float frm)
    {
        self.State = 0;
        TraceLine(self.Origin, self.Enemy.Origin, 0, self);
        if (trace_ent == self.Enemy && EdieCheckLoS(self) > 0.6f && Random() < 0.15f && Time > self.Endtime)
        {
            switch (frm)
            {
                case 1:
                    SetThink(self, EdieRunFire2);
                    break;
                case 2:
                    SetThink(self, EdieRunFire3);
                    break;
                case 3:
                    SetThink(self, EdieRunFire4);
                    break;
                case 4:
                    SetThink(self, EdieRunFire5);
                    break;
                case 5:
                    SetThink(self, EdieRunFire6);
                    break;
                case 6:
                    SetThink(self, EdieRunFire7);
                    break;
                case 7:
                    SetThink(self, EdieRunFire8);
                    break;
                case 8:
                    SetThink(self, EdieRunFire9);
                    break;
                case 9:
                    SetThink(self, EdieRunFire10);
                    break;
                case 10:
                    SetThink(self, EdieRunFire11);
                    break;
                case 11:
                    SetThink(self, EdieRunFire12);
                    break;
                case 12:
                    SetThink(self, EdieRunFire13);
                    break;
                case 13:
                    SetThink(self, EdieRunFire14);
                    break;
                case 14:
                    SetThink(self, EdieRunFire15);
                    break;
                case 15:
                    SetThink(self, EdieRunFire16);
                    break;
                case 16:
                    SetThink(self, EdieRunFire1);
                    break;
            }
            self.Endtime = 0;
        }
        AiRun(self, dist);
    }

    internal static void EdieRun16(Ent self) { SetAnimofs(self, AnimEdieRun, 16, EdieRun1); AiEdieRun(self, self.Multiplier * 4, 16); }
    internal static void EdieRun15(Ent self) { SetAnimofs(self, AnimEdieRun, 15, EdieRun16); AiEdieRun(self, self.Multiplier * 4, 15); }
    internal static void EdieRun14(Ent self) { SetAnimofs(self, AnimEdieRun, 14, EdieRun15); AiEdieRun(self, self.Multiplier * 8, 14); }
    internal static void EdieRun13(Ent self) { SetAnimofs(self, AnimEdieRun, 13, EdieRun14); AiEdieRun(self, self.Multiplier * 4, 13); }
    internal static void EdieRun12(Ent self) { SetAnimofs(self, AnimEdieRun, 12, EdieRun13); AiEdieRun(self, self.Multiplier * 2, 12); }
    internal static void EdieRun11(Ent self) { SetAnimofs(self, AnimEdieRun, 11, EdieRun12); AiEdieRun(self, self.Multiplier * 1, 11); }

    internal static void EdieRun10(Ent self)
    {
        SetAnimofs(self, AnimEdieRun, 10, EdieRun11);
        AiEdieRun(self, self.Multiplier * 16, 10);
        MonsterFootstep(self, false);
    }

    internal static void EdieRun9(Ent self) { SetAnimofs(self, AnimEdieRun, 9, EdieRun10); AiEdieRun(self, self.Multiplier * 20, 9); }
    internal static void EdieRun8(Ent self) { SetAnimofs(self, AnimEdieRun, 8, EdieRun9); AiEdieRun(self, self.Multiplier * 4, 8); }
    internal static void EdieRun7(Ent self) { SetAnimofs(self, AnimEdieRun, 7, EdieRun8); AiEdieRun(self, self.Multiplier * 4, 7); }
    internal static void EdieRun6(Ent self) { SetAnimofs(self, AnimEdieRun, 6, EdieRun7); AiEdieRun(self, self.Multiplier * 8, 6); }
    internal static void EdieRun5(Ent self) { SetAnimofs(self, AnimEdieRun, 5, EdieRun6); AiEdieRun(self, self.Multiplier * 4, 5); }
    internal static void EdieRun4(Ent self) { SetAnimofs(self, AnimEdieRun, 4, EdieRun5); AiEdieRun(self, self.Multiplier * 2, 4); }
    internal static void EdieRun3(Ent self) { SetAnimofs(self, AnimEdieRun, 3, EdieRun4); AiEdieRun(self, self.Multiplier * 1, 3); }

    internal static void EdieRun2(Ent self)
    {
        SetAnimofs(self, AnimEdieRun, 2, EdieRun3);
        AiEdieRun(self, self.Multiplier * 16, 2);
        MonsterFootstep(self, false);
    }

    internal static void EdieRun1(Ent self) { SetAnimofs(self, AnimEdieRun, 1, EdieRun2); AiEdieRun(self, self.Multiplier * 20, 1); }
    internal static void EdieFiresitStart8(Ent self) { SetAnimofs(self, AnimEdieFiresitstart, 8, EdieFiresit1); AiFace(self); }
    internal static void EdieFiresitStart7(Ent self) { SetAnimofs(self, AnimEdieFiresitstart, 7, EdieFiresitStart8); AiFace(self); }
    internal static void EdieFiresitStart6(Ent self) { SetAnimofs(self, AnimEdieFiresitstart, 6, EdieFiresitStart7); AiFace(self); }

    internal static void EdieFiresitStart5(Ent self)
    {
        SetAnimofs(self, AnimEdieFiresitstart, 5, EdieFiresitStart6);
        AiFace(self);
        MonsterFootstep(self, false);
    }

    internal static void EdieFiresitStart4(Ent self) { SetAnimofs(self, AnimEdieFiresitstart, 4, EdieFiresitStart5); AiFace(self); }
    internal static void EdieFiresitStart3(Ent self) { SetAnimofs(self, AnimEdieFiresitstart, 3, EdieFiresitStart4); AiFace(self); }
    internal static void EdieFiresitStart2(Ent self) { SetAnimofs(self, AnimEdieFiresitstart, 2, EdieFiresitStart3); AiFace(self); }

    internal static void EdieFiresitStart1(Ent self)
    {
        SetAnimofs(self, AnimEdieFiresitstart, 1, EdieFiresitStart2);
        AiFace(self);
        PlaySound(self, ChVoice, "edie/stfire.wav", 1, AttnIdle);
    }

    internal static void CheckEdieFire(Ent self)
    {
        if (Visible(self, self.Enemy))
            self.Count = 0;
        else
        {
            self.Count = self.Count + 1;
            if (self.Count > 6)
                SetThink(self, EdieFiresitEnd1);
        }
    }

    internal static void EdieFiresit16(Ent self)
    {
        SetAnimofs(self, AnimEdieFiresit, 16, EdieFiresitEnd1);
        CheckEdieFire(self);
        AiFace(self);
        EdieFire(self, 18, 27, 27, false);
    }

    internal static void EdieFiresit15(Ent self)
    {
        SetAnimofs(self, AnimEdieFiresit, 15, EdieFiresit16);
        CheckEdieFire(self);
        AiFace(self);
        EdieFire(self, 18, 27, 27, false);
    }

    internal static void EdieFiresit14(Ent self)
    {
        SetAnimofs(self, AnimEdieFiresit, 14, EdieFiresit15);
        CheckEdieFire(self);
        AiFace(self);
        EdieFire(self, 18, 32, 25, false);
    }

    internal static void EdieFiresit13(Ent self)
    {
        SetAnimofs(self, AnimEdieFiresit, 13, EdieFiresit14);
        CheckEdieFire(self);
        AiFace(self);
        EdieFire(self, 18, 32, 25, false);
    }

    internal static void EdieFiresit12(Ent self)
    {
        SetAnimofs(self, AnimEdieFiresit, 12, EdieFiresit13);
        CheckEdieFire(self);
        AiFace(self);
        EdieFire(self, 17, 38, 27, false);
    }

    internal static void EdieFiresit11(Ent self)
    {
        SetAnimofs(self, AnimEdieFiresit, 11, EdieFiresit12);
        CheckEdieFire(self);
        AiFace(self);
        EdieFire(self, 17, 38, 27, false);
    }

    internal static void EdieFiresit10(Ent self)
    {
        SetAnimofs(self, AnimEdieFiresit, 10, EdieFiresit11);
        CheckEdieFire(self);
        AiFace(self);
        EdieFire(self, 17, 42, 26, false);
    }

    internal static void EdieFiresit9(Ent self)
    {
        SetAnimofs(self, AnimEdieFiresit, 9, EdieFiresit10);
        CheckEdieFire(self);
        AiFace(self);
        EdieFire(self, 17, 42, 26, false);
    }

    internal static void EdieFiresit8(Ent self)
    {
        SetAnimofs(self, AnimEdieFiresit, 8, EdieFiresit9);
        CheckEdieFire(self);
        AiFace(self);
        EdieFire(self, 14, 49, 23, false);
    }

    internal static void EdieFiresit7(Ent self)
    {
        SetAnimofs(self, AnimEdieFiresit, 7, EdieFiresit8);
        CheckEdieFire(self);
        AiFace(self);
        EdieFire(self, 14, 49, 23, false);
    }

    internal static void EdieFiresit6(Ent self)
    {
        SetAnimofs(self, AnimEdieFiresit, 6, EdieFiresit7);
        CheckEdieFire(self);
        AiFace(self);
        EdieFire(self, 12, 47, 23, false);
    }

    internal static void EdieFiresit5(Ent self)
    {
        SetAnimofs(self, AnimEdieFiresit, 5, EdieFiresit6);
        CheckEdieFire(self);
        AiFace(self);
        EdieFire(self, 12, 47, 23, false);
    }

    internal static void EdieFiresit4(Ent self)
    {
        SetAnimofs(self, AnimEdieFiresit, 4, EdieFiresit5);
        CheckEdieFire(self);
        AiFace(self);
        EdieFire(self, 10, 50, 22, false);
    }

    internal static void EdieFiresit3(Ent self)
    {
        SetAnimofs(self, AnimEdieFiresit, 3, EdieFiresit4);
        CheckEdieFire(self);
        AiFace(self);
        EdieFire(self, 10, 50, 22, false);
    }

    internal static void EdieFiresit2(Ent self)
    {
        SetAnimofs(self, AnimEdieFiresit, 2, EdieFiresit3);
        CheckEdieFire(self);
        AiFace(self);
        EdieFire(self, 10, 50, 20, false);
    }

    internal static void EdieFiresit1(Ent self)
    {
        SetAnimofs(self, AnimEdieFiresit, 1, EdieFiresit2);
        CheckEdieFire(self);
        AiFace(self);
        EdieFire(self, 10, 50, 20, false);
    }

    internal static void EdieFiresitEnd4(Ent self) { SetAnimofs(self, AnimEdieFiresitend, 4, EdieRun1); }
    internal static void EdieFiresitEnd3(Ent self) { SetAnimofs(self, AnimEdieFiresitend, 3, EdieFiresitEnd4); }
    internal static void EdieFiresitEnd2(Ent self) { SetAnimofs(self, AnimEdieFiresitend, 2, EdieFiresitEnd3); }
    internal static void EdieFiresitEnd1(Ent self) { SetAnimofs(self, AnimEdieFiresitend, 1, EdieFiresitEnd2); }

    internal static void EdieMeleeHit(Ent self, float dist, float kickback, float dmg)
    {
        Ent e = FindRadius(self.Origin, dist);
        while (e)
        {
            if (e != self && e.Health > 0)
            {
                MakeVectors(self.Angles);
                Vector3 distFront = (self.Origin + (v_forward * 100) - (self.Origin + Normalize(e.Origin - self.Origin) * 100));
                if (VLen(distFront) < 100 && Visible(self, e))
                {
                    if (e == self.Enemy)
                        TDamage(e, self, self, dmg, DeathType.Edie);
                    else
                        TDamage(e, self, self, dmg * 0.25f, DeathType.Edie);
                    if (!self.EdieSlapped)
                    {
                        PlaySound(self, ChWeaponSingle, "edie/mangle.wav", 1, AttnNorm);
                        self.EdieSlapped = true;
                    }
                    if (e.Size.X <= 32 && (IsMonster(e) || IsPlayer(e)))
                    {
                        UnsetOnGround(e);
                        e.Velocity = e.Velocity + V(0, 0, 24) * dmg;
                        e.Velocity = e.Velocity * 0.5f + (Normalize(e.Origin - self.Origin) * kickback);
                        if (e.Velocity.Z > 400)
                            e.Velocity = e.Velocity with { Z = 400 };
                    }
                }
            }
            e = e.Chain;
        }
        self.EdieSlapped = false;
    }

    internal static void EdieFswing11(Ent self)
    {
        SetAnimofs(self, AnimEdieFswing, 11, EdieBswing1);
        TraceLine(self.Origin, self.Enemy.Origin, 0, self);
        if (VLen(self.Origin - self.Enemy.Origin) > 150 || trace_ent != self.Enemy || !Visible(self, self.Enemy))
            SetThink(self, EdieFswingEnd1);
        AiFace(self);
        AiForward(self, 2);
    }

    internal static void EdieFswing10(Ent self) { SetAnimofs(self, AnimEdieFswing, 10, EdieFswing11); AiFace(self); AiForward(self, 2); }
    internal static void EdieFswing9(Ent self) { SetAnimofs(self, AnimEdieFswing, 9, EdieFswing10); AiFace(self); AiForward(self, 2); }

    internal static void EdieFswing8(Ent self)
    {
        SetAnimofs(self, AnimEdieFswing, 8, EdieFswing9);
        self.Nextthink = Time + 0.05f;
        AiFace(self);
        AiForward(self, 2);
        EdieMeleeHit(self, 100, 30, 20);
    }

    internal static void EdieFswing7(Ent self)
    {
        SetAnimofs(self, AnimEdieFswing, 7, EdieFswing8);
        self.Nextthink = Time + 0.06f;
        AiFace(self);
        AiForward(self, 1);
    }

    internal static void EdieFswing6(Ent self)
    {
        SetAnimofs(self, AnimEdieFswing, 6, EdieFswing7);
        self.Nextthink = Time + 0.07f;
        AiFace(self);
        AiForward(self, 1);
    }

    internal static void EdieFswing5(Ent self)
    {
        SetAnimofs(self, AnimEdieFswing, 5, EdieFswing6);
        self.Nextthink = Time + 0.07f;
        AiFace(self);
        AiForward(self, 2);
    }

    internal static void EdieFswing4(Ent self)
    {
        SetAnimofs(self, AnimEdieFswing, 4, EdieFswing5);
        self.Nextthink = Time + 0.08f;
        AiFace(self);
        AiForward(self, 4);
        MonsterFootstep(self, false);
    }

    internal static void EdieFswing3(Ent self)
    {
        SetAnimofs(self, AnimEdieFswing, 3, EdieFswing4);
        self.Nextthink = Time + 0.09f;
        AiFace(self);
        AiForward(self, 10);
    }

    internal static void EdieFswing2(Ent self)
    {
        SetAnimofs(self, AnimEdieFswing, 2, EdieFswing3);
        self.Nextthink = Time + 0.1f;
        AiFace(self);
        AiForward(self, 16);
        MonsterFootstep(self, false);
    }

    internal static void EdieFswing1(Ent self)
    {
        SetAnimofs(self, AnimEdieFswing, 1, EdieFswing2);
        self.Nextthink = Time + 0.1f;
        AiFace(self);
        AiForward(self, 8);
        PlaySound(self, ChVoice, "edie/sawstart.wav", 1, AttnIdle);
    }

    internal static void EdieFswingEnd10(Ent self)
    {
        SetAnimofs(self, AnimEdieFswingend, 10, EdieRun1);
        AiFace(self);
        AiForward(self, 16);
        MonsterFootstep(self, false);
    }

    internal static void EdieFswingEnd9(Ent self) { SetAnimofs(self, AnimEdieFswingend, 9, EdieFswingEnd10); AiFace(self); AiForward(self, 16); }
    internal static void EdieFswingEnd8(Ent self) { SetAnimofs(self, AnimEdieFswingend, 8, EdieFswingEnd9); AiFace(self); AiForward(self, 12); }
    internal static void EdieFswingEnd7(Ent self) { SetAnimofs(self, AnimEdieFswingend, 7, EdieFswingEnd8); AiFace(self); AiForward(self, 16); }
    internal static void EdieFswingEnd6(Ent self) { SetAnimofs(self, AnimEdieFswingend, 6, EdieFswingEnd7); AiFace(self); AiForward(self, 12); }
    internal static void EdieFswingEnd5(Ent self) { SetAnimofs(self, AnimEdieFswingend, 5, EdieFswingEnd6); AiFace(self); AiForward(self, 8); }
    internal static void EdieFswingEnd4(Ent self) { SetAnimofs(self, AnimEdieFswingend, 4, EdieFswingEnd5); AiFace(self); AiForward(self, 4); }
    internal static void EdieFswingEnd3(Ent self) { SetAnimofs(self, AnimEdieFswingend, 3, EdieFswingEnd4); AiFace(self); AiForward(self, 3); }
    internal static void EdieFswingEnd2(Ent self) { SetAnimofs(self, AnimEdieFswingend, 2, EdieFswingEnd3); AiFace(self); AiForward(self, 2); }
    internal static void EdieFswingEnd1(Ent self) { SetAnimofs(self, AnimEdieFswingend, 1, EdieFswingEnd2); AiFace(self); AiForward(self, 2); }
    internal static void EdieBswing14(Ent self) { SetAnimofs(self, AnimEdieBswing, 14, EdieRun1); AiFace(self); AiForward(self, 10); }
    internal static void EdieBswing13(Ent self) { SetAnimofs(self, AnimEdieBswing, 13, EdieBswing14); AiFace(self); AiForward(self, 10); }
    internal static void EdieBswing12(Ent self) { SetAnimofs(self, AnimEdieBswing, 12, EdieBswing13); AiFace(self); AiForward(self, 12); }
    internal static void EdieBswing11(Ent self) { SetAnimofs(self, AnimEdieBswing, 11, EdieBswing12); AiFace(self); AiForward(self, 8); }
    internal static void EdieBswing10(Ent self) { SetAnimofs(self, AnimEdieBswing, 10, EdieBswing11); AiFace(self); AiForward(self, 8); }

    internal static void EdieBswing9(Ent self)
    {
        SetAnimofs(self, AnimEdieBswing, 9, EdieBswing10);
        AiFace(self);
        AiForward(self, 8);
        MonsterFootstep(self, false);
    }

    internal static void EdieBswing8(Ent self) { SetAnimofs(self, AnimEdieBswing, 8, EdieBswing9); AiFace(self); AiForward(self, 8); }
    internal static void EdieBswing7(Ent self) { SetAnimofs(self, AnimEdieBswing, 7, EdieBswing8); AiFace(self); AiForward(self, 4); }
    internal static void EdieBswing6(Ent self) { SetAnimofs(self, AnimEdieBswing, 6, EdieBswing7); AiFace(self); AiForward(self, 4); }

    internal static void EdieBswing5(Ent self)
    {
        SetAnimofs(self, AnimEdieBswing, 5, EdieBswing6);
        AiFace(self);
        AiForward(self, 6);
        EdieMeleeHit(self, 100, 12, 20);
    }

    internal static void EdieBswing4(Ent self)
    {
        SetAnimofs(self, AnimEdieBswing, 4, EdieBswing5);
        AiFace(self);
        AiForward(self, 2);
        MonsterFootstep(self, false);
    }

    internal static void EdieBswing3(Ent self) { SetAnimofs(self, AnimEdieBswing, 3, EdieBswing4); AiFace(self); AiForward(self, 4); }
    internal static void EdieBswing2(Ent self) { SetAnimofs(self, AnimEdieBswing, 2, EdieBswing3); AiFace(self); AiForward(self, 12); }

    internal static void EdieBswing1(Ent self)
    {
        SetAnimofs(self, AnimEdieBswing, 1, EdieBswing2);
        AiFace(self);
        AiForward(self, 20);
        PlaySound(self, ChVoice, "edie/sawstart.wav", 1, AttnIdle);
    }

    internal static void EdiePain12(Ent self) { SetAnimofs(self, AnimEdiePain, 12, EdieRun1); }
    internal static void EdiePain11(Ent self) { SetAnimofs(self, AnimEdiePain, 11, EdiePain12); }
    internal static void EdiePain10(Ent self) { SetAnimofs(self, AnimEdiePain, 10, EdiePain11); }
    internal static void EdiePain9(Ent self) { SetAnimofs(self, AnimEdiePain, 9, EdiePain10); }
    internal static void EdiePain8(Ent self) { SetAnimofs(self, AnimEdiePain, 8, EdiePain9); }
    internal static void EdiePain7(Ent self) { SetAnimofs(self, AnimEdiePain, 7, EdiePain8); }
    internal static void EdiePain6(Ent self) { SetAnimofs(self, AnimEdiePain, 6, EdiePain7); }
    internal static void EdiePain5(Ent self) { SetAnimofs(self, AnimEdiePain, 5, EdiePain6); }
    internal static void EdiePain4(Ent self) { SetAnimofs(self, AnimEdiePain, 4, EdiePain5); AiPain(self, 4); }
    internal static void EdiePain3(Ent self) { SetAnimofs(self, AnimEdiePain, 3, EdiePain4); AiPain(self, 9); }
    internal static void EdiePain2(Ent self) { SetAnimofs(self, AnimEdiePain, 2, EdiePain3); AiPain(self, 10); }
    internal static void EdiePain1(Ent self) { SetAnimofs(self, AnimEdiePain, 1, EdiePain2); }
    internal static void EdiePainb5(Ent self) { SetAnimofs(self, AnimEdiePainb, 5, EdieRun1); }
    internal static void EdiePainb4(Ent self) { SetAnimofs(self, AnimEdiePainb, 4, EdiePainb5); }
    internal static void EdiePainb3(Ent self) { SetAnimofs(self, AnimEdiePainb, 3, EdiePainb4); }
    internal static void EdiePainb2(Ent self) { SetAnimofs(self, AnimEdiePainb, 2, EdiePainb3); }
    internal static void EdiePainb1(Ent self) { SetAnimofs(self, AnimEdiePainb, 1, EdiePainb2); }

    internal static void EdiePain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (damage > 55)
        {
            if (Random() < 0.4f)
            {
                PlaySound(self, ChVoice, "edie/pain.wav", 1, AttnNorm);
                self.PainFinished = Time + 3 + Random() * 2;
                EdiePain1(self);
            }
            else
            {
                PlaySound(self, ChVoice, "edie/painshrt.wav", 1, AttnNorm);
                self.PainFinished = Time + 1 + Random() * 2;
                EdiePainb1(self);
            }
        }
        else
        {
            if (Random() < 0.1f)
            {
                PlaySound(self, ChVoice, "edie/pain.wav", 1, AttnNorm);
                self.PainFinished = Time + 3 + Random() * 2;
                EdiePain1(self);
            }
            else
            {
                PlaySound(self, ChVoice, "edie/painshrt.wav", 1, AttnNorm);
                self.PainFinished = Time + 1 + Random() * 2;
                EdiePainb1(self);
            }
        }
    }

    internal static void EdieDeath34(Ent self) { SetAnimofs(self, AnimEdieDeath, 35, EdieDeath34); CorpseThink(self); }
    internal static void EdieDeath33(Ent self) { SetAnimofs(self, AnimEdieDeath, 34, EdieDeath34); }
    internal static void EdieDeath32(Ent self) { SetAnimofs(self, AnimEdieDeath, 33, EdieDeath33); }
    internal static void EdieDeath31(Ent self) { SetAnimofs(self, AnimEdieDeath, 32, EdieDeath32); }
    internal static void EdieDeath30(Ent self) { SetAnimofs(self, AnimEdieDeath, 31, EdieDeath31); }
    internal static void EdieDeath29(Ent self) { SetAnimofs(self, AnimEdieDeath, 30, EdieDeath30); }
    internal static void EdieDeath28(Ent self) { SetAnimofs(self, AnimEdieDeath, 29, EdieDeath29); }
    internal static void EdieDeath27(Ent self) { SetAnimofs(self, AnimEdieDeath, 28, EdieDeath28); }
    internal static void EdieDeath26(Ent self) { SetAnimofs(self, AnimEdieDeath, 27, EdieDeath27); }
    internal static void EdieDeath25(Ent self) { SetAnimofs(self, AnimEdieDeath, 26, EdieDeath26); }
    internal static void EdieDeath24(Ent self) { SetAnimofs(self, AnimEdieDeath, 25, EdieDeath25); }
    internal static void EdieDeath23(Ent self) { SetAnimofs(self, AnimEdieDeath, 24, EdieDeath24); }
    internal static void EdieDeath22(Ent self) { SetAnimofs(self, AnimEdieDeath, 23, EdieDeath23); }
    internal static void EdieDeath21(Ent self) { SetAnimofs(self, AnimEdieDeath, 22, EdieDeath22); }
    internal static void EdieDeath20(Ent self) { SetAnimofs(self, AnimEdieDeath, 21, EdieDeath21); }
    internal static void EdieDeath19(Ent self) { SetAnimofs(self, AnimEdieDeath, 20, EdieDeath20); }
    internal static void EdieDeath18(Ent self) { SetAnimofs(self, AnimEdieDeath, 19, EdieDeath19); }
    internal static void EdieDeath17(Ent self) { SetAnimofs(self, AnimEdieDeath, 18, EdieDeath18); }
    internal static void EdieDeath16(Ent self) { SetAnimofs(self, AnimEdieDeath, 17, EdieDeath17); }
    internal static void EdieDeath15(Ent self) { SetAnimofs(self, AnimEdieDeath, 16, EdieDeath16); }
    internal static void EdieDeath14(Ent self) { SetAnimofs(self, AnimEdieDeath, 15, EdieDeath15); }
    internal static void EdieDeath13(Ent self) { SetAnimofs(self, AnimEdieDeath, 14, EdieDeath14); }
    internal static void EdieDeath12(Ent self) { SetAnimofs(self, AnimEdieDeath, 13, EdieDeath13); }
    internal static void EdieDeath11(Ent self) { SetAnimofs(self, AnimEdieDeath, 12, EdieDeath12); }
    internal static void EdieDeath10(Ent self) { SetAnimofs(self, AnimEdieDeath, 11, EdieDeath11); }
    internal static void EdieDeath9(Ent self) { SetAnimofs(self, AnimEdieDeath, 9, EdieDeath10); }
    internal static void EdieDeath8(Ent self) { SetAnimofs(self, AnimEdieDeath, 8, EdieDeath9); }
    internal static void EdieDeath7(Ent self) { SetAnimofs(self, AnimEdieDeath, 7, EdieDeath8); }
    internal static void EdieDeath6(Ent self) { SetAnimofs(self, AnimEdieDeath, 6, EdieDeath7); }
    internal static void EdieDeath5(Ent self) { SetAnimofs(self, AnimEdieDeath, 5, EdieDeath6); }
    internal static void EdieDeath4(Ent self) { SetAnimofs(self, AnimEdieDeath, 4, EdieDeath5); }
    internal static void EdieDeath3(Ent self) { SetAnimofs(self, AnimEdieDeath, 3, EdieDeath4); }
    internal static void EdieDeath2(Ent self) { SetAnimofs(self, AnimEdieDeath, 2, EdieDeath3); self.Nextthink = Time + 0.2f; }

    internal static void EdieDeath1(Ent self)
    {
        SetAnimofs(self, AnimEdieDeath, 1, EdieDeath2);
        self.Nextthink = Time + 0.2f;
        self.Solid = SolidTrigger;
        SetOrigin(self, self.Origin);
        PlaySound(self, ChVoice, "edie/death.wav", 1, 1);
    }

    internal static void EdieDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/h_ogre.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib2.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib3.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        PlaySound(self, ChVoice, "edie/death.wav", 1, AttnNorm);
        EdieDeath1(self);
    }

    internal static void EdieRanged(Ent self)
    {
        if (self.State == 1)
            return;
        EdieFiresitStart1(self);
    }

    internal static float EdieCheckLoS(Ent self)
    {
        MakeVectors(self.Angles);
        Vector3 vec = self.Enemy.Origin - self.Origin;
        vec.Z = 0;
        float fly = VLen(vec) / 800;
        Vector3 move = self.Enemy.Velocity;
        vec = vec + move * fly;
        vec = Normalize(vec);
        float dot = Dot(vec, v_forward);
        return dot;
    }

    internal static bool EdieCheckAttack(Ent self)
    {
        Ent targ = self.Enemy;
        float chance = 0;
        Vector3 spot1 = self.Origin + self.ViewOfs;
        Vector3 spot2 = targ.Origin + targ.ViewOfs;
        TraceLine(spot1, spot2, 0, self);
        bool drivingCheck = true;
        if (trace_ent != targ && drivingCheck)
            return false;
        if (trace_inopen && trace_inwater)
            return false;
        if (self.EnemyRange == RangeMelee)
        {
            if (self.ThMelee is not null)
            {
                self.StartMelee();
                return true;
            }
        }
        if (self.ThMissile is null)
            return false;
        if (Time < self.AttackFinished)
            return false;
        if (self.EnemyRange == RangeFar)
            return false;
        if (self.EnemyRange == RangeMelee)
        {
            if (EdieCheckLoS(self) <= 0.6f)
                return false;
            chance = 0.3f;
            self.AttackFinished = 0;
        }
        else if (self.EnemyRange == RangeNear)
        {
            if (EdieCheckLoS(self) <= 0.2f)
                return false;
            chance = 0.2f;
        }
        else if (self.EnemyRange == RangeMid)
            chance = 0.1f;
        else
            chance = 0;
        if (Random() < chance)
        {
            self.StartMissile();
            self.AttackFinished = 2 * Random();
            return true;
        }
        return false;
    }

    internal static void SpawnMonsterEdie(Ent self) { MonsterStart(self, true, Monsters.Edie); }
    internal static void SpawnMonsterBanshee(Ent self) { MonsterStart(self, true, Monsters.Edie); }
    internal static void SpawnMonsterFreddie(Ent self) { MonsterStart(self, true, Monsters.Edie); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        actor.ThStand = EdieStand1;
        actor.ThWalk = EdieWalk1;
        actor.ThRun = EdieRun1;
        actor.ThDie = EdieDie;
        actor.ThMelee = EdieFswing1;
        actor.ThMissile = EdieFiresitStart1;
        actor.ThPain = EdiePain;
        actor.Checkattack = EdieCheckAttack;
        actor.YawSpeed = 16;
        actor.Health = 500;
        actor.Gibhealth = -80;
        actor.Multiplier = 1.2f;
        actor.Stepc1 = "edie/step.wav";
        actor.Stepc2 = "edie/step2.wav";
        actor.Stepc3 = "edie/step.wav";
        actor.Stepc4 = "edie/step2.wav";
        actor.Stepc5 = "edie/step3.wav";
        actor.Steptype = FsTypecustom;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        PlaySound(actor, ChVoice, "edie/sight.wav", 1, AttnNorm);
        return true;
    }
}
