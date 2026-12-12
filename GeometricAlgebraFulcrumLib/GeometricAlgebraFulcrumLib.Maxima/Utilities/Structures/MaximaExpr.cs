#nullable enable

using System.Globalization;
using System.Numerics;
using System.Text;

namespace GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;

/// <summary>
/// The kind of node held by a <see cref="MaximaExpr"/>.
/// </summary>
public enum MaximaExprKind
{
    /// <summary>An exact integer such as <c>42</c> or <c>-3</c>.</summary>
    Integer,

    /// <summary>A floating point number such as <c>1.5E-20</c>.</summary>
    Float,

    /// <summary>A symbol such as <c>x</c>, <c>%pi</c> or <c>%e</c>.</summary>
    Symbol,

    /// <summary>A string literal.</summary>
    String,

    /// <summary>An operator or function applied to arguments.</summary>
    Call
}

/// <summary>
/// An immutable expression tree in Maxima syntax. This is the Maxima counterpart of
/// Mathematica's <c>Wolfram.NETLink.Expr</c>: it is built in C#, sent to Maxima as text by
/// <see cref="MaximaConnection"/>, and parsed back from Maxima's linear (<c>display2d:false</c>)
/// output.
/// </summary>
/// <remarks>
/// <para>
/// A call node keeps the Maxima operator or function name in <see cref="Head"/>. Operators use
/// Maxima's own names: <c>"+"</c> and <c>"*"</c> are n-ary, <c>"-"</c> with one argument is
/// negation, <c>"/"</c> and <c>"^"</c> are binary, <c>"="</c>, <c>"#"</c>, <c>"&lt;"</c>,
/// <c>"&lt;="</c>, <c>"&gt;"</c>, <c>"&gt;="</c>, <c>"and"</c>, <c>"or"</c>, <c>"not"</c>,
/// <c>"."</c> (non-commutative product) and <c>"!"</c> (factorial). A list is the head
/// <c>"["</c> and a subscripted variable <c>a[i,j]</c> is the head <c>"[]"</c> whose first
/// argument is the base. The parser turns <c>a - b</c> into <c>a + (-b)</c>, which is the way
/// Maxima itself stores a difference.
/// </para>
/// <para>
/// Two expressions are equal when their Maxima text is equal. Hash codes follow the text too,
/// so expressions can be used as dictionary keys.
/// </para>
/// </remarks>
public sealed class MaximaExpr : IEquatable<MaximaExpr>
{
    /// <summary>The head name of a list.</summary>
    public const string ListHead = "[";

    /// <summary>The head name of a subscripted variable such as <c>a[i]</c>.</summary>
    public const string SubscriptHead = "[]";

    private static readonly MaximaExpr[] EmptyArgs = [];

    private string? _text;


    /// <summary>The integer zero.</summary>
    public static MaximaExpr Zero { get; } = Integer(0);

    /// <summary>The integer one.</summary>
    public static MaximaExpr One { get; } = Integer(1);

    /// <summary>The integer minus one.</summary>
    public static MaximaExpr MinusOne { get; } = Integer(-1);

    /// <summary>The integer two.</summary>
    public static MaximaExpr Two { get; } = Integer(2);

    /// <summary>Maxima's <c>%pi</c>.</summary>
    public static MaximaExpr Pi { get; } = Symbol("%pi");

    /// <summary>Maxima's <c>%e</c>.</summary>
    public static MaximaExpr E { get; } = Symbol("%e");

    /// <summary>Maxima's imaginary unit <c>%i</c>.</summary>
    public static MaximaExpr I { get; } = Symbol("%i");

    /// <summary>Maxima's <c>true</c>.</summary>
    public static MaximaExpr True { get; } = Symbol("true");

    /// <summary>Maxima's <c>false</c>.</summary>
    public static MaximaExpr False { get; } = Symbol("false");

    /// <summary>Maxima's positive infinity <c>inf</c>.</summary>
    public static MaximaExpr Infinity { get; } = Symbol("inf");

