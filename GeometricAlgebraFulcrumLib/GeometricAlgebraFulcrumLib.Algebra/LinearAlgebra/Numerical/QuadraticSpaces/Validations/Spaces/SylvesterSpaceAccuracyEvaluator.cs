using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Basis;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.IndexSets;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Spaces;

using RealVector = Vector<double>;
using Checks = QuadraticSpaceAccuracyChecks;

// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator

/// <summary>
/// Empirical accuracy evaluator for <c>SylvesterQuadraticSpace</c> over the catalogue in
/// <see cref="SylvesterAccuracyTestSpaces"/>. Every reference value is computed from the intended
/// eigendecomposition M = Q·diag(λ)·Qᵀ of the test space, never from the library, and every error is
/// relative to the size of the quantity it measures (the catalogue contains metrics with ‖M‖ from 1e-2 to
/// 1e2 and condition numbers up to 1e3).
/// </summary>
public class SylvesterSpaceAccuracyEvaluator(
    SylvesterTestSpace testSpace,
    int trials = 1000,
    int seed = 42)
{
    public static void RunFullBenchmarks(int trials = 1000, int seed = 42, int minDimensions = 2, int maxDimensions = 10)
    {
        foreach (var testSpace in SylvesterAccuracyTestSpaces.GetSpaces(minDimensions, maxDimensions, seed))
            new SylvesterSpaceAccuracyEvaluator(testSpace, trials, seed).RunFullBenchmark();
    }

    public static void RunFullBenchmarks(int[] dimensionsList, int trials = 1000, int seed = 42)
    {
        foreach (var n in dimensionsList)
            foreach (var testSpace in SylvesterAccuracyTestSpaces.GetSpaces(n, seed))
                new SylvesterSpaceAccuracyEvaluator(testSpace, trials, seed).RunFullBenchmark();
    }


    private readonly Random _random = new Random(seed + testSpace.Dimensions);

    public SylvesterTestSpace TestSpace { get; } = testSpace;

    public SylvesterQuadraticSpace Space { get; } = testSpace.Space;

    public string SpaceName { get; } = testSpace.Name;

    public int Dimensions { get; } = testSpace.Dimensions;

    public int Trials { get; } = trials;

    public double DisplayTolerance { get; set; } = 1e-7;

    /// <summary>The intended metric (independent of the library).</summary>
    private Matrix<double> ReferenceMetric => TestSpace.ReferenceMetric;

    /// <summary>‖M‖₂, floored away from zero.</summary>
    private double MetricNorm => Math.Max(TestSpace.MetricNorm, double.Epsilon);


    // ---- NEW ----------------------------------------------------------------------------------------

    /// <summary>F = Q·diag(1/√|λ|) from the intended eigendecomposition (never from the library).</summary>
    private ReferenceMetricContext Reference
        => field ??= ReferenceMetricContext.FromEigenFrame(ReferenceMetric, TestSpace.Frame, TestSpace.Eigenvalues.ToArray());


    // ---- REPLACE ------------------------------------------------------------------------------------
    public void RunFullBenchmark()
    {
        Console.WriteLine($"--- Accuracy Benchmark: SylvesterQuadraticSpace [{SpaceName}] (dim={Dimensions}, signature=({TestSpace.PositiveCount},{TestSpace.NegativeCount},{TestSpace.NullCount})) over {Trials} trials ---");

        // 1. Metric matrix and classification
        RunMetricMatrixReferenceBenchmark();
        RunMetricPropertiesBenchmark();
        RunMetricMatrixInverseBenchmark();
        RunMetricMatrixDeterminantBenchmark();
        RunInversePseudoscalarWeightBenchmark();

        // 2. Inner product / norm / distance
        RunInnerProductFormulaBenchmark();
        RunNormSquaredBenchmark();
        RunDistanceSquaredBenchmark();
        RunDistanceNormRelationBenchmark();
        RunNullVectorDetectionBenchmark();

        // 3. Basis construction
        RunBasisVectorBenchmark();
        RunBasisColumnVectorsBenchmark();
        RunConcatenateBasesBenchmark();

        // 4. Metric-weighted operations
        RunMetricWeightedVectorBenchmark();
        RunMetricWeightedColumnsBenchmark();
        RunMetricGramMatrixBenchmark();
        RunReciprocalFrameBenchmark();

        // 5. Sylvester-specific
        RunBaseSpaceMapsBenchmark();
        RunSylvesterReconstructionBenchmark();
        RunToSylvesterSpaceBenchmark();
        RunMetricOrthogonalBasisBenchmark();

        // 6. Orthogonality and alignment
        RunMetricOrthonormalityBenchmark();
        RunAlignBasesBenchmark();

        // 7. Isometry and similarity
        RunIsometryMapBenchmark();
        RunIsometryMapRejectionBenchmark();
        RunAntiIsometryMapBenchmark();
        RunAntiIsometryMapRobustnessBenchmark();
        RunSimilarityMapRatioBenchmark();
        RunSimilarityMapRatioRobustnessBenchmark();
        RunEstimateSimilarityScaleBenchmark();
        RunSimilarityMapDetectionBenchmark();
        RunExpImageDecisionBenchmark();

        // 8. Optimal rotations / isometries
        RunOptimalFrameRotationBenchmark();
        RunOptimalSubspaceRotationBenchmark();
        RunOptimalFrameRotationViaNewtonBenchmark();
        RunOptimalFrameMapsBenchmark();

        // 9. Subspace creation
        RunScalarAndPseudoscalarBenchmark();
        RunSubspaceAndVectorBenchmark();
        RunHyperplaneFromEuclideanNormalBenchmark();
        RunBivectorSubspaceFromMatrixBenchmark();

        // 10. Similitude methods
        RunSimilitudeFromBivectorMatrixBenchmark();
        RunSimilitudeFromIsometryMatrixBenchmark();
        RunIsometryFactorizationStressBenchmark();
        RunSimilitudeFromSimilarityMatrixBenchmark();
        RunSimilitudeFromBivectorBenchmark();
        RunPlaneExponentialBranchesBenchmark();
        RunIdentitySimilitudeBenchmark();
        RunSimilitudeWithNormalsBenchmark();
        RunRandomSimilitudeBenchmark();

        // 11. Rotor roundtrips and generator conversion
        RunBivectorFromRotorMatrixRoundtripBenchmark();
        RunBivectorFromRotorSimilitudeBenchmark();
        RunBivectorGeneratorConversionBenchmark();

        // 12. Eigenspaces
        RunStandardEigenspacesBenchmark();
        RunInvariantEigenspacesBenchmark();
        RunGeneralizedEigenspacesBenchmark();

        // 13. Coordinate transform
        RunMetricCoordinateTransformBenchmark();

        // 14. Export robustness
        RunGaTextAndLaTeXBenchmark();

        // 15. Base space properties
        RunValidityBenchmark();
        RunMetricMatrixAccessorConsistencyBenchmark();
        RunSameMetricBenchmark();
        RunSameMetricDifferentMetricsBenchmark();

        // 16. Utility subspaces
        RunZeroSubspacesBenchmark();
        RunBasisSubspacesBenchmark();
        RunSubspaceFromRowsColumnsEnumerableBenchmark();
        RunSubspaceFromDictionaryBenchmark();

        // 17. Bivector / multivector
        RunBivectorAndMultivectorBenchmark();

        // 18. Random generators & misc
        RunRandomGeneratorsBenchmark();
        RunRandomIsometryGeneratorsBenchmark();
        RunStorageKindBenchmark();
        RunTolerancesValidityBenchmark();
        RunVectorFromDoubleArrayBenchmark();
        RunBasisSubspaceParamsBenchmark();
        RunDerivedPropertiesBenchmark();
        RunFactoryMethodsBenchmark();

        // 19. Contracts and determinism
        RunInputValidationContractsBenchmark();
        RunKernelDeterminismBenchmark();
        RunStoragePathConsistencyBenchmark();
    }


    // ============================================================
    // 1. Metric matrix and classification
    // ============================================================

    /// <summary>
    /// The stored metric equals the intended Q·diag(λ)·Qᵀ (relative Frobenius error), is exactly symmetric,
    /// and every accessor (GetMetricMatrix, GetMetricMatrixDiagonal, MetricMatrixItem,
    /// MetricMatrixDiagonalItem) returns the same values bit for bit.
    /// Error = ‖M − M_ref‖_F/‖M_ref‖_F + 1 if M is not exactly symmetric + accessor deviations
    /// </summary>
    public void RunMetricMatrixReferenceBenchmark()
    {
        var stats = new DataStatistics(1);
        var M = Space.MetricMatrix;
        var reference = ReferenceMetric;
        var n = Dimensions;

        var err = 0.0;
        if (M.RowCount != n || M.ColumnCount != n)
        {
            err += 1.0;
        }
        else
        {
            err += (M - reference).FrobeniusNorm() / Math.Max(reference.FrobeniusNorm(), double.Epsilon);

            var exactlySymmetric = true;
            for (var j = 0; j < n; j++)
                for (var i = 0; i < j; i++)
                    if (M[i, j] != M[j, i]) exactlySymmetric = false;
            if (!exactlySymmetric) err += 1.0;

            err += (Space.GetMetricMatrix() - M).FrobeniusNorm();

            var diagonal = Space.GetMetricMatrixDiagonal();
            for (var i = 0; i < n; i++)
            {
                err += Math.Abs(diagonal[i] - M[i, i]);
                err += Math.Abs(Space.MetricMatrixDiagonalItem(i) - M[i, i]);
                for (var j = 0; j < n; j++)
                    err += Math.Abs(Space.MetricMatrixItem(i, j) - M[i, j]);
            }
        }

        stats.Add(err);
        PrintResults("Metric Matrix vs Q·diag(λ)·Qᵀ (+ symmetry + accessors)", stats);
    }

    /// <summary>
    /// Every classification flag against the intended metric. The flags describe the metric matrix in the
    /// user's coordinates (IsDiagonal, IsCanonical, IsMinkowski, IsGalilean, IsEuclidean) or are basis
    /// independent (definiteness, degeneracy, rank). Expected values:
    /// IsDiagonal ⇔ off-diagonal entries vanish; IsCanonical ⇔ diagonal with entries in {−1, 0, +1};
    /// IsMinkowski / IsGalilean ⇔ canonical with pattern (+, …, +, −) / (+, …, +, 0); IsEuclidean ⇔ M = I;
    /// IsUnitScaling ⇔ every non-zero |λ| = 1; signature (p, q, r) of the base space = that of λ.
    /// Error = number of mismatches + relative MetricEntryScale error
    /// </summary>
    public void RunMetricPropertiesBenchmark()
    {
        var stats = new DataStatistics(1);
        var reference = ReferenceMetric;
        var n = Dimensions;
        const double decisionTolerance = 1e-9;

        var maxAbs = 0.0;
        for (var j = 0; j < n; j++)
            for (var i = 0; i < n; i++)
                maxAbs = Math.Max(maxAbs, Math.Abs(reference[i, j]));

        var isDiagonal = true;
        for (var j = 0; j < n; j++)
            for (var i = 0; i < n; i++)
                if (i != j && Math.Abs(reference[i, j]) > decisionTolerance * maxAbs) isDiagonal = false;

        int[]? pattern = null;
        if (isDiagonal)
        {
            pattern = new int[n];
            for (var i = 0; i < n; i++)
            {
                var d = reference[i, i];
                if (Math.Abs(d - 1.0) <= decisionTolerance) pattern[i] = 1;
                else if (Math.Abs(d + 1.0) <= decisionTolerance) pattern[i] = -1;
                else if (Math.Abs(d) <= decisionTolerance) pattern[i] = 0;
                else { pattern = null; break; }
            }
        }

        var prefixPositive = pattern is not null && pattern.Take(n - 1).All(x => x == 1);
        var isCanonical = pattern is not null;
        var isMinkowski = pattern is not null && prefixPositive && pattern[n - 1] == -1;
        var isGalilean = pattern is not null && prefixPositive && pattern[n - 1] == 0;
        var isEuclidean = pattern is not null && pattern.All(x => x == 1);
        var isUnitScaling = TestSpace.Eigenvalues.Where(x => x != 0.0).All(x => Math.Abs(Math.Abs(x) - 1.0) <= decisionTolerance);

        var p = TestSpace.PositiveCount;
        var q = TestSpace.NegativeCount;
        var r = TestSpace.NullCount;

        var err = 0.0;
        err += Space.IsDiagonal == isDiagonal ? 0.0 : 1.0;
        err += Space.IsNonDiagonal == !isDiagonal ? 0.0 : 1.0;
        err += Space.IsCanonical == isCanonical ? 0.0 : 1.0;
        err += Space.IsMinkowski == isMinkowski ? 0.0 : 1.0;
        err += Space.IsGalilean == isGalilean ? 0.0 : 1.0;
        err += Space.IsEuclidean == isEuclidean ? 0.0 : 1.0;
        err += Space.IsNonEuclidean == !isEuclidean ? 0.0 : 1.0;
        err += Space.IsUnitScaling == isUnitScaling ? 0.0 : 1.0;

        err += Space.IsPositiveDefinite == (q == 0 && r == 0) ? 0.0 : 1.0;
        err += Space.IsNegativeDefinite == (p == 0 && r == 0) ? 0.0 : 1.0;
        err += Space.IsDefinite == (r == 0 && (p == 0 || q == 0)) ? 0.0 : 1.0;
        err += Space.IsPseudoEuclidean == (r == 0) ? 0.0 : 1.0;
        err += Space.IsDegenerate == (r > 0) ? 0.0 : 1.0;
        err += Space.MetricRank == p + q ? 0.0 : 1.0;
        err += Math.Abs(Space.MetricEntryScale - maxAbs) / Math.Max(maxAbs, double.Epsilon);
        err += Space.MetricMatrixKind == QuadraticSpaceMetricMatrixKind.Symmetric ? 0.0 : 1.0;

        var eta = Space.BaseMetricSpace.GetMetricMatrixDiagonal();
        err += eta.Count(x => x > 0.0) == p ? 0.0 : 1.0;
        err += eta.Count(x => x < 0.0) == q ? 0.0 : 1.0;
        err += eta.Count(x => x == 0.0) == r ? 0.0 : 1.0;
        err += Space.BaseMetricSpace.Dimensions == n ? 0.0 : 1.0;

        stats.Add(err);
        PrintResults("Metric Properties Consistency (mismatches)", stats);
    }

    /// <summary>
    /// MetricMatrixInverse against the intended Moore–Penrose pseudo-inverse Q·diag(1/λ or 0)·Qᵀ, plus the
    /// four Penrose conditions, all relative (the old canonical test was absolute; ‖M⁺‖ = 1/min|λ| reaches
    /// 30 for the ill-conditioned spaces).
    /// </summary>
    public void RunMetricMatrixInverseBenchmark()
    {
        var stats = new DataStatistics(1);
        var M = Space.MetricMatrix;
        var P = Space.MetricMatrixInverse;
        var reference = TestSpace.ReferenceMetricInverse;

        var mNorm = Math.Max(M.FrobeniusNorm(), double.Epsilon);
        var pNorm = Math.Max(P.FrobeniusNorm(), double.Epsilon);

        var err = (P - reference).FrobeniusNorm() / Math.Max(reference.FrobeniusNorm(), double.Epsilon);

        var mp = M * P;
        var pm = P * M;
        err += (mp * M - M).FrobeniusNorm() / (mNorm * mNorm * pNorm);
        err += (pm * P - P).FrobeniusNorm() / (pNorm * pNorm * mNorm);
        err += (mp - mp.Transpose()).FrobeniusNorm() / (mNorm * pNorm);
        err += (pm - pm.Transpose()).FrobeniusNorm() / (mNorm * pNorm);

        stats.Add(err);
        PrintResults("Metric Matrix Inverse (vs reference + Penrose conditions, relative)", stats);
    }

    /// <summary>
    /// Non-degenerate: log|det M| = Σ log|λ|, sign det M = Π sign λ and Value·ValueInverse = 1.
    /// Degenerate: Value = 0 and ValueInverse = ±∞.
    /// </summary>
    public void RunMetricMatrixDeterminantBenchmark()
    {
        var stats = new DataStatistics(1);
        var detData = Space.MetricMatrixDeterminant;
        var err = 0.0;

        if (TestSpace.NullCount == 0)
        {
            var referenceLog = TestSpace.Eigenvalues.Sum(x => Math.Log(Math.Abs(x)));
            var referenceSign = TestSpace.NegativeCount % 2 == 0 ? 1.0 : -1.0;

            err += Math.Abs(detData.LogOfAbs - referenceLog);
            err += Math.Sign(detData.Value) == (int)referenceSign ? 0.0 : 1.0;
            err += Math.Abs(detData.Value * detData.ValueInverse - 1.0);
        }
        else
        {
            err += detData.Value == 0.0 ? 0.0 : 1.0;
            err += double.IsInfinity(detData.ValueInverse) ? 0.0 : 1.0;
        }

        stats.Add(err);
        PrintResults("Metric Determinant Data (vs Π λ)", stats);
    }

    /// <summary>InversePseudoscalarWeight = ±1/det M (sign of the reverse of grade n), relative.</summary>
    public void RunInversePseudoscalarWeightBenchmark()
    {
        if (Space.IsDegenerate) return;
        var stats = new DataStatistics(1);

        var detInverse = 1.0 / TestSpace.Eigenvalues.Aggregate(1.0, (a, b) => a * b);
        var expected = Dimensions.ReverseIsNegativeOfGrade() ? -detInverse : detInverse;
        var weight = Space.InversePseudoscalarWeight();

        stats.Add(Math.Abs(weight - expected) / Math.Max(Math.Abs(expected), double.Epsilon));
        PrintResults("Inverse Pseudoscalar Weight (relative)", stats);
    }


    // ============================================================
    // 2. Inner product / norm / distance
    // ============================================================

    /// <summary>⟨u, v⟩ against uᵀ·M_ref·v, relative to ‖M‖₂‖u‖‖v‖.</summary>
    public void RunInnerProductFormulaBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var u = _random.GetMathNetRealVector(Dimensions);
            var v = _random.GetMathNetRealVector(Dimensions);
            var expected = u.DotProduct(ReferenceMetric * v);

            stats.Add(Math.Abs(Space.InnerProduct(u, v) - expected) / (MetricNorm * u.L2Norm() * v.L2Norm()));
        }

        PrintResults("Inner Product Formula (relative)", stats);
    }

    public void RunNormSquaredBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var v = _random.GetMathNetRealVector(Dimensions);
            stats.Add(Math.Abs(Space.NormSquared(v) - Space.InnerProduct(v, v)) / (MetricNorm * v.DotProduct(v)));
        }

        PrintResults("Norm Squared Consistency (relative)", stats);
    }

    /// <summary>DistanceSquared(u, v) = (u − v)ᵀ·M_ref·(u − v), relative to ‖M‖₂‖u − v‖².</summary>
    public void RunDistanceSquaredBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var u = _random.GetMathNetRealVector(Dimensions);
            var v = _random.GetMathNetRealVector(Dimensions);
            var diff = u - v;
            var expected = diff.DotProduct(ReferenceMetric * diff);

            stats.Add(Math.Abs(Space.DistanceSquared(u, v) - expected) / (MetricNorm * Math.Max(diff.DotProduct(diff), double.Epsilon)));
        }

        PrintResults("Distance Squared Formula (relative)", stats);
    }

    public void RunDistanceNormRelationBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var u = _random.GetMathNetRealVector(Dimensions);
            var v = _random.GetMathNetRealVector(Dimensions);

            var dSq = Space.DistanceSquared(u, v);
            var dErr = Math.Abs(Space.Distance(u, v) - Math.Sqrt(Math.Abs(dSq)));
            var nSq = Space.NormSquared(u);
            var nErr = Math.Abs(Space.Norm(u) - Math.Sqrt(Math.Abs(nSq)));

            stats.Add(dErr + nErr);
        }

        PrintResults("Distance/Norm Relation", stats);
    }

    /// <summary>
    /// IsNullVector against its contract, null ⇔ ‖v‖² ≤ Zero² or |⟨v,v⟩| ≤ Equivalence·max|Mᵢⱼ|·‖v‖², on inputs
    /// with a known answer built from the eigenvector frame: the zero vector and a vector of length Zero/2
    /// (null), the dominant eigen-direction at length 2·Zero (not null), every radical eigenvector (null), the
    /// light-like vector q₊/√λ₊ + q₋/√|λ₋| (null; for a dense frame it has no zero coordinate), the off-cone
    /// vector q₊/√λ₊ + 1.01·q₋/√|λ₋| (not null), and a random vector (contract evaluated directly).
    /// Error = number of wrong decisions per trial
    /// </summary>
    public void RunNullVectorDetectionBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var zeroTolerance = Space.Tolerances.Zero;
        var equivalence = Space.Tolerances.Equivalence;

        var dominant = 0;
        for (var i = 1; i < Dimensions; i++)
            if (Math.Abs(TestSpace.Eigenvalues[i]) > Math.Abs(TestSpace.Eigenvalues[dominant])) dominant = i;

        var lightLike = TestSpace.LightLikeVector();
        var offCone = TestSpace.LightLikeVector(1.01);

        for (var trial = 0; trial < Trials; trial++)
        {
            var mismatches = 0.0;

            mismatches += Space.IsNullVector(RealVector.Build.Dense(Dimensions)) ? 0.0 : 1.0;

            var v = _random.GetMathNetRealVector(Dimensions);
            mismatches += Space.IsNullVector(v / v.L2Norm() * (0.5 * zeroTolerance)) ? 0.0 : 1.0;

            if (TestSpace.Eigenvalues[dominant] != 0.0)
                mismatches += Space.IsNullVector(TestSpace.EigenVector(dominant) * (2.0 * zeroTolerance)) ? 1.0 : 0.0;

            foreach (var r in TestSpace.NullIndices)
                mismatches += Space.IsNullVector(TestSpace.EigenVector(r)) ? 0.0 : 1.0;

            if (lightLike is not null && offCone is not null)
            {
                mismatches += Space.IsNullVector(lightLike) ? 0.0 : 1.0;
                mismatches += Space.IsNullVector(offCone) ? 1.0 : 0.0;
            }

            var euclideanSq = v.DotProduct(v);
            var expected =
                euclideanSq <= zeroTolerance * zeroTolerance ||
                Math.Abs(Space.NormSquared(v)) <= equivalence * Space.MetricEntryScale * euclideanSq;
            mismatches += Space.IsNullVector(v) == expected ? 0.0 : 1.0;

            stats.Add(mismatches);
        }

        PrintResults("Null Vector Detection (wrong decisions per trial)", stats);
    }


    // ============================================================
    // 3. Basis construction
    // ============================================================

    public void RunBasisVectorBenchmark()
    {
        var stats = new DataStatistics(1);
        var err = 0.0;

        for (var i = 0; i < Dimensions; i++)
        {
            var e = Space.BasisVector(i);
            if (e.Count != Dimensions) err += 1.0;
            for (var j = 0; j < Dimensions; j++)
                err += Math.Abs(e[j] - (j == i ? 1.0 : 0.0));
        }

        stats.Add(err);
        PrintResults("Basis Vector Structure", stats);
    }

    public void RunBasisColumnVectorsBenchmark()
    {
        var stats = new DataStatistics(1);
        var indices = Enumerable.Range(0, Math.Min(Dimensions, 3)).ToArray();
        var mat = Space.BasisColumnVectors(indices);
        var err = 0.0;

        if (mat.RowCount != Dimensions) err += 1.0;
        if (mat.ColumnCount != indices.Length) err += 1.0;
        for (var c = 0; c < indices.Length; c++)
            for (var r = 0; r < Dimensions; r++)
                err += Math.Abs(mat[r, c] - (r == indices[c] ? 1.0 : 0.0));

        stats.Add(err);
        PrintResults("Basis Column Vectors Structure", stats);
    }

    public void RunConcatenateBasesBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var subs = new List<QuadraticSubspaceBase>();
            for (var k = 1; k <= Math.Min(Dimensions, 4); k++)
                subs.Add(Space.Subspace(_random.GetMathNetOrthogonalMatrix(Dimensions, k), 1.0, true));

            var combined = Space.ConcatenateBases(subs.ToArray());
            var err = 0.0;
            var offset = 0;

            foreach (var sub in subs)
            {
                for (var c = 0; c < sub.SubspaceDimensions; c++)
                    for (var r = 0; r < Dimensions; r++)
                        err += Math.Abs(combined[r, offset + c] - sub.BasisMatrix[r, c]);
                offset += sub.SubspaceDimensions;
            }

            stats.Add(err);
        }

        PrintResults("Concatenate Bases", stats);
    }


    // ============================================================
    // 4. Metric-weighted operations
    // ============================================================

    /// <summary>‖M·v − M_ref·v‖ / (‖M‖₂‖v‖).</summary>
    public void RunMetricWeightedVectorBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var v = _random.GetMathNetRealVector(Dimensions);
            stats.Add((Space.GetMetricWeightedVector(v) - ReferenceMetric * v).L2Norm() / (MetricNorm * v.L2Norm()));
        }

        PrintResults("Metric-Weighted Vector (relative)", stats);
    }

    public void RunMetricWeightedColumnsBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var cols = Math.Min(Dimensions, 5);

        for (var trial = 0; trial < Trials; trial++)
        {
            var B = _random.GetMathNetRealDenseMatrix(Dimensions, cols);
            stats.Add((Space.GetMetricWeightedColumnVectors(B) - ReferenceMetric * B).FrobeniusNorm() / (MetricNorm * B.FrobeniusNorm()));
        }

        PrintResults("Metric-Weighted Columns (relative)", stats);
    }

    /// <summary>‖G − BᵀM_refB‖_F / (‖M‖₂‖B‖_F²), plus exact symmetry of G.</summary>
    public void RunMetricGramMatrixBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var cols = Math.Min(Dimensions, 4);

        for (var trial = 0; trial < Trials; trial++)
        {
            var B = _random.GetMathNetRealDenseMatrix(Dimensions, cols);
            var expected = B.TransposeThisAndMultiply(ReferenceMetric) * B;
            var gram = Space.GetMetricGramMatrix(B);

            var err = (gram - expected).FrobeniusNorm() / (MetricNorm * Math.Pow(B.FrobeniusNorm(), 2));
            err += (gram - gram.Transpose()).FrobeniusNorm() == 0.0 ? 0.0 : 1.0;
            stats.Add(err);
        }

        PrintResults("Metric Gram Matrix (relative + exact symmetry)", stats);
    }

    /// <summary>
    /// AᵀM·A_rec = I, relative to κ(AᵀMA): the reciprocal frame solves with the Gram matrix, so its residual is
    /// eps·κ(G) for any correct implementation.
    /// </summary>
    public void RunReciprocalFrameBenchmark()
    {
        if (Space.IsDegenerate) return;
        var stats = new DataStatistics(Trials);
        var cols = Math.Min(Dimensions, 4);

        for (var trial = 0; trial < Trials; trial++)
        {
            var A = _random.GetMathNetRealDenseMatrix(Dimensions, cols);
            var gram = A.TransposeThisAndMultiply(ReferenceMetric) * A;
            var conditioning = Math.Max(1.0, gram.ConditionNumber());

            var Arec = Space.GetReciprocalFrame(A);
            var check = A.TransposeThisAndMultiply(ReferenceMetric) * Arec;

            stats.Add((check - DenseMatrix.CreateIdentity(cols)).FrobeniusNorm() / conditioning);
        }

        PrintResults("Reciprocal Frame (relative to κ(G))", stats);
    }


    // ============================================================
    // 5. Sylvester-specific
    // ============================================================

    /// <summary>
    /// The maps to and from the canonical base space, T = √S·Qᵀ and T⁻¹:
    /// (a) T⁻¹·T·v = v; (b) ⟨u, v⟩_M = Σ ηᵢ(Tu)ᵢ(Tv)ᵢ; (c) MapBilinearFormToBaseSpace(M) = diag(η) and
    /// MapBilinearFormFromBaseSpace(diag(η)) = M; (d) operator and bivector round trips; (e) the generator of a
    /// bivector maps consistently, T·(C·M)·T⁻¹ = (T·C·Tᵀ)·η; (f) MapToDiagonal/MapFromDiagonal are aliases.
    /// Round trips are relative to κ(T)² (the digits a correct round trip through T loses).
    /// </summary>
    public void RunBaseSpaceMapsBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var n = Dimensions;
        var eta = Space.BaseMetricSpace.GetMetricMatrixDiagonal();
        var etaMatrix = DenseMatrix.OfDiagonalVector(eta);
        var conditioning = Math.Max(1.0, TestSpace.BaseMapConditionSquared);

        for (var trial = 0; trial < Trials; trial++)
        {
            var u = _random.GetMathNetRealVector(n);
            var v = _random.GetMathNetRealVector(n);
            var err = 0.0;

            // (a)
            err += (Space.MapVectorFromBaseSpace(Space.MapVectorToBaseSpace(v)) - v).L2Norm() / (v.L2Norm() * conditioning);

            // (b)
            var tu = Space.MapVectorToBaseSpace(u);
            var tv = Space.MapVectorToBaseSpace(v);
            var baseInner = 0.0;
            for (var i = 0; i < n; i++) baseInner += eta[i] * tu[i] * tv[i];
            err += Math.Abs(Space.InnerProduct(u, v) - baseInner) / (MetricNorm * u.L2Norm() * v.L2Norm() * conditioning);

            // (c)
            err += (Space.MapBilinearFormToBaseSpace(Space.MetricMatrix) - etaMatrix).FrobeniusNorm() / (Math.Sqrt(n) * conditioning);
            err += (Space.MapBilinearFormFromBaseSpace(etaMatrix) - ReferenceMetric).FrobeniusNorm() / (ReferenceMetric.FrobeniusNorm() * conditioning);

            // (d)
            var A = _random.GetMathNetRealDenseMatrix(n, n);
            err += (Space.MapOperatorFromBaseSpace(Space.MapOperatorToBaseSpace(A)) - A).FrobeniusNorm() / (A.FrobeniusNorm() * conditioning);

            var C = Space.RandomBivector(_random).CoefficientsMatrix;
            err += (Space.MapBivectorFromBaseSpace(Space.MapBivectorToBaseSpace(C)) - C).FrobeniusNorm() / (C.FrobeniusNorm() * conditioning);

            // (e)
            var baseGenerator = Space.MapBivectorToBaseSpace(C) * etaMatrix;
            var mappedGenerator = Space.MapOperatorToBaseSpace(C * ReferenceMetric);
            err += (mappedGenerator - baseGenerator).FrobeniusNorm() / (Math.Max(baseGenerator.FrobeniusNorm(), C.FrobeniusNorm() * MetricNorm) * conditioning);

            // (f)
            err += (Space.MapToDiagonal(v) - Space.MapVectorToBaseSpace(v)).L2Norm();
            err += (Space.MapFromDiagonal(v) - Space.MapVectorFromBaseSpace(v)).L2Norm();

            stats.Add(err);
        }

        PrintResults("Base-Space Maps (round trips, inner product, bilinear forms, generators)", stats);
    }

    /// <summary>
    /// Sylvester(M) applied to the space's own metric matrix (eigendecomposition path) must give the same metric:
    /// IsSameMetric in both directions, the same signature, the same metric matrix (relative) and the same
    /// definiteness / degeneracy flags.
    /// </summary>
    public void RunSylvesterReconstructionBenchmark()
    {
        var stats = new DataStatistics(1);
        var err = 0.0;

        try
        {
            var rebuilt = SylvesterQuadraticSpace.Sylvester(Space.GetMetricMatrix());

            err += rebuilt.IsSameMetric(Space) ? 0.0 : 1.0;
            err += Space.IsSameMetric(rebuilt) ? 0.0 : 1.0;
            err += (rebuilt.MetricMatrix - Space.MetricMatrix).FrobeniusNorm() / Math.Max(Space.MetricMatrix.FrobeniusNorm(), double.Epsilon);

            var eta = rebuilt.BaseMetricSpace.GetMetricMatrixDiagonal();
            err += eta.Count(x => x > 0.0) == TestSpace.PositiveCount ? 0.0 : 1.0;
            err += eta.Count(x => x < 0.0) == TestSpace.NegativeCount ? 0.0 : 1.0;
            err += eta.Count(x => x == 0.0) == TestSpace.NullCount ? 0.0 : 1.0;

            err += rebuilt.IsPositiveDefinite == Space.IsPositiveDefinite ? 0.0 : 1.0;
            err += rebuilt.IsNegativeDefinite == Space.IsNegativeDefinite ? 0.0 : 1.0;
            err += rebuilt.IsDegenerate == Space.IsDegenerate ? 0.0 : 1.0;
            err += rebuilt.IsEuclidean == Space.IsEuclidean ? 0.0 : 1.0;
        }
        catch
        {
            err += 10.0;
        }

        stats.Add(err);
        PrintResults("Sylvester(M) Reconstruction of the Same Metric", stats);
    }

    /// <summary>
    /// ToSylvesterSpace(null) returns the space itself; ToSylvesterSpace(U) for a random orthogonal U is the metric
    /// pulled back by Uᵀ: M' = U·M·Uᵀ (relative), with the same signature.
    /// </summary>
    public void RunToSylvesterSpaceBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var err = ReferenceEquals(Space.ToSylvesterSpace(), Space) ? 0.0 : 1.0;

            try
            {
                var U = _random.GetMathNetOrthogonalMatrix(Dimensions);
                var rotated = Space.ToSylvesterSpace(U);
                var expected = U * ReferenceMetric * U.Transpose();

                err += (rotated.MetricMatrix - expected).FrobeniusNorm() / Math.Max(expected.FrobeniusNorm(), double.Epsilon);
                err += rotated.MetricRank == Space.MetricRank ? 0.0 : 1.0;
                err += rotated.IsPositiveDefinite == Space.IsPositiveDefinite ? 0.0 : 1.0;
            }
            catch
            {
                err += 10.0;
            }

            stats.Add(err);
        }

        PrintResults("ToSylvesterSpace (identity + rotated frame M' = U·M·Uᵀ)", stats);
    }

    /// <summary>
    /// GetMetricOrthogonalBasis (eigenvectors of the Gram matrix) and GetMetricOrthogonalBasisViaMgs
    /// (Gram–Schmidt in base coordinates): the result spans the same subspace and its Gram matrix is diagonal.
    /// MGS is documented to throw InvalidOperationException on a null vector; such trials are not counted
    /// (they are recorded in a separate exception-rate line).
    /// Error = off-diagonal Gram mass/(‖M‖₂‖W‖_F²) + span residual ‖(I − P_B)W‖_F/‖W‖_F per method
    /// </summary>
    public void RunMetricOrthogonalBasisBenchmark()
    {
        var evdStats = new DataStatistics(Trials);
        var mgsStats = new DataStatistics(Trials);
        var mgsExceptions = new DataStatistics(Trials);
        var mgsTested = 0;
        var k = Math.Min(Dimensions, 3);

        for (var trial = 0; trial < Trials; trial++)
        {
            var B = _random.GetMathNetRealDenseMatrix(Dimensions, k);
            var projector = B * B.PseudoInverse();

            try
            {
                var W = Space.GetMetricOrthogonalBasis(B);
                evdStats.Add(OffDiagonalGramError(W) + SpanResidual(projector, W));
            }
            catch { evdStats.Add(10.0); }

            try
            {
                var W = Space.GetMetricOrthogonalBasisViaMgs(B);
                mgsStats.Add(OffDiagonalGramError(W) + SpanResidual(projector, W));
                mgsExceptions.Add(0.0);
                mgsTested++;
            }
            catch (InvalidOperationException)
            {
                mgsExceptions.Add(Space.IsDefinite ? 1.0 : 0.0);
            }
            catch
            {
                mgsStats.Add(10.0);
                mgsExceptions.Add(1.0);
                mgsTested++;
            }
        }

        PrintResults("GetMetricOrthogonalBasis (diagonal Gram + same span)", evdStats);
        if (mgsTested > 0)
            PrintResults("GetMetricOrthogonalBasisViaMgs (diagonal Gram + same span)", mgsStats);
        PrintResults("GetMetricOrthogonalBasisViaMgs (unexpected exception rate)", mgsExceptions);
    }


    // ============================================================
    // 6. Orthogonality and alignment
    // ============================================================

    /// <summary>
    /// Metric Gram–Schmidt with the reference metric, then the Gram matrix must equal diag(±1, 0) and the result
    /// must pass IsMetricPseudoOrthonormal (non-degenerate metrics). Null pivots (relative to ‖M‖₂‖v‖²) are not
    /// normalized.
    /// </summary>
    public void RunMetricOrthonormalityBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 3);
        var nullThreshold = 1e-10 * MetricNorm;

        for (var trial = 0; trial < Trials; trial++)
        {
            var ortho = DenseMatrix.OfMatrix(_random.GetMathNetRealDenseMatrix(Dimensions, k));

            for (var j = 0; j < k; j++)
            {
                for (var i = 0; i < j; i++)
                {
                    var ci = ortho.Column(i);
                    var nrmI = ci.DotProduct(ReferenceMetric * ci);
                    if (Math.Abs(nrmI) <= nullThreshold * ci.DotProduct(ci)) continue;

                    var dot = ortho.Column(j).DotProduct(ReferenceMetric * ci);
                    for (var r = 0; r < Dimensions; r++)
                        ortho[r, j] -= dot / nrmI * ortho[r, i];
                }

                var cj = ortho.Column(j);
                var nrmJ = cj.DotProduct(ReferenceMetric * cj);
                if (Math.Abs(nrmJ) > nullThreshold * cj.DotProduct(cj))
                    for (var r = 0; r < Dimensions; r++)
                        ortho[r, j] *= 1.0 / Math.Sqrt(Math.Abs(nrmJ));
            }

            var gram = Space.GetMetricGramMatrix(ortho);
            var expected = DenseMatrix.Build.Dense(k, k);
            for (var idx = 0; idx < k; idx++)
            {
                var d = gram[idx, idx];
                expected[idx, idx] = Math.Abs(d) > 1e-8 ? Math.Sign(d) : 0.0;
            }

            var scale = Math.Max(1.0, MetricNorm * Math.Pow(ortho.FrobeniusNorm(), 2));
            var err = (gram - expected).FrobeniusNorm() / scale;

            if (!Space.IsDegenerate)
                err += Space.IsMetricPseudoOrthonormal(ortho) ? 0.0 : 1.0;

            stats.Add(err);
        }

        PrintResults("Metric Orthonormality (relative)", stats);
    }

    /// <summary>
    /// AlignBases on metric-pseudo-orthonormal frames related by an exact rotor: source = R₀·F_k (F the
    /// pseudo-orthonormal eigen-frame, so FᵀMF = diag(±1)), target = R·source. On the Euclidean path the second
    /// tuple item is reflection normals; otherwise it is the isometry matrix itself.
    /// Error = isometry error + ‖aligned − target‖_F/‖target‖_F + ‖T·source − aligned‖_F/‖target‖_F
    /// </summary>
    public void RunAlignBasesBenchmark()
    {
        if (!Space.IsPseudoEuclidean) return;
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 3);
        var frame = TestSpace.PseudoOrthonormalFrame().SubMatrix(0, Dimensions, 0, k);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var source = ScaledRandomBivector(1.5).ExpAsMatrix() * frame;
                var target = ScaledRandomBivector(0.1).ExpAsMatrix() * source;

                var (aligned, map) = Space.AlignBases(source, target);

                var err = 0.0;
                if (aligned.RowCount != Dimensions) err += 1.0;
                if (aligned.ColumnCount != k) err += 1.0;
                if (map.RowCount != Dimensions) err += 1.0;

                var T = Space.IsEuclidean
                    ? Space.Similitude(map, 1.0).GetSimilarityMatrix()
                    : map;

                if (T.ColumnCount != Dimensions)
                {
                    err += 1.0;
                }
                else
                {
                    var targetNorm = target.FrobeniusNorm();
                    err += IsometryError(T);
                    err += (aligned - target).FrobeniusNorm() / targetNorm;
                    err += (T * source - aligned).FrobeniusNorm() / targetNorm;
                }

                stats.Add(err);
            }
            catch
            {
                stats.Add(10.0);
            }
        }

        PrintResults("Align Bases (isometry + alignment + mapping error)", stats);
    }


    // ============================================================
    // 7. Isometry / similarity checks
    // ============================================================

    /// <summary>
    /// IsIsometryMap must accept exp(L) for a moderate generator (non-degenerate metrics) and a product of reference
    /// metric reflections (every metric, including degenerate ones). Error = false-negative rate
    /// </summary>
    public void RunIsometryMapBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var err = 0.0;

            if (Space.IsPseudoEuclidean)
                err += Space.IsIsometryMap(ScaledRandomBivector(0.1).ExpAsMatrix()) ? 0.0 : 0.5;

            err += Space.IsIsometryMap(RandomMetricIsometry()) ? 0.0 : (Space.IsPseudoEuclidean ? 0.5 : 1.0);

            stats.Add(err);
        }

        PrintResults("IsIsometryMap on isometries (false-negative rate)", stats);
    }

    public void RunIsometryMapRejectionBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var A = _random.GetMathNetRealDenseMatrix(Dimensions, Dimensions);
            stats.Add(Space.IsIsometryMap(A) ? 1.0 : 0.0);
        }

        PrintResults("IsIsometryMap on random matrix (false-positive rate)", stats);
    }

    /// <summary>
    /// −I is never an anti-isometry of a non-zero metric (it is an isometry). For signature (p, p, 0) the map
    /// A = F·P·F⁻¹ (F the pseudo-orthonormal frame, P swapping the positive and negative axes) satisfies
    /// AᵀMA = −M and must be accepted.
    /// </summary>
    public void RunAntiIsometryMapBenchmark()
    {
        var stats = new DataStatistics(1);
        var err = Space.IsAntiIsometryMap(-DenseMatrix.CreateIdentity(Dimensions)) ? 1.0 : 0.0;

        if (TestSpace.NullCount == 0 && TestSpace.PositiveCount == TestSpace.NegativeCount && TestSpace.PositiveCount > 0)
        {
            var n = Dimensions;
            var swap = new DenseMatrix(n, n);
            for (var i = 0; i < TestSpace.PositiveCount; i++)
            {
                var a = TestSpace.PositiveIndices[i];
                var b = TestSpace.NegativeIndices[i];
                swap[b, a] = 1.0;
                swap[a, b] = 1.0;
            }

            var F = TestSpace.PseudoOrthonormalFrame();
            var antiIsometry = F * swap * F.Inverse();
            err += Space.IsAntiIsometryMap(antiIsometry) ? 0.0 : 1.0;
        }

        stats.Add(err);
        PrintResults("Anti-Isometry (rejects -I, accepts a ± swap for p = q)", stats);
    }

    public void RunAntiIsometryMapRobustnessBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                _ = Space.IsAntiIsometryMap(_random.GetMathNetRealDenseMatrix(Dimensions, Dimensions));
                stats.Add(0.0);
            }
            catch { stats.Add(1.0); }
        }

        PrintResults("Anti-Isometry Robustness (exception rate)", stats);
    }

    /// <summary>
    /// GetSimilarityMapRatio on S = s·Q, Q a product of reference metric reflections.
    /// Error = residual/(s²·max(1,‖Q‖_F²)·‖M‖_F) + |σ − s²|/s²
    /// </summary>
    public void RunSimilarityMapRatioBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var metricFrobenius = Math.Max(ReferenceMetric.FrobeniusNorm(), double.Epsilon);

        for (var trial = 0; trial < Trials; trial++)
        {
            var scale = 1.0 + _random.NextDouble();
            var scaleSquared = scale * scale;
            var Q = RandomMetricIsometry();
            var qNormSq = Math.Max(1.0, Math.Pow(Q.FrobeniusNorm(), 2));

            var residual = Space.GetSimilarityMapRatio(scale * Q, out var sigma);
            stats.Add(residual / (scaleSquared * qNormSq * metricFrobenius) + Math.Abs(sigma - scaleSquared) / scaleSquared);
        }

        PrintResults("Similarity Map Ratio (relative residual + |σ-s²|/s²)", stats);
    }

    public void RunSimilarityMapRatioRobustnessBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            Space.GetSimilarityMapRatio(_random.GetMathNetRealDenseMatrix(Dimensions, Dimensions), out var sigma);
            stats.Add(double.IsNaN(sigma) ? 1.0 : 0.0);
        }

        PrintResults("Similarity Map Ratio (NaN rate)", stats);
    }

    /// <summary>
    /// EstimateSimilarityScale returns s and EstimateSimilarityScaleSquared returns s² for S = s·Q (valid for
    /// degenerate metrics: s² = tr(M⁺·s²M)/rank M). Error = |est − s|/s + |est² − s²|/s²
    /// </summary>
    public void RunEstimateSimilarityScaleBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var scale = 1.0 + _random.NextDouble();
            var scaleSquared = scale * scale;
            var S = scale * RandomMetricIsometry();

            stats.Add(
                Math.Abs(Space.EstimateSimilarityScale(S) - scale) / scale +
                Math.Abs(Space.EstimateSimilarityScaleSquared(S) - scaleSquared) / scaleSquared
            );
        }

        PrintResults("Estimate Similarity Scale (|s-est|/s + |s²-est²|/s²)", stats);
    }

    /// <summary>2·I is a similarity of every metric with σ = 4.</summary>
    public void RunSimilarityMapDetectionBenchmark()
    {
        var stats = new DataStatistics(1);
        var isSim = Space.IsSimilarityMap(2.0 * DenseMatrix.CreateIdentity(Dimensions), out var sigma);

        var err = isSim ? 0.0 : 1.0;
        err += double.IsNaN(sigma) ? 1.0 : Math.Abs(sigma - 4.0) / 4.0;

        stats.Add(err);
        PrintResults("Similarity Map Detection (2·I, σ = 4)", stats);
    }


    // ---- NEW (shared checks) ------------------------------------------------------------------------
    public void RunExpImageDecisionBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try { stats.Add(Checks.ExpImageDecisionErrors(Space, Reference, _random)); }
            catch { stats.Add(10.0); }
        }

        PrintResults("IsBivectorExp (identity component, real-log, radical-fixing decisions)", stats);
    }


    // ============================================================
    // 8. Optimal rotations
    // ============================================================

    /// <summary>
    /// Positive definite: GetOptimalFrameRotationMatrix must recover an exact metric rotation R_M = L⁻¹·R_E·L
    /// (L = diag(√λ)·Qᵀ, R_E a random proper Euclidean rotation; R_MᵀMR_M = M, det R_M = 1) between A and B = R_M·A.
    /// A Euclidean rotation is not an isometry of a non-identity metric. Separately: the rate of det ≤ 0.
    /// </summary>
    public void RunOptimalFrameRotationBenchmark()
    {
        if (!Space.IsPositiveDefinite) return;
        var stats = new DataStatistics(Trials);
        var properStats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 5);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var A = _random.GetMathNetRealDenseMatrix(Dimensions, k);
                var B = RandomProperMetricRotation() * A;

                var R = Space.GetOptimalFrameRotationMatrix(A, B);

                var err = IsometryError(R);
                err += (R * A - B).FrobeniusNorm() / Math.Max(1.0, B.FrobeniusNorm());

                stats.Add(err);
                properStats.Add(R.Determinant() > 0.0 ? 0.0 : 1.0);
            }
            catch
            {
                stats.Add(10.0);
                properStats.Add(1.0);
            }
        }

        PrintResults("Optimal Frame Rotation (isometry + reconstruction error)", stats);
        PrintResults("Optimal Frame Rotation (improper result rate, det ≤ 0)", properStats);
    }

    /// <summary>
    /// Positive definite: GetOptimalSubspaceRotationMatrix must be an isometry mapping span(A) onto span(B).
    /// Error = isometry error + ‖(I − P_B)·R·A‖_F/‖R·A‖_F; separately, the rate of det ≤ 0.
    /// </summary>
    public void RunOptimalSubspaceRotationBenchmark()
    {
        if (!Space.IsPositiveDefinite) return;
        var stats = new DataStatistics(Trials);
        var properStats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 3);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var A = _random.GetMathNetRealDenseMatrix(Dimensions, k);
                var B = _random.GetMathNetRealDenseMatrix(Dimensions, k);

                var R = Space.GetOptimalSubspaceRotationMatrix(A, B);

                var RA = R * A;
                var spanErr = (RA - B * (B.PseudoInverse() * RA)).FrobeniusNorm() / RA.FrobeniusNorm();

                stats.Add(IsometryError(R) + spanErr);
                properStats.Add(R.Determinant() > 0.0 ? 0.0 : 1.0);
            }
            catch
            {
                stats.Add(10.0);
                properStats.Add(1.0);
            }
        }

        PrintResults("Optimal Subspace Rotation (isometry + span-mapping error)", stats);
        PrintResults("Optimal Subspace Rotation (improper result rate, det ≤ 0)", properStats);
    }

    /// <summary>
    /// GetOptimalFrameRotationMatrixViaNewton for every non-degenerate signature: B = R·A with R = exp of a moderate
    /// generator must be reconstructed; for the identity metric unrelated frames must also give an isometry.
    /// Error = isometry errors + ‖R·A − B‖_F/max(1,‖B‖_F); separately, the rate of det ≤ 0.
    /// </summary>
    public void RunOptimalFrameRotationViaNewtonBenchmark()
    {
        if (!Space.IsPseudoEuclidean) return;
        var stats = new DataStatistics(Trials);
        var properStats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 4);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var err = 0.0;
                var improper = 0.0;
                var weight = Space.IsEuclidean ? 0.5 : 1.0;

                if (Space.IsEuclidean)
                {
                    var A1 = _random.GetMathNetRealDenseMatrix(Dimensions, k);
                    var B1 = _random.GetMathNetRealDenseMatrix(Dimensions, k);
                    var R1 = Space.GetOptimalFrameRotationMatrixViaNewton(A1, B1);

                    err += IsometryError(R1);
                    improper += R1.Determinant() > 0.0 ? 0.0 : weight;
                }

                var A2 = _random.GetMathNetRealDenseMatrix(Dimensions, k);
                var B2 = ScaledRandomBivector(0.1).ExpAsMatrix() * A2;
                var R2 = Space.GetOptimalFrameRotationMatrixViaNewton(A2, B2);

                err += IsometryError(R2);
                err += (R2 * A2 - B2).FrobeniusNorm() / Math.Max(1.0, B2.FrobeniusNorm());
                improper += R2.Determinant() > 0.0 ? 0.0 : weight;

                stats.Add(err);
                properStats.Add(improper);
            }
            catch
            {
                stats.Add(10.0);
                properStats.Add(1.0);
            }
        }

        PrintResults("Optimal Frame Rotation via Newton (isometry + reconstruction error)", stats);
        PrintResults("Optimal Frame Rotation via Newton (improper result rate, det ≤ 0)", properStats);
    }


    public void RunOptimalFrameMapsBenchmark()
    {
        if (!Reference.IsNonDegenerate) return;
        var stats = new DataStatistics(Trials);
        var improperStats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var (error, improper) = Checks.OptimalFrameMapsError(Space, Reference, _random);
            stats.Add(error);
            improperStats.Add(improper);
        }

        PrintResults("Optimal Frame Rotation/Isometry (+ViaNewton) reconstruction", stats);
        PrintResults("Optimal Frame Rotation/Isometry (improper rotation rate)", improperStats);
    }


    // ============================================================
    // 9. Subspace creation
    // ============================================================

    public void RunScalarAndPseudoscalarBenchmark()
    {
        var stats = new DataStatistics(1);
        var err = 0.0;

        var scalar = Space.Scalar(2.5);
        if (scalar.SubspaceDimensions != 0) err += 1.0;
        err += Math.Abs(scalar.Weight - 2.5);

        var ps = Space.Pseudoscalar(3.0);
        if (ps.SubspaceDimensions != Dimensions) err += 1.0;
        err += Math.Abs(ps.Weight - 3.0);
        err += (ps.BasisMatrix - DenseMatrix.CreateIdentity(Dimensions)).FrobeniusNorm();

        stats.Add(err);
        PrintResults("Scalar & Pseudoscalar Construction", stats);
    }

    public void RunSubspaceAndVectorBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 3);

        for (var trial = 0; trial < Trials; trial++)
        {
            var err = 0.0;
            var v = _random.GetMathNetRealVector(Dimensions);
            var vecSub = Space.Vector(v, 2.0);
            if (vecSub.SubspaceDimensions != 1) err += 1.0;
            err += Math.Abs(vecSub.Weight - 2.0 * v.L2Norm());
            err += Math.Abs(vecSub.BasisMatrix.Column(0).L2Norm() - 1.0);

            var B = _random.GetMathNetRealDenseMatrix(Dimensions, k);
            var sub = Space.Subspace(B, 1.5);
            if (sub.SubspaceDimensions != k) err += 1.0;

            var cols = sub.BasisMatrix.EnumerateColumns().ToList();
            for (var i = 0; i < k; i++)
                for (var j = i; j < k; j++)
                    err += Math.Abs(cols[i].DotProduct(cols[j]) - (i == j ? 1.0 : 0.0));

            stats.Add(err);
        }

        PrintResults("Subspace & Vector Construction", stats);
    }

    public void RunHyperplaneFromEuclideanNormalBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var normal = _random.GetMathNetRealVector(Dimensions);
            var hyper = Space.HyperplaneFromEuclideanNormal(normal, 2.0);

            var err = hyper.SubspaceDimensions == Dimensions - 1 ? 0.0 : 1.0;
            var basis = hyper.BasisMatrix;
            for (var c = 0; c < basis.ColumnCount; c++)
                err += Math.Abs(normal.DotProduct(basis.Column(c))) / normal.L2Norm();
            err += Math.Abs(hyper.Weight - 2.0 * normal.L2Norm());

            stats.Add(err);
        }

        PrintResults("Hyperplane From Euclidean Normal", stats);
    }

    /// <summary>
    /// Round trip through the bivector matrix, and MagnitudeSquared = w²·det(G) relative to w²·‖M‖₂² (|det G| ≤ ‖M‖₂²
    /// for an orthonormal pair).
    /// </summary>
    public void RunBivectorSubspaceFromMatrixBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var biv = Space.RandomBivectorSubspace(_random);
                var sub = Space.BivectorSubspaceFromMatrix(biv.GetBivectorMatrix());

                var err = sub.SubspaceDimensions == 2 ? 0.0 : 1.0;
                err += (sub.GetBivectorMatrix() - biv.GetBivectorMatrix()).FrobeniusNorm() / Math.Max(Math.Abs(biv.Weight), double.Epsilon);

                var weightSq = Math.Max(sub.Weight * sub.Weight, double.Epsilon);
                err += Math.Abs(weightSq * biv.MetricGramMatrix.Determinant() - biv.MagnitudeSquared()) / (weightSq * MetricNorm * MetricNorm);

                stats.Add(err);
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("Bivector Subspace From Matrix (relative)", stats);
    }


    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>
    /// SimilitudeFromBivectorIsometryGeneratorMatrix(L) = exp(L) for L = C·M_ref, every signature including degenerate
    /// ones (the generator fixes the radical; the old version returned early for them). ‖L‖ ≈ 0.1.
    /// Error = ‖R − exp(L)‖_F/max(1,‖exp(L)‖_F) + isometry error + |ScalingFactor − 1|
    /// </summary>
    public void RunSimilitudeFromBivectorMatrixBenchmark()
    {
        if (Reference.Rank == 0) return;
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var L = Checks.RandomGenerator(Reference, _random, 0.1).Generator;
                var sim = Space.SimilitudeFromBivectorIsometryGeneratorMatrix(L);
                var R = sim.GetSimilarityMatrix();
                var expected = Checks.ReferenceExp(L);

                var err = (R - expected).FrobeniusNorm() / Math.Max(1.0, expected.FrobeniusNorm());
                err += IsometryError(R);
                err += Math.Abs(sim.ScalingFactor - 1.0);
                stats.Add(err);
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("Similitude From Bivector Isometry Generator Matrix (‖R - exp(L)‖, all signatures)", stats);
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>SimilitudeFromIsometryMatrix(R) reproduces R = exp(C·M_ref) (relative), degenerate metrics included.</summary>
    public void RunSimilitudeFromIsometryMatrixBenchmark()
    {
        if (Reference.Rank == 0) return;
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var R = Checks.ReferenceExp(Checks.RandomGenerator(Reference, _random, 0.1).Generator);
                var R2 = Space.SimilitudeFromIsometryMatrix(R, 1.0).GetSimilarityMatrix();
                stats.Add((R - R2).FrobeniusNorm() / Math.Max(1.0, Math.Pow(R.FrobeniusNorm(), 2)));
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("Similitude From Isometry Matrix Roundtrip (relative, all signatures)", stats);
    }


    public void RunIsometryFactorizationStressBenchmark()
    {
        if (Reference.Rank == 0) return;
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
            stats.Add(Checks.IsometryFactorizationError(Space, Reference, _random, trial));

        PrintResults("Isometry Factorization Stress (reconstruction + parity; 10 = exception)", stats);

        if (Reference.RadicalCount > 0)
        {
            var contract = new DataStatistics(1);
            contract.Add(Checks.FactorizationContractErrors(Space, Reference));
            PrintResults("Isometry Factorization Contract (non-radical-fixing isometries throw InvalidOperationException)", contract);
        }
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>SimilitudeFromSimilarityMatrix(s·R) recovers s and R (s² = tr(M⁺AᵀMA)/rank M holds for degenerate metrics).</summary>
    public void RunSimilitudeFromSimilarityMatrixBenchmark()
    {
        if (Reference.Rank == 0) return;
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var scale = 0.5 + 1.5 * _random.NextDouble();
                var S = scale * Checks.ReferenceExp(Checks.RandomGenerator(Reference, _random, 0.1).Generator);
                var sim = Space.SimilitudeFromSimilarityMatrix(S);

                var err = (S - sim.GetSimilarityMatrix()).FrobeniusNorm() / S.FrobeniusNorm();
                err += Math.Abs(sim.ScalingFactor - scale) / scale;
                stats.Add(err);
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("Similitude From Similarity Matrix (relative, all signatures)", stats);
    }

    public void RunIdentitySimilitudeBenchmark()
    {
        var stats = new DataStatistics(1);
        const double s = 2.435;

        var sim = Space.IdentitySimilitude(s);
        var err = (sim.GetSimilarityMatrix() - s * DenseMatrix.CreateIdentity(Dimensions)).FrobeniusNorm();
        err += Math.Abs(sim.ScalingFactor - s);

        stats.Add(err);
        PrintResults("Identity Similitude", stats);
    }

    /// <summary>
    /// Similitude(normals, s) equals s·H(n₀)·H(n₁)⋯ with H(n) = I − 2·n·(M_ref n)ᵀ/(nᵀM_ref n), for every metric
    /// (reflections along non-null normals are isometries of degenerate metrics too). Normals satisfy
    /// |⟨n,n⟩| ≥ 10⁻³·‖n‖·‖Mn‖ (scale-invariant), which bounds ‖H‖₂ ≤ 2001.
    /// Error = ‖R − s·ΠH‖_F/(s·max(1,‖ΠH‖_F)) + isometry error + |ScalingFactor − s|
    /// </summary>
    public void RunSimilitudeWithNormalsBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 3);
        const double scale = 1.5;

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var normals = new DenseMatrix(Dimensions, k);
                for (var c = 0; c < k; c++)
                    normals.SetColumn(c, RandomNonNullNormal(1e-3));

                var product = ReferenceMetricReflectionProduct(normals);

                var sim = Space.Similitude(normals, scale);
                var R = sim.GetSimilarityMatrix();

                var err = (R - scale * product).FrobeniusNorm() / (scale * Math.Max(1.0, product.FrobeniusNorm()));
                err += IsometryError(R / scale);
                err += Math.Abs(sim.ScalingFactor - scale);

                stats.Add(err);
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("Similitude With Normals (‖R - s·ΠH(nᵢ)‖)", stats);
    }


    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>
    /// BivectorFromRotorMatrix(exp(C·M)) for every signature. Degenerate metrics: the generator does not encode the
    /// radical–radical part of C, so the expectation is C − P_Z·C·P_Z (P_Z the projector onto ker M). exp of the result
    /// is evaluated with the reference (the old version used the library's exp on both sides).
    /// Error = ‖exp(C'M) − R‖_F/‖R‖_F + ‖C' − (C − P_Z C P_Z)‖_F/‖C‖_F
    /// </summary>
    public void RunBivectorFromRotorMatrixRoundtripBenchmark()
    {
        if (Reference.Rank == 0) return;
        var stats = new DataStatistics(Trials);
        var P = Reference.RadicalProjector;

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var (C, L) = Checks.RandomGenerator(Reference, _random, 0.05);
                var R = Checks.ReferenceExp(L);
                var recovered = Space.BivectorFromRotorMatrix(R).CoefficientsMatrix;

                var err = (Checks.ReferenceExp(recovered * ReferenceMetric) - R).FrobeniusNorm() / R.FrobeniusNorm();
                err += (recovered - (C - P * C * P)).FrobeniusNorm() / C.FrobeniusNorm();
                stats.Add(err);
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("Bivector From Rotor Matrix Roundtrip (relative, all signatures)", stats);
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>
    /// (a) SimilitudeFromBivectorCoefficientsMatrix(C) = exp(C·M) — never called by the old evaluator;
    /// (b) BivectorFromRotorSimilitude of that similitude recovers C − P_Z·C·P_Z with exp(C'M) = exp(CM).
    /// Every signature (the old version skipped degenerate metrics).
    /// </summary>
    public void RunBivectorFromRotorSimilitudeBenchmark()
    {
        if (Reference.Rank == 0) return;
        var expStats = new DataStatistics(Trials);
        var logStats = new DataStatistics(Trials);
        var P = Reference.RadicalProjector;

        for (var trial = 0; trial < Trials; trial++)
        {
            var (C, L) = Checks.RandomGenerator(Reference, _random, 0.05);
            var expected = Checks.ReferenceExp(L);

            try
            {
                var sim = Space.SimilitudeFromBivectorCoefficientsMatrix(C);
                expStats.Add((sim.GetSimilarityMatrix() - expected).FrobeniusNorm() / expected.FrobeniusNorm() + Math.Abs(sim.ScalingFactor - 1.0));

                var recovered = Space.BivectorFromRotorSimilitude(sim).CoefficientsMatrix;
                var err = (Checks.ReferenceExp(recovered * ReferenceMetric) - expected).FrobeniusNorm() / expected.FrobeniusNorm();
                err += (recovered - (C - P * C * P)).FrobeniusNorm() / C.FrobeniusNorm();
                logStats.Add(err);
            }
            catch
            {
                expStats.Add(10.0);
                logStats.Add(10.0);
            }
        }

        PrintResults("Similitude From Bivector Coefficients Matrix (‖R - exp(CM)‖, relative)", expStats);
        PrintResults("Bivector From Rotor Similitude (coefficients + exp roundtrip, relative)", logStats);
    }


    public void RunBivectorGeneratorConversionBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
            stats.Add(Checks.GeneratorConversionError(Space, Reference, _random));

        PrintResults("Bivector ↔ Generator Conversion (C·M, projection, radical loss, rotor log)", stats);
    }


    // ============================================================
    // 12. Eigenspaces (metric-independent)
    // ============================================================

    /// <summary>
    /// GetStandardEigenspaces. Random maps: non-trivial subspaces satisfying (A − λI)B = 0 (real λ) or
    /// ((A − σI)² + ω²I)B = 0 (pair σ ± iω), Σ dimensions ≤ n. Defective map (2×2 Jordan block at 0.5): the
    /// eigenspace of 0.5 must be 1-dimensional.
    /// </summary>
    public void RunStandardEigenspacesBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var defectiveStats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var A = _random.GetMathNetRealDenseMatrix(Dimensions, Dimensions);
                stats.Add(StandardEigenspaceError(A, Space.GetStandardEigenspaces(A)));
            }
            catch { stats.Add(10.0); }

            try
            {
                var D = DefectiveMap();
                var defective = Space.GetStandardEigenspaces(D);
                var err = StandardEigenspaceError(D, defective);
                err += EigenspaceDimensionAt(defective, 0.5) == 1 ? 0.0 : 1.0;
                defectiveStats.Add(err);
            }
            catch { defectiveStats.Add(10.0); }
        }

        PrintResults("Standard Eigenspaces (random maps: structure + residual)", stats);
        PrintResults("Standard Eigenspaces (defective map: structure + residual)", defectiveStats);
    }

    public void RunInvariantEigenspacesBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var defectiveStats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var A = _random.GetMathNetRealDenseMatrix(Dimensions, Dimensions);
                stats.Add(GeneralizedEigenspaceError(A, Space.GetInvariantEigenspaces(A)));
            }
            catch { stats.Add(10.0); }

            try
            {
                var D = DefectiveMap();
                var defective = Space.GetInvariantEigenspaces(D);
                var err = GeneralizedEigenspaceError(D, defective);
                err += EigenspaceDimensionAt(defective, 0.5) == 2 ? 0.0 : 1.0;
                defectiveStats.Add(err);
            }
            catch { defectiveStats.Add(10.0); }
        }

        PrintResults("Invariant Eigenspaces (random maps: structure + invariance)", stats);
        PrintResults("Invariant Eigenspaces (defective map: structure + invariance)", defectiveStats);
    }

    public void RunGeneralizedEigenspacesBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var defectiveStats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var A = _random.GetMathNetRealDenseMatrix(Dimensions, Dimensions);
                stats.Add(GeneralizedEigenspaceError(A, Space.GetGeneralizedEigenspaces(A)));
            }
            catch { stats.Add(10.0); }

            try
            {
                var D = DefectiveMap();
                var defective = Space.GetGeneralizedEigenspaces(D);
                var err = GeneralizedEigenspaceError(D, defective);
                err += EigenspaceDimensionAt(defective, 0.5) == 2 ? 0.0 : 1.0;
                defectiveStats.Add(err);
            }
            catch { defectiveStats.Add(10.0); }
        }

        PrintResults("Generalized Eigenspaces (random maps: structure + invariance)", stats);
        PrintResults("Generalized Eigenspaces (defective map: structure + invariance)", defectiveStats);
    }


    // ============================================================
    // 13. Metric coordinate transform
    // ============================================================

    /// <summary>
    /// Contract: L with LᵀL = M for a positive-definite metric, null otherwise. Error = ‖LᵀL − M‖_F/‖M‖_F
    /// (1 if the presence of L does not match the contract)
    /// </summary>
    public void RunMetricCoordinateTransformBenchmark()
    {
        var stats = new DataStatistics(1);
        var LT = Space.GetMetricCoordinateTransform();
        double err;

        if (Space.IsPositiveDefinite)
            err = LT is null || LT.RowCount != Dimensions || LT.ColumnCount != Dimensions
                ? 1.0
                : (LT.TransposeThisAndMultiply(LT) - ReferenceMetric).FrobeniusNorm() / ReferenceMetric.FrobeniusNorm();
        else
            err = LT is null ? 0.0 : 1.0;

        stats.Add(err);
        PrintResults("Metric Coordinate Transform (LᵀL = M; null if not positive definite)", stats);
    }


    // ============================================================
    // 14. Export robustness
    // ============================================================

    public void RunGaTextAndLaTeXBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var v = _random.GetMathNetRealVector(Dimensions);
            var err = 0.0;
            try { Space.ToGaText(v); } catch { err += 1.0; }
            try { Space.ToGaLaTeX(v); } catch { err += 1.0; }
            stats.Add(err);
        }

        PrintResults("ToGaText / ToGaLaTeX", stats);
    }


    // ============================================================
    // 15. Base space properties
    // ============================================================

    public void RunValidityBenchmark()
    {
        var stats = new DataStatistics(1);
        var err = Space.IsValid() ? 0.0 : 1.0;
        err += Space.BaseMetricSpace.IsValid() ? 0.0 : 1.0;

        stats.Add(err);
        PrintResults("Validity (space + base space)", stats);
    }

    public void RunMetricMatrixAccessorConsistencyBenchmark()
    {
        var stats = new DataStatistics(1);
        var err = (Space.GetMetricMatrix() - Space.MetricMatrix).FrobeniusNorm();
        err += (Space.GetMetricMatrixInverse() - Space.MetricMatrixInverse).FrobeniusNorm();

        stats.Add(err);
        PrintResults("Metric Matrix Accessor Consistency", stats);
    }

    public void RunSameMetricBenchmark()
    {
        var stats = new DataStatistics(1);
        stats.Add(Space.IsSameMetric(Space) ? 0.0 : 1.0);
        PrintResults("Same-Metric Reflexivity", stats);
    }

    /// <summary>
    /// IsSameMetric must reject 1.5·M and −M (both differ from M by O(‖M‖)), and accept a copy rebuilt from the
    /// same intended (Q, λ) through a different constructor path.
    /// </summary>
    public void RunSameMetricDifferentMetricsBenchmark()
    {
        var stats = new DataStatistics(1);
        var err = 0.0;

        try
        {
            var scaled = SylvesterQuadraticSpace.Sylvester(1.5 * ReferenceMetric);
            var negated = SylvesterQuadraticSpace.Sylvester(-1.0 * ReferenceMetric);
            var copy = SylvesterQuadraticSpace.Sylvester(ReferenceMetric);

            err += Space.IsSameMetric(scaled) ? 1.0 : 0.0;
            err += Space.IsSameMetric(negated) ? 1.0 : 0.0;
            err += Space.IsSameMetric(copy) ? 0.0 : 1.0;
        }
        catch
        {
            err += 10.0;
        }

        stats.Add(err);
        PrintResults("IsSameMetric (rejects 1.5·M and -M, accepts a rebuilt copy)", stats);
    }


    // ============================================================
    // 16. Utility subspaces
    // ============================================================

    public void RunZeroSubspacesBenchmark()
    {
        var stats = new DataStatistics(1);
        var sz = Space.ScalarZero();
        var err = sz.SubspaceDimensions == 0 ? 0.0 : 1.0;
        err += Math.Abs(sz.Weight);

        var vz = Space.VectorZero();
        err += vz.SubspaceDimensions == 0 ? 0.0 : 1.0;
        err += Math.Abs(vz.Weight);

        stats.Add(err);
        PrintResults("ScalarZero / VectorZero", stats);
    }

    public void RunBasisSubspacesBenchmark()
    {
        var stats = new DataStatistics(1);
        var err = 0.0;

        err += Space.BasisSubspace(0).SubspaceDimensions == 1 ? 0.0 : 1.0;
        if (Dimensions >= 2)
            err += Space.BasisSubspace(0, 1).SubspaceDimensions == 2 ? 0.0 : 1.0;

        var all = Space.BasisSubspaces().ToList();
        err += all.Count == (int)Math.Pow(2, Dimensions) ? 0.0 : 1.0;

        if (Dimensions >= 2)
            foreach (var s in Space.BasisSubspaces(2))
                err += s.SubspaceDimensions == 2 ? 0.0 : 1.0;

        stats.Add(err);
        PrintResults("Basis Subspaces Structure", stats);
    }

    public void RunSubspaceFromRowsColumnsEnumerableBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 2);

        for (var trial = 0; trial < Trials; trial++)
        {
            var matrix = _random.GetMathNetRealDenseMatrix(Dimensions, k);
            var err = 0.0;
            err += Space.SubspaceFromColumns(matrix.ToArray()).SubspaceDimensions == k ? 0.0 : 1.0;
            err += Space.SubspaceFromRows(matrix.Transpose().ToArray()).SubspaceDimensions == k ? 0.0 : 1.0;
            err += Space.Subspace(matrix.EnumerateColumns().ToList()).SubspaceDimensions == k ? 0.0 : 1.0;
            stats.Add(err);
        }

        PrintResults("Subspace From Rows/Columns/Enumerable", stats);
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>Empty dictionary, plus exact Plücker coordinates of random k-blades for k = 0…n.</summary>
    public void RunSubspaceFromDictionaryBenchmark()
    {
        var emptyStats = new DataStatistics(1);
        var sub = Space.Subspace(new Dictionary<IndexSet, double>());
        emptyStats.Add((sub.SubspaceDimensions == 0 ? 0.0 : 1.0) + Math.Abs(sub.Weight));
        PrintResults("Subspace From Empty Dictionary", emptyStats);

        var trials = Math.Min(Trials, 20 * (Dimensions + 1));
        var stats = new DataStatistics(trials);
        for (var trial = 0; trial < trials; trial++)
            stats.Add(Checks.BladeTermsError(Space, _random, trial % (Dimensions + 1)));

        PrintResults("Subspace From Blade Terms (Plücker coordinates reproduced, all grades)", stats);
    }


    // ============================================================
    // 17. Bivector / multivector
    // ============================================================

    /// <summary>
    /// Coefficient matrices of the bivector helpers: ZeroBivector = 0, BivectorFromOuterProduct(u, v) = u vᵀ − v uᵀ,
    /// BivectorFromSubspace(B) = w(a bᵀ − b aᵀ), BivectorFromSubspaceSum([B, B]) = 2·BivectorFromSubspace(B),
    /// plus the 2D/3D constructors' grades. All relative to the coefficient size.
    /// </summary>
    public void RunBivectorAndMultivectorBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var err = 0.0;

            err += Space.ZeroBivector().CoefficientsMatrix.FrobeniusNorm();

            var u = Space.RandomVector(_random).BasisMatrix.Column(0);
            var v = Space.RandomVector(_random).BasisMatrix.Column(0);

            var wedge = u.OuterProduct(v) - v.OuterProduct(u);
            var wedgeScale = Math.Max(wedge.FrobeniusNorm(), double.Epsilon);
            err += (Space.BivectorFromOuterProduct(u, v).CoefficientsMatrix - wedge).FrobeniusNorm() / wedgeScale;

            var sub = Space.BivectorSubspace(u, v);
            var a = sub.BasisMatrix.Column(0);
            var b = sub.BasisMatrix.Column(1);
            var expectedFromSubspace = sub.Weight * (a.OuterProduct(b) - b.OuterProduct(a));
            var subScale = Math.Max(expectedFromSubspace.FrobeniusNorm(), double.Epsilon);

            err += (Space.BivectorFromSubspace(sub).CoefficientsMatrix - expectedFromSubspace).FrobeniusNorm() / subScale;
            err += (Space.BivectorFromSubspaceSum([sub, sub]).CoefficientsMatrix - 2.0 * expectedFromSubspace).FrobeniusNorm() / subScale;

            if (Dimensions == 2)
                err += Space.BivectorSubspace2D(2.0).SubspaceDimensions == 2 ? 0.0 : 1.0;

            if (Dimensions == 3)
            {
                err += Space.BivectorSubspace3D(1.0, 2.0, 3.0).SubspaceDimensions == 2 ? 0.0 : 1.0;
                err += Space.Trivector3D(LinFloat64Trivector3D.Create(5.0)).SubspaceDimensions == 3 ? 0.0 : 1.0;
            }

            stats.Add(err);
        }

        PrintResults("Bivector & Multivector Construction (relative coefficient deviations)", stats);
    }


    // ============================================================
    // 18. Random generators & misc
    // ============================================================

    public void RunRandomGeneratorsBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var err = 0.0;
            err += Space.RandomScalar(_random).SubspaceDimensions == 0 ? 0.0 : 1.0;
            err += Space.RandomVector(_random).SubspaceDimensions == 1 ? 0.0 : 1.0;
            if (Dimensions >= 2)
                err += Space.RandomBivectorSubspace(_random).SubspaceDimensions == 2 ? 0.0 : 1.0;
            err += Space.RandomHyperplane(_random).SubspaceDimensions == Dimensions - 1 ? 0.0 : 1.0;
            var k = Math.Min(Dimensions, 3);
            err += Space.RandomSubspace(k, _random).SubspaceDimensions == k ? 0.0 : 1.0;
            stats.Add(err);
        }

        PrintResults("Random Generators", stats);
    }

    /// <summary>
    /// RandomBivectorIsometryGeneratorMatrix must be metric-skew (ML + LᵀM = 0, relative to ‖M‖₂‖L‖_F) and pass
    /// IsMetricSkewSymmetric; RandomOrthonormalMatrix(rng) must be a metric isometry (both are mapped from the base
    /// space by T⁻¹·(·)·T). An exception scores 10.
    /// </summary>
    public void RunRandomIsometryGeneratorsBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var L = Space.RandomBivectorIsometryGeneratorMatrix(_random);
                var ml = ReferenceMetric * L;

                var err = (ml + ml.Transpose()).FrobeniusNorm() / (MetricNorm * Math.Max(L.FrobeniusNorm(), double.Epsilon));
                err += Space.IsMetricSkewSymmetric(L) ? 0.0 : 1.0;

                var R = Space.RandomOrthonormalMatrix(_random);
                err += IsometryError(R);
                err += Space.IsIsometryMap(R) ? 0.0 : 1.0;

                stats.Add(err);
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("Random Isometry Generator / Orthonormal Matrix (metric-skew + isometry)", stats);
    }

    public void RunStorageKindBenchmark()
    {
        var stats = new DataStatistics(1);
        stats.Add(Space.MetricMatrixKind == QuadraticSpaceMetricMatrixKind.Symmetric ? 0.0 : 1.0);
        PrintResults("Storage Kind Is Symmetric", stats);
    }

    public void RunTolerancesValidityBenchmark()
    {
        var stats = new DataStatistics(1);
        var err = Space.Tolerances is null ? 1.0 : 0.0;
        if (Space.Tolerances is not null && !Space.Tolerances.IsValid()) err += 1.0;
        stats.Add(err);
        PrintResults("Tolerances Validity", stats);
    }

    public void RunVectorFromDoubleArrayBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var err = 0.0;
            var array = Enumerable.Range(0, Dimensions).Select(_ => _random.NextDouble()).ToArray();
            var sub = Space.Vector(array);
            var norm = Math.Sqrt(array.Sum(x => x * x));

            if (norm > Space.Tolerances.Zero)
            {
                err += sub.SubspaceDimensions == 1 ? 0.0 : 1.0;
                var normalized = RealVector.Build.DenseOfArray(array.Select(x => x / norm).ToArray());
                err += Math.Abs(sub.BasisMatrix.Column(0).DotProduct(normalized) - 1.0);
            }
            else err += sub.SubspaceDimensions == 0 ? 0.0 : 1.0;

            if (Dimensions >= 2)
            {
                var sub2 = Space.Vector(array.Take(Dimensions - 1).ToArray());
                err += sub2.SubspaceDimensions == 1 ? 0.0 : 1.0;
                err += Math.Abs(sub2.BasisMatrix.Column(0)[Dimensions - 1]);
            }

            err += Space.Vector().SubspaceDimensions == 0 ? 0.0 : 1.0;
            stats.Add(err);
        }

        PrintResults("Vector From Double Array", stats);
    }

    /// <summary>BasisSubspace(indices) for the distinct indices {0, n/2, n − 1}.</summary>
    public void RunBasisSubspaceParamsBenchmark()
    {
        var stats = new DataStatistics(1);
        var n = Dimensions;
        var indices = new[] { 0, n / 2, n - 1 }.Distinct().ToArray();

        var sub = Space.BasisSubspace(indices);
        var err = sub.SubspaceDimensions == indices.Length ? 0.0 : 1.0;

        if (sub.SubspaceDimensions == indices.Length)
        {
            var basis = sub.BasisMatrix;
            for (var r = 0; r < n; r++)
                for (var c = 0; c < indices.Length; c++)
                    err += Math.Abs(basis[r, c] - (r == indices[c] ? 1.0 : 0.0));
        }

        stats.Add(err);
        PrintResults("Basis Subspace From Indices", stats);
    }

    public void RunDerivedPropertiesBenchmark()
    {
        var stats = new DataStatistics(1);
        var err = 0.0;
        err += Space.IsNonEuclidean == !Space.IsEuclidean ? 0.0 : 1.0;
        err += Space.IsNonEuclideanDiagonal == (Space.IsDiagonal && !Space.IsEuclidean) ? 0.0 : 1.0;
        err += Space.IsNonDiagonal == !Space.IsDiagonal ? 0.0 : 1.0;
        stats.Add(err);
        PrintResults("Derived Boolean Properties", stats);
    }

    /// <summary>
    /// The named factories produce the documented metric matrices exactly (identity frame, unit scaling):
    /// Euclidean = I, SemiEuclidean(p, q) = diag(+1ᵖ, −1^q), Minkowski = diag(+1, …, +1, −1),
    /// Lorentzian = diag(+1, −1, …, −1), Galilean = diag(+1, …, +1, 0), Diagonal(d) = diag(d), and
    /// Sylvester(base, Q) = Q·diag(η)·Qᵀ; the tolerance overloads give the same metric.
    /// </summary>
    public void RunFactoryMethodsBenchmark()
    {
        var stats = new DataStatistics(1);
        var n = Dimensions;
        var err = 0.0;

        try
        {
            err += FactoryError(SylvesterQuadraticSpace.Euclidean(n), Enumerable.Repeat(1.0, n).ToArray());
            err += FactoryError(SylvesterQuadraticSpace.Euclidean(n, Space.Tolerances), Enumerable.Repeat(1.0, n).ToArray());

            var p = Math.Max(1, n / 2);
            err += FactoryError(SylvesterQuadraticSpace.SemiEuclidean(p, n - p), Enumerable.Range(0, n).Select(i => i < p ? 1.0 : -1.0).ToArray());

            err += FactoryError(SylvesterQuadraticSpace.Minkowski(n), Enumerable.Range(0, n).Select(i => i < n - 1 ? 1.0 : -1.0).ToArray());
            err += FactoryError(SylvesterQuadraticSpace.Minkowski(n, Space.Tolerances), Enumerable.Range(0, n).Select(i => i < n - 1 ? 1.0 : -1.0).ToArray());
            err += FactoryError(SylvesterQuadraticSpace.Lorentzian(n), Enumerable.Range(0, n).Select(i => i == 0 ? 1.0 : -1.0).ToArray());
            err += FactoryError(SylvesterQuadraticSpace.Galilean(n), Enumerable.Range(0, n).Select(i => i < n - 1 ? 1.0 : 0.0).ToArray());

            var diagonal = Enumerable.Range(0, n).Select(i => i % 3 == 2 ? 0.0 : i % 2 == 0 ? 1.0 : -1.0).ToArray();
            err += FactoryError(SylvesterQuadraticSpace.Diagonal(diagonal), diagonal);

            var minkowski = SylvesterQuadraticSpace.Minkowski(n);
            err += minkowski.IsMinkowski ? 0.0 : 1.0;
            err += SylvesterQuadraticSpace.Galilean(n).IsGalilean ? 0.0 : 1.0;
            err += SylvesterQuadraticSpace.Euclidean(n).IsEuclidean ? 0.0 : 1.0;

            var frame = _random.GetMathNetOrthogonalMatrix(n);
            var baseSpace = CanonicalQuadraticSpace.Minkowski(n);
            var rotated = SylvesterQuadraticSpace.Sylvester(baseSpace, frame);
            var expected = SylvesterAccuracyTestSpaces.SymmetricCongruence(frame, baseSpace.GetMetricMatrixDiagonal().ToArray());
            err += (rotated.MetricMatrix - expected).FrobeniusNorm() / expected.FrobeniusNorm();
        }
        catch
        {
            err += 10.0;
        }

        stats.Add(err);
        PrintResults("Factory Methods (exact metric matrices)", stats);
    }


    public void RunInputValidationContractsBenchmark()
    {
        var stats = new DataStatistics(1);

        try { stats.Add(Checks.InputValidationErrors(Space, Reference, _random)); }
        catch { stats.Add(100.0); }

        PrintResults("Input Validation Contracts (unmet expectations)", stats);
    }


    /// <summary>
    /// InnerProduct = Dot(u, M·v) with (M·v)ᵢ = Dot(M column i, v) on the stored metric: both products must follow the
    /// documented lane order bit for bit.
    /// </summary>
    public void RunKernelDeterminismBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var n = Dimensions;
        var metric = Space.MetricMatrix;
        var columns = metric.AsColumnMajorArray() ?? metric.ToColumnMajorArray();

        double[] ApplyMetric(double[] x)
        {
            var y = new double[n];
            for (var i = 0; i < n; i++)
                y[i] = Checks.LaneDot(columns.AsSpan(i * n, n), x);
            return y;
        }

        for (var trial = 0; trial < Trials; trial++)
            stats.Add(Checks.KernelDeterminismMismatches(Space, ApplyMetric, _random));

        PrintResults("Kernel Determinism (bit mismatches vs documented lane order)", stats);
    }


    public void RunStoragePathConsistencyBenchmark()
    {
        var mismatchStats = new DataStatistics(Trials);
        var deviationStats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var (mismatches, deviation) = Checks.StoragePathConsistency(Space, _random);
                mismatchStats.Add(mismatches);
                deviationStats.Add(deviation);
            }
            catch
            {
                mismatchStats.Add(10.0);
                deviationStats.Add(10.0);
            }
        }

        PrintResults("Storage Paths: dense vs sparse (bit mismatches)", mismatchStats);
        PrintResults("Storage Paths: generator C·M dense vs sparse (relative deviation)", deviationStats);
    }


    // ============================================================
    // Reference implementations (independent of the code under test)
    // ============================================================

    /// <summary>Random bivector with coefficients scaled by scale/‖M‖₂, so its generator C·M has norm ~scale.</summary>
    private SylvesterBivector ScaledRandomBivector(double scale)
        => Space.RandomBivector(_random) * (scale / MetricNorm);

    /// <summary>‖RᵀM_refR − M_ref‖_F / (‖M‖₂·max(1, ‖R‖_F²)): scale-aware isometry residual.</summary>
    private double IsometryError(Matrix<double> r)
    {
        var normSq = Math.Pow(r.FrobeniusNorm(), 2);
        return (r.TransposeThisAndMultiply(ReferenceMetric) * r - ReferenceMetric).FrobeniusNorm() / (MetricNorm * Math.Max(1.0, normSq));
    }

    /// <summary>exp(A) by scaling and squaring a Taylor series (‖A·2⁻ˢ‖₁ ≤ ½).</summary>
    private static Matrix<double> ReferenceExp(Matrix<double> a)
    {
        var n = a.RowCount;
        var norm = a.L1Norm();

        var squarings = norm > 0.5 ? (int)Math.Ceiling(Math.Log2(norm / 0.5)) : 0;
        var scaled = a / Math.Pow(2.0, squarings);

        Matrix<double> result = DenseMatrix.CreateIdentity(n);
        Matrix<double> term = DenseMatrix.CreateIdentity(n);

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

    /// <summary>H(w) = I − 2·w·(M_ref w)ᵀ/(wᵀM_ref w).</summary>
    private Matrix<double> ReferenceMetricReflection(RealVector w)
    {
        var mw = ReferenceMetric * w;
        return DenseMatrix.CreateIdentity(Dimensions) - (2.0 / w.DotProduct(mw)) * w.OuterProduct(mw);
    }

    /// <summary>H(n₀)·H(n₁)⋯H(n_{k−1}).</summary>
    private Matrix<double> ReferenceMetricReflectionProduct(Matrix<double> normals)
    {
        Matrix<double> result = DenseMatrix.CreateIdentity(Dimensions);
        for (var c = 0; c < normals.ColumnCount; c++)
            result *= ReferenceMetricReflection(normals.Column(c));
        return result;
    }

    /// <summary>
    /// Random vector with |wᵀMw| ≥ ratio·‖w‖·‖Mw‖ (scale-invariant; implies ‖H(w)‖₂ ≤ 1 + 2/ratio). Tries random
    /// vectors, then perturbed random eigenvectors, then a random non-radical eigenvector.
    /// </summary>
    private RealVector RandomNonNullNormal(double ratio)
    {
        bool IsAcceptable(RealVector w)
        {
            var mw = ReferenceMetric * w;
            return Math.Abs(w.DotProduct(mw)) >= ratio * w.L2Norm() * mw.L2Norm() && mw.L2Norm() > 0.0;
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

        return TestSpace.EigenVector(nonRadical[_random.Next(nonRadical.Length)]) * (_random.Next(2) == 0 ? 1.0 : -1.0);
    }

    /// <summary>Product of min(n, 3) reference reflections with |wᵀMw| ≥ ½‖w‖‖Mw‖ (‖H‖₂ ≤ 5 each).</summary>
    private Matrix<double> RandomMetricIsometry()
    {
        var count = Math.Min(Dimensions, 3);
        Matrix<double> result = DenseMatrix.CreateIdentity(Dimensions);

        for (var c = 0; c < count; c++)
            result *= ReferenceMetricReflection(RandomNonNullNormal(0.5));

        return result;
    }

    /// <summary>
    /// Positive-definite metrics only: R_M = L⁻¹·R_E·L with L = diag(√λ)·Qᵀ and R_E a random Euclidean rotation with
    /// det = +1. R_MᵀMR_M = LᵀR_EᵀR_E L = LᵀL = M and det R_M = 1.
    /// </summary>
    private Matrix<double> RandomProperMetricRotation()
    {
        var q = DenseMatrix.OfMatrix(_random.GetMathNetOrthogonalMatrix(Dimensions));
        if (q.Determinant() < 0.0)
            for (var r = 0; r < Dimensions; r++)
                q[r, 0] = -q[r, 0];

        var L = TestSpace.MetricSquareRootFactor();
        var lInverse = TestSpace.Frame * DenseMatrix.OfDiagonalArray(TestSpace.Eigenvalues.Select(x => 1.0 / Math.Sqrt(x)).ToArray());

        return lInverse * q * L;
    }

    /// <summary>Off-diagonal mass of WᵀM_refW relative to ‖M‖₂‖W‖_F².</summary>
    private double OffDiagonalGramError(Matrix<double> w)
    {
        var gram = w.TransposeThisAndMultiply(ReferenceMetric) * w;
        var offSq = 0.0;
        for (var j = 0; j < gram.ColumnCount; j++)
            for (var i = 0; i < gram.RowCount; i++)
                if (i != j) offSq += gram[i, j] * gram[i, j];

        return Math.Sqrt(offSq) / (MetricNorm * Math.Max(Math.Pow(w.FrobeniusNorm(), 2), double.Epsilon));
    }

    /// <summary>‖(I − P)·W‖_F / ‖W‖_F for the Euclidean projector P onto the original span.</summary>
    private static double SpanResidual(Matrix<double> projector, Matrix<double> w)
        => (w - projector * w).FrobeniusNorm() / Math.Max(w.FrobeniusNorm(), double.Epsilon);

    private double FactoryError(SylvesterQuadraticSpace space, double[] expectedDiagonal)
    {
        var expected = DenseMatrix.OfDiagonalArray(expectedDiagonal);
        var err = (space.MetricMatrix - expected).FrobeniusNorm();
        err += space.Dimensions == expectedDiagonal.Length ? 0.0 : 1.0;
        err += space.IsDiagonal ? 0.0 : 1.0;
        err += space.IsCanonical ? 0.0 : 1.0;
        return err;
    }

    /// <summary>Q·J·Qᵀ: 2×2 Jordan block at 0.5, then distinct eigenvalues 2, 3, …; Q random orthogonal.</summary>
    private Matrix<double> DefectiveMap()
    {
        var n = Dimensions;
        var j = new DenseMatrix(n, n);

        j[0, 0] = 0.5;
        if (n >= 2)
        {
            j[1, 1] = 0.5;
            j[0, 1] = 1.0;
        }

        for (var i = 2; i < n; i++)
            j[i, i] = i;

        var q = _random.GetMathNetOrthogonalMatrix(n);
        return q * j.TransposeAndMultiply(q);
    }

    private static int EigenspaceDimensionAt(Dictionary<System.Numerics.Complex, SylvesterSubspace> eigenspaces, double lambda)
    {
        var dimensions = 0;

        foreach (var (key, subspace) in eigenspaces)
            if (System.Numerics.Complex.Abs(key - lambda) <= 1e-6)
                dimensions += subspace.SubspaceDimensions;

        return dimensions;
    }

    /// <summary>
    /// Structural mismatches (empty result, trivial subspace, Σ dimensions ≠ n) plus, per subspace, the invariance
    /// residual ‖AB − B(B⁺AB)‖_F / (‖A‖_F‖B‖_F).
    /// </summary>
    private static double GeneralizedEigenspaceError(Matrix<double> a, Dictionary<System.Numerics.Complex, SylvesterSubspace> eigenspaces)
    {
        var n = a.RowCount;
        var aNorm = Math.Max(a.FrobeniusNorm(), double.Epsilon);

        var err = eigenspaces.Count == 0 ? 1.0 : 0.0;
        var totalDimensions = 0;

        foreach (var (_, subspace) in eigenspaces)
        {
            var k = subspace.SubspaceDimensions;
            if (k < 1)
            {
                err += 1.0;
                continue;
            }

            totalDimensions += k;

            var basis = subspace.BasisMatrix;
            var ab = a * basis;
            var residual = (ab - basis * (basis.PseudoInverse() * ab)).FrobeniusNorm();

            err += residual / (aNorm * basis.FrobeniusNorm());
        }

        err += totalDimensions == n ? 0.0 : 1.0;

        return err;
    }

    /// <summary>
    /// Structural mismatches (empty result, zero/trivial subspace, Σ dimensions &gt; n) plus, per subspace,
    /// ‖(A − λI)B‖_F/(‖A‖_F‖B‖_F) for real λ or ‖((A − σI)² + ω²I)B‖_F/(‖A‖_F²‖B‖_F) for σ ± iω.
    /// </summary>
    private static double StandardEigenspaceError(Matrix<double> a, Dictionary<System.Numerics.Complex, SylvesterSubspace> eigenspaces)
    {
        var n = a.RowCount;
        var aNorm = Math.Max(a.FrobeniusNorm(), double.Epsilon);
        var identity = DenseMatrix.CreateIdentity(n);

        var err = eigenspaces.Count == 0 ? 1.0 : 0.0;
        var totalDimensions = 0;

        foreach (var (lambda, subspace) in eigenspaces)
        {
            var k = subspace.SubspaceDimensions;
            if (subspace.IsZero() || k < 1)
            {
                err += 1.0;
                continue;
            }

            totalDimensions += k;

            var basis = subspace.BasisMatrix;
            var shifted = a - lambda.Real * identity;
            var shiftedBasis = shifted * basis;

            var residual = lambda.Imaginary == 0.0
                ? shiftedBasis.FrobeniusNorm() / aNorm
                : (shifted * shiftedBasis + lambda.Imaginary * lambda.Imaginary * basis).FrobeniusNorm() / (aNorm * aNorm);

            err += residual / basis.FrobeniusNorm();
        }

        err += totalDimensions <= n ? 0.0 : 1.0;

        return err;
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>
    /// The library's RandomSimilitude(rng, k, s) for k ∈ [1, rank M]: SᵀMS = s²M (relative to
    /// s²·max(1,‖R‖_F²)·‖M‖₂), the requested count and scale; an exception scores 10. A degenerate metric has
    /// at most rank(M) mutually orthogonal non-null normals, so k = rank(M) + 1 must be rejected with
    /// ArgumentOutOfRangeException (separate line). The old test drew k up to n, which cannot be satisfied for
    /// a degenerate metric.
    /// </summary>
    public void RunRandomSimilitudeBenchmark()
    {
        var rank = TestSpace.PositiveCount + TestSpace.NegativeCount;
        if (rank == 0) return;

        var stats = new DataStatistics(Trials);
        const double scale = 1.5;

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var k = _random.Next(1, rank + 1);
                var sim = Space.RandomSimilitude(_random, k, scale);
                var S = sim.GetSimilarityMatrix();
                var R = S / scale;

                var err = (S.TransposeThisAndMultiply(ReferenceMetric) * S - scale * scale * ReferenceMetric).FrobeniusNorm()
                          / (scale * scale * Math.Max(1.0, Math.Pow(R.FrobeniusNorm(), 2)) * MetricNorm);
                err += sim.Count == k ? 0.0 : 1.0;
                err += Math.Abs(sim.ScalingFactor - scale);

                stats.Add(err);
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("RandomSimilitude (SᵀMS = s²M, k ≤ rank M, relative; 10 = exception)", stats);

        if (rank < Dimensions)
        {
            var rejection = new DataStatistics(1);
            try
            {
                _ = Space.RandomSimilitude(_random, rank + 1, scale);
                rejection.Add(1.0);
            }
            catch (ArgumentOutOfRangeException) { rejection.Add(0.0); }
            catch { rejection.Add(1.0); }

            PrintResults("RandomSimilitude rejects k > rank M", rejection);
        }
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>
    /// SimilitudeFromBivector(B = w·a∧b, s) equals s·exp(C·M), C = w(a bᵀ − b aᵀ), for every signature including
    /// degenerate ones. u and v are unit vectors and the weight is 2/‖M‖₂, so w ≤ 2/‖M‖₂ and the rotation
    /// parameter h = ½·w·√|det G| ≤ 1 in every space. The old version passed raw random vectors, whose area
    /// (and with it w) grew with their length, so in ±1 metrics hyperbolic planes reached h ≈ 10–20, where any
    /// two-reflection representation is conditioned like cosh²h.
    /// Error = ‖R − s·exp(CM)‖_F/(s·max(1,‖exp(CM)‖_F)) + |ScalingFactor − s|
    /// </summary>
    public void RunSimilitudeFromBivectorBenchmark()
    {
        var stats = new DataStatistics(Trials);
        const double scale = 1.5;

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var u = _random.GetMathNetRealVector(Dimensions);
                var v = _random.GetMathNetRealVector(Dimensions);
                var sub = Space.BivectorSubspace(u / u.L2Norm(), v / v.L2Norm(), 2.0 / MetricNorm);

                var sim = Space.SimilitudeFromBivector(sub, scale);
                var R = sim.GetSimilarityMatrix();

                var a = sub.BasisMatrix.Column(0);
                var b = sub.BasisMatrix.Column(1);
                var C = sub.Weight * (a.OuterProduct(b) - b.OuterProduct(a));
                var exponential = ReferenceExp(C * ReferenceMetric);

                var err = (R - scale * exponential).FrobeniusNorm() / (scale * Math.Max(1.0, exponential.FrobeniusNorm()));
                err += Math.Abs(sim.ScalingFactor - scale);

                stats.Add(err);
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("Similitude From Bivector Subspace (‖R - s·exp(CM)‖)", stats);
    }


    public void RunPlaneExponentialBranchesBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
            stats.Add(Checks.PlaneExponentialBranchesError(Space, Reference, _random));

        PrintResults("Similitude From Bivector — every PlaneExponential branch (worst case per trial)", stats);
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
