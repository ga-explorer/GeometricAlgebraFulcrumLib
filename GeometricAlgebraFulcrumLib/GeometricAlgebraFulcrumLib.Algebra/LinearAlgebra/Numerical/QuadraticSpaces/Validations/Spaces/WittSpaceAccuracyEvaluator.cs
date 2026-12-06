using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Basis;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.IndexSets;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Spaces;

using RealVector = Vector<double>;

// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator
public class WittSpaceAccuracyEvaluator(WittQuadraticSpace space,
    string spaceName,
    int trials = 1000,
    int seed = 42)
{
    // ---- NEW ----------------------------------------------------------------------------------------
    private int[]? _referencePartner;
    private double[]? _referenceSign;

    /// <summary>Witt metric and Hadamard frame built from (p, q) alone, independent of WittQuadraticSpace.</summary>
    private ReferenceMetricContext Reference
        => field ??= ReferenceMetricContext.FromWitt(Space.PositiveDimensions, Space.NegativeDimensions);

    /// <summary>
    /// The reference metric has exactly one non-zero ±1 per row: (M·x)ᵢ = sign[i]·x[partner[i]]. This gives exact
    /// expected values for every swap / sign-flip kernel.
    /// </summary>
    private (int[] Partner, double[] Sign) ReferencePermutation
    {
        get
        {
            if (_referencePartner is not null && _referenceSign is not null)
                return (_referencePartner, _referenceSign);

            var n = Dimensions;
            var partner = new int[n];
            var sign = new double[n];
            var m = Reference.Metric;

            for (var i = 0; i < n; i++)
            for (var j = 0; j < n; j++)
                if (m[i, j] != 0.0)
                {
                    partner[i] = j;
                    sign[i] = m[i, j];
                }

            _referencePartner = partner;
            _referenceSign = sign;
            return (partner, sign);
        }
    }

    private double[] ApplyReferenceMetric(double[] x)
    {
        var (partner, sign) = ReferencePermutation;
        var y = new double[x.Length];
        for (var i = 0; i < x.Length; i++)
            y[i] = sign[i] * x[partner[i]];
        return y;
    }

    /// <summary>M·A (exact).</summary>
    private DenseMatrix ReferenceLeftMultiply(Matrix<double> a)
    {
        var (partner, sign) = ReferencePermutation;
        var result = new DenseMatrix(a.RowCount, a.ColumnCount);
        for (var j = 0; j < a.ColumnCount; j++)
        for (var i = 0; i < a.RowCount; i++)
            result[i, j] = sign[i] * a[partner[i], j];
        return result;
    }

    /// <summary>A·M (exact; M symmetric, so column j of M has its non-zero at row partner[j]).</summary>
    private DenseMatrix ReferenceRightMultiply(Matrix<double> a)
    {
        var (partner, sign) = ReferencePermutation;
        var result = new DenseMatrix(a.RowCount, a.ColumnCount);
        for (var j = 0; j < a.ColumnCount; j++)
        for (var i = 0; i < a.RowCount; i++)
            result[i, j] = sign[j] * a[i, partner[j]];
        return result;
    }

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

    private static double Relative(Matrix<double> actual, Matrix<double> expected)
        => (actual - expected).FrobeniusNorm() / Math.Max(1.0, expected.FrobeniusNorm());


    // ---- REPLACE ------------------------------------------------------------------------------------
    public void RunFullBenchmark()
    {
        Console.WriteLine($"--- Accuracy Benchmark: WittQuadraticSpace [{SpaceName}] (dim={Dimensions}, p={Space.PositiveDimensions}, q={Space.NegativeDimensions}, null pairs={Math.Min(Space.PositiveDimensions, Space.NegativeDimensions)}) over {Trials} trials ---");

        RunMetricPropertiesBenchmark();
        RunMetricMatrixStructureBenchmark();
        RunMetricMatrixInverseBenchmark();
        RunMetricMatrixDeterminantBenchmark();
        RunGetMetricMatrixDiagonalBenchmark();
        RunMetricMatrixItemsBenchmark();

        RunInnerProductFormulaBenchmark();
        RunNormSquaredBenchmark();
        RunDistanceSquaredBenchmark();
        RunDistanceNormRelationBenchmark();
        RunNullVectorDetectionBenchmark();

        RunBasisVectorBenchmark();
        RunBasisColumnVectorsBenchmark();
        RunConcatenateBasesBenchmark();

        RunMetricWeightedVectorBenchmark();
        RunMetricWeightedVectorSwapsNullPairsBenchmark();
        RunMetricWeightedColumnsBenchmark();
        RunMetricGramMatrixBenchmark();
        RunReciprocalFrameBenchmark();
        RunWittMetricKernelsBenchmark();
        RunWittCanonicalMapsBenchmark();

        RunMetricOrthonormalityBenchmark();
        RunAlignBasesBenchmark();

        RunIsometryMapBenchmark();
        RunIsometryMapRejectionBenchmark();
        RunAntiIsometryMapBenchmark();
        RunAntiIsometryMapRobustnessBenchmark();
        RunSimilarityMapRatioBenchmark();
        RunSimilarityMapRatioRobustnessBenchmark();
        RunEstimateSimilarityScaleBenchmark();
        RunSimilarityMapDetectionBenchmark();
        RunExpImageDecisionBenchmark();

        RunOptimalFrameRotationBenchmark();
        RunOptimalSubspaceRotationBenchmark();

        RunScalarAndPseudoscalarBenchmark();
        RunSubspaceAndVectorBenchmark();
        RunHyperplaneFromEuclideanNormalBenchmark();
        RunBivectorSubspaceFromMatrixBenchmark();

        RunSimilitudeFromBivectorMatrixBenchmark();
        RunSimilitudeFromIsometryMatrixBenchmark();
        RunIsometryFactorizationStressBenchmark();
        RunSimilitudeFromSimilarityMatrixBenchmark();
        RunSimilitudeFromBivectorBenchmark();
        RunPlaneExponentialBranchesBenchmark();
        RunIdentitySimilitudeBenchmark();
        RunSimilitudeFromBivectorCoefficientMatrixBenchmark();

        RunBivectorFromRotorMatrixRoundtripBenchmark();
        RunBivectorFromRotorSimilitudeBenchmark();
        RunBivectorGeneratorConversionBenchmark();
        RunIsMetricSkewSymmetricBenchmark();

        RunStandardEigenspacesBenchmark();
        RunInvariantEigenspacesBenchmark();
        RunGeneralizedEigenspacesBenchmark();
        RunMetricCoordinateTransformBenchmark();
        RunGaTextAndLaTeXBenchmark();

        RunValidityAndMatrixItemsBenchmark();
        RunMetricMatrixAccessorConsistencyBenchmark();
        RunInversePseudoscalarWeightBenchmark();
        RunSameMetricBenchmark();
        RunSameMetricDifferentMetricsBenchmark();

        RunZeroSubspacesBenchmark();
        RunBasisSubspacesBenchmark();
        RunSubspaceFromRowsColumnsEnumerableBenchmark();
        RunSubspaceFromDictionaryBenchmark();

        RunBivectorAndMultivectorBenchmark();
        RunBivectorFromCoefficientsMatrixBenchmark();
        RunBivectorFromIsometryGeneratorMatrixBenchmark();
        RunBivectorFromOuterProductBenchmark();
        RunBivectorFromSubspaceBenchmark();
        RunBivectorFromSubspaceSumBenchmark();

        RunRandomGeneratorsBenchmark();
        RunRandomSimilitudeBenchmark();

        RunStorageKindBenchmark();
        RunTolerancesValidityBenchmark();
        RunVectorFromDoubleArrayBenchmark();
        RunBasisSubspaceParamsBenchmark();
        RunSimilitudeWithNormalsBenchmark();
        RunDerivedPropertiesBenchmark();
        RunWittSpecificPropertiesBenchmark();
        RunFactoryMethodsBenchmark();

        RunInputValidationContractsBenchmark();
        RunKernelDeterminismBenchmark();
        RunStoragePathConsistencyBenchmark();
        RunRepresentationConsistencyBenchmark();
    }


    // ---- REPLACE ------------------------------------------------------------------------------------
    // Adds the signatures the old catalogue never contained: p < q (negative tail: Lorentzian ordering), p = 0
    // (anti-Euclidean, metric −I), p = q (split: no tail), and (2, n − 2).
    private static List<(string name, WittQuadraticSpace space)> GetSpaces(int minDim, int maxDim)
    {
        var configs = new List<(string, WittQuadraticSpace)>();

        for (var n = Math.Max(2, minDim); n <= maxDim; n++)
            configs.Add(("Euclidean", WittQuadraticSpace.Euclidean(n)));

        for (var n = Math.Max(2, minDim); n <= maxDim; n++)
            configs.Add(($"AntiEuclidean Witt(0,{n})", WittQuadraticSpace.Witt(0, n)));

        for (var n = Math.Max(2, minDim); n <= maxDim; n++)
            configs.Add(("Minkowski", WittQuadraticSpace.Minkowski(n)));

        for (var n = Math.Max(3, minDim); n <= maxDim; n++)
            configs.Add(($"Lorentzian Witt(1,{n - 1})", WittQuadraticSpace.Witt(1, n - 1)));

        for (var n = Math.Max(2, minDim); n <= maxDim; n++)
            if (n % 2 == 0)
                configs.Add(($"Split Witt({n / 2},{n / 2})", WittQuadraticSpace.Witt(n / 2, n / 2)));

        for (var n = Math.Max(5, minDim); n <= maxDim; n++)
        {
            configs.Add(($"Witt({n - 2},2)", WittQuadraticSpace.Witt(n - 2, 2)));
            configs.Add(($"Witt(2,{n - 2})", WittQuadraticSpace.Witt(2, n - 2)));
        }

        for (var n = Math.Max(7, minDim); n <= maxDim; n++)
            configs.Add(($"Witt({n - 3},3)", WittQuadraticSpace.Witt(n - 3, 3)));

        return configs;
    }


    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>MetricMatrix equals the independently built Witt matrix exactly (pairs, tail sign) and is symmetric.</summary>
    public void RunMetricMatrixStructureBenchmark()
    {
        var stats = new DataStatistics(1);
        var M = Space.MetricMatrix;
        var err = M.RowCount == Dimensions && M.ColumnCount == Dimensions ? BitMismatches(M, Reference.Metric) : 1.0;
        err += BitMismatches(M, M.Transpose());

        stats.Add(err);
        PrintResults("Metric Matrix Structure (bit mismatches vs reference Witt matrix)", stats);
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>GetMetricMatrixDiagonal: 0 on the null pairs, the tail sign on the tail (the old test assumed +1).</summary>
    public void RunGetMetricMatrixDiagonalBenchmark()
    {
        var stats = new DataStatistics(1);
        var diagonal = Space.GetMetricMatrixDiagonal();
        var err = diagonal.Count == Dimensions ? 0.0 : 1.0;

        if (diagonal.Count == Dimensions)
            for (var i = 0; i < Dimensions; i++)
                err += diagonal[i] == Reference.Metric[i, i] ? 0.0 : 1.0;

        stats.Add(err);
        PrintResults("Metric Diagonal (0 on null pairs, tail sign on the tail)", stats);
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    public void RunMetricMatrixItemsBenchmark()
    {
        var stats = new DataStatistics(1);
        var err = 0.0;

        for (var i = 0; i < Dimensions; i++)
        {
            err += Space.MetricMatrixDiagonalItem(i) == Reference.Metric[i, i] ? 0.0 : 1.0;
            for (var j = 0; j < Dimensions; j++)
                err += Space.MetricMatrixItem(i, j) == Reference.Metric[i, j] ? 0.0 : 1.0;
        }

        stats.Add(err);
        PrintResults("Metric Matrix Item Accessors (mismatches)", stats);
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>IsValid, the item accessors, and their documented IndexOutOfRangeException for indices outside [0, n).</summary>
    public void RunValidityAndMatrixItemsBenchmark()
    {
        var stats = new DataStatistics(1);
        var n = Dimensions;
        var err = Space.IsValid() ? 0.0 : 1.0;

        for (var i = 0; i < n; i++)
        for (var j = 0; j < n; j++)
            err += Space.MetricMatrixItem(i, j) == Reference.Metric[i, j] ? 0.0 : 1.0;

        err += QuadraticSpaceAccuracyChecks.ExpectThrows<IndexOutOfRangeException>(() => Space.MetricMatrixItem(-1, 0));
        err += QuadraticSpaceAccuracyChecks.ExpectThrows<IndexOutOfRangeException>(() => Space.MetricMatrixItem(0, n));
        err += QuadraticSpaceAccuracyChecks.ExpectThrows<IndexOutOfRangeException>(() => Space.MetricMatrixDiagonalItem(n));

        stats.Add(err);
        PrintResults("Validity & Metric Matrix Items (+ index range contract)", stats);
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>⟨u, v⟩ = uᵀ·M_ref·v (the old formula used q pairs and a +1 tail, wrong whenever p &lt; q).</summary>
    public void RunInnerProductFormulaBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var u = _random.GetMathNetRealVector(Dimensions);
            var v = _random.GetMathNetRealVector(Dimensions);
            var expected = u.DotProduct(Reference.Metric * v);
            stats.Add(Math.Abs(Space.InnerProduct(u, v) - expected) / Math.Max(1.0, u.L2Norm() * v.L2Norm()));
        }

        PrintResults("Inner Product Formula (vs uᵀ·M_ref·v)", stats);
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>
    /// GetMetricWeightedVector swaps every null pair and multiplies the tail by the tail sign — exactly, for dense and for
    /// sparse input (separate code paths). Error = number of entries that differ in any bit.
    /// </summary>
    public void RunMetricWeightedVectorSwapsNullPairsBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var v = _random.GetMathNetRealVector(Dimensions);
            for (var i = 0; i < Dimensions; i++)
                if (_random.Next(3) == 0) v[i] = 0.0;

            var expected = ApplyReferenceMetric(v.ToArray());
            var dense = Space.GetMetricWeightedVector(v);
            var sparse = Space.GetMetricWeightedVector(RealVector.Build.SparseOfVector(v));

            var err = 0.0;
            for (var i = 0; i < Dimensions; i++)
            {
                err += dense[i] == expected[i] ? 0.0 : 1.0;
                err += sparse[i] == expected[i] ? 0.0 : 1.0;
            }

            stats.Add(err);
        }

        PrintResults("Metric-Weighted Vector Swaps Null Pairs / Signs Tail (bit mismatches, dense + sparse)", stats);
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>
    /// IsNullVector against its contract, null ⇔ ‖v‖² ≤ Zero² or |⟨v,v⟩| ≤ Equivalence·max|Mᵢⱼ|·‖v‖²: the zero vector and a
    /// vector of length Zero/2 (null); every null-pair axis e₂ₖ, e₂ₖ₊₁ (null); (e₂ₖ ± e₂ₖ₊₁) (not null: ±2); every tail
    /// axis (not null); the light-like vector of a ± frame pair and its off-cone perturbation; a random vector (contract
    /// evaluated directly). The old test used |⟨v,v⟩| &lt; Zero (a different rule) and q pairs (wrong for p &lt; q).
    /// </summary>
    public void RunNullVectorDetectionBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var n = Dimensions;
        var r = Math.Min(Space.PositiveDimensions, Space.NegativeDimensions);
        var zeroTolerance = Space.Tolerances.Zero;
        var equivalence = Space.Tolerances.Equivalence;

        RealVector? lightLike = null;
        RealVector? offCone = null;
        if (Reference.PositiveCount > 0 && Reference.NegativeCount > 0)
        {
            var fp = Reference.Axis(Reference.PositiveAxes[^1]);
            var fn = Reference.Axis(Reference.NegativeAxes[^1]);
            lightLike = fp + fn;
            offCone = fp + 1.01 * fn;
        }

        for (var trial = 0; trial < Trials; trial++)
        {
            var mismatches = 0.0;

            mismatches += Space.IsNullVector(RealVector.Build.Dense(n)) ? 0.0 : 1.0;

            var v = _random.GetMathNetRealVector(n);
            mismatches += Space.IsNullVector(v / v.L2Norm() * (0.5 * zeroTolerance)) ? 0.0 : 1.0;

            for (var i = 0; i < 2 * r; i++)
                mismatches += Space.IsNullVector(Space.BasisVector(i)) ? 0.0 : 1.0;

            for (var k = 0; k < r; k++)
            {
                var sum = RealVector.Build.Dense(n);
                sum[2 * k] = 1.0;
                sum[2 * k + 1] = 1.0;
                var difference = sum.Clone();
                difference[2 * k + 1] = -1.0;

                mismatches += Space.IsNullVector(sum) ? 1.0 : 0.0;
                mismatches += Space.IsNullVector(difference) ? 1.0 : 0.0;
            }

            for (var i = 2 * r; i < n; i++)
                mismatches += Space.IsNullVector(Space.BasisVector(i)) ? 1.0 : 0.0;

            if (lightLike is not null && offCone is not null)
            {
                mismatches += Space.IsNullVector(lightLike) ? 0.0 : 1.0;
                mismatches += Space.IsNullVector(offCone) ? 1.0 : 0.0;
            }

            var euclideanSq = v.DotProduct(v);
            var expected =
                euclideanSq <= zeroTolerance * zeroTolerance ||
                Math.Abs(v.DotProduct(Reference.Metric * v)) <= equivalence * Space.MetricEntryScale * euclideanSq;
            mismatches += Space.IsNullVector(v) == expected ? 0.0 : 1.0;

            stats.Add(mismatches);
        }

        PrintResults("Null Vector Detection (wrong decisions per trial)", stats);
    }


    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>
    /// IsIsometryMap accepts exp(C·M), an improper product of reference reflections and a signed permutation of the frame,
    /// and rejects the first scaled by 1 + 10⁻³ (the old test checked exp(small B) only). Error = wrong decisions
    /// </summary>
    public void RunIsometryMapBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var rotor = QuadraticSpaceAccuracyChecks.ReferenceExp(QuadraticSpaceAccuracyChecks.RandomGenerator(Reference, _random, 0.5).Generator);
            var reflections = QuadraticSpaceAccuracyChecks.RandomReflectionProduct(Reference, _random, 1 + _random.Next(Math.Min(3, Dimensions)), 0.25);
            var permutation = QuadraticSpaceAccuracyChecks.SignedPermutationIsometry(Reference, _random);

            var err = 0.0;
            err += Space.IsIsometryMap(rotor) ? 0.0 : 1.0;
            err += Space.IsIsometryMap(reflections) ? 0.0 : 1.0;
            err += Space.IsIsometryMap(permutation) ? 0.0 : 1.0;
            err += Space.IsIsometryMap((1.0 + 1e-3) * rotor) ? 1.0 : 0.0;

            stats.Add(err);
        }

        PrintResults("IsIsometryMap (accepts exp / reflections / permutations, rejects (1+1e-3)·R)", stats);
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>
    /// GetSimilarityMapRatio on S = s·Q, Q a product of reference reflections (s·I, used before, cannot detect a
    /// transposed or permuted Gram computation — and for the Witt metric that is exactly the risk).
    /// Error = residual/(s²·max(1,‖Q‖_F²)) + |σ − s²|/s²
    /// </summary>
    public void RunSimilarityMapRatioBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var scale = 1.0 + _random.NextDouble();
            var scaleSquared = scale * scale;
            var Q = QuadraticSpaceAccuracyChecks.RandomReflectionProduct(Reference, _random, Math.Min(Dimensions, 3), 0.5);
            var qNormSq = Math.Max(1.0, Math.Pow(Q.FrobeniusNorm(), 2));

            var residual = Space.GetSimilarityMapRatio(scale * Q, out var sigma);
            stats.Add(residual / (scaleSquared * qNormSq) + Math.Abs(sigma - scaleSquared) / scaleSquared);
        }

        PrintResults("Similarity Map Ratio (relative residual + |σ-s²|/s²)", stats);
    }


    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>
    /// GetOptimalFrameRotationMatrix / ...ViaNewton must reconstruct B = exp(C·M)·A and GetOptimalFrameIsometryMatrix /
    /// ...ViaNewton must reconstruct B′ = H·A (H improper). The old tests (this one and ...ViaNewton) only checked that
    /// the result was an isometry, which the identity matrix also satisfies.
    /// </summary>
    public void RunOptimalFrameRotationBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var improperStats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var (error, improper) = QuadraticSpaceAccuracyChecks.OptimalFrameMapsError(Space, Reference, _random);
            stats.Add(error);
            improperStats.Add(improper);
        }

        PrintResults("Optimal Frame Rotation/Isometry (+ViaNewton) reconstruction", stats);
        PrintResults("Optimal Frame Rotation/Isometry (improper rotation rate)", improperStats);
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>
    /// GetOptimalSubspaceRotationMatrix: an isometry for every signature; for the Euclidean Witt space it must also map
    /// span(A) onto span(B) (for indefinite metrics the Euclidean principal-vector pairing is not metric-related, so only
    /// the isometry property is a contract). Error = isometry error (+ span residual); 10 = exception
    /// </summary>
    public void RunOptimalSubspaceRotationBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 3);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var A = _random.GetMathNetRealDenseMatrix(Dimensions, k);
                var B = QuadraticSpaceAccuracyChecks.ReferenceExp(QuadraticSpaceAccuracyChecks.RandomGenerator(Reference, _random, 0.3).Generator) * A;
                var R = Space.GetOptimalSubspaceRotationMatrix(A, B);

                var err = QuadraticSpaceAccuracyChecks.IsometryError(Reference, R);
                if (Space.IsEuclidean)
                {
                    var RA = R * A;
                    err += (RA - B * (B.PseudoInverse() * RA)).FrobeniusNorm() / RA.FrobeniusNorm();
                }

                stats.Add(err);
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("Optimal Subspace Rotation (isometry; + span mapping when Euclidean)", stats);
    }


    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>
    /// SimilitudeFromBivectorIsometryGeneratorMatrix(L) = exp(L), independent Taylor reference (a reflection product is
    /// an isometry by construction, so the old isometry-only check could not detect a wrong rotation).
    /// Error = ‖R − exp(L)‖_F/max(1,‖exp(L)‖_F) + isometry error + |ScalingFactor − 1|
    /// </summary>
    public void RunSimilitudeFromBivectorMatrixBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var L = QuadraticSpaceAccuracyChecks.RandomGenerator(Reference, _random, 0.3).Generator;
                var sim = Space.SimilitudeFromBivectorIsometryGeneratorMatrix(L);
                var R = sim.GetSimilarityMatrix();

                var err = Relative(R, QuadraticSpaceAccuracyChecks.ReferenceExp(L));
                err += QuadraticSpaceAccuracyChecks.IsometryError(Reference, R);
                err += Math.Abs(sim.ScalingFactor - 1.0);
                stats.Add(err);
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("Similitude From Bivector Isometry Generator (‖R - exp(L)‖)", stats);
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>
    /// SimilitudeFromBivector(B = w·a∧b, s) = s·exp(C·M), C = w(a bᵀ − b aᵀ). u, v are unit vectors and w = 2, so the plane
    /// parameter stays O(1) (the old test skipped null u, v and checked only SᵀMS = s²M).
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
                var sub = Space.BivectorSubspace(u / u.L2Norm(), v / v.L2Norm(), 2.0);

                var sim = Space.SimilitudeFromBivector(sub, scale);
                var R = sim.GetSimilarityMatrix();

                var a = sub.BasisMatrix.Column(0);
                var b = sub.BasisMatrix.Column(1);
                var C = sub.Weight * (a.OuterProduct(b) - b.OuterProduct(a));
                var exponential = QuadraticSpaceAccuracyChecks.ReferenceExp(C * Reference.Metric);

                var err = (R - scale * exponential).FrobeniusNorm() / (scale * Math.Max(1.0, exponential.FrobeniusNorm()));
                err += Math.Abs(sim.ScalingFactor - scale);
                stats.Add(err);
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("Similitude From Bivector Subspace (‖R - s·exp(CM)‖)", stats);
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>SimilitudeFromBivectorCoefficientsMatrix(C) = exp(C·M) (the old test only checked for a non-null result).</summary>
    public void RunSimilitudeFromBivectorCoefficientMatrixBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var (C, L) = QuadraticSpaceAccuracyChecks.RandomGenerator(Reference, _random, 0.5);
                var sim = Space.SimilitudeFromBivectorCoefficientsMatrix(C);
                stats.Add(Relative(sim.GetSimilarityMatrix(), QuadraticSpaceAccuracyChecks.ReferenceExp(L)) + Math.Abs(sim.ScalingFactor - 1.0));
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("Similitude From Bivector Coefficients Matrix (‖R - exp(CM)‖)", stats);
    }


    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>
    /// BivectorFromRotorMatrix(exp(C·M)) must recover C (small generator, principal logarithm) — the old test compared
    /// exponentials only, so any logarithm branch passed — and exp(C'M) = R with the independent reference.
    /// </summary>
    public void RunBivectorFromRotorMatrixRoundtripBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var (C, L) = QuadraticSpaceAccuracyChecks.RandomGenerator(Reference, _random, 0.2);
                var R = QuadraticSpaceAccuracyChecks.ReferenceExp(L);
                var recovered = Space.BivectorFromRotorMatrix(R).CoefficientsMatrix;

                var err = Relative(QuadraticSpaceAccuracyChecks.ReferenceExp(recovered * Reference.Metric), R);
                err += (recovered - C).FrobeniusNorm() / C.FrobeniusNorm();
                stats.Add(err);
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("Bivector From Rotor Matrix Roundtrip (coefficients + exp)", stats);
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>
    /// BivectorFromRotorSimilitude of the rotor exp(C·M) recovers C. The old test skipped every trial whose similitude
    /// reported no logarithm (counted as 0 error), which hides exactly the failures it should reveal.
    /// </summary>
    public void RunBivectorFromRotorSimilitudeBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var (C, L) = QuadraticSpaceAccuracyChecks.RandomGenerator(Reference, _random, 0.2);
                var expected = QuadraticSpaceAccuracyChecks.ReferenceExp(L);
                var rotor = Space.SimilitudeFromBivectorIsometryGeneratorMatrix(L);
                var recovered = Space.BivectorFromRotorSimilitude(rotor).CoefficientsMatrix;

                var err = Relative(QuadraticSpaceAccuracyChecks.ReferenceExp(recovered * Reference.Metric), expected);
                err += (recovered - C).FrobeniusNorm() / C.FrobeniusNorm();
                stats.Add(err);
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("Bivector From Rotor Similitude (coefficients + exp)", stats);
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>
    /// C → L → C roundtrip plus what the old roundtrip could not see: L = C·M against the reference, the projection of
    /// the metric-symmetric part, IsMetricSkewSymmetric decisions, and the rotor logarithm.
    /// </summary>
    public void RunBivectorGeneratorConversionBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
            stats.Add(QuadraticSpaceAccuracyChecks.GeneratorConversionError(Space, Reference, _random));

        PrintResults("Bivector ↔ Generator Conversion (C·M, projection, rotor log)", stats);
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>
    /// IsMetricSkewSymmetric must accept L = C·M and reject a random matrix; with null pairs it must also reject the raw
    /// coefficient matrix C (C is skew but MC + CᵀM = MC − CM ≠ 0). The old test never checked a rejection.
    /// Error = wrong decisions
    /// </summary>
    public void RunIsMetricSkewSymmetricBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var hasNullPairs = Math.Min(Space.PositiveDimensions, Space.NegativeDimensions) > 0;

        for (var trial = 0; trial < Trials; trial++)
        {
            var (C, L) = QuadraticSpaceAccuracyChecks.RandomGenerator(Reference, _random, 1.0);
            var err = Space.IsMetricSkewSymmetric(L) ? 0.0 : 1.0;
            err += Space.IsMetricSkewSymmetric(_random.GetMathNetRealDenseMatrix(Dimensions, Dimensions)) ? 1.0 : 0.0;

            if (hasNullPairs)
                err += Space.IsMetricSkewSymmetric(C) ? 1.0 : 0.0;

            stats.Add(err);
        }

        PrintResults("IsMetricSkewSymmetric (accept C·M; reject random matrix and raw C)", stats);
    }


    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>
    /// GetStandardEigenspaces: residual checks (the old test checked only that subspaces were non-empty) and the
    /// defective map, whose eigenvalue 0.5 has a 1-dimensional eigenspace.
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
                stats.Add(QuadraticSpaceAccuracyChecks.StandardEigenspaceError(A, Space.GetStandardEigenspaces(A)));
            }
            catch { stats.Add(10.0); }

            try
            {
                var D = QuadraticSpaceAccuracyChecks.DefectiveMap(_random, Dimensions);
                var eigenspaces = Space.GetStandardEigenspaces(D);
                var err = QuadraticSpaceAccuracyChecks.StandardEigenspaceError(D, eigenspaces);
                err += QuadraticSpaceAccuracyChecks.EigenspaceDimensionAt(eigenspaces, 0.5) == 1 ? 0.0 : 1.0;
                defectiveStats.Add(err);
            }
            catch { defectiveStats.Add(10.0); }
        }

        PrintResults("Standard Eigenspaces (random maps: structure + residual)", stats);
        PrintResults("Standard Eigenspaces (defective map: structure + residual)", defectiveStats);
    }

    // ---- NEW ----------------------------------------------------------------------------------------
    /// <summary>GetInvariantEigenspaces was never called by this evaluator.</summary>
    public void RunInvariantEigenspacesBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var defectiveStats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var A = _random.GetMathNetRealDenseMatrix(Dimensions, Dimensions);
                stats.Add(QuadraticSpaceAccuracyChecks.GeneralizedEigenspaceError(A, Space.GetInvariantEigenspaces(A)));
            }
            catch { stats.Add(10.0); }

            try
            {
                var D = QuadraticSpaceAccuracyChecks.DefectiveMap(_random, Dimensions);
                var eigenspaces = Space.GetInvariantEigenspaces(D);
                var err = QuadraticSpaceAccuracyChecks.GeneralizedEigenspaceError(D, eigenspaces);
                err += QuadraticSpaceAccuracyChecks.EigenspaceDimensionAt(eigenspaces, 0.5) == 2 ? 0.0 : 1.0;
                defectiveStats.Add(err);
            }
            catch { defectiveStats.Add(10.0); }
        }

        PrintResults("Invariant Eigenspaces (random maps: structure + invariance)", stats);
        PrintResults("Invariant Eigenspaces (defective map: structure + invariance)", defectiveStats);
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    public void RunGeneralizedEigenspacesBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var defectiveStats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var A = _random.GetMathNetRealDenseMatrix(Dimensions, Dimensions);
                stats.Add(QuadraticSpaceAccuracyChecks.GeneralizedEigenspaceError(A, Space.GetGeneralizedEigenspaces(A)));
            }
            catch { stats.Add(10.0); }

            try
            {
                var D = QuadraticSpaceAccuracyChecks.DefectiveMap(_random, Dimensions);
                var eigenspaces = Space.GetGeneralizedEigenspaces(D);
                var err = QuadraticSpaceAccuracyChecks.GeneralizedEigenspaceError(D, eigenspaces);
                err += QuadraticSpaceAccuracyChecks.EigenspaceDimensionAt(eigenspaces, 0.5) == 2 ? 0.0 : 1.0;
                defectiveStats.Add(err);
            }
            catch { defectiveStats.Add(10.0); }
        }

        PrintResults("Generalized Eigenspaces (random maps: structure + invariance)", stats);
        PrintResults("Generalized Eigenspaces (defective map: structure + invariance)", defectiveStats);
    }


    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>
    /// Coefficient matrices of the bivector helpers (the old version only checked results for null, which constructors
    /// never return): ZeroBivector = 0, BivectorFromOuterProduct(u, v) = u vᵀ − v uᵀ, BivectorFromSubspace = w(a bᵀ − b aᵀ),
    /// BivectorFromSubspaceSum([B, B]) = 2·BivectorFromSubspace(B), plus the 2D/3D constructors' grades.
    /// </summary>
    public void RunBivectorAndMultivectorBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var err = Space.ZeroBivector().CoefficientsMatrix.FrobeniusNorm();

            var u = Space.RandomVector(_random).BasisMatrix.Column(0);
            var v = Space.RandomVector(_random).BasisMatrix.Column(0);

            var wedge = u.OuterProduct(v) - v.OuterProduct(u);
            err += (Space.BivectorFromOuterProduct(u, v).CoefficientsMatrix - wedge).FrobeniusNorm();

            var sub = Space.BivectorSubspace(u, v);
            var a = sub.BasisMatrix.Column(0);
            var b = sub.BasisMatrix.Column(1);
            var expected = sub.Weight * (a.OuterProduct(b) - b.OuterProduct(a));

            err += (Space.BivectorFromSubspace(sub).CoefficientsMatrix - expected).FrobeniusNorm();
            err += (Space.BivectorFromSubspaceSum([sub, sub]).CoefficientsMatrix - 2.0 * expected).FrobeniusNorm();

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


    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>
    /// Random generator contracts (replaces four tests that checked only for null results and dimensions):
    /// RandomBivectorIsometryGeneratorMatrix is metric-skew for every signature (was checked only when Euclidean),
    /// both RandomOrthonormalMatrix overloads are isometries, RandomSimilitude(k, s) satisfies SᵀMS = s²M relative to
    /// ‖S‖² (the old absolute residual mis-scored boosted similitudes) with k normals, RandomBivector is skew.
    /// </summary>
    public void RunRandomSimilitudeBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
            stats.Add(QuadraticSpaceAccuracyChecks.RandomGeneratorsError(Space, Reference, _random));

        PrintResults("Random Generator Contracts (metric-skew, isometry, RandomSimilitude; 10 = exception)", stats);
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>
    /// Similitude(normals, s) = s·H(n₀)·H(n₁)⋯ against the reference reflections (the old test called RandomSimilitude
    /// instead and never passed explicit normals). Error = ‖R − s·ΠH‖_F/(s·max(1,‖ΠH‖_F)) + isometry error + |ScalingFactor − s|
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
                Matrix<double> product = DenseMatrix.CreateIdentity(Dimensions);

                for (var c = 0; c < k; c++)
                {
                    var normal = QuadraticSpaceAccuracyChecks.RandomNonNullNormal(Reference, _random, 1e-3);
                    normals.SetColumn(c, normal);
                    product *= QuadraticSpaceAccuracyChecks.ReferenceReflection(Reference, normal);
                }

                var sim = Space.Similitude(normals, scale);
                var R = sim.GetSimilarityMatrix();

                var err = (R - scale * product).FrobeniusNorm() / (scale * Math.Max(1.0, product.FrobeniusNorm()));
                err += QuadraticSpaceAccuracyChecks.IsometryError(Reference, R / scale);
                err += Math.Abs(sim.ScalingFactor - scale);
                stats.Add(err);
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("Similitude With Normals (‖R - s·ΠH(nᵢ)‖)", stats);
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>BasisSubspace for {0, n/2, n − 1} (the old {0, 2, 3} silently skipped every n ≤ 3 with zero error).</summary>
    public void RunBasisSubspaceParamsBenchmark()
    {
        var stats = new DataStatistics(1);
        var n = Dimensions;
        var indices = new[] { 0, n / 2, n - 1 }.Distinct().ToArray();

        var sub = Space.BasisSubspace(indices);
        var err = sub.SubspaceDimensions == indices.Length ? 0.0 : 1.0;

        if (sub.SubspaceDimensions == indices.Length)
            for (var r = 0; r < n; r++)
            for (var c = 0; c < indices.Length; c++)
                err += Math.Abs(sub.BasisMatrix[r, c] - (r == indices[c] ? 1.0 : 0.0));

        stats.Add(err);
        PrintResults("Basis Subspace From Indices", stats);
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>
    /// IsSameMetric must reject a space of the same dimension with a different signature (the old test compared with a
    /// space of a different dimension, rejected by the dimension check alone, and skipped n &lt; 3), and accept a space
    /// rebuilt with the same (p, q).
    /// </summary>
    public void RunSameMetricDifferentMetricsBenchmark()
    {
        var stats = new DataStatistics(1);
        var p = Space.PositiveDimensions;
        var q = Space.NegativeDimensions;

        var other = p > 0
            ? WittQuadraticSpace.Witt(p - 1, q + 1)
            : WittQuadraticSpace.Witt(p + 1, q - 1);

        var err = Space.IsSameMetric(other) ? 1.0 : 0.0;
        err += Space.IsSameMetric(WittQuadraticSpace.Witt(p, q)) ? 0.0 : 1.0;

        stats.Add(err);
        PrintResults("IsSameMetric (rejects same-dimension other signature, accepts rebuilt copy)", stats);
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>
    /// The counters against their definitions for every signature: NullPairCount = min(p, q), TailDimensions =
    /// EuclideanDimensions = |p − q|, TailSign = (p ≥ q ? +1 : −1), MetricRank = n, MetricEntryScale = 1, and the canonical
    /// equivalent ToMetricSpace() has p entries +1 and q entries −1. The old test asserted p ≥ q and
    /// EuclideanDimensions = p − q, both false for Witt(1, n − 1).
    /// </summary>
    public void RunWittSpecificPropertiesBenchmark()
    {
        var stats = new DataStatistics(1);
        var p = Space.PositiveDimensions;
        var q = Space.NegativeDimensions;
        var err = 0.0;

        if (p < 0 || q < 0 || p + q == 0) err += 1.0;
        if (Dimensions != p + q) err += 1.0;
        if (Space.NullPairCount != Math.Min(p, q)) err += 1.0;
        if (Space.TailDimensions != Math.Abs(p - q)) err += 1.0;
        if (Space.EuclideanDimensions != Math.Abs(p - q)) err += 1.0;
        if (Space.TailSign != (p >= q ? 1.0 : -1.0)) err += 1.0;
        if (Space.MetricRank != Dimensions) err += 1.0;
        if (Space.MetricEntryScale != 1.0) err += 1.0;

        try
        {
            var diagonal = Space.ToCanonicalSpace().GetMetricMatrixDiagonal();
            if (diagonal.Count(x => x == 1.0) != p) err += 1.0;
            if (diagonal.Count(x => x == -1.0) != q) err += 1.0;
        }
        catch { err += 1.0; }

        stats.Add(err);
        PrintResults("Witt-Specific Properties (counters for every signature)", stats);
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
            stats.Add(QuadraticSpaceAccuracyChecks.BladeTermsError(Space, _random, trial % (Dimensions + 1)));

        PrintResults("Subspace From Blade Terms (Plücker coordinates reproduced, all grades)", stats);
    }


    // ---- NEW ----------------------------------------------------------------------------------------
    /// <summary>
    /// −I and I are never anti-isometries; for p = q (no tail) the swap of each positive with a negative frame axis,
    /// F·P·F⁻¹, satisfies AᵀMA = −M and must be accepted. Never tested for Witt.
    /// </summary>
    public void RunAntiIsometryMapBenchmark()
    {
        var stats = new DataStatistics(1);
        var identity = DenseMatrix.CreateIdentity(Dimensions);

        var err = Space.IsAntiIsometryMap(-1.0 * identity) ? 1.0 : 0.0;
        err += Space.IsAntiIsometryMap(identity) ? 1.0 : 0.0;

        if (Reference.PositiveCount == Reference.NegativeCount)
        {
            var swap = new DenseMatrix(Dimensions, Dimensions);
            for (var i = 0; i < Reference.PositiveCount; i++)
            {
                swap[Reference.PositiveAxes[i], Reference.NegativeAxes[i]] = 1.0;
                swap[Reference.NegativeAxes[i], Reference.PositiveAxes[i]] = 1.0;
            }

            var antiIsometry = Reference.FromCanonicalOperator(swap);
            err += Space.IsAntiIsometryMap(antiIsometry) ? 0.0 : 1.0;
            err += Space.IsIsometryMap(antiIsometry) ? 1.0 : 0.0;
        }

        stats.Add(err);
        PrintResults("Anti-Isometry (rejects ±I, accepts the ± frame swap for p = q)", stats);
    }

    // ---- NEW ----------------------------------------------------------------------------------------
    /// <summary>
    /// Metric Gram–Schmidt with the reference Witt metric; GetMetricGramMatrix = diag(±1), IsMetricPseudoOrthonormal and
    /// IsMetricOrthonormal decide correctly, and both reject the basis with one column scaled by 1.01. Never tested for Witt.
    /// </summary>
    public void RunMetricOrthonormalityBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 3);
        var metric = Reference.Metric;

        for (var trial = 0; trial < Trials; trial++)
        {
            var ortho = DenseMatrix.OfMatrix(_random.GetMathNetRealDenseMatrix(Dimensions, k));
            var signs = new double[k];
            var nullPivot = false;

            for (var j = 0; j < k; j++)
            {
                for (var pass = 0; pass < 2; pass++)
                for (var i = 0; i < j; i++)
                {
                    if (signs[i] == 0.0) continue;
                    var ci = ortho.Column(i);
                    var projection = ortho.Column(j).DotProduct(metric * ci) / signs[i];
                    for (var r = 0; r < Dimensions; r++)
                        ortho[r, j] -= projection * ci[r];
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

        PrintResults("Metric Orthonormality (reference Gram–Schmidt; Gram + both predicates)", stats);
    }

    // ---- NEW ----------------------------------------------------------------------------------------
    /// <summary>
    /// AlignBases on pseudo-orthonormal frames (columns of R₀·H, HᵀMH = diag(±1)) related by an exact rotor. On the
    /// Euclidean path the second item is reflection normals, otherwise the isometry matrix. Never tested for Witt.
    /// Error = isometry error + ‖aligned − target‖_F/‖target‖_F + ‖T·source − aligned‖_F/‖target‖_F
    /// </summary>
    public void RunAlignBasesBenchmark()
    {
        var stats = new DataStatistics(Trials);
        var k = Math.Min(Dimensions, 3);
        var frame = Reference.Frame.SubMatrix(0, Dimensions, 0, k);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var source = QuadraticSpaceAccuracyChecks.ReferenceExp(QuadraticSpaceAccuracyChecks.RandomGenerator(Reference, _random, 1.0).Generator) * frame;
                var target = QuadraticSpaceAccuracyChecks.ReferenceExp(QuadraticSpaceAccuracyChecks.RandomGenerator(Reference, _random, 0.1).Generator) * source;

                var (aligned, map) = Space.AlignBases(source, target);

                var err = 0.0;
                if (aligned.RowCount != Dimensions || aligned.ColumnCount != k) err += 1.0;

                var T = Space.IsEuclidean ? Space.Similitude(map, 1.0).GetSimilarityMatrix() : map;

                if (T.RowCount != Dimensions || T.ColumnCount != Dimensions)
                {
                    err += 1.0;
                }
                else
                {
                    var targetNorm = target.FrobeniusNorm();
                    err += QuadraticSpaceAccuracyChecks.IsometryError(Reference, T);
                    err += (aligned - target).FrobeniusNorm() / targetNorm;
                    err += (T * source - aligned).FrobeniusNorm() / targetNorm;
                }

                stats.Add(err);
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("Align Bases (isometry + alignment + mapping error)", stats);
    }

    // ---- NEW ----------------------------------------------------------------------------------------
    /// <summary>
    /// The Witt ↔ canonical machinery every factorisation, exponential and logarithm goes through (never tested):
    /// (a) GetHadamardMatrix equals the documented frame bit for bit (entries ±√½ correctly rounded — the constant fix
    ///     noted in the library), GetHadamardMatrixInverse = Hᵀ bit for bit;
    /// (b) ToMetricSpace() is diag(+1ᵖ, −1^q) and HᵀMH equals it;
    /// (c) MapMatrixToCanonical(A) = HᵀAH, MapMatrixFromCanonical(A) = HAHᵀ, MapColumnVectorsTo/FromCanonical = HᵀX / HX,
    ///     round trips, ⟨u, v⟩_Witt = ⟨Hᵀu, Hᵀv⟩_canonical; without null pairs the maps are exact copies;
    /// (d) ToSylvesterSpace() has metric M and ToSylvesterSpace(U) has metric U·M·Uᵀ.
    /// </summary>
    public void RunWittCanonicalMapsBenchmark()
    {
        var n = Dimensions;
        var H = Reference.Frame;
        var Ht = H.Transpose();
        var r = Math.Min(Space.PositiveDimensions, Space.NegativeDimensions);

        var bitStats = new DataStatistics(1);
        var bits = BitMismatches(Space.GetHadamardMatrix(), H);
        bits += BitMismatches(Space.GetHadamardMatrixInverse(), Ht);

        var canonical = Space.ToCanonicalSpace();
        var canonicalDiagonal = DenseMatrix.OfDiagonalVector(canonical.GetMetricMatrixDiagonal());
        bits += BitMismatches(canonicalDiagonal, DenseMatrix.OfDiagonalArray(Reference.Signs));

        bitStats.Add(bits);
        PrintResults("Hadamard frame, inverse and canonical signature (bit mismatches)", bitStats);

        var stats = new DataStatistics(Trials);
        var copyStats = new DataStatistics(Trials);
        var sylvester = Space.ToSylvesterSpace();

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var A = _random.GetMathNetRealDenseMatrix(n, n);
                var X = _random.GetMathNetRealDenseMatrix(n, Math.Min(n, 3));
                var u = _random.GetMathNetRealVector(n);
                var v = _random.GetMathNetRealVector(n);

                var toCanonical = Space.MapMatrixToCanonical(A);
                var fromCanonical = Space.MapMatrixFromCanonical(A);
                var columnsTo = Space.MapColumnVectorsToCanonical(X);
                var columnsFrom = Space.MapColumnVectorsFromCanonical(X);

                var err = Relative(toCanonical, Ht * A * H);
                err += Relative(fromCanonical, H * A * Ht);
                err += Relative(columnsTo, Ht * X);
                err += Relative(columnsFrom, H * X);
                err += Relative(Space.MapMatrixFromCanonical(toCanonical), A);
                err += Relative(Space.MapColumnVectorsFromCanonical(columnsTo), X);

                err += (Ht * Space.MetricMatrix * H - canonicalDiagonal).FrobeniusNorm();
                err += Math.Abs(Space.InnerProduct(u, v) - canonical.InnerProduct(Ht * u, Ht * v)) / Math.Max(1.0, u.L2Norm() * v.L2Norm());

                err += Relative(sylvester.MetricMatrix, Reference.Metric);
                var U = QuadraticSpaceAccuracyChecks.RandomOrthonormalColumns(_random, n, n);
                err += Relative(Space.ToSylvesterSpace(U).MetricMatrix, U * Reference.Metric * U.Transpose());

                stats.Add(err);

                if (r == 0)
                    copyStats.Add(BitMismatches(toCanonical, A) + BitMismatches(fromCanonical, A) + BitMismatches(columnsTo, X) + BitMismatches(columnsFrom, X));
            }
            catch { stats.Add(10.0); }
        }

        PrintResults("Witt ↔ Canonical maps (vs Hᵀ·A·H etc., round trips, inner product, Sylvester frames)", stats);
        if (r == 0)
            PrintResults("Witt ↔ Canonical maps without null pairs are exact copies (bit mismatches)", copyStats);
    }

    // ---- NEW ----------------------------------------------------------------------------------------
    /// <summary>
    /// The internal Witt metric kernels, dense and non-dense paths, never tested: exact (bit-for-bit) for the swap/sign
    /// kernels — TransposeMultiplyMetric (AᵀM), ApplyMetricInPlaceToColumns (M·A), RightMultiplyByMetricInPlace and
    /// RightMultiplyByMetric (A·M), ApplyMetricInPlace (M·x), GetMetricWeightedColumnVectors on sparse input — and relative
    /// for the summing kernels TransposeMetricMultiply(A, v) = AᵀMv and (A, B) = AᵀMB.
    /// </summary>
    public void RunWittMetricKernelsBenchmark()
    {
        var exactStats = new DataStatistics(Trials);
        var sumStats = new DataStatistics(Trials);
        var n = Dimensions;
        var p = Math.Min(n, 3);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var A = DenseMatrix.OfMatrix(_random.GetMathNetRealDenseMatrix(n, p));
                var Asparse = Matrix<double>.Build.SparseOfMatrix(A);
                var square = DenseMatrix.OfMatrix(_random.GetMathNetRealDenseMatrix(n, n));
                var B = DenseMatrix.OfMatrix(_random.GetMathNetRealDenseMatrix(n, p));
                var v = DenseVector.OfVector(_random.GetMathNetRealVector(n));

                var exact = 0.0;

                var expectedAtM = DenseMatrix.OfMatrix(ReferenceLeftMultiply(A).Transpose());   // AᵀM = (M·A)ᵀ (M symmetric)
                exact += BitMismatches(Space.TransposeMultiplyMetric(A), expectedAtM);
                exact += BitMismatches(Space.TransposeMultiplyMetric(Asparse), expectedAtM);

                var columns = DenseMatrix.OfMatrix(A);
                Space.ApplyMetricInPlaceToColumns(columns);
                exact += BitMismatches(columns, ReferenceLeftMultiply(A));

                var rightInPlace = DenseMatrix.OfMatrix(square);
                Space.RightMultiplyByMetricInPlace(rightInPlace);
                var expectedRight = ReferenceRightMultiply(square);
                exact += BitMismatches(rightInPlace, expectedRight);
                exact += BitMismatches(Space.RightMultiplyByMetric(square), expectedRight);
                exact += BitMismatches(Space.RightMultiplyByMetric(Matrix<double>.Build.SparseOfMatrix(square)), expectedRight);

                var values = v.ToArray();
                Space.ApplyMetricInPlace(values.AsSpan());
                var expectedMv = ApplyReferenceMetric(v.ToArray());
                for (var i = 0; i < n; i++)
                    exact += values[i] == expectedMv[i] ? 0.0 : 1.0;

                exact += BitMismatches(Space.GetMetricWeightedColumnVectors(Asparse), ReferenceLeftMultiply(A));

                exactStats.Add(exact);

                var mv = DenseVector.OfArray(expectedMv);
                var expectedAtMv = A.TransposeThisAndMultiply(mv);
                var sum = (Space.TransposeMetricMultiply(A, v) - expectedAtMv).L2Norm() / Math.Max(1.0, expectedAtMv.L2Norm());
                sum += (Space.TransposeMetricMultiply(Asparse, RealVector.Build.SparseOfVector(v)) - expectedAtMv).L2Norm() / Math.Max(1.0, expectedAtMv.L2Norm());

                var expectedAtMB = A.TransposeThisAndMultiply(ReferenceLeftMultiply(B));
                sum += Relative(Space.TransposeMetricMultiply(A, B), expectedAtMB);
                sum += Relative(Space.TransposeMetricMultiply(Asparse, Matrix<double>.Build.SparseOfMatrix(B)), expectedAtMB);

                sumStats.Add(sum);
            }
            catch
            {
                exactStats.Add(10.0);
                sumStats.Add(10.0);
            }
        }

        PrintResults("Witt metric kernels — swap/sign kernels (bit mismatches, dense + sparse)", exactStats);
        PrintResults("Witt metric kernels — TransposeMetricMultiply (relative)", sumStats);
    }

    // ---- NEW ----------------------------------------------------------------------------------------
    /// <summary>
    /// The library's design principle (header of WittQuadraticSpace.cs): Witt runs the same algorithms as its Sylvester
    /// equivalent ToSylvesterSpace(), and without null pairs agrees bit for bit with Canonical.Euclidean /
    /// Canonical.AntiEuclidean. Checked: exponentials, isometry factorisations, logarithms and IsBivectorExp decisions vs
    /// the Sylvester equivalent (relative / identical decisions); without null pairs, inner products, Gram matrices, the
    /// normals of SimilitudeFromBivectorIsometryGeneratorMatrix and the coefficient projection vs canonical (bitwise).
    /// </summary>
    public void RunRepresentationConsistencyBenchmark()
    {
        var sylvester = Space.ToSylvesterSpace();
        var r = Math.Min(Space.PositiveDimensions, Space.NegativeDimensions);
        CanonicalQuadraticSpace? canonical = r == 0
            ? (Space.PositiveDimensions > 0 ? CanonicalQuadraticSpace.Euclidean(Dimensions) : CanonicalQuadraticSpace.AntiEuclidean(Dimensions))
            : null;

        var deviationStats = new DataStatistics(Trials);
        var decisionStats = new DataStatistics(Trials);
        var bitStats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var (_, L) = QuadraticSpaceAccuracyChecks.RandomGenerator(Reference, _random, 0.5);
                var R = QuadraticSpaceAccuracyChecks.ReferenceExp(L);

                var deviation = Relative(
                    Space.SimilitudeFromBivectorIsometryGeneratorMatrix(L).GetSimilarityMatrix(),
                    sylvester.SimilitudeFromBivectorIsometryGeneratorMatrix(L).GetSimilarityMatrix());

                deviation += Relative(
                    Space.SimilitudeFromIsometryMatrix(R, 1.0).GetSimilarityMatrix(),
                    sylvester.SimilitudeFromIsometryMatrix(R, 1.0).GetSimilarityMatrix());

                deviation += Relative(
                    Space.BivectorIsometryGeneratorMatrixFromRotorMatrix(R),
                    sylvester.BivectorIsometryGeneratorMatrixFromRotorMatrix(R));

                deviationStats.Add(deviation);

                var decisions = 0.0;
                var reflection = QuadraticSpaceAccuracyChecks.ReferenceReflection(Reference, QuadraticSpaceAccuracyChecks.RandomNonNullNormal(Reference, _random, 0.25));
                decisions += Space.IsBivectorExp(R) == sylvester.IsBivectorExp(R) ? 0.0 : 1.0;
                decisions += Space.IsBivectorExp(reflection) == sylvester.IsBivectorExp(reflection) ? 0.0 : 1.0;
                if (Reference.PositiveCount > 0 && Reference.NegativeCount > 0)
                {
                    var flip = QuadraticSpaceAccuracyChecks.PositiveNegativeFlipIsometry(Reference, _random);
                    decisions += Space.IsBivectorExp(flip) == sylvester.IsBivectorExp(flip) ? 0.0 : 1.0;
                }
                decisionStats.Add(decisions);

                if (canonical is not null)
                {
                    var bits = 0.0;
                    var u = DenseVector.OfArray(QuadraticSpaceAccuracyChecks.RandomWideRangeArray(_random, Dimensions));
                    var v = DenseVector.OfArray(QuadraticSpaceAccuracyChecks.RandomWideRangeArray(_random, Dimensions));
                    bits += Space.InnerProduct(u, v) == canonical.InnerProduct(u, v) ? 0.0 : 1.0;

                    var basis = _random.GetMathNetRealDenseMatrix(Dimensions, Math.Min(Dimensions, 4));
                    bits += BitMismatches(Space.GetMetricGramMatrix(basis), canonical.GetMetricGramMatrix(basis));

                    bits += BitMismatches(
                        Space.SimilitudeFromBivectorIsometryGeneratorMatrix(L).ReflectionVectorsMatrix,
                        canonical.SimilitudeFromBivectorIsometryGeneratorMatrix(L).ReflectionVectorsMatrix);

                    var perturbed = L + 1e-3 * _random.GetMathNetRealDenseMatrix(Dimensions, Dimensions);
                    bits += BitMismatches(
                        Space.BivectorCoefficientsFromIsometryGeneratorMatrix(perturbed),
                        canonical.BivectorCoefficientsFromIsometryGeneratorMatrix(perturbed));

                    bitStats.Add(bits);
                }
            }
            catch
            {
                deviationStats.Add(10.0);
                decisionStats.Add(10.0);
                if (canonical is not null) bitStats.Add(10.0);
            }
        }

        PrintResults("Witt vs Sylvester equivalent (exp / factorisation / log, relative)", deviationStats);
        PrintResults("Witt vs Sylvester equivalent (IsBivectorExp disagreements)", decisionStats);
        if (canonical is not null)
            PrintResults("Witt without null pairs vs Canonical (bit mismatches)", bitStats);
    }


    // ---- NEW (shared checks) ------------------------------------------------------------------------
    public void RunExpImageDecisionBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try { stats.Add(QuadraticSpaceAccuracyChecks.ExpImageDecisionErrors(Space, Reference, _random)); }
            catch { stats.Add(10.0); }
        }

        PrintResults("IsBivectorExp (identity component, real-log decisions)", stats);
    }

    public void RunIsometryFactorizationStressBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
            stats.Add(QuadraticSpaceAccuracyChecks.IsometryFactorizationError(Space, Reference, _random, trial));

        PrintResults("Isometry Factorization Stress (reconstruction + parity; 10 = exception)", stats);
    }

    public void RunInputValidationContractsBenchmark()
    {
        var stats = new DataStatistics(1);

        try { stats.Add(QuadraticSpaceAccuracyChecks.InputValidationErrors(Space, Reference, _random)); }
        catch { stats.Add(100.0); }

        PrintResults("Input Validation Contracts (unmet expectations)", stats);
    }

    public void RunPlaneExponentialBranchesBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
            stats.Add(QuadraticSpaceAccuracyChecks.PlaneExponentialBranchesError(Space, Reference, _random));

        PrintResults("Similitude From Bivector — every PlaneExponential branch (worst case per trial)", stats);
    }

    /// <summary>InnerProduct is Dot(u, M·v) with the exact pair swap (documented lane order, bit for bit).</summary>
    public void RunKernelDeterminismBenchmark()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
            stats.Add(QuadraticSpaceAccuracyChecks.KernelDeterminismMismatches(Space, ApplyReferenceMetric, _random));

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
                var (mismatches, deviation) = QuadraticSpaceAccuracyChecks.StoragePathConsistency(Space, _random);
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

    public static void RunFullBenchmarks(int trials = 1000, int seed = 42, int minDimensions = 2, int maxDimensions = 12)
    {
        foreach (var (name, s) in GetSpaces(minDimensions, maxDimensions))
            new WittSpaceAccuracyEvaluator(s, name, trials, seed).RunFullBenchmark();
    }

    public static void RunFullBenchmarks(int[] dimensionsList, int trials = 1000, int seed = 42)
    {
        foreach (var n in dimensionsList)
        foreach (var (name, s) in GetSpaces(n, n))
            new WittSpaceAccuracyEvaluator(s, name, trials, seed).RunFullBenchmark();
    }


    private readonly Random _random = new Random(seed + space.Dimensions);

    public WittQuadraticSpace Space { get; } = space;
    public string SpaceName { get; } = spaceName;
    public int Dimensions { get; } = space.Dimensions;
    public int Trials { get; } = trials;
    public double DisplayTolerance { get; set; } = 1e-7;


