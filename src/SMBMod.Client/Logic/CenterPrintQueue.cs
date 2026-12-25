using SMBMod.Shared;

namespace SMBMod.Client.Logic;

public sealed class CenterPrintLine
{
    public int Id, Count;
    public CenterPrintStyle Style;
    /// <summary>Seconds one showing lasts; negative = no end.</summary>
    public float Duration;
    /// <summary>Seconds since it appeared, and seconds until it starts to go.</summary>
    public float Age, Remaining;
    /// <summary>Below 0 while it stays; otherwise how long it has been fading.</summary>
    public float FadingFor;
    public readonly FixedText Title = new(96), Text = new(768);
}

/// <summary>
/// The messages in the middle of the screen, newest first. One with an id replaces the earlier one with that
/// id; an empty text with an id takes it off. The oldest goes when an eleventh arrives.
/// </summary>
public sealed class CenterPrintQueue
{
    public const int Capacity = 10;
    public const float DefaultDuration = 3f, FadeIn = 0.15f, FadeOut = 0.15f, CharactersPerSecond = 40f;

    private readonly CenterPrintLine[] _lines = new CenterPrintLine[Capacity];

    public CenterPrintQueue()
    {
        for (int i = 0; i < Capacity; i++) _lines[i] = new CenterPrintLine();
    }

    public int Count { get; private set; }
    public CenterPrintLine this[int index] => _lines[index];

    public void Add(CenterPrintMessage message)
    {
        ReadOnlySpan<char> text = message.Text.Span.Trim('\n');
        int existing = -1;
        for (int i = 0; i < Count && message.Id != 0; i++)
            if (_lines[i].Id == message.Id) { existing = i; break; }

        if (text.IsEmpty && message.Title.IsEmpty)
        {
            if (existing >= 0 && _lines[existing].FadingFor < 0f) _lines[existing].FadingFor = 0f;
            return;
        }

        int slot = existing >= 0 ? existing : Math.Min(Count, Capacity - 1);
        CenterPrintLine line = _lines[slot];
        // A message that only counts down or changes its wording does not fade in again.
        bool fresh = existing < 0 || line.FadingFor >= 0f;
        if (existing < 0)
        {
            for (int i = slot; i > 0; i--) _lines[i] = _lines[i - 1];
            _lines[0] = line;
            if (Count < Capacity) Count++;
        }
        line.Id = message.Id;
        line.Style = message.Style;
        line.Duration = message.Duration == 0f ? DefaultDuration : message.Duration;
        line.Remaining = line.Duration;
        line.Count = message.Count;
        line.FadingFor = -1f;
        if (fresh) line.Age = 0f;
        line.Title.Set(message.Title.Span);
        line.Text.Set(text);
    }

    public void Advance(float dt)
    {
        int kept = 0;
        for (int i = 0; i < Count; i++)
        {
            CenterPrintLine line = _lines[i];
            line.Age += dt;
            if (line.FadingFor >= 0f) line.FadingFor += dt;
            else if (line.Duration > 0f && (line.Remaining -= dt) <= 0f)
            {
                if (line.Count > 1) { line.Count--; line.Remaining = Math.Max(0f, line.Remaining + line.Duration); }
                else line.FadingFor = 0f;
            }
            if (line.FadingFor >= FadeOut) continue;
            (_lines[kept], _lines[i]) = (_lines[i], _lines[kept]);
            kept++;
        }
        Count = kept;
    }

    public void Clear() => Count = 0;

    /// <summary>Opacity of the message at <paramref name="index"/>: its own fade, and older ones further back.</summary>
    public float Alpha(int index)
    {
        CenterPrintLine line = _lines[index];
        float alpha = Math.Clamp(line.Age / FadeIn, 0f, 1f);
        if (line.FadingFor >= 0f) alpha *= 1f - Math.Clamp(line.FadingFor / FadeOut, 0f, 1f);
        return alpha * Math.Clamp(1f - index / 3f, 0.5f, 1f) * Math.Clamp(1f - index / 10f, 0.5f, 1f);
    }

    /// <summary>How many characters of the message are typed out so far.</summary>
    public static int VisibleCharacters(CenterPrintLine line, int total)
    {
        if ((line.Style & CenterPrintStyle.Typewriter) == 0) return total;
        // A long text types faster, so that it stands complete for at least half of its time.
        float speed = line.Duration > 0f ? Math.Max(CharactersPerSecond, total / (line.Duration * 0.5f)) : CharactersPerSecond;
        return Math.Min(total, (int)(line.Age * speed));
    }

    /// <summary>Replaces <c>^COUNT</c> by the number the message counts down.</summary>
    public static ReadOnlySpan<char> Expand(CenterPrintLine line, ReadOnlySpan<char> text, Span<char> buffer)
    {
        const string marker = "^COUNT";
        int at = text.IndexOf(marker);
        if (at < 0) return text;
        LineBuilder result = new(buffer);
        while (at >= 0)
        {
            result.Add(text[..at]);
            result.Add(line.Count);
            text = text[(at + marker.Length)..];
            at = text.IndexOf(marker);
        }
        result.Add(text);
        return buffer[..result.Length];
    }
}
