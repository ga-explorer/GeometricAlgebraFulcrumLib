#nullable enable

using System.Globalization;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Generic;
using GeometricAlgebraFulcrumLib.Maxima.Algebra;

namespace GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;

/// <summary>
/// Extension methods for building, evaluating and simplifying <see cref="MaximaExpr"/> values.
/// They mirror the Mathematica library's <c>MathematicaUtils</c> so that code moves between the
/// two with few changes. Every method that evaluates uses <see cref="MaximaInterface.DefaultCas"/>.
/// </summary>
public static class MaximaUtils
{
    /// <summary>The shared Maxima interface.</summary>
    public static MaximaInterface Cas
        => MaximaInterface.DefaultCas;

    /// <summary>The scalar processor for Maxima expressions.</summary>
    public static ScalarProcessorOfMaximaExpr ScalarProcessor
        => ScalarProcessorOfMaximaExpr.Instance;


    // Creating expressions

    /// <summary>Creates an integer expression.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static MaximaExpr ToExpr(this int value)
    {
        return MaximaExpr.Integer(value);
    }

    /// <summary>Creates an integer expression.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static MaximaExpr ToExpr(this uint value)
    {
        return MaximaExpr.Integer(value);
    }

    /// <summary>Creates an integer expression.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static MaximaExpr ToExpr(this long value)
    {
        return MaximaExpr.Integer(value);
    }

    /// <summary>Creates an integer expression.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static MaximaExpr ToExpr(this ulong value)
    {
        return MaximaExpr.Integer(value);
    }

    /// <summary>Creates a float expression; a whole number becomes an exact integer.</summary>
    public static MaximaExpr ToExpr(this double value)
    {
        if (double.IsFinite(value) && Math.Abs(value) < 1e15 && value == Math.Truncate(value))
            return MaximaExpr.Integer((long)value);

        return MaximaExpr.Float(value);
    }

    /// <summary>Creates a float expression; a whole number becomes an exact integer.</summary>
    public static MaximaExpr ToExpr(this float value)
    {
        return ((double)value).ToExpr();
    }

    /// <summary>Creates <c>true</c> or <c>false</c>.</summary>
    public static MaximaExpr ToExpr(this bool value)
    {
        return value ? MaximaExpr.True : MaximaExpr.False;
    }

    /// <summary>
    /// Reads Maxima text into an expression. A number or a symbol is returned as it is; anything
    /// else is evaluated by Maxima, as Mathematica's <c>ToExpr</c> does for its text.
    /// </summary>
    public static MaximaExpr ToExpr(this string text)
    {
        var expr = MaximaExpr.Parse(text);

        return expr.IsAtom ? expr : Cas.Evaluate(expr);
    }

    /// <summary>Reads Maxima text into an expression without evaluating it.</summary>
    public static MaximaExpr ParseExpr(this string text)
    {
        return MaximaExpr.Parse(text);
    }

    /// <summary>Creates a symbol.</summary>
    public static MaximaExpr ToSymbolExpr(this string symbolName)
    {
        return MaximaExpr.Symbol(symbolName);
    }

    /// <summary>Creates symbols.</summary>
    public static IEnumerable<MaximaExpr> ToSymbolExprList(this IEnumerable<string> symbolNames)
    {
        return symbolNames.Select(MaximaExpr.Symbol);
    }

    /// <summary>Creates a list <c>[a, b, ...]</c>.</summary>
    public static MaximaExpr ToListExpr(this IEnumerable<MaximaExpr> items)
    {
        return MaximaExpr.List(items.ToArray());
    }

    /// <summary>Creates a list <c>[a, b, ...]</c>; Mathematica's name for it.</summary>
    public static MaximaExpr ToVectorExpr(this IEnumerable<MaximaExpr> items)
    {
        return MaximaExpr.List(items.ToArray());
    }

    /// <summary>Creates a one-row matrix.</summary>
    public static MaximaExpr ToRowVectorMatrixExpr(this IEnumerable<MaximaExpr> items)
    {
        return MaximaExpr.Call("matrix", MaximaExpr.List(items.ToArray()));
    }

