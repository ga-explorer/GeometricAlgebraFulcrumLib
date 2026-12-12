#nullable enable

using System.Numerics;
using GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.Composite;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.Evaluators;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.HeadSpecs;
using Microsoft.CSharp.RuntimeBinder;

namespace GeometricAlgebraFulcrumLib.Maxima.MetaProgramming;

/// <summary>
/// Converts a Maxima expression back into a meta-programming expression of a
/// <see cref="MetaContext"/>. Symbols resolve to the context's existing variables, or define new
/// parameter variables; <c>%pi</c> and <c>%e</c> become the context's <c>Pi</c> and <c>E</c>.
/// </summary>
/// <remarks>
/// Maxima's display forms are mapped to the cheapest meta operations: <c>a + (-b)</c> becomes
/// <c>Subtract</c>, a product with a leading <c>-1</c> becomes <c>Negative</c>, <c>x^(1/2)</c> becomes
/// <c>Sqrt</c>, <c>%e^x</c> becomes <c>Exp</c> and <c>atan2(y, x)</c> becomes the two-argument
/// <c>ArcTan[x, y]</c>. Maxima functions with no meta counterpart are kept as function calls with
/// the same name; unevaluated nouns such as <c>'diff</c> raise <see cref="NotSupportedException"/>.
/// </remarks>
public sealed class MaximaIntoMetaExpressionConverter :
    ISymbolicIntoMetaExpressionConverter<MaximaExpr>
{
    public MetaContext Context { get; }

    public bool UseExceptions
        => true;

    public bool IgnoreNullElements
        => false;


    internal MaximaIntoMetaExpressionConverter(MetaContext context)
    {
        Context = context;
    }


    public IMetaExpression Fallback(MaximaExpr item, RuntimeBinderException excException)
    {
        throw new NotSupportedException($"Can't convert Maxima expression '{item}'", excException);
    }

    private IMetaExpression Number(BigInteger value)
    {
        if (value >= int.MinValue && value <= int.MaxValue)
            return Context.GetOrDefineLiteralNumber((int)value);

        if (value >= long.MinValue && value <= long.MaxValue)
            return Context.GetOrDefineLiteralNumber((long)value);

        return Context.GetOrDefineLiteralNumber((double)value);
    }

    private IMetaExpression Function(IMetaExpressionHeadSpecsFunction headSpecs, params IMetaExpression[] args)
    {
        return args.Length switch
        {
            1 => headSpecs.CreateFunction(Context, args[0]),
            2 => headSpecs.CreateFunction(Context, args[0], args[1]),
            3 => headSpecs.CreateFunction(Context, args[0], args[1], args[2]),
            _ => throw new InvalidOperationException()
        };
    }

    public IMetaExpression Visit(MaximaExpr expr)
    {
        var processor = Context.MetaExpressionProcessor;
        var factory = Context.FunctionHeadSpecsFactory;

        switch (expr.Kind)
        {
            case MaximaExprKind.Integer:
                return Number(expr.IntegerValue);

            case MaximaExprKind.Float:
                return Context.GetOrDefineLiteralNumber(expr.FloatValue);

            case MaximaExprKind.Symbol:
                return expr.Head switch
                {
                    "%pi" => Context.PiValue,
                    "%e" => Context.EValue,
                    _ => Context.TryGetVariable(expr.Head, out var variable)
                        ? variable
                        : Context.GetOrDefineParameterVariable(expr.Head)
                };

            case MaximaExprKind.String:
                throw new NotSupportedException($"Can't convert the Maxima string \"{expr.Head}\" into a meta expression");
        }

        // Exact rationals
        if (expr.TryGetRational(out var numerator, out var denominator) && !denominator.IsOne)
        {
            if (numerator >= long.MinValue && numerator <= long.MaxValue && denominator <= long.MaxValue)
                return Context.GetOrDefineRationalNumber((long)numerator, (long)denominator);

            return Context.GetOrDefineLiteralNumber((double)numerator / (double)denominator);
        }

        var head = expr.Head;
        var args = expr.Args;

        switch (head)
        {
            case "+":
            {
                var result = Visit(args[0]);

                for (var i = 1; i < args.Count; i++)
                {
                    var arg = args[i];

                    if (arg.IsNegation(out var negated))
                        result = processor.Subtract(result, Visit(negated)).ScalarValue;
                    else if (arg.IsInteger && arg.IntegerValue.Sign < 0)
                        result = processor.Subtract(result, Number(-arg.IntegerValue)).ScalarValue;
                    else
                        result = processor.Add(result, Visit(arg)).ScalarValue;
                }

                return result;
            }

            case "*":
            {
                var factors = args.ToList();
                var negate = false;

                if (factors[0].IsMinusOne())
                {
                    negate = true;
                    factors.RemoveAt(0);
                }

                var result = Visit(factors[0]);
                for (var i = 1; i < factors.Count; i++)
                    result = processor.Times(result, Visit(factors[i])).ScalarValue;

                return negate ? processor.Negative(result).ScalarValue : result;
            }

            case "/":
                return processor.Divide(Visit(args[0]), Visit(args[1])).ScalarValue;

            case "-" when args.Count == 1:
                return processor.Negative(Visit(args[0])).ScalarValue;

            case "-" when args.Count == 2:
                return processor.Subtract(Visit(args[0]), Visit(args[1])).ScalarValue;

            case "^":
                if (args[0].IsSymbol && args[0].Head == "%e")
                    return processor.Exp(Visit(args[1])).ScalarValue;

                if (args[1].TryGetRational(out var pn, out var pd) && pn.IsOne && pd == 2)
                    return processor.Sqrt(Visit(args[0])).ScalarValue;

                return processor.Power(Visit(args[0]), Visit(args[1])).ScalarValue;
        }

        var arguments = args.Select(Visit).ToArray();

        return head switch
        {
            "sqrt" => processor.Sqrt(arguments[0]).ScalarValue,
            "exp" => processor.Exp(arguments[0]).ScalarValue,
            "log" => processor.LogE(arguments[0]).ScalarValue,
            "abs" => processor.Abs(arguments[0]).ScalarValue,
            "signum" => processor.Sign(arguments[0]).ScalarValue,
            "unit_step" => processor.UnitStep(arguments[0]).ScalarValue,
            "sin" => processor.Sin(arguments[0]).ScalarValue,
            "cos" => processor.Cos(arguments[0]).ScalarValue,
            "tan" => processor.Tan(arguments[0]).ScalarValue,
            "sinh" => processor.Sinh(arguments[0]).ScalarValue,
            "cosh" => processor.Cosh(arguments[0]).ScalarValue,
            "tanh" => processor.Tanh(arguments[0]).ScalarValue,
            "sec" => processor.Divide(Context.OneValue, processor.Cos(arguments[0]).ScalarValue).ScalarValue,
            "csc" => processor.Divide(Context.OneValue, processor.Sin(arguments[0]).ScalarValue).ScalarValue,
            "cot" => processor.Divide(Context.OneValue, processor.Tan(arguments[0]).ScalarValue).ScalarValue,
            "asin" => Function(factory.ArcSin, arguments[0]),
            "acos" => Function(factory.ArcCos, arguments[0]),
            "atan" => Function(factory.ArcTan, arguments[0]),

            // Maxima's atan2(y, x) is Mathematica's ArcTan[x, y]
            "atan2" => Function(factory.ArcTan2, arguments[1], arguments[0]),

            _ when head.StartsWith('\'') =>
                throw new NotSupportedException($"Maxima could not evaluate '{expr}'"),

            _ when expr.IsList || head == MaximaExpr.SubscriptHead =>
                throw new NotSupportedException($"Can't convert the Maxima expression '{expr}' into a scalar meta expression"),

            _ => MetaExpressionFunction.CreateNonAssociative(Context, head, arguments)
        };
    }
}
