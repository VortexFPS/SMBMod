using System.Numerics;
using SMBMod.Server.StatusEffects;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Gameplay.Damage;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Weapons;

/// <summary>Forward, right and up of a view or model (QuakeC <c>makevectors</c>).</summary>
public readonly record struct Axes(Vector3 F, Vector3 R, Vector3 U)
{
    public static Axes From(Vector3 angles)
    {
        QMath.AngleVectors(angles, out Vector3 f, out Vector3 r, out Vector3 u);
        return new Axes(f, r, u);
    }
}

/// <summary>
/// The server/weapons.qc, server/combat.qc and server/explosions.qc helpers every weapon is written with, on top of the
/// host's engine services.
/// </summary>
public static class Qc
{
    public const int ContentsSolid = 0x1, ContentsWater = 0x10, ContentsSlime = 0x20, ContentsLava = 0x40, ContentsSky = 0x80,
        ContentsBody = 0x02000000, ContentsCorpse = 0x20000000, ContentsLiquid = ContentsWater | ContentsSlime | ContentsLava;

    public const float ParryTime = 0.333f;

    public static float Time => Api.Clock.Time;
    public static float FrameTime => Api.Clock.FrameTime;

    /// <summary>QuakeC <c>random()</c>.</summary>
    public static float Random() => Prandom.Float();
    /// <summary>QuakeC <c>crandom()</c>: -1 to 1.</summary>
    public static float Crandom() => 2f * (Prandom.Float() - 0.5f);
    public static Vector3 RandomVec() => Prandom.Vec();
    /// <summary>A whole number from 0 up to, not including, <paramref name="count"/>.</summary>
    public static int RandomInt(int count) => Math.Min(count - 1, (int)(Prandom.Float() * count));

    // ---- who is who -------------------------------------------------------------------------------------------------

    public static bool IsPlayer(Entity? e) => e is not null && (e.Flags & EntFlags.Client) != 0;
    public static bool IsMonster(Entity? e) => e is not null && (e.Flags & EntFlags.Monster) != 0;
    public static bool IsAlive(Entity e) => !e.IsFreed && e.DeadState == DeadFlag.No && Health(e) > 0f;
    public static bool IsUndead(Entity e) => (e.Smb().Traits & TargetTraits.Undead) != 0;
    public static bool Damageable(Entity? e) => e is { IsFreed: false } && e.TakeDamage != DamageMode.No;
    public static float Health(Entity e) => e.GetResource(ResourceType.Health);
    public static Vector3 Center(Entity e) => (e.AbsMin + e.AbsMax) * 0.5f;
    public static bool HasEffect(Entity? e, QuakeStatusEffectId id) => e is not null && StatusEffectManager.IsActive(e, id);
    public static bool HasPassive(Entity e, QuakePassive passive) => (e.Smb().Passives & passive) != 0;
    public static bool MageArmor(Entity e) => e.Smb().Armor == QuakeArmor.Mage && e.GetResource(ResourceType.Armor) > 0f;

    public static bool ResistsExplosions(Entity e)
        => (e.Smb().Traits & TargetTraits.ExplosionResistant) != 0 && !HasEffect(e, QuakeStatusEffectId.Corrosion);

    /// <summary><c>Resist_Damage</c>: a monster's resistance to one kind of ammunition; corrosion removes it.</summary>
    public static float Resist(Entity e, QuakeAmmo kind, float damage)
    {
        SmbState s = e.Smb();
        float resist = kind switch
        {
            QuakeAmmo.Shells => s.ResistShells, QuakeAmmo.Nails => s.ResistNails,
            QuakeAmmo.Rockets => s.ResistRockets, QuakeAmmo.Cells => s.ResistCells, _ => 0f,
        };
        return resist == 0f || HasEffect(e, QuakeStatusEffectId.Corrosion) ? damage : damage * (1f - resist);
    }

