#nullable enable

using System.Collections;
using System.Numerics;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Generic;

namespace GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;

/// <summary>
/// A Maxima function or operator that builds expressions with indexer syntax, such as
/// <c>Mxs.Plus[a, b]</c>. Building doesn't evaluate anything: call <c>Evaluate()</c>,
/// <c>Simplify()</c> or <c>FullSimplify()</c> on the result to send it to Maxima.
/// </summary>
/// <remarks>
/// Arguments may be <see cref="MaximaExpr"/>, <see cref="IScalar{T}"/> of <see cref="MaximaExpr"/>,
/// integers, doubles, booleans, Maxima text (parsed, not evaluated), 2D arrays (which become
/// matrices), or sequences of these, which become lists.
/// </remarks>
public sealed class MaximaHead
{
    private readonly Func<MaximaExpr[], MaximaExpr> _builder;

    /// <summary>The Maxima name this head writes.</summary>
    public string Name { get; }


    internal MaximaHead(string name)
    {
        Name = name;
        _builder = args => MaximaExpr.Call(name, args);
    }

    internal MaximaHead(string name, Func<MaximaExpr[], MaximaExpr> builder)
    {
        Name = name;
        _builder = builder;
    }


    /// <summary>Builds the expression <c>Name(args...)</c>.</summary>
    public MaximaExpr this[params object[] args]
        => _builder(args.Select(ToMaximaExpr).ToArray());

    /// <summary>Converts a C# value into a Maxima expression.</summary>
    public static MaximaExpr ToMaximaExpr(object? value)
    {
        return value switch
        {
            null => throw new ArgumentNullException(nameof(value)),
            MaximaExpr e => e,
            IScalar<MaximaExpr> s => s.ScalarValue,
            MaximaHead h => MaximaExpr.Symbol(h.Name),
            bool b => b ? MaximaExpr.True : MaximaExpr.False,
            int i => MaximaExpr.Integer(i),
            uint i => MaximaExpr.Integer(i),
            long i => MaximaExpr.Integer(i),
            ulong i => MaximaExpr.Integer(i),
            BigInteger i => MaximaExpr.Integer(i),
            float f => MaximaExpr.Float(f),
            double d => MaximaExpr.Float(d),
            string text => MaximaExpr.Parse(text),
            MaximaExpr[,] array => array.ToMatrixExpr(),
            IEnumerable items => MaximaExpr.List(items.Cast<object>().Select(ToMaximaExpr).ToArray()),
            _ => MaximaExpr.Parse(value.ToString() ?? throw new ArgumentException("Unsupported value", nameof(value)))
        };
    }

    public override string ToString()
    {
        return Name;
    }
}

/// <summary>
/// Maxima function and operator heads, named as in Mathematica's <c>Mfs</c> factory so that code
/// written for Mathematica reads the same: <c>Mxs.Expand[Mxs.Times[a, b]]</c> builds
/// <c>expand(a*b)</c>. Where the Maxima function has a different name or argument order, the head
/// translates (for example <c>Mxs.D[f, t, 2]</c> builds <c>diff(f, t, 2)</c> and
/// <c>Mxs.ArcTan[x, y]</c> builds <c>atan2(y, x)</c>).
/// </summary>
public static class Mxs
{
    private static MaximaHead Op(string op)
    {
        return new MaximaHead(op, args => args.Length switch
        {
            0 => throw new ArgumentException($"'{op}' needs arguments"),
            1 => args[0],
            _ => MaximaExpr.Call(op, args)
        });
    }

    private static MaximaHead Fn(string name)
    {
        return new MaximaHead(name);
    }

    private static MaximaHead Fn(string name, Func<MaximaExpr[], MaximaExpr> builder)
    {
        return new MaximaHead(name, builder);
    }


    // Arithmetic

    /// <summary><c>a + b + ...</c></summary>
    public static MaximaHead Plus { get; } = Op("+");

    /// <summary><c>a * b * ...</c></summary>
    public static MaximaHead Times { get; } = Op("*");

    /// <summary><c>a - b</c></summary>
    public static MaximaHead Subtract { get; } =
        Fn("-", a => MaximaExpr.Call("+", a[0], MaximaExpr.Call("-", a[1])));

    /// <summary><c>a / b</c></summary>
    public static MaximaHead Divide { get; } =
        Fn("/", a => MaximaExpr.Call("/", a[0], a[1]));

    /// <summary><c>-a</c></summary>
    public static MaximaHead Minus { get; } =
        Fn("-", a => MaximaExpr.Call("-", a[0]));

    /// <summary><c>a ^ b</c></summary>
    public static MaximaHead Power { get; } =
        Fn("^", a => MaximaExpr.Call("^", a[0], a[1]));

