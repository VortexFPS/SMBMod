namespace SMBMod.Pico8;

/// <summary>Builds the syntax tree of a PICO-8 program and resolves every name.</summary>
internal sealed class P8Parser
{
    private const int MaxNesting = 190;
    private const int MaxSpine = 1000;
    private const int NoLimit = int.MaxValue;

    private readonly P8Lexer _lexer;
    private readonly P8Token[] _tokens;
    private int _at;
    private int _previousLine = 1;
    /// <summary>Last source line a one-line if/while/? may use.</summary>
    private int _lineLimit = NoLimit;
    private int _nesting;
    private P8FunctionNode _function = null!;
    private readonly P8String _env;
    private readonly P8String _self;
    private readonly P8String _print;

    public P8Parser(P8Lexer lexer, P8Token[] tokens)
    {
        _lexer = lexer;
        _tokens = tokens;
        _env = lexer.Intern(P8String.From("_ENV"));
        _self = lexer.Intern(P8String.From("self"));
        _print = lexer.Intern(P8String.From("print"));
    }

    private P8Tok Kind => _tokens[_at].Kind;
    private int Line => _tokens[_at].Line;

    private P8CartException Error(string message, int line = 0) => new(message, line > 0 ? line : Line);

    private void Advance()
    {
        _previousLine = _tokens[_at].EndLine;
        if (Kind != P8Tok.Eof) _at++;
    }

    private bool Accept(P8Tok kind)
    {
        if (Kind != kind) return false;
        Advance();
        return true;
    }

    private void Expect(P8Tok kind)
    {
        if (!Accept(kind)) throw Error($"{P8Lexer.Describe(kind)} expected near {P8Lexer.Describe(_tokens[_at])}");
    }

    private P8String ExpectName()
    {
        if (Kind != P8Tok.Name) throw Error($"a name expected near {P8Lexer.Describe(_tokens[_at])}");
        P8String name = _tokens[_at].Text!;
        Advance();
        return name;
    }

    private void Enter()
    {
        if (++_nesting > MaxNesting) throw Error("the program is nested too deeply");
    }

    public P8FunctionNode Run()
    {
        var main = new P8FunctionNode { Name = "main chunk", IsVararg = true };
        _function = main;
        // "_ENV = x" changes where globals live from then on, so the program gets a real variable for it.
        P8Local? env = null;
        if (AssignsEnvironment())
        {
            env = new P8Local(_env);
            main.Active.Add(env);
        }
        main.Body = ParseBlock();
        if (Kind != P8Tok.Eof) throw Error($"unexpected {P8Lexer.Describe(_tokens[_at])}");
        if (env != null)
        {
            var declare = new P8Stat(P8StatKind.Local, 1) { Locals = [env], Values = [new P8Expr(P8ExprKind.GlobalTable, 1)] };
            main.Body.Statements.Insert(0, declare);
        }
        return main;
    }

    private bool AssignsEnvironment()
    {
        for (int i = 0; i + 1 < _tokens.Length; i++)
        {
            if (_tokens[i].Kind != P8Tok.Name || !ReferenceEquals(_tokens[i].Text, _env) || _tokens[i + 1].Kind != P8Tok.Assign) continue;
            if (i == 0 || _tokens[i - 1].Kind is not (P8Tok.Local or P8Tok.LBrace or P8Tok.Dot or P8Tok.For)) return true;
        }
        return false;
    }

    // ---- names

    private P8Local Declare(P8String name)
    {
        if (_function.Active.Count >= 200) throw Error("too many local variables");
        var local = new P8Local(name);
        _function.Active.Add(local);
        return local;
    }

    private static P8Local? FindActive(P8FunctionNode function, P8String name)
    {
        for (int i = function.Active.Count - 1; i >= 0; i--)
            if (ReferenceEquals(function.Active[i].Name, name)) return function.Active[i];
        return null;
    }

    private int Capture(P8FunctionNode function, P8Local local, P8FunctionNode owner)
    {
        int known = function.Captures.IndexOf(local);
        if (known >= 0) return known;
        int source = function.Parent == owner ? -1 : Capture(function.Parent!, local, owner);
        if (function.Captures.Count >= 255) throw Error("too many captured variables");
        function.Captures.Add(local);
        function.CaptureSources.Add(source);
        local.Captured = true;
        return function.Captures.Count - 1;
    }

    private P8Expr? ResolveVariable(P8String name, int line)
    {
        for (P8FunctionNode? f = _function; f != null; f = f.Parent)
        {
            P8Local? local = FindActive(f, name);
            if (local == null) continue;
            if (f == _function) return new P8Expr(P8ExprKind.Local, line) { Local = local };
            return new P8Expr(P8ExprKind.Upvalue, line) { Number = Capture(_function, local, f), Text = name };
        }
        return null;
    }

    private P8Expr Resolve(P8String name, int line)
    {
        P8Expr? variable = ResolveVariable(name, line);
        if (variable != null) return variable;
        if (ReferenceEquals(name, _env)) return new P8Expr(P8ExprKind.GlobalTable, line);
        P8Expr? environment = ResolveVariable(_env, line);
        return environment != null
            ? new P8Expr(P8ExprKind.Index, line) { A = environment, B = StringExpr(name, line) }
            : new P8Expr(P8ExprKind.Global, line) { Text = name };
    }

    private static P8Expr StringExpr(P8String text, int line) => new(P8ExprKind.String, line) { Text = text };

    // ---- statements

    private bool AtBlockEnd => Kind is P8Tok.Eof or P8Tok.End or P8Tok.Else or P8Tok.ElseIf or P8Tok.Until || PastLimit;

    /// <summary>On a one-line block, whether the next token belongs to what follows the block.</summary>
    private bool PastLimit => Line > _lineLimit && Line > _previousLine;

    private P8Block ParseBlock()
    {
        int visible = _function.Active.Count;
        P8Block block = ParseOpenBlock();
        CloseScope(visible);
        return block;
    }

    private void CloseScope(int visible) => _function.Active.RemoveRange(visible, _function.Active.Count - visible);

    /// <summary>Statements whose locals stay visible, for the condition of repeat.</summary>
    private P8Block ParseOpenBlock()
    {
        Enter();
        var block = new P8Block();
        while (!AtBlockEnd)
        {
            if (Kind == P8Tok.Return)
            {
                block.Statements.Add(ParseReturn());
                break;
            }
            ParseStatement(block.Statements);
            // A statement that began on a one-line block's line may run on; what follows it still belongs to that block.
            if (_lineLimit != NoLimit && _previousLine > _lineLimit) _lineLimit = _previousLine;
        }
        block.EndLine = Line;
        _nesting--;
        return block;
    }

    private P8Block ParseLineBlock(int line)
    {
        int saved = _lineLimit;
        _lineLimit = line;
        P8Block block = ParseBlock();
        // Only an enclosing one-line block needs to know how far this one ran.
        _lineLimit = saved == NoLimit ? NoLimit : Math.Max(saved, _lineLimit);
        return block;
    }

    private P8Block ParseFullBlock()
    {
        int saved = _lineLimit;
        _lineLimit = NoLimit;
        P8Block block = ParseBlock();
        _lineLimit = saved;
        return block;
    }

    private P8Stat ParseReturn()
    {
        var stat = new P8Stat(P8StatKind.Return, Line) { Values = [] };
        Advance();
        if (!AtBlockEnd && Kind != P8Tok.Semicolon) ParseExpressions(stat.Values);
        while (!PastLimit && Accept(P8Tok.Semicolon)) { }
        return stat;
    }

    private void ParseStatement(List<P8Stat> output)
    {
        int line = Line;
        switch (Kind)
        {
            case P8Tok.Semicolon:
                Advance();
                return;
            case P8Tok.If:
                output.Add(ParseIf());
                return;
            case P8Tok.While:
            {
                var stat = new P8Stat(P8StatKind.While, line);
                Advance();
                bool bracketed = StartsBracketed;
                stat.Condition = ParseExpression();
                if (!Accept(P8Tok.Do) && bracketed && Line == _previousLine) stat.Body = ParseLineBlock(_previousLine);
                else
                {
                    if (_tokens[_at - 1].Kind != P8Tok.Do) Expect(P8Tok.Do);
                    stat.Body = ParseFullBlock();
                    Expect(P8Tok.End);
                }
                output.Add(stat);
                return;
            }
            case P8Tok.Do:
            {
                Advance();
                var stat = new P8Stat(P8StatKind.Do, line) { Body = ParseFullBlock() };
                Expect(P8Tok.End);
                output.Add(stat);
                return;
            }
            case P8Tok.For:
                output.Add(ParseFor());
                return;
            case P8Tok.Repeat:
            {
                Advance();
                int saved = _lineLimit;
                _lineLimit = NoLimit;
                int visible = _function.Active.Count;
                var stat = new P8Stat(P8StatKind.Repeat, line) { Body = ParseOpenBlock() };
                Expect(P8Tok.Until);
                stat.Condition = ParseExpression();
                CloseScope(visible);
                _lineLimit = saved;
                output.Add(stat);
                return;
            }
            case P8Tok.Function:
                output.Add(ParseFunctionStatement());
                return;
            case P8Tok.Local:
                Advance();
                if (Accept(P8Tok.Function))
                {
                    P8String name = ExpectName();
                    P8Local local = Declare(name);
                    output.Add(new P8Stat(P8StatKind.LocalFunction, line) { Locals = [local], Values = [ParseFunction(false, name.ToString(), line)] });
                    return;
                }
                output.Add(ParseLocal(line));
                return;
            case P8Tok.DoubleColon:
            {
                Advance();
                var stat = new P8Stat(P8StatKind.Label, line) { Name = ExpectName() };
                Expect(P8Tok.DoubleColon);
                output.Add(stat);
                return;
            }
            case P8Tok.Break:
                Advance();
                output.Add(new P8Stat(P8StatKind.Break, line));
                return;
            case P8Tok.Goto:
                Advance();
                output.Add(new P8Stat(P8StatKind.Goto, line) { Name = ExpectName() });
                return;
            case P8Tok.Question:
                output.Add(new P8Stat(P8StatKind.Expression, line) { Values = [ParsePrint()] });
                return;
            default:
                ParseExpressionStatement(output);
                return;
        }
    }

    private bool StartsBracketed =>
        Kind == P8Tok.LParen || (Kind == P8Tok.Not && _tokens[Math.Min(_at + 1, _tokens.Length - 1)].Kind == P8Tok.LParen);

    private P8Stat ParseIf()
    {
        var stat = new P8Stat(P8StatKind.If, Line) { Values = [], Blocks = [] };
        do
        {
            Advance(); // if or elseif
            bool bracketed = StartsBracketed;
            stat.Values.Add(ParseExpression());
            if (Kind is not (P8Tok.Then or P8Tok.Do) && bracketed && stat.Blocks.Count == 0 && Line == _previousLine)
            {
                int line = _previousLine;
                stat.Blocks.Add(ParseLineBlock(line));
                if (Kind == P8Tok.Else && Line == Math.Max(line, _previousLine))
                {
                    Advance();
                    stat.Blocks.Add(ParseLineBlock(_previousLine));
                }
                return stat;
            }
            if (!Accept(P8Tok.Do)) Expect(P8Tok.Then);
            stat.Blocks.Add(ParseFullBlock());
        }
        while (Kind == P8Tok.ElseIf);
        if (Accept(P8Tok.Else)) stat.Blocks.Add(ParseFullBlock());
        Expect(P8Tok.End);
        return stat;
    }

    private P8Stat ParseFor()
    {
        int line = Line;
        Advance();
        P8String first = ExpectName();
        P8Stat stat;
        int visible = _function.Active.Count;
        if (Accept(P8Tok.Assign))
        {
            stat = new P8Stat(P8StatKind.NumericFor, line) { Values = [ParseExpression()], Locals = [] };
            Expect(P8Tok.Comma);
            stat.Values.Add(ParseExpression());
            if (Accept(P8Tok.Comma)) stat.Values.Add(ParseExpression());
            Expect(P8Tok.Do);
            stat.Locals.Add(Declare(first));
        }
        else
        {
            var names = new List<P8String> { first };
            while (Accept(P8Tok.Comma)) names.Add(ExpectName());
            Expect(P8Tok.In);
            stat = new P8Stat(P8StatKind.GenericFor, line) { Values = [], Locals = [] };
            ParseExpressions(stat.Values);
            Expect(P8Tok.Do);
            foreach (P8String name in names) stat.Locals.Add(Declare(name));
        }
        stat.Body = ParseFullBlock();
        Expect(P8Tok.End);
        CloseScope(visible);
        return stat;
    }

    private P8Stat ParseLocal(int line)
    {
        var names = new List<P8String>();
        do names.Add(ExpectName()); while (Accept(P8Tok.Comma));
        var stat = new P8Stat(P8StatKind.Local, line) { Values = [], Locals = [] };
        if (Accept(P8Tok.Assign)) ParseExpressions(stat.Values);
        foreach (P8String name in names) stat.Locals.Add(Declare(name));
        return stat;
    }

    private P8Stat ParseFunctionStatement()
    {
        int line = Line;
        Advance();
        P8String part = ExpectName();
        string name = part.ToString();
        P8Expr target = Resolve(part, line);
        bool method = false;
        while (Kind is P8Tok.Dot or P8Tok.Colon)
        {
            method = Kind == P8Tok.Colon;
            Advance();
            part = ExpectName();
            name += (method ? ":" : ".") + part;
            target = new P8Expr(P8ExprKind.Index, line) { A = target, B = StringExpr(part, line) };
            if (method) break;
        }
        return new P8Stat(P8StatKind.Assign, line) { Targets = [target], Values = [ParseFunction(method, name, line)] };
    }

    private static bool IsAssignable(P8Expr e) =>
        e.Kind is P8ExprKind.Local or P8ExprKind.Upvalue or P8ExprKind.Global or P8ExprKind.Index;

    private void ParseExpressionStatement(List<P8Stat> output)
    {
        int line = Line;
        if (Kind is not (P8Tok.Name or P8Tok.LParen)) throw Error($"a statement expected near {P8Lexer.Describe(_tokens[_at])}");
        P8Expr first = ParseSuffixed();
        if (Kind is P8Tok.Assign or P8Tok.Comma)
        {
            var targets = new List<P8Expr> { first };
            while (Accept(P8Tok.Comma)) targets.Add(ParseSuffixed());
            foreach (P8Expr target in targets) if (!IsAssignable(target)) throw Error("cannot assign to this", line);
            Expect(P8Tok.Assign);
            var stat = new P8Stat(P8StatKind.Assign, line) { Targets = targets, Values = [] };
            ParseExpressions(stat.Values);
            output.Add(stat);
            return;
        }
        if (Kind >= P8Tok.PlusAssign)
        {
            if (!IsAssignable(first)) throw Error("cannot assign to this", line);
            var stat = new P8Stat(P8StatKind.Compound, line) { Targets = [first], Operator = (P8Binary)(Kind - P8Tok.PlusAssign), Values = [] };
            Advance();
            ParseExpressions(stat.Values);
            output.Add(stat);
            return;
        }
        if (first.Kind is not (P8ExprKind.Call or P8ExprKind.Method))
            throw Error($"a statement expected near {P8Lexer.Describe(_tokens[_at])}", line);
        output.Add(new P8Stat(P8StatKind.Expression, line) { Values = [first] });
    }

    // ---- expressions

    private void ParseExpressions(List<P8Expr> output)
    {
        do output.Add(ParseExpression()); while (Accept(P8Tok.Comma));
    }

    private static (int Left, int Right, P8Binary Op) Priority(P8Tok kind) => kind switch
    {
        P8Tok.Or => (1, 1, P8Binary.Or),
        P8Tok.And => (2, 2, P8Binary.And),
        P8Tok.Eq => (3, 3, P8Binary.Eq),
        P8Tok.Ne => (3, 3, P8Binary.Ne),
        P8Tok.Lt => (3, 3, P8Binary.Lt),
        P8Tok.Gt => (3, 3, P8Binary.Gt),
        P8Tok.Le => (3, 3, P8Binary.Le),
        P8Tok.Ge => (3, 3, P8Binary.Ge),
        P8Tok.Pipe => (4, 4, P8Binary.BOr),
        P8Tok.XorXor or P8Tok.Tilde => (5, 5, P8Binary.BXor),
        P8Tok.Amp => (6, 6, P8Binary.BAnd),
        P8Tok.Shl => (7, 7, P8Binary.Shl),
        P8Tok.Shr => (7, 7, P8Binary.Shr),
        P8Tok.Lshr => (7, 7, P8Binary.Lshr),
        P8Tok.Rotl => (7, 7, P8Binary.Rotl),
        P8Tok.Rotr => (7, 7, P8Binary.Rotr),
        P8Tok.Concat => (9, 8, P8Binary.Concat),
        P8Tok.Plus => (10, 10, P8Binary.Add),
        P8Tok.Minus => (10, 10, P8Binary.Sub),
        P8Tok.Star => (11, 11, P8Binary.Mul),
        P8Tok.Slash => (11, 11, P8Binary.Div),
        P8Tok.Backslash => (11, 11, P8Binary.IDiv),
        P8Tok.Percent => (11, 11, P8Binary.Mod),
        P8Tok.Caret => (14, 13, P8Binary.Pow),
        _ => (0, 0, default),
    };

    private P8Expr ParseExpression(int limit = 0)
    {
        Enter();
        P8Expr left;
        int line = Line;
        int unary = Kind switch
        {
            P8Tok.Not => (int)P8Unary.Not,
            P8Tok.Minus => (int)P8Unary.Neg,
            P8Tok.Hash => (int)P8Unary.Len,
            P8Tok.Tilde => (int)P8Unary.BNot,
            P8Tok.At => (int)P8Unary.Peek,
            P8Tok.Percent => (int)P8Unary.Peek2,
            P8Tok.Dollar => (int)P8Unary.Peek4,
            _ => -1,
        };
        if (unary >= 0)
        {
            Advance();
            P8Expr operand = ParseExpression(12);
            left = operand.Kind == P8ExprKind.Number && unary == (int)P8Unary.Neg
                ? new P8Expr(P8ExprKind.Number, line) { Number = P8Fix.Neg(operand.Number) }
                : new P8Expr(P8ExprKind.Unary, line) { Unary = (P8Unary)unary, A = operand, Depth = operand.Depth + 1 };
        }
        else left = ParseSimple();
        for (;;)
        {
            (int leftPriority, int rightPriority, P8Binary op) = Priority(Kind);
            if (leftPriority <= limit || PastLimit) break;
            line = Line;
            Advance();
            P8Expr right = ParseExpression(rightPriority);
            left = Fold(op, left, right, line);
        }
        _nesting--;
        return left;
    }

    private P8Expr Fold(P8Binary op, P8Expr left, P8Expr right, int line)
    {
        if (left.Kind == P8ExprKind.Number && right.Kind == P8ExprKind.Number && op <= P8Binary.Rotr && op != P8Binary.Concat)
            return new P8Expr(P8ExprKind.Number, line) { Number = P8Vm.Compute(op, left.Number, right.Number) };
        int depth = Math.Max(left.Depth, right.Depth) + 1;
        if (depth > MaxSpine) throw Error("the expression is too long");
        return new P8Expr(P8ExprKind.Binary, line) { Binary = op, A = left, B = right, Depth = depth };
    }

    private P8Expr ParseSimple()
    {
        int line = Line;
        P8Expr e;
        switch (Kind)
        {
            case P8Tok.Number: e = new P8Expr(P8ExprKind.Number, line) { Number = _tokens[_at].Number }; break;
            case P8Tok.String: e = StringExpr(_tokens[_at].Text!, line); break;
            case P8Tok.Nil: e = new P8Expr(P8ExprKind.Nil, line); break;
            case P8Tok.True: e = new P8Expr(P8ExprKind.True, line); break;
            case P8Tok.False: e = new P8Expr(P8ExprKind.False, line); break;
            case P8Tok.Ellipsis:
                if (!_function.IsVararg) throw Error("cannot use '...' outside a vararg function");
                e = new P8Expr(P8ExprKind.Vararg, line);
                break;
            case P8Tok.LBrace: return ParseTable();
            case P8Tok.Function:
                Advance();
                return ParseFunction(false, "", line);
            case P8Tok.Question: return ParsePrint();
            default: return ParseSuffixed();
        }
        Advance();
        return e;
    }

    /// <summary>?a,b prints to the end of the line.</summary>
    private P8Expr ParsePrint()
    {
        int line = Line;
        Advance();
        int saved = _lineLimit;
        _lineLimit = Math.Min(saved, line);
        var call = new P8Expr(P8ExprKind.Call, line) { A = Resolve(_print, line), List = [] };
        if (!AtBlockEnd) ParseExpressions(call.List);
        _lineLimit = saved;
        return call;
    }

    private P8Expr ParseSuffixed()
    {
        Enter();
        int line = Line;
        P8Expr e;
        if (Kind == P8Tok.Name) e = Resolve(ExpectName(), line);
        else if (Accept(P8Tok.LParen))
        {
            int saved = _lineLimit;
            _lineLimit = NoLimit;
            e = ParseExpression();
            Expect(P8Tok.RParen);
            _lineLimit = saved;
            if (e.IsMulti || e.Kind is not (P8ExprKind.Number or P8ExprKind.String))
                e = new P8Expr(P8ExprKind.Paren, line) { A = e, Depth = e.Depth + 1 };
        }
        else throw Error($"an expression expected near {P8Lexer.Describe(_tokens[_at])}");
        int spine = 0;
        for (;;)
        {
            if (++spine > MaxSpine) throw Error("the expression is too long");
            line = Line;
            // On a one-line block the next line starts a new statement.
            if (PastLimit) break;
            switch (Kind)
            {
                case P8Tok.Dot:
                    Advance();
                    e = new P8Expr(P8ExprKind.Index, line) { A = e, B = StringExpr(ExpectName(), line), Depth = e.Depth + 1 };
                    continue;
                case P8Tok.LBracket:
                {
                    Advance();
                    int saved = _lineLimit;
                    _lineLimit = NoLimit;
                    P8Expr key = ParseExpression();
                    Expect(P8Tok.RBracket);
                    _lineLimit = saved;
                    e = new P8Expr(P8ExprKind.Index, line) { A = e, B = key, Depth = Math.Max(e.Depth, key.Depth) + 1 };
                    continue;
                }
                case P8Tok.Colon:
                {
                    Advance();
                    P8String name = ExpectName();
                    e = new P8Expr(P8ExprKind.Method, line) { A = e, Text = name, List = ParseArguments(), Depth = e.Depth + 1 };
                    continue;
                }
                case P8Tok.LParen or P8Tok.String or P8Tok.LBrace:
                    e = new P8Expr(P8ExprKind.Call, line) { A = e, List = ParseArguments(), Depth = e.Depth + 1 };
                    continue;
            }
            break;
        }
        _nesting--;
        return e;
    }

    private List<P8Expr> ParseArguments()
    {
        var arguments = new List<P8Expr>();
        if (Kind == P8Tok.String) { arguments.Add(ParseSimple()); return arguments; }
        if (Kind == P8Tok.LBrace) { arguments.Add(ParseTable()); return arguments; }
        Expect(P8Tok.LParen);
        int saved = _lineLimit;
        _lineLimit = NoLimit;
        if (Kind != P8Tok.RParen) ParseExpressions(arguments);
        Expect(P8Tok.RParen);
        _lineLimit = saved;
        return arguments;
    }

    private P8Expr ParseTable()
    {
        var table = new P8Expr(P8ExprKind.Table, Line) { List = [], Keys = [] };
        Expect(P8Tok.LBrace);
        int saved = _lineLimit;
        _lineLimit = NoLimit;
        while (Kind != P8Tok.RBrace)
        {
            P8Expr? key = null;
            if (Accept(P8Tok.LBracket))
            {
                key = ParseExpression();
                Expect(P8Tok.RBracket);
                Expect(P8Tok.Assign);
            }
            else if (Kind == P8Tok.Name && _tokens[_at + 1].Kind == P8Tok.Assign)
            {
                key = StringExpr(ExpectName(), Line);
                Advance();
            }
            table.Keys.Add(key);
            table.List.Add(ParseExpression());
            if (!Accept(P8Tok.Comma) && !Accept(P8Tok.Semicolon)) break;
        }
        Expect(P8Tok.RBrace);
        _lineLimit = saved;
        return table;
    }

    private P8Expr ParseFunction(bool method, string name, int line)
    {
        var function = new P8FunctionNode { Parent = _function, Name = name, Line = line };
        _function = function;
        if (method) function.Parameters.Add(Declare(_self));
        int saved = _lineLimit;
        _lineLimit = NoLimit;
        Expect(P8Tok.LParen);
        while (Kind != P8Tok.RParen)
        {
            if (Accept(P8Tok.Ellipsis)) { function.IsVararg = true; break; }
            function.Parameters.Add(Declare(ExpectName()));
            if (!Accept(P8Tok.Comma)) break;
        }
        Expect(P8Tok.RParen);
        function.Body = ParseBlock();
        Expect(P8Tok.End);
        _lineLimit = saved;
        _function = function.Parent;
        return new P8Expr(P8ExprKind.Function, line) { Function = function };
    }
}
