using System.Globalization;
using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.StatusEffects;
using SMBMod.Server.Triggers;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay.Damage;
using VortexArena.Common.Math;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Services;

namespace SMBMod.Server.Champions;

/// <summary>What can show up in a slot of the Jester's machine.</summary>
public enum JesterIcon : byte { Crystal, Goblin, Sword, Potion, Mana }

/// <summary>What three icons do together (<c>jester_wheel.qc</c>).</summary>
public enum JesterCombo : byte
{
    None, GoldenEnemies, BuffEnemies, DowngradeTower, NoPickups, SpeedEnemies, Teleport, DamagePets, DebuffEnemies, BuffPlayers,
    DamageEnemies, KillEnemies, StunEnemies, SlowMotion, UpgradeTower, HealAllies, SlowEnemies, JumpBoost, HealPets,
}

/// <summary>
/// Magic hits harder, and the ability starts a slot machine: three wheels that the ability button stops one after the other.
/// What they show happens to everybody.
/// </summary>
public sealed class JesterBehavior() : ChampionBehavior(QuakeChampionId.Jester)
{
    public const int Slots = 3;
    private const int Icons = 5;
    private const float SpinTime = 1.5f, IconTime = 0.3f;

    private static Entity? _slowdown;
    private static float _normalSpeed = 1f;

    /// <summary>Raises (+1) or lowers (-1) the level of the tower nearest to a place. Set by whoever owns the towers.</summary>
    public static Action<Entity, int>? ChangeTowerLevel { get; set; }

    public override float Dealt(ChampionPlayer c, Entity target, float damage, string type, QuakeWeaponDef weapon)
        => weapon.Has(QuakeWeaponFlags.Mana) ? damage * 1.5f : damage;

    // Count is the number of wheels that have stopped; Heading holds what they show.

    public override void Ability(ChampionPlayer c)
    {
        if (SmbRules.Deathmatch != 0 || c.Flag) return;
        c.Flag = true;
        c.Count = 0;
        c.Time1 = c.Now + SpinTime;
        c.Time2 = c.Now + IconTime;
        c.Jumps = 1; // the press that started the wheel must end first
        Qc.Sound(c.Player, SoundChannel.PlayerAuto, "player_jester/slotmachine_start.wav");
        c.Cooldown(1f);
    }

    public override void Think(ChampionPlayer c, float dt)
    {
        if (!c.Flag) return;
        c.ActiveUntil = c.Now + 0.1f;
        bool pressed = c.AbilityHeld && c.Jumps == 0;
        c.Jumps = c.AbilityHeld ? 1 : 0;
        if (c.Now < c.Time2 || c.Now < c.Time1 && !pressed) return;
        int icon = Qc.RandomInt(Icons);
        c.Heading = c.Count switch
        {
            0 => c.Heading with { X = icon },
            1 => c.Heading with { Y = icon },
            _ => c.Heading with { Z = icon },
        };
        c.Count++;
        c.Time1 = c.Now + SpinTime;
        c.Time2 = c.Now + IconTime;
        Qc.Sound(c.Player, SoundChannel.PlayerAuto, "player_jester/slotmachine_eachiconstop.wav");
        JesterIcon a = (JesterIcon)c.Heading.X, b = (JesterIcon)c.Heading.Y, d = (JesterIcon)c.Heading.Z;
        if (c.Count < Slots)
        {
            c.Module.Tell(c.Player, c.Count == 1 ? $"[ {a} | ? | ? ]" : $"[ {a} | {b} | ? ]");
            return;
        }
        c.Flag = false;
        c.Count = 0;
        c.ActiveUntil = 0f;
        c.Cooldown(c.Def.ActiveCooldown);
        JesterCombo combo = Combo(a, b, d);
        (string text, string sound) = Describe(combo);
        c.Module.Tell(c.Player, $"[ {a} | {b} | {d} ]\n{text}");
        Qc.Sound(c.Player, SoundChannel.PlayerAuto, $"player_jester/slots_{sound}.wav");
        Trigger(c, combo);
    }