    /// <summary><c>Damage_ValidTarget</c>: no player against player in cooperative play, and charmed monsters are friends.</summary>
    public static bool ValidTarget(Entity target, Entity? attacker)
    {
        if (attacker is null || target == attacker) return true;
        if (SmbRules.Coop && !SmbRules.Dodgeball && IsPlayer(target) && IsPlayer(attacker)) return false;
        SmbState t = target.Smb(), a = attacker.Smb();
        if ((t.Traits & TargetTraits.Decoy) != 0) return false;
        if (t.Charmer is { } master)
            return master != attacker && master != a.Charmer && !(SmbRules.Coop && IsPlayer(master));
        if (a.Charmer is { } own)
            return own != target && !(SmbRules.Coop && IsPlayer(own) && IsPlayer(target));
        return true;
    }

    // ---- aiming and tracing -----------------------------------------------------------------------------------------

    public static Vector3 ViewAngles(Entity e) => IsPlayer(e) && e.ViewAngles != Vector3.Zero ? e.ViewAngles : e.Angles;
    public static Axes View(Entity e) => Axes.From(ViewAngles(e));

    public static TraceResult Trace(Vector3 from, Vector3 to, Entity? ignore, MoveFilter filter = MoveFilter.Normal)
        => Api.Trace.Trace(from, Vector3.Zero, Vector3.Zero, to, filter, ignore);

    public static bool Hit(in TraceResult trace) => trace.Fraction < 1f;
    public static int Contents(Vector3 point) => Api.Trace.PointContents(point);
    public static bool InSky(Vector3 point) => (Contents(point) & ContentsSky) != 0;
    public static bool InLava(Entity e) => (Contents(e.Origin - new Vector3(0f, 0f, 23f)) & ContentsLava) != 0;
    public static bool InLiquid(Vector3 point) => (Contents(point) & ContentsLiquid) != 0;

    /// <summary><c>W_Shotorg</c>: where a shot leaves the gun, pulled back so it never starts inside a wall.</summary>
    public static Vector3 ShotOrigin(Entity shooter, in Axes v, float side = 0f)
    {
        bool player = IsPlayer(shooter);
        Vector3 org = shooter.Origin + (player ? shooter.ViewOfs - new Vector3(0f, 0f, 8f) : new Vector3(0f, 0f, 16f));
        Vector3 offset = v.R * side + (player ? v.F * -12f : Vector3.Zero);
        org = Trace(org, org + offset, shooter).EndPos;
        return Trace(org, org + v.F * 13f, shooter).EndPos - v.F;
    }

    /// <summary><c>qc_aim</c>: from the gun to what the crosshair is on.</summary>
    public static Vector3 Aim(Entity shooter, in Axes v, Vector3 org, float speed)
    {
        if (!IsPlayer(shooter)) return v.F;
        Vector3 eye = shooter.Origin + shooter.ViewOfs;
        Vector3 end = Trace(eye, eye + v.F * MathF.Max(speed, 1f), shooter, MoveFilter.NoMonsters).EndPos;
        Vector3 dir = end - org;
        return dir.LengthSquared() < 1f || Vector3.Dot(dir, v.F) <= 0f ? v.F : Vector3.Normalize(dir);
    }

    /// <summary><c>CanDamage</c>: can an explosion here reach the target.</summary>
    public static bool CanDamage(Entity target, Vector3 from, Entity? ignore)
    {
        if (!Damageable(target)) return false;
        Vector3 to = Center(target);
        TraceResult first = Trace(from, to, ignore, MoveFilter.NoMonsters);
        if (first.Fraction >= 1f || first.Ent == target) return true;
        if (target.MoveType == MoveType.Push) return false;
        for (int i = 0; i < 4; i++)
        {
            Vector3 corner = new((i & 1) == 0 ? 15f : -15f, (i & 2) == 0 ? 15f : -15f, 0f);
            if (Trace(from, to + corner, ignore, MoveFilter.NoMonsters).Fraction >= 1f) return true;
        }
        return false;
    }

