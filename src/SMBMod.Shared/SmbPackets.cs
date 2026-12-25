namespace SMBMod.Shared;

// The payload layouts of the SmbNetEvents messages, used by BOTH ends: the server fills a message object and
// calls Write, the client calls TryRead on the same type. The packets in this file start with a version byte;
// a client that does not know the version ignores the message.
//
// Reading into an existing object replaces all of it. A TryRead that returns false may have changed part of
// the object, so callers read into a spare and swap (see SMBMod.Client.ClientState).

public static class SmbPackets
{
    public const byte Version = 1;
    /// <summary>The largest payload the server may send to a client mod, and a client mod to the server.</summary>
    public const int MaxServerPayload = 4096, MaxClientPayload = 1024;

    internal static bool Begin(ref PacketReader r) => r.U8() == Version && !r.Failed;
}

[Flags]
public enum HudFlags
{
    None = 0,
    ShowScores = 1 << 0,
    Intermission = 1 << 1,
    Deathmatch = 1 << 2,
    Coop = 1 << 3,
    Horde = 1 << 4,
    TowerDefence = 1 << 5,
    /// <summary>The player's class uses mana instead of ammunition.</summary>
    Mana = 1 << 6,
    /// <summary>The server wants the original status bar hidden (cut scene, camera).</summary>
    Hidden = 1 << 7,
}

public enum ArmorKind : byte { None, Green, Yellow, Red, Mage, Tech, Heavy }

public enum AmmoKind : byte { None, Shells, Nails, Rockets, Cells, LavaNails, MultiRockets, Plasma, Drills }

/// <summary><see cref="SmbNetEvents.HudSnapshot"/>: what the status bar shows about the player.</summary>
public sealed class HudSnapshotMessage
{
    public const int WeaponSlots = 10, AmmoKinds = 7;

    public SmbHudSnapshot Core;
    public HudFlags Flags;
    public int Health, ArmorValue;
    public ArmorKind Armor;
    /// <summary>Bit n = the weapon on number key n+1 is owned (bit 9 is key 0).</summary>
    public int WeaponsOwned;
    /// <summary>0 to 9, or 255 for a weapon that has no slot (the Game Boy, a champion's weapon).</summary>
    public int ActiveSlot;
    public AmmoKind ActiveAmmo;
    /// <summary>Rounds left for the active weapon; negative = it uses none.</summary>
    public int ActiveAmmoCount;
    /// <summary>Indexed by <see cref="AmmoKind"/> - 1, shells to plasma.</summary>
    public readonly short[] Ammo = new short[AmmoKinds];
    /// <summary>Bit 0 silver key, bit 1 gold key, bit 2 the mission key.</summary>
    public int Keys;
    /// <summary>Bits 0 to 3, the four runes.</summary>
    public int Runes;
    public int Mana, Gold;
    public int Frags, Place, LeadDifference;
    public int MonstersKilled, MonstersTotal, SecretsFound, SecretsTotal;
    public int Skill;
    /// <summary>Tower defence: fuel in the tank and defence units in use.</summary>
    public int Fuel, FuelMax, DefenceUnits, DefenceUnitsMax;
    /// <summary>These three only ever count up (and wrap): a change means a hit landed, a kill was made, an item was taken.</summary>
    public int HitCounter, KillCounter, PickupCounter;
    public readonly FixedText WeaponName = new(32), PickupName = new(48), MapTitle = new(96);

    public bool Has(HudFlags flag) => (Flags & flag) != 0;

    public void Write(ref PacketWriter w)
    {
        var hud = Core;
        hud.Health = Health;
        hud.Armor = ArmorValue;
        hud.ArmorType = (QuakeArmorType)Armor;
        hud.Runes = (QuakeRunes)Runes;
        hud.Skill = (QuakeSkill)Skill;
        hud.Mana = (byte)Mana;
        hud.Gold = Gold;
        hud.Flags = Flags;
        hud.Frags = Frags;
        hud.ActiveAmmo = ActiveAmmo;
        hud.ActiveAmmoCount = ActiveAmmoCount;
        hud.MonstersKilled = MonstersKilled;
        hud.MonstersTotal = MonstersTotal;
        hud.SecretsFound = SecretsFound;
        hud.SecretsTotal = SecretsTotal;
        Write(ref w, hud, this);
    }

