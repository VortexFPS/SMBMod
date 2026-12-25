using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.Items;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Gameplay.Damage;
using VortexArena.Common.Math;
using VortexArena.Common.Services;
using QuakeItems = SMBMod.Shared.QuakeItems;

namespace SMBMod.Server.Vehicles;

/// <summary>What a tank fires. Every tank gets one at random when it is made.</summary>
public enum TankWeapon : byte
{
    /// <summary>A blast of 25 pellets.</summary>
    BigGun = 1,
    /// <summary>The coaxial gun: four bullets ten times a second.</summary>
    AutoCannon,
    Rockets,
    /// <summary>A slow rocket whose explosion grows.</summary>
    BigRockets,
    /// <summary>A rocket that flies where the tank points.</summary>
    GuidedRockets,
    Mines,
    Plasma,
}

/// <summary>Kinds of tank plasma.</summary>
public enum TankPlasma : byte
{
    Normal,
    Bouncing,
    Spread,
    Homing,
    Charged,
}

/// <summary>A tank with a player in it (common/tank/tank.qc). It follows its player, who cannot be seen meanwhile.</summary>
public sealed class QuakeTank
{
    internal QuakeTank(Entity edict, Entity player)
    {
        Edict = edict;
        Player = player;
    }

    public Entity Edict { get; }
    public Entity Player { get; }
    public TankWeapon Weapon { get; set; }
    public TankPlasma Plasma { get; set; }
    /// <summary>Whether the coaxial gun sprays widely.</summary>
    public bool WideCannon { get; set; }
    public bool ClusterMines { get; set; }
    /// <summary>1 to 3; only a look.</summary>
    public int Look { get; init; }
    public int ShotsFired { get; internal set; }
    public float AttackFinished { get; set; }
    internal float StoredHealth, StoredArmor, NextDrain, NextTouch, NextHorn, FallSpeed;
    internal QuakeArmorType StoredArmorType;
    internal EntityTouch? OldTouch;
    internal Vector3 OldMins, OldMaxs;
    internal bool JumpHeld;

    /// <summary>Where the hull points. Its model's pitch is the other way round.</summary>
    internal Axes Hull => Axes.From(Edict.Angles with { X = -Edict.Angles.X });
}

/// <summary>Tanks: getting in and out, driving, ramming and dying.</summary>
public sealed class QuakeTankSystem(QuakeGame game)
{
    public const float TankHealth = 250f, StoredWhenShot = 20f, ItemRespawn = 20f;
    private const float TurboSpeed = 1000f, TurboAcceleration = 200f, WreckTime = 3f;
    private const int MuzzleFlash = 2;

    internal static readonly Vector3 Mins = new(-32f, -32f, -16f), Maxs = new(32f, 32f, 27f);

    private readonly Dictionary<Entity, QuakeTank> _tanks = new(ReferenceEqualityComparer.Instance);

    public IReadOnlyCollection<QuakeTank> All => _tanks.Values;
    public QuakeTank? Of(Entity? player) => player is not null ? _tanks.GetValueOrDefault(player) : null;

    // ----- Getting in and out -----