    /// <summary><c>findbetterlocation</c>: a point at least this far from the walls, for effects.</summary>
    public static Vector3 BetterLocation(Vector3 org, float distance)
    {
        Vector3 vec = new(distance, 0f, 0f);
        for (int c = 0; c < 6; c++)
        {
            TraceResult t = Trace(org, org + vec, null, MoveFilter.NoMonsters);
            vec = -vec;
            if (t.Fraction < 1f && Trace(t.EndPos, t.EndPos + vec, null, MoveFilter.NoMonsters).Fraction >= 1f) org = t.EndPos + vec;
            if ((c & 1) != 0) vec = new Vector3(vec.Y, vec.Z, vec.X);
        }
        return org;
    }

    /// <summary>
    /// Every player edict, spectators and the dead included. The host keeps players out of <c>Api.Entities.All</c>, which
    /// lists everything else.
    /// </summary>
    public static List<Entity> Players()
    {
        List<Entity> found = [];
        Api.Entities.FindByClass("player", found);
        return found;
    }

    public static List<Entity> InRadius(Vector3 org, float radius)
    {
        List<Entity> found = [];
        Api.Entities.FindInRadius(org, radius, found);
        return found;
    }

    /// <summary><c>W_PickNearbyTarget</c>: the closest enemy in sight, optionally only in front of <paramref name="forward"/>.</summary>
    public static Entity? NearbyTarget(Entity from, Entity? attacker, float range, Vector3? forward = null, bool any = false,
        bool hitUndead = false, Func<Entity, bool>? skip = null)
    {
        Entity? best = null;
        float bestDistance = 0f;
        object? group = from.Smb().ClipGroup;
        foreach (Entity it in InRadius(from.Origin, range))
        {
            if (it == attacker || it == from || !Damageable(it) || (it.Flags & EntFlags.NoTarget) != 0) continue;
            if (!IsPlayer(it) && !IsMonster(it) && !(any && it.ClassName != "door")) continue;
            SmbState s = it.Smb();
            if (group is not null && s.ClipGroup == group || s.Charmer is not null) continue;
            if ((s.Traits & TargetTraits.Undead) != 0 && !hitUndead || !ValidTarget(it, attacker) || skip?.Invoke(it) == true) continue;
            Vector3 to = Center(it);
            TraceResult t = Trace(from.Origin, to, from, MoveFilter.NoMonsters);
            if (t.InOpen && t.InWater || t.Fraction < 1f && t.Ent != it) continue;
            float distance = (to - from.Origin).LengthSquared();
            if (best is not null && distance >= bestDistance) continue;
            if (forward is { } f && Vector3.Dot(QMath.Normalize(to - from.Origin), f) <= 0.66f) continue;
            best = it;
            bestDistance = distance;
        }
        return best;
    }

    // ---- damage -----------------------------------------------------------------------------------------------------

    public static string DeathTypeOf(QuakeWeaponId id) => DeathTypes.FromWeapon(QuakeWeaponRegistry.HostName(id));

    /// <summary>The weapon a death type belongs to, or None.</summary>
    public static QuakeWeaponId WeaponOf(string? deathType)
        => DeathTypes.IsWeapon(deathType) ? QuakeWeaponRegistry.FromHostName(DeathTypes.WeaponNetNameOf(deathType)) : QuakeWeaponId.None;

    /// <summary>
    /// <c>T_Damage</c>. The modifiers (quad, shields, armour and so on) are applied by <see cref="QuakeDamageRules"/> inside
    /// the host's damage pipeline, so they also work for damage that does not come from a weapon.
    /// </summary>
    public static float Damage(Entity target, Entity? inflictor, Entity? attacker, float damage, string deathType)
    {
        if (!Damageable(target) || damage <= 0f || !ValidTarget(target, attacker)) return 0f;
        bool alive = IsAlive(target);
        float dealt = Combat.Damage(target, inflictor, attacker, damage, deathType, inflictor is null ? target.Origin : Center(inflictor), Vector3.Zero);
        if (alive && !IsAlive(target)) QuakeDamageRules.OnKilled(target, attacker, deathType);
        return dealt;
    }

