namespace SMBMod.Pico8;

/// <summary>Turns a syntax tree into register-machine code.</summary>
internal sealed class P8Compiler
{
    private const int MaxRegisters = 4000;
    private const int FieldsPerFlush = 32;

    /// <summary>A jump target whose address may not be known yet.</summary>
    private sealed class Label
    {
        public int Position = -1;
        public List<int>? Waiting;
    }

    private sealed class Scope(Scope? outer)
    {
        public readonly Scope? Outer = outer;
        public Dictionary<P8String, int>? Labels;
        public List<(P8String Name, int At, int Line)>? Gotos;
    }

    private readonly List<P8Instruction> _code = [];
    private readonly List<int> _lines = [];
    private readonly List<P8Value> _constants = [];
    private readonly Dictionary<int, int> _numbers = [];
    private readonly Dictionary<P8String, int> _strings = new(ReferenceEqualityComparer.Instance);
    private readonly List<P8Proto> _nested = [];
    private int _nil = -1, _true = -1, _false = -1;
    private int _free;
    private int _size = 2;
    private int _line;
    private Scope? _scope;
    private Label? _break;

    private P8Compiler() { }

    public static P8Proto Compile(P8FunctionNode function) => new P8Compiler().Run(function);

    private P8Proto Run(P8FunctionNode function)
    {
        _line = function.Line;
        foreach (P8Local parameter in function.Parameters) parameter.Register = Reserve();
        foreach (P8Local parameter in function.Parameters) if (parameter.Captured) Emit(P8Op.NewCell, parameter.Register);
        CompileBlock(function.Body);
        _line = function.Body.EndLine;
        Emit(P8Op.Return, 0, 1);
        var captures = new int[function.Captures.Count];
        for (int i = 0; i < captures.Length; i++)
            captures[i] = function.CaptureSources[i] < 0 ? ~function.Captures[i].Register : function.CaptureSources[i];
        return new P8Proto
        {
            Code = [.. _code],
            Lines = [.. _lines],
            Constants = [.. _constants],
            Nested = [.. _nested],
            Captures = captures,
            ParameterCount = function.Parameters.Count,
            IsVararg = function.IsVararg,
            StackSize = _size + 1,
            Name = function.Name,
            Line = function.Line,
        };
    }

    // ---- emitting

    private int Emit(P8Op op, int a = 0, int b = 0, int c = 0, int d = 0)
    {
        _code.Add(new P8Instruction { Op = op, A = (ushort)a, B = (ushort)b, C = (ushort)c, D = d });
        _lines.Add(_line);
        return _code.Count - 1;
    }

    private int Reserve(int count = 1)
    {
        int first = _free;
        _free += count;
        if (_free > _size)
        {
            if (_free > MaxRegisters) throw new P8CartException("a function or expression needs too many registers", _line);
            _size = _free;
        }
        return first;
    }

    private void EmitJump(P8Op op, Label target, int a = 0, int b = 0)
    {
        int at = Emit(op, a, b, 0, target.Position);
        if (target.Position < 0) (target.Waiting ??= []).Add(at);
    }

    private void Place(Label label)
    {
        label.Position = _code.Count;
        if (label.Waiting != null) foreach (int at in label.Waiting) Patch(at, label.Position);
    }

    private void Patch(int at, int target)
    {
        P8Instruction i = _code[at];
        i.D = target;
        _code[at] = i;
    }

    private int AddConstant(P8Value value)
    {
        if (_constants.Count >= P8Instruction.Constant) throw new P8CartException("a function has too many constants", _line);
        _constants.Add(value);
        return _constants.Count - 1;
    }

    private int StringConstant(P8String s)
    {
        if (!_strings.TryGetValue(s, out int index)) _strings[s] = index = AddConstant(P8Value.String(s));
        return index;
    }

    private int ConstantOf(P8Expr e)
    {
        switch (e.Kind)
        {
            case P8ExprKind.Nil: return _nil >= 0 ? _nil : _nil = AddConstant(default);
            case P8ExprKind.True: return _true >= 0 ? _true : _true = AddConstant(P8Value.Bool(true));
            case P8ExprKind.False: return _false >= 0 ? _false : _false = AddConstant(P8Value.Bool(false));
            case P8ExprKind.String: return StringConstant(e.Text!);
            default:
                if (!_numbers.TryGetValue(e.Number, out int index)) _numbers[e.Number] = index = AddConstant(P8Value.Number(e.Number));
                return index;
        }
    }