    /// <summary>Maxima's negative infinity <c>minf</c>.</summary>
    public static MaximaExpr MinusInfinity { get; } = Symbol("minf");


    /// <summary>Creates an integer node.</summary>
    public static MaximaExpr Integer(BigInteger value)
    {
        return new MaximaExpr(MaximaExprKind.Integer, value.ToString(CultureInfo.InvariantCulture), EmptyArgs)
        {
            IntegerValue = value
        };
    }

    /// <summary>Creates a float node. NaN and infinities become <c>und</c>, <c>inf</c> and <c>minf</c>.</summary>
    public static MaximaExpr Float(double value)
    {
        if (double.IsNaN(value)) return Symbol("und");
        if (double.IsPositiveInfinity(value)) return Infinity;
        if (double.IsNegativeInfinity(value)) return MinusInfinity;

        return new MaximaExpr(MaximaExprKind.Float, FormatFloat(value), EmptyArgs)
        {
            FloatValue = value
        };
    }

    /// <summary>Creates a symbol node. The name is used as given.</summary>
    public static MaximaExpr Symbol(string name)
    {
        if (string.IsNullOrEmpty(name))
            throw new ArgumentException("A symbol name can't be empty", nameof(name));

        return new MaximaExpr(MaximaExprKind.Symbol, name, EmptyArgs);
    }

    /// <summary>Creates a string literal node.</summary>
    public static MaximaExpr String(string value)
    {
        return new MaximaExpr(MaximaExprKind.String, value, EmptyArgs);
    }

    /// <summary>Creates an operator or function call node.</summary>
    public static MaximaExpr Call(string head, params MaximaExpr[] args)
    {
        if (string.IsNullOrEmpty(head))
            throw new ArgumentException("A head name can't be empty", nameof(head));

        return new MaximaExpr(MaximaExprKind.Call, head, args.Length == 0 ? EmptyArgs : args.ToArray());
    }

    /// <summary>Creates an operator or function call node.</summary>
    public static MaximaExpr Call(string head, IEnumerable<MaximaExpr> args)
    {
        return Call(head, args.ToArray());
    }

    /// <summary>Creates a list <c>[a, b, ...]</c>.</summary>
    public static MaximaExpr List(params MaximaExpr[] items)
    {
        return Call(ListHead, items);
    }

    /// <summary>Creates the exact rational number <c>numerator / denominator</c>.</summary>
    public static MaximaExpr Rational(BigInteger numerator, BigInteger denominator)
    {
        if (denominator.IsZero)
            throw new DivideByZeroException();

        if (denominator.Sign < 0)
        {
            numerator = -numerator;
            denominator = -denominator;
        }

        var gcd = BigInteger.GreatestCommonDivisor(numerator, denominator);
        if (!gcd.IsZero && !gcd.IsOne)
        {
            numerator /= gcd;
            denominator /= gcd;
        }

        return denominator.IsOne
            ? Integer(numerator)
            : Call("/", Integer(numerator), Integer(denominator));
    }

    /// <summary>Parses Maxima linear syntax, such as the output of <c>string(expr)</c>.</summary>
    public static MaximaExpr Parse(string text)
    {
        return MaximaExprParser.Parse(text);
    }

    /// <summary>Formats a double so that Maxima reads it back as the same float.</summary>
    public static string FormatFloat(double value)
    {
        var text = value.ToString("R", CultureInfo.InvariantCulture);

        var ePos = text.IndexOfAny(['E', 'e']);
        if (ePos < 0)
            return text.Contains('.') ? text : text + ".0";

        var mantissa = text[..ePos];
        var exponent = text[(ePos + 1)..];

        if (!mantissa.Contains('.'))
            mantissa += ".0";

        return mantissa + "E" + exponent;
    }


    /// <summary>The kind of this node.</summary>
    public MaximaExprKind Kind { get; }

    /// <summary>
    /// For an atom, its text (the digits, the symbol name or the string contents). For a call,
    /// the operator or function name.
    /// </summary>
    public string Head { get; }

