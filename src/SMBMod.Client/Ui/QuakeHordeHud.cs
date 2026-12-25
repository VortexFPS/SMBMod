using SMBMod.Client.Logic;
using SMBMod.Shared;
using Vortex.Modding;

namespace SMBMod.Client.Ui;

/// <summary>Horde and tower defence: wave, monsters left, the boss, and the champion's abilities.</summary>
internal sealed class QuakeHordeHud
{
    private int _champion;
    private float _notice, _shownBoss;

    public void Update(FrameContext c)
    {
        ChampionStateMessage champion = c.State.Champion;
        if (champion.ChampionId != _champion)
        {
            _champion = champion.ChampionId;
            _notice = _champion != 0 ? 6f : 0f;
        }
        _notice = Math.Max(0f, _notice - c.Dt);
        // The bar follows a hit instead of jumping.
        float boss = HudMath.Fraction(c.State.Wave.BossHealth, c.State.Wave.BossHealthMax);
        _shownBoss = c.State.Wave.Has(WaveFlags.Boss) ? ViewEffectMath.Approach(_shownBoss, boss, 0.8f, c.Dt) : 1f;
    }

    public void Render(FrameContext c)
    {
        HordeWaveMessage wave = c.State.Wave;
        if (wave.Has(WaveFlags.Active)) DrawWave(c, wave);
        if (wave.Has(WaveFlags.Boss)) DrawBoss(c, wave);
        if (c.State.Champion.ChampionId != 0) DrawChampion(c, c.State.Champion);
    }

    private static readonly string[] s_phases = ["Loading", "Build", "Combat", "Victory"];

    private static void DrawWave(FrameContext c, HordeWaveMessage wave)
    {
        Span<char> text = stackalloc char[48];
        float x = c.Width - 16f, y = 16f;
        LineBuilder line = new(text);
        line.Add("Wave ");
        line.Add(wave.Wave);
        if (wave.WaveCount > 0) { line.Add('/'); line.Add(wave.WaveCount); }
        HudDraw.TextRight(x, y, 20f, wave.Wave > 0 && wave.Wave % 3 == 0 ? HudMath.LowColor : HudDraw.Gold, line.Text);
        y += 26f;
        if (wave.Phase == WavePhase.Combat)
        {
            line = new(text);
            line.Add(wave.MonstersRemaining);
            line.Add(wave.MonstersRemaining == 1 ? " monster left" : " monsters left");
            HudDraw.TextRight(x, y, 14f, Tint.White, line.Text);
            if (wave.MonstersTotal > 0) HudDraw.Bar(x - 150f, y + 19f, 150f, 6f, HudMath.Fraction(wave.MonstersRemaining, wave.MonstersTotal), 0xD04020FF);
            y += 30f;
        }
        else
        {
            line = new(text);
            line.Add(wave.Has(WaveFlags.TowerDefence) ? s_phases[(int)wave.Phase] : wave.Phase == WavePhase.Victory ? "Victory" : "Next wave");
            if (wave.PhaseTimeLeft > 0f) { line.Add(" "); line.AddClock(MathF.Ceiling(wave.PhaseTimeLeft)); }
            HudDraw.TextRight(x, y, 14f, Tint.White, line.Text);
            y += 20f;
        }
        if (wave.Lives <= 0) return;
        line = new(text);
        line.Add("Lives ");
        line.Add(wave.Lives);
        HudDraw.TextRight(x, y, 13f, wave.Lives == 1 ? HudMath.LowColor : HudDraw.Dim, line.Text);
    }

    private void DrawBoss(FrameContext c, HordeWaveMessage wave)
    {
        float w = c.Width * 0.30f, x = (c.Width - w) * 0.5f, y = 8f;
        HudDraw.TextFitted(x, y, 15f, w, Tint.White, wave.BossName.Span, centered: true);
        y += 20f;
        if (Art.BossBarBack != 0) Draw.Pic(Art.BossBarBack, x, y, w, 14f);
        float real = HudMath.Fraction(wave.BossHealth, wave.BossHealthMax);
        HudDraw.Bar(x, y, w, 14f, Math.Max(_shownBoss, real), 0xE0B040FF);
        uint fill = wave.Has(WaveFlags.BossFrozen) ? 0x909090FF : 0xC01810FF;
        if (real > 0f)
        {
            if (Art.BossBar != 0) Draw.SubPic(Art.BossBar, x, y, w * real, 14f, 0f, 0f, real, 1f, fill);
            else Draw.Rect(x + 1f, y + 1f, (w - 2f) * real, 12f, fill);
        }
        HudDraw.Outline(x, y, w, 14f, 1f, HudDraw.PanelEdge);
        if (!wave.BossDescription.IsEmpty) HudDraw.TextFitted(x, y + 17f, 11f, w, HudDraw.Dim, wave.BossDescription.Span, centered: true);
    }

    private void DrawChampion(FrameContext c, ChampionStateMessage champion)
    {
        float x = 16f, y = c.Height * 0.72f;
        HudDraw.Text(x, y, 14f, HudDraw.Gold, champion.Name.Span);
        y += 19f;
        if (!champion.AbilityName.IsEmpty) { Ability(x, y, champion.AbilityName.Span, champion.AbilityCooldown, champion.AbilityCooldownMax, champion.AbilityActive, champion.Charges); y += 28f; }
        if (!champion.PassiveName.IsEmpty) Ability(x, y, champion.PassiveName.Span, champion.PassiveCooldown, champion.PassiveCooldownMax, false, 0);

        if (_notice <= 0f || c.MenuOpen) return;
        float alpha = Math.Min(1f, _notice);
        HudDraw.TextCentered(c.Width * 0.5f, c.Height * 0.60f, 22f, Tint.Fade(HudDraw.Gold, alpha), champion.Name.Span);
        HudDraw.TextCentered(c.Width * 0.5f, c.Height * 0.60f + 28f, 13f, Tint.Rgba(1f, 1f, 1f, alpha), champion.AbilityName.Span);
    }

    private static void Ability(float x, float y, ReadOnlySpan<char> name, float left, float max, bool active, int charges)
    {
        const float width = 150f;
        bool ready = left <= 0f;
        Span<char> text = stackalloc char[64];
        LineBuilder line = new(text);
        line.Add(name);
        if (charges > 0) { line.Add(" x"); line.Add(charges); }
        HudDraw.TextFitted(x, y, 12f, width - 36f, active ? 0xFFFF60FF : ready ? Tint.White : HudDraw.Dim, line.Text);
        line = new(text);
        if (active) line.Add("ON");
        else if (ready) line.Add("READY");
        else line.AddTenths(left);
        HudDraw.TextRight(x + width, y, 12f, ready || active ? 0x60FF60FF : HudDraw.Dim, line.Text);
        HudDraw.Bar(x, y + 15f, width, 6f, ready ? 1f : 1f - HudMath.Fraction(left, max), active ? 0xFFE040FFu : ready ? 0x40D040FFu : 0x4080C0FFu);
    }
}
