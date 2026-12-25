using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.Items;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Gameplay;
using VortexArena.Common.Math;
using VortexArena.Common.Modding;
using VortexArena.Common.Services;

namespace SMBMod.Server.Gametypes;

/// <summary><c>team_no</c>.</summary>
public enum DodgeTeam : byte { None, Gold, Green }

/// <summary>
/// Dodgeball (common/dodgeball/dodgeball.qc): two teams throw balls at each other. Whoever is hit out waits in the prison
/// until one team has nobody left. The balls themselves are in <see cref="DodgeballBalls"/>.
/// </summary>
public sealed class Dodgeball
{
    private const float StartDelay = 7f, FirstCountdown = 5.5f, RoundCountdown = 10f, RespawnDelay = 2f, MostStamina = 30f, PowerThrowWait = 20f, SpotSize = 32f;
    private const string AfterMatch = "dodgestart";

    private sealed class Athlete
    {
        public DodgeTeam Team;
        /// <summary>Out of this round (<c>died</c>): in the prison.</summary>
        public bool Out;
        public float Stamina = MostStamina, StaminaAt, PowerThrowAt;
        /// <summary>When the player comes back after a death. Told to the host while the player is dead: it is not yet so in the death hook.</summary>
        public float BackAt;
    }

    private readonly SmbQuakeMod _mod;
    private readonly Dictionary<Entity, Athlete> _athletes = new(ReferenceEqualityComparer.Instance);
    private readonly List<(Vector3 Origin, Vector3 Angles)>[] _spawns = [[], []], _prisons = [[], []];
    private readonly List<(Entity Edict, Vector3 Direction)> _walls = [];
    private DodgeTeam _lastTeam;
    private float _beginAt = float.PositiveInfinity, _countdownEnds, _matchEnds = float.PositiveInfinity;
    private int _lastCount;
    private bool _over;

    public Dodgeball(SmbQuakeMod mod)
    {
        _mod = mod;
        Balls = new DodgeballBalls(this, mod);
    }

    public DodgeballBalls Balls { get; }
    /// <summary>The map is a Dodgeball map and the match is set up.</summary>
    public bool Active { get; private set; }
    /// <summary>Nobody is put out of the round now.</summary>
    public bool Ceasefire { get; private set; }
    public bool CountingDown { get; private set; }
    /// <summary>The first round has begun.</summary>
    public bool Started { get; private set; }
    public int GoldScore { get; private set; }
    public int GreenScore { get; private set; }

    public DodgeTeam TeamOf(Entity? player) => player is not null && _athletes.TryGetValue(player, out Athlete? a) ? a.Team : DodgeTeam.None;
    public bool IsOut(Entity player) => _athletes.TryGetValue(player, out Athlete? a) && a.Out;
    public float StaminaOf(Entity player) => _athletes.TryGetValue(player, out Athlete? a) ? a.Stamina : 0f;
    internal static bool Classic => QuakeGametypesModule.DodgeballClassic.Bool;

    // ----- map entities -----

    internal bool SpawnPrison(MapEntitySpawnContext map, DodgeTeam team)
    {
        _prisons[(int)team - 1].Add((map.Origin, map.Angles));
        return true;
    }

    internal void NoteTeamSpawn(DodgeTeam team, Vector3 origin, Vector3 angles) => _spawns[(int)team - 1].Add((origin, angles));

    /// <summary><c>func_teamwall</c>: balls pass, players do not.</summary>
    internal bool SpawnTeamWall(MapEntitySpawnContext map)
    {
        Entity e = map.Entity ??= Qc.Spawn(map.ClassName, map.Origin);
        MapMover.InitTrigger(e);
        Vector3 dir = e.MoveDir != Vector3.Zero ? e.MoveDir : map.Angles.Y switch
        {
            -1f => Vector3.UnitZ, -2f => -Vector3.UnitZ, _ => QMath.Forward(map.Angles),
        };
        e.Touch = (_, player) =>
        {
            if (!Qc.IsPlayer(player) || !Qc.IsAlive(player)) return;
            // Straight back the way they came, along the wall's direction only.
            player.Velocity -= Vector3.Dot(player.Velocity, dir) * dir;
            Vector3 moved = player.Origin - player.OldOrigin;
            float along = Vector3.Dot(moved, dir);
            if (along != 0f && moved.Length() < 128f) Api.Entities.SetOrigin(player, player.Origin - along * dir);
        };
        _walls.Add((e, dir));
        return true;
    }

    internal bool SpawnBallTeleporter(MapEntitySpawnContext map)
    {
        Entity e = map.Entity ??= Qc.Spawn(map.ClassName, map.Origin);
        MapMover.InitTrigger(e);
        e.Touch = (_, other) => Balls.SendBack(other);
        return true;
    }

    internal void StartMap()
    {
        Active = true;
        Ceasefire = true;
        _lastTeam = Qc.Random() > 0.5f ? DodgeTeam.Gold : DodgeTeam.Green;
        _beginAt = Qc.Time + StartDelay;
        float minutes = QuakeGametypesModule.DodgeballTimeLimit.Value;
        if (minutes > 0f) _matchEnds = Qc.Time + minutes * 60f;
        Balls.StartMap(Math.Max(1, QuakeGametypesModule.DodgeballBalls.Int));
    }

    // ----- players -----

    private Athlete Join(Entity player)
    {
        if (_athletes.TryGetValue(player, out Athlete? athlete)) return athlete;
        _lastTeam = _lastTeam == DodgeTeam.Gold ? DodgeTeam.Green : DodgeTeam.Gold;
        return _athletes[player] = new Athlete { Team = _lastTeam };
    }

    internal void Spawned(Player player)
    {
        Athlete athlete = Join(player);
        SmbState s = player.Smb();
        s.HasBall = false;
        s.DeflectingUntil = 0f;
        athlete.Stamina = MostStamina;
        player.SetResourceExplicit(ResourceType.Health, 100f);
        QuakeWeaponRegistry.Clear(player);
        QuakeWeaponRegistry.Give(player, QuakeWeaponId.Ball, ammo: false);
        QuakeWeaponRegistry.Select(player, QuakeWeaponId.Ball, force: true);
        Place(player, athlete);
        if (athlete.Out) Qc.Sound(player, SoundChannel.Auto, "dodgeball/prison_door_db.wav");
    }

    private void Place(Player player, Athlete athlete)
    {
        if (PickSpot(athlete.Team, athlete.Out, player) is not { } spot) return;
        _mod.World.Teleport(player, spot.Origin + new Vector3(0f, 0f, 1f), spot.Angles, Vector3.Zero, telefrags: false);
    }

    /// <summary><c>SelectTeamSpawn</c>: one where nobody stands, if there is one.</summary>
    private (Vector3 Origin, Vector3 Angles)? PickSpot(DodgeTeam team, bool prison, Entity? ignore = null)
    {
        List<(Vector3 Origin, Vector3 Angles)> all = (prison ? _prisons : _spawns)[(int)team - 1];
        if (all.Count == 0) return null;
        var free = all.FindAll(s => !PlayerRespawn.Living().Any(p => p != ignore && (p.Origin - s.Origin).Length() < SpotSize));
        if (free.Count == 0) free = all;
        return free[Qc.RandomInt(free.Count)];
    }

    /// <summary>A place on either side of the field, for the special balls.</summary>
    internal Vector3? AnySpawn() => PickSpot(Qc.Random() < 0.5f ? DodgeTeam.Gold : DodgeTeam.Green, prison: false)?.Origin;

    internal void Died(Entity victim)
    {
        if (!_athletes.TryGetValue(victim, out Athlete? athlete)) return;
        if (_mod.Game.Players.Find(victim) is { } state) state.FrozenUntil = 0f;
        Balls.Drop(victim);
        if (!Ceasefire && !CountingDown) athlete.Out = true;
        athlete.BackAt = Qc.Time + RespawnDelay;
    }

    internal void Left(Entity player)
    {
        if (!_athletes.TryGetValue(player, out Athlete? athlete)) return;
        // The next one to join takes the place.
        _lastTeam = athlete.Team == DodgeTeam.Gold ? DodgeTeam.Green : DodgeTeam.Gold;
        Balls.Drop(player);
        _athletes.Remove(player);
    }

    /// <summary>Classic rules: a catch brings a team mate back from the prison.</summary>
    internal Player? BringBack(DodgeTeam team)
    {
        Player[] waiting = [.. PlayerRespawn.Living().Where(p => IsOut(p) && TeamOf(p) == team)];
        if (waiting.Length == 0) return null;
        Player mate = waiting[Qc.RandomInt(waiting.Length)];
        Free(mate);
        _mod.Game.Announce($"{mate.NetName} is back!");
        return mate;
    }

    private void Free(Player player)
    {
        Athlete athlete = _athletes[player];
        athlete.Out = false;
        Balls.Drop(player);
        player.SetResourceExplicit(ResourceType.Health, 100f);
        Place(player, athlete);
    }

    public bool IsSprinting(Entity player)
        => Active && _athletes.TryGetValue(player, out Athlete? a) && a.Stamina > 0f && PlayerKeys.Crouch(player) && player.OnGround && player.Velocity != Vector3.Zero
        && _mod.Game.Players.Find(player) is not ({ Skate.Active: true } or { Slide.Active: true });

    internal float SpeedFactor(Entity player) => player.Smb().Sprinting ? 1.5f : 1f;

    /// <summary><c>PowerThrow</c>: a hard throw, once every twenty seconds. The text says why not; null: thrown.</summary>
    public string? PowerThrow(Entity player)
    {
        if (!Active || !_athletes.TryGetValue(player, out Athlete? athlete) || !Qc.IsAlive(player)) return "This is not Dodgeball.";
        if (Classic) return "There are no power throws by the classic rules.";
        if (Ceasefire) return "Wait for the round to begin.";
        if (!player.Smb().HasBall || Balls.HeldSpecial(player) != SpecialBall.None) return "You need an ordinary ball.";
        if (athlete.PowerThrowAt > Qc.Time) return $"Wait {MathF.Round(athlete.PowerThrowAt - Qc.Time):0} seconds...";
        athlete.PowerThrowAt = Qc.Time + PowerThrowWait;
        Balls.PowerThrow(player, IsSprinting(player));
        return null;
    }

    // ----- rounds -----

    internal void Update(float dt)
    {
        if (!Active) return;
        foreach (Player player in PlayerRespawn.Playing())
        {
            // Whoever stood here before the match was set up plays too.
            if (!_athletes.TryGetValue(player, out Athlete? athlete)) continue;
            if (PlayerRespawn.IsDead(player))
            {
                PlayerRespawn.At(player, athlete.BackAt);
                continue;
            }
            SmbState s = player.Smb();
            s.Sprinting = IsSprinting(player);
            if (s.Sprinting) athlete.Stamina = MathF.Max(0f, athlete.Stamina - 30f * dt);
            else if (!PlayerKeys.Crouch(player) && Qc.Time > athlete.StaminaAt)
            {
                athlete.Stamina = MathF.Min(MostStamina, athlete.Stamina + 1f);
                athlete.StaminaAt = Qc.Time + 0.25f;
            }
            if (Ceasefire || Balls.HeldSpecial(player) != SpecialBall.None) s.DeflectingUntil = 0f;
        }
        Balls.Update();
        if (_over) return;
        if (Qc.Time >= _matchEnds)
        {
            EndMatch();
            return;
        }
        if (!Started && !CountingDown && Qc.Time > _beginAt)
        {
            Tell(QuakeNotificationId.CenterRoundStartSoon);
            CountingDown = true;
            _countdownEnds = Qc.Time + FirstCountdown;
        }
        if (CountingDown) CountDown();
        else if (Started) CheckRound();
    }

    private void CountDown()
    {
        int left = (int)MathF.Round(_countdownEnds - Qc.Time);
        if (left <= 0)
        {
            Tell(QuakeNotificationId.CenterCountdownBegin);
            Play("speech/fight_db.wav");
            Ceasefire = CountingDown = false;
            Started = true;
            _lastCount = 0;
        }
        else if (left < 6 && left != _lastCount)
        {
            _lastCount = left;
            Tell(QuakeNotificationId.CenterCountdownGamestart, $"{left}");
        }
    }

    private void CheckRound()
    {
        Player[] gold = [.. PlayerRespawn.Playing().Where(p => TeamOf(p) == DodgeTeam.Gold)], green = [.. PlayerRespawn.Playing().Where(p => TeamOf(p) == DodgeTeam.Green)];
        if (gold.Length == 0 || green.Length == 0) return;
        bool goldOut = gold.All(p => IsOut(p) || !Qc.IsAlive(p)), greenOut = green.All(p => IsOut(p) || !Qc.IsAlive(p));
        if (!goldOut && !greenOut) return;
        if (goldOut)
        {
            GreenScore++;
            Won("Green", "music/db_green_wins.wav");
        }
        if (greenOut)
        {
            GoldScore++;
            Won("Gold", "music/db_gold_wins.wav");
        }
        Ceasefire = CountingDown = true;
        _countdownEnds = Qc.Time + RoundCountdown;
        foreach (Player player in gold.Concat(green))
        {
            Athlete athlete = _athletes[player];
            if (PlayerRespawn.IsDead(player))
            {
                athlete.Out = false;
                athlete.BackAt = Qc.Time + 0.4f + Qc.Random() * 0.4f;
            }
            else if (athlete.Out) Free(player);
            else player.SetResourceExplicit(ResourceType.Health, 100f);
        }
        int limit = QuakeGametypesModule.DodgeballPointLimit.Int;
        if (limit > 0 && Math.Max(GoldScore, GreenScore) >= limit) EndMatch();
    }

    private void Won(string team, string music)
    {
        Tell(QuakeNotificationId.CenterRoundWon, team, $"{GoldScore}", $"{GreenScore}");
        Play(music);
    }

    private void EndMatch()
    {
        _over = true;
        string winner = GoldScore == GreenScore ? "Nobody wins" : GoldScore > GreenScore ? "Gold wins" : "Green wins";
        _mod.Game.Announce($"{winner}: {GoldScore} to {GreenScore}");
        _mod.Game.RequestLevel(AfterMatch);
    }

    private static void Tell(QuakeNotificationId id, params string[] args)
    {
        foreach (Entity player in Qc.Players()) QuakeItemManager.Notify(player, id, args);
    }

    private static void Play(string sample)
    {
        foreach (Entity player in Qc.Players()) Qc.Sound(player, SoundChannel.Auto, sample);
    }

    internal void Clear()
    {
        Active = false;
        _athletes.Clear();
        Balls.Clear();
    }
}
