using System.Numerics;
using SMBMod.Server.Gametypes;
using SMBMod.Server.Items;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Services;

namespace SMBMod.Server.Turrets;

/// <summary>What a player holds in Tower Defense: a weapon, the plans for a turret, or the wrench.</summary>
public enum BuildMode : byte { Off, Build, Tool }

public enum BuildTool : byte { Repair, Upgrade, Sell }

/// <summary>Why nothing was built or changed.</summary>
public enum BuildResult : byte
{
    Done, NotInTowerDefense, WrongPhase, NoSuchTurret, NoUnits, NoFuel, NoPlace, NoTarget, FullHealth, MaxLevel, CannotRepair, TooSoon,
}

/// <summary>Buying, repairing, upgrading and selling turrets (<c>common/td/buildtool.qc</c>).</summary>
public sealed class TurretBuilder(QuakeTurretSystem turrets)
{
    private const float TowerMargin = 256f, NearMargin = 64f;

    private sealed class Hand
    {
        public BuildMode Mode;
        public BuildTool Tool;
        public int Slot;
        public float ReadyAt;
        public bool WasFiring;
    }

    private readonly Dictionary<Entity, Hand> _hands = new(ReferenceEqualityComparer.Instance);

    /// <summary>Which champion a player is, and with it which turrets they can build.</summary>
    public Func<Entity, string> ChampionOf { get; set; } = static _ => "Ranger";

    private Hand Of(Entity player)
    {
        if (!_hands.TryGetValue(player, out Hand? hand)) _hands[player] = hand = new Hand();
        return hand;
    }

    public BuildMode ModeOf(Entity player) => _hands.TryGetValue(player, out Hand? hand) ? hand.Mode : BuildMode.Off;
    public BuildTool ToolOf(Entity player) => Of(player).Tool;
    public void SetMode(Entity player, BuildMode mode) => Of(player).Mode = mode;
    public void Forget(Entity player) => _hands.Remove(player);
    public void Clear() => _hands.Clear();

    /// <summary>The turret the player would build now.</summary>
    public QuakeTurretDef Selected(Entity player)
    {
        IReadOnlyList<QuakeTurretDef> choices = Choices(player);
        return choices[Of(player).Slot % choices.Count];
    }

    public IReadOnlyList<QuakeTurretDef> Choices(Entity player) => [.. QuakeTurrets.For(ChampionOf(player))];

    public void Select(Entity player, int index)
    {
        Hand hand = Of(player);
        if (hand.Mode == BuildMode.Tool) hand.Tool = (BuildTool)(((index % 3) + 3) % 3);
        else
        {
            int count = Choices(player).Count;
            hand.Slot = ((index % count) + count) % count;
        }
        Qc.Sound(player, SoundChannel.Item, "td/switch.wav");
    }

    public void SelectNext(Entity player)
    {
        Hand hand = Of(player);
        Select(player, (hand.Mode == BuildMode.Tool ? (int)hand.Tool : hand.Slot) + 1);
    }

    /// <summary>The fire button of someone who is building; their weapon waits meanwhile.</summary>
    internal void Update(Entity player, bool firing)
    {
        if (!_hands.TryGetValue(player, out Hand? hand) || hand.Mode == BuildMode.Off) return;
        QuakeWeaponRegistry.Context(player, 0).AttackFinished = MathF.Max(QuakeWeaponRegistry.Context(player, 0).AttackFinished, Qc.Time + 0.2f);
        if (firing && (hand.Mode == BuildMode.Tool && hand.Tool == BuildTool.Repair || !hand.WasFiring)) Use(player);
        hand.WasFiring = firing;
    }

    /// <summary>Does what the player holds: builds, repairs, upgrades or sells.</summary>
    public BuildResult Use(Entity player)
    {
        Hand hand = Of(player);
        if (hand.Mode == BuildMode.Off || Qc.Time < hand.ReadyAt || !Qc.IsAlive(player)) return BuildResult.TooSoon;
        BuildResult result = hand.Mode == BuildMode.Build ? Build(player, Selected(player)) : Work(player, hand);
        QuakeNotificationId? message = result switch
        {
            BuildResult.NoUnits => QuakeNotificationId.CenterNoUnits, BuildResult.NoFuel => QuakeNotificationId.CenterNoFuel,
            BuildResult.NoPlace => QuakeNotificationId.CenterNoPlace, BuildResult.NoTarget => QuakeNotificationId.CenterNoTarget,
            BuildResult.FullHealth => QuakeNotificationId.CenterTurretFullhealth, BuildResult.MaxLevel => QuakeNotificationId.CenterTurretMaxlevel,
            BuildResult.CannotRepair => QuakeNotificationId.CenterNoRepairs, _ => null,
        };
        if (message is { } id) QuakeItemManager.Notify(player, id, []);
        if (result == BuildResult.NoFuel) Qc.Sound(player, SoundChannel.Item, "td/nofuel.wav");
        if (result != BuildResult.Done) hand.ReadyAt = Qc.Time + 0.3f;
        return result;
    }

