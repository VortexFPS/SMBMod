using SMBMod.Shared;

namespace SMBMod.Client.Logic;

public struct LiveParticle
{
    public ParticleMessage Effect;
    public float Age;
    public uint Seed;
}

/// <summary>The effects in flight. Full = the newest replaces the oldest.</summary>
public sealed class ParticlePool
{
    public const int Capacity = 64;
    private const float MaxLifetime = 10f;

    private readonly LiveParticle[] _items = new LiveParticle[Capacity];
    private uint _seed = 1;

    public int Count { get; private set; }
    public ReadOnlySpan<LiveParticle> Items => _items.AsSpan(0, Count);

    public void Add(in ParticleMessage effect)
    {
        if (Count == Capacity)
        {
            Array.Copy(_items, 1, _items, 0, Capacity - 1);
            Count--;
        }
        ref LiveParticle item = ref _items[Count++];
        item.Effect = effect;
        if (effect.Rgba == 0) item.Effect.Rgba = DefaultColor(effect.Kind);
        item.Effect.Lifetime = effect.Lifetime <= 0f ? 0.5f : Math.Min(effect.Lifetime, MaxLifetime);
        item.Effect.Size = effect.Size <= 0f ? 32f : Math.Min(effect.Size, 1024f);
        item.Age = 0f;
        item.Seed = _seed = _seed * 1664525u + 1013904223u;
    }

    public void Advance(float dt)
    {
        int kept = 0;
        for (int i = 0; i < Count; i++)
        {
            _items[i].Age += dt;
            if (_items[i].Age < _items[i].Effect.Lifetime) _items[kept++] = _items[i];
        }
        Count = kept;
    }

    private static uint DefaultColor(ParticleKind kind) => kind switch
    {
        ParticleKind.Explosion => 0xFF9020FF,
        ParticleKind.Blood => 0xA00808FF,
        ParticleKind.Spark => 0xFFE080FF,
        ParticleKind.Beam => 0x60C0FFFF,
        ParticleKind.Teleport => 0xC080FFFF,
        ParticleKind.Pickup => 0xFFF0A0FF,
        ParticleKind.Fire => 0xFF6010FF,
        _ => 0xB0D8FFFF,
    };
}
