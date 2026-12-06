using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Bivectors;

// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator
public class WittBivectorAccuracyEvaluator(WittQuadraticSpace space,
    string spaceName,
    int trials = 1000,
    int seed = 42)
{
    /// <summary>Independent reference metric (not read back from the space under test).</summary>
    private ReferenceMetricContext Reference
        => field ??= ReferenceMetricContext.FromWitt(Space.PositiveDimensions, Space.NegativeDimensions);

    private QuadraticBivectorAccuracyEvaluator<WittQuadraticSpace, WittSubspace, WittBivector, WittSimilitude> Suite
        => field ??= new QuadraticBivectorAccuracyEvaluator<WittQuadraticSpace, WittSubspace, WittBivector, WittSimilitude>(Space, Reference, _random, Trials, PrintResults);


    public void RunFullBenchmark()
    {
        Console.WriteLine($"--- Accuracy Benchmark: WittQuadraticBivector [{SpaceName}] (dim={Dimensions}, p={Space.PositiveDimensions}, q={Space.NegativeDimensions}) over {Trials} trials ---");

        // Checks kept from the original evaluator
        RunTriangleInequalityBenchmark();

        // Reference-based geometric / algebraic / numerical checks (shared)
        Suite.RunAll();
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    // Adds the signatures the old catalogue never contained: p < q (negative tail: Lorentzian ordering), p = 0
    // (anti-Euclidean, metric −I), p = q (split: no tail), and (2, n − 2).
    private static List<(string name, WittQuadraticSpace space)> GetSpaces(int minDim, int maxDim)
    {
        var configs = new List<(string, WittQuadraticSpace)>();

        for (var n = Math.Max(2, minDim); n <= maxDim; n++)
            configs.Add(("Euclidean", WittQuadraticSpace.Euclidean(n)));

        for (var n = Math.Max(2, minDim); n <= maxDim; n++)
            configs.Add(($"AntiEuclidean Witt(0,{n})", WittQuadraticSpace.Witt(0, n)));

        for (var n = Math.Max(2, minDim); n <= maxDim; n++)
            configs.Add(("Minkowski", WittQuadraticSpace.Minkowski(n)));

        for (var n = Math.Max(3, minDim); n <= maxDim; n++)
            configs.Add(($"Lorentzian Witt(1,{n - 1})", WittQuadraticSpace.Witt(1, n - 1)));

        for (var n = Math.Max(2, minDim); n <= maxDim; n++)
            if (n % 2 == 0)
                configs.Add(($"Split Witt({n / 2},{n / 2})", WittQuadraticSpace.Witt(n / 2, n / 2)));

        for (var n = Math.Max(5, minDim); n <= maxDim; n++)
        {
            configs.Add(($"Witt({n - 2},2)", WittQuadraticSpace.Witt(n - 2, 2)));
            configs.Add(($"Witt(2,{n - 2})", WittQuadraticSpace.Witt(2, n - 2)));
        }

        for (var n = Math.Max(7, minDim); n <= maxDim; n++)
            configs.Add(($"Witt({n - 3},3)", WittQuadraticSpace.Witt(n - 3, 3)));

        return configs;
    }

    public static void RunFullBenchmarks(int trials = 1000, int seed = 42, int minDimensions = 2, int maxDimensions = 12)
    {
        foreach (var (name, s) in GetSpaces(minDimensions, maxDimensions))
            new WittBivectorAccuracyEvaluator(s, name, trials, seed).RunFullBenchmark();
    }

    public static void RunFullBenchmarks(int[] dimensionsList, int trials = 1000, int seed = 42)
    {
        foreach (var n in dimensionsList)
        foreach (var (name, s) in GetSpaces(n, n))
            new WittBivectorAccuracyEvaluator(s, name, trials, seed).RunFullBenchmark();
    }


    private readonly Random _random = new(seed + space.Dimensions);

    public WittQuadraticSpace Space { get; } = space;
    public string SpaceName { get; } = spaceName;
    public int Dimensions { get; } = space.Dimensions;
    public int Trials { get; } = trials;
    public double DisplayTolerance { get; set; } = 1e-7;


    // --- 1. Algebraic Operations ---

    // --- 2. Matrix-free application ---

    // --- 3. Norm / inner product ---

    // --- 4. Contractions ---

    // --- 5. Exp / log ---

    // --- 6. BCH / SLERP ---

    // --- 7. DecomposeToBlades ---

    // --- 8. Commutator ---

    // --- 9. Jacobi ---

    // --- 10. Trace ---

    // --- 11. Determinant ---

    // --- 12. Projection / rejection ---

    // --- 13. Simple blade ---

    // --- 14. Cayley ---

    // --- 15. Pfaffian ---

    // --- 16. Killing form ---

    // --- 17. Adjoint ---

    // --- 18. Commuting BCH ---

    // --- 19. Triangle inequality ---
    public void RunTriangleInequalityBenchmark()
    {
        if (!Enumerable.All<double>(Space.MetricMatrix.Diagonal(), x => x > 0)) return;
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
        PrintResults("Triangle Inequality", stats);
    }

    // --- 20. Invariant subspaces ---

    // --- 21. Exp isometry ---

    // --- 22. Bivector from rotor ---

    // --- 23. ScaleInPlace ---

    // --- 24. Canonical subspaces ---

    // --- 25. Commuting subspaces ---

    // --- 26. ApplyExponential ---

    // --- 27. Euclidean distance ---

    // --- 28. SolveSupport ---


    // ---------------------------------------------------------------------
    // Factory + reporting
    // ---------------------------------------------------------------------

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
