namespace SMBMod.Pico8;

/// <summary>
/// The sound chip: four channels that play sound effects and music straight out of RAM, and a sample queue for
/// serial(). Time advances only when samples are rendered, 183 samples per tracker tick.
/// </summary>
public sealed class P8Audio(P8Memory memory)
{
    public const int SampleRate = 22050;
    public const int Channels = 4;
    public const int SampleQueueSize = 8192;

    private const int SamplesPerTick = 183;
    private const int BlockSize = SamplesPerTick / 3;
    // Music time counts sixths of a tick, so that a block at half speed is still a whole number.
    private const int TickUnits = 6, BlockUnits = TickUnits / 3;
    private const double BaseFrequency = 261.6255653005986;
    private const int BasePitch = 24;
    private const int MaxDelay = 732;
    private const double Endless = 1e9;

    /// <summary>A position in a sound effect. Channels have two: the notes and the instrument they play.</summary>
    private struct Cursor
    {
        public double Note;
        /// <summary>The row before the current one, which slides start from.</summary>
        public int Previous;
    }

    private struct Voice
    {
        public double Ratio, Volume;
        public int Wave;
    }

    private sealed class Channel
    {
        public int Sfx = -1, Instrument = -1, Resume = -1;
        public bool IsMusic, Released;
        public double Elapsed, Length;
        public Cursor Notes, Inner;

        // sound generation
        public int Wave;
        public bool Buzz, Noiz;
        public int Detune, Dampen, Reverb, Distort;
        public double Step, SecondStep;
        public float Gain, TargetGain, SecondGain;
        public double Phase, SecondPhase, PhaserPhase, SecondPhaserPhase;
        public double NoiseClock;
        public float Noise, Filtered;
        public readonly float[] Delay = new float[MaxDelay];
        public int DelayAt, TailLeft;
    }

    private readonly byte[] _ram = memory.Ram;
    private readonly Channel[] _channels = [new(), new(), new(), new()];
    private readonly float[] _mix = new float[BlockSize];
    private readonly float[] _voice = new float[BlockSize];
    private int _mixAt = BlockSize;
    private uint _noiseState = 0x5a3c19;

    private int _pattern = -1, _patternCount = -1, _musicMask;
    private int _musicUnits = -TickUnits, _musicLength;
    private double _fade = 1, _fadeRate;
    private bool _fadeStops;

    private readonly byte[] _queue = new byte[SampleQueueSize];
    private int _queueHead, _queued, _queueClock;

    /// <summary>Output volume, 0 to 1.</summary>
    public float Volume { get; set; } = 1;

    /// <summary>Silences the output. Time still passes.</summary>
    public bool Muted { get; set; }

    /// <summary>True when the last rendered block contained anything but silence.</summary>
    public bool IsAudible { get; private set; }

    /// <summary>Samples waiting in the serial() queue.</summary>
    public int QueuedSamples => _queued;

    // ---- cartridge data

    private int Speed(int sfx) => Math.Max(1, (int)_ram[P8Memory.Sfx + sfx * 68 + 65]);
    private int LoopStart(int sfx) => _ram[P8Memory.Sfx + sfx * 68 + 66];
    private int LoopEnd(int sfx) => _ram[P8Memory.Sfx + sfx * 68 + 67];
    private int FilterBits(int sfx) => _ram[P8Memory.Sfx + sfx * 68 + 64];
    private bool HasLoop(int sfx) => LoopEnd(sfx) > LoopStart(sfx) && LoopEnd(sfx) <= 32;
    private bool IsWavetable(int sfx) => sfx < 8 && LoopStart(sfx) >= 128;

    private int NoteAt(int sfx, int row)
    {
        if ((uint)row >= 32) return 0;
        int at = P8Memory.Sfx + sfx * 68 + row * 2;
        return _ram[at] | _ram[at + 1] << 8;
    }

    private static int PitchOf(int note) => note & 63;
    private static int WaveOf(int note) => note >> 6 & 7 | note >> 12 & 8;
    private static int VolumeOf(int note) => note >> 9 & 7;
    private static int EffectOf(int note) => note >> 12 & 7;

