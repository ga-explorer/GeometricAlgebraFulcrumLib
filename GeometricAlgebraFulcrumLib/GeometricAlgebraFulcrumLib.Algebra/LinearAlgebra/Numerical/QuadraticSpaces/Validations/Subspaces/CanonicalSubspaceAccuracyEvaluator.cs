using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using MathNet.Numerics.LinearAlgebra.Double;
using Checks = GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Spaces.QuadraticSpaceAccuracyChecks;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Subspaces;

// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator

/// <summary>
/// Empirical accuracy evaluator for <c>CanonicalSubspace</c> across all canonical signatures
/// (Euclidean, anti-Euclidean, Minkowski, Lorentzian, Witt-ordered, Galilean, random indefinite,
/// degenerate, degenerate indefinite).
/// </summary>
public  class CanonicalSubspaceAccuracyEvaluator(
    CanonicalQuadraticSpace space,
    string spaceName,
    int trials = 1000,
    int seed = 42)
{
    /// <summary>
    /// Default reporting gate shared by every benchmark in this evaluator (see <see cref="DisplayTolerance"/>).
    /// </summary>
    public const double DefaultDisplayTolerance = 1e-6;

    public static void RunFullBenchmarks(int trials = 1000, int seed = 42, int minDimensions = 2, int maxDimensions = 11, double displayTolerance = DefaultDisplayTolerance)
    {
        foreach (var (name, s) in GetSpaces(minDimensions, maxDimensions, seed))
        {
            var evaluator = new CanonicalSubspaceAccuracyEvaluator(s, name, trials, seed)
            {
                DisplayTolerance = displayTolerance
            };

            evaluator.RunFullBenchmark();
        }
    }

    public static void RunFullBenchmarks(int[] dimensionsList, int trials = 1000, int seed = 42, double displayTolerance = DefaultDisplayTolerance)
    {
        foreach (var n in dimensionsList)
            foreach (var (name, s) in GetSpaces(n, n, seed))
            {
                var evaluator = new CanonicalSubspaceAccuracyEvaluator(s, name, trials, seed)
                {
                    DisplayTolerance = displayTolerance
                };

                evaluator.RunFullBenchmark();
            }
    }


    private readonly Random _random = new(seed + space.Dimensions);

    public CanonicalQuadraticSpace Space { get; } = space;

    public string SpaceName { get; } = spaceName;

    public int Dimensions { get; } = space.Dimensions;

    public int Trials { get; } = trials;

    /// <summary>
    /// Reporting gate for every benchmark statistic of this evaluator, including the shared
    /// <see cref="QuadraticSubspaceAccuracyEvaluator{TSpace, TSubspace, TBivector, TSimilitude}"/> suite,
    /// which prints through this class's <see cref="PrintResults"/> delegate. A benchmark whose
    /// worst-trial error is at or below this value is accepted as being at the intrinsic
    /// double-precision limit and is not printed; anything strictly above it - or non-finite -
    /// is reported with its full statistics (min / median / max / outlier ratio).
    /// <para>
    /// Rationale for 1e-6: the angle benchmarks score errors against a 1e-8 denominator floor
    /// (<c>QuadraticSubspaceAccuracyEvaluator.AngleFloor</c>), so the irreducible rounding noise of
    /// the principal-angle kernels (~1e-16 rad absolute) is *reported* as O(1e-7) relative error
    /// no matter how the kernels are implemented - eliminating it would require compensated
    /// (double-double) arithmetic. Measured post-fix plateau: worst trial max 1.56e-7 across all
    /// signatures at dims 2-7 with 100 trials, and the ~5 floored terms per trial keep the full
    /// default benchmark (dims up to 11, 1000 trials) an order below 1e-6. The 1e-6 gate accepts
    /// that plateau with headroom while still reporting the pre-fix regression class
    /// (metric-branch amplification: 1.15e-6 - 1.50e-6 max) and every contract failure
    /// (FailureScore = 10).
    /// </para>
    /// <para>
    /// Tighten to ~2e-7 for a regression audit that must also flag the pre-fix Euclidean / Witt
    /// levels (4.8e-7 / 6.1e-7 max); at that level the borderline intrinsic-plateau blocks print
    /// again, so a clean run then certifies the plateau has not drifted.
    /// </para>
    /// </summary>
    public double DisplayTolerance { get; set; } = DefaultDisplayTolerance;


    /// <summary>Independent reference metric (not read back from the space under test).</summary>
    private ReferenceMetricContext Reference
        => field ??= ReferenceMetricContext.FromDiagonalSigns(Space.MetricMatrixDiagonal.ToArray());

    private QuadraticSubspaceAccuracyEvaluator<CanonicalQuadraticSpace, CanonicalSubspace, CanonicalBivector, CanonicalSimilitude> Suite
        => field ??= new QuadraticSubspaceAccuracyEvaluator<CanonicalQuadraticSpace, CanonicalSubspace, CanonicalBivector, CanonicalSimilitude>(Space, Reference, _random, Trials, PrintResults);


    public void RunFullBenchmark()
    {
        Console.WriteLine($"--- Accuracy Benchmark: CanonicalSubspace [{SpaceName}] (dim={Dimensions}) over {Trials} trials ---");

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

        // Representation-specific checks
        RunOptimizedMetricCrossKernelsBenchmark();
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
            err += (sub.BasisMatrix.TransposeThisAndMultiply(sub.BasisMatrix)
                    - DenseMatrix.CreateIdentity(k)).FrobeniusNorm();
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
            var m = _random.GetMathNetRealDenseMatrix(Dimensions, k);
            var q = m.QR().Q.SubMatrix(0, Dimensions, 0, k);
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
        {
            var sub = Space.Vector(DenseVector.Build.Dense(Dimensions, 0.0));
            stats.Add(Math.Abs(sub.Weight));
        }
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

        if (Dimensions >= 1)
        {
            var v = Space.BasisSubspace(0);
            if (!v.IsVector() || v.IsScalar() || v.IsBivector() || v.Grade != 1) err += 1.0;
        }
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
            stats.Add((sub.ToLocalCoordinates(world) - local).L2Norm());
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
            var local = _random.GetMathNetRealVector(k);
            var world = sub.ToWorldCoordinates(local);
            stats.Add(sub.ContainsVector(world) ? 0.0 : 1.0);
        }
        PrintResults("ToWorldCoordinates ∈ Subspace", stats);
    }


    // ============================================================
    // 13. Distances and angles
    // ============================================================

    /// <summary>
    /// Gap distance: in [0, 1], symmetric, and zero between two different bases of one span (the old self
    /// test used the same object; with the library fix that is short-circuited, so a re-based copy is
    /// used to exercise the computation).
    /// Error = range violation + |gap(A,B) − gap(B,A)| + gap(A, A·R)
    /// </summary>
    public void RunGapDistanceBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 2);
        for (var trial = 0; trial < Trials; trial++)
        {
            var s1 = Space.RandomSubspace(k, _random);
            var s2 = Space.RandomSubspace(k, _random);

            var gap = s1.GetGapDistance(s2);
            var gapReverse = s2.GetGapDistance(s1);
            var self = s1.GetGapDistance(s1.RandomizeBasis(_random));

            var err = Math.Max(0.0, -gap) + Math.Max(0.0, gap - 1.0);
            err += Math.Abs(gap - gapReverse);
            err += self;
            stats.Add(err);
        }
        PrintResults("Gap Distance", stats);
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
    /// A metric isometry R = exp(small bivector) preserves the blade's metric magnitude A·Ã = w²·det G for
    /// every non-degenerate signature (was Euclidean only, where it reduces to |w|).
    /// Error = |MagSq(R·A) − MagSq(A)| / w² (|det G| ≤ 1 for an orthonormal basis and |η| ≤ 1)
    /// </summary>
    public void RunMapUsingIsometryBenchmark()
    {
        if (!Space.IsPseudoEuclidean) return;
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 2);
        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            var R = (Space.RandomBivector(_random) * 0.1).ExpAsMatrix();
            var mapped = sub.MapUsing(R);

            var weightSq = Math.Max(sub.Weight * sub.Weight, double.Epsilon);
            var err = Math.Abs(mapped.MagnitudeSquared() - sub.MagnitudeSquared()) / weightSq;
            if (Space.IsEuclidean)
                err += Math.Abs(mapped.AbsWeight - sub.AbsWeight);

            stats.Add(err);
        }
        PrintResults("MapUsing Isometry Preserves Magnitude", stats);
    }


    // ============================================================
    // 21. Alignment
    // ============================================================

    /// <summary>
    /// AlignWithBasis is documented as Euclidean-only (NotSupportedException otherwise); the old test counted
    /// that exception as a 10-point failure in every non-Euclidean space and skipped degenerate ones.
    /// Euclidean: the similitude T is orthogonal, the aligned basis equals T·Q, its first k columns are ±e_j
    /// (Householder QR of an orthonormal frame) and the weight is unchanged.
    /// Non-Euclidean: 0 if NotSupportedException is thrown, 1 otherwise.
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
    // 24. Bivector matrix
    // ============================================================
    public void RunGetBivectorMatrixSkewBenchmark()
    {
        if (Dimensions < 2) return;
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            var biv = Space.RandomBivectorSubspace(_random);
            var m = biv.GetBivectorMatrix();
            var err = (m + m.Transpose()).FrobeniusNorm();

            try { _ = Space.BasisSubspace(0).GetBivectorMatrix(); err += 1.0; }
            catch (InvalidOperationException) { }

            stats.Add(err);
        }
        PrintResults("GetBivectorMatrix Skew", stats);
    }


    // ============================================================
    // 26. Export
    // ============================================================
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


    // ============================================================
    // 27. Pseudoscalar
    // ============================================================
    public void RunPseudoscalarBenchmark()
    {
        if (Space.IsDegenerate) return;
        var stats = new DataStatistics(1);
        var err = 0.0;
        var orientation = Space.Pseudoscalar().PseudoscalarOrientation();
        if (orientation != IntegerSign.Positive &&
            orientation != IntegerSign.Negative &&
            orientation != IntegerSign.Zero) err += 1.0;

        var factor = Space.Pseudoscalar(2.0).PseudoscalarScalingFactor();
        if (double.IsNaN(factor) || Math.Abs(factor) < 1e-300) err += 1.0;
        stats.Add(err);
        PrintResults("Pseudoscalar", stats);
    }


    // ============================================================
    // 28. ToVector
    // ============================================================
    public void RunToVectorBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            var v = _random.GetMathNetRealVector(Dimensions);
            var sub = Space.Vector(v, 2.0);
            var err = (sub.ToVector() - v * 2.0).L2Norm();

            var arr = sub.ToVectorAsArray1D();
            var vec = sub.ToVector();
            for (var i = 0; i < Dimensions; i++)
                err += Math.Abs(arr[i] - vec[i]);

            if (Dimensions >= 2)
            {
                try { _ = Space.BasisSubspace(0, 1).ToVector(); err += 1.0; }
                catch (InvalidOperationException) { }
            }
            stats.Add(err);
        }
        PrintResults("ToVector", stats);
    }


    // ============================================================
    // 29. SpanningVectors
    // ============================================================
    public void RunSpanningVectorsBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 3);
        if (k == 0) return;
        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            var span = sub.SpanningVectors().ToList();
            double err = Math.Abs(span.Count - k);
            if (k > 0)
            {
                var rec = Space.Subspace(DenseMatrix.Build.DenseOfColumnVectors(span));
                if (!rec.IsSameSpan(sub)) err += 1.0;
            }
            stats.Add(err);
        }
        PrintResults("SpanningVectors Reconstruction", stats);
    }


    // ============================================================
    // 32. Enumeration
    // ============================================================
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
    // 34. Hyperplane normal
    // ============================================================
    public void RunEuclideanHyperplaneNormalBenchmark()
    {
        if (Dimensions < 2) return;
        var stats = new DataStatistics(1);
        var indices = Enumerable.Range(0, Dimensions - 1).ToArray();
        var hyper = Space.BasisSubspace(indices);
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


    // ============================================================
    // 36. SetSpace
    // ============================================================
    public void RunSetSpaceBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 2);
        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomSubspace(k, _random);
            var newSpace = CanonicalQuadraticSpace.Euclidean(Dimensions);
            var moved = sub.SetSpace(newSpace);
            var err = Math.Abs(moved.SubspaceDimensions - sub.SubspaceDimensions);
            err += Math.Abs(moved.SpaceDimensions - sub.SpaceDimensions);
            stats.Add(err);
        }
        PrintResults("SetSpace", stats);
    }


    // ============================================================
    // 37. Filter basis vectors
    // ============================================================
    public void RunFilterBasisVectorsBenchmark()
    {
        if (Dimensions < 3) return;
        var stats = new DataStatistics(1);
        var sub = Space.BasisSubspace(0, 1, 2);
        var filtered = sub.FilterBasisVectors(v => v.DotProduct(Space.BasisVector(0)) > 0.5);
        stats.Add(filtered.SubspaceDimensions <= 3 ? 0.0 : 1.0);
        PrintResults("FilterBasisVectors", stats);
    }


    // ============================================================
    // 38. Basis vectors as subspaces
    // ============================================================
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

            var spanSubs = sub.SpanningVectorsAsSubspaces().ToList();
            err += Math.Abs(spanSubs.Count - k);
            stats.Add(err);
        }
        PrintResults("Basis/Spanning Vectors as Subspaces", stats);
    }


    // =================================================================================================
    //  Canonical-specific
    // =================================================================================================

    /// <summary>
    /// CanonicalSubspace.GetMetricCrossMatrixOptimized / GetMetricCrossVectorOptimized (System.Numerics.Vector SIMD with
    /// a ±1 tail rule) on wide-range inputs: value accuracy against Qᵀ·M_ref·X (relative to ‖X‖_F), and bit identity
    /// with the deterministic GetMetricCrossMatrix / GetMetricCrossVector. The SIMD accumulation order depends on
    /// Vector&lt;double&gt;.Count (2, 4 or 8 by CPU), so any caller of these helpers loses the library's documented
    /// cross-CPU determinism; a non-zero second line means they differ from the deterministic kernel here.
    /// </summary>
    public void RunOptimizedMetricCrossKernelsBenchmark()
    {
        var accuracy = new DataStatistics(Trials);
        var bits = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var k = _random.Next(1, Dimensions + 1);
            var sub = Space.Subspace(Checks.RandomDense(_random, Dimensions, k), 1.0);
            var m = 1 + _random.Next(3);

            var x = new DenseMatrix(Dimensions, m);
            for (var c = 0; c < m; c++)
                x.SetColumn(c, Checks.RandomWideRangeArray(_random, Dimensions));

            var v = DenseVector.OfArray(Checks.RandomWideRangeArray(_random, Dimensions));

            try
            {
                var fast = sub.GetMetricCrossMatrixOptimized(x);
                var exact = sub.GetMetricCrossMatrix(x);
                var fastVector = sub.GetMetricCrossVectorOptimized(v);
                var exactVector = sub.GetMetricCrossVector(v);

                var expected = sub.BasisMatrix.TransposeThisAndMultiply(Reference.Metric) * x;
                var expectedVector = sub.BasisMatrix.TransposeThisAndMultiply(Reference.Metric * v);

                accuracy.Add((fast - expected).FrobeniusNorm() / x.FrobeniusNorm() + (fastVector - expectedVector).L2Norm() / v.L2Norm());

                var mismatches = 0.0;
                for (var i = 0; i < k; i++)
                {
                    for (var j = 0; j < m; j++)
                        if (fast[i, j] != exact[i, j]) mismatches++;

                    if (fastVector[i] != exactVector[i]) mismatches++;
                }

                bits.Add(mismatches);
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                accuracy.Add(10.0);
                bits.Add(10.0);
            }
        }

        PrintResults("GetMetricCross{Matrix,Vector}Optimized vs Qᵀ·M_ref·X (relative)", accuracy);
        PrintResults($"GetMetricCross{{Matrix,Vector}}Optimized bit identity with the deterministic kernel (Vector<double>.Count = {System.Numerics.Vector<double>.Count})", bits);
    }


    // ============================================================
    // Factory + reporting
    // ============================================================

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
        // Worst-trial error at or below the gate: intrinsic double-precision noise, accepted silently.
        // (NaN fails every comparison, so non-finite errors are always reported.)
        if (stats.GetMax() <= DisplayTolerance) return;

        Console.WriteLine($"\n[{SpaceName}] Dimension: {Dimensions}, [{testName}]");
        Console.WriteLine($"{"Minimum Error",-15}: {stats.GetMin(),12:E5}");
        Console.WriteLine($"{" Median Error",-15}: {stats.GetMedian(),12:E5}");
        Console.WriteLine($"{"Maximum Error",-15}: {stats.GetMax(),12:E5}");
        Console.WriteLine($"{"Modified Z-Score Outlier Ratio",-15}: {stats.GetModifiedZScoreOutlierRatio(),12:E5}");
        Console.WriteLine();
    }
}
