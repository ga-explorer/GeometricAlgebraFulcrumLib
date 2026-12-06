using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Subspaces;

// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator
public class EuclideanSubspaceAccuracyEvaluator(int dimensions, int trials = 1000, int seed = 42)
{
    /// <summary>Independent reference metric (not read back from the space under test).</summary>
    private ReferenceMetricContext Reference
        => field ??= ReferenceMetricContext.FromDiagonalSigns(Enumerable.Repeat(1.0, Dimensions).ToArray());

    private QuadraticSubspaceAccuracyEvaluator<EuclideanQuadraticSpace, EuclideanSubspace, EuclideanBivector, EuclideanSimilitude> Suite
        => field ??= new QuadraticSubspaceAccuracyEvaluator<EuclideanQuadraticSpace, EuclideanSubspace, EuclideanBivector, EuclideanSimilitude>(Space, Reference, _random, Trials, PrintResults);


    public void RunFullBenchmark()
    {
        Console.WriteLine($"--- Accuracy Benchmark: EuclideanQuadraticSubspace (dim={Dimensions}) over {Trials} trials ---");

        // Structural and API checks kept from the original evaluator
        RunConstructorBenchmark();
        RunConstructorAssumeOrthonormalBenchmark();
        RunScalarSubspaceBenchmark();
        RunVectorSubspaceBenchmark();
        RunZeroVectorBenchmark();
        RunGradeQueriesBenchmark();
        RunDualSubspaceDimensionsBenchmark();
        RunSetWeightBenchmark();
        RunNegativeBenchmark();
        RunTimesAndDivideBenchmark();
        RunLocalWorldCoordinateRoundtripBenchmark();
        RunOperatorsMatchMethodsBenchmark();
        RunMapUsingIsometryPreservesWeightBenchmark();
        RunGetBivectorMatrixSkewBenchmark();
        RunToGaTextBenchmark();
        RunPseudoscalarBenchmark();
        RunToVectorBenchmark();
        RunSpanningVectorsBenchmark();
        RunEnumerationBenchmark();
        RunEuclideanHyperplaneNormalBenchmark();
        RunSetSpaceBenchmark();

        // Reference-based geometric / algebraic / numerical checks (shared)
        Suite.RunAll();

        // Representation-specific checks
        RunFromPointsBenchmark();
        RunMinMaxPrincipalAngleBenchmark();
        RunOptimalRotationMatricesBenchmark();
        RunAlignToBenchmark();
        RunInvariantEigenspacesBenchmark();
        RunCrossRepresentationDeterminismBenchmark();
    }


    // =================================================================================================
    //  EuclideanSubspace-specific API (never exercised by the old evaluator)
    // =================================================================================================

    private static readonly double[] ConstructedAngles = [1e-12, 1e-9, 1e-6, 1e-3, 0.1, 0.7, 1.3];

    private int HeavyTrials => Math.Max(1, Math.Min(Trials, 200));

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

    private static double AngleError(double actual, double expected)
        => Math.Abs(actual - expected) / Math.Max(Math.Abs(expected), 1e-8);

    private DenseMatrix RandomRotationMatrix(int k)
    {
        var q = DenseMatrix.OfMatrix(QuadraticSpaceAccuracyChecks.RandomDense(_random, k, k).QR().Q);
        if (q.Determinant() < 0.0)
            for (var i = 0; i < k; i++) q[i, 0] = -q[i, 0];

        return q;
    }

    private double RandomWeight()
        => (_random.Next(2) == 0 ? -1.0 : 1.0) * (0.5 + 1.5 * _random.NextDouble());

    private static double SpanDistance(Matrix<double> q1, Matrix<double> q2)
        => (q1 * q1.Transpose() - q2 * q2.Transpose()).FrobeniusNorm();


    /// <summary>
    /// FromPoints(points, d, w) on r + 5 points spanning a known r-dimensional subspace span(W), at overall scales
    /// 10^s, s ∈ [−14, 6] (the source documents a rank threshold relative to σ₁). Expected: dimension min(r, d),
    /// span ⊆ span(W) (= span(W) for d ≥ r) and weight w. Error = |dim − expected| + ‖(I − WWᵀ)Q‖_F
    /// (+ ‖QQᵀ − WWᵀ‖_F for d ≥ r) + |weight − w|. The implementation still uses max(σ₁·Rank, Rank), whose absolute
    /// floor makes the rank of a small-scale point cloud (σ₁ &lt; 1) collapse; this line exposes it.
    /// </summary>
    public void RunFromPointsBenchmark()
    {
        var stats = new DataStatistics(HeavyTrials);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var r = _random.Next(0, Dimensions + 1);
            var d = _random.Next(0, Dimensions + 1);
            var w = QuadraticSpaceAccuracyChecks.RandomOrthonormalColumns(_random, Dimensions, r);
            var scale = Math.Pow(10.0, 20.0 * _random.NextDouble() - 14.0);
            var weight = RandomWeight();

            var points = new List<Vector<double>>(r + 5);
            for (var c = 0; c < r + 5; c++)
                points.Add(r == 0
                    ? new DenseVector(Dimensions)
                    : w * QuadraticSpaceAccuracyChecks.RandomVector(_random, r) * scale);

            stats.Add(GuardedError(() =>
            {
                var sub = EuclideanSubspace.FromPoints(Space, points, d, weight);
                var expectedDimensions = Math.Min(r, d);

                var err = (double)Math.Abs(sub.SubspaceDimensions - expectedDimensions);
                err += Math.Abs(sub.Weight - weight);

                if (sub.SubspaceDimensions > 0 && r > 0)
                {
                    var q = sub.BasisMatrix;
                    err += (q - w * w.TransposeThisAndMultiply(q)).FrobeniusNorm();
                    if (d >= r && sub.SubspaceDimensions == r)
                        err += SpanDistance(q, w);
                }

                return err;
            }));
        }

