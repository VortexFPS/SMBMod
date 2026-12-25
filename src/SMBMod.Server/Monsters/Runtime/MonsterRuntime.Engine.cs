using System.Globalization;
using System.Numerics;
using SMBMod.Server.Core;
using SMBMod.Server.Triggers;
using SMBMod.Server.Weapons;
using SMBMod.Shared;
using SMBMod.Shared.Catalogs;
using VortexArena.Common.Framework;
using VortexArena.Common.Math;
using VortexArena.Common.Services;

namespace SMBMod.Server.Monsters;

/// <summary>
/// The QuakeC builtins as the monster scripts call them. Like in QuakeC, a trace leaves its result in the
/// <c>trace_*</c> variables and <c>makevectors</c> in <c>v_forward</c>, <c>v_right</c> and <c>v_up</c>.
/// </summary>
internal static partial class MonsterRuntime
{
    internal const float Deg2rad = MathF.PI / 180f;

    internal const int DpcontentsSolid = 0x1, DpcontentsWater = 0x10, DpcontentsSlime = 0x20, DpcontentsLava = 0x40, DpcontentsSky = 0x80,
        DpcontentsPlayerclip = 0x100, DpcontentsMonsterclip = 0x200, DpcontentsDonotenter = 0x400, DpcontentsBotclip = 0x800,
        DpcontentsOpaque = 0x10000000, DpcontentsBody = 0x02000000, DpcontentsCorpse = 0x20000000, DpcontentsNodrop = unchecked((int)0x80000000),
        DpcontentsLiquidsmask = DpcontentsWater | DpcontentsSlime | DpcontentsLava;
    internal const int Q3surfaceflagSky = 4;

    /// <summary>The game of the running map; the module sets it when a map starts.</summary>
    internal static QuakeGame Game { get; set; } = new();

    /// <summary>The map's triggers, or null while no map runs.</summary>
    internal static QuakeTriggerWorld? Triggers { get; set; }

    internal static Vector3 v_forward, v_right, v_up;
    internal static float trace_fraction = 1f, trace_plane_dist;
    internal static Vector3 trace_endpos, trace_plane_normal;
    internal static bool trace_startsolid, trace_allsolid, trace_inwater, trace_inopen;
    internal static int trace_dphitcontents, trace_dphitq3surfaceflags;
    private static Ent? _traceEnt;
    internal static Ent trace_ent { get => _traceEnt is null || _traceEnt.Host.IsFreed ? World : _traceEnt; set => _traceEnt = value; }

    // ---- globals ------------------------------------------------------------------------------------------------------

    internal static Ent World => Ent.World;
    /// <summary>Never 0: a monster that wants to think "now" while the map starts would not think at all.</summary>
    internal static float Time => MathF.Max(Api.Clock.Time, 1f / 1024f);
    /// <summary>How long one server tick is.</summary>
    internal static float FrameTime => Api.Clock.FrameTime;
    /// <summary>How long a monster stays in one animation frame, whatever the tick rate (FRAME_TIME of the modpack).</summary>
    internal const float FramePeriod = 0.1f;
    internal static float TickRate => Api.Clock.FrameTime;
    internal static float SysFrametime => Api.Clock.FrameTime;
    internal static float Skill => (int)Game.Skill;
    internal static bool Coop => Game.Coop;
    internal static float Deathmatch => Game.Deathmatch ? Math.Max(1, SmbRules.Deathmatch) : 0f;
    internal static string MapName => Game.MapName;

    /// <summary>The game has ended: monsters stop.</summary>
    internal static bool GameOver { get; set; }

    /// <summary>The monsters wear their winter hats.</summary>
    internal static float Season { get; set; }

    /// <summary>One of the <c>Gametype*</c> numbers that change how monsters behave; 0 for everything else.</summary>
    internal static float GameType
        => SmbRules.TowerDefense ? GametypeTd : SmbRules.Horde ? GametypeHorde : Game.Mode == QuakeGameMode.JumpsDoneWell ? GametypeJumpsdonewell : 0f;

