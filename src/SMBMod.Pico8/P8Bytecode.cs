using System.Runtime.InteropServices;

namespace SMBMod.Pico8;

/// <summary>
/// Instructions of the register machine. "R" is a register; "RK" is a register, or a constant when
/// <see cref="P8Instruction.Constant"/> is set.
/// </summary>
internal enum P8Op : ushort
{
    Move,        // R[A] = R[B]
    LoadK,       // R[A] = K[B]
    LoadNil,     // R[A .. A+B-1] = nil
    LoadBool,    // R[A] = B != 0
    NewCell,     // R[A] = cell holding R[A]
    GetCell,     // R[A] = cell R[B]
    SetCell,     // cell R[A] = RK[B]
    GetUp,       // R[A] = captured[B]
    SetUp,       // captured[A] = RK[B]
    GetGlobal,   // R[A] = globals[K[B]]
    SetGlobal,   // globals[K[A]] = RK[B]
    GetGlobals,  // R[A] = the globals table
    GetField,    // R[A] = RK[B][K[C]]
    SetField,    // R[A][K[B]] = RK[C]
    GetIndex,    // R[A] = RK[B][RK[C]]
    SetIndex,    // R[A][RK[B]] = RK[C]
    Self,        // R[A+1] = R[B]; R[A] = R[B][K[C]]
    NewTable,    // R[A] = {} sized for B items and C fields
    SetList,     // R[A][D+1 ..] = the B values after R[A] (0: up to the open end)
    // binary operators in P8Binary order: R[A] = RK[B] op RK[C]
    Add, Sub, Mul, Div, IDiv, Mod, Pow, Concat /* R[A] = R[B] .. … .. R[B+C-1] */, BOr, BAnd, BXor, Shl, Shr, Lshr, Rotl, Rotr,
    AddImmediate, // R[A] = RK[B] + D
    // unary operators in P8Unary order: R[A] = op RK[B]
    Not, Neg, Len, BNot, Peek, Peek2, Peek4,
    Jump,        // to D
    JumpTrue,    // to D if RK[A]
    JumpFalse,   // to D if not RK[A]
    JumpEq, JumpNe, JumpLt, JumpNotLt, JumpLe, JumpNotLe, // to D if RK[A] op RK[B]
    Call,        // R[A](R[A+1 .. A+B-1]) keeping C-1 results; 0 means "up to the open end"
    TailCall,    // return R[A](R[A+1 .. A+B-1])
    Return,      // return R[A .. A+B-2]; B = 0: up to the open end
    Vararg,      // R[A ..] = the first C-1 varargs, or all of them
    Closure,     // R[A] = function made from nested prototype B
    ForPrepare,  // check R[A..A+2] = start, limit, step; jump to D if the loop does not run
    ForLoop,     // step, then jump to D while running; the visible variable is R[A+3]
    ForCall,     // R[A+3 .. A+2+C] = R[A](R[A+1], R[A+2])
    ForNext,     // if R[A+3] is not nil: R[A+2] = R[A+3], jump to D
}

/// <summary>D doubles as an inline cache of a field's position for the field and global instructions.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct P8Instruction
{
    public const int Constant = 0x8000;
    public P8Op Op;
    public ushort A, B, C;
    public int D;
}

/// <summary>A compiled function.</summary>
public sealed class P8Proto
{
    internal P8Instruction[] Code = [];
    internal int[] Lines = [];
    internal P8Value[] Constants = [];
    internal P8Proto[] Nested = [];
    /// <summary>For each captured variable: ~register in the enclosing function, or the encloser's own capture index.</summary>
    internal int[] Captures = [];
    internal int ParameterCount;
    internal bool IsVararg;
    internal int StackSize;
    internal string Name = "";
    internal int Line;
}