    /// <summary>Rows a sound effect lasts. A loop start without a loop end sets the length.</summary>
    private int RowLimit(int sfx) => LoopEnd(sfx) == 0 && LoopStart(sfx) > 0 ? Math.Min(32, LoopStart(sfx)) : 32;

    /// <summary>The row where a sound effect ends by itself: after its last audible note.</summary>
    private int EndRow(int sfx)
    {
        if (HasLoop(sfx)) return 32;
        int end = RowLimit(sfx);
        while (end > 0 && VolumeOf(NoteAt(sfx, end - 1)) == 0) end--;
        return end;
    }

    private double WrapNote(int sfx, double note)
    {
        int start = LoopStart(sfx), span = LoopEnd(sfx) - start;
        return note - Math.Floor((note - start) / span) * span;
    }

    // ---- control

    /// <summary>Stops everything, for a new cartridge.</summary>
    public void PowerOn()
    {
        foreach (Channel c in _channels)
        {
            StopChannel(c);
            c.Resume = -1;
            c.Gain = c.TargetGain = 0;
            c.TailLeft = 0;
            Array.Clear(c.Delay);
        }
        StopMusic();
        _queued = _queueHead = _queueClock = 0;
        _mixAt = BlockSize;
        IsAudible = false;
    }

    private static void StopChannel(Channel c)
    {
        c.Sfx = -1;
        c.Notes.Note = 0;
        c.Instrument = -1;
        c.IsMusic = false;
    }

    private void StopMusic()
    {
        foreach (Channel c in _channels)
        {
            if (c.IsMusic) StopChannel(c);
            c.Resume = -1;
        }
        _pattern = _patternCount = -1;
        _musicMask = 0;
        _musicUnits = -TickUnits;
        _musicLength = 0;
        _fade = 1;
        _fadeRate = 0;
        _fadeStops = false;
    }

    private void Launch(Channel c, int sfx, double note, double length, bool music)
    {
        c.Sfx = sfx;
        c.Notes.Note = note;
        c.Notes.Previous = BasePitch;
        c.Elapsed = 0;
        c.Length = length;
        c.Released = false;
        c.IsMusic = music;
        c.Instrument = -1;
        AdvanceInstrument(c, NoteAt(sfx, (int)note), 0, true);
    }

    private bool IsReserved(int channel) => _pattern >= 0 && (_musicMask >> channel & 1) != 0;

    private double RemainingTicks(Channel c)
    {
        if (c.Sfx < 0) return -1;
        if (!c.Released && HasLoop(c.Sfx) && c.Length <= 0) return Endless;
        double rows = Math.Max(0, EndRow(c.Sfx) - c.Notes.Note);
        if (c.Length > 0) rows = Math.Min(rows, Math.Max(0, c.Length - c.Elapsed));
        return rows * Speed(c.Sfx);
    }

    private int PickChannel(bool keepMusic)
    {
        for (int i = 0; i < Channels; i++) if (!IsReserved(i) && _channels[i].Sfx < 0) return i;
        if (!keepMusic) for (int i = 0; i < Channels; i++) if (!IsReserved(i) && _channels[i].IsMusic) return i;
        int best = -1;
        double shortest = double.MaxValue;
        for (int i = Channels - 1; i >= 0; i--)
        {
            if (IsReserved(i) || keepMusic && _channels[i].IsMusic) continue;
            double left = RemainingTicks(_channels[i]);
            if (left < shortest) (shortest, best) = (left, i);
        }
        return best;
    }

    /// <summary>sfx(): -1 stops and -2 releases a channel's loop. Channel -1 picks one and -2 stops the effect everywhere.</summary>
    public void Sfx(int sfx, int channel = -1, int offset = 0, int length = 0)
    {
        if (channel is < -2 or > 3) return;
        if (sfx is -1 or -2)
        {
            for (int i = 0; i < Channels; i++)
            {
                if (channel >= 0 && channel != i) continue;
                if (sfx == -1) StopChannel(_channels[i]);
                else _channels[i].Released = true;
            }
            return;
        }
        if ((uint)sfx >= 64) return;
        if (channel == -2)
        {
            foreach (Channel c in _channels) if (c.Sfx == sfx) StopChannel(c);
            return;
        }
        if (offset >= 32) return;
        // An effect plays on one channel at a time.
        for (int i = 0; i < Channels; i++)
        {
            if (i == channel || _channels[i].Sfx != sfx) continue;
            if (channel < 0 && IsReserved(i)) return;
            StopChannel(_channels[i]);
        }
        if (channel < 0 && (channel = PickChannel(false)) < 0) return;
        Channel target = _channels[channel];
        if (target.IsMusic) target.Resume = target.Sfx;
        Launch(target, sfx, Math.Max(0, offset), Math.Max(0, length), false);
    }