    internal static float MonstersTotal { get => Game.MonstersTotal; set => Game.MonstersTotal = (int)value; }
    internal static float MonstersKilled { get => Game.MonstersKilled; set => Game.MonstersKilled = (int)value; }

    /// <summary>How many players bosses are balanced for: one less than are playing, at most eight.</summary>
    internal static float PlayerScale
        => Coop || SmbRules.Horde ? Math.Clamp(Clients().Count - 1, 0, PlayerScaleMax) : 0f;

    internal static readonly Vector3 HullMin = new(-16f, -16f, -24f), HullMax = new(16f, 16f, 32f);

    // ---- numbers ------------------------------------------------------------------------------------------------------

    internal static float Random() => Qc.Random();
    internal static float Crandom() => Qc.Crandom();
    internal static Vector3 RandomVec() => Qc.RandomVec();
    internal static float Floor(float x) => MathF.Floor(x);
    internal static float Ceil(float x) => MathF.Ceiling(x);
    internal static float Rint(float x) => MathF.Round(x);
    internal static float Abs(float x) => MathF.Abs(x);
    internal static float Sin(float x) => MathF.Sin(x);
    internal static float Cos(float x) => MathF.Cos(x);
    internal static float Tan(float x) => MathF.Tan(x);
    internal static float Sqrt(float x) => MathF.Sqrt(x);
    internal static float Atan2(float y, float x) => MathF.Atan2(y, x);
    internal static float Fmod(float x, float y) => x % y;
    internal static float Mod(float x, float y) => x % y;
    internal static float Pow(float x, float y) => MathF.Pow(x, y);
    internal static float Bound(float low, float x, float high) => MathF.Max(low, MathF.Min(x, high));
    internal static float Min(float a, float b) => MathF.Min(a, b);
    internal static float Max(float a, float b) => MathF.Max(a, b);
    internal static float Min(params ReadOnlySpan<float> values)
    {
        float least = values[0];
        foreach (float value in values) least = MathF.Min(least, value);
        return least;
    }

    internal static float Max(params ReadOnlySpan<float> values)
    {
        float most = values[0];
        foreach (float value in values) most = MathF.Max(most, value);
        return most;
    }

    internal static int Bit(float index) => 1 << (int)index;

    // ---- vectors ------------------------------------------------------------------------------------------------------

    internal static Vector3 V(float x, float y, float z) => new(x, y, z);
    internal static Vector3 Vec3(float x, float y, float z) => new(x, y, z);
    internal static Vector3 Vec2(Vector3 v) => v with { Z = 0f };
    internal static Vector3 Vec2(float x, float y) => new(x, y, 0f);
    internal static float Dot(Vector3 a, Vector3 b) => Vector3.Dot(a, b);
    internal static float VLen(Vector3 v) => v.Length();
    internal static float VLen2(Vector3 v) => v.LengthSquared();
    internal static Vector3 Normalize(Vector3 v) => QMath.Normalize(v);
    internal static Vector3 VecToAngles(Vector3 v) => QMath.VecToAngles(v);
    internal static Vector3 FixedVecToAngles(Vector3 v) => QMath.FixedVecToAngles(v);
    internal static float VecToYaw(Vector3 v) => QMath.VecToAngles(v with { Z = 0f }).Y;

    /// <summary>The view angles from one point to another.</summary>
    internal static Vector3 AimVec(Vector3 from, Vector3 to)
    {
        Vector3 way = QMath.Normalize(to - from);
        return QMath.VecToAngles(way with { Z = -way.Z });
    }

    internal static void MakeVectors(Vector3 angles) => QMath.AngleVectors(angles, out v_forward, out v_right, out v_up);
    internal static void FixedMakeVectors(Vector3 angles) => MakeVectors(angles with { X = -angles.X });

    /// <summary>An angle from 0 to 360.</summary>
    internal static float AngleMod(float angle)
    {
        angle %= 360f;
        return angle < 0f ? angle + 360f : angle;
    }

