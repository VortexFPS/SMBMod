namespace SMBMod.Shared;

/// <summary>Everything the Quake status bar shows for one player. Sent as <see cref="SmbNetEvents.HudSnapshot"/>.</summary>
public struct SmbHudSnapshot : IEquatable<SmbHudSnapshot>
{
    public const byte Version = 1;

    /// <summary>Always enough room for one encoded snapshot.</summary>
    public const int MaxSize = 256;

    public const int PowerupCount = 17;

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

    /// <summary>Encodes into <paramref name="destination"/>; returns the byte count, or -1 when it does not fit.</summary>
    public readonly int Write(Span<byte> destination)
    {
        var w = new SmbWireWriter(destination);
        w.Byte(Version);
        w.Int16(Health);
        w.Int16(MaxHealth);
        w.UInt16(Armor);
        w.Byte((byte)ArmorType);
        w.Int32((int)Items);
        w.Int32((int)Powerups);
        w.Int32((int)Passives);
        w.Byte((byte)Runes);
        w.Int64(Weapons);
        w.Byte(ActiveWeapon);
        w.UInt16(Shells);
        w.UInt16(Nails);
        w.UInt16(Rockets);
        w.UInt16(Cells);
        w.UInt16(LavaNails);
        w.UInt16(MultiRockets);
        w.UInt16(Plasma);
        w.Int32(Gold);
        w.Byte(Champion);
        w.Byte(Mana);
        w.Byte((byte)WorldType);
        w.Byte((byte)Skill);
        w.UInt16(SecretsFound);
        w.UInt16(SecretsTotal);
        w.UInt16(MonstersKilled);
        w.UInt16(MonstersTotal);
        w.Single(Air);
        w.Byte((byte)MoveState);
        w.Int32(TrickScore);
        w.Single(RunTime);
        w.Byte(Checkpoint);

        // Only active powerups carry a timer: the mask above says which ones follow.
        ReadOnlySpan<float> timers = _powerupTimes;
        for (int i = 0; i < PowerupCount; i++)
            if (((int)Powerups & (1 << i)) != 0)
                w.Single(timers[i]);

        return w.Failed ? -1 : w.Length;
    }

    public static bool TryRead(ReadOnlySpan<byte> source, out SmbHudSnapshot snapshot)
    {
        snapshot = default;
        var r = new SmbWireReader(source);
        if (r.Byte() != Version) return false;
        snapshot.Health = r.Int16();
        snapshot.MaxHealth = r.Int16();
        snapshot.Armor = r.UInt16();
        snapshot.ArmorType = (QuakeArmorType)r.Byte();
        snapshot.Items = (QuakeItems)r.Int32();
        snapshot.Powerups = (QuakePowerups)r.Int32();
        snapshot.Passives = (QuakePassives)r.Int32();
        snapshot.Runes = (QuakeRunes)r.Byte();
        snapshot.Weapons = r.Int64();
        snapshot.ActiveWeapon = r.Byte();
        snapshot.Shells = r.UInt16();
        snapshot.Nails = r.UInt16();
        snapshot.Rockets = r.UInt16();
        snapshot.Cells = r.UInt16();
        snapshot.LavaNails = r.UInt16();
        snapshot.MultiRockets = r.UInt16();
        snapshot.Plasma = r.UInt16();
        snapshot.Gold = r.Int32();
        snapshot.Champion = r.Byte();
        snapshot.Mana = r.Byte();
        snapshot.WorldType = (QuakeWorldType)r.Byte();
        snapshot.Skill = (QuakeSkill)r.Byte();
        snapshot.SecretsFound = r.UInt16();
        snapshot.SecretsTotal = r.UInt16();
        snapshot.MonstersKilled = r.UInt16();
        snapshot.MonstersTotal = r.UInt16();
        snapshot.Air = r.Single();
        snapshot.MoveState = (SmbMoveState)r.Byte();
        snapshot.TrickScore = r.Int32();
        snapshot.RunTime = r.Single();
        snapshot.Checkpoint = r.Byte();
        for (int i = 0; i < PowerupCount; i++)
            if (((int)snapshot.Powerups & (1 << i)) != 0)
                snapshot.PowerupTimers[i] = r.Single();

        if (!r.Failed) return true;
        snapshot = default;
        return false;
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
    public const int MaxSize = MaxTextBytes + 7;

    public int Write(Span<byte> destination)
    {
        var w = new SmbWireWriter(destination);
        w.Byte((byte)Style);
        w.Single(Duration);
        w.String(Text, MaxTextBytes);
        return w.Failed ? -1 : w.Length;
    }

    public static bool TryRead(ReadOnlySpan<byte> source, out SmbCenterPrint message)
    {
        var r = new SmbWireReader(source);
        var style = (SmbCenterPrintStyle)r.Byte();
        float duration = r.Single();
        string text = r.String();
        message = r.Failed ? default : new SmbCenterPrint(text, duration, style);
        return !r.Failed;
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
    public const int Size = 32;

    public int Write(Span<byte> destination)
    {
        var w = new SmbWireWriter(destination);
        w.Byte((byte)Kind);
        w.Single(X);
        w.Single(Y);
        w.Single(Z);
        w.Single(EndX);
        w.Single(EndY);
        w.Single(EndZ);
        w.UInt16(Count);
        w.Byte(Color);
        w.Single(Duration);
        return w.Failed ? -1 : w.Length;
    }

    public static bool TryRead(ReadOnlySpan<byte> source, out SmbParticleEffect effect)
    {
        var r = new SmbWireReader(source);
        effect = new SmbParticleEffect(
            (SmbParticleKind)r.Byte(),
            r.Single(), r.Single(), r.Single(),
            r.Single(), r.Single(), r.Single(),
            r.UInt16(), r.Byte(), r.Single());
        if (!r.Failed) return true;
        effect = default;
        return false;
    }
}