    // ----- building -----

    /// <summary>Builds a turret in front of the player, if the units, the fuel and the place allow it.</summary>
    public BuildResult Build(Entity player, QuakeTurretDef def)
    {
        if (turrets.Defense is not { } defense) return BuildResult.NotInTowerDefense;
        if (defense.Phase is not (TowerDefensePhase.Build or TowerDefensePhase.Combat)) return BuildResult.WrongPhase;
        if (def.Id == QuakeTurretId.None) return BuildResult.NoSuchTurret;
        if (defense.Units + def.Units > defense.MostUnits) return BuildResult.NoUnits;
        if (turrets.Fuel.Of(player) < def.Cost) return BuildResult.NoFuel;
        if (PlaceFor(player, def) is not { } origin) return BuildResult.NoPlace;

        turrets.Fuel.Take(player, def.Cost);
        QuakeTurret turret = turrets.Spawn(def.Id, origin, player.Angles.Y, player)!;
        turret.AttackFinished = Qc.Time + 3f;
        defense.ScoreOf(player).Built++;
        Of(player).ReadyAt = Qc.Time + 0.5f;
        Qc.Sound(turret.Edict, SoundChannel.Body, "weapons/cannon_land.wav");
        return BuildResult.Done;
    }

    /// <summary>Where the turret would stand; null when it has no room.</summary>
    public Vector3? PlaceFor(Entity player, QuakeTurretDef def)
    {
        Vector3 eye = player.Origin + player.ViewOfs;
        Vector3 forward = Qc.View(player).F;
        float range = QuakeTurretsModule.BuildRange.Value;
        TraceResult trace = Api.Trace.Trace(eye, def.Mins, def.Maxs, eye + forward * range, MoveFilter.Normal, player);
        if (trace.StartSolid)
        {
            // A wide turret touches the floor below the eyes; start as high as its feet need.
            eye.Z = player.Origin.Z + player.Mins.Z - def.Mins.Z + 1f;
            trace = Api.Trace.Trace(eye, def.Mins, def.Maxs, eye + forward * range, MoveFilter.Normal, player);
            if (trace.StartSolid) return null;
        }
        Vector3 at = trace.EndPos;
        if (!def.Has(QuakeTurretFlags.Floating))
        {
            TraceResult floor = Api.Trace.Trace(at, def.Mins, def.Maxs, at - new Vector3(0f, 0f, 150f), MoveFilter.Normal, player);
            if (floor.StartSolid || floor.Fraction >= 1f) return null;
            at = floor.EndPos;
        }
        return IsBadPlace(at, def) ? null : at;
    }

    /// <summary><c>td_badplacement</c>.</summary>
    public bool IsBadPlace(Vector3 at, QuakeTurretDef def)
    {
        Vector3 mins = at + def.Mins, maxs = at + def.Maxs;
        // Bodies one has to stand clear of; players and monsters move on by themselves.
        foreach (QuakeTurret other in turrets.All)
        {
            bool shares = other.Def.Id != def.Id && (other.Edict.Solid != Solid.BBox || def.Has(QuakeTurretFlags.NonSolid));
            if (!shares && Waves.Overlaps(mins, maxs, other.Edict.AbsMin, other.Edict.AbsMax)) return true;
        }
        float reach = (def.Maxs - def.Mins).Length() + NearMargin + TowerMargin;
        List<Entity> near = [];
        Api.Entities.FindInBox(at - new Vector3(reach), at + new Vector3(reach), near);
        foreach (Entity it in near)
        {
            Vector3 margin = it.ClassName == "td_tower" ? new Vector3(TowerMargin) : Vector3.Zero;
            if (it.ClassName is not ("td_tower" or "td_chest" or "td_spawnpoint" or "td_spawnpoint_flying" or "td_spawnpoint_swimming")) continue;
            if (Waves.Overlaps(mins, maxs, it.AbsMin - margin, it.AbsMax + margin)) return true;
        }
        return false;
    }