    /// <summary>An angle from -180 to 180.</summary>
    internal static float AngleMods(float angle) => angle - 360f * MathF.Floor(angle / 360f + 0.5f);

    /// <summary>The same turn as <paramref name="a"/>, the short way around when seen from <paramref name="b"/>.</summary>
    internal static float ShortAngle(float a, float b) => a > b ? a > b + 180f ? a - 360f : a : a < b - 180f ? a + 360f : a;

    internal static bool BoxesOverlap(Vector3 mins1, Vector3 maxs1, Vector3 mins2, Vector3 maxs2)
        => mins1.X <= maxs2.X && maxs1.X >= mins2.X && mins1.Y <= maxs2.Y && maxs1.Y >= mins2.Y && mins1.Z <= maxs2.Z && maxs1.Z >= mins2.Z;

    internal static Vector3 CompressShortVector(Vector3 v) => v;

    // ---- text ---------------------------------------------------------------------------------------------------------

    internal static string Substring(string text, float start, float length)
    {
        int from = Math.Clamp((int)start, 0, text.Length);
        return text.Substring(from, Math.Clamp((int)length, 0, text.Length - from));
    }

    internal static string StrCat(params ReadOnlySpan<string> parts) => string.Concat(parts!);
    internal static string Ftos(float value) => value.ToString(CultureInfo.InvariantCulture);
    internal static bool StartsWith(string text, string start) => text.StartsWith(start, StringComparison.Ordinal);
    internal static float StrLen(string text) => text.Length;

    // ---- traces -------------------------------------------------------------------------------------------------------

    internal static void TraceLine(Vector3 from, Vector3 to, float nomonsters, Ent ignore)
        => TraceBox(from, Vector3.Zero, Vector3.Zero, to, nomonsters, ignore);

    internal static void TraceBox(Vector3 from, Vector3 mins, Vector3 maxs, Vector3 to, float nomonsters, Ent ignore)
    {
        TraceResult t = Api.Trace.Trace(from, mins, maxs, to, (MoveFilter)(int)nomonsters, ignore.HostOrNull);
        trace_fraction = t.Fraction;
        trace_endpos = t.EndPos;
        trace_plane_normal = t.PlaneNormal;
        trace_plane_dist = t.PlaneDist;
        trace_startsolid = t.StartSolid;
        trace_allsolid = t.AllSolid;
        trace_inwater = t.InWater;
        trace_inopen = t.InOpen;
        trace_dphitcontents = t.DpHitContents;
        trace_dphitq3surfaceflags = t.DpHitQ3SurfaceFlags;
        _traceEnt = Ent.Of(t.Ent);
    }

    /// <summary>Follows the arc something thrown takes, with the ignored entity's own exceptions.</summary>
    internal static void TraceToss(Ent self, Ent ignore)
    {
        const float Step = 0.05f;
        Vector3 origin = self.Origin, velocity = self.Velocity;
        float fall = (self.Gravity == 0f ? 1f : self.Gravity) * Cvars.SvGravity * Step;
        for (int i = 0; i < 200; i++)
        {
            velocity.Z -= fall * 0.5f;
            TraceBox(origin, self.Mins, self.Maxs, origin + velocity * Step, MoveNormal, ignore ? ignore : self);
            velocity.Z -= fall * 0.5f;
            origin = trace_endpos;
            if (trace_fraction < 1f) return;
        }
    }

    /// <summary>What is at a point, as one of Quake's <c>CONTENT_*</c> numbers.</summary>
    internal static float PointContents(Vector3 point)
    {
        int contents = Qc.Contents(point);
        return (contents & DpcontentsSolid) != 0 ? ContentSolid
            : (contents & DpcontentsSky) != 0 ? ContentSky
            : (contents & DpcontentsLava) != 0 ? ContentLava
            : (contents & DpcontentsSlime) != 0 ? ContentSlime
            : (contents & DpcontentsWater) != 0 ? ContentWater : ContentEmpty;
    }

