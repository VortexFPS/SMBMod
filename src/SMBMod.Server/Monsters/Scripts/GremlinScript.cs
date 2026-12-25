#nullable disable warnings
// Converted from common/monsters/monster/gremlin.qc of the SMB modpack.
using System.Numerics;
using SMBMod.Server.Items;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.MonsterRuntime;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters.Scripts;

internal static partial class GremlinScript
{
    internal const int AnimGremlinStand = 0;
    internal const int AnimGremlinWalk = 17;
    internal const int AnimGremlinRun = 29;
    internal const int AnimGremlinJump = 44;
    internal const int AnimGremlinAttk = 60;
    internal const int AnimGremlinMaul = 71;
    internal const int AnimGremlinSpawn = 84;
    internal const int AnimGremlinLook = 90;
    internal const int AnimGremlinPain = 100;
    internal const int AnimGremlinDeath = 104;
    internal const int AnimGremlinFlip = 116;
    internal const int AnimGremlinLunge = 124;
    internal const int AnimGremlinGfire = 135;
    internal const int AnimGremlinGlook = 141;
    internal const int AnimGremlinGpain = 161;
    internal const int AnimGremlinGrun = 164;
    [MapState] internal static float NumGremlins = 0f;
    [MapState] internal static float NumSpawnGremlins = 0f;

    internal static bool GremlinAttemptWeaponSteal(Ent self)
    {
        if (self.Stoleweapon != 0)
            return false;
        if (!IsPlayer(self.Enemy))
            return false;
        if (self.Enemy.Tank)
            return false;
        float amount = 0f;
        if (VLen(self.Enemy.Origin - self.Origin) > 100)
            return false;
        if (Random() < 0.5f)
            return false;
        Ent victim = self.Enemy;
        EntitySlot weaponentity = WeaponEntity;
        QuakeWeaponId best = victim[weaponentity].MWeapon;
        if ((WeaponFlags(best) & WeaponBit.Nosteal) != 0 || (WeaponFlags(best) & WeaponBit.Melee) != 0)
            return false;
        QuakeWeaponId wep = best;
        InventoryRemove(wep, victim, ItemOwned);
        self[weaponentity].MWeapon = best;
        if (best != QuakeWeaponId.None)
            NotifyWeaponStolen(victim, WeaponName(best));
        switch (WeaponAmmo(best))
        {
            case QuakeAmmo.Shells:
                amount = Min(victim.AmmoShells, 20);
                victim.AmmoShells -= amount;
                self.AmmoShells += amount;
                break;
            case QuakeAmmo.Nails:
                amount = Min(victim.AmmoNails, 40);
                victim.AmmoNails -= amount;
                self.AmmoNails += amount;
                break;
            case QuakeAmmo.Rockets:
                amount = Min(victim.AmmoRockets, 5);
                victim.AmmoRockets -= amount;
                self.AmmoRockets += amount;
                break;
            case QuakeAmmo.Cells:
                amount = Min(victim.AmmoCells, 40);
                victim.AmmoCells -= amount;
                self.AmmoCells += amount;
                break;
            case QuakeAmmo.LavaNails:
                amount = Min(victim.AmmoLavaNails, 40);
                victim.AmmoLavaNails -= amount;
                self.AmmoLavaNails += amount;
                break;
            case QuakeAmmo.MultiRockets:
                amount = Min(victim.AmmoMultiRockets, 40);
                victim.AmmoMultiRockets -= amount;
                self.AmmoMultiRockets += amount;
                break;
            case QuakeAmmo.Plasma:
                amount = Min(victim.AmmoPlasma, 40);
                victim.AmmoPlasma -= amount;
                self.AmmoPlasma += amount;
                break;
            case QuakeAmmo.Drills:
                amount = Min(victim.AmmoDrills, 40);
                victim.AmmoDrills -= amount;
                self.AmmoDrills += amount;
                break;
        }
        victim.WeaponAttackFinished = Time + 0.5f;
        SwitchWeapon(victim, BestWeapon(victim, weaponentity), weaponentity);
        self.Stoleweapon = 1;
        self.AttackFinished = Time;
        if (Random() > 0.65f)
            self.Lastvictim = victim;
        else
            self.Lastvictim = self;
        victim = GremlinFindVictim(self);
        if (victim)
        {
            self.Enemy = victim;
            FoundTarget(self);
            self.AttackFinished = Time;
            self.SearchTime = Time + 1f;
        }
        return true;
    }

    internal static bool GremlinFindTarget(Ent self)
    {
        if ((self.Stoleweapon == 0) && Time > self.Wait)
        {
            self.Wait = Time + 1f;
            float dist = 2000;
            Ent gorge = World;
            foreach (Ent it in EntitiesWithFlags(static e => (int)e.Flags, FlMonster))
            {
                if (it.Health < 1)
                {
                    float res = Abs(it.Origin.Z - self.Origin.Z);
                    if (Visible(self, it) && res < 80 && it.Gorging == 0)
                    {
                        if (self.VisibleDistance < dist)
                        {
                            dist = self.VisibleDistance;
                            gorge = it;
                        }
                    }
                }
            }
            if (!gorge)
            {
                foreach (Ent it in Clients())
                {
                    if (!(it.Health < 1))
                        continue;
                    float res = Abs(it.Origin.Z - self.Origin.Z);
                    if (Visible(self, it) && res < 80 && it.Gorging == 0)
                    {
                        if (self.VisibleDistance < dist)
                        {
                            dist = self.VisibleDistance;
                            gorge = it;
                        }
                    }
                }
            }
            if (gorge && (dist < (700 * Random())))
            {
                self.Oldenemy = self.Enemy;
                self.Gorging = 1;
                self.Enemy = gorge;
                self.SearchTime = Time + 4f;
                FoundTarget(self);
                return true;
            }
        }
        else if (self.Stoleweapon != 0)
        {
            Ent head = GremlinFindVictim(self);
            if (head)
            {
                self.Enemy = head;
                FoundTarget(self);
                self.AttackFinished = Time;
                self.SearchTime = Time + 2f;
                return true;
            }
        }
        bool result = FindTarget(self);
        self.SearchTime = Time + 2f;
        return result;
    }

    internal static void GremlinWalk(Ent self, float dist)
    {
        if (GremlinFindTarget(self))
            return;
        TMovetogoal(self, dist);
    }

    internal static void GremlinStand(Ent self)
    {
        if (FindTarget(self))
            return;
        if (self.Pausetime != -1 && Time > self.Pausetime)
        {
            self.ThWalk?.Invoke(self);
            return;
        }
    }

    internal static void GremlinRun(Ent self, float dist)
    {
        if (self.Watertype == ContentLava)
            TDamage(self, World, World, 2000, DeathType.Lava);
        if (self.Stoleweapon != 0)
            self.Frame = self.Frame + AnimGremlinGrun - AnimGremlinRun;
        if (Cvars.GremlinNew)
        {
            EntitySlot weaponentity = WeaponEntity;
            QuakeWeaponId wep = self[weaponentity].MWeapon;
            self[weaponentity].WeaponFrametime = FrameTime;
            Vector3 dir = Normalize(self.Enemy.Origin - self.Origin);
            self.VAngle = VecToAngles(dir);
            if (self.Stoleweapon != 0 && self.Enemy)
            {
                if (wep != QuakeWeaponId.None)
                {
                    MakeVectors(self.VAngle);
                    if (self.Button0 && WeaponHasAmmo(wep, self))
                    {
                        SuperDamageSound(self);
                        GremlinShot1(self);
                    }
                    WeaponThink(wep, self, self.Button0);
                }
            }
            if (Time + self[weaponentity].WeaponFrametime * 0.5f >= self[weaponentity].WeaponNextthink)
            {
                if (self[weaponentity].WeaponThink is not null)
                    self[weaponentity].WeaponThink?.Invoke(self[weaponentity]);
            }
            if (Time > self.WeaponAttackFinished)
                self.Button0 = false;
        }
        if (self.Gorging != 0)
        {
            TraceLine(self.Origin, self.Enemy.Origin, 1, self);
            if (trace_fraction != 1f)
            {
                self.Gorging = 0;
                return;
            }
            if (self.Enemy.Health > 0)
            {
                self.Gorging = 0;
                return;
            }
            if (!Visible(self, self.Enemy))
            {
                self.Gorging = 0;
                return;
            }
            if (VLen(self.Enemy.Origin - self.Origin) < 130)
            {
                AiFace(self);
                if (VLen(self.Enemy.Origin - self.Origin) < 45)
                {
                    self.StartMelee();
                    self.AttackState = AsStraight;
                    return;
                }
                else if (TWalkmove(self, self.Angles.Y, dist) == false)
                {
                    self.Gorging = 0;
                    return;
                }
                return;
            }
            TMovetogoal(self, dist);
        }
        else
        {
            if (Random() > 0.97f)
            {
                if (GremlinFindTarget(self))
                    return;
            }
            if (self.Stoleweapon != 0)
            {
                EntitySlot weaponentity = WeaponEntity;
                if (self.Enemy.Health < 0 && IsPlayer(self.Enemy))
                {
                    WReady(self[weaponentity]);
                    GremlinGlook1(self);
                    return;
                }
                if (!GremlinCheckNoAmmo(self, weaponentity))
                {
                    if (self.TLength == 1)
                    {
                        if (self.Attachment)
                            Delete(self.Attachment);
                        self.Attachment = World;
                        self.Goalentity = self.Enemy;
                        self.TLength = 0;
                    }
                    return;
                }
                Vector3 d = Normalize(self.Origin - self.Enemy.Origin);
                if (self.TLength == 0)
                {
                    if (VLen(self.Enemy.Origin - self.Origin) < 150)
                    {
                        self.Attachment = SpawnEntity();
                        SetSize(self.Attachment, V(-1, -1, -1), V(1, 1, 1));
                        self.TLength = 1;
                    }
                }
                if (self.TLength == 1)
                {
                    if (VLen(self.Enemy.Origin - self.Origin) > 250)
                    {
                        if (self.Attachment)
                            Delete(self.Attachment);
                        self.Goalentity = self.Enemy;
                        self.TLength = 0;
                    }
                    else
                    {
                        if (VLen(self.Enemy.Origin - self.Origin) < 160)
                        {
                            Vector3 ang = VecToAngles(d);
                            bool done = false;
                            float c = 0;
                            Vector3 end = Vector3.Zero;
                            while (done == false)
                            {
                                MakeVectors(ang);
                                end = self.Enemy.Origin + v_forward * 350;
                                TraceLine(self.Enemy.Origin, end, 0, self);
                                if (trace_fraction == 1f)
                                {
                                    TraceLine(self.Origin, end, 0, self);
                                    if (trace_fraction == 1f)
                                        done = true;
                                }
                                ang.Y = AngleMods(ang.Y + 36);
                                c = c + 1;
                                if (c == 10)
                                    done = true;
                            }
                            SetOrigin(self.Attachment, end);
                        }
                        self.Goalentity = self.Attachment;
                        self.IdealYaw = VecToYaw(Normalize(self.Goalentity.Origin - self.Origin));
                        Changeyaw(self);
                        TMovetogoal(self, dist);
                        self.Nextthink = Time + 0.1f;
                        return;
                    }
                }
            }
            AiRun(self, dist);
            self.Nextthink = Time + 0.1f;
        }
    }

    internal static void GremlinStand1(Ent self)
    {
        MonsterAnimate(self, AnimGremlinStand, 17, GremlinStand1, GremlinStand1);
        GremlinStand(self);
        self.Nextthink = Time + 0.2f;
    }

    internal static void GremlinWalk1(Ent self)
    {
        MonsterAnimate(self, AnimGremlinWalk, 12, GremlinWalk1, GremlinWalk1);
        switch (self.Walkframe + 1)
        {
            case 1:
                if (Random() < 0.1f)
                    PlaySound(self, ChVoice, "grem/idle.wav", 1, AttnIdle);
                break;
        }
        GremlinWalk(self, 8);
    }

    internal static void GremlinRun15(Ent self) { SetAnimofs(self, AnimGremlinRun, 15, GremlinRun1); GremlinRun(self, 0); }
    internal static void GremlinRun14(Ent self) { SetAnimofs(self, AnimGremlinRun, 14, GremlinRun15); GremlinRun(self, 8); }
    internal static void GremlinRun13(Ent self) { SetAnimofs(self, AnimGremlinRun, 13, GremlinRun14); GremlinRun(self, 12); }
    internal static void GremlinRun12(Ent self) { SetAnimofs(self, AnimGremlinRun, 12, GremlinRun1); GremlinRun(self, 16); }
    internal static void GremlinRun11(Ent self) { SetAnimofs(self, AnimGremlinRun, 11, GremlinRun12); GremlinRun(self, 16); }
    internal static void GremlinRun10(Ent self) { SetAnimofs(self, AnimGremlinRun, 10, GremlinRun11); GremlinRun(self, 12); }
    internal static void GremlinRun9(Ent self) { SetAnimofs(self, AnimGremlinRun, 9, GremlinRun10); GremlinRun(self, 8); }
    internal static void GremlinRun8(Ent self) { SetAnimofs(self, AnimGremlinRun, 8, GremlinRun9); GremlinRun(self, 0); }
    internal static void GremlinRun7(Ent self) { SetAnimofs(self, AnimGremlinRun, 7, GremlinRun8); GremlinRun(self, 8); }
    internal static void GremlinRun6(Ent self) { SetAnimofs(self, AnimGremlinRun, 6, GremlinRun7); GremlinRun(self, 12); }
    internal static void GremlinRun5(Ent self) { SetAnimofs(self, AnimGremlinRun, 5, GremlinRun6); GremlinRun(self, 16); }
    internal static void GremlinRun4(Ent self) { SetAnimofs(self, AnimGremlinRun, 4, GremlinRun5); GremlinRun(self, 16); }
    internal static void GremlinRun3(Ent self) { SetAnimofs(self, AnimGremlinRun, 3, GremlinRun4); GremlinRun(self, 12); }
    internal static void GremlinRun2(Ent self) { SetAnimofs(self, AnimGremlinRun, 2, GremlinRun3); GremlinRun(self, 8); }

    internal static void GremlinRun1(Ent self)
    {
        SetAnimofs(self, AnimGremlinRun, 1, GremlinRun2);
        if (Random() < 0.1f)
            PlaySound(self, ChVoice, "grem/idle.wav", 1, AttnIdle);
        GremlinRun(self, 0);
    }

    internal static void GremlinJump16(Ent self) { SetAnimofs(self, AnimGremlinJump, 16, GremlinRun1); }
    internal static void GremlinJump15(Ent self) { SetAnimofs(self, AnimGremlinJump, 15, GremlinJump16); }
    internal static void GremlinJump14(Ent self) { SetAnimofs(self, AnimGremlinJump, 14, GremlinJump15); }
    internal static void GremlinJump13(Ent self) { SetAnimofs(self, AnimGremlinJump, 13, GremlinJump14); }
    internal static void GremlinJump12(Ent self) { SetAnimofs(self, AnimGremlinJump, 12, GremlinJump13); }

    internal static void GremlinJump11(Ent self)
    {
        SetAnimofs(self, AnimGremlinJump, 11, GremlinJump11);
        if (IsOnGround(self))
        {
            SetThink(self, GremlinJump13);
            SetTouch(self, null);
        }
    }

    internal static void GremlinJump10(Ent self) { SetAnimofs(self, AnimGremlinJump, 10, GremlinJump11); }
    internal static void GremlinJump9(Ent self) { SetAnimofs(self, AnimGremlinJump, 9, GremlinJump10); }
    internal static void GremlinJump8(Ent self) { SetAnimofs(self, AnimGremlinJump, 8, GremlinJump9); }
    internal static void GremlinJump7(Ent self) { SetAnimofs(self, AnimGremlinJump, 7, GremlinJump8); }
    internal static void GremlinJump6(Ent self) { SetAnimofs(self, AnimGremlinJump, 6, GremlinJump7); }

    internal static void GremlinJump5(Ent self)
    {
        SetAnimofs(self, AnimGremlinJump, 5, GremlinJump6);
        AiFace(self);
        if (IsOnGround(self))
        {
            SetTouch(self, GremlinJumpTouch);
            FixedMakeVectors(self.Angles);
            SetOrigin(self, self.Origin + V(0, 0, 1));
            self.Velocity = v_forward * 300 + V(0, 0, 300);
            UnsetOnGround(self);
        }
        else
            GremlinRun1(self);
    }

    internal static void GremlinJump4(Ent self) { SetAnimofs(self, AnimGremlinJump, 4, GremlinJump5); AiFace(self); }
    internal static void GremlinJump3(Ent self) { SetAnimofs(self, AnimGremlinJump, 3, GremlinJump4); AiFace(self); }
    internal static void GremlinJump2(Ent self) { SetAnimofs(self, AnimGremlinJump, 2, GremlinJump3); AiFace(self); }
    internal static void GremlinJump1(Ent self) { SetAnimofs(self, AnimGremlinJump, 1, GremlinJump2); AiFace(self); }
    internal static void GremlinShot6(Ent self) { SetAnimofs(self, AnimGremlinGfire, 6, GremlinRun1); }
    internal static void GremlinShot5(Ent self) { SetAnimofs(self, AnimGremlinGfire, 5, GremlinShot6); }
    internal static void GremlinShot4(Ent self) { SetAnimofs(self, AnimGremlinGfire, 4, GremlinShot5); }
    internal static void GremlinShot3(Ent self) { SetAnimofs(self, AnimGremlinGfire, 3, GremlinShot4); }
    internal static void GremlinShot2(Ent self) { SetAnimofs(self, AnimGremlinGfire, 2, GremlinShot3); }
    internal static void GremlinShot1(Ent self) { SetAnimofs(self, AnimGremlinGfire, 1, GremlinShot2); self.Effects |= EfMuzzleflash; }
    internal static void GremlinNail7(Ent self) { SetAnim(self, AnimGremlinGfire, GremlinRun1); }

    internal static void GremlinNail6(Ent self)
    {
        SetAnim(self, AnimGremlinGfire, GremlinNail7);
        self.Effects |= EfMuzzleflash;
        GremlinFireNailGun(self, 4);
    }

    internal static void GremlinNail5(Ent self)
    {
        SetAnim(self, AnimGremlinGfire, GremlinNail6);
        self.Effects |= EfMuzzleflash;
        GremlinFireNailGun(self, 4);
    }

    internal static void GremlinNail4(Ent self)
    {
        SetAnim(self, AnimGremlinGfire, GremlinNail5);
        self.Effects |= EfMuzzleflash;
        GremlinFireNailGun(self, 4);
    }

    internal static void GremlinNail3(Ent self)
    {
        SetAnim(self, AnimGremlinGfire, GremlinNail4);
        self.Effects |= EfMuzzleflash;
        GremlinFireNailGun(self, 4);
    }

    internal static void GremlinNail2(Ent self)
    {
        SetAnim(self, AnimGremlinGfire, GremlinNail3);
        self.Effects |= EfMuzzleflash;
        GremlinFireNailGun(self, 4);
    }

    internal static void GremlinNail1(Ent self)
    {
        SetAnim(self, AnimGremlinGfire, GremlinNail2);
        self.Effects |= EfMuzzleflash;
        GremlinFireNailGun(self, 4);
    }

    internal static void GremlinLaser7(Ent self) { SetAnim(self, AnimGremlinGfire, GremlinRun1); }

    internal static void GremlinLaser6(Ent self)
    {
        SetAnim(self, AnimGremlinGfire, GremlinLaser7);
        self.Effects |= EfMuzzleflash;
        GremlinFireLaserGun(self, 4);
    }

    internal static void GremlinLaser5(Ent self)
    {
        SetAnim(self, AnimGremlinGfire, GremlinLaser6);
        self.Effects |= EfMuzzleflash;
        GremlinFireLaserGun(self, 4);
    }

    internal static void GremlinLaser4(Ent self)
    {
        SetAnim(self, AnimGremlinGfire, GremlinLaser5);
        self.Effects |= EfMuzzleflash;
        GremlinFireLaserGun(self, 4);
    }

    internal static void GremlinLaser3(Ent self)
    {
        SetAnim(self, AnimGremlinGfire, GremlinLaser4);
        self.Effects |= EfMuzzleflash;
        GremlinFireLaserGun(self, 4);
    }

    internal static void GremlinLaser2(Ent self)
    {
        SetAnim(self, AnimGremlinGfire, GremlinLaser3);
        self.Effects |= EfMuzzleflash;
        GremlinFireLaserGun(self, 4);
    }

    internal static void GremlinLaser1(Ent self)
    {
        SetAnim(self, AnimGremlinGfire, GremlinLaser2);
        self.Effects |= EfMuzzleflash;
        GremlinFireLaserGun(self, 4);
    }

    internal static void GremlinLight5(Ent self) { SetAnim(self, AnimGremlinGfire, GremlinRun1); }
    internal static void GremlinLight4(Ent self) { SetAnim(self, AnimGremlinGfire, GremlinLight5); GremlinFireLightningGun(self); }
    internal static void GremlinLight3(Ent self) { SetAnim(self, AnimGremlinGfire, GremlinLight4); GremlinFireLightningGun(self); }
    internal static void GremlinLight2(Ent self) { SetAnim(self, AnimGremlinGfire, GremlinLight3); GremlinFireLightningGun(self); }
    internal static void GremlinLight1(Ent self) { SetAnim(self, AnimGremlinGfire, GremlinLight2); GremlinFireLightningGun(self); }
    internal static void GremlinRocket6(Ent self) { SetAnimofs(self, AnimGremlinGfire, 6, GremlinRun1); }
    internal static void GremlinRocket5(Ent self) { SetAnimofs(self, AnimGremlinGfire, 5, GremlinRocket6); }
    internal static void GremlinRocket4(Ent self) { SetAnimofs(self, AnimGremlinGfire, 4, GremlinRocket5); }
    internal static void GremlinRocket3(Ent self) { SetAnimofs(self, AnimGremlinGfire, 3, GremlinRocket4); }
    internal static void GremlinRocket2(Ent self) { SetAnimofs(self, AnimGremlinGfire, 2, GremlinRocket3); }
    internal static void GremlinRocket1(Ent self) { SetAnimofs(self, AnimGremlinGfire, 1, GremlinRocket2); self.Effects |= EfMuzzleflash; }
    internal static void GremlinLunge11(Ent self) { SetAnimofs(self, AnimGremlinLunge, 11, GremlinRun1); AiCharge(self, 0); }
    internal static void GremlinLunge10(Ent self) { SetAnimofs(self, AnimGremlinLunge, 10, GremlinLunge11); AiCharge(self, 0); }
    internal static void GremlinLunge9(Ent self) { SetAnimofs(self, AnimGremlinLunge, 9, GremlinLunge10); AiCharge(self, 0); }
    internal static void GremlinLunge8(Ent self) { SetAnimofs(self, AnimGremlinLunge, 8, GremlinLunge9); AiCharge(self, 0); GremlinMelee(self, 0); }
    internal static void GremlinLunge7(Ent self) { SetAnimofs(self, AnimGremlinLunge, 7, GremlinLunge8); AiCharge(self, 15); }
    internal static void GremlinLunge6(Ent self) { SetAnimofs(self, AnimGremlinLunge, 6, GremlinLunge7); AiCharge(self, 0); }
    internal static void GremlinLunge5(Ent self) { SetAnimofs(self, AnimGremlinLunge, 5, GremlinLunge6); AiCharge(self, 0); }
    internal static void GremlinLunge4(Ent self) { SetAnimofs(self, AnimGremlinLunge, 4, GremlinLunge5); AiCharge(self, 0); }
    internal static void GremlinLunge3(Ent self) { SetAnimofs(self, AnimGremlinLunge, 3, GremlinLunge4); AiCharge(self, 0); }
    internal static void GremlinLunge2(Ent self) { SetAnimofs(self, AnimGremlinLunge, 2, GremlinLunge3); AiCharge(self, 0); }
    internal static void GremlinLunge1(Ent self) { SetAnimofs(self, AnimGremlinLunge, 1, GremlinLunge2); AiCharge(self, 0); }
    internal static void GremlinClaw11(Ent self) { SetAnimofs(self, AnimGremlinAttk, 11, GremlinRun1); AiCharge(self, 0); }
    internal static void GremlinClaw10(Ent self) { SetAnimofs(self, AnimGremlinAttk, 10, GremlinClaw11); AiCharge(self, 0); }
    internal static void GremlinClaw9(Ent self) { SetAnimofs(self, AnimGremlinAttk, 9, GremlinClaw10); AiCharge(self, 0); }
    internal static void GremlinClaw8(Ent self) { SetAnimofs(self, AnimGremlinAttk, 8, GremlinClaw9); AiCharge(self, 0); }
    internal static void GremlinClaw7(Ent self) { SetAnimofs(self, AnimGremlinAttk, 7, GremlinClaw8); AiCharge(self, 15); }
    internal static void GremlinClaw6(Ent self) { SetAnimofs(self, AnimGremlinAttk, 6, GremlinClaw7); AiCharge(self, 0); GremlinMelee(self, 200); }
    internal static void GremlinClaw5(Ent self) { SetAnimofs(self, AnimGremlinAttk, 5, GremlinClaw6); AiCharge(self, 0); }
    internal static void GremlinClaw4(Ent self) { SetAnimofs(self, AnimGremlinAttk, 4, GremlinClaw5); AiCharge(self, 0); }
    internal static void GremlinClaw3(Ent self) { SetAnimofs(self, AnimGremlinAttk, 3, GremlinClaw4); AiCharge(self, 0); }
    internal static void GremlinClaw2(Ent self) { SetAnimofs(self, AnimGremlinAttk, 2, GremlinClaw3); AiCharge(self, 0); }
    internal static void GremlinClaw1(Ent self) { SetAnimofs(self, AnimGremlinAttk, 1, GremlinClaw2); AiCharge(self, 0); }
    internal static void GremlinGorge13(Ent self) { SetAnimofs(self, AnimGremlinMaul, 13, GremlinGorge1); AiCharge(self, 0); }
    internal static void GremlinGorge12(Ent self) { SetAnimofs(self, AnimGremlinMaul, 12, GremlinGorge13); AiCharge(self, 0); }
    internal static void GremlinGorge11(Ent self) { SetAnimofs(self, AnimGremlinMaul, 11, GremlinGorge12); AiCharge(self, 0); }
    internal static void GremlinGorge10(Ent self) { SetAnimofs(self, AnimGremlinMaul, 10, GremlinGorge11); AiCharge(self, 0); }
    internal static void GremlinGorge9(Ent self) { SetAnimofs(self, AnimGremlinMaul, 9, GremlinGorge10); AiCharge(self, 0); }
    internal static void GremlinGorge8(Ent self) { SetAnimofs(self, AnimGremlinMaul, 8, GremlinGorge9); AiCharge(self, 0); GremlinGorge(self, -200); }
    internal static void GremlinGorge7(Ent self) { SetAnimofs(self, AnimGremlinMaul, 7, GremlinGorge8); AiCharge(self, 0); }
    internal static void GremlinGorge6(Ent self) { SetAnimofs(self, AnimGremlinMaul, 6, GremlinGorge7); AiCharge(self, 0); GremlinGorge(self, 200); }
    internal static void GremlinGorge5(Ent self) { SetAnimofs(self, AnimGremlinMaul, 5, GremlinGorge6); AiCharge(self, 0); }
    internal static void GremlinGorge4(Ent self) { SetAnimofs(self, AnimGremlinMaul, 4, GremlinGorge5); AiCharge(self, 0); }
    internal static void GremlinGorge3(Ent self) { SetAnimofs(self, AnimGremlinMaul, 3, GremlinGorge4); AiCharge(self, 2); }
    internal static void GremlinGorge2(Ent self) { SetAnimofs(self, AnimGremlinMaul, 2, GremlinGorge3); AiCharge(self, 1); }
    internal static void GremlinGorge1(Ent self) { SetAnimofs(self, AnimGremlinMaul, 1, GremlinGorge2); AiCharge(self, 1); }

    internal static void GremlinLook9(Ent self)
    {
        SetAnimofs(self, AnimGremlinLook, 9, GremlinRun1);
        if (self.Oldenemy.Health > 0)
        {
            self.Enemy = self.Oldenemy;
            HuntTarget(self);
        }
        else
        {
            if (self.Movetarget)
                self.ThWalk?.Invoke(self);
            else
                self.ThStand?.Invoke(self);
        }
    }

    internal static void GremlinLook8(Ent self) { SetAnimofs(self, AnimGremlinLook, 8, GremlinLook9); self.Nextthink = Time + 0.2f; }
    internal static void GremlinLook7(Ent self) { SetAnimofs(self, AnimGremlinLook, 7, GremlinLook8); self.Nextthink = Time + 0.2f; }
    internal static void GremlinLook6(Ent self) { SetAnimofs(self, AnimGremlinLook, 6, GremlinLook7); self.Nextthink = Time + 0.2f; }
    internal static void GremlinLook5(Ent self) { SetAnimofs(self, AnimGremlinLook, 5, GremlinLook6); self.Nextthink = Time + 0.2f; }
    internal static void GremlinLook4(Ent self) { SetAnimofs(self, AnimGremlinLook, 4, GremlinLook5); self.Nextthink = Time + 0.2f; }
    internal static void GremlinLook3(Ent self) { SetAnimofs(self, AnimGremlinLook, 3, GremlinLook4); self.Nextthink = Time + 0.2f; }
    internal static void GremlinLook2(Ent self) { SetAnimofs(self, AnimGremlinLook, 2, GremlinLook3); self.Nextthink = Time + 0.2f; }
    internal static void GremlinLook1(Ent self) { SetAnimofs(self, AnimGremlinLook, 1, GremlinLook2); self.Nextthink = Time + 0.2f; }

    internal static void GremlinGlook20(Ent self)
    {
        SetAnimofs(self, AnimGremlinGlook, 20, GremlinGlook20);
        EntitySlot weaponentity = WeaponEntity;
        if (self[weaponentity].MWeapon != default && self[weaponentity].MWeapon != QuakeWeaponId.None)
            GremlinDropBackpack(self);
        self.Stoleweapon = 0;
        if (self.Oldenemy.Health > 0)
        {
            self.Enemy = self.Oldenemy;
            HuntTarget(self);
        }
        else
        {
            if (self.Movetarget)
                self.ThWalk?.Invoke(self);
            else
                self.ThStand?.Invoke(self);
        }
    }

    internal static void GremlinGlook19(Ent self) { SetAnimofs(self, AnimGremlinGlook, 19, GremlinGlook20); }
    internal static void GremlinGlook18(Ent self) { SetAnimofs(self, AnimGremlinGlook, 18, GremlinGlook19); }
    internal static void GremlinGlook17(Ent self) { SetAnimofs(self, AnimGremlinGlook, 17, GremlinGlook18); }
    internal static void GremlinGlook16(Ent self) { SetAnimofs(self, AnimGremlinGlook, 16, GremlinGlook17); }
    internal static void GremlinGlook15(Ent self) { SetAnimofs(self, AnimGremlinGlook, 15, GremlinGlook16); }
    internal static void GremlinGlook14(Ent self) { SetAnimofs(self, AnimGremlinGlook, 14, GremlinGlook15); }
    internal static void GremlinGlook13(Ent self) { SetAnimofs(self, AnimGremlinGlook, 13, GremlinGlook14); }
    internal static void GremlinGlook12(Ent self) { SetAnimofs(self, AnimGremlinGlook, 12, GremlinGlook13); }
    internal static void GremlinGlook11(Ent self) { SetAnimofs(self, AnimGremlinGlook, 11, GremlinGlook12); }
    internal static void GremlinGlook10(Ent self) { SetAnimofs(self, AnimGremlinGlook, 10, GremlinGlook11); }
    internal static void GremlinGlook9(Ent self) { SetAnimofs(self, AnimGremlinGlook, 9, GremlinGlook10); }
    internal static void GremlinGlook8(Ent self) { SetAnimofs(self, AnimGremlinGlook, 8, GremlinGlook9); }
    internal static void GremlinGlook7(Ent self) { SetAnimofs(self, AnimGremlinGlook, 7, GremlinGlook8); }
    internal static void GremlinGlook6(Ent self) { SetAnimofs(self, AnimGremlinGlook, 6, GremlinGlook7); }
    internal static void GremlinGlook5(Ent self) { SetAnimofs(self, AnimGremlinGlook, 5, GremlinGlook6); }
    internal static void GremlinGlook4(Ent self) { SetAnimofs(self, AnimGremlinGlook, 4, GremlinGlook5); }
    internal static void GremlinGlook3(Ent self) { SetAnimofs(self, AnimGremlinGlook, 3, GremlinGlook4); }
    internal static void GremlinGlook2(Ent self) { SetAnimofs(self, AnimGremlinGlook, 2, GremlinGlook3); }
    internal static void GremlinGlook1(Ent self) { SetAnimofs(self, AnimGremlinGlook, 1, GremlinGlook2); }
    internal static void GremlinPain4(Ent self) { SetAnimofs(self, AnimGremlinPain, 4, GremlinRun1); }
    internal static void GremlinPain3(Ent self) { SetAnimofs(self, AnimGremlinPain, 3, GremlinPain4); AiBack(self, 2); }
    internal static void GremlinPain2(Ent self) { SetAnimofs(self, AnimGremlinPain, 2, GremlinPain3); AiBack(self, 4); }
    internal static void GremlinPain1(Ent self) { SetAnimofs(self, AnimGremlinPain, 1, GremlinPain2); AiBack(self, 4); }
    internal static void GremlinGunpain3(Ent self) { SetAnimofs(self, AnimGremlinGpain, 3, GremlinRun1); }
    internal static void GremlinGunpain2(Ent self) { SetAnimofs(self, AnimGremlinGpain, 2, GremlinGunpain3); AiBack(self, 2); }
    internal static void GremlinGunpain1(Ent self) { SetAnimofs(self, AnimGremlinGpain, 1, GremlinGunpain2); AiBack(self, 4); }

    internal static void GremlinPain(Ent self, Ent attacker, float damage, string deathtype)
    {
        if (self.PainFinished > Time)
            return;
        if (GetTouch(self) == GremlinJumpTouch)
            return;
        if (Random() < 0.8f)
        {
            self.Gorging = 0;
            self.Enemy = attacker;
            FoundTarget(self);
        }
        self.PainFinished = Time + 1;
        float r = Random();
        if (r < 0.33f)
            PlaySound(self, ChVoice, "grem/pain1.wav", 1, AttnNorm);
        else if (r < 0.66f)
            PlaySound(self, ChVoice, "grem/pain2.wav", 1, AttnNorm);
        else
            PlaySound(self, ChVoice, "grem/pain3.wav", 1, AttnNorm);
        if (self.Stoleweapon != 0)
            GremlinGunpain1(self);
        else
            GremlinPain1(self);
    }

    internal static void GremlinSpawn6(Ent self) { SetAnimofs(self, AnimGremlinSpawn, 6, GremlinRun1); self.ThPain = GremlinPain; }
    internal static void GremlinSpawn5(Ent self) { SetAnimofs(self, AnimGremlinSpawn, 5, GremlinSpawn6); self.Nextthink = Time + 0.3f; }
    internal static void GremlinSpawn4(Ent self) { SetAnimofs(self, AnimGremlinSpawn, 4, GremlinSpawn5); self.Nextthink = Time + 0.3f; }
    internal static void GremlinSpawn3(Ent self) { SetAnimofs(self, AnimGremlinSpawn, 3, GremlinSpawn4); self.Nextthink = Time + 0.3f; }
    internal static void GremlinSpawn2(Ent self) { SetAnimofs(self, AnimGremlinSpawn, 2, GremlinSpawn3); self.Nextthink = Time + 0.3f; }

    internal static void GremlinSpawn1(Ent self)
    {
        SetAnimofs(self, AnimGremlinSpawn, 1, GremlinSpawn2);
        self.Nextthink = Time + 0.3f;
        self.ThPain = null;
    }

    internal static void GremlinDie12(Ent self) { SetAnimofs(self, AnimGremlinDeath, 12, GremlinDie12); CorpseThink(self); }
    internal static void GremlinDie11(Ent self) { SetAnimofs(self, AnimGremlinDeath, 11, GremlinDie12); AiForward(self, 2); }
    internal static void GremlinDie10(Ent self) { SetAnimofs(self, AnimGremlinDeath, 10, GremlinDie11); AiForward(self, 1); }
    internal static void GremlinDie9(Ent self) { SetAnimofs(self, AnimGremlinDeath, 9, GremlinDie10); AiForward(self, 2); }
    internal static void GremlinDie8(Ent self) { SetAnimofs(self, AnimGremlinDeath, 8, GremlinDie9); AiForward(self, 1); }
    internal static void GremlinDie7(Ent self) { SetAnimofs(self, AnimGremlinDeath, 7, GremlinDie8); AiForward(self, 2); }
    internal static void GremlinDie6(Ent self) { SetAnimofs(self, AnimGremlinDeath, 6, GremlinDie7); }
    internal static void GremlinDie5(Ent self) { SetAnimofs(self, AnimGremlinDeath, 5, GremlinDie6); AiForward(self, 1); }
    internal static void GremlinDie4(Ent self) { SetAnimofs(self, AnimGremlinDeath, 4, GremlinDie5); AiForward(self, 2); }
    internal static void GremlinDie3(Ent self) { SetAnimofs(self, AnimGremlinDeath, 3, GremlinDie4); AiForward(self, 1); }
    internal static void GremlinDie2(Ent self) { SetAnimofs(self, AnimGremlinDeath, 2, GremlinDie3); AiForward(self, 2); }

    internal static void GremlinDie1(Ent self)
    {
        SetAnimofs(self, AnimGremlinDeath, 1, GremlinDie2);
        PlaySound(self, ChVoice, "grem/death.wav", 1, AttnNorm);
        self.Solid = SolidNot;
    }

    internal static void GremlinFlip8(Ent self) { SetAnimofs(self, AnimGremlinFlip, 8, GremlinFlip8); CorpseThink(self); }

