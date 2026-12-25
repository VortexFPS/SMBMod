using System.Numerics;
using VortexArena.Common.Framework;
using VortexArena.Common.Services;

namespace SMBMod.Server.Core;

/// <summary>Where one player was during the last 64 server frames.</summary>
public sealed class AntilagHistory
{
    private const int Length = 64;

    private readonly float[] _times = new float[Length];
    private readonly Vector3[] _origins = new Vector3[Length];
    private int _newest = -1;
    private int _count;

    /// <summary>Position to return to while the player is moved into the past.</summary>
    internal Vector3? Present { get; set; }

    public void Clear()
    {
        _newest = -1;
        _count = 0;
    }

    public void Record(float time, Vector3 origin)
    {
        if (_count > 0 && time <= _times[_newest])
            return;
        _newest = (_newest + 1) % Length;
        _times[_newest] = time;
        _origins[_newest] = origin;
        _count = Math.Min(_count + 1, Length);
    }

    /// <summary>The position at <paramref name="time"/>, or null when the history does not reach it.</summary>
    public Vector3? At(float time)
    {
        for (int back = 0; back < _count - 1; back++)
        {
            int later = (_newest - back + Length) % Length;
            int earlier = (later - 1 + Length) % Length;
            if (time > _times[later])
                return null;
            if (time < _times[earlier])
                continue;
            float span = _times[later] - _times[earlier];
            return Vector3.Lerp(_origins[earlier], _origins[later], span <= 0f ? 1f : (time - _times[earlier]) / span);
        }
        return null;
    }
}

/// <summary>
/// Lag compensation for the mod's own instant hits: the other players stand where the shooter saw them while a
/// trace runs.
/// </summary>
public static class QuakeAntilag
{
    private const float ShortestLag = 0.001f;

    /// <summary>Remembers where everybody is in this frame.</summary>
    public static void Record(QuakeGame game, float now)
    {
        foreach (QuakePlayerState state in game.Players.All)
            state.Antilag.Record(now, state.Player.Origin);
    }

    /// <summary>
    /// Runs <paramref name="action"/> with everybody but the shooter <paramref name="lag"/> seconds in the past.
    /// </summary>
    public static void Run(QuakeGame game, Entity shooter, float lag, Action action)
    {
        if (QuakeCvars.Antilag.Int == 0 || lag < ShortestLag)
        {
            action();
            return;
        }

        float time = QuakeGame.Now - lag;
        var moved = new List<QuakePlayerState>();
        try
        {
            foreach (QuakePlayerState state in game.Players.All)
            {
                if (state.Player == shooter || !QuakeGame.IsAlive(state.Player) || state.Antilag.Present is not null
                    || state.Antilag.At(time) is not { } past)
                    continue;
                state.Antilag.Present = state.Player.Origin;
                moved.Add(state);
                Api.Entities.SetOrigin(state.Player, past);
            }
            action();
        }
        finally
        {
            foreach (QuakePlayerState state in moved)
            {
                // A hit may have teleported the player away; they stay there then.
                if (state.Antilag.At(time) is { } past && state.Player.Origin == past)
                    Api.Entities.SetOrigin(state.Player, state.Antilag.Present!.Value);
                state.Antilag.Present = null;
            }
        }
    }
}