// ---------------------------------------------------------------------
    // 1. Metric properties
    // ---------------------------------------------------------------------

    // REPLACE
    // The old test hard-coded IsDiagonal = false, IsNonDiagonal = true and IsCanonical = true for every
    // signature, and IsMinkowski = (q == 1). WittQuadraticSpace documents that its flags describe the metric
    // matrix in the user's coordinates: the Witt matrix is diagonal (and then canonical, ±I) only without
    // null pairs, and it is "Minkowski" (diag(+1, …, +1, −1)) only for the 1-dimensional diag(−1). So every
    // Euclidean space scored 2 (IsDiagonal, IsNonDiagonal) and every Minkowski space scored 2 (IsCanonical,
    // IsMinkowski). The expected flags are now derived from the metric matrix itself, independently of the
    // library's own counters, and the definiteness / Galilean flags are checked too.
    public void RunMetricPropertiesBenchmark()
    {
        var stats = new DataStatistics(1);
        var p = Space.PositiveDimensions;
        var q = Space.NegativeDimensions;
        var n = Dimensions;
        var M = Space.MetricMatrix;
        var err = 0.0;

        // Independent reading of the metric matrix.
        var isDiagonal = true;
        for (var j = 0; j < n && isDiagonal; j++)
        for (var i = 0; i < n; i++)
        {
            if (i != j && M[i, j] != 0.0)
            {
                isDiagonal = false;
                break;
            }
        }

        var isCanonical = false;
        var isMinkowski = false;
        if (isDiagonal)
        {
            var entriesAreSigns = true;
            var negativeCount = 0;
            for (var i = 0; i < n; i++)
            {
                var d = M[i, i];
                if (d == -1.0) negativeCount++;
                else if (d != 1.0) entriesAreSigns = false;
            }

            // A diagonal Witt metric is ±I, which is canonical.
            isCanonical = entriesAreSigns;

            // diag(+1, …, +1, −1): exactly one −1, in the last position.
            isMinkowski = entriesAreSigns && negativeCount == 1 && M[n - 1, n - 1] == -1.0;
        }

        if (n != p + q) err += 1.0;
        if (Space.EuclideanDimensions != Math.Abs((int)(p - q))) err += 1.0;
        if (Space.NullPairCount != Math.Min((int)p, (int)q)) err += 1.0;

        if (Space.IsDiagonal != isDiagonal) err += 1.0;
        if (Space.IsNonDiagonal != !isDiagonal) err += 1.0;
        if (Space.IsCanonical != isCanonical) err += 1.0;
        if (Space.IsMinkowski != isMinkowski) err += 1.0;
        if (Space.IsGalilean) err += 1.0;

        if (Space.IsEuclidean != (q == 0)) err += 1.0;
        if (Space.IsNonEuclidean != (q > 0)) err += 1.0;
        if (Space.IsPositiveDefinite != (q == 0)) err += 1.0;
        if (Space.IsNegativeDefinite != (p == 0)) err += 1.0;
        if (Space.IsDefinite != (p == 0 || q == 0)) err += 1.0;
        if (!Space.IsPseudoEuclidean) err += 1.0;
        if (Space.IsDegenerate) err += 1.0;
        if (Space.MetricMatrixKind != QuadraticSpaceMetricMatrixKind.Witt) err += 1.0;

        stats.Add(err);
        PrintResults("Metric Properties Consistency", stats);
    }


    // ---------------------------------------------------------------------
    // 5. Isometry / similarity
    // ---------------------------------------------------------------------

    // REPLACE
    // EstimateSimilarityScale returns s (the factor of A = s·R), not s². The library changed this on purpose
    // so it agrees with Similitude.ScalingFactor and SimilitudeFromSimilarityMatrix; s² is now
    // EstimateSimilarityScaleSquared. The old test compared s with s², so its error was s(s − 1) ∈ [0, 2] —
    // exactly the 1e-2 … 2 range reported. Both estimators are now checked, as relative errors, on a
    // non-trivial similarity s·exp(B) instead of only s·I.
    public void RunEstimateSimilarityScaleBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var scale = 1.0 + _random.NextDouble();
                var R = (Space.RandomBivector(_random) * 0.1).ExpAsMatrix();
                var S = scale * R;

                var err = Math.Abs(Space.EstimateSimilarityScale(S) - scale) / scale;
                err += Math.Abs(Space.EstimateSimilarityScaleSquared(S) - scale * scale) / (scale * scale);

                stats.Add(err);
            }
            catch { stats.Add(10.0); }
        }
        PrintResults("Estimate Similarity Scale", stats);
    }


    // ---------------------------------------------------------------------
    // 10. Eigenspaces / coordinate transform / export
    // ---------------------------------------------------------------------

    // REPLACE
    // GetMetricCoordinateTransform follows the contract shared by Canonical, Euclidean and Sylvester: it
    // returns L with M = LᵀL for a positive-definite metric and null otherwise (an indefinite metric has no
    // real factor of that form). The old test compared L with M, which only holds by coincidence for the
    // Euclidean Witt space (L = M = I), and dereferenced the documented null for every space with q > 0 —
    // the NullReferenceException that aborted the run at Minkowski(4).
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
                var M = Space.MetricMatrix;
                err = (LT.TransposeThisAndMultiply(LT) - M).FrobeniusNorm() / Math.Max(1.0, M.FrobeniusNorm());
            }
        }
        else
        {
            err = LT is null ? 0.0 : 1.0;
        }

        stats.Add(err);
        PrintResults("Metric Coordinate Transform (LᵀL = M; null if not positive definite)", stats);
    }


    // ---------------------------------------------------------------------
    // 15. Storage / tolerances / misc
    // ---------------------------------------------------------------------

    // REPLACE
    // Minkowski(n) is Witt(n − 1, 1): the matrix has one null pair, so IsMinkowski (a flag about the matrix
    // in the user's coordinates, see RunMetricPropertiesBenchmark) is false by design — the old check
    // !m.IsMinkowski scored 1 for every n ≥ 4. The test now checks what the factory promises: the
    // signature (n − 1, 1), one null pair, and a canonical equivalent with n − 1 entries +1 and one −1. It
    // also checks the Witt(p, q) factory against the evaluated space and the tolerance overloads.
    public void RunFactoryMethodsBenchmark()
    {
        var stats = new DataStatistics(1);
        var err = 0.0;
        var dim = Dimensions;

        var e = WittQuadraticSpace.Euclidean(dim);
        if (e.Dimensions != dim || e.PositiveDimensions != dim || e.NegativeDimensions != 0) err += 1.0;
        if (!e.IsEuclidean || e.NullPairCount != 0) err += 1.0;

        var eTol = WittQuadraticSpace.Euclidean((int)dim, (NumericalLinearAlgebraTolerances)Space.Tolerances);
        if (eTol.Dimensions != dim || !eTol.IsSameMetric(e)) err += 1.0;

        if (dim >= 2)
        {
            var m = WittQuadraticSpace.Minkowski(dim);
            if (m.Dimensions != dim || m.PositiveDimensions != dim - 1 || m.NegativeDimensions != 1) err += 1.0;
            if (m.NullPairCount != 1 || m.IsEuclidean || m.IsDefinite) err += 1.0;

            var canonicalDiagonal = m.ToCanonicalSpace().GetMetricMatrixDiagonal();
            var plusCount = 0;
            var minusCount = 0;
            for (var i = 0; i < dim; i++)
            {
                if (canonicalDiagonal[i] == 1.0) plusCount++;
                else if (canonicalDiagonal[i] == -1.0) minusCount++;
            }
            if (plusCount != dim - 1 || minusCount != 1) err += 1.0;

            var mTol = WittQuadraticSpace.Minkowski((int)dim, (NumericalLinearAlgebraTolerances)Space.Tolerances);
            if (!mTol.IsSameMetric(m)) err += 1.0;
        }

        var w = WittQuadraticSpace.Witt(Space.PositiveDimensions, Space.NegativeDimensions);
        if (w.Dimensions != dim || !w.IsSameMetric(Space)) err += 1.0;
        if ((w.MetricMatrix - Space.MetricMatrix).FrobeniusNorm() != 0.0) err += 1.0;

        stats.Add(err);
        PrintResults("Factory Methods", stats);
    }
    
    
    // ---------------------------------------------------------------------
    // 1. Metric properties
    // ---------------------------------------------------------------------
    


    public void RunMetricMatrixInverseBenchmark()
    {
        var stats = new DataStatistics(1);
        var M = Space.MetricMatrix;
        var Minv = Space.MetricMatrixInverse;
        var err = (M - Minv).FrobeniusNorm();
        err += (M * Minv - DenseMatrix.CreateIdentity(Dimensions)).FrobeniusNorm();
        stats.Add(err);
        PrintResults("Metric Matrix Inverse = Self (M² = I)", stats);
    }

    public void RunMetricMatrixDeterminantBenchmark()
    {
        var stats = new DataStatistics(1);
        var det = Space.MetricMatrixDeterminant;
        var q = Space.NegativeDimensions;
        var expected = q % 2 == 0 ? 1.0 : -1.0;
        var err = Math.Abs(det.Value - expected);
        err += Math.Abs(det.ValueInverse - expected);
        err += Math.Abs((double)det.LogOfAbs);
        stats.Add(err);
        PrintResults("Metric Determinant = (-1)^q", stats);
    }


    // ---------------------------------------------------------------------
    // 2. Inner product / norm / distance
    // ---------------------------------------------------------------------

    public void RunNormSquaredBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            var v = _random.GetMathNetRealVector(Dimensions);
            stats.Add(Math.Abs((double)(Space.NormSquared(v) - Space.InnerProduct(v, v))));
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
            stats.Add(Math.Abs((double)(Space.DistanceSquared(u, v) - Space.InnerProduct(diff, diff))));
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
            var dErr = Math.Abs(Space.Distance(u, v) - Math.Sqrt(Math.Abs((double)dSq)));
            var nSq = Space.NormSquared(u);
            var nErr = Math.Abs(Space.Norm(u) - Math.Sqrt(Math.Abs((double)nSq)));
            stats.Add(dErr + nErr);
        }
        PrintResults("Distance/Norm Relation", stats);
    }


    // ---------------------------------------------------------------------
    // 3. Basis
    // ---------------------------------------------------------------------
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
        var indices = Enumerable.Range(0, Math.Min((int)Dimensions, 3)).ToArray();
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
            for (var k = 1; k <= Math.Min((int)Dimensions, 4); k++)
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


    // ---------------------------------------------------------------------
    // 4. Metric-weighted
    // ---------------------------------------------------------------------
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
        var cols = Math.Min((int)Dimensions, 5);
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
        var cols = Math.Min((int)Dimensions, 4);
        for (var trial = 0; trial < Trials; trial++)
        {
            var B = _random.GetMathNetRealDenseMatrix(Dimensions, cols);
            var expected = B.TransposeThisAndMultiply((Matrix<double>)Space.MetricMatrix) * B;
            stats.Add((Space.GetMetricGramMatrix(B) - expected).FrobeniusNorm());
        }
        PrintResults("Metric Gram Matrix", stats);
    }

    public void RunReciprocalFrameBenchmark()
    {
        if (Space.IsDegenerate) return;
        var stats = new DataStatistics(Trials);
        var cols = Math.Min((int)Dimensions, 4);
        for (var trial = 0; trial < Trials; trial++)
        {
            var A = _random.GetMathNetRealDenseMatrix(Dimensions, cols);
            var Arec = Space.GetReciprocalFrame(A);
            var check = A.TransposeThisAndMultiply((Matrix<double>)Space.MetricMatrix) * Arec;
            stats.Add((check - DenseMatrix.CreateIdentity(cols)).FrobeniusNorm());
        }
        PrintResults("Reciprocal Frame", stats);
    }


    // ---------------------------------------------------------------------
    // 5. Isometry / similarity
    // ---------------------------------------------------------------------

    public void RunIsometryMapRejectionBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            var A = _random.GetMathNetRealDenseMatrix(Dimensions, Dimensions);
            stats.Add(Space.IsIsometryMap(A) ? 1.0 : 0.0);
        }
        PrintResults("IsIsometryMap on random matrix (false-positive)", stats);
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

    public void RunSimilarityMapDetectionBenchmark()
    {
        var stats = new DataStatistics(1);
        var S = 2.0 * DenseMatrix.CreateIdentity(Dimensions);
        var isSim = Space.IsSimilarityMap(S, out var sigma);
        stats.Add((isSim ? 0.0 : 1.0) + (double.IsNaN(sigma) ? 1.0 : 0.0));
        PrintResults("Similarity Map Detection", stats);
    }


    // ---------------------------------------------------------------------
    // 6. Optimal rotations
    // ---------------------------------------------------------------------


    // ---------------------------------------------------------------------
    // 7. Subspace creation
    // ---------------------------------------------------------------------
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
        var k = Math.Min((int)Dimensions, 3);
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
            var cols = sub.BasisMatrix.EnumerateColumns().ToList<RealVector>();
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
            for (var c = 0; c < hyper.BasisMatrix.ColumnCount; c++)
                err += Math.Abs(normal.DotProduct(hyper.BasisMatrix.Column(c)));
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
            stats.Add(err);
        }
        PrintResults("Bivector Subspace From Matrix", stats);
    }


    // ---------------------------------------------------------------------
    // 8. Similitude methods
    // ---------------------------------------------------------------------

    public void RunSimilitudeFromIsometryMatrixBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var R = (Space.RandomBivector(_random) * 0.1).ExpAsMatrix();
                var R2 = Space.SimilitudeFromIsometryMatrix(R, 1.0).GetSimilarityMatrix();
                stats.Add((R - R2).FrobeniusNorm());
            }
            catch { stats.Add(10.0); }
        }
        PrintResults("Similitude From Isometry Matrix Roundtrip", stats);
    }

    public void RunSimilitudeFromSimilarityMatrixBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var R = (Space.RandomBivector(_random) * 0.1).ExpAsMatrix();
                var S = 1.5 * R;
                var sim = Space.SimilitudeFromSimilarityMatrix(S);
                var err = (S - sim.GetSimilarityMatrix()).FrobeniusNorm();
                err += Math.Abs(sim.ScalingFactor - 1.5);
                stats.Add(err);
            }
            catch { stats.Add(10.0); }
        }
        PrintResults("Similitude From Similarity Matrix", stats);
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


    // ---------------------------------------------------------------------
    // 9. Rotor roundtrips / generator conversion
    // ---------------------------------------------------------------------


    // ---------------------------------------------------------------------
    // 10. Eigenspaces / coordinate transform / export
    // ---------------------------------------------------------------------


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


    // ---------------------------------------------------------------------
    // 11. Base-space properties
    // ---------------------------------------------------------------------

    public void RunMetricMatrixAccessorConsistencyBenchmark()
    {
        var stats = new DataStatistics(1);
        var err = (Space.GetMetricMatrix() - Space.MetricMatrix).FrobeniusNorm();
        err += (Space.GetMetricMatrixInverse() - Space.MetricMatrixInverse).FrobeniusNorm();
        err += (Space.GetMetricMatrixInverse() - Space.MetricMatrix).FrobeniusNorm();
        stats.Add(err);
        PrintResults("Metric Matrix Accessor Consistency", stats);
    }

    public void RunInversePseudoscalarWeightBenchmark()
    {
        var stats = new DataStatistics(1);
        var weight = Space.InversePseudoscalarWeight();
        var detInv = Space.MetricMatrixDeterminant.ValueInverse;
        var expected = ((int)Dimensions).ReverseIsNegativeOfGrade() ? -detInv : detInv;
        stats.Add(double.IsInfinity(expected) ? 0.0 : Math.Abs((double)(weight - expected)));
        PrintResults("Inverse Pseudoscalar Weight", stats);
    }

    public void RunSameMetricBenchmark()
    {
        var stats = new DataStatistics(1);
        stats.Add(Space.IsSameMetric(Space) ? 0.0 : 1.0);
        PrintResults("Same-Metric Reflexivity", stats);
    }


    // ---------------------------------------------------------------------
    // 12. Utility subspaces
    // ---------------------------------------------------------------------
    public void RunZeroSubspacesBenchmark()
    {
        var stats = new DataStatistics(1);
        var sz = Space.ScalarZero();
        var err = (sz.SubspaceDimensions == 0 ? 0.0 : 1.0) + Math.Abs((double)sz.Weight);
        var vz = Space.VectorZero();
        err += (vz.SubspaceDimensions == 0 ? 0.0 : 1.0) + Math.Abs((double)vz.Weight);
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
        var all = Space.BasisSubspaces().ToList<WittSubspace>();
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
        var k = Math.Min((int)Dimensions, 2);
        for (var trial = 0; trial < Trials; trial++)
        {
            var m = _random.GetMathNetRealDenseMatrix(Dimensions, k);
            var err = 0.0;
            err += Space.SubspaceFromColumns(m.ToArray()).SubspaceDimensions == k ? 0.0 : 1.0;
            err += Space.SubspaceFromRows(m.Transpose().ToArray()).SubspaceDimensions == k ? 0.0 : 1.0;
            err += Space.Subspace(m.EnumerateColumns().ToList()).SubspaceDimensions == k ? 0.0 : 1.0;
            stats.Add(err);
        }
        PrintResults("Subspace From Rows/Columns/Enumerable", stats);
    }


    // ---------------------------------------------------------------------
    // 13. Bivector / multivector
    // ---------------------------------------------------------------------

    public void RunBivectorFromCoefficientsMatrixBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            var biv = Space.RandomBivector(_random);
            var biv2 = Space.BivectorFromCoefficientsMatrix(biv.CoefficientsMatrix);
            stats.Add((biv.CoefficientsMatrix - biv2.CoefficientsMatrix).FrobeniusNorm());
        }
        PrintResults("Bivector From Coefficients Matrix Roundtrip", stats);
    }

    public void RunBivectorFromIsometryGeneratorMatrixBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            var biv = Space.RandomBivector(_random);
            var L = biv.GetIsometryGeneratorMatrix();
            var biv2 = Space.BivectorFromIsometryGeneratorMatrix(L);
            stats.Add((biv.CoefficientsMatrix - biv2.CoefficientsMatrix).FrobeniusNorm());
        }
        PrintResults("Bivector From Isometry Generator Matrix Roundtrip", stats);
    }

    public void RunBivectorFromOuterProductBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            var u = _random.GetMathNetRealVector(Dimensions);
            var v = _random.GetMathNetRealVector(Dimensions);
            var biv = Space.BivectorFromOuterProduct(u, v);
            var expected = u.ToColumnMatrix() * v.ToRowMatrix() - v.ToColumnMatrix() * u.ToRowMatrix();
            stats.Add((biv.CoefficientsMatrix - expected).FrobeniusNorm());
        }
        PrintResults("Bivector From Outer Product", stats);
    }

    public void RunBivectorFromSubspaceBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            var sub = Space.RandomBivectorSubspace(_random);
            var biv = Space.BivectorFromSubspace(sub);
            var u = sub.BasisMatrix.Column(0);
            var v = sub.BasisMatrix.Column(1);
            var expected = (u.ToColumnMatrix() * v.ToRowMatrix() - v.ToColumnMatrix() * u.ToRowMatrix()) * sub.Weight;
            stats.Add((biv.CoefficientsMatrix - expected).FrobeniusNorm());
        }
        PrintResults("Bivector From Subspace", stats);
    }

    public void RunBivectorFromSubspaceSumBenchmark()
    {
        var stats = new DataStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            var s1 = Space.RandomBivectorSubspace(_random);
            var s2 = Space.RandomBivectorSubspace(_random);
            var biv = Space.BivectorFromSubspaceSum([s1, s2]);
            var b1 = Space.BivectorFromSubspace(s1);
            var b2 = Space.BivectorFromSubspace(s2);
            stats.Add((biv.CoefficientsMatrix - (b1.CoefficientsMatrix + b2.CoefficientsMatrix)).FrobeniusNorm());
        }
        PrintResults("Bivector From Subspace Sum", stats);
    }


    // ---------------------------------------------------------------------
    // 14. Random generators
    // ---------------------------------------------------------------------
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
            var k = Math.Min((int)Dimensions, 3);
            err += Space.RandomSubspace(k, _random).SubspaceDimensions == k ? 0.0 : 1.0;
            stats.Add(err);
        }
        PrintResults("Random Generators", stats);
    }


    // ---------------------------------------------------------------------
    // 15. Storage / tolerances / misc
    // ---------------------------------------------------------------------
    public void RunStorageKindBenchmark()
    {
        var stats = new DataStatistics(1);
        stats.Add(Space.MetricMatrixKind == QuadraticSpaceMetricMatrixKind.Witt ? 0.0 : 1.0);
        PrintResults("Storage Kind Is Witt", stats);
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
            var array = Enumerable.Range(0, Dimensions).Select<int, double>(_ => _random.NextDouble()).ToArray();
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
                err += Math.Abs((double)sub2.BasisMatrix.Column(0)[Dimensions - 1]);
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


    // ---------------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------------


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