    /// <summary>music(): starts at a pattern, or stops with -1. The mask reserves channels for music.</summary>
    public void Music(int pattern, int fadeMilliseconds = 0, int mask = 0)
    {
        if (pattern < 0)
        {
            if (fadeMilliseconds > 0 && _pattern >= 0)
            {
                _fadeRate = -1000.0 / fadeMilliseconds;
                _fadeStops = true;
            }
            else StopMusic();
            return;
        }
        if (pattern >= 64) return;
        _musicMask = mask & 15;
        _patternCount = 0;
        _fadeStops = false;
        _fade = fadeMilliseconds > 0 ? 0 : 1;
        _fadeRate = fadeMilliseconds > 0 ? 1000.0 / fadeMilliseconds : 0;
        StartPattern(pattern);
    }

    /// <summary>A sound effect slot for a score inside print() text.</summary>
    internal int InlineSlot()
    {
        for (int sfx = 63; sfx >= 60; sfx--)
        {
            bool active = false;
            foreach (Channel c in _channels) active |= c.Sfx == sfx;
            if (!active) return sfx;
        }
        return 63;
    }

    internal void PlayInline(int sfx)
    {
        int channel = PickChannel(true);
        if (channel >= 0) Sfx(sfx, channel);
    }

    /// <summary>serial(0x808): queues unsigned 8-bit samples at 5512.5 Hz and returns how many fitted.</summary>
    internal int QueueSamples(int address, int length)
    {
        length = Math.Min(length, SampleQueueSize - _queued);
        for (int i = 0; i < length; i++) _queue[(_queueHead + _queued + i) % SampleQueueSize] = (byte)memory.Peek(address + i);
        _queued += length;
        return length;
    }

    /// <summary>The values of stat(46) to stat(56).</summary>
    public int Status(int index)
    {
        if (index is >= 46 and <= 49) return _channels[index - 46].Sfx;
        if (index is >= 50 and <= 53)
        {
            Channel c = _channels[index - 50];
            return c.Sfx >= 0 ? (int)c.Notes.Note : -1;
        }
        return index switch
        {
            54 => _pattern,
            55 => _patternCount,
            56 => _musicUnits / TickUnits,
            _ => 0,
        };
    }

    public bool IsMusicPlaying => _pattern >= 0;

    // ---- sequencing

    private void StartPattern(int pattern)
    {
        if ((uint)pattern >= 64)
        {
            StopMusic();
            return;
        }
        // The first channel that does not loop sets the length.
        ReadOnlySpan<byte> tracks = _ram.AsSpan(P8Memory.Music + pattern * 4, 4);
        int ticks = 0;
        foreach (byte track in tracks)
        {
            int sfx = track & 127;
            if (sfx >= 64) continue;
            if (!HasLoop(sfx))
            {
                ticks = Speed(sfx) * RowLimit(sfx);
                break;
            }
            ticks = Math.Max(ticks, Speed(sfx) * 32);
        }
        if (ticks == 0)
        {
            StopMusic();
            return;
        }
        _pattern = pattern;
        _musicLength = ticks * TickUnits;
        _musicUnits = 0;
        for (int i = 0; i < Channels; i++)
        {
            Channel c = _channels[i];
            int sfx = tracks[i] & 127;
            c.Resume = -1;
            if (sfx >= 64)
            {
                if (c.IsMusic) StopChannel(c);
            }
            else if (c.Sfx < 0 || c.IsMusic) Launch(c, sfx, 0, 0, true);
            else c.Resume = sfx;
        }
    }

    private int NextPattern()
    {
        ReadOnlySpan<byte> music = _ram.AsSpan(P8Memory.Music, 256);
        int at = _pattern * 4;
        if (music[at + 2] >= 128) return -1;
        int next = _pattern + 1;
        if (music[at + 1] >= 128)
        {
            next = _pattern;
            while (next > 0 && music[next * 4] < 128) next--;
        }
        return next;
    }