    internal static bool CheckPvs(Vector3 viewpoint, Ent target) => Api.Trace.CheckPvs(viewpoint, target.Origin);

    // ---- entities -----------------------------------------------------------------------------------------------------

    internal static Ent SpawnEntity(string className = "")
    {
        Entity e = Api.Entities.Spawn();
        SmbStates.Forget(e);
        e.ClassName = className;
        e.MoveType = MoveType.None;
        e.Solid = VortexArena.Common.Framework.Solid.Not;
        Ent self = Ent.Of(e);
        self.SpawnTime = Time;
        if (Created.Count >= _createdLimit)
        {
            Created.RemoveAll(static made => !made);
            _createdLimit = Math.Max(256, Created.Count * 2);
        }
        Created.Add(self);
        return self;
    }

    /// <summary>What the scripts have made, to take it away again when the match restarts.</summary>
    private static readonly List<Ent> Created = [];
    private static int _createdLimit = 256;

    /// <summary>Removes every monster and all that came from them.</summary>
    internal static void RemoveEverything(IEnumerable<Ent> fromMap)
    {
        Ent[] gone = [.. fromMap, .. Created];
        Created.Clear();
        foreach (Ent e in gone)
        {
            if (!e) continue;
            // Nothing that dies here has a last act: some scripts let others out when they go.
            e.Dtor = null;
            Delete(e);
        }
        Created.Clear();
        Lists.Clear();
        Hands.Clear();
    }

    internal static void Delete(Ent self)
    {
        if (self.HostOrNull is not { } host || Qc.IsPlayer(host)) return;
        // Parts delete each other: whatever deletes this again finds nothing left to do.
        Action<Ent>? dtor = self.Dtor;
        self.Dtor = null;
        dtor?.Invoke(self);
        self.Think = null;
        if (Triggers is { } triggers) triggers.RemoveEntity(host);
        if (!host.IsFreed) Qc.Remove(host);
    }

    internal static bool WasFreed(Ent self) => self.Host.IsFreed;

    internal static void SetOrigin(Ent self, Vector3 origin)
    {
        if (self.HostOrNull is { } host) Api.Entities.SetOrigin(host, origin);
    }

    internal static void SetSize(Ent self, Vector3 mins, Vector3 maxs)
    {
        if (self.HostOrNull is { } host) Api.Entities.SetSize(host, mins, maxs);
    }

    internal static void SetModel(Ent self, string model)
    {
        if (self.HostOrNull is not { } host) return;
        Vector3 mins = host.Mins, maxs = host.Maxs;
        Api.Entities.SetModel(host, model);
        // The scripts give every box themselves; the size of a model must not replace it.
        if (!model.StartsWith('*')) Api.Entities.SetSize(host, mins, maxs);
    }

    internal static void SetMovetype(Ent self, float movetype) => self.Movetype = movetype;
    internal static void SetThink(Ent self, Action<Ent>? think) => self.Think = think;
    internal static Action<Ent>? GetThink(Ent self) => self.Think;
    internal static void SetTouch(Ent self, Action<Ent, Ent>? touch) => self.Touch = touch;
    internal static Action<Ent, Ent>? GetTouch(Ent self) => self.Touch;

    internal static void LinkEdict(Ent self, bool touchTriggers)
    {
        if (self.HostOrNull is { } host) Api.Entities.SetOrigin(host, host.Origin);
    }

    internal static void SetAttachment(Ent self, Ent parent, string tag)
    {
        self.TagEntity = parent;
        self.TagName = tag;
        if (self.HostOrNull is { } host && parent.HostOrNull is { } to) Api.Services!.Models.SetAttachment(host, to, tag);
    }

    private static readonly List<string> Tags = [""];

    internal static float GetTagIndex(Ent self, string tag)
    {
        int index = Tags.IndexOf(tag);
        if (index >= 0) return index;
        Tags.Add(tag);
        return Tags.Count - 1;
    }

