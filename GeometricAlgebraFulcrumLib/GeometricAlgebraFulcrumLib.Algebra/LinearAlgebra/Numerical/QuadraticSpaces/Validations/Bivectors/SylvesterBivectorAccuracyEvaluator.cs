using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Bivectors;

using RealMatrix = MathNet.Numerics.LinearAlgebra.Matrix<double>;

// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator

/// <summary>
/// Empirical accuracy evaluator for <c>SylvesterBivector</c> over the catalogue in
/// <see cref="SylvesterAccuracyTestSpaces"/>. Reference formulas use the intended metric M (dense in general), not
/// a diagonal η. Bivectors that are exponentiated have coefficients scaled by 1/‖M‖₂, so their generator L = C·M has
/// the same size in every space (a fixed coefficient matrix in a metric of norm 1e2 has a generator of norm 1e2).
/// </summary>
public class SylvesterBivectorAccuracyEvaluator(
    SylvesterTestSpace testSpace,
    int trials = 1000,
    int seed = 42)
{
    public static void RunFullBenchmarks(int trials = 1000, int seed = 42, int minDimensions = 2, int maxDimensions = 10)
    {
        foreach (var testSpace in SylvesterAccuracyTestSpaces.GetSpaces(minDimensions, maxDimensions, seed))
            new SylvesterBivectorAccuracyEvaluator(testSpace, trials, seed).RunFullBenchmark();
    }

    public static void RunFullBenchmarks(int[] dimensionsList, int trials = 1000, int seed = 42)
    {
        foreach (var n in dimensionsList)
            foreach (var testSpace in SylvesterAccuracyTestSpaces.GetSpaces(n, seed))
                new SylvesterBivectorAccuracyEvaluator(testSpace, trials, seed).RunFullBenchmark();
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

    private QuadraticBivectorAccuracyEvaluator<SylvesterQuadraticSpace, SylvesterSubspace, SylvesterBivector, SylvesterSimilitude> Suite
        => field ??= new QuadraticBivectorAccuracyEvaluator<SylvesterQuadraticSpace, SylvesterSubspace, SylvesterBivector, SylvesterSimilitude>(Space, Reference, _random, Trials, PrintResults);


    public void RunFullBenchmark()
    {
        Console.WriteLine($"--- Accuracy Benchmark: SylvesterBivector [{SpaceName}] (dim={Dimensions}, signature=({TestSpace.PositiveCount},{TestSpace.NegativeCount},{TestSpace.NullCount})) over {Trials} trials ---");

        // Checks kept from the original evaluator
        RunGeneratorConversionsBenchmark();
        RunBaseSpaceConsistencyBenchmark();
        RunTriangleInequalityBenchmark();
        RunProjectVectorSimpleBladeBenchmark();

        // Reference-based geometric / algebraic / numerical checks (shared)
        Suite.RunAll();
    }


    // --- 3. Generator / coefficient conversions ---
    /// <summary>
    /// L = C·M_ref (relative), BivectorCoefficientsFromIsometryGeneratorMatrix(L) = C (relative), L is metric-skew
    /// (IsMetricSkewSymmetric and ‖ML + LᵀM‖ ≈ 0), and Get2FormMatrix = M·C·M (relative).
    /// </summary>
    public void RunGeneratorConversionsBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var biv = Space.RandomBivector(_random);
            var C = biv.CoefficientsMatrix;
            var cNorm = Coefficients(biv);

            var expectedL = C * ReferenceMetric;
            var L = biv.GetIsometryGeneratorMatrix();

            var err = (L - expectedL).FrobeniusNorm() / (cNorm * MetricNorm);
            err += (Space.BivectorIsometryGeneratorFromCoefficientsMatrix(C) - expectedL).FrobeniusNorm() / (cNorm * MetricNorm);

            if (!Space.IsDegenerate)
                err += (Space.BivectorCoefficientsFromIsometryGeneratorMatrix(L) - C).FrobeniusNorm() / cNorm / Math.Max(1.0, TestSpace.MetricConditionNumber);

            var ml = ReferenceMetric * L;
            err += (ml + ml.Transpose()).FrobeniusNorm() / (cNorm * MetricNorm * MetricNorm);
            err += Space.IsMetricSkewSymmetric(L) ? 0.0 : 1.0;

            var expectedOmega = ReferenceMetric * C * ReferenceMetric;
            err += (biv.Get2FormMatrix() - expectedOmega).FrobeniusNorm() / (cNorm * MetricNorm * MetricNorm);

            stats.Add(err);
        }

        PrintResults("Generator ↔ Coefficients (L = CM, inverse map, metric-skew, 2-form MCM)", stats);
    }


    // --- 6. Base-space consistency ---
    /// <summary>
    /// The bivector maps to the canonical base space by C_b = T·C·Tᵀ. Norms agree, ⟨B, B⟩ = ⟨B_b, B_b⟩_η, and the
    /// exponential agrees, exp(L) = T⁻¹·exp(L_b)·T (non-degenerate metrics, normalized generator). Relative, scaled
    /// by κ(T)².
    /// </summary>
    public void RunBaseSpaceConsistencyBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var conditioning = Math.Max(1.0, TestSpace.BaseMapConditionSquared);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var biv = ScaledRandomBivector(0.1);
                var baseBivector = Space.BaseMetricSpace.BivectorFromCoefficientsMatrix(Space.MapBivectorToBaseSpace(biv.CoefficientsMatrix));

                var normScale = Math.Pow(Coefficients(biv) * MetricNorm, 2);
                var err = Math.Abs(biv.NormSquared() - baseBivector.NormSquared()) / (normScale * conditioning);

                if (Space.IsPseudoEuclidean)
                {
                    var R = biv.ExpAsMatrix();
                    var fromBase = Space.MapOperatorFromBaseSpace(baseBivector.ExpAsMatrix());
                    err += (R - fromBase).FrobeniusNorm() / (Math.Max(1.0, R.FrobeniusNorm()) * conditioning);
                }

                stats.Add(err);
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("Base-Space Consistency (norm and exponential through T)", stats);
    }


    // --- 20. Triangle inequality ---
    /// <summary>For a positive-definite metric the bivector inner product is positive definite, so MetricDistanceTo is a metric.</summary>
    public void RunTriangleInequalityBenchmark()
    {
        if (!Space.IsPositiveDefinite) return;
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var a = Space.RandomBivector(_random);
            var b = Space.RandomBivector(_random);
            var c = Space.RandomBivector(_random);

            var dab = a.MetricDistanceTo(b);
            var dbc = b.MetricDistanceTo(c);
            var dac = a.MetricDistanceTo(c);
            stats.Add(Math.Max(0.0, dac - dab - dbc) / Math.Max(dac, double.Epsilon));
        }

        PrintResults("Triangle Inequality (max(0, dAC - dAB - dBC), relative)", stats);
    }


    // --- 30. ProjectVector (simple blade) ---
    /// <summary>
    /// For a non-null simple blade u∧v the projection p of x lies in span{u, v} and x − p is M-orthogonal to u and v.
    /// Blades with |det G| ≤ 10⁻³·‖u‖²‖v‖²‖M‖² are skipped (the projector is ill-conditioned there for any method).
    /// Error = ‖(I − P_span)p‖/‖x‖ + (|⟨x − p, u⟩| + |⟨x − p, v⟩|)/(‖M‖·‖x‖·max(‖u‖,‖v‖))
    /// </summary>
    public void RunProjectVectorSimpleBladeBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var tested = 0;

        for (var trial = 0; trial < Trials; trial++)
        {
            var u = _random.GetMathNetRealVector(Dimensions);
            var v = _random.GetMathNetRealVector(Dimensions);
            var x = _random.GetMathNetRealVector(Dimensions);

            var g11 = u.DotProduct(ReferenceMetric * u);
            var g12 = u.DotProduct(ReferenceMetric * v);
            var g22 = v.DotProduct(ReferenceMetric * v);
            if (Math.Abs(g11 * g22 - g12 * g12) <= 1e-3 * u.DotProduct(u) * v.DotProduct(v) * MetricNorm * MetricNorm)
                continue;

            tested++;
            try
            {
                var blade = Space.BivectorFromOuterProduct(u, v);
                var p = blade.ProjectVector(x);

                var span = DenseMatrix.OfColumnVectors(u, v);
                var spanProjector = span * span.PseudoInverse();
                var err = (p - spanProjector * p).L2Norm() / x.L2Norm();

                var rejection = ReferenceMetric * (x - p);
                var scale = MetricNorm * x.L2Norm() * Math.Max(u.L2Norm(), v.L2Norm());
                err += (Math.Abs(rejection.DotProduct(u)) + Math.Abs(rejection.DotProduct(v))) / scale;

                stats.Add(err);
            }
            catch { stats.Add(10.0); }
        }

        if (tested > 0)
            PrintResults("ProjectVector on a simple blade (in span + M-orthogonal rejection)", stats);
    }


    // ---------------------------------------------------------------------
    // Shared helpers
    // ---------------------------------------------------------------------

    /// <summary>Random bivector with coefficients scaled by scale/‖M‖₂, so its generator C·M has norm ~scale.</summary>
    private SylvesterBivector ScaledRandomBivector(double scale)
        => Space.RandomBivector(_random) * (scale / MetricNorm);

    /// <summary>‖C‖_F, floored away from zero.</summary>
    private static double Coefficients(SylvesterBivector bivector)
        => Math.Max(bivector.CoefficientsMatrix.FrobeniusNorm(), double.Epsilon);

    /// <summary>‖RᵀM_refR − M_ref‖_F / (‖M‖₂·max(1, ‖R‖_F²)).</summary>
    private double IsometryError(RealMatrix r)
    {
        var normSq = Math.Pow(r.FrobeniusNorm(), 2);
        return (r.TransposeThisAndMultiply(ReferenceMetric) * r - ReferenceMetric).FrobeniusNorm() / (MetricNorm * Math.Max(1.0, normSq));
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