    private bool IsHalfRate(int channel) => (_ram[P8Memory.AudioHalfRate] >> channel & 1) != 0;

    /// <summary>Moves the sequencer on by one block.</summary>
    private void Sequence()
    {
        if (_fadeRate != 0)
        {
            _fade = Math.Clamp(_fade + _fadeRate * BlockSize / SampleRate, 0, 1);
            if (_fadeStops && _fade <= 0) StopMusic();
            else if (!_fadeStops && _fade >= 1) _fadeRate = 0;
        }
        int units = IsHalfRate(0) ? BlockUnits / 2 : BlockUnits;
        for (int i = 0; i < Channels; i++) AdvanceChannel(_channels[i], (IsHalfRate(i) ? BlockUnits / 2 : BlockUnits) / (double)TickUnits);
        if (_pattern < 0) return;
        _musicUnits += units;
        // Pattern lengths are whole ticks, and a block never spans more than one boundary.
        if (_musicUnits < _musicLength) return;
        int left = _musicUnits - _musicLength;
        _patternCount++;
        StartPattern(NextPattern());
        if (_pattern >= 0) _musicUnits = left;
    }

    /// <summary>Removes rounding errors, so that rows begin exactly on their block.</summary>
    private static double Snap(double note)
    {
        double whole = Math.Round(note);
        return Math.Abs(note - whole) < 1e-7 ? whole : note;
    }

    private void AdvanceChannel(Channel c, double ticks)
    {
        int sfx = c.Sfx;
        if (sfx < 0) return;
        double speed = Speed(sfx), rows = ticks / speed, note = c.Notes.Note;
        bool loop = !c.Released && HasLoop(sfx);
        double end = c.IsMusic ? Endless : EndRow(sfx);
        double remaining = c.Length > 0 ? c.Length - c.Elapsed : Endless;
        double advance = Math.Min(rows, remaining);
        if (loop && note >= LoopEnd(sfx)) note = WrapNote(sfx, note);
        double stop = Math.Min(end, 32);
        while (advance > 0 && note < stop)
        {
            int row = (int)note;
            double step = Math.Min(advance, row + 1 - note);
            int packed = NoteAt(sfx, row);
            c.Notes.Note = note;
            AdvanceInstrument(c, packed, step * speed, note == row);
            advance -= step;
            if (advance < 1e-9) advance = 0;
            note = Snap(note + step);
            if (note < row + 1) continue;
            c.Notes.Previous = packed;
            if (loop && row + 1 == LoopEnd(sfx)) note = LoopStart(sfx);
        }
        c.Elapsed = Snap(c.Elapsed + rows);
        c.Notes.Note = Snap(note + advance);
        if (c.Notes.Note >= end || c.Length > 0 && c.Elapsed >= c.Length)
        {
            StopChannel(c);
            int resume = c.Resume;
            c.Resume = -1;
            if (resume < 0) return;
            // Music goes on where it would have been.
            double at = (_musicUnits / (double)TickUnits + ticks) / Speed(resume);
            if (HasLoop(resume) && at >= LoopEnd(resume)) at = WrapNote(resume, at);
            Launch(c, resume, Snap(at), 0, true);
        }
        else if (c.Notes.Note < 32 && c.Notes.Note == Math.Floor(c.Notes.Note))
            AdvanceInstrument(c, NoteAt(sfx, (int)c.Notes.Note), 0, true);
    }

    private void AdvanceInstrument(Channel c, int note, double ticks, bool newRow)
    {
        int instrument = WaveOf(note) - 8;
        if (instrument < 0 || IsWavetable(instrument))
        {
            c.Instrument = -1;
            return;
        }
        bool loop = HasLoop(instrument);
        bool finished = !loop && c.Inner.Note > EndRow(instrument) + 0.0001;
        bool other = c.Instrument != instrument;
        bool retrigger = other || PitchOf(c.Notes.Previous) != PitchOf(note) || finished || c.Notes.Note == 0;
        if (newRow && EffectOf(note) == 3) retrigger = !retrigger;
        if (other || newRow && retrigger)
        {
            c.Instrument = instrument;
            c.Inner.Note = 0;
            c.Inner.Previous = BasePitch;
        }
        double at = c.Inner.Note, next = Snap(at + ticks / Speed(instrument));
        if (loop && next >= LoopEnd(instrument))
        {
            next = WrapNote(instrument, next);
            int row = (int)next;
            c.Inner.Previous = NoteAt(instrument, row == LoopStart(instrument) ? LoopEnd(instrument) - 1 : row - 1);
        }
        else if ((int)next > (int)at) c.Inner.Previous = NoteAt(instrument, (int)next - 1);
        c.Inner.Note = next;
    }

