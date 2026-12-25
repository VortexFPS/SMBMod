namespace SMBMod.Pico8;

/// <summary>Token kinds of PICO-8 Lua. Keywords and symbols each have their own kind.</summary>
internal enum P8Tok : byte
{
    Eof, Name, Number, String,
    // keywords
    And, Break, Do, Else, ElseIf, End, False, For, Function, Goto, If, In, Local, Nil, Not, Or, Repeat, Return, Then, True, Until, While,
    // symbols
    Plus, Minus, Star, Slash, Backslash, Percent, Caret, Hash, Amp, Tilde, Pipe, XorXor,
    Shl, Shr, Lshr, Rotl, Rotr, Concat, Ellipsis,
    Eq, Ne, Lt, Gt, Le, Ge, Assign,
    LParen, RParen, LBrace, RBrace, LBracket, RBracket, Semicolon, Colon, DoubleColon, Comma, Dot, At, Dollar, Question,
    // compound assignment; same order as P8BinaryOp uses
    PlusAssign, MinusAssign, StarAssign, SlashAssign, BackslashAssign, PercentAssign, CaretAssign,
    ConcatAssign, PipeAssign, AmpAssign, XorAssign, ShlAssign, ShrAssign, LshrAssign, RotlAssign, RotrAssign,
}

internal struct P8Token
{
    public P8Tok Kind;
    public int Line;
    /// <summary>Where the token ends; only a long string spans lines.</summary>
    public int EndLine;
    public int Number;
    public P8String? Text;
}

/// <summary>Splits P8SCII source into tokens. Names and strings are interned, so equal text is one object.</summary>
internal sealed class P8Lexer
{
    private static readonly (string Text, P8Tok Kind)[] s_symbols =
    [
        (">>>=", P8Tok.LshrAssign), ("<<>=", P8Tok.RotlAssign), (">><=", P8Tok.RotrAssign),
        ("...", P8Tok.Ellipsis), (">>>", P8Tok.Lshr), ("<<>", P8Tok.Rotl), (">><", P8Tok.Rotr),
        ("^^=", P8Tok.XorAssign), ("<<=", P8Tok.ShlAssign), (">>=", P8Tok.ShrAssign), ("..=", P8Tok.ConcatAssign),
        ("==", P8Tok.Eq), ("~=", P8Tok.Ne), ("!=", P8Tok.Ne), ("<=", P8Tok.Le), (">=", P8Tok.Ge),
        ("+=", P8Tok.PlusAssign), ("-=", P8Tok.MinusAssign), ("*=", P8Tok.StarAssign), ("/=", P8Tok.SlashAssign),
        ("\\=", P8Tok.BackslashAssign), ("%=", P8Tok.PercentAssign), ("^=", P8Tok.CaretAssign),
        ("|=", P8Tok.PipeAssign), ("&=", P8Tok.AmpAssign), ("..", P8Tok.Concat), ("::", P8Tok.DoubleColon),
        ("<<", P8Tok.Shl), (">>", P8Tok.Shr), ("^^", P8Tok.XorXor),
        ("+", P8Tok.Plus), ("-", P8Tok.Minus), ("*", P8Tok.Star), ("/", P8Tok.Slash), ("\\", P8Tok.Backslash),
        ("%", P8Tok.Percent), ("^", P8Tok.Caret), ("#", P8Tok.Hash), ("&", P8Tok.Amp), ("~", P8Tok.Tilde),
        ("|", P8Tok.Pipe), ("<", P8Tok.Lt), (">", P8Tok.Gt), ("=", P8Tok.Assign), ("(", P8Tok.LParen), (")", P8Tok.RParen),
        ("{", P8Tok.LBrace), ("}", P8Tok.RBrace), ("[", P8Tok.LBracket), ("]", P8Tok.RBracket), (";", P8Tok.Semicolon),
        (":", P8Tok.Colon), (",", P8Tok.Comma), (".", P8Tok.Dot), ("@", P8Tok.At), ("$", P8Tok.Dollar), ("?", P8Tok.Question),
    ];

    private static readonly string[] s_keywords =
    [
        "and", "break", "do", "else", "elseif", "end", "false", "for", "function", "goto", "if", "in", "local", "nil",
        "not", "or", "repeat", "return", "then", "true", "until", "while",
    ];