    /// <summary>Where a tag of the model is, with its directions in <c>v_forward</c>, <c>v_right</c> and <c>v_up</c>.</summary>
    internal static Vector3 GetTagInfo(Ent self, float index)
    {
        string tag = (int)index >= 0 && (int)index < Tags.Count ? Tags[(int)index] : "";
        if (tag.Length != 0 && self.HostOrNull is { } host
            && Api.Services!.Models.TryGetTag(host, tag, out Vector3 origin, out Vector3 f, out Vector3 r, out Vector3 u))
        {
            (v_forward, v_right, v_up) = (f, r, u);
            return origin;
        }
        // An attached model without tags goes where its parent goes.
        Ent at = self.TagEntity ? self.TagEntity : self;
        FixedMakeVectors(at.Angles);
        return at == self ? self.Origin : at.Origin + v_forward * self.Origin.X - v_right * self.Origin.Y + v_up * self.Origin.Z;
    }

    internal static bool IsPlayer(Ent e) => Qc.IsPlayer(e.HostOrNull);
    internal static bool IsMonster(Ent e) => Qc.IsMonster(e.HostOrNull);
    internal static bool IsTurret(Ent e) => e.Classname.StartsWith("turret_", StringComparison.Ordinal);
    internal static bool IsPure(Ent e) => e.Solid == SolidNot;
    internal static bool IsOnGround(Ent e) => e.Host.OnGround;
    internal static void SetOnGround(Ent e) => e.Host.Flags |= EntFlags.OnGround;

    internal static void UnsetOnGround(Ent e)
    {
        if (e.HostOrNull is { } host) Qc.LeaveGround(host);
    }

    /// <summary>The eyes of a player, the middle of everything else.</summary>
    internal static Vector3 CenterOrViewOfs(Ent e) => e.Origin + (IsPlayer(e) ? e.ViewOfs : (e.Mins + e.Maxs) * 0.5f);

    internal static void ObjError(Ent self, string text)
    {
        LogDebug($"{self.Classname} at {self.Origin}: {text}");
        Delete(self);
    }

    [System.Diagnostics.Conditional("DEBUG")]
    internal static void LogDebug(params ReadOnlySpan<object?> parts) => System.Diagnostics.Debug.WriteLine(string.Concat(parts.ToArray()));

    // ---- searches -----------------------------------------------------------------------------------------------------

    private static readonly List<Entity> Found = [];
    private static float _monstersAt = -1f;
    private static int _monsterSerial, _monstersSerial = -1;
    private static List<Ent> _monsters = [];

    /// <summary>Something became a monster, or stopped being one.</summary>
    internal static void MonstersChanged() => _monsterSerial++;

    private static List<Ent> Wrap(List<Entity> found)
    {
        List<Ent> result = new(found.Count);
        foreach (Entity e in found)
            if (!e.IsFreed) result.Add(Ent.Of(e));
        return result;
    }

    /// <summary>Everybody who plays, dead or alive.</summary>
    internal static List<Ent> Clients()
    {
        List<Ent> players = [];
        foreach (Entity e in Qc.Players())
            if (!e.IsFreed && e is not VortexArena.Common.Gameplay.Player { IsObserver: true }) players.Add(Ent.Of(e));
        return players;
    }

    /// <summary>Every entity, players first.</summary>
    private static List<Ent> Everything()
    {
        List<Ent> all = Wrap(Qc.Players());
        if (Api.Entities.All is { } others)
            for (int i = 0; i < others.Count; i++)
                if (!others[i].IsFreed) all.Add(Ent.Of(others[i]));
        return all;
    }

    /// <summary>Living and dead monsters.</summary>
    internal static List<Ent> MonsterEnts()
    {
        if (_monstersAt != Time || _monstersSerial != _monsterSerial)
        {
            _monstersAt = Time;
            _monstersSerial = _monsterSerial;
            _monsters = [];
            if (Api.Entities.All is { } all)
                for (int i = 0; i < all.Count; i++)
                    if (Qc.IsMonster(all[i]) && !all[i].IsFreed) _monsters.Add(Ent.Of(all[i]));
        }
        return _monsters;
    }