    internal static void Write(ref PacketWriter w, in SmbHudSnapshot h, HudSnapshotMessage? ui)
    {
        w.U8(SmbPackets.Version);
        w.I32((int)h.Flags); w.I16(h.Health); w.I16(h.Armor); w.U8((int)h.ArmorType);
        w.U16(ui?.WeaponsOwned ?? (int)(h.Weapons & 1023));
        w.U8(ui?.ActiveSlot ?? (h.ActiveWeapon < WeaponSlots ? h.ActiveWeapon : 255));
        w.U8((int)h.ActiveAmmo); w.I16(h.ActiveAmmoCount);
        if (ui != null) foreach (short count in ui.Ammo) w.I16(count);
        else
        {
            w.I16(h.Shells); w.I16(h.Nails); w.I16(h.Rockets); w.I16(h.Cells);
            w.I16(h.LavaNails); w.I16(h.MultiRockets); w.I16(h.Plasma);
        }
        w.U8(ui?.Keys ?? (((int)h.Items >> 8) & 3)); w.U8((int)h.Runes); w.I16(h.Mana); w.I32(h.Gold);
        w.I16(h.Frags); w.U8(ui?.Place ?? 0); w.I16(ui?.LeadDifference ?? 0);
        w.U16(h.MonstersKilled); w.U16(h.MonstersTotal); w.U16(h.SecretsFound); w.U16(h.SecretsTotal); w.U8((int)h.Skill);
        w.U16(ui?.Fuel ?? 0); w.U16(ui?.FuelMax ?? 0); w.U16(ui?.DefenceUnits ?? 0); w.U16(ui?.DefenceUnitsMax ?? 0);
        w.U8(ui?.HitCounter ?? 0); w.U8(ui?.KillCounter ?? 0); w.U8(ui?.PickupCounter ?? 0);
        if (ui != null) { w.Text(ui.WeaponName); w.Text(ui.PickupName); w.Text(ui.MapTitle); }
        else { w.Text(h.WeaponName.AsSpan()); w.Text(ReadOnlySpan<char>.Empty); w.Text(h.MapTitle.AsSpan()); }
        w.I16(h.MaxHealth); w.I32((int)h.Items); w.I32((int)h.Powerups); w.I32((int)h.Passives);
        w.I32((int)h.Weapons); w.I32((int)(h.Weapons >> 32)); w.U8(h.ActiveWeapon);
        w.U8(h.Champion); w.U8((int)h.WorldType); w.F32(h.Air); w.U8((int)h.MoveState);
        w.I32(h.TrickScore); w.F32(h.RunTime); w.U8(h.Checkpoint);
        var timers = h;
        for (int i = 0; i < SmbHudSnapshot.PowerupCount; i++)
            if (((int)h.Powerups & (1 << i)) != 0) w.F32(timers.PowerupTimers[i]);
    }

