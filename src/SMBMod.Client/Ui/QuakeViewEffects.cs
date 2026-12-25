using SMBMod.Client.Logic;
using SMBMod.Shared;
using Vortex.Modding;

namespace SMBMod.Client.Ui;

/// <summary>Screen tints (damage, pick-ups, powerups, liquids, low health) and the server's effect hints. Drawn first, under the HUD.</summary>
internal sealed class QuakeViewEffects
{
    private int _pickups = -1;
    private float _pickup, _damage, _water, _lastHealth;

    public void Update(FrameContext c)
    {
        if (c.State.HasHud && c.State.Hud.PickupCounter != _pickups)
        {
            if (_pickups >= 0) _pickup = 1f;
            _pickups = c.State.Hud.PickupCounter;
        }
        _pickup = Math.Max(0f, _pickup - c.Dt * 3f);
        float lost = _lastHealth - c.View.Health;
        _lastHealth = c.View.Health;
        if (lost >= 1f) _damage = Math.Min(1f, _damage + lost * 0.015f + 0.1f);
        _damage = Math.Max(Math.Clamp(c.View.DamageFlash, 0f, 1f), _damage - c.Dt * 1.5f);
        // In within .02 s, out within .1 s, as the original.
        float water = Math.Clamp(c.View.Underwater, 0f, 1f);
        _water = ViewEffectMath.Approach(_water, water, water > _water ? 50f : 10f, c.Dt);
    }

    public void Render(FrameContext c)
    {
        if (c.HasPlayer) DrawParticles(c);
        // The client tints the view under water itself; this adds only the darker edge.
        if (_water > 0.01f) Edges(c, 0x204870FF, 0.35f * _water, 0.22f);
        if (_damage > 0.01f)
        {
            Full(c, 0xC01000FF, 0.16f * _damage);
            Edges(c, 0xC01000FF, 0.55f * _damage, 0.14f);
        }
        if (_pickup > 0f) Full(c, 0xD7BA45FF, 0.14f * _pickup);
        if (c.GameBoyRaised) return;
        float[] left = c.State.Effects.TimeLeft;
        for (int i = 1; i < left.Length; i++)
        {
            if (left[i] == 0f) continue;
            EffectInfo info = EffectInfo.Of((StatusEffect)i);
            if (info.ScreenTint > 0f) Full(c, info.Rgba, info.ScreenTint * ViewEffectMath.PowerupTint(left[i]));
        }
        float vignette = ViewEffectMath.LowHealthVignette(c.View.Health, c.Time);
        if (vignette > 0f) Edges(c, 0x900000FF, 0.6f * vignette, 0.2f);
    }

    private static void Full(FrameContext c, uint rgba, float alpha)
    {
        if (alpha > 0.004f) Draw.Rect(0f, 0f, c.Width, c.Height, Tint.Fade(rgba, alpha));
    }

    // A soft frame of nested rectangles: strongest at the edge.
    private static void Edges(FrameContext c, uint rgba, float alpha, float depth)
    {
        const int steps = 8;
        float step = c.Height * depth / steps;
        for (int i = 0; i < steps; i++)
        {
            float fall = 1f - (float)i / steps;
            HudDraw.Outline(i * step, i * step, c.Width - 2f * i * step, c.Height - 2f * i * step, step, Tint.Fade(rgba, alpha * fall * fall));
        }
    }

    private static void DrawParticles(FrameContext c)
    {
        foreach (ref readonly LiveParticle p in c.State.Particles.Items)
        {
            float t = p.Age / p.Effect.Lifetime, alpha = 1f - t;
            uint color = Tint.Fade(p.Effect.Rgba, alpha);
            bool visible = c.Projection.TryProject(p.Effect.X, p.Effect.Y, p.Effect.Z, out ScreenPoint at, 100f);
            if (p.Effect.Kind is ParticleKind.Beam or ParticleKind.Lightning)
            {
                if (visible && c.Projection.TryProject(p.Effect.EndX, p.Effect.EndY, p.Effect.EndZ, out ScreenPoint end, 100f))
                    Beam(p, at, end, color);
                continue;
            }
            if (!visible) continue;
            float reach = Math.Min(p.Effect.Size * c.Projection.UnitsToPixels(at.Depth), c.Height);
            if (p.Effect.Kind is ParticleKind.Explosion or ParticleKind.Teleport)
                HudDraw.Arc(at.X, at.Y, Math.Max(1f, reach * MathF.Sqrt(t)), 0f, MathF.Tau, 20, 1f + 3f * alpha, Tint.Fade(color, 0.6f));
            uint random = p.Seed;
            float dot = Math.Clamp(reach * 0.07f, 1f, 8f) * (1f - 0.5f * t);
            for (int i = 0; i < 14; i++)
            {
                random = random * 1664525u + 1013904223u;
                (float s, float cos) = MathF.SinCos((random >> 16) / 65536f * MathF.Tau);
                float far = reach * (0.35f + (random >> 8 & 255) / 255f * 0.65f) * t;
                float fall = p.Effect.Kind switch
                {
                    ParticleKind.Blood or ParticleKind.Spark => reach * 0.6f * t * t,
                    ParticleKind.Fire or ParticleKind.Pickup => -reach * 0.6f * t,
                    _ => 0f,
                };
                Draw.Rect(at.X + cos * far - dot * 0.5f, at.Y + s * far + fall - dot * 0.5f, dot, dot, color);
            }
        }
    }

    private static void Beam(in LiveParticle p, in ScreenPoint a, in ScreenPoint b, uint color)
    {
        if (p.Effect.Kind == ParticleKind.Beam)
        {
            Draw.Line(a.X, a.Y, b.X, b.Y, 5f, Tint.Fade(color, 0.35f));
            Draw.Line(a.X, a.Y, b.X, b.Y, 1.5f, color);
            return;
        }
        // Lightning: the same line with joints knocked sideways, differently some twenty times a second.
        uint random = p.Seed + (uint)(p.Age * 20f) * 7919u;
        float dx = b.X - a.X, dy = b.Y - a.Y, length = MathF.Sqrt(dx * dx + dy * dy);
        if (length < 1f) return;
        float x = a.X, y = a.Y;
        const int joints = 8;
        for (int i = 1; i <= joints; i++)
        {
            random = random * 1664525u + 1013904223u;
            float off = i == joints ? 0f : ((random >> 16) / 65536f - 0.5f) * length * 0.08f;
            float nx = a.X + dx * i / joints - dy / length * off, ny = a.Y + dy * i / joints + dx / length * off;
            Draw.Line(x, y, nx, ny, 2f, color);
            (x, y) = (nx, ny);
        }
    }
}