    // ---- synthesis

    private static readonly double[] s_ratios = CreateRatios();

    private static double[] CreateRatios()
    {
        var ratios = new double[64];
        for (int i = 0; i < ratios.Length; i++) ratios[i] = Math.Pow(2, (i - BasePitch) / 12.0);
        return ratios;
    }

    /// <summary>Pitch, volume and waveform of a row at the cursor, with its effect applied.</summary>
    private Voice Evaluate(in Cursor cursor, int sfx, int note)
    {
        double offset = cursor.Note;
        int row = (int)offset;
        double part = offset - row, speed = Speed(sfx);
        var v = new Voice { Ratio = s_ratios[PitchOf(note)], Volume = VolumeOf(note) / 7.0, Wave = WaveOf(note) };
        switch (EffectOf(note))
        {
            case 1: // slide
                double fromRatio = s_ratios[PitchOf(cursor.Previous)], fromVolume = VolumeOf(cursor.Previous) / 7.0;
                v.Ratio = fromRatio + (v.Ratio - fromRatio) * part;
                if (fromVolume > 0) v.Volume = fromVolume + (v.Volume - fromVolume) * part;
                break;
            case 2: // vibrato, 7.5 times a second
                double phase = 7.5 * offset * speed * SamplesPerTick / SampleRate;
                v.Ratio *= 1 + 0.059463094 * (Math.Abs(phase - Math.Floor(phase) - 0.5) - 0.25);
                break;
            case 3 when v.Wave < 8: // drop
                v.Ratio *= 1 - part;
                break;
            case 4: v.Volume *= part; break;
            case 5: v.Volume *= 1 - part; break;
            case 6 or 7: // arpeggio over groups of four rows
                double ticks = EffectOf(note) == 6 ? 4 : 8;
                if (speed <= 8) ticks *= 0.5;
                v.Ratio = s_ratios[PitchOf(NoteAt(sfx, row & 28 | (int)(offset * speed / ticks) & 3))];
                break;
        }
        return v;
    }

    private void AddFilters(Channel c, int sfx)
    {
        int bits = FilterBits(sfx);
        c.Noiz |= (bits & 2) != 0;
        c.Buzz |= (bits & 4) != 0;
        c.Detune = Math.Max(c.Detune, bits / 8 % 3);
        c.Reverb = Math.Max(c.Reverb, bits / 24 % 3);
        c.Dampen = Math.Max(c.Dampen, bits / 72 % 3);
    }

    /// <summary>A hardware effect register: 2 for the low nibble's bit, 1 for the high one's.</summary>
    private int HardwareLevel(int register, int channel)
    {
        int bits = _ram[register] >> channel;
        return (bits & 1) != 0 ? 2 : (bits & 16) != 0 ? 1 : 0;
    }

