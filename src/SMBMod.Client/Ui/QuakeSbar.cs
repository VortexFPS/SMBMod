using SMBMod.Client.Logic;
using SMBMod.Shared;
using Vortex.Modding;

namespace SMBMod.Client.Ui;

/// <summary>
/// The Quake status bar: inventory strip above, armour, face, health and ammunition below, and the score
/// table. A compact form shows only the numbers, in the corners.
/// </summary>
internal sealed class QuakeSbar
{
    private const float HurtFaceSeconds = 0.2f, FeedStay = 1.75f, FeedFade = 0.75f;
    private const int FeedLines = 10;

    private readonly float[] _weaponAge = new float[HudSnapshotMessage.WeaponSlots];
    private readonly FixedText[] _feed = new FixedText[FeedLines];
    private readonly float[] _feedAge = new float[FeedLines];
    private int _feedCount, _pickups = -1, _owned = -1;
    private float _lastHealth, _hurt, _healthFlash;

    public bool Compact;

    public QuakeSbar()
    {
        _weaponAge.AsSpan().Fill(1000f);
        for (int i = 0; i < FeedLines; i++) _feed[i] = new FixedText(48);
    }

    public void Update(FrameContext c)
    {
        ref PlayerView v = ref c.View;
        _hurt -= c.Dt;
        _healthFlash = Math.Max(0f, _healthFlash - c.Dt * 2f);
        if (v.Health <= _lastHealth - 3f) (_hurt, _healthFlash) = (HurtFaceSeconds, 1f);
        _lastHealth = v.Health;

        // The first list of weapons is what the player already had, not a pick-up.
        int gained = _owned < 0 ? 0 : v.WeaponsOwned & ~_owned;
        for (int i = 0; i < _weaponAge.Length; i++) _weaponAge[i] = (gained >> i & 1) != 0 ? 0f : _weaponAge[i] + c.Dt;
        if (c.State.HasHud) _owned = v.WeaponsOwned;

        int kept = 0;
        for (int i = 0; i < _feedCount; i++)
        {
            _feedAge[i] += c.Dt;
            if (_feedAge[i] >= FeedStay + FeedFade) continue;
            (_feed[kept], _feed[i], _feedAge[kept]) = (_feed[i], _feed[kept], _feedAge[i]);
            kept++;
        }
        _feedCount = kept;
        HudSnapshotMessage hud = c.State.Hud;
        if (c.State.HasHud && hud.PickupCounter != _pickups)
        {
            if (_pickups >= 0 && !hud.PickupName.IsEmpty) AddToFeed(hud.PickupName.Span);
            _pickups = hud.PickupCounter;
        }
    }

    private void AddToFeed(ReadOnlySpan<char> name)
    {
        int slot = Math.Min(_feedCount, FeedLines - 1);
        FixedText line = _feed[slot];
        for (int i = slot; i > 0; i--) (_feed[i], _feedAge[i]) = (_feed[i - 1], _feedAge[i - 1]);
        (_feed[0], _feedAge[0]) = (line, 0f);
        line.Set(name);
        _feedCount = Math.Min(_feedCount + 1, FeedLines);
    }

    public void Render(FrameContext c)
    {
        if (Compact) DrawCompact(c);
        else DrawClassic(c);
        DrawFeed(c);
        if (c.Has(HudFlags.TowerDefence)) DrawTowerDefence(c);
        if (c.ShowScores) DrawScores(c);
    }

    // ---- the classic bar ---------------------------------------------------------------------------------

