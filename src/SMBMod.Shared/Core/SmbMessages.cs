namespace SMBMod.Shared;

/// <summary>Everything the Quake status bar shows for one player. Sent as <see cref="SmbNetEvents.HudSnapshot"/>.</summary>
public struct SmbHudSnapshot : IEquatable<SmbHudSnapshot>
{
    public const byte Version = SmbPackets.Version;

    /// <summary>Always enough room for one encoded snapshot.</summary>
    public const int MaxSize = 768;
    public string? MapTitle;
    public string? WeaponName;

    public const int PowerupCount = 17;

    public HudFlags Flags;
    public int Frags;
    public AmmoKind ActiveAmmo;
    public int ActiveAmmoCount;
    public int Health;
    public int MaxHealth;
    public int Armor;
    public QuakeArmorType ArmorType;
    public QuakeItems Items;
    public QuakePowerups Powerups;
    public QuakePassives Passives;
    public QuakeRunes Runes;

    /// <summary>Bit <c>n</c> set: <see cref="QuakeWeapon"/> <c>n</c> is owned. 64 bits leave room for the mod's own guns.</summary>
    public long Weapons;
    public byte ActiveWeapon;

    public int Shells;
    public int Nails;
    public int Rockets;
    public int Cells;
    public int LavaNails;
    public int MultiRockets;
    public int Plasma;

    public int Gold;
    public byte Champion;
    public byte Mana;
    public QuakeWorldType WorldType;
    public QuakeSkill Skill;

    public int SecretsFound;
    public int SecretsTotal;
    public int MonstersKilled;
    public int MonstersTotal;

    /// <summary>Seconds of air left while the head is under water; negative when not submerged.</summary>
    public float Air;

    public SmbMoveState MoveState;
    public int TrickScore;
    public float RunTime;
    public byte Checkpoint;

    private PowerupTimes _powerupTimes;

    /// <summary>Seconds left on each powerup, indexed by its bit number.</summary>
    [System.Diagnostics.CodeAnalysis.UnscopedRef]
    public Span<float> PowerupTimers => _powerupTimes;

    [System.Runtime.CompilerServices.InlineArray(PowerupCount)]
    private struct PowerupTimes
    {
        private float _first;
    }

    public readonly int Write(Span<byte> destination)
    {
        PacketWriter w = new(destination);
        HudSnapshotMessage.Write(ref w, this, null);
        return w.Failed ? -1 : w.Length;
    }

    public static bool TryRead(ReadOnlySpan<byte> source, out SmbHudSnapshot snapshot)
    {
        HudSnapshotMessage message = new();
        bool ok = message.TryRead(source);
        snapshot = ok ? message.Core : default;
        if (ok && !message.MapTitle.IsEmpty) snapshot.MapTitle = message.MapTitle.ToString();
        if (ok && !message.WeaponName.IsEmpty) snapshot.WeaponName = message.WeaponName.ToString();
        return ok;
    }

    public readonly bool Equals(SmbHudSnapshot other)
    {
        Span<byte> mine = stackalloc byte[MaxSize];
        Span<byte> theirs = stackalloc byte[MaxSize];
        return mine[..Write(mine)].SequenceEqual(theirs[..other.Write(theirs)]);
    }

    public override readonly bool Equals(object? obj) => obj is SmbHudSnapshot other && Equals(other);

    public override readonly int GetHashCode() => HashCode.Combine(Health, Armor, Items, Powerups, Weapons, Gold);
}

/// <summary>Special movement the client may want to show on the HUD.</summary>
[Flags]
public enum SmbMoveState : byte
{
    None = 0,
    Sliding = 1,
    Skating = 2,
    Grinding = 4,
    Grappling = 8,
    JumpRun = 16,
    BoardFalling = 32,
    GameBoy = 64,
    Frozen = 128,
}

/// <summary>Centre-of-screen text. Sent as <see cref="SmbNetEvents.CenterPrint"/>.</summary>
public readonly record struct SmbCenterPrint(string Text, float Duration, SmbCenterPrintStyle Style)
{
    public const int MaxTextBytes = 1024;
    public const int MaxSize = MaxTextBytes + 15;

    public int Write(Span<byte> destination)
    {
        var message = new CenterPrintMessage
        {
            Duration = Duration, SourceStyle = Style,
            Style = Style switch
            {
                SmbCenterPrintStyle.Story => CenterPrintStyle.Typewriter,
                SmbCenterPrintStyle.Normal => CenterPrintStyle.None,
                _ => CenterPrintStyle.Bold,
            },
        };
        Span<byte> bytes = stackalloc byte[MaxTextBytes];
        System.Text.Encoding.UTF8.GetEncoder().Convert(Text.AsSpan(), bytes, true, out int chars, out _, out _);
        message.Text.Set(Text.AsSpan(0, chars));
        PacketWriter w = new(destination);
        message.Write(ref w);
        return w.Failed ? -1 : w.Length;
    }

    public static bool TryRead(ReadOnlySpan<byte> source, out SmbCenterPrint message)
    {
        CenterPrintMessage m = new();
        bool ok = m.TryRead(source);
        message = ok ? new(m.Text.ToString(), m.Duration, m.SourceStyle) : default;
        return ok;
    }
}

/// <summary>A one-shot visual. Sent as <see cref="SmbNetEvents.ParticleEffect"/>.</summary>
/// <remarks><c>End</c> is the far end of a beam, the velocity of a spray, or the box size of a field.</remarks>
public readonly record struct SmbParticleEffect(
    SmbParticleKind Kind,
    float X, float Y, float Z,
    float EndX, float EndY, float EndZ,
    int Count = 1,
    byte Color = 0,
    float Duration = 0f)
{
    public const int Size = 42;

    public int Write(Span<byte> destination)
    {
        ParticleMessage m = new()
        {
            X = X, Y = Y, Z = Z, EndX = EndX, EndY = EndY, EndZ = EndZ, Lifetime = Duration,
            Count = Count, Color = Color, SourceKind = Kind,
            Kind = Kind switch
            {
                SmbParticleKind.Beam or SmbParticleKind.Grapple => ParticleKind.Beam,
                SmbParticleKind.Lightning => ParticleKind.Lightning,
                SmbParticleKind.Blood or SmbParticleKind.Gib => ParticleKind.Blood,
                SmbParticleKind.LavaSplash => ParticleKind.Fire,
                SmbParticleKind.TeleportFog => ParticleKind.Teleport,
                SmbParticleKind.Explosion or SmbParticleKind.TarExplosion => ParticleKind.Explosion,
                _ => ParticleKind.Spark,
            },
        };
        PacketWriter w = new(destination);
        m.Write(ref w);
        return w.Failed ? -1 : w.Length;
    }

    public static bool TryRead(ReadOnlySpan<byte> source, out SmbParticleEffect effect)
    {
        ParticleMessage m = default;
        bool ok = m.TryRead(source);
        effect = ok ? new(m.SourceKind, m.X, m.Y, m.Z, m.EndX, m.EndY, m.EndZ, m.Count, m.Color, m.Lifetime) : default;
        return ok;
    }
}
