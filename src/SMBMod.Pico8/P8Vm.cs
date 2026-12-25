using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace SMBMod.Pico8;

/// <summary>An error raised by a running program. The value is what coresume() hands back.</summary>
public sealed class P8RuntimeException(P8Value value) : Exception(value.Type == P8Type.String ? value.AsString.ToString() : value.ToString())
{
    public readonly P8Value Value = value;

    public P8RuntimeException(string message) : this(P8Value.String(P8String.From(message))) { }
}

/// <summary>Names the interpreter itself looks up.</summary>
internal static class P8Names
{
    public static readonly P8String Index = P8String.From("__index"), NewIndex = P8String.From("__newindex"), CallEvent = P8String.From("__call"),
        ToStringEvent = P8String.From("__tostring"), LenEvent = P8String.From("__len"), Pairs = P8String.From("__pairs"), IPairs = P8String.From("__ipairs"),
        MetaTable = P8String.From("__metatable"), Eq = P8String.From("__eq"), Lt = P8String.From("__lt"), Le = P8String.From("__le"),
        Unm = P8String.From("__unm"), BNot = P8String.From("__bnot"), Peek = P8String.From("__peek"), N = P8String.From("n");

    /// <summary>Metamethods of the binary operators in <see cref="P8Binary"/> order.</summary>
    public static readonly P8String[] Binary =
    [
        P8String.From("__add"), P8String.From("__sub"), P8String.From("__mul"), P8String.From("__div"), P8String.From("__idiv"),
        P8String.From("__mod"), P8String.From("__pow"), P8String.From("__concat"), P8String.From("__bor"), P8String.From("__band"),
        P8String.From("__bxor"), P8String.From("__shl"), P8String.From("__shr"), P8String.From("__lshr"), P8String.From("__rotl"), P8String.From("__rotr"),
    ];

    public static readonly P8String[] All =
        [Index, NewIndex, CallEvent, ToStringEvent, LenEvent, Pairs, IPairs, MetaTable, Eq, Lt, Le, Unm, BNot, Peek, N, .. Binary];
}

internal enum P8CoroutineStatus : byte { Suspended, Running, Normal, Dead }

/// <summary>Where the results of a call go.</summary>
internal enum P8ReturnTo : byte
{
    /// <summary>To the function's own slot, for a call instruction.</summary>
    Call,
    /// <summary>To the instruction that needed a metamethod.</summary>
    Operation,
    /// <summary>To the built-in loop below it.</summary>
    Native,
    /// <summary>Out of the coroutine or program.</summary>
    Root,
}

internal enum P8Native : byte { None, ForEach, ResolveText }

internal struct P8Frame
{
    public P8Closure? Closure;
    public int Pc;
    public int Base;
    public int Function;
    /// <summary>Number of results wanted; -1 for all.</summary>
    public int Want;
    public int VarargCount;
    /// <summary>Operands left in an interrupted concatenation, or the argument count of a native frame.</summary>
    public int Extra;
    public P8ReturnTo ReturnTo;
    public P8Native Native;
}

/// <summary>A thread of Lua execution. Its whole state is on the heap, so it can stop anywhere.</summary>
public sealed class P8Coroutine
{
    internal P8Value[] Stack = new P8Value[64];
    internal P8Frame[] Frames = new P8Frame[4];
    internal int Depth;
    /// <summary>End of the most recent open result list.</summary>
    internal int Top;
    internal P8CoroutineStatus Status;
    internal bool Started;
    internal P8Coroutine? Resumer;
    // the call this coroutine is waiting in
    internal int PendingFunction, PendingWant;
    internal P8ReturnTo PendingReturn;
    internal int Mark;
}

internal enum P8Signal : byte
{
    None,
    /// <summary>The program or callback returned.</summary>
    Finished,
    /// <summary>The slice is used up; run again to continue.</summary>
    Budget,
    Flip,
    /// <summary>print() is showing text gradually.</summary>
    Printing,
    /// <summary>stop(), load(), run() and similar: the console decides what happens next.</summary>
    Leave,
}

/// <summary>Adds up the memory a program can still reach.</summary>
internal sealed class P8MemoryScan
{
    private readonly Stack<object> _open = new();
    private int _mark;
    public long Bytes;

    public void Start()
    {
        _mark++;
        Bytes = 0;
    }

    public void Visit(in P8Value v)
    {
        switch (v.Type)
        {
            case P8Type.String:
                P8String s = v.AsString;
                if (s.Mark == _mark) return;
                s.Mark = _mark;
                Bytes += 24 + s.Length;
                break;
            case P8Type.Table: Visit(v.AsTable); break;
            case P8Type.Function: Visit(Unsafe.As<P8Closure>(v.Ref!)); break;
            case P8Type.Thread: Visit(Unsafe.As<P8Coroutine>(v.Ref!)); break;
            case P8Type.Iterator: if (Unsafe.As<P8Iterator>(v.Ref!).Table is { } t) Visit(t); break;
        }
    }

    public void Visit(P8Table t)
    {
        if (t.Mark == _mark) return;
        t.Mark = _mark;
        Bytes += 40 + 12L * t.Capacity;
        _open.Push(t);
    }

    private void Visit(P8Closure c)
    {
        if (c.Mark == _mark) return;
        c.Mark = _mark;
        Bytes += 24 + 4 * c.Captured.Length;
        if (c.Captured.Length > 0) _open.Push(c);
    }

    public void Visit(P8Coroutine c)
    {
        if (c.Mark == _mark) return;
        c.Mark = _mark;
        Bytes += 64 + 12L * c.Stack.Length + 32L * c.Frames.Length;
        _open.Push(c);
    }

    public void Finish()
    {
        while (_open.TryPop(out object? next))
        {
            if (next is P8Table t) t.Visit(this);
            else if (next is P8Closure closure)
            {
                foreach (P8Cell cell in closure.Captured)
                {
                    if (cell.Mark == _mark) continue;
                    cell.Mark = _mark;
                    Bytes += 24;
                    Visit(cell.Value);
                }
            }
            else if (next is P8Coroutine c)
            {
                foreach (ref P8Value v in c.Stack.AsSpan())
                {
                    if (v.Ref is P8Cell cell && v.Type == P8Type.Nil)
                    {
                        if (cell.Mark == _mark) continue;
                        cell.Mark = _mark;
                        Bytes += 24;
                        Visit(cell.Value);
                    }
                    else Visit(v);
                }
                if (c.Resumer != null) Visit(c.Resumer);
            }
        }
    }
}

/// <summary>
/// The Lua interpreter. Nothing in it recurses on the host stack or blocks: <see cref="Run"/> executes a bounded
/// number of instructions and can stop between any two of them, in any depth of calls and coroutines.
/// </summary>
public sealed partial class P8Vm
{
    private const int MaxStack = 1 << 19;
    private const int MaxFrames = 1 << 16;
    private const int MaxStringLength = 1 << 21;
    private const long MaxMemory = 24L << 20;
    private const int ScanInterval = 8 << 20;
    private const int IndexChainLimit = 100;
    private const int StackMargin = 8;

    private enum Entry : byte { None, Start, Resume }

    private readonly P8Console _console;
    private readonly P8MemoryScan _scan = new();
    private P8Coroutine _co = new();
    private Entry _entry;
    private P8Signal _signal;
    private int _fuel, _budget;
    /// <summary>Extra time used by the built-in function that just ran, in instructions.</summary>
    private int _cost;
    private int _callWant;
    private P8ReturnTo _callReturn;
    private int _nativeDepth;
    private long _liveBytes;
    private int _allowance = ScanInterval;
    private byte[] _text = new byte[256];

    // set by Lookup when a function has to supply the value
    private P8Value _handler;
    private P8Value _handlerSubject;

    private int _hintIndex = -1, _hintNewIndex = -1;

    public P8Table Globals { get; } = new(0, 256);

    /// <summary>Source line of the last error that stopped the program; 0 when unknown.</summary>
    public int ErrorLine { get; private set; }

