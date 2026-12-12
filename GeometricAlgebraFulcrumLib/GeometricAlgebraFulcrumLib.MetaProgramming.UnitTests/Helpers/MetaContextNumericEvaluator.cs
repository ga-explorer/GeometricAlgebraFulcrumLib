using GeometricAlgebraFulcrumLib.MetaProgramming.Context;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.Composite;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.Numbers;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions.Variables;

namespace GeometricAlgebraFulcrumLib.MetaProgramming.UnitTests.Helpers;

/// <summary>
/// Evaluates the outputs of a <see cref="MetaContext"/> numerically in double precision,
/// independently of any CAS, using the same function semantics as the generated
/// C# code (see MetaExpressionToCSharpFloat64Converter).
/// </summary>
public static class MetaContextNumericEvaluator
{
    public static Dictionary<string, double> EvaluateOutputs(MetaContext context, IReadOnlyDictionary<string, double> inputs)
    {
        var cache = new Dictionary<IMetaExpressionVariableComputed, double>();

        return context
            .GetOutputVariables()
            .ToDictionary(
                v => v.InternalName,
                v => Evaluate(v, inputs, cache)
            );
    }

    private static double Evaluate(IMetaExpression expr, IReadOnlyDictionary<string, double> inputs, Dictionary<IMetaExpressionVariableComputed, double> cache)
    {
        switch (expr)
        {
            case IMetaExpressionNumber number:
                return number.NumberHeadSpecs.NumberFloat64Value;

            case IMetaExpressionVariableComputed variable:
            {
                if (cache.TryGetValue(variable, out var value))
                    return value;

                value = Evaluate(variable.RhsExpression, inputs, cache);
                cache.Add(variable, value);

                return value;
            }

            case IMetaExpressionVariableParameter parameter:
                return inputs[parameter.InternalName];

            case IMetaExpressionFunction function:
            {
                var a = function.Arguments.Select(arg => Evaluate(arg, inputs, cache)).ToArray();

                return function.FunctionHeadSpecs.FunctionName switch
                {
                    "Plus" => a.Sum(),
                    "Subtract" => a[0] - a[1],
                    "Times" => a.Aggregate(1d, (x, y) => x * y),
                    "Divide" => a[0] / a[1],
                    "Minus" => -a[0],
                    "Inverse" => 1d / a[0],
                    "Power" => Math.Pow(a[0], a[1]),
                    "Sqrt" => Math.Sqrt(a[0]),
                    "Abs" => Math.Abs(a[0]),
                    "Sign" => Math.Sign(a[0]),
                    "Exp" => Math.Exp(a[0]),
                    "Log" => a.Length == 1 ? Math.Log(a[0]) : Math.Log(a[1], a[0]),
                    "Log2" => Math.Log2(a[0]),
                    "Log10" => Math.Log10(a[0]),
                    "Cos" => Math.Cos(a[0]),
                    "Sin" => Math.Sin(a[0]),
                    "Tan" => Math.Tan(a[0]),
                    "ArcCos" => Math.Acos(a[0]),
                    "ArcSin" => Math.Asin(a[0]),
                    "ArcTan" => a.Length == 1 ? Math.Atan(a[0]) : Math.Atan2(a[1], a[0]),
                    "Cosh" => Math.Cosh(a[0]),
                    "Sinh" => Math.Sinh(a[0]),
                    "Tanh" => Math.Tanh(a[0]),
                    var name => throw new NotSupportedException($"Function {name} is not supported")
                };
            }

            default:
                throw new NotSupportedException($"Expression {expr} is not supported");
        }
    }

    public static bool AreClose(double x, double y, double relativeTolerance = 1e-8)
    {
        if (double.IsNaN(x) || double.IsNaN(y))
            return double.IsNaN(x) && double.IsNaN(y);

        var scale = Math.Max(1d, Math.Max(Math.Abs(x), Math.Abs(y)));

        return Math.Abs(x - y) <= relativeTolerance * scale;
    }
}
