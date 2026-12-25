using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;

namespace SMBMod.Server.Shop;

/// <summary>One ring of choices: when it can be opened, what is on it, and what a choice does.</summary>
public sealed record QuakeRadialMenu(int Id, string Name, string Title, (string Label, string Icon)[] Entries,
    Func<Player, bool> Available, Func<Player, int> Current, Action<Player, int> Choose);

/// <summary>
/// The ring menus (radial_menu.qc): the kinds of eggs, magic, spells and staffs of the weapon in hand, and the tools of the tower
/// builder. The client opens the ring with its own key; the server tells it which one belongs to the weapon in hand.
/// </summary>
public sealed class QuakeRadialMenus(IServerModContext context)
{
    public const int Tool = 1, Egg = 2, MagicKind = 3, SpellPage = 4, StaffKind = 5;

    /// <summary>
    /// The tower defence mode fills these in: whether a player holds the build tool, which use of it is chosen (0 repair,
    /// 1 upgrade, 2 destroy), and how to choose another.
    /// </summary>
    public static Func<Player, bool> HoldsBuildTool { get; set; } = static _ => false;
    public static Func<Player, int> BuildTool { get; set; } = static _ => 0;
    public static Action<Player, int> SetBuildTool { get; set; } = static (_, _) => { };

    public static IReadOnlyList<QuakeRadialMenu> All { get; } =
    [
        new(Tool, "tool", "Build tool", [("Repair", "gfx/quake/td_repair"), ("Upgrade", "gfx/quake/td_upgrade"), ("Destroy", "gfx/quake/td_destroy")],
            static p => HoldsBuildTool(p), static p => BuildTool(p), static (p, i) =>
            {
                SetBuildTool(p, i);
                Qc.Sound(p, SoundChannel.WeaponAuto, "td/switch.wav");
            }),
        new(Egg, "egg", "Eggs", Entries("egg", "Blue Eggs", "Fire Eggs", "Grenade Eggs", "Ice Eggs", "Clockwork Eggs", "Golden Eggs"),
            static p => Holds(p, QuakeWeaponId.Breegullblaster), static p => p.Smb().EggType, static (p, i) =>
            {
                p.Smb().EggType = i;
                Wait(p, 0.5f, $"weapons/egg{i}.wav");
            }),
        new(MagicKind, "magic", "Magic", Entries("magic", "Fireball", "Storm Cloud", "Bubble"),
            static p => Holds(p, QuakeWeaponId.Magic), static p => p.Smb().MagicType, static (p, i) =>
            {
                p.Smb().MagicType = i;
                Wait(p, 0.25f, Qc.Random() < 0.05f ? "weapons/boobies.wav" : "weapons/magic_switch.wav");
            }),
        new(SpellPage, "spell", "Spells", Entries("book", "Sword", "Frost", "Ice Cannon", "Voreling", "Bone Shard", "Curse", "Explosion", "Serpent"),
            static p => Holds(p, QuakeWeaponId.Spellbook), static p => p.Smb().CurrentSpell, static (p, i) =>
            {
                p.Smb().CurrentSpell = i;
                Wait(p, 0.5f, "weapons/page_flip.wav");
            }),
        new(StaffKind, "staff", "Staffs", Entries("staff", "Vines", "Thunder", "Sunbeam"),
            static p => Holds(p, QuakeWeaponId.Staff), static p => p.Smb().StaffType, static (p, i) =>
            {
                p.Smb().StaffType = i;
                Wait(p, 0.25f, $"weapons/staff_spell{i}.wav");
            }),
    ];

    private readonly Dictionary<Player, (int Menu, int Current)> _sent = [];

    private static (string, string)[] Entries(string icon, params string[] labels) => [.. labels.Select((label, i) => (label, $"gfx/quake/{icon}{i}"))];

    private static bool Holds(Player player, QuakeWeaponId id) => player.Smb().Selected == id;

    /// <summary>As when switching with the other button: the weapon needs a moment.</summary>
    private static void Wait(Player player, float seconds, string sound)
    {
        WeaponContext c = QuakeWeaponRegistry.Context(player, 0);
        c.AttackFinished = MathF.Max(c.AttackFinished, Qc.Time + seconds);
        c.Time2 = MathF.Max(c.Time2, Qc.Time + seconds);
        Qc.Sound(player, SoundChannel.WeaponAuto, sound);
    }

    public static QuakeRadialMenu? For(Player player) => Qc.IsAlive(player) ? All.FirstOrDefault(m => m.Available(player)) : null;

    /// <summary>A choice from a client. False when that menu is not theirs to use now, or has no such entry.</summary>
    public bool Choose(Player player, int menuId, int entry)
    {
        if (For(player) is not { } menu || menu.Id != menuId || entry < 0 || entry >= menu.Entries.Length) return false;
        if (menu.Current(player) != entry) menu.Choose(player, entry);
        return true;
    }

    public void Update(Player player)
    {
        int peer = context.PeerIdOf(player);
        if (player.IsBot || peer < 0) return;
        QuakeRadialMenu? menu = For(player);
        (int, int) now = menu is null ? (0, 255) : (menu.Id, menu.Current(player));
        if (_sent.TryGetValue(player, out (int, int) before) ? before == now : menu is null) return;
        _sent[player] = now;
        context.Channel.SendToClient(peer, SmbNetEvents.RadialMenuState, Encode(menu, now.Item2));
    }

    internal static byte[] Encode(QuakeRadialMenu? menu, int current)
    {
        RadialMenuMessage message = new() { MenuId = menu?.Id ?? 0, Current = current, Count = menu?.Entries.Length ?? 0 };
        message.Title.Set(menu?.Title ?? "");
        for (int i = 0; i < message.Count; i++)
        {
            message.Entries[i].Id = i;
            message.Entries[i].Label.Set(menu!.Entries[i].Label);
            message.Entries[i].Icon.Set(menu.Entries[i].Icon);
        }
        PacketWriter writer = new(new byte[SmbPackets.MaxServerPayload]);
        message.Write(ref writer);
        return writer.Written.ToArray();
    }

    public void Forget(Player player) => _sent.Remove(player);

    public void Clear() => _sent.Clear();
}