        PrintResults("EuclideanSubspace.FromPoints (dimension, span, weight; point scales 1e-14 … 1e6)", stats);
    }

    /// <summary>
    /// GetMinPrincipalAngle / GetMaxPrincipalAngle on pairs with two rotated columns (angles θ₁, θ₂ from
    /// {1e-12, …, 1.3}, bases scrambled): min = 0 for k &gt; 2 (min(θ₁, θ₂) for k = 2), max = max(θ₁, θ₂).
    /// Error relative with floor 1e-8 (the old acos(σ) version lost every angle below ≈ 1e-8).
    /// </summary>
    public void RunMinMaxPrincipalAngleBenchmark()
    {
        if (Dimensions < 4) return;

        var stats = new DataStatistics(HeavyTrials);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var k = _random.Next(2, Dimensions - 1);
            var frame = QuadraticSpaceAccuracyChecks.RandomOrthonormalColumns(_random, Dimensions, k + 2);
            var q = DenseMatrix.OfMatrix(frame.SubMatrix(0, Dimensions, 0, k));
            var theta1 = ConstructedAngles[_random.Next(ConstructedAngles.Length)];
            var theta2 = ConstructedAngles[_random.Next(ConstructedAngles.Length)];

            var rotated = DenseMatrix.OfMatrix(q);
            rotated.SetColumn(0, Math.Cos(theta1) * q.Column(0) + Math.Sin(theta1) * frame.Column(k));
            rotated.SetColumn(1, Math.Cos(theta2) * q.Column(1) + Math.Sin(theta2) * frame.Column(k + 1));

            var expectedMin = k > 2 ? 0.0 : Math.Min((double)theta1, theta2);
            var expectedMax = Math.Max((double)theta1, theta2);

            stats.Add(GuardedError(() =>
            {
                var a = Space.Subspace(q * RandomRotationMatrix(k), 1.0, true);
                var b = Space.Subspace(rotated * RandomRotationMatrix(k), 1.0, true);
                return AngleError(a.GetMinPrincipalAngle(b), expectedMin) + AngleError(a.GetMaxPrincipalAngle(b), expectedMax);
            }));
        }

        PrintResults("GetMin/MaxPrincipalAngle on constructed angles 1e-12 … 1.3 (relative, floor 1e-8)", stats);
    }

    /// <summary>
    /// For B = R₀·A (R₀ a random rotation, the basis carried over): GetOptimalBasisRotationMatrix(B) = X with X·Q_A =
    /// Q_B, and GetOptimalSubspaceRotationMatrix(B) = Y with Y·span(A) = span(B); both orthogonal with det = +1
    /// (convention X·A = B of QuadraticSpace.GetOptimalFrameRotationMatrix).
    /// Error = ‖X·Q_A − Q_B‖_F + ‖XᵀX − I‖_F + [det X ≤ 0] + ‖(I − Q_BQ_Bᵀ)·Y·Q_A‖_F + ‖YᵀY − I‖_F + [det Y ≤ 0].
    /// </summary>
    public void RunOptimalRotationMatricesBenchmark()
    {
        var stats = new DataStatistics(HeavyTrials);
        var identity = DenseMatrix.CreateIdentity(Dimensions);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var k = _random.Next(1, Dimensions + 1);
            var weight = RandomWeight();
            var a = Space.Subspace(QuadraticSpaceAccuracyChecks.RandomOrthonormalColumns(_random, Dimensions, k), weight, true);
            var b = Space.Subspace(RandomRotationMatrix(Dimensions) * a.BasisMatrix, weight, true);

            stats.Add(GuardedError(() =>
            {
                var x = a.GetOptimalBasisRotationMatrix(b);
                var err = (x * a.BasisMatrix - b.BasisMatrix).FrobeniusNorm();
                err += (x.TransposeThisAndMultiply(x) - identity).FrobeniusNorm();
                err += x.Determinant() > 0.0 ? 0.0 : 1.0;

                var y = a.GetOptimalSubspaceRotationMatrix(b);
                var image = y * a.BasisMatrix;
                err += (image - b.BasisMatrix * b.BasisMatrix.TransposeThisAndMultiply(image)).FrobeniusNorm();
                err += (y.TransposeThisAndMultiply(y) - identity).FrobeniusNorm();
                err += y.Determinant() > 0.0 ? 0.0 : 1.0;
                return err;
            }));
        }

        PrintResults("GetOptimalBasisRotationMatrix / GetOptimalSubspaceRotationMatrix reconstruct B = R₀·A", stats);
    }

    /// <summary>
    /// AlignTo(reflected, target) rotates reflected onto span(target) keeping its weight:
    /// Error = |dim − k| + ‖Q Qᵀ − Q_T Q_Tᵀ‖_F + |w − w_reflected|. (AlignTo ignores the instance it is called on.)
    /// </summary>
    public void RunAlignToBenchmark()
    {
        var stats = new DataStatistics(HeavyTrials);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var k = _random.Next(1, Dimensions + 1);
            var reflected = Space.Subspace(QuadraticSpaceAccuracyChecks.RandomDense(_random, Dimensions, k), RandomWeight());
            var target = Space.Subspace(QuadraticSpaceAccuracyChecks.RandomDense(_random, Dimensions, k), RandomWeight());

            stats.Add(GuardedError(() =>
            {
                var aligned = reflected.AlignTo(reflected, target);
                if (aligned.SubspaceDimensions != k) return 1.0 + Math.Abs(aligned.SubspaceDimensions - k);

                return SpanDistance(aligned.BasisMatrix, target.BasisMatrix) + Math.Abs(aligned.Weight - reflected.Weight);
            }));
        }

        PrintResults("EuclideanSubspace.AlignTo (span of target, weight kept)", stats);
    }

    /// <summary>GetInvariantEigenspaces on a defective map (2×2 Jordan block + distinct eigenvalues): invariance and Σ dim = n.</summary>
    public void RunInvariantEigenspacesBenchmark()
    {
        var trials = Math.Max(1, Math.Min(Trials, 50));
        var stats = new DataStatistics(trials);

        for (var trial = 0; trial < trials; trial++)
        {
            var map = QuadraticSpaceAccuracyChecks.DefectiveMap(_random, Dimensions);
            stats.Add(GuardedError(() => QuadraticSpaceAccuracyChecks.GeneralizedEigenspaceError(map, EuclideanSubspace.GetInvariantEigenspaces(Space, map))));
        }

        PrintResults("EuclideanSubspace.GetInvariantEigenspaces (defective map)", stats);
    }

    /// <summary>
    /// The library documents bit-identical results for the Euclidean metric in every representation
    /// (EuclideanQuadraticSpace, Canonical.Euclidean, Witt(n, 0), Sylvester.Euclidean): same input basis and weight
    /// must give the same weight, basis, magnitudes, projector, inner product, distances, principal angles,
    /// complement, Hodge dual, undual, contraction, join and reciprocal in every bit.
    /// Error = number of differing values (over the three other representations).
    /// </summary>
    public void RunCrossRepresentationDeterminismBenchmark()
    {
        var canonical = CanonicalQuadraticSpace.Euclidean(Dimensions);
        var witt = WittQuadraticSpace.Euclidean(Dimensions);
        var sylvester = SylvesterQuadraticSpace.Euclidean(Dimensions);
        var stats = new DataStatistics(HeavyTrials);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var k = _random.Next(1, Dimensions + 1);
            var basis = QuadraticSpaceAccuracyChecks.RandomDense(_random, Dimensions, k);
            var basis2 = QuadraticSpaceAccuracyChecks.RandomDense(_random, Dimensions, k);
            var v = QuadraticSpaceAccuracyChecks.RandomVector(_random, Dimensions);
            var weight = RandomWeight();

            stats.Add(GuardedError(() =>
            {
                var reference = Fingerprint<EuclideanQuadraticSpace, EuclideanSubspace, EuclideanBivector, EuclideanSimilitude>(Space, basis, weight, basis2, v);

                return Mismatches(reference, Fingerprint<CanonicalQuadraticSpace, CanonicalSubspace, CanonicalBivector, CanonicalSimilitude>(canonical, basis, weight, basis2, v))
                       + Mismatches(reference, Fingerprint<WittQuadraticSpace, WittSubspace, WittBivector, WittSimilitude>(witt, basis, weight, basis2, v))
                       + Mismatches(reference, Fingerprint<SylvesterQuadraticSpace, SylvesterSubspace, SylvesterBivector, SylvesterSimilitude>(sylvester, basis, weight, basis2, v));
            }));
        }

        PrintResults("Euclidean metric: bit identity across Euclidean / Canonical / Witt / Sylvester representations", stats);
    }

    private static double Mismatches(IReadOnlyList<double> expected, IReadOnlyList<double> actual)
    {
        var count = (double)Math.Abs(expected.Count - actual.Count);
        var n = Math.Min(expected.Count, actual.Count);

        for (var i = 0; i < n; i++)
            if (expected[i] != actual[i] && !(double.IsNaN(expected[i]) && double.IsNaN(actual[i])))
                count++;

        return count;
    }

    private static List<double> Fingerprint<TSpace, TSubspace, TBivector, TSimilitude>(TSpace space, Matrix<double> basis, double weight, Matrix<double> basis2, Vector<double> v)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var values = new List<double>();

        void AddBlade(QuadraticSubspaceBase s)
        {
            values.Add(s.SubspaceDimensions);
            values.Add(s.Weight);
            values.AddRange(s.BasisMatrix.ToColumnMajorArray());
        }

        var a = space.Subspace(basis, weight);
        var b = space.Subspace(basis2, 1.0);

        AddBlade(a);
        values.Add(a.MagnitudeSquared());
        values.Add(a.Squared());
        values.Add(a.HermitianNormSquared());
        values.Add(a.MetricVolume());
        values.AddRange(a.ProjectVector(v).ToArray());
        values.AddRange(a.GetProjectionMatrix().ToColumnMajorArray());
        values.Add(a.InnerProduct(b));
        values.Add(a.GetGapDistance(b));
        values.Add(a.GetChordalDistance(b));
        values.Add(a.GetGeodesicDistance(b));
        values.AddRange(a.GetPrincipalAngles(b));
        AddBlade(a.Complement());
        AddBlade(a.HodgeDual());
        AddBlade(a.GaUndual());
        AddBlade(space.Vector(v).LeftContraction(a));
        AddBlade(a.Join(b));
        AddBlade(a.GetReciprocalSubspace());

        return values;
    }

    public static void RunFullBenchmarks(int[] dimensionsList, int trials = 1000, int seed = 42)
    {
        foreach (var n in dimensionsList)
            new EuclideanSubspaceAccuracyEvaluator(n, trials, seed).RunFullBenchmark();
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

    private EuclideanSubspace RandomSubspaceAtGrade(int k)
    {
        return Space.RandomSubspace(k, _random);
    }


    // ---------------------------------------------------------------------
    // 1. Construction
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies <c>Subspace(matrix, weight)</c> produces a Euclidean-orthonormal basis:
    /// Error = ‖QᵀQ - I‖_F + dimension mismatch flag + NaN/Inf in weight.
    /// </summary>
    public void RunConstructorBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 3);

        for (var trial = 0; trial < Trials; trial++)
        {
            var matrix = MathNetNumericsRandomMatrixUtils.GetMathNetRealDenseMatrix(_random, Dimensions, k);
            var sub = Space.Subspace(matrix, 2.0);

            var err = 0.0;
            if (sub.SubspaceDimensions != k) err += 1.0;
            if (sub.SpaceDimensions != Dimensions) err += 1.0;
            if (!sub.IsValid()) err += 1.0;
            if (double.IsNaN(sub.Weight) || double.IsInfinity(sub.Weight)) err += 1.0;

            var qtq = sub.BasisMatrix.TransposeThisAndMultiply(sub.BasisMatrix);
            err += (qtq - DenseMatrix.CreateIdentity(k)).FrobeniusNorm();

            stats.Add(err);
        }

        PrintResults("Constructor (QᵀQ = I + structural checks)", stats);
    }

    /// <summary>
    /// Verifies <c>Subspace(Q, weight, assumeOrthonormal:true)</c> preserves the supplied weight:
    /// Error = |Weight - weight|
    /// </summary>
    public void RunConstructorAssumeOrthonormalBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 2);

        for (var trial = 0; trial < Trials; trial++)
        {
            var randomMatrix = MathNetNumericsRandomMatrixUtils.GetMathNetRealDenseMatrix(_random, Dimensions, k);
            var qr = randomMatrix.QR();
            var q = qr.Q.SubMatrix(0, Dimensions, 0, k);

            var weight = 1.0 + 3.0 * _random.NextDouble();
            var sub = Space.Subspace(q, weight, true);

            stats.Add(Math.Abs(sub.Weight - weight));
        }

        PrintResults("Constructor With AssumeOrthonormal (|Δweight|)", stats);
    }

    /// <summary>
    /// Verifies <c>Scalar(weight)</c> has grade 0 and the requested weight:
    /// Error = (dim mismatch) + |weight - expected|
    /// </summary>
    public void RunScalarSubspaceBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var w = 1.0 + 5.0 * _random.NextDouble();
            var scalar = Space.Scalar(w);
            var err = 0.0;
            if (scalar.SubspaceDimensions != 0) err += 1.0;
            if (scalar.SpaceDimensions != Dimensions) err += 1.0;
            if (!scalar.IsScalar()) err += 1.0;
            err += Math.Abs(scalar.Weight - w);
            stats.Add(err);
        }

        PrintResults("Scalar Subspace (grade 0 + weight consistency)", stats);
    }

    /// <summary>
    /// Verifies <c>Vector(v, w)</c> normalizes the direction and scales weight by ‖v‖:
    /// Error = (dim mismatch) + |Weight - w·‖v‖| + |basis norm - 1|
    /// </summary>
    public void RunVectorSubspaceBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var v = MathNetNumericsRandomMatrixUtils.GetMathNetRealVector(_random, Dimensions);
            var w = 1.0 + 2.0 * _random.NextDouble();
            var sub = Space.Vector(v, w);

            var err = 0.0;
            if (sub.SubspaceDimensions != 1) err += 1.0;
            if (!sub.IsVector()) err += 1.0;
            err += Math.Abs(sub.Weight - w * v.L2Norm());
            err += Math.Abs(sub.BasisMatrix.Column(0).L2Norm() - 1.0);

            stats.Add(err);
        }

        PrintResults("Vector Subspace (|Δweight| + basis unit-norm)", stats);
    }

    /// <summary>
    /// Verifies <c>Vector(zero)</c> resolves to a zero-weight scalar:
    /// Error = |Weight| + dimension mismatch flag.
    /// </summary>
    public void RunZeroVectorBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var zeroVec = DenseVector.Build.Dense(Dimensions, 0.0);
            var sub = Space.Vector(zeroVec);
            var err = Math.Abs((double)sub.Weight);
            stats.Add(err);
        }

        PrintResults("Zero Vector Subspace (residual weight)", stats);
    }


    // ---------------------------------------------------------------------
    // 2. Grade and dimension queries
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies grade classification (<c>IsScalar</c>, <c>IsVector</c>, <c>IsBivector</c>, ...)
    /// matches the subspace grade:
    /// Error = number of misclassifications.
    /// </summary>
    public void RunGradeQueriesBenchmark()
    {
        var stats = new DataStatistics(1);
        var err = 0.0;

        var scalar = Space.Scalar();
        if (!scalar.IsScalar() || scalar.Grade != 0) err += 1.0;
        if (scalar.IsVector()) err += 1.0;

        if (Dimensions >= 1)
        {
            var vec = Space.BasisSubspace(0);
            if (!vec.IsVector() || vec.Grade != 1) err += 1.0;
            if (vec.IsScalar() || vec.IsBivector()) err += 1.0;
        }

        if (Dimensions >= 2)
        {
            var biv = Space.BasisSubspace(0, 1);
            if (!biv.IsBivector() || biv.Grade != 2) err += 1.0;
        }

        if (Dimensions >= 3)
        {
            var tri = Space.BasisSubspace(0, 1, 2);
            if (!tri.IsTrivector() || tri.Grade != 3) err += 1.0;
        }

        stats.Add(err);
        PrintResults("Grade Queries", stats);
    }

    /// <summary>
    /// Verifies <c>DualSubspaceDimensions == n - k</c>:
    /// Error = |dual dims - (n - k)|.
    /// </summary>
    public void RunDualSubspaceDimensionsBenchmark()
    {
        var stats = new DataStatistics(1);
        var k = Math.Min((int)Dimensions, 3);

        var sub = Space.BasisSubspace(Enumerable.Range(0, k).ToArray());
        stats.Add(Math.Abs(sub.DualSubspaceDimensions - (Dimensions - k)));

        PrintResults("Dual Subspace Dimensions (|n - k - dual|)", stats);
    }


    // ---------------------------------------------------------------------
    // 3. Weight and magnitude
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies <c>WithWeight</c> changes the weight while preserving the span:
    /// Error = |Weight - newWeight| + (same span ? 0 : 1)
    /// </summary>
    public void RunSetWeightBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 2);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = RandomSubspaceAtGrade(k);
            var w = 1.0 + 10.0 * _random.NextDouble();
            var modified = sub.WithWeight(w);

            var err = Math.Abs(modified.Weight - w);
            if (!modified.IsSameSpan(sub)) err += 1.0;

            stats.Add(err);
        }

        PrintResults("WithWeight (|Δweight| + same-span)", stats);
    }

    /// <summary>
    /// Verifies <c>Negative</c> flips the weight and reverses orientation:
    /// Error = |neg.Weight + sub.Weight| + (same negative span ? 0 : 1)
    /// </summary>
    public void RunNegativeBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 2);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = RandomSubspaceAtGrade(k);
            var neg = sub.Negative();

            var err = Math.Abs(neg.Weight + sub.Weight);
            if (!neg.IsSameSpan(sub)) err += 1.0;
            if (!neg.IsNegativeSubspace(sub)) err += 1.0;

            stats.Add(err);
        }

        PrintResults("Negative (weight sign + orientation flip)", stats);
    }

    /// <summary>
    /// Verifies <c>Times(s)</c> and <c>Divide(s)</c> scale the weight:
    /// Error = |Times.Weight - s·Weight| + |Divide.Weight - Weight/s|
    /// </summary>
    public void RunTimesAndDivideBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 2);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = RandomSubspaceAtGrade(k);
            var s = 0.5 + 3.0 * _random.NextDouble();

            var times = sub.Times(s);
            var divide = sub.Divide(s);

            var err = Math.Abs(times.Weight - sub.Weight * s);
            err += Math.Abs(divide.Weight - sub.Weight / s);

            stats.Add(err);
        }

        PrintResults("Times/Divide Weight Scaling", stats);
    }


    // ---------------------------------------------------------------------
    // 11. Coordinates
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies <c>ToWorld(ToLocal(v)) == v</c> for v in local coordinates:
    /// Error = ‖ToLocal(ToWorld(local)) - local‖₂.
    /// </summary>
    public void RunLocalWorldCoordinateRoundtripBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 3);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = RandomSubspaceAtGrade(k);
            var local = MathNetNumericsRandomMatrixUtils.GetMathNetRealVector(_random, k);

            var world = sub.ToWorldCoordinates(local);
            var recoveredLocal = sub.ToLocalCoordinates(world);

            stats.Add((recoveredLocal - local).L2Norm());
        }

        PrintResults("Local ↔ World Coordinates Roundtrip", stats);
    }

    /// <summary>
    /// Verifies operator-method equivalences (±, *, /, unary +, vector addition operators):
    /// Error = |Δweight| + (same subspace ? 0 : 1) summed.
    /// </summary>
    public void RunOperatorsMatchMethodsBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 2);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = RandomSubspaceAtGrade(k);
            var s = 0.5 + 3.0 * _random.NextDouble();

            var err = Math.Abs((-sub).Weight - sub.Negative().Weight);
            err += Math.Abs((sub * s).Weight - sub.Times(s).Weight);
            err += Math.Abs((sub / s).Weight - sub.Divide(s).Weight);
            err += Math.Abs((+sub).Weight - sub.Weight);

            stats.Add(err);
        }

        PrintResults("Operator vs Method Equivalence", stats);
    }

    /// <summary>
    /// Verifies <c>MapUsing(isometry)</c> preserves weight:
    /// Error = |mapped.AbsWeight - sub.AbsWeight|.
    /// </summary>
    public void RunMapUsingIsometryPreservesWeightBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 2);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = RandomSubspaceAtGrade(k);
            var biv = Space.RandomBivector(_random) * 0.1;
            var R = biv.ExpAsMatrix();

            var mapped = sub.MapUsing(R);
            stats.Add(Math.Abs(mapped.AbsWeight - sub.AbsWeight));
        }

        PrintResults("MapUsing Isometry (|Δweight|)", stats);
    }


    // ---------------------------------------------------------------------
    // 22. GetBivectorMatrix
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies <c>GetBivectorMatrix</c> is skew-symmetric for a bivector subspace:
    /// Error = ‖M + Mᵀ‖_F.
    /// </summary>
    public void RunGetBivectorMatrixSkewBenchmark()
    {
        if (Dimensions < 2) return;
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var biv = Space.RandomBivectorSubspace(_random);
            var matrix = biv.GetBivectorMatrix();
            stats.Add((matrix + matrix.Transpose()).FrobeniusNorm());
        }

        PrintResults("GetBivectorMatrix Skew-Symmetry", stats);
    }


    // ---------------------------------------------------------------------
    // 24. ToGaText / ToGaLaTeX
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies <c>ToGaText</c>/<c>ToGaLaTeX</c> produce non-empty output and zero scalar renders "0":
    /// Error = exception flags.
    /// </summary>
    public void RunToGaTextBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 2);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = RandomSubspaceAtGrade(k);
            var err = 0.0;

            try { if (string.IsNullOrEmpty(sub.ToGaText())) err += 1.0; }
            catch { err += 1.0; }

            try { if (string.IsNullOrEmpty(sub.ToGaLaTeX())) err += 1.0; }
            catch { err += 1.0; }

            try { if (Space.ScalarZero().ToGaText() != "0") err += 1.0; }
            catch { err += 1.0; }

            stats.Add(err);
        }

        PrintResults("ToGaText / ToGaLaTeX Export", stats);
    }


    // ---------------------------------------------------------------------
    // 25. Pseudoscalar
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies pseudoscalar orientation is a valid sign and scaling factor is finite:
    /// Error = (invalid sign flag) + (non-finite factor flag).
    /// </summary>
    public void RunPseudoscalarBenchmark()
    {
        var stats = new DataStatistics(1);
        var err = 0.0;

        var pseudo = Space.Pseudoscalar();
        var orientation = pseudo.PseudoscalarOrientation();
        if (orientation != IntegerSign.Positive &&
            orientation != IntegerSign.Negative &&
            orientation != IntegerSign.Zero)
            err += 1.0;

        var pseudo2 = Space.Pseudoscalar(2.0);
        var factor = pseudo2.PseudoscalarScalingFactor();
        if (double.IsNaN(factor) || double.IsInfinity(factor)) err += 1.0;

        stats.Add(err);
        PrintResults("Pseudoscalar (orientation + finite scaling factor)", stats);
    }


    // ---------------------------------------------------------------------
    // 26. ToVector
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies <c>ToVector</c> equals weight·basis, <c>ToVectorAsArray1D</c> matches, and
    /// bivectors throw:
    /// Error = ‖v·w - ToVector‖₂ + array diff + exception-flag.
    /// </summary>
    public void RunToVectorBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var v = MathNetNumericsRandomMatrixUtils.GetMathNetRealVector(_random, Dimensions);
            var sub = Space.Vector(v, 2.0);

            var expected = v * 2.0;
            var actual = sub.ToVector();

            var err = (actual - expected).L2Norm();

            var arr = sub.ToVectorAsArray1D();
            for (var i = 0; i < Dimensions; i++)
                err += Math.Abs((double)(arr[i] - actual[i]));

            if (Dimensions >= 2)
            {
                try
                {
                    _ = Space.BasisSubspace(0, 1).ToVector();
                    err += 1.0;
                }
                catch (InvalidOperationException)
                {
                    // expected
                }
            }

            stats.Add(err);
        }

        PrintResults("ToVector (weight scaling + array + non-vector throws)", stats);
    }


    // ---------------------------------------------------------------------
    // 27. SpanningVectors
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies <c>SpanningVectors()</c> reconstructs the same span:
    /// Error = (same span after reconstruction ? 0 : 1) + |count - k|.
    /// </summary>
    public void RunSpanningVectorsBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 3);

        if (k == 0) return;

        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = RandomSubspaceAtGrade(k);
            var spanning = sub.SpanningVectors().ToList();

            var err = Math.Abs(spanning.Count - k);

            if (k > 0)
            {
                var reconstructed = Space.Subspace(
                    DenseMatrix.Build.DenseOfColumnVectors(spanning));
                if (!reconstructed.IsSameSpan(sub)) err += 1;
            }

            stats.Add(err);
        }

        PrintResults("SpanningVectors Reconstruction", stats);
    }


    // ---------------------------------------------------------------------
    // 30. Enumeration
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the <c>IReadOnlyList</c> enumeration matches the basis columns:
    /// Error = Σ ‖sub[i] - basis.Column(i)‖₂ + count mismatches.
    /// </summary>
    public void RunEnumerationBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 3);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = RandomSubspaceAtGrade(k);
            double err = Math.Abs(sub.Count - k);

            for (var i = 0; i < k; i++)
                err += (sub[i] - sub.BasisMatrix.Column(i)).L2Norm();

            stats.Add(err);
        }

        PrintResults("IReadOnlyList Enumeration vs Basis Columns", stats);
    }


    // ---------------------------------------------------------------------
    // 32. Euclidean hyperplane normal
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the Euclidean hyperplane normal is orthogonal to the hyperplane's basis:
    /// Error = Σ |n · basis_col|.
    /// </summary>
    public void RunEuclideanHyperplaneNormalBenchmark()
    {
        if (Dimensions < 2) return;
        var stats = new DataStatistics(1);

        var indices = Enumerable.Range(0, Dimensions - 1).ToArray();
        var hyperplane = Space.BasisSubspace(indices);
        var normal = hyperplane.GetEuclideanOrientedHyperplaneNormal();

        var err = 0.0;
        for (var c = 0; c < hyperplane.SubspaceDimensions; c++)
            err += Math.Abs((double)normal.DotProduct(hyperplane.BasisMatrix.Column(c)));

        // Non-hyperplane throws
        if (Dimensions >= 3)
        {
            try
            {
                _ = Space.BasisSubspace(0).GetEuclideanOrientedHyperplaneNormal();
                err += 1.0;
            }
            catch (InvalidOperationException)
            {
                // expected
            }
        }

        stats.Add(err);
        PrintResults("Euclidean Hyperplane Normal (orthogonality + throw)", stats);
    }


    // ---------------------------------------------------------------------
    // 34. SetSpace
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies <c>SetSpace</c> preserves dimensions:
    /// Error = |ΔSubspaceDimensions| + |ΔSpaceDimensions|.
    /// </summary>
    public void RunSetSpaceBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 2);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = RandomSubspaceAtGrade(k);
            var newSpace = EuclideanQuadraticSpace.Euclidean(Dimensions);
            var moved = sub.SetSpace(newSpace);

            var err = Math.Abs(moved.SubspaceDimensions - sub.SubspaceDimensions);
            err += Math.Abs(moved.SpaceDimensions - sub.SpaceDimensions);

            stats.Add(err);
        }

        PrintResults("SetSpace (dimension preservation)", stats);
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