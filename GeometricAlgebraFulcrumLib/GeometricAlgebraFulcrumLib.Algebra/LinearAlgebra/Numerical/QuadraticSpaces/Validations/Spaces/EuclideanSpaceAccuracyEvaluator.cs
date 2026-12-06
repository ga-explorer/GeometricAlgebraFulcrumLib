using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Basis;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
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

// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Spaces;

using RealVector = Vector<double>;

public class EuclideanSpaceAccuracyEvaluator(int dimensions, int trials = 1000, int seed = 42)
{
    // ---- NEW ----------------------------------------------------------------------------------------

    private ReferenceMetricContext Reference
        => field ??= ReferenceMetricContext.FromDiagonalSigns(Enumerable.Repeat(1.0, Dimensions).ToArray());

    /// <summary>The only place that constructs an angle (adapt if the library's factory has another name).</summary>
    private static LinFloat64PolarAngle PolarAngle(double radians)
        => radians.RadiansToPolarAngle();

    /// <summary>I + (cos θ − 1)(a aᵀ + b bᵀ) + sin θ (b aᵀ − a bᵀ): rotates a toward b by θ, fixes span(a, b)^⊥.</summary>
    private static Matrix<double> ReferencePlaneRotation(RealVector a, RealVector b, double theta)
    {
        var n = a.Count;
        return DenseMatrix.CreateIdentity(n)
               + (Math.Cos(theta) - 1.0) * (a.OuterProduct(a) + b.OuterProduct(b))
               + Math.Sin(theta) * (b.OuterProduct(a) - a.OuterProduct(b));
    }

    /// <summary>2·B·Bᵀ − I for orthonormal B (reflection in span B; −I for B empty).</summary>
    private static Matrix<double> ReferenceSubspaceReflection(Matrix<double> orthonormalBasis, int n)
    {
        var identity = DenseMatrix.CreateIdentity(n);
        return orthonormalBasis.ColumnCount == 0
            ? -1.0 * identity
            : 2.0 * orthonormalBasis.TransposeAndMultiply(orthonormalBasis) - identity;
    }

    /// <summary>Residual of span equality: ‖(I − P_B)X‖/‖X‖ + ‖(I − P_X)B‖/‖B‖ (+1 if the dimensions differ).</summary>
    private static double SpanMismatch(Matrix<double> basis, Matrix<double> expected)
    {
        if (basis.ColumnCount != expected.ColumnCount)
            return 1.0;

        if (expected.ColumnCount == 0)
            return 0.0;

        static double Residual(Matrix<double> b, Matrix<double> x)
            => (x - b * (b.PseudoInverse() * x)).FrobeniusNorm() / Math.Max(x.FrobeniusNorm(), double.Epsilon);

        return Residual(basis, expected) + Residual(expected, basis);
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


    // ---- REPLACE ------------------------------------------------------------------------------------
    public void RunFullBenchmark()
    {
        Console.WriteLine($"--- Accuracy Benchmark: EuclideanQuadraticSpace (dim={Dimensions}) over {Trials} trials ---");

        // 1. Metric properties and matrix consistency
        RunMetricMatrixStructureBenchmark();
        RunMetricMatrixInverseBenchmark();
        RunMetricMatrixDeterminantBenchmark();

        // 2. Inner product, norm, distance
        RunInnerProductFormulaBenchmark();
        RunNormSquaredConsistencyBenchmark();
        RunDistanceSquaredFormulaBenchmark();
        RunDistanceNormRelationBenchmark();
        RunNullVectorDetectionBenchmark();

        // 3. Basis and subspace construction
        RunBasisVectorBenchmark();
        RunBasisColumnVectorsBenchmark();
        RunConcatenateBasesBenchmark();

        // 4. Metric-weighted operations
        RunMetricWeightedVectorBenchmark();
        RunMetricWeightedColumnsBenchmark();
        RunMetricGramMatrixBenchmark();
        RunReciprocalFrameBenchmark();

        // 5. Orthogonality and alignment
        RunMetricOrthonormalityBenchmark();
        RunAlignBasesBenchmark();

        // 6. Isometry and similarity checks
        RunIsometryMapBenchmark();
        RunIsometryMapRejectionBenchmark();
        RunAntiIsometryMapBenchmark();
        RunAntiIsometryMapRobustnessBenchmark();
        RunSimilarityMapRatioBenchmark();
        RunSimilarityMapRatioRobustnessBenchmark();
        RunEstimateSimilarityScaleBenchmark();
        RunExpImageDecisionBenchmark();

        // 7. Optimal rotation methods
        RunOptimalFrameRotationMatrixBenchmark();
        RunOptimalSubspaceRotationMatrixBenchmark();
        RunOptimalFrameRotationMatrixViaNewtonBenchmark();
        RunOptimalFrameMapsBenchmark();

        // 8. Subspace creation methods
        RunScalarAndPseudoscalarBenchmark();
        RunSubspaceAndVectorBenchmark();
        RunHyperplaneFromEuclideanNormalBenchmark();
        RunBivectorSubspaceFromMatrixBenchmark();

        // 9. Similitude and bivector methods
        RunSimilitudeFromBivectorMatrixBenchmark();
        RunSimilitudeFromIsometryMatrixBenchmark();
        RunIsometryFactorizationStressBenchmark();
        RunSimilitudeFromSimilarityMatrixBenchmark();
        RunSimilitudeFromBivectorBenchmark();
        RunPlaneExponentialBranchesBenchmark();
        RunIdentitySimilitudeBenchmark();

        // 10. Rotor <-> bivector roundtrips and generator conversion
        RunBivectorFromRotorMatrixRoundtripBenchmark();
        RunBivectorFromRotorSimilitudeBenchmark();
        RunBivectorGeneratorConversionBenchmark();

        // 11. Eigenspace methods (generic)
        RunStandardEigenspacesBenchmark();
        RunInvariantEigenspacesBenchmark();
        RunGeneralizedEigenspacesBenchmark();

        // 12. Metric coordinate transform
        RunMetricCoordinateTransformBenchmark();

        // 13. Text / LaTeX export robustness
        RunGaTextAndLaTeXBenchmark();

        // 14. Base space properties & metrics
        RunValidityAndMatrixItemsBenchmark();
        RunMetricMatrixAccessorConsistencyBenchmark();
        RunInversePseudoscalarWeightBenchmark();
        RunSameMetricBenchmark();
        RunSimilarityMapDetectionBenchmark();

        // 15. Utility subspaces & alternate basis subspaces
        RunZeroSubspacesBenchmark();
        RunBasisSubspacesBenchmark();
        RunSubspaceFromRowsColumnsEnumerableBenchmark();
        RunSubspaceFromDictionaryBenchmark();

        // 16. Bivector & multivector dimensional operations
        RunBivectorAndMultivectorBenchmark();

        // 17. Random generators & misc accessors
        RunRandomGeneratorsBenchmark();
        RunRandomGeneratorContractsBenchmark();
        RunStorageKindBenchmark();
        RunTolerancesValidityBenchmark();
        RunVectorFromDoubleArrayBenchmark();
        RunBasisSubspaceParamsBenchmark();
        RunSimilitudeWithNormalsBenchmark();
        RunDerivedPropertiesBenchmark();

        // 18. Euclidean geometric API (previously untested)
        RunRotationBenchmark();
        RunReflectionBenchmark();
        RunCompositeTransformsBenchmark();
        RunRandomSimilitudeWithLogBenchmark();
        RunPointFittingBenchmark();

        // 19. Contracts, determinism, cross-representation consistency
        RunInputValidationContractsBenchmark();
        RunKernelDeterminismBenchmark();
        RunStoragePathConsistencyBenchmark();
        RunCrossRepresentationConsistencyBenchmark();
    }


    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>Empty dictionary, plus exact Plücker coordinates of random k-blades for k = 0…n (pivot reconstruction).</summary>
    public void RunSubspaceFromDictionaryBenchmark()
    {
        var emptyStatistics = new DataStatistics(1);
        var sub = Space.Subspace(new Dictionary<IndexSet, double>());
        emptyStatistics.Add((sub.SubspaceDimensions == 0 ? 0.0 : 1.0) + Math.Abs(sub.Weight));
        PrintResults("Subspace From Empty Dictionary", emptyStatistics);

        var trials = Math.Min(Trials, 20 * (Dimensions + 1));
        var statistics = new DataStatistics(trials);
        for (var trial = 0; trial < trials; trial++)
            statistics.Add(QuadraticSpaceAccuracyChecks.BladeTermsError(Space, _random, trial % (Dimensions + 1)));

        PrintResults("Subspace From Blade Terms (Plücker coordinates reproduced, all grades)", statistics);
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>
    /// (a) Large generators (angles beyond π): exp(log R) = R, the only statement that holds for any logarithm branch.
    /// (b) Small generators: the principal logarithm must return the original coefficients — the old test checked (a)
    ///     only, so a logarithm off by a 2π branch in one plane, or a transposed result whose exp happens to agree to
    ///     within the display tolerance, passed.
    /// </summary>
    public void RunBivectorFromRotorMatrixRoundtripBenchmark()
    {
        var statistics = new DataStatistics(Trials);
        var principalStatistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var biv = Space.RandomBivector(_random);
            var R = biv.ExpAsMatrix();
            var recovered = Space.BivectorFromRotorMatrix(R);
            statistics.Add((R - QuadraticSpaceAccuracyChecks.ReferenceExp(recovered.CoefficientsMatrix)).FrobeniusNorm() / Math.Sqrt(Dimensions));

            var (C, L) = QuadraticSpaceAccuracyChecks.RandomGenerator(Reference, _random, 0.5);
            var principal = Space.BivectorFromRotorMatrix(QuadraticSpaceAccuracyChecks.ReferenceExp(L)).CoefficientsMatrix;
            principalStatistics.Add((principal - C).FrobeniusNorm() / C.FrobeniusNorm());
        }

        PrintResults("Bivector From Rotor Matrix Roundtrip (‖exp(log(R)) - R‖_F/√n)", statistics);
        PrintResults("Bivector From Rotor Matrix (principal log recovers C, relative)", principalStatistics);
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>
    /// IsSimilarityMap: 2·I with σ = 4 (σ was not checked), s·Q for a random improper orthogonal Q with σ = s², and
    /// rejection of a random matrix (never checked). Error = wrong decisions + |σ − σ_ref|/σ_ref
    /// </summary>
    public void RunSimilarityMapDetectionBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var err = Space.IsSimilarityMap(2.0 * DenseMatrix.CreateIdentity(Dimensions), out var sigma) ? 0.0 : 1.0;
            err += double.IsNaN(sigma) ? 1.0 : Math.Abs(sigma - 4.0) / 4.0;

            var scale = 0.5 + 1.5 * _random.NextDouble();
            var Q = QuadraticSpaceAccuracyChecks.RandomReflectionProduct(Reference, _random, 1 + 2 * _random.Next(Math.Max(1, (Dimensions + 1) / 2)), 0.5);
            err += Space.IsSimilarityMap(scale * Q, out var sigma2) ? 0.0 : 1.0;
            err += Math.Abs(sigma2 - scale * scale) / (scale * scale);

            err += Space.IsSimilarityMap(_random.GetMathNetRealDenseMatrix(Dimensions, Dimensions), out _) ? 1.0 : 0.0;

            statistics.Add(err);
        }

        PrintResults("Similarity Map Detection (2·I, s·Q accepted with σ; random rejected)", statistics);
    }

    // ---- REPLACE ------------------------------------------------------------------------------------
    /// <summary>
    /// InversePseudoscalarWeight = ±1 by the reverse-sign of grade n (det I = 1, independent of the library's determinant
    /// data, which the old test compared against).
    /// </summary>
    public void RunInversePseudoscalarWeightBenchmark()
    {
        var statistics = new DataStatistics(1);
        var expected = Dimensions.ReverseIsNegativeOfGrade() ? -1.0 : 1.0;
        statistics.Add(Math.Abs(Space.InversePseudoscalarWeight() - expected));
        PrintResults("Inverse Pseudoscalar Weight (±1)", statistics);
    }