    private void DrawClassic(FrameContext c)
    {
        ref PlayerView v = ref c.View;
        float w = Math.Max(c.Width * 0.32f, 320f), h = c.Height * 0.08f, x = (c.Width - w) * 0.5f, y = c.Height - h, half = h * 0.5f;
        Background(Art.Inventory, x, y, w, half);
        Background(Art.StatusBar, x, y + half, w, half);

        float column = w / 12f;
        for (int i = 0; i < HudSnapshotMessage.WeaponSlots; i++)
        {
            if ((v.WeaponsOwned >> i & 1) == 0) continue;
            float left = x + i * column, top = y + half * 0.35f, height = half * 0.65f;
            bool active = v.ActiveSlot == i;
            if (active || HudMath.PickupFlash(_weaponAge[i])) Draw.Rect(left, top, column, height, 0xFFFF0054);
            HudDraw.Icon(Art.Weapons[i], left, top, column, height, active ? 0xFFD040FF : 0x907050FF, Art.WeaponLabels[i]);
        }

        // Ammunition above the icons, as the original has it: four counts, then the mission packs' three.
        Span<char> text = stackalloc char[8];
        float small = half * 0.34f;
        for (int i = 0; i < 4; i++)
        {
            int count = i switch { 0 => v.Shells, 1 => v.Nails, 2 => v.Rockets, _ => v.Cells };
            LineBuilder line = new(text);
            line.Add(count);
            bool active = (int)v.AmmoKind == i + 1;
            HudDraw.TextRight(x + (i + 1) * 1.5f * column - 3f, y, small, active ? 0xFFFF00FF : 0xC8A070FF, line.Text);
        }
        for (int i = 4; i < HudSnapshotMessage.AmmoKinds && c.State.HasHud; i++)
        {
            int count = c.State.Hud.Ammo[i];
            if (count <= 0 && (int)v.AmmoKind != i + 1) continue;
            LineBuilder line = new(text);
            line.Add(count);
            HudDraw.TextRight(x + (i + 1) * 1.5f * column - 3f, y, small, (int)v.AmmoKind == i + 1 ? 0xFFFF00FF : 0xE06040FF, line.Text);
        }
        DrawKeysAndRunes(c, x + 10f * column, y + half * 0.35f, column * 2f, half * 0.65f);

        float cell = w / 15f, row = y + half;
        DrawArmor(c, x, row, cell, half);
        DrawFace(c, x + 6f * cell, row, cell, half);
        DrawHealthNumber(c, x + 7f * cell, row, cell, half);
        DrawAmmo(c, x + 11f * cell, row, cell, half);

        DrawScoreColumn(c, x - 12f, y, h);
        if (c.Has(HudFlags.Deathmatch)) DrawMiniScores(c, x + w + 12f, y, h);
        if (c.State.HasHud) DrawPurse(c, x + w + 12f, y - 18f);
    }

    private static void Background(int picture, float x, float y, float w, float h)
    {
        if (picture != 0) { Draw.Pic(picture, x, y, w, h); return; }
        Draw.Rect(x, y, w, h, 0x3A2A1CE8);
        Draw.Rect(x, y, w, 1.5f, 0x7A5A3CFF);
        Draw.Rect(x, y + h - 1.5f, w, 1.5f, 0x1C120AFF);
    }

    private static void DrawKeysAndRunes(FrameContext c, float x, float y, float w, float h)
    {
        if (!c.State.HasHud) return;
        HudSnapshotMessage hud = c.State.Hud;
        float key = w * 0.5f / 3f;
        for (int i = 0; i < 3; i++)
            if ((hud.Keys >> i & 1) != 0)
                HudDraw.Icon(Art.Keys[i], x + i * key, y, key, h, i switch { 0 => 0xC0C8D8FF, 1 => 0xFFD040FF, _ => 0xFF6040FF }, "K");
        float rune = w * 0.5f / 4f;
        for (int i = 0; i < 4; i++)
            if ((hud.Runes >> i & 1) != 0)
                HudDraw.Icon(Art.Runes[i], x + w * 0.5f + i * rune, y, rune, h, 0x60A0FFFF, "");
    }

