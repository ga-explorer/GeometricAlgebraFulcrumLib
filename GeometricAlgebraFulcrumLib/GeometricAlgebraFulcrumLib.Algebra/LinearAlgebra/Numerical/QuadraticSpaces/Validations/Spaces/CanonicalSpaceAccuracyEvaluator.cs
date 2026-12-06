using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Basis;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.IndexSets;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;
using Checks = GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Spaces.QuadraticSpaceAccuracyChecks;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Spaces;

using RealVector = Vector<double>;

// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator

/// <summary>
/// Empirical accuracy evaluator for <c>CanonicalQuadraticSpace</c> across all canonical signatures
/// (Euclidean, anti-Euclidean, Minkowski, Lorentzian, Witt-ordered, Galilean, random indefinite,
/// degenerate, degenerate indefinite).
/// </summary>
public class CanonicalSpaceAccuracyEvaluator(
    CanonicalQuadraticSpace space,
    string spaceName,
    int trials = 1000,
    int seed = 42)
{
    public static void RunFullBenchmarks(int trials = 1000, int seed = 42, int minDimensions = 2, int maxDimensions = 11)
    {
        foreach (var (name, s) in GetSpaces(minDimensions, maxDimensions, seed))
            new CanonicalSpaceAccuracyEvaluator(s, name, trials, seed).RunFullBenchmark();
    }

    public static void RunFullBenchmarks(int[] dimensionsList, int trials = 1000, int seed = 42)
    {
        foreach (var n in dimensionsList)
            foreach (var (name, s) in GetSpaces(n, n, seed))
                new CanonicalSpaceAccuracyEvaluator(s, name, trials, seed).RunFullBenchmark();
    }


    private readonly Random _random = new Random(seed + space.Dimensions);

    public CanonicalQuadraticSpace Space { get; } = space;

    public string SpaceName { get; } = spaceName;

    public int Dimensions { get; } = space.Dimensions;

    public int Trials { get; } = trials;

    public double DisplayTolerance { get; set; } = 1e-7;


    /// <summary>The intended metric diag(η) with F = I (independent reference for every new check).</summary>
    private ReferenceMetricContext Reference
        => field ??= ReferenceMetricContext.FromDiagonalSigns(Space.MetricMatrixDiagonal.ToArray());


    public void RunFullBenchmark()
    {
        Console.WriteLine($"--- Accuracy Benchmark: CanonicalQuadraticSpace [{SpaceName}] (dim={Dimensions}, signature=({Reference.PositiveCount},{Reference.NegativeCount},{Reference.RadicalCount})) over {Trials} trials ---");

        // 1. Metric properties
        RunMetricPropertiesBenchmark();
        RunMetricMatrixDiagonalBenchmark();
        RunMetricMatrixInverseBenchmark();
        RunMetricMatrixDeterminantBenchmark();

        // 2. Inner product / norm / distance
        RunInnerProductFormulaBenchmark();
        RunNormSquaredBenchmark();
        RunDistanceSquaredBenchmark();
        RunDistanceNormRelationBenchmark();
        RunNullVectorDetectionBenchmark();

        // 3. Basis and subspace construction
        RunBasisVectorBenchmark();
        RunBasisColumnVectorsBenchmark();
        RunConcatenateBasesBenchmark();

        // 4. Metric-weighted ops
        RunMetricWeightedVectorBenchmark();
        RunMetricWeightedColumnsBenchmark();
        RunMetricGramMatrixBenchmark();
        RunReciprocalFrameBenchmark();

        // 5. Orthogonality and alignment
        RunMetricOrthonormalityBenchmark();
        RunAlignBasesBenchmark();

        // 6. Isometry and similarity
        RunIsometryMapBenchmark();
        RunIsometryMapRejectionBenchmark();
        RunAntiIsometryMapBenchmark();
        RunAntiIsometryMapRobustnessBenchmark();
        RunSimilarityMapRatioBenchmark();
        RunSimilarityMapRatioRobustnessBenchmark();
        RunEstimateSimilarityScaleBenchmark();
        RunExpImageDecisionBenchmark();

        // 7. Optimal rotations / isometries
        RunOptimalFrameRotationBenchmark();
        RunOptimalSubspaceRotationBenchmark();
        RunOptimalFrameRotationViaNewtonBenchmark();
        RunOptimalFrameMapsBenchmark();

        // 8. Subspace creation
        RunScalarAndPseudoscalarBenchmark();
        RunSubspaceAndVectorBenchmark();
        RunHyperplaneFromEuclideanNormalBenchmark();
        RunBivectorSubspaceFromMatrixBenchmark();

        // 9. Similitude methods
        RunSimilitudeFromBivectorMatrixBenchmark();
        RunSimilitudeFromIsometryMatrixBenchmark();
        RunIsometryFactorizationStressBenchmark();
        RunSimilitudeFromSimilarityMatrixBenchmark();
        RunSimilitudeFromBivectorBenchmark();
        RunPlaneExponentialBranchesBenchmark();
        RunIdentitySimilitudeBenchmark();

        // 10. Rotor roundtrips and generator conversion
        RunBivectorFromRotorMatrixRoundtripBenchmark();
        RunBivectorFromRotorSimilitudeBenchmark();
        RunBivectorGeneratorConversionBenchmark();

        // 11. Eigenspaces
        RunStandardEigenspacesBenchmark();
        RunInvariantEigenspacesBenchmark();
        RunGeneralizedEigenspacesBenchmark();

        // 12. Coordinate transform
        RunMetricCoordinateTransformBenchmark();

        // 13. Export robustness
        RunGaTextAndLaTeXBenchmark();

        // 14. Base space properties
        RunValidityAndMatrixItemsBenchmark();
        RunMetricMatrixAccessorConsistencyBenchmark();
        RunInversePseudoscalarWeightBenchmark();
        RunSameMetricBenchmark();
        RunSimilarityMapDetectionBenchmark();

        // 15. Utility subspaces
        RunZeroSubspacesBenchmark();
        RunBasisSubspacesBenchmark();
        RunSubspaceFromRowsColumnsEnumerableBenchmark();
        RunSubspaceFromDictionaryBenchmark();

        // 16. Bivector / multivector
        RunBivectorAndMultivectorBenchmark();

        // 17. Random generators & misc
        RunRandomGeneratorsBenchmark();
        RunRandomGeneratorContractsBenchmark();
        RunStorageKindBenchmark();
        RunTolerancesValidityBenchmark();
        RunVectorFromDoubleArrayBenchmark();
        RunBasisSubspaceParamsBenchmark();
        RunSimilitudeWithNormalsBenchmark();
        RunDerivedPropertiesBenchmark();
        RunSameMetricDifferentMetricsBenchmark();

        // 18. Contracts, determinism, representation consistency
        RunInputValidationContractsBenchmark();
        RunKernelDeterminismBenchmark();
        RunStoragePathConsistencyBenchmark();
        RunRepresentationConsistencyBenchmark();
    }


    // ============================================================
    // 1. Metric properties
    // ============================================================

    /// <summary>
    /// Verifies the classification flags against the metric diagonal. Besides the original checks this
    /// covers IsNegativeDefinite, IsDefinite (positive or negative definite — the constructor fix), and
    /// IsPseudoEuclidean (no radical), plus MetricRank and MetricEntryScale.
    /// Error = number of mismatches + |MetricEntryScale - expected|
    /// </summary>
    public void RunMetricPropertiesBenchmark()
    {
        var stats = new DataStatistics(1);
        var diag = Space.MetricMatrixDiagonal;
        var tol = Space.Tolerances;
        var err = 0.0;

        if (!Space.IsDiagonal) err += 1.0;
        err += Space.IsEuclidean == diag.All(x => Math.Abs(x - 1.0) < tol.Equivalence) ? 0.0 : 1.0;

        if (Dimensions >= 2)
        {
            var minkowski = diag.Take(Dimensions - 1).All(x => Math.Abs(x - 1.0) < tol.Equivalence)
                          && Math.Abs(diag[Dimensions - 1] + 1.0) < tol.Equivalence;
            err += Space.IsMinkowski == minkowski ? 0.0 : 1.0;

            var galilean = diag.Take(Dimensions - 1).All(x => Math.Abs(x - 1.0) < tol.Equivalence)
                         && Math.Abs(diag[Dimensions - 1]) < tol.Equivalence;
            err += Space.IsGalilean == galilean ? 0.0 : 1.0;
        }

        var allPositive = diag.All(x => x > tol.Zero);
        var allNegative = diag.All(x => x < -tol.Zero);
        var rank = diag.Count(x => Math.Abs(x) > tol.Zero);

        err += Space.IsPositiveDefinite == allPositive ? 0.0 : 1.0;
        err += Space.IsNegativeDefinite == allNegative ? 0.0 : 1.0;
        err += Space.IsDefinite == (allPositive || allNegative) ? 0.0 : 1.0;
        err += Space.IsPseudoEuclidean == (rank == Dimensions) ? 0.0 : 1.0;
        err += Space.MetricRank == rank ? 0.0 : 1.0;
        err += Math.Abs(Space.MetricEntryScale - (rank > 0 ? 1.0 : 0.0));

        var det = Space.MetricMatrixDeterminant.Value;
        err += Space.IsDegenerate == (Math.Abs(det) < tol.Rank) ? 0.0 : 1.0;

        err += Space.IsNonEuclidean == !Space.IsEuclidean ? 0.0 : 1.0;
        err += Space.IsNonEuclideanDiagonal == (Space.IsDiagonal && !Space.IsEuclidean) ? 0.0 : 1.0;
        err += Space.IsNonDiagonal == false ? 0.0 : 1.0;

        stats.Add(err);
        PrintResults("Metric Properties Consistency", stats);
    }

    /// <summary>
    /// Non-degenerate: M·M⁻¹ = I. Degenerate: MetricMatrixInverse is documented as the Moore–Penrose
    /// pseudo-inverse (MetricRank relies on it), so the four Penrose conditions are checked instead of
    /// only "does not throw". Error = Frobenius residuals
    /// </summary>
    public void RunMetricMatrixInverseBenchmark()
    {
        var stats = new DataStatistics(1);
        var M = Space.MetricMatrix;
        var P = Space.MetricMatrixInverse;
        var err = 0.0;

        if (!Space.IsDegenerate)
        {
            err += (M * P - DenseMatrix.CreateIdentity(Dimensions)).FrobeniusNorm();
        }
        else
        {
            var mp = M * P;
            var pm = P * M;
            err += (mp * M - M).FrobeniusNorm();
            err += (pm * P - P).FrobeniusNorm();
            err += (mp - mp.Transpose()).FrobeniusNorm();
            err += (pm - pm.Transpose()).FrobeniusNorm();
        }

        stats.Add(err);
        PrintResults("Metric Matrix Inverse (inverse / Penrose conditions)", stats);
    }

    /// <summary>
    /// Verifies the cached determinant data. LogOfAbs is now checked against log|det| for every
    /// non-singular metric (the old test skipped it whenever det = −1, e.g. Minkowski).
    /// </summary>
    public void RunMetricMatrixDeterminantBenchmark()
    {
        var stats = new DataStatistics(1);
        var detData = Space.MetricMatrixDeterminant;
        var expected = Space.MetricMatrix.Determinant();
        var err = Math.Abs(detData.Value - expected);

        if (Math.Abs(expected) > Space.Tolerances.Zero)
        {
            err += Math.Abs(detData.ValueInverse - 1.0 / expected);
            err += Math.Abs(detData.LogOfAbs - Math.Log(Math.Abs(expected)));
        }
        else if (!double.IsInfinity(detData.ValueInverse))
        {
            err += 1.0;
        }

        stats.Add(err);
        PrintResults("Metric Determinant Data", stats);
    }

    // ============================================================
    // 2. Inner product / norm / distance
    // ============================================================

    /// <summary>
    /// Verifies IsNullVector against its documented contract, null ⇔ ‖v‖² ≤ Zero² or
    /// |⟨v,v⟩| ≤ Equivalence·max|Mᵢⱼ|·‖v‖², on inputs whose answer is known: the zero vector, a vector of
    /// norm Zero/2 (null), a non-radical basis vector of norm 2·Zero (not null), every radical basis
    /// vector (null), a light-like vector e_p + e_q (null), an off-cone vector e_p + 1.01·e_q (not null),
    /// and a random vector. The old version expected |⟨v,v⟩| &lt; Zero (a different rule) and never
    /// exercised light-like vectors. Error = number of wrong decisions per trial
    /// </summary>
    public void RunNullVectorDetectionBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var diag = Space.MetricMatrixDiagonal;
        var zeroTolerance = Space.Tolerances.Zero;
        var equivalence = Space.Tolerances.Equivalence;

        var positiveIndex = -1;
        var negativeIndex = -1;
        var nonRadicalIndex = -1;
        var radicalIndices = new List<int>();

        for (var i = 0; i < Dimensions; i++)
        {
            var d = diag[i];
            if (d > 0.0 && positiveIndex < 0) positiveIndex = i;
            if (d < 0.0 && negativeIndex < 0) negativeIndex = i;
            if (d != 0.0 && nonRadicalIndex < 0) nonRadicalIndex = i;
            if (d == 0.0) radicalIndices.Add(i);
        }

        for (var trial = 0; trial < Trials; trial++)
        {
            var mismatches = 0.0;

            mismatches += Space.IsNullVector(RealVector.Build.Dense(Dimensions)) ? 0.0 : 1.0;

            var v = _random.GetMathNetRealVector(Dimensions);
            mismatches += Space.IsNullVector(v / v.L2Norm() * (0.5 * zeroTolerance)) ? 0.0 : 1.0;

            if (nonRadicalIndex >= 0)
            {
                var tiny = RealVector.Build.Dense(Dimensions);
                tiny[nonRadicalIndex] = 2.0 * zeroTolerance;
                mismatches += Space.IsNullVector(tiny) ? 1.0 : 0.0;
            }

            foreach (var r in radicalIndices)
                mismatches += Space.IsNullVector(Space.BasisVector(r)) ? 0.0 : 1.0;

            if (positiveIndex >= 0 && negativeIndex >= 0)
            {
                var lightLike = RealVector.Build.Dense(Dimensions);
                lightLike[positiveIndex] = 1.0;
                lightLike[negativeIndex] = 1.0;
                mismatches += Space.IsNullVector(lightLike) ? 0.0 : 1.0;

                var offCone = RealVector.Build.Dense(Dimensions);
                offCone[positiveIndex] = 1.0;
                offCone[negativeIndex] = 1.01;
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
    // 5. Orthogonality and alignment
    // ============================================================

    /// <summary>
    /// Verifies AlignBases on metric-orthonormal frames related by an exact rotor (target = R·source).
    /// The second tuple item is reflection normals only on the Euclidean path; on every other path it is
    /// the isometry matrix itself (QuadraticSpaceBase.AlignBases). The old test fed that matrix to
    /// CanonicalSimilitude as if its columns were normals — any such product is an isometry, so the check
    /// could not fail, and the null-normal exceptions it worked around came from that misreading.
    /// Error = ‖TᵀMT - M‖_F/max(1,‖T‖²) + ‖aligned - target‖_F/‖target‖_F + ‖T·source - aligned‖_F/‖target‖_F
    /// (+1 per shape mismatch; 10 if an exception is thrown)
    /// </summary>
    public void RunAlignBasesBenchmark()
    {
        if (!Space.IsPseudoEuclidean) return;
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 3);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var source = (Space.RandomBivector(_random) * 1.5).ExpAsMatrix().SubMatrix(0, Dimensions, 0, k);
                var target = (Space.RandomBivector(_random) * 0.1).ExpAsMatrix() * source;

                var (aligned, map) = Space.AlignBases(source, target);

                var err = 0.0;
                if (aligned.RowCount != Dimensions) err += 1.0;
                if (aligned.ColumnCount != k) err += 1.0;
                if (map.RowCount != Dimensions) err += 1.0;

                var T = Space.IsEuclidean
                    ? new CanonicalSimilitude(Space, map, 1.0).GetSimilarityMatrix()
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
    // 6. Isometry / similarity checks
    // ============================================================

    /// <summary>
    /// Verifies GetSimilarityMapRatio on S = scale·Q, Q a random metric isometry (a product of metric
    /// reflections, built independently of the library). scale·I cannot detect transposition or
    /// off-diagonal bugs. Error = residual/(scale²·max(1,‖Q‖²)) + |sigma - scale²|/scale²
    /// </summary>
    public void RunSimilarityMapRatioBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var scale = 1.0 + _random.NextDouble();
            var scaleSquared = scale * scale;
            var Q = RandomMetricIsometry();
            var qNormSq = Math.Max(1.0, Math.Pow(Q.FrobeniusNorm(), 2));

            var residual = Space.GetSimilarityMapRatio(scale * Q, out var sigma);
            stats.Add(residual / (scaleSquared * qNormSq) + Math.Abs(sigma - scaleSquared) / scaleSquared);
        }

        PrintResults("Similarity Map Ratio (relative residual + |σ-scale²|/scale²)", stats);
    }

    /// <summary>
    /// Verifies EstimateSimilarityScale (returns s — see its BEHAVIOUR CHANGE note; the old test expected s²)
    /// and EstimateSimilarityScaleSquared (returns s²) on S = scale·Q, Q a random metric isometry. Valid
    /// for degenerate metrics too: s² = tr(M⁺·s²M)/rank(M).
    /// Error = |est - scale|/scale + |estSq - scale²|/scale²
    /// </summary>
    public void RunEstimateSimilarityScaleBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var scale = 1.0 + _random.NextDouble();
            var scaleSquared = scale * scale;
            var S = scale * RandomMetricIsometry();

            var estimate = Space.EstimateSimilarityScale(S);
            var estimateSquared = Space.EstimateSimilarityScaleSquared(S);

            stats.Add(
                Math.Abs(estimate - scale) / scale +
                Math.Abs(estimateSquared - scaleSquared) / scaleSquared
            );
        }

        PrintResults("Estimate Similarity Scale (|s-est|/s + |s²-est²|/s²)", stats);
    }


    // ============================================================
    // 7. Optimal rotation
    // ============================================================

    /// <summary>
    /// Positive-definite (= Euclidean for canonical metrics): GetOptimalFrameRotationMatrix must recover an
    /// exact rotation between A and B = Q·A. Q is an independent random proper rotation (it used to come
    /// from the method under test). Separately: the rate of det(R) ≤ 0.
    /// </summary>
    public void RunOptimalFrameRotationBenchmark()
    {
        if (!Space.IsPositiveDefinite) return;
        var stats = new DataStatistics(Trials);
        var properStats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 5);

        for (var trial = 0; trial < Trials; trial++)
        {
            var A = _random.GetMathNetRealDenseMatrix(Dimensions, k);
            var B = RandomProperRotation() * A;

            var R = Space.GetOptimalFrameRotationMatrix(A, B);

            var err = IsometryError(R);
            err += (R * A - B).FrobeniusNorm() / Math.Max(1.0, B.FrobeniusNorm());

            stats.Add(err);
            properStats.Add(R.Determinant() > 0.0 ? 0.0 : 1.0);
        }

        PrintResults("Optimal Frame Rotation (isometry + reconstruction error)", stats);
        PrintResults("Optimal Frame Rotation (improper result rate, det ≤ 0)", properStats);
    }

    /// <summary>
    /// Positive-definite: GetOptimalSubspaceRotationMatrix must be an isometry mapping span(A) onto span(B).
    /// Error = isometry error + ‖(I - P_B)·R·A‖_F/‖A‖_F; separately, the rate of det(R) ≤ 0.
    /// </summary>
    public void RunOptimalSubspaceRotationBenchmark()
    {
        if (!Space.IsPositiveDefinite) return;
        var stats = new DataStatistics(Trials);
        var properStats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 3);

        for (var trial = 0; trial < Trials; trial++)
        {
            var A = _random.GetMathNetRealDenseMatrix(Dimensions, k);
            var B = _random.GetMathNetRealDenseMatrix(Dimensions, k);

            var R = Space.GetOptimalSubspaceRotationMatrix(A, B);

            var RA = R * A;
            var spanErr = (RA - B * (B.PseudoInverse() * RA)).FrobeniusNorm() / A.FrobeniusNorm();

            stats.Add(IsometryError(R) + spanErr);
            properStats.Add(R.Determinant() > 0.0 ? 0.0 : 1.0);
        }

        PrintResults("Optimal Subspace Rotation (isometry + span-mapping error)", stats);
        PrintResults("Optimal Subspace Rotation (improper result rate, det ≤ 0)", properStats);
    }

    /// <summary>
    /// GetOptimalFrameRotationMatrixViaNewton for every non-degenerate signature (it is the path
    /// GetOptimalFrameRotationMatrix takes for indefinite metrics, which was never tested):
    /// exactly related frames B = R·A (R = exp of a small bivector, a proper rotation) must be
    /// reconstructed; for Euclidean metrics unrelated frames must also give an isometry.
    /// Error = isometry errors + ‖R·A - B‖_F/max(1,‖B‖_F); separately, the rate of det ≤ 0.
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
                var B2 = (Space.RandomBivector(_random) * 0.1).ExpAsMatrix() * A2;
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


    // ============================================================
    // 9. Similitude methods
    // ============================================================

    /// <summary>
    /// Verifies SimilitudeFromBivector(B = w·a∧b, s) equals s·exp(C·M), C = w(a bᵀ − b aᵀ) (the convention
    /// documented on QuadraticSpace.SimilitudeFromBivector), for every signature including degenerate ones.
    /// Error = ‖R - s·exp(CM)‖_F/(s·max(1,‖exp(CM)‖_F)) + |ScalingFactor - s|
    /// </summary>
    public void RunSimilitudeFromBivectorBenchmark()
    {
        var stats = new DataStatistics(Trials);
        const double scale = 1.5;

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var u = Space.RandomVector(_random);
                var v = Space.RandomVector(_random);
                var sub = Space.BivectorSubspace(u.BasisMatrix.Column(0), v.BasisMatrix.Column(0), 2.0);

                var sim = Space.SimilitudeFromBivector(sub, scale);
                var R = sim.GetSimilarityMatrix();

                var a = sub.BasisMatrix.Column(0);
                var b = sub.BasisMatrix.Column(1);
                var C = sub.Weight * (a.OuterProduct(b) - b.OuterProduct(a));
                var exponential = ReferenceExp(C * Space.MetricMatrix);

                var err = (R - scale * exponential).FrobeniusNorm() / (scale * Math.Max(1.0, exponential.FrobeniusNorm()));
                err += Math.Abs(sim.ScalingFactor - scale);

                stats.Add(err);
            }
            catch
            {
                stats.Add(10.0);
            }
        }

        PrintResults("Similitude From Bivector Subspace (‖R - s·exp(CM)‖)", stats);
    }


    // ============================================================
    // 11. Eigenspaces
    // ============================================================

    /// <summary>
    /// GetStandardEigenspaces. Random maps: non-trivial subspaces satisfying (A − λI)B = 0 (real λ) or
    /// ((A − σI)² + ω²I)B = 0 (pair σ ± iω), Σ dimensions ≤ n. Defective map (2×2 Jordan block at 0.5): the
    /// eigenspace of 0.5 must be 1-dimensional — random maps cannot tell standard from generalized.
    /// Error = structural mismatches + relative eigen-residuals (10 if an exception is thrown)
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

    /// <summary>
    /// GetInvariantEigenspaces (the old version called GetGeneralizedEigenspaces, duplicating the next
    /// benchmark). Same checks as the generalized benchmark.
    /// </summary>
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

    /// <summary>
    /// GetGeneralizedEigenspaces. Random maps: non-trivial A-invariant subspaces (‖AB − B·B⁺AB‖ ≈ 0) whose
    /// dimensions sum to exactly n. Defective map: the generalized eigenspace of 0.5 is 2-dimensional.
    /// </summary>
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
    // 16. Bivector / multivector
    // ============================================================

    /// <summary>
    /// Verifies the bivector helpers' coefficient matrices (constructors never return null, so the old
    /// null checks could not fail): ZeroBivector = 0, BivectorFromOuterProduct(u, v) = u vᵀ − v uᵀ,
    /// BivectorFromSubspace(B) = w(a bᵀ − b aᵀ), BivectorFromSubspaceSum([B, B]) = 2·BivectorFromSubspace(B),
    /// plus the 2D/3D constructors' grades.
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
            err += (Space.BivectorFromOuterProduct(u, v).CoefficientsMatrix - wedge).FrobeniusNorm();

            var sub = Space.BivectorSubspace(u, v);
            var a = sub.BasisMatrix.Column(0);
            var b = sub.BasisMatrix.Column(1);
            var expectedFromSubspace = sub.Weight * (a.OuterProduct(b) - b.OuterProduct(a));

            err += (Space.BivectorFromSubspace(sub).CoefficientsMatrix - expectedFromSubspace).FrobeniusNorm();
            err += (Space.BivectorFromSubspaceSum([sub, sub]).CoefficientsMatrix - 2.0 * expectedFromSubspace).FrobeniusNorm();

            if (Dimensions == 2)
                err += Space.BivectorSubspace2D(2.0).SubspaceDimensions == 2 ? 0.0 : 1.0;

            if (Dimensions == 3)
            {
                err += Space.BivectorSubspace3D(1.0, 2.0, 3.0).SubspaceDimensions == 2 ? 0.0 : 1.0;
                err += Space.Trivector3D(LinFloat64Trivector3D.Create(5.0)).SubspaceDimensions == 3 ? 0.0 : 1.0;
            }

            stats.Add(err);
        }

        PrintResults("Bivector & Multivector Construction (coefficient deviations)", stats);
    }


    // ============================================================
    // 17. Random generators & misc
    // ============================================================

    /// <summary>
    /// Verifies BasisSubspace(indices). The indices {0, n/2, n−1} (distinct) are always inside the space;
    /// the old {0, 2, 3} silently skipped the check for n ≤ 3 and reported zero error.
    /// </summary>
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


    // ============================================================
    // Reference implementations (independent of the code under test)
    // ============================================================

    /// <summary>‖RᵀMR − M‖_F / max(1, ‖R‖_F²): scale-aware isometry residual (boosts have large entries).</summary>
    private double IsometryError(Matrix<double> r)
    {
        var M = Space.MetricMatrix;
        var normSq = Math.Pow(r.FrobeniusNorm(), 2);
        return (r.TransposeThisAndMultiply(M) * r - M).FrobeniusNorm() / Math.Max(1.0, normSq);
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

    /// <summary>H(w) = I − 2·w·(Mw)ᵀ/(wᵀMw); HᵀMH = M for any non-null w, including degenerate metrics.</summary>
    private Matrix<double> ReferenceMetricReflection(RealVector w)
    {
        var mw = Space.MetricMatrix * w;
        var q = w.DotProduct(mw);
        return DenseMatrix.CreateIdentity(Dimensions) - (2.0 / q) * w.OuterProduct(mw);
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
    /// Random vector with |wᵀMw| ≥ ratio·‖w‖² (resampled); falls back to the first non-radical basis vector.
    /// </summary>
    private RealVector RandomNonNullNormal(double conditioningRatio)
    {
        for (var attempt = 0; attempt < 1000; attempt++)
        {
            var w = _random.GetMathNetRealVector(Dimensions);
            var euclideanSq = w.DotProduct(w);
            if (euclideanSq > 0.0 && Math.Abs(Space.NormSquared(w)) >= conditioningRatio * euclideanSq)
                return w;
        }

        for (var i = 0; i < Dimensions; i++)
            if (Space.MetricMatrixDiagonalItem(i) != 0.0)
                return RealVector.Build.DenseOfVector(Space.BasisVector(i));

        throw new InvalidOperationException("The metric has no non-null direction.");
    }

    /// <summary>
    /// Random metric isometry: product of min(n, 3) metric reflections with well-conditioned normals
    /// (|wᵀMw| ≥ ½‖w‖², so each factor has ‖H‖₂ ≤ 5). Independent of the library's similitude code.
    /// </summary>
    private Matrix<double> RandomMetricIsometry()
    {
        var count = Math.Min(Dimensions, 3);
        Matrix<double> result = DenseMatrix.CreateIdentity(Dimensions);

        for (var c = 0; c < count; c++)
            result *= ReferenceMetricReflection(RandomNonNullNormal(0.5));

        return result;
    }

    /// <summary>Random Euclidean rotation with det = +1 (used only on the positive-definite path).</summary>
    private Matrix<double> RandomProperRotation()
    {
        var q = DenseMatrix.OfMatrix(_random.GetMathNetOrthogonalMatrix(Dimensions));

        if (q.Determinant() < 0.0)
            for (var r = 0; r < Dimensions; r++)
                q[r, 0] = -q[r, 0];

        return q;
    }

    /// <summary>
    /// Q·J·Qᵀ: 2×2 Jordan block at 0.5, then distinct eigenvalues 2, 3, …; Q random orthogonal.
    /// Algebraic multiplicity of 0.5 is 2, geometric multiplicity 1.
    /// </summary>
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

    private static int EigenspaceDimensionAt(Dictionary<System.Numerics.Complex, CanonicalSubspace> eigenspaces, double lambda)
    {
        var dimensions = 0;

        foreach (var (key, subspace) in eigenspaces)
            if (System.Numerics.Complex.Abs(key - lambda) <= 1e-6)
                dimensions += subspace.SubspaceDimensions;

        return dimensions;
    }

    /// <summary>
    /// Structural mismatches (empty result, trivial subspace, Σ dimensions ≠ n) plus, per subspace, the
    /// invariance residual ‖AB − B(B⁺AB)‖_F / (‖A‖_F‖B‖_F). Independent of whether B is Euclidean- or
    /// metric-orthonormal.
    /// </summary>
    private static double GeneralizedEigenspaceError(Matrix<double> a, Dictionary<System.Numerics.Complex, CanonicalSubspace> eigenspaces)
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
    private static double StandardEigenspaceError(Matrix<double> a, Dictionary<System.Numerics.Complex, CanonicalSubspace> eigenspaces)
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

    // ============================================================
    // 1. Metric properties
    // ============================================================
    public void RunMetricMatrixDiagonalBenchmark()
    {
        var stats = new DataStatistics(1);
        var M = Space.MetricMatrix;
        var diag = Space.MetricMatrixDiagonal;
        var err = 0.0;

        if (M.RowCount != Dimensions || M.ColumnCount != Dimensions) err += 1.0;
        for (var i = 0; i < Dimensions; i++)
            for (var j = 0; j < Dimensions; j++)
            {
                var expected = i == j ? diag[i] : 0.0;
                err += Math.Abs(M[i, j] - expected);
            }
        stats.Add(err);
        PrintResults("Metric Matrix Diagonal Structure", stats);
    }


    // ============================================================
    // 2. Inner product / norm / distance
    // ============================================================
    public void RunInnerProductFormulaBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var diag = Space.MetricMatrixDiagonal;

        for (var trial = 0; trial < Trials; trial++)
        {
            var u = _random.GetMathNetRealVector(Dimensions);
            var v = _random.GetMathNetRealVector(Dimensions);
            var expected = 0.0;
            for (var i = 0; i < Dimensions; i++)
                expected += u[i] * v[i] * diag[i];
            stats.Add(Math.Abs(Space.InnerProduct(u, v) - expected));
        }
        PrintResults("Inner Product Formula", stats);
    }

    public void RunNormSquaredBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            var v = _random.GetMathNetRealVector(Dimensions);
            stats.Add(Math.Abs(Space.NormSquared(v) - Space.InnerProduct(v, v)));
        }
        PrintResults("Norm Squared Consistency", stats);
    }

    public void RunDistanceSquaredBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            var u = _random.GetMathNetRealVector(Dimensions);
            var v = _random.GetMathNetRealVector(Dimensions);
            var diff = u - v;
            stats.Add(Math.Abs(Space.DistanceSquared(u, v) - Space.InnerProduct(diff, diff)));
        }
        PrintResults("Distance Squared Formula", stats);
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
            var totalCols = 0;
            for (var k = 1; k <= Math.Min(Dimensions, 4); k++)
            {
                var basis = _random.GetMathNetOrthogonalMatrix(Dimensions, k);
                subs.Add(Space.Subspace(basis, 1.0, true));
                totalCols += k;
            }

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
    // 4. Metric-weighted ops
    // ============================================================
    public void RunMetricWeightedVectorBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            var v = _random.GetMathNetRealVector(Dimensions);
            stats.Add((Space.GetMetricWeightedVector(v) - Space.MetricMatrix * v).L2Norm());
        }
        PrintResults("Metric-Weighted Vector", stats);
    }

    public void RunMetricWeightedColumnsBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var cols = Math.Min(Dimensions, 5);
        for (var trial = 0; trial < Trials; trial++)
        {
            var B = _random.GetMathNetRealDenseMatrix(Dimensions, cols);
            stats.Add((Space.GetMetricWeightedColumnVectors(B) - Space.MetricMatrix * B).FrobeniusNorm());
        }
        PrintResults("Metric-Weighted Columns", stats);
    }

    public void RunMetricGramMatrixBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var cols = Math.Min(Dimensions, 4);
        for (var trial = 0; trial < Trials; trial++)
        {
            var B = _random.GetMathNetRealDenseMatrix(Dimensions, cols);
            var expected = B.TransposeThisAndMultiply(Space.MetricMatrix) * B;
            stats.Add((Space.GetMetricGramMatrix(B) - expected).FrobeniusNorm());
        }
        PrintResults("Metric Gram Matrix", stats);
    }

    public void RunReciprocalFrameBenchmark()
    {
        if (Space.IsDegenerate) return;
        var stats = new DataStatistics(Trials);
        var cols = Math.Min(Dimensions, 4);
        for (var trial = 0; trial < Trials; trial++)
        {
            var A = _random.GetMathNetRealDenseMatrix(Dimensions, cols);
            var Arec = Space.GetReciprocalFrame(A);
            var check = A.TransposeThisAndMultiply(Space.MetricMatrix) * Arec;
            stats.Add((check - DenseMatrix.CreateIdentity(cols)).FrobeniusNorm());
        }
        PrintResults("Reciprocal Frame", stats);
    }


    // ============================================================
    // 6. Isometry / similarity checks
    // ============================================================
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


    // ============================================================
    // 8. Subspace creation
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
                err += Math.Abs(normal.DotProduct(basis.Column(c)));
            err += Math.Abs(hyper.Weight - 2.0 * normal.L2Norm());
            stats.Add(err);
        }
        PrintResults("Hyperplane From Euclidean Normal", stats);
    }

    public void RunBivectorSubspaceFromMatrixBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            var biv = Space.RandomBivectorSubspace(_random);
            var sub = Space.BivectorSubspaceFromMatrix(biv.GetBivectorMatrix());

            var err = sub.SubspaceDimensions == 2 ? 0.0 : 1.0;
            err += (sub.GetBivectorMatrix() - biv.GetBivectorMatrix()).FrobeniusNorm();
            err += Math.Abs(sub.Weight.Square() * biv.MetricGramMatrix.Determinant() - biv.MagnitudeSquared());
            stats.Add(err);
        }
        PrintResults("Bivector Subspace From Matrix", stats);
    }


    // ============================================================
    // 9. Similitude methods
    // ============================================================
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


    // ============================================================
    // 13. Export robustness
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
    // 14. Base space props
    // ============================================================
    public void RunValidityAndMatrixItemsBenchmark()
    {
        var stats = new DataStatistics(1);
        var err = Space.IsValid() ? 0.0 : 1.0;
        var diag = Space.MetricMatrixDiagonal;
        for (var i = 0; i < Dimensions; i++)
        {
            err += Math.Abs(Space.MetricMatrixDiagonalItem(i) - diag[i]);
            for (var j = 0; j < Dimensions; j++)
            {
                var expected = i == j ? diag[i] : 0.0;
                err += Math.Abs(Space.MetricMatrixItem(i, j) - expected);
            }
        }
        stats.Add(err);
        PrintResults("Validity & Metric Matrix Items", stats);
    }

    public void RunSameMetricBenchmark()
    {
        var stats = new DataStatistics(1);
        stats.Add(Space.IsSameMetric(Space) ? 0.0 : 1.0);
        PrintResults("Same-Metric Reflexivity", stats);
    }

    public void RunSameMetricDifferentMetricsBenchmark()
    {
        if (Dimensions == 0) return;
        var stats = new DataStatistics(1);
        var diag = Space.MetricMatrixDiagonal.ToArray();
        diag[0] = diag[0] == 0d ? 1d : -diag[0];
        var other = CanonicalQuadraticSpace.Canonical(diag);
        stats.Add(Space.IsSameMetric(other) ? 1.0 : 0.0);
        PrintResults("Different Metrics Rejected", stats);
    }


    // ============================================================
    // 15. Utility subspaces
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


    // ============================================================
    // 17. Random generators & misc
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
            if (Dimensions >= 1)
                err += Space.RandomHyperplane(_random).SubspaceDimensions == Dimensions - 1 ? 0.0 : 1.0;
            var k = Math.Min(Dimensions, 3);
            err += Space.RandomSubspace(k, _random).SubspaceDimensions == k ? 0.0 : 1.0;
            stats.Add(err);
        }
        PrintResults("Random Generators", stats);
    }

    public void RunStorageKindBenchmark()
    {
        var stats = new DataStatistics(1);
        stats.Add(Space.MetricMatrixKind == QuadraticSpaceMetricMatrixKind.Diagonal ? 0.0 : 1.0);
        PrintResults("Storage Kind Is Diagonal", stats);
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
                var vec = sub.BasisMatrix.Column(0);
                var normalized = RealVector.Build.DenseOfArray(array.Select(x => x / norm).ToArray());
                err += Math.Abs(vec.DotProduct(normalized) - 1.0);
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

    // ---- REPLACE (from Updates) ----------------------------------------------------------------------

    /// <summary>
    /// IsIsometryMap must accept exp(C·M) (every signature: the generator fixes the radical), an improper product of
    /// reference reflections and a signed permutation, and reject the first of them scaled by 1 + 10⁻³. The old version
    /// skipped degenerate metrics and tested exp(small B) only. Error = wrong decisions per trial
    /// </summary>
    public void RunIsometryMapBenchmark()
    {
        if (Reference.Rank == 0) return;
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var rotor = Checks.ReferenceExp(Checks.RandomGenerator(Reference, _random, 0.5).Generator);
            var reflections = Checks.RandomReflectionProduct(Reference, _random, 1 + _random.Next(Math.Min(3, Reference.Rank)), 0.25);
            var permutation = Checks.SignedPermutationIsometry(Reference, _random);

            var err = 0.0;
            err += Space.IsIsometryMap(rotor) ? 0.0 : 1.0;
            err += Space.IsIsometryMap(reflections) ? 0.0 : 1.0;
            err += Space.IsIsometryMap(permutation) ? 0.0 : 1.0;
            err += Space.IsIsometryMap((1.0 + 1e-3) * rotor) ? 1.0 : 0.0;

            stats.Add(err);
        }

        PrintResults("IsIsometryMap (accepts exp / reflections / permutations, rejects (1+1e-3)·R)", stats);
    }

    /// <summary>A random matrix is not an isometry of any non-zero metric (the old guard skipped degenerate metrics).</summary>
    public void RunIsometryMapRejectionBenchmark()
    {
        if (Reference.Rank == 0) return;
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var A = _random.GetMathNetRealDenseMatrix(Dimensions, Dimensions);
            stats.Add(Space.IsIsometryMap(A) ? 1.0 : 0.0);
        }

        PrintResults("IsIsometryMap on random matrix (false-positive)", stats);
    }

    /// <summary>
    /// −I and I are isometries, never anti-isometries, of a non-zero metric (the old test ran only for positive-definite
    /// metrics). For p = q, the permutation that swaps each positive axis with a negative one (radicals fixed) satisfies
    /// PᵀMP = −M and must be accepted — the old test never exercised acceptance. Error = wrong decisions
    /// </summary>
    public void RunAntiIsometryMapBenchmark()
    {
        if (Reference.Rank == 0) return;
        var stats = new DataStatistics(1);
        var identity = DenseMatrix.CreateIdentity(Dimensions);

        var err = Space.IsAntiIsometryMap(-1.0 * identity) ? 1.0 : 0.0;
        err += Space.IsAntiIsometryMap(identity) ? 1.0 : 0.0;

        if (Reference.PositiveCount == Reference.NegativeCount)
        {
            var swap = new DenseMatrix(Dimensions, Dimensions);
            for (var i = 0; i < Reference.PositiveCount; i++)
            {
                var a = Reference.PositiveAxes[i];
                var b = Reference.NegativeAxes[i];
                swap[a, b] = 1.0;
                swap[b, a] = 1.0;
            }

            foreach (var z in Reference.RadicalAxes)
                swap[z, z] = 1.0;

            err += Space.IsAntiIsometryMap(swap) ? 0.0 : 1.0;
            err += Space.IsIsometryMap(swap) ? 1.0 : 0.0;
        }

        stats.Add(err);
        PrintResults("Anti-Isometry (rejects ±I, accepts the ± axis swap for p = q)", stats);
    }

    /// <summary>
    /// Metric Gram–Schmidt with the reference metric (the old version used the library's InnerProduct to build the
    /// basis and the library's Gram matrix to judge it, so a wrong inner product judged itself). Then:
    /// GetMetricGramMatrix = diag(±1) (relative); IsMetricPseudoOrthonormal = true; IsMetricOrthonormal = true iff every
    /// column has norm +1 (never tested before); both predicates must reject the basis with one column scaled by 1.01.
    /// Trials with a null pivot are counted for the Gram check only. Error = Gram deviation + wrong decisions
    /// </summary>
    public void RunMetricOrthonormalityBenchmark()
    {
        if (Reference.Rank == 0) return;
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Reference.Rank, 3);
        var metric = Reference.Metric;

        for (var trial = 0; trial < Trials; trial++)
        {
            var ortho = DenseMatrix.OfMatrix(_random.GetMathNetRealDenseMatrix(Dimensions, k));
            var signs = new double[k];
            var nullPivot = false;

            for (var j = 0; j < k; j++)
            {
                for (var pass = 0; pass < 2; pass++)
                {
                    for (var i = 0; i < j; i++)
                    {
                        if (signs[i] == 0.0) continue;

                        var ci = ortho.Column(i);
                        var projection = ortho.Column(j).DotProduct(metric * ci) / signs[i];
                        for (var r = 0; r < Dimensions; r++)
                            ortho[r, j] -= projection * ci[r];
                    }
                }

                var cj = ortho.Column(j);
                var normSq = cj.DotProduct(metric * cj);
                if (Math.Abs(normSq) <= 1e-8 * cj.DotProduct(cj))
                {
                    nullPivot = true;
                    continue;
                }

                signs[j] = Math.Sign(normSq);
                var factor = 1.0 / Math.Sqrt(Math.Abs(normSq));
                for (var r = 0; r < Dimensions; r++)
                    ortho[r, j] *= factor;
            }

            var gram = Space.GetMetricGramMatrix(ortho);
            var err = (gram - DenseMatrix.OfDiagonalArray(signs)).FrobeniusNorm() / Math.Max(1.0, Math.Pow(ortho.FrobeniusNorm(), 2));

            if (!nullPivot)
            {
                err += Space.IsMetricPseudoOrthonormal(ortho) ? 0.0 : 1.0;
                err += Space.IsMetricOrthonormal(ortho) == signs.All(s => s > 0.0) ? 0.0 : 1.0;

                var perturbed = DenseMatrix.OfMatrix(ortho);
                for (var r = 0; r < Dimensions; r++)
                    perturbed[r, 0] *= 1.01;

                err += Space.IsMetricPseudoOrthonormal(perturbed) ? 1.0 : 0.0;
                err += Space.IsMetricOrthonormal(perturbed) ? 1.0 : 0.0;
            }

            stats.Add(err);
        }

        PrintResults("Metric Orthonormality (reference Gram–Schmidt; Gram + both predicates, accept and reject)", stats);
    }


    /// <summary>
    /// SimilitudeFromBivectorIsometryGeneratorMatrix(L) = exp(L) for L = C·M built from the reference metric (the old
    /// version skipped degenerate metrics, whose generators have free radical rows L[Z, N] = C_ZN·η_N — the shear part
    /// that ProjectGeneratorInPlace and the radical-aware factorisation exist for).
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
                var L = Checks.RandomGenerator(Reference, _random, 0.3).Generator;
                var expected = Checks.ReferenceExp(L);

                var sim = Space.SimilitudeFromBivectorIsometryGeneratorMatrix(L);
                var R = sim.GetSimilarityMatrix();

                var err = (R - expected).FrobeniusNorm() / Math.Max(1.0, expected.FrobeniusNorm());
                err += Checks.IsometryError(Reference, R);
                err += Math.Abs(sim.ScalingFactor - 1.0);

                stats.Add(err);
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("Similitude From Bivector Isometry Generator Matrix (‖R - exp(L)‖, all signatures)", stats);
    }

    /// <summary>
    /// SimilitudeFromIsometryMatrix(R) reproduces R = exp(C·M) for every signature (degenerate metrics were skipped).
    /// Hard inputs (improper, permutations, large boosts) are in RunIsometryFactorizationStressBenchmark.
    /// Error = ‖R − R'‖_F/max(1, ‖R‖_F²)
    /// </summary>
    public void RunSimilitudeFromIsometryMatrixBenchmark()
    {
        if (Reference.Rank == 0) return;
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var R = Checks.ReferenceExp(Checks.RandomGenerator(Reference, _random, 0.3).Generator);
                var R2 = Space.SimilitudeFromIsometryMatrix(R, 1.0).GetSimilarityMatrix();
                stats.Add((R - R2).FrobeniusNorm() / Math.Max(1.0, Math.Pow(R.FrobeniusNorm(), 2)));
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("Similitude From Isometry Matrix Roundtrip (all signatures)", stats);
    }

    /// <summary>
    /// SimilitudeFromSimilarityMatrix(s·R) recovers s and R for every signature with rank &gt; 0 (s² = tr(M⁺AᵀMA)/rank M is
    /// valid for degenerate metrics; the old guard excluded them).
    /// Error = ‖S − S'‖_F/‖S‖_F + |s' − s|/s
    /// </summary>
    public void RunSimilitudeFromSimilarityMatrixBenchmark()
    {
        if (Reference.Rank == 0) return;
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var scale = 0.5 + 1.5 * _random.NextDouble();
                var S = scale * Checks.ReferenceExp(Checks.RandomGenerator(Reference, _random, 0.3).Generator);
                var sim = Space.SimilitudeFromSimilarityMatrix(S);

                var err = (S - sim.GetSimilarityMatrix()).FrobeniusNorm() / S.FrobeniusNorm();
                err += Math.Abs(sim.ScalingFactor - scale) / scale;
                stats.Add(err);
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("Similitude From Similarity Matrix (all signatures, relative)", stats);
    }

    /// <summary>
    /// BivectorFromRotorMatrix(exp(C·M)) for every signature. Degenerate metrics are now included: the principal
    /// logarithm (LogOfRadicalFixingIsometry) must recover every coefficient except the radical–radical ones, which a
    /// generator does not encode, so the expectation is C − P_Z·C·P_Z. The exponential of the result is evaluated by
    /// the independent reference (the old version used the library's own exp on both sides).
    /// Error = ‖exp(C'M) − R‖_F/‖R‖_F + ‖C' − (C − P_Z C P_Z)‖_F/‖C‖_F (10 = exception)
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
                var (C, L) = Checks.RandomGenerator(Reference, _random, 0.2);
                var R = Checks.ReferenceExp(L);

                var recovered = Space.BivectorFromRotorMatrix(R).CoefficientsMatrix;
                var expected = C - P * C * P;

                var err = (Checks.ReferenceExp(recovered * Reference.Metric) - R).FrobeniusNorm() / R.FrobeniusNorm();
                err += (recovered - expected).FrobeniusNorm() / C.FrobeniusNorm();
                stats.Add(err);
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("Bivector From Rotor Matrix Roundtrip (all signatures; radical–radical part excluded)", stats);
    }

    /// <summary>
    /// Two previously untested paths, every signature:
    /// (a) SimilitudeFromBivectorCoefficientsMatrix(C) = exp(C·M) (the coefficient entry point; only the generator entry
    ///     point was tested);
    /// (b) BivectorFromRotorSimilitude of that similitude recovers C − P_Z·C·P_Z and exp(C'M) = exp(CM).
    /// Errors relative (10 = exception)
    /// </summary>
    public void RunBivectorFromRotorSimilitudeBenchmark()
    {
        if (Reference.Rank == 0) return;
        var expStats = new DataStatistics(Trials);
        var logStats = new DataStatistics(Trials);
        var P = Reference.RadicalProjector;

        for (var trial = 0; trial < Trials; trial++)
        {
            var (C, L) = Checks.RandomGenerator(Reference, _random, 0.2);
            var expected = Checks.ReferenceExp(L);

            try
            {
                var sim = Space.SimilitudeFromBivectorCoefficientsMatrix(C);
                var R = sim.GetSimilarityMatrix();
                expStats.Add((R - expected).FrobeniusNorm() / expected.FrobeniusNorm() + Math.Abs(sim.ScalingFactor - 1.0));

                var recovered = Space.BivectorFromRotorSimilitude(sim).CoefficientsMatrix;
                var err = (Checks.ReferenceExp(recovered * Reference.Metric) - expected).FrobeniusNorm() / expected.FrobeniusNorm();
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

    /// <summary>
    /// Similitude(normals, s) = s·H(n₀)·H(n₁)⋯ for every signature with rank &gt; 0 — reflections along non-null normals
    /// are isometries of degenerate metrics too (the old guard skipped them). Normals satisfy
    /// |⟨n,n⟩| ≥ 10⁻³·‖n‖·‖Mn‖. Error = ‖R − s·ΠH‖_F/(s·max(1,‖ΠH‖_F)) + isometry error + |ScalingFactor − s|
    /// </summary>
    public void RunSimilitudeWithNormalsBenchmark()
    {
        if (Reference.Rank == 0) return;
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 3);
        const double scale = 1.5;

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var normals = new DenseMatrix(Dimensions, k);
                Matrix<double> product = DenseMatrix.CreateIdentity(Dimensions);

                for (var c = 0; c < k; c++)
                {
                    var normal = Checks.RandomNonNullNormal(Reference, _random, 1e-3);
                    normals.SetColumn(c, normal);
                    product *= Checks.ReferenceReflection(Reference, normal);
                }

                var sim = Space.Similitude(normals, scale);
                var R = sim.GetSimilarityMatrix();

                var err = (R - scale * product).FrobeniusNorm() / (scale * Math.Max(1.0, product.FrobeniusNorm()));
                err += Checks.IsometryError(Reference, R / scale);
                err += Math.Abs(sim.ScalingFactor - scale);

                stats.Add(err);
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("Similitude With Normals (‖R - s·ΠH(nᵢ)‖, all signatures)", stats);
    }


    /// <summary>
    /// Contract shared by every space: L with LᵀL = M (and diagonal √η) for a positive-definite metric, null otherwise.
    /// The old version returned early for every non-positive-definite metric, so the null half was never checked.
    /// </summary>
    public void RunMetricCoordinateTransformBenchmark()
    {
        var stats = new DataStatistics(1);
        var LT = Space.GetMetricCoordinateTransform();
        double err;

        if (Space.IsPositiveDefinite)
        {
            if (LT is null || LT.RowCount != Dimensions || LT.ColumnCount != Dimensions)
            {
                err = 1.0;
            }
            else
            {
                err = (LT.TransposeThisAndMultiply(LT) - Reference.Metric).FrobeniusNorm();
                for (var i = 0; i < Dimensions; i++)
                    err += Math.Abs(LT[i, i] - Math.Sqrt(Reference.Signs[i]));
            }
        }
        else
        {
            err = LT is null ? 0.0 : 1.0;
        }

        stats.Add(err);
        PrintResults("Metric Coordinate Transform (LᵀL = M; null if not positive definite)", stats);
    }

    /// <summary>
    /// InversePseudoscalarWeight = ±1/det M with det M = Π ηᵢ computed from the reference (the old test compared with the
    /// library's own determinant data, so a wrong determinant passed). Degenerate metrics: the value must be infinite.
    /// </summary>
    public void RunInversePseudoscalarWeightBenchmark()
    {
        var stats = new DataStatistics(1);
        var det = Reference.Signs.Aggregate(1.0, (a, b) => a * b);
        var weight = Space.InversePseudoscalarWeight();

        if (det == 0.0)
        {
            stats.Add(double.IsInfinity(weight) ? 0.0 : 1.0);
        }
        else
        {
            var expected = Dimensions.ReverseIsNegativeOfGrade() ? -1.0 / det : 1.0 / det;
            stats.Add(Math.Abs(weight - expected));
        }

        PrintResults("Inverse Pseudoscalar Weight (vs ±1/Πη)", stats);
    }

    /// <summary>
    /// GetMetricMatrix / GetMetricMatrixInverse return copies equal to the stored matrices, and for every signature the
    /// inverse is the documented pseudo-inverse diag(η) (the old test skipped the inverse for degenerate metrics).
    /// The copies must be independent: modifying one must not change the stored matrix.
    /// </summary>
    public void RunMetricMatrixAccessorConsistencyBenchmark()
    {
        var stats = new DataStatistics(1);

        var metricCopy = Space.GetMetricMatrix();
        var inverseCopy = Space.GetMetricMatrixInverse();

        var err = (metricCopy - Space.MetricMatrix).FrobeniusNorm();
        err += (inverseCopy - Space.MetricMatrixInverse).FrobeniusNorm();
        err += (inverseCopy - Reference.MetricPseudoInverse).FrobeniusNorm();

        var original = Space.MetricMatrix[0, 0];
        metricCopy[0, 0] = original + 7.0;
        inverseCopy[0, 0] = original + 7.0;
        err += Space.MetricMatrix[0, 0] == original ? 0.0 : 1.0;
        err += Space.MetricMatrixInverse[0, 0] == Reference.MetricPseudoInverse[0, 0] ? 0.0 : 1.0;

        stats.Add(err);
        PrintResults("Metric Matrix Accessor Consistency (copies, pseudo-inverse, independence)", stats);
    }

    /// <summary>
    /// IsSimilarityMap: 2·I is a similarity with σ = 4 (σ was not checked); s·H (H an improper product of reflections) is
    /// a similarity with σ = s²; a random matrix is not (rejection was not checked). Error = wrong decisions + |σ − σ_ref|/σ_ref
    /// </summary>
    public void RunSimilarityMapDetectionBenchmark()
    {
        if (Reference.Rank == 0) return;
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var err = 0.0;

            var isSimilarity = Space.IsSimilarityMap(2.0 * DenseMatrix.CreateIdentity(Dimensions), out var sigma);
            err += isSimilarity ? 0.0 : 1.0;
            err += double.IsNaN(sigma) ? 1.0 : Math.Abs(sigma - 4.0) / 4.0;

            var scale = 0.5 + 1.5 * _random.NextDouble();
            var H = Checks.RandomReflectionProduct(Reference, _random, 1 + _random.Next(Math.Min(3, Reference.Rank)), 0.5);
            err += Space.IsSimilarityMap(scale * H, out var sigma2) ? 0.0 : 1.0;
            err += Math.Abs(sigma2 - scale * scale) / (scale * scale);

            err += Space.IsSimilarityMap(_random.GetMathNetRealDenseMatrix(Dimensions, Dimensions), out _) ? 1.0 : 0.0;

            stats.Add(err);
        }

        PrintResults("Similarity Map Detection (2·I, s·H accepted with σ; random rejected)", stats);
    }

    /// <summary>
    /// Subspace(IReadOnlyDictionary&lt;IndexSet, double&gt;): the empty dictionary gives the zero scalar, and the exact Plücker
    /// coordinates of random k-blades (k cycling through 0…n) are reproduced. The old test covered the empty case only, so
    /// the pivot reconstruction (≈150 lines with sign logic and a 64-bit fast path) was never executed.
    /// </summary>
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

    // ---- NEW (from Updates) ---------------------------------------------------------------------------

    /// <summary>IsBivectorExp decisions on maps with a known answer (see QuadraticSpaceAccuracyChecks).</summary>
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

    /// <summary>
    /// SimilitudeFromIsometryMatrix on hard inputs (improper products, signed permutations, large generators, −I) with
    /// reflection-count parity, plus the degenerate-metric contract (non-radical-fixing isometries must throw).
    /// </summary>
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

    public void RunInputValidationContractsBenchmark()
    {
        var stats = new DataStatistics(1);

        try { stats.Add(Checks.InputValidationErrors(Space, Reference, _random)); }
        catch { stats.Add(100.0); }

        PrintResults("Input Validation Contracts (unmet expectations)", stats);
    }

    public void RunBivectorGeneratorConversionBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
            stats.Add(Checks.GeneratorConversionError(Space, Reference, _random));

        PrintResults("Bivector ↔ Generator Conversion (C·M, projection, radical loss, rotor log)", stats);
    }

    public void RunPlaneExponentialBranchesBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
            stats.Add(Checks.PlaneExponentialBranchesError(Space, Reference, _random));

        PrintResults("Similitude From Bivector — every PlaneExponential branch (worst case per trial)", stats);
    }

    /// <summary>DiagonalDot / SymmetricGram must follow the documented lane order bit for bit (η·x is exact).</summary>
    public void RunKernelDeterminismBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var eta = Reference.Signs;

        double[] ApplyMetric(double[] x)
        {
            var y = new double[x.Length];
            for (var i = 0; i < x.Length; i++)
                y[i] = eta[i] * x[i];
            return y;
        }

        for (var trial = 0; trial < Trials; trial++)
            stats.Add(Checks.KernelDeterminismMismatches(Space, ApplyMetric, _random));

        PrintResults("Kernel Determinism (bit mismatches vs documented lane order)", stats);
    }

    /// <summary>Dense vs sparse inputs (CanonicalQuadraticSpace has separate code paths for both).</summary>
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

    public void RunRandomGeneratorContractsBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
            stats.Add(Checks.RandomGeneratorsError(Space, Reference, _random));

        PrintResults("Random Generator Contracts (metric-skew, isometry, RandomSimilitude; 10 = exception)", stats);
    }

    /// <summary>
    /// Public dispatch of the optimal-frame maps for every non-degenerate signature (the old rotation test ran for
    /// positive-definite metrics only, and the isometry variants were never called).
    /// </summary>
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

    /// <summary>
    /// Representation consistency with SylvesterQuadraticSpace.Diagonal(η) (identity frame, unit scaling; same metric
    /// matrix): inner products, norms, Gram matrices, predicate decisions near their thresholds and the reflection normals
    /// of SimilitudeFromBivector must be bit-identical (QuadraticSpaceKernels and PlaneExponential document this);
    /// exponentials, factorisations and logarithms must agree to rounding (relative deviation, separate line).
    /// </summary>
    public void RunRepresentationConsistencyBenchmark()
    {
        if (Reference.Rank == 0) return;

        var sylvester = SylvesterQuadraticSpace.Diagonal(Reference.Signs, Space.Tolerances);
        var bitStats = new DataStatistics(Trials);
        var deviationStats = new DataStatistics(Trials);
        var n = Dimensions;
        var isometryTolerance = Math.Max(Space.Tolerances.Geometric, 64.0 * Checks.MachineEpsilon * Math.Max(1, n));

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var bits = 0.0;

                var u = DenseVector.OfArray(Checks.RandomWideRangeArray(_random, n));
                var v = DenseVector.OfArray(Checks.RandomWideRangeArray(_random, n));
                bits += Space.InnerProduct(u, v) == sylvester.InnerProduct(u, v) ? 0.0 : 1.0;
                bits += Space.NormSquared(v) == sylvester.NormSquared(v) ? 0.0 : 1.0;
                bits += Space.DistanceSquared(u, v) == sylvester.DistanceSquared(u, v) ? 0.0 : 1.0;

                var B = _random.GetMathNetRealDenseMatrix(n, Math.Min(n, 4));
                bits += BitMismatches(Space.GetMetricGramMatrix(B), sylvester.GetMetricGramMatrix(B));

                var R = Checks.ReferenceExp(Checks.RandomGenerator(Reference, _random, 0.5).Generator);
                var nearIsometry = (1.0 + 2.0 * _random.NextDouble() * isometryTolerance) * R;
                bits += Space.IsMetricIsometry(nearIsometry) == sylvester.IsMetricIsometry(nearIsometry) ? 0.0 : 1.0;

                var tiny = v * (2.0 * _random.NextDouble() * Space.Tolerances.Zero / v.L2Norm());
                bits += Space.IsNullVector(tiny) == sylvester.IsNullVector(tiny) ? 0.0 : 1.0;

                var planeBasis = Checks.RandomOrthonormalColumns(_random, n, 2);
                var weight = 4.0 * _random.NextDouble() - 2.0;
                var canonicalNormals = Space.SimilitudeFromBivector(Space.Subspace(planeBasis, weight, true)).ReflectionVectorsMatrix;
                var sylvesterNormals = sylvester.SimilitudeFromBivector(sylvester.Subspace(planeBasis, weight, true)).ReflectionVectorsMatrix;
                bits += BitMismatches(canonicalNormals, sylvesterNormals);

                bitStats.Add(bits);

                var L = Checks.RandomGenerator(Reference, _random, 0.5).Generator;
                var deviation = 0.0;

                var expCanonical = Space.SimilitudeFromBivectorIsometryGeneratorMatrix(L).GetSimilarityMatrix();
                var expSylvester = sylvester.SimilitudeFromBivectorIsometryGeneratorMatrix(L).GetSimilarityMatrix();
                deviation += (expCanonical - expSylvester).FrobeniusNorm() / Math.Max(1.0, expCanonical.FrobeniusNorm());

                var logCanonical = Space.BivectorIsometryGeneratorMatrixFromRotorMatrix(R);
                var logSylvester = sylvester.BivectorIsometryGeneratorMatrixFromRotorMatrix(R);
                deviation += (logCanonical - logSylvester).FrobeniusNorm() / Math.Max(1.0, logCanonical.FrobeniusNorm());

                var coefficientsCanonical = Space.BivectorCoefficientsFromIsometryGeneratorMatrix(L);
                var coefficientsSylvester = sylvester.BivectorCoefficientsFromIsometryGeneratorMatrix(L);
                deviation += (coefficientsCanonical - coefficientsSylvester).FrobeniusNorm() / Math.Max(1.0, coefficientsCanonical.FrobeniusNorm());

                deviationStats.Add(deviation);
            }
            catch
            {
                bitStats.Add(10.0);
                deviationStats.Add(10.0);
            }
        }

        PrintResults("Representation Consistency vs Sylvester.Diagonal(η) (bit mismatches)", bitStats);
        PrintResults("Representation Consistency vs Sylvester.Diagonal(η) (exp / log / coefficients, relative)", deviationStats);
    }

    // ---- NEW (private) ------------------------------------------------------------------------------
    private static double BitMismatches(Matrix<double> a, Matrix<double> b)
    {
        if (a.RowCount != b.RowCount || a.ColumnCount != b.ColumnCount)
            return 1.0 + Math.Max(a.RowCount * a.ColumnCount, b.RowCount * b.ColumnCount);

        var mismatches = 0.0;
        for (var j = 0; j < a.ColumnCount; j++)
            for (var i = 0; i < a.RowCount; i++)
                if (a[i, j] != b[i, j]) mismatches += 1.0;

        return mismatches;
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
        if (stats.GetMax().IsNearZero(DisplayTolerance)) return;

        Console.WriteLine($"\n[{SpaceName}] Dimension: {Dimensions}, [{testName}]");
        Console.WriteLine($"{"Minimum Error",-15}: {stats.GetMin(),12:E5}");
        Console.WriteLine($"{" Median Error",-15}: {stats.GetMedian(),12:E5}");
        Console.WriteLine($"{"Maximum Error",-15}: {stats.GetMax(),12:E5}");
        Console.WriteLine($"{"Modified Z-Score Outlier Ratio",-15}: {stats.GetModifiedZScoreOutlierRatio(),12:E5}");
        Console.WriteLine();
    }
}
