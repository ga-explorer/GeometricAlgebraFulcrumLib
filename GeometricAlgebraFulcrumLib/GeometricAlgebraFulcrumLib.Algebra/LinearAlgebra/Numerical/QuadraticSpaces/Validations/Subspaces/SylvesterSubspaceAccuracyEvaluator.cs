using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Subspaces;

using RealMatrix = MathNet.Numerics.LinearAlgebra.Matrix<double>;

// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator

/// <summary>
/// Empirical accuracy evaluator for <c>SylvesterSubspace</c> over the catalogue in
/// <see cref="SylvesterAccuracyTestSpaces"/>. Special directions (radical, light-like, mutually M-orthogonal) come
/// from the intended eigenvector frame of the test space, so the checks are meaningful for dense metrics, where
/// basis vectors are neither null nor mutually orthogonal. Errors are relative to the size of the quantity they
/// measure (|det G| of an orthonormal k-frame is bounded by ‖M‖₂^k, not by 1).
/// </summary>
public class SylvesterSubspaceAccuracyEvaluator(
    SylvesterTestSpace testSpace,
    int trials = 1000,
    int seed = 42)
{
    public static void RunFullBenchmarks(int trials = 1000, int seed = 42, int minDimensions = 2, int maxDimensions = 10)
    {
        foreach (var testSpace in SylvesterAccuracyTestSpaces.GetSpaces(minDimensions, maxDimensions, seed))
            new SylvesterSubspaceAccuracyEvaluator(testSpace, trials, seed).RunFullBenchmark();
    }

    public static void RunFullBenchmarks(int[] dimensionsList, int trials = 1000, int seed = 42)
    {
        foreach (var n in dimensionsList)
            foreach (var testSpace in SylvesterAccuracyTestSpaces.GetSpaces(n, seed))
                new SylvesterSubspaceAccuracyEvaluator(testSpace, trials, seed).RunFullBenchmark();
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

    private QuadraticSubspaceAccuracyEvaluator<SylvesterQuadraticSpace, SylvesterSubspace, SylvesterBivector, SylvesterSimilitude> Suite
        => field ??= new QuadraticSubspaceAccuracyEvaluator<SylvesterQuadraticSpace, SylvesterSubspace, SylvesterBivector, SylvesterSimilitude>(Space, Reference, _random, Trials, PrintResults);


    public void RunFullBenchmark()
    {
        Console.WriteLine($"--- Accuracy Benchmark: SylvesterSubspace [{SpaceName}] (dim={Dimensions}, signature=({TestSpace.PositiveCount},{TestSpace.NegativeCount},{TestSpace.NullCount})) over {Trials} trials ---");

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
        RunTimesDivideBenchmark();
        RunSylvesterMetricOrthogonalBasisBenchmark();
        RunLocalWorldCoordinateRoundtripBenchmark();
        RunToWorldCoordinatesInSubspaceBenchmark();
        RunGapDistanceBenchmark();
        RunOperatorsMatchMethodsBenchmark();
        RunOperatorsUnaryPlusBenchmark();
        RunMapUsingIsometryBenchmark();
        RunAlignWithBasisBenchmark();
        RunGetBivectorMatrixSkewBenchmark();
        RunToGaTextBenchmark();
        RunPseudoscalarBenchmark();
        RunToVectorBenchmark();
        RunSpanningVectorsBenchmark();
        RunEnumerationBenchmark();
        RunEuclideanHyperplaneNormalBenchmark();
        RunSetSpaceBenchmark();
        RunFilterBasisVectorsBenchmark();
        RunBasisVectorsAsSubspacesBenchmark();

        // Reference-based geometric / algebraic / numerical checks (shared)
        Suite.RunAll();
    }


    // ============================================================
    // 1. Construction
    // ============================================================

    public void RunConstructorBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 3);

        for (var trial = 0; trial < Trials; trial++)
        {
            var m = _random.GetMathNetRealDenseMatrix(Dimensions, k);
            var sub = Space.Subspace(m, 2.0);

            var err = sub.IsValid() ? 0.0 : 1.0;
            if (sub.SubspaceDimensions != k) err += 1.0;
            if (sub.SpaceDimensions != Dimensions) err += 1.0;
            if (double.IsNaN(sub.Weight) || double.IsInfinity(sub.Weight)) err += 1.0;
            err += (sub.BasisMatrix.TransposeThisAndMultiply(sub.BasisMatrix) - DenseMatrix.CreateIdentity(k)).FrobeniusNorm();

            stats.Add(err);
        }

        PrintResults("Constructor (QᵀQ = I)", stats);
    }

    public void RunConstructorAssumeOrthonormalBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 2);

        for (var trial = 0; trial < Trials; trial++)
        {
            var q = _random.GetMathNetRealDenseMatrix(Dimensions, k).QR().Q.SubMatrix(0, Dimensions, 0, k);
            var w = 1.0 + 3.0 * _random.NextDouble();
            var sub = Space.Subspace(q, w, true);

            var err = Math.Abs(sub.Weight - w);
            if (!sub.IsValid()) err += 1.0;
            stats.Add(err);
        }

        PrintResults("Constructor With AssumeOrthonormal", stats);
    }

    public void RunScalarSubspaceBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var w = 1.0 + 5.0 * _random.NextDouble();
            var s = Space.Scalar(w);

            var err = 0.0;
            if (s.SubspaceDimensions != 0) err += 1.0;
            if (s.SpaceDimensions != Dimensions) err += 1.0;
            if (!s.IsScalar()) err += 1.0;
            err += Math.Abs(s.Weight - w);
            stats.Add(err);
        }

        PrintResults("Scalar Subspace", stats);
    }

    public void RunVectorSubspaceBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var v = _random.GetMathNetRealVector(Dimensions);
            var w = 1.0 + 2.0 * _random.NextDouble();
            var sub = Space.Vector(v, w);

            var err = 0.0;
            if (sub.SubspaceDimensions != 1) err += 1.0;
            if (!sub.IsVector()) err += 1.0;
            err += Math.Abs(sub.Weight - w * v.L2Norm());
            err += Math.Abs(sub.BasisMatrix.Column(0).L2Norm() - 1.0);
            stats.Add(err);
        }

        PrintResults("Vector Subspace", stats);
    }

    public void RunZeroVectorBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
            stats.Add(Math.Abs(Space.Vector(DenseVector.Build.Dense(Dimensions, 0.0)).Weight));

        PrintResults("Zero Vector Subspace", stats);
    }


    // ============================================================
    // 2. Grade
    // ============================================================

    public void RunGradeQueriesBenchmark()
    {
        var stats = new DataStatistics(1);
        var err = 0.0;

        var scalar = Space.Scalar();
        if (!scalar.IsScalar() || scalar.IsVector() || scalar.Grade != 0) err += 1.0;

        var v = Space.BasisSubspace(0);
        if (!v.IsVector() || v.IsScalar() || v.IsBivector() || v.Grade != 1) err += 1.0;

        if (Dimensions >= 2)
        {
            var b = Space.BasisSubspace(0, 1);
            if (!b.IsBivector() || b.IsVector() || b.Grade != 2) err += 1.0;
        }

        if (Dimensions >= 3)
        {
            var t = Space.BasisSubspace(0, 1, 2);
            if (!t.IsTrivector() || t.Grade != 3) err += 1.0;
        }

        stats.Add(err);
        PrintResults("Grade Queries", stats);
    }

    public void RunDualSubspaceDimensionsBenchmark()
    {
        var stats = new DataStatistics(1);
        var k = Math.Min(Dimensions, 3);
        var sub = Space.BasisSubspace(Enumerable.Range(0, k).ToArray());
        stats.Add(Math.Abs(sub.DualSubspaceDimensions - (Dimensions - k)));
        PrintResults("DualSubspaceDimensions", stats);
    }


    // ============================================================
    // 3. Weight and magnitude
    // ============================================================

    public void RunSetWeightBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 2);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            var w = 1.0 + 10.0 * _random.NextDouble();
            var modified = sub.WithWeight(w);

            var err = Math.Abs(modified.Weight - w);
            if (!modified.IsSameSpan(sub)) err += 1.0;
            stats.Add(err);
        }

        PrintResults("WithWeight", stats);
    }

    public void RunNegativeBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 2);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            var neg = sub.Negative();

            var err = Math.Abs(neg.Weight + sub.Weight);
            if (!neg.IsSameSpan(sub)) err += 1.0;
            if (!neg.IsNegativeSubspace(sub)) err += 1.0;
            stats.Add(err);
        }

        PrintResults("Negative", stats);
    }

    public void RunTimesDivideBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 2);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            var s = 0.5 + 3.0 * _random.NextDouble();

            var err = Math.Abs(sub.Times(s).Weight - sub.Weight * s);
            err += Math.Abs(sub.Divide(s).Weight - sub.Weight / s);
            stats.Add(err);
        }

        PrintResults("Times/Divide", stats);
    }


    // ============================================================
    // 5. Metric Gram
    // ============================================================


    /// <summary>
    /// SylvesterSubspace.GetMetricOrthogonalBasis (EVD of the Gram matrix) and GetMetricOrthogonalBasisViaMgs:
    /// diagonal Gram matrix and the same span. MGS may throw InvalidOperationException on a null pivot; those
    /// trials are not counted.
    /// Error = off-diagonal Gram mass/(‖M‖₂‖W‖_F²) + span residual
    /// </summary>
    public void RunSylvesterMetricOrthogonalBasisBenchmark()
    {
        var evdStats = new DataStatistics(Trials);
        var mgsStats = new DataStatistics(Trials);
        var mgsTested = 0;
        var k = Math.Min(Dimensions, 3);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            var q = sub.BasisMatrix;
            var projector = q * q.Transpose();

            try
            {
                var w = sub.GetMetricOrthogonalBasis();
                evdStats.Add(OffDiagonalGramError(w) + SpanResidual(projector, w));
            }
            catch { evdStats.Add(10.0); }

            try
            {
                var w = sub.GetMetricOrthogonalBasisViaMgs();
                mgsStats.Add(OffDiagonalGramError(w) + SpanResidual(projector, w));
                mgsTested++;
            }
            catch (InvalidOperationException) { }
            catch
            {
                mgsStats.Add(10.0);
                mgsTested++;
            }
        }

        PrintResults("SylvesterSubspace.GetMetricOrthogonalBasis (diagonal Gram + span)", evdStats);
        if (mgsTested > 0)
            PrintResults("SylvesterSubspace.GetMetricOrthogonalBasisViaMgs (diagonal Gram + span)", mgsStats);
    }


    // ============================================================
    // 11. Coordinates
    // ============================================================

    public void RunLocalWorldCoordinateRoundtripBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 3);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            var local = _random.GetMathNetRealVector(k);
            var world = sub.ToWorldCoordinates(local);
            stats.Add((sub.ToLocalCoordinates(world) - local).L2Norm() / local.L2Norm());
        }

        PrintResults("Local ↔ World Roundtrip", stats);
    }

    public void RunToWorldCoordinatesInSubspaceBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 3);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            var world = sub.ToWorldCoordinates(_random.GetMathNetRealVector(k));
            stats.Add(sub.ContainsVector(world) ? 0.0 : 1.0);
        }

        PrintResults("ToWorldCoordinates ∈ Subspace", stats);
    }


    // ============================================================
    // 15. Addition / subtraction
    // ============================================================


    public void RunOperatorsMatchMethodsBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 2);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            var s = 0.5 + 3.0 * _random.NextDouble();

            var err = Math.Abs((-sub).Weight - sub.Negative().Weight);
            err += Math.Abs((sub * s).Weight - sub.Times(s).Weight);
            err += Math.Abs((sub / s).Weight - sub.Divide(s).Weight);
            stats.Add(err);
        }

        PrintResults("Operators vs methods", stats);
    }

    public void RunOperatorsUnaryPlusBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 2);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            var plus = +sub;

            var err = plus.IsSameSpan(sub) ? 0.0 : 1.0;
            err += Math.Abs(plus.Weight - sub.Weight);
            stats.Add(err);
        }

        PrintResults("Unary Plus", stats);
    }


    // ============================================================
    // 18. MapUsing
    // ============================================================


    /// <summary>
    /// A metric isometry R = exp(L) (generator normalized by ‖M‖₂) preserves w²·det G for every non-degenerate
    /// signature. Error = |MagSq(R·A) − MagSq(A)| / (w²·‖M‖₂^k·max(1, ‖R‖₂)^(2k))
    /// </summary>
    public void RunMapUsingIsometryBenchmark()
    {
        if (!Space.IsPseudoEuclidean) return;
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 2);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var sub = Space.RandomSubspace(k, _random);
                var R = (Space.RandomBivector(_random) * (0.1 / MetricNorm)).ExpAsMatrix();
                var mapped = sub.MapUsing(R);

                var amplification = Math.Pow(Math.Max(1.0, R.L2Norm()), 2 * k);
                var err = Math.Abs(mapped.MagnitudeSquared() - sub.MagnitudeSquared()) / (WeightedGramScale(sub) * amplification);
                if (Space.IsEuclidean)
                    err += Math.Abs(mapped.AbsWeight - sub.AbsWeight);

                stats.Add(err);
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("MapUsing Isometry Preserves Magnitude (relative)", stats);
    }


    // ============================================================
    // 21. Alignment
    // ============================================================

    /// <summary>
    /// AlignWithBasis is Euclidean-only (NotSupportedException otherwise). For M = I (including a dense identity
    /// frame): the similitude T is orthogonal, aligned = T·Q, its first k columns are ±e_j and the weight is kept.
    /// </summary>
    public void RunAlignWithBasisBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 3);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);

            if (!Space.IsEuclidean)
            {
                try
                {
                    _ = sub.AlignWithBasis(k);
                    stats.Add(1.0);
                }
                catch (NotSupportedException) { stats.Add(0.0); }
                catch { stats.Add(10.0); }

                continue;
            }

            try
            {
                var (aligned, similitude) = sub.AlignWithBasis(k);
                var T = similitude.GetSimilarityMatrix();

                var err = aligned.IsValid() ? 0.0 : 1.0;
                if (aligned.SubspaceDimensions != sub.SubspaceDimensions) err += 1.0;
                err += Math.Abs(aligned.Weight - sub.Weight);
                err += (T.TransposeThisAndMultiply(T) - DenseMatrix.CreateIdentity(Dimensions)).FrobeniusNorm();

                if (aligned.SubspaceDimensions == sub.SubspaceDimensions)
                {
                    err += (aligned.BasisMatrix - T * sub.BasisMatrix).FrobeniusNorm();

                    for (var c = 0; c < Math.Min(k, aligned.SubspaceDimensions); c++)
                    {
                        var column = aligned.BasisMatrix.Column(c);
                        var unit = Space.BasisVector(c) * (column[c] >= 0.0 ? 1.0 : -1.0);
                        err += (column - unit).L2Norm();
                    }
                }

                stats.Add(err);
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("AlignWithBasis", stats);
    }


    // ============================================================
    // 23–33. Miscellaneous structure
    // ============================================================


    public void RunGetBivectorMatrixSkewBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var m = Space.RandomBivectorSubspace(_random).GetBivectorMatrix();
            var err = (m + m.Transpose()).FrobeniusNorm();

            try { _ = Space.BasisSubspace(0).GetBivectorMatrix(); err += 1.0; }
            catch (InvalidOperationException) { }

            stats.Add(err);
        }

        PrintResults("GetBivectorMatrix Skew", stats);
    }


    public void RunToGaTextBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 2);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            var err = 0.0;
            try { if (string.IsNullOrEmpty(sub.ToGaText())) err += 1.0; } catch { err += 1.0; }
            try { if (string.IsNullOrEmpty(sub.ToGaLaTeX())) err += 1.0; } catch { err += 1.0; }
            try { if (Space.ScalarZero().ToGaText() != "0") err += 1.0; } catch { err += 1.0; }
            stats.Add(err);
        }

        PrintResults("ToGaText / ToGaLaTeX", stats);
    }

    public void RunPseudoscalarBenchmark()
    {
        if (Space.IsDegenerate) return;
        var stats = new DataStatistics(1);
        var err = 0.0;

        var orientation = Space.Pseudoscalar().PseudoscalarOrientation();
        if (orientation != IntegerSign.Positive && orientation != IntegerSign.Negative && orientation != IntegerSign.Zero)
            err += 1.0;

        var factor = Space.Pseudoscalar(2.0).PseudoscalarScalingFactor();
        if (double.IsNaN(factor) || Math.Abs(factor) < 1e-300) err += 1.0;

        stats.Add(err);
        PrintResults("Pseudoscalar", stats);
    }

    public void RunToVectorBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var v = _random.GetMathNetRealVector(Dimensions);
            var sub = Space.Vector(v, 2.0);
            var err = (sub.ToVector() - v * 2.0).L2Norm() / v.L2Norm();

            var arr = sub.ToVectorAsArray1D();
            var vec = sub.ToVector();
            for (var i = 0; i < Dimensions; i++)
                err += Math.Abs(arr[i] - vec[i]);

            try { _ = Space.BasisSubspace(0, 1).ToVector(); err += 1.0; }
            catch (InvalidOperationException) { }

            stats.Add(err);
        }

        PrintResults("ToVector", stats);
    }

    public void RunSpanningVectorsBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 3);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            var span = sub.SpanningVectors().ToList();

            double err = Math.Abs(span.Count - k);
            if (span.Count > 0 && !Space.Subspace(DenseMatrix.Build.DenseOfColumnVectors(span)).IsSameSpan(sub)) err += 1.0;
            stats.Add(err);
        }

        PrintResults("SpanningVectors Reconstruction", stats);
    }


    public void RunEnumerationBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 3);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            double err = Math.Abs(sub.Count - k);
            for (var i = 0; i < k; i++)
                err += (sub[i] - sub.BasisMatrix.Column(i)).L2Norm();
            stats.Add(err);
        }

        PrintResults("IReadOnlyList Enumeration", stats);
    }


    // ============================================================
    // 34–38. Hyperplanes, containment, space change, filtering
    // ============================================================

    public void RunEuclideanHyperplaneNormalBenchmark()
    {
        var stats = new DataStatistics(1);
        var hyper = Space.BasisSubspace(Enumerable.Range(0, Dimensions - 1).ToArray());
        var n = hyper.GetEuclideanOrientedHyperplaneNormal();

        var err = 0.0;
        for (var c = 0; c < hyper.SubspaceDimensions; c++)
            err += Math.Abs(n.DotProduct(hyper.BasisMatrix.Column(c)));

        if (Dimensions >= 3)
        {
            try { _ = Space.BasisSubspace(0).GetEuclideanOrientedHyperplaneNormal(); err += 1.0; }
            catch (InvalidOperationException) { }
        }

        stats.Add(err);
        PrintResults("Euclidean Hyperplane Normal", stats);
    }


    /// <summary>SetSpace to another Sylvester space keeps the frame and the dimensions.</summary>
    public void RunSetSpaceBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 2);
        var newSpace = SylvesterQuadraticSpace.Euclidean(Dimensions);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            var moved = sub.SetSpace(newSpace);

            double err = Math.Abs(moved.SubspaceDimensions - sub.SubspaceDimensions);
            err += Math.Abs(moved.SpaceDimensions - sub.SpaceDimensions);
            err += moved.IsSameSpan(sub.SetSpace(newSpace)) ? 0.0 : 1.0;
            stats.Add(err);
        }

        PrintResults("SetSpace", stats);
    }

    public void RunFilterBasisVectorsBenchmark()
    {
        if (Dimensions < 3) return;
        var stats = new DataStatistics(1);
        var filtered = Space.BasisSubspace(0, 1, 2).FilterBasisVectors(v => v.DotProduct(Space.BasisVector(0)) > 0.5);
        stats.Add(filtered.SubspaceDimensions <= 3 ? 0.0 : 1.0);
        PrintResults("FilterBasisVectors", stats);
    }

    public void RunBasisVectorsAsSubspacesBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 3);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            var basisSubs = sub.BasisVectorsAsSubspaces().ToList();

            double err = Math.Abs(basisSubs.Count - k);
            foreach (var bs in basisSubs)
                if (!bs.IsVector()) err += 1.0;

            err += Math.Abs(sub.SpanningVectorsAsSubspaces().ToList().Count - k);
            stats.Add(err);
        }

        PrintResults("Basis/Spanning Vectors as Subspaces", stats);
    }


    // ============================================================
    // Reference helpers (independent of the code under test)
    // ============================================================


    /// <summary>‖M‖₂^k: bound on |det G| for a Euclidean-orthonormal k-frame.</summary>
    private double GramScale(int k)
        => Math.Pow(MetricNorm, k);

    /// <summary>max(w², ε)·‖M‖₂^k: bound on |MagnitudeSquared| of the blade.</summary>
    private double WeightedGramScale(SylvesterSubspace sub)
        => Math.Max(sub.Weight * sub.Weight, double.Epsilon) * GramScale(sub.SubspaceDimensions);


    /// <summary>Off-diagonal mass of WᵀM_refW relative to ‖M‖₂‖W‖_F².</summary>
    private double OffDiagonalGramError(RealMatrix w)
    {
        var gram = w.TransposeThisAndMultiply(ReferenceMetric) * w;
        var offSq = 0.0;
        for (var j = 0; j < gram.ColumnCount; j++)
            for (var i = 0; i < gram.RowCount; i++)
                if (i != j) offSq += gram[i, j] * gram[i, j];

        return Math.Sqrt(offSq) / (MetricNorm * Math.Max(Math.Pow(w.FrobeniusNorm(), 2), double.Epsilon));
    }

    private static double SpanResidual(RealMatrix projector, RealMatrix w)
        => (w - projector * w).FrobeniusNorm() / Math.Max(w.FrobeniusNorm(), double.Epsilon);

    /// <summary>
    /// Gap distance: in [0, 1], symmetric, and zero between two bases of one span, all on the squared gap and
    /// relative to κ(G) (the larger Gram condition number of the two subspaces).
    /// <list type="bullet">
    /// <item>The gap is √x, which is not Lipschitz at x = 0: an O(eps) error in x is an O(√eps) error in the
    ///   gap. Small gaps are common in indefinite metrics (two space-like planes of a Lorentzian space meet in a
    ///   line and have cosines {1, cosh φ}, so the gap is 0), which gave the 1.4e-7 asymmetries in Minkowski(3).
    ///   gap² is Lipschitz.</item>
    /// <item>In a dense degenerate metric M is only PSD to rounding, and a plane close to the radical has an
    ///   ill-conditioned Gram matrix; the gap then moves by eps·κ(G) for a rounding-level change of M (2e-6 in
    ///   Dense Degenerate(3), condition numbers up to 1e9).</item>
    /// </list>
    /// NumPy replica of the library formula: max error 5e-12 on this measure (was up to 7e-6 unnormalized).
    /// Error = range violation + |gap(A,B)² − gap(B,A)²|/κ + gap(A, A·R)²/κ(G_A)
    /// </summary>
    public void RunGapDistanceBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 2);

        for (var trial = 0; trial < Trials; trial++)
        {
            var s1 = Space.RandomSubspace(k, _random);
            var s2 = Space.RandomSubspace(k, _random);

            var kappa1 = GramConditionNumber(s1);
            var conditioning = Math.Max(kappa1, GramConditionNumber(s2));

            var gap = s1.GetGapDistance(s2);
            var gapReverse = s2.GetGapDistance(s1);
            var self = s1.GetGapDistance(s1.RandomizeBasis(_random));

            var err = Math.Max(0.0, -gap) + Math.Max(0.0, gap - 1.0);
            err += Math.Abs(gap * gap - gapReverse * gapReverse) / conditioning;
            err += self * self / kappa1;
            stats.Add(err);
        }

        PrintResults("Gap Distance (squared, relative to κ(G))", stats);
    }

    // ---- NEW (private) ------------------------------------------------------------------------------
    /// <summary>max(1, κ₂(QᵀM_refQ)); +∞ for a null subspace (a singular Gram matrix).</summary>
    private double GramConditionNumber(SylvesterSubspace sub)
    {
        if (sub.SubspaceDimensions == 0) return 1.0;

        var q = sub.BasisMatrix;
        var singularValues = (q.TransposeThisAndMultiply(ReferenceMetric) * q).Svd(computeVectors: false).S;
        var largest = singularValues[0];
        var smallest = singularValues[singularValues.Count - 1];

        return smallest > 0.0 ? Math.Max(1.0, largest / smallest) : double.PositiveInfinity;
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