    private static void DrawArmor(FrameContext c, float x, float y, float cell, float h)
    {
        ref PlayerView v = ref c.View;
        if (v.Invulnerable)
        {
            HudDraw.Icon(Art.Disc, x, y, cell, h, 0x00CCFFFF, "*");
            HudDraw.BigNumber(x + cell, y, cell, h, 666, HudMath.CyanColor);
            return;
        }
        if (v.ArmorKind != ArmorKind.None && (int)v.ArmorKind < Art.Armor.Length)
            HudDraw.Icon(Art.Armor[(int)v.ArmorKind], x, y, cell, h, ArmorColor(v.ArmorKind), "A");
        HudDraw.BigNumber(x + cell, y, cell, h, Whole(v.Armor), HudMath.ArmorDigitsColor(v.Armor, v.ArmorKind, false));
    }

    private static uint ArmorColor(ArmorKind kind) => kind switch
    {
        ArmorKind.Green => 0x40B040FF, ArmorKind.Yellow => 0xD0C030FF, ArmorKind.Red => 0xD03020FF,
        ArmorKind.Mage => 0x9050E0FF, ArmorKind.Tech => 0x00CCFFFF, _ => 0xA0A0A0FF,
    };

    // Health is never shown as 0 while alive.
    private static int Whole(float value) => (int)MathF.Ceiling(Math.Clamp(value, -999f, 9999f));

    private void DrawHealthNumber(FrameContext c, float x, float y, float cell, float h)
    {
        if (_healthFlash > 0f) Draw.Rect(x, y, cell * 3f, h, Tint.Rgba(1f, 0f, 0f, _healthFlash * 0.45f));
        HudDraw.BigNumber(x, y, cell, h, Whole(c.View.Health),
            HudMath.HealthDigitsColor(c.View.Health, c.State.HasEffect(StatusEffect.Withering), c.State.HasEffect(StatusEffect.FieldGenerator)));
    }

    private static void DrawAmmo(FrameContext c, float x, float y, float cell, float h)
    {
        ref PlayerView v = ref c.View;
        if (c.Has(HudFlags.Mana))
        {
            int mana = c.State.Hud.Mana;
            uint fill = Tint.Lerp(HudMath.CyanColor, 0xFF20C0FF, (mana - 100f) / 100f);
            HudDraw.Bar(x, y + h * 0.2f, cell, h * 0.6f, 1f, fill);
            HudDraw.BigNumber(x + cell, y, cell, h, mana, mana <= 10 ? HudMath.LowColor : fill);
            return;
        }
        if (v.Ammo < 0) return;
        if ((int)v.AmmoKind is > 0 and var kind && kind < Art.Ammo.Length)
            HudDraw.Icon(Art.Ammo[kind], x, y, cell, h, 0xB08050FF, AmmoLabel(v.AmmoKind));
        HudDraw.BigNumber(x + cell, y, cell, h, v.Ammo, HudMath.AmmoDigitsColor(v.Ammo));
    }

    private static string AmmoLabel(AmmoKind kind) => kind switch
    {
        AmmoKind.Shells => "SH", AmmoKind.Nails => "NL", AmmoKind.Rockets => "RK", AmmoKind.Cells => "CL",
        AmmoKind.LavaNails => "LV", AmmoKind.MultiRockets => "MR", AmmoKind.Plasma => "PL", _ => "DR",
    };

    // ---- the face ----------------------------------------------------------------------------------------

    // The stand-in for the face pictures. s skin, d shadow, h hair, e eye, m mouth; the rows are drawn as runs of one colour.
    private static readonly string[] s_face =
    [
        "..hhhhhhhh..",
        ".hhhhhhhhhh.",
        ".hssssssssh.",
        ".sddssssdds.",
        ".seessssees.",
        ".ssssddssss.",
        ".sssdssdsss.",
        ".ssssssssss.",
        ".ssmmmmmmss.",
        "..ssssssss..",
        "...dsssssd..",
    ];

