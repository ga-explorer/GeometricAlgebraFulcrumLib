using System.Diagnostics;
using GeometricAlgebraFulcrumLib.Maxima.MetaProgramming;
using GeometricAlgebraFulcrumLib.MetaProgramming.Composers;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions;
using GeometricAlgebraFulcrumLib.MetaProgramming.Utilities.Code;

namespace GeometricAlgebraFulcrumLib.MetaProgramming.UnitTests.Helpers;

public enum TestEvaluatorKind
{
    /// <summary>
    /// No symbolic simplification
    /// </summary>
    Identity,

    /// <summary>
    /// The default AngouriMath CAS
    /// </summary>
    AngouriMath,

    /// <summary>
    /// Maxima, run as an external process. Tests using it are skipped when Maxima isn't installed.
    /// </summary>
    Maxima
}

public sealed record OptimizerRunSettings(
    OptimizerScenarios.Scenario Scenario,
    TestEvaluatorKind Evaluator,
    bool ThreeAddressMode,
    bool EnableCasCache = true
)
{
    public override string ToString()
    {
        return $"{Scenario.Name}, {Evaluator}, {(ThreeAddressMode ? "3-address" : "default")}{(EnableCasCache ? "" : ", no cache")}";
    }
}

public sealed record OptimizerRunResult(
    OptimizerRunSettings Settings,
    MetaContext Context,
    int TempCount,
    int OutputCount,
    int ComputationsCount,
    long BuildCasCalls,
    long OptimizeCasCalls,
    double OptimizeMilliseconds,
    double MaxRelativeError,
    int ComparedValues,
    string GeneratedCode
);

public static class OptimizerRunner
{
    public static MetaContext CreateContext(OptimizerRunSettings settings)
    {
        var context = new MetaContext
        {
            MergeExpressions = false,
            ContextOptions =
            {
                ContextName = settings.Scenario.Name,
                ReduceLowLevelRhsSubExpressions = settings.ThreeAddressMode
            }
        };

        if (settings.Evaluator == TestEvaluatorKind.Identity)
            context.SymbolicEvaluator = new IdentityMetaExpressionEvaluator(context);
        else if (settings.Evaluator == TestEvaluatorKind.Maxima)
            context.AttachMaximaExpressionEvaluator();

        context.SimplificationCache.IsEnabled = settings.EnableCasCache;

        return context;
    }

    public static OptimizerRunResult Run(OptimizerRunSettings settings, int sampleCount = 6, int seed = 12345)
    {
        var context = CreateContext(settings);

        settings.Scenario.Build(context);

        var buildCasCalls = context.SimplificationCache.CasCallCount;

        // Random inputs in [0.5, 2] with random signs
        var random = new Random(seed);
        var parameterNames =
            context.GetParameterVariables().Select(p => p.InternalName).ToArray();

        var inputSamples =
            Enumerable.Range(0, sampleCount)
                .Select(_ =>
                    (IReadOnlyDictionary<string, double>)parameterNames.ToDictionary(
                        name => name,
                        _ => (random.Next(2) == 0 ? -1 : 1) * (0.5 + 1.5 * random.NextDouble())
                    )
                ).ToArray();

        var expectedValues =
            inputSamples
                .Select(inputs => MetaContextNumericEvaluator.EvaluateOutputs(context, inputs))
                .ToArray();

        var stopwatch = Stopwatch.StartNew();
        context.OptimizeContext();
        stopwatch.Stop();

        var optimizeCasCalls = context.SimplificationCache.CasCallCount - buildCasCalls;

        // Every computed variable must be computed after the variables it reads
        foreach (var variable in context.GetComputedVariables())
        foreach (var rhsVariable in variable.RhsComputedVariables)
        {
            if (rhsVariable.ComputationOrder >= variable.ComputationOrder)
                throw new InvalidOperationException(
                    $"Invalid computation order: {variable.InternalName} reads {rhsVariable.InternalName} before it is computed ({settings})"
                );
        }

        var actualValues =
            inputSamples
                .Select(inputs => MetaContextNumericEvaluator.EvaluateOutputs(context, inputs))
                .ToArray();

        var maxError = 0d;
        var compared = 0;

        for (var i = 0; i < inputSamples.Length; i++)
        {
            foreach (var (name, expected) in expectedValues[i])
            {
                if (!actualValues[i].TryGetValue(name, out var actual))
                    throw new InvalidOperationException($"Output {name} disappeared after optimization ({settings})");

                if (double.IsNaN(expected) || double.IsInfinity(expected))
                    continue;

                var scale = Math.Max(1d, Math.Abs(expected));
                var error = Math.Abs(actual - expected) / scale;

                if (double.IsNaN(error)) error = double.PositiveInfinity;

                maxError = Math.Max(maxError, error);
                compared++;
            }
        }

        context.SetComputedExternalNamesByOrder(index => $"temp{index}");

        var composer = context.CreateContextCodeComposer(GaFuLLanguageServerBase.CSharpFloat64());
        composer.ComposerOptions.AllowGenerateComputationComments = false;
        context.ContextOptions.AllowGenerateComments = false;

        var code = composer.Generate();

        return new OptimizerRunResult(
            settings,
            context,
            context.GetIntermediateVariables().Count(),
            context.GetOutputVariables().Count(),
            context.ComputationsCount,
            buildCasCalls,
            optimizeCasCalls,
            stopwatch.Elapsed.TotalMilliseconds,
            maxError,
            compared,
            code
        );
    }
}
