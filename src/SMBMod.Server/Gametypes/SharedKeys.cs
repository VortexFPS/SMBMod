using System.Numerics;
using SMBMod.Server.Items;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Services;

namespace SMBMod.Server.Gametypes;

/// <summary>
/// Keys that belong to the whole team (<c>horde_key_give</c>, <c>horde_key_spend</c>): whoever finds one gives it to
/// everybody, whoever opens a door with it spends it for everybody. Doors and key items need not know: this compares what
/// the players hold from one frame to the next.
/// </summary>
public sealed class SharedKeys
{
    private static readonly int[] Kinds = [(int)QuakeItems.Get(QuakeItemId.SilverKey).Amount, (int)QuakeItems.Get(QuakeItemId.GoldKey).Amount,
        (int)QuakeItems.Get(QuakeItemId.PlatinumKey).Amount];
    private const float LookForKeysEvery = 0.5f;

    private readonly int[] _counts = new int[Kinds.Length];
    /// <summary>What each living player held after the last frame.</summary>
    private readonly Dictionary<Entity, int> _held = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<Entity> _wrapped = new(ReferenceEqualityComparer.Instance);
    private float _nextLook;

    public bool Enabled { get; set; }

    public int Count(int key) => _counts[Index(key)];

    /// <summary>One more key of this kind for everybody.</summary>
    public void Give(int key)
    {
        _counts[Index(key)]++;
        HandOut();
    }

    public void Update()
    {
        if (!Enabled) return;
        if (Qc.Time >= _nextLook)
        {
            _nextLook = Qc.Time + LookForKeysEvery;
            foreach (Entity e in (Api.Entities.All ?? []).ToArray())
                if (!e.IsFreed && e.Smb().Item?.Def?.Kind == QuakeItemKind.Key) Wrap(e);
        }
        foreach (Player player in PlayerRespawn.Living())
        {
            if (!_held.TryGetValue(player, out int before)) continue;
            int now = player.Smb().Keys;
            for (int i = 0; i < Kinds.Length; i++)
            {
                bool had = (before & Kinds[i]) != 0, has = (now & Kinds[i]) != 0;
                if (had && !has && _counts[i] > 0) _counts[i]--;
                else if (!had && has) _counts[i]++;
            }
        }
        HandOut();
    }

    /// <summary>A fresh player gets what the team has.</summary>
    public void Spawned(Player player)
    {
        if (!Enabled) return;
        Equip(player);
        _held[player] = player.Smb().Keys;
    }

    public void Forget(Entity player) => _held.Remove(player);

    public void Clear()
    {
        Array.Clear(_counts);
        _held.Clear();
        _wrapped.Clear();
    }

    /// <summary>Lets a key be picked up although the team already has one like it.</summary>
    internal void Wrap(Entity key)
    {
        if (!_wrapped.Add(key)) return;
        key.Touch = (self, other) =>
        {
            if (!Enabled || self.Smb().Item is not { } item || !Qc.IsPlayer(other))
            {
                QuakeItemManager.Touched(self, other);
                return;
            }
            SmbState state = other.Smb();
            int bit = (int)item.Amount, had = state.Keys & bit;
            state.Keys &= ~bit;
            if (!QuakeItemManager.Touched(self, other))
            {
                state.Keys |= had;
                return;
            }
            // In cooperative play a key stays for the others; a shared one is gone.
            QuakeItemManager.Hide(item);
            _counts[Index(bit)]++;
            HandOut();
        };
    }

    private void HandOut()
    {
        foreach (Player player in PlayerRespawn.Living())
        {
            Equip(player);
            _held[player] = player.Smb().Keys;
        }
    }

    private void Equip(Player player)
    {
        SmbState state = player.Smb();
        for (int i = 0; i < Kinds.Length; i++) state.Keys = _counts[i] > 0 ? state.Keys | Kinds[i] : state.Keys & ~Kinds[i];
    }

    private static int Index(int key) => BitOperations.TrailingZeroCount(key) switch { 8 => 0, 9 => 1, _ => 2 };
}
