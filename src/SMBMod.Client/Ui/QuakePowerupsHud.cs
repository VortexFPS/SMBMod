using SMBMod.Client.Logic;
using SMBMod.Shared;
using Vortex.Modding;

namespace SMBMod.Client.Ui;

/// <summary>One tile for each powerup and status effect: icon, seconds left, and a bar that runs down.</summary>
internal sealed class QuakePowerupsHud
{
    // The longest an effect was seen to have left since it began: the bar's full length. The server sends only what is left.
    private readonly float[] _full = new float[(int)StatusEffect.Count];

    public void Update(FrameContext c)
    {
        float[] left = c.State.Effects.TimeLeft;
        for (int i = 0; i < _full.Length; i++) _full[i] = left[i] <= 0f ? 0f : Math.Max(_full[i], left[i]);
    }

    public void Render(FrameContext c)
    {
        const float tile = 30f, gap = 4f;
        float[] left = c.State.Effects.TimeLeft;
        int count = 0;
        foreach (float time in left) if (time != 0f) count++;
        if (count == 0) return;
        int perRow = Math.Max(1, (int)(c.Width * 0.34f / (tile + gap)));
        float x0 = c.Width * 0.5f - (Math.Min(count, perRow) * (tile + gap) - gap) * 0.5f, y = c.Height * 0.90f - tile - 14f;
        Span<char> text = stackalloc char[8];
        int at = 0;
        for (int i = 1; i < left.Length; i++)
        {
            if (left[i] == 0f) continue;
            float x = x0 + at % perRow * (tile + gap), top = y - at / perRow * (tile + 12f);
            at++;
            EffectInfo info = EffectInfo.Of((StatusEffect)i);
            float alpha = ViewEffectMath.PowerupTint(left[i]) > 0f ? 1f : 0.45f; // blinks as it runs out
            Draw.Rect(x, top, tile, tile, 0x00000070);
            HudDraw.Icon(Art.Effects[i], x, top, tile, tile, info.Rgba, info.Name.AsSpan(0, Math.Min(3, info.Name.Length)), alpha);
            if (left[i] < 0f)
            {
                HudDraw.TextRight(x + tile - 1f, top + tile - 12f, 12f, Tint.White, "\u221E");
                continue;
            }
            LineBuilder line = new(text);
            line.Add((int)MathF.Ceiling(Math.Min(left[i], 999f)));
            HudDraw.TextRight(x + tile - 1f, top + tile - 13f, 13f, left[i] < 3f ? HudMath.LowColor : Tint.White, line.Text);
            HudDraw.Bar(x, top + tile + 1f, tile, 5f, HudMath.Fraction(left[i], _full[i]), info.Rgba, alpha);
        }
    }
}
