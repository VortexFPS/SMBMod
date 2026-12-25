using System.Numerics;
using SMBMod.Server.Gametypes;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Turrets;

/// <summary>How a can of fuel looks; the amount in it is separate.</summary>
public enum TurretFuelType : byte { Tiny, Small, Medium, Large, Mega, Sun }

/// <summary>The currency turrets are paid with: what everyone has, and what lies about (<c>td_DropFuel</c>).</summary>
public sealed class TurretFuel
{
    /// <summary><c>TD_FUEL_MAX</c>.</summary>
    public const int Most = 2020;
    /// <summary>What one press of the drop key throws away.</summary>
    public const int HandDrop = 100;

    private const float Life = 360f, TurretLife = 10f, UsableAfter = 0.5f, IgnoreFor = 5f, PickupMargin = 64f, PickupEvery = 0.1f;

    private sealed record Can(Entity Edict, int Amount, Entity? Ignore, float SpawnedAt);

    private readonly Dictionary<Entity, int> _held = new(ReferenceEqualityComparer.Instance);
    private readonly List<Can> _cans = [];
    private float _nextPickup;

    /// <summary>What lies about, oldest first.</summary>
    public IEnumerable<Entity> Cans => _cans.Select(static can => can.Edict);
    public int LooseAmount => _cans.Sum(static can => can.Amount);

    public int Of(Entity player) => _held.GetValueOrDefault(player);
    public void Set(Entity player, int amount) => _held[player] = Math.Clamp(amount, 0, Most);
    public void Give(Entity player, int amount) => Set(player, Of(player) + amount);

    public bool Take(Entity player, int amount)
    {
        if (Of(player) < amount) return false;
        Set(player, Of(player) - amount);
        return true;
    }

    public void Forget(Entity player) => _held.Remove(player);

    /// <summary><c>td_DropFuelAmount</c>: one can.</summary>
    public Entity Drop(Vector3 from, TurretFuelType type, int amount, Vector3 dir, Entity? ignore)
    {
        Entity can = Qc.Spawn("td_fuel", from);
        float half = type == TurretFuelType.Sun ? 16f : 8f;
        SmbStates.Forget(can);
        can.Solid = Solid.Trigger;
        can.MoveType = MoveType.Toss;
        Api.Entities.SetModel(can, $"progs/td_fuel_{type.ToString().ToLowerInvariant()}.mdl");
        Api.Entities.SetSize(can, new Vector3(-half, -half, -8f), new Vector3(half, half, 24f));
        Api.Entities.SetOrigin(can, from);
        can.Velocity = dir * 100f + new Vector3(Qc.Crandom() * 150f, Qc.Crandom() * 150f, 150f + Qc.Random() * 100f);
        Qc.LeaveGround(can);
        _cans.Add(new Can(can, amount, ignore, Qc.Time));
        Qc.RemoveAfter(can, ignore is not null && !Qc.IsPlayer(ignore) && !Qc.IsMonster(ignore) ? TurretLife : Life);
        return can;
    }

    /// <summary><c>td_DropFuel</c>: an amount in as few cans as it takes.</summary>
    public void Scatter(Vector3 origin, int amount, Entity? ignore, bool chest, Vector3 dir = default)
    {
        ReadOnlySpan<(int Worth, TurretFuelType Type)> kinds =
        [
            (2000, TurretFuelType.Mega), (500, TurretFuelType.Large), (50, TurretFuelType.Large), (10, TurretFuelType.Medium),
            (5, TurretFuelType.Small), (1, TurretFuelType.Tiny),
        ];
        foreach ((int worth, TurretFuelType type) in kinds)
        {
            if (chest && worth == 500) continue;
            for (; amount >= worth; amount -= worth) Drop(origin, type, worth, dir, ignore);
        }
    }

    /// <summary>Throws away up to <see cref="HandDrop"/> of what a player has.</summary>
    public int DropFrom(Entity player, int most = HandDrop)
    {
        int amount = Math.Min(Of(player), most);
        if (amount <= 0) return 0;
        Set(player, Of(player) - amount);
        Scatter(Qc.Center(player), amount, player, chest: false, Qc.View(player).F);
        Qc.Sound(player, SoundChannel.Item, "enviro/physics/glassbit.wav");
        return amount;
    }

    /// <summary>Players pick up what is near them.</summary>
    internal void Update()
    {
        _cans.RemoveAll(static can => can.Edict.IsFreed);
        if (Qc.Time < _nextPickup || _cans.Count == 0) return;
        _nextPickup = Qc.Time + PickupEvery;
        foreach (Entity player in Qc.Players())
        {
            if (!Qc.IsAlive(player)) continue;
            Vector3 reach = new(PickupMargin);
            foreach (Can can in _cans)
            {
                Entity it = can.Edict;
                if (it.IsFreed || Qc.Time < can.SpawnedAt + UsableAfter || can.Ignore == player && Qc.Time < can.SpawnedAt + IgnoreFor) continue;
                if (Of(player) >= Most) break;
                if (!Waves.Overlaps(player.AbsMin - reach, player.AbsMax + reach, it.Origin + it.Mins, it.Origin + it.Maxs)) continue;
                Give(player, can.Amount);
                Qc.Sound(player, SoundChannel.Item, Qc.Pick("items/vamppickup{0}.wav", 3), 0.5f);
                Qc.Effect(QuakeEffectId.TeFuel, it.Origin);
                Qc.Remove(it);
            }
        }
    }

    /// <summary>Keeps no more than this many cans about; the oldest go first.</summary>
    internal void Limit(int most)
    {
        _cans.RemoveAll(static can => can.Edict.IsFreed);
        for (int i = 0; i < _cans.Count - most; i++) Qc.Remove(_cans[i].Edict);
        _cans.RemoveAll(static can => can.Edict.IsFreed);
    }

    internal void RemoveLoose() => Limit(0);

    internal void Clear()
    {
        RemoveLoose();
        _held.Clear();
    }
}