    public bool TryRead(ReadOnlySpan<byte> payload)
    {
        PacketReader r = new(payload);
        if (!SmbPackets.Begin(ref r)) return false;
        Flags = (HudFlags)r.I32(); Health = r.I16(); ArmorValue = r.I16(); Armor = (ArmorKind)r.U8();
        WeaponsOwned = r.U16(); ActiveSlot = r.U8(); ActiveAmmo = (AmmoKind)r.U8(); ActiveAmmoCount = r.I16();
        for (int i = 0; i < Ammo.Length; i++) Ammo[i] = (short)r.I16();
        Keys = r.U8(); Runes = r.U8(); Mana = r.I16(); Gold = r.I32();
        Frags = r.I16(); Place = r.U8(); LeadDifference = r.I16();
        MonstersKilled = r.U16(); MonstersTotal = r.U16(); SecretsFound = r.U16(); SecretsTotal = r.U16(); Skill = r.U8();
        Fuel = r.U16(); FuelMax = r.U16(); DefenceUnits = r.U16(); DefenceUnitsMax = r.U16();
        HitCounter = r.U8(); KillCounter = r.U8(); PickupCounter = r.U8();
        r.Text(WeaponName); r.Text(PickupName); r.Text(MapTitle);
        Core = new()
        {
            Flags = Flags, Health = Health, Armor = ArmorValue, ArmorType = (QuakeArmorType)Armor,
            ActiveAmmo = ActiveAmmo, ActiveAmmoCount = ActiveAmmoCount, Frags = Frags,
            Shells = Ammo[0], Nails = Ammo[1], Rockets = Ammo[2], Cells = Ammo[3],
            LavaNails = Ammo[4], MultiRockets = Ammo[5], Plasma = Ammo[6],
            Runes = (QuakeRunes)Runes, Mana = (byte)Mana, Gold = Gold, Skill = (QuakeSkill)Skill,
            MonstersKilled = MonstersKilled, MonstersTotal = MonstersTotal, SecretsFound = SecretsFound, SecretsTotal = SecretsTotal,
            MaxHealth = r.I16(), Items = (QuakeItems)r.I32(), Powerups = (QuakePowerups)r.I32(), Passives = (QuakePassives)r.I32(),
            Weapons = (uint)r.I32() | ((long)r.I32() << 32), ActiveWeapon = (byte)r.U8(),
            Champion = (byte)r.U8(), WorldType = (QuakeWorldType)r.U8(), Air = r.F32(), MoveState = (SmbMoveState)r.U8(),
            TrickScore = r.I32(), RunTime = r.F32(), Checkpoint = (byte)r.U8(),
        };
        for (int i = 0; i < SmbHudSnapshot.PowerupCount; i++)
            if (((int)Core.Powerups & (1 << i)) != 0) Core.PowerupTimers[i] = r.F32();
        return !r.Failed;
    }
}

[Flags]
public enum CenterPrintStyle : byte { None = 0, Bold = 1, Typewriter = 2 }

/// <summary><see cref="SmbNetEvents.CenterPrint"/>.</summary>
public sealed class CenterPrintMessage
{
    /// <summary>A message replaces an earlier one with the same id; 0 = no id. An empty text removes that message.</summary>
    public int Id;
    public SmbCenterPrintStyle SourceStyle;
    public CenterPrintStyle Style;
    /// <summary>Seconds; 0 = the default, negative = until replaced.</summary>
    public float Duration;
    /// <summary>Above 0: <c>^COUNT</c> in the text is replaced by this number, which drops by one every <see cref="Duration"/>.</summary>
    public int Count;
    public readonly FixedText Title = new(96), Text = new(1024);

    public void Write(ref PacketWriter w)
    {
        w.U8(SmbPackets.Version); w.U16(Id); w.U8((int)Style); w.F32(Duration); w.U16(Count); w.Text(Title); w.Text(Text); w.U8((int)SourceStyle);
    }

    public bool TryRead(ReadOnlySpan<byte> payload)
    {
        PacketReader r = new(payload);
        if (!SmbPackets.Begin(ref r)) return false;
        Id = r.U16(); Style = (CenterPrintStyle)r.U8(); Duration = r.F32(); Count = r.U16();
        r.Text(Title); r.Text(Text); SourceStyle = (SmbCenterPrintStyle)r.U8();
        return !r.Failed;
    }
}

public enum ShopCategory : byte { Weapons, Ammo, Armor, Powerups, Upgrades, Champions }

[Flags]
public enum ShopItemFlags : byte { None = 0, Owned = 1, Unavailable = 2 }

public sealed class ShopItem
{
    public int Id, Cost;
    public ShopCategory Category;
    public ShopItemFlags Flags;
    public readonly FixedText Name = new(40), Description = new(160), Icon = new(48);
}

/// <summary>
/// <see cref="SmbNetEvents.ShopState"/>. A catalogue too large for one message goes in several, each saying
/// where its items start; a message with no items changes only the gold and whether the shop is open.
/// </summary>
public sealed class ShopStateMessage
{
    public const int MaxItems = 64, Categories = 6;

    public bool Open;
    /// <summary>The player may open the shop with the shop key right now.</summary>
    public bool MayOpen;
    public int Gold;
    /// <summary>Items in the whole catalogue, not in this message.</summary>
    public int Total;
    public readonly ShopItem[] Items = CreateItems();

