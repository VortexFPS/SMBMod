using SMBMod.Shared;
using SMBMod.Shared.GameBoy;

namespace SMBMod.Tests.Client;

public delegate void PacketBody(ref PacketWriter w);

/// <summary>Messages as the server would send them, encoded with the shared codec.</summary>
public static class SampleMessages
{
    public static byte[] Encode(PacketBody body)
    {
        PacketWriter w = new(new byte[SmbPackets.MaxServerPayload]);
        body(ref w);
        if (w.Failed) throw new InvalidOperationException("message too long");
        return w.Written.ToArray();
    }

    public static HudSnapshotMessage Hud()
    {
        HudSnapshotMessage m = new()
        {
            Flags = HudFlags.Horde | HudFlags.Deathmatch, Health = 73, ArmorValue = 120, Armor = ArmorKind.Yellow, WeaponsOwned = 0b0_0110_1111, ActiveSlot = 6,
            ActiveAmmo = AmmoKind.Rockets, ActiveAmmoCount = 9, Keys = 3, Runes = 5, Gold = 250, Frags = 12, Place = 2, LeadDifference = -3,
            MonstersKilled = 14, MonstersTotal = 40, SecretsFound = 1, SecretsTotal = 6, Skill = 3,
        };
        (m.Ammo[0], m.Ammo[1], m.Ammo[2], m.Ammo[3], m.Ammo[4]) = (25, 100, 9, 40, 12);
        m.WeaponName.Set("Rocket Launcher"); m.PickupName.Set("Quad Damage"); m.MapTitle.Set("e1m1: the Slipgate Complex");
        return m;
    }

    public static ShopStateMessage Shop(bool open = true)
    {
        ShopStateMessage m = new() { Open = open, MayOpen = true, Gold = 120, Total = 5 };
        Item(0, 101, ShopCategory.Weapons, 50, 0, "Super Nailgun", "Twice the nails, twice the fun", "inv_nail2");
        Item(1, 102, ShopCategory.Weapons, 500, 0, "Rocket Launcher", "Keep your distance", "inv_srock");
        Item(2, 110, ShopCategory.Ammo, 100, 0, "Ammo", "Fills every ammunition type", "sb_rocket");
        Item(3, 120, ShopCategory.Upgrades, 50, ShopItemFlags.Owned, "Bunny Boots", "Automatic jumps", "");
        Item(4, 3, ShopCategory.Champions, 0, ShopItemFlags.Owned, "Ranger", "The original", "");
        return m;

        void Item(int i, int id, ShopCategory category, int cost, ShopItemFlags flags, string name, string description, string icon)
        {
            ShopItem item = m.Items[i];
            (item.Id, item.Category, item.Cost, item.Flags) = (id, category, cost, flags);
            item.Name.Set(name); item.Description.Set(description); item.Icon.Set(icon);
        }
    }

    public static byte[] ShopBytes(ShopStateMessage m) => Encode((ref PacketWriter w) => m.Write(ref w));

    public static byte[] CenterPrint(string text, int id = 0, float duration = 3f, CenterPrintStyle style = CenterPrintStyle.None, int count = 0, string title = "")
    {
        CenterPrintMessage m = new() { Id = id, Duration = duration, Style = style, Count = count };
        m.Text.Set(text); m.Title.Set(title);
        return Encode((ref PacketWriter w) => m.Write(ref w));
    }

    public static byte[] Vote(int mine = 0, bool active = true)
    {
        VoteStateMessage m = new() { Active = active, Yes = 2, No = 1, Needed = 4, MyVote = mine, TimeLeft = 20, Duration = 30 };
        m.Prompt.Set("^3map ^7dm6");
        return Encode((ref PacketWriter w) => m.Write(ref w));
    }

    public static byte[] Radial(bool open = false)
    {
        RadialMenuMessage m = new() { MenuId = 7, Open = open, Count = 4 };
        m.Title.Set("Build");
        string[] labels = ["Sentry", "Wall", "Mine", "Healer"];
        for (int i = 0; i < 4; i++) { m.Entries[i].Id = 40 + i; m.Entries[i].Label.Set(labels[i]); m.Entries[i].Disabled = i == 2; }
        return Encode((ref PacketWriter w) => m.Write(ref w));
    }

    public static byte[] Champion()
    {
        ChampionStateMessage m = new() { ChampionId = 3, AbilityCooldown = 6.5f, AbilityCooldownMax = 20f, Charges = 2 };
        m.Name.Set("Ranger"); m.AbilityName.Set("Dire Orb"); m.PassiveName.Set("Son of a Gun");
        return Encode((ref PacketWriter w) => m.Write(ref w));
    }

    public static byte[] Wave()
    {
        HordeWaveMessage m = new() { Flags = WaveFlags.Active | WaveFlags.Boss, Phase = WavePhase.Combat, Wave = 6, WaveCount = 10, MonstersRemaining = 17, MonstersTotal = 30, Lives = 2, BossHealth = 1500, BossHealthMax = 4000 };
        m.BossName.Set("Chthon"); m.BossDescription.Set("Lord of the Lava");
        return Encode((ref PacketWriter w) => m.Write(ref w));
    }

    public static byte[] Effects(params (StatusEffect Effect, float Left)[] effects)
    {
        StatusEffectsMessage m = new();
        foreach ((StatusEffect effect, float left) in effects) m.TimeLeft[(int)effect] = left;
        return Encode((ref PacketWriter w) => m.Write(ref w));
    }

    public static byte[] Nameplates(params (int Entity, string Name, NameplateFlags Flags, int Health)[] plates)
    {
        NameplatesMessage m = new() { Count = plates.Length };
        for (int i = 0; i < plates.Length; i++)
        {
            (m.Plates[i].EntityIndex, m.Plates[i].Flags, m.Plates[i].Health, m.Plates[i].Armor) = (plates[i].Entity, plates[i].Flags, plates[i].Health, 40);
            m.Plates[i].Name.Set(plates[i].Name);
        }
        return Encode((ref PacketWriter w) => m.Write(ref w));
    }

    public static byte[] Scores()
    {
        ScoreboardMessage m = new() { Count = 2 };
        (m.Rows[0].Frags, m.Rows[0].Ping, m.Rows[1].Frags, m.Rows[1].Ping, m.Rows[1].IsSelf) = (15, 31, 12, 48, true);
        m.Rows[0].Name.Set("^1Red^7Baron"); m.Rows[1].Name.Set("Player");
        return Encode((ref PacketWriter w) => m.Write(ref w));
    }

    public static byte[] Particle(ParticleKind kind, float x, float y, float z) =>
        Encode((ref PacketWriter w) => new ParticleMessage { Kind = kind, X = x, Y = y, Z = z, EndX = x, EndY = y + 100, EndZ = z, Lifetime = 1f, Size = 64f }.Write(ref w));

    public static byte[] GameBoy(bool equipped = true, bool active = true, bool watching = false, bool broadcast = false, string cart = "elephant")
    {
        byte[] buffer = new byte[128];
        var flags = (equipped ? GameBoyFlags.Equipped : 0) | (broadcast ? GameBoyFlags.Watched : 0)
            | (watching ? GameBoyFlags.Watching : 0) | (active ? 0 : GameBoyFlags.PutAway);
        var status = new GameBoyStatus(active ? GameBoyMode.Playing : GameBoyMode.Closed, 1, flags, cart);
        return buffer[..GameBoyProtocol.WriteState(buffer, watching ? (byte)2 : (byte)1, status, default)];
    }
}