    /// <summary>The arguments of a call. Atoms have none.</summary>
    public IReadOnlyList<MaximaExpr> Args { get; }

    /// <summary>The value of an integer node.</summary>
    public BigInteger IntegerValue { get; private init; }

    /// <summary>The value of a float node.</summary>
    public double FloatValue { get; private init; }

    /// <summary>True for numbers, symbols and strings.</summary>
    public bool IsAtom
        => Kind != MaximaExprKind.Call;

    /// <summary>True for integers and floats.</summary>
    public bool IsNumber
        => Kind is MaximaExprKind.Integer or MaximaExprKind.Float;

    /// <summary>True for integer nodes.</summary>
    public bool IsInteger
        => Kind == MaximaExprKind.Integer;

    /// <summary>True for float nodes.</summary>
    public bool IsFloat
        => Kind == MaximaExprKind.Float;

    /// <summary>True for symbol nodes.</summary>
    public bool IsSymbol
        => Kind == MaximaExprKind.Symbol;

    /// <summary>True for string nodes.</summary>
    public bool IsString
        => Kind == MaximaExprKind.String;

    /// <summary>True for call nodes.</summary>
    public bool IsCall
        => Kind == MaximaExprKind.Call;

    /// <summary>True for a list <c>[...]</c>.</summary>
    public bool IsList
        => IsCall && Head == ListHead;

    /// <summary>True for an exact rational <c>p/q</c> with integer <c>p</c> and <c>q</c>, or an integer.</summary>
    public bool IsRational
        => TryGetRational(out _, out _);

    /// <summary>True for an integer, a float, an exact rational or one of them negated.</summary>
    public bool IsNumeric
        => IsNumber || IsRational;

    /// <summary>The number of arguments.</summary>
    public int ArgsCount
        => Args.Count;

    /// <summary>The argument at the given index.</summary>
    public MaximaExpr this[int index]
        => Args[index];


    private MaximaExpr(MaximaExprKind kind, string head, MaximaExpr[] args)
    {
        Kind = kind;
        Head = head;
        Args = args;
    }


    /// <summary>True if this is a call with the given head and argument count (any count if negative).</summary>
    public bool IsCallTo(string head, int argsCount = -1)
    {
        return IsCall && Head == head && (argsCount < 0 || Args.Count == argsCount);
    }

    /// <summary>True for the integer zero or a float equal to zero.</summary>
    public bool IsZero()
    {
        return (IsInteger && IntegerValue.IsZero) || (IsFloat && FloatValue == 0);
    }

    /// <summary>True for the integer one or a float equal to one.</summary>
    public bool IsOne()
    {
        return (IsInteger && IntegerValue.IsOne) || (IsFloat && FloatValue == 1);
    }

    /// <summary>True for the integer minus one or a float equal to minus one.</summary>
    public bool IsMinusOne()
    {
        return (IsInteger && IntegerValue == BigInteger.MinusOne) || (IsFloat && FloatValue == -1);
    }

    /// <summary>True if this is a negation <c>-x</c>; returns <c>x</c>.</summary>
    public bool IsNegation(out MaximaExpr argument)
    {
        if (IsCallTo("-", 1))
        {
            argument = Args[0];
            return true;
        }

        argument = null!;
        return false;
    }

    /// <summary>
    /// True if this is an exact rational number (an integer, <c>p/q</c>, or a negation of one);
    /// returns its numerator and positive denominator.
    /// </summary>
    public bool TryGetRational(out BigInteger numerator, out BigInteger denominator)
    {
        if (IsInteger)
        {
            numerator = IntegerValue;
            denominator = BigInteger.One;
            return true;
        }

        if (IsCallTo("/", 2) && Args[0].IsInteger && Args[1].IsInteger && !Args[1].IntegerValue.IsZero)
        {
            numerator = Args[0].IntegerValue;
            denominator = Args[1].IntegerValue;

            if (denominator.Sign < 0)
            {
                numerator = -numerator;
                denominator = -denominator;
            }

            return true;
        }

        if (IsNegation(out var arg) && arg.TryGetRational(out numerator, out denominator))
        {
            numerator = -numerator;
            return true;
        }

        numerator = BigInteger.Zero;
        denominator = BigInteger.One;
        return false;
    }

