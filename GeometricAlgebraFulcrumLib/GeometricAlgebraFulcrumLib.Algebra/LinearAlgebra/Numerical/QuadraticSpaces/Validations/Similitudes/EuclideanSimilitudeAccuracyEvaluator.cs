using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Similitudes;

using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator
public class EuclideanSimilitudeAccuracyEvaluator(int dimensions, int trials = 1000, int seed = 42)
{
    /// <summary>Independent reference metric (not read back from the space under test).</summary>
    private ReferenceMetricContext Reference
        => field ??= ReferenceMetricContext.FromDiagonalSigns(Enumerable.Repeat(1.0, Dimensions).ToArray());

    private QuadraticSimilitudeAccuracyEvaluator<EuclideanQuadraticSpace, EuclideanSubspace, EuclideanBivector, EuclideanSimilitude> Suite
        => field ??= new QuadraticSimilitudeAccuracyEvaluator<EuclideanQuadraticSpace, EuclideanSubspace, EuclideanBivector, EuclideanSimilitude>(Space, Reference, _random, Trials, PrintResults);


    public void RunFullBenchmark()
    {
        Console.WriteLine($"--- Accuracy Benchmark: EuclideanQuadraticSimilitude (dim={Dimensions}) over {Trials} trials ---");

        // Checks kept from the original evaluator
        RunBasicPropertiesBenchmark();
        RunOperatorsComposeBenchmark();
        RunTolerancesValidBenchmark();

        // Reference-based geometric / algebraic / numerical checks (shared)
        Suite.RunAll();

        // Representation-specific checks
        RunPrimaryRotationAngleBenchmark();
    }


    // =================================================================================================
    //  EuclideanSimilitude-specific API (never exercised by the old evaluator)
    // =================================================================================================

    /// <summary>
    /// GetPrimaryRotationAngle on constructed rotors: two reflections in unit normals u and cos φ·u + sin φ·w rotate by
    /// θ = 2φ in span(u, w); for n ≥ 4 a second plane rotated by θ/3 is added (the primary angle is the largest).
    /// θ ∈ {1e-12, 1e-8, 1e-4, 0.5, 2, 3} and π − 1e-6 for n ≤ 3 (the documented atan2 path; the old acos-of-trace
    /// formula lost every angle below ≈ 1e-8). Error = |θ̂ − θ|/max(θ, 1e-8), +1 if an odd count does not give NaN.
    /// </summary>
    public void RunPrimaryRotationAngleBenchmark()
    {
        var angles = Dimensions <= 3
            ? new[] { 1e-12, 1e-8, 1e-4, 0.5, 2.0, 3.0, Math.PI - 1e-6 }
            : new[] { 1e-12, 1e-8, 1e-4, 0.5, 2.0, 3.0 };

        var trials = Math.Max(1, Math.Min(Trials, 200));
        var stats = new DataStatistics(trials * angles.Length);

        for (var trial = 0; trial < trials; trial++)
        {
            var frame = QuadraticSpaceAccuracyChecks.RandomOrthonormalColumns(_random, Dimensions, Math.Min(Dimensions, 4));

            foreach (var theta in angles)
            {
                try
                {
                    var normals = new List<RealVector>();
                    void AddRotation(RealVector u, RealVector w, double angle)
                    {
                        normals.Add(u);
                        normals.Add(Math.Cos(0.5 * angle) * u + Math.Sin(0.5 * angle) * w);
                    }

                    AddRotation(frame.Column(0), frame.Column(1), theta);
                    if (Dimensions >= 4)
                        AddRotation(frame.Column(2), frame.Column(3), theta / 3.0);

                    var rotor = Space.Similitude(DenseMatrix.OfColumnVectors(normals.ToArray()));
                    var err = Math.Abs(rotor.GetPrimaryRotationAngle() - theta) / Math.Max(theta, 1e-8);

                    var odd = Space.Similitude(frame.Column(0).ToColumnMatrix());
                    err += double.IsNaN(odd.GetPrimaryRotationAngle()) ? 0.0 : 1.0;

                    stats.Add(double.IsFinite(err) ? err : 10.0);
                }
                catch (Exception e) when (e is not OutOfMemoryException)
                {
                    stats.Add(10.0);
                }
            }
        }

        PrintResults("GetPrimaryRotationAngle on constructed rotors, θ ∈ [1e-12, π) (relative, floor 1e-8)", stats);
    }

