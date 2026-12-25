using System.Runtime.CompilerServices;

namespace SMBMod.Pico8;

/// <summary>
/// A Lua table: a dense array for keys 1..n and an insertion-ordered hash for everything else.
/// Assigning nil during a pairs() loop is safe because removed keys stay in place until the next growth.
/// </summary>
public sealed class P8Table
{
    private struct Entry
    {
        public P8Value Key;
        public P8Value Value;
        public int Next;
    }

    private const int LinearLimit = 8;
    private static readonly P8Value[] s_noItems = [];
    private static readonly Entry[] s_noEntries = [];
    private static P8Value s_missing;

    private P8Value[] _items = s_noItems;
    private int _count;
    private Entry[] _entries = s_noEntries;
    private int _used;
    private int[]? _buckets; // index + 1 into _entries, only for tables with more than LinearLimit entries

    public P8Table? Meta;
    /// <summary>Last memory scan that reached this table.</summary>
    internal int Mark;

    public P8Table() { }

    public P8Table(int items, int fields)
    {
        if (items > 0) _items = new P8Value[items];
        if (fields > 0)
        {
            int capacity = fields <= LinearLimit ? fields : (int)uint.Min(1u << 20, System.Numerics.BitOperations.RoundUpToPowerOf2((uint)fields));
            _entries = new Entry[capacity];
            if (capacity > LinearLimit) _buckets = new int[capacity];
        }
    }