    public static JesterCombo Combo(JesterIcon a, JesterIcon b, JesterIcon c)
    {
        Span<int> n = stackalloc int[Icons];
        n[(int)a]++;
        n[(int)b]++;
        n[(int)c]++;
        int crystals = n[0], goblins = n[1], swords = n[2], potions = n[3], mana = n[4];
        return (crystals, goblins, swords, potions, mana) switch
        {
            (_, 3, _, _, _) => JesterCombo.GoldenEnemies,
            (2, 1, _, _, _) => JesterCombo.BuffEnemies,
            (_, 1, _, _, 2) => JesterCombo.DowngradeTower,
            (_, _, 1, _, 2) => JesterCombo.NoPickups,
            (_, _, _, 1, 2) => JesterCombo.SpeedEnemies,
            (1, _, _, _, 2) => JesterCombo.Teleport,
            (_, 1, _, 2, _) => JesterCombo.DamagePets,
            (1, 2, _, _, _) => JesterCombo.DebuffEnemies,
            (3, _, _, _, _) => JesterCombo.BuffPlayers,
            (_, _, 3, _, _) => JesterCombo.DamageEnemies,
            (1, _, 2, _, _) => JesterCombo.KillEnemies,
            (_, 2, _, 1, _) => JesterCombo.StunEnemies,
            (_, _, _, 2, 1) => JesterCombo.SlowMotion,
            (_, _, _, _, 3) => JesterCombo.UpgradeTower,
            (_, _, _, 3, _) => JesterCombo.HealAllies,
            (_, _, 1, 2, _) => JesterCombo.SlowEnemies,
            (_, _, 2, 1, _) => JesterCombo.JumpBoost,
            (1, _, _, 2, _) => JesterCombo.HealPets,
            _ => JesterCombo.None,
        };
    }

    private static (string Text, string Sound) Describe(JesterCombo combo) => combo switch
    {
        JesterCombo.GoldenEnemies => ("^1Golden Enemies", "buffenemies"),
        JesterCombo.BuffEnemies => ("^1Buff Enemies", "buffenemies"),
        JesterCombo.DowngradeTower => ("^1Downgrade Nearby Turret", "downgradetowers"),
        JesterCombo.NoPickups => ("^1Players Unable to Pick Up Items", "preventrepair"),
        JesterCombo.SpeedEnemies => ("^1Speed Up Enemies", "buffenemies"),
        JesterCombo.Teleport => ("^5Random Player Teleport", "teleport"),
        JesterCombo.DamagePets => ("^1Damage Pets", "damagecore"),
        JesterCombo.DebuffEnemies => ("^2Debuff Enemies", "debuffenemies"),
        JesterCombo.BuffPlayers => ("^2Buff Players", "buffallplayers"),
        JesterCombo.DamageEnemies => ("^2Damage All Enemies", "hurtenemies"),
        JesterCombo.KillEnemies => ("^2Kill Portion Of Enemies", "killenemies"),
        JesterCombo.StunEnemies => ("^2Stun Enemies", "debuffenemies"),
        JesterCombo.SlowMotion => ("^5Slow-Motion", "slowmo"),
        JesterCombo.UpgradeTower => ("^2Upgrade Nearest Turret", "upgradetower"),
        JesterCombo.HealAllies => ("^2Heal All Allies", "healallies"),
        JesterCombo.SlowEnemies => ("^2Slow Down All Enemies", "debuffenemies"),
        JesterCombo.JumpBoost => ("^2Jump Boost", "buffallplayers"),
        JesterCombo.HealPets => ("^2Heal Pets", "healcore"),
        _ => ("^1No match!", "nomatch"),
    };

    // ---- what happens -----------------------------------------------------------------------------------------------------------

