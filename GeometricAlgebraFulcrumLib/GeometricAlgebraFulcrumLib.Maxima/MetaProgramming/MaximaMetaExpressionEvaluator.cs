#nullable enable

using System.Globalization;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.Evaluators;

namespace GeometricAlgebraFulcrumLib.Maxima.MetaProgramming;

/// <summary>
/// A symbolic evaluator for <see cref="MetaContext"/> that uses Maxima. Attach it with
/// <see cref="MaximaMetaProgrammingUtils.AttachMaximaExpressionEvaluator"/>; the code optimizer then
/// simplifies with Maxima instead of AngouriMath, as it does with Mathematica after
/// <c>AttachMathematicaExpressionEvaluator</c>.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><see cref="Simplify(IMetaExpression)"/> sends the expression through the session's
/// <c>gaful_simplify</c> (<c>ratsimp</c>, then <c>trigsimp</c> when it helps).</item>
/// <item><see cref="Enhance(IMetaExpression)"/> expands the simplified expression and rewrites it into
/// forms that are cheap to compute: small integer powers become products, <c>x^(1/2)</c> becomes
/// <c>sqrt(x)</c>, negative powers become divisions, <c>sec</c>, <c>csc</c> and <c>cot</c> become
/// divisions, and a sum of negated terms becomes a negated sum.</item>
/// <item><see cref="EvaluateToFloat64(IMetaExpression)"/> uses <c>float(ev(e, numer))</c>.</item>
/// </list>
/// Variable names are passed to Maxima as they are, so they must be valid Maxima symbols; the
/// context's generated names (letters, digits and underscores) are.
/// </remarks>
public sealed class MaximaMetaExpressionEvaluator :
    IMetaExpressionEvaluator<MaximaExpr>
{
    public MetaContext Context
        => IntoSymbolicExpressionConverter.Context;

    public ISymbolicFromMetaExpressionConverter<MaximaExpr> FromSymbolicExpressionConverter
        => MaximaFromMetaExpressionConverter.Instance;

    public ISymbolicIntoMetaExpressionConverter<MaximaExpr> IntoSymbolicExpressionConverter
        => IntoConverter;

    private MaximaIntoMetaExpressionConverter IntoConverter { get; }

    /// <summary>The Maxima interface used for evaluation.</summary>
    public MaximaInterface Cas { get; }


    internal MaximaMetaExpressionEvaluator(MetaContext context, MaximaInterface cas)
    {
        IntoConverter = new MaximaIntoMetaExpressionConverter(context);
        Cas = cas;
    }


    /// <summary>Converts a meta expression to Maxima.</summary>
    public MaximaExpr ToMaxima(IMetaExpression expr)
    {
        return MaximaFromMetaExpressionConverter.Instance.Convert(expr);
    }

    /// <summary>Converts a Maxima expression to a meta expression of this evaluator's context.</summary>
    public IMetaExpression FromMaxima(MaximaExpr expr)
    {
        return IntoConverter.Visit(expr);
    }

    /// <summary>
    /// Rewrites a Maxima expression into cheap-to-compute forms. See the class remarks.
    /// </summary>
    public static MaximaExpr Enhance(MaximaExpr expr)
    {
        if (expr.IsAtom) return expr;

        // Keep exact rationals as numbers
        if (expr.IsRational) return expr;

        expr = expr.MapArgs(Enhance);

        var head = expr.Head;
        var args = expr.Args;

        // -a-b-c  ->  -(a+b+c)
        if (head == "+" && args.All(a => a.IsNegation(out _)))
            return MaximaExpr.Call("-", MaximaExpr.Call("+", args.Select(a => a[0])));

        switch (head)
        {
            case "sec" when args.Count == 1:
                return MaximaExpr.Call("/", MaximaExpr.One, MaximaExpr.Call("cos", args[0]));

            case "csc" when args.Count == 1:
                return MaximaExpr.Call("/", MaximaExpr.One, MaximaExpr.Call("sin", args[0]));

            case "cot" when args.Count == 1:
                return MaximaExpr.Call("/", MaximaExpr.One, MaximaExpr.Call("tan", args[0]));

            case "*" when args.Count >= 2 && args[0].IsMinusOne():
                return MaximaExpr.Call("-", args.Count == 2 ? args[1] : MaximaExpr.Call("*", args.Skip(1)));

            case "^" when args.Count == 2:
            {
                var b = args[0];
                var p = args[1];

                if (!p.TryGetRational(out var n, out var d))
                    return expr;

                if (d.IsOne)
                {
                    if (n >= 2 && n <= 3)
                        return MaximaExpr.Call("*", Enumerable.Repeat(b, (int)n));

                    if (n == -1)
                        return MaximaExpr.Call("/", MaximaExpr.One, b);

                    if (n >= -3 && n <= -2)
                        return MaximaExpr.Call("/", MaximaExpr.One, MaximaExpr.Call("*", Enumerable.Repeat(b, (int)-n)));

                    return expr;
                }

                if (d == 2 && n == 1)
                    return MaximaExpr.Call("sqrt", b);

                if (d == 2 && n == -1)
                    return MaximaExpr.Call("/", MaximaExpr.One, MaximaExpr.Call("sqrt", b));

                return expr;
            }
        }

        return expr;
    }

    private static bool IsAffineCombinationTerm(MaximaExpr term)
    {
        if (term.IsAtom || term.IsRational)
            return true;

        if (term.IsNegation(out var arg) && (arg.IsAtom || arg.IsRational))
            return true;

        if (term.IsCallTo("*", 2) && term[0].IsNumeric && term[1].IsSymbol)
            return true;

        if (term.IsNegation(out arg) && arg.IsCallTo("*", 2) && arg[0].IsNumeric && arg[1].IsSymbol)
            return true;

        return false;
    }

    public bool IsAffineCombination(IMetaExpression expr)
    {
        var maximaExpr = Enhance(
            MaximaExpr.Call("expand", MaximaExpr.Call("gaful_simplify", ToMaxima(expr))).Evaluate()
        );

        if (IsAffineCombinationTerm(maximaExpr))
            return true;

        if (maximaExpr.IsCallTo("+"))
            return maximaExpr.Args.All(IsAffineCombinationTerm);

        if (maximaExpr.IsNegation(out var inner) && inner.IsCallTo("+"))
            return inner.Args.All(IsAffineCombinationTerm);

        return false;
    }

    public IMetaExpression Enhance(IMetaExpression expr)
    {
        var maximaExpr =
            Cas.Evaluate(MaximaExpr.Call("expand", MaximaExpr.Call("gaful_simplify", ToMaxima(expr))));

        return FromMaxima(Enhance(maximaExpr));
    }

    public IMetaExpression Simplify(IMetaExpression expr)
    {
        var maximaExpr =
            Cas.Evaluate(MaximaExpr.Call("gaful_simplify", ToMaxima(expr)));

        return FromMaxima(Enhance(maximaExpr));
    }

    /// <summary>Simplifies Maxima text and converts the result into the given context.</summary>
    public IMetaExpression Simplify(MetaContext context, string exprText)
    {
        var maximaExpr =
            Cas.Evaluate(MaximaExpr.Call("gaful_simplify", MaximaExpr.Parse(exprText)));

        return new MaximaIntoMetaExpressionConverter(context).Visit(Enhance(maximaExpr));
    }

    public double EvaluateToFloat64(IMetaExpression expr)
    {
        return EvaluateToFloat64(ToMaxima(expr).ToString());
    }

    /// <summary>The numeric value of Maxima text; throws when it isn't a real number.</summary>
    public double EvaluateToFloat64(string exprText)
    {
        var text = Cas.EvaluateToString($"float(ev({exprText}, numer))");

        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new InvalidOperationException($"'{exprText}' does not evaluate to a real number (Maxima returned '{text}')");
    }

    public IMetaExpressionEvaluator GetEvaluatorCopy(MetaContext context)
    {
        return ReferenceEquals(Context, context)
            ? this
            : new MaximaMetaExpressionEvaluator(context, Cas);
    }
}