    private static ShopItem[] CreateItems()
    {
        ShopItem[] items = new ShopItem[MaxItems];
        for (int i = 0; i < items.Length; i++) items[i] = new ShopItem();
        return items;
    }

    /// <summary>
    /// Writes as many items from <paramref name="first"/> on as fit, and returns how many. Call again with
    /// <paramref name="first"/> advanced by that until <see cref="Total"/> is reached.
    /// </summary>
    public int Write(ref PacketWriter w, int first = 0, bool withItems = true)
    {
        w.U8(SmbPackets.Version); w.U8((Open ? 1 : 0) | (MayOpen ? 2 : 0) | (withItems ? 4 : 0)); w.I32(Gold);
        if (!withItems) return 0;
        w.U8(Total); w.U8(first);
        int written = 0;
        while (first + written < Math.Min(Total, MaxItems))
        {
            ShopItem item = Items[first + written];
            int size = 8 + 6 + System.Text.Encoding.UTF8.GetByteCount(item.Name.Span)
                + System.Text.Encoding.UTF8.GetByteCount(item.Description.Span) + System.Text.Encoding.UTF8.GetByteCount(item.Icon.Span);
            if (w.Length + size + 1 > SmbPackets.MaxServerPayload) break;
            w.U8(1); w.U16(item.Id); w.U8((int)item.Category); w.U16(item.Cost); w.U8((int)item.Flags);
            w.Text(item.Name); w.Text(item.Description); w.Text(item.Icon);
            written++;
        }
        w.U8(0);
        return written;
    }

    public bool TryRead(ReadOnlySpan<byte> payload)
    {
        PacketReader r = new(payload);
        if (!SmbPackets.Begin(ref r)) return false;
        int flags = r.U8();
        int gold = r.I32();
        if (r.Failed) return false;
        (Open, MayOpen, Gold) = ((flags & 1) != 0, (flags & 2) != 0, gold);
        if ((flags & 4) == 0) return true;
        int total = Math.Min(r.U8(), MaxItems), index = r.U8();
        while (r.U8() != 0 && !r.Failed)
        {
            if (index >= total) return false;
            ShopItem item = Items[index++];
            item.Id = r.U16(); item.Category = (ShopCategory)Math.Min(r.U8(), Categories - 1); item.Cost = r.U16(); item.Flags = (ShopItemFlags)r.U8();
            r.Text(item.Name); r.Text(item.Description); r.Text(item.Icon);
        }
        if (r.Failed) return false;
        Total = total;
        return true;
    }
}

public sealed class RadialEntry
{
    public int Id;
    public bool Disabled;
    public readonly FixedText Label = new(32), Icon = new(48);
}

/// <summary><see cref="SmbNetEvents.RadialMenuState"/>: what the wheel offers, and whether the server wants it open.</summary>
public sealed class RadialMenuMessage
{
    public const int MaxEntries = 16;

    public int MenuId;
    public bool Open;
    /// <summary>Index of the entry in use now, or 255.</summary>
    public int Current = 255;
    public int Count;
    public readonly FixedText Title = new(48);
    public readonly RadialEntry[] Entries = CreateEntries();

    private static RadialEntry[] CreateEntries()
    {
        RadialEntry[] entries = new RadialEntry[MaxEntries];
        for (int i = 0; i < entries.Length; i++) entries[i] = new RadialEntry();
        return entries;
    }

    public void Write(ref PacketWriter w)
    {
        int count = Math.Min(Count, MaxEntries);
        w.U8(SmbPackets.Version); w.U8(MenuId); w.U8(Open ? 1 : 0); w.U8(Current); w.Text(Title); w.U8(count);
        for (int i = 0; i < count; i++)
        {
            RadialEntry entry = Entries[i];
            w.U8(entry.Id); w.U8(entry.Disabled ? 1 : 0); w.Text(entry.Label); w.Text(entry.Icon);
        }
    }

