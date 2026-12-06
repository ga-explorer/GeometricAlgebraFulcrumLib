using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;
using MathNet.Numerics.LinearAlgebra.Double;
using Checks = GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Spaces.QuadraticSpaceAccuracyChecks;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Bivectors;

/// <summary>
/// Empirical accuracy evaluator for <see cref="EuclideanQuadraticBivector"/> (and its base bivector
/// operations) exposed via a <see cref="EuclideanQuadraticSpace"/>. Each check is run over a number
/// of randomized trials and reported as a distribution of numerical error, mirroring the style of
/// <c>EuclideanSpaceAccuracyEvaluator</c>.
/// </summary>
public class EuclideanBivectorAccuracyEvaluator(int dimensions, int trials = 1000, int seed = 42)
{
    public static void RunFullBenchmarks(int[] dimensionsList, int trials = 1000, int seed = 42)
    {
        foreach (var n in dimensionsList)
            new EuclideanBivectorAccuracyEvaluator(n, trials, seed).RunFullBenchmark();
    }

    public static void RunFullBenchmarks(int trials = 1000, int seed = 42, int minDimensions = 2, int maxDimensions = 13)
    {
        var dimensionsList =
            Enumerable.Range(minDimensions, maxDimensions - minDimensions + 1).ToArray();

        RunFullBenchmarks(dimensionsList, trials, seed);
    }


    private readonly Random _random
        = new(seed + dimensions);

    public EuclideanQuadraticSpace Space { get; }
        = EuclideanQuadraticSpace.Euclidean(dimensions);

    public int Dimensions { get; } = dimensions;

    public int Trials { get; } = trials;

    public double DisplayTolerance { get; set; } = 1e-7;

    /// <summary>Independent reference metric (not read back from the space under test).</summary>
    private ReferenceMetricContext Reference
        => field ??= ReferenceMetricContext.FromDiagonalSigns(Enumerable.Repeat(1.0, Dimensions).ToArray());

    private QuadraticBivectorAccuracyEvaluator<EuclideanQuadraticSpace, EuclideanSubspace, EuclideanBivector, EuclideanSimilitude> Suite
        => field ??= new QuadraticBivectorAccuracyEvaluator<EuclideanQuadraticSpace, EuclideanSubspace, EuclideanBivector, EuclideanSimilitude>(Space, Reference, _random, Trials, PrintResults);


    public void RunFullBenchmark()
    {
        Console.WriteLine($"--- Accuracy Benchmark: EuclideanQuadraticBivector (dim={Dimensions}) over {Trials} trials ---");

        // Checks kept from the original evaluator
        RunTriangleInequalityBenchmark();

        // Reference-based geometric / algebraic / numerical checks (shared)
        Suite.RunAll();

        // Representation-specific checks
        RunClosedFormExponentialBenchmark();
        RunSimpleBladeDeterministicAndPfaffianBenchmark();
    }


    // =================================================================================================
    //  EuclideanBivector-specific API (never exercised by the old evaluator)
    // =================================================================================================

    private static double GuardedError(Func<double> check)
    {
        try
        {
            var e = check();
            return double.IsFinite(e) ? e : 10.0;
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return 10.0;
        }
    }

    /// <summary>
    /// ApplyExponentialClosedForm(t, v) (Schur planes) against the reference exp(t·C)·v for ‖C‖ ∈ {0.3, 5},
    /// t ∈ {−2, 0.5, 1}: catches a wrong rotation sense in the Schur planes (u_i ← c·u_i + s·u_j) as well as a wrong
    /// angle. GetSchurReduction: ApplyInverseToVector(ApplyForwardToVector(v)) = v. Relative to ‖v‖.
    /// </summary>
    public void RunClosedFormExponentialBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var times = new[] { -2.0, 0.5, 1.0 };