    /// <summary>Creates a one-column matrix.</summary>
    public static MaximaExpr ToColumnVectorMatrixExpr(this IEnumerable<MaximaExpr> items)
    {
        return MaximaExpr.Call("matrix", items.Select(i => MaximaExpr.List(i)).ToArray());
    }

    /// <summary>Creates <c>matrix([..], [..], ...)</c> from a 2D array.</summary>
    public static MaximaExpr ToMatrixExpr(this MaximaExpr[,] array)
    {
        var rowsCount = array.GetLength(0);
        var colsCount = array.GetLength(1);

        var rows = new MaximaExpr[rowsCount];
        for (var i = 0; i < rowsCount; i++)
        {
            var row = new MaximaExpr[colsCount];
            for (var j = 0; j < colsCount; j++)
                row[j] = array[i, j];

            rows[i] = MaximaExpr.List(row);
        }

        return MaximaExpr.Call("matrix", rows);
    }

    /// <summary>Reads a Maxima <c>matrix(...)</c> into a 2D array.</summary>
    public static MaximaExpr[,] MatrixExprToArray(this MaximaExpr matrix)
    {
        if (!matrix.IsCallTo("matrix"))
            matrix = matrix.Evaluate();

        if (!matrix.IsCallTo("matrix"))
            throw new ArgumentException($"Not a matrix: {matrix}", nameof(matrix));

        var rowsCount = matrix.ArgsCount;
        var colsCount = rowsCount == 0 ? 0 : matrix[0].ArgsCount;

        var array = new MaximaExpr[rowsCount, colsCount];
        for (var i = 0; i < rowsCount; i++)
        for (var j = 0; j < colsCount; j++)
            array[i, j] = matrix[i][j];

        return array;
    }

    /// <summary>The determinant of a square array.</summary>
    public static MaximaExpr MatrixDeterminant(this MaximaExpr[,] array)
    {
        return Mxs.Det[array.ToMatrixExpr()].Simplify();
    }

    /// <summary>Builds <c>name(args...)</c> without evaluating it.</summary>
    public static MaximaExpr ApplyTo(this string functionName, params object[] args)
    {
        return MaximaExpr.Call(functionName, args.Select(MaximaHead.ToMaximaExpr).ToArray());
    }


    // Evaluating

    /// <summary>Evaluates the expression in Maxima.</summary>
    public static MaximaExpr Evaluate(this MaximaExpr expr)
    {
        return Cas.Evaluate(expr);
    }

    /// <summary>Evaluates the expression in Maxima and returns its linear text.</summary>
    public static string EvaluateToText(this MaximaExpr expr)
    {
        return Cas.EvaluateToString(expr.ToString());
    }

