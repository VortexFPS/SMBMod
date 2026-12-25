using System.Numerics;
using SMBMod.Server.Core;
using VortexArena.Common.Framework;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Triggers;

/// <summary>Loose pieces that fly around for a while: rubble, splinters, drops and gibs.</summary>
public sealed class Debris
{
    /// <summary>More pieces than this are not worth their network traffic.</summary>
    private const int MostPieces = 160;

    private const float FadeTime = 1f;
    private const float FadeStep = 0.1f;

    private readonly HashSet<Entity> _pieces = [];

    public int Count => _pieces.Count;

    /// <param name="touch">Called with the piece and what it hits; the piece bounces on unless this removes it.</param>
    /// <returns>The piece, or null when there are too many already.</returns>
    public Entity? Throw(string model, Vector3 origin, Vector3 velocity, float lifetime, Vector3 spin = default,
        Action<Entity, Entity>? touch = null, MoveType moveType = MoveType.Bounce, Solid solid = Solid.BBox)
    {
        if (_pieces.Count >= MostPieces)
            return null;
        Entity piece = Api.Entities.Spawn();
        piece.ClassName = "debris";
        piece.MoveType = moveType;
        piece.Solid = solid;
        if (model.Length > 0)
            Api.Entities.SetModel(piece, model);
        Api.Entities.SetSize(piece, Vector3.Zero, Vector3.Zero);
        Api.Entities.SetOrigin(piece, origin);
        piece.Velocity = velocity;
        piece.AVelocity = spin;
        if (touch is not null)
            piece.Touch = (self, other) => touch(self, other);
        piece.Think = Fade;
        piece.NextThink = QuakeGame.Now + MathF.Max(lifetime, FadeStep);
        _pieces.Add(piece);
        return piece;
    }

    private void Fade(Entity piece)
    {
        float alpha = piece.Alpha == 0f ? 1f : piece.Alpha;
        alpha -= FadeStep / FadeTime;
        if (alpha <= 0f)
        {
            Remove(piece);
            return;
        }
        piece.Touch = null;
        piece.Alpha = alpha;
        piece.NextThink = QuakeGame.Now + FadeStep;
    }

    public void Remove(Entity piece)
    {
        if (_pieces.Remove(piece) && !piece.IsFreed)
            Api.Entities.Remove(piece);
    }

    public void Clear()
    {
        foreach (Entity piece in _pieces.ToArray())
            Remove(piece);
    }

    /// <summary>How something breaks apart, thrown harder by more damage.</summary>
    public static Vector3 BurstVelocity(float damage)
    {
        var velocity = new Vector3(100f * Prandom.Signed(), 100f * Prandom.Signed(), 200f + 100f * Prandom.Float());
        return velocity * (damage < 50f ? 0.7f : damage < 200f ? 2f : 10f);
    }

    public static Vector3 RandomSpin(float speed) => new(Prandom.Float() * speed, Prandom.Float() * speed, Prandom.Float() * speed);

    /// <summary>A random point in a box.</summary>
    public static Vector3 PointIn(Vector3 mins, Vector3 maxs) => new(
        mins.X + (maxs.X - mins.X) * Prandom.Float(),
        mins.Y + (maxs.Y - mins.Y) * Prandom.Float(),
        mins.Z + (maxs.Z - mins.Z) * Prandom.Float());
}