    /// <summary>Instructions used by the current <see cref="Run"/>, up to the last call.</summary>
    internal int Used => _budget - _fuel;

    /// <summary>Estimated Lua memory in use.</summary>
    public long MemoryBytes => _liveBytes + (ScanInterval - _allowance);

    private P8Coroutine _main = new();

    public P8Vm(P8Console console)
    {
        _console = console;
        InstallGlobals();
    }

    // ---- entry points for the console

    internal static P8Value Load(P8Proto main) => new() { Ref = new P8Closure(main, []), Type = P8Type.Function };

    /// <summary>Prepares a call; <see cref="Run"/> performs it.</summary>
    internal void Start(in P8Value function)
    {
        // Programs cannot hold on to the main thread, so every callback uses the same one.
        P8Coroutine main = _main;
        if (main.Stack.Length > 4096 || main.Status == P8CoroutineStatus.Dead) _main = main = new P8Coroutine();
        else Array.Clear(main.Stack);
        main.Status = P8CoroutineStatus.Running;
        main.Started = true;
        main.Depth = main.Top = 0;
        main.Stack[0] = function;
        _co = main;
        _entry = Entry.Start;
    }

    /// <summary>Continues after a flip or a finished print().</summary>
    internal void Resume() => _entry = Entry.Resume;

    /// <summary>Runs until the program returns or suspends, or <paramref name="budget"/> instructions have passed.</summary>
    internal P8Signal Run(int budget, out int used)
    {
        _fuel = _budget = budget;
        for (;;)
        {
            try
            {
                Entry entry = _entry;
                _entry = Entry.None;
                if (entry == Entry.Start) BeginCall(0, 0, 0, P8ReturnTo.Root);
                else if (entry == Entry.Resume) Finish(_co.PendingFunction, 0, _co.PendingWant, _co.PendingReturn);
                P8Signal signal = Loop();
                used = budget - _fuel;
                return signal;
            }
            catch (P8RuntimeException e)
            {
                _nativeDepth = 0;
                _cost = 0;
                // Raising an error is slow, so it costs accordingly.
                _fuel -= 2000;
                Unwind(e);
            }
        }
    }

    /// <summary>Runs a function to completion while the program itself is suspended, for menu items.</summary>
    internal P8Value Invoke(in P8Value function, in P8Value argument, int budget)
    {
        P8Coroutine program = _co;
        P8Signal pendingSignal = _signal;
        Entry pendingEntry = _entry;
        int fuel = _fuel;
        try
        {
            _co = new P8Coroutine { Status = P8CoroutineStatus.Running, Started = true };
            _co.Stack[0] = function;
            _co.Stack[1] = argument;
            _entry = Entry.None;
            _signal = P8Signal.None;
            _fuel = budget;
            for (bool begin = true;;)
            {
                try
                {
                    if (begin)
                    {
                        begin = false;
                        BeginCall(0, 1, 1, P8ReturnTo.Root);
                    }
                    P8Signal signal = Loop();
                    if (signal == P8Signal.Finished) return _co.Top > 0 ? _co.Stack[0] : default;
                    if (signal == P8Signal.Leave) return default;
                    if (signal == P8Signal.Budget) throw new P8RuntimeException("the menu item ran too long");
                    Finish(_co.PendingFunction, 0, _co.PendingWant, _co.PendingReturn);
                }
                catch (P8RuntimeException e) when (_fuel > 0)
                {
                    _nativeDepth = 0;
                    _cost = 0;
                    _fuel -= 2000;
                    Unwind(e);
                }
            }
        }
        finally
        {
            _co = program;
            _signal = pendingSignal;
            _entry = pendingEntry;
            _fuel = fuel;
        }
    }

    /// <summary>Hands an error to whoever resumed the failing coroutine, or rethrows it.</summary>
    private void Unwind(P8RuntimeException e)
    {
        P8Coroutine co = _co;
        P8Coroutine? resumer = co.Resumer;
        if (resumer == null)
        {
            ErrorLine = CurrentLine();
            throw e;
        }
        Kill(co);
        _co = resumer;
        resumer.Status = P8CoroutineStatus.Running;
        int at = resumer.PendingFunction;
        EnsureStack(resumer, at + 2 + StackMargin);
        resumer.Stack[at] = P8Value.Bool(false);
        resumer.Stack[at + 1] = e.Value;
        Finish(at, 2, resumer.PendingWant, resumer.PendingReturn);
    }

    private static void Kill(P8Coroutine co)
    {
        co.Status = P8CoroutineStatus.Dead;
        co.Resumer = null;
        co.Depth = 0;
        co.Stack = [];
        co.Frames = [];
    }

    private int CurrentLine()
    {
        P8Coroutine co = _co;
        for (int d = co.Depth - 1; d >= 0; d--)
        {
            ref P8Frame f = ref co.Frames[d];
            if (f.Closure == null) continue;
            int[] lines = f.Closure.Proto.Lines;
            return lines.Length == 0 ? 0 : lines[Math.Clamp(f.Pc - 1, 0, lines.Length - 1)];
        }
        return 0;
    }

    // ---- memory accounting

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Charge(int bytes)
    {
        if ((_allowance -= bytes) < 0) MeasureMemory();
    }

    private void MeasureMemory()
    {
        _scan.Start();
        _scan.Visit(Globals);
        _scan.Visit(_co);
        _console.VisitMemory(_scan);
        _scan.Finish();
        _liveBytes = _scan.Bytes;
        _allowance = ScanInterval;
        // The walk takes about as long as a few instructions per object.
        _cost += (int)Math.Min(100_000, _liveBytes / 32);
        if (_liveBytes > MaxMemory) throw new P8RuntimeException("out of memory");
    }

    private static void EnsureStack(P8Coroutine co, int size)
    {
        if (size <= co.Stack.Length) return;
        if (size > MaxStack) throw new P8RuntimeException("stack overflow");
        Array.Resize(ref co.Stack, Math.Max(size, co.Stack.Length * 2));
    }

    private static ref P8Frame PushFrame(P8Coroutine co)
    {
        if (co.Depth == co.Frames.Length)
        {
            if (co.Depth >= MaxFrames) throw new P8RuntimeException("stack overflow");
            Array.Resize(ref co.Frames, co.Depth * 2);
        }
        return ref co.Frames[co.Depth++];
    }

    // ---- calls

    /// <summary>
    /// Calls the value at a stack slot with the arguments above it. A Lua function gets a new frame;
    /// a built-in one runs now and its results are delivered.
    /// </summary>
    private void BeginCall(int function, int count, int want, P8ReturnTo returnTo)
    {
        P8Coroutine co = _co;
        for (int chain = 0; ; chain++)
        {
            ref P8Value f = ref co.Stack[function];
            switch (f.Type)
            {
                case P8Type.Function:
                    EnterClosure(co, Unsafe.As<P8Closure>(f.Ref!), function, count, want, returnTo);
                    return;
                case P8Type.Builtin:
                {
                    if (++_nativeDepth > 100) throw new P8RuntimeException("stack overflow");
                    _callWant = want;
                    _callReturn = returnTo;
                    int n = CallBuiltin(Unsafe.As<P8Builtin>(f.Ref!).Id, function, count);
                    if (n >= 0) Finish(function, n, want, returnTo);
                    _nativeDepth--;
                    return;
                }
                case P8Type.Iterator:
                    f.Type = Unsafe.As<P8Iterator>(f.Ref!).Next(out P8Value item) ? f.Type : P8Type.Nil;
                    if (f.Type != P8Type.Nil) f = item;
                    Finish(function, 1, want, returnTo);
                    return;
            }
            P8Value handler = f.Type == P8Type.Table && f.AsTable.Meta is { } meta ? meta.Get(P8Names.CallEvent) : default;
            if (handler.IsNil || chain > IndexChainLimit) throw CallError(co, function, f);
            EnsureStack(co, function + count + 2 + StackMargin);
            Array.Copy(co.Stack, function, co.Stack, function + 1, count + 1);
            co.Stack[function] = handler;
            count++;
        }
    }