    public bool TryRead(ReadOnlySpan<byte> payload)
    {
        PacketReader r = new(payload);
        if (!SmbPackets.Begin(ref r)) return false;
        MenuId = r.U8(); Open = r.U8() != 0; Current = r.U8(); r.Text(Title);
        int count = r.U8();
        if (r.Failed || count > MaxEntries) return false;
        for (int i = 0; i < count; i++)
        {
            RadialEntry entry = Entries[i];
            entry.Id = r.U8(); entry.Disabled = r.U8() != 0; r.Text(entry.Label); r.Text(entry.Icon);
        }
        Count = count;
        return !r.Failed;
    }
}

/// <summary><see cref="SmbNetEvents.VoteState"/>.</summary>
public sealed class VoteStateMessage
{
    public bool Active;
    public int Yes, No, Needed;
    /// <summary>1 yes, -1 no, 0 not voted.</summary>
    public int MyVote;
    public float TimeLeft, Duration;
    public readonly FixedText Prompt = new(160);

    public void Write(ref PacketWriter w)
    {
        w.U8(SmbPackets.Version); w.U8(Active ? 1 : 0); w.U8(Yes); w.U8(No); w.U8(Needed); w.U8(MyVote + 1);
        w.F32(TimeLeft); w.F32(Duration); w.Text(Prompt);
    }

    public bool TryRead(ReadOnlySpan<byte> payload)
    {
        PacketReader r = new(payload);
        if (!SmbPackets.Begin(ref r)) return false;
        Active = r.U8() != 0; Yes = r.U8(); No = r.U8(); Needed = r.U8(); MyVote = Math.Clamp(r.U8() - 1, -1, 1);
        TimeLeft = r.F32(); Duration = r.F32(); r.Text(Prompt);
        return !r.Failed;
    }
}

/// <summary><see cref="SmbNetEvents.ChampionState"/>. Champion 0 = none.</summary>
public sealed class ChampionStateMessage
{
    public int ChampionId;
    public bool AbilityActive;
    public int Charges;
    public float AbilityCooldown, AbilityCooldownMax, PassiveCooldown, PassiveCooldownMax;
    /// <summary><see cref="FacePrefix"/> goes in front of the status bar's face picture names, e.g. <c>gfx/quake/ranger_</c>.</summary>
    public readonly FixedText Name = new(32), AbilityName = new(32), PassiveName = new(32), FacePrefix = new(48);

    public void Write(ref PacketWriter w)
    {
        w.U8(SmbPackets.Version); w.U8(ChampionId); w.U8(AbilityActive ? 1 : 0); w.U8(Charges);
        w.F32(AbilityCooldown); w.F32(AbilityCooldownMax); w.F32(PassiveCooldown); w.F32(PassiveCooldownMax);
        w.Text(Name); w.Text(AbilityName); w.Text(PassiveName); w.Text(FacePrefix);
    }

    public bool TryRead(ReadOnlySpan<byte> payload)
    {
        PacketReader r = new(payload);
        if (!SmbPackets.Begin(ref r)) return false;
        ChampionId = r.U8(); AbilityActive = r.U8() != 0; Charges = r.U8();
        AbilityCooldown = r.F32(); AbilityCooldownMax = r.F32(); PassiveCooldown = r.F32(); PassiveCooldownMax = r.F32();
        r.Text(Name); r.Text(AbilityName); r.Text(PassiveName); r.Text(FacePrefix);
        return !r.Failed;
    }
}

[Flags]
public enum WaveFlags : byte { None = 0, Active = 1, TowerDefence = 2, Boss = 4, BossFrozen = 8 }

public enum WavePhase : byte { Loading, Build, Combat, Victory }

/// <summary><see cref="SmbNetEvents.HordeWaveState"/>, for Horde and tower defence.</summary>
public sealed class HordeWaveMessage
{
    public WaveFlags Flags;
    public WavePhase Phase;
    public int Wave, WaveCount, MonstersRemaining, MonstersTotal, Lives;
    /// <summary>Seconds until the phase ends; 0 = it has no clock.</summary>
    public float PhaseTimeLeft;
    public float BossHealth, BossHealthMax;
    public readonly FixedText BossName = new(48), BossDescription = new(96);

    public bool Has(WaveFlags flag) => (Flags & flag) != 0;

