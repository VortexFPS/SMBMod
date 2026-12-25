using SMBMod.Client.Logic;
using SMBMod.Shared;
using Vortex.Modding;

namespace SMBMod.Client.Ui;

/// <summary>
/// Names and health bars over players and monsters. The server says who gets one
/// (<see cref="SmbNetEventsEx.Nameplates"/>), so it also decides what must stay secret; the position comes
/// from the client's own list of entities.
/// </summary>
internal sealed class QuakeShownames
{
    private const float Above = 36f, FadePerSecond = 4f, NearDistance = 600f, FarDistance = 2200f;

    // By entity number, so a plate keeps its fade when the list is sent again in another order.
    private readonly int[] _entity = new int[NameplatesMessage.MaxPlates];
    private readonly float[] _alpha = new float[NameplatesMessage.MaxPlates];
    private readonly ScreenPoint[] _points = new ScreenPoint[NameplatesMessage.MaxPlates];
    private readonly bool[] _visible = new bool[NameplatesMessage.MaxPlates];
    private readonly int[] _nextEntity = new int[NameplatesMessage.MaxPlates];
    private readonly float[] _nextAlpha = new float[NameplatesMessage.MaxPlates];

    public void Render(FrameContext c)
    {
        NameplatesMessage plates = c.State.Nameplates;
        for (int i = 0; i < plates.Count; i++)
        {
            _visible[i] = false;
            _nextEntity[i] = plates.Plates[i].EntityIndex;
            _nextAlpha[i] = 0f;
            for (int j = 0; j < _entity.Length; j++)
                if (_entity[j] == _nextEntity[i]) { _nextAlpha[i] = _alpha[j]; break; }
        }
        for (int i = 0; i < _entity.Length; i++) (_entity[i], _alpha[i]) = i < plates.Count ? (_nextEntity[i], _nextAlpha[i]) : (0, 0f);
        if (plates.Count == 0 || !c.HasPlayer) return;

        int entities = Mod.EntityCount;
        for (int e = 0; e < entities; e++)
        {
            if (!Mod.TryGetEntity(e, out EntityState entity)) continue;
            for (int i = 0; i < plates.Count; i++)
            {
                if (_entity[i] != entity.EntityIndex) continue;
                _visible[i] = c.Projection.TryProject(entity.OriginX, entity.OriginY, entity.OriginZ + Above, out _points[i]) && _points[i].Depth < FarDistance;
                break;
            }
        }

        for (int i = 0; i < plates.Count; i++)
        {
            Nameplate plate = plates.Plates[i];
            float target = _visible[i] ? 1f : 0f;
            for (int j = 0; j < plates.Count && _visible[i]; j++)
                // Where two would cover each other the nearer one wins.
                if (j != i && _visible[j] && _points[j].Depth < _points[i].Depth && MathF.Abs(_points[j].X - _points[i].X) < 60f && MathF.Abs(_points[j].Y - _points[i].Y) < 20f)
                { target = 0.4f; break; }
            _alpha[i] = ViewEffectMath.Approach(_alpha[i], target, FadePerSecond * ((plate.Flags & NameplateFlags.Dead) != 0 ? 0.25f : 1f), c.Dt);
            if (_visible[i] && _alpha[i] > 0f) DrawPlate(plate, _points[i], _alpha[i]);
        }
    }

    private static void DrawPlate(Nameplate plate, in ScreenPoint at, float alpha)
    {
        float distance = Math.Clamp((at.Depth - NearDistance) / (FarDistance - NearDistance), 0f, 1f);
        alpha *= 1f - distance;
        if (alpha <= 0.02f) return;
        bool boss = (plate.Flags & NameplateFlags.Boss) != 0, monster = (plate.Flags & NameplateFlags.Monster) != 0, friend = (plate.Flags & NameplateFlags.Friend) != 0;
        float scale = 1f - 0.5f * distance, size = 13f * scale, w = (boss ? 110f : 70f) * scale, h = 5f * scale;
        float x = at.X - w * 0.5f, y = at.Y - h;
        HudDraw.TextCentered(at.X, y - size * 1.25f, size, Tint.Fade(friend ? 0x80FF80FF : monster ? 0xFFB080FF : Tint.White, alpha), plate.Name.Span);
        if ((plate.Flags & NameplateFlags.Dead) != 0) return;
        float health = plate.Health / 100f;
        HudDraw.Bar(x, y, w, h, health, monster ? 0xD03018FF : Tint.Lerp(0xE02010FF, 0x30D030FF, health), alpha);
        if (plate.Armor > 0) HudDraw.Bar(x, y + h + 1f, w, Math.Max(2f, h * 0.6f), plate.Armor / 100f, 0x4090FFFF, alpha);
    }
}