    private readonly byte[] _s;
    private int _at;
    private int _line = 1;
    private readonly Dictionary<P8String, P8String> _interned = new(new ContentComparer());
    private readonly Dictionary<P8String, P8Tok> _keywordKinds = new(new ContentComparer());
    private readonly List<byte> _text = [];

    private sealed class ContentComparer : IEqualityComparer<P8String>
    {
        public bool Equals(P8String? a, P8String? b) => ReferenceEquals(a, b) || (a != null && b != null && a.ContentEquals(b));
        public int GetHashCode(P8String s) => s.Hash;
    }

    public P8Lexer(byte[] source)
    {
        _s = source;
        // The interpreter finds metamethods by reference first, so the program shares its spelling of them.
        foreach (P8String name in P8Names.All) _interned[name] = name;
        for (int i = 0; i < s_keywords.Length; i++) _keywordKinds[P8String.From(s_keywords[i])] = (P8Tok)((int)P8Tok.And + i);
    }

    /// <summary>The single object used for this text throughout the program.</summary>
    public P8String Intern(P8String s)
    {
        if (_interned.TryGetValue(s, out P8String? known)) return known;
        _interned[s] = s;
        return s;
    }

    public static string Describe(P8Tok kind)
    {
        if (kind >= P8Tok.And && kind <= P8Tok.While) return s_keywords[kind - P8Tok.And];
        foreach ((string text, P8Tok k) in s_symbols) if (k == kind) return text;
        return kind switch { P8Tok.Eof => "the end", P8Tok.Name => "a name", P8Tok.Number => "a number", _ => "a string" };
    }

    public static string Describe(in P8Token token) =>
        token.Kind is P8Tok.Name or P8Tok.String ? token.Text!.ToString()
        : token.Kind == P8Tok.Number ? P8String.FromNumber(token.Number).ToString()
        : Describe(token.Kind);

    private int Peek(int ahead = 0) => _at + ahead < _s.Length ? _s[_at + ahead] : -1;

    private static bool IsDigit(int c) => (uint)(c - '0') < 10;
    private static bool IsNameStart(int c) => (uint)((c | 32) - 'a') < 26 || c == '_' || c >= 128 || (c >= 16 && c < 32);
    private static bool IsNamePart(int c) => IsNameStart(c) || IsDigit(c);

    public P8Token[] Run()
    {
        var tokens = new List<P8Token>(_s.Length / 4 + 4);
        for (;;)
        {
            SkipBlank();
            var token = new P8Token { Line = _line };
            if (_at >= _s.Length)
            {
                TrimTail(tokens);
                tokens.Add(token);
                return [.. tokens];
            }
            Read(ref token);
            token.EndLine = _line;
            tokens.Add(token);
        }
    }

    /// <summary>Some exported carts carry a stray "end\0" after the program's last line.</summary>
    private static void TrimTail(List<P8Token> tokens)
    {
        int n = tokens.Count;
        if (n >= 3 && tokens[n - 1] is { Kind: P8Tok.Number, Number: 0 } && tokens[n - 2].Kind == P8Tok.Backslash
            && tokens[n - 3].Kind == P8Tok.End && tokens[n - 3].Line == tokens[n - 1].Line)
            tokens.RemoveRange(n - 3, 3);
    }

    private void SkipBlank()
    {
        for (;;)
        {
            int c = Peek();
            if (c == '\n') { _line++; _at++; }
            else if (c is ' ' or '\t' or '\r' or '\f' or '\v' or 0) _at++;
            else if ((c == '-' && Peek(1) == '-') || (c == '/' && Peek(1) == '/'))
            {
                bool dashes = c == '-';
                _at += 2;
                if (dashes && Peek() == '[')
                {
                    int level = P8CartParser.OpenBracket(_s.AsSpan(_at), out int used);
                    if (level >= 0) { _at += used; LongText(level, "a long comment not closed"); continue; }
                }
                while (_at < _s.Length && _s[_at] != '\n') _at++;
            }
            else return;
        }
    }

