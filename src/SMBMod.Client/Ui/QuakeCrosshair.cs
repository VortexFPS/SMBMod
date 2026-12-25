using SMBMod.Client.Logic;
using SMBMod.Shared;
using Vortex.Modding;

namespace SMBMod.Client.Ui;

/// <summary>The crosshair: its shape by weapon, its colour by health, with marks for hits, kills and pick-ups.</summary>
internal sealed class QuakeCrosshair
{
    private int _hits = -1, _kills = -1, _pickups = -1;
    private float _hit, _kill, _pickup, _size = 1f;
    private uint _color = Tint.White;

    public void Update(FrameContext c)
    {
        HudSnapshotMessage hud = c.State.Hud;
        if (c.State.HasHud)
        {
            // The first snapshot only tells where the counters stand.
            if (_hits >= 0 && hud.HitCounter != _hits) _hit = 1f;
            if (_kills >= 0 && hud.KillCounter != _kills) _kill = 1f;
            if (_pickups >= 0 && hud.PickupCounter != _pickups) _pickup = 1f;
            (_hits, _kills, _pickups) = (hud.HitCounter, hud.KillCounter, hud.PickupCounter);
        }
        _hit = Math.Max(0f, _hit - c.Dt * 4f);
        _kill = Math.Max(0f, _kill - c.Dt * 2f);
        _pickup = Math.Max(0f, _pickup - c.Dt * 4f);

        // Shape and colour change over about a tenth of a second, not at once.
        float blend = Math.Clamp(c.Dt * 12f, 0f, 1f);
        _color = Tint.Lerp(_color, HudMath.CrosshairHealthColor(c.View.Health), blend);
        _size += (SizeFor(c.View.ActiveSlot) - _size) * blend;
    }

    private static float SizeFor(int slot) => slot switch { 0 => 0.7f, 1 => 1.2f, 2 => 1.6f, 5 or 6 => 1.15f, _ => 1f };

    public void Render(FrameContext c)
    {
        if (c.ShowScores || c.MenuOpen || c.GameBoyRaised || !c.View.Alive) return;
        float x = c.Width * 0.5f, y = c.Height * 0.5f, r = 9f * _size * (1f + 0.45f * _pickup);
        uint color = Tint.Fade(_color, 0.85f);
        switch (c.View.ActiveSlot)
        {
            case 0: // axe: a dot
                Dot(x, y, 2.5f, color);
                break;
            case 1 or 2: // shotguns: the spread as a circle
                HudDraw.Arc(x, y, r, 0f, MathF.Tau, 20, 1.5f, color);
                Dot(x, y, 1.5f, color);
                break;
            case 5: // grenades: marks below for the arc
                Cross(x, y, r, 3f, color);
                for (int i = 1; i <= 3; i++) Draw.Rect(x - 6f + i, y + r + i * 5f, 12f - 2f * i, 1.5f, color);
                break;
            case 6: // rockets: corners
                for (int i = 0; i < 4; i++)
                {
                    float sx = (i & 1) * 2 - 1, sy = (i >> 1) * 2 - 1;
                    Draw.Line(x + sx * r, y + sy * r, x + sx * r * 0.5f, y + sy * r, 1.5f, color);
                    Draw.Line(x + sx * r, y + sy * r, x + sx * r, y + sy * r * 0.5f, 1.5f, color);
                }
                Dot(x, y, 1.5f, color);
                break;
            case 7: // lightning: a circle and a cross
                HudDraw.Arc(x, y, r, 0f, MathF.Tau, 16, 1.2f, color);
                Cross(x, y, r * 0.7f, 2f, color);
                break;
            default:
                Cross(x, y, r, 3f, color);
                Dot(x, y, 1f, color);
                break;
        }
        if (_hit > 0f || _kill > 0f)
        {
            uint mark = _kill > 0f ? Tint.Rgba(1f, 0.15f, 0.1f, _kill) : Tint.Rgba(1f, 1f, 1f, _hit);
            float inner = r + 3f, outer = r + 9f + 4f * _kill;
            for (int i = 0; i < 4; i++)
            {
                float sx = ((i & 1) * 2 - 1) * 0.707f, sy = ((i >> 1) * 2 - 1) * 0.707f;
                Draw.Line(x + sx * inner, y + sy * inner, x + sx * outer, y + sy * outer, 2f, mark);
            }
            HudDraw.Arc(x, y, outer + 3f, 0f, MathF.Tau, 20, 1f, Tint.Fade(mark, 0.5f));
        }
    }

    private static void Dot(float x, float y, float r, uint color) => Draw.Rect(x - r, y - r, 2f * r, 2f * r, color);

    private static void Cross(float x, float y, float r, float gap, uint color)
    {
        Draw.Rect(x - r, y - 0.75f, r - gap, 1.5f, color);
        Draw.Rect(x + gap, y - 0.75f, r - gap, 1.5f, color);
        Draw.Rect(x - 0.75f, y - r, 1.5f, r - gap, color);
        Draw.Rect(x - 0.75f, y + gap, 1.5f, r - gap, color);
    }
}