    /// <summary>
    /// The value of a numeric literal (integer, float or exact rational) as a double, or NaN when
    /// this is not a numeric literal. No Maxima evaluation takes place.
    /// </summary>
    public double ToLiteralDouble()
    {
        if (IsFloat) return FloatValue;

        if (TryGetRational(out var n, out var d))
            return (double)n / (double)d;

        if (IsNegation(out var arg) && arg.IsFloat)
            return -arg.FloatValue;

        return double.NaN;
    }

    /// <summary>Applies <paramref name="mapping"/> to each argument of a call; atoms are returned as they are.</summary>
    public MaximaExpr MapArgs(Func<MaximaExpr, MaximaExpr> mapping)
    {
        if (!IsCall || Args.Count == 0) return this;

        var newArgs = new MaximaExpr[Args.Count];
        var changed = false;

        for (var i = 0; i < newArgs.Length; i++)
        {
            newArgs[i] = mapping(Args[i]);
            changed |= !ReferenceEquals(newArgs[i], Args[i]);
        }

        return changed ? new MaximaExpr(Kind, Head, newArgs) : this;
    }

    /// <summary>Enumerates this node and all its descendants, parents first.</summary>
    public IEnumerable<MaximaExpr> GetNodes()
    {
        var stack = new Stack<MaximaExpr>();
        stack.Push(this);

        while (stack.Count > 0)
        {
            var node = stack.Pop();
            yield return node;

            for (var i = node.Args.Count - 1; i >= 0; i--)
                stack.Push(node.Args[i]);
        }
    }

    /// <summary>The distinct symbol names used in this expression, constants such as <c>%pi</c> excluded.</summary>
    public IReadOnlyList<string> GetVariableNames()
    {
        return GetNodes()
            .Where(n => n.IsSymbol && !n.Head.StartsWith('%') && n.Head is not ("true" or "false" or "inf" or "minf" or "und" or "ind"))
            .Select(n => n.Head)
            .Distinct()
            .ToArray();
    }

    /// <summary>The expression in Maxima linear syntax.</summary>
    public override string ToString()
    {
        return _text ??= MaximaExprPrinter.Print(this);
    }

    public bool Equals(MaximaExpr? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;

        return Kind == other.Kind && ToString() == other.ToString();
    }

    public override bool Equals(object? obj)
    {
        return obj is MaximaExpr other && Equals(other);
    }

    public override int GetHashCode()
    {
        return ToString().GetHashCode();
    }


    public static bool operator ==(MaximaExpr? a, MaximaExpr? b)
    {
        return a is null ? b is null : a.Equals(b);
    }

    public static bool operator !=(MaximaExpr? a, MaximaExpr? b)
    {
        return !(a == b);
    }

    /// <summary>Builds <c>a + b</c> without evaluating it.</summary>
    public static MaximaExpr operator +(MaximaExpr a, MaximaExpr b)
    {
        return Call("+", a, b);
    }

    /// <summary>Builds <c>a - b</c> (stored as <c>a + (-b)</c>) without evaluating it.</summary>
    public static MaximaExpr operator -(MaximaExpr a, MaximaExpr b)
    {
        return Call("+", a, Call("-", b));
    }

    /// <summary>Builds <c>-a</c> without evaluating it.</summary>
    public static MaximaExpr operator -(MaximaExpr a)
    {
        return Call("-", a);
    }

    /// <summary>Builds <c>a * b</c> without evaluating it.</summary>
    public static MaximaExpr operator *(MaximaExpr a, MaximaExpr b)
    {
        return Call("*", a, b);
    }

    /// <summary>Builds <c>a / b</c> without evaluating it.</summary>
    public static MaximaExpr operator /(MaximaExpr a, MaximaExpr b)
    {
        return Call("/", a, b);
    }

    public static implicit operator MaximaExpr(int value)
    {
        return Integer(value);
    }

