using System.Text;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search.Algorithms;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search.Problems;
using GeometricAlgebraFulcrumLib.MetaProgramming.UnitTests.Helpers;
using NUnit.Framework;

namespace GeometricAlgebraFulcrumLib.MetaProgramming.UnitTests;

[TestFixture]
public sealed class MetaContextSearchTests
{
    private const double Tolerance = 1e-7;


    public static IEnumerable<IMcOptMetaheuristic> Metaheuristics()
    {
        yield return new McOptRandomSearch();
        yield return new McOptHillClimbing();
        yield return new McOptEvolutionStrategy();
        yield return new McOptGeneticAlgorithm();
        yield return new McOptSimulatedAnnealing();
        yield return new McOptLateAcceptanceHillClimbing();
    }

    private static IEnumerable<TestCaseData> MetaheuristicCases()
        => Metaheuristics().Select(m => new TestCaseData(m).SetArgDisplayNames(m.Name));


    /// <summary>
    /// A toy problem with a known optimum: the cost is the Hamming distance to a
    /// hidden target, plus a penalty that creates a deceptive plateau.
    /// </summary>
    private sealed class HiddenTargetProblem : IMcOptSearchProblem<McOptBitVector>
    {
        private readonly McOptBitVector _target;

        public int EvaluateCalls { get; private set; }

        public string Name => "Hidden target";

        public HiddenTargetProblem(int length, int seed)
        {
            _target = McOptBitVector.Random(length, 0.3, new Random(seed));
        }

        public McOptBitVector CreateInitialState() => new McOptBitVector(_target.Length);
        public McOptBitVector CreateRandomState(Random random) => McOptBitVector.Random(_target.Length, 0.3, random);
        public McOptBitVector Mutate(McOptBitVector state, Random random, double strength)
            => state.Mutate(random, strength <= 0 ? 0 : Math.Max(strength, 1d / _target.Length));
        public McOptBitVector Crossover(McOptBitVector a, McOptBitVector b, Random random)
            => McOptBitVector.UniformCrossover(a, b, random);
        public string GetStateKey(McOptBitVector state) => state.Key;

        public double Evaluate(McOptBitVector state)
        {
            EvaluateCalls++;
            return Enumerable.Range(0, state.Length).Count(i => state[i] != _target[i]);
        }
    }

    [TestCaseSource(nameof(MetaheuristicCases))]
    public void MetaheuristicRespectsBudgetAndMemoizes(IMcOptMetaheuristic metaheuristic)
    {
        var problem = new HiddenTargetProblem(24, 7);
        var budget = McOptSearchBudget.Evaluations(300);

        var result = McOptSearch.Run(problem, metaheuristic, budget, seed: 1);

        TestContext.Out.WriteLine(result);

        Assert.That(result.EvaluationCount, Is.LessThanOrEqualTo(budget.MaxEvaluations));
        Assert.That(problem.EvaluateCalls, Is.EqualTo(result.EvaluationCount), "every distinct state is evaluated once");
        Assert.That(result.BestCost, Is.LessThanOrEqualTo(result.InitialCost));
        Assert.That(result.BestCost, Is.EqualTo(problem.Evaluate(result.BestState)));
        Assert.That(result.History.Select(h => h.BestCost), Is.Ordered.Descending);
    }

    [TestCaseSource(nameof(MetaheuristicCases))]
    public void MetaheuristicIsReproducible(IMcOptMetaheuristic metaheuristic)
    {
        var r1 = McOptSearch.Run(new HiddenTargetProblem(24, 7), metaheuristic, McOptSearchBudget.Evaluations(150), seed: 3);
        var r2 = McOptSearch.Run(new HiddenTargetProblem(24, 7), metaheuristic, McOptSearchBudget.Evaluations(150), seed: 3);

        Assert.That(r2.BestState.Key, Is.EqualTo(r1.BestState.Key));
        Assert.That(r2.EvaluationCount, Is.EqualTo(r1.EvaluationCount));
    }

    [Test]
    public void LocalSearchSolvesToyProblem()
    {
        foreach (var metaheuristic in new IMcOptMetaheuristic[] { new McOptLateAcceptanceHillClimbing(), new McOptSimulatedAnnealing(), new McOptHillClimbing() })
        {
            var result = McOptSearch.Run(new HiddenTargetProblem(24, 7), metaheuristic, McOptSearchBudget.Evaluations(1000), seed: 1);

            Assert.That(result.BestCost, Is.EqualTo(0), metaheuristic.Name);
        }
    }

    [Test]
    public void TargetCostStopsTheSearch()
    {
        var budget = new McOptSearchBudget { MaxEvaluations = 1000, TargetCost = 5 };

        var result = McOptSearch.Run(new HiddenTargetProblem(24, 7), new McOptLateAcceptanceHillClimbing(), budget, seed: 1);

        Assert.That(result.BestCost, Is.LessThanOrEqualTo(5));
        Assert.That(result.StopReason, Is.EqualTo("target cost"));
    }


    private sealed record PreparedScenario(
        MetaContext Context,
        IReadOnlyDictionary<string, double>[] Samples,
        Dictionary<string, double>[] Expected
    );

    private static PreparedScenario Prepare(string scenarioName, TestEvaluatorKind evaluator, bool threeAddress = false)
    {
        var settings = new OptimizerRunSettings(
            OptimizerScenarios.All.First(s => s.Name == scenarioName),
            evaluator,
            threeAddress,
            false
        );

        var context = OptimizerRunner.CreateContext(settings);
        settings.Scenario.Build(context);

        var random = new Random(12345);
        var names = context.GetParameterVariables().Select(p => p.InternalName).ToArray();

        var samples = Enumerable.Range(0, 6)
            .Select(_ => (IReadOnlyDictionary<string, double>)names.ToDictionary(
                n => n,
                _ => (random.Next(2) == 0 ? -1 : 1) * (0.5 + 1.5 * random.NextDouble())))
            .ToArray();

        var expected = samples
            .Select(s => MetaContextNumericEvaluator.EvaluateOutputs(context, s))
            .ToArray();

        context.OptimizeContext();

        return new PreparedScenario(context, samples, expected);
    }

    private static double MaxRelativeError(PreparedScenario scenario, MetaContext context)
    {
        foreach (var variable in context.GetComputedVariables())
        foreach (var rhsVariable in variable.RhsComputedVariables)
            Assert.That(rhsVariable.ComputationOrder, Is.LessThan(variable.ComputationOrder), "computation order");

        var maxError = 0d;
        for (var i = 0; i < scenario.Samples.Length; i++)
        {
            var actual = MetaContextNumericEvaluator.EvaluateOutputs(context, scenario.Samples[i]);

            foreach (var (name, expected) in scenario.Expected[i])
            {
                Assert.That(actual.ContainsKey(name), $"output {name} is missing");

                if (!double.IsFinite(expected)) continue;

                var error = Math.Abs(actual[name] - expected) / Math.Max(1d, Math.Abs(expected));
                maxError = Math.Max(maxError, double.IsNaN(error) ? double.PositiveInfinity : error);
            }
        }

        return maxError;
    }

    public static IEnumerable<TestCaseData> MergeSearchCases()
    {
        foreach (var scenario in new[] { "ScalarAlgebra", "Rotor3D", "RotateVector3D" })
        foreach (var metaheuristic in Metaheuristics())
            yield return new TestCaseData(scenario, metaheuristic)
                .SetArgDisplayNames(scenario, metaheuristic.Name);
    }

    /// <summary>
    /// Every context decoded by the search must stay numerically equivalent, and the
    /// best one must not cost more than the plain optimizer's result
    /// </summary>
    [TestCaseSource(nameof(MergeSearchCases))]
    public void MergeSearchKeepsCodeEquivalent(string scenarioName, IMcOptMetaheuristic metaheuristic)
    {
        var scenario = Prepare(scenarioName, TestEvaluatorKind.AngouriMath);
        var baseCost = scenario.Context.ComputationsCount;
        var baseText = scenario.Context.ToString();

        var result = McOptMergeSearch.Run(scenario.Context, metaheuristic, McOptSearchBudget.Evaluations(25), seed: 5);

        TestContext.Out.WriteLine(result.Search);
        TestContext.Out.WriteLine(scenario.Context.SimplificationCache);

        Assert.That(scenario.Context.ToString(), Is.EqualTo(baseText), "the base context must not change");
        Assert.That(result.Search.InitialCost, Is.EqualTo(baseCost));
        Assert.That(result.Search.BestCost, Is.LessThanOrEqualTo(baseCost));
        Assert.That(result.BestContext.ComputationsCount, Is.EqualTo(result.Search.BestCost));
        Assert.That(result.Search.FailedEvaluationCount, Is.EqualTo(0));
        Assert.That(MaxRelativeError(scenario, result.BestContext), Is.LessThan(Tolerance));
    }

    [Test]
    public void EveryDecodedStateIsEquivalent()
    {
        var scenario = Prepare("Rotor3D", TestEvaluatorKind.AngouriMath);
        var problem = new McOptMergeSelectionProblem(scenario.Context);
        var random = new Random(11);

        var states = new List<McOptBitVector>
        {
            problem.CreateInitialState(),
            new McOptBitVector(Enumerable.Repeat(true, problem.VariableCount).ToArray())
        };

        for (var i = 0; i < 6; i++)
            states.Add(problem.CreateRandomState(random));

        foreach (var state in states)
        {
            var context = problem.Decode(state);

            Assert.That(MaxRelativeError(scenario, context), Is.LessThan(Tolerance), state.Key);
        }
    }

    [Test]
    public void ContextCopiesShareTheCasCache()
    {
        var scenario = Prepare("Rotor3D", TestEvaluatorKind.AngouriMath);
        var cache = scenario.Context.SimplificationCache;

        var copy = scenario.Context.GetContextCopy();
        Assert.That(copy.SimplificationCache, Is.SameAs(cache));

        var problem = new McOptMergeSelectionProblem(scenario.Context);
        var state = new McOptBitVector(Enumerable.Repeat(true, problem.VariableCount).ToArray());

        problem.Decode(state);
        var casCalls = cache.CasCallCount;

        // Decoding the same state again in a fresh copy must not call the CAS
        var again = problem.Decode(state);
        Assert.That(cache.CasCallCount, Is.EqualTo(casCalls));
        Assert.That(cache.ReboundHitCount, Is.GreaterThan(0));
        Assert.That(MaxRelativeError(scenario, again), Is.LessThan(Tolerance));
    }


    /// <summary>
    /// Runs the original evolutionary optimizer (MetaContextGeneticOptimizer) with a
    /// comparable number of evaluations, for the benchmark write-up.
    /// </summary>
    [Test, Explicit, Category("Benchmark")]
    public void BenchmarkOriginalEvolutionaryOptimizer()
    {
        var scenarioNames = (Environment.GetEnvironmentVariable("GAFUL_SEARCH_BENCHMARK_SCENARIOS") ?? "Rotor3D,RotateVector3D,CgaSphereCenter").Split(',');
        var budget = int.TryParse(Environment.GetEnvironmentVariable("GAFUL_SEARCH_BENCHMARK_BUDGET"), out var b) ? b : 100;

        foreach (var scenarioName in scenarioNames)
        foreach (var seed in new[] { 1, 2, 3 })
        {
            var scenario = Prepare(scenarioName, TestEvaluatorKind.AngouriMath);
            var startCost = scenario.Context.ComputationsCount;
            var casCalls = scenario.Context.SimplificationCache.CasCallCount;

            var parameters = new GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Genetic.McGOptParameters
            {
                RandomGenerator = new Random(seed),
                GenerationCount = Math.Max(1, budget / 4)
            };

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            var best = GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Genetic.MetaContextGeneticOptimizer.Process(parameters, scenario.Context);
            stopwatch.Stop();

            var line = $"| {scenarioName} | Original ES (1+4) | seed {seed} | {startCost} -> {best.ComputationsCount} | {stopwatch.Elapsed.TotalSeconds:0.0} s | CAS calls {scenario.Context.SimplificationCache.CasCallCount - casCalls} | max error {MaxRelativeError(scenario, best):0.0e0} |";
            TestContext.Out.WriteLine(line);
            Console.WriteLine(line);
        }
    }

    /// <summary>
    /// Compares the metaheuristics on the merge selection problem with the same
    /// evaluation budget and several seeds. Writes a markdown table to the file named
    /// by GAFUL_SEARCH_BENCHMARK_OUTPUT if set.
    /// </summary>
    [Test, Explicit, Category("Benchmark")]
    public void CompareMetaheuristics()
    {
        var scenarioNames = (Environment.GetEnvironmentVariable("GAFUL_SEARCH_BENCHMARK_SCENARIOS") ?? "Rotor3D,RotateVector3D,CgaSphereCenter").Split(',');
        var budget = int.TryParse(Environment.GetEnvironmentVariable("GAFUL_SEARCH_BENCHMARK_BUDGET"), out var b) ? b : 100;
        var seconds = int.TryParse(Environment.GetEnvironmentVariable("GAFUL_SEARCH_BENCHMARK_SECONDS"), out var t) ? t : 0;
        var seeds = (Environment.GetEnvironmentVariable("GAFUL_SEARCH_BENCHMARK_SEEDS") ?? "1,2,3").Split(',').Select(int.Parse).ToArray();
        var algorithms = Environment.GetEnvironmentVariable("GAFUL_SEARCH_BENCHMARK_ALGORITHMS");

        var searchBudget = new McOptSearchBudget
        {
            MaxEvaluations = budget,
            MaxTime = seconds > 0 ? TimeSpan.FromSeconds(seconds) : null
        };

        var text = new StringBuilder();
        text.AppendLine($"Budget: {budget} distinct evaluations{(seconds > 0 ? $" or {seconds} s" : "")} per run, seeds {string.Join(", ", seeds)}, AngouriMath CAS, cost = ComputationsCount");
        text.AppendLine();
        text.AppendLine("| Scenario | Metaheuristic | Start cost | Best cost per seed | Mean best | Mean evals to best | Mean evals | Mean time (s) |");
        text.AppendLine("|---|---|---|---|---|---|---|---|");

        foreach (var scenarioName in scenarioNames)
        foreach (var metaheuristic in Metaheuristics().Where(m => algorithms is null || algorithms.Split(',').Any(a => m.Name.StartsWith(a))))
        {
            var results = seeds.Select(seed =>
            {
                var scenario = Prepare(scenarioName, TestEvaluatorKind.AngouriMath);
                var r = McOptMergeSearch.Run(scenario.Context, metaheuristic, searchBudget, seed);

                Assert.That(MaxRelativeError(scenario, r.BestContext), Is.LessThan(Tolerance));
                return r.Search;
            }).ToList();

            var line = $"| {scenarioName} | {metaheuristic.Name} | {results[0].InitialCost} | {string.Join(", ", results.Select(r => r.BestCost))} | {results.Average(r => r.BestCost):0.0} | {results.Average(r => r.History[^1].EvaluationCount):0} | {results.Average(r => r.EvaluationCount):0} | {results.Average(r => r.Elapsed.TotalSeconds):0.0} |";

            text.AppendLine(line);
            TestContext.Out.WriteLine(line);
            Console.WriteLine(line);
        }

        var output = Environment.GetEnvironmentVariable("GAFUL_SEARCH_BENCHMARK_OUTPUT");
        if (!string.IsNullOrEmpty(output))
            File.WriteAllText(output, text.ToString());
    }
}