    /// <summary>
    /// <c>T_RadiusDamage</c>: full damage at the centre, half a point less per unit, half for whoever fired it. Returns how
    /// many were hit.
    /// </summary>
    public static int RadiusDamage(Entity inflictor, Entity? attacker, float damage, string deathType, Entity? ignore = null,
        float radius = 0f, bool onlyInLiquid = false)
    {
        if (radius <= 0f) radius = damage + 40f;
        object? group = inflictor.Smb().ClipGroup;
        bool bfg = WeaponOf(deathType) == QuakeWeaponId.Bfg;
        int hits = 0;
        foreach (Entity it in InRadius(inflictor.Origin, radius))
        {
            // Someone who sets off a blast in person (lightning under water) is hurt by it too.
            if (it == ignore || it == inflictor && it != attacker || !Damageable(it)) continue;
            SmbState s = it.Smb();
            if (group is not null && s.ClipGroup == group && it != attacker) continue;
            if (onlyInLiquid && !InLiquid(it.Origin)) continue;
            float points = MathF.Max(0f, 0.5f * (inflictor.Origin - Center(it)).Length());
            points = damage - points;
            if (it == attacker) points *= 0.5f;
            if (points <= 0f || !CanDamage(it, inflictor.Origin, inflictor)) continue;
            if (!bfg && ResistsExplosions(it)) points *= 0.5f;
            if ((s.Traits & TargetTraits.Undead) != 0 && points > Health(it) * 0.25f) points = 120f;
            Damage(it, inflictor, attacker, points, deathType);
            hits++;
        }
        return hits;
    }

    /// <summary>Damage and knock away everything around a point (<c>ai_shockwave_fromsource</c>).</summary>
    public static void Shockwave(Entity source, Entity attacker, Vector3 offset, float damage, float radius, float forward, float up,
        string deathType, string sound)
    {
        Sound(source, SoundChannel.ShotsAuto, sound);
        Axes v = Axes.From(source.Angles);
        Vector3 impact = source.Origin + v.F * offset.X + v.R * offset.Y + v.U * offset.Z;
        foreach (Entity it in InRadius(impact, radius))
        {
            if (it == source || it == attacker || !IsPlayer(it) && !IsMonster(it) || !ValidTarget(it, attacker)) continue;
            if ((it.Smb().Traits & TargetTraits.Boss) != 0 || !it.OnGround || MathF.Abs(it.Origin.Z - impact.Z) >= 128f) continue;
            float share = 1f - (it.Origin - impact).Length() / radius;
            if (MathF.Round(damage * share) > 0f) Damage(it, source, attacker, damage * share, deathType);
            if (IsMonster(it)) share *= 0.75f;
            it.Velocity += v.F * (forward * share) + v.U * (up * share);
            LeaveGround(it);
        }
        Entity ring = Spawn("shockwave", impact);
        Api.Entities.SetModel(ring, "progs/ring_shockwave.mdl");
        RemoveAfter(ring, 0.7f);
    }

    /// <summary><c>LightningDamage</c>: three parallel lines, every target hit once.</summary>
    public static void LightningDamage(Vector3 from, Vector3 to, Entity source, Entity attacker, float damage, string deathType)
    {
        Vector3 side = QMath.Normalize(to - from);
        side = new Vector3(-side.Y, side.X, 0f) * 16f;
        Entity? first = null, second = null;
        for (int i = 0; i < 3; i++)
        {
            Vector3 shift = i == 0 ? Vector3.Zero : i == 1 ? side : -side;
            Entity? hit = Trace(from + shift, to + shift, source).Ent;
            if (hit is null || hit == first || hit == second || !Damageable(hit) || HasEffect(hit, QuakeStatusEffectId.Wetsuit)) continue;
            Damage(hit, source, attacker, Resist(hit, QuakeAmmo.Cells, damage), deathType);
            if (i == 0)
            {
                first = hit;
                if (IsPlayer(attacker) && IsPlayer(hit) && ValidTarget(hit, attacker)) hit.Velocity.Z += 400f;
            }
            else second = hit;
        }
    }

