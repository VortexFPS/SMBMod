using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;

namespace SMBMod.Server.Gametypes;

public enum RogueMode : byte { None, CaptureTheFlag, Tag }

/// <summary>
/// The two team games Dissolution of Eternity added to deathmatch. The mod pack this mod comes from only kept their names,
/// so the rules here are the well-known ones: bring the enemy's flag to your own, or hold the token to score more.
/// </summary>
public sealed class RogueTeamplay(SmbQuakeMod mod)
{
    internal const int CarrierPoints = 15, TeamPoints = 10, ReturnPoints = 1, HolderKillPoints = 3, KillHolderPoints = 5;
    internal const float FlagReturnTime = 40f, TokenReturnTime = 30f;
    private static readonly Vector3 Mins = new(-16f, -16f, -24f), Maxs = new(16f, 16f, 32f);

    /// <summary>Something a player carries on their back until they die: a flag or the token.</summary>
    private sealed class Prize(Entity edict, Vector3 home, DodgeTeam team)
    {
        public Entity Edict { get; } = edict;
        public Vector3 Home { get; } = home;
        public DodgeTeam Team { get; } = team;
        public Player? Carrier;
        public float ReturnAt = float.PositiveInfinity;
        public bool AtHome => Carrier is null && float.IsPositiveInfinity(ReturnAt);
    }

    private readonly List<Prize> _flags = [];
    private readonly Dictionary<Entity, DodgeTeam> _teams = new(ReferenceEqualityComparer.Instance);
    private readonly int[] _captures = new int[3];
    private Prize? _token;

    public RogueMode Mode => SmbRules.Deathmatch == 0 ? RogueMode.None
        : QuakeGametypesModule.CaptureTheFlag.Bool ? RogueMode.CaptureTheFlag
        : QuakeGametypesModule.TagRule.Bool ? RogueMode.Tag : RogueMode.None;

    /// <summary>Who holds the token, in Tag.</summary>
    public Player? TokenHolder => _token?.Carrier;

    public DodgeTeam TeamOf(Entity? player) => player is not null && _teams.TryGetValue(player, out DodgeTeam team) ? team : DodgeTeam.None;

    public int Captures(DodgeTeam team) => _captures[(int)team];

    /// <summary>Who carries this team's flag.</summary>
    public Player? CarrierOf(DodgeTeam flag) => _flags.Find(f => f.Team == flag)?.Carrier;

    internal bool SpawnFlag(DodgeTeam team, Vector3 origin, Entity? entity)
    {
        if (_flags.Exists(f => f.Team == team)) return false;
        Entity e = Body(entity ?? Qc.Spawn("item_flag", origin), "progs/ctfmodel.mdl", origin);
        e.Skin = team == DodgeTeam.Gold ? 0f : 1f;
        Prize flag = new(e, origin, team);
        e.Touch = (_, other) => TouchFlag(flag, other);
        _flags.Add(flag);
        return true;
    }

    internal bool SpawnToken(MapEntitySpawnContext map)
    {
        // Outside of Tag the token has no meaning.
        if (Mode != RogueMode.Tag || _token is not null)
        {
            map.Entity = null;
            return true;
        }
        Entity e = Body(map.Entity ??= Qc.Spawn(map.ClassName, map.Origin), "progs/sphere.mdl", map.Origin);
        Prize token = _token = new Prize(e, map.Origin, DodgeTeam.None);
        e.Touch = (_, other) =>
        {
            if (token.Carrier is not null || other is not Player player || !Qc.IsAlive(player)) return;
            PickUp(token, player);
            mod.Game.CenterPrintAll($"{player.NetName} has the Tag Token!");
        };
        return true;
    }

    private static Entity Body(Entity e, string model, Vector3 origin)
    {
        Api.Entities.SetModel(e, model);
        e.Solid = Solid.Trigger;
        e.MoveType = MoveType.None;
        e.AVelocity = new Vector3(0f, 100f, 0f);
        Api.Entities.SetSize(e, Mins, Maxs);
        Api.Entities.SetOrigin(e, origin);
        return e;
    }

    internal void StartMap()
    {
        if (Mode == RogueMode.CaptureTheFlag && _flags.Count != 2) mod.World.Warn("Capture the Flag needs a map with an item_flag_team1 and an item_flag_team2.");
        if (Mode == RogueMode.Tag && _token is null) mod.World.Warn("Tag needs a map with a dmatch_tag_token.");
    }

