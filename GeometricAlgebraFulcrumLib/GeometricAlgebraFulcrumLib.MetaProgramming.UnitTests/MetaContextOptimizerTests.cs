using System.Text;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Expressions;
using GeometricAlgebraFulcrumLib.MetaProgramming.UnitTests.Helpers;
using NUnit.Framework;

namespace GeometricAlgebraFulcrumLib.MetaProgramming.UnitTests;

[TestFixture]
public sealed class MetaContextOptimizerTests
{
    private const double Tolerance = 1e-7;


    public static IEnumerable<TestCaseData> EquivalenceCases()
    {
        foreach (var scenario in OptimizerScenarios.All)
        foreach (var evaluator in Enum.GetValues<TestEvaluatorKind>())
        foreach (var threeAddress in new[] { false, true })
        foreach (var legacy in new[] { false, true })
        {
            // AngouriMath is too slow on the largest scenarios for routine test runs
            if (evaluator == TestEvaluatorKind.AngouriMath && scenario.IsLarge)
                continue;

            var settings = new OptimizerRunSettings(scenario, evaluator, threeAddress, legacy);

            yield return new TestCaseData(settings).SetName($"Equivalence({settings})");
        }
    }

    /// <summary>
    /// The optimized code must compute the same output values as the
    /// unoptimized computations, for random inputs
    /// </summary>
    [TestCaseSource(nameof(EquivalenceCases))]
    public void OptimizedCodeIsNumericallyEquivalent(OptimizerRunSettings settings)
    {
        var result = OptimizerRunner.Run(settings);

        TestContext.Out.WriteLine(result.Context.LastOptimizationReport);

        Assert.That(result.ComparedValues, Is.GreaterThan(0));
        Assert.That(result.MaxRelativeError, Is.LessThan(Tolerance), settings.ToString());
        Assert.That(result.GeneratedCode, Is.Not.Empty);
    }

    [Test]
    public void ScalarAlgebraRedundanciesAreRemoved()
    {
        var settings = new OptimizerRunSettings(
            OptimizerScenarios.All.First(s => s.Name == "ScalarAlgebra"),
            TestEvaluatorKind.Identity,
            false,
            false
        );

        var result = OptimizerRunner.Run(settings);
        var outputs = result.Context.GetOutputVariables().ToDictionary(v => v.OutputExternalName);

        TestContext.Out.WriteLine(result.GeneratedCode);

        // (x + y) - y => x
        Assert.That(outputs["r[0]"].RhsExpression.ToString(), Is.EqualTo("x"));

        // (x + y) - (x + y) => 0
        Assert.That(outputs["r[5]"].RhsExpression.ToString(), Is.EqualTo("0"));

        // (2 * 3 + x * 0) * z => 6 * z
        Assert.That(outputs["r[4]"].RhsExpression.ToString(), Is.EqualTo("Times[6, z]"));

        // x * y and y * x share one node, and x + y is computed once
        Assert.That(result.ComputationsCount, Is.LessThanOrEqualTo(10));
    }

    [Test]
    public void CasIsCalledAtMostOncePerDistinctExpression()
    {
        var scenario = OptimizerScenarios.All.First(s => s.Name == "Gp3D");

        var cached = OptimizerRunner.Run(
            new OptimizerRunSettings(scenario, TestEvaluatorKind.Identity, false, false)
        );

        var context = cached.Context;
        var cache = context.SimplificationCache;

        TestContext.Out.WriteLine(cache);
        TestContext.Out.WriteLine(context.LastOptimizationReport);

        // Every CAS call during optimization is for a distinct expression
        Assert.That(cache.CasCallCount, Is.LessThanOrEqualTo(cache.Count));
    }