    /// <summary><c>T_Heal</c>: false when nothing was healed.</summary>
    public static bool Heal(Entity target, float amount, bool ignoreMax)
    {
        float health = Health(target);
        float max = target.MaxHealth > 0f ? target.MaxHealth : 100f;
        if (health <= 0f || !ignoreMax && health >= max || Shop.QuakeChallenges.Active(Shop.QuakeChallenge.OneHealth)) return false;
        float healed = health + MathF.Ceiling(amount);
        if (!ignoreMax) healed = MathF.Min(healed, max);
        healed = MathF.Min(healed, MathF.Max(250f, max));
        if (healed <= health) return false;
        target.SetResourceExplicit(ResourceType.Health, healed);
        return true;
    }

    public static void LeaveGround(Entity e)
    {
        e.Flags &= ~EntFlags.OnGround;
        e.GroundEntity = null;
    }

    // ---- ammunition -------------------------------------------------------------------------------------------------

    public static float Ammo(Entity e, QuakeAmmo kind)
    {
        SmbState s = e.Smb();
        return kind switch
        {
            QuakeAmmo.Shells => e.GetResource(ResourceType.Shells),
            QuakeAmmo.Nails => e.GetResource(ResourceType.Bullets),
            QuakeAmmo.Rockets => e.GetResource(ResourceType.Rockets),
            QuakeAmmo.Cells => e.GetResource(ResourceType.Cells),
            QuakeAmmo.LavaNails => s.LavaNails,
            QuakeAmmo.Plasma => s.PlasmaAmmo,
            QuakeAmmo.MultiRockets => s.MultiRockets,
            QuakeAmmo.Drills => s.Drills,
            _ => 0f,
        };
    }

    public static void SetAmmo(Entity e, QuakeAmmo kind, float amount)
    {
        amount = MathF.Max(0f, amount);
        SmbState s = e.Smb();
        switch (kind)
        {
            case QuakeAmmo.Shells: e.SetResourceExplicit(ResourceType.Shells, amount); break;
            case QuakeAmmo.Nails: e.SetResourceExplicit(ResourceType.Bullets, amount); break;
            case QuakeAmmo.Rockets: e.SetResourceExplicit(ResourceType.Rockets, amount); break;
            case QuakeAmmo.Cells: e.SetResourceExplicit(ResourceType.Cells, amount); break;
            case QuakeAmmo.LavaNails: s.LavaNails = amount; break;
            case QuakeAmmo.Plasma: s.PlasmaAmmo = amount; break;
            case QuakeAmmo.MultiRockets: s.MultiRockets = amount; break;
            case QuakeAmmo.Drills: s.Drills = amount; break;
        }
    }

    /// <summary>Adds ammunition up to the player's limit; false when already full.</summary>
    public static bool GiveAmmo(Entity e, QuakeAmmo kind, float amount)
    {
        if (kind == QuakeAmmo.None || amount <= 0f) return false;
        float limit = QuakeItems.AmmoLimit(kind, HasPassive(e, QuakePassive.AmmoPouch)), have = Ammo(e, kind);
        if (have >= limit) return false;
        SetAmmo(e, kind, MathF.Min(limit, have + amount));
        return true;
    }

    /// <summary><c>W_TakeAmmo</c>: free while the player is a sharpshooter.</summary>
    public static void TakeAmmo(Entity e, QuakeAmmo kind, float amount)
    {
        if (HasEffect(e, QuakeStatusEffectId.SharpShooter)) return;
        if (e.Smb().AmmoSaveChance is > 0f and var chance && Random() < chance) return;
        SetAmmo(e, kind, Ammo(e, kind) - amount);
    }