    /// <summary>Sets up a channel's generator for the next block.</summary>
    private void Prepare(int index, Channel c)
    {
        c.TargetGain = 0;
        c.Reverb = 0;
        int sfx = c.Sfx;
        if (sfx < 0 || c.Notes.Note >= 32) return;
        int note = NoteAt(sfx, (int)c.Notes.Note);
        if (VolumeOf(note) == 0) return;
        c.Noiz = c.Buzz = false;
        c.Detune = c.Dampen = 0;
        AddFilters(c, sfx);
        Voice v = Evaluate(c.Notes, sfx, note);
        if (v.Wave >= 8 && !IsWavetable(v.Wave - 8))
        {
            int instrument = v.Wave - 8;
            int inner = NoteAt(instrument, (int)Math.Min(32, c.Inner.Note));
            if (c.Instrument != instrument || c.Inner.Note >= EndRow(instrument) || VolumeOf(inner) == 0) return;
            Voice w = Evaluate(c.Inner, instrument, inner);
            v.Ratio *= w.Ratio;
            v.Volume *= w.Volume;
            v.Wave = w.Wave;
            // Instruments do not nest any deeper; the reference means the plain waveform.
            if (v.Wave >= 8 && !IsWavetable(v.Wave - 8)) v.Wave -= 8;
            AddFilters(c, instrument);
        }
        if (v.Wave >= 8) AddFilters(c, v.Wave - 8);
        c.Reverb = Math.Max(c.Reverb, HardwareLevel(P8Memory.AudioReverb, index));
        c.Dampen = Math.Max(c.Dampen, HardwareLevel(P8Memory.AudioDampen, index));
        c.Distort = HardwareLevel(P8Memory.AudioDistort, index);
        int slow = _ram[P8Memory.AudioHalfRate] >> index;
        if ((slow & 1) != 0) v.Ratio *= 0.5;
        if ((slow & 16) != 0) v.Ratio *= 0.5;

        double tuning = BaseFrequency / SampleRate, second = 0;
        float mainGain = 1, secondGain = 0;
        if (v.Wave >= 8)
        {
            // Speed-1 tables play an octave lower.
            if (Speed(v.Wave - 8) == 1) tuning *= 0.5;
            if (c.Detune > 0) (mainGain, secondGain, second) = (2f / 3, 1f / 3, c.Detune == 1 ? 0.99485 : 1.9897);
        }
        else if (c.Detune > 0 && v.Wave != 6)
        {
            (mainGain, secondGain) = v.Wave == 7 ? (1f, 0.5f) : (5f / 6, 5f / 12);
            second = v.Wave switch
            {
                0 => c.Detune == 1 ? 0.75 : 1.5,
                7 => c.Detune == 1 ? 0.975 : 1.9815,
                _ => c.Detune == 1 ? 0.99485 : 1.9897,
            };
        }
        if (v.Wave == 6)
        {
            // Noise values per sample. Plain noise follows the pitch less steeply than the tuned kind.
            c.Step = c.Noiz ? 2 * v.Ratio * tuning
                : 0.5 * Math.Clamp(1.48 + 0.54 * Math.Log2(Math.Max(v.Ratio, 1e-6)), 0.2, 4);
        }
        else c.Step = v.Ratio * tuning;
        c.SecondStep = v.Ratio * tuning * second;
        c.SecondGain = secondGain / mainGain;
        c.Wave = v.Wave;
        c.TargetGain = (float)(v.Volume * mainGain * (c.IsMusic ? _fade : 1));
    }

    private const int TableSize = 2048;
    private static readonly float[][] s_waves = CreateWaves();

    private static float[][] CreateWaves()
    {
        static double Triangle(double t) => 1 - Math.Abs(4 * ((t + 0.25) % 1) - 2);
        static double TiltedSaw(double t, double peak)
        {
            t = (t + peak * 0.5) % 1;
            return t < peak ? 2 * t / peak - 1 : 1 - 2 * (t - peak) / (1 - peak);
        }
        static double Saw(double t) => 2 * ((t + 0.5) % 1) - 1;
        static double Organ(double t) => t < 0.5 ? 4.0 / 3 * (1 - Math.Abs(4 * t - 1)) - 1 : 1 - Math.Abs(8 * t - 6);
        static double Lines(double t, ReadOnlySpan<double> points)
        {
            int i = 0;
            while (t > points[i + 2]) i += 2;
            return points[i + 1] + (points[i + 3] - points[i + 1]) * (t - points[i]) / (points[i + 2] - points[i]);
        }
        var waves = new float[14][];
        for (int w = 0; w < waves.Length; w++)
        {
            waves[w] = new float[TableSize];
            for (int i = 0; i < TableSize; i++)
            {
                double t = (i + 0.5) / TableSize;
                waves[w][i] = (float)(w switch
                {
                    0 or 6 => 0.4 * Triangle(t),
                    1 => 0.4 * TiltedSaw(t, 0.875),
                    2 => 0.8 / 3 * Saw(t),
                    3 => t < 0.5 ? 0.2 : -0.2,
                    4 => t < 0.3125 ? 0.2 : -0.2,
                    5 => 0.8 / 3 * Organ(t),
                    // The same with the buzz filter
                    7 or 13 => 0.448 * (Lines(t, [0, 0, 0.21, 0.77, 0.56, -0.05, 0.74, -0.94, 1, 0]) - 0.035),
                    8 => 0.4 * TiltedSaw(t, 0.9375),
                    9 => 0.8 / 3 * 0.815 * Saw(t),
                    10 => t < 0.4 ? 0.2 : -0.2,
                    11 => t < 0.21875 ? 0.2 : -0.2,
                    _ => 0.8 / 3 * 0.68 * (Lines(t, [0, 0, 0.09, 0.38, 0.375, -0.85, 0.59, 0.56, 0.81, -0.85, 1, 0]) + 0.165),
                });
            }
        }
        return waves;
    }

