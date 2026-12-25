using SMBMod.Server.Core;
using SMBMod.Server.Items;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Gameplay.Damage;
using VortexArena.Common.Modding;

namespace SMBMod.Server.Shop;

[Flags]
public enum QuakeChallenge { None = 0, OneHealth = 1, Bonk = 2 }

/// <summary>
/// The optional challenges of challenges.qc: ONEHP (everyone, monsters too, has one point of health) and BONK (nothing but the
/// hammer). They are chosen when a map starts, and only for the normal cooperative or single player game.
/// </summary>
public static class QuakeChallenges
{
    public static readonly QuakeCvar Setting = new("sv_quake_challenge", "", "Challenges for the next map, any of: onehp (one point of health) bonk (only the hammer)");

    private static readonly List<Entity> s_newMonsters = [];

    public static QuakeChallenge Current { get; private set; }

    public static bool Active(QuakeChallenge challenge) => (Current & challenge) != 0;

    public static QuakeChallenge Parse(string words)
    {
        QuakeChallenge all = QuakeChallenge.None;
        foreach (string word in words.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            all |= word.ToLowerInvariant() switch
            {
                "onehp" => QuakeChallenge.OneHealth,
                "bonk" => QuakeChallenge.Bonk,
                _ => QuakeChallenge.None,
            };
        return all;
    }

    internal static void Install(QuakeGame game, IServerModContext context)
    {
        Reset();
        context.RegisterCvar(Setting.Name, Setting.Default, Setting.Help);
        // Before the first item of the map is placed, and again for every rebuild of the map.
        context.AddHook(GameHooks.MapWorldspawn, (ref GameHooks.MapWorldspawnArgs _) =>
        {
            s_newMonsters.Clear();
            Current = game.Deathmatch || game.Mode != QuakeGameMode.None ? QuakeChallenge.None : Parse(Setting.Text);
            return false;
        });
        context.AddHook(GameHooks.PlayerSpawn, (ref GameHooks.PlayerSpawnArgs args) =>
        {
            if (Active(QuakeChallenge.Bonk)) OnlyHammer(args.Player);
            if (Active(QuakeChallenge.OneHealth)) OneHealth(args.Player);
            return false;
        }, HookOrder.Last);
        context.AddHook(MutatorHooks.MonsterSpawn, (ref MutatorHooks.MonsterSpawnArgs args) =>
        {
            if (Active(QuakeChallenge.OneHealth)) s_newMonsters.Add(args.Monster);
            return false;
        });
        context.AddHook(MutatorHooks.DamageCalculate, (ref MutatorHooks.DamageCalculateArgs args) =>
        {
            if (Active(QuakeChallenge.OneHealth) && Qc.IsPlayer(args.Target) && DeathTypes.BaseOf(args.DeathType) == DeathTypes.Fall) args.Damage = 0f;
            return false;
        });
    }

    internal static void Tick(IEnumerable<Entity> players)
    {
        if (Current == QuakeChallenge.None) return;
        // A monster gets its own health right after the hook, so one tick later is soon enough.
        foreach (Entity monster in s_newMonsters)
            if (Qc.IsAlive(monster)) OneHealth(monster);
        s_newMonsters.Clear();
        foreach (Entity player in players)
        {
            if (!Qc.IsAlive(player)) continue;
            // Champions, checkpoints and armor can raise the limit; the challenge has the last word.
            if (Active(QuakeChallenge.OneHealth) && (player.MaxHealth > 1f || Qc.Health(player) > 1f)) OneHealth(player);
            if (Active(QuakeChallenge.Bonk) && player.Smb().Owned is var owned && (owned.Count != 1 || !owned.Contains(QuakeWeaponId.Hammer)))
                OnlyHammer(player);
        }
    }

    internal static void Reset()
    {
        Current = QuakeChallenge.None;
        s_newMonsters.Clear();
    }

    /// <summary>For tests and for a server that turns challenges on by itself.</summary>
    internal static void Force(QuakeChallenge challenge) => Current = challenge;

    private static void OneHealth(Entity e)
    {
        e.MaxHealth = 1f;
        e.SetResourceExplicit(ResourceType.Health, 1f);
    }

    private static void OnlyHammer(Entity player)
    {
        QuakeWeaponRegistry.Clear(player);
        if (player is Player p) p.OwnedWeaponSet.Clear();
        QuakeWeaponRegistry.Give(player, QuakeWeaponId.Hammer, ammo: false);
        player.Smb().HammerSkin = Qc.RandomInt(QuakeItemManager.HammerSkinCount);
        QuakeWeaponRegistry.Select(player, QuakeWeaponId.Hammer, force: true);
    }
}