    /// <summary>The exact rational <c>p/q</c>.</summary>
    public static MaximaHead Rational { get; } =
        Fn("/", a => a[0].IsInteger && a[1].IsInteger
            ? MaximaExpr.Rational(a[0].IntegerValue, a[1].IntegerValue)
            : MaximaExpr.Call("/", a[0], a[1]));

    /// <summary>The non-commutative (matrix) product <c>a . b</c>.</summary>
    public static MaximaHead Dot { get; } =
        Fn(".", a => a.Skip(1).Aggregate(a[0], (x, y) => MaximaExpr.Call(".", x, y)));

    /// <summary><c>sqrt(x)</c></summary>
    public static MaximaHead Sqrt { get; } = Fn("sqrt");

    /// <summary>The real cube root <c>x^(1/3)</c>.</summary>
    public static MaximaHead CubeRoot { get; } =
        Fn("^", a => MaximaExpr.Call("^", a[0], MaximaExpr.Rational(1, 3)));

    /// <summary><c>exp(x)</c></summary>
    public static MaximaHead Exp { get; } = Fn("exp");

    /// <summary><c>log(x)</c>, or <c>log(x)/log(b)</c> for <c>Log[b, x]</c>.</summary>
    public static MaximaHead Log { get; } =
        Fn("log", a => a.Length == 1
            ? MaximaExpr.Call("log", a[0])
            : MaximaExpr.Call("/", MaximaExpr.Call("log", a[1]), MaximaExpr.Call("log", a[0])));

    /// <summary><c>log(x)/log(2)</c></summary>
    public static MaximaHead Log2 { get; } =
        Fn("log", a => MaximaExpr.Call("/", MaximaExpr.Call("log", a[0]), MaximaExpr.Call("log", 2)));

    /// <summary><c>log(x)/log(10)</c></summary>
    public static MaximaHead Log10 { get; } =
        Fn("log", a => MaximaExpr.Call("/", MaximaExpr.Call("log", a[0]), MaximaExpr.Call("log", 10)));

    /// <summary><c>abs(x)</c></summary>
    public static MaximaHead Abs { get; } = Fn("abs");

    /// <summary><c>signum(x)</c></summary>
    public static MaximaHead Sign { get; } = Fn("signum");

    /// <summary><c>unit_step(x)</c></summary>
    public static MaximaHead UnitStep { get; } = Fn("unit_step");

    /// <summary><c>realpart(x)</c></summary>
    public static MaximaHead Re { get; } = Fn("realpart");

    /// <summary><c>imagpart(x)</c></summary>
    public static MaximaHead Im { get; } = Fn("imagpart");

    /// <summary><c>conjugate(x)</c></summary>
    public static MaximaHead Conjugate { get; } = Fn("conjugate");


    // Trigonometric and hyperbolic functions

    public static MaximaHead Sin { get; } = Fn("sin");
    public static MaximaHead Cos { get; } = Fn("cos");
    public static MaximaHead Tan { get; } = Fn("tan");
    public static MaximaHead Cot { get; } = Fn("cot");
    public static MaximaHead Sec { get; } = Fn("sec");
    public static MaximaHead Csc { get; } = Fn("csc");
    public static MaximaHead ArcSin { get; } = Fn("asin");
    public static MaximaHead ArcCos { get; } = Fn("acos");

    /// <summary><c>atan(x)</c>, or <c>atan2(y, x)</c> for the two-argument Mathematica form <c>ArcTan[x, y]</c>.</summary>
    public static MaximaHead ArcTan { get; } =
        Fn("atan", a => a.Length == 1
            ? MaximaExpr.Call("atan", a[0])
            : MaximaExpr.Call("atan2", a[1], a[0]));

    /// <summary><c>atan2(y, x)</c> in Maxima's own argument order.</summary>
    public static MaximaHead ArcTan2 { get; } = Fn("atan2");

    public static MaximaHead Sinh { get; } = Fn("sinh");
    public static MaximaHead Cosh { get; } = Fn("cosh");
    public static MaximaHead Tanh { get; } = Fn("tanh");


    // Logic and relations

    public static MaximaHead Equal { get; } = Fn("=", a => MaximaExpr.Call("=", a[0], a[1]));
    public static MaximaHead Unequal { get; } = Fn("#", a => MaximaExpr.Call("#", a[0], a[1]));
    public static MaximaHead Less { get; } = Fn("<", a => MaximaExpr.Call("<", a[0], a[1]));
    public static MaximaHead LessEqual { get; } = Fn("<=", a => MaximaExpr.Call("<=", a[0], a[1]));
    public static MaximaHead Greater { get; } = Fn(">", a => MaximaExpr.Call(">", a[0], a[1]));
    public static MaximaHead GreaterEqual { get; } = Fn(">=", a => MaximaExpr.Call(">=", a[0], a[1]));
    public static MaximaHead And { get; } = Op("and");
    public static MaximaHead Or { get; } = Op("or");
    public static MaximaHead Not { get; } = Fn("not", a => MaximaExpr.Call("not", a[0]));