    /// <summary><c>Tank_Spawn</c>: puts a tank around a player. Health and armour are kept for when they get out.</summary>
    public QuakeTank? Enter(Entity player)
    {
        if (!Qc.IsPlayer(player) || !Qc.IsAlive(player) || Of(player) is not null) return null;
        QuakePlayerState state = game.Players.Of(player);
        state.ClearPowerups();
        Entity e = Qc.Spawn("tank", player.Origin, player);
        QuakeTank tank = new(e, player)
        {
            Weapon = (TankWeapon)(1 + Qc.RandomInt(7)), Plasma = (TankPlasma)Qc.RandomInt(5), WideCannon = Qc.Random() <= 0.5f,
            ClusterMines = Qc.Random() <= 0.5f, Look = 1 + Qc.RandomInt(3), StoredHealth = Qc.Health(player),
            StoredArmor = player.GetResource(ResourceType.Armor), StoredArmorType = state.ArmorType, NextDrain = Qc.Time + 3f,
            OldTouch = player.Touch, OldMins = player.Mins, OldMaxs = player.Maxs,
        };
        e.Solid = Solid.Not;
        e.MoveType = MoveType.None;
        e.Angles = new Vector3(0f, player.Angles.Y, 0f);
        Api.Entities.SetModel(e, tank.Look == 1 ? "progs/tank.mdl" : $"progs/tank{tank.Look}.mdl");
        Api.Entities.SetSize(e, Mins, Maxs);
        state.Items |= QuakeItems.Tank;
        state.ArmorType = QuakeArmorType.None;
        player.SetResourceExplicit(ResourceType.Health, TankHealth);
        player.SetResourceExplicit(ResourceType.Armor, TankHealth);
        player.Effects |= MuzzleFlash;
        player.Solid = Solid.SlideBox;
        player.Touch = (self, other) => Touch(tank, other);
        Api.Entities.SetSize(player, Mins, Maxs);
        _tanks[player] = tank;
        QuakeItemManager.Notify?.Invoke(player, QuakeNotificationId.CenterTankEnter, []);
        Qc.Sound(e, SoundChannel.Body, "tank/tankpick.wav");
        return tank;
    }

    /// <summary>
    /// <c>Tank_Eject</c>: throws the player out and leaves a wreck that explodes three seconds later. Whoever was shot out of
    /// their tank keeps at most 20 health.
    /// </summary>
    public bool Eject(Entity player, bool dying)
    {
        if (Of(player) is not { } tank) return false;
        Forget(tank);
        Entity e = tank.Edict;
        if (e.IsFreed) return true;
        Axes hull = tank.Hull;
        bool alive = !player.IsFreed && Qc.IsAlive(player);
        if (alive)
        {
            player.SetResourceExplicit(ResourceType.Health, dying ? MathF.Min(StoredWhenShot, tank.StoredHealth) : tank.StoredHealth);
            player.SetResourceExplicit(ResourceType.Armor, tank.StoredArmor);
            game.Players.Of(player).ArmorType = tank.StoredArmorType;
            player.AirFinished = Qc.Time + 12f;
            TraceResult trace = Api.Trace.Trace(player.Origin, player.Mins, player.Maxs, player.Origin + hull.F * 3f + hull.U * 12f, MoveFilter.NoMonsters, player);
            if (!trace.StartSolid) Api.Entities.SetOrigin(player, trace.EndPos);
        }
        e.MoveType = MoveType.Bounce;
        e.Velocity = player.IsFreed ? Vector3.Zero : player.Velocity + Vector3.UnitZ;
        e.ClassName = "doomedtank";
        if (alive)
        {
            player.Velocity = hull.F * 500f + Vector3.UnitZ * 300f;
            Qc.LeaveGround(player);
        }
        Qc.Sound(e, SoundChannel.Body, dying ? "tank/gg_jump.wav" : "tank/explosin.wav");
        Qc.ThinkIn(e, WreckTime, self => Explode(self, tank));
        return true;
    }

    private void Forget(QuakeTank tank)
    {
        Entity player = tank.Player;
        _tanks.Remove(player);
        if (player.IsFreed) return;
        if (game.Players.Find(player) is { } state) state.Items &= ~QuakeItems.Tank;
        player.Alpha = 1f;
        player.Touch = tank.OldTouch;
        // The host gives the dead their corpse's size.
        if (Qc.IsAlive(player)) Api.Entities.SetSize(player, tank.OldMins, tank.OldMaxs);
    }

