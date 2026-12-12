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
        {
            // The CAS evaluators are too slow on the largest scenarios for routine test runs
            if (evaluator != TestEvaluatorKind.Identity && scenario.IsLarge)
                continue;

            var settings = new OptimizerRunSettings(scenario, evaluator, threeAddress);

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
        if (settings.Evaluator == TestEvaluatorKind.Maxima)
            Assume.That(Maxima.Utilities.Structures.MaximaConnection.IsAvailable(), "Maxima is not installed");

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
            new OptimizerRunSettings(scenario, TestEvaluatorKind.Identity, false)
        );

        var context = cached.Context;
        var cache = context.SimplificationCache;

        TestContext.Out.WriteLine(cache);
        TestContext.Out.WriteLine(context.LastOptimizationReport);

        // Every CAS call during optimization is for a distinct expression
        Assert.That(cache.CasCallCount, Is.LessThanOrEqualTo(cache.Count));
    }

    /// <summary>
    /// The CAS cache must not change the result, only the number of CAS calls
    /// </summary>
    [Test]
    public void CasCacheDoesNotChangeTheResult()
    {
        var scenario = OptimizerScenarios.All.First(s => s.Name == "Rotor3D");

        var cached = OptimizerRunner.Run(
            new OptimizerRunSettings(scenario, TestEvaluatorKind.AngouriMath, false)
        );

        var uncached = OptimizerRunner.Run(
            new OptimizerRunSettings(scenario, TestEvaluatorKind.AngouriMath, false, false)
        );

        TestContext.Out.WriteLine($"With cache: {cached.BuildCasCalls + cached.OptimizeCasCalls} CAS calls, without: {uncached.BuildCasCalls + uncached.OptimizeCasCalls}");

        // Compare the generated code without comment lines (they hold a time stamp)
        static string CodeOnly(string code)
            => string.Join("\n", code.Split('\n').Where(line => !line.TrimStart().StartsWith("//")));

        Assert.That(CodeOnly(cached.GeneratedCode), Is.EqualTo(CodeOnly(uncached.GeneratedCode)));
        Assert.That(
            cached.BuildCasCalls + cached.OptimizeCasCalls,
            Is.LessThan(uncached.BuildCasCalls + uncached.OptimizeCasCalls)
        );
    }

    /// <summary>
    /// Runs the optimizer on all scenarios and writes a markdown table to the test
    /// output (and to the file named by GAFUL_OPTIMIZER_BENCHMARK_OUTPUT, if set)
    /// </summary>
    [Test]
    [Category("Benchmark")]
    public void CompareOptimizers()
    {
        var s = new StringBuilder();

        s.AppendLine("| Scenario | CAS | Mode | Temps | Computations | CAS calls (build) | CAS calls (optimize) | Optimize time (ms) | Max rel. error |");
        s.AppendLine("|---|---|---|---:|---:|---:|---:|---:|---:|");

        foreach (var scenario in OptimizerScenarios.All)
        foreach (var evaluator in Enum.GetValues<TestEvaluatorKind>())
        foreach (var threeAddress in new[] { false, true })
        {
            if (evaluator != TestEvaluatorKind.Identity && scenario.IsLarge)
                continue;

            if (evaluator == TestEvaluatorKind.Maxima && !Maxima.Utilities.Structures.MaximaConnection.IsAvailable())
                continue;

            var r = OptimizerRunner.Run(new OptimizerRunSettings(scenario, evaluator, threeAddress));

            s.AppendLine(
                $"| {scenario.Name} | {evaluator} | {(threeAddress ? "3-address" : "default")} | {r.TempCount} | {r.ComputationsCount} | {r.BuildCasCalls} | {r.OptimizeCasCalls} | {r.OptimizeMilliseconds:0} | {r.MaxRelativeError:0.0e+0} |"
            );
        }

        var table = s.ToString();

        TestContext.Out.WriteLine(table);

        var outputPath = Environment.GetEnvironmentVariable("GAFUL_OPTIMIZER_BENCHMARK_OUTPUT");

        if (!string.IsNullOrEmpty(outputPath))
            File.WriteAllText(outputPath, table);
    }

    /// <summary>
    /// Writes the generated code of each scenario to the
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
        {
            var settings = new OptimizerRunSettings(scenario, TestEvaluatorKind.Identity, threeAddress);
            var result = OptimizerRunner.Run(settings);

            var fileName = $"{scenario.Name}_{(threeAddress ? "3address" : "default")}.cs.txt";

            File.WriteAllText(
                Path.Combine(folder, fileName),
                $"// {settings}\n// {result.ComputationsCount} computations, {result.TempCount} temps\n\n{result.GeneratedCode}\n/*\n{result.Context.LastOptimizationReport}*/\n"
            );
        }
    }
}
