using SMBMod.Client.Logic;
using SMBMod.Shared;
using Vortex.Modding;

namespace SMBMod.Client.Ui;

/// <summary>
/// The vote banner. A mod can never read the function keys, so F1 and F2 stay the game's own vote binds; here
/// the keys are ] (yes) and [ (no), or a click while the shop has the mouse.
/// </summary>
internal sealed class QuakeVotingUi
{
    private float _alpha;
    private int _asked;
    private float _askedFor;
    private ModMouseButtons _mouseBefore;

    private static (float X, float Y, float W, float H) Box(FrameContext c) => (c.Width * 0.72f, c.Height * 0.66f, c.Width * 0.26f, 92f);

    public void Update(FrameContext c)
    {
        VoteStateMessage vote = c.State.Vote;
        ref readonly ModInputState input = ref c.Input;
        ModMouseButtons clicked = input.MouseButtons & ~_mouseBefore;
        _mouseBefore = input.MouseButtons;
        _alpha = ViewEffectMath.Approach(_alpha, vote.Active ? 1f : 0f, 2f, c.Dt);
        // Show the player's choice at once; the server's own word replaces it, or it lapses when none comes.
        if (!vote.Active || vote.MyVote == _asked || (_askedFor += c.Dt) > 2f) _asked = 0;
        if (!vote.Active || c.GameBoyRaised) return;

        int choice = input.WasPressed(ModInputButtons.NextCart) ? 1 : input.WasPressed(ModInputButtons.PrevCart) ? -1 : 0;
        if (choice == 0 && c.MenuOpen && (clicked & ModMouseButtons.Left) != 0)
        {
            (float x, float y, float w, float h) = Box(c);
            if (input.MouseX >= x && input.MouseX <= x + w && input.MouseY >= y + 36f && input.MouseY <= y + h)
                choice = input.MouseX < x + w * 0.5f ? 1 : -1;
        }
        if (choice == 0 || choice == vote.MyVote || choice == _asked) return;
        if (ServerLink.VoteCast(choice)) (_asked, _askedFor) = (choice, 0f);
    }

    public void Render(FrameContext c)
    {
        if (_alpha <= 0f) return;
        VoteStateMessage vote = c.State.Vote;
        int mine = _asked != 0 ? _asked : vote.MyVote;
        (float x, float y, float w, float h) = Box(c);
        // A vote already cast needs less attention.
        float alpha = _alpha * (mine != 0 ? 0.7f : 1f), half = w * 0.5f;
        HudDraw.PanelBox(x, y, w, h, alpha);
        HudDraw.TextFitted(x + 8f, y + 5f, 11f, w - 50f, Tint.Fade(HudDraw.Dim, alpha), "A vote has been called for:");
        HudDraw.TextFitted(x + 8f, y + 19f, 14f, w - 16f, Tint.Rgba(1f, 1f, 1f, alpha), vote.Prompt.Span);
        Span<char> text = stackalloc char[32];
        LineBuilder line = new(text);
        if (vote.Duration > 0f || vote.TimeLeft > 0f)
        {
            line.Add((int)MathF.Ceiling(Math.Min(vote.TimeLeft, 9999f)));
            line.Add('s');
            HudDraw.TextRight(x + w - 8f, y + 5f, 11f, Tint.Fade(vote.TimeLeft < 5f ? HudMath.LowColor : Tint.White, alpha), line.Text);
            Draw.Rect(x, y + h - 3f, w * HudMath.Fraction(vote.TimeLeft, vote.Duration), 3f, Tint.Fade(HudDraw.Gold, alpha));
        }
        if (mine != 0) Draw.Rect(mine > 0 ? x + 4f : x + half + 2f, y + 38f, half - 6f, 22f, Tint.Fade(mine > 0 ? 0x30C03060 : 0xC0302060, alpha));
        line = new(text);
        line.Add("] ^2Yes ^7(");
        line.Add(vote.Yes);
        line.Add(')');
        HudDraw.Text(x + 10f, y + 42f, 13f, Tint.Rgba(1f, 1f, 1f, alpha), line.Text);
        line = new(text);
        line.Add("[ ^1No ^7(");
        line.Add(vote.No);
        line.Add(')');
        HudDraw.TextRight(x + w - 10f, y + 42f, 13f, Tint.Rgba(1f, 1f, 1f, alpha), line.Text);

        // Yes grows from the left and no from the right; the first to reach the middle has the votes it needs.
        float bar = w - 16f;
        Draw.Rect(x + 8f, y + 66f, bar, 12f, Tint.Fade(0x000000B0, alpha));
        Draw.Rect(x + 8f, y + 66f, bar * 0.5f * HudMath.Fraction(vote.Yes, vote.Needed), 12f, Tint.Fade(0x30C030FF, alpha));
        float no = bar * 0.5f * HudMath.Fraction(vote.No, vote.Needed);
        Draw.Rect(x + 8f + bar - no, y + 66f, no, 12f, Tint.Fade(0xD03020FF, alpha));
        Draw.Rect(x + 8f + bar * 0.5f - 0.5f, y + 64f, 1f, 16f, Tint.Rgba(1f, 1f, 1f, alpha));
    }
}