    private static Entity[] Monsters(bool pets)
        => [.. QuakeTriggerWorld.Everything.Where(it => Qc.IsMonster(it) && Qc.IsAlive(it) && Qc.Damageable(it)
            && (it.Smb().Charmer is not null) == pets && (pets || !ChampionTools.IsBoss(it)))];

    private static void Affect(IEnumerable<Entity> targets, QuakeStatusEffectId effect, float seconds)
    {
        foreach (Entity it in targets) StatusEffectManager.Extend(it, effect, seconds);
    }

    public static void Trigger(ChampionPlayer c, JesterCombo combo)
    {
        IEnumerable<Entity> players = Qc.Players().Where(Qc.IsAlive);
        switch (combo)
        {
            case JesterCombo.GoldenEnemies:
                Affect(Monsters(pets: false), QuakeStatusEffectId.Golden, 60f);
                RainGoats(c);
                break;
            case JesterCombo.BuffEnemies: Affect(Monsters(pets: false), QuakeStatusEffectId.JesterBuff, 30f); break;
            case JesterCombo.SpeedEnemies: Affect(Monsters(pets: false), QuakeStatusEffectId.JesterSpeed, 30f); break;
            case JesterCombo.DebuffEnemies: Affect(Monsters(pets: false), QuakeStatusEffectId.JesterDebuff, 15f); break;
            case JesterCombo.StunEnemies: Affect(Monsters(pets: false), QuakeStatusEffectId.Confused, 5f); break;
            case JesterCombo.SlowEnemies: Affect(Monsters(pets: false), QuakeStatusEffectId.Slowness, 15f); break;
            case JesterCombo.NoPickups: Affect(players, QuakeStatusEffectId.NoPickups, 10f); break;
            case JesterCombo.BuffPlayers: Affect(players, QuakeStatusEffectId.JesterBuff, 30f); break;
            case JesterCombo.JumpBoost: Affect(players, QuakeStatusEffectId.JesterJumpBoost, 15f); break;
            case JesterCombo.DowngradeTower: ChangeTowerLevel?.Invoke(c.Player, -1); break;
            case JesterCombo.UpgradeTower: ChangeTowerLevel?.Invoke(c.Player, 1); break;
            case JesterCombo.Teleport: SwapPlayers(); break;
            case JesterCombo.DamagePets:
                foreach (Entity it in Monsters(pets: true)) QuakeGame.Hurt(it, null, null, 100f, QuakeDeathType.Generic);
                break;
            case JesterCombo.DamageEnemies:
                foreach (Entity it in Monsters(pets: false).Take(11))
                    QuakeGame.Hurt(it, null, null, 0.34f * (it.MaxHealth > 0f ? it.MaxHealth : Qc.Health(it)), QuakeDeathType.Generic);
                break;
            case JesterCombo.KillEnemies:
                List<Entity> left = [.. Monsters(pets: false)];
                for (int kills = (int)MathF.Ceiling(left.Count * 0.05f); kills > 0; kills--)
                {
                    int i = Qc.RandomInt(left.Count);
                    QuakeGame.Hurt(left[i], c.Player, c.Player, Qc.Health(left[i]) + left[i].MaxHealth, QuakeDeathType.Generic);
                    left.RemoveAt(i);
                }
                break;
            case JesterCombo.HealAllies:
                foreach (Entity it in players)
                    if (Qc.Health(it) <= 250f && c.Module.Find(it) is not { Form: not QuakeChampionId.None }) Qc.Heal(it, 100f, ignoreMax: true);
                HealPets();
                break;
            case JesterCombo.HealPets: HealPets(); break;
            case JesterCombo.SlowMotion: SlowDown(c); break;
        }
    }

    private static void HealPets()
    {
        foreach (Entity it in Monsters(pets: true)) Qc.Heal(it, MathF.Max(1f, MathF.Floor(it.MaxHealth * 0.45f)), ignoreMax: false);
    }

