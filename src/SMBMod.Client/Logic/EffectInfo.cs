using SMBMod.Shared;

namespace SMBMod.Client.Logic;

/// <summary>How a status effect is shown. <see cref="Icon"/> is a file in <c>gfx/quake/</c>, empty = none.</summary>
public readonly record struct EffectInfo(string Name, string Icon, uint Rgba, float ScreenTint)
{
    private const uint Powerup = 0x8080FFFF;

    private static readonly EffectInfo[] s_all = Build();

    public static EffectInfo Of(StatusEffect effect) => s_all[(int)effect < s_all.Length ? (int)effect : 0];

    private static EffectInfo[] Build()
    {
        EffectInfo[] all = new EffectInfo[(int)StatusEffect.Count];
        all[0] = new("", "", 0, 0f);
        Set(StatusEffect.Quad, "Quad", "sb_quad", 0x4060FFFF, 0.12f);
        Set(StatusEffect.Pentagram, "Pentagram", "sb_invuln", 0xFFE040FF, 0.12f);
        Set(StatusEffect.Ring, "Ring", "sb_invis", 0xA0A0A0FF, 0.10f);
        Set(StatusEffect.Biosuit, "Biosuit", "sb_suit", 0x40FF60FF, 0.08f);
        Set(StatusEffect.Wetsuit, "Wetsuit", "sb_wsuit", 0x40A0C0FF, 0f);
        Set(StatusEffect.Empathy, "Empathy", "sb_eshld", 0xC04040FF, 0f);
        Set(StatusEffect.PowerShield, "Shield", "r_shield1", Powerup, 0f);
        Set(StatusEffect.Antigrav, "Antigrav", "r_agrav1", Powerup, 0f);
        Set(StatusEffect.Sharpshooter, "Sharpshooter", "sb_sharp", Powerup, 0f);
        Set(StatusEffect.Vampirism, "Vampirism", "sb_vamp", 0xF23300FF, 0f);
        Set(StatusEffect.Berserk, "Berserk", "sb_berserk", 0xFF8000FF, 0.08f);
        Set(StatusEffect.Burning, "Burning", "", 0xFF9E00FF, 0.12f);
        Set(StatusEffect.Poisoned, "Poisoned", "", 0x52FF4FFF, 0.08f);
        Set(StatusEffect.Corrosion, "Corrosion", "", 0x8FFF0AFF, 0.10f);
        Set(StatusEffect.Slowness, "Slowness", "", 0xABD6FFFF, 0f);
        Set(StatusEffect.Weakness, "Weakness", "", 0xFFB3B3FF, 0f);
        Set(StatusEffect.Withering, "Withering", "", 0x606060FF, 0.12f);
        Set(StatusEffect.Levitation, "Levitation", "", 0xE0C0FFFF, 0f);
        Set(StatusEffect.Confused, "Confused", "", 0xFF80E0FF, 0f);
        Set(StatusEffect.Inked, "Inked", "", 0x303040FF, 0.45f);
        Set(StatusEffect.Golden, "Golden", "", 0xFFD040FF, 0f);
        Set(StatusEffect.Darkness, "Darkness", "", 0x101018FF, 0.55f);
        Set(StatusEffect.FieldGenerator, "Field Generator", "", 0x00CCFFFF, 0f);
        Set(StatusEffect.JumpBoots, "Jump Boots", "", 0xC0E060FF, 0f);
        Set(StatusEffect.DoubleJumpBoots, "Double Jump", "", 0xE0F080FF, 0f);
        Set(StatusEffect.JesterBuff, "Jester's Gift", "", 0x80FF80FF, 0f);
        Set(StatusEffect.JesterCurse, "Jester's Curse", "", 0xFF6080FF, 0f);
        Set(StatusEffect.NoRepairs, "No Repairs", "", 0xFF8060FF, 0f);
        Set(StatusEffect.NoPickups, "No Pickups", "", 0xFF8060FF, 0f);
        Set(StatusEffect.TacoPower, "Taco Power", "", 0xFFC060FF, 0f);
        Set(StatusEffect.JesterSpeed, "Jester Speed", "", 0x80FF80FF, 0f);
        Set(StatusEffect.JesterJumpBoost, "Jester Jump Boost", "", 0xE0F080FF, 0f);
        return all;

        void Set(StatusEffect effect, string name, string icon, uint rgba, float tint) => all[(int)effect] = new(name, icon, rgba, tint);
    }
}