    /// <summary><c>W_TakeMana</c>: monsters pay nothing, mages half, and mana stops coming back for a moment.</summary>
    public static void TakeMana(Entity e, float amount)
    {
        if (!IsPlayer(e) || HasEffect(e, QuakeStatusEffectId.SharpShooter)) return;
        if (MageArmor(e)) amount *= 0.5f;
        SmbState s = e.Smb();
        amount *= s.ManaCost;
        s.Mana = MathF.Max(0f, s.Mana - amount);
        s.ManaRegenPause = Time + 1.5f;
    }

    // ---- sounds and effects -----------------------------------------------------------------------------------------

    public static void Sound(Entity e, SoundChannel channel, string sample, float volume = 1f, float attenuation = 1f, bool loop = false, float pitch = 1f)
    {
        if (sample.Length != 0) Api.Sound.Play(e, channel, sample, volume, attenuation, loop, pitch);
    }

    public static void FireSound(Entity e, string sample, float volume = 1f, float pitch = 1f)
        => Sound(e, SoundChannel.WeaponSingle, sample, volume, 1f, false, pitch);

    public static void HitSound(Entity e, string sample, float volume = 1f) => Sound(e, SoundChannel.ShotsAuto, sample, volume);

    /// <summary>A sound at a place, for things that are removed in the same moment.</summary>
    public static void SoundAt(Vector3 point, string sample, float volume = 1f)
    {
        if (sample.Length != 0) Api.Sound.PlayAt(point, SoundChannel.ShotsAuto, sample, volume);
    }

    public static void Effect(QuakeEffectId id, Vector3 org, Vector3 velocity = default, int count = 1)
        => EffectEmitter.EmitByEffectInfoName(QuakeEffects.NameOf(id), org, velocity, count);

    public static void Explosion(Vector3 org)
    {
        Effect(QuakeEffectId.Explosion, org);
        SoundAt(org, "weapons/r_exp3.wav");
    }

    public static void Blood(Entity target, Vector3 org, Vector3 velocity, float amount)
    {
        if (target.TakeDamage != DamageMode.No) Effect(QuakeEffectId.TeBlood, org, velocity, Math.Max(1, (int)amount));
    }

    public static void Gunshot(Vector3 org) => EffectEmitter.TeGunshot(org, 1);
    public static void Lightning(Vector3 from, Vector3 to) => EffectEmitter.TeCsqcLightningArc(from, to);

    /// <summary>The clang or squelch of a blade on a body (shared by all melee weapons).</summary>
    public static void MeleeHitSound(Entity target)
    {
        float r = Random();
        bool metal = (target.Smb().Traits & TargetTraits.Metal) != 0 || IsPlayer(target) && target.GetResource(ResourceType.Armor) > 0f;
        HitSound(target, metal
            ? r < 0.3f ? "enviro/physics/axemet1.wav" : r < 0.6f ? "enviro/physics/axemet2.wav" : "enviro/physics/axemet3.wav"
            : r < 0.5f ? "enviro/physics/axecut1.wav" : "enviro/physics/axecut2.wav");
    }

    public static void Punch(Entity e, float pitch) => e.PunchAngle = new Vector3(pitch * SmbRules.Recoil, e.PunchAngle.Y, e.PunchAngle.Z);

    // ---- spawned things ---------------------------------------------------------------------------------------------

    public static Entity Spawn(string className, Vector3 origin, Entity? owner = null)
    {
        Entity e = Api.Entities.Spawn();
        SmbStates.Forget(e);
        e.ClassName = className;
        e.Owner = owner;
        e.MoveType = MoveType.None;
        e.Solid = Solid.Not;
        Api.Entities.SetSize(e, Vector3.Zero, Vector3.Zero);
        Api.Entities.SetOrigin(e, origin);
        e.Smb().SpawnTime = Time;
        return e;
    }

    public static void Remove(Entity e)
    {
        if (!e.IsFreed) Api.Entities.Remove(e);
    }