    private void Read(ref P8Token token)
    {
        int c = Peek();
        if (IsNameStart(c))
        {
            int start = _at;
            while (IsNamePart(Peek())) _at++;
            P8String name = Intern(P8String.From(_s.AsSpan(start, _at - start)));
            token.Kind = _keywordKinds.TryGetValue(name, out P8Tok keyword) ? keyword : P8Tok.Name;
            token.Text = name;
            return;
        }
        if (IsDigit(c) || (c == '.' && IsDigit(Peek(1)))) { ReadNumber(ref token); return; }
        if (c is '"' or '\'') { ReadString(ref token, c); return; }
        if (c == '[')
        {
            int level = P8CartParser.OpenBracket(_s.AsSpan(_at), out int used);
            if (level >= 0)
            {
                _at += used;
                int from = _at;
                if (Peek() == '\r') from++;
                if (from < _s.Length && _s[from] == '\n') from++;
                int end = LongText(level, "a long string not closed");
                token.Kind = P8Tok.String;
                token.Text = Intern(P8String.From(from < end ? _s.AsSpan(from, end - from) : default));
                return;
            }
        }
        foreach ((string text, P8Tok kind) in s_symbols)
        {
            if (text[0] != c || !Matches(text)) continue;
            token.Kind = kind;
            _at += text.Length;
            return;
        }
        throw new P8CartException($"unexpected character '{P8Charset.ToString([(byte)c])}'", _line);
    }

    private bool Matches(string text)
    {
        if (_at + text.Length > _s.Length) return false;
        for (int i = 1; i < text.Length; i++) if (_s[_at + i] != text[i]) return false;
        return true;
    }

    /// <summary>Moves past the closing bracket and returns where the text before it ends.</summary>
    private int LongText(int level, string error)
    {
        int first = _line;
        for (; _at < _s.Length; _at++)
        {
            if (_s[_at] == '\n') _line++;
            if (_s[_at] != ']') continue;
            int i = 0;
            while (i < level && Peek(1 + i) == '=') i++;
            if (i != level || Peek(1 + level) != ']') continue;
            int end = _at;
            _at += level + 2;
            return end;
        }
        throw new P8CartException(error, first);
    }

    private void ReadNumber(ref P8Token token)
    {
        int start = _at;
        bool hex = Peek() == '0' && (Peek(1) | 32) == 'x';
        bool binary = Peek() == '0' && (Peek(1) | 32) == 'b';
        if (hex || binary) _at += 2;
        bool point = false;
        for (;; _at++)
        {
            int c = Peek();
            if (c == '.')
            {
                if (point || Peek(1) == '.') break;
                point = true;
                continue;
            }
            if (hex ? P8Fix.HexDigit(c) < 0 : binary ? c is not ('0' or '1') : !IsDigit(c)) break;
        }
        if (!P8Fix.TryParseLiteral(_s.AsSpan(start, _at - start), out token.Number)) throw new P8CartException("malformed number", _line);
        token.Kind = P8Tok.Number;
    }

    private void ReadString(ref P8Token token, int quote)
    {
        _text.Clear();
        _at++;
        for (;;)
        {
            int c = Peek();
            if (c is < 0 or '\n') throw new P8CartException("a string not closed", _line);
            _at++;
            if (c == quote) break;
            if (c == '\\') ReadEscape();
            else _text.Add((byte)c);
        }
        token.Kind = P8Tok.String;
        token.Text = Intern(P8String.From(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_text)));
    }

    private void ReadEscape()
    {
        int c = Peek();
        if (c < 0) throw new P8CartException("a string not closed", _line);
        _at++;
        int control = "*#-|+^abtnvfr".IndexOf((char)c);
        if (control >= 0) { _text.Add((byte)(control + 1)); return; }
        if (c == '\n') { _line++; _text.Add((byte)'\n'); return; }
        if (c == 'x')
        {
            int high = P8Fix.HexDigit(Peek()), low = P8Fix.HexDigit(Peek(1));
            if (high < 0 || low < 0) throw new P8CartException("bad hex escape in a string", _line);
            _at += 2;
            _text.Add((byte)(high * 16 + low));
            return;
        }
        if (c == 'z')
        {
            while (Peek() is ' ' or '\t' or '\r' or '\n' or '\f' or '\v')
            {
                if (_s[_at] == '\n') _line++;
                _at++;
            }
            return;
        }
        if (IsDigit(c))
        {
            int value = c - '0';
            for (int i = 0; i < 2 && IsDigit(Peek()); i++) value = value * 10 + _s[_at++] - '0';
            _text.Add((byte)value);
            return;
        }
        _text.Add((byte)c);
    }
}