    public static implicit operator MaximaExpr(long value)
    {
        return Integer(value);
    }

    public static implicit operator MaximaExpr(double value)
    {
        return Float(value);
    }
}

/// <summary>
/// Writes a <see cref="MaximaExpr"/> in Maxima linear syntax with the fewest parentheses that
/// keep Maxima's reading of it unchanged.
/// </summary>
internal static class MaximaExprPrinter
{
    // Binding powers, taken from Maxima's parser (lbp values)
    internal const int PrecOr = 60;
    internal const int PrecAnd = 65;
    internal const int PrecNot = 70;
    internal const int PrecRelation = 80;
    internal const int PrecSum = 100;
    internal const int PrecProduct = 120;
    internal const int PrecDot = 130;
    internal const int PrecNegation = 134;
    internal const int PrecPower = 140;
    internal const int PrecPostfix = 160;
    internal const int PrecAtom = 1000;

    private static readonly Dictionary<string, int> RelationOps = new()
    {
        ["="] = PrecRelation,
        ["#"] = PrecRelation,
        ["<"] = PrecRelation,
        ["<="] = PrecRelation,
        [">"] = PrecRelation,
        [">="] = PrecRelation
    };


    public static string Print(MaximaExpr expr)
    {
        var sb = new StringBuilder();
        Write(sb, expr);
        return sb.ToString();
    }

    internal static int Precedence(MaximaExpr expr)
    {
        switch (expr.Kind)
        {
            case MaximaExprKind.Integer:
                return expr.IntegerValue.Sign < 0 ? PrecNegation : PrecAtom;

            case MaximaExprKind.Float:
                return expr.FloatValue < 0 || (expr.FloatValue == 0 && double.IsNegative(expr.FloatValue)) ? PrecNegation : PrecAtom;

            case MaximaExprKind.Symbol:
            case MaximaExprKind.String:
                return PrecAtom;
        }

        var argsCount = expr.Args.Count;

        return expr.Head switch
        {
            "+" when argsCount >= 2 => PrecSum,
            "*" when argsCount >= 2 => PrecProduct,
            "/" when argsCount == 2 => PrecProduct,
            "-" when argsCount == 1 => PrecNegation,
            "-" when argsCount == 2 => PrecSum,
            "^" when argsCount == 2 => PrecPower,
            "." when argsCount == 2 => PrecDot,
            "!" when argsCount == 1 => PrecPostfix,
            "and" when argsCount >= 2 => PrecAnd,
            "or" when argsCount >= 2 => PrecOr,
            "not" when argsCount == 1 => PrecNot,
            _ when argsCount == 2 && RelationOps.TryGetValue(expr.Head, out var p) => p,
            _ => PrecAtom
        };
    }

    private static void WriteWrapped(StringBuilder sb, MaximaExpr expr, bool wrap)
    {
        if (wrap) sb.Append('(');
        Write(sb, expr);
        if (wrap) sb.Append(')');
    }