    private float NextNoise()
    {
        uint s = _noiseState;
        s ^= s << 13;
        s ^= s >> 17;
        s ^= s << 5;
        _noiseState = s;
        return (int)s * (1f / 2147483648f);
    }

    private void Generate(Channel c, Span<float> to)
    {
        if (c.Wave == 6)
        {
            // Plain noise is smoothed white noise; "noiz" holds each value for half a period.
            float keep = c.Noiz ? 0 : c.Buzz ? 0.30f : 0.45f, scale = (c.Noiz ? 0.2165f : c.Buzz ? 0.38f : 0.4f) * (1 - keep);
            for (int i = 0; i < to.Length; i++)
            {
                for (c.NoiseClock += c.Step; c.NoiseClock >= 1; c.NoiseClock--) c.Noise = c.Noise * keep + NextNoise() * scale;
                to[i] = c.Noise;
            }
            return;
        }
        if (c.Wave >= 8)
        {
            ReadOnlySpan<byte> table = _ram.AsSpan(P8Memory.Sfx + (c.Wave - 8) * 68, 64);
            Wavetable(table, to, ref c.Phase, c.Step, 1, false);
            if (c.SecondGain > 0) Wavetable(table, to, ref c.SecondPhase, c.SecondStep, c.SecondGain, true);
            return;
        }
        int offset = c.Buzz ? 7 : 0;
        if (c.Wave == 7)
        {
            float[] wave = s_waves[6 + offset];
            Oscillate(wave, to, ref c.Phase, c.Step, 0.6f, false);
            Oscillate(wave, to, ref c.PhaserPhase, c.Step * 127 / 128, 0.4f, true);
            if (c.SecondGain <= 0) return;
            Oscillate(wave, to, ref c.SecondPhase, c.SecondStep, 0.6f * c.SecondGain, true);
            Oscillate(wave, to, ref c.SecondPhaserPhase, c.SecondStep * 127 / 128, 0.4f * c.SecondGain, true);
            return;
        }
        Oscillate(s_waves[c.Wave + offset], to, ref c.Phase, c.Step, 1, false);
        if (c.SecondGain > 0) Oscillate(s_waves[c.Wave + offset], to, ref c.SecondPhase, c.SecondStep, c.SecondGain, true);
    }

    private static void Oscillate(float[] wave, Span<float> to, ref double phase, double step, float gain, bool add)
    {
        // 32-bit phase: overflow wraps to the start of the wave.
        uint at = (uint)(long)(phase * 4294967296.0), by = (uint)(long)(step * 4294967296.0);
        for (int i = 0; i < to.Length; i++, at += by)
        {
            float s = wave[at >> 21] * gain;
            to[i] = add ? to[i] + s : s;
        }
        phase = at / 4294967296.0;
    }

    private static void Wavetable(ReadOnlySpan<byte> table, Span<float> to, ref double phase, double step, float gain, bool add)
    {
        const float Scale = 0.4f * 4 / 3 / 128;
        uint at = (uint)(long)(phase * 4294967296.0), by = (uint)(long)(step * 4294967296.0);
        for (int i = 0; i < to.Length; i++, at += by)
        {
            int index = (int)(at >> 26);
            float part = (at & 0x3ffffff) * (1f / 0x4000000);
            float a = (sbyte)table[index], b = (sbyte)table[index + 1 & 63];
            float s = (a + (b - a) * part) * Scale * gain;
            to[i] = add ? to[i] + s : s;
        }
        phase = at / 4294967296.0;
    }