    private static void SwapPlayers()
    {
        Entity[] order = [.. Qc.Players().Where(Qc.IsAlive).OrderBy(static _ => Qc.Random())];
        for (int i = 0; i + 1 < order.Length; i += 2)
        {
            (Entity a, Entity b) = (order[i], order[i + 1]);
            (Vector3 at, Vector3 look) = (a.Origin, a.ViewAngles);
            Move(a, b.Origin, b.ViewAngles);
            Move(b, at, look);
        }

        static void Move(Entity e, Vector3 to, Vector3 look)
        {
            ChampionTools.Flash(to);
            Api.Entities.SetOrigin(e, to);
            e.Angles = new Vector3(0f, look.Y, 0f);
            e.ViewAngles = look;
            e.Velocity = Vector3.Zero;
            QuakeGame.ClearOnGround(e);
        }
    }

    /// <summary>A cloud over the Jester's head that drops goats for seven seconds.</summary>
    private static void RainGoats(ChampionPlayer c)
    {
        Vector3 ground = c.Player.Origin;
        TraceResult up = Api.Trace.Trace(ground, new Vector3(-64f, -64f, 0f), new Vector3(64f, 64f, 4f), ground + new Vector3(0f, 0f, 1200f),
            MoveFilter.NoMonsters, c.Player);
        if (up.StartSolid) return;
        float from = Qc.Time + 1f;
        ChampionTools.Place(c, "goatrain", "progs/stormcloud.mdl", up.EndPos, 8f, cloud =>
        {
            if (Qc.Time < from) return;
            for (int i = 1 + Qc.RandomInt(3); i > 0; i--)
            {
                Vector3 org = cloud.Origin + (Qc.RandomVec() * 128f) with { Z = -8f };
                Entity goat = QuakeProjectileManager.Launch(new Shot(cloud, QuakeWeaponId.None, org, new Vector3(0f, 0f, -350f))
                {
                    ClassName = "missile",
                    Look = QuakeProjectileId.Goat,
                    Move = MoveType.Fly,
                    Life = 5f,
                    Damage = 10f,
                    DeathType = QuakeDeath.HostName(QuakeDeathType.Trap),
                    Touch = Splat,
                });
                c.Module.Track(goat);
            }
        }).Smb().Scale = 5f;

        static void Splat(Entity goat, Entity other)
        {
            if (Qc.InSky(goat.Origin)) { Qc.Remove(goat); return; }
            if (Qc.Damageable(other)) QuakeProjectileManager.HitDirect(goat, other, 10f + Qc.Random() * 2f);
            QuakeProjectileManager.Explode(goat, 12f, other, 50f);
        }
    }

    private static void SlowDown(ChampionPlayer c)
    {
        if (_slowdown is { IsFreed: false }) return;
        _normalSpeed = Api.Cvars.GetFloat("slowmo") is > 0f and var speed ? speed : 1f;
        SetSpeed(0.75f);
        Entity marker = Qc.Spawn("slowmo_marker", c.Player.Origin);
        _slowdown = marker;
        Qc.ThinkIn(marker, 2f, self =>
        {
            SetSpeed(0.5f);
            Qc.ThinkIn(self, 7f, last =>
            {
                Qc.Sound(last, SoundChannel.TriggerAuto, "player_jester/slots_slowmo_reset.wav", 1f, 0f);
                SetSpeed(0.75f);
                Qc.ThinkIn(last, 1.5f, static _ => EndSlowMotion());
            });
        });
    }

    /// <summary>Also called when the map or the plugin ends in the middle of it.</summary>
    internal static void EndSlowMotion()
    {
        if (_slowdown is null) return;
        SetSpeed(_normalSpeed);
        if (!_slowdown.IsFreed) Qc.Remove(_slowdown);
        _slowdown = null;
    }

    private static void SetSpeed(float speed) => Api.Cvars.Set("slowmo", speed.ToString(CultureInfo.InvariantCulture));
}