    private static void Explode(Entity wreck, QuakeTank tank)
    {
        string series = tank.Look == 1 ? "progs/t" : $"progs/t{tank.Look}";
        for (int i = 1; i <= 4; i++)
        {
            Entity gib = Qc.Spawn("gib", wreck.Origin);
            Api.Entities.SetModel(gib, $"{series}gib{i}.mdl");
            Api.Entities.SetSize(gib, new Vector3(-10f), new Vector3(10f));
            gib.Solid = Solid.Not;
            gib.MoveType = MoveType.Bounce;
            gib.Velocity = new Vector3(100f * Qc.Crandom(), 100f * Qc.Crandom(), 200f + 100f * Qc.Random()) * (Qc.Random() < 0.5f ? 0.7f : 2f);
            gib.AVelocity = new Vector3(Qc.Random(), Qc.Random(), Qc.Random()) * 600f;
            Qc.RemoveAfter(gib, 5f + Qc.Random() * 5f);
        }
        Api.Entities.SetModel(wreck, $"{series}base.mdl");
        wreck.ClassName = "deadtank";
        wreck.Velocity = Vector3.Zero;
        Qc.Sound(wreck, SoundChannel.Body, Qc.Random() > 0.5f ? "tank/tankexpl.wav" : "tank/tankexp2.wav");
        Entity by = tank.Player.IsFreed ? wreck : tank.Player;
        Qc.RadiusDamage(wreck, by, 100f, DeathTypes.VhCrush);
        Qc.Explosion(wreck.Origin);
        Qc.RemoveAfter(wreck, 1f + Qc.Random() * 4f);
    }

    public void Clear()
    {
        foreach (QuakeTank tank in _tanks.Values.ToArray())
        {
            Forget(tank);
            if (!tank.Edict.IsFreed) Qc.Remove(tank.Edict);
        }
    }

    // ----- Every frame -----

    public void Update(float dt)
    {
        foreach (QuakeTank tank in _tanks.Values.ToArray())
        {
            Entity player = tank.Player, e = tank.Edict;
            if (player.IsFreed || e.IsFreed || !Qc.IsAlive(player))
            {
                Eject(player, dying: true);
                continue;
            }
            if (player.Mins != Mins || player.Maxs != Maxs) Api.Entities.SetSize(player, Mins, Maxs); // the host shrinks whoever crouches
            player.Alpha = -1f;
            game.Players.Of(player).NextHealthTick = Qc.Time + 1f; // 250 health is not a megahealth to run out
            StatusEffectManager.Apply(player, QuakeStatusEffectId.NoPickups, 0.2f);
            QuakeWeaponRegistry.Context(player, 0).AttackFinished = Qc.Time + 0.2f;
            Follow(tank);
            bool jump = PlayerKeys.Jump(player), pressed = jump && !tank.JumpHeld;
            tank.JumpHeld = jump;
            if (jump && player.OnGround) Turbo(player, dt);
            TankWeapons.Update(tank, PlayerKeys.Attack(player), pressed);
            Landing(tank);
            if (PlayerKeys.Crouch(player)) Horn(tank);
            if (Qc.Time <= tank.NextDrain) continue;
            // It burns itself out; that is no way to die, so the driver gets out with everything they had.
            tank.NextDrain = Qc.Time + 1f;
            float health = Qc.Health(player) - 1f;
            if (health <= 0f) Eject(player, dying: false);
            else player.SetResourceExplicit(ResourceType.Health, health);
        }
    }

    private static void Follow(QuakeTank tank)
    {
        Entity player = tank.Player, e = tank.Edict;
        e.Angles.Y = Qc.ViewAngles(player).Y;
        Tilt(e);
        e.Velocity = player.Velocity;
        Api.Entities.SetOrigin(e, player.Origin);
        if (Qc.Health(player) < 100f && Qc.Random() < 0.2f) Qc.Gunshot(e.Origin + new Vector3(Qc.Crandom() * 20f, Qc.Crandom() * 20f, 0f)); // smoke
    }