    private void DrawFace(FrameContext c, float x, float y, float w, float h)
    {
        ref PlayerView v = ref c.View;
        Face face = HudMath.FaceFor(v.Health, v.Quad, v.Invisible, v.Invulnerable);
        bool hurt = _hurt > 0f;
        int picture = face >= Face.Quad ? Art.SpecialFaces[face - Face.Quad] : hurt ? Art.HurtFaces[(int)face] : Art.Faces[(int)face];
        if (picture == 0 && face < Face.Quad) picture = Art.Faces[(int)face];
        if (picture != 0) { Draw.Pic(picture, x, y, w, h); return; }

        float damage = 1f - HudMath.Fraction(v.Health, 100f), alpha = v.Invisible ? 0.35f : 1f;
        uint skin = Tint.Lerp(0xD8A070FF, 0xA83020FF, hurt ? 0.9f : damage * 0.7f);
        uint eyes = v.Quad ? 0x40A0FFFF : v.Invulnerable ? 0xFFE040FF : 0x101010FF;
        if (v.Quad) skin = Tint.Lerp(skin, 0x4060FFFF, 0.5f);
        if (v.Invulnerable) skin = Tint.Lerp(skin, 0xFFE080FF, 0.4f);
        float px = w / 12f, py = h / s_face.Length;
        for (int row = 0; row < s_face.Length; row++)
        {
            string line = s_face[row];
            for (int from = 0; from < line.Length;)
            {
                int to = from + 1;
                while (to < line.Length && line[to] == line[from]) to++;
                uint color = line[from] switch
                {
                    's' => skin,
                    'd' => Tint.Lerp(skin, 0x000000FF, 0.35f),
                    'h' => 0x3A2414FFu,
                    'e' => eyes,
                    'm' => hurt || v.Health < 40f ? 0x600808FFu : 0x7A3020FFu,
                    _ => 0u,
                };
                if (color != 0) Draw.Rect(x + from * px, y + row * py, (to - from) * px, py, Tint.Fade(color, alpha));
                from = to;
            }
        }
        // Blood, more of it the worse things are.
        if (v.Health < 60f) Draw.Rect(x + px * 3f, y + py * 5f, px, py * 4f, Tint.Fade(0xA00000FF, alpha));
        if (v.Health < 30f) Draw.Rect(x + px * 7f, y + py * 3f, px * 1.5f, py * 6f, Tint.Fade(0xA00000FF, alpha));
    }

    // ---- compact -----------------------------------------------------------------------------------------

    private void DrawCompact(FrameContext c)
    {
        ref PlayerView v = ref c.View;
        float h = c.Height * 0.055f, cell = h * 0.72f, y = c.Height - h - 14f;
        DrawFace(c, 16f, y, h, h);
        DrawHealthNumber(c, 20f + h, y, cell, h);
        if (v.ArmorKind != ArmorKind.None || v.Invulnerable) DrawArmor(c, 32f + h + cell * 3f, y, cell, h);
        DrawAmmo(c, c.Width - 16f - cell * 4f, y, cell, h);

        const float slot = 26f;
        int owned = System.Numerics.BitOperations.PopCount((uint)v.WeaponsOwned & 0x3FF);
        float x = c.Width - 16f - owned * slot, top = y - 24f;
        for (int i = 0; i < HudSnapshotMessage.WeaponSlots; i++)
        {
            if ((v.WeaponsOwned >> i & 1) == 0) continue;
            bool active = v.ActiveSlot == i;
            if (active || HudMath.PickupFlash(_weaponAge[i])) Draw.Rect(x, top, slot, 18f, 0xFFFF0054);
            HudDraw.Icon(Art.Weapons[i], x, top, slot, 18f, active ? 0xFFD040FF : 0x907050FF, Art.WeaponLabels[i], active ? 1f : 0.6f);
            x += slot;
        }
        if (!c.State.HasHud) return;
        if (!c.State.Hud.WeaponName.IsEmpty) HudDraw.TextRight(c.Width - 16f, top - 16f, 12f, HudDraw.Dim, c.State.Hud.WeaponName.Span);
        DrawKeysAndRunes(c, 16f, y - 24f, 120f, 18f);
        DrawPurse(c, 16f, y - 44f);
        if (c.Has(HudFlags.Deathmatch)) DrawMiniScores(c, c.Width - 170f, 14f, 48f);
    }