    // ---- statements

    private void CompileBlock(P8Block block)
    {
        int free = _free;
        OpenScope();
        foreach (P8Stat stat in block.Statements) CompileStatement(stat);
        CloseScope();
        _free = free;
    }

    private void OpenScope() => _scope = new Scope(_scope);

    private void CloseScope()
    {
        Scope scope = _scope!;
        _scope = scope.Outer;
        if (scope.Gotos == null) return;
        foreach (var pending in scope.Gotos)
        {
            if (scope.Labels != null && scope.Labels.TryGetValue(pending.Name, out int target)) Patch(pending.At, target);
            else if (_scope != null) (_scope.Gotos ??= []).Add(pending);
            else throw new P8CartException($"no visible label '{pending.Name}' for goto", pending.Line);
        }
    }

    private void CompileStatement(P8Stat s)
    {
        _line = s.Line;
        int free = _free;
        switch (s.Kind)
        {
            case P8StatKind.Local:
                CompileList(s.Values!, s.Locals!.Count);
                for (int i = 0; i < s.Locals.Count; i++)
                {
                    s.Locals[i].Register = free + i;
                    if (s.Locals[i].Captured) Emit(P8Op.NewCell, free + i);
                }
                _free = free + s.Locals.Count;
                return;
            case P8StatKind.LocalFunction:
            {
                P8Local local = s.Locals![0];
                local.Register = Reserve();
                if (local.Captured)
                {
                    Emit(P8Op.LoadNil, local.Register, 1);
                    Emit(P8Op.NewCell, local.Register);
                    Emit(P8Op.SetCell, local.Register, ToNext(s.Values![0]));
                }
                else ToRegister(s.Values![0], local.Register);
                _free = local.Register + 1;
                return;
            }
            case P8StatKind.Assign: CompileAssign(s); break;
            case P8StatKind.Compound: CompileCompound(s); break;
            case P8StatKind.Expression: CompileCall(s.Values![0], 1); break;
            case P8StatKind.Do: CompileBlock(s.Body!); break;
            case P8StatKind.While:
            {
                // The condition sits after the body so that each turn costs one jump.
                var test = new Label();
                var body = new Label();
                Label? outer = _break;
                _break = new Label();
                bool forever = s.Condition!.Kind is P8ExprKind.True;
                if (!forever) EmitJump(P8Op.Jump, test);
                Place(body);
                CompileBlock(s.Body!);
                Place(test);
                _line = s.Line;
                if (forever) EmitJump(P8Op.Jump, body);
                else JumpIf(s.Condition, true, body);
                Place(_break);
                _break = outer;
                break;
            }
            case P8StatKind.Repeat:
            {
                var body = new Label();
                Label? outer = _break;
                _break = new Label();
                Place(body);
                OpenScope();
                foreach (P8Stat stat in s.Body!.Statements) CompileStatement(stat);
                _line = s.Condition!.Line;
                JumpIf(s.Condition, false, body);
                CloseScope();
                Place(_break);
                _break = outer;
                break;
            }
            case P8StatKind.If:
            {
                var end = new Label();
                for (int i = 0; i < s.Values!.Count; i++)
                {
                    var next = new Label();
                    _line = s.Values[i].Line;
                    JumpIf(s.Values[i], false, next);
                    CompileBlock(s.Blocks![i]);
                    if (i + 1 < s.Blocks.Count) EmitJump(P8Op.Jump, end);
                    Place(next);
                }
                if (s.Blocks!.Count > s.Values.Count) CompileBlock(s.Blocks[^1]);
                Place(end);
                break;
            }
            case P8StatKind.NumericFor: CompileNumericFor(s); break;
            case P8StatKind.GenericFor: CompileGenericFor(s); break;
            case P8StatKind.Return: CompileReturn(s.Values!); break;
            case P8StatKind.Break:
                if (_break == null) throw new P8CartException("break outside a loop", s.Line);
                EmitJump(P8Op.Jump, _break);
                break;
            case P8StatKind.Goto:
                (_scope!.Gotos ??= []).Add((s.Name!, Emit(P8Op.Jump), s.Line));
                break;
            case P8StatKind.Label:
                if (!(_scope!.Labels ??= new(ReferenceEqualityComparer.Instance)).TryAdd(s.Name!, _code.Count))
                    throw new P8CartException($"label '{s.Name}' already defined", s.Line);
                break;
        }
        _free = free;
    }

