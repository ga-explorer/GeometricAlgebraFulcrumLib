using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Bivectors;

// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator

/// <summary>
/// Empirical accuracy evaluator for <c>CanonicalQuadraticBivector</c> across all canonical
/// signatures (Euclidean, anti-Euclidean, Minkowski, Lorentzian, Witt-ordered, Galilean,
/// random indefinite, degenerate, degenerate indefinite).
/// </summary>
public class CanonicalBivectorAccuracyEvaluator(
    CanonicalQuadraticSpace space,
    string spaceName,
    int trials = 1000,
    int seed = 42)
{
    public static void RunFullBenchmarks(int trials = 1000, int seed = 42, int minDimensions = 2, int maxDimensions = 11)
    {
        foreach (var (name, s) in GetSpaces(minDimensions, maxDimensions, seed))
            new CanonicalBivectorAccuracyEvaluator(s, name, trials, seed).RunFullBenchmark();
    }

    public static void RunFullBenchmarks(int[] dimensionsList, int trials = 1000, int seed = 42)
    {
        foreach (var n in dimensionsList)
            foreach (var (name, s) in GetSpaces(n, n, seed))
                new CanonicalBivectorAccuracyEvaluator(s, name, trials, seed).RunFullBenchmark();
    }


    private readonly Random _random = new(seed + space.Dimensions);

    public CanonicalQuadraticSpace Space { get; } = space;

    public string SpaceName { get; } = spaceName;

    public int Dimensions { get; } = space.Dimensions;

    public int Trials { get; } = trials;

    public double DisplayTolerance { get; set; } = 1e-7;


    /// <summary>Independent reference metric (not read back from the space under test).</summary>
    private ReferenceMetricContext Reference
        => field ??= ReferenceMetricContext.FromDiagonalSigns(Space.MetricMatrixDiagonal.ToArray());

    private QuadraticBivectorAccuracyEvaluator<CanonicalQuadraticSpace, CanonicalSubspace, CanonicalBivector, CanonicalSimilitude> Suite
        => field ??= new QuadraticBivectorAccuracyEvaluator<CanonicalQuadraticSpace, CanonicalSubspace, CanonicalBivector, CanonicalSimilitude>(Space, Reference, _random, Trials, PrintResults);


    public void RunFullBenchmark()
    {
        Console.WriteLine($"--- Accuracy Benchmark: CanonicalQuadraticBivector [{SpaceName}] (dim={Dimensions}) over {Trials} trials ---");

        // Checks kept from the original evaluator
        RunTriangleInequalityBenchmark();

        // Reference-based geometric / algebraic / numerical checks (shared)
        Suite.RunAll();
    }


    // --- 18. Triangle inequality ---
    public void RunTriangleInequalityBenchmark()
    {
        if (!Space.MetricMatrix.Diagonal().All(x => x > 0)) return;
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var a = Space.RandomBivector(_random);
            var b = Space.RandomBivector(_random);
            var c = Space.RandomBivector(_random);

            var dab = a.MetricDistanceTo(b);
            var dbc = b.MetricDistanceTo(c);
            var dac = a.MetricDistanceTo(c);
            stats.Add(Math.Max(0.0, dac - dab - dbc));
        }

        PrintResults("Triangle Inequality (max(0, dAC - dAB - dBC))", stats);
    }


    // ---------------------------------------------------------------------
    // Shared helpers
    // ---------------------------------------------------------------------

    // The old catalogue had one degenerate family (PSD, one radical) and an "indefinite" family that could
    // draw all +1 or all −1. Large parts of the library were therefore never exercised: negative-definite
    // metrics, signs interleaved as in Witt-ordered spaces, radicals at the front (PGA), several radicals,
    // and — most importantly — degenerate metrics with an indefinite quotient, which select the indefinite
    // branches of FactorizeIsometryIntoReflections, IsIsometryInExpImage and LogOfRadicalFixingIsometry.
    private static List<(string name, CanonicalQuadraticSpace space)> GetSpaces(int minDim, int maxDim, int seed = 42)
    {
        var rnd = new Random(seed);
        var configs = new List<(string, CanonicalQuadraticSpace)>();

        for (var n = Math.Max(2, minDim); n <= maxDim; n++)
            configs.Add(("Euclidean", CanonicalQuadraticSpace.Euclidean(n)));

        for (var n = Math.Max(2, minDim); n <= maxDim; n++)
            configs.Add(("AntiEuclidean", CanonicalQuadraticSpace.AntiEuclidean(n)));

        for (var n = Math.Max(3, minDim); n <= maxDim; n++)
            configs.Add(("Minkowski", CanonicalQuadraticSpace.Minkowski(n)));

        for (var n = Math.Max(3, minDim); n <= maxDim; n++)
            configs.Add(("Lorentzian", CanonicalQuadraticSpace.Lorentzian(n)));

        for (var n = Math.Max(4, minDim); n <= maxDim; n++)
            configs.Add(($"Witt-ordered({n / 2},{n - n / 2})", CanonicalQuadraticSpace.Witt(n / 2, n - n / 2, 0)));

        for (var n = Math.Max(4, minDim); n <= maxDim; n++)
        {
            // at least one +1 and one −1 at random distinct positions, the rest random
            var diagonal = Enumerable.Range(0, n).Select(_ => rnd.Next(2) == 0 ? -1d : 1d).ToArray();
            var positiveIndex = rnd.Next(n);
            var negativeIndex = (positiveIndex + 1 + rnd.Next(n - 1)) % n;
            diagonal[positiveIndex] = 1d;
            diagonal[negativeIndex] = -1d;

            configs.Add(("Random Indefinite", CanonicalQuadraticSpace.Canonical(diagonal)));
        }

        for (var n = Math.Max(3, minDim); n <= maxDim; n++)
            configs.Add(("Galilean", CanonicalQuadraticSpace.Galilean(n)));

        for (var n = Math.Max(3, minDim); n <= maxDim; n++)
            configs.Add(("PGA-like (radical first)",
                CanonicalQuadraticSpace.Canonical(Enumerable.Range(0, n).Select(i => i == 0 ? 0.0 : 1.0).ToArray())));

        for (var n = Math.Max(3, minDim); n <= maxDim; n++)
        {
            var k = rnd.Next(0, n);
            configs.Add(("Degenerate",
                CanonicalQuadraticSpace.Canonical(Enumerable.Range(0, n).Select(i => i == k ? 0.0 : 1.0).ToArray())));
        }

        for (var n = Math.Max(4, minDim); n <= maxDim; n++)
        {
            // indefinite quotient, 1 or 2 radicals at random positions
            var radicalCount = n >= 5 ? 1 + rnd.Next(2) : 1;
            var diagonal = new double[n];
            var order = Enumerable.Range(0, n).OrderBy(_ => rnd.Next()).ToArray();

            for (var i = 0; i < n; i++)
            {
                var position = order[i];
                diagonal[position] = i < radicalCount ? 0.0 : i == radicalCount ? 1.0 : i == radicalCount + 1 ? -1.0 : rnd.Next(2) == 0 ? -1.0 : 1.0;
            }

            configs.Add(("Degenerate Indefinite", CanonicalQuadraticSpace.Canonical(diagonal)));
        }

        for (var n = Math.Max(5, minDim); n <= maxDim; n++)
        {
            var p = (n - 1) / 2;
            configs.Add(($"Witt-ordered({p},{p},{n - 2 * p})", CanonicalQuadraticSpace.Witt(p, p, n - 2 * p)));
        }

        return configs;
    }

    private void PrintResults(string testName, DataStatistics stats)
    {
        if (stats.GetMax().IsNearZero(DisplayTolerance)) return;

        Console.WriteLine($"\n[{SpaceName}] Dimension: {Dimensions}, [{testName}]");
        Console.WriteLine($"{"Minimum Error",-15}: {stats.GetMin(),12:E5}");
        Console.WriteLine($"{" Median Error",-15}: {stats.GetMedian(),12:E5}");
        Console.WriteLine($"{"Maximum Error",-15}: {stats.GetMax(),12:E5}");
        Console.WriteLine($"{"Modified Z-Score Outlier Ratio",-15}: {stats.GetModifiedZScoreOutlierRatio(),12:E5}");
        Console.WriteLine();
    }
}
