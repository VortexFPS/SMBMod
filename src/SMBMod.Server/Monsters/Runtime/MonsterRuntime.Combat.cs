#nullable disable warnings
using System.Numerics;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using static SMBMod.Server.Monsters.QuakeMonsterAi;

namespace SMBMod.Server.Monsters;

/// <summary>Projectiles, gibs, explosions and death, as the monster scripts call them.</summary>
internal static partial class MonsterRuntime
{
    internal static Ent ThrowGib(Ent self, Ent inflictor, string gibname, float dm)
    {
        Ent gib = SpawnEntity();
        SetOrigin(gib, self.Origin);
        SetModel(gib, gibname);
        SetSize(gib, Vector3.Zero, Vector3.Zero);
        gib.Velocity = VelocityForDamage(self, inflictor, dm);
        SetMovetype(gib, MovetypeBounce);
        gib.Solid = SolidNot;
        gib.Avelocity = gib.Avelocity with { X = Random() * 600 };
        gib.Avelocity = gib.Avelocity with { Y = Random() * 600 };
        gib.Avelocity = gib.Avelocity with { Z = Random() * 600 };
        SetThink(gib, Delete);
        gib.Ltime = Time;
        gib.Nextthink = Time + 10 + Random() * 10;
        gib.Frame = 0;
        gib.Flags = 0;
        gib.Skin = self.Skin;
        return gib;
    }

    internal static void CorpseThink(Ent self)
    {
        if (!IsMonster(self))
            return;
        CorpseFade(self);
    }

    internal static void CorpseFade(Ent self)
    {
        if (GameType == GametypeHorde || GameType == GametypeTd)
        {
            SetThink(self, MonsterFade);
            self.Nextthink = Time + Fadetime;
        }
        else if (Cvars.CorpseRemoval || (self.Flags & FlClone) != 0)
        {
            SetThink(self, Delete);
            self.Nextthink = Time + 30 + (Random() * 30);
        }
    }

    internal static Vector3 VelocityForDamage(Ent self, Ent inflictor, float dm)
    {
        Vector3 v = Vector3.Zero;
        if (inflictor && inflictor.Velocity != Vector3.Zero)
        {
            v = 0.2f * inflictor.Velocity;
            v = v + (25 * Normalize(self.Origin - inflictor.Origin));
            v.Z = 100 + 100 * Random();
            v.X = v.X + (50 * Crandom());
            v.Y = v.Y + (50 * Crandom());
        }
        else
        {
            v.X = 100 * Crandom();
            v.Y = 100 * Crandom();
            v.Z = 200 + 100 * Random();
        }
        if (self.Monsterdef == Monsters.Blud)
            v = v * 2;
        else if (dm > -50)
            v = v * 0.7f;
        else if (dm > -200)
            v = v * 2;
        else
            v = v * 10;
        return v;
    }

    internal static void SExplode1(Ent self) { SetAnim(self, 0, SExplode2); }

    internal static void SExplode2(Ent self) { SetAnim(self, 1, SExplode3); }

    internal static void SExplode3(Ent self) { SetAnim(self, 2, SExplode4); }

    internal static void SExplode4(Ent self) { SetAnim(self, 3, SExplode5); }

    internal static void SExplode5(Ent self) { SetAnim(self, 4, SExplode6); }

    internal static void SExplode6(Ent self) { SetAnim(self, 5, Delete); }

    internal static void SPexplode1(Ent self) { SetAnim(self, 1, SPexplode2); }

    internal static void SPexplode2(Ent self) { SetAnim(self, 2, SPexplode3); }

    internal static void SPexplode3(Ent self) { SetAnim(self, 3, SPexplode4); }

    internal static void SPexplode4(Ent self) { SetAnim(self, 4, SPexplode5); }

    internal static void SPexplode5(Ent self) { SetAnim(self, 5, Delete); }

    internal static Ent LaunchSpike(Ent self, Vector3 org, Vector3 dir)
    {
        Ent newmis = SpawnEntity();
        newmis.Flags = FlProjectile;
        newmis.Owner = self;
        newmis.Realowner = self;
        SetMovetype(newmis, MovetypeFlymissile);
        newmis.Solid = SolidBbox;
        newmis.Clipgroup = self.Clipgroup;
        newmis.Angles = VecToAngles(dir);
        SetTouch(newmis, SpikeTouch);
        newmis.Classname = "spike";
        SetThink(newmis, Delete);
        newmis.Nextthink = Time + 6;
        SetModel(newmis, "progs/spike.mdl");
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        SetOrigin(newmis, org);
        newmis.Velocity = dir * 1000;
        Push(Lists.Projectiles, newmis);
        return newmis;
    }

    internal static void SpikeTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (toucher.Solid == SolidTrigger)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        if (toucher.Takedamage != 0)
        {
            float damg = (self.Dmg != 0 ? self.Dmg : 9);
            if (self.Classname == "bullet")
            {
                if (self.Dmg == 0)
                    damg = 4;
                if (toucher.ResistShells != 0)
                    damg = ResistDamage(toucher, ItShells, damg);
                ResistShells(toucher, self.Origin, self.Velocity, damg);
            }
            else
            {
                if (toucher.ResistNails != 0)
                    damg = ResistDamage(toucher, ItNails, damg);
                ResistNails(toucher, self.Origin);
            }
            SpawnTouchblood(self, damg, toucher);
            TDamage(toucher, self, self.Owner, damg, self.Projectiledeathtype);
            if (self.Classname == "bio")
            {
                TRadiusDamage(self, self.Owner, 40, self.Projectiledeathtype, World);
                TeExplosion2(self.Origin, 100, 10);
                PlaySound(self, ChWeaponSingle, "weapons/resist_rocket.wav", 0.8f, AttnNorm);
            }
            else if (self.Classname == "grape")
            {
                TeWizspike(self.Origin);
                PlaySound(self, ChWeaponSingle, "weapons/grape_impact.wav", 1, AttnNorm);
            }
        }
        else
        {
            if (self.Classname == "bio")
            {
                TeBlood(self.Origin, self.Velocity, 3);
                StickSpike(self, self.Origin, self.Velocity);
                PlaySound(self, ChWeaponSingle, "weapons/punch_ice2.wav", 1, AttnNorm);
            }
            else if (self.Classname == "wizard_spike")
                SendEffect(QuakeEffectId.TeWizspike, self.Origin, Vector3.Zero, 1);
            else if (self.Classname == "dfury_spike" || self.Classname == "boglord_bolt")
                TeWizspike(self.Origin);
            else if (self.Classname == "smg_bolt")
            {
                TeSpike(self.Origin);
                SendEffect(QuakeEffectId.TeWizspike, self.Origin, Vector3.Zero, 1);
            }
            else if (self.Classname == "knight_spike")
                SendEffect(QuakeEffectId.TeKnightspike, self.Origin, Vector3.Zero, 1);
            else if (self.Classname == "bullet")
                TeGunshot(self.Origin);
            else if (self.Classname == "judge_spike")
            {
                PlaySound(self, ChWeaponSingle, "judge/magic_hit.wav", 1, AttnNorm);
                TRadiusDamage(self, self.Owner, self.Dmg, self.Projectiledeathtype, self.Owner);
                TeExplosion2(self.Origin, 100, 5);
            }
            else if (self.Classname == "mermaid_bubble")
            {
                if (PointContents(self.Origin) == ContentWater)
                    MermaidBubbleSpawnbubbles(self, 10);
                else
                    TeWizspike(self.Origin);
                PlaySound(self, ChWeaponSingle, "weapons/bubble_impact.wav", 1, AttnNorm);
            }
            else if (self.Classname == "grape")
            {
                TeWizspike(self.Origin);
                PlaySound(self, ChWeaponSingle, "weapons/grape_impact.wav", 1, AttnNorm);
            }
            else
                TeSpike(self.Origin);
        }
        Delete(self);
    }

    internal static Ent HipLaunchLaser(Ent self, Vector3 org, Vector3 vec, float light)
    {
        if (self.Monsterdef != Monsters.GolemHead)
            PlaySound(self, ChWeaponSingle, "hipweap/laserg.wav", 1, AttnNorm);
        vec = Normalize(vec);
        Ent missile = SpawnEntity("hiplaser");
        missile.Flags = FlProjectile;
        missile.Owner = self;
        missile.Realowner = self;
        SetMovetype(missile, MovetypeBouncemissile);
        missile.Solid = SolidBbox;
        if (light != 0)
            missile.Effects = EfDimlight;
        missile.Projectiledeathtype = DeathType.Of(QuakeWeaponId.LaserCannon);
        missile.Clipgroup = self.Clipgroup;
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, org);
        missile.Speed = 1000;
        missile.Dmg = 18;
        missile.Velocity = vec * missile.Speed;
        missile.OldVelocity = missile.Velocity;
        missile.Angles = VecToAngles(missile.Velocity);
        missile.Avelocity = V(0, 0, 400);
        missile.Nextthink = Time;
        missile.AttackFinished = Time + 5;
        SetThink(missile, HipLaserThink);
        SetTouch(missile, HipLaserTouch);
        missile.Count = 0;
        Push(Lists.Projectiles, missile);
        CsqcProjectile(missile, true, QuakeProjectileId.HipLaser, true);
        return missile;
    }

    internal static void HipLaserThink(Ent self)
    {
        if (Time > self.AttackFinished)
        {
            Delete(self);
            return;
        }
        self.Nextthink = Time + 0.1f;
    }

    internal static void HipLaserTouch(Ent self, Ent toucher)
    {
        self.Owner = World;
        self.Cnt += 1;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        Vector3 org = self.Origin;
        if (toucher.Takedamage != 0)
        {
            if (self.Realowner == toucher)
                self.Dmg *= 0.5f;
            SpawnTouchblood(self, self.Dmg, toucher);
            TDamage(toucher, self, self.Realowner, self.Dmg, self.Projectiledeathtype);
        }
        else if ((self.Cnt >= 3) || (Random() < 0.15f))
            TeGunshot(org);
        else
        {
            self.Dmg *= 0.9f;
            SpamSound(self, ChWeaponSingle, "hipweap/laserric", 1, AttnStatic);
            return;
        }
        PlaySound(self, ChWeaponSingle, "enforcer/enfstop.wav", 1, AttnStatic);
        Delete(self);
    }

    internal static void SpawnMeatSpray(Ent self, Vector3 org, Vector3 vel)
    {
        if (GameType == GametypeTd || GameType == GametypeHorde)
        {
            SendEffect(QuakeEffectId.Meatspray, org, vel, 1);
            return;
        }
        Ent missile = SpawnEntity();
        missile.Owner = self;
        SetMovetype(missile, MovetypeBounce);
        missile.Solid = SolidNot;
        FixedMakeVectors(self.Angles);
        missile.Velocity = vel;
        missile.Velocity = missile.Velocity with { Z = missile.Velocity.Z + 250 + 50 * Random() };
        missile.Avelocity = V(3000, 1000, 2000);
        missile.Nextthink = Time + 1;
        SetThink(missile, Delete);
        SetModel(missile, "progs/zom_gib.mdl");
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, org);
    }

    internal static void SpawnProjectileMeat(Ent source, Vector3 org, float velrnd, float upbase, float uprnd)
    {
        Ent newmis = SpawnEntity();
        newmis.Classname = "item_gib";
        SetMovetype(newmis, MovetypeBounce);
        newmis.Solid = SolidNot;
        SetModel(newmis, "progs/proj_flesh.mdl");
        SetOrigin(newmis, org);
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Velocity = RandomVec() * velrnd;
        newmis.Velocity = newmis.Velocity with { Z = upbase };
        newmis.Avelocity = RandomVec() * 180;
        newmis.Nextthink = Time + 1 + Random() * 3;
        SetThink(newmis, Delete);
    }

    internal static void SpawnProjectileSmoke(Vector3 org, float velrnd, float upbase, float uprnd)
    {
        Ent newmis = SpawnEntity();
        SetMovetype(newmis, MovetypeToss);
        newmis.Solid = SolidNot;
        SetModel(newmis, "progs/proj_smoke.mdl");
        SetOrigin(newmis, org);
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        if (velrnd > 0)
            newmis.Velocity = RandomVec() * velrnd;
        else
            newmis.Velocity = Vector3.Zero;
        newmis.Velocity = newmis.Velocity with { Z = upbase + Random() * uprnd };
        newmis.Nextthink = Time + 1 + Random() * 3;
        SetThink(newmis, Delete);
    }

    internal static void SpawnVelocitySmoke(Vector3 org, Vector3 veldir, float velbase, float velrnd)
    {
        Ent newmis = SpawnEntity();
        SetMovetype(newmis, MovetypeToss);
        newmis.Solid = SolidNot;
        SetModel(newmis, "progs/proj_smoke.mdl");
        SetOrigin(newmis, org);
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        newmis.Velocity = veldir * (velbase + (Random() * velrnd));
        newmis.Nextthink = Time + 1 + Random() * 3;
        SetThink(newmis, Delete);
    }

    internal static void SpawnBlood(Vector3 org, Vector3 vel, float damage, Ent targ)
    {
        float r = Random();
        if (targ.Takedamage != DamageAim || targ.Solid == SolidBsp)
            TeGunshot(org);
        else
        {
            if (targ.Monsterdef is not null && (targ.Monsterdef.Spawnflags & MonsterBit.Metal) != 0)
                Particle(org, vel * 0.1f, 5, damage * 2);
            else
            {
                r = Random();
                if (r < 0.7f)
                    Particle(org, vel * 0.1f, 73, damage * 2);
                else
                {
                    Particle(org, vel * 0.1f, 79, damage * 1);
                    Particle(org, vel * 0.25f, 74, damage * 5);
                    Particle(org, vel * 0.15f, 69, damage * 2);
                }
            }
        }
    }

    internal static void SpawnExplosion(float spriteType, Vector3 org, string explSound)
    {
        if (spriteType == ExplodeSmall)
            SendEffect(QuakeEffectId.Explosion, org, Vector3.Zero, 1);
        else if (spriteType == ExplodeMed)
            SendEffect(QuakeEffectId.Explosion, org, Vector3.Zero, 1);
        else if (spriteType == ExplodeBig)
            SendEffect(QuakeEffectId.Explosion, org, Vector3.Zero, 1);
        else if (spriteType == ExplodePlasmaSmall)
            SendEffect(ParticleEffect("TE_TEI_PLASMAHIT"), org, Vector3.Zero, 1);
        else if (spriteType == ExplodePlasmaMed || spriteType == ExplodePlasmaBig)
            SendEffect(QuakeEffectId.TePlasmabig, org, Vector3.Zero, 1);
        else if (spriteType == ExplodePoisonSmall)
            TeExplosion2(org, 175, 15);
        else if (spriteType == ExplodePoisonMed || spriteType == ExplodePoisonBig)
            SendEffect(QuakeEffectId.TePoisonbig, org, Vector3.Zero, 1);
        else if (spriteType == ExplodeElectSmall || spriteType == ExplodeElectMed || spriteType == ExplodeElectBig)
            SendEffect(ParticleEffect("electro_ballexplode"), org, Vector3.Zero, 1);
        else if (spriteType == ExplodeIceBig)
            SendEffect(ParticleEffect("electro_ballexplode"), org, Vector3.Zero, 1);
        else if (spriteType == ExplodeBurstSmoke)
            SendEffect(QuakeEffectId.TeBsmoke, org, Vector3.Zero, 1);
        else if (spriteType == ExplodeBurstFlame)
            SendEffect(ParticleEffect("explosion_small"), org, Vector3.Zero, 1);
        else if (spriteType == ExplodeBurstPoison)
            SendEffect(ParticleEffect("arc_bolt_explode"), org, Vector3.Zero, 1);
        else
            return;
        Ent newmis = SpawnEntity();
        SetMovetype(newmis, MovetypeNone);
        newmis.Solid = SolidNot;
        SetOrigin(newmis, org);
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        SetThink(newmis, Delete);
        newmis.Nextthink = Time + 4;
        if (explSound.Length != 0)
            PlaySound(newmis, ChWeaponSingle, explSound, 1, AttnNorm);
    }

    internal static void BecomeExplosion(Ent self)
    {
        SetTouch(self, null);
        self.Velocity = Vector3.Zero;
        SetMovetype(self, MovetypeNone);
        self.Solid = SolidNot;
        SetModel(self, "");
        SetSize(self, Vector3.Zero, Vector3.Zero);
        SpawnExplosion(ExplodeSmall, self.Origin, self.Noise);
        self.Nextthink = Time + 0.6f;
        SetThink(self, Delete);
    }

    internal static Vector3 AttackVector(Vector3 attackDir)
    {
        Vector3 retvec = Vector3.Zero;
        retvec = v_forward * attackDir.X;
        retvec = retvec + (v_right * attackDir.Y);
        retvec = retvec + (v_up * attackDir.Z);
        return retvec;
    }

    internal static void SpawnTouchblood(Ent self, float damage, Ent targ)
    {
        Vector3 vel = WallVelocity(self) * 0.2f;
        SpawnBlood(self.Origin + vel * 0.01f, vel, damage, targ);
    }

    internal static Vector3 WallVelocity(Ent self)
    {
        Vector3 vel = Normalize(self.Velocity);
        vel = Normalize(vel + v_up * (Random() - 0.5f) + v_right * (Random() - 0.5f));
        vel = vel + 2 * trace_plane_normal;
        vel = vel * 200;
        return vel;
    }

    internal static void SubSetFade(Ent ent, float vanishTime, float fadingTime)
    {
        if (fadingTime <= 0)
            fadingTime = 0.01f;
        ent.FadeRate = 1 / fadingTime;
        SetThink(ent, SubSetFadeThink);
        ent.Nextthink = vanishTime;
    }

    internal static void SubSetFadeThink(Ent self)
    {
        if (self.Alpha == 0)
            self.Alpha = 1;
        SetThink(self, SubSetFadeThink);
        self.Nextthink = Time;
        self.Alpha -= FrameTime * self.FadeRate;
        if (self.Alpha < 0.01f)
            SubVanishOrRemove(self);
        else
            self.Nextthink = Time;
    }

    internal static Ent LaunchPlasma(Ent self, Vector3 org, Vector3 dir)
    {
        Ent missile = SpawnEntity("plasma");
        missile.Flags = FlProjectile;
        missile.Owner = self;
        missile.Realowner = self;
        SetMovetype(missile, MovetypeFlymissile);
        missile.Solid = SolidBbox;
        missile.Projectiledeathtype = DeathType.Of(QuakeWeaponId.PlasmaGun);
        missile.Clipgroup = self.Clipgroup;
        missile.Velocity = dir * 600;
        missile.Avelocity = V(300, 300, 300);
        missile.Angles = VecToAngles(missile.Velocity);
        SetTouch(missile, PlasmaTouch);
        SetSize(missile, Vector3.Zero, Vector3.Zero);
        SetOrigin(missile, org);
        SetThink(missile, PlasmaLaunch);
        missile.Nextthink = Time + 0.1f;
        Push(Lists.Projectiles, missile);
        return missile;
    }

    internal static void PlasmaTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        if (PointContents(self.Origin) == ContentSky)
        {
            Delete(self);
            return;
        }
        PlaySound(self, ChWeaponSingle, "plasma/explode.wav", 1, AttnNorm);
        if (toucher.Takedamage != 0)
        {
            float damg = 80 + Random() * 20;
            if (IsMonster(self.Realowner))
                damg = 30;
            if (ResistExplosions(toucher))
                damg *= 0.5f;
            if (toucher.ResistCells != 0)
            {
                damg = ResistDamage(toucher, ItCells, damg);
                ResistPlasma(toucher, self.Origin);
            }
            if (damg > 0)
                TDamage(toucher, self, self.Owner, damg, self.Projectiledeathtype);
        }
        float rdmg = 70;
        if (IsMonster(self.Realowner))
            rdmg = 20;
        TRadiusDamage(self, self.Owner, rdmg, self.Projectiledeathtype, toucher);
        TeExplosion2(self.Origin, 244, 3);
        if (IsPlayer(self.Owner) && toucher.Reflectplasma)
        {
            Vector3 org = self.Origin;
            Vector3 dir = Vector3.Zero;
            if (Random() < 0.2f && self.Owner)
                dir = Normalize(self.Owner.Origin - org);
            else
            {
                Vector3 vec = org + RandomVec() * 1000;
                dir = Normalize(vec - org);
            }
            Ent newmis = LaunchPlasma(toucher, org, dir);
            newmis.Projectiledeathtype = self.Projectiledeathtype;
            if (self.CsqcprojectileType != default)
                CsqcProjectile(newmis, true, self.CsqcprojectileType, true);
        }
        Delete(self);
    }

    internal static void PlasmaLaunch(Ent self)
    {
        self.Velocity = Normalize(self.Velocity) * 1250;
        self.Nextthink = Time + 5;
        SetThink(self, Delete);
    }

    internal static void ParticleExplode(Vector3 eOrg, float eQty, float eTime, float pStyle, float eStyle)
    {
        eQty = Rint(eQty);
        if (((int)eStyle & ParticleBurstShockwave) != 0)
        {
            SendEffect(QuakeEffectId.DppBurstshockwave1, eOrg, Vector3.Zero, 1);
        }
        else
        {
            QuakeEffectId dppString;
            if (((int)pStyle & ParticleBurstYellow) != 0)
                dppString = QuakeEffectId.DppBurstparty;
            else if (((int)pStyle & ParticleBurstGreen) != 0)
                dppString = QuakeEffectId.DppBurstpartg;
            else if (((int)pStyle & ParticleBurstRed) != 0)
                dppString = QuakeEffectId.DppBurstpartr;
            else if (((int)pStyle & ParticleBurstBlue) != 0)
                dppString = QuakeEffectId.DppBurstpartb;
            else if (((int)pStyle & ParticleBurstPurple) != 0)
                dppString = QuakeEffectId.DppBurstpartp;
            else
                dppString = QuakeEffectId.DppBurstpartw;
            SendEffect(dppString, eOrg, Vector3.Zero, eQty);
        }
    }

    internal static void FireBullets(Ent self, float shotcount, float damage, Vector3 org, Vector3 dir, Vector3 spread, string deathtype)
    {
        float bulletSpeed = 0f;
        if (IsPlayer(self))
        {
            MakeVectors(self.VAngle);
            bulletSpeed = 2000;
        }
        else
        {
            MakeVectors(self.Angles);
            bulletSpeed = 800 + (Skill * 150);
        }
        Vector3 srcOrigin = org;
        if (!IsPlayer(self))
            srcOrigin.Z = self.Absmin.Z + self.Size.Z * 0.7f;
        TraceLine(srcOrigin, srcOrigin + v_forward, MoveNormal, self);
        srcOrigin = trace_endpos;
        for (int j = 0; j < shotcount; j += 1)
        {
            float varSpeed = Crandom() * 10 + bulletSpeed;
            Vector3 spreadDir = dir + (Crandom() * spread.X) * v_right + (Crandom() * spread.Y) * v_up;
            Ent missile = LaunchSpike(self, srcOrigin, spreadDir);
            missile.Classname = "bullet";
            missile.Velocity = spreadDir * varSpeed;
            missile.Projectiledeathtype = deathtype;
            missile.Dmg = damage;
            CsqcProjectile(missile, true, QuakeProjectileId.Bullet, true);
        }
    }

    internal static void SubVanishOrRemove(Ent ent)
    {
        if (IsPlayer(ent))
        {
            ent.Alpha = -1;
            ent.Effects = 0;
        }
        else
            Delete(ent);
    }

    internal static void SubCopyEntity(Ent srcent, Ent destent)
    {
        destent.Modelindex = srcent.Modelindex;
        destent.Absmin = srcent.Absmin;
        destent.Absmax = srcent.Absmax;
        destent.Ltime = srcent.Ltime;
        SetMovetype(destent, srcent.MoveMovetype);
        destent.Solid = srcent.Solid;
        destent.Origin = srcent.Origin;
        destent.Oldorigin = srcent.Oldorigin;
        destent.Velocity = srcent.Velocity;
        destent.Angles = srcent.Angles;
        destent.Avelocity = srcent.Avelocity;
        destent.Punchangle = srcent.Punchangle;
        destent.Classname = srcent.Classname;
        destent.Model = srcent.Model;
        destent.Frame = srcent.Frame;
        destent.Skin = srcent.Skin;
        destent.Effects = srcent.Effects;
        destent.Mins = srcent.Mins;
        destent.Maxs = srcent.Maxs;
        destent.Size = srcent.Size;
        SetTouch(destent, GetTouch(srcent));
        destent.Use = srcent.Use;
        SetThink(destent, GetThink(srcent));
        destent.Blocked = srcent.Blocked;
        destent.Nextthink = srcent.Nextthink;
        destent.Groundentity = srcent.Groundentity;
        destent.Health = srcent.Health;
        destent.Frags = srcent.Frags;
        destent.Weapon = srcent.Weapon;
        destent.Weaponframe = srcent.Weaponframe;
        destent.AmmoShells = srcent.AmmoShells;
        destent.AmmoNails = srcent.AmmoNails;
        destent.AmmoRockets = srcent.AmmoRockets;
        destent.AmmoCells = srcent.AmmoCells;
        destent.Items = srcent.Items;
        destent.Powerups = srcent.Powerups;
        destent.Takedamage = srcent.Takedamage;
        destent.Chain = srcent.Chain;
        destent.Deadflag = srcent.Deadflag;
        destent.ViewOfs = srcent.ViewOfs;
        destent.Button0 = srcent.Button0;
        destent.Button2 = srcent.Button2;
        destent.Impulse = srcent.Impulse;
        destent.Fixangle = srcent.Fixangle;
        destent.VAngle = srcent.VAngle;
        destent.Netname = srcent.Netname;
        destent.Enemy = srcent.Enemy;
        destent.Flags = srcent.Flags;
        destent.Colormap = srcent.Colormap;
        destent.MaxHealth = srcent.MaxHealth;
        destent.TeleportTime = srcent.TeleportTime;
        destent.Armorvalue = srcent.Armorvalue;
        destent.Waterlevel = srcent.Waterlevel;
        destent.Watertype = srcent.Watertype;
        destent.IdealYaw = srcent.IdealYaw;
        destent.YawSpeed = srcent.YawSpeed;
        destent.Aiment = srcent.Aiment;
        destent.Goalentity = srcent.Goalentity;
        destent.Spawnflags = srcent.Spawnflags;
        destent.Target = srcent.Target;
        destent.Targetname = srcent.Targetname;
        destent.DmgTake = srcent.DmgTake;
        destent.DmgSave = srcent.DmgSave;
        destent.DmgInflictor = srcent.DmgInflictor;
        destent.Owner = srcent.Owner;
        destent.Movedir = srcent.Movedir;
        destent.Message = srcent.Message;
        destent.Sounds = srcent.Sounds;
        destent.Noise = srcent.Noise;
        destent.Noise1 = srcent.Noise1;
        destent.Noise2 = srcent.Noise2;
        destent.Noise3 = srcent.Noise3;
        destent.Map = srcent.Map;
        destent.Worldtype = srcent.Worldtype;
        destent.Killtarget = srcent.Killtarget;
        destent.Style = srcent.Style;
        destent.ThStand = srcent.ThStand;
        destent.ThWalk = srcent.ThWalk;
        destent.ThRun = srcent.ThRun;
        destent.ThMissile = srcent.ThMissile;
        destent.ThMelee = srcent.ThMelee;
        destent.ThPain = srcent.ThPain;
        destent.ThDie = srcent.ThDie;
        destent.Oldenemy = srcent.Oldenemy;
        destent.Speed = srcent.Speed;
        destent.Lefty = srcent.Lefty;
        destent.SearchTime = srcent.SearchTime;
        destent.AttackState = srcent.AttackState;
        destent.Walkframe = srcent.Walkframe;
        destent.AttackFinished = srcent.AttackFinished;
        destent.Attack2Finished = srcent.Attack2Finished;
        destent.PainFinished = srcent.PainFinished;
        destent.InvincibleFinished = srcent.InvincibleFinished;
        destent.InvisibleFinished = srcent.InvisibleFinished;
        destent.SuperDamageFinished = srcent.SuperDamageFinished;
        destent.RadsuitFinished = srcent.RadsuitFinished;
        destent.InvincibleSound = srcent.InvincibleSound;
        destent.InvisibleSound = srcent.InvisibleSound;
        destent.SuperSound = srcent.SuperSound;
        destent.FlySound = srcent.FlySound;
        destent.Axhitme = srcent.Axhitme;
        destent.ShowHostile = srcent.ShowHostile;
        destent.JumpFlag = srcent.JumpFlag;
        destent.SwimFlag = srcent.SwimFlag;
        destent.AirFinished = srcent.AirFinished;
        destent.BubbleCount = srcent.BubbleCount;
        destent.Projectiledeathtype = srcent.Projectiledeathtype;
        destent.Clipgroup = srcent.Clipgroup;
        destent.Mdl = srcent.Mdl;
        destent.Mangle = srcent.Mangle;
        destent.Oldorigin = srcent.Oldorigin;
        destent.TLength = srcent.TLength;
        destent.TWidth = srcent.TWidth;
        destent.Dest = srcent.Dest;
        destent.Dest1 = srcent.Dest1;
        destent.Dest2 = srcent.Dest2;
        destent.Wait = srcent.Wait;
        destent.Delay = srcent.Delay;
        destent.TriggerField = srcent.TriggerField;
        destent.Noise4 = srcent.Noise4;
        destent.Pausetime = srcent.Pausetime;
        destent.Movetarget = srcent.Movetarget;
        destent.Aflag = srcent.Aflag;
        destent.Dmg = srcent.Dmg;
        destent.Cnt = srcent.Cnt;
        destent.Think1 = srcent.Think1;
        destent.Finaldest = srcent.Finaldest;
        destent.Finalangle = srcent.Finalangle;
        destent.Count = srcent.Count;
        destent.Lip = srcent.Lip;
        destent.State = srcent.State;
        destent.Pos1 = srcent.Pos1;
        destent.Pos2 = srcent.Pos2;
        destent.Height = srcent.Height;
        destent.Waitmin = srcent.Waitmin;
        destent.Waitmax = srcent.Waitmax;
        destent.Distance = srcent.Distance;
        destent.Volume = srcent.Volume;
        destent.Gorging = srcent.Gorging;
        destent.Stoleweapon = srcent.Stoleweapon;
        destent.Spawnfunction = srcent.Spawnfunction;
        destent.Spawnthink = srcent.Spawnthink;
        destent.Spawnclassname = srcent.Spawnclassname;
    }

    internal static Ent LaunchFireball(Ent self, Vector3 org, Vector3 dir, float pspeed)
    {
        Ent proj = SpawnEntity("fireball");
        proj.Flags = FlProjectile;
        proj.Owner = self;
        SetMovetype(proj, MovetypeBounce);
        proj.Projectiledeathtype = DeathType.Fireball;
        proj.Clipgroup = self.Clipgroup;
        SetOrigin(proj, org);
        proj.Velocity = dir * pspeed;
        proj.Bouncefactor = 1;
        SetTouch(proj, WFireballTouch);
        SetSize(proj, V(-4, -4, -4), V(4, 4, 4));
        proj.Solid = SolidCorpse;
        proj.Dphitcontentsmask = DpcontentsSolid | DpcontentsBody | DpcontentsCorpse;
        proj.Angles = VecToAngles(proj.Velocity);
        proj.Enemy = self.Enemy;
        SetThink(proj, Delete);
        proj.Nextthink = Time + 10;
        Push(Lists.Projectiles, proj);
        CsqcProjectile(proj, true, QuakeProjectileId.PassiveFireball, true);
        return proj;
    }

    internal static void WFireballTouch(Ent self, Ent toucher)
    {
        if (toucher == self.Owner)
            return;
        bool forceExplode = false;
        if (IsPlayer(self.Owner))
        {
            TraceBox(self.Origin + V(0, 0, 1), self.Mins + V(0, 0, 1), self.Maxs - V(0, 0, 1), self.Origin - V(0, 0, 10), MoveNomonsters, self);
            if (trace_startsolid || !(trace_fraction < 1))
                forceExplode = true;
        }
        if (forceExplode || toucher.Takedamage != 0)
        {
            TRadiusDamage(self, self.Owner, 70, self.Projectiledeathtype, self.Owner);
            TeExplosion2(self.Origin, 228, 5);
            Delete(self);
        }
    }

    internal static Ent SpawnTdeath(Vector3 org, Ent deathOwner)
    {
        Ent death = SpawnEntity();
        death.Classname = "teledeath";
        SetMovetype(death, MovetypeNone);
        death.Solid = SolidTrigger;
        death.Angles = Vector3.Zero;
        Vector3 padding = V(0.1f, 0.1f, 0.1f);
        SetSize(death, deathOwner.Mins - padding, deathOwner.Maxs + padding);
        SetOrigin(death, org);
        SetTouch(death, TdeathTouch);
        death.Nextthink = Time + 0.2f;
        SetThink(death, Delete);
        death.Owner = deathOwner;
        // Whoever already stands there does not touch it by moving.
        foreach (Ent e in InBox(death.Absmin, death.Absmax))
        {
            if (!death || death.Touch is null) break;
            if (e && e != death && e != deathOwner && e.Solid != SolidNot && e.Solid != SolidTrigger && e.Solid != SolidBsp) TdeathTouch(death, e);
        }
        return death;
    }

    internal static void TdeathTouch(Ent self, Ent toucher)
    {
        if (toucher.Classname == "monster_hitbox")
            toucher = toucher.Owner;
        if (toucher == self.Owner)
            return;
        if (GameType == GametypeTd)
            return;
        if ((GameType == GametypeHorde || GameType == GametypeTd || Cvars.GFriendlyfireVirtual) && IsPlayer(toucher))
            return;
        if (AiFoundbreakable(self, toucher, false))
            return;
        Vector3 padding = V(2, 2, 2);
        if (!BoxesOverlap(self.Absmin - padding, self.Absmax + padding, self.Owner.Absmin - padding, self.Owner.Absmax + padding))
        {
            SetTouch(self, null);
            SetThink(self, Delete);
            self.Nextthink = Time;
            return;
        }
        if (IsPlayer(toucher))
        {
            if (StatusActive(QuakeStatusEffectId.Invulnerability, toucher))
                self.Classname = "teledeath2";
            if (!IsPlayer(self.Owner))
            {
                TDamage(self.Owner, self, self, 50000, DeathType.Telefrag);
                return;
            }
        }
        if (IsMonster(toucher) && (toucher.Spawnflags & SpawnNoTfrag) != 0)
            return;
        if (toucher.Health != 0)
            TDamage(toucher, self, self.Owner, 50000, DeathType.Telefrag);
    }

    internal static float SubElevation(Ent self, float theta, Vector3 sorg, Vector3 mdest, float zspeed)
    {
        QuakeMonsterScript? mon = self.Monsterdef;
        Vector3 ofs = Vector3.Zero;
        mdest += V(0, 0, 12);
        if ((mon.Spawnflags & MonsterBit.Undead) == 0)
        {
            Vector3 vec = mdest - sorg;
            float dist = VLen(vec);
            vec = Normalize(vec);
            float sperc = 0.45f + Skill * 0.15f;
            Vector3 eorg = sorg + (vec * (dist * sperc));
            ofs = eorg - sorg;
        }
        else
            ofs = mdest - sorg;
        float az = ofs.Z;
        ofs.Z = 0;
        float ay = VLen(ofs);
        float a = 0.5f * Cvars.SvGravity * ay * ay / (zspeed * zspeed);
        float b = -ay;
        float c = a + az;
        if ((b * b) < (4 * a * c))
            return 30;
        float tanTheta = Tan(theta);
        theta = Atan2(a * tanTheta * tanTheta - c, 2 * a * tanTheta + b);
        while (theta > 90)
            theta -= 180;
        return theta;
    }

    internal static void BecomeMiniBlast(Ent self, float blasttype)
    {
        Ent exp = SpawnEntity();
        exp.Nextthink = Time;
        SetThink(exp, SExplode1);
        if (blasttype == 2)
            SetModel(exp, "progs/s_explode_smoke_64x.spr");
        else
            SetModel(exp, "progs/s_explode_fire_64x.spr");
        SetSize(exp, Vector3.Zero, Vector3.Zero);
        SetOrigin(exp, self.Origin);
        Delete(self);
    }

    internal static Vector3 TubaCalcArc(Vector3 org, Vector3 tgt, float ht)
    {
        float grav = 0f;
        float sdist = 0f;
        float zdist = 0f;
        float vs = 0f;
        float vz = 0f;
        float jumpheight = 0f;
        Vector3 sdir = Vector3.Zero;
        grav = Cvars.SvGravity;
        zdist = tgt.Z - org.Z;
        sdist = VLen(tgt - org - zdist * V(0, 0, 1));
        sdir = Normalize(tgt - org - zdist * V(0, 0, 1));
        jumpheight = Abs(ht);
        if (zdist > 0)
            jumpheight = jumpheight + zdist;
        vz = Sqrt(2 * grav * jumpheight);
        if (ht < 0)
        {
            if (zdist < 0)
                vz = -vz;
        }
        Vector3 solution = Vector3.Zero;
        solution = SolveQuadratic(0.5f * grav, -vz, zdist);
        if (solution.Z == 0)
            solution.Y = solution.X;
        if (zdist == 0)
            solution.X = solution.Y;
        float calcarcFlighttime = 1;
        if (zdist < 0)
        {
            if (ht < 0)
                calcarcFlighttime = solution.Y;
            else
                calcarcFlighttime = solution.Y;
        }
        else
        {
            if (ht < 0)
                calcarcFlighttime = solution.X;
            else
                calcarcFlighttime = solution.Y;
        }
        vs = sdist / calcarcFlighttime;
        return sdir * vs + V(0, 0, 1) * vz;
    }

    /// <summary>The smaller root, the larger root, and whether there are any.</summary>
    private static Vector3 SolveQuadratic(float a, float b, float c)
    {
        if (a == 0f) return b == 0f ? Vector3.Zero : V(-c / b, -c / b, 1);
        float d = b * b - 4f * a * c;
        if (d < 0f) return V(-b / (2f * a), -b / (2f * a), 0);
        float root = Sqrt(d) * MathF.Sign(a);
        return V((-b - root) / (2f * a), (-b + root) / (2f * a), 1);
    }

    internal static void ShockExplosion(Ent self)
    {
        SetMovetype(self, MovetypeNone);
        self.Velocity = Vector3.Zero;
        SetTouch(self, null);
        SetModel(self, "progs/s_plasma.spr");
        SetSize(self, Vector3.Zero, Vector3.Zero);
        self.Solid = SolidNot;
        SPexplode1(self);
    }

    internal static Vector3 QcAim(Ent self, float missilespeed)
    {
        return QcAimFromorg(self, WShotorg(self, WeaponEntity), missilespeed);
    }

    /// <summary>Where a shot has to go to hit what is under the crosshair.</summary>
    internal static Vector3 QcAimFromorg(Ent self, Vector3 org, float missilespeed)
    {
        Vector3 result = v_forward;
        if (!IsPlayer(self) || QuakeWeaponRegistry.DualWielding(self.Host))
            return result;
        TraceLine(self.Origin + self.ViewOfs, self.Origin + self.ViewOfs + result * missilespeed, MoveNomonsters, self);
        return Normalize(trace_endpos - org);
    }

    internal static Vector3 Findbetterlocation(Vector3 org, float mindist)
    {
        Vector3 vec = mindist * V(1, 0, 0);
        float c = 0;
        while (c < 6)
        {
            TraceLine(org, org + vec, 1, World);
            vec = vec * -1;
            if (trace_fraction < 1)
            {
                Vector3 loc = trace_endpos;
                TraceLine(loc, loc + vec, 1, World);
                if (trace_fraction >= 1)
                    org = loc + vec;
            }
            if (((int)c & 1) != 0)
            {
                float h = vec.Y;
                vec.Y = vec.X;
                vec.X = vec.Z;
                vec.Z = h;
            }
            c = c + 1;
        }
        return org;
    }

    internal static void SetMovetypeFollow(Ent ent, Ent e)
    {
        SetMovetype(ent, MovetypeFollow);
        ent.Solid = SolidNot;
        ent.Aiment = e;
        ent.Punchangle = e.Angles;
        ent.ViewOfs = ent.Origin - e.Origin;
        ent.VAngle = ent.Angles - e.Angles;
        ent.AimentClassname = e.Classname;
        ent.AimentDeadflag = e.Deadflag;
        if (IsPlayer(ent.Aiment))
        {
            Ent pl = ent.Aiment;
            ent.ViewOfs = ent.ViewOfs with { X = Bound(pl.Mins.X + 4, ent.ViewOfs.X, pl.Maxs.X - 4) };
            ent.ViewOfs = ent.ViewOfs with { Y = Bound(pl.Mins.Y + 4, ent.ViewOfs.Y, pl.Maxs.Y - 4) };
            ent.ViewOfs = ent.ViewOfs with { Z = Bound(pl.Mins.Z + 4, ent.ViewOfs.Z, pl.Maxs.Z - 4) };
        }
    }

    internal static float ModQ1bspSuperContentsFromNativeContents(float nativecontents)
    {
        switch (nativecontents)
        {
            case ContentEmpty:
                return 0;
            case ContentSolid:
                return DpcontentsSolid | DpcontentsOpaque;
            case ContentWater:
                return DpcontentsWater;
            case ContentSlime:
                return DpcontentsSlime;
            case ContentLava:
                return DpcontentsLava | DpcontentsNodrop;
            case ContentSky:
                return DpcontentsSky | DpcontentsNodrop | DpcontentsOpaque;
        }
        return 0;
    }

    internal static void MultiExplosion(Vector3 loc, float rad, float damage, float dur, float pause, float vol)
    {
        Ent temp = SpawnEntity();
        temp.Origin = loc;
        temp.Dmg = damage;
        temp.Duration = dur;
        temp.Wait = pause;
        temp.Owner = World;
        temp.Absmin = temp.Origin - (rad * V(1, 1, 1));
        temp.Absmax = temp.Origin + (rad * V(1, 1, 1));
        SetThink(temp, MultiExploderFire);
        temp.Nextthink = Time;
        temp.Volume = vol;
    }

    internal static void MultiExploderFire(Ent self)
    {
        self.Nextthink = Time + self.Wait;
        if (self.State == 0)
        {
            self.State = 1;
            self.Duration = Time + self.Duration;
            SubUseTargets(self, self.Enemy, self.Enemy);
        }
        if (Time > self.Duration)
        {
            Delete(self);
            return;
        }
        Ent expl = SpawnEntity();
        expl.Owner = self.Owner;
        expl.Dmg = self.Dmg;
        expl.Origin = expl.Origin with { X = self.Absmin.X + (Random() * (self.Absmax.X - self.Absmin.X)) };
        expl.Origin = expl.Origin with { Y = self.Absmin.Y + (Random() * (self.Absmax.Y - self.Absmin.Y)) };
        expl.Origin = expl.Origin with { Z = self.Absmin.Z + (Random() * (self.Absmax.Z - self.Absmin.Z)) };
        PlaySound(expl, ChTriggerSingle, "misc/shortexp.wav", self.Volume, self.Speed);
        TRadiusDamage(expl, self.Owner, self.Dmg, DeathType.Trap, World);
        if ((self.Spawnflags & UseParticles) != 0)
            SendEffect(QuakeEffectId.Explosion, expl.Origin, Vector3.Zero, 1);
        BecomeExplosion(expl);
    }

    internal static void SubFreeze(Ent self)
    {
        self.Storednextthink = self.Nextthink;
        self.Storedthink = GetThink(self);
        self.Nextthink = 0;
        SetThink(self, null);
        self.IsFrozen = true;
    }

    internal static void SubUnfreeze(Ent self)
    {
        self.Nextthink = self.Storednextthink;
        SetThink(self, self.Storedthink);
        self.Storednextthink = -1;
        self.Storedthink = null;
        self.IsFrozen = false;
    }

    internal static void SubUnfreezeUse(Ent self, Ent actor, Ent trigger) { SubUnfreeze(self); }

    internal static float DeathSpecialType(Ent targ, Ent inflictor, Ent attacker, string deathtype)
    {
        float killedType = KilledNormal;
        if (!inflictor && !attacker)
        {
            if (targ.Gibhealth != 0 && targ.Health < targ.Gibhealth)
                killedType = KilledGibbed;
            return killedType;
        }
        if (inflictor.Classname == "impaler")
        {
            if (IsPlayer(targ))
                killedType = KilledImpaled;
            else
                killedType = KilledGibbed;
        }
        else if (DeathIsWeapon(deathtype, QuakeWeaponId.Invoker))
            killedType = KilledInvoked;
        else if (DeathIsWeapon(deathtype, QuakeWeaponId.Lightme) || DeathIsWeapon(deathtype, QuakeWeaponId.Lightning))
            killedType = KilledZapped;
        else if (targ.Gibhealth != 0 && targ.Health < targ.Gibhealth)
            killedType = KilledGibbed;
        if (attacker.MChampion == "Doom")
            killedType = KilledGibbed;
        else if (DeathIs(deathtype, DeathType.GoatBonk))
            killedType = KilledHappy;
        if (DeathIs(deathtype, DeathType.Swallow))
            killedType = KilledSwallowed;
        else if (inflictor.Classname == "cauldron")
            killedType = KilledGibbed;
        if ((GameType == GametypeTd || GameType == GametypeHorde) && killedType == KilledGibbed)
            killedType = KilledSimplegib;
        return killedType;
    }

    internal static void DeathSpecialHandle(Ent targ, Ent attacker, float killedType)
    {
        if (killedType == KilledNormal)
            return;
        targ.Phase = QuakeMonsterState.Gib;
        SetThink(targ, SubVanishOrRemove);
        targ.Nextthink = Time;
        targ.Solid = SolidNot;
        targ.Takedamage = DamageNo;
        SetTouch(targ, null);
        targ.Velocity = Vector3.Zero;
        switch ((int)killedType)
        {
            case KilledInvoked:
                FxInvoked(targ);
                break;
            case KilledHappy:
                HappyDeath(targ);
                break;
            case KilledZapped:
                ZappyDeath(targ);
                break;
            case KilledSwallowed:
                Swallow(targ);
                break;
            case KilledImpaled:
            case KilledSimplegib:
                SimpleGib(targ);
                break;
        }
    }

    internal static void FxInvoked(Ent targ)
    {
        Ent e = SpawnEntity("invokedeffect");
        SetModel(e, targ.Model);
        e.Frame = targ.Frame;
        SetOrigin(e, targ.Origin);
        e.Angles = targ.Angles;
        e.Skin = targ.Skin;
        e.Scale = targ.Scale;
        SetSize(e, targ.Mins, targ.Maxs);
        LinkVisual(e, "invokedentity");
        e.Scale2 = 0.1f;
        FadeOut(e, 0f, 1f);
    }

    /// <summary>Somebody other than a player runs out of health.</summary>
    internal static void Killed(Ent targ, Ent inflictor, Ent attacker, string deathtype)
    {
        bool monster = IsMonster(targ);
        if (monster && targ.Sprite)
            Delete(targ.Sprite);
        StatusClear(targ);
        if (targ.Charmed)
            targ.Effects &= ~EfDimlight;
        targ.Effects &= ~EfBrightfield;
        if (!monster && (targ.MoveMovetype == MovetypePush || targ.MoveMovetype == MovetypeNone))
        {
            if (targ.Classname == "misc_explobox" || targ.Classname == "misc_explobox2")
                targ.Enemy = attacker;
            targ.ThDie?.Invoke(targ, inflictor, attacker, deathtype);
            return;
        }
        if (targ.Damagedbycontents)
            Remove(Lists.Damagedbycontents, targ);
        targ.Damagedbycontents = false;
        targ.Enemy = attacker;
        if (inflictor.Classname == "cauldron")
            inflictor.Count += (targ.Monsterdef.Spawnflags & MonsterBit.Boss) != 0 ? 10 : 1;
        bool clone = (targ.Flags & FlClone) != 0;
        if (monster)
        {
            // The waves of the Horde do not count zombies, which get up again.
            bool counts = !clone && !targ.Charmed && !(GameType == GametypeHorde && (targ.Monsterdef.Spawnflags & MonsterBit.Undead) != 0);
            if (counts)
                MonstersKilled += 1;
            if ((targ.Flags & FlMinion) != 0)
                UpdateMinioncount(targ.Owner, -1);
            if (IsPlayer(attacker) && !clone && !targ.Charmed)
                Game.AddFrags(attacker.Host, 1);
            foreach (Ent it in MonsterEnts())
                if (it.Owner == targ && (it.Flags & FlMinion) != 0)
                    it.Owner = World;
        }
        if (attacker.Classname is "buzzsaw" or "Vengeance" or "pendulum")
            targ.Health = -99;
        targ.Gravity = 1f;
        targ.Takedamage = DamageNo;
        SetTouch(targ, null);
        targ.Use = null;
        targ.Flags &= ~(FlFly | FlSwim);
        if (targ.Deathtarget.Length != 0 && Named(targ.Deathtarget).Count != 0)
            targ.Target = targ.Deathtarget;
        if (monster)
            MonsterDied?.Invoke(targ.Host, attacker.HostOrNull, deathtype);
        SubUseTargets(targ, attacker, World);
        if (targ)
        {
            targ.Phase = QuakeMonsterState.Death;
            targ.ThDie?.Invoke(targ, inflictor, attacker, deathtype);
            targ.Category = "";
        }
    }

    internal static void LightningDamage(Vector3 p1, Vector3 p2, Ent from, float damage, string deathtype)
    {
        Vector3 f = p2 - p1;
        f = Vec3(0 - f.Y, f.X, 0) * 16;
        float ldmg = damage;
        Ent attacker = ((IsMonster(from.Owner) || IsPlayer(from.Owner)) ? from.Owner : from);
        TraceLine(p1, p2, 0, from);
        Ent e1 = trace_ent;
        if (trace_ent.Takedamage != 0 && !StatusActive(QuakeStatusEffectId.Wetsuit, trace_ent))
        {
            if (AiImmunebreakable(from, trace_ent))
            {
                if (from.LightningTimer < Time)
                {
                    from.LightningTimer = Time + 0.3f;
                    SpawnExplosion(ExplodeBurstSmoke, trace_endpos, "");
                }
                SpawnProjectileSmoke(trace_endpos, 200, 50, 150);
                ldmg = 0;
            }
            else if (trace_ent.ResistCells != 0)
            {
                ldmg = ResistDamage(trace_ent, ItCells, damage);
                ResistLightning(trace_ent, trace_endpos);
            }
            else if (trace_ent.Takedamage == DamageAim)
                Particle(trace_endpos, V(0, 0, 100), 225, ldmg * 4);
            if (trace_ent.MagicBubble)
                ldmg *= 0.5f;
            if (ldmg > 0)
                TDamage(trace_ent, from, from, ldmg, deathtype);
            if (IsPlayer(from))
            {
                if (IsPlayer(trace_ent) && !(Coop && trace_ent != from))
                    trace_ent.Velocity = trace_ent.Velocity with { Z = trace_ent.Velocity.Z + 400 };
            }
            if (trace_ent.Reflectlightning || trace_ent.MagicBubble)
                LightningReflection(trace_endpos, trace_ent, ldmg * 0.5f, deathtype);
        }
        ldmg = damage;
        TraceLine(p1 + f, p2 + f, 0, from);
        Ent e2 = trace_ent;
        if (trace_ent != e1 && trace_ent.Takedamage != 0 && !StatusActive(QuakeStatusEffectId.Wetsuit, trace_ent))
        {
            if (AiImmunebreakable(from, trace_ent))
            {
                if (from.LightningTimer < Time)
                {
                    from.LightningTimer = Time + 0.3f;
                    SpawnExplosion(ExplodeBurstSmoke, trace_endpos, "");
                }
                SpawnProjectileSmoke(trace_endpos, 200, 50, 150);
                ldmg = 0;
            }
            else if (trace_ent.ResistCells != 0)
            {
                ldmg = ResistDamage(trace_ent, ItCells, damage);
                ResistLightning(trace_ent, trace_endpos);
            }
            else if (trace_ent.Takedamage == DamageAim)
                Particle(trace_endpos, V(0, 0, 100), 225, ldmg * 4);
            if (trace_ent.MagicBubble)
                ldmg *= 0.5f;
            if (ldmg > 0)
                TDamage(trace_ent, from, attacker, ldmg, deathtype);
            if (trace_ent.Reflectlightning || trace_ent.MagicBubble)
                LightningReflection(trace_endpos, trace_ent, ldmg * 0.5f, deathtype);
        }
        ldmg = damage;
        TraceLine(p1 - f, p2 - f, 0, from);
        if (trace_ent != e1 && trace_ent != e2 && trace_ent.Takedamage != 0 && !StatusActive(QuakeStatusEffectId.Wetsuit, trace_ent))
        {
            if (AiImmunebreakable(from, trace_ent))
            {
                if (from.LightningTimer < Time)
                {
                    from.LightningTimer = Time + 0.3f;
                    SpawnExplosion(ExplodeBurstSmoke, trace_endpos, "");
                }
                SpawnProjectileSmoke(trace_endpos, 200, 50, 150);
                ldmg = 0;
            }
            else if (trace_ent.ResistCells != 0)
            {
                ldmg = ResistDamage(trace_ent, ItCells, damage);
                ResistLightning(trace_ent, trace_endpos);
            }
            else if (trace_ent.Takedamage == DamageAim)
                Particle(trace_endpos, V(0, 0, 100), 225, ldmg * 4);
            if (trace_ent.MagicBubble)
                ldmg *= 0.5f;
            if (ldmg > 0)
                TDamage(trace_ent, from, attacker, ldmg, deathtype);
            if (trace_ent.Reflectlightning || trace_ent.MagicBubble)
                LightningReflection(trace_endpos, trace_ent, ldmg * 0.5f, deathtype);
        }
    }

    internal static void StickSpike(Ent self, Vector3 org, Vector3 dir)
    {
        Ent newmis = SpawnEntity();
        newmis.Classname = "bio_explosion";
        newmis.Owner = self.Owner;
        newmis.Realowner = self.Realowner;
        newmis.Projectiledeathtype = self.Projectiledeathtype;
        newmis.Clipgroup = self.Clipgroup;
        SetMovetype(newmis, MovetypeNone);
        newmis.Solid = SolidNot;
        newmis.Angles = VecToAngles(dir);
        Vector3 facing = (-8) * Normalize(dir);
        Vector3 neworg = org + facing;
        newmis.Nextthink = Time + 1;
        SetThink(newmis, BionicExplode);
        SetModel(newmis, "progs/bone_shard.mdl");
        SetSize(newmis, Vector3.Zero, Vector3.Zero);
        SetOrigin(newmis, neworg);
        newmis.Avelocity = Vector3.Zero;
        newmis.Velocity = Vector3.Zero;
    }

    internal static void MermaidBubbleSpawnbubbles(Ent self, float numbubbles)
    {
        Vector3 org = Findbetterlocation(self.Origin, 8);
        for (int j = 0; j < numbubbles; j += 1)
        {
            Ent bubble = SpawnEntity("bubble");
            SetModel(bubble, "progs/s_bubble.spr");
            SetOrigin(bubble, org);
            SetMovetype(bubble, MovetypeNoclip);
            bubble.Solid = SolidNot;
            bubble.Velocity = V(0, 0, 15);
            bubble.Nextthink = Time + (Random() * 0.5f);
            SetThink(bubble, BubbleBob);
            bubble.Frame = 0;
            bubble.Cnt = 0;
            SetSize(bubble, V(-8, -8, -8), V(8, 8, 8));
        }
    }

    internal static void ModeleffectSpawn(string m, float s, float f, Vector3 o, Vector3 v, Vector3 ang, Vector3 angv, float s0, float s2, float a, float t1, float t2)
    {
        Ent e = SpawnEntity("modeleffect");
        SetModel(e, m);
        e.Frame = f;
        SetOrigin(e, o);
        e.Velocity = v;
        e.Angles = ang;
        e.Avelocity = angv;
        e.Alpha = a;
        e.TeleportTime = t1;
        e.FadeTime = t2;
        e.Skin = s;
        // A model without a known size counts as a cube of the usual size.
        float reach = Max(-e.Mins.X, -e.Mins.Y, -e.Mins.Z, e.Maxs.X, e.Maxs.Y, e.Maxs.Z);
        if (reach <= 0f)
            reach = 32f;
        if (s0 >= 0)
            e.Scale = s0 / reach;
        else
            e.Scale = -s0;
        if (s2 >= 0)
            e.Scale2 = s2 / reach;
        else
            e.Scale2 = -s2;
        float sz = Max(e.Scale, e.Scale2);
        SetSize(e, e.Mins * sz, e.Maxs * sz);
        LinkVisual(e, "modeleffectentity");
        FadeOut(e, t1, t2);
    }

    /// <summary>A picture of a model that grows or shrinks to <c>Scale2</c> and fades away.</summary>
    private static void FadeOut(Ent e, float grow, float fade)
    {
        float started = Time, alpha = e.Alpha == 0f ? 1f : e.Alpha, from = e.Scale == 0f ? 1f : e.Scale;
        SetThink(e, Step);
        e.Nextthink = Time;

        void Step(Ent self)
        {
            float age = Time - started;
            if (age >= grow + fade)
            {
                Delete(self);
                return;
            }
            float share = age / Max(grow + fade, 0.01f);
            self.Scale = Max(from + (self.Scale2 - from) * share, 0.01f);
            self.Alpha = age <= grow ? alpha : Max(alpha * (1f - (age - grow) / Max(fade, 0.01f)), 0.01f);
            self.Nextthink = Time;
        }
    }

    internal static void ScreenshakeOneshot(Ent source, float attack, float sustain, float release, float str)
        => Triggers?.Shake(attack + sustain + release, str, "");

    /// <summary>Makes <paramref name="to"/> a second <paramref name="from"/>.</summary>
    internal static void CopyEntity(Ent from, Ent to)
    {
        SubCopyEntity(from, to);
        to.Monsterdef = from.Monsterdef;
        to.Classname = from.Classname;
        to.Targetname = from.Targetname;
        to.Target = from.Target;
        to.Target2 = from.Target2;
        to.Target3 = from.Target3;
        to.Target4 = from.Target4;
        to.Deathtarget = from.Deathtarget;
        to.Spawnflags = from.Spawnflags;
        to.Flags = from.Flags;
    }
}
