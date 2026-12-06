using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Similitudes;

using RealMatrix = MathNet.Numerics.LinearAlgebra.Matrix<double>;
using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator

/// <summary>
/// Empirical accuracy evaluator for <c>SylvesterSimilitude</c> over the catalogue in
/// <see cref="SylvesterAccuracyTestSpaces"/>. Random similitudes use independently drawn normals with
/// |⟨n,n⟩| ≥ ¼‖n‖‖Mn‖ (a scale-invariant bound, ‖H‖₂ ≤ 9), so they are generic group elements and not the
/// involutions produced by the library's orthogonalized RandomSimilitude. Errors produced by applying a chain of
/// reflections are relative to the chain norm χ = |s|·Π‖Hᵢ‖₂ (the rounding amplification of that chain).
/// </summary>
public class SylvesterSimilitudeAccuracyEvaluator(
    SylvesterTestSpace testSpace,
    int trials = 1000,
    int seed = 42)
{
    public static void RunFullBenchmarks(int trials = 1000, int seed = 42, int minDimensions = 2, int maxDimensions = 10)
    {
        foreach (var testSpace in SylvesterAccuracyTestSpaces.GetSpaces(minDimensions, maxDimensions, seed))
            new SylvesterSimilitudeAccuracyEvaluator(testSpace, trials, seed).RunFullBenchmark();
    }

    public static void RunFullBenchmarks(int[] dimensionsList, int trials = 1000, int seed = 42)
    {
        foreach (var n in dimensionsList)
            foreach (var testSpace in SylvesterAccuracyTestSpaces.GetSpaces(n, seed))
                new SylvesterSimilitudeAccuracyEvaluator(testSpace, trials, seed).RunFullBenchmark();
    }


    private readonly Random _random = new(seed + testSpace.Dimensions);

    public SylvesterTestSpace TestSpace { get; } = testSpace;

    public SylvesterQuadraticSpace Space { get; } = testSpace.Space;

    public string SpaceName { get; } = testSpace.Name;

    public int Dimensions { get; } = testSpace.Dimensions;

    public int Trials { get; } = trials;

    public double DisplayTolerance { get; set; } = 1e-7;

    private RealMatrix ReferenceMetric => TestSpace.ReferenceMetric;

    private double MetricNorm => Math.Max(TestSpace.MetricNorm, double.Epsilon);


    /// <summary>Independent reference metric (not read back from the space under test).</summary>
    private ReferenceMetricContext Reference
        => field ??= ReferenceMetricContext.FromEigenFrame(
            ReferenceMetric,
            DenseMatrix.OfColumnVectors(Enumerable.Range(0, Dimensions).Select(i => TestSpace.EigenVector(i)).ToArray()),
            TestSpace.Eigenvalues.ToArray());

    private QuadraticSimilitudeAccuracyEvaluator<SylvesterQuadraticSpace, SylvesterSubspace, SylvesterBivector, SylvesterSimilitude> Suite
        => field ??= new QuadraticSimilitudeAccuracyEvaluator<SylvesterQuadraticSpace, SylvesterSubspace, SylvesterBivector, SylvesterSimilitude>(Space, Reference, _random, Trials, PrintResults);


    public void RunFullBenchmark()
    {
        Console.WriteLine($"--- Accuracy Benchmark: SylvesterSimilitude [{SpaceName}] (dim={Dimensions}, signature=({TestSpace.PositiveCount},{TestSpace.NegativeCount},{TestSpace.NullCount})) over {Trials} trials ---");

        // Checks kept from the original evaluator
        RunBasicPropertiesBenchmark();
        RunBaseSpaceConsistencyBenchmark();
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
    /// Random similitude with 0…n independently drawn reflections and scale in [1, 1.5]; normals satisfy
    /// |⟨n,n⟩| ≥ ¼‖n‖‖Mn‖ (‖H‖₂ ≤ 9 for every metric scale).
    /// </summary>
    private SylvesterSimilitude RandomSimilitude()
    {
        var count = _random.Next(0, Dimensions + 1);
        var scale = 1.0 + 0.5 * _random.NextDouble();

        if (count == 0)
            return Space.IdentitySimilitude(scale);

        var normals = new DenseMatrix(Dimensions, count);
        for (var c = 0; c < count; c++)
            normals.SetColumn(c, RandomWellConditionedNormal(0.25));

        return Space.Similitude(normals, scale);
    }

    /// <summary>
    /// Random vector with |wᵀMw| ≥ ratio·‖w‖‖Mw‖: random draws, then perturbed random eigenvectors, then a random
    /// non-radical eigenvector (ratio 1).
    /// </summary>
    private RealVector RandomWellConditionedNormal(double ratio)
    {
        bool IsAcceptable(RealVector w)
        {
            var mw = ReferenceMetric * w;
            var mwNorm = mw.L2Norm();
            return mwNorm > 0.0 && Math.Abs(w.DotProduct(mw)) >= ratio * w.L2Norm() * mwNorm;
        }

        for (var attempt = 0; attempt < 200; attempt++)
        {
            var w = _random.GetMathNetRealVector(Dimensions);
            if (IsAcceptable(w)) return w;
        }

        var nonRadical = TestSpace.PositiveIndices.Concat(TestSpace.NegativeIndices).ToArray();
        if (nonRadical.Length == 0)
            throw new InvalidOperationException("The metric has no non-null direction.");

        for (var attempt = 0; attempt < 200; attempt++)
        {
            var q = TestSpace.EigenVector(nonRadical[_random.Next(nonRadical.Length)]);
            var noise = _random.GetMathNetRealVector(Dimensions);
            var w = q + noise * (0.3 / noise.L2Norm());
            if (IsAcceptable(w)) return w;
        }

        return TestSpace.EigenVector(nonRadical[_random.Next(nonRadical.Length)]);
    }

    /// <summary>Random vector with |vᵀMv| > 10⁻⁶·‖M‖₂‖v‖² (falls back to the dominant eigenvector).</summary>
    private RealVector GetRandomNonNullVector()
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            var v = _random.GetMathNetRealVector(Dimensions);
            if (Math.Abs(v.DotProduct(ReferenceMetric * v)) > 1e-6 * MetricNorm * v.DotProduct(v))
                return v;
        }

        var dominant = 0;
        for (var i = 1; i < Dimensions; i++)
            if (Math.Abs(TestSpace.Eigenvalues[i]) > Math.Abs(TestSpace.Eigenvalues[dominant])) dominant = i;

        return TestSpace.EigenVector(dominant);
    }

    /// <summary>‖H(n)‖₂ for H = I − 2·n·(M_ref n)ᵀ/(nᵀM_ref n).</summary>
    private double ReflectionNorm(RealVector n)
    {
        var mn = ReferenceMetric * n;
        var h = DenseMatrix.CreateIdentity(Dimensions) - (2.0 / n.DotProduct(mn)) * n.OuterProduct(mn);
        return h.L2Norm();
    }

    /// <summary>Π‖Hᵢ‖₂ (without the scaling factor).</summary>
    private double IsometryChainNorm(SylvesterSimilitude sim)
    {
        var chain = 1.0;
        for (var i = 0; i < sim.Count; i++)
            chain *= ReflectionNorm(sim.GetReflectionVector(i));
        return chain;
    }

    /// <summary>|s|·Π‖Hᵢ‖₂, floored away from zero.</summary>
    private double ReflectionChainNorm(SylvesterSimilitude sim)
        => Math.Max(Math.Abs(sim.ScalingFactor) * IsometryChainNorm(sim), double.Epsilon);

    /// <summary>s·H(n₀)·H(n₁)⋯ computed with the reference metric (independent of the versor kernel).</summary>
    private RealMatrix ReferenceSimilarityMatrix(SylvesterSimilitude sim)
    {
        RealMatrix result = DenseMatrix.CreateIdentity(Dimensions);
        for (var i = 0; i < sim.Count; i++)
        {
            var n = sim.GetReflectionVector(i);
            var mn = ReferenceMetric * n;
            result *= DenseMatrix.CreateIdentity(Dimensions) - (2.0 / n.DotProduct(mn)) * n.OuterProduct(mn);
        }
        return sim.ScalingFactor * result;
    }

    /// <summary>exp(A) by scaling and squaring a Taylor series (‖A·2⁻ˢ‖₁ ≤ ½).</summary>
    private static RealMatrix ReferenceExp(RealMatrix a)
    {
        var n = a.RowCount;
        var norm = a.L1Norm();

        var squarings = norm > 0.5 ? (int)Math.Ceiling(Math.Log2(norm / 0.5)) : 0;
        var scaled = a / Math.Pow(2.0, squarings);

        RealMatrix result = DenseMatrix.CreateIdentity(n);
        RealMatrix term = DenseMatrix.CreateIdentity(n);

        for (var k = 1; k <= 40; k++)
        {
            term = term * scaled / k;
            result += term;

            if (term.FrobeniusNorm() <= 1e-18 * result.FrobeniusNorm())
                break;
        }

        for (var i = 0; i < squarings; i++)
            result *= result;

        return result;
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
            if (sim.ToList().Count != count) err += 1.0;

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
    // 6–7. MapColumnVectors / matrix consistency
    // ---------------------------------------------------------------------


    /// <summary>
    /// The same normals mapped to the base space (T·nᵢ) define a canonical similitude S_b with S = T⁻¹·S_b·T.
    /// Relative to χ(S)·κ(T)².
    /// </summary>
    public void RunBaseSpaceConsistencyBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var conditioning = Math.Max(1.0, TestSpace.BaseMapConditionSquared);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var sim = RandomSimilitude();
                var S = sim.GetSimilarityMatrix();

                var baseNormals = Space.MapColumnVectorsToBaseSpace(sim.GetReflectionVectorsMatrix());
                var baseSim = Space.BaseMetricSpace.Similitude(baseNormals, sim.ScalingFactor);
                var fromBase = Space.MapOperatorFromBaseSpace(baseSim.GetSimilarityMatrix());

                stats.Add((S - fromBase).FrobeniusNorm() / (ReflectionChainNorm(sim) * Math.Sqrt(Dimensions) * conditioning));
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("Base-Space Consistency (S = T⁻¹·S_b·T)", stats);
    }


    // ---------------------------------------------------------------------
    // 8–9. MapSubspace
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
    // 22–24. Operators, tolerances, reflection hyperplanes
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
            var err = c1.Count != c2.Count ? 1.0 : 0.0;
            err += Math.Abs(c1.ScalingFactor - c2.ScalingFactor);
            err += (c1.GetSimilarityMatrix() - c2.GetSimilarityMatrix()).FrobeniusNorm();

            var div = a / b;
            var expected = a * b.GetInverse();
            err += (div.GetSimilarityMatrix() - expected.GetSimilarityMatrix()).FrobeniusNorm();
            stats.Add(err);
        }

        PrintResults("Operators * and / vs methods", stats);
    }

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