    [Test]
    public void GraphOptimizerUsesFewerCasCallsThanLegacy()
    {
        var scenario = OptimizerScenarios.All.First(s => s.Name == "Gp3D");

        var graph = OptimizerRunner.Run(
            new OptimizerRunSettings(scenario, TestEvaluatorKind.AngouriMath, false, false)
        );

        var legacy = OptimizerRunner.Run(
            new OptimizerRunSettings(scenario, TestEvaluatorKind.AngouriMath, false, true, false)
        );

        TestContext.Out.WriteLine($"Graph: {graph.OptimizeCasCalls} CAS calls, Legacy (no cache): {legacy.OptimizeCasCalls} CAS calls");

        Assert.That(graph.OptimizeCasCalls, Is.LessThan(legacy.OptimizeCasCalls));
    }

    /// <summary>
    /// Compares the graph optimizer with the legacy optimizer on all scenarios and
    /// writes a markdown table to the test output
    /// </summary>
    [Test]
    [Category("Benchmark")]
    public void CompareOptimizers()
    {
        var s = new StringBuilder();

        s.AppendLine("| Scenario | CAS | Mode | Optimizer | Temps | Computations | CAS calls (build) | CAS calls (optimize) | Optimize time (ms) | Max rel. error |");
        s.AppendLine("|---|---|---|---|---:|---:|---:|---:|---:|---:|");

        foreach (var scenario in OptimizerScenarios.All)
        foreach (var evaluator in Enum.GetValues<TestEvaluatorKind>())
        foreach (var threeAddress in new[] { false, true })
        {
            if (evaluator == TestEvaluatorKind.AngouriMath && scenario.IsLarge)
                continue;

            var runs = new[]
            {
                new OptimizerRunSettings(scenario, evaluator, threeAddress, true, false),
                new OptimizerRunSettings(scenario, evaluator, threeAddress, true, true),
                new OptimizerRunSettings(scenario, evaluator, threeAddress, false, true)
            };

            foreach (var settings in runs)
            {
                var r = OptimizerRunner.Run(settings);

                var optimizerName = settings.UseLegacyOptimizer
                    ? settings.EnableCasCache ? "legacy + CAS cache" : "legacy (original)"
                    : "graph";

                s.AppendLine(
                    $"| {scenario.Name} | {evaluator} | {(threeAddress ? "3-address" : "default")} | {optimizerName} | {r.TempCount} | {r.ComputationsCount} | {r.BuildCasCalls} | {r.OptimizeCasCalls} | {r.OptimizeMilliseconds:0} | {r.MaxRelativeError:0.0e+0} |"
                );
            }
        }

        var table = s.ToString();

        TestContext.Out.WriteLine(table);

        var outputPath = Environment.GetEnvironmentVariable("GAFUL_OPTIMIZER_BENCHMARK_OUTPUT");

        if (!string.IsNullOrEmpty(outputPath))
            File.WriteAllText(outputPath, table);
    }

    /// <summary>
    /// Writes the generated code of each scenario (legacy and graph optimizers) to the
    /// folder given by the GAFUL_OPTIMIZER_CODE_OUTPUT environment variable
    /// </summary>
    [Test]
    [Category("Benchmark")]
    public void DumpGeneratedCode()
    {
        var folder = Environment.GetEnvironmentVariable("GAFUL_OPTIMIZER_CODE_OUTPUT");

        if (string.IsNullOrEmpty(folder))
            Assert.Ignore("GAFUL_OPTIMIZER_CODE_OUTPUT is not set");

        Directory.CreateDirectory(folder);

        foreach (var scenario in OptimizerScenarios.All)
        foreach (var threeAddress in new[] { false, true })
        foreach (var legacy in new[] { false, true })
        {
            var settings = new OptimizerRunSettings(scenario, TestEvaluatorKind.Identity, threeAddress, legacy);
            var result = OptimizerRunner.Run(settings);

            var fileName = $"{scenario.Name}_{(threeAddress ? "3address" : "default")}_{(legacy ? "legacy" : "graph")}.cs.txt";

            File.WriteAllText(
                Path.Combine(folder, fileName),
                $"// {settings}\n// {result.ComputationsCount} computations, {result.TempCount} temps\n\n{result.GeneratedCode}\n/*\n{result.Context.LastOptimizationReport}*/\n"
            );
        }
    }
}