    public void Write(ref PacketWriter w)
    {
        w.U8(SmbPackets.Version); w.U8((int)Flags); w.U8((int)Phase); w.U16(Wave); w.U16(WaveCount);
        w.U16(MonstersRemaining); w.U16(MonstersTotal); w.U8(Lives); w.F32(PhaseTimeLeft);
        w.F32(BossHealth); w.F32(BossHealthMax); w.Text(BossName); w.Text(BossDescription);
    }

    public bool TryRead(ReadOnlySpan<byte> payload)
    {
        PacketReader r = new(payload);
        if (!SmbPackets.Begin(ref r)) return false;
        Flags = (WaveFlags)r.U8(); Phase = (WavePhase)Math.Min(r.U8(), 3); Wave = r.U16(); WaveCount = r.U16();
        MonstersRemaining = r.U16(); MonstersTotal = r.U16(); Lives = r.U8(); PhaseTimeLeft = r.F32();
        BossHealth = r.F32(); BossHealthMax = r.F32(); r.Text(BossName); r.Text(BossDescription);
        return !r.Failed;
    }
}

public enum StatusEffect : byte
{
    None, Quad, Pentagram, Ring, Biosuit, Wetsuit, Empathy, PowerShield, Antigrav, Sharpshooter, Vampirism, Berserk,
    Burning, Poisoned, Corrosion, Slowness, Weakness, Withering, Levitation, Confused, Inked, Golden, Darkness,
    FieldGenerator, JumpBoots, DoubleJumpBoots, JesterBuff, JesterCurse, NoRepairs, NoPickups, TacoPower,
    JesterSpeed = 31, JesterJumpBoost = 32,
    Count,
}

/// <summary><see cref="SmbNetEvents.StatusEffectsSync"/>: every effect the player has; one not listed has ended.</summary>
public sealed class StatusEffectsMessage
{
    public const int Persistent = -1;

    /// <summary>Seconds left by <see cref="StatusEffect"/>; 0 = not active, negative = no end.</summary>
    public readonly float[] TimeLeft = new float[(int)StatusEffect.Count];

    public void Write(ref PacketWriter w)
    {
        Write(ref w, TimeLeft);
    }

    public static void Write(ref PacketWriter w, scoped ReadOnlySpan<float> times)
    {
        int count = 0;
        foreach (float left in times) if (left != 0) count++;
        w.U8(SmbPackets.Version); w.U8(count);
        for (int i = 0; i < times.Length; i++)
            if (times[i] != 0) { w.U8(i); w.F32(times[i]); }
    }

    public bool TryRead(ReadOnlySpan<byte> payload)
    {
        PacketReader r = new(payload);
        if (!SmbPackets.Begin(ref r)) return false;
        Array.Clear(TimeLeft);
        for (int count = r.U8(); count > 0 && !r.Failed; count--)
        {
            int id = r.U8();
            float left = r.F32();
            if (id > 0 && id < TimeLeft.Length) TimeLeft[id] = left; // an effect newer than this client is skipped
        }
        return !r.Failed && r.Remaining == 0;
    }
}

public enum ParticleKind : byte { Explosion, Blood, Spark, Beam, Teleport, Pickup, Fire, Lightning }

/// <summary><see cref="SmbNetEvents.ParticleEffect"/>. World positions; <c>End</c> matters for beams only.</summary>
public struct ParticleMessage
{
    public SmbParticleKind SourceKind;
    public int Count;
    public byte Color;
    public ParticleKind Kind;
    public float X, Y, Z, EndX, EndY, EndZ;
    public float Lifetime, Size;
    /// <summary>0xRRGGBBAA; 0 = the kind's own colour.</summary>
    public uint Rgba;

    public readonly void Write(ref PacketWriter w)
    {
        w.U8(SmbPackets.Version); w.U8((int)Kind); w.F32(X); w.F32(Y); w.F32(Z); w.F32(EndX); w.F32(EndY); w.F32(EndZ);
        w.F32(Lifetime); w.F32(Size); w.I32((int)Rgba); w.U8((int)SourceKind); w.U16(Count); w.U8(Color);
    }