/// <summary>
/// Extension methods that connect Maxima to the meta-programming engine.
/// </summary>
public static class MaximaMetaProgrammingUtils
{
    /// <summary>
    /// Makes the context use Maxima for symbolic simplification, using
    /// <see cref="MaximaInterface.DefaultCas"/> unless another interface is given.
    /// </summary>
    public static MetaContext AttachMaximaExpressionEvaluator(this MetaContext context, MaximaInterface? cas = null)
    {
        context.SymbolicEvaluator =
            new MaximaMetaExpressionEvaluator(context, cas ?? MaximaInterface.DefaultCas);

        context.DefaultSymbolName = "tmpVar";

        return context;
    }

    /// <summary>Converts a meta expression to Maxima.</summary>
    public static MaximaExpr ToMaximaExpr(this IMetaExpression expr)
    {
        return MaximaFromMetaExpressionConverter.Instance.Convert(expr);
    }

    /// <summary>Converts a Maxima expression into a meta expression of the given context.</summary>
    public static IMetaExpression ToMetaExpression(this MaximaExpr expr, MetaContext context)
    {
        return new MaximaIntoMetaExpressionConverter(context).Visit(expr);
    }

    /// <summary>Converts a Maxima expression into a meta expression of the given context.</summary>
    public static IMetaExpression ToMetaExpression(this MetaContext context, MaximaExpr expr)
    {
        return new MaximaIntoMetaExpressionConverter(context).Visit(expr);
    }
}