    private void CompileNumericFor(P8Stat s)
    {
        int control = _free;
        for (int i = 0; i < 2; i++) ToNext(s.Values![i]);
        if (s.Values!.Count > 2) ToNext(s.Values[2]);
        else Emit(P8Op.LoadK, Reserve(), ConstantOf(new P8Expr(P8ExprKind.Number, s.Line) { Number = P8Fix.One }));
        int variable = Reserve();
        Label? outer = _break;
        _break = new Label();
        EmitJump(P8Op.ForPrepare, _break, control);
        var body = new Label();
        Place(body);
        DeclareLoopVariables(s.Locals!, variable);
        CompileBlock(s.Body!);
        _line = s.Line;
        EmitJump(P8Op.ForLoop, body, control);
        Place(_break);
        _break = outer;
    }

    private void CompileGenericFor(P8Stat s)
    {
        int control = _free;
        CompileList(s.Values!, 3);
        _free = control + 3;
        // Iterators may return more values than the loop names; the call itself needs three slots.
        int variables = Reserve(Math.Max(3, s.Locals!.Count));
        _free = control + 3 + s.Locals.Count;
        Label? outer = _break;
        _break = new Label();
        var next = new Label();
        var body = new Label();
        EmitJump(P8Op.Jump, next);
        Place(body);
        DeclareLoopVariables(s.Locals, variables);
        CompileBlock(s.Body!);
        Place(next);
        _line = s.Line;
        Emit(P8Op.ForCall, control, 0, s.Locals.Count, -1);
        EmitJump(P8Op.ForNext, body, control);
        Place(_break);
        _break = outer;
    }

    private void DeclareLoopVariables(List<P8Local> locals, int first)
    {
        for (int i = 0; i < locals.Count; i++)
        {
            locals[i].Register = first + i;
            if (locals[i].Captured) Emit(P8Op.NewCell, first + i);
        }
    }

    private void CompileReturn(List<P8Expr> values)
    {
        if (values.Count == 1 && (values[0].Kind is P8ExprKind.Call or P8ExprKind.Method))
        {
            int function = PrepareCall(values[0], out int arguments);
            Emit(P8Op.TailCall, function, arguments);
            return;
        }
        if (values.Count == 1 && !values[0].IsMulti)
        {
            Emit(P8Op.Return, ToAnyRegister(values[0]), 2);
            return;
        }
        int first = _free;
        bool open = values.Count > 0 && values[^1].IsMulti;
        CompileList(values, open ? -1 : values.Count);
        Emit(P8Op.Return, first, open ? 0 : values.Count + 1);
    }

    private void CompileAssign(P8Stat s)
    {
        if (s.Targets!.Count == 1 && s.Values!.Count == 1)
        {
            P8Expr target = s.Targets[0];
            P8Expr value = s.Values[0];
            if (target.Kind == P8ExprKind.Local && !target.Local!.Captured)
            {
                // Only plain operations read everything before writing their result.
                if (value.IsConstant || (value.Kind == P8ExprKind.Binary && value.Binary <= P8Binary.Rotr)
                    || value.Kind is P8ExprKind.Unary or P8ExprKind.Index or P8ExprKind.Global or P8ExprKind.Local or P8ExprKind.Upvalue)
                    ToRegister(value, target.Local.Register);
                else Emit(P8Op.Move, target.Local.Register, ToNext(value));
                return;
            }
            (int table, int key) = PrepareTarget(target);
            Store(target, table, key, ToOperand(value));
            return;
        }
        var places = new (int Table, int Key)[s.Targets.Count];
        for (int i = 0; i < places.Length; i++) places[i] = PrepareTarget(s.Targets[i], true);
        int first = _free;
        CompileList(s.Values!, places.Length);
        for (int i = places.Length - 1; i >= 0; i--) Store(s.Targets[i], places[i].Table, places[i].Key, first + i);
    }

