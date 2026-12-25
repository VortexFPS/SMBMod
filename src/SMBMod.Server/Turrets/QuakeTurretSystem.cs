using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.Items;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Triggers;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Physics;
using VortexArena.Common.Services;

namespace SMBMod.Server.Turrets;

/// <summary>Every turret on the map: creates, moves, hurts, upgrades and removes them.</summary>
public sealed class QuakeTurretSystem
{
    /// <summary><c>CLIPGROUP_TDTURRET</c> and <c>CLIPGROUP_TD</c>: members of a group do not hurt each other.</summary>
    public static readonly object TurretGroup = new(), MonsterGroup = new();

    private const string JumpingCastleName = "^3J^1u^5m^3p^1i^5n^3g ^5C^3a^1s^5t^3l^1e";

    private static readonly Dictionary<(QuakeTurretId, Entity), float> NextHits = new();

    private readonly List<QuakeTurret> _turrets = [];
    private readonly Dictionary<Entity, QuakeTurret> _byEdict = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<Entity, float> _weakness = new(ReferenceEqualityComparer.Instance), _invincible = new(ReferenceEqualityComparer.Instance);
    private float _nextCleanup;

    public IReadOnlyList<QuakeTurret> All => _turrets;
    public TurretFuel Fuel { get; } = new();
    /// <summary>The Tower Defense game, on maps that have one.</summary>
    public TowerDefense? Defense { get; internal set; }
    public bool InTowerDefense => Defense is not null;
    /// <summary>Drops a random item for whoever opened a present.</summary>
    public Action<Vector3>? DropItem { get; set; }
    /// <summary>Creates a monster: class name, origin, yaw.</summary>
    public Func<string, Vector3, float, Entity?>? SpawnMonster { get; set; }

    public event Action<QuakeTurret>? Spawned;
    /// <summary>Raised when a turret is destroyed, not when it is sold: the turret and whoever did it.</summary>
    public event Action<QuakeTurret, Entity?>? Destroyed;

    public QuakeTurret? Of(Entity? edict) => edict is null ? null : _byEdict.GetValueOrDefault(edict);

    // ----- life -----

    public QuakeTurret? Spawn(QuakeTurretId id, Vector3 origin, float yaw, Entity? builder = null, int level = 0, object? clipGroup = null, Entity? edict = null)
    {
        QuakeTurretDef def = QuakeTurrets.Get(id);
        if (def.Id == QuakeTurretId.None) return null;
        Entity e = edict ?? Qc.Spawn(def.ClassName, origin);
        SmbStates.Forget(e);
        e.ClassName = def.ClassName;
        e.NetName = def.DisplayName;
        e.Angles = new Vector3(0f, yaw, 0f);
        e.Solid = def.Has(QuakeTurretFlags.NonSolid) ? Solid.Trigger : Solid.BBox;
        e.MoveType = def.Has(QuakeTurretFlags.Floating) ? MoveType.Fly : MoveType.Toss;
        e.TakeDamage = DamageMode.Aim;
        Api.Entities.SetModel(e, def.Model);
        Api.Entities.SetSize(e, def.Mins, def.Maxs);
        Api.Entities.SetOrigin(e, origin);
        e.Smb().ClipGroup = clipGroup ?? TurretGroup;

        QuakeTurret turret = new(this, def, e) { Builder = builder, Level = Math.Clamp(level, 0, QuakeTurrets.MaxLevel), Units = def.Units };
        if (def.HeadModel.Length > 0)
        {
            Entity head = Qc.Spawn("turret_head", origin, e);
            head.Solid = Solid.Not;
            head.MoveType = MoveType.Noclip;
            Api.Entities.SetModel(head, def.HeadModel);
            head.Angles = e.Angles;
            turret.Head = head;
        }
        _turrets.Add(turret);
        _byEdict[e] = turret;
        turret.ApplyLevel();
        MapMover.InstallEventDamage(e, (_, inflictor, attacker, deathType, damage, _, _) => Damaged(turret, attacker, damage));
        turret.Begin();
        Spawned?.Invoke(turret);
        return turret;
    }

    /// <summary><c>turret_levelup</c>: false at the highest level.</summary>
    public bool Upgrade(QuakeTurret turret)
    {
        if (turret.IsRemoved || turret.Level >= QuakeTurrets.MaxLevel) return false;
        turret.Level++;
        turret.ApplyLevel();
        return true;
    }

    private void Damaged(QuakeTurret t, Entity? attacker, float damage)
    {
        if (!t.IsAlive || damage <= 0f) return;
        t.Edict.Health -= damage;
        if (t.Edict.Health <= 0f)
        {
            Destroy(t, attacker);
            return;
        }
        if (t.ShakesHead) t.ShakeHead(damage);
    }

    /// <summary><c>turret_die</c>.</summary>
    public void Destroy(QuakeTurret t, Entity? attacker)
    {
        if (t.IsRemoved) return;
        Entity e = t.Edict;
        e.Solid = Solid.Not;
        e.TakeDamage = DamageMode.No;
        e.Health = 0f;
        Qc.SoundAt(Qc.Center(e), "weapons/r_exp3.wav");
        Qc.Effect(QuakeEffectId.Explosion, Qc.Center(e));
        string name = t.Def.Id == QuakeTurretId.JumpingCastle ? JumpingCastleName : t.Def.DisplayName;
        foreach (Entity player in Qc.Players())
            QuakeItemManager.Notify(player, player == t.Builder ? QuakeNotificationId.CenterTurretDestroyedSelf : QuakeNotificationId.CenterTurretDestroyed, [name]);
        // Off the list first: what a present leaves behind stands in the same place.
        Forget(t);
        t.Died();
        Destroyed?.Invoke(t, attacker);
        RemoveBody(t);
    }

