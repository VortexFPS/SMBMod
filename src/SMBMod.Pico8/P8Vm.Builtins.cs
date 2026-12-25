using System.Runtime.CompilerServices;

namespace SMBMod.Pico8;

public sealed partial class P8Vm
{
    private static readonly P8Value s_next = P8Value.Builtin(new P8Builtin(P8Function.Next, "next"));
    private static readonly P8Value s_inext = P8Value.Builtin(new P8Builtin(P8Function.INext, "inext"));
    private static readonly P8Value s_nothing = P8Value.Builtin(new P8Builtin(P8Function.Nothing, "nothing"));
    private static readonly P8String[] s_typeNames =
        [
            P8String.From("nil"), P8String.From("boolean"), P8String.From("boolean"), P8String.From("number"), P8String.From("string"),
            P8String.From("table"), P8String.From("function"), P8String.From("function"), P8String.From("function"), P8String.From("thread"),
        ];
    private static readonly P8String s_nilText = P8String.From("[nil]"), s_true = P8String.From("true"), s_false = P8String.From("false"),
        s_tableText = P8String.From("[table]"), s_functionText = P8String.From("[function]"), s_threadText = P8String.From("[thread]"),
        s_running = P8String.From("running"), s_suspended = P8String.From("suspended"), s_dead = P8String.From("dead"), s_clip = P8String.From("@clip");

    // the call in progress
    private int _slot;
    private int _count;

    private void InstallGlobals()
    {
        foreach ((string name, P8Function id) in P8Library.Functions)
        {
            P8Value f = id == P8Function.Next ? s_next : id == P8Function.INext ? s_inext : P8Value.Builtin(new P8Builtin(id, name));
            Globals.Set(P8String.From(name), f);
        }
        Globals.Set(P8String.From("_G"), P8Value.Table(Globals));
        // The button glyphs, and the shade glyphs as fill patterns.
        ReadOnlySpan<double> glyphs =
        [
            0.5, 23130.5, 20767.5, 3, 32125.5, -18402.5, -1632.5, 20927.5, -19008.5, -26208.5, -20192.5, 0, -24351.5, -25792.5,
            4, -20032.5, -2560.5, 1, -20128.5, 6943.5, 2, -2624.5, 31455.5, 5, 3855.5, 21845.5,
        ];
        for (int i = 0; i < glyphs.Length; i++) Globals.Set(P8String.FromChar(128 + i), P8Value.Number(P8Fix.FromDouble(glyphs[i])));
    }

    // ---- arguments and results

    private P8Value Arg(int i) => i < _count ? _co.Stack[_slot + 1 + i] : default;

    /// <summary>A number argument. Strings are read as numbers, true is 1 and everything else 0.</summary>
    private int Raw(int i, int missing = 0)
    {
        if (i >= _count) return missing;
        ref P8Value v = ref _co.Stack[_slot + 1 + i];
        return v.Type switch
        {
            P8Type.Number => v.Raw,
            P8Type.Nil => missing,
            P8Type.True => P8Fix.One,
            P8Type.String => P8Fix.TryParse(v.AsString.Span, out int raw) ? raw : 0,
            _ => 0,
        };
    }

    /// <summary>A number argument rounded down.</summary>
    private int Int(int i, int missing = 0) => Raw(i, missing << 16) >> 16;

    private bool Has(int i) => i < _count && _co.Stack[_slot + 1 + i].Type != P8Type.Nil;