    private static void EnterClosure(P8Coroutine co, P8Closure closure, int function, int count, int want, P8ReturnTo returnTo)
    {
        P8Proto proto = closure.Proto;
        int first = function + 1;
        int parameters = proto.ParameterCount;
        int start = proto.IsVararg ? first + count : first;
        EnsureStack(co, start + Math.Max(proto.StackSize, parameters) + StackMargin);
        P8Value[] stack = co.Stack;
        int varargs = 0;
        if (proto.IsVararg)
        {
            int given = Math.Min(count, parameters);
            for (int i = 0; i < given; i++) stack[start + i] = stack[first + i];
            for (int i = given; i < parameters; i++) stack[start + i] = default;
            varargs = Math.Max(0, count - parameters);
        }
        else for (int i = count; i < parameters; i++) stack[first + i] = default;
        ref P8Frame frame = ref PushFrame(co);
        frame.Closure = closure;
        frame.Pc = 0;
        frame.Base = start;
        frame.Function = function;
        frame.Want = want;
        frame.VarargCount = varargs;
        frame.Extra = 0;
        frame.ReturnTo = returnTo;
        frame.Native = P8Native.None;
    }

    private static P8RuntimeException CallError(P8Coroutine co, int function, in P8Value value)
    {
        string message = $"attempt to call a {value.TypeName} value";
        if (co.Depth == 0) return new P8RuntimeException(message);
        // Look back for the instruction that fetched the function.
        ref P8Frame frame = ref co.Frames[co.Depth - 1];
        if (frame.Closure == null) return new P8RuntimeException(message);
        P8Proto proto = frame.Closure.Proto;
        int register = function - frame.Base;
        for (int pc = frame.Pc - 2; pc >= 0; pc--)
        {
            ref P8Instruction i = ref proto.Code[pc];
            if (i.A != register || i.Op is P8Op.SetGlobal or P8Op.SetField or P8Op.SetIndex or P8Op.SetUp or P8Op.SetCell or P8Op.SetList || i.Op >= P8Op.Jump) continue;
            if (i.Op == P8Op.GetGlobal) message += $" (global '{proto.Constants[i.B].AsString}')";
            else if (i.Op == P8Op.Self) message += $" (method '{proto.Constants[i.C].AsString}')";
            break;
        }
        return new P8RuntimeException(message);
    }

    /// <summary>
    /// Delivers the <paramref name="count"/> results stored from <paramref name="function"/> upward to whatever made the call.
    /// </summary>
    private void Finish(int function, int count, int want, P8ReturnTo returnTo)
    {
        for (;;)
        {
            P8Coroutine co = _co;
            switch (returnTo)
            {
                case P8ReturnTo.Call:
                    if (want < 0) co.Top = function + count;
                    else for (int i = count; i < want; i++) co.Stack[function + i] = default;
                    return;
                case P8ReturnTo.Operation:
                    FinishOperation(co, ref co.Frames[co.Depth - 1], count > 0 ? co.Stack[function] : default);
                    return;
                case P8ReturnTo.Native:
                {
                    ref P8Frame native = ref co.Frames[co.Depth - 1];
                    if (native.Native != P8Native.ResolveText) return;
                    // The built-in function runs again, now with text as its first argument.
                    int slot = native.Function;
                    co.Stack[slot + 1] = count > 0 ? co.Stack[function] : default;
                    co.Depth--;
                    BeginCall(slot, native.Extra, native.Want, native.ReturnTo);
                    return;
                }
            }
            co.Top = function + count;
            P8Coroutine? resumer = co.Resumer;
            if (resumer == null)
            {
                _signal = P8Signal.Finished;
                return;
            }
            int at = resumer.PendingFunction;
            EnsureStack(resumer, at + count + 1 + StackMargin);
            resumer.Stack[at] = P8Value.Bool(true);
            Array.Copy(co.Stack, function, resumer.Stack, at + 1, count);
            Kill(co);
            resumer.Status = P8CoroutineStatus.Running;
            _co = resumer;
            (function, count, want, returnTo) = (at, count + 1, resumer.PendingWant, resumer.PendingReturn);
        }
    }

    /// <summary>Completes the instruction whose metamethod just returned.</summary>
    private static void FinishOperation(P8Coroutine co, ref P8Frame frame, in P8Value result)
    {
        ref P8Instruction i = ref frame.Closure!.Proto.Code[frame.Pc - 1];
        switch (i.Op)
        {
            case P8Op.SetField or P8Op.SetIndex or P8Op.SetGlobal: return;
            case P8Op.JumpLe or P8Op.JumpNotLe:
            {
                bool holds = result.IsTruthy != (frame.Extra == 1);
                frame.Extra = 0;
                if (holds == (i.Op == P8Op.JumpLe)) frame.Pc = i.D;
                return;
            }
            case P8Op.JumpEq or P8Op.JumpLt:
                if (result.IsTruthy) frame.Pc = i.D;
                return;
            case P8Op.JumpNe or P8Op.JumpNotLt:
                if (!result.IsTruthy) frame.Pc = i.D;
                return;
            case P8Op.Concat:
                // Extra operands are left, the last of which is this result; go on joining.
                co.Stack[frame.Base + i.B + frame.Extra - 1] = result;
                frame.Pc--;
                return;
            default:
                co.Stack[frame.Base + i.A] = result;
                return;
        }
    }

    /// <summary>Calls a metamethod on behalf of the current instruction.</summary>
    private void CallHandler(ref P8Frame frame, in P8Value handler, in P8Value a, in P8Value b)
    {
        P8Value h = handler, x = a, y = b;
        int at = frame.Base + frame.Closure!.Proto.StackSize;
        EnsureStack(_co, at + 4 + StackMargin);
        P8Value[] stack = _co.Stack;
        stack[at] = h;
        stack[at + 1] = x;
        stack[at + 2] = y;
        BeginCall(at, 2, 1, P8ReturnTo.Operation);
    }

    private P8Value Handler(in P8Value v, P8String name) =>
        v.Type == P8Type.Table && v.AsTable.Meta is { } meta ? meta.Get(name) : default;

    // ---- table access with metamethods

    /// <summary>Reads a field. False means <see cref="_handler"/> must be called with <see cref="_handlerSubject"/> and the key.</summary>
    private bool Lookup(in P8Value subject, in P8Value key, out P8Value result)
    {
        P8Value at = subject;
        for (int depth = 0; depth < IndexChainLimit; depth++)
        {
            if (at.Type != P8Type.Table)
            {
                if (at.Type != P8Type.String || depth > 0) throw new P8RuntimeException($"attempt to index a {at.TypeName} value");
                result = default;
                if (!key.IsNumber) return true;
                P8String s = at.AsString;
                int index = key.Raw >> 16;
                if (index < 0) index += s.Length + 1;
                if (index >= 1 && index <= s.Length) result = P8Value.String(P8String.FromChar(s.Bytes[index - 1]));
                return true;
            }
            P8Table t = at.AsTable;
            result = t.Get(key);
            if (!result.IsNil || t.Meta == null) return true;
            P8Value handler = t.Meta.Get(P8Names.Index, ref _hintIndex);
            if (handler.IsNil) return true;
            if (handler.IsFunction)
            {
                _handler = handler;
                _handlerSubject = at;
                return false;
            }
            at = handler;
        }
        throw new P8RuntimeException("the __index chain is too long");
    }

    /// <summary>Writes a field. False means <see cref="_handler"/> must be called with <see cref="_handlerSubject"/>, the key and the value.</summary>
    private bool Store(in P8Value subject, in P8Value key, in P8Value value)
    {
        P8Value at = subject;
        for (int depth = 0; depth < IndexChainLimit; depth++)
        {
            if (at.Type != P8Type.Table) throw new P8RuntimeException($"attempt to index a {at.TypeName} value");
            P8Table t = at.AsTable;
            P8Value handler = default;
            if (t.Meta != null && t.Get(key).IsNil) handler = t.Meta.Get(P8Names.NewIndex, ref _hintNewIndex);
            if (handler.IsNil)
            {
                if (key.IsNil)
                {
                    if (value.IsNil) return true;
                    throw new P8RuntimeException("table index is nil");
                }
                Charge(32);
                t.Set(key, value);
                return true;
            }
            if (handler.IsFunction)
            {
                _handler = handler;
                _handlerSubject = at;
                return false;
            }
            at = handler;
        }
        throw new P8RuntimeException("the __newindex chain is too long");
    }

    private void CallStoreHandler(ref P8Frame frame, in P8Value key, in P8Value value)
    {
        P8Value k = key, v = value;
        int at = frame.Base + frame.Closure!.Proto.StackSize;
        EnsureStack(_co, at + 4 + StackMargin);
        P8Value[] stack = _co.Stack;
        stack[at] = _handler;
        stack[at + 1] = _handlerSubject;
        stack[at + 2] = k;
        stack[at + 3] = v;
        BeginCall(at, 3, 0, P8ReturnTo.Operation);
    }

    // ---- operators

    /// <summary>The arithmetic and bitwise operators on numbers.</summary>
    internal static int Compute(P8Binary op, int a, int b) => op switch
    {
        P8Binary.Add => a + b,
        P8Binary.Sub => a - b,
        P8Binary.Mul => P8Fix.Mul(a, b),
        P8Binary.Div => P8Fix.Div(a, b),
        P8Binary.IDiv => P8Fix.IDiv(a, b),
        P8Binary.Mod => P8Fix.Mod(a, b),
        P8Binary.Pow => P8Fix.Pow(a, b),
        P8Binary.BOr => a | b,
        P8Binary.BAnd => a & b,
        P8Binary.BXor => a ^ b,
        P8Binary.Shl => P8Fix.Shl(a, b),
        P8Binary.Shr => P8Fix.Shr(a, b),
        P8Binary.Lshr => P8Fix.Lshr(a, b),
        P8Binary.Rotl => P8Fix.Rotl(a, b),
        _ => P8Fix.Rotr(a, b),
    };

    /// <summary>Numbers, and strings that spell one.</summary>
    private static bool Coerce(in P8Value v, out int raw)
    {
        raw = v.Raw;
        return v.Type == P8Type.Number || (v.Type == P8Type.String && P8Fix.TryParse(v.AsString.Span, out raw));
    }

    /// <summary>Every instruction whose operands are not the common case. True when it completed without a call.</summary>
    private bool Operate(P8Coroutine co, ref P8Frame frame, ref P8Instruction i)
    {
        P8Proto proto = frame.Closure!.Proto;
        P8Value a, b;
        switch (i.Op)
        {
            case P8Op.GetGlobal:
                a = P8Value.Table(Globals);
                return FinishLookup(co, ref frame, i.A, a, proto.Constants[i.B]);
            case P8Op.GetField:
                return FinishLookup(co, ref frame, i.A, Operand(co, ref frame, i.B), proto.Constants[i.C]);
            case P8Op.GetIndex:
                return FinishLookup(co, ref frame, i.A, Operand(co, ref frame, i.B), Operand(co, ref frame, i.C));
            case P8Op.Self:
                a = Operand(co, ref frame, i.B);
                co.Stack[frame.Base + i.A + 1] = a;
                return FinishLookup(co, ref frame, i.A, a, proto.Constants[i.C]);
            case P8Op.SetGlobal:
                return FinishStore(ref frame, P8Value.Table(Globals), proto.Constants[i.A], Operand(co, ref frame, i.B));
            case P8Op.SetField:
                return FinishStore(ref frame, co.Stack[frame.Base + i.A], proto.Constants[i.B], Operand(co, ref frame, i.C));
            case P8Op.SetIndex:
                return FinishStore(ref frame, co.Stack[frame.Base + i.A], Operand(co, ref frame, i.B), Operand(co, ref frame, i.C));
            case P8Op.Concat:
                return Join(co, ref frame, ref i);
            case P8Op.JumpEq or P8Op.JumpNe:
            {
                a = Operand(co, ref frame, i.A);
                b = Operand(co, ref frame, i.B);
                bool equal = P8Value.RawEquals(a, b);
                if (!equal && a.Type == P8Type.Table && b.Type == P8Type.Table)
                {
                    P8Value handler = Handler(a, P8Names.Eq);
                    if (handler.IsNil) handler = Handler(b, P8Names.Eq);
                    if (!handler.IsNil)
                    {
                        CallHandler(ref frame, handler, a, b);
                        return false;
                    }
                }
                if (equal == (i.Op == P8Op.JumpEq)) frame.Pc = i.D;
                return true;
            }
            case P8Op.JumpLt or P8Op.JumpNotLt or P8Op.JumpLe or P8Op.JumpNotLe:
            {
                a = Operand(co, ref frame, i.A);
                b = Operand(co, ref frame, i.B);
                bool orEqual = i.Op >= P8Op.JumpLe;
                if (a.Type == P8Type.String && b.Type == P8Type.String)
                {
                    _cost += Math.Min(a.AsString.Length, b.AsString.Length) >> 5;
                    int order = a.AsString.Span.SequenceCompareTo(b.AsString.Span);
                    bool holds = orEqual ? order <= 0 : order < 0;
                    if (holds == (i.Op is P8Op.JumpLt or P8Op.JumpLe)) frame.Pc = i.D;
                    return true;
                }
                P8String name = orEqual ? P8Names.Le : P8Names.Lt;
                P8Value handler = Handler(a, name);
                if (handler.IsNil) handler = Handler(b, name);
                if (handler.IsNil && orEqual)
                {
                    // Without __le, a <= b is not (b < a).
                    handler = Handler(b, P8Names.Lt);
                    if (handler.IsNil) handler = Handler(a, P8Names.Lt);
                    if (!handler.IsNil)
                    {
                        frame.Extra = 1;
                        CallHandler(ref frame, handler, b, a);
                        return false;
                    }
                }
                if (handler.IsNil) throw new P8RuntimeException($"attempt to compare {a.TypeName} with {b.TypeName}");
                CallHandler(ref frame, handler, a, b);
                return false;
            }
            case P8Op.Len:
            {
                a = Operand(co, ref frame, i.B);
                P8Value handler = Handler(a, P8Names.LenEvent);
                if (!handler.IsNil)
                {
                    CallHandler(ref frame, handler, a, a);
                    return false;
                }
                int length = a.Type == P8Type.Table ? a.AsTable.Length : a.Type == P8Type.String ? a.AsString.Length
                    : throw new P8RuntimeException($"attempt to get length of a {a.TypeName} value");
                co.Stack[frame.Base + i.A] = P8Value.Int(length);
                return true;
            }
            case P8Op.Neg or P8Op.BNot or P8Op.Peek or P8Op.Peek2 or P8Op.Peek4:
            {
                a = Operand(co, ref frame, i.B);
                if (Coerce(a, out int raw))
                {
                    co.Stack[frame.Base + i.A] = P8Value.Number(i.Op switch
                    {
                        P8Op.Neg => P8Fix.Neg(raw),
                        P8Op.BNot => ~raw,
                        P8Op.Peek => _console.Memory.Peek(raw >> 16) << 16,
                        P8Op.Peek2 => _console.Memory.Peek2(raw >> 16) << 16,
                        _ => _console.Memory.Peek4(raw >> 16),
                    });
                    return true;
                }
                P8Value handler = Handler(a, i.Op == P8Op.Neg ? P8Names.Unm : i.Op == P8Op.BNot ? P8Names.BNot : P8Names.Peek);
                if (handler.IsNil) throw new P8RuntimeException($"attempt to perform arithmetic on a {a.TypeName} value");
                CallHandler(ref frame, handler, a, a);
                return false;
            }
            default:
            {
                bool immediate = i.Op == P8Op.AddImmediate;
                P8Binary op = immediate ? (i.D == proto.Constants[i.C].Raw ? P8Binary.Add : P8Binary.Sub) : (P8Binary)(i.Op - P8Op.Add);
                a = Operand(co, ref frame, i.B);
                b = immediate ? proto.Constants[i.C] : Operand(co, ref frame, i.C);
                if (Coerce(a, out int x) & Coerce(b, out int y))
                {
                    co.Stack[frame.Base + i.A] = P8Value.Number(Compute(op, x, y));
                    return true;
                }
                P8Value handler = Handler(a, P8Names.Binary[(int)op]);
                if (handler.IsNil) handler = Handler(b, P8Names.Binary[(int)op]);
                if (handler.IsNil)
                    throw new P8RuntimeException($"attempt to perform arithmetic on a {(Coerce(a, out _) ? b : a).TypeName} value");
                CallHandler(ref frame, handler, a, b);
                return false;
            }
        }
    }

    private static P8Value Operand(P8Coroutine co, ref P8Frame frame, int x) => (x & P8Instruction.Constant) == 0
        ? co.Stack[frame.Base + x]
        : frame.Closure!.Proto.Constants[x & ~P8Instruction.Constant];

    private bool FinishLookup(P8Coroutine co, ref P8Frame frame, int register, in P8Value subject, in P8Value key)
    {
        if (Lookup(subject, key, out P8Value result))
        {
            co.Stack[frame.Base + register] = result;
            return true;
        }
        CallHandler(ref frame, _handler, _handlerSubject, key);
        return false;
    }

    private bool FinishStore(ref P8Frame frame, in P8Value subject, in P8Value key, in P8Value value)
    {
        if (Store(subject, key, value)) return true;
        CallStoreHandler(ref frame, key, value);
        return false;
    }

    private static bool IsText(in P8Value v) => v.Type is P8Type.String or P8Type.Number;

    /// <summary>Joins operands from the right. Text runs are joined at once; other values go through __concat.</summary>
    private bool Join(P8Coroutine co, ref P8Frame frame, ref P8Instruction i)
    {
        int count = frame.Extra > 0 ? frame.Extra : i.C;
        frame.Extra = 0;
        Span<P8Value> operands = co.Stack.AsSpan(frame.Base + i.B, count);
        while (count > 1)
        {
            int run = 0;
            while (run < count && IsText(operands[count - 1 - run])) run++;
            if (run >= 2)
            {
                operands[count - run] = P8Value.String(JoinText(operands.Slice(count - run, run)));
                count -= run - 1;
                continue;
            }
            P8Value a = operands[count - 2], b = operands[count - 1];
            P8Value handler = Handler(a, P8Names.Binary[(int)P8Binary.Concat]);
            if (handler.IsNil) handler = Handler(b, P8Names.Binary[(int)P8Binary.Concat]);
            if (handler.IsNil) throw new P8RuntimeException($"attempt to concatenate a {(IsText(b) ? a : b).TypeName} value");
            frame.Extra = count - 1;
            CallHandler(ref frame, handler, a, b);
            return false;
        }
        co.Stack[frame.Base + i.A] = operands[0];
        return true;
    }

    private P8String JoinText(ReadOnlySpan<P8Value> parts)
    {
        int length = 0;
        for (int k = 0; k < parts.Length; k++) length += parts[k].Type == P8Type.String ? parts[k].AsString.Length : P8Fix.MaxTextLength;
        if (length > MaxStringLength) throw new P8RuntimeException("out of memory");
        byte[] buffer = TextBuffer(length);
        int at = 0;
        foreach (ref readonly P8Value part in parts)
        {
            if (part.Type == P8Type.String)
            {
                part.AsString.Span.CopyTo(buffer.AsSpan(at));
                at += part.AsString.Length;
            }
            else at += P8Fix.Format(part.Raw, buffer.AsSpan(at));
        }
        return NewString(buffer.AsSpan(0, at));
    }

    private byte[] TextBuffer(int length)
    {
        if (_text.Length < length) _text = new byte[Math.Max(length, _text.Length * 2)];
        return _text;
    }

    private P8String NewString(ReadOnlySpan<byte> text)
    {
        if (text.Length > MaxStringLength) throw new P8RuntimeException("out of memory");
        Charge(text.Length + 32);
        _cost += text.Length >> 4; // includes hashing it later
        return P8String.From(text);
    }

    // ---- the interpreter

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ref P8Value Rk(ref P8Value registers, ref P8Value constants, int x) =>
        ref (x & P8Instruction.Constant) == 0 ? ref Unsafe.Add(ref registers, (nint)(uint)x) : ref Unsafe.Add(ref constants, (nint)(uint)(x & 0x7fff));

    private P8Signal Loop()
    {
        int fuel = _fuel;
        for (;;)
        {
            // A call, return or switch of coroutine happened: pick up whichever frame is on top now.
            if (_signal != P8Signal.None)
            {
                P8Signal signal = _signal;
                _signal = P8Signal.None;
                _fuel = fuel - _cost;
                _cost = 0;
                return signal;
            }
            fuel -= _cost;
            _cost = 0;
            _fuel = fuel;
            P8Coroutine co = _co;
            ref P8Frame frame = ref co.Frames[co.Depth - 1];
            if (frame.Native != P8Native.None)
            {
                if (--fuel < 0)
                {
                    _fuel = fuel;
                    return P8Signal.Budget;
                }
                StepForEach(co, ref frame);
                continue;
            }
            P8Closure closure = frame.Closure!;
            P8Proto proto = closure.Proto;
            ref P8Instruction code = ref MemoryMarshal.GetArrayDataReference(proto.Code);
            ref P8Value K = ref MemoryMarshal.GetArrayDataReference(proto.Constants);
            ref P8Value R = ref co.Stack[frame.Base];
            int pc = frame.Pc;
            for (;;)
            {
                if (--fuel < 0)
                {
                    frame.Pc = pc;
                    _fuel = fuel;
                    return P8Signal.Budget;
                }
                ref P8Instruction i = ref Unsafe.Add(ref code, pc++);
                // "continue" finishes an instruction; "break" sends it to the general path below.
                switch (i.Op)
                {
                    case P8Op.Move:
                        Unsafe.Add(ref R, (nint)i.A) = Unsafe.Add(ref R, (nint)i.B);
                        continue;
                    case P8Op.LoadK:
                        Unsafe.Add(ref R, (nint)i.A) = Unsafe.Add(ref K, (nint)i.B);
                        continue;
                    case P8Op.LoadNil:
                        for (int n = 0; n < i.B; n++) Unsafe.Add(ref R, (nint)(i.A + n)) = default;
                        continue;
                    case P8Op.LoadBool:
                        Unsafe.Add(ref R, (nint)i.A).SetBool(i.B != 0);
                        continue;
                    case P8Op.NewCell:
                    {
                        ref P8Value a = ref Unsafe.Add(ref R, (nint)i.A);
                        a = new P8Value { Ref = new P8Cell { Value = a } };
                        Charge(32);
                        continue;
                    }
                    case P8Op.GetCell:
                        Unsafe.Add(ref R, (nint)i.A) = Unsafe.As<P8Cell>(Unsafe.Add(ref R, (nint)i.B).Ref!).Value;
                        continue;
                    case P8Op.SetCell:
                        Unsafe.As<P8Cell>(Unsafe.Add(ref R, (nint)i.A).Ref!).Value = Rk(ref R, ref K, i.B);
                        continue;
                    case P8Op.GetUp:
                        Unsafe.Add(ref R, (nint)i.A) = closure.Captured[i.B].Value;
                        continue;
                    case P8Op.SetUp:
                        closure.Captured[i.A].Value = Rk(ref R, ref K, i.B);
                        continue;
                    case P8Op.GetGlobal:
                    {
                        ref readonly P8Value v = ref Globals.Get(Unsafe.As<P8String>(Unsafe.Add(ref K, (nint)i.B).Ref!), ref i.D);
                        if (v.Type == P8Type.Nil && Globals.Meta != null) break;
                        Unsafe.Add(ref R, (nint)i.A) = v;
                        continue;
                    }
                    case P8Op.SetGlobal:
                    {
                        P8String name = Unsafe.As<P8String>(Unsafe.Add(ref K, (nint)i.A).Ref!);
                        ref P8Value v = ref Rk(ref R, ref K, i.B);
                        if (Globals.TryReplace(name, v, i.D)) continue;
                        if (Globals.Meta != null) break;
                        Charge(32);
                        Globals.Set(name, v, ref i.D);
                        continue;
                    }
                    case P8Op.GetGlobals:
                        Unsafe.Add(ref R, (nint)i.A) = P8Value.Table(Globals);
                        continue;
                    case P8Op.GetField:
                    {
                        ref P8Value t = ref Rk(ref R, ref K, i.B);
                        if (t.Type != P8Type.Table) break;
                        P8Table table = t.AsTable;
                        ref readonly P8Value v = ref table.Get(Unsafe.As<P8String>(Unsafe.Add(ref K, (nint)i.C).Ref!), ref i.D);
                        if (v.Type == P8Type.Nil && table.Meta != null) break;
                        Unsafe.Add(ref R, (nint)i.A) = v;
                        continue;
                    }
                    case P8Op.SetField:
                    {
                        ref P8Value t = ref Unsafe.Add(ref R, (nint)i.A);
                        if (t.Type != P8Type.Table) break;
                        P8Table table = t.AsTable;
                        P8String name = Unsafe.As<P8String>(Unsafe.Add(ref K, (nint)i.B).Ref!);
                        ref P8Value v = ref Rk(ref R, ref K, i.C);
                        if (table.TryReplace(name, v, i.D)) continue;
                        if (table.Meta != null) break;
                        Charge(32);
                        table.Set(name, v, ref i.D);
                        continue;
                    }
                    case P8Op.GetIndex:
                    {
                        ref P8Value t = ref Rk(ref R, ref K, i.B);
                        if (t.Type != P8Type.Table) break;
                        P8Table table = t.AsTable;
                        ref readonly P8Value v = ref table.Get(Rk(ref R, ref K, i.C));
                        if (v.Type == P8Type.Nil && table.Meta != null) break;
                        Unsafe.Add(ref R, (nint)i.A) = v;
                        continue;
                    }
                    case P8Op.SetIndex:
                    {
                        ref P8Value t = ref Unsafe.Add(ref R, (nint)i.A);
                        if (t.Type != P8Type.Table) break;
                        P8Table table = t.AsTable;
                        ref P8Value k = ref Rk(ref R, ref K, i.B);
                        if (k.Type != P8Type.Number || !table.TryReplace(k.Raw, Rk(ref R, ref K, i.C)))
                        {
                            if (table.Meta != null || k.Type == P8Type.Nil) break;
                            Charge(32);
                            table.Set(k, Rk(ref R, ref K, i.C));
                        }
                        continue;
                    }
                    case P8Op.Self:
                    {
                        ref P8Value t = ref Rk(ref R, ref K, i.B);
                        if (t.Type != P8Type.Table) break;
                        P8Table table = t.AsTable;
                        ref readonly P8Value v = ref table.Get(Unsafe.As<P8String>(Unsafe.Add(ref K, (nint)i.C).Ref!), ref i.D);
                        if (v.Type == P8Type.Nil && table.Meta != null) break;
                        Unsafe.Add(ref R, (nint)i.A + 1) = t;
                        Unsafe.Add(ref R, (nint)i.A) = v;
                        continue;
                    }
                    case P8Op.NewTable:
                        frame.Pc = pc;
                        Charge(64 + 16 * i.B + 32 * i.C);
                        Unsafe.Add(ref R, (nint)i.A) = P8Value.Table(new P8Table(i.B, i.C));
                        continue;
                    case P8Op.SetList:
                    {
                        P8Table table = Unsafe.Add(ref R, (nint)i.A).AsTable;
                        int count = i.B != 0 ? i.B : co.Top - (frame.Base + i.A + 1);
                        frame.Pc = pc;
                        Charge(16 * count);
                        table.Store(i.D, co.Stack.AsSpan(frame.Base + i.A + 1, count));
                        fuel -= count >> 2;
                        continue;
                    }
                    case P8Op.Add:
                    {
                        ref P8Value a = ref Rk(ref R, ref K, i.B);
                        ref P8Value b = ref Rk(ref R, ref K, i.C);
                        if (a.Type != P8Type.Number || b.Type != P8Type.Number) break;
                        Unsafe.Add(ref R, (nint)i.A).SetNumber(a.Raw + b.Raw);
                        continue;
                    }
                    case P8Op.AddImmediate:
                    {
                        ref P8Value a = ref Rk(ref R, ref K, i.B);
                        if (a.Type != P8Type.Number) break;
                        Unsafe.Add(ref R, (nint)i.A).SetNumber(a.Raw + i.D);
                        continue;
                    }
                    case P8Op.Sub:
                    {
                        ref P8Value a = ref Rk(ref R, ref K, i.B);
                        ref P8Value b = ref Rk(ref R, ref K, i.C);
                        if (a.Type != P8Type.Number || b.Type != P8Type.Number) break;
                        Unsafe.Add(ref R, (nint)i.A).SetNumber(a.Raw - b.Raw);
                        continue;
                    }
                    case P8Op.Mul:
                    {
                        ref P8Value a = ref Rk(ref R, ref K, i.B);
                        ref P8Value b = ref Rk(ref R, ref K, i.C);
                        if (a.Type != P8Type.Number || b.Type != P8Type.Number) break;
                        Unsafe.Add(ref R, (nint)i.A).SetNumber(P8Fix.Mul(a.Raw, b.Raw));
                        continue;
                    }
                    case P8Op.Div:
                    {
                        ref P8Value a = ref Rk(ref R, ref K, i.B);
                        ref P8Value b = ref Rk(ref R, ref K, i.C);
                        if (a.Type != P8Type.Number || b.Type != P8Type.Number) break;
                        Unsafe.Add(ref R, (nint)i.A).SetNumber(P8Fix.Div(a.Raw, b.Raw));
                        continue;
                    }
                    case P8Op.IDiv or P8Op.Mod or P8Op.Pow or P8Op.BOr or P8Op.BAnd or P8Op.BXor
                        or P8Op.Shl or P8Op.Shr or P8Op.Lshr or P8Op.Rotl or P8Op.Rotr:
                    {
                        ref P8Value a = ref Rk(ref R, ref K, i.B);
                        ref P8Value b = ref Rk(ref R, ref K, i.C);
                        if (a.Type != P8Type.Number || b.Type != P8Type.Number) break;
                        Unsafe.Add(ref R, (nint)i.A).SetNumber(Compute((P8Binary)(i.Op - P8Op.Add), a.Raw, b.Raw));
                        continue;
                    }
                    case P8Op.Not:
                        Unsafe.Add(ref R, (nint)i.A).SetBool(!Rk(ref R, ref K, i.B).IsTruthy);
                        continue;
                    case P8Op.Neg:
                    {
                        ref P8Value a = ref Rk(ref R, ref K, i.B);
                        if (a.Type != P8Type.Number) break;
                        Unsafe.Add(ref R, (nint)i.A).SetNumber(-a.Raw);
                        continue;
                    }
                    case P8Op.Len:
                    {
                        ref P8Value a = ref Rk(ref R, ref K, i.B);
                        if (a.Type != P8Type.Table || a.AsTable.Meta != null) break;
                        Unsafe.Add(ref R, (nint)i.A).SetNumber(a.AsTable.Length << 16);
                        continue;
                    }
                    case P8Op.Jump:
                        pc = i.D;
                        continue;
                    case P8Op.JumpTrue:
                        if (Unsafe.Add(ref R, (nint)i.A).IsTruthy) pc = i.D;
                        continue;
                    case P8Op.JumpFalse:
                        if (!Unsafe.Add(ref R, (nint)i.A).IsTruthy) pc = i.D;
                        continue;
                    case P8Op.JumpEq:
                    {
                        ref P8Value a = ref Rk(ref R, ref K, i.A);
                        ref P8Value b = ref Rk(ref R, ref K, i.B);
                        if (a.Type != b.Type) continue;
                        if (a.Type == P8Type.Number ? a.Raw == b.Raw : P8Value.RawEquals(a, b)) pc = i.D;
                        else if (a.Type == P8Type.Table && (a.AsTable.Meta ?? b.AsTable.Meta) != null) break;
                        continue;
                    }
                    case P8Op.JumpNe:
                    {
                        ref P8Value a = ref Rk(ref R, ref K, i.A);
                        ref P8Value b = ref Rk(ref R, ref K, i.B);
                        if (a.Type == b.Type)
                        {
                            if (a.Type == P8Type.Number ? a.Raw == b.Raw : P8Value.RawEquals(a, b)) continue;
                            if (a.Type == P8Type.Table && (a.AsTable.Meta ?? b.AsTable.Meta) != null) break;
                        }
                        pc = i.D;
                        continue;
                    }
                    case P8Op.JumpLt:
                    {
                        ref P8Value a = ref Rk(ref R, ref K, i.A);
                        ref P8Value b = ref Rk(ref R, ref K, i.B);
                        if (a.Type != P8Type.Number || b.Type != P8Type.Number) break;
                        if (a.Raw < b.Raw) pc = i.D;
                        continue;
                    }
                    case P8Op.JumpNotLt:
                    {
                        ref P8Value a = ref Rk(ref R, ref K, i.A);
                        ref P8Value b = ref Rk(ref R, ref K, i.B);
                        if (a.Type != P8Type.Number || b.Type != P8Type.Number) break;
                        if (a.Raw >= b.Raw) pc = i.D;
                        continue;
                    }
                    case P8Op.JumpLe:
                    {
                        ref P8Value a = ref Rk(ref R, ref K, i.A);
                        ref P8Value b = ref Rk(ref R, ref K, i.B);
                        if (a.Type != P8Type.Number || b.Type != P8Type.Number) break;
                        if (a.Raw <= b.Raw) pc = i.D;
                        continue;
                    }
                    case P8Op.JumpNotLe:
                    {
                        ref P8Value a = ref Rk(ref R, ref K, i.A);
                        ref P8Value b = ref Rk(ref R, ref K, i.B);
                        if (a.Type != P8Type.Number || b.Type != P8Type.Number) break;
                        if (a.Raw > b.Raw) pc = i.D;
                        continue;
                    }
                    case P8Op.Call:
                    {
                        int function = frame.Base + i.A;
                        int count = i.B != 0 ? i.B - 1 : co.Top - function - 1;
                        int want = i.C - 1;
                        frame.Pc = pc;
                        ref P8Value f = ref Unsafe.Add(ref R, (nint)i.A);
                        if (f.Type == P8Type.Builtin)
                        {
                            _callWant = want;
                            _callReturn = P8ReturnTo.Call;
                            int n = CallBuiltin(Unsafe.As<P8Builtin>(f.Ref!).Id, function, count);
                            if (n < 0) goto Reload;
                            fuel -= _cost;
                            _cost = 0;
                            R = ref co.Stack[frame.Base];
                            if (want < 0) co.Top = function + n;
                            else for (; n < want; n++) Unsafe.Add(ref R, (nint)(i.A + n)) = default;
                            continue;
                        }
                        if (f.Type == P8Type.Function) EnterClosure(co, Unsafe.As<P8Closure>(f.Ref!), function, count, want, P8ReturnTo.Call);
                        else BeginCall(function, count, want, P8ReturnTo.Call);
                        goto Reload;
                    }
                    case P8Op.TailCall:
                    {
                        int function = frame.Base + i.A;
                        int count = i.B != 0 ? i.B - 1 : co.Top - function - 1;
                        frame.Pc = pc;
                        ref P8Value f = ref Unsafe.Add(ref R, (nint)i.A);
                        if (f.Type is not (P8Type.Function or P8Type.Builtin or P8Type.Table or P8Type.Iterator)) throw CallError(co, function, f);
                        Array.Copy(co.Stack, function, co.Stack, frame.Function, count + 1);
                        co.Depth--;
                        BeginCall(frame.Function, count, frame.Want, frame.ReturnTo);
                        goto Reload;
                    }
                    case P8Op.Return:
                    {
                        int first = frame.Base + i.A;
                        int count = i.B != 0 ? i.B - 1 : co.Top - first;
                        P8Value[] stack = co.Stack;
                        int to = frame.Function;
                        if (count == 1) stack[to] = stack[first];
                        else if (count > 0) Array.Copy(stack, first, stack, to, count);
                        co.Depth--;
                        int want = frame.Want;
                        if (frame.ReturnTo == P8ReturnTo.Call && want >= 0)
                            for (; count < want; count++) stack[to + count] = default;
                        else Finish(to, count, want, frame.ReturnTo);
                        goto Reload;
                    }
                    case P8Op.Vararg:
                    {
                        int have = frame.VarargCount;
                        int want = i.C != 0 ? i.C - 1 : have;
                        int from = frame.Function + 1 + proto.ParameterCount;
                        int to = frame.Base + i.A;
                        frame.Pc = pc;
                        EnsureStack(co, to + want + StackMargin);
                        R = ref co.Stack[frame.Base];
                        for (int n = 0; n < want; n++) co.Stack[to + n] = n < have ? co.Stack[from + n] : default;
                        co.Top = to + want;
                        fuel -= want >> 2;
                        continue;
                    }
                    case P8Op.Closure:
                    {
                        P8Proto nested = proto.Nested[i.B];
                        int[] sources = nested.Captures;
                        P8Cell[] cells = sources.Length == 0 ? [] : new P8Cell[sources.Length];
                        for (int n = 0; n < cells.Length; n++)
                            cells[n] = sources[n] < 0 ? Unsafe.As<P8Cell>(Unsafe.Add(ref R, (nint)~sources[n]).Ref!) : closure.Captured[sources[n]];
                        frame.Pc = pc;
                        Charge(48 + 8 * cells.Length);
                        Unsafe.Add(ref R, (nint)i.A) = new P8Value { Ref = new P8Closure(nested, cells), Type = P8Type.Function };
                        continue;
                    }
                    case P8Op.ForPrepare:
                    {
                        ref P8Value start = ref Unsafe.Add(ref R, (nint)i.A);
                        ref P8Value limit = ref Unsafe.Add(ref R, (nint)i.A + 1);
                        ref P8Value step = ref Unsafe.Add(ref R, (nint)i.A + 2);
                        frame.Pc = pc;
                        PrepareLoopValue(ref start, "initial");
                        PrepareLoopValue(ref limit, "limit");
                        PrepareLoopValue(ref step, "step");
                        if (step.Raw == 0) throw new P8RuntimeException("'for' step is zero");
                        if (step.Raw > 0 ? start.Raw > limit.Raw : start.Raw < limit.Raw) pc = i.D;
                        else Unsafe.Add(ref R, (nint)i.A + 3).SetNumber(start.Raw);
                        // A rising loop may start at the largest number but does not step onto it.
                        if (limit.Raw == int.MaxValue && step.Raw > 0) limit.Raw--;
                        continue;
                    }
                    case P8Op.ForLoop:
                    {
                        ref P8Value index = ref Unsafe.Add(ref R, (nint)i.A);
                        int step = Unsafe.Add(ref R, (nint)i.A + 2).Raw;
                        int limit = Unsafe.Add(ref R, (nint)i.A + 1).Raw;
                        long next = (long)index.Raw + step;
                        // Numbers wrap, but a loop that would run past the last one ends.
                        if (step > 0 ? next > limit : next < limit) continue;
                        index.Raw = (int)next;
                        Unsafe.Add(ref R, (nint)i.A + 3).SetNumber((int)next);
                        pc = i.D;
                        continue;
                    }
                    case P8Op.ForCall:
                    {
                        ref P8Value f = ref Unsafe.Add(ref R, (nint)i.A);
                        ref P8Value first = ref Unsafe.Add(ref R, (nint)i.A + 3);
                        if (f.Type == P8Type.Iterator)
                        {
                            if (Unsafe.As<P8Iterator>(f.Ref!).Next(out P8Value item)) first = item;
                            else first = default;
                            for (int n = 1; n < i.C; n++) Unsafe.Add(ref first, n) = default;
                            continue;
                        }
                        ref P8Value state = ref Unsafe.Add(ref R, (nint)i.A + 1);
                        if (f.Type == P8Type.Builtin && state.Type == P8Type.Table)
                        {
                            P8Function id = Unsafe.As<P8Builtin>(f.Ref!).Id;
                            if (id == P8Function.Next)
                            {
                                P8Value key = Unsafe.Add(ref R, (nint)i.A + 2);
                                frame.Pc = pc;
                                if (!state.AsTable.Next(ref key, out P8Value value, out bool known, ref i.D) && !known)
                                    throw new P8RuntimeException("invalid key to 'next'");
                                first = key;
                                if (i.C > 1) Unsafe.Add(ref first, 1) = value;
                                for (int n = 2; n < i.C; n++) Unsafe.Add(ref first, n) = default;
                                continue;
                            }
                            if (id == P8Function.INext && state.AsTable.Meta == null)
                            {
                                int next = Unsafe.Add(ref R, (nint)i.A + 2).Raw + P8Fix.One;
                                ref readonly P8Value value = ref state.AsTable.Get(next >> 16);
                                if (value.IsNil) first = default;
                                else
                                {
                                    first.SetNumber(next);
                                    if (i.C > 1) Unsafe.Add(ref first, 1) = value;
                                }
                                for (int n = 2; n < i.C; n++) Unsafe.Add(ref first, n) = default;
                                continue;
                            }
                        }
                        first = f;
                        Unsafe.Add(ref first, 1) = state;
                        Unsafe.Add(ref first, 2) = Unsafe.Add(ref R, (nint)i.A + 2);
                        frame.Pc = pc;
                        BeginCall(frame.Base + i.A + 3, 2, i.C, P8ReturnTo.Call);
                        goto Reload;
                    }
                    case P8Op.ForNext:
                    {
                        ref P8Value first = ref Unsafe.Add(ref R, (nint)i.A + 3);
                        if (first.Type == P8Type.Nil) continue;
                        Unsafe.Add(ref R, (nint)i.A + 2) = first;
                        pc = i.D;
                        continue;
                    }
                }
                frame.Pc = pc;
                if (!Operate(co, ref frame, ref i)) goto Reload;
                pc = frame.Pc;
                fuel -= 1 + _cost;
                _cost = 0;
            }
        Reload: ;
        }
    }

    private static void PrepareLoopValue(ref P8Value v, string what)
    {
        if (v.Type == P8Type.Number) return;
        if (!Coerce(v, out int raw)) throw new P8RuntimeException($"'for' {what} value must be a number");
        v = P8Value.Number(raw);
    }

    /// <summary>One turn of foreach(): slot 0 holds the iterator, slot 1 the function.</summary>
    private void StepForEach(P8Coroutine co, ref P8Frame frame)
    {
        int function = frame.Function;
        if (!Unsafe.As<P8Iterator>(co.Stack[function].Ref!).Next(out P8Value item))
        {
            co.Depth--;
            Finish(function, 0, frame.Want, frame.ReturnTo);
            return;
        }
        co.Stack[function + 2] = co.Stack[function + 1];
        co.Stack[function + 3] = item;
        BeginCall(function + 2, 1, 0, P8ReturnTo.Native);
    }

    private int BeginForEach(int function, P8Table table, in P8Value action)
    {
        P8Value body = action;
        P8Coroutine co = _co;
        EnsureStack(co, function + 4 + StackMargin);
        co.Stack[function] = new P8Value { Ref = new P8Iterator(table), Type = P8Type.Iterator };
        co.Stack[function + 1] = body;
        PushNative(co, P8Native.ForEach, function, 0);
        return -1;
    }

    private void PushNative(P8Coroutine co, P8Native kind, int function, int count)
    {
        ref P8Frame frame = ref PushFrame(co);
        frame.Closure = null;
        frame.Native = kind;
        frame.Function = function;
        frame.Base = function;
        frame.Extra = count;
        frame.Want = _callWant;
        frame.ReturnTo = _callReturn;
    }

    /// <summary>
    /// Replaces a table argument that has __tostring by its text, then calls the built-in function again.
    /// False when there is nothing to replace.
    /// </summary>
    private bool ResolveText(int function, int count)
    {
        if (count == 0) return false;
        P8Coroutine co = _co;
        P8Value subject = co.Stack[function + 1];
        P8Value handler = Handler(subject, P8Names.ToStringEvent);
        if (handler.IsNil) return false;
        PushNative(co, P8Native.ResolveText, function, count);
        int at = function + count + 1;
        EnsureStack(co, at + 2 + StackMargin);
        co.Stack[at] = handler;
        co.Stack[at + 1] = subject;
        BeginCall(at, 1, 1, P8ReturnTo.Native);
        return true;
    }

    /// <summary>Calls something else in place of the current built-in function, giving its results to the same caller.</summary>
    private int CallInstead(int function, in P8Value target, in P8Value argument)
    {
        P8Value f = target, a = argument;
        int want = _callWant;
        P8ReturnTo returnTo = _callReturn;
        _co.Stack[function] = f;
        _co.Stack[function + 1] = a;
        BeginCall(function, 1, want, returnTo);
        return -1;
    }

    // ---- coroutines

    private int Suspend(int function, P8Signal signal)
    {
        _co.PendingFunction = function;
        _co.PendingWant = _callWant;
        _co.PendingReturn = _callReturn;
        _signal = signal;
        return -1;
    }

    private int ResumeCoroutine(int function, int count)
    {
        P8Coroutine from = _co;
        P8Coroutine? to = count > 0 && from.Stack[function + 1].Type == P8Type.Thread ? Unsafe.As<P8Coroutine>(from.Stack[function + 1].Ref!) : null;
        if (to is not { Status: P8CoroutineStatus.Suspended })
        {
            P8String message = P8String.From(to == null ? "bad argument to coresume"
                : to.Status == P8CoroutineStatus.Dead ? "cannot resume dead coroutine" : "cannot resume running coroutine");
            from.Stack[function] = P8Value.Bool(false);
            from.Stack[function + 1] = P8Value.String(message);
            return 2;
        }
        from.PendingFunction = function;
        from.PendingWant = _callWant;
        from.PendingReturn = _callReturn;
        from.Status = P8CoroutineStatus.Normal;
        to.Resumer = from;
        to.Status = P8CoroutineStatus.Running;
        _co = to;
        int given = count - 1;
        int at = to.Started ? to.PendingFunction : 1;
        EnsureStack(to, at + given + StackMargin);
        Array.Copy(from.Stack, function + 2, to.Stack, at, given);
        if (to.Started) Finish(at, given, to.PendingWant, to.PendingReturn);
        else
        {
            to.Started = true;
            BeginCall(0, given, -1, P8ReturnTo.Root);
        }
        return -1;
    }

    private int Yield(int function, int count)
    {
        P8Coroutine from = _co;
        P8Coroutine? to = from.Resumer;
        if (to == null) throw new P8RuntimeException("attempt to yield outside a coroutine");
        from.PendingFunction = function;
        from.PendingWant = _callWant;
        from.PendingReturn = _callReturn;
        from.Status = P8CoroutineStatus.Suspended;
        from.Resumer = null;
        to.Status = P8CoroutineStatus.Running;
        int at = to.PendingFunction;
        EnsureStack(to, at + count + 1 + StackMargin);
        to.Stack[at] = P8Value.Bool(true);
        Array.Copy(from.Stack, function + 1, to.Stack, at + 1, count);
        _co = to;
        Finish(at, count + 1, to.PendingWant, to.PendingReturn);
        return -1;
    }
}