    // ----- the wrench -----

    /// <summary>The turret the player looks at.</summary>
    public QuakeTurret? LookingAt(Entity player)
    {
        Vector3 eye = player.Origin + player.ViewOfs, forward = Qc.View(player).F, half = new(16f);
        float range = QuakeTurretsModule.BuildRange.Value;
        QuakeTurret? best = null;
        float nearest = range;
        foreach (QuakeTurret t in turrets.All)
        {
            // Turrets one walks through stop no trace, so the box is tested step by step.
            for (float at = 0f; at <= nearest; at += 8f)
            {
                Vector3 point = eye + forward * at;
                if (!Waves.Overlaps(point - half, point + half, t.Edict.AbsMin, t.Edict.AbsMax)) continue;
                if (Qc.Trace(eye, point, player, MoveFilter.WorldOnly).Fraction >= 1f)
                {
                    nearest = at;
                    best = t;
                }
                break;
            }
        }
        return best;
    }

    private BuildResult Work(Entity player, Hand hand)
    {
        if (turrets.Defense is not { } defense) return BuildResult.NotInTowerDefense;
        if (LookingAt(player) is not { } turret) return BuildResult.NoTarget;
        switch (hand.Tool)
        {
            case BuildTool.Repair:
                BuildResult repaired = Repair(player, turret, defense);
                if (repaired == BuildResult.Done) hand.ReadyAt = Qc.Time + 0.25f;
                return repaired;
            case BuildTool.Upgrade:
                BuildResult upgraded = Upgrade(player, turret, defense);
                if (upgraded == BuildResult.Done) hand.ReadyAt = Qc.Time + 0.5f;
                return upgraded;
            default:
                Sell(player, turret);
                hand.ReadyAt = Qc.Time + 0.5f;
                return BuildResult.Done;
        }
    }

    public BuildResult Repair(Entity player, QuakeTurret turret, TowerDefense defense)
    {
        Entity e = turret.Edict;
        if (e.Health >= e.MaxHealth) return BuildResult.FullHealth;
        if (StatusEffectManager.IsActive(player, QuakeStatusEffectId.NoRepairs)) return BuildResult.CannotRepair;
        if (!turrets.Fuel.Take(player, QuakeTurretsModule.RepairCost.Int)) return BuildResult.NoFuel;
        float before = e.Health;
        e.Health = MathF.Min(e.MaxHealth, e.Health + e.MaxHealth * (defense.Phase == TowerDefensePhase.Build ? 0.1f : 0.02f));
        defense.ScoreOf(player).Repaired += e.Health - before;
        Qc.Sound(e, SoundChannel.Item, Qc.Pick("td/repair{0}.wav", 3));
        return BuildResult.Done;
    }

    public BuildResult Upgrade(Entity player, QuakeTurret turret, TowerDefense defense)
    {
        if (turret.Level >= QuakeTurrets.MaxLevel) return BuildResult.MaxLevel;
        if (!turrets.Fuel.Take(player, QuakeTurrets.UpgradeCost(turret.Level))) return BuildResult.NoFuel;
        turrets.Upgrade(turret);
        defense.ScoreOf(player).Upgrades++;
        Qc.Sound(turret.Edict, SoundChannel.Item, "td/upgrade.wav");
        return BuildResult.Done;
    }

    /// <summary>What a turret brings: its price by the health it has left, and half of what its upgrades cost.</summary>
    public static int Worth(QuakeTurret turret)
    {
        float worth = turret.Def.Cost * Math.Clamp(turret.Edict.Health / MathF.Max(1f, turret.Edict.MaxHealth), 0f, 1f);
        for (int level = 0; level < turret.Level; level++) worth += QuakeTurrets.UpgradeCost(level) * 0.5f;
        return (int)MathF.Round(worth);
    }

    public int Sell(Entity player, QuakeTurret turret)
    {
        int worth = Worth(turret);
        turrets.Fuel.Give(player, worth);
        Qc.Effect(QuakeEffectId.TurretLeveldown, Qc.Center(turret.Edict));
        turrets.Remove(turret);
        return worth;
    }
}