    public bool TryRead(ReadOnlySpan<byte> payload)
    {
        PacketReader r = new(payload);
        if (!SmbPackets.Begin(ref r)) return false;
        Kind = (ParticleKind)Math.Min(r.U8(), (int)ParticleKind.Lightning);
        X = r.F32(); Y = r.F32(); Z = r.F32(); EndX = r.F32(); EndY = r.F32(); EndZ = r.F32();
        Lifetime = r.F32(); Size = r.F32(); Rgba = (uint)r.I32(); SourceKind = (SmbParticleKind)r.U8(); Count = r.U16(); Color = (byte)r.U8();
        return !r.Failed;
    }
}

[Flags]
public enum NameplateFlags : byte { None = 0, Friend = 1, Monster = 2, Boss = 4, Dead = 8 }

public sealed class Nameplate
{
    public int EntityIndex;
    public NameplateFlags Flags;
    /// <summary>Percent of the maximum, 0 to 100.</summary>
    public int Health, Armor;
    public readonly FixedText Name = new(32);
}

/// <summary><see cref="SmbNetEvents.Nameplates"/>: replaces the whole list.</summary>
public sealed class NameplatesMessage
{
    public const int MaxPlates = 64;

    public int Count;
    public readonly Nameplate[] Plates = CreatePlates();

    private static Nameplate[] CreatePlates()
    {
        Nameplate[] plates = new Nameplate[MaxPlates];
        for (int i = 0; i < plates.Length; i++) plates[i] = new Nameplate();
        return plates;
    }

    public void Write(ref PacketWriter w)
    {
        int count = Math.Min(Count, MaxPlates);
        w.U8(SmbPackets.Version); w.U8(count);
        for (int i = 0; i < count; i++)
        {
            Nameplate plate = Plates[i];
            w.U16(plate.EntityIndex); w.U8((int)plate.Flags); w.U8(plate.Health); w.U8(plate.Armor); w.Text(plate.Name);
        }
    }

    public bool TryRead(ReadOnlySpan<byte> payload)
    {
        PacketReader r = new(payload);
        if (!SmbPackets.Begin(ref r)) return false;
        int count = r.U8();
        if (r.Failed || count > MaxPlates) return false;
        for (int i = 0; i < count; i++)
        {
            Nameplate plate = Plates[i];
            plate.EntityIndex = r.U16(); plate.Flags = (NameplateFlags)r.U8(); plate.Health = r.U8(); plate.Armor = r.U8(); r.Text(plate.Name);
        }
        Count = count;
        return !r.Failed;
    }
}

public sealed class ScoreRow
{
    public int Frags, Deaths, Ping, PacketLoss;
    public bool IsSelf;
    public readonly FixedText Name = new(48);
}

/// <summary><see cref="SmbNetEvents.Scoreboard"/>: the players, best first.</summary>
public sealed class ScoreboardMessage
{
    public const int MaxRows = 16;

    public int Count;
    public readonly ScoreRow[] Rows = CreateRows();

    private static ScoreRow[] CreateRows()
    {
        ScoreRow[] rows = new ScoreRow[MaxRows];
        for (int i = 0; i < rows.Length; i++) rows[i] = new ScoreRow();
        return rows;
    }

    public void Write(ref PacketWriter w)
    {
        int count = Math.Min(Count, MaxRows);
        w.U8(SmbPackets.Version); w.U8(count);
        for (int i = 0; i < count; i++)
        {
            ScoreRow row = Rows[i];
            w.I16(row.Frags); w.U16(row.Deaths); w.U16(row.Ping); w.U8(row.PacketLoss); w.U8(row.IsSelf ? 1 : 0); w.Text(row.Name);
        }
    }

    public bool TryRead(ReadOnlySpan<byte> payload)
    {
        PacketReader r = new(payload);
        if (!SmbPackets.Begin(ref r)) return false;
        int count = r.U8();
        if (r.Failed || count > MaxRows) return false;
        for (int i = 0; i < count; i++)
        {
            ScoreRow row = Rows[i];
            row.Frags = r.I16(); row.Deaths = r.U16(); row.Ping = r.U16(); row.PacketLoss = r.U8(); row.IsSelf = r.U8() != 0; r.Text(row.Name);
        }
        Count = count;
        return !r.Failed;
    }
}