    private static void Write(StringBuilder sb, MaximaExpr expr)
    {
        switch (expr.Kind)
        {
            case MaximaExprKind.Integer:
            case MaximaExprKind.Float:
            case MaximaExprKind.Symbol:
                sb.Append(expr.Head);
                return;

            case MaximaExprKind.String:
                sb.Append('"')
                    .Append(expr.Head.Replace("\\", @"\\").Replace("\"", "\\\""))
                    .Append('"');
                return;
        }

        var head = expr.Head;
        var args = expr.Args;
        var prec = Precedence(expr);

        if (prec == PrecAtom)
        {
            WriteCallForm(sb, expr);
            return;
        }

        switch (head)
        {
            case "+" when args.Count == 2 || args.Count > 2:
                WriteWrapped(sb, args[0], Precedence(args[0]) < PrecSum);

                for (var i = 1; i < args.Count; i++)
                {
                    var arg = args[i];

                    if (arg.IsNegation(out var negated))
                    {
                        sb.Append('-');
                        WriteWrapped(sb, negated, Precedence(negated) <= PrecSum);
                    }
                    else if (arg.IsNumber && Precedence(arg) == PrecNegation)
                    {
                        sb.Append(arg.Head); // the text already starts with '-'
                    }
                    else
                    {
                        sb.Append('+');
                        WriteWrapped(sb, arg, Precedence(arg) <= PrecSum);
                    }
                }

                return;

            case "-" when args.Count == 2:
                WriteWrapped(sb, args[0], Precedence(args[0]) < PrecSum);
                sb.Append('-');
                WriteWrapped(sb, args[1], Precedence(args[1]) <= PrecSum);
                return;

            case "-" when args.Count == 1:
                sb.Append('-');
                WriteWrapped(sb, args[0], Precedence(args[0]) < PrecProduct || Precedence(args[0]) == PrecNegation);
                return;

            case "*":
                for (var i = 0; i < args.Count; i++)
                {
                    if (i > 0) sb.Append('*');

                    var argPrec = Precedence(args[i]);
                    WriteWrapped(sb, args[i], argPrec < PrecProduct || (i > 0 && argPrec == PrecNegation));
                }

                return;

            case "/":
                WriteWrapped(sb, args[0], Precedence(args[0]) < PrecProduct);
                sb.Append('/');
                WriteWrapped(sb, args[1], Precedence(args[1]) <= PrecProduct || Precedence(args[1]) == PrecNegation);
                return;

            case "^":
                WriteWrapped(sb, args[0], Precedence(args[0]) <= PrecPower);
                sb.Append('^');
                WriteWrapped(sb, args[1], Precedence(args[1]) < PrecPower);
                return;

            case ".":
                WriteWrapped(sb, args[0], Precedence(args[0]) <= PrecDot);
                sb.Append(" . ");
                WriteWrapped(sb, args[1], Precedence(args[1]) <= PrecDot);
                return;

            case "!":
                WriteWrapped(sb, args[0], Precedence(args[0]) < PrecAtom);
                sb.Append('!');
                return;

            case "not":
                sb.Append("not ");
                WriteWrapped(sb, args[0], Precedence(args[0]) < PrecNot);
                return;

            case "and":
            case "or":
                for (var i = 0; i < args.Count; i++)
                {
                    if (i > 0) sb.Append(' ').Append(head).Append(' ');
                    WriteWrapped(sb, args[i], Precedence(args[i]) <= prec);
                }

                return;

            default:
                // Relations
                WriteWrapped(sb, args[0], Precedence(args[0]) <= prec);
                sb.Append(' ').Append(head).Append(' ');
                WriteWrapped(sb, args[1], Precedence(args[1]) <= prec);
                return;
        }
    }

    private static void WriteCallForm(StringBuilder sb, MaximaExpr expr)
    {
        var args = expr.Args;

        if (expr.Head == MaximaExpr.ListHead)
        {
            sb.Append('[');
            WriteArgs(sb, args, 0);
            sb.Append(']');
            return;
        }

        if (expr.Head == MaximaExpr.SubscriptHead)
        {
            WriteWrapped(sb, args[0], !args[0].IsSymbol);
            sb.Append('[');
            WriteArgs(sb, args, 1);
            sb.Append(']');
            return;
        }

        // Operators used with an unusual number of arguments are written in function form
        if (IsOperatorName(expr.Head))
            sb.Append('"').Append(expr.Head).Append('"');
        else
            sb.Append(expr.Head);

        sb.Append('(');
        WriteArgs(sb, args, 0);
        sb.Append(')');
    }

    private static void WriteArgs(StringBuilder sb, IReadOnlyList<MaximaExpr> args, int start)
    {
        for (var i = start; i < args.Count; i++)
        {
            if (i > start) sb.Append(',');
            Write(sb, args[i]);
        }
    }

    private static bool IsOperatorName(string head)
    {
        return head is "+" or "-" or "*" or "/" or "^" or "." or "!" or "and" or "or" or "not"
            || RelationOps.ContainsKey(head);
    }
}