    /// <summary>
    /// The numeric value of the expression, or <paramref name="invalidValue"/> when it isn't a real
    /// number (for example when it still has free symbols).
    /// </summary>
    public static double ToNumber(this MaximaExpr expr, double invalidValue = double.NaN)
    {
        if (expr is null) return invalidValue;

        var literal = expr.ToLiteralDouble();
        if (!double.IsNaN(literal)) return literal;

        if (expr.IsSymbol)
        {
            switch (expr.Head)
            {
                case "%pi": return Math.PI;
                case "%e": return Math.E;
                case "inf": return double.PositiveInfinity;
                case "minf": return double.NegativeInfinity;
                case "%i":
                case "und":
                case "ind":
                case "infinity":
                    return invalidValue;
            }

            if (!expr.Head.StartsWith('%')) return invalidValue;
        }

        string text;
        try
        {
            text = Cas.EvaluateToString($"float(ev({expr}, numer))");
        }
        catch (MaximaException)
        {
            return invalidValue;
        }

        return double.TryParse(text.Replace('b', 'E').Replace('d', 'E'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? value
            : invalidValue;
    }

    /// <summary>The numeric value of the expression; throws when it isn't a real number.</summary>
    public static double EvaluateToDouble(this MaximaExpr expr)
    {
        var value = expr.ToNumber();

        return double.IsNaN(value)
            ? throw new InvalidOperationException($"'{expr}' is not a real number")
            : value;
    }

    /// <summary>A numeric approximation, as an expression: <c>float(e)</c>.</summary>
    public static MaximaExpr N(this MaximaExpr expr)
    {
        return Mxs.N[expr].Evaluate();
    }


    // Simplifying

    private static MaximaExpr ApplyEquations(MaximaExpr expr, IReadOnlyList<MaximaExpr> equations)
    {
        if (equations.Count == 0) return expr;

        return MaximaExpr.Call("gaful_scsimp", expr, MaximaExpr.List(equations.ToArray())).Evaluate();
    }

    private static (List<MaximaExpr> facts, List<MaximaExpr> equations) SplitAssumptions(MaximaExpr assumptions)
    {
        var facts = new List<MaximaExpr>();
        var equations = new List<MaximaExpr>();

        void Visit(MaximaExpr e)
        {
            if (e.IsCallTo("and"))
            {
                foreach (var a in e.Args) Visit(a);
                return;
            }

            if (e.IsSymbol && e.Head == "true") return;

            if (e.IsCallTo("=", 2)) equations.Add(e);
            else facts.Add(e);
        }

        Visit(assumptions);

        return (facts, equations);
    }

    /// <summary>
    /// Runs <paramref name="functionName"/> on the expression with temporary assumptions: facts go
    /// to Maxima's <c>assume</c> in a context that is removed afterwards, and equations are applied
    /// with <c>ratsubst</c>.
    /// </summary>
    private static MaximaExpr SimplifyWith(MaximaExpr expr, string functionName, MaximaExpr? assumptions)
    {
        var (facts, equations) = assumptions is null
            ? (new List<MaximaExpr>(), new List<MaximaExpr>())
            : SplitAssumptions(assumptions);

        equations.AddRange(Cas.GlobalEquations);

        // Apply equations first so that simplification works on the reduced form, then again after
        var input = ApplyEquations(expr, equations);
        var call = MaximaExpr.Call(functionName, input);

        MaximaExpr result;
        if (facts.Count == 0)
        {
            result = call.Evaluate();
        }
        else
        {
            var assumeText = string.Join(",", facts.Select(f => f.IsCallTo("declare") ? f.ToString() : $"assume({f})"));

            // The temporary context is removed whether or not the simplification succeeds
            result = Cas.Evaluate(
                $"block([gaful_v], supcontext(gaful_tmp), {assumeText}, gaful_v: errcatch({call}), killcontext(gaful_tmp), " +
                "if gaful_v = [] then error(\"simplification failed\") else first(gaful_v))"
            );
        }

        return ApplyEquations(result, equations);
    }

    /// <summary>
    /// Simplifies with <c>ratsimp</c>, then <c>trigsimp</c> when that helps, applying any global
    /// equations. This is the counterpart of Mathematica's <c>Simplify</c>.
    /// </summary>
    public static MaximaExpr Simplify(this MaximaExpr expr)
    {
        if (expr.IsAtom) return expr;

        return SimplifyWith(expr, "gaful_simplify", null);
    }

    /// <summary>Simplifies using extra assumptions, such as <c>a &gt; 0 and u1^2+u2^2 = 1</c>.</summary>
    public static MaximaExpr Simplify(this MaximaExpr expr, MaximaExpr assumptions)
    {
        if (expr.IsAtom) return expr;

        return SimplifyWith(expr, "gaful_simplify", assumptions);
    }

    /// <summary>
    /// Tries several of Maxima's simplifiers and keeps the shortest result. This is the
    /// counterpart of Mathematica's <c>FullSimplify</c>, and is slower than <see cref="Simplify(MaximaExpr)"/>.
    /// </summary>
    public static MaximaExpr FullSimplify(this MaximaExpr expr)
    {
        if (expr.IsAtom) return expr;

        return SimplifyWith(expr, "gaful_fullsimplify", null);
    }

    /// <summary>Like <see cref="FullSimplify(MaximaExpr)"/> with extra assumptions.</summary>
    public static MaximaExpr FullSimplify(this MaximaExpr expr, MaximaExpr assumptions)
    {
        if (expr.IsAtom) return expr;

        return SimplifyWith(expr, "gaful_fullsimplify", assumptions);
    }

    /// <summary>Evaluates Maxima text and simplifies it.</summary>
    public static MaximaExpr SimplifyToExpr(this string text)
    {
        return MaximaExpr.Parse(text).Simplify();
    }

    /// <summary>Evaluates Maxima text and simplifies it thoroughly.</summary>
    public static MaximaExpr FullSimplifyToExpr(this string text)
    {
        return MaximaExpr.Parse(text).FullSimplify();
    }

    /// <summary><c>expand(e)</c></summary>
    public static MaximaExpr Expand(this MaximaExpr expr)
    {
        return Mxs.Expand[expr].Evaluate();
    }

    /// <summary><c>factor(e)</c></summary>
    public static MaximaExpr Factor(this MaximaExpr expr)
    {
        return Mxs.Factor[expr].Evaluate();
    }

    /// <summary><c>trigexpand(e)</c></summary>
    public static MaximaExpr TrigExpand(this MaximaExpr expr)
    {
        return Mxs.TrigExpand[expr].Evaluate();
    }

    /// <summary><c>trigreduce(e)</c></summary>
    public static MaximaExpr TrigReduce(this MaximaExpr expr)
    {
        return Mxs.TrigReduce[expr].Evaluate();
    }

    /// <summary><c>exponentialize(e)</c></summary>
    public static MaximaExpr TrigToExp(this MaximaExpr expr)
    {
        return Mxs.TrigToExp[expr].Evaluate();
    }

    /// <summary><c>demoivre(e)</c></summary>
    public static MaximaExpr ExpToTrig(this MaximaExpr expr)
    {
        return Mxs.ExpToTrig[expr].Evaluate();
    }

    /// <summary>Groups terms by powers of <paramref name="symbol"/>.</summary>
    public static MaximaExpr Collect(this MaximaExpr expr, MaximaExpr symbol)
    {
        return Mxs.Collect[expr, symbol].Evaluate();
    }

    /// <summary>Groups terms by powers of the symbol given as text.</summary>
    public static MaximaExpr Collect(this MaximaExpr expr, string symbolText)
    {
        return expr.Collect(MaximaExpr.Parse(symbolText));
    }

    /// <summary>Simplifies, then groups terms by powers of <paramref name="symbol"/>.</summary>
    public static MaximaExpr SimplifyCollect(this MaximaExpr expr, MaximaExpr symbol)
    {
        return expr.Simplify().Collect(symbol);
    }

    /// <summary>Replaces every occurrence of <paramref name="oldExpr"/> with <paramref name="newExpr"/>: <c>ratsubst</c>, or <c>subst</c> for a symbol.</summary>
    public static MaximaExpr ReplaceAll(this MaximaExpr expr, MaximaExpr oldExpr, MaximaExpr newExpr)
    {
        var function = oldExpr.IsSymbol ? "subst" : "ratsubst";

        return MaximaExpr.Call(function, newExpr, oldExpr, expr).Evaluate();
    }

    /// <summary>Replaces every occurrence of one expression with another, both given as text.</summary>
    public static MaximaExpr ReplaceAll(this MaximaExpr expr, string oldExprText, string newExprText)
    {
        return expr.ReplaceAll(MaximaExpr.Parse(oldExprText), MaximaExpr.Parse(newExprText));
    }

    /// <summary>The derivative <c>diff(e, x, degree)</c>.</summary>
    public static MaximaExpr DifferentiateScalar(this MaximaExpr expr, MaximaExpr variable, int degree = 1)
    {
        return MaximaExpr.Call("diff", expr, variable, degree).Evaluate();
    }

    /// <summary>The derivative with respect to the named variable.</summary>
    public static MaximaExpr DifferentiateScalar(this MaximaExpr expr, string variableName, int degree = 1)
    {
        return expr.DifferentiateScalar(MaximaExpr.Symbol(variableName), degree);
    }

    /// <summary>The indefinite integral <c>integrate(e, x)</c>.</summary>
    public static MaximaExpr IntegrateScalar(this MaximaExpr expr, string variableName)
    {
        return MaximaExpr.Call("integrate", expr, MaximaExpr.Symbol(variableName)).Evaluate();
    }

    /// <summary>The definite integral <c>integrate(e, x, a, b)</c>.</summary>
    public static MaximaExpr IntegrateScalar(this MaximaExpr expr, MaximaExpr variable, MaximaExpr lower, MaximaExpr upper)
    {
        return MaximaExpr.Call("integrate", expr, variable, lower, upper).Evaluate();
    }

    /// <summary>The definite integral <c>integrate(e, x, a, b)</c>.</summary>
    public static MaximaExpr IntegrateScalar(this MaximaExpr expr, string variableName, MaximaExpr lower, MaximaExpr upper)
    {
        return expr.IntegrateScalar(MaximaExpr.Symbol(variableName), lower, upper);
    }

    /// <summary>The real part <c>realpart(e)</c>.</summary>
    public static MaximaExpr Re(this MaximaExpr expr)
    {
        return Mxs.Re[expr].Evaluate();
    }

    /// <summary>The imaginary part <c>imagpart(e)</c>.</summary>
    public static MaximaExpr Im(this MaximaExpr expr)
    {
        return Mxs.Im[expr].Evaluate();
    }


    // Tests that don't need Maxima

    public static bool IsZero(this MaximaExpr expr)
    {
        return expr.IsZero();
    }

    public static bool IsNullOrZero(this MaximaExpr? expr)
    {
        return expr is null || expr.IsZero();
    }

    public static bool IsOne(this MaximaExpr expr)
    {
        return expr.IsOne();
    }

    public static bool IsMinusOne(this MaximaExpr expr)
    {
        return expr.IsMinusOne();
    }

    private static bool IsRationalValue(MaximaExpr expr, long numerator, long denominator)
    {
        return expr.TryGetRational(out var n, out var d) && n == numerator && d == denominator;
    }

    public static bool IsTwo(this MaximaExpr expr) => IsRationalValue(expr, 2, 1);
    public static bool IsThree(this MaximaExpr expr) => IsRationalValue(expr, 3, 1);
    public static bool IsMinusTwo(this MaximaExpr expr) => IsRationalValue(expr, -2, 1);
    public static bool IsMinusThree(this MaximaExpr expr) => IsRationalValue(expr, -3, 1);
    public static bool IsHalf(this MaximaExpr expr) => IsRationalValue(expr, 1, 2);
    public static bool IsMinusHalf(this MaximaExpr expr) => IsRationalValue(expr, -1, 2);
    public static bool IsRationalOneThird(this MaximaExpr expr) => IsRationalValue(expr, 1, 3);
    public static bool IsRationalMinusOneThird(this MaximaExpr expr) => IsRationalValue(expr, -1, 3);

    /// <summary>True if Maxima simplifies the expression to zero.</summary>
    public static bool IsEqualZero(this MaximaExpr expr)
    {
        return expr.IsZero() || expr.Simplify().IsZero();
    }

    /// <summary>True if the numeric value is within <paramref name="tolerance"/> of zero.</summary>
    public static bool IsNearZero(this MaximaExpr expr, double tolerance = 1e-12)
    {
        var value = expr.ToNumber();
        return !double.IsNaN(value) && Math.Abs(value) <= tolerance;
    }


    // Text

    /// <summary>The LaTeX text of the expression, from Maxima's <c>tex1</c>.</summary>
    public static string ToLaTeX(this MaximaExpr expr)
    {
        var result = Cas.Evaluate($"tex1({expr})");

        return result.IsString ? result.Head : result.ToString();
    }

    /// <summary>The LaTeX text of the expression.</summary>
    public static string GetLaTeX(this MaximaExpr expr)
    {
        return expr.ToLaTeX();
    }

    /// <summary>The LaTeX text wrapped as an inline equation.</summary>
    public static string GetLaTeXInlineEquation(this MaximaExpr expr)
    {
        return $"${expr.ToLaTeX()}$";
    }

    /// <summary>The LaTeX text wrapped as a display equation.</summary>
    public static string GetLaTeXDisplayEquation(this MaximaExpr expr)
    {
        return $"$${expr.ToLaTeX()}$$";
    }


    // Scalars

    /// <summary>Wraps the expression as a scalar of the Maxima scalar processor.</summary>
    public static Scalar<MaximaExpr> ToScalar(this MaximaExpr expr)
    {
        return ScalarProcessorOfMaximaExpr.Instance.ScalarFromValue(expr);
    }

    public static Scalar<MaximaExpr> SimplifyScalar(this IScalar<MaximaExpr> scalar)
    {
        return scalar.ScalarValue.Simplify().ToScalar();
    }

    public static Scalar<MaximaExpr> SimplifyScalar(this IScalar<MaximaExpr> scalar, MaximaExpr assumptions)
    {
        return scalar.ScalarValue.Simplify(assumptions).ToScalar();
    }

    public static Scalar<MaximaExpr> FullSimplifyScalar(this IScalar<MaximaExpr> scalar)
    {
        return scalar.ScalarValue.FullSimplify().ToScalar();
    }

    public static Scalar<MaximaExpr> FullSimplifyScalar(this IScalar<MaximaExpr> scalar, MaximaExpr assumptions)
    {
        return scalar.ScalarValue.FullSimplify(assumptions).ToScalar();
    }

    public static Scalar<MaximaExpr> TrigReduceScalar(this IScalar<MaximaExpr> scalar)
    {
        return scalar.ScalarValue.TrigReduce().ToScalar();
    }

    public static Scalar<MaximaExpr> TrigExpandScalar(this IScalar<MaximaExpr> scalar)
    {
        return scalar.ScalarValue.TrigExpand().ToScalar();
    }

    public static Scalar<MaximaExpr> CollectScalar(this IScalar<MaximaExpr> scalar, MaximaExpr symbol)
    {
        return scalar.ScalarValue.Collect(symbol).ToScalar();
    }

    public static Scalar<MaximaExpr> SimplifyCollectScalar(this IScalar<MaximaExpr> scalar, MaximaExpr symbol)
    {
        return scalar.ScalarValue.SimplifyCollect(symbol).ToScalar();
    }

    public static Scalar<MaximaExpr> DifferentiateScalar(this IScalar<MaximaExpr> scalar, MaximaExpr variable, int degree = 1)
    {
        return scalar.ScalarValue.DifferentiateScalar(variable, degree).ToScalar();
    }

    public static Scalar<MaximaExpr> DifferentiateScalar(this IScalar<MaximaExpr> scalar, string variableName, int degree = 1)
    {
        return scalar.ScalarValue.DifferentiateScalar(variableName, degree).ToScalar();
    }

    public static Scalar<MaximaExpr> DifferentiateScalar(this IScalar<MaximaExpr> scalar, IScalar<MaximaExpr> variable, int degree = 1)
    {
        return scalar.ScalarValue.DifferentiateScalar(variable.ScalarValue, degree).ToScalar();
    }

    public static IReadOnlyList<MaximaExpr> SimplifyScalars(this IReadOnlyList<MaximaExpr> array)
    {
        return array.Select(e => e.Simplify()).ToArray();
    }

    public static IReadOnlyList<MaximaExpr> FullSimplifyScalars(this IReadOnlyList<MaximaExpr> array)
    {
        return array.Select(e => e.FullSimplify()).ToArray();
    }

    public static MaximaExpr[,] SimplifyScalars(this MaximaExpr[,] array)
    {
        return Map(array, e => e.Simplify());
    }

    public static MaximaExpr[,] SimplifyScalars(this MaximaExpr[,] array, MaximaExpr assumptions)
    {
        return Map(array, e => e.Simplify(assumptions));
    }

    public static MaximaExpr[,] FullSimplifyScalars(this MaximaExpr[,] array)
    {
        return Map(array, e => e.FullSimplify());
    }

    public static MaximaExpr[,] FullSimplifyScalars(this MaximaExpr[,] array, MaximaExpr assumptions)
    {
        return Map(array, e => e.FullSimplify(assumptions));
    }

    private static MaximaExpr[,] Map(MaximaExpr[,] array, Func<MaximaExpr, MaximaExpr> mapping)
    {
        var rows = array.GetLength(0);
        var cols = array.GetLength(1);
        var result = new MaximaExpr[rows, cols];

        for (var i = 0; i < rows; i++)
        for (var j = 0; j < cols; j++)
            result[i, j] = mapping(array[i, j]);

        return result;
    }
}