    private void CompileCompound(P8Stat s)
    {
        P8Expr target = s.Targets![0];
        P8Expr value = s.Values![0];
        if (target.Kind == P8ExprKind.Local && !target.Local!.Captured && s.Operator != P8Binary.Concat)
            EmitBinary(s.Operator, target.Local.Register, target.Local.Register, value);
        else
        {
            (int table, int key) = PrepareTarget(target);
            int result = Reserve();
            Load(target, table, key, result);
            if (s.Operator == P8Binary.Concat)
            {
                int count = 1 + ConcatOperands(value);
                Emit(P8Op.Concat, result, result, count);
            }
            else EmitBinary(s.Operator, result, result, value);
            Store(target, table, key, result);
        }
        for (int i = 1; i < s.Values.Count; i++) ToAnyRegister(s.Values[i]);
    }

    /// <summary>Evaluates the table and key of an assignment target once.</summary>
    private (int Table, int Key) PrepareTarget(P8Expr target, bool detach = false)
    {
        if (target.Kind != P8ExprKind.Index) return (0, 0);
        // In "a, t[a] = …" the parts must be read before any of the targets change.
        int table = detach ? ToNext(target.A!) : ToAnyRegister(target.A!);
        int key = target.B!.IsConstant ? ConstantOf(target.B) | P8Instruction.Constant : detach ? ToNext(target.B) : ToOperand(target.B);
        return (table, key);
    }

    private static bool IsField(P8Expr target) => target.B!.Kind == P8ExprKind.String;

    private void Load(P8Expr target, int table, int key, int result)
    {
        if (target.Kind != P8ExprKind.Index) ToRegister(target, result);
        else if (IsField(target)) Emit(P8Op.GetField, result, table, key & ~P8Instruction.Constant, -1);
        else Emit(P8Op.GetIndex, result, table, key);
    }

    private void Store(P8Expr target, int table, int key, int value)
    {
        _line = target.Line;
        switch (target.Kind)
        {
            case P8ExprKind.Local when target.Local!.Captured: Emit(P8Op.SetCell, target.Local.Register, value); break;
            case P8ExprKind.Local:
                if ((value & P8Instruction.Constant) != 0) Emit(P8Op.LoadK, target.Local!.Register, value & ~P8Instruction.Constant);
                else Emit(P8Op.Move, target.Local!.Register, value);
                break;
            case P8ExprKind.Upvalue: Emit(P8Op.SetUp, target.Number, value); break;
            case P8ExprKind.Global: Emit(P8Op.SetGlobal, StringConstant(target.Text!), value, 0, -1); break;
            default:
                if (IsField(target)) Emit(P8Op.SetField, table, key & ~P8Instruction.Constant, value, -1);
                else Emit(P8Op.SetIndex, table, key, value);
                break;
        }
    }

    // ---- expressions

    /// <summary>
    /// Evaluates a list into consecutive new registers, adjusted to <paramref name="wanted"/> values;
    /// -1 leaves the last value's results open.
    /// </summary>
    private void CompileList(List<P8Expr> values, int wanted)
    {
        int first = _free;
        for (int i = 0; i < values.Count; i++)
        {
            P8Expr e = values[i];
            bool last = i == values.Count - 1;
            if (last && e.IsMulti && (wanted < 0 || wanted > values.Count))
            {
                CompileMulti(e, wanted < 0 ? 0 : wanted - i + 1);
                if (wanted >= 0) SetFree(first + wanted);
                return;
            }
            if (wanted >= 0 && i >= wanted)
            {
                ToNext(e);
                _free = first + wanted;
            }
            else ToNext(e);
        }
        int missing = wanted - values.Count;
        if (missing > 0) Emit(P8Op.LoadNil, Reserve(missing), missing);
    }

    private void SetFree(int value)
    {
        _free = value;
        if (_free > _size) _size = _free;
        if (_free > MaxRegisters) throw new P8CartException("a function or expression needs too many registers", _line);
    }

    /// <summary><paramref name="results"/> is the count plus one, or 0 for all of them.</summary>
    private void CompileMulti(P8Expr e, int results)
    {
        if (e.Kind == P8ExprKind.Vararg) Emit(P8Op.Vararg, _free, 0, results);
        else CompileCall(e, results);
    }