    internal static void GremlinFlip7(Ent self)
    {
        SetAnimofs(self, AnimGremlinFlip, 7, GremlinFlip7);
        if (IsOnGround(self))
        {
            SetThink(self, GremlinFlip8);
            SetTouch(self, null);
        }
    }

    internal static void GremlinFlip6(Ent self) { SetAnimofs(self, AnimGremlinFlip, 6, GremlinFlip7); SetTouch(self, GremlinFlipTouch); }
    internal static void GremlinFlip5(Ent self) { SetAnimofs(self, AnimGremlinFlip, 5, GremlinFlip6); }
    internal static void GremlinFlip4(Ent self) { SetAnimofs(self, AnimGremlinFlip, 4, GremlinFlip5); }
    internal static void GremlinFlip3(Ent self) { SetAnimofs(self, AnimGremlinFlip, 3, GremlinFlip4); }
    internal static void GremlinFlip2(Ent self) { SetAnimofs(self, AnimGremlinFlip, 2, GremlinFlip3); AiFace(self); }

    internal static void GremlinFlip1(Ent self)
    {
        SetAnimofs(self, AnimGremlinFlip, 1, GremlinFlip2);
        AiFace(self);
        MakeVectors(self.Angles);
        SetOrigin(self, self.Origin + V(0, 0, 1));
        self.Velocity = V(0, 0, 350) - (v_forward * 200);
        UnsetOnGround(self);
        PlaySound(self, ChVoice, "grem/death.wav", 1, AttnNorm);
        self.Solid = SolidNot;
    }

    internal static void GremlinDropBackpack(Ent self)
    {
        QuakeWeaponId wep = self.MWeapon;
        (QuakeAmmo Kind, float Amount)[] ammo =
        [
            (QuakeAmmo.Shells, self.AmmoShells), (QuakeAmmo.Nails, self.AmmoNails), (QuakeAmmo.Rockets, self.AmmoRockets),
            (QuakeAmmo.Cells, self.AmmoCells), (QuakeAmmo.Plasma, self.AmmoPlasma), (QuakeAmmo.LavaNails, self.AmmoLavaNails),
            (QuakeAmmo.MultiRockets, self.AmmoMultiRockets),
        ];
        QuakeItem item = QuakeItemManager.PlaceBackpack(self.Host, self.Origin - V(0, 0, 24), pack =>
        {
            pack.Weapon = wep;
            pack.Weapons.Add(wep);
            foreach ((QuakeAmmo kind, float amount) in ammo)
                if (amount > 0f) pack.Ammo[kind] = amount;
        }, "");
        item.Edict.Velocity = V(-100 + Random() * 200, -100 + Random() * 200, 300);
        WReady(self[WeaponEntity]);
        self.MWeapon = QuakeWeaponId.None;
        self.Host.Smb().Owned.Remove(wep);
    }

    internal static void GremlinDie(Ent self, Ent inflictor, Ent attacker, string deathtype)
    {
        EntitySlot weaponentity = WeaponEntity;
        if (self[weaponentity].MWeapon != default && self[weaponentity].MWeapon != QuakeWeaponId.None)
        {
            GremlinDropBackpack(self);
            self.Stoleweapon = 0;
        }
        MakeVectors(self.Angles);
        Vector3 vec = Normalize(attacker.Origin - self.Origin);
        float dot = Dot(vec, v_forward);
        float killedType = DeathSpecialType(self, inflictor, attacker, deathtype);
        switch (killedType)
        {
            case KilledNormal:
                break;
            case KilledGibbed:
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                ThrowGib(self, inflictor, "progs/h_grem.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                ThrowGib(self, inflictor, "progs/gib1.mdl", self.Health);
                goto default;
            default:
                DeathSpecialHandle(self, attacker, killedType);
                return;
        }
        if (dot > 0.7f && (Random() < 0.5f) && IsOnGround(self))
        {
            GremlinFlip1(self);
            return;
        }
        GremlinDie1(self);
    }

    internal static void GremlinMeleeAttack(Ent self)
    {
        if (self.Gorging != 0)
            GremlinGorge1(self);
        else
        {
            if (self.Stoleweapon == 1)
                ObjError(self, "gremlin meleeing with stolen weapon");
            else if (IsPlayer(self.Enemy) && Random() < 0.4f)
            {
                if (GremlinAttemptWeaponSteal(self))
                    return;
            }
            float num = Random();
            if (num < 0.3f)
                GremlinClaw1(self);
            else if (num < 0.6f)
                GremlinLunge1(self);
            else
                GremlinClaw1(self);
        }
    }

    internal static bool GremlinCheckNoAmmo(Ent self, EntitySlot weaponentity)
    {
        QuakeWeaponId wep = self[weaponentity].MWeapon;
        if (WeaponHasAmmo(wep, self))
            return true;
        else
        {
            self.Stoleweapon = 0;
            return false;
        }
    }

    internal static Ent GremlinFindVictim(Ent self)
    {
        self.SearchTime = Time + 1f;
        Ent selected = World;
        float dist = 1000;
        Ent head = FindRadius(self.Origin, 1000);
        while (head)
        {
            if ((head.Flags & FlNotarget) == 0 && (IsMonster(head) || IsPlayer(head)))
            {
                if (Visible(self, head) && (head.Health > 0) && (head != self))
                {
                    float headDist = VLen(head.Origin - self.Origin);
                    if (head == self.Lastvictim)
                        headDist = headDist * 2;
                    if (IsPlayer(head))
                        headDist = headDist / 1.5f;
                    if (head.Classname == self.Classname)
                        headDist = headDist * 1.5f;
                    if (headDist < dist)
                    {
                        selected = head;
                        dist = headDist;
                    }
                }
            }
            head = head.Chain;
        }
        self.Lastvictim = selected;
        return selected;
    }

    internal static void GremlinFireRocket(Ent self)
    {
        self.AmmoRockets = self.AmmoRockets - 1;
        self.Effects |= EfMuzzleflash;
        PlaySound(self, ChWeaponSingle, "weapons/sgun1.wav", 1, AttnNorm);
        self.Punchangle = self.Punchangle with { X = -2 * Cvars.Recoil };
        Ent missile = SpawnEntity("missile");
        missile.Flags = FlProjectile;
        missile.Owner = self;
        missile.Realowner = self;
        SetMovetype(missile, MovetypeFlymissile);
        missile.Solid = SolidBbox;
        missile.Projectiledeathtype = DeathType.Of(QuakeWeaponId.RocketLauncher);
        missile.Clipgroup = self.Clipgroup;
        Vector3 dir = Normalize(self.Enemy.Origin - self.Origin);
        self.VAngle = VecToAngles(dir);
        MakeVectors(self.VAngle);
        dir = dir + Crandom() * 0.1f * v_right + Crandom() * 0.1f * v_up;
        missile.Velocity = Normalize(dir);
        missile.Velocity = missile.Velocity * 1000;
        missile.Angles = VecToAngles(missile.Velocity);
        SetTouch(missile, MissileTouch);
        missile.Nextthink = Time + 5;
        SetThink(missile, Delete);
        SetModel(missile, "progs/missile.mdl");
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, self.Origin + v_forward * 8 + V(0, 0, 16));
        Push(Lists.Projectiles, missile);
        CsqcProjectile(missile, true, QuakeProjectileId.Rocket, true);
    }

    internal static void GremlinFireNailGun(Ent self, float ox)
    {
        self.AmmoNails = self.AmmoNails - 1;
        self.Effects |= EfMuzzleflash;
        PlaySound(self, ChWeaponSingle, "weapons/rocket1i.wav", 1, AttnNorm);
        Vector3 dir = Normalize(self.Enemy.Origin - self.Origin);
        self.VAngle = VecToAngles(dir);
        MakeVectors(self.VAngle);
        dir = dir + Crandom() * 0.1f * v_right + Crandom() * 0.1f * v_up;
        dir = Normalize(dir);
        Ent missile = LaunchSpike(self, self.Origin + V(0, 0, 16), dir);
        missile.Projectiledeathtype = DeathType.Of(QuakeWeaponId.Nailgun);
        CsqcProjectile(missile, true, QuakeProjectileId.Bullet, true);
    }

    internal static void GremlinFireLaserGun(Ent self, float ox)
    {
        self.AmmoCells = self.AmmoCells - 1;
        self.Effects |= EfMuzzleflash;
        PlaySound(self, ChWeaponSingle, "weapons/rocket1i.wav", 1, AttnNorm);
        Vector3 dir = Normalize(self.Enemy.Origin - self.Origin);
        self.VAngle = VecToAngles(dir);
        MakeVectors(self.VAngle);
        dir = dir + Crandom() * 0.1f * v_right + Crandom() * 0.1f * v_up;
        dir = Normalize(dir);
        HipLaunchLaser(self, self.Origin + V(0, 0, 16), dir, 0);
    }

    internal static void GremlinFireShotgun(Ent self)
    {
        self.AmmoShells = self.AmmoShells - 1;
        self.Effects |= EfMuzzleflash;
        PlaySound(self, ChWeaponSingle, "weapons/guncock.wav", 1, AttnNorm);
        Vector3 dir = Normalize(self.Enemy.Origin - self.Origin);
        self.VAngle = VecToAngles(dir);
        MakeVectors(self.VAngle);
        dir = dir + Crandom() * 0.1f * v_right + Crandom() * 0.1f * v_up;
        dir = Normalize(dir);
        self.VAngle = VecToAngles(dir);
        FireBullets(self, 6, 4, self.Origin, dir, V(0.04f, 0.04f, 0), DeathType.Of(QuakeWeaponId.Shotgun));
    }

    internal static void GremlinFireSuperShotgun(Ent self)
    {
        self.AmmoShells = self.AmmoShells - 2;
        self.Effects |= EfMuzzleflash;
        PlaySound(self, ChWeaponSingle, "weapons/shotgn2.wav", 1, AttnNorm);
        Vector3 dir = Normalize(self.Enemy.Origin - self.Origin);
        self.VAngle = VecToAngles(dir);
        MakeVectors(self.VAngle);
        dir = dir + Crandom() * 0.3f * v_right + Crandom() * 0.3f * v_up;
        dir = Normalize(dir);
        self.VAngle = VecToAngles(dir);
        FireBullets(self, 14, 4, self.Origin, dir, V(0.14f, 0.08f, 0), DeathType.Of(QuakeWeaponId.SuperShotgun));
    }

    internal static void GremlinFireLightningGun(Ent self)
    {
        if (self.Watertype <= ContentWater)
        {
            float cells = self.AmmoCells;
            self.AmmoCells = 0;
            TRadiusDamage(self, self, 35 * cells, DeathType.Discharge, World);
            return;
        }
        self.Effects |= EfMuzzleflash;
        AiFace(self);
        self.AmmoCells = self.AmmoCells - 2;
        Vector3 org = self.Origin + V(0, 0, 16);
        Vector3 dir = self.Enemy.Origin + V(0, 0, 16) - org;
        dir = Normalize(dir);
        dir = Normalize(self.Enemy.Origin - self.Origin);
        self.VAngle = VecToAngles(dir);
        MakeVectors(self.VAngle);
        dir = dir + Crandom() * 0.1f * v_right + Crandom() * 0.1f * v_up;
        dir = Normalize(dir);
        TraceLine(org, self.Origin + dir * 600, 1, self);
        SendCSQCLightningBeam(org, trace_endpos);
        LightningDamage(org, trace_endpos + (dir * 4), self, 30, DeathType.Gremlin);
    }

    internal static void GremlinFireProximityGrenade(Ent self)
    {
        self.NumProximityGrenades = self.NumProximityGrenades + 1;
        self.AmmoRockets = self.AmmoRockets - 1;
        PlaySound(self, ChWeaponSingle, "weapons/grenade.wav", 1, AttnNorm);
        Ent missile = SpawnEntity("proximity_grenade");
        missile.Owner = self;
        missile.Lastvictim = self;
        SetMovetype(missile, MovetypeToss);
        missile.Solid = SolidBbox;
        missile.Takedamage = DamageNo;
        missile.Health = 5;
        missile.State = 0;
        Vector3 dir = Normalize(self.Enemy.Origin - self.Origin);
        self.VAngle = VecToAngles(dir);
        MakeVectors(self.VAngle);
        dir = dir + Crandom() * 0.1f * v_right + Crandom() * 0.1f * v_up;
        dir = Normalize(dir);
        missile.Velocity = dir * 600;
        missile.Velocity = missile.Velocity with { Z = 200 };
        missile.Avelocity = V(100, 600, 100);
        missile.Angles = VecToAngles(missile.Velocity);
        SetTouch(missile, ProximityGrenadeTouch);
        missile.Nextthink = Time + 2;
        missile.Delay = Time + 15 + (10 * Random());
        SetThink(missile, ProximityBomb);
        missile.ThDie = ProximityGrenadeExplode;
        SetModel(missile, "progs/proxbomb.mdl");
        SetOrigin(missile, self.Origin);
        SetSize(missile, V(-1, -1, -1), V(1, 1, 1));
    }

    internal static bool GremlinWeaponAttack(Ent self, EntitySlot weaponentity)
    {
        if (!GremlinCheckNoAmmo(self, weaponentity))
            return false;
        self.ShowHostile = Time + 1;
        if (Cvars.GremlinNew)
        {
            self.Button0 = true;
            self.AttackFinished = Time + 1;
            return true;
        }
        if (self[weaponentity].MWeapon == QuakeWeaponId.Shotgun)
        {
            GremlinShot1(self);
            GremlinFireShotgun(self);
            self.AttackFinished = Time + 1;
        }
        else if (self[weaponentity].MWeapon == QuakeWeaponId.SuperShotgun)
        {
            GremlinShot1(self);
            GremlinFireSuperShotgun(self);
            self.AttackFinished = Time + 1;
        }
        else if (self[weaponentity].MWeapon == QuakeWeaponId.Nailgun)
        {
            GremlinNail3(self);
            self.AttackFinished = Time + 1;
        }
        else if (self[weaponentity].MWeapon == QuakeWeaponId.SuperNailgun)
        {
            GremlinNail3(self);
            self.AttackFinished = Time + 1;
        }
        else if (self[weaponentity].MWeapon == QuakeWeaponId.GrenadeLauncher)
        {
            GremlinRocket1(self);
            OgreScript.OgreFireGrenade(self);
            self.AmmoRockets = self.AmmoRockets - 1;
            self.AttackFinished = Time + 1;
        }
        else if (self[weaponentity].MWeapon == QuakeWeaponId.RocketLauncher)
        {
            GremlinRocket1(self);
            GremlinFireRocket(self);
            self.AttackFinished = Time + 1;
        }
        else if (self[weaponentity].MWeapon == QuakeWeaponId.Lightning)
        {
            GremlinLight1(self);
            self.AttackFinished = Time + 1;
            PlaySound(self, ChanAuto, "weapons/lstart.wav", 1, AttnNorm);
        }
        else if (self[weaponentity].MWeapon == QuakeWeaponId.LaserCannon)
        {
            GremlinLaser3(self);
            self.AttackFinished = Time + 1;
        }
        else if (self[weaponentity].MWeapon == QuakeWeaponId.ProximityGun)
        {
            GremlinRocket1(self);
            GremlinFireProximityGrenade(self);
            self.AttackFinished = Time + 1;
        }
        return true;
    }