    // ---- scores ------------------------------------------------------------------------------------------

    private static void DrawPurse(FrameContext c, float x, float y)
    {
        if (c.State.Hud.Gold <= 0 && !c.State.Shop.MayOpen) return;
        Span<char> text = stackalloc char[40];
        LineBuilder line = new(text);
        line.Add('$');
        line.Add(c.State.Hud.Gold);
        if (c.State.Shop.MayOpen) line.Add("  ^7[B] shop");
        HudDraw.Text(x, y, 13f, HudDraw.Gold, line.Text);
    }

    // Left of the bar: the wave in Horde, frags and place in deathmatch.
    private static void DrawScoreColumn(FrameContext c, float right, float y, float h)
    {
        Span<char> text = stackalloc char[32];
        LineBuilder line = new(text);
        if (c.Has(HudFlags.Horde))
        {
            int wave = c.State.Wave.Wave;
            line.Add("Wave ");
            line.Add(wave);
            // Every third wave is a boss wave.
            HudDraw.TextRight(right, y + h * 0.25f, h * 0.45f, wave > 0 && wave % 3 == 0 ? HudMath.LowColor : Tint.White, line.Text);
            return;
        }
        if (!c.Has(HudFlags.Deathmatch)) return;
        HudSnapshotMessage hud = c.State.Hud;
        HudDraw.BigNumber(right - h * 1.2f, y, h * 0.4f, h * 0.55f, hud.Frags, Tint.White);
        if (hud.Place <= 0) return;
        line.Add(hud.Place);
        line.Add(HudMath.PlaceSuffix(hud.Place));
        line.Add("  ");
        if (hud.LeadDifference > 0) line.Add('+');
        line.Add(hud.LeadDifference);
        HudDraw.TextRight(right, y + h * 0.62f, h * 0.3f, hud.Place switch { 1 => Tint.White, 2 => 0xFFFF40FF, _ => 0xFF5040FF }, line.Text);
    }

    private static void DrawMiniScores(FrameContext c, float x, float y, float h)
    {
        ScoreboardMessage scores = c.State.Scoreboard;
        const int rows = 4;
        float size = h / rows * 0.9f;
        Span<char> text = stackalloc char[64];
        for (int i = 0; i < Math.Min(scores.Count, rows); i++)
        {
            ScoreRow row = scores.Rows[i];
            LineBuilder line = new(text);
            line.Add(row.Frags, 3);
            line.Add("  ");
            line.Add(row.Name.Span);
            HudDraw.TextFitted(x, y + i * h / rows, size, 150f, row.IsSelf ? 0xFFFF80FF : HudDraw.Dim, line.Text);
        }
    }

    private static readonly string[] s_skills = ["Easy", "Normal", "Hard", "^1Nightmare"];