    /// <summary>Register or constant holding the value; does not copy plain locals.</summary>
    private int ToOperand(P8Expr e) => e.IsConstant ? ConstantOf(e) | P8Instruction.Constant : ToAnyRegister(e);

    private int ToAnyRegister(P8Expr e)
    {
        while (e.Kind == P8ExprKind.Paren && !e.A!.IsMulti) e = e.A;
        return e.Kind == P8ExprKind.Local && !e.Local!.Captured ? e.Local.Register : ToNext(e);
    }

    /// <summary>Evaluates into the next free register and keeps it reserved.</summary>
    private int ToNext(P8Expr e)
    {
        while (e.Kind == P8ExprKind.Paren) e = e.A!;
        int target = _free;
        if (e.Kind is P8ExprKind.Call or P8ExprKind.Method) CompileCall(e, 2);
        else
        {
            Reserve();
            ToRegister(e, target);
        }
        _free = target + 1;
        return target;
    }

    private void ToRegister(P8Expr e, int target)
    {
        int free = _free;
        _line = e.Line;
        switch (e.Kind)
        {
            case P8ExprKind.Nil: Emit(P8Op.LoadNil, target, 1); break;
            case P8ExprKind.True: Emit(P8Op.LoadBool, target, 1); break;
            case P8ExprKind.False: Emit(P8Op.LoadBool, target); break;
            case P8ExprKind.Number or P8ExprKind.String: Emit(P8Op.LoadK, target, ConstantOf(e)); break;
            case P8ExprKind.Vararg: Emit(P8Op.Vararg, target, 0, 2); break;
            case P8ExprKind.Local:
                if (e.Local!.Captured) Emit(P8Op.GetCell, target, e.Local.Register);
                else if (e.Local.Register != target) Emit(P8Op.Move, target, e.Local.Register);
                break;
            case P8ExprKind.Upvalue: Emit(P8Op.GetUp, target, e.Number); break;
            case P8ExprKind.Global: Emit(P8Op.GetGlobal, target, StringConstant(e.Text!), 0, -1); break;
            case P8ExprKind.GlobalTable: Emit(P8Op.GetGlobals, target); break;
            case P8ExprKind.Index:
            {
                int table = ToOperand(e.A!);
                if (IsField(e))
                {
                    _line = e.Line;
                    Emit(P8Op.GetField, target, table, StringConstant(e.B!.Text!), -1);
                    break;
                }
                int key = ToOperand(e.B!);
                _line = e.Line;
                Emit(P8Op.GetIndex, target, table, key);
                break;
            }
            case P8ExprKind.Call or P8ExprKind.Method: Emit(P8Op.Move, target, ToNext(e)); break;
            case P8ExprKind.Paren: ToRegister(e.A!, target); break;
            case P8ExprKind.Function:
            {
                P8Proto proto = Compile(e.Function!);
                if (_nested.Count >= ushort.MaxValue) throw new P8CartException("too many functions", e.Line);
                _nested.Add(proto);
                Emit(P8Op.Closure, target, _nested.Count - 1);
                break;
            }
            case P8ExprKind.Table: CompileTable(e, target); break;
            case P8ExprKind.Unary:
                if (e.Unary == P8Unary.Not) BooleanToRegister(e, target);
                else
                {
                    int operand = ToOperand(e.A!);
                    _line = e.Line;
                    Emit((P8Op)((int)P8Op.Not + (int)e.Unary), target, operand);
                }
                break;
            case P8ExprKind.Binary: CompileBinary(e, target); break;
        }
        _free = free;
    }

    private void CompileBinary(P8Expr e, int target)
    {
        switch (e.Binary)
        {
            case P8Binary.And or P8Binary.Or: LogicToRegister(e, target); break;
            case >= P8Binary.Eq: BooleanToRegister(e, target); break;
            case P8Binary.Concat:
            {
                int first = _free;
                int count = ConcatOperands(e);
                _line = e.Line;
                Emit(P8Op.Concat, target, first, count);
                break;
            }
            default:
                EmitBinary(e.Binary, target, ToOperand(e.A!), e.B!, e.Line);
                break;
        }
    }

    /// <summary>a..(b..(c..d)) becomes one instruction over consecutive registers.</summary>
    private int ConcatOperands(P8Expr e)
    {
        int count = 0;
        while (e is { Kind: P8ExprKind.Binary, Binary: P8Binary.Concat } && count < 200)
        {
            ToNext(e.A!);
            count++;
            e = e.B!;
        }
        ToNext(e);
        return count + 1;
    }

    private void EmitBinary(P8Binary op, int target, int left, P8Expr right, int line = 0)
    {
        if (right.Kind == P8ExprKind.Number && (op is P8Binary.Add or P8Binary.Sub))
        {
            if (line > 0) _line = line;
            // C keeps the constant so that metamethods and errors see the original operation.
            Emit(P8Op.AddImmediate, target, left, ConstantOf(right), op == P8Binary.Add ? right.Number : P8Fix.Neg(right.Number));
            return;
        }
        int operand = ToOperand(right);
        if (line > 0) _line = line;
        Emit((P8Op)((int)P8Op.Add + (int)op), target, left, operand);
    }

    private void BooleanToRegister(P8Expr e, int target)
    {
        var isTrue = new Label();
        var end = new Label();
        JumpIf(e, true, isTrue);
        Emit(P8Op.LoadBool, target);
        EmitJump(P8Op.Jump, end);
        Place(isTrue);
        Emit(P8Op.LoadBool, target, 1);
        Place(end);
    }

    /// <summary>True when the value itself is always true or false, so jumps can stand in for it.</summary>
    private static bool IsBoolean(P8Expr e) => e.Kind switch
    {
        P8ExprKind.True or P8ExprKind.False => true,
        P8ExprKind.Unary => e.Unary == P8Unary.Not,
        P8ExprKind.Binary => e.Binary is >= P8Binary.Eq and <= P8Binary.Ge
            || (e.Binary is P8Binary.And or P8Binary.Or && IsBoolean(e.A!) && IsBoolean(e.B!)),
        P8ExprKind.Paren => IsBoolean(e.A!),
        _ => false,
    };

    private void LogicToRegister(P8Expr e, int target)
    {
        P8Expr a = e.A!, b = e.B!;
        while (a.Kind == P8ExprKind.Paren) a = a.A!;
        var end = new Label();
        if (e.Binary == P8Binary.And)
        {
            if (IsBoolean(a))
            {
                var isFalse = new Label();
                JumpIf(a, false, isFalse);
                ToRegister(b, target);
                EmitJump(P8Op.Jump, end);
                Place(isFalse);
                Emit(P8Op.LoadBool, target);
            }
            else
            {
                ToRegister(a, target);
                EmitJump(P8Op.JumpFalse, end, target);
                ToRegister(b, target);
            }
        }
        else if (a is { Kind: P8ExprKind.Binary, Binary: P8Binary.And })
        {
            // "p and q or b": when p fails its value does not matter.
            var otherwise = new Label();
            JumpIf(a.A!, false, otherwise);
            ToRegister(a.B!, target);
            if (a.B!.Kind is P8ExprKind.Number or P8ExprKind.String or P8ExprKind.True or P8ExprKind.Table or P8ExprKind.Function) EmitJump(P8Op.Jump, end);
            else EmitJump(P8Op.JumpTrue, end, target);
            Place(otherwise);
            ToRegister(b, target);
        }
        else
        {
            ToRegister(a, target);
            EmitJump(P8Op.JumpTrue, end, target);
            ToRegister(b, target);
        }
        Place(end);
    }

    /// <summary>Jumps when the truth of <paramref name="e"/> equals <paramref name="sense"/>, else falls through.</summary>
    private void JumpIf(P8Expr e, bool sense, Label target)
    {
        while (e.Kind == P8ExprKind.Paren) e = e.A!;
        int free = _free;
        switch (e.Kind)
        {
            case P8ExprKind.Nil or P8ExprKind.False:
                if (!sense) EmitJump(P8Op.Jump, target);
                return;
            case P8ExprKind.True or P8ExprKind.Number or P8ExprKind.String:
                if (sense) EmitJump(P8Op.Jump, target);
                return;
            case P8ExprKind.Unary when e.Unary == P8Unary.Not:
                JumpIf(e.A!, !sense, target);
                return;
            case P8ExprKind.Binary when e.Binary is P8Binary.And or P8Binary.Or:
                if (e.Binary == P8Binary.And == sense)
                {
                    // One side can still decide against jumping.
                    var skip = new Label();
                    JumpIf(e.A!, !sense, skip);
                    JumpIf(e.B!, sense, target);
                    Place(skip);
                }
                else
                {
                    JumpIf(e.A!, sense, target);
                    JumpIf(e.B!, sense, target);
                }
                return;
            case P8ExprKind.Binary when e.Binary >= P8Binary.Eq:
            {
                int a = ToOperand(e.A!), b = ToOperand(e.B!);
                _line = e.Line;
                if (e.Binary is P8Binary.Gt or P8Binary.Ge) (a, b) = (b, a);
                P8Op op = e.Binary switch
                {
                    P8Binary.Eq => sense ? P8Op.JumpEq : P8Op.JumpNe,
                    P8Binary.Ne => sense ? P8Op.JumpNe : P8Op.JumpEq,
                    P8Binary.Lt or P8Binary.Gt => sense ? P8Op.JumpLt : P8Op.JumpNotLt,
                    _ => sense ? P8Op.JumpLe : P8Op.JumpNotLe,
                };
                EmitJump(op, target, a, b);
                break;
            }
            default:
                EmitJump(sense ? P8Op.JumpTrue : P8Op.JumpFalse, target, ToAnyRegister(e));
                break;
        }
        _free = free;
    }

    private void CompileTable(P8Expr e, int target)
    {
        List<P8Expr> values = e.List!;
        List<P8Expr?> keys = e.Keys!;
        int items = 0;
        foreach (P8Expr? key in keys) if (key == null) items++;
        // The table is built in a fresh register: its values may refer to the variable being assigned.
        int free = _free;
        int table = Reserve();
        Emit(P8Op.NewTable, table, Math.Min(items, 0xffff), Math.Min(keys.Count - items, 0xffff));
        int stored = 0, pending = 0;
        for (int i = 0; i < values.Count; i++)
        {
            if (keys[i] is { } key)
            {
                // Pending values occupy the registers right after the table, so named ones go above them.
                int above = _free;
                int k = ToOperand(key);
                int v = ToOperand(values[i]);
                _line = values[i].Line;
                if (key.Kind == P8ExprKind.String) Emit(P8Op.SetField, table, k & ~P8Instruction.Constant, v, -1);
                else Emit(P8Op.SetIndex, table, k, v);
                _free = above;
                continue;
            }
            if (i == values.Count - 1 && values[i].IsMulti)
            {
                CompileMulti(values[i], 0);
                Emit(P8Op.SetList, table, 0, 0, stored);
                pending = 0;
                break;
            }
            ToNext(values[i]);
            if (++pending < FieldsPerFlush) continue;
            Emit(P8Op.SetList, table, pending, 0, stored);
            stored += pending;
            pending = 0;
            _free = table + 1;
        }
        if (pending > 0) Emit(P8Op.SetList, table, pending, 0, stored);
        if (table != target) Emit(P8Op.Move, target, table);
        _free = free;
    }

    /// <summary>Places the function and its arguments; returns the function's register.</summary>
    private int PrepareCall(P8Expr e, out int arguments)
    {
        int function;
        int fixedCount = e.List!.Count;
        if (e.Kind == P8ExprKind.Method)
        {
            function = _free;
            int self = ToOperand(e.A!);
            _free = function;
            Reserve(2);
            _line = e.Line;
            Emit(P8Op.Self, function, self, StringConstant(e.Text!), -1);
            fixedCount++;
        }
        else function = ToNext(e.A!);
        bool open = e.List.Count > 0 && e.List[^1].IsMulti;
        CompileList(e.List, open ? -1 : e.List.Count);
        arguments = open ? 0 : fixedCount + 1;
        _line = e.Line;
        return function;
    }

    private void CompileCall(P8Expr e, int results)
    {
        int free = _free;
        int function = PrepareCall(e, out int arguments);
        Emit(P8Op.Call, function, arguments, results);
        // Room for the results the caller asked for.
        SetFree(free + Math.Max(1, results));
        _free = free;
    }
}