    internal void Spawned(Player player)
    {
        if (Mode != RogueMode.CaptureTheFlag) return;
        if (!_teams.TryGetValue(player, out DodgeTeam team))
        {
            int gold = _teams.Values.Count(static t => t == DodgeTeam.Gold);
            _teams[player] = team = gold * 2 <= _teams.Count ? DodgeTeam.Gold : DodgeTeam.Green;
            mod.Game.CenterPrint(player, $"You play for team {team}.");
        }
    }

    internal void Died(Entity victim, Entity? attacker)
    {
        if (Mode == RogueMode.Tag && attacker is Player killer && killer != victim)
        {
            // The kill itself has already counted for one.
            if (TokenHolder == victim) mod.Game.AddFrags(killer, KillHolderPoints - 1);
            else if (TokenHolder == killer) mod.Game.AddFrags(killer, HolderKillPoints - 1);
        }
        DropAll(victim);
    }

    internal void Left(Entity player)
    {
        DropAll(player);
        _teams.Remove(player);
    }

    private IEnumerable<Prize> Prizes => _token is null ? _flags : _flags.Append(_token);

    private void DropAll(Entity player)
    {
        foreach (Prize prize in Prizes)
        {
            if (prize.Carrier != player) continue;
            prize.Carrier = null;
            prize.ReturnAt = Qc.Time + (prize == _token ? TokenReturnTime : FlagReturnTime);
            prize.Edict.Solid = Solid.Trigger;
            Api.Entities.SetOrigin(prize.Edict, player.Origin);
            if (prize != _token) mod.Game.CenterPrintAll($"The {prize.Team} flag was dropped!");
        }
    }

    private static void PickUp(Prize prize, Player player)
    {
        prize.Carrier = player;
        prize.ReturnAt = float.PositiveInfinity;
        prize.Edict.Solid = Solid.Not;
        Qc.FireSound(player, "misc/flagtk.wav");
    }

    private static void SendHome(Prize prize)
    {
        prize.Carrier = null;
        prize.ReturnAt = float.PositiveInfinity;
        prize.Edict.Solid = Solid.Trigger;
        Api.Entities.SetOrigin(prize.Edict, prize.Home);
    }

    private void TouchFlag(Prize flag, Entity other)
    {
        if (flag.Carrier is not null || other is not Player player || !Qc.IsAlive(player) || TeamOf(player) is not (not DodgeTeam.None and var team)) return;
        if (flag.Team != team)
        {
            PickUp(flag, player);
            mod.Game.CenterPrintAll($"{player.NetName} took the {flag.Team} flag!");
        }
        else if (!flag.AtHome)
        {
            SendHome(flag);
            mod.Game.AddFrags(player, ReturnPoints);
            mod.Game.CenterPrintAll($"{player.NetName} returned the {flag.Team} flag!");
        }
        else if (_flags.Find(f => f.Carrier == player) is { } captured)
        {
            SendHome(captured);
            _captures[(int)team]++;
            foreach (Player mate in PlayerRespawn.Playing().Where(p => TeamOf(p) == team).ToArray())
                mod.Game.AddFrags(mate, mate == player ? CarrierPoints : TeamPoints);
            Qc.FireSound(player, "misc/flagcap.wav");
            mod.Game.CenterPrintAll($"{player.NetName} captured the {captured.Team} flag!\nGold {Captures(DodgeTeam.Gold)} - {Captures(DodgeTeam.Green)} Green");
        }
    }

    public void Update()
    {
        foreach (Prize prize in Prizes)
        {
            if (prize.Carrier is { } carrier)
            {
                if (carrier.IsFreed || !Qc.IsAlive(carrier)) DropAll(carrier);
                else Api.Entities.SetOrigin(prize.Edict, carrier.Origin - QMath.Forward(new Vector3(0f, Qc.ViewAngles(carrier).Y, 0f)) * 20f);
            }
            else if (Qc.Time >= prize.ReturnAt)
            {
                SendHome(prize);
                if (prize != _token) mod.Game.CenterPrintAll($"The {prize.Team} flag is back at its base.");
            }
        }
    }

    public void Clear()
    {
        _flags.Clear();
        _teams.Clear();
        _token = null;
        Array.Clear(_captures);
    }
}