    internal static void GremlinMissileAttack(Ent self)
    {
        EntitySlot weaponentity = WeaponEntity;
        if (self.Stoleweapon != 0)
        {
            if (GremlinWeaponAttack(self, weaponentity))
                return;
            else if ((Random() < 0.1f) && IsOnGround(self))
            {
                GremlinJump1(self);
                return;
            }
        }
        if (IsOnGround(self))
            GremlinJump1(self);
    }

    internal static bool GremlinCheckAttack(Ent self)
    {
        if (Time < self.AttackFinished)
            return false;
        Ent targ = self.Enemy;
        Vector3 spot1 = self.Origin;
        Vector3 spot2 = targ.Origin;
        if ((VLen(spot2 - spot1) <= 90) && (self.Stoleweapon == 0))
        {
            self.AttackState = AsMelee;
            return true;
        }
        float chance = 0.03f + self.Stoleweapon;
        if (Random() < chance)
        {
            self.AttackState = AsMissile;
            return true;
        }
        return false;
    }

    internal static void GremlinMelee(Ent self, float side)
    {
        AiFace(self);
        Vector3 delta = self.Enemy.Origin - self.Origin;
        if (VLen(delta) > 100)
            return;
        if (!CanDamage(self.Enemy, self))
            return;
        PlaySound(self, ChWeaponSingle, "grem/attack.wav", 1, AttnNorm);
        float ldmg = 10 + 5 * Random();
        TDamage(self.Enemy, self, self, ldmg, DeathType.Gremlin);
        MakeVectors(self.Angles);
        SpawnMeatSpray(self, self.Origin + v_forward * 16, side * v_right);
    }

    internal static void GremlinEviscerate(Ent self, Ent targ, float dm)
    {
        SetThink(targ, SubVanishOrRemove);
        targ.Nextthink = Time;
        ThrowGib(targ, self, "progs/gib1.mdl", dm);
        ThrowGib(targ, self, "progs/gib2.mdl", dm);
        ThrowGib(targ, self, "progs/gib3.mdl", dm);
    }

    internal static void GremlinDamage(Ent targ, Ent inflictor, Ent attacker, float damage)
    {
        if ((targ.Flags & FlGodmode) != 0)
            return;
        if (StatusActive(QuakeStatusEffectId.Invulnerability, targ))
        {
            if (targ.InvincibleSound < Time)
            {
                PlaySound(targ, ChTriggerSingle, "items/protect3.wav", 1, AttnNorm);
                targ.InvincibleSound = Time + 2;
            }
            return;
        }
        targ.Health -= damage;
    }

    internal static void GremlinSplit(Ent self)
    {
        if (NumSpawnGremlins >= (NumGremlins * 2))
            return;
        Vector3 pos = Vector3.Zero;
        bool done = false;
        bool proceed = false;
        float c = 0;
        Vector3 ang = self.Angles;
        while (done == false)
        {
            MakeVectors(ang);
            pos = self.Origin + (80 * v_forward);
            Ent head = FindRadius(pos, 35);
            proceed = true;
            while (head)
            {
                if (head.Health > 0 && (IsMonster(head) || IsPlayer(head)))
                    proceed = false;
                head = head.Chain;
            }
            TraceLine(self.Origin, pos, 0, self);
            if (trace_fraction == 1 && (proceed == true))
            {
                TraceLine(self.Origin, (pos - V(40, 40, 0)), 0, self);
                if (trace_fraction == 1)
                {
                    TraceLine(self.Origin, (pos + V(40, 40, 0)), 0, self);
                    if (trace_fraction == 1)
                    {
                        TraceLine(self.Origin, (pos + V(0, 0, 64)), 0, self);
                        if (trace_fraction == 1)
                        {
                            TraceLine(self.Origin, (pos - V(0, 0, 64)), 0, self);
                            if (trace_fraction != 1)
                                done = true;
                        }
                    }
                }
            }
            if (done == false)
            {
                ang.Y = ang.Y + 36;
                c = c + 1;
                if (c == 10)
                    return;
            }
        }
        NumSpawnGremlins = NumSpawnGremlins + 1;
        Ent grem = SpawnEntity();
        SubCopyEntity(self, grem);
        grem.Solid = SolidSlidebox;
        SetMovetype(grem, MovetypeStep);
        SetModel(grem, "progs/grem.mdl");
        SetSize(grem, HullMin, HullMax);
        if (self.Health < 100)
            self.Health = 100;
        grem.Health = self.Health / 2;
        self.Health = self.Health / 2;
        grem.Stoleweapon = 0;
        grem.Powerups = 0;
        MonstersTotal += 1;
        SetOrigin(grem, pos);
        GremlinSpawn1(grem);
        grem.Enemy = World;
        grem.Gorging = 0;
    }

    internal static void GremlinGorge(Ent self, float side)
    {
        PlaySound(self, ChWeaponSingle, "demon/dhit2.wav", 1, AttnNorm);
        float ldmg = 7 + 5 * Random();
        GremlinDamage(self.Enemy, self, self, ldmg);
        MakeVectors(self.Angles);
        SpawnMeatSpray(self, self.Origin + v_forward * 16, side * v_right);
        if (self.Enemy.Health < -200f)
        {
            if (self.Enemy.Gorging == 0)
            {
                self.Enemy.Gorging = 1;
                PlaySound(self, ChVoice, "player/udeath.wav", 1, AttnNorm);
                GremlinEviscerate(self, self.Enemy, -15);
                ldmg = 150 + 100 * Random();
                THeal(self, ldmg, false);
                GremlinSplit(self);
            }
            self.Enemy = World;
            self.Gorging = 0;
            GremlinLook1(self);
        }
    }

    internal static void GremlinJumpTouch(Ent self, Ent toucher)
    {
        if (self.Health <= 0)
            return;
        if (!TCheckbottom(self))
        {
            if (IsOnGround(self))
            {
                SetTouch(self, null);
                SetThink(self, GremlinJump1);
                self.Nextthink = Time + 0.1f;
            }
            return;
        }
        SetTouch(self, null);
        SetThink(self, GremlinJump12);
        self.Nextthink = Time + 0.1f;
    }

    internal static void GremlinFlipTouch(Ent self, Ent toucher)
    {
        if (!TCheckbottom(self))
        {
            if (IsOnGround(self))
            {
                SetTouch(self, null);
                SetThink(self, GremlinFlip1);
                self.Nextthink = Time + 0.1f;
            }
            return;
        }
        SetTouch(self, null);
        SetThink(self, GremlinFlip8);
        self.Nextthink = Time + 0.1f;
    }

    internal static void SpawnMonsterGremlin(Ent self) { MonsterStart(self, true, Monsters.Gremlin); }

    internal static bool Setup(QuakeMonsterScript? self, Ent actor)
    {
        NumGremlins += 1;
        for (int slot = 0; slot < MaxWeaponslots; slot += 1)
        {
            EntitySlot weaponentity = WeaponEntity;
            actor[weaponentity] = actor;
            actor[weaponentity].Owner = actor;
            actor[weaponentity].MWeapon = QuakeWeaponId.None;
            if (slot == 0)
                actor.WeaponentityFld = weaponentity;
        }
        actor.StatMana = 100;
        actor.Health = 100;
        actor.Gibhealth = -35;
        actor.YawSpeed = 40;
        actor.ThStand = GremlinStand1;
        actor.ThWalk = GremlinWalk1;
        actor.ThRun = GremlinRun1;
        actor.ThDie = GremlinDie;
        actor.ThMelee = GremlinMeleeAttack;
        actor.ThMissile = GremlinMissileAttack;
        actor.ThPain = GremlinPain;
        actor.Checkattack = GremlinCheckAttack;
        return true;
    }

    internal static bool Sight(QuakeMonsterScript? self, Ent actor)
    {
        if (actor.Stoleweapon != 0)
            return true;
        PlaySound(actor, ChVoice, "grem/sight1.wav", 1, AttnNorm);
        return true;
    }
}