    public static void RunFullBenchmarks(int[] dimensionsList, int trials = 1000, int seed = 42)
    {
        foreach (var n in dimensionsList)
            new EuclideanSimilitudeAccuracyEvaluator(n, trials, seed).RunFullBenchmark();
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


    // ---------------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------------

    private RealVector GetRandomNonNullVector()
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            var v = MathNetNumericsRandomMatrixUtils.GetMathNetRealVector(_random, Dimensions);
            if (Math.Abs((double)Space.NormSquared(v)) > Space.Tolerances.Zero)
                return v;
        }

        for (var i = 0; i < Dimensions; i++)
        {
            if (Math.Abs((double)Space.MetricMatrixDiagonalItem(i)) > Space.Tolerances.Zero)
            {
                var e = DenseVector.Build.Dense((int)Dimensions);
                e[i] = 1.0;
                return e;
            }
        }

        throw new InvalidOperationException("Cannot generate a non-null vector in this space.");
    }

    private EuclideanSimilitude RandomSimilitude()
    {
        var r = Math.Min((int)Dimensions, 2 + 2 * _random.Next(0, Math.Max(1, (Dimensions - 2) / 2)));
        var scale = 1.0 + 0.5 * _random.NextDouble();
        return Space.RandomSimilitudeWithLog(_random, r, scale);
    }

    /// <summary>
    /// Verifies basic structural invariants (dimensions, count, ToList, indexing):
    /// Error = number of structural mismatches.
    /// </summary>
    public void RunBasicPropertiesBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sim = RandomSimilitude();
            var count = sim.Count;
            var err = 0.0;

            if (sim.SpaceDimensions != Dimensions) err += 1.0;
            if (sim.Count != count) err += 1.0;
            if (sim.IsProperRotation != (count % 2 == 0)) err += 1.0;

            var vectors = sim.ToList();
            if (vectors.Count != count) err += 1.0;

            for (var i = 0; i < count; i++)
            {
                var v = sim[i];
                if (v.Count != Dimensions) err += 1.0;

                var col = sim.GetReflectionVector(i);
                err += (v - col).L2Norm();
            }

            var matrix = sim.GetReflectionVectorsMatrix();
            if (matrix.RowCount != Dimensions) err += 1.0;
            if (matrix.ColumnCount != count) err += 1.0;

            stats.Add(err);
        }

        PrintResults("Basic Structural Properties", stats);
    }

    /// <summary>
    /// Verifies operators <c>*</c> and <c>/</c> match their method counterparts:
    /// Error = |Count mismatch| + |Scale mismatch| + ‖matrix diff‖_F
    /// </summary>
    public void RunOperatorsComposeBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var simA = RandomSimilitude();
            var simB = RandomSimilitude();

            var comp1 = simA * simB;
            var comp2 = simA.Compose(simB);

            var err = 0.0;
            if (comp1.Count != comp2.Count) err += 1.0;
            err += Math.Abs(comp1.ScalingFactor - comp2.ScalingFactor);
            err += (comp1.GetSimilarityMatrix() - comp2.GetSimilarityMatrix()).FrobeniusNorm();

            var div = simA / simB;
            var expected = simA * simB.GetInverse();
            err += (div.GetSimilarityMatrix() - expected.GetSimilarityMatrix()).FrobeniusNorm();

            stats.Add(err);
        }

        PrintResults("Compose/Divide Operators vs Methods", stats);
    }


    // ---------------------------------------------------------------------
    // 8. Tolerances
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the similitude's tolerances are present and valid:
    /// Error = 1 if null or invalid.
    /// </summary>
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

        PrintResults("Tolerances Validity (mismatch rate)", stats);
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