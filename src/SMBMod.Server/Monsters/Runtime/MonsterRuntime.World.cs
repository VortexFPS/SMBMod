#nullable disable warnings
using System.Numerics;
using SMBMod.Server.Triggers;
using SMBMod.Server.Weapons;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;

namespace SMBMod.Server.Monsters;

/// <summary>Animation steps, lists, which map it is, and where things stand.</summary>
internal static partial class MonsterRuntime
{
    private const float AnimTime = 0.1f;

    // ---- animation --------------------------------------------------------------------------------------------------------

    /// <summary>Shows a frame now and calls <paramref name="next"/> a tenth of a second later.</summary>
    internal static void SetAnim(Ent self, float frame, Action<Ent> next)
    {
        if (IsPlayer(self)) return;
        self.Frame = frame;
        SetThink(self, next);
        self.Nextthink = Time + AnimTime;
    }

    /// <summary>The same for the n-th frame, from 1, of an animation.</summary>
    internal static void SetAnimofs(Ent self, float first, float n, Action<Ent> next) => SetAnim(self, first + n - 1f, next);

    // ---- lists ------------------------------------------------------------------------------------------------------------

    internal static void Push(EntList list, Ent e)
    {
        if (ReferenceEquals(list, Lists.Projectiles))
        {
            e.Host.Smb().IsProjectile = true;
            Launched(e);
        }
        list.Push(e);
    }

    internal static void Remove(EntList list, Ent e) => list.Remove(e);
    internal static bool Contains(EntList list, Ent e) => list.Contains(e);

    /// <summary>What is in a list now. The projectiles are those of everybody, the monsters' and the players'.</summary>
    internal static List<Ent> Each(EntList list)
        => ReferenceEquals(list, Lists.Projectiles) ? Everything().FindAll(static e => e.Host.Smb().IsProjectile) : list.Living();

    // ---- maps -------------------------------------------------------------------------------------------------------------

    private static bool MapStarts(params ReadOnlySpan<string> starts)
    {
        foreach (string start in starts)
            if (MapName.StartsWith(start, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    /// <summary>A map of the Quake Brutalist Jam.</summary>
    internal static bool IsQBJMap() => MapStarts("qbj");
    internal static bool IsRogueMap() => SmbRules.RogueMap || Triggers?.IsRogueMap == true;
    internal static bool IsAlkalineMap() => MapStarts("ee", "ffj_", "rub2", "sj");
    internal static bool IsImpelMap() => MapStarts("aop");
    internal static bool IsMCJMap() => MapStarts("mcj_") || MapName == "village-rush";
    internal static bool IsMGMap() => MapName == "hub" || MapStarts("mg", "horde");

    /// <summary>The value of <c>coop</c>, 0 outside of cooperative play; 2 changes what some monsters are.</summary>
    internal static float CoopMode => Coop ? Core.QuakeCvars.Coop.Value : 0f;

    /// <summary>Whether the game has this model.</summary>
    internal static bool FileExists(string path) => Models.Contains(path);

    private static readonly HashSet<string> Models = [.. Enum.GetValues<QuakeModelId>().Select(QuakeModels.PathOf)];

    // ---- standing on the floor --------------------------------------------------------------------------------------------

    private const int DropToFloorDisable = 1 << 16;

    internal static void DropToFloorQcDelayedInit(Ent self)
    {
        if (!self || (self.Spawnflags & DropToFloorDisable) != 0) return;
        TraceBox(self.Origin, self.Mins, self.Maxs, self.Origin - V(0, 0, 256), MoveNormal, self);
        if (trace_startsolid)
        {
            // Stuck a little: try again with a line from its feet.
            Vector3 offset = (0.5f * (self.Mins + self.Maxs)) with { Z = self.Mins.Z };
            TraceLine(self.Origin + offset, self.Origin + offset - V(0, 0, 256), MoveNormal, self);
            trace_endpos -= offset;
            if (trace_startsolid)
            {
                SetOnGround(self);
                self.Groundentity = World;
                return;
            }
        }
        if (trace_fraction >= 1f) return;
        Ent ground = trace_ent;
        SetOrigin(self, trace_endpos);
        SetOnGround(self);
        self.Groundentity = ground;
    }

    /// <summary>
    /// Puts something at a random place in a box from where it sees its old place, a player start or an item. False when no
    /// try found one.
    /// </summary>
    internal static bool MoveToRandomLocationWithinBounds(Ent e, Vector3 boundmin, Vector3 boundmax, float goodcontents, float badcontents,
        float badsurfaceflags, float attempts, float maxaboveground, float minviewdistance, bool frompos)
    {
        int oldMask = e.Dphitcontentsmask;
        e.Dphitcontentsmask = (int)goodcontents | (int)badcontents;
        Vector3 delta = boundmax - boundmin;
        float length = VLen(delta);
        try
        {
            for (int i = 0; i < attempts; i++)
            {
                Vector3 start = Inside();
                TraceBox(start, e.Mins, e.Maxs, start - V(0, 0, delta.Z), MoveNormal, e);
                if (trace_fraction >= 1f || trace_startsolid || (trace_dphitcontents & (int)badcontents) != 0
                    || (trace_dphitq3surfaceflags & (int)badsurfaceflags) != 0) continue;
                if (trace_fraction * delta.Z > maxaboveground) start = trace_endpos + V(0, 0, maxaboveground);

                // Walls in every direction, or it is outside of the map.
                Vector3 middle = start + 0.5f * (e.Mins + e.Maxs);
                if (!Hits(middle, V(delta.X, 0, 0)) || !Hits(middle, V(-delta.X, 0, 0)) || !Hits(middle, V(0, delta.Y, 0))
                    || !Hits(middle, V(0, -delta.Y, 0)) || !Hits(middle, V(0, 0, delta.Z))) continue;
                if (!(frompos && !Hits(middle, e.Origin - middle)) && !SeesLandmark(middle)) continue;

                Vector3 end = start + Normalize(Inside() - start) * length;
                TraceBox(start, e.Mins, e.Maxs, end, MoveNormal, e);
                if (trace_startsolid || trace_fraction < minviewdistance / length || PointContents(trace_endpos) == ContentSky) continue;
                SetOrigin(e, start);
                e.Angles = VecToAngles(end - start);
                return true;
            }
            return false;
        }
        finally
        {
            e.Dphitcontentsmask = oldMask;
        }

        Vector3 Inside() => boundmin + V(Random() * delta.X, Random() * delta.Y, Random() * delta.Z);

        bool Hits(Vector3 from, Vector3 way)
        {
            TraceLine(from, from + way, MoveNormal, e);
            return trace_fraction < 1f;
        }

        bool SeesLandmark(Vector3 from)
        {
            int looked = 0;
            foreach (Ent mark in Everything())
            {
                bool start = mark.Classname.StartsWith("info_player_", StringComparison.Ordinal);
                if (!start && (mark.Flags & FlItem) == 0 && !mark.Classname.StartsWith("item_", StringComparison.Ordinal)) continue;
                if (!start && ++looked > attempts) continue;
                if (!Hits(from, mark.Origin + (start ? Vector3.Zero : (mark.Mins + mark.Maxs) * 0.5f) - from)) return true;
            }
            return false;
        }
    }

    // ---- bits of other scripts --------------------------------------------------------------------------------------------

    /// <summary>A splash of blood: fifteen pictures, then gone.</summary>
    internal static void XBlood01(Ent self)
    {
        self.Frame += 1f;
        self.Nextthink = Time + 0.05f;
        SetThink(self, self.Frame >= 15f ? Delete : XBlood01);
    }

    internal static void BubbleBob(Ent self)
    {
        float contents = PointContents(self.Origin);
        if (contents == ContentSolid)
        {
            Delete(self);
            return;
        }
        if (contents == ContentEmpty && self.Cnt < 16f) self.Cnt = 16f;
        self.Cnt += 1f;
        if (self.Cnt == 4f) BubbleSplit(self);
        if (self.Cnt >= 20f || !self)
        {
            Delete(self);
            return;
        }
        Vector3 v = self.Velocity + V(Crandom() * 10f, Crandom() * 10f, 10f + Random() * 10f);
        self.Velocity = V(Turned(v.X), Turned(v.Y), v.Z < 10f ? 15f : v.Z > 30f ? 25f : v.Z);
        self.Nextthink = Time + 0.5f;

        static float Turned(float speed) => speed > 10f ? 5f : speed < -10f ? -5f : speed;
    }

    private static void BubbleSplit(Ent self)
    {
        Ent bubble = SpawnEntity();
        SetModel(bubble, "progs/s_bubble.spr");
        SetOrigin(bubble, self.Origin);
        SetSize(bubble, V(-8, -8, -8), V(8, 8, 8));
        SetMovetype(bubble, MovetypeNoclip);
        bubble.Velocity = self.Velocity;
        bubble.Frame = 1f;
        bubble.Cnt = 10f;
        SetThink(bubble, BubbleBob);
        bubble.Nextthink = Time + 0.5f;
        self.Frame = 1f;
        self.Cnt = 10f;
        if (self.Waterlevel != 3f) Delete(self);
    }

    /// <summary>Uses a door or wall of the map, whoever built it.</summary>
    internal static void UseNow(Ent e) => e.Use?.Invoke(e, World, World);

    // ---- the end of the game ----------------------------------------------------------------------------------------------

    private const float FinaleSeconds = 20f;

    /// <summary>
    /// Everybody watches the end from where the map wants it: players stand still at its intermission view, nothing hurts them
    /// any more, and after a while the next level starts.
    /// </summary>
    internal static void StartFinale()
    {
        GameOver = true;
        List<Ent> views = EntitiesOfClass("info_intermission");
        if (views.Count == 0) views = EntitiesOfClass("info_player_start");
        Ent view = views.Count == 0 ? World : views[Qc.RandomInt(views.Count)];
        foreach (Ent player in Clients())
        {
            player.Host.TakeDamage = DamageMode.No;
            player.Host.MoveType = MoveType.None;
            player.Host.Solid = VortexArena.Common.Framework.Solid.Not;
            player.Velocity = Vector3.Zero;
            player.Flags |= FlNotarget;
            if (!view) continue;
            player.Angles = player.VAngle = view.Mangle != Vector3.Zero ? view.Mangle : view.Angles;
            SetOrigin(player, view.Origin);
        }
        Triggers?.After(FinaleSeconds, NextLevel);
    }

    /// <summary>Leaves through one of the map's exits; a map without any starts over.</summary>
    internal static void NextLevel()
    {
        string[] exits = Triggers is { } triggers ? [.. triggers.OfType<LevelExit>().Select(static exit => exit.NextMap)] : [];
        Game.RequestLevel(exits.Length == 0 ? MapName : exits[Qc.RandomInt(exits.Length)]);
    }

    // ---- the map's doors -------------------------------------------------------------------------------------------------

    /// <summary>Where a door stands (<c>StateTop</c>, <c>StateBottom</c>, ...).</summary>
    internal static float DoorState(Ent door) => Triggers?.Of(door.Host) is { } entity ? (float)entity.State : door.State;

    /// <summary>Keeps a door where it is until <see cref="ReleaseDoor"/>.</summary>
    internal static void HoldDoor(Ent door)
    {
        if (Triggers?.Of(door.Host) is Door entity) entity.Hold();
    }

    internal static void ReleaseDoor(Ent door)
    {
        if (Triggers?.Of(door.Host) is Door entity) entity.Release();
    }
}
