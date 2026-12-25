namespace SMBMod.Pico8;

internal enum P8Unary : byte { Not, Neg, Len, BNot, Peek, Peek2, Peek4 }

/// <summary>Operators in the order of the compound-assignment tokens, followed by the comparisons.</summary>
internal enum P8Binary : byte
{
    Add, Sub, Mul, Div, IDiv, Mod, Pow, Concat, BOr, BAnd, BXor, Shl, Shr, Lshr, Rotl, Rotr,
    Eq, Ne, Lt, Gt, Le, Ge, And, Or,
}

internal enum P8ExprKind : byte
{
    Nil, True, False, Number, String, Vararg, Local, Upvalue, Global, GlobalTable, Index, Call, Method, Function, Binary, Unary, Table, Paren,
}

/// <summary>A local variable of the program being compiled.</summary>
internal sealed class P8Local(P8String name)
{
    public readonly P8String Name = name;
    /// <summary>A closure uses it, so it lives in a heap cell.</summary>
    public bool Captured;
    public int Register;
}

internal sealed class P8Expr(P8ExprKind kind, int line)
{
    public readonly P8ExprKind Kind = kind;
    public int Line = line;
    /// <summary>Depth of the left spine, to bound the compiler's recursion.</summary>
    public int Depth;
    public P8Unary Unary;
    public P8Binary Binary;
    public int Number;
    public P8String? Text;
    public P8Local? Local;
    public P8Expr? A;
    public P8Expr? B;
    /// <summary>Call arguments, or table values.</summary>
    public List<P8Expr>? List;
    /// <summary>Table keys; null marks a positional value.</summary>
    public List<P8Expr?>? Keys;
    public P8FunctionNode? Function;

    public bool IsMulti => Kind is P8ExprKind.Call or P8ExprKind.Method or P8ExprKind.Vararg;
    public bool IsConstant => Kind <= P8ExprKind.String;
}

internal enum P8StatKind : byte
{
    Local, Assign, Compound, Expression, Do, While, Repeat, If, NumericFor, GenericFor, LocalFunction, Return, Break, Goto, Label,
}

internal sealed class P8Stat(P8StatKind kind, int line)
{
    public readonly P8StatKind Kind = kind;
    public readonly int Line = line;
    public List<P8Local>? Locals;
    public List<P8Expr>? Targets;
    /// <summary>Values, or the conditions of an if.</summary>
    public List<P8Expr>? Values;
    public P8Binary Operator;
    public P8Expr? Condition;
    public P8Block? Body;
    /// <summary>One per condition of an if, and one more for else.</summary>
    public List<P8Block>? Blocks;
    public P8String? Name;
}

internal sealed class P8Block
{
    public readonly List<P8Stat> Statements = [];
    public int EndLine;
}

internal sealed class P8FunctionNode
{
    public P8FunctionNode? Parent;
    public string Name = "";
    public int Line;
    public readonly List<P8Local> Parameters = [];
    public bool IsVararg;
    public P8Block Body = null!;
    /// <summary>Variables taken from enclosing functions, and where the parent finds each one.</summary>
    public readonly List<P8Local> Captures = [];
    public readonly List<int> CaptureSources = []; // -1: a local of the parent, otherwise the parent's own capture

    // name resolution state while parsing
    public readonly List<P8Local> Active = [];
}