    // Lists and matrices

    /// <summary><c>[a, b, ...]</c></summary>
    public static MaximaHead List { get; } = Fn("[", MaximaExpr.List);

    /// <summary><c>matrix([..], [..], ...)</c> from row lists.</summary>
    public static MaximaHead Matrix { get; } = Fn("matrix");

    /// <summary><c>determinant(m)</c></summary>
    public static MaximaHead Det { get; } = Fn("determinant");

    /// <summary><c>transpose(m)</c></summary>
    public static MaximaHead Transpose { get; } = Fn("transpose");

    /// <summary><c>invert(m)</c></summary>
    public static MaximaHead Inverse { get; } = Fn("invert");

    /// <summary><c>eigenvalues(m)</c></summary>
    public static MaximaHead Eigenvalues { get; } = Fn("eigenvalues");

    /// <summary><c>eigenvectors(m)</c></summary>
    public static MaximaHead Eigenvectors { get; } = Fn("eigenvectors");


    // Algebra and calculus

    /// <summary><c>expand(e)</c></summary>
    public static MaximaHead Expand { get; } = Fn("expand");

    /// <summary><c>factor(e)</c></summary>
    public static MaximaHead Factor { get; } = Fn("factor");

    /// <summary><c>ratsimp(e)</c></summary>
    public static MaximaHead RatSimp { get; } = Fn("ratsimp");

    /// <summary>The session's simplifier <c>gaful_simplify(e)</c>.</summary>
    public static MaximaHead Simplify { get; } = Fn("gaful_simplify");

    /// <summary>The session's thorough simplifier <c>gaful_fullsimplify(e)</c>.</summary>
    public static MaximaHead FullSimplify { get; } = Fn("gaful_fullsimplify");

    /// <summary><c>trigexpand(e)</c></summary>
    public static MaximaHead TrigExpand { get; } = Fn("trigexpand");

    /// <summary><c>trigreduce(e)</c></summary>
    public static MaximaHead TrigReduce { get; } = Fn("trigreduce");

    /// <summary><c>exponentialize(e)</c>: trigonometric functions to exponentials.</summary>
    public static MaximaHead TrigToExp { get; } = Fn("exponentialize");

    /// <summary><c>demoivre(e)</c>: complex exponentials to trigonometric functions.</summary>
    public static MaximaHead ExpToTrig { get; } = Fn("demoivre");

    /// <summary>
    /// Groups the terms of <c>e</c> by powers of <c>x</c>: <c>ratdisrep(rat(e, x))</c>. This is the
    /// counterpart of Mathematica's <c>Collect[e, x]</c>.
    /// </summary>
    public static MaximaHead Collect { get; } =
        Fn("rat", a => MaximaExpr.Call("ratdisrep", MaximaExpr.Call("rat", a)));

    /// <summary>
    /// <c>diff(f, x)</c>, <c>diff(f, x, n)</c>. Also accepts Mathematica's form <c>D[f, {x, n}]</c>.
    /// </summary>
    public static MaximaHead D { get; } =
        Fn("diff", a =>
        {
            if (a.Length == 2 && a[1].IsList)
                return MaximaExpr.Call("diff", [a[0], .. a[1].Args]);

            return MaximaExpr.Call("diff", a);
        });

    /// <summary>
    /// <c>integrate(f, x)</c> or <c>integrate(f, x, a, b)</c>. Also accepts Mathematica's form
    /// <c>Integrate[f, {x, a, b}]</c>.
    /// </summary>
    public static MaximaHead Integrate { get; } =
        Fn("integrate", a =>
        {
            if (a.Length == 2 && a[1].IsList)
                return MaximaExpr.Call("integrate", [a[0], .. a[1].Args]);

            return MaximaExpr.Call("integrate", a);
        });

    /// <summary><c>subst(value, variable, e)</c></summary>
    public static MaximaHead Subst { get; } = Fn("subst");

    /// <summary><c>solve(eqs, vars)</c></summary>
    public static MaximaHead Solve { get; } = Fn("solve");

    /// <summary>
    /// Mathematica's <c>ToRadicals</c> turns <c>Root</c> objects into radicals. Maxima's solvers already
    /// answer in radicals, so this head returns its argument unchanged.
    /// </summary>
    public static MaximaHead ToRadicals { get; } = Fn("identity", a => a[0]);

    /// <summary><c>float(e)</c>, a numeric approximation.</summary>
    public static MaximaHead N { get; } = Fn("float");

    /// <summary><c>tex1(e)</c>, the LaTeX text of an expression.</summary>
    public static MaximaHead TeXForm { get; } = Fn("tex1");
}