    /// <summary>Takes a turret away without any fuss.</summary>
    public void Remove(QuakeTurret t)
    {
        if (t.IsRemoved) return;
        Forget(t);
        RemoveBody(t);
    }

    private void Forget(QuakeTurret t)
    {
        t.IsRemoved = true;
        _turrets.Remove(t);
        _byEdict.Remove(t.Edict);
    }

    private static void RemoveBody(QuakeTurret t)
    {
        if (t.Head is { IsFreed: false } head) Qc.Remove(head);
        if (!t.Edict.IsFreed) Qc.Remove(t.Edict);
    }

    // ----- each frame -----

    public void Update(float dt)
    {
        foreach (QuakeTurret t in _turrets.ToArray())
        {
            if (t.IsRemoved) continue;
            if (t.Edict.IsFreed)
            {
                Remove(t);
                continue;
            }
            t.Think(dt);
            if (!t.IsRemoved && t.Head is { IsFreed: false } head && head.Origin != t.Edict.Origin) Api.Entities.SetOrigin(head, t.Edict.Origin);
        }
        Fuel.Update();
        if (Qc.Time < _nextCleanup) return;
        _nextCleanup = Qc.Time + 10f;
        foreach ((QuakeTurretId, Entity) key in NextHits.Where(static p => p.Key.Item2.IsFreed || p.Value < Qc.Time).Select(static p => p.Key).ToArray()) NextHits.Remove(key);
        foreach (Dictionary<Entity, float> table in new[] { _weakness, _invincible })
            foreach (Entity gone in table.Keys.Where(static e => e.IsFreed).ToArray()) table.Remove(gone);
    }

    public void Clear()
    {
        foreach (QuakeTurret t in _turrets.ToArray()) Remove(t);
        Fuel.Clear();
        NextHits.Clear();
        _weakness.Clear();
        _invincible.Clear();
        Defense = null;
    }

    // ----- for the behaviors -----

    /// <summary>One kind of turret hurts the same victim only so often, however many of them there are.</summary>
    internal static bool MayHit(QuakeTurretId kind, Entity it, float seconds)
    {
        if (NextHits.TryGetValue((kind, it), out float next) && Qc.Time < next) return false;
        NextHits[(kind, it)] = Qc.Time + seconds;
        return true;
    }

    internal bool MayHit(QuakeTurret t, Entity it, float seconds) => MayHit(t.Def.Id, it, seconds);

    internal void Hurt(QuakeTurret t, Entity target, float damage) => Qc.Damage(target, t.Edict, t.Edict, damage, TurretBehaviors.DeathType);

    /// <summary>What working costs a turret.</summary>
    internal void Wear(QuakeTurret t, float amount) => Damaged(t, null, amount);

    internal float WeaknessOf(Entity e) => _weakness.GetValueOrDefault(e);
    internal void SetWeakness(Entity e, float strength) => _weakness[e] = strength;

    /// <summary><c>invincible_finished</c> of monsters that have just come in.</summary>
    public bool IsInvincible(Entity e)
        => _invincible.TryGetValue(e, out float until) && Qc.Time < until || StatusEffectManager.IsActive(e, QuakeStatusEffectId.Invulnerability);

    public void MakeInvincible(Entity e, float seconds) => _invincible[e] = Qc.Time + seconds;

    internal List<Entity> PlayersAndTurrets(Vector3 point, float range)
        => Qc.InRadius(point, range).FindAll(it => Qc.IsPlayer(it) || Of(it) is not null);

    // ----- damage -----

    /// <summary>
    /// The rules of <c>T_Damage</c> for turrets. Damage done by one also misses the mod's own weapon rules, so status
    /// effects are counted in here.
    /// </summary>
    internal bool OnDamageCalculate(ref MutatorHooks.DamageCalculateArgs args)
    {
        Entity target = args.Target;
        QuakeTurret? shooter = Of(args.Attacker), victim = Of(target);
        if (Forbids(target, args.Attacker, shooter, victim) || IsInvincible(target) && Qc.IsMonster(target))
        {
            args.Damage = args.MirrorDamage = 0f;
            args.Force = Vector3.Zero;
            return false;
        }
        if (QuakeDamageRules.Handles(args.DeathType)) return false;
        if (shooter is not null || Qc.IsMonster(args.Attacker) && victim is not null)
            args.Damage *= StatusEffectManager.Modifiers(args.Attacker!).DamageDealt * args.Attacker!.Smb().DamageMod;
        if (shooter is not null && Qc.IsMonster(target)) args.Damage *= StatusEffectManager.Modifiers(target).DamageTaken;
        return false;
    }

    private bool Forbids(Entity target, Entity? attacker, QuakeTurret? shooter, QuakeTurret? victim)
    {
        if (attacker is null) return false;
        if (victim is not null && (shooter is not null || attacker.Smb().Charmer is not null)) return true;
        if (shooter is not null && Qc.IsMonster(target) && target.Smb().Charmer is not null) return true;
        if (Defense is null) return false;
        if (victim is not null && Qc.IsPlayer(attacker) || shooter is not null && Qc.IsPlayer(target)) return true;
        return Defense.IsTower(target) && !Defense.MayHurtTower(attacker);
    }
}