    /// <summary><c>tank_tilt</c>: leans the hull with the ground under its four corners, a fifth of the way each frame.</summary>
    private static void Tilt(Entity e)
    {
        Axes flat = Axes.From(new Vector3(0f, e.Angles.Y, 0f));
        float Ground(float forward, float right)
        {
            Vector3 at = e.Origin + flat.F * (16f * forward) + flat.R * (16f * right);
            return Qc.Trace(at + Vector3.UnitZ * 64f, at - Vector3.UnitZ * 64f, e, MoveFilter.WorldOnly).Fraction;
        }
        float a = Ground(1f, -1f), b = Ground(1f, 1f), c = Ground(-1f, -1f), d = Ground(-1f, 1f);
        if (a >= 1f && b >= 1f && c >= 1f && d >= 1f) return;
        Vector3 lean = QMath.VecToAngles(QMath.Normalize(new Vector3(a - b + c - d, 0.75f, a - c + b - d)));
        e.Angles.X = Basis.Mod180(e.Angles.X + Basis.Mod180(-lean.X - e.Angles.X) * 0.2f);
        e.Angles.Z = Basis.Mod180(e.Angles.Z + Basis.Mod180(lean.Y - 90f - e.Angles.Z) * 0.2f);
    }

    /// <summary><c>Tank_PlayerJump</c>: a tank does not jump, it gets a push forward.</summary>
    private static void Turbo(Entity player, float dt)
    {
        Vector3 forward = Axes.From(new Vector3(0f, Qc.ViewAngles(player).Y, 0f)).F;
        float missing = TurboSpeed - Vector3.Dot(player.Velocity, forward);
        if (missing > 0f) player.Velocity += forward * MathF.Min(missing, TurboAcceleration * dt * TurboSpeed);
    }

    private static void Landing(QuakeTank tank)
    {
        if (!tank.Player.OnGround) tank.FallSpeed = tank.Player.Velocity.Z;
        else
        {
            if (tank.FallSpeed < -300f) Qc.Sound(tank.Edict, SoundChannel.Voice, "tank/gg_land.wav");
            tank.FallSpeed = 0f;
        }
    }

    /// <summary>The horn hurts whoever is close.</summary>
    private static void Horn(QuakeTank tank)
    {
        if (Qc.Time <= tank.NextHorn) return;
        tank.NextHorn = Qc.Time + 1f;
        Qc.RadiusDamage(tank.Player, tank.Player, 100f, DeathTypes.VhCrush, tank.Player);
        Qc.Sound(tank.Edict, SoundChannel.Voice, Qc.Random() < 0.2f ? "tank/horn2.wav" : "tank/horn1.wav");
    }

    // ----- Collisions and damage -----

    /// <summary><c>Tank_Touch</c>: rams monsters, squashes what it falls on, and bounces off other tanks.</summary>
    internal void Touch(QuakeTank tank, Entity other)
    {
        Entity self = tank.Player;
        if (other.IsFreed || other.Solid == Solid.Bsp || Qc.Time < tank.NextTouch) return;
        tank.NextTouch = Qc.Time + 0.1f;
        QuakeTank? rival = Of(other);
        if (Qc.IsPlayer(other) && rival is null || other.TakeDamage != DamageMode.Aim || other.Origin.Z - self.Origin.Z > 32f) return;
        Qc.LeaveGround(other);
        Qc.LeaveGround(self);
        float above = self.Origin.Z - other.Origin.Z;
        if (rival is not null)
        {
            if (above >= 17f || self.Velocity.LengthSquared() <= other.Velocity.LengthSquared()) return;
            (self.Velocity, other.Velocity) = (other.Velocity * 2f + Vector3.UnitZ, self.Velocity * 2f + Vector3.UnitZ);
            if (Vector3.Distance(self.Velocity, other.Velocity) > 250f) Qc.Sound(self, SoundChannel.Voice, "tank/tontank.wav");
            return;
        }
        Vector3 velocity = self.Velocity;
        float speed = Vector3.Distance(velocity, other.Velocity);
        bool undead = Qc.IsUndead(other);
        // The original looks at whether the tank stands on the ground only after it has said that it does not.
        if (above > 17f)
        {
            Qc.Damage(other, self, self, (undead ? 120f : speed) * 1.5f, DeathTypes.VhCrush);
            Qc.Damage(self, other, other, 1f, DeathTypes.VhCrush);
            return;
        }
        if (velocity.Length() > 100f)
        {
            Qc.Sound(self, SoundChannel.Voice, "tank/tindude.wav");
            Qc.Damage(other, self, self, (undead ? 1200f : speed) * 0.05f, DeathTypes.VhCrush);
            Qc.Damage(self, other, other, 2f, DeathTypes.VhCrush);
        }
        if (!other.IsFreed) other.Velocity = velocity * (100f / MathF.Max(1f, (other.Maxs - other.Mins).Length())) + Vector3.UnitZ * 50f;
    }