    private static void DrawScores(FrameContext c)
    {
        float w = Math.Min(c.Width * 0.6f, 560f), x = (c.Width - w) * 0.5f, y = c.Height * 0.16f;
        ScoreboardMessage scores = c.State.Scoreboard;
        HudSnapshotMessage hud = c.State.Hud;
        bool table = scores.Count > 0;
        float h = 88f + (table ? 26f + scores.Count * 17f : 0f);
        HudDraw.PanelBox(x, y, w, h);
        if (Art.Ranking != 0) Draw.Pic(Art.Ranking, c.Width * 0.5f - 72f, y - 30f, 144f, 24f);
        else HudDraw.TextCentered(c.Width * 0.5f, y - 28f, 20f, HudDraw.Gold, c.Has(HudFlags.Intermission) ? "COMPLETED" : "RANKINGS");

        Span<char> text = stackalloc char[160];
        LineBuilder line = new(text);
        if (c.State.HasHud)
        {
            line.Add("Monsters:"); line.Add(hud.MonstersKilled, 3); line.Add(" /"); line.Add(hud.MonstersTotal, 3);
            HudDraw.Text(x + 16f, y + 12f, 14f, Tint.White, line.Text);
            line = new(text);
            line.Add("Secrets:"); line.Add(hud.SecretsFound, 3); line.Add(" /"); line.Add(hud.SecretsTotal, 3);
            HudDraw.Text(x + 16f, y + 34f, 14f, Tint.White, line.Text);
            HudDraw.TextFitted(x + 16f, y + 60f, 14f, w - 32f, HudDraw.Dim, hud.MapTitle.Span);
            HudDraw.TextRight(x + w - 16f, y + 34f, 14f, Tint.White, s_skills[Math.Clamp(hud.Skill, 0, 3)]);
        }
        line = new(text);
        line.Add("Time ");
        line.AddClock(float.IsFinite(c.Match.Time) ? c.Match.Time : 0f);
        HudDraw.TextRight(x + w - 16f, y + 12f, 14f, Tint.White, line.Text);
        if (!table) return;

        y += 88f;
        HudDraw.TextRight(x + 60f, y, 11f, HudDraw.Dim, "PING");
        HudDraw.TextRight(x + 100f, y, 11f, HudDraw.Dim, "PL");
        HudDraw.TextRight(x + 150f, y, 11f, HudDraw.Dim, "FRAGS");
        HudDraw.TextRight(x + 205f, y, 11f, HudDraw.Dim, "DEATHS");
        HudDraw.Text(x + 225f, y, 11f, HudDraw.Dim, "NAME");
        y += 16f;
        for (int i = 0; i < scores.Count; i++, y += 17f)
        {
            ScoreRow row = scores.Rows[i];
            if (row.IsSelf) Draw.Rect(x + 6f, y - 1f, w - 12f, 17f, 0xFFFFFF22);
            Number(x + 60f, y, row.Ping);
            Number(x + 100f, y, row.PacketLoss);
            Number(x + 150f, y, row.Frags);
            Number(x + 205f, y, row.Deaths);
            HudDraw.TextFitted(x + 225f, y, 13f, w - 240f, Tint.White, row.Name.Span);
        }
    }

    private static void Number(float right, float y, int value)
    {
        Span<char> text = stackalloc char[12];
        LineBuilder line = new(text);
        line.Add(value);
        HudDraw.TextRight(right, y, 13f, Tint.White, line.Text);
    }

    // ---- the rest ----------------------------------------------------------------------------------------

    private void DrawFeed(FrameContext c)
    {
        float y = c.Height * 0.80f;
        for (int i = 0; i < _feedCount; i++, y -= 15f)
        {
            float alpha = 1f - Math.Clamp((_feedAge[i] - FeedStay) / FeedFade, 0f, 1f);
            HudDraw.Text(c.Width * 0.73f, y, 13f, Tint.Fade(0xFFF0C0FF, alpha), _feed[i].Span);
        }
    }

    private static void DrawTowerDefence(FrameContext c)
    {
        HudSnapshotMessage hud = c.State.Hud;
        float x = 16f, y = c.Height * 0.62f;
        Span<char> text = stackalloc char[32];
        LineBuilder line = new(text);
        line.Add("Fuel ");
        line.Add(hud.Fuel);
        HudDraw.Text(x, y, 12f, Tint.White, line.Text);
        HudDraw.Bar(x, y + 15f, 130f, 9f, HudMath.Fraction(hud.Fuel, hud.FuelMax), 0x40C0FFFF);
        line = new(text);
        line.Add("DU: ");
        line.Add(hud.DefenceUnits);
        line.Add('/');
        line.Add(hud.DefenceUnitsMax);
        HudDraw.Text(x, y + 28f, 12f, hud.DefenceUnits >= hud.DefenceUnitsMax ? HudMath.LowColor : Tint.White, line.Text);
    }
}