    public static void ThinkIn(Entity e, float delay, Action<Entity> think)
    {
        e.Think = self => think(self);
        e.NextThink = Time + MathF.Max(delay, 0.001f);
    }

    public static void RemoveAfter(Entity e, float delay) => ThinkIn(e, delay, Remove);

    /// <summary>
    /// <c>W_Parry</c>: when both sides struck at the same moment both attacks are called off; a player's swing that met
    /// nothing may instead send a shot back.
    /// </summary>
    public static bool Parry(Entity self, Entity? target)
    {
        SmbState s = self.Smb();
        if (s.ParryTime < Time || Time < s.ParryCooldown || target is not null && Time < target.Smb().ParryCooldown) return false;
        if (target is null || !Damageable(target) && !target.Smb().IsProjectile) target = IsPlayer(self) ? ParryProjectile(self) : null;
        else if (!IsAlive(target)) return false;
        if (target is null || target.Smb().ParryTime < Time) return false;
        float r = Random();
        HitSound(self, r < 0.3f ? "enviro/physics/axemet1.wav" : r < 0.6f ? "enviro/physics/axemet2.wav" : "enviro/physics/axemet3.wav");
        foreach (Entity side in new[] { self, target })
        {
            SmbState state = side.Smb();
            state.ParryTime = 0f;
            state.ParryCooldown = Time + 0.666f;
            if (!IsPlayer(side)) continue;
            foreach (WeaponContext? context in state.Contexts)
            {
                if (context is null) continue;
                context.Cancel();
                context.AttackFinished = MathF.Max(context.AttackFinished, Time + 1f);
            }
        }
        return true;
    }

    /// <summary>A hit in the head of something that has one to lose (<c>ShouldBehead</c>).</summary>
    public static bool Headshot(Entity target, Vector3 point)
        => IsMonster(target) && target.Solid != Solid.Bsp && (target.Smb().Traits & (TargetTraits.Boss | TargetTraits.Metal)) == 0
            && point.Z >= target.Origin.Z + 20f;

    /// <summary>One of several numbered sounds, e.g. <c>weapons/ric{0}.wav</c> with 1 to <paramref name="count"/>.</summary>
    public static string Pick(string pattern, int count) => string.Format(System.Globalization.CultureInfo.InvariantCulture, pattern, 1 + RandomInt(count));

    /// <summary>
    /// Brings a monster into the world on the player's side. The monster module sets it; without one, weapons and items that
    /// summon allies do everything except the summoning. Class name, origin, owner; returns the monster.
    /// </summary>
    public static Func<string, Vector3, Entity, Entity?>? SummonAlly { get; set; }

    /// <summary>Opens the moment in which a swing can be parried.</summary>
    public static void OpenParry(Entity self) => self.Smb().ParryTime = Time + ParryTime;

    private static Entity? ParryProjectile(Entity self)
    {
        Vector3 forward = View(self).F;
        foreach (Entity it in InRadius(self.Origin, 120f))
        {
            SmbState p = it.Smb();
            if (!p.IsProjectile || it.Owner is not { } old || old == self || it.Velocity == Vector3.Zero) continue;
            if (Time <= p.ParryTime || Time <= p.ParryCooldown || p.ClipGroup is not null && p.ClipGroup == self.Smb().ClipGroup) continue;
            if (!IsMonster(old) && !(SmbRules.Deathmatch != 0 && IsPlayer(old))) continue;
            if (Vector3.Dot(QMath.Normalize(it.Origin - self.Origin), forward) <= 0.3f) continue;
            it.Owner = self;
            it.Enemy = old;
            p.ClipGroup = self.Smb().ClipGroup;
            p.ParryTime = Time;
            it.Velocity *= HasEffect(self, QuakeStatusEffectId.Quad) ? -2f : -1f;
            it.Angles = QMath.VecToAngles(it.Velocity);
            if (IsMonster(old)) p.Dmg *= 3f;
            p.Parried?.Invoke(it, self);
            return it;
        }
        return null;
    }
}