    private bool RenderChannel(Channel c)
    {
        bool sounding = c.TargetGain > 0 || c.Gain > 0;
        if (!sounding && c.TailLeft <= 0) return false;
        Span<float> voice = _voice;
        if (sounding)
        {
            Generate(c, voice);
            // Volume moves over one block, which avoids clicks.
            float gain = c.Gain, change = (c.TargetGain - gain) / BlockSize;
            for (int i = 0; i < voice.Length; i++) voice[i] *= gain += change;
            c.Gain = c.TargetGain;
            if (c.Distort > 0)
            {
                // Coarse quantisation, twice as coarse on the strong setting.
                float steps = c.Distort == 2 ? 10 : 20;
                for (int i = 0; i < voice.Length; i++) voice[i] = MathF.Truncate(voice[i] * steps) / steps * 1.143f;
            }
            if (c.Dampen > 0)
            {
                float keep = c.Dampen == 1 ? 0.49756f : 0.74778f; // exp(-2 pi f / rate) at 2450 and 1020 Hz
                float value = c.Filtered;
                for (int i = 0; i < voice.Length; i++) voice[i] = value = keep * value + (1 - keep) * voice[i];
                c.Filtered = value;
            }
            else c.Filtered = voice[^1];
        }
        else voice.Clear();
        if (c.Reverb > 0) c.TailLeft = MaxDelay * 10;
        if (c.TailLeft > 0)
        {
            int length = c.Reverb == 1 ? MaxDelay / 2 : MaxDelay;
            for (int i = 0; i < voice.Length; i++)
            {
                int from = c.DelayAt - length;
                float tail = c.Delay[from < 0 ? from + MaxDelay : from] * 0.5f;
                c.Delay[c.DelayAt] = (c.Reverb > 0 ? voice[i] : 0) + tail;
                voice[i] += tail;
                if (++c.DelayAt == MaxDelay) c.DelayAt = 0;
            }
            c.TailLeft -= voice.Length;
            if (c.TailLeft <= 0) Array.Clear(c.Delay);
        }
        for (int i = 0; i < voice.Length; i++) _mix[i] += voice[i];
        return true;
    }

    private void MixQueue()
    {
        for (int i = 0; i < BlockSize && _queued > 0; i++)
        {
            _mix[i] += (_queue[_queueHead] - 128) * (0.5f / 128);
            if ((++_queueClock & 3) != 0) continue;
            _queueHead = (_queueHead + 1) % SampleQueueSize;
            _queued--;
        }
    }

    private void NextBlock(bool audible)
    {
        _mixAt = 0;
        Array.Clear(_mix);
        IsAudible = false;
        if (_ram[P8Memory.MusicPause] != 1)
        {
            if (audible)
            {
                for (int i = 0; i < Channels; i++)
                {
                    Prepare(i, _channels[i]);
                    IsAudible |= RenderChannel(_channels[i]);
                }
            }
            Sequence();
        }
        IsAudible |= _queued > 0;
        MixQueue();
    }

    /// <summary>Renders the next samples: mono, signed 16 bits, <see cref="SampleRate"/> per second.</summary>
    public void Render(Span<short> samples)
    {
        bool audible = !Muted && Volume > 0;
        float scale = audible ? Math.Min(1, Volume) * 0.6f * 32767 : 0;
        while (samples.Length > 0)
        {
            if (_mixAt == BlockSize) NextBlock(audible);
            int n = Math.Min(samples.Length, BlockSize - _mixAt);
            ReadOnlySpan<float> from = _mix.AsSpan(_mixAt, n);
            for (int i = 0; i < n; i++) samples[i] = (short)Math.Clamp(from[i] * scale, -32767, 32767);
            samples = samples[n..];
            _mixAt += n;
        }
    }

    /// <summary>Lets time pass without producing sound.</summary>
    public void Skip(int samples)
    {
        while (samples > 0)
        {
            if (_mixAt == BlockSize) NextBlock(false);
            int n = Math.Min(samples, BlockSize - _mixAt);
            samples -= n;
            _mixAt += n;
        }
    }
}