    /// <summary>The # operator without metamethods.</summary>
    public int Length
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _count;
    }

    /// <summary>Approximate size, for the memory statistic and the out-of-memory guard.</summary>
    public int Capacity => _items.Length + _entries.Length * 3;

    /// <summary>Element at a 1-based index that must be within <see cref="Length"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ref P8Value At(int index) => ref _items[index - 1];

    // ---- reading; results are references that stay valid until the table is next written

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ref readonly P8Value Get(in P8Value key)
    {
        if (key.Type == P8Type.Number)
        {
            int index = (key.Raw >> 16) - 1;
            if ((uint)index < (uint)_count && (key.Raw & 0xffff) == 0) return ref _items[index];
            return ref GetNumber(key.Raw);
        }
        if (key.Type == P8Type.String) return ref Get(key.AsString);
        return ref GetOther(key);
    }

    /// <summary>Element at an integer key.</summary>
    public ref readonly P8Value Get(int index)
    {
        if ((uint)(index - 1) < (uint)_count) return ref _items[index - 1];
        return ref GetNumber(index << 16);
    }

    public ref readonly P8Value Get(P8String key)
    {
        int at = FindString(key);
        return ref at < 0 ? ref s_missing : ref _entries[at].Value;
    }

    /// <summary>Field lookup with a remembered position. Tables built the same way keep a field at the same position.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ref readonly P8Value Get(P8String key, ref int hint)
    {
        int at = hint;
        if ((uint)at < (uint)_used)
        {
            ref Entry e = ref _entries[at];
            if (ReferenceEquals(e.Key.Ref, key) && e.Key.Type == P8Type.String) return ref e.Value;
        }
        return ref GetSlow(key, ref hint);
    }

    private ref readonly P8Value GetSlow(P8String key, ref int hint)
    {
        int at = FindString(key);
        if (at < 0) return ref s_missing;
        // Later lookups compare references, so keep the program's own copy of the name.
        _entries[at].Key.Ref = key;
        hint = at;
        return ref _entries[at].Value;
    }

    private ref readonly P8Value GetNumber(int raw)
    {
        int at = _used == 0 ? -1 : FindNumber(raw);
        return ref at < 0 ? ref s_missing : ref _entries[at].Value;
    }

    private ref readonly P8Value GetOther(in P8Value key)
    {
        int at = key.IsNil ? -1 : FindOther(key);
        return ref at < 0 ? ref s_missing : ref _entries[at].Value;
    }

    // ---- writing

    public void Set(in P8Value key, in P8Value value)
    {
        if (key.Type == P8Type.Number)
        {
            if ((key.Raw & 0xffff) == 0) SetIndex(key.Raw >> 16, value);
            else SetHashed(key, FindNumber(key.Raw), value);
        }
        else if (key.Type == P8Type.String) SetHashed(key, FindString(key.AsString), value);
        else SetHashed(key, FindOther(key), value);
    }

    public void Set(P8String key, in P8Value value) => SetHashed(P8Value.String(key), FindString(key), value);

    public void Set(P8String key, in P8Value value, ref int hint)
    {
        int at = FindString(key);
        hint = at >= 0 ? at : value.IsNil ? -1 : -2;
        SetHashed(P8Value.String(key), at, value);
        if (hint == -2) hint = _used - 1;
        else if (at >= 0) _entries[at].Key.Ref = key;
    }

    /// <summary>Overwrites an existing non-nil field. False means the caller must take the general path.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryReplace(P8String key, in P8Value value, int hint)
    {
        if ((uint)hint >= (uint)_used) return false;
        ref Entry e = ref _entries[hint];
        if (!ReferenceEquals(e.Key.Ref, key) || e.Key.Type != P8Type.String || e.Value.Type == P8Type.Nil) return false;
        e.Value = value;
        return true;
    }

    /// <summary>Overwrites an existing non-nil array element with a non-nil value.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryReplace(int rawKey, in P8Value value)
    {
        int index = (rawKey >> 16) - 1;
        if ((uint)index >= (uint)_count || (rawKey & 0xffff) != 0 || value.Type == P8Type.Nil) return false;
        ref P8Value item = ref _items[index];
        if (item.Type == P8Type.Nil) return false;
        item = value;
        return true;
    }

    public void SetIndex(int index, in P8Value value)
    {
        int at = index - 1;
        if ((uint)at < (uint)_count)
        {
            _items[at] = value;
            if (value.IsNil && at == _count - 1) TrimEnd();
            return;
        }
        if (at == _count)
        {
            if (value.IsNil) { if (_used > 0) SetHashed(P8Value.Int(index), FindNumber(index << 16), value); return; }
            Append(value);
            return;
        }
        P8Value key = P8Value.Int(index);
        SetHashed(key, FindNumber(key.Raw), value);
    }

    private void TrimEnd()
    {
        while (_count > 0 && _items[_count - 1].IsNil) _items[--_count] = default;
    }

    public void Append(in P8Value value)
    {
        if (_count == _items.Length) Array.Resize(ref _items, Math.Max(4, _count * 2));
        _items[_count++] = value;
        if (_used > 0) Migrate();
    }

    /// <summary>The key just appended, and any that follow it, may have been waiting in the hash.</summary>
    private void Migrate()
    {
        int old = FindNumber(_count << 16);
        if (old >= 0) _entries[old].Value = default;
        for (;;)
        {
            int at = FindNumber((_count + 1) << 16);
            if (at < 0 || _entries[at].Value.IsNil) return;
            if (_count == _items.Length) Array.Resize(ref _items, Math.Max(4, _count * 2));
            _items[_count++] = _entries[at].Value;
            _entries[at].Value = default;
        }
    }

    /// <summary>Makes room at a 1-based position no later than Length + 1.</summary>
    public void Insert(int index, in P8Value value)
    {
        if (index > _count || _count == 0) { Append(value); return; }
        P8Value copy = value;
        P8Value last = _items[_count - 1];
        Array.Copy(_items, index - 1, _items, index, _count - index);
        _items[index - 1] = copy;
        Append(last);
        TrimEnd();
    }

    /// <summary>Removes the element at a 1-based position within Length and closes the gap.</summary>
    public P8Value RemoveAt(int index)
    {
        P8Value removed = _items[index - 1];
        Array.Copy(_items, index, _items, index - 1, _count - index);
        _items[--_count] = default;
        TrimEnd();
        return removed;
    }

    public int IndexOf(in P8Value value)
    {
        for (int i = 0; i < _count; i++) if (P8Value.RawEquals(_items[i], value)) return i + 1;
        return 0;
    }

    /// <summary>
    /// Stores consecutive values from a table constructor. Nils among them keep their place and count toward the length.
    /// </summary>
    internal void Store(int start, ReadOnlySpan<P8Value> values)
    {
        int end = start + values.Length;
        if (end > _items.Length) Array.Resize(ref _items, end);
        values.CopyTo(_items.AsSpan(start));
        if (_used > 0)
        {
            for (int i = start + 1; i <= end; i++)
            {
                int at = FindNumber(i << 16);
                if (at >= 0) _entries[at].Value = default;
            }
        }
        _count = Math.Max(_count, end);
        TrimEnd();
        if (_used > 0 && _count > 0) Migrate();
    }

    // ---- iteration

    /// <summary>
    /// Moves to the entry after <paramref name="key"/> (nil starts). False at the end;
    /// <paramref name="known"/> is false when the key was never in the table.
    /// </summary>
    public bool Next(ref P8Value key, out P8Value value, out bool known)
    {
        int hint = -1;
        return Next(ref key, out value, out known, ref hint);
    }

    /// <summary>As above, remembering where the walk is so that each step need not search for the key.</summary>
    public bool Next(ref P8Value key, out P8Value value, out bool known, ref int hint)
    {
        known = true;
        int hashed;
        if (key.IsNil) hashed = -1;
        else
        {
            bool integer = key.IsNumber && (key.Raw & 0xffff) == 0 && key.Raw > 0;
            hashed = integer && (uint)((key.Raw >> 16) - 1) < (uint)_count && _used == 0 ? -1
                : (uint)hint < (uint)_used && P8Value.RawEquals(_entries[hint].Key, key) ? hint : Find(key);
            // An integer key outside the hash was an array element, perhaps one trimmed off the end just now.
            if (hashed < 0 && !integer) { known = false; value = default; return false; }
        }
        if (hashed < 0)
        {
            int start = key.IsNil ? 0 : key.Raw >> 16;
            for (int i = start; i < _count; i++)
            {
                if (_items[i].IsNil) continue;
                key = P8Value.Int(i + 1);
                value = _items[i];
                return true;
            }
        }
        else if (key.IsNumber && (key.Raw & 0xffff) == 0 && (uint)((key.Raw >> 16) - 1) < (uint)_count)
        {
            // The key moved from the hash to the array during the loop: continue in the array.
            for (int i = key.Raw >> 16; i < _count; i++)
            {
                if (_items[i].IsNil) continue;
                key = P8Value.Int(i + 1);
                value = _items[i];
                return true;
            }
            hashed = -1;
        }
        for (int i = hashed + 1; i < _used; i++)
        {
            ref Entry e = ref _entries[i];
            if (e.Value.IsNil) continue;
            key = e.Key;
            value = e.Value;
            hint = i;
            return true;
        }
        key = default;
        value = default;
        return false;
    }

    // ---- hash part

    private int Find(in P8Value key) => key.Type switch
    {
        P8Type.Number => FindNumber(key.Raw),
        P8Type.String => FindString(key.AsString),
        _ => FindOther(key),
    };

    private static int HashNumber(int raw) => (int)((uint)raw * 2654435769u >> 8);

    private static int HashOf(in P8Value key) => key.Type switch
    {
        P8Type.Number => HashNumber(key.Raw),
        P8Type.String => key.AsString.Hash,
        P8Type.False => 1,
        P8Type.True => 2,
        _ => RuntimeHelpers.GetHashCode(key.Ref),
    };

    private int FindString(P8String key)
    {
        if (_buckets == null)
        {
            for (int i = 0; i < _used; i++)
                if (_entries[i].Key.Type == P8Type.String && ReferenceEquals(_entries[i].Key.Ref, key)) return i;
            int hash = key.Hash;
            for (int i = 0; i < _used; i++)
                if (_entries[i].Key.Type == P8Type.String && _entries[i].Key.AsString.Hash == hash && _entries[i].Key.AsString.ContentEquals(key)) return i;
            return -1;
        }
        for (int i = _buckets[key.Hash & (_buckets.Length - 1)] - 1; i >= 0; i = _entries[i].Next)
        {
            ref P8Value k = ref _entries[i].Key;
            if (k.Type == P8Type.String && (ReferenceEquals(k.Ref, key) || k.AsString.ContentEquals(key))) return i;
        }
        return -1;
    }

    private int FindNumber(int raw)
    {
        if (_buckets == null)
        {
            for (int i = 0; i < _used; i++)
                if (_entries[i].Key.Raw == raw && _entries[i].Key.Type == P8Type.Number) return i;
            return -1;
        }
        for (int i = _buckets[HashNumber(raw) & (_buckets.Length - 1)] - 1; i >= 0; i = _entries[i].Next)
            if (_entries[i].Key.Raw == raw && _entries[i].Key.Type == P8Type.Number) return i;
        return -1;
    }

    private int FindOther(in P8Value key)
    {
        if (_buckets == null)
        {
            for (int i = 0; i < _used; i++) if (P8Value.RawEquals(_entries[i].Key, key)) return i;
            return -1;
        }
        for (int i = _buckets[HashOf(key) & (_buckets.Length - 1)] - 1; i >= 0; i = _entries[i].Next)
            if (P8Value.RawEquals(_entries[i].Key, key)) return i;
        return -1;
    }

    private void SetHashed(in P8Value key, int at, in P8Value value)
    {
        if (at >= 0) { _entries[at].Value = value; return; }
        if (value.IsNil) return;
        P8Value newKey = key, newValue = value;
        if (_used == _entries.Length) Grow();
        ref Entry e = ref _entries[_used];
        e.Key = newKey;
        e.Value = newValue;
        if (_buckets != null) Link(_used);
        _used++;
    }

    private void Link(int index)
    {
        ref int bucket = ref _buckets![HashOf(_entries[index].Key) & (_buckets.Length - 1)];
        _entries[index].Next = bucket - 1;
        bucket = index + 1;
    }

    /// <summary>Drops removed keys and, unless that freed enough room, doubles the capacity.</summary>
    private void Grow()
    {
        int live = 0;
        for (int i = 0; i < _used; i++) if (!_entries[i].Value.IsNil) live++;
        int capacity = Math.Max(4, _entries.Length);
        if (live > capacity * 3 / 4) capacity *= 2;
        Entry[] old = _entries;
        int count = _used;
        _entries = new Entry[capacity];
        _buckets = capacity > LinearLimit ? new int[capacity] : null;
        _used = 0;
        for (int i = 0; i < count; i++)
        {
            if (old[i].Value.IsNil) continue;
            _entries[_used].Key = old[i].Key;
            _entries[_used].Value = old[i].Value;
            if (_buckets != null) Link(_used);
            _used++;
        }
    }

    internal void Visit(P8MemoryScan scan)
    {
        for (int i = 0; i < _count; i++) scan.Visit(_items[i]);
        for (int i = 0; i < _used; i++)
        {
            scan.Visit(_entries[i].Key);
            scan.Visit(_entries[i].Value);
        }
        if (Meta != null) scan.Visit(Meta);
    }
}
