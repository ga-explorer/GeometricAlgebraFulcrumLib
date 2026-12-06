using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;
using MathNet.Numerics.LinearAlgebra.Double;
using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;


namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Similitudes;

// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator

/// <summary>
/// Empirical accuracy evaluator for <c>CanonicalSimilitude</c> across all canonical signatures
/// (Euclidean, anti-Euclidean, Minkowski, Lorentzian, Witt-ordered, Galilean, random indefinite,
/// degenerate, degenerate indefinite).
/// </summary>
public class CanonicalSimilitudeAccuracyEvaluator(
    CanonicalQuadraticSpace space,
    string spaceName,
    int trials = 1000,
    int seed = 42)
{
    public static void RunFullBenchmarks(int trials = 1000, int seed = 42, int minDimensions = 2, int maxDimensions = 10)
    {
        foreach (var (name, s) in GetSpaces(minDimensions, maxDimensions, seed))
            new CanonicalSimilitudeAccuracyEvaluator(s, name, trials, seed).RunFullBenchmark();
    }

    public static void RunFullBenchmarks(int[] dimensionsList, int trials = 1000, int seed = 42)
    {
        foreach (var n in dimensionsList)
            foreach (var (name, s) in GetSpaces(n, n, seed))
                new CanonicalSimilitudeAccuracyEvaluator(s, name, trials, seed).RunFullBenchmark();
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

    private QuadraticSimilitudeAccuracyEvaluator<CanonicalQuadraticSpace, CanonicalSubspace, CanonicalBivector, CanonicalSimilitude> Suite
        => field ??= new QuadraticSimilitudeAccuracyEvaluator<CanonicalQuadraticSpace, CanonicalSubspace, CanonicalBivector, CanonicalSimilitude>(Space, Reference, _random, Trials, PrintResults);


    public void RunFullBenchmark()
    {
        Console.WriteLine($"--- Accuracy Benchmark: CanonicalSimilitude [{SpaceName}] (dim={Dimensions}) over {Trials} trials ---");

        // Checks kept from the original evaluator
        RunBasicPropertiesBenchmark();
        RunMapSubspaceZeroGradeBenchmark();
        RunOperatorsComposeBenchmark();
        RunTolerancesValidBenchmark();

        // Reference-based geometric / algebraic / numerical checks (shared)
        Suite.RunAll();
    }


// ---------------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------------

    /// <summary>
    /// Random similitude with 0…n reflections and scale in [1, 1.5]. Normals are drawn independently and
    /// resampled until |⟨n,n⟩| ≥ ¼‖n‖², so each reflection has ‖H‖₂ ≤ 9. The library's RandomSimilitude
    /// accepted any |⟨n,n⟩| > Zero (absolute): in indefinite spaces that produced ‖S‖_F up to 1.6e4 and
    /// reflection-chain amplification up to 1e24 (NumPy replica), and the absolute error measures of the
    /// tests below reported that amplification as inaccuracy.
    /// </summary>
    private CanonicalSimilitude RandomSimilitude()
    {
        var count = _random.Next(0, Dimensions + 1);
        var scale = 1.0 + 0.5 * _random.NextDouble();

        if (count == 0)
            return Space.IdentitySimilitude(scale);

        var normals = new DenseMatrix(Dimensions, count);
        for (var c = 0; c < count; c++)
            normals.SetColumn(c, RandomWellConditionedNormal());

        return Space.Similitude(normals, scale);
    }

    /// <summary>Random vector with |⟨n,n⟩| ≥ ¼‖n‖²; falls back to the first non-radical basis vector.</summary>
    private RealVector RandomWellConditionedNormal()
    {
        for (var attempt = 0; attempt < 1000; attempt++)
        {
            var v = _random.GetMathNetRealVector(Dimensions);
            var euclideanSq = v.DotProduct(v);
            if (euclideanSq > 0.0 && Math.Abs(Space.NormSquared(v)) >= 0.25 * euclideanSq)
                return v;
        }

        for (var i = 0; i < Dimensions; i++)
            if (Space.MetricMatrixDiagonalItem(i) != 0.0)
            {
                var e = DenseVector.Build.Dense(Dimensions);
                e[i] = 1.0;
                return e;
            }

        throw new InvalidOperationException("The metric has no non-null direction.");
    }

    /// <summary>
    /// |s|·Π‖H_i‖₂ — the amplification of rounding when the reflections are applied one after another
    /// (each MapVector step carries an error ~eps·‖current vector‖). Equals |s| for a Euclidean metric.
    /// </summary>
    private double ReflectionChainNorm(CanonicalSimilitude sim)
    {
        var chain = Math.Abs(sim.ScalingFactor);

        for (var i = 0; i < sim.Count; i++)
        {
            var n = sim.GetReflectionVector(i);
            var mn = Space.GetMetricWeightedVector(n);
            var h = DenseMatrix.CreateIdentity(Dimensions) - (2.0 / n.DotProduct(mn)) * n.OuterProduct(mn);
            chain *= h.L2Norm();
        }

        return Math.Max(chain, double.Epsilon);
    }


    // ---------------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------------

    private RealVector GetRandomNonNullVector()
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            var v = _random.GetMathNetRealVector(Dimensions);
            if (Math.Abs(Space.NormSquared(v)) > Space.Tolerances.Zero)
                return v;
        }

        for (var i = 0; i < Dimensions; i++)
            if (Math.Abs(Space.MetricMatrixDiagonalItem(i)) > Space.Tolerances.Zero)
            {
                var e = DenseVector.Build.Dense(Dimensions);
                e[i] = 1.0;
                return e;
            }

        throw new InvalidOperationException("Cannot generate non-null vector.");
    }


    // ---------------------------------------------------------------------
    // 2. Basic properties
    // ---------------------------------------------------------------------
    public void RunBasicPropertiesBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sim = RandomSimilitude();
            var count = sim.Count;
            var err = 0.0;

            if (sim.SpaceDimensions != Dimensions) err += 1.0;
            if (sim.IsProperRotation != (count % 2 == 0)) err += 1.0;

            var vectors = sim.ToList();
            if (vectors.Count != count) err += 1.0;

            for (var i = 0; i < count; i++)
            {
                if (sim[i].Count != Dimensions) err += 1.0;
                err += (sim[i] - sim.GetReflectionVector(i)).L2Norm();
            }

            var m = sim.GetReflectionVectorsMatrix();
            if (m.RowCount != Dimensions) err += 1.0;
            if (m.ColumnCount != count) err += 1.0;

            stats.Add(err);
        }

        PrintResults("Basic Structural Properties", stats);
    }


    // ---------------------------------------------------------------------
    // 9. MapSubspace zero-grade
    // ---------------------------------------------------------------------
    public void RunMapSubspaceZeroGradeBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sim = RandomSimilitude();
            var scalar = Space.Scalar(2.5);
            var mapped = sim.MapSubspace(scalar);

            var err = mapped.SubspaceDimensions == 0 ? 0.0 : 1.0;
            err += Math.Abs(mapped.Weight - scalar.Weight);
            stats.Add(err);
        }

        PrintResults("MapSubspace Grade 0", stats);
    }


    // ---------------------------------------------------------------------
    // 22. Operators compose
    // ---------------------------------------------------------------------
    public void RunOperatorsComposeBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var a = RandomSimilitude();
            var b = RandomSimilitude();

            var c1 = a * b;
            var c2 = a.Compose(b);
            var err = 0.0;
            if (c1.Count != c2.Count) err += 1.0;
            err += Math.Abs(c1.ScalingFactor - c2.ScalingFactor);
            err += (c1.GetSimilarityMatrix() - c2.GetSimilarityMatrix()).FrobeniusNorm();

            var div = a / b;
            var expected = a * b.GetInverse();
            err += (div.GetSimilarityMatrix() - expected.GetSimilarityMatrix()).FrobeniusNorm();
            stats.Add(err);
        }

        PrintResults("Operators * and / vs methods", stats);
    }


    // ---------------------------------------------------------------------
    // 23. Tolerances valid
    // ---------------------------------------------------------------------
    public void RunTolerancesValidBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sim = RandomSimilitude();
            var err = sim.Tolerances is null ? 1.0 : 0.0;
            if (sim.Tolerances is not null && !sim.Tolerances.IsValid()) err += 1.0;
            stats.Add(err);
        }

        PrintResults("Tolerances Validity", stats);
    }


    // ---------------------------------------------------------------------
    // Space factory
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