    internal static List<Ent> InRadius(Vector3 origin, float radius)
    {
        Api.Entities.FindInRadius(origin, radius, Found);
        return Wrap(Found);
    }

    internal static List<Ent> InBox(Vector3 mins, Vector3 maxs)
    {
        Api.Entities.FindInBox(mins, maxs, Found);
        return Wrap(Found);
    }

    internal static List<Ent> EntitiesOfClass(string className)
    {
        Api.Entities.FindByClass(className, Found);
        return Wrap(Found);
    }

    internal static List<Ent> EntitiesWithFlags(Func<Ent, int> field, int bits)
        => bits == FlMonster ? [.. MonsterEnts()] : Everything().FindAll(e => (field(e) & bits) != 0);

    internal static List<Ent> EntitiesWhere(Func<Ent, string> field, string value)
        => value.Length == 0 ? [] : Everything().FindAll(e => field(e) == value);

    internal static List<Ent> EntitiesWhere(Func<Ent, Ent> field, Ent value) => Everything().FindAll(e => field(e) == value);

    /// <summary>Everything a trigger with this target would fire.</summary>
    internal static List<Ent> Named(string name) => name.Length == 0 ? [] : [.. QuakeTriggerWorld.Named(name).Select(Ent.Of)];

    /// <summary>The next entity after <paramref name="start"/> with this value, or the world.</summary>
    internal static Ent Find(Ent start, Func<Ent, string> field, string value)
    {
        if (value.Length == 0) return World;
        List<Ent> all = Everything();
        for (int i = start ? all.IndexOf(start) + 1 : 0; i < all.Count; i++)
            if (field(all[i]) == value) return all[i];
        return World;
    }

    internal static Ent FindUnlocked(Ent start, Func<Ent, string> field, string value)
    {
        do start = Find(start, field, value);
        while (start && IsLocked(start));
        return start;
    }

    /// <summary>A corner or trigger a map has switched off for now.</summary>
    internal static bool IsLocked(Ent e) => ((int)e.Classlock & CflLocked) != 0 || Triggers?.Of(e.Host) is { Locked: true };

    private static Ent Linked(List<Ent> found)
    {
        for (int i = 0; i < found.Count; i++) found[i].Chain = i + 1 < found.Count ? found[i + 1] : World;
        return found.Count == 0 ? World : found[0];
    }

    internal static Ent FindChain(Func<Ent, string> field, string value) => Linked(EntitiesWhere(field, value));
    internal static Ent FindRadius(Vector3 origin, float radius) => Linked(InRadius(origin, radius));

    // ---- random selection ---------------------------------------------------------------------------------------------

    private static float _selectWeight, _selectPriority;

    internal static Ent RandomSelectionEnt = World;
    internal static QuakeMonsterScript RandomSelectionMonster = QuakeMonsterScript.None;
    internal static float RandomSelectionFloat;

    internal static void RandomSelectionInit()
    {
        _selectWeight = 0f;
        _selectPriority = -1f;
        RandomSelectionEnt = World;
        RandomSelectionMonster = QuakeMonsterScript.None;
        RandomSelectionFloat = 0f;
    }

    private static bool Selects(float weight, float priority)
    {
        if (priority < _selectPriority) return false;
        if (priority > _selectPriority)
        {
            _selectPriority = priority;
            _selectWeight = weight;
            return true;
        }
        _selectWeight += weight;
        return Random() * _selectWeight <= weight;
    }

    internal static void RandomSelectionAdd(Ent e, float weight, float priority)
    {
        if (Selects(weight, priority)) RandomSelectionEnt = e;
    }

    internal static void RandomSelectionAdd(QuakeMonsterScript monster, float weight, float priority)
    {
        if (Selects(weight, priority)) RandomSelectionMonster = monster;
    }

    internal static void RandomSelectionAdd(float value, float weight, float priority)
    {
        if (Selects(weight, priority)) RandomSelectionFloat = value;
    }
}