    private int Return(in P8Value v)
    {
        _co.Stack[_slot] = v;
        return 1;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int ReturnRaw(int raw)
    {
        _co.Stack[_slot].SetNumber(raw);
        return 1;
    }

    private int ReturnInt(int value) => ReturnRaw(value << 16);
    private int ReturnBool(bool value) => Return(P8Value.Bool(value));
    private int ReturnText(P8String s) => Return(P8Value.String(s));
    private int ReturnNil() => Return(default);

    private int ReturnInts(ReadOnlySpan<int> values)
    {
        EnsureStack(_co, _slot + values.Length + StackMargin);
        for (int i = 0; i < values.Length; i++) _co.Stack[_slot + i] = P8Value.Int(values[i]);
        return values.Length;
    }

    /// <summary>The text print() and tostr() show for a value, ignoring metamethods.</summary>
    internal static P8String TextOf(in P8Value v) => v.Type switch
    {
        P8Type.Nil => s_nilText,
        P8Type.False => s_false,
        P8Type.True => s_true,
        P8Type.Number => P8String.FromNumber(v.Raw),
        P8Type.String => v.AsString,
        P8Type.Table => s_tableText,
        P8Type.Thread => s_threadText,
        _ => s_functionText,
    };

    // ---- dispatch

    /// <summary>
    /// Runs a built-in function with <paramref name="count"/> arguments above <paramref name="slot"/>. Its results
    /// replace the function and arguments. -1 means it changed frames or suspended instead of returning.
    /// </summary>
    private int CallBuiltin(P8Function id, int slot, int count)
    {
        _slot = slot;
        _count = count;
        P8Memory memory = _console.Memory;
        switch (id)
        {
            // ---- numbers
            case P8Function.Flr: return ReturnRaw(P8Fix.Flr(Raw(0)));
            case P8Function.Ceil: return ReturnRaw(P8Fix.Ceil(Raw(0)));
            case P8Function.Abs: return ReturnRaw(P8Fix.Abs(Raw(0)));
            case P8Function.Sgn: return ReturnRaw(P8Fix.Sgn(Raw(0)));
            case P8Function.Sqrt: return ReturnRaw(P8Fix.Sqrt(Raw(0)));
            case P8Function.Sin: return ReturnRaw(P8Fix.Sin(Raw(0)));
            case P8Function.Cos: return ReturnRaw(P8Fix.Cos(Raw(0)));
            case P8Function.Atan2: return ReturnRaw(P8Fix.Atan2(Raw(0), Raw(1)));
            case P8Function.Min: return ReturnRaw(P8Fix.Min(Raw(0), Raw(1)));
            case P8Function.Max: return ReturnRaw(P8Fix.Max(Raw(0), Raw(1)));
            case P8Function.Mid: return ReturnRaw(P8Fix.Mid(Raw(0), Raw(1), Raw(2)));
            case P8Function.Band: return ReturnRaw(Raw(0) & Raw(1));
            case P8Function.Bor: return ReturnRaw(Raw(0) | Raw(1));
            case P8Function.Bxor: return ReturnRaw(Raw(0) ^ Raw(1));
            case P8Function.Bnot: return ReturnRaw(~Raw(0));
            case P8Function.Shl: return ReturnRaw(P8Fix.Shl(Raw(0), Raw(1)));
            case P8Function.Shr: return ReturnRaw(P8Fix.Shr(Raw(0), Raw(1)));
            case P8Function.Lshr: return ReturnRaw(P8Fix.Lshr(Raw(0), Raw(1)));
            case P8Function.Rotl: return ReturnRaw(P8Fix.Rotl(Raw(0), Raw(1)));
            case P8Function.Rotr: return ReturnRaw(P8Fix.Rotr(Raw(0), Raw(1)));
            case P8Function.Rnd:
            {
                P8Value v = Arg(0);
                if (v.Type == P8Type.Table)
                {
                    int length = v.AsTable.Length;
                    return length == 0 ? ReturnNil() : Return(v.AsTable.Get(1 + (int)((_console.NextRandom() >> 8) % (uint)length)));
                }
                return ReturnRaw(_console.RandomBelow(count == 0 ? P8Fix.One : v.Type == P8Type.True ? 0 : Raw(0)));
            }
            case P8Function.Srand: _console.SeedRandom(Raw(0)); return 0;
            case P8Function.Time: return ReturnRaw(_console.Time);

            // ---- strings
            case P8Function.Tostr or P8Function.Tostring: return ToStr(slot, count, id == P8Function.Tostr);
            case P8Function.Tonum: return ToNum();
            case P8Function.Chr:
            {
                byte[] text = TextBuffer(count);
                for (int i = 0; i < count; i++) text[i] = (byte)Int(i);
                _cost += count >> 1;
                return ReturnText(NewString(text.AsSpan(0, count)));
            }
            case P8Function.Ord: return Ord(slot, count);
            case P8Function.Sub: return Sub();
            case P8Function.Split: return Split(count);
            case P8Function.Type: return ReturnText(s_typeNames[(int)Arg(0).Type]);
            case P8Function.Printh:
            {
                if (ResolveText(slot, count)) return -1;
                P8String text = TextOf(Arg(0));
                P8Value where = Arg(1);
                if (where.Type == P8Type.String && where.AsString.ContentEquals(s_clip)) _console.Clipboard = text;
                else _console.WriteLog(text);
                return 0;
            }

            // ---- tables
            case P8Function.Add: return Add(slot);
            case P8Function.Del:
            {
                P8Value t = Arg(0);
                if (t.Type != P8Type.Table) return 0;
                int found = t.AsTable.IndexOf(Arg(1));
                _cost += t.AsTable.Length >> 3;
                return found == 0 ? 0 : Return(t.AsTable.RemoveAt(found));
            }
            case P8Function.Deli:
            {
                P8Value t = Arg(0);
                if (t.Type != P8Type.Table) return 0;
                int length = t.AsTable.Length;
                int index = count < 2 ? length : Int(1);
                if (index < 1 || index > length) return 0;
                _cost += (length - index) >> 4;
                return Return(t.AsTable.RemoveAt(index));
            }
            case P8Function.Count:
            {
                P8Value t = Arg(0);
                if (t.Type != P8Type.Table) return ReturnNil();
                if (count < 2)
                {
                    P8Value handler = Handler(t, P8Names.LenEvent);
                    return handler.IsNil ? ReturnInt(t.AsTable.Length) : CallInstead(slot, handler, t);
                }
                P8Value wanted = Arg(1);
                int matches = 0;
                for (int i = 1; i <= t.AsTable.Length; i++) if (P8Value.RawEquals(t.AsTable.At(i), wanted)) matches++;
                _cost += t.AsTable.Length >> 3;
                return ReturnInt(matches);
            }
            case P8Function.All:
            {
                P8Value t = Arg(0);
                Charge(48);
                return Return(new P8Value { Ref = new P8Iterator(t.Type == P8Type.Table ? t.AsTable : null), Type = P8Type.Iterator });
            }
            case P8Function.Foreach:
            {
                P8Value t = Arg(0);
                if (t.Type != P8Type.Table) return 0;
                Charge(48);
                return BeginForEach(slot, t.AsTable, Arg(1));
            }
            case P8Function.Next:
            {
                P8Value t = Arg(0), key = Arg(1);
                if (t.Type != P8Type.Table) throw new P8RuntimeException("bad argument to next");
                if (!t.AsTable.Next(ref key, out P8Value value, out _)) return ReturnNil();
                _co.Stack[slot] = key;
                _co.Stack[slot + 1] = value;
                return 2;
            }
            case P8Function.INext:
            {
                P8Value t = Arg(0);
                if (t.Type != P8Type.Table) throw new P8RuntimeException($"bad argument to ipairs (table expected, got {t.TypeName})");
                int index = Int(1) + 1;
                P8Value value = t.AsTable.Get(index);
                if (value.IsNil) return ReturnNil();
                _co.Stack[slot] = P8Value.Int(index);
                _co.Stack[slot + 1] = value;
                return 2;
            }
            case P8Function.Pairs or P8Function.Ipairs:
            {
                P8Value t = Arg(0);
                bool ordered = id == P8Function.Ipairs;
                P8Value handler = Handler(t, ordered ? P8Names.IPairs : P8Names.Pairs);
                if (!handler.IsNil) return CallInstead(slot, handler, t);
                if (t.Type is not (P8Type.Table or P8Type.Nil))
                    throw new P8RuntimeException($"bad argument to {(ordered ? "ipairs" : "pairs")} (table expected, got {t.TypeName})");
                _co.Stack[slot] = t.IsNil ? s_nothing : ordered ? s_inext : s_next;
                _co.Stack[slot + 1] = t;
                _co.Stack[slot + 2] = ordered ? P8Value.Int(0) : default;
                return 3;
            }
            case P8Function.Nothing: return 0;
            case P8Function.Setmetatable:
            {
                P8Value t = Arg(0), meta = Arg(1);
                if (t.Type != P8Type.Table) return Return(t);
                if (!Handler(t, P8Names.MetaTable).IsNil) throw new P8RuntimeException("cannot change a protected metatable");
                t.AsTable.Meta = meta.Type == P8Type.Table ? meta.AsTable : null;
                return Return(t);
            }
            case P8Function.Getmetatable:
            {
                P8Value t = Arg(0);
                if (t.Type != P8Type.Table || t.AsTable.Meta == null) return ReturnNil();
                P8Value shown = Handler(t, P8Names.MetaTable);
                return Return(shown.IsNil ? P8Value.Table(t.AsTable.Meta) : shown);
            }
            case P8Function.Rawget:
            {
                P8Value t = Arg(0);
                return t.Type == P8Type.Table ? Return(t.AsTable.Get(Arg(1))) : ReturnNil();
            }
            case P8Function.Rawset:
            {
                P8Value t = Arg(0), key = Arg(1);
                if (key.IsNil) throw new P8RuntimeException("table index is nil");
                Charge(32);
                if (t.Type == P8Type.Table) t.AsTable.Set(key, Arg(2));
                return Return(t);
            }
            case P8Function.Rawequal: return ReturnBool(P8Value.RawEquals(Arg(0), Arg(1)));
            case P8Function.Rawlen:
            {
                P8Value v = Arg(0);
                return ReturnInt(v.Type == P8Type.Table ? v.AsTable.Length : TextOf(v).Length);
            }
            case P8Function.Select:
            {
                P8Value which = Arg(0);
                if (which.Type == P8Type.String && which.AsString.Length == 1 && which.AsString.Bytes[0] == '#') return ReturnInt(count - 1);
                int first = Int(0);
                if (first < 0) first += count;
                if (first < 1) throw new P8RuntimeException("bad argument #1 to 'select' (index out of range)");
                int n = Math.Max(0, count - first);
                Array.Copy(_co.Stack, slot + 1 + first, _co.Stack, slot, n);
                return n;
            }
            case P8Function.Unpack:
            {
                P8Value t = Arg(0);
                if (t.Type != P8Type.Table) throw new P8RuntimeException("bad argument to unpack");
                int first = Int(1, 1), last = Has(2) ? Int(2) : t.AsTable.Length;
                int n = Math.Max(0, last - first + 1);
                EnsureStack(_co, slot + n + StackMargin);
                for (int i = 0; i < n; i++) _co.Stack[slot + i] = t.AsTable.Get(first + i);
                _cost += n >> 2;
                return n;
            }
            case P8Function.Pack:
            {
                Charge(64 + 16 * count);
                _cost += count;
                var t = new P8Table(count, 1);
                for (int i = 0; i < count; i++) t.SetIndex(i + 1, Arg(i));
                t.Set(P8Names.N, P8Value.Int(count));
                return Return(P8Value.Table(t));
            }

            // ---- errors and coroutines
            case P8Function.Assert:
                if (!Arg(0).IsTruthy) throw Has(1) ? new P8RuntimeException(P8Value.String(TextOf(Arg(1)))) : new P8RuntimeException("assertion failed!");
                Array.Copy(_co.Stack, slot + 1, _co.Stack, slot, count);
                return count;
            case P8Function.Error: throw new P8RuntimeException(P8Value.String(TextOf(Arg(0))));
            case P8Function.Trace:
            {
                P8Value first = Arg(0), second = Arg(1);
                string message = first.Type == P8Type.String ? first.AsString + "\n"
                    : first.Type == P8Type.Thread && second.Type == P8Type.String ? second.AsString + "\n" : "";
                return ReturnText(NewString(P8Charset.FromString($"{message}stack traceback:\n\tline {CurrentLine()}: in chunk")));
            }
            case P8Function.Cocreate:
            {
                P8Value f = Arg(0);
                if (!f.IsFunction) throw new P8RuntimeException("bad argument to cocreate (function expected)");
                Charge(1500);
                _cost += 25;
                var co = new P8Coroutine();
                co.Stack[0] = f;
                return Return(new P8Value { Ref = co, Type = P8Type.Thread });
            }
            case P8Function.Coresume: return ResumeCoroutine(slot, count);
            case P8Function.Yield: return Yield(slot, count);
            case P8Function.Costatus:
            {
                P8Value v = Arg(0);
                if (v.Type != P8Type.Thread) return ReturnNil();
                return ReturnText(Unsafe.As<P8Coroutine>(v.Ref!).Status switch
                {
                    P8CoroutineStatus.Suspended => s_suspended,
                    P8CoroutineStatus.Dead => s_dead,
                    _ => s_running,
                });
            }

            // ---- memory
            case P8Function.Peek or P8Function.Peek2 or P8Function.Peek4: return PeekMany(id, slot, count);
            case P8Function.Poke:
            {
                int address = Int(0);
                if (count <= 1) memory.Poke(address, 0);
                for (int i = 1; i < count; i++) memory.Poke(address + i - 1, Int(i));
                _cost += count >> 1;
                return 0;
            }
            case P8Function.Poke2:
            {
                int address = Int(0);
                if (count <= 1) memory.Poke2(address, 0);
                for (int i = 1; i < count; i++) memory.Poke2(address + (i - 1) * 2, Int(i));
                _cost += count >> 1;
                return 0;
            }
            case P8Function.Poke4:
            {
                int address = Int(0);
                if (count <= 1) memory.Poke4(address, 0);
                for (int i = 1; i < count; i++) memory.Poke4(address + (i - 1) * 4, Raw(i));
                _cost += count >> 1;
                return 0;
            }
            case P8Function.Memcpy:
            {
                int length = Int(2);
                memory.Copy(Int(0), Int(1), length);
                _cost += Math.Max(0, length) >> 6;
                return 0;
            }
            case P8Function.Memset:
            {
                int length = Int(2);
                memory.Set(Int(0), Int(1), length);
                _cost += Math.Max(0, length) / 42;
                return 0;
            }
            case P8Function.Reload or P8Function.Cstore:
            {
                int dest = Int(0), source = Int(1, dest);
                // A length above 32767 arrives as a negative number.
                int length = Has(2) ? Int(2) : P8Cart.RomSize;
                P8Value cart = Arg(3);
                _cost += id == P8Function.Reload ? Math.Max(0, length) >> 5 : 500 + (Math.Max(0, length) >> 2);
                P8String? name = cart.Type == P8Type.String ? cart.AsString : null;
                return ReturnInt(id == P8Function.Reload ? _console.Reload(dest, source, length, name) : _console.StoreRom(dest, source, length, name));
            }
            case P8Function.Mget: return ReturnInt(_console.Renderer.MapGet(Int(0), Int(1)));
            case P8Function.Mset: _console.Renderer.MapSet(Int(0), Int(1), Int(2)); return 0;
            case P8Function.Fget:
            {
                if (!Has(0)) return ReturnNil();
                int flags = memory.Ram[P8Memory.Flags + (Int(0) & 255)];
                return count > 1 ? ReturnBool((flags >> (Int(1) & 7) & 1) != 0) : ReturnInt(flags);
            }
            case P8Function.Fset:
            {
                ref byte flags = ref memory.Ram[P8Memory.Flags + (Int(0) & 255)];
                int bit = 1 << (Int(1) & 7);
                if (count < 3) flags = (byte)Int(1);
                else flags = (byte)(Arg(2).IsTruthy ? flags | bit : flags & ~bit);
                return 0;
            }
            case P8Function.Sget: return ReturnInt(_console.Renderer.SheetGet(Int(0), Int(1)));
            case P8Function.Sset: _console.Renderer.SheetSet(Int(0), Int(1), Has(2) ? Int(2) : memory.Ram[P8Memory.Pen]); return 0;
            case P8Function.Cartdata: return ReturnBool(_console.OpenCartData(TextOf(Arg(0)).ToString()));
            case P8Function.Dget:
            {
                int i = Int(0);
                return ReturnRaw((uint)i < 64 ? memory.Peek4(P8Memory.CartData + i * 4) : 0);
            }
            case P8Function.Dset:
            {
                int i = Int(0);
                if ((uint)i < 64) memory.Poke4(P8Memory.CartData + i * 4, Raw(1));
                return 0;
            }

            // ---- input, sound and system
            case P8Function.Btn: return count == 0 ? ReturnInt(_console.Input.HeldBits) : ReturnBool(_console.Input.IsHeld(Int(0), Int(1)));
            case P8Function.Btnp: return count == 0 ? ReturnInt(_console.Input.PressedBits) : ReturnBool(_console.Input.IsPressed(Int(0), Int(1)));
            case P8Function.UpdateButtons: _console.Input.Sample(); return 0;
            case P8Function.Stat:
            {
                int which = Int(0);
                if (which is >= 80 and <= 95) _cost += 40; // asks the host for the time
                return Return(_console.Stat(which, Int(1)));
            }
            case P8Function.Sfx:
                _cost += 4;
                _console.PlaySfx(Int(0, -1), Int(1, -1), Int(2), Int(3));
                return 0;
            case P8Function.Music: _console.PlayMusic(Int(0, -1), Int(1), Int(2)); return 0;
            case P8Function.Serial:
                _cost += Math.Max(0, Int(2)) >> 5;
                return ReturnInt(Int(0) == 0x808 ? _console.Audio.QueueSamples(Int(1), Math.Max(0, Int(2))) : 0);
            case P8Function.Flip: return Suspend(slot, P8Signal.Flip);
            case P8Function.Menuitem: _console.SetMenuItem(Arg(0), Arg(1), Arg(2)); return 0;
            case P8Function.Load:
            {
                P8Value name = Arg(0), label = Arg(1), parameter = Arg(2);
                bool found = name.Type == P8Type.String && _console.RequestLoad(name.AsString.ToString(),
                    label.Type == P8Type.String ? label.AsString : null, parameter.Type == P8Type.String ? parameter.AsString : null);
                return found ? Suspend(slot, P8Signal.Leave) : ReturnBool(false);
            }
            case P8Function.Run:
            {
                P8Value parameter = Arg(0);
                _console.RequestRestart(parameter.Type == P8Type.String ? parameter.AsString : null);
                return Suspend(slot, P8Signal.Leave);
            }
            case P8Function.Extcmd:
                _cost += 10 + (Arg(0).Type == P8Type.String ? Arg(0).AsString.Length >> 2 : 0);
                return Arg(0) is { Type: P8Type.String } command && _console.ExternalCommand(command.AsString.ToString()) ? Suspend(slot, P8Signal.Leave) : 0;
            case P8Function.Stop:
                if (Has(0))
                {
                    if (ResolveText(slot, count)) return -1;
                    P8Renderer screen = _console.Renderer;
                    screen.Print(TextOf(Arg(0)).Bytes, Int(1, screen.CursorX), Int(2, screen.CursorY), Raw(3, memory.Ram[P8Memory.Pen] << 16), false);
                }
                _console.Stop();
                return Suspend(slot, P8Signal.Leave);
            case P8Function.Reset: memory.ResetRegisters(); return 0;
            case P8Function.SetFps: _console.OverrideFrameRate(Int(0)); return 0;
            case P8Function.MapDisplay: return ReturnBool(_console.MapDisplay(Math.Clamp(Int(0), 0, 3)));
            case P8Function.Holdframe or P8Function.SetDrawSlice or P8Function.MarkCpu: return 0;
            default:
            {
                int results = Draw(id, slot, count);
                _cost += _console.Renderer.TakeCost();
                return results;
            }
        }
    }

    // ---- strings

    private int ToStr(int slot, int count, bool flagged)
    {
        if (count == 0) return ReturnText(P8String.Empty);
        P8Value v = Arg(0);
        P8Value handler = Handler(v, P8Names.ToStringEvent);
        if (!handler.IsNil) return CallInstead(slot, handler, v);
        int flags = flagged ? Int(1) : 0;
        if (v.Type != P8Type.Number || (flags & 3) == 0) return ReturnText(TextOf(v));
        Span<byte> buffer = stackalloc byte[P8Fix.MaxTextLength];
        return ReturnText(NewString(buffer[..P8Fix.FormatFlags(v.Raw, flags, buffer)]));
    }

    private int ToNum()
    {
        P8Value v = Arg(0);
        int flags = Int(1);
        int raw = 0;
        bool valid = v.Type switch
        {
            P8Type.Number or P8Type.True or P8Type.False => true,
            P8Type.String => (flags & 3) != 0 ? P8Fix.TryParseFlags(v.AsString.Span, flags, out raw) : P8Fix.TryParse(v.AsString.Span, out raw),
            _ => false,
        };
        if (v.Type == P8Type.Number) raw = v.Raw;
        else if (v.Type == P8Type.True) raw = P8Fix.One;
        if (valid) return ReturnRaw(raw);
        return (flags & 4) != 0 && !v.IsNil ? ReturnRaw(0) : ReturnNil();
    }

    private int Ord(int slot, int count)
    {
        P8Value v = Arg(0);
        if (v.IsNil) return ReturnNil();
        P8String s = TextOf(v);
        int first = count < 2 ? 1 : Int(1);
        int wanted = count < 3 ? 1 : Math.Clamp(Int(2), 0, 8192);
        if (wanted == 0) return 0;
        int from = Math.Max(first, 1), to = Math.Min(first + wanted - 1, s.Length);
        int n = to - from + 1;
        if (n <= 0) return ReturnNil();
        EnsureStack(_co, slot + n + StackMargin);
        for (int i = 0; i < n; i++) _co.Stack[slot + i].SetNumber(s.Bytes[from - 1 + i] << 16);
        _cost += n >> 2;
        return n;
    }

    private int Sub()
    {
        P8Value v = Arg(0);
        if (v.IsNil) return ReturnNil();
        P8String s = TextOf(v);
        P8Value a = Arg(1), b = Arg(2);
        int from = Coerce(a, out int start) ? start >> 16 : 1;
        int to = b.Type == P8Type.Number ? b.Raw >> 16 : s.Length;
        if (from < 0) from += s.Length + 1;
        if (to < 0) to += s.Length + 1;
        from = Math.Max(from, 1);
        to = Math.Min(to, s.Length);
        if (from > to) return ReturnText(P8String.Empty);
        if (from == to) return ReturnText(P8String.FromChar(s.Bytes[from - 1]));
        if (from == 1 && to == s.Length) return ReturnText(s);
        return ReturnText(NewString(s.Span[(from - 1)..to]));
    }

    private int Split(int count)
    {
        P8Value v = Arg(0), separator = Arg(1);
        if (v.IsNil) return ReturnNil();
        P8String s = TextOf(v);
        bool convert = count < 3 || Arg(2).IsTruthy;
        int size = separator.Type == P8Type.Number ? Math.Max(1, separator.Raw >> 16) : 0;
        byte at = (byte)',';
        if (separator.Type == P8Type.String)
        {
            if (separator.AsString.Length == 0) size = 1;
            else at = separator.AsString.Bytes[0];
        }
        var result = new P8Table();
        ReadOnlySpan<byte> rest = s.Span;
        _cost += rest.Length >> 3;
        while (size > 0 && rest.Length > 0)
        {
            int take = Math.Min(size, rest.Length);
            AddPart(result, rest[..take], convert);
            rest = rest[take..];
        }
        while (size == 0)
        {
            int end = rest.IndexOf(at);
            AddPart(result, end < 0 ? rest : rest[..end], convert);
            if (end < 0) break;
            rest = rest[(end + 1)..];
        }
        return Return(P8Value.Table(result));
    }

    private void AddPart(P8Table to, ReadOnlySpan<byte> part, bool convert)
    {
        Charge(24);
        _cost += 2;
        to.Append(convert && P8Fix.TryParse(part, out int raw) ? P8Value.Number(raw) : P8Value.String(NewString(part)));
    }

    // ---- tables and memory

    private int Add(int slot)
    {
        P8Value t = Arg(0), value = Arg(1);
        if (t.Type != P8Type.Table) return ReturnNil();
        Charge(32);
        P8Table table = t.AsTable;
        if (!Has(2)) table.SetIndex(table.Length + 1, value);
        else
        {
            int index = Int(2);
            if (index < 1 || index > table.Length + 1) throw new P8RuntimeException("bad argument #0 to 'add' (position out of bounds)");
            _cost += (table.Length - index) >> 4;
            if (index > table.Length) table.SetIndex(index, value);
            else table.Insert(index, value);
        }
        _co.Stack[slot] = value;
        return 1;
    }

    private int PeekMany(P8Function id, int slot, int count)
    {
        P8Memory memory = _console.Memory;
        int address = Int(0);
        int n = count < 2 ? 1 : Math.Min(8192, Int(1));
        if (n <= 0) return 0;
        EnsureStack(_co, slot + n + StackMargin);
        for (int i = 0; i < n; i++)
            _co.Stack[slot + i].SetNumber(id switch
            {
                P8Function.Peek => memory.Peek(address + i) << 16,
                P8Function.Peek2 => memory.Peek2(address + i * 2) << 16,
                _ => memory.Peek4(address + i * 4),
            });
        _cost += n >> 2;
        return n;
    }

    // ---- drawing

    private int Draw(P8Function id, int slot, int count)
    {
        P8Renderer r = _console.Renderer;
        byte[] ram = _console.Memory.Ram;
        switch (id)
        {
            case P8Function.Cls: r.Clear(Int(0)); return 0;
            case P8Function.Pset:
                if (count > 2) r.SetPen(Raw(2));
                r.SetPixel(Int(0), Int(1));
                return 0;
            case P8Function.Pget: return ReturnInt(r.GetPixel(Int(0), Int(1)));
            case P8Function.Rect or P8Function.Rectfill:
            {
                bool invert = count > 4 && r.SetPen(Raw(4));
                if (id == P8Function.Rect) r.Rectangle(Int(0), Int(1), Int(2), Int(3));
                else r.FillRectangle(Int(0), Int(1), Int(2), Int(3), invert);
                return 0;
            }
            case P8Function.Oval or P8Function.Ovalfill:
            {
                bool invert = count > 4 && r.SetPen(Raw(4));
                r.Oval(Int(0), Int(1), Int(2), Int(3), id == P8Function.Ovalfill, invert);
                return 0;
            }
            case P8Function.Circ or P8Function.Circfill:
            {
                bool invert = count > 3 && r.SetPen(Raw(3));
                r.Circle(Int(0), Int(1), Raw(2, 4 << 16), id == P8Function.Circfill, invert);
                return 0;
            }
            case P8Function.Rrect or P8Function.Rrectfill:
            {
                bool invert = count > 5 && r.SetPen(Raw(5));
                r.RoundedRectangle(Int(0), Int(1), Int(2), Int(3), Int(4), id == P8Function.Rrectfill, invert);
                return 0;
            }
            case P8Function.Line:
                if (count <= 1)
                {
                    if (count > 0) r.SetPen(Raw(0));
                    r.ResetLine();
                }
                else if (count <= 3)
                {
                    if (count > 2) r.SetPen(Raw(2));
                    r.LineTo(Int(0), Int(1));
                }
                else
                {
                    if (count > 4) r.SetPen(Raw(4));
                    r.Line(Int(0), Int(1), Int(2), Int(3));
                }
                return 0;
            case P8Function.Spr:
                r.Sprite(Int(0), Int(1), Int(2), Raw(3, P8Fix.One), Raw(4, P8Fix.One), Arg(5).IsTruthy, Arg(6).IsTruthy);
                return 0;
            case P8Function.Sspr:
            {
                int w = Int(2), h = Int(3);
                r.StretchSprite(Int(0), Int(1), w, h, Int(4), Int(5), Int(6, w), Int(7, h), Arg(8).IsTruthy, Arg(9).IsTruthy);
                return 0;
            }
            case P8Function.Map:
            {
                (int columns, int rows) = _console.Memory.MapSize();
                r.Map(Int(0), Int(1), Int(2), Int(3), Int(4, columns), Int(5, rows), Int(6));
                return 0;
            }
            case P8Function.Tline:
                if (count == 1) r.SetTlinePrecision(Int(0));
                else r.TexturedLine(Int(0), Int(1), Int(2), Int(3), Raw(4), Raw(5), Raw(6, P8Fix.One / 8), Raw(7), Int(8));
                return 0;
            case P8Function.Print:
            {
                if (count == 0) return 0;
                if (ResolveText(slot, count)) return -1;
                P8String text = TextOf(Arg(0));
                bool placed = count >= 3;
                int pen = placed ? 3 : 1;
                int color = count > pen ? Raw(pen) : ram[P8Memory.Pen] << 16;
                bool complete = placed ? r.Print(text.Bytes, Int(1), Int(2), color, true) : r.Print(text.Bytes, r.CursorX, r.CursorY, color, false);
                if (!complete) return Suspend(slot, P8Signal.Printing);
                return ReturnInts([r.PrintedRight, r.PrintedBottom]);
            }
            case P8Function.Color:
            {
                int old = ram[P8Memory.Pen];
                r.SetPen(count > 0 ? Raw(0) : 6 << 16);
                return ReturnInt(old);
            }
            case P8Function.Cursor:
            {
                ReadOnlySpan<int> old = [r.CursorX, r.CursorY, ram[P8Memory.Pen]];
                r.SetCursor(Int(0), Int(1));
                if (count > 2) r.SetPen(Raw(2));
                return ReturnInts(old);
            }
            case P8Function.Camera:
            {
                P8Memory m = _console.Memory;
                ReadOnlySpan<int> old = [m.Read16(P8Memory.CameraX), m.Read16(P8Memory.CameraY)];
                m.Write16(P8Memory.CameraX, Int(0));
                m.Write16(P8Memory.CameraY, Int(1));
                return ReturnInts(old);
            }
            case P8Function.Clip:
            {
                int x0 = ram[P8Memory.Clip], y0 = ram[P8Memory.Clip + 1], x1 = ram[P8Memory.Clip + 2], y1 = ram[P8Memory.Clip + 3];
                if (!Has(0)) r.ResetClip();
                else r.SetClip(Int(0), Int(1), Int(2), Int(3), Arg(4).IsTruthy);
                return ReturnInts([x0, y0, x1 - x0, y1 - y0]);
            }
            case P8Function.Pal: return Palette(count);
            case P8Function.Palt: return Transparency(count);
            case P8Function.Fillp:
            {
                int old = (ushort)_console.Memory.Read16(P8Memory.FillPattern) << 16;
                int flags = ram[P8Memory.FillFlags];
                if ((flags & 1) != 0) old |= 0x8000;
                if ((flags & 2) != 0) old |= 0x4000;
                int value = Raw(0);
                _console.Memory.Write16(P8Memory.FillPattern, value >> 16);
                ram[P8Memory.FillFlags] = (byte)(((value & 0x8000) != 0 ? 1 : 0) | ((value & 0x4000) != 0 ? 2 : 0) | ((value & 0x2000) != 0 ? 4 : 0));
                return ReturnRaw(old);
            }
        }
        return 0;
    }

    private int Palette(int count)
    {
        P8Memory memory = _console.Memory;
        if (count < 2 && !Has(0))
        {
            memory.ResetDrawPalette();
            memory.ResetDisplayPalette();
            memory.ResetSecondaryPalette();
            return 0;
        }
        P8Value first = Arg(0);
        if (first.Type == P8Type.Table)
        {
            int palette = Int(1);
            P8Value key = default;
            while (first.AsTable.Next(ref key, out P8Value value, out _))
                if (key.IsNumber && Coerce(value, out int color)) _console.Renderer.SetPalette(palette, key.Raw >> 16, color >> 16);
            return 0;
        }
        if (count == 1)
        {
            switch (Int(0))
            {
                case 0: memory.ResetDrawPalette(); break;
                case 1: memory.ResetDisplayPalette(); break;
                case 2: memory.ResetSecondaryPalette(); break;
            }
            return 0;
        }
        return ReturnInt(_console.Renderer.SetPalette(Int(2), Int(0), Int(1)));
    }

    private int Transparency(int count)
    {
        byte[] ram = _console.Memory.Ram;
        if (count >= 2)
        {
            ref byte entry = ref ram[P8Memory.DrawPalette + (Int(0) & 15)];
            bool old = (entry & 0xf0) != 0;
            entry = (byte)(entry & 15 | (Arg(1).IsTruthy ? 16 : 0));
            return ReturnBool(old);
        }
        int previous = 0;
        for (int i = 0; i < 16; i++) if ((ram[P8Memory.DrawPalette + i] & 0xf0) != 0) previous |= 0x8000 >> i;
        if (!Has(0)) _console.Memory.ResetTransparency();
        else
        {
            int mask = Int(0);
            for (int i = 0; i < 16; i++) ram[P8Memory.DrawPalette + i] = (byte)(ram[P8Memory.DrawPalette + i] & 15 | ((mask & 0x8000 >> i) != 0 ? 16 : 0));
        }
        return ReturnInt((short)previous);
    }
}