    // ---- NEW ----------------------------------------------------------------------------------------
    /// <summary>
    /// Rotation(plane, θ) rotates the plane's first basis vector toward the second by θ (its documented meaning under the
    /// corrected SimilitudeFromBivector convention) and fixes the orthogonal complement:
    /// Error = ‖R − R_ref‖_F/√n + |det R − 1| + |ScalingFactor − 1|. Zero angle: identity with 0 normals (documented fix).
    /// Contract: a non-plane subspace throws ArgumentException.
    /// </summary>
    public void RunRotationBenchmark()
    {
        var statistics = new DataStatistics(Trials);
        var sqrtN = Math.Sqrt(Dimensions);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var basis = QuadraticSpaceAccuracyChecks.RandomOrthonormalColumns(_random, Dimensions, 2);
                var plane = Space.Subspace(basis, 1.0, assumeOrthonormal: true);
                var theta = -3.0 + 6.0 * _random.NextDouble();

                var sim = Space.Rotation(plane, PolarAngle(theta));
                var R = sim.GetSimilarityMatrix();
                var expected = ReferencePlaneRotation(plane.BasisMatrix.Column(0), plane.BasisMatrix.Column(1), theta);

                var err = (R - expected).FrobeniusNorm() / sqrtN;
                err += Math.Abs(R.Determinant() - 1.0);
                err += Math.Abs(sim.ScalingFactor - 1.0);

                var zero = Space.Rotation(plane, PolarAngle(0.0));
                err += (zero.GetSimilarityMatrix() - DenseMatrix.CreateIdentity(Dimensions)).FrobeniusNorm();
                err += zero.ReflectionVectorsMatrix.ColumnCount == 0 ? 0.0 : 1.0;

                var line = Space.Subspace(QuadraticSpaceAccuracyChecks.RandomOrthonormalColumns(_random, Dimensions, 1), 1.0, assumeOrthonormal: true);
                err += QuadraticSpaceAccuracyChecks.ExpectThrows<ArgumentException>(() => Space.Rotation(line, PolarAngle(theta)));

                statistics.Add(err);
            }
            catch { statistics.Add(10.0); }
        }

        PrintResults("Rotation(plane, θ) (vs plane rotation; zero angle; grade contract)", statistics);
    }

    // ---- NEW ----------------------------------------------------------------------------------------
    /// <summary>
    /// Reflection(S) = 2·P_S − I for every grade k = 0…n (k = 0: −I as a product of n coordinate reflections, the
    /// documented fix; k = n: identity with no normals). Error = ‖R − R_ref‖_F/√n + |det R − (−1)^(n−k)| + |ScalingFactor − 1|
    /// </summary>
    public void RunReflectionBenchmark()
    {
        var statistics = new DataStatistics(Trials);
        var sqrtN = Math.Sqrt(Dimensions);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var k = trial % (Dimensions + 1);
                var basis = QuadraticSpaceAccuracyChecks.RandomOrthonormalColumns(_random, Dimensions, k);
                var subspace = k == 0 ? Space.Scalar() : Space.Subspace(basis, 1.0, assumeOrthonormal: true);

                var sim = Space.Reflection(subspace);
                var R = sim.GetSimilarityMatrix();

                var err = (R - ReferenceSubspaceReflection(basis, Dimensions)).FrobeniusNorm() / sqrtN;
                err += Math.Abs(R.Determinant() - ((Dimensions - k) % 2 == 0 ? 1.0 : -1.0));
                err += Math.Abs(sim.ScalingFactor - 1.0);
                if (k == Dimensions)
                    err += sim.ReflectionVectorsMatrix.ColumnCount == 0 ? 0.0 : 1.0;

                statistics.Add(err);
            }
            catch { statistics.Add(10.0); }
        }

        PrintResults("Reflection(subspace) = 2·P_S − I (all grades)", statistics);
    }

    // ---- NEW ----------------------------------------------------------------------------------------
    /// <summary>
    /// CompositeRotation / CompositeReflection apply factors[0] first: matrix = F_last ⋯ F_0 (ComposeAppliedInOrder).
    /// One rotation angle is zero in a third of the trials (the old code threw from Array.Copy for that case).
    /// Contract: an empty list throws ArgumentException. Error = Σ ‖R − R_ref‖_F/√n (+ contract failures)
    /// </summary>
    public void RunCompositeTransformsBenchmark()
    {
        var statistics = new DataStatistics(Trials);
        var sqrtN = Math.Sqrt(Dimensions);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var count = 2 + trial % 2;
                var pairs = new (EuclideanSubspace plane, LinFloat64PolarAngle angle)[count];
                Matrix<double> expectedRotation = DenseMatrix.CreateIdentity(Dimensions);

                for (var i = 0; i < count; i++)
                {
                    var plane = Space.Subspace(QuadraticSpaceAccuracyChecks.RandomOrthonormalColumns(_random, Dimensions, 2), 1.0, assumeOrthonormal: true);
                    var theta = i == 0 && trial % 3 == 0 ? 0.0 : -3.0 + 6.0 * _random.NextDouble();
                    pairs[i] = (plane, PolarAngle(theta));
                    expectedRotation = ReferencePlaneRotation(plane.BasisMatrix.Column(0), plane.BasisMatrix.Column(1), theta) * expectedRotation;
                }

                var err = (Space.CompositeRotation(pairs).GetSimilarityMatrix() - expectedRotation).FrobeniusNorm() / sqrtN;

                var subspaces = new EuclideanSubspace[count];
                Matrix<double> expectedReflection = DenseMatrix.CreateIdentity(Dimensions);

                for (var i = 0; i < count; i++)
                {
                    var k = _random.Next(Dimensions + 1);
                    var basis = QuadraticSpaceAccuracyChecks.RandomOrthonormalColumns(_random, Dimensions, k);
                    subspaces[i] = k == 0 ? Space.Scalar() : Space.Subspace(basis, 1.0, assumeOrthonormal: true);
                    expectedReflection = ReferenceSubspaceReflection(basis, Dimensions) * expectedReflection;
                }

                err += (Space.CompositeReflection(subspaces).GetSimilarityMatrix() - expectedReflection).FrobeniusNorm() / sqrtN;

                err += QuadraticSpaceAccuracyChecks.ExpectThrows<ArgumentException>(() => Space.CompositeRotation(Array.Empty<(EuclideanSubspace, LinFloat64PolarAngle)>()));
                err += QuadraticSpaceAccuracyChecks.ExpectThrows<ArgumentException>(() => Space.CompositeReflection(Array.Empty<EuclideanSubspace>()));

                statistics.Add(err);
            }
            catch { statistics.Add(10.0); }
        }

        PrintResults("Composite Rotation / Reflection (order F_last⋯F_0, zero angle, empty-list contract)", statistics);
    }

    // ---- NEW ----------------------------------------------------------------------------------------
    /// <summary>
    /// RandomSimilitudeWithLog(even count, s &gt; 0): a proper similitude (det &gt; 0) with S/s orthogonal, the requested
    /// number of normals and scale; odd counts and s ≤ 0 throw ArgumentException.
    /// </summary>
    public void RunRandomSimilitudeWithLogBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var count = 2 * (1 + _random.Next(Math.Max(1, Dimensions / 2)));
                var scale = 0.5 + 1.5 * _random.NextDouble();

                var sim = Space.RandomSimilitudeWithLog(_random, count, scale);
                var S = sim.GetSimilarityMatrix();

                var err = QuadraticSpaceAccuracyChecks.IsometryError(Reference, S / scale);
                err += S.Determinant() > 0.0 ? 0.0 : 1.0;
                err += Math.Abs(sim.ScalingFactor - scale) / scale;
                err += sim.ReflectionVectorsMatrix.ColumnCount == count ? 0.0 : 1.0;

                err += QuadraticSpaceAccuracyChecks.ExpectThrows<ArgumentException>(() => Space.RandomSimilitudeWithLog(_random, count + 1, scale));
                err += QuadraticSpaceAccuracyChecks.ExpectThrows<ArgumentException>(() => Space.RandomSimilitudeWithLog(_random, count, 0.0));
                err += QuadraticSpaceAccuracyChecks.ExpectThrows<ArgumentException>(() => Space.RandomSimilitudeWithLog(_random, count, -scale));

                statistics.Add(err);
            }
            catch { statistics.Add(10.0); }
        }

        PrintResults("RandomSimilitudeWithLog (proper, orthogonal, count, scale; contracts)", statistics);
    }

    // ---- NEW ----------------------------------------------------------------------------------------
    /// <summary>
    /// Point-set fitting with exactly known answers:
    /// SubspaceFromPoints — points in a k-dimensional linear subspace D: span recovered;
    /// GetAffineFlatAttitudeCenter — points c₀ + D·cᵢ: center = mean, attitude = span D;
    /// GetAffineFlatNormalDistance — points on the hyperplane νᵀx = d: one normal ∥ ν and signed distance d·sign(ν·b₀);
    /// GetSubspaceSphere — points on a circle (center c, radius ρ, plane span(a, b)) and on a full (n−1)-sphere:
    /// center, radius and spanned subspace recovered. Errors relative to the data scale (one line per method).
    /// </summary>
    public void RunPointFittingBenchmark()
    {
        var n = Dimensions;
        var linearStatistics = new DataStatistics(Trials);
        var affineStatistics = new DataStatistics(Trials);
        var hyperplaneStatistics = new DataStatistics(Trials);
        var sphereStatistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var k = Math.Max(1, Math.Min(n - 1, 3));
            var D = QuadraticSpaceAccuracyChecks.RandomOrthonormalColumns(_random, n, k);

            // SubspaceFromPoints
            try
            {
                var points = Enumerable.Range(0, k + 3).Select(_ => D * QuadraticSpaceAccuracyChecks.RandomVector(_random, k)).ToList();
                var sub = Space.SubspaceFromPoints(points, k);
                linearStatistics.Add(SpanMismatch(sub.BasisMatrix, D));
            }
            catch { linearStatistics.Add(10.0); }

            // GetAffineFlatAttitudeCenter
            try
            {
                var c0 = 3.0 * QuadraticSpaceAccuracyChecks.RandomVector(_random, n);
                var points = Enumerable.Range(0, k + 3).Select(_ => (RealVector)(c0 + D * QuadraticSpaceAccuracyChecks.RandomVector(_random, k))).ToList();
                var mean = points.Aggregate((RealVector)new DenseVector(n), (acc, x) => acc + x) / points.Count;

                var (attitude, center) = Space.GetAffineFlatAttitudeCenter(points);
                var err = (center - mean).L2Norm() / Math.Max(1.0, mean.L2Norm());
                err += SpanMismatch(attitude.BasisMatrix, D);
                affineStatistics.Add(err);
            }
            catch { affineStatistics.Add(10.0); }

            // GetAffineFlatNormalDistance
            try
            {
                var frame = QuadraticSpaceAccuracyChecks.RandomOrthonormalColumns(_random, n, n);
                var normal = frame.Column(0);
                var tangent = frame.SubMatrix(0, n, 1, n - 1);
                var d = (_random.Next(2) == 0 ? -1.0 : 1.0) * (0.2 + 1.8 * _random.NextDouble());

                var points = Enumerable.Range(0, n + 2)
                    .Select(_ => (RealVector)(d * normal + (n > 1 ? tangent * QuadraticSpaceAccuracyChecks.RandomVector(_random, n - 1) : new DenseVector(n))))
                    .ToList();

                var (normalSubspace, distance) = Space.GetAffineFlatNormalDistance(points);
                double err;

                if (normalSubspace.SubspaceDimensions != 1)
                {
                    err = 1.0;
                }
                else
                {
                    var b0 = normalSubspace.BasisMatrix.Column(0);
                    var alignment = b0.DotProduct(normal);
                    err = 1.0 - Math.Abs(alignment);
                    err += Math.Abs(distance - d * Math.Sign(alignment)) / Math.Abs(d);
                }

                hyperplaneStatistics.Add(err);
            }
            catch { hyperplaneStatistics.Add(10.0); }

            // GetSubspaceSphere: circle, then full sphere
            try
            {
                var center = 2.0 * QuadraticSpaceAccuracyChecks.RandomVector(_random, n);
                var radius = 0.5 + 1.5 * _random.NextDouble();
                var plane = QuadraticSpaceAccuracyChecks.RandomOrthonormalColumns(_random, n, 2);
                var a = plane.Column(0);
                var b = plane.Column(1);

                var circle = Enumerable.Range(0, 5).Select(i =>
                {
                    var t = 2.0 * Math.PI * (i + 0.3 * _random.NextDouble()) / 5.0;
                    return (RealVector)(center + radius * (Math.Cos(t) * a + Math.Sin(t) * b));
                }).ToList();

                var (circleSubspace, circleCenter, circleRadius) = Space.GetSubspaceSphere(circle);
                var err = (circleCenter - center).L2Norm() / radius;
                err += Math.Abs(circleRadius - radius) / radius;
                err += SpanMismatch(circleSubspace.BasisMatrix, plane);

                var sphere = Enumerable.Range(0, n + 2).Select(_ =>
                {
                    var direction = QuadraticSpaceAccuracyChecks.RandomVector(_random, n);
                    return (RealVector)(center + radius * direction / direction.L2Norm());
                }).ToList();

                var (sphereSubspace, sphereCenter, sphereRadius) = Space.GetSubspaceSphere(sphere);
                err += (sphereCenter - center).L2Norm() / radius;
                err += Math.Abs(sphereRadius - radius) / radius;
                err += sphereSubspace.SubspaceDimensions == n ? 0.0 : 1.0;

                sphereStatistics.Add(err);
            }
            catch { sphereStatistics.Add(10.0); }
        }

        PrintResults("SubspaceFromPoints (span of the points)", linearStatistics);
        PrintResults("GetAffineFlatAttitudeCenter (mean + attitude span)", affineStatistics);
        PrintResults("GetAffineFlatNormalDistance (normal direction + signed distance)", hyperplaneStatistics);
        PrintResults("GetSubspaceSphere (circle and full sphere: center, radius, span)", sphereStatistics);
    }

    // ---- NEW ----------------------------------------------------------------------------------------
    /// <summary>
    /// The central claim of QuadraticSpaceKernels and PlaneExponential: EuclideanQuadraticSpace(n),
    /// CanonicalQuadraticSpace.Euclidean(n), SylvesterQuadraticSpace.Euclidean(n) and WittQuadraticSpace.Euclidean(n) have
    /// equal metric matrices and must return bit-identical inner products, Gram matrices, decisions and reflection
    /// normals. Checked on wide-range inputs and on inputs placed around the predicates' thresholds (where a one-ulp
    /// difference flips a decision):
    /// bits — InnerProduct, NormSquared, DistanceSquared, Gram, SimilitudeFromBivector normals (all four),
    ///        SimilitudeFromBivectorIsometryGeneratorMatrix normals and BivectorCoefficientsFromIsometryGeneratorMatrix
    ///        (Euclidean, Canonical, Witt — documented bit-identical);
    /// decisions — IsMetricIsometry near its tolerance, IsNullVector near Zero, IsMetricSkewSymmetric near Zero;
    /// deviation — Sylvester exponentials and logarithms (relative).
    /// </summary>
    public void RunCrossRepresentationConsistencyBenchmark()
    {
        var n = Dimensions;
        var canonical = CanonicalQuadraticSpace.Euclidean(n);
        var sylvester = SylvesterQuadraticSpace.Euclidean(n);
        var witt = WittQuadraticSpace.Euclidean(n);
        QuadraticSpaceBase[] others = [canonical, sylvester, witt];

        var bitStatistics = new DataStatistics(Trials);
        var decisionStatistics = new DataStatistics(Trials);
        var deviationStatistics = new DataStatistics(Trials);
        var isometryTolerance = Math.Max(Space.Tolerances.Geometric, 64.0 * QuadraticSpaceAccuracyChecks.MachineEpsilon * Math.Max(1, n));

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var bits = 0.0;
                var decisions = 0.0;

                var u = DenseVector.OfArray(QuadraticSpaceAccuracyChecks.RandomWideRangeArray(_random, n));
                var v = DenseVector.OfArray(QuadraticSpaceAccuracyChecks.RandomWideRangeArray(_random, n));
                var B = _random.GetMathNetRealDenseMatrix(n, Math.Min(n, 4));

                var R = QuadraticSpaceAccuracyChecks.ReferenceExp(QuadraticSpaceAccuracyChecks.RandomSkew(_random, n, 1.0));
                var nearIsometry = (1.0 + 2.0 * _random.NextDouble() * isometryTolerance) * R;
                var nearZero = v * (2.0 * _random.NextDouble() * Space.Tolerances.Zero / v.L2Norm());
                var skew = QuadraticSpaceAccuracyChecks.RandomSkew(_random, n, 1.0);
                var symmetric = QuadraticSpaceAccuracyChecks.RandomDense(_random, n, n);
                var nearSkew = skew + (_random.NextDouble() * Space.Tolerances.Zero) * (symmetric + symmetric.Transpose());

                foreach (var other in others)
                {
                    bits += Space.InnerProduct(u, v) == other.InnerProduct(u, v) ? 0.0 : 1.0;
                    bits += Space.NormSquared(v) == other.NormSquared(v) ? 0.0 : 1.0;
                    bits += Space.DistanceSquared(u, v) == other.DistanceSquared(u, v) ? 0.0 : 1.0;
                    bits += BitMismatches(Space.GetMetricGramMatrix(B), other.GetMetricGramMatrix(B));

                    decisions += Space.IsMetricIsometry(nearIsometry) == other.IsMetricIsometry(nearIsometry) ? 0.0 : 1.0;
                    decisions += Space.IsNullVector(nearZero) == other.IsNullVector(nearZero) ? 0.0 : 1.0;
                    decisions += Space.IsMetricSkewSymmetric(nearSkew) == other.IsMetricSkewSymmetric(nearSkew) ? 0.0 : 1.0;
                }

                // SimilitudeFromBivector: identical Gram values ⇒ identical normals in all four
                var planeBasis = QuadraticSpaceAccuracyChecks.RandomOrthonormalColumns(_random, n, 2);
                var weight = 4.0 * _random.NextDouble() - 2.0;
                var normals = Space.SimilitudeFromBivector(Space.Subspace(planeBasis, weight, true)).ReflectionVectorsMatrix;
                bits += BitMismatches(canonical.SimilitudeFromBivector(canonical.Subspace(planeBasis, weight, true)).ReflectionVectorsMatrix, normals);
                bits += BitMismatches(sylvester.SimilitudeFromBivector(sylvester.Subspace(planeBasis, weight, true)).ReflectionVectorsMatrix, normals);
                bits += BitMismatches(witt.SimilitudeFromBivector(witt.Subspace(planeBasis, weight, true)).ReflectionVectorsMatrix, normals);

                // Generator exponential and coefficient projection: Euclidean ≡ Canonical ≡ Witt bit for bit
                var generatorNormals = Space.SimilitudeFromBivectorIsometryGeneratorMatrix(skew).ReflectionVectorsMatrix;
                bits += BitMismatches(canonical.SimilitudeFromBivectorIsometryGeneratorMatrix(skew).ReflectionVectorsMatrix, generatorNormals);
                bits += BitMismatches(witt.SimilitudeFromBivectorIsometryGeneratorMatrix(skew).ReflectionVectorsMatrix, generatorNormals);

                var perturbedGenerator = skew + 1e-3 * symmetric;
                var coefficients = Space.BivectorCoefficientsFromIsometryGeneratorMatrix(perturbedGenerator);
                bits += BitMismatches(canonical.BivectorCoefficientsFromIsometryGeneratorMatrix(perturbedGenerator), coefficients);
                bits += BitMismatches(witt.BivectorCoefficientsFromIsometryGeneratorMatrix(perturbedGenerator), coefficients);

                bitStatistics.Add(bits);
                decisionStatistics.Add(decisions);

                // Sylvester: same algorithms through T = I (relative)
                var expected = Space.SimilitudeFromBivectorIsometryGeneratorMatrix(skew).GetSimilarityMatrix();
                var deviation = (sylvester.SimilitudeFromBivectorIsometryGeneratorMatrix(skew).GetSimilarityMatrix() - expected).FrobeniusNorm() / Math.Sqrt(n);

                var logEuclidean = Space.BivectorIsometryGeneratorMatrixFromRotorMatrix(R);
                foreach (var other in others)
                    deviation += (other.BivectorIsometryGeneratorMatrixFromRotorMatrix(R) - logEuclidean).FrobeniusNorm() / Math.Max(1.0, logEuclidean.FrobeniusNorm());

                deviationStatistics.Add(deviation);
            }
            catch
            {
                bitStatistics.Add(10.0);
                decisionStatistics.Add(10.0);
                deviationStatistics.Add(10.0);
            }
        }

        PrintResults("Cross-Representation: Euclidean vs Canonical/Sylvester/Witt (bit mismatches)", bitStatistics);
        PrintResults("Cross-Representation: decisions near thresholds (disagreements)", decisionStatistics);
        PrintResults("Cross-Representation: Sylvester exp and all logs (relative deviation)", deviationStatistics);
    }


    // ---- NEW (shared checks) ------------------------------------------------------------------------
    public void RunExpImageDecisionBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try { statistics.Add(QuadraticSpaceAccuracyChecks.ExpImageDecisionErrors(Space, Reference, _random)); }
            catch { statistics.Add(10.0); }
        }

        PrintResults("IsBivectorExp (det sign, −I parity, reflection products)", statistics);
    }

    public void RunOptimalFrameMapsBenchmark()
    {
        var statistics = new DataStatistics(Trials);
        var improperStatistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var (error, improper) = QuadraticSpaceAccuracyChecks.OptimalFrameMapsError(Space, Reference, _random);
            statistics.Add(error);
            improperStatistics.Add(improper);
        }

        PrintResults("Optimal Frame Rotation/Isometry (+ViaNewton) reconstruction (isometry variants were untested)", statistics);
        PrintResults("Optimal Frame Rotation/Isometry (improper rotation rate)", improperStatistics);
    }

    public void RunIsometryFactorizationStressBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
            statistics.Add(QuadraticSpaceAccuracyChecks.IsometryFactorizationError(Space, Reference, _random, trial));

        PrintResults("Isometry Factorization Stress (improper, permutations, −I, large angles; + parity)", statistics);
    }

    public void RunPlaneExponentialBranchesBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
            statistics.Add(QuadraticSpaceAccuracyChecks.PlaneExponentialBranchesError(Space, Reference, _random));

        PrintResults("Similitude From Bivector — angles up to 3.1 rad (worst case per trial)", statistics);
    }

    public void RunBivectorGeneratorConversionBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
            statistics.Add(QuadraticSpaceAccuracyChecks.GeneratorConversionError(Space, Reference, _random));

        PrintResults("Bivector ↔ Generator Conversion (identity, symmetric part discarded, rotor log)", statistics);
    }

    public void RunRandomGeneratorContractsBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
            statistics.Add(QuadraticSpaceAccuracyChecks.RandomGeneratorsError(Space, Reference, _random));

        PrintResults("Random Generator Contracts (skew, orthogonal, RandomSimilitude; 10 = exception)", statistics);
    }

    public void RunInputValidationContractsBenchmark()
    {
        var statistics = new DataStatistics(1);

        try { statistics.Add(QuadraticSpaceAccuracyChecks.InputValidationErrors(Space, Reference, _random)); }
        catch { statistics.Add(100.0); }

        PrintResults("Input Validation Contracts (unmet expectations)", statistics);
    }

    public void RunKernelDeterminismBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
            statistics.Add(QuadraticSpaceAccuracyChecks.KernelDeterminismMismatches(Space, x => (double[])x.Clone(), _random));

        PrintResults("Kernel Determinism (bit mismatches vs documented lane order)", statistics);
    }

    public void RunStoragePathConsistencyBenchmark()
    {
        var mismatchStatistics = new DataStatistics(Trials);
        var deviationStatistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var (mismatches, deviation) = QuadraticSpaceAccuracyChecks.StoragePathConsistency(Space, _random);
                mismatchStatistics.Add(mismatches);
                deviationStatistics.Add(deviation);
            }
            catch
            {
                mismatchStatistics.Add(10.0);
                deviationStatistics.Add(10.0);
            }
        }

        PrintResults("Storage Paths: dense vs sparse (bit mismatches)", mismatchStatistics);
        PrintResults("Storage Paths: generator dense vs sparse (relative deviation)", deviationStatistics);
    }

    public static void RunFullBenchmarks(int[] dimensionsList, int trials = 1000, int seed = 42)
    {
        foreach (var n in dimensionsList)
        {
            new EuclideanSpaceAccuracyEvaluator(n, trials, seed).RunFullBenchmark();
        }
    }

    public static void RunFullBenchmarks(int trials = 1000, int seed = 42, int minDimensions = 2, int maxDimensions = 13)
    {
        var dimensionsList =
            Enumerable.Range(minDimensions, maxDimensions - minDimensions + 1).ToArray();

        RunFullBenchmarks(dimensionsList, trials, seed);
    }


    private readonly Random _random
        = new Random(seed + dimensions);

    public EuclideanQuadraticSpace Space { get; }
        = EuclideanQuadraticSpace.Euclidean(dimensions);

    public int Dimensions { get; } = dimensions;

    public int Trials { get; } = trials;

    public double DisplayTolerance { get; set; } = 1e-7;

    // ---------------------------------------------------------------------
    // 2. Inner product, norm, distance
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies IsNullVector in a positive-definite space, where the only null vector is 0, so
    /// IsNullVector(v) ⇔ ‖v‖ ≤ Zero. Exercises both outcomes: the zero vector, a vector of norm Zero/2
    /// (null), a vector of norm 2·Zero (not null) and a random vector (not null).
    /// Error = number of wrong decisions per trial (0–4)
    /// </summary>
    public void RunNullVectorDetectionBenchmark()
    {
        var statistics = new DataStatistics(Trials);
        var zeroTolerance = Space.Tolerances.Zero;
        var zeroVector = RealVector.Build.Dense((int)Dimensions);

        for (var trial = 0; trial < Trials; trial++)
        {
            var v = _random.GetMathNetRealVector(Dimensions);
            var direction = v / v.L2Norm();

            var mismatches = 0.0;
            mismatches += Space.IsNullVector(zeroVector) ? 0.0 : 1.0;
            mismatches += Space.IsNullVector(direction * (0.5 * zeroTolerance)) ? 0.0 : 1.0;
            mismatches += Space.IsNullVector(direction * (2.0 * zeroTolerance)) ? 1.0 : 0.0;
            mismatches += Space.IsNullVector(v) ? 1.0 : 0.0;

            statistics.Add(mismatches);
        }

        PrintResults("Null Vector Detection (wrong decisions per trial)", statistics);
    }


    // ---------------------------------------------------------------------
    // 3. Basis and subspace construction
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies BasisSubspace(indices) constructs the correct selection matrix. The indices are chosen
    /// inside the space ({0, n/2, n−1}, distinct) so the check runs in every dimension.
    /// Error = dimension mismatch + Σ|entry - expected selector|
    /// </summary>
    public void RunBasisSubspaceParamsBenchmark()
    {
        var statistics = new DataStatistics(1);

        var n = Dimensions;
        var indices = new[] { 0, n / 2, n - 1 }.Distinct().ToArray();

        var sub = Space.BasisSubspace(indices);
        var err = sub.SubspaceDimensions == indices.Length ? 0.0 : 1.0;

        if (sub.SubspaceDimensions == indices.Length)
        {
            var basis = sub.BasisMatrix;
            for (var r = 0; r < n; r++)
            for (var c = 0; c < indices.Length; c++)
            {
                var expected = r == indices[c] ? 1.0 : 0.0;
                err += Math.Abs(basis[r, c] - expected);
            }
        }

        statistics.Add(err);

        PrintResults("Basis Subspace From Explicit Indices", statistics);
    }


    // ---------------------------------------------------------------------
    // 5. Orthogonality and alignment
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies AlignBases on two orthonormal frames related by an exact rotation (target = R·source).
    /// A similitude built from reflection normals is orthogonal by construction, so the isometry check
    /// alone cannot fail; this version also checks that the aligned basis equals the target and that the
    /// returned map sends source to the aligned basis.
    /// Error = ‖TᵀMT - M‖_F + ‖aligned - target‖_F/‖target‖_F + ‖T·source - aligned‖_F/‖target‖_F
    /// </summary>
    public void RunAlignBasesBenchmark()
    {
        var statistics = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 3);
        var M = Space.MetricMatrix;

        for (var trial = 0; trial < Trials; trial++)
        {
            var sourceBiv = Space.RandomBivector(_random) * 1.5;
            var source = sourceBiv.ExpAsMatrix().SubMatrix(0, Dimensions, 0, k);

            var biv = Space.RandomBivector(_random) * 0.1;
            var target = biv.ExpAsMatrix() * source;

            var (alignedBasis, reflectionNormals) = Space.AlignBases(source, target);

            var T = new EuclideanSimilitude(Space, reflectionNormals, 1.0).GetSimilarityMatrix();
            var targetNorm = target.FrobeniusNorm();

            var isometryErr = (T.TransposeThisAndMultiply((Matrix<double>)M) * T - M).FrobeniusNorm();
            var alignmentErr = (alignedBasis - target).FrobeniusNorm() / targetNorm;
            var mappingErr = (T * source - alignedBasis).FrobeniusNorm() / targetNorm;

            statistics.Add(isometryErr + alignmentErr + mappingErr);
        }

        PrintResults("Align Bases (isometry + alignment + mapping error)", statistics);
    }


    // ---------------------------------------------------------------------
    // 6. Isometry and similarity checks
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the IsIsometryMap predicate itself (the old version never called it): it must accept a
    /// rotor exponential and a random (possibly improper) orthogonal matrix, and reject an orthogonal
    /// matrix scaled by 1 + 10⁻³. Also checks the rotor's metric Gram matrix.
    /// Error = ‖RᵀMR - M‖_F + number of wrong predicate decisions (0–3)
    /// </summary>
    public void RunIsometryMapBenchmark()
    {
        var statistics = new DataStatistics(Trials);
        var M = Space.MetricMatrix;

        for (var trial = 0; trial < Trials; trial++)
        {
            var R = Space.RandomBivector(_random).ExpAsMatrix();
            var Q = _random.GetMathNetOrthogonalMatrix(Dimensions);

            var err = (R.TransposeThisAndMultiply(M) * R - M).FrobeniusNorm();
            err += Space.IsIsometryMap(R) ? 0.0 : 1.0;
            err += Space.IsIsometryMap(Q) ? 0.0 : 1.0;
            err += Space.IsIsometryMap((1.0 + 1e-3) * Q) ? 1.0 : 0.0;

            statistics.Add(err);
        }

        PrintResults("Isometry Map (‖RᵀMR - M‖_F + predicate errors)", statistics);
    }

    /// <summary>
    /// Verifies GetSimilarityMapRatio on S = scale·Q with Q a random orthogonal matrix (scale·I cannot
    /// detect transposition or off-diagonal bugs): sigma must equal scale² and the residual must vanish.
    /// Error = residual/scale² + |sigma - scale²|/scale²
    /// </summary>
    public void RunSimilarityMapRatioBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var scale = 1.0 + _random.NextDouble();
            var scaleSquared = scale * scale;
            var S = scale * _random.GetMathNetOrthogonalMatrix(Dimensions);

            var residual = Space.GetSimilarityMapRatio(S, out var sigma);
            statistics.Add(residual / scaleSquared + Math.Abs(sigma - scaleSquared) / scaleSquared);
        }

        PrintResults("Similarity Map Ratio (relative residual + |σ-scale²|/scale²)", statistics);
    }

    /// <summary>
    /// Verifies EstimateSimilarityScale and EstimateSimilarityScaleSquared on S = scale·Q, Q a random
    /// orthogonal matrix. EstimateSimilarityScale returns s (not s²; see its BEHAVIOUR CHANGE note), the
    /// squared variant returns s².
    /// Error = |est - scale|/scale + |estSq - scale²|/scale²
    /// </summary>
    public void RunEstimateSimilarityScaleBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var scale = 1.0 + _random.NextDouble();
            var scaleSquared = scale * scale;
            var S = scale * _random.GetMathNetOrthogonalMatrix(Dimensions);

            var estimate = Space.EstimateSimilarityScale(S);
            var estimateSquared = Space.EstimateSimilarityScaleSquared(S);

            statistics.Add(
                Math.Abs(estimate - scale) / scale +
                Math.Abs(estimateSquared - scaleSquared) / scaleSquared
            );
        }

        PrintResults("Estimate Similarity Scale (|s-est|/s + |s²-est²|/s²)", statistics);
    }


    // ---------------------------------------------------------------------
    // 7. Optimal rotation methods
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies GetOptimalFrameRotationMatrix recovers an exact rotation between frames A and B = Q·A.
    /// The ground-truth Q is an independent random proper rotation (it used to come from the method under
    /// test). Error = ‖RᵀMR - M‖_F + ‖R·A - B‖_F / max(1,‖B‖_F); separately, the rate of det(R) ≤ 0.
    /// </summary>
    public void RunOptimalFrameRotationMatrixBenchmark()
    {
        var statistics = new DataStatistics(Trials);
        var properStatistics = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 5);
        var M = Space.MetricMatrix;

        for (var trial = 0; trial < Trials; trial++)
        {
            var A = _random.GetMathNetRealDenseMatrix(Dimensions, k);
            var B = RandomProperRotation() * A;

            var R = Space.GetOptimalFrameRotationMatrix(A, B);

            var isometryErr = (R.TransposeThisAndMultiply(M) * R - M).FrobeniusNorm();
            var reconstructionErr = (R * A - B).FrobeniusNorm() / Math.Max(1.0, B.FrobeniusNorm());

            statistics.Add(isometryErr + reconstructionErr);
            properStatistics.Add(R.Determinant() > 0.0 ? 0.0 : 1.0);
        }

        PrintResults("Optimal Frame Rotation (isometry + reconstruction error)", statistics);
        PrintResults("Optimal Frame Rotation (improper result rate, det ≤ 0)", properStatistics);
    }

    /// <summary>
    /// Verifies GetOptimalSubspaceRotationMatrix returns an isometry that maps span(A) onto span(B):
    /// Error = ‖RᵀMR - M‖_F + ‖(I - P_B)·R·A‖_F / ‖A‖_F; separately, the rate of det(R) ≤ 0.
    /// </summary>
    public void RunOptimalSubspaceRotationMatrixBenchmark()
    {
        var statistics = new DataStatistics(Trials);
        var properStatistics = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 3);
        var M = Space.MetricMatrix;

        for (var trial = 0; trial < Trials; trial++)
        {
            var A = _random.GetMathNetRealDenseMatrix(Dimensions, k);
            var B = _random.GetMathNetRealDenseMatrix(Dimensions, k);

            var R = Space.GetOptimalSubspaceRotationMatrix(A, B);

            var isometryErr = (R.TransposeThisAndMultiply(M) * R - M).FrobeniusNorm();

            var RA = R * A;
            var projectedRA = B * (B.PseudoInverse() * RA);
            var spanErr = (RA - projectedRA).FrobeniusNorm() / A.FrobeniusNorm();

            statistics.Add(isometryErr + spanErr);
            properStatistics.Add(R.Determinant() > 0.0 ? 0.0 : 1.0);
        }

        PrintResults("Optimal Subspace Rotation (isometry + span-mapping error)", statistics);
        PrintResults("Optimal Subspace Rotation (improper result rate, det ≤ 0)", properStatistics);
    }

    /// <summary>
    /// Verifies GetOptimalFrameRotationMatrixViaNewton: for unrelated frames the result must be an
    /// isometry; for exactly related frames (B = Q·A, Q a proper rotation) it must also reconstruct B.
    /// Error = ‖R₁ᵀMR₁ - M‖_F + ‖R₂ᵀMR₂ - M‖_F + ‖R₂·A - B‖_F / max(1,‖B‖_F);
    /// separately, the rate of det ≤ 0 over both results.
    /// </summary>
    public void RunOptimalFrameRotationMatrixViaNewtonBenchmark()
    {
        var statistics = new DataStatistics(Trials);
        var properStatistics = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 4);
        var M = Space.MetricMatrix;

        for (var trial = 0; trial < Trials; trial++)
        {
            // Unrelated frames: best-fit rotation, only isometry can be checked.
            var A1 = _random.GetMathNetRealDenseMatrix(Dimensions, k);
            var B1 = _random.GetMathNetRealDenseMatrix(Dimensions, k);
            var R1 = Space.GetOptimalFrameRotationMatrixViaNewton(A1, B1);

            // Exactly related frames: the rotation must be recovered on span(A).
            var A2 = _random.GetMathNetRealDenseMatrix(Dimensions, k);
            var B2 = RandomProperRotation() * A2;
            var R2 = Space.GetOptimalFrameRotationMatrixViaNewton(A2, B2);

            var err = (R1.TransposeThisAndMultiply(M) * R1 - M).FrobeniusNorm();
            err += (R2.TransposeThisAndMultiply(M) * R2 - M).FrobeniusNorm();
            err += (R2 * A2 - B2).FrobeniusNorm() / Math.Max(1.0, B2.FrobeniusNorm());

            statistics.Add(err);

            var improper = 0.0;
            improper += R1.Determinant() > 0.0 ? 0.0 : 0.5;
            improper += R2.Determinant() > 0.0 ? 0.0 : 0.5;
            properStatistics.Add(improper);
        }

        PrintResults("Optimal Frame Rotation via Newton (isometry + reconstruction error)", statistics);
        PrintResults("Optimal Frame Rotation via Newton (improper result rate, det ≤ 0)", properStatistics);
    }


    // ---------------------------------------------------------------------
    // 9. Similitude and bivector methods
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies SimilitudeFromBivectorIsometryGeneratorMatrix(L) equals exp(L), computed independently
    /// by scaling-and-squaring Taylor series (a reflection product is orthogonal by construction, so the
    /// isometry check alone cannot detect a wrong rotation).
    /// Error = ‖R - exp(L)‖_F/√n + ‖RᵀMR - M‖_F + |ScalingFactor - 1|
    /// </summary>
    public void RunSimilitudeFromBivectorMatrixBenchmark()
    {
        var statistics = new DataStatistics(Trials);
        var M = Space.MetricMatrix;
        var sqrtN = Math.Sqrt(Dimensions);

        for (var trial = 0; trial < Trials; trial++)
        {
            var biv = Space.RandomBivector(_random);
            var L = biv.GetIsometryGeneratorMatrix();

            var sim = Space.SimilitudeFromBivectorIsometryGeneratorMatrix(L);
            var R = sim.GetSimilarityMatrix();

            var err = (R - ReferenceExp(L)).FrobeniusNorm() / sqrtN;
            err += (R.TransposeThisAndMultiply(M) * R - M).FrobeniusNorm();
            err += Math.Abs(sim.ScalingFactor - 1.0);

            statistics.Add(err);
        }

        PrintResults("Similitude From Bivector Isometry Generator Matrix (‖R - exp(L)‖)", statistics);
    }

    /// <summary>
    /// Verifies SimilitudeFromBivector(B = w·u∧v, s) equals s·exp(C), C = w(u vᵀ − v uᵀ), with u, v the
    /// subspace basis and w its weight, against an independent matrix exponential.
    /// Error = ‖R - s·exp(C)‖_F/(s√n) + ‖RᵀMR - s²M‖_F/s² + |ScalingFactor - s|
    /// </summary>
    public void RunSimilitudeFromBivectorBenchmark()
    {
        var statistics = new DataStatistics(Trials);
        const double scale = 1.5;
        var M = Space.MetricMatrix;
        var sqrtN = Math.Sqrt(Dimensions);

        for (var trial = 0; trial < Trials; trial++)
        {
            var u = Space.RandomVector(_random).BasisMatrix.Column(0);
            var v = Space.RandomVector(_random).BasisMatrix.Column(0);
            var sub = Space.BivectorSubspace(u, v, 2.0);

            var sim = Space.SimilitudeFromBivector(sub, scale);
            var R = sim.GetSimilarityMatrix();

            var a = sub.BasisMatrix.Column(0);
            var b = sub.BasisMatrix.Column(1);
            var C = sub.Weight * (a.OuterProduct(b) - b.OuterProduct(a));
            var expected = scale * ReferenceExp(C);

            var err = (R - expected).FrobeniusNorm() / (scale * sqrtN);
            err += (R.TransposeThisAndMultiply(M) * R - scale * scale * M).FrobeniusNorm() / (scale * scale);
            err += Math.Abs(sim.ScalingFactor - scale);

            statistics.Add(err);
        }

        PrintResults("Similitude From Bivector Subspace (‖R - s·exp(C)‖)", statistics);
    }

    /// <summary>
    /// Verifies Similitude(normals, s) equals s·H(n₀)·H(n₁)⋯H(n_{k−1}), H(n) = I − 2nnᵀ/(nᵀn), the
    /// column-order convention stated by ComposeAppliedInOrder and PlaneExponential.
    /// Error = ‖R - expected‖_F/(s√n) + ‖RᵀMR - s²M‖_F/s² + |ScalingFactor - s|
    /// </summary>
    public void RunSimilitudeWithNormalsBenchmark()
    {
        var statistics = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 3);
        const double scale = 1.5;
        var M = Space.MetricMatrix;
        var sqrtN = Math.Sqrt(Dimensions);

        for (var trial = 0; trial < Trials; trial++)
        {
            var normals = _random.GetMathNetRealDenseMatrix(Dimensions, k);
            var expected = ReferenceReflectionProduct(normals, scale);

            var sim = Space.Similitude(normals, scale);
            var R = sim.GetSimilarityMatrix();

            var err = (R - expected).FrobeniusNorm() / (scale * sqrtN);
            err += (R.TransposeThisAndMultiply(M) * R - scale * scale * M).FrobeniusNorm() / (scale * scale);
            err += Math.Abs(sim.ScalingFactor - scale);

            statistics.Add(err);
        }

        PrintResults("Similitude With Explicit Reflection Normals (‖R - s·ΠH(nᵢ)‖)", statistics);
    }


    // ---------------------------------------------------------------------
    // 11. Eigenspace methods (generic)
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies GetStandardEigenspaces. Random maps: every eigenspace is non-trivial, satisfies
    /// (A − λI)B = 0 (real λ) or ((A − σI)² + ω²I)B = 0 (pair σ ± iω), and the dimensions sum to ≤ n.
    /// Defective map (2×2 Jordan block at 0.5, random orthogonal similarity): the eigenspace of 0.5 must
    /// be 1-dimensional — random maps alone cannot tell standard from generalized eigenspaces.
    /// Error = structural mismatches + relative eigen-residuals
    /// </summary>
    public void RunStandardEigenspacesBenchmark()
    {
        var statistics = new DataStatistics(Trials);
        var defectiveStatistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var A = _random.GetMathNetRealDenseMatrix(Dimensions, Dimensions);
            statistics.Add(StandardEigenspaceError(A, Space.GetStandardEigenspaces(A)));

            var D = DefectiveMap();
            var defective = Space.GetStandardEigenspaces(D);
            var err = StandardEigenspaceError(D, defective);
            err += EigenspaceDimensionAt(defective, 0.5) == 1 ? 0.0 : 1.0;
            defectiveStatistics.Add(err);
        }

        PrintResults("Standard Eigenspaces (random maps: structure + residual)", statistics);
        PrintResults("Standard Eigenspaces (defective map: structure + residual)", defectiveStatistics);
    }

    /// <summary>
    /// Verifies GetInvariantEigenspaces (the old version called GetGeneralizedEigenspaces instead, so it
    /// duplicated the next benchmark). Same checks as the generalized benchmark.
    /// Error = structural mismatches + relative invariance residuals
    /// </summary>
    public void RunInvariantEigenspacesBenchmark()
    {
        var statistics = new DataStatistics(Trials);
        var defectiveStatistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var A = _random.GetMathNetRealDenseMatrix(Dimensions, Dimensions);
            statistics.Add(GeneralizedEigenspaceError(A, Space.GetInvariantEigenspaces(A)));

            var D = DefectiveMap();
            var defective = Space.GetInvariantEigenspaces(D);
            var err = GeneralizedEigenspaceError(D, defective);
            err += EigenspaceDimensionAt(defective, 0.5) == 2 ? 0.0 : 1.0;
            defectiveStatistics.Add(err);
        }

        PrintResults("Invariant Eigenspaces (random maps: structure + invariance)", statistics);
        PrintResults("Invariant Eigenspaces (defective map: structure + invariance)", defectiveStatistics);
    }

    /// <summary>
    /// Verifies GetGeneralizedEigenspaces. Random maps: every subspace is non-trivial and A-invariant
    /// (‖AB − B·B⁺AB‖ ≈ 0) and the dimensions sum to exactly n. Defective map: the generalized
    /// eigenspace of 0.5 must be 2-dimensional.
    /// Error = structural mismatches + relative invariance residuals
    /// </summary>
    public void RunGeneralizedEigenspacesBenchmark()
    {
        var statistics = new DataStatistics(Trials);
        var defectiveStatistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var A = _random.GetMathNetRealDenseMatrix(Dimensions, Dimensions);
            statistics.Add(GeneralizedEigenspaceError(A, Space.GetGeneralizedEigenspaces(A)));

            var D = DefectiveMap();
            var defective = Space.GetGeneralizedEigenspaces(D);
            var err = GeneralizedEigenspaceError(D, defective);
            err += EigenspaceDimensionAt(defective, 0.5) == 2 ? 0.0 : 1.0;
            defectiveStatistics.Add(err);
        }

        PrintResults("Generalized Eigenspaces (random maps: structure + invariance)", statistics);
        PrintResults("Generalized Eigenspaces (defective map: structure + invariance)", defectiveStatistics);
    }


    // ---------------------------------------------------------------------
    // 16. Bivector & multivector dimensional operations
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the bivector construction helpers produce the right coefficient matrices (the old null
    /// checks could not fail: constructors never return null):
    /// ZeroBivector = 0, BivectorFromOuterProduct(u, v) = u vᵀ − v uᵀ,
    /// BivectorFromSubspace(B) = w(a bᵀ − b aᵀ), BivectorFromSubspaceSum([B, B]) = 2·BivectorFromSubspace(B),
    /// plus the 2D/3D constructors' grades. Error = Σ Frobenius deviations + structural mismatches
    /// </summary>
    public void RunBivectorAndMultivectorBenchmark()
    {
        var statistics = new DataStatistics(Trials);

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

            var fromSubspace = Space.BivectorFromSubspace(sub);
            err += (fromSubspace.CoefficientsMatrix - expectedFromSubspace).FrobeniusNorm();

            var fromSum = Space.BivectorFromSubspaceSum([sub, sub]);
            err += (fromSum.CoefficientsMatrix - 2.0 * expectedFromSubspace).FrobeniusNorm();

            if (Dimensions == 2)
            {
                var b2d = Space.BivectorSubspace2D(2.0);
                err += b2d.SubspaceDimensions == 2 ? 0.0 : 1.0;
            }

            if (Dimensions == 3)
            {
                var b3d = Space.BivectorSubspace3D(1.0, 2.0, 3.0);
                err += b3d.SubspaceDimensions == 2 ? 0.0 : 1.0;

                var t3d = Space.Trivector3D(LinFloat64Trivector3D.Create(5.0));
                err += t3d.SubspaceDimensions == 3 ? 0.0 : 1.0;
            }

            statistics.Add(err);
        }

        PrintResults("Bivector & Multivector Construction (coefficient deviations)", statistics);
    }


    // ---------------------------------------------------------------------
    // 17. Random generators & misc accessors
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the classification flags against the mathematics of the Euclidean metric (the three
    /// derived-property identities are kept, but they hold by definition in the base class and cannot
    /// fail on their own): positive definite, definite, not negative definite, non-degenerate, diagonal,
    /// Euclidean, neither Galilean nor Minkowski, rank n, max|Mᵢⱼ| = 1.
    /// Error = number of mismatches + |MetricEntryScale - 1|
    /// </summary>
    public void RunDerivedPropertiesBenchmark()
    {
        var statistics = new DataStatistics(1);

        var err = 0.0;

        err += Space.IsNonEuclidean == !Space.IsEuclidean ? 0.0 : 1.0;
        err += Space.IsNonEuclideanDiagonal == (Space.IsDiagonal && !Space.IsEuclidean) ? 0.0 : 1.0;
        err += Space.IsNonDiagonal == !Space.IsDiagonal ? 0.0 : 1.0;

        err += Space.IsEuclidean ? 0.0 : 1.0;
        err += Space.IsDiagonal ? 0.0 : 1.0;
        err += Space.IsPositiveDefinite ? 0.0 : 1.0;
        err += Space.IsDefinite ? 0.0 : 1.0;
        err += Space.IsNegativeDefinite ? 1.0 : 0.0;
        err += Space.IsDegenerate ? 1.0 : 0.0;
        err += Space.IsGalilean ? 1.0 : 0.0;
        err += Space.IsMinkowski ? 1.0 : 0.0;
        err += Space.MetricRank == Dimensions ? 0.0 : 1.0;

        if (Dimensions > 0)
            err += Math.Abs(Space.MetricEntryScale - 1.0);

        statistics.Add(err);

        PrintResults("Derived & Classification Properties Consistency", statistics);
    }


    // ---------------------------------------------------------------------
    // Reference implementations (independent of the code under test)
    // ---------------------------------------------------------------------

    /// <summary>
    /// exp(A) by scaling and squaring a Taylor series: A is scaled by 2⁻ˢ so that ‖A·2⁻ˢ‖₁ ≤ ½, the series
    /// is summed until the next term is negligible, and the result is squared s times.
    /// </summary>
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

    /// <summary>s·H(n₀)·H(n₁)⋯H(n_{k−1}) with H(n) = I − 2nnᵀ/(nᵀn) (hyperplane reflections).</summary>
    private static Matrix<double> ReferenceReflectionProduct(Matrix<double> normals, double scale)
    {
        var n = normals.RowCount;
        Matrix<double> result = DenseMatrix.CreateIdentity(n);

        for (var c = 0; c < normals.ColumnCount; c++)
        {
            var normal = normals.Column(c);
            var reflection = DenseMatrix.CreateIdentity(n) - (2.0 / normal.DotProduct(normal)) * normal.OuterProduct(normal);
            result *= reflection;
        }

        return scale * result;
    }

    /// <summary>Random orthogonal matrix with det = +1 (first column negated if needed).</summary>
    private Matrix<double> RandomProperRotation()
    {
        var q = DenseMatrix.OfMatrix(_random.GetMathNetOrthogonalMatrix(Dimensions));

        if (q.Determinant() < 0.0)
            for (var r = 0; r < Dimensions; r++)
                q[r, 0] = -q[r, 0];

        return q;
    }

    /// <summary>
    /// Q·J·Qᵀ with J upper triangular: a 2×2 Jordan block at 0.5 followed by the distinct eigenvalues
    /// 2, 3, …, and Q a random orthogonal matrix. The eigenvalue 0.5 has algebraic multiplicity 2 and
    /// geometric multiplicity 1.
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

    /// <summary>Total dimension of the eigenspaces whose key lies within 10⁻⁶ of lambda.</summary>
    private static int EigenspaceDimensionAt(Dictionary<System.Numerics.Complex, EuclideanSubspace> eigenspaces, double lambda)
    {
        var dimensions = 0;

        foreach (var (key, subspace) in eigenspaces)
            if (System.Numerics.Complex.Abs(key - lambda) <= 1e-6)
                dimensions += subspace.SubspaceDimensions;

        return dimensions;
    }

    /// <summary>
    /// Structural mismatches (empty result, trivial subspace, Σ dimensions ≠ n) plus, per subspace, the
    /// relative invariance residual ‖AB − B(B⁺AB)‖_F / (‖A‖_F‖B‖_F).
    /// </summary>
    private static double GeneralizedEigenspaceError(Matrix<double> a, Dictionary<System.Numerics.Complex, EuclideanSubspace> eigenspaces)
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
    /// the relative eigen-residual ‖(A − λI)B‖_F / (‖A‖_F‖B‖_F) for real λ, or
    /// ‖((A − σI)² + ω²I)B‖_F / (‖A‖_F²‖B‖_F) for a complex pair σ ± iω.
    /// </summary>
    private static double StandardEigenspaceError(Matrix<double> a, Dictionary<System.Numerics.Complex, EuclideanSubspace> eigenspaces)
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

    
    
    
    
    // ---------------------------------------------------------------------
    // 1. Metric properties and matrix consistency
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the metric matrix is exactly the identity: Error = ‖M - I‖_F
    /// </summary>
    public void RunMetricMatrixStructureBenchmark()
    {
        var statistics = new DataStatistics(1);

        var M = Space.MetricMatrix;
        var I = DenseMatrix.CreateIdentity(Space.Dimensions);
        statistics.Add((M - I).FrobeniusNorm());

        PrintResults("Metric Matrix Identity Structure (‖M - I‖_F)", statistics);
    }

    /// <summary>
    /// Verifies M * M⁻¹ = I: Error = ‖M·M⁻¹ - I‖_F
    /// </summary>
    public void RunMetricMatrixInverseBenchmark()
    {
        var statistics = new DataStatistics(1);

        var M = Space.MetricMatrix;
        var Minv = Space.MetricMatrixInverse;
        var I = DenseMatrix.CreateIdentity(Space.Dimensions);
        statistics.Add((M * Minv - I).FrobeniusNorm());

        PrintResults("Metric Matrix Inverse (‖M·M⁻¹ - I‖_F)", statistics);
    }

    /// <summary>
    /// Verifies the cached determinant data (value, inverse, log) against direct computation:
    /// Error = |det - det(M)| + |1/det - detInv| + |log(det) - logAbs|
    /// </summary>
    public void RunMetricMatrixDeterminantBenchmark()
    {
        var statistics = new DataStatistics(1);

        var detData = Space.MetricMatrixDeterminant;
        var expectedDet = Space.MetricMatrix.Determinant();

        var err = Math.Abs((double)(detData.Value - expectedDet));

        if (Math.Abs((double)expectedDet) > Space.Tolerances.Zero)
            err += Math.Abs(detData.ValueInverse - 1.0 / expectedDet);

        if (expectedDet > 0)
            err += Math.Abs(detData.LogOfAbs - Math.Log(expectedDet));

        statistics.Add(err);

        PrintResults("Metric Determinant Data (value / inverse / log)", statistics);
    }


    // ---------------------------------------------------------------------
    // 2. Inner product, norm, distance
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies InnerProduct(u, v) against the explicit dot-product formula:
    /// Error = |InnerProduct(u, v) - Σ uᵢvᵢ|
    /// </summary>
    public void RunInnerProductFormulaBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var u = _random.GetMathNetRealVector(Dimensions);
            var v = _random.GetMathNetRealVector(Dimensions);

            var expected = 0.0;
            for (var i = 0; i < Dimensions; i++)
                expected += u[i] * v[i];

            var actual = Space.InnerProduct(u, v);
            statistics.Add(Math.Abs(actual - expected));
        }

        PrintResults("Inner Product Formula (|⟨u,v⟩ - Σuᵢvᵢ|)", statistics);
    }

    /// <summary>
    /// Verifies NormSquared(v) agrees with InnerProduct(v, v): Error = |NormSquared(v) - ⟨v,v⟩|
    /// </summary>
    public void RunNormSquaredConsistencyBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var v = _random.GetMathNetRealVector(Dimensions);
            var inner = Space.InnerProduct(v, v);
            var normSq = Space.NormSquared(v);
            statistics.Add(Math.Abs((double)(normSq - inner)));
        }

        PrintResults("Norm Squared Consistency (|‖v‖² - ⟨v,v⟩|)", statistics);
    }

    /// <summary>
    /// Verifies DistanceSquared(u, v) against the explicit ⟨u-v,u-v⟩ formula:
    /// Error = |DistanceSquared(u,v) - ⟨u-v,u-v⟩|
    /// </summary>
    public void RunDistanceSquaredFormulaBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var u = _random.GetMathNetRealVector(Dimensions);
            var v = _random.GetMathNetRealVector(Dimensions);
            var diff = u - v;
            var expected = Space.InnerProduct(diff, diff);
            var actual = Space.DistanceSquared(u, v);
            statistics.Add(Math.Abs((double)(actual - expected)));
        }

        PrintResults("Distance Squared Formula (|d² - ⟨u-v,u-v⟩|)", statistics);
    }

    /// <summary>
    /// Verifies Distance = √DistanceSquared and Norm = √NormSquared:
    /// Error = |d - √d²| + |‖v‖ - √‖v‖²|
    /// </summary>
    public void RunDistanceNormRelationBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var u = _random.GetMathNetRealVector(Dimensions);
            var v = _random.GetMathNetRealVector(Dimensions);

            var distSq = Space.DistanceSquared(u, v);
            var dist = Space.Distance(u, v);
            var distErr = Math.Abs(dist - Math.Sqrt(Math.Abs((double)distSq)));

            var normSq = Space.NormSquared(u);
            var norm = Space.Norm(u);
            var normErr = Math.Abs(norm - Math.Sqrt(Math.Abs((double)normSq)));

            statistics.Add(distErr + normErr);
        }

        PrintResults("Distance/Norm Relation (|d-√d²| + |‖v‖-√‖v‖²|)", statistics);
    }


    // ---------------------------------------------------------------------
    // 3. Basis and subspace construction
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies BasisVector(i) is exactly the i-th standard basis vector:
    /// Error = max over i,j of |eᵢⱼ - δᵢⱼ|
    /// </summary>
    public void RunBasisVectorBenchmark()
    {
        var statistics = new DataStatistics(1);

        var maxErr = 0.0;
        for (var i = 0; i < Dimensions; i++)
        {
            var e = Space.BasisVector(i);
            for (var j = 0; j < Dimensions; j++)
            {
                var expected = j == i ? 1.0 : 0.0;
                var err = Math.Abs(e[j] - expected);
                if (err > maxErr) maxErr = err;
            }
        }
        statistics.Add(maxErr);

        PrintResults("Basis Vector Structure (max |eᵢⱼ - δᵢⱼ|)", statistics);
    }

    /// <summary>
    /// Verifies BasisColumnVectors(indices) selects the correct standard basis columns:
    /// Error = max |Mᵢⱼ - δ|
    /// </summary>
    public void RunBasisColumnVectorsBenchmark()
    {
        var statistics = new DataStatistics(1);

        var indices = Enumerable.Range(0, Math.Min((int)Dimensions, 3)).ToArray();
        var mat = Space.BasisColumnVectors(indices);

        var maxErr = 0.0;
        for (var col = 0; col < indices.Length; col++)
        {
            var idx = indices[col];
            for (var row = 0; row < Dimensions; row++)
            {
                var expected = row == idx ? 1.0 : 0.0;
                var err = Math.Abs(mat[row, col] - expected);
                if (err > maxErr) maxErr = err;
            }
        }
        statistics.Add(maxErr);

        PrintResults("Basis Column Vectors Structure (max |Mᵢⱼ - δ|)", statistics);
    }

    /// <summary>
    /// Verifies ConcatenateBases stacks subspace bases side by side correctly:
    /// Error = Σ |Combined[:, offset:offset+k] - Subspace_k.BasisMatrix|
    /// </summary>
    public void RunConcatenateBasesBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var subspaces = new List<QuadraticSubspaceBase>();
            for (var k = 1; k <= Math.Min((int)Dimensions, 4); k++)
            {
                var basis = _random.GetMathNetOrthogonalMatrix(Dimensions, k);
                var sub = Space.Subspace(basis, 1.0, true);
                subspaces.Add(sub);
            }

            var combined = Space.ConcatenateBases(subspaces.ToArray());

            var err = 0.0;
            var colOffset = 0;
            foreach (var sub in subspaces)
            {
                var subMat = sub.BasisMatrix;
                for (var c = 0; c < sub.SubspaceDimensions; c++)
                for (var r = 0; r < Dimensions; r++)
                    err += Math.Abs(combined[r, colOffset + c] - subMat[r, c]);

                colOffset += sub.SubspaceDimensions;
            }

            statistics.Add(err);
        }

        PrintResults("Concatenate Bases Consistency (Σ|combined - subspace|)", statistics);
    }


    // ---------------------------------------------------------------------
    // 4. Metric-weighted operations
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies GetMetricWeightedVector(v) equals M·v: Error = ‖M·v - result‖₂
    /// </summary>
    public void RunMetricWeightedVectorBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var v = _random.GetMathNetRealVector(Dimensions);
            var expected = Space.MetricMatrix * v;
            var actual = Space.GetMetricWeightedVector(v);
            statistics.Add((actual - expected).L2Norm());
        }

        PrintResults("Metric-Weighted Vector (‖M·v - result‖₂)", statistics);
    }

    /// <summary>
    /// Verifies GetMetricWeightedColumnVectors(B) equals M·B: Error = ‖M·B - result‖_F
    /// </summary>
    public void RunMetricWeightedColumnsBenchmark()
    {
        var statistics = new DataStatistics(Trials);
        var cols = Math.Min((int)Dimensions, 5);

        for (var trial = 0; trial < Trials; trial++)
        {
            var B = _random.GetMathNetRealDenseMatrix(Dimensions, cols);
            var expected = Space.MetricMatrix * B;
            var actual = Space.GetMetricWeightedColumnVectors(B);
            statistics.Add((actual - expected).FrobeniusNorm());
        }

        PrintResults("Metric-Weighted Columns (‖M·B - result‖_F)", statistics);
    }

    /// <summary>
    /// Verifies GetMetricGramMatrix(B) equals Bᵀ·M·B: Error = ‖G - BᵀMB‖_F
    /// </summary>
    public void RunMetricGramMatrixBenchmark()
    {
        var statistics = new DataStatistics(Trials);
        var cols = Math.Min((int)Dimensions, 4);

        for (var trial = 0; trial < Trials; trial++)
        {
            var B = _random.GetMathNetRealDenseMatrix(Dimensions, cols);
            var G = Space.GetMetricGramMatrix(B);
            var expected = B.TransposeThisAndMultiply((Matrix<double>)Space.MetricMatrix) * B;
            statistics.Add((G - expected).FrobeniusNorm());
        }

        PrintResults("Metric Gram Matrix (‖G - BᵀMB‖_F)", statistics);
    }

    /// <summary>
    /// Verifies the reciprocal frame satisfies Aᵀ·M·A_recip = I: Error = ‖AᵀM·A_recip - I‖_F
    /// </summary>
    public void RunReciprocalFrameBenchmark()
    {
        var statistics = new DataStatistics(Trials);
        var cols = Math.Min((int)Dimensions, 4);

        for (var trial = 0; trial < Trials; trial++)
        {
            var A = _random.GetMathNetRealDenseMatrix(Dimensions, cols);
            var Arec = Space.GetReciprocalFrame(A);
            var check = A.TransposeThisAndMultiply((Matrix<double>)Space.MetricMatrix) * Arec;
            var I = DenseMatrix.CreateIdentity(cols);
            statistics.Add((check - I).FrobeniusNorm());
        }

        PrintResults("Reciprocal Frame (‖AᵀM·A_recip - I‖_F)", statistics);
    }


    // ---------------------------------------------------------------------
    // 5. Orthogonality and alignment
    // ---------------------------------------------------------------------

    /// <summary>
    /// Builds a metric-orthonormal basis via modified Gram-Schmidt and verifies both the
    /// resulting metric Gram matrix and the IsMetricOrthonormal() predicate:
    /// Error = ‖Gram(ortho) - I‖_F + (1 if IsMetricOrthonormal() disagrees, else 0)
    /// </summary>
    public void RunMetricOrthonormalityBenchmark()
    {
        var statistics = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 3);

        for (var trial = 0; trial < Trials; trial++)
        {
            var basis = _random.GetMathNetRealDenseMatrix(Dimensions, k);
            var ortho = basis.Clone();

            for (var j = 0; j < k; j++)
            {
                for (var i = 0; i < j; i++)
                {
                    var dot = Space.InnerProduct(ortho.Column(j), ortho.Column(i));
                    var normI = Space.NormSquared(ortho.Column(i));
                    if (Math.Abs((double)normI) > Space.Tolerances.Zero)
                    {
                        var factor = dot / normI;
                        for (var r = 0; r < Dimensions; r++)
                            ortho[r, j] -= factor * ortho[r, i];
                    }
                }

                var normJ = Space.NormSquared(ortho.Column(j));
                if (Math.Abs((double)normJ) > Space.Tolerances.Zero)
                {
                    var factor = 1.0 / Math.Sqrt(Math.Abs((double)normJ));
                    for (var r = 0; r < Dimensions; r++)
                        ortho[r, j] *= factor;
                }
            }

            var gram = Space.GetMetricGramMatrix(ortho);
            var I = DenseMatrix.CreateIdentity(k);
            var gramErr = (gram - I).FrobeniusNorm();
            var boolErr = Space.IsMetricOrthonormal(ortho) ? 0.0 : 1.0;

            statistics.Add(gramErr + boolErr);
        }

        PrintResults("Metric Orthonormality (‖Gram-I‖_F + predicate mismatch)", statistics);
    }


    // ---------------------------------------------------------------------
    // 6. Isometry and similarity checks
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies IsIsometryMap correctly rejects a generic random matrix:
    /// Error = 1 if a random (almost surely non-isometric) matrix is misreported as an
    /// isometry, else 0
    /// </summary>
    public void RunIsometryMapRejectionBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var A = _random.GetMathNetRealDenseMatrix(Dimensions, Dimensions);
            statistics.Add(Space.IsIsometryMap(A) ? 1.0 : 0.0);
        }

        PrintResults("Isometry Map Rejection (false-positive rate)", statistics);
    }

    /// <summary>
    /// Verifies IsAntiIsometryMap correctly rejects -I. A point reflection is an isometry,
    /// not an anti-isometry, since the Euclidean metric is positive definite:
    /// Error = 1 if -I is misreported as an anti-isometry, else 0
    /// </summary>
    public void RunAntiIsometryMapBenchmark()
    {
        var statistics = new DataStatistics(1);

        var negI = -DenseMatrix.CreateIdentity(Dimensions);
        statistics.Add(Space.IsAntiIsometryMap(negI) ? 1.0 : 0.0);

        PrintResults("Anti-Isometry Rejection of -I", statistics);
    }

    /// <summary>
    /// Verifies IsAntiIsometryMap executes without throwing for an arbitrary random matrix:
    /// Error = 1 if an exception is thrown, else 0
    /// </summary>
    public void RunAntiIsometryMapRobustnessBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var A = _random.GetMathNetRealDenseMatrix(Dimensions, Dimensions);
            try
            {
                _ = Space.IsAntiIsometryMap(A);
                statistics.Add(0.0);
            }
            catch
            {
                statistics.Add(1.0);
            }
        }

        PrintResults("Anti-Isometry Robustness (exception rate)", statistics);
    }

    /// <summary>
    /// Verifies GetSimilarityMapRatio never returns NaN for an arbitrary random matrix:
    /// Error = 1 if sigma is NaN, else 0
    /// </summary>
    public void RunSimilarityMapRatioRobustnessBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var A = _random.GetMathNetRealDenseMatrix(Dimensions, Dimensions);
            Space.GetSimilarityMapRatio(A, out var sigma);
            statistics.Add(double.IsNaN(sigma) ? 1.0 : 0.0);
        }

        PrintResults("Similarity Map Ratio Robustness (NaN rate)", statistics);
    }


    // ---------------------------------------------------------------------
    // 7. Optimal rotation methods
    // ---------------------------------------------------------------------


    // ---------------------------------------------------------------------
    // 8. Subspace creation methods
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies Scalar() and Pseudoscalar() construct the expected grade-0 and grade-n
    /// blades: Error = structural/weight mismatches + ‖Pseudoscalar basis - I‖_F
    /// </summary>
    public void RunScalarAndPseudoscalarBenchmark()
    {
        var statistics = new DataStatistics(1);

        var scalar = Space.Scalar(2.5);
        var err = scalar.SubspaceDimensions == 0 ? 0.0 : 1.0;
        err += Math.Abs(scalar.Weight - 2.5);

        var ps = Space.Pseudoscalar(3.0);
        err += ps.SubspaceDimensions == Dimensions ? 0.0 : 1.0;
        err += Math.Abs(ps.Weight - 3.0);

        var I = DenseMatrix.CreateIdentity(Dimensions);
        err += (ps.BasisMatrix - I).FrobeniusNorm();

        statistics.Add(err);

        PrintResults("Scalar & Pseudoscalar Construction", statistics);
    }

    /// <summary>
    /// Verifies Vector() and Subspace() construct correctly normalized, orthonormal blades:
    /// Error = vector weight/norm mismatch + subspace orthonormality deviation
    /// </summary>
    public void RunSubspaceAndVectorBenchmark()
    {
        var statistics = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 3);

        for (var trial = 0; trial < Trials; trial++)
        {
            var err = 0.0;

            var v = _random.GetMathNetRealVector(Dimensions);
            var vecSub = Space.Vector(v, 2.0);
            err += vecSub.SubspaceDimensions == 1 ? 0.0 : 1.0;
            err += Math.Abs(vecSub.Weight - 2.0 * v.L2Norm());

            var basisVec = vecSub.BasisMatrix.Column(0);
            err += Math.Abs(basisVec.L2Norm() - 1.0);

            var B = _random.GetMathNetRealDenseMatrix(Dimensions, k);
            var sub = Space.Subspace(B, 1.5);
            err += sub.SubspaceDimensions == k ? 0.0 : 1.0;

            var cols = sub.BasisMatrix.EnumerateColumns().ToList<RealVector>();
            for (var i = 0; i < k; i++)
            for (var j = i; j < k; j++)
            {
                var dot = cols[i].DotProduct(cols[j]);
                var expected = i == j ? 1.0 : 0.0;
                err += Math.Abs(dot - expected);
            }

            statistics.Add(err);
        }

        PrintResults("Subspace & Vector Construction", statistics);
    }

    /// <summary>
    /// Verifies HyperplaneFromEuclideanNormal builds the correct orthogonal complement
    /// and weight: Error = dimension mismatch + Σ|basis·normal| + |weight - weight·‖normal‖|
    /// </summary>
    public void RunHyperplaneFromEuclideanNormalBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var normal = _random.GetMathNetRealVector(Dimensions);
            const double weight = 2.0;
            var hyper = Space.HyperplaneFromEuclideanNormal(normal, weight);

            var err = hyper.SubspaceDimensions == Dimensions - 1 ? 0.0 : 1.0;

            var basis = hyper.BasisMatrix;
            for (var c = 0; c < basis.ColumnCount; c++)
                err += Math.Abs(normal.DotProduct(basis.Column(c)));

            var expectedWeight = weight * normal.L2Norm();
            err += Math.Abs(hyper.Weight - expectedWeight);

            statistics.Add(err);
        }

        PrintResults("Hyperplane From Euclidean Normal", statistics);
    }

    /// <summary>
    /// Verifies BivectorSubspaceFromMatrix reconstructs the originating bivector matrix:
    /// Error = ‖reconstructed - original‖_F + |weight² · det(Gram) - magnitude²|
    /// </summary>
    public void RunBivectorSubspaceFromMatrixBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var biv = Space.RandomBivectorSubspace(_random);
            var sub = Space.BivectorSubspaceFromMatrix(biv.GetBivectorMatrix());

            var err = sub.SubspaceDimensions == 2 ? 0.0 : 1.0;

            var reconstructed = sub.GetBivectorMatrix();
            err += (reconstructed - biv.GetBivectorMatrix()).FrobeniusNorm();

            err += Math.Abs(
                sub.Weight.Square() * biv.MetricGramMatrix.Determinant() - biv.MagnitudeSquared());

            statistics.Add(err);
        }

        PrintResults("Bivector Subspace From Matrix Reconstruction", statistics);
    }


    // ---------------------------------------------------------------------
    // 9. Similitude and bivector methods
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies SimilitudeFromIsometryMatrix round-trips the similarity matrix exactly:
    /// Error = ‖R - S.GetSimilarityMatrix()‖_F
    /// </summary>
    public void RunSimilitudeFromIsometryMatrixBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var biv = Space.RandomBivector(_random) * 0.1;
            var R = biv.ExpAsMatrix();
            var sim = Space.SimilitudeFromIsometryMatrix(R, 1.0);
            var R2 = sim.GetSimilarityMatrix();
            statistics.Add((R - R2).FrobeniusNorm());
        }

        PrintResults("Similitude From Isometry Matrix Roundtrip", statistics);
    }

    /// <summary>
    /// Verifies SimilitudeFromSimilarityMatrix extracts the correct scale and matrix from
    /// a scaled isometry S = scale·R: Error = ‖S - S'.GetSimilarityMatrix()‖_F + |scale - S'.ScalingFactor|
    /// </summary>
    public void RunSimilitudeFromSimilarityMatrixBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var biv = Space.RandomBivector(_random) * 0.1;
            var R = biv.ExpAsMatrix();
            const double scale = 1.5;
            var S = scale * R;
            var sim = Space.SimilitudeFromSimilarityMatrix(S);
            var S2 = sim.GetSimilarityMatrix();

            var err = (S - S2).FrobeniusNorm();
            err += Math.Abs(sim.ScalingFactor - scale);

            statistics.Add(err);
        }

        PrintResults("Similitude From Similarity Matrix Extraction", statistics);
    }

    /// <summary>
    /// Verifies IdentitySimilitude(scale) returns scale·I exactly:
    /// Error = ‖R - scale·I‖_F + |S.ScalingFactor - scale|
    /// </summary>
    public void RunIdentitySimilitudeBenchmark()
    {
        var statistics = new DataStatistics(1);

        const double scalingFactor = 2.435;
        var sim = Space.IdentitySimilitude(scalingFactor);
        var R = sim.GetSimilarityMatrix();
        var I = scalingFactor * DenseMatrix.CreateIdentity(Dimensions);

        var err = (R - I).FrobeniusNorm();
        err += Math.Abs(sim.ScalingFactor - scalingFactor);

        statistics.Add(err);

        PrintResults("Identity Similitude (‖R - scale·I‖_F)", statistics);
    }

    /// <summary>
    /// Verifies BivectorFromRotorSimilitude recovers the generator of a rotor similitude:
    /// Error = ‖exp(B) - exp(B')‖_F
    /// </summary>
    public void RunBivectorFromRotorSimilitudeBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var biv = Space.RandomBivector(_random);
            var sim = biv.Exp();
            var recovered = Space.BivectorFromRotorSimilitude(sim);

            statistics.Add((biv.ExpAsMatrix() - recovered.ExpAsMatrix()).FrobeniusNorm());
        }

        PrintResults("Bivector From Rotor Similitude Roundtrip", statistics);
    }


    // ---------------------------------------------------------------------
    // 11. Eigenspace methods (generic)
    // ---------------------------------------------------------------------


    // ---------------------------------------------------------------------
    // 12. Metric coordinate transform (positive definite)
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the metric coordinate transform L is the identity for the Euclidean metric
    /// and satisfies LᵀL = M: Error = Σ|Lᵢᵢ - 1| + ‖LᵀL - M‖_F
    /// </summary>
    public void RunMetricCoordinateTransformBenchmark()
    {
        var statistics = new DataStatistics(1);

        var LT = Space.GetMetricCoordinateTransform();

        var err = 0.0;
        for (var i = 0; i < Dimensions; i++)
            err += Math.Abs((double)(LT[i, i] - 1));

        var prod = LT.TransposeThisAndMultiply(LT);
        err += (prod - Space.MetricMatrix).FrobeniusNorm();

        statistics.Add(err);

        PrintResults("Metric Coordinate Transform (LᵀL = M)", statistics);
    }


    // ---------------------------------------------------------------------
    // 13. Text / LaTeX export robustness
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies ToGaText/ToGaLaTeX execute without throwing on a random vector:
    /// Error = 1 per call that throws (0, 1 or 2)
    /// </summary>
    public void RunGaTextAndLaTeXBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var v = _random.GetMathNetRealVector(Dimensions);
            var err = 0.0;

            try { Space.ToGaText(v); }
            catch { err += 1.0; }

            try { Space.ToGaLaTeX(v); }
            catch { err += 1.0; }

            statistics.Add(err);
        }

        PrintResults("GA Text/LaTeX Export Robustness (exception rate)", statistics);
    }


    // ---------------------------------------------------------------------
    // 14. Base space properties & metrics
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies IsValid() and the per-entry metric matrix accessors against the identity:
    /// Error = (0/1 validity flag) + Σ|accessor - expected identity entry|
    /// </summary>
    public void RunValidityAndMatrixItemsBenchmark()
    {
        var statistics = new DataStatistics(1);

        var err = Space.IsValid() ? 0.0 : 1.0;

        for (var i = 0; i < Dimensions; i++)
        {
            err += Math.Abs((double)(Space.MetricMatrixDiagonalItem(i) - 1));

            for (var j = 0; j < Dimensions; j++)
            {
                var expected = i == j ? 1 : 0.0;
                err += Math.Abs(Space.MetricMatrixItem(i, j) - expected);
            }
        }

        statistics.Add(err);

        PrintResults("Validity & Metric Matrix Item Accessors", statistics);
    }

    /// <summary>
    /// Verifies GetMetricMatrix()/GetMetricMatrixInverse() agree with the cached properties:
    /// Error = ‖GetMetricMatrix() - MetricMatrix‖_F + ‖GetMetricMatrixInverse() - MetricMatrixInverse‖_F
    /// </summary>
    public void RunMetricMatrixAccessorConsistencyBenchmark()
    {
        var statistics = new DataStatistics(1);

        var M1 = Space.GetMetricMatrix();
        var M2 = Space.MetricMatrix;
        var err = (M1 - M2).FrobeniusNorm();

        var Minv1 = Space.GetMetricMatrixInverse();
        var Minv2 = Space.MetricMatrixInverse;
        err += (Minv1 - Minv2).FrobeniusNorm();

        statistics.Add(err);

        PrintResults("Metric Matrix Accessor Consistency", statistics);
    }

    /// <summary>
    /// Verifies IsSameMetric(self) is reflexively true: Error = 1 if false, else 0
    /// </summary>
    public void RunSameMetricBenchmark()
    {
        var statistics = new DataStatistics(1);
        statistics.Add(Space.IsSameMetric(Space) ? 0.0 : 1.0);
        PrintResults("Same-Metric Reflexivity", statistics);
    }


    // ---------------------------------------------------------------------
    // 15. Utility subspaces & alternate basis subspaces
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies ScalarZero()/VectorZero() produce zero-weight, zero-dimensional blades:
    /// Error = dimension mismatches + residual weight magnitude
    /// </summary>
    public void RunZeroSubspacesBenchmark()
    {
        var statistics = new DataStatistics(1);

        var sz = Space.ScalarZero();
        var err = sz.SubspaceDimensions == 0 ? 0.0 : 1.0;
        err += Math.Abs((double)sz.Weight);

        var vz = Space.VectorZero();
        err += vz.SubspaceDimensions == 0 ? 0.0 : 1.0;
        err += Math.Abs((double)vz.Weight);

        statistics.Add(err);

        PrintResults("Zero Scalar/Vector Subspaces", statistics);
    }

    /// <summary>
    /// Verifies BasisSubspace()/BasisSubspaces() produce the expected dimensions and counts:
    /// Error = sum of dimension/count mismatches
    /// </summary>
    public void RunBasisSubspacesBenchmark()
    {
        var statistics = new DataStatistics(1);
        var err = 0.0;

        var b0 = Space.BasisSubspace(0);
        err += b0.SubspaceDimensions == 1 ? 0.0 : 1.0;

        if (Dimensions >= 2)
        {
            var b01 = Space.BasisSubspace(0, 1);
            err += b01.SubspaceDimensions == 2 ? 0.0 : 1.0;
        }

        var all = Space.BasisSubspaces().ToList<EuclideanSubspace>();
        var expectedCount = Math.Pow(2, Dimensions);
        err += all.Count == (int)expectedCount ? 0.0 : 1.0;

        if (Dimensions >= 2)
        {
            var grade2 = Space.BasisSubspaces(2).ToList<EuclideanSubspace>();
            foreach (var s in grade2)
                err += s.SubspaceDimensions == 2 ? 0.0 : 1.0;
        }

        statistics.Add(err);

        PrintResults("Basis Subspaces Structure", statistics);
    }

    /// <summary>
    /// Verifies SubspaceFromColumns/SubspaceFromRows/Subspace(IEnumerable) all agree on
    /// dimensions: Error = dimension mismatches
    /// </summary>
    public void RunSubspaceFromRowsColumnsEnumerableBenchmark()
    {
        var statistics = new DataStatistics(Trials);
        var k = Math.Min((int)Dimensions, 2);

        for (var trial = 0; trial < Trials; trial++)
        {
            var matrix = _random.GetMathNetRealDenseMatrix(Dimensions, k);

            var err = 0.0;

            var subCols = Space.SubspaceFromColumns(matrix.ToArray());
            err += subCols.SubspaceDimensions == k ? 0.0 : 1.0;

            var subRows = Space.SubspaceFromRows(matrix.Transpose().ToArray());
            err += subRows.SubspaceDimensions == k ? 0.0 : 1.0;

            var vectors = matrix.EnumerateColumns().ToList();
            var subEnum = Space.Subspace(vectors);
            err += subEnum.SubspaceDimensions == k ? 0.0 : 1.0;

            statistics.Add(err);
        }

        PrintResults("Subspace From Rows/Columns/Enumerable Consistency", statistics);
    }


    // ---------------------------------------------------------------------
    // 16. Bivector & multivector dimensional operations
    // ---------------------------------------------------------------------


    // ---------------------------------------------------------------------
    // 17. Random generators & misc accessors
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the random generator helpers (RandomScalar/Vector/BivectorSubspace/
    /// Hyperplane/Subspace) produce blades of the expected dimension:
    /// Error = sum of dimension mismatches
    /// </summary>
    public void RunRandomGeneratorsBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var err = 0.0;

            var rs = Space.RandomScalar(_random);
            err += rs.SubspaceDimensions == 0 ? 0.0 : 1.0;

            var rv = Space.RandomVector(_random);
            err += rv.SubspaceDimensions == 1 ? 0.0 : 1.0;

            if (Dimensions >= 2)
            {
                var rb = Space.RandomBivectorSubspace(_random);
                err += rb.SubspaceDimensions == 2 ? 0.0 : 1.0;
            }

            if (Dimensions >= 1)
            {
                var rh = Space.RandomHyperplane(_random);
                err += rh.SubspaceDimensions == Dimensions - 1 ? 0.0 : 1.0;
            }

            var k = Math.Min((int)Dimensions, 3);
            var randSub = Space.RandomSubspace(k, _random);
            err += randSub.SubspaceDimensions == k ? 0.0 : 1.0;

            statistics.Add(err);
        }

        PrintResults("Random Generators Dimension Consistency", statistics);
    }

    /// <summary>
    /// Verifies MetricMatrixKind reports Euclidean storage: Error = 1 if not, else 0
    /// </summary>
    public void RunStorageKindBenchmark()
    {
        var statistics = new DataStatistics(1);
        statistics.Add(Space.MetricMatrixKind == QuadraticSpaceMetricMatrixKind.Euclidean ? 0.0 : 1.0);
        PrintResults("Storage Kind Is Euclidean", statistics);
    }

    /// <summary>
    /// Verifies the space's Tolerances object is present and internally valid:
    /// Error = 1 if null or invalid, else 0
    /// </summary>
    public void RunTolerancesValidityBenchmark()
    {
        var statistics = new DataStatistics(1);
        var err = Space.Tolerances is null ? 1.0 : 0.0;
        if (Space.Tolerances is not null)
            err += Space.Tolerances.IsValid() ? 0.0 : 1.0;

        statistics.Add(err);
        PrintResults("Tolerances Validity", statistics);
    }

    /// <summary>
    /// Verifies Vector(double[]) correctly normalizes exact-length arrays, zero-pads short
    /// arrays, and resolves an empty array to the zero vector:
    /// Error = normalized-direction deviation + padding residual + structural mismatches
    /// </summary>
    public void RunVectorFromDoubleArrayBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var err = 0.0;
            var dim = Dimensions;

            // Case 1: exact length
            var array = Enumerable.Range(0, dim).Select<int, double>(_ => _random.NextDouble()).ToArray();
            var sub = Space.Vector(array);

            var norm = Math.Sqrt(array.Sum(x => x * x));
            if (norm > Space.Tolerances.Zero)
            {
                err += sub.SubspaceDimensions == 1 ? 0.0 : 1.0;
                var vec = sub.BasisMatrix.Column(0);
                var normalized = array.Select(x => x / norm).ToArray();
                var dot = vec.DotProduct(RealVector.Build.DenseOfArray(normalized));
                err += Math.Abs(dot - 1.0);
            }
            else
            {
                err += sub.SubspaceDimensions == 0 ? 0.0 : 1.0;
            }

            // Case 2: shorter array -> padded with zeros
            if (dim >= 2)
            {
                var shortArray = array.Take(dim - 1).ToArray();
                var sub2 = Space.Vector(shortArray);
                err += sub2.SubspaceDimensions == 1 ? 0.0 : 1.0;
                var vec2 = sub2.BasisMatrix.Column(0);
                err += Math.Abs((double)vec2[dim - 1]);
            }

            // Case 3: empty array -> zero vector
            var sub3 = Space.Vector();
            err += sub3.SubspaceDimensions == 0 ? 0.0 : 1.0;

            statistics.Add(err);
        }

        PrintResults("Vector From Double Array", statistics);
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