        for (var trial = 0; trial < Trials; trial++)
        {
            var scale = trial % 2 == 0 ? 0.3 : 5.0;
            var biv = Space.BivectorFromCoefficientsMatrix(Checks.RandomSkew(_random, Dimensions, scale));
            var v = Checks.RandomVector(_random, Dimensions);

            stats.Add(GuardedError(() =>
            {
                var err = 0.0;
                foreach (var t in times)
                {
                    var expected = Checks.ReferenceExp(biv.CoefficientsMatrix * t) * v;
                    err += (biv.ApplyExponentialClosedForm(t, v) - expected).L2Norm() / v.L2Norm();
                }

                var schur = biv.GetSchurReduction();
                var roundTrip = schur.ApplyInverseToVector(schur.ApplyForwardToVector(v.ToArray()));
                err += (DenseVector.OfArray(roundTrip.ToArray()) - v).L2Norm() / v.L2Norm();
                return err;
            }));
        }

        PrintResults("ApplyExponentialClosedForm vs reference exp(tC)·v; Schur forward/inverse round trip", stats);
    }

    /// <summary>
    /// IsSimpleBladeDeterministic: true for u∧v and for a rotated single plane, false for two orthogonal planes with
    /// weight ratio 1 and 1e-3 (n ≥ 4). The `new` Pfaffian() of EuclideanBivector must agree bit for bit with the base
    /// QuadraticSpaceBivectorBase.Pfaffian() (both are reachable, depending on the static type of the reference).
    /// Error = wrong decisions + differing Pfaffians.
    /// </summary>
    public void RunSimpleBladeDeterministicAndPfaffianBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            stats.Add(GuardedError(() =>
            {
                var u = Checks.RandomVector(_random, Dimensions);
                var w = Checks.RandomVector(_random, Dimensions);
                var err = Space.BivectorFromOuterProduct(u, w).IsSimpleBladeDeterministic() ? 0.0 : 1.0;

                if (Dimensions >= 4)
                {
                    var q = Checks.RandomOrthonormalColumns(_random, Dimensions, 4);
                    foreach (var ratio in new[] { 1.0, 1e-3 })
                    {
                        var c = q.Column(0).OuterProduct(q.Column(1)) - q.Column(1).OuterProduct(q.Column(0))
                                + (q.Column(2).OuterProduct(q.Column(3)) - q.Column(3).OuterProduct(q.Column(2))) * ratio;
                        err += Space.BivectorFromCoefficientsMatrix(c).IsSimpleBladeDeterministic() ? 1.0 : 0.0;
                    }
                }

                var random = Space.BivectorFromCoefficientsMatrix(Checks.RandomSkew(_random, Dimensions, 1.0));
                var derived = random.Pfaffian();
                var baseValue = ((QuadraticBivectorBase)random).Pfaffian();
                err += derived.Value == baseValue.Value && derived.Sign.IsZero == baseValue.Sign.IsZero ? 0.0 : 1.0;
                return err;
            }));
        }

        PrintResults("IsSimpleBladeDeterministic decisions and new Pfaffian() = base Pfaffian()", stats);
    }
    
    // ---------------------------------------------------------------------
    // 8. Distance metrics
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the metric distance triangle inequality (valid in the Euclidean case):
    /// Error = max(0, d(A,C) - d(A,B) - d(B,C))
    /// </summary>
    public void RunTriangleInequalityBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var bivA = Space.RandomBivector(_random);
            var bivB = Space.RandomBivector(_random);
            var bivC = Space.RandomBivector(_random);

            var dAB = bivA.MetricDistanceTo(bivB);
            var dBC = bivB.MetricDistanceTo(bivC);
            var dAC = bivA.MetricDistanceTo(bivC);

            stats.Add(Math.Max(0.0, dAC - dAB - dBC));
        }

        PrintResults("Triangle Inequality (max(0, dAC - dAB - dBC))", stats);
    }


    // ---------------------------------------------------------------------
    // Reporting
    // ---------------------------------------------------------------------

    private void PrintResults(string testName, DataStatistics stats)
    {
        if (stats.GetMax().IsNearZero(DisplayTolerance)) return;

        Console.WriteLine($"\nDimension: {Dimensions}, [{testName}]");
        Console.WriteLine($"{"Minimum Error",-15}: {stats.GetMin(),12:E5}");
        Console.WriteLine($"{" Median Error",-15}: {stats.GetMedian(),12:E5}");
        Console.WriteLine($"{"Maximum Error",-15}: {stats.GetMax(),12:E5}");
        Console.WriteLine($"{"Modified Z-Score Outlier Ratio",-15}: {stats.GetModifiedZScoreOutlierRatio(),12:E5}");
        Console.WriteLine();
    }
}