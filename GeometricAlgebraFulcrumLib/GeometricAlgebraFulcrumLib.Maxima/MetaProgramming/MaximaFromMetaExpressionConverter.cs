#nullable enable

using GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.Composite;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.Evaluators;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.HeadSpecs;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.Numbers;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.Variables;
using Microsoft.CSharp.RuntimeBinder;

namespace GeometricAlgebraFulcrumLib.Maxima.MetaProgramming;

/// <summary>
/// Converts a meta-programming expression (<see cref="IMetaExpression"/>) into a Maxima
/// expression. Variables become Maxima symbols named after their internal names, <c>Pi</c> and
/// <c>E</c> become <c>%pi</c> and <c>%e</c>, and each meta function becomes its Maxima
/// counterpart. Functions Maxima doesn't know (such as <c>VectorToRadians</c>) are kept as
/// unevaluated calls with the same name, which Maxima carries through simplification untouched.
/// </summary>
public sealed class MaximaFromMetaExpressionConverter :
    ISymbolicFromMetaExpressionConverter<MaximaExpr>
{
    public static MaximaFromMetaExpressionConverter Instance { get; }
        = new MaximaFromMetaExpressionConverter();


    public bool UseExceptions
        => true;

    public bool IgnoreNullElements
        => false;


    private MaximaFromMetaExpressionConverter()
    {
    }


    public MaximaExpr Fallback(IMetaExpression item, RuntimeBinderException excException)
    {
        throw new NotSupportedException($"Can't convert '{item}' to a Maxima expression", excException);
    }

    /// <summary>Converts any meta expression.</summary>
    public MaximaExpr Convert(IMetaExpression expr)
    {
        return expr switch
        {
            IMetaExpressionNumber n => Visit(n),
            IMetaExpressionVariable v => Visit(v),
            IMetaExpressionFunction f => Visit(f),
            _ => throw new NotSupportedException($"Can't convert '{expr}' to a Maxima expression")
        };
    }

    public MaximaExpr Visit(IMetaExpressionNumber expr)
    {
        return expr.NumberHeadSpecs switch
        {
            MetaExpressionHeadSpecsNumberFloat64 n => MaximaUtils.ToExpr(n.NumberFloat64Value),
            MetaExpressionHeadSpecsNumberFloat32 n => MaximaUtils.ToExpr(n.NumberFloat64Value),
            MetaExpressionHeadSpecsNumberInt32 n => MaximaExpr.Integer(n.NumberInt32Value),
            MetaExpressionHeadSpecsNumberUInt32 n => MaximaExpr.Integer(n.NumberUInt32Value),
            MetaExpressionHeadSpecsNumberInt64 n => MaximaExpr.Integer(n.NumberInt64Value),
            MetaExpressionHeadSpecsNumberUInt64 n => MaximaExpr.Integer(n.NumberUInt64Value),
            MetaExpressionHeadSpecsNumberRational n => MaximaExpr.Rational(n.Numerator, n.Denominator),

            MetaExpressionHeadSpecsNumberSymbolic n => n.NumberText switch
            {
                MetaExpressionNumberNames.Pi => MaximaExpr.Pi,
                MetaExpressionNumberNames.E => MaximaExpr.E,
                _ => throw new InvalidOperationException($"Unknown symbolic number '{n.NumberText}'")
            },

            _ => throw new InvalidOperationException($"Unknown number kind '{expr}'")
        };
    }

    public MaximaExpr Visit(IMetaExpressionVariable expr)
    {
        return MaximaExpr.Symbol(expr.InternalName);
    }

    public MaximaExpr Visit(IMetaExpressionFunction expr)
    {
        var args = expr.Arguments.Select(Convert).ToArray();

        return expr.FunctionHeadSpecs.FunctionName switch
        {
            MetaExpressionFunctionNames.Plus => args.Length == 1 ? args[0] : MaximaExpr.Call("+", args),
            MetaExpressionFunctionNames.Subtract => MaximaExpr.Call("+", args[0], MaximaExpr.Call("-", args[1])),
            MetaExpressionFunctionNames.Times => args.Length == 1 ? args[0] : MaximaExpr.Call("*", args),
            MetaExpressionFunctionNames.Divide => MaximaExpr.Call("/", args[0], args[1]),
            MetaExpressionFunctionNames.Negative => MaximaExpr.Call("-", args[0]),
            MetaExpressionFunctionNames.Inverse => MaximaExpr.Call("/", MaximaExpr.One, args[0]),
            MetaExpressionFunctionNames.Sign => MaximaExpr.Call("signum", args[0]),
            MetaExpressionFunctionNames.UnitStep => MaximaExpr.Call("unit_step", args[0]),
            MetaExpressionFunctionNames.Abs => MaximaExpr.Call("abs", args[0]),
            MetaExpressionFunctionNames.Sqrt => MaximaExpr.Call("sqrt", args[0]),
            MetaExpressionFunctionNames.Exp => MaximaExpr.Call("exp", args[0]),
            MetaExpressionFunctionNames.Power => MaximaExpr.Call("^", args[0], args[1]),
            MetaExpressionFunctionNames.Log => Mxs.Log[args.Cast<object>().ToArray()],
            MetaExpressionFunctionNames.Log2 => Mxs.Log2[args[0]],
            MetaExpressionFunctionNames.Log10 => Mxs.Log10[args[0]],
            MetaExpressionFunctionNames.Cos => MaximaExpr.Call("cos", args[0]),
            MetaExpressionFunctionNames.Sin => MaximaExpr.Call("sin", args[0]),
            MetaExpressionFunctionNames.Tan => MaximaExpr.Call("tan", args[0]),
            MetaExpressionFunctionNames.ArcCos => MaximaExpr.Call("acos", args[0]),
            MetaExpressionFunctionNames.ArcSin => MaximaExpr.Call("asin", args[0]),

            // Mathematica's ArcTan[x, y] is atan2(y, x)
            MetaExpressionFunctionNames.ArcTan => args.Length == 1
                ? MaximaExpr.Call("atan", args[0])
                : MaximaExpr.Call("atan2", args[1], args[0]),

            MetaExpressionFunctionNames.Cosh => MaximaExpr.Call("cosh", args[0]),
            MetaExpressionFunctionNames.Sinh => MaximaExpr.Call("sinh", args[0]),
            MetaExpressionFunctionNames.Tanh => MaximaExpr.Call("tanh", args[0]),

            // Keep anything else as an opaque function call
            var name => MaximaExpr.Call(name, args)
        };
    }
}