    /// <summary><c>Tank_Damage</c>: weapons a player carries do little to a tank, except rockets and grenades with Quad.</summary>
    internal bool OnArmor(ref MutatorHooks.DamageCalculateArgs args)
    {
        if (Of(args.Target) is null || !Qc.IsPlayer(args.Attacker) || Of(args.Attacker) is not null) return false;
        QuakeWeaponId weapon = Qc.WeaponOf(args.DeathType);
        args.Damage *= 0.25f;
        if (weapon is QuakeWeaponId.RocketLauncher or QuakeWeaponId.GrenadeLauncher && Qc.HasEffect(args.Attacker, QuakeStatusEffectId.Quad)) args.Damage *= 4f;
        if (weapon == QuakeWeaponId.Lightning) args.Damage = 3f;
        return false;
    }

    /// <summary>The armour a driver sees is only a number: every hit goes to the hull.</summary>
    internal bool OnSplit(ref GameHooks.PlayerDamageArgs args)
    {
        if (Of(args.Target) is null) return false;
        args.DamageTake += args.DamageSave;
        args.DamageSave = 0f;
        game.Players.Of(args.Target).ArmorType = QuakeArmorType.None;
        return false;
    }

    /// <summary><c>Tank_Dying</c>: the hit that would kill wrecks the tank instead. Runs after everything else has changed the damage.</summary>
    internal bool OnLethal(ref MutatorHooks.DamageCalculateArgs args)
    {
        Entity player = args.Target;
        if (Of(player) is null || args.Damage < Qc.Health(player) || args.DeathType == DeathTypes.Kill) return false;
        Eject(player, dying: DeathTypes.BaseOf(args.DeathType) != DeathTypes.VhCrush);
        args.Damage = args.MirrorDamage = 0f;
        args.Force = Vector3.Zero;
        return false;
    }

    // ----- The pickup -----

    /// <summary><c>item_tank</c>: a tank to climb into.</summary>
    internal bool PlaceItem(Entity e, Func<Entity, bool> mayEnter)
    {
        e.ClassName = "item_tank";
        Show(e);
        e.Touch = (item, player) =>
        {
            if (item.Solid != Solid.Trigger || !Qc.IsPlayer(player) || !mayEnter(player) || Enter(player) is null) return;
            item.Solid = Solid.Not;
            item.Effects |= QuakeVehicleSystem.NoDraw;
            if (SmbRules.Deathmatch == 2 || SmbRules.Horde)
            {
                Qc.RemoveAfter(item, 0.05f);
                return;
            }
            Qc.ThinkIn(item, ItemRespawn, static self =>
            {
                Show(self);
                Qc.Sound(self, SoundChannel.VoiceAuto, "items/itembk2.wav");
            });
            MapMover.UseTargets(item, player, null);
        };
        return true;
    }

    private static void Show(Entity e)
    {
        Api.Entities.SetModel(e, "progs/g_tank.mdl");
        Api.Entities.SetSize(e, new Vector3(-16f, -16f, 0f), new Vector3(16f, 16f, 56f));
        e.Effects &= ~QuakeVehicleSystem.NoDraw;
        e.Solid = Solid.Trigger;
        e.MoveType = MoveType.Toss;
        Api.Entities.SetOrigin(e, e.Origin);
    }
}
