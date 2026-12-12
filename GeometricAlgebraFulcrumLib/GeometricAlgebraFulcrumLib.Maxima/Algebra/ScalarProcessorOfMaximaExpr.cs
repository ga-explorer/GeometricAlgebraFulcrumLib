#nullable enable

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Generic;
using GeometricAlgebraFulcrumLib.Maxima.MetaProgramming;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Processors;

namespace GeometricAlgebraFulcrumLib.Maxima.Algebra;

/// <summary>
/// How <see cref="ScalarProcessorOfMaximaExpr"/> simplifies the result of each operation.
/// </summary>
public enum MaximaSimplificationMode
{
    /// <summary>Only Maxima's automatic simplification, done on every evaluation. Fastest.</summary>
    Evaluate,

    /// <summary><c>ratsimp</c>, plus <c>trigsimp</c> when it helps (<c>gaful_simplify</c>). The default.</summary>
    Simplify,

    /// <summary>Several simplifiers, keeping the shortest result (<c>gaful_fullsimplify</c>). Slowest.</summary>
    FullSimplify
}

/// <summary>
/// A symbolic scalar processor whose scalars are Maxima expressions. It lets every algebra in the
/// library (geometric algebra, linear algebra, polynomials, ...) compute symbolically with Maxima,
/// as <c>ScalarProcessorOfWolframExpr</c> does with Mathematica.
/// </summary>
/// <remarks>
/// <para>
/// Each operation builds the expression in C#, sends it to Maxima and parses the simplified
/// result. Trivial cases (adding zero, multiplying by zero or one, negating zero) are answered
/// without Maxima, and results are memoized by the text of the request, so repeated operations
/// cost one dictionary lookup. Clear the memo with <see cref="ClearCache"/> after changing global
/// assumptions.
/// </para>
/// <para>
/// <see cref="SimplificationMode"/> picks the simplifier, and <see cref="SimplificationFunc"/>
/// replaces it with any function.
/// </para>
/// </remarks>
public sealed class ScalarProcessorOfMaximaExpr
    : ISymbolicScalarProcessor<MaximaExpr>
{
    /// <summary>The shared instance, using <see cref="MaximaInterface.DefaultCas"/>.</summary>
    public static ScalarProcessorOfMaximaExpr Instance { get; }
        = new ScalarProcessorOfMaximaExpr();


    private readonly ConcurrentDictionary<string, MaximaExpr> _cache = new();


    public double DefaultTolerance
    {
        get;
        set
        {
            if (value.IsNaN() || value.Abs() > 1)
                throw new ArgumentException(nameof(value));

            field = value.Abs();
        }
    } = 1e-12;

    /// <summary>The simplifier applied after each operation. Default: <see cref="MaximaSimplificationMode.Simplify"/>.</summary>
    public MaximaSimplificationMode SimplificationMode
    {
        get;
        set
        {
            if (field == value) return;

            field = value;
            ClearCache();
        }
    } = MaximaSimplificationMode.Simplify;

    /// <summary>When set, replaces <see cref="SimplificationMode"/>: each result is passed through this function.</summary>
    public Func<MaximaExpr, MaximaExpr>? SimplificationFunc
    {
        get;
        set
        {
            field = value;
            ClearCache();
        }
    }

    /// <summary>The largest number of memoized results kept. Default: 200,000.</summary>
    public int CacheCapacity { get; set; } = 200_000;

    /// <summary>The number of operations answered from the memo.</summary>
    public long CacheHits { get; private set; }

    public bool IsNumeric
        => false;

    public bool IsSymbolic
        => true;

    public Scalar<MaximaExpr> Zero { get; }
    public Scalar<MaximaExpr> PositiveInfinity { get; }
    public Scalar<MaximaExpr> NegativeInfinity { get; }
    public Scalar<MaximaExpr> One { get; }
    public Scalar<MaximaExpr> MinusOne { get; }
    public Scalar<MaximaExpr> Two { get; }
    public Scalar<MaximaExpr> MinusTwo { get; }
    public Scalar<MaximaExpr> Ten { get; }
    public Scalar<MaximaExpr> MinusTen { get; }
    public Scalar<MaximaExpr> Pi { get; }
    public Scalar<MaximaExpr> PiTimes2 { get; }
    public Scalar<MaximaExpr> PiTimes4 { get; }
    public Scalar<MaximaExpr> PiOver2 { get; }
    public Scalar<MaximaExpr> E { get; }
    public Scalar<MaximaExpr> DegreeToRadianFactor { get; }
    public Scalar<MaximaExpr> RadianToDegreeFactor { get; }

    public MaximaExpr ZeroValue
        => MaximaExpr.Zero;

    public MaximaExpr PositiveInfinityValue
        => MaximaExpr.Infinity;

    public MaximaExpr NegativeInfinityValue
        => MaximaExpr.MinusInfinity;

    public MaximaExpr OneValue
        => MaximaExpr.One;

    public MaximaExpr MinusOneValue
        => MaximaExpr.MinusOne;

    public MaximaExpr TwoValue
        => MaximaExpr.Two;

    public MaximaExpr MinusTwoValue { get; }
        = MaximaExpr.Integer(-2);

    public MaximaExpr TenValue { get; }
        = MaximaExpr.Integer(10);

    public MaximaExpr MinusTenValue { get; }
        = MaximaExpr.Integer(-10);

    public MaximaExpr PiValue
        => MaximaExpr.Pi;

    public MaximaExpr PiTimes2Value { get; }
        = MaximaExpr.Parse("2*%pi");

    public MaximaExpr PiTimes4Value { get; }
        = MaximaExpr.Parse("4*%pi");

    public MaximaExpr PiOver2Value { get; }
        = MaximaExpr.Parse("%pi/2");

    public MaximaExpr EValue
        => MaximaExpr.E;

    public MaximaExpr DegreeToRadianFactorValue { get; }
        = MaximaExpr.Parse("%pi/180");

    public MaximaExpr RadianToDegreeFactorValue { get; }
        = MaximaExpr.Parse("180/%pi");


    private ScalarProcessorOfMaximaExpr()
    {
        Zero = this.ScalarFromValue(ZeroValue);
        One = this.ScalarFromValue(OneValue);
        MinusOne = this.ScalarFromValue(MinusOneValue);
        Two = this.ScalarFromValue(TwoValue);
        MinusTwo = this.ScalarFromValue(MinusTwoValue);
        Ten = this.ScalarFromValue(TenValue);
        MinusTen = this.ScalarFromValue(MinusTenValue);
        Pi = this.ScalarFromValue(PiValue);
        E = this.ScalarFromValue(EValue);
        PiTimes2 = this.ScalarFromValue(PiTimes2Value);
        PiTimes4 = this.ScalarFromValue(PiTimes4Value);
        PiOver2 = this.ScalarFromValue(PiOver2Value);
        DegreeToRadianFactor = this.ScalarFromValue(DegreeToRadianFactorValue);
        RadianToDegreeFactor = this.ScalarFromValue(RadianToDegreeFactorValue);
        PositiveInfinity = this.ScalarFromValue(PositiveInfinityValue);
        NegativeInfinity = this.ScalarFromValue(NegativeInfinityValue);
    }


    /// <summary>Forgets memoized results, for example after changing global assumptions.</summary>
    public void ClearCache()
    {
        _cache.Clear();
    }

    /// <summary>Applies the configured simplifier to an expression, using the memo.</summary>
    public MaximaExpr Process(MaximaExpr expr)
    {
        if (expr.IsAtom) return expr;

        var key = expr.ToString();

        if (_cache.TryGetValue(key, out var cached))
        {
            CacheHits++;
            return cached;
        }

        MaximaExpr result;
        if (SimplificationFunc is not null)
        {
            result = SimplificationFunc(expr) ?? expr;
        }
        else
        {
            result = SimplificationMode switch
            {
                MaximaSimplificationMode.Evaluate => expr.Evaluate(),
                MaximaSimplificationMode.FullSimplify => expr.FullSimplify(),
                _ => expr.Simplify()
            };
        }

        if (result.IsSymbol && result.Head is "und" or "ind" or "infinity")
            throw new InvalidOperationException($"Maxima found '{expr}' to be undefined ({result.Head})");

        if (_cache.Count >= CacheCapacity)
            _cache.Clear();

        _cache[key] = result;

        return result;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Scalar<MaximaExpr> PostProcessScalar(MaximaExpr expr)
    {
        return this.ScalarFromValue(Process(expr));
    }

    public Scalar<MaximaExpr> Add(MaximaExpr scalar1, MaximaExpr scalar2)
    {
        if (scalar1.IsZero()) return this.ScalarFromValue(scalar2);
        if (scalar2.IsZero()) return this.ScalarFromValue(scalar1);

        return PostProcessScalar(MaximaExpr.Call("+", scalar1, scalar2));
    }

    public Scalar<MaximaExpr> Subtract(MaximaExpr scalar1, MaximaExpr scalar2)
    {
        if (scalar2.IsZero()) return this.ScalarFromValue(scalar1);
        if (scalar1.IsZero()) return Negative(scalar2);

        return PostProcessScalar(MaximaExpr.Call("+", scalar1, MaximaExpr.Call("-", scalar2)));
    }

    public Scalar<MaximaExpr> Times(MaximaExpr scalar1, MaximaExpr scalar2)
    {
        if (scalar1.IsZero() || scalar2.IsZero()) return Zero;
        if (scalar1.IsOne()) return this.ScalarFromValue(scalar2);
        if (scalar2.IsOne()) return this.ScalarFromValue(scalar1);

        return PostProcessScalar(MaximaExpr.Call("*", scalar1, scalar2));
    }

    public Scalar<MaximaExpr> Divide(MaximaExpr scalar1, MaximaExpr scalar2)
    {
        if (scalar2.IsOne()) return this.ScalarFromValue(scalar1);
        if (scalar1.IsZero() && !scalar2.IsZero()) return Zero;

        return PostProcessScalar(MaximaExpr.Call("/", scalar1, scalar2));
    }

    public Scalar<MaximaExpr> Positive(MaximaExpr scalar)
    {
        return this.ScalarFromValue(scalar);
    }

    public Scalar<MaximaExpr> Negative(MaximaExpr scalar)
    {
        if (scalar.IsZero()) return Zero;
        if (scalar.IsInteger) return this.ScalarFromValue(MaximaExpr.Integer(-scalar.IntegerValue));
        if (scalar.IsFloat) return this.ScalarFromValue(MaximaExpr.Float(-scalar.FloatValue));
        if (scalar.IsNegation(out var arg)) return this.ScalarFromValue(arg);

        return PostProcessScalar(MaximaExpr.Call("-", scalar));
    }

    public Scalar<MaximaExpr> Inverse(MaximaExpr scalar)
    {
        return PostProcessScalar(MaximaExpr.Call("/", MaximaExpr.One, scalar));
    }

    public Scalar<MaximaExpr> Sign(MaximaExpr scalar)
    {
        return PostProcessScalar(MaximaExpr.Call("signum", scalar));
    }

    public Scalar<MaximaExpr> UnitStep(MaximaExpr scalar)
    {
        return PostProcessScalar(MaximaExpr.Call("unit_step", scalar));
    }

    public Scalar<MaximaExpr> Abs(MaximaExpr scalar)
    {
        return PostProcessScalar(MaximaExpr.Call("abs", scalar));
    }

    public Scalar<MaximaExpr> Sqrt(MaximaExpr scalar)
    {
        return PostProcessScalar(MaximaExpr.Call("sqrt", scalar));
    }

    public Scalar<MaximaExpr> SqrtOfAbs(MaximaExpr scalar)
    {
        return PostProcessScalar(MaximaExpr.Call("sqrt", MaximaExpr.Call("abs", scalar)));
    }

    public Scalar<MaximaExpr> Exp(MaximaExpr scalar)
    {
        return PostProcessScalar(MaximaExpr.Call("exp", scalar));
    }

    public Scalar<MaximaExpr> LogE(MaximaExpr scalar)
    {
        return PostProcessScalar(MaximaExpr.Call("log", scalar));
    }

    public Scalar<MaximaExpr> Log2(MaximaExpr scalar)
    {
        return PostProcessScalar(Mxs.Log2[scalar]);
    }

    public Scalar<MaximaExpr> Log10(MaximaExpr scalar)
    {
        return PostProcessScalar(Mxs.Log10[scalar]);
    }

    public Scalar<MaximaExpr> Power(MaximaExpr baseScalar, MaximaExpr scalar)
    {
        return PostProcessScalar(MaximaExpr.Call("^", baseScalar, scalar));
    }

    public Scalar<MaximaExpr> Log(MaximaExpr baseScalar, MaximaExpr scalar)
    {
        return PostProcessScalar(Mxs.Log[baseScalar, scalar]);
    }

    public Scalar<MaximaExpr> Cos(MaximaExpr scalar)
    {
        return PostProcessScalar(MaximaExpr.Call("cos", scalar));
    }

    public Scalar<MaximaExpr> Sin(MaximaExpr scalar)
    {
        return PostProcessScalar(MaximaExpr.Call("sin", scalar));
    }

    public Scalar<MaximaExpr> Tan(MaximaExpr scalar)
    {
        return PostProcessScalar(MaximaExpr.Call("tan", scalar));
    }

    public Scalar<MaximaExpr> Cosh(MaximaExpr scalar)
    {
        return PostProcessScalar(MaximaExpr.Call("cosh", scalar));
    }

    public Scalar<MaximaExpr> Sinh(MaximaExpr scalar)
    {
        return PostProcessScalar(MaximaExpr.Call("sinh", scalar));
    }

    public Scalar<MaximaExpr> Tanh(MaximaExpr scalar)
    {
        return PostProcessScalar(MaximaExpr.Call("tanh", scalar));
    }

    public bool IsValid(MaximaExpr scalar)
    {
        return scalar is not null && !(scalar.IsSymbol && scalar.Head is "und" or "ind");
    }

    public Scalar<MaximaExpr> ScalarFromText(string text)
    {
        return this.ScalarFromValue(text.ToExpr());
    }

    public Scalar<MaximaExpr> ScalarFromNumber(int value)
    {
        return this.ScalarFromValue(MaximaExpr.Integer(value));
    }

    public Scalar<MaximaExpr> ScalarFromNumber(uint value)
    {
        return this.ScalarFromValue(MaximaExpr.Integer(value));
    }

    public Scalar<MaximaExpr> ScalarFromNumber(long value)
    {
        return this.ScalarFromValue(MaximaExpr.Integer(value));
    }

    public Scalar<MaximaExpr> ScalarFromNumber(ulong value)
    {
        return this.ScalarFromValue(MaximaExpr.Integer(value));
    }

    public Scalar<MaximaExpr> ScalarFromNumber(float value)
    {
        return this.ScalarFromValue(value.ToExpr());
    }

    public Scalar<MaximaExpr> ScalarFromNumber(double value)
    {
        return this.ScalarFromValue(value.ToExpr());
    }

    public Scalar<MaximaExpr> ScalarFromRational(long numerator, long denominator)
    {
        return this.ScalarFromValue(MaximaExpr.Rational(numerator, denominator));
    }

    public Scalar<MaximaExpr> ScalarFromRandom(Random randomGenerator, double minValue, double maxValue)
    {
        var value = minValue + (maxValue - minValue) * randomGenerator.NextDouble();

        return this.ScalarFromValue(MaximaExpr.Float(value));
    }

    public double ToFloat64(MaximaExpr scalar)
    {
        return scalar.ToNumber();
    }

    public string ToText(MaximaExpr scalar)
    {
        return scalar.ToString();
    }

    public Scalar<MaximaExpr> VectorToRadians(MaximaExpr scalarX, MaximaExpr scalarY)
    {
        var scalar = PostProcessScalar(MaximaExpr.Call("atan2", scalarY, scalarX));

        if (scalar.IsNegative()) scalar += PiTimes2;

        return scalar;
    }

    public MaximaExpr Simplify(MaximaExpr scalar)
    {
        return scalar.Simplify();
    }

    public MaximaExpr GetSymbol(string symbolNameText)
    {
        return MaximaExpr.Symbol(symbolNameText);
    }

    public MaximaExpr MetaExpressionToScalar(IMetaExpression expression)
    {
        return MaximaFromMetaExpressionConverter.Instance.Convert(expression);
    }

    public IMetaExpression ScalarToMetaExpression(MetaContext context, MaximaExpr scalar)
    {
        return scalar.ToMetaExpression(context);
    }
}
