using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Subspaces;

/// <summary>
/// Cross-representation accuracy evaluator for the Euclidean metric, operating on the subspace (blade) classes:
/// EuclideanSubspace, CanonicalSubspace, SylvesterSubspace and WittSubspace over EuclideanQuadraticSpace(n),
/// CanonicalQuadraticSpace.Euclidean(n), SylvesterQuadraticSpace.Euclidean(n) and WittQuadraticSpace.Euclidean(n).
/// All four carry the same metric matrix M = I, so every subspace computation they expose must agree: bit-for-bit
/// where the library delegates to the shared Grassmann kernel (construction, weight algebra, duals, joins and
/// meets, Hodge data, exports), and otherwise within rounding of the Euclidean class, which this evaluator takes
/// as the reference. Each benchmark builds a blade identically in the four spaces (random orthonormal frames
/// drawn from the same generator, plus the specially shaped inputs each computation needs: spanning vectors
/// and weights of mixed sign and magnitude, vectors inside and outside the blade, frames at every grade) and
/// then compares one computation of the Canonical, Sylvester and Witt subspace classes against the same
/// computation of the Euclidean subspace class on those identical inputs — bit-level where the kernel is
/// shared, by dimension, weight and span otherwise, and by decision where the computation is a predicate.
/// Every benchmark keeps a separate DataStatistics for each compared representation and prints them side by
/// side (one line per space kind with min / median / max / outlier-ratio), so the actual error of the Canonical,
/// Sylvester and Witt class against the Euclidean class is measured and displayed separately — including zeros,
/// which confirm agreement; a maximum error above DisplayTolerance is flagged on the line.
/// Not covered, because it has no counterpart on the other three subspace classes: the Euclidean-only static
/// API of EuclideanSubspace (FromPoints, GetInvariantEigenspaces, AlignTo, GetOptimalSubspaceRotationMatrix,
/// GetOptimalBasisRotationMatrix, GetMinPrincipalAngle / GetMaxPrincipalAngle — covered by the space-level
/// evaluators or thin wrappers of the members compared here), the Sylvester-only GetMetricOrthogonalBasis /
/// GetMetricOrthogonalBasisViaMgs (they return the stored basis unchanged when the metric is Euclidean, so
/// there is no computation to compare), the Canonical-only CGA accessors GetCGaVectorEoScalar /
/// GetCGaVectorEiScalar (both return 0 exactly in a Euclidean space) and the CGA text export ToCGaEpnText /
/// ToCGaEpnLaTeX / ToCGaEoiText / ToCGaEoiLaTeX (the first two delegate to the ToGaText / ToGaLaTeX compared
/// here, the last two throw in a Euclidean space), and the SetSpace family (reinterpretation between the
/// concrete classes, whose output type is fixed by the parameter and cannot be compared class against class).
/// Also not covered: RotateUsing, whose RotationPlane input of the Orthogonal module has no constructor among
/// the compared sources; the outermorphism images it computes are exercised by MapUsing instead.
/// </summary>
public class QuadraticSubspacesEuclideanAccuracyEvaluator(int dimensions, int trials = 1000, int seed = 42)
{
    public static void RunFullBenchmarks(int[] dimensionsList, int trials = 1000, int seed = 42)
    {
        foreach (var n in dimensionsList)
            new QuadraticSubspacesEuclideanAccuracyEvaluator(n, trials, seed).RunFullBenchmark();
    }

    public static void RunFullBenchmarks(int trials = 1000, int seed = 42, int minDimensions = 2, int maxDimensions = 13)
    {
        var dimensionsList =
            Enumerable.Range(minDimensions, maxDimensions - minDimensions + 1).ToArray();

        RunFullBenchmarks(dimensionsList, trials, seed);
    }


    private readonly Random _random
        = new Random(seed + dimensions);

    /// <summary>The reference space and reference subspace class: every computation of the other three is compared against this one.</summary>
    public EuclideanQuadraticSpace EuclideanSpace { get; }
        = EuclideanQuadraticSpace.Euclidean(dimensions);

    public CanonicalQuadraticSpace CanonicalSpace { get; }
        = CanonicalQuadraticSpace.Euclidean(dimensions);

    public SylvesterQuadraticSpace SylvesterSpace { get; }
        = SylvesterQuadraticSpace.Euclidean(dimensions);

    public WittQuadraticSpace WittSpace { get; }
        = WittQuadraticSpace.Euclidean(dimensions);

    public int Dimensions { get; } = dimensions;

    public int Trials { get; } = trials;

    public double DisplayTolerance { get; set; } = 1e-7;

    /// <summary>The labels of the three representations compared with <see cref="EuclideanSpace"/>, in display order.</summary>
    private static readonly string[] RepresentationNames = ["Canonical", "Sylvester", "Witt"];


    public void RunFullBenchmark()
    {
        Console.WriteLine($"--- Accuracy Benchmark: Euclidean Metric Cross-Representation, Subspaces (dim={Dimensions}) over {Trials} trials ---");
        Console.WriteLine("    EuclideanSubspace vs CanonicalSubspace / SylvesterSubspace / WittSubspace");
        Console.WriteLine();

        // 1. Construction state, Gram data and validity
        RunConstructionStateBenchmark();

        // 2. Identity, span and orientation predicates
        RunSpanPredicateBenchmark();

        // 3. Weight algebra and graded involutions
        RunWeightAlgebraBenchmark();

        // 4. Duals, complements and Hodge data
        RunDualBenchmark();

        // 5. Inner products, contractions and wedge sums
        RunProductBenchmark();

        // 6. Projections, rejections and reflections
        RunProjectionReflectionBenchmark();

        // 7. Joins, meets, factoring and reciprocals
        RunJoinFactorBenchmark();

        // 8. Principal angles and subspace distances
        RunAngleDistanceBenchmark();

        // 9. Linear maps and basis manipulation
        RunLinearMapBenchmark();

        // 10. Decomposition, interpolation and the Karcher mean
        RunDecomposeInterpolateBenchmark();

        // 11. Alignment of a blade with the standard basis and a target
        RunAlignmentBenchmark();

        // 12. Coordinates, exports and random basis replacement
        RunExportRandomBenchmark();

        // 13. Static factories and the operator surface of the four classes
        RunFactoryOperatorBenchmark();
    }


    // ---------------------------------------------------------------------
    // 1. Construction state, Gram data and validity
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the construction state of the blade in the three representations against the Euclidean class:
    /// SpaceDimensions, SubspaceDimensions, DualSubspaceDimensions, Grade, Count and the basis entries of the
    /// built blade (bit-for-bit, the orthonormalization is performed by the shared Grassmann kernel), Weight,
    /// AbsWeight, IsValid, IsValid with an explicit tolerance, IsZero, IsNearUnitWeight, IsNearZero, IsNearZero
    /// with an explicit tolerance and the grade predicates, the metric Gram data (Gram matrix,
    /// WeightedMetricGramMatrix, Gram pseudo-inverse and inverse square root, reciprocal basis, Gram determinant
    /// value, Gram rank, metric volume, Hermitian norm squared, MagnitudeSquared / Squared / Magnitude),
    /// InnerProduct (a blade with itself and with another blade of the same grade), and the pseudoscalar
    /// quantities PseudoscalarScalingFactor and PseudoscalarOrientation of a full-grade blade.
    /// Error = bit mismatches + deviations + wrong flags, one sample per representation
    /// </summary>
    public void RunConstructionStateBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);
        var grade = 1 + (Dimensions > 2 ? 1 : 0);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var bladeInputs = new BladeInputs(
                    RandomFrame(_random, Dimensions, grade),
                    RandomFrame(_random, Dimensions, grade),
                    1.5 + _random.NextDouble(),
                    -1.0 - _random.NextDouble(),
                    0.5 + 1.5 * _random.NextDouble(),
                    RandomFrame(_random, Dimensions, Dimensions),
                    grade);

                statistics["Canonical"].Add(ConstructionStateErrors(CanonicalSpace, bladeInputs));
                statistics["Sylvester"].Add(ConstructionStateErrors(SylvesterSpace, bladeInputs));
                statistics["Witt"].Add(ConstructionStateErrors(WittSpace, bladeInputs));
            }
            catch { statistics.AddAll(10.0); }
        }

        PrintResults("Construction State & Gram Data vs Euclidean (bit mismatches + deviations + flags)", statistics);
    }

    /// <summary>Runs one trial of <see cref="RunConstructionStateBenchmark"/> for one representation.</summary>
    private double ConstructionStateErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        BladeInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var blade = space.Subspace(inputs.Basis, inputs.Weight);
        var expected = EuclideanSpace.Subspace(inputs.Basis, inputs.Weight);
        var cross = space.Subspace(inputs.OtherBasis, inputs.OtherWeight);
        var expectedCross = EuclideanSpace.Subspace(inputs.OtherBasis, inputs.OtherWeight);

        var err = 0.0;

        // Structural state of the constructed blade.
        err += SubspaceBitMismatches(blade, expected);
        err += blade.SpaceDimensions == expected.SpaceDimensions ? 0.0 : 1.0;
        err += blade.DualSubspaceDimensions == expected.DualSubspaceDimensions ? 0.0 : 1.0;
        err += blade.Grade == expected.Grade ? 0.0 : 1.0;
        err += blade.Count == expected.Count ? 0.0 : 1.0;
        err += blade.Weight == expected.Weight ? 0.0 : 1.0;
        err += blade.AbsWeight == expected.AbsWeight ? 0.0 : 1.0;

        // Validity and grade predicates, including the tolerance-parameterized overloads.
        err += blade.IsValid() == expected.IsValid() ? 0.0 : 1.0;
        err += blade.IsValid(1e-9) == expected.IsValid(1e-9) ? 0.0 : 1.0;
        err += blade.IsZero() == expected.IsZero() ? 0.0 : 1.0;
        err += blade.IsNearUnitWeight() == expected.IsNearUnitWeight() ? 0.0 : 1.0;
        err += blade.IsNearZero() == expected.IsNearZero() ? 0.0 : 1.0;
        err += blade.IsNearZero(1e-12) == expected.IsNearZero(1e-12) ? 0.0 : 1.0;
        err += blade.IsScalar() == expected.IsScalar() ? 0.0 : 1.0;
        err += blade.IsVector() == expected.IsVector() ? 0.0 : 1.0;
        err += blade.IsBivector() == expected.IsBivector() ? 0.0 : 1.0;
        err += blade.IsTrivector() == expected.IsTrivector() ? 0.0 : 1.0;
        err += blade.IsOfGrade(inputs.Grade) == expected.IsOfGrade(inputs.Grade) ? 0.0 : 1.0;

        // Gram data: the Euclidean Gram matrix is exactly I, so bit comparison applies to it too.
        err += BitMismatches(blade.MetricGramMatrix, expected.MetricGramMatrix);
        err += BitMismatches(blade.WeightedMetricGramMatrix, expected.WeightedMetricGramMatrix);
        err += BitMismatches(blade.MetricGramPseudoInverse, expected.MetricGramPseudoInverse);
        err += BitMismatches(blade.MetricInverseSquareRoot, expected.MetricInverseSquareRoot);
        err += BitMismatches(blade.GetReciprocalBasis(), expected.GetReciprocalBasis());
        err += blade.MetricGramRank == expected.MetricGramRank ? 0.0 : 1.0;

        var det = blade.MetricGramMatrixDeterminant;
        var expectedDet = expected.MetricGramMatrixDeterminant;
        err += Math.Abs(det.Value - expectedDet.Value);
        err += Math.Abs(det.ValueInverse - expectedDet.ValueInverse);
        err += Math.Abs(det.LogOfAbs - expectedDet.LogOfAbs);
        err += det.Sign.IsZero == expectedDet.Sign.IsZero ? 0.0 : 1.0;
        err += det.Sign.IsPositive == expectedDet.Sign.IsPositive ? 0.0 : 1.0;

        // Norms and magnitudes.
        err += Math.Abs(blade.MetricVolume() - expected.MetricVolume());
        err += RelativeDeviation(blade.HermitianNormSquared(), expected.HermitianNormSquared());
        err += RelativeDeviation(blade.HermitianNorm(), expected.HermitianNorm());
        err += RelativeDeviation(blade.MagnitudeSquared(), expected.MagnitudeSquared());
        err += RelativeDeviation(blade.Squared(), expected.Squared());
        err += RelativeDeviation(blade.Magnitude(), expected.Magnitude());

        // Inner products of a blade with itself and with another blade of the same grade.
        err += RelativeDeviation(blade.InnerProduct(blade), expected.InnerProduct(expected));
        err += RelativeDeviation(blade.InnerProduct(cross), expected.InnerProduct(expectedCross));

        // A full-grade blade exercises the k = n determinant and orientation branches, and the
        // pseudoscalar quantities, which are defined only there.
        var full = space.Subspace(inputs.PseudoscalarBasis, inputs.UnitWeight);
        var expectedFull = EuclideanSpace.Subspace(inputs.PseudoscalarBasis, inputs.UnitWeight);
        err += SubspaceBitMismatches(full, expectedFull);
        err += full.PseudoscalarOrientation().IsZero == expectedFull.PseudoscalarOrientation().IsZero ? 0.0 : 1.0;
        err += full.PseudoscalarOrientation().IsPositive == expectedFull.PseudoscalarOrientation().IsPositive ? 0.0 : 1.0;
        err += Math.Abs(full.PseudoscalarScalingFactor() - expectedFull.PseudoscalarScalingFactor());

        return err;
    }

    // ---------------------------------------------------------------------
    // 2. Identity, span and orientation predicates
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the identity and span predicates of the three representations agree with the Euclidean class on
    /// blades of the same grade in every branch: IsSameSpan, IsSameOrientedSpan, IsSameSubspace,
    /// IsNegativeSubspace, IsSameUnorientedSubspace (all against the identical basis, a rotated basis — the
    /// same span with a different orientation, a random independent blade — a different span, the negated
    /// weight and a scaled copy), GetRelativeScale, Contains / ContainsVector (a basis vector and a spanning
    /// vector of the blade lie inside, an outside vector does not), IsOrthogonalTo, IsIsoclinicTo and IsNull.
    /// Error = number of disagreeing decisions + relative-scale deviations, one sample per representation
    /// </summary>
        public void RunSpanPredicateBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var grade = 1 + _random.Next(Math.Max(1, Math.Min(Dimensions, 3)));
                var basis = RandomFrame(_random, Dimensions, grade);
                var sameSpanFrame = basis * ReferenceExp(0.3 * RandomSkew(_random, grade, 0.1));
                var independent = RandomFrame(_random, Dimensions, grade);
                var outside = _random.GetMathNetRealVector(Dimensions);
                var weight = 0.5 + 1.5 * _random.NextDouble();

                void Measure<TSpace, TSubspace, TBivector, TSimilitude>(string name, QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space)
                    where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
                    where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
                    where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
                    where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
                {
                    var blade = space.Subspace(basis, weight);
                    var rotated = space.Subspace(sameSpanFrame, weight);
                    var other = space.Subspace(independent, weight * 0.5 + 0.5);

                    var expectedBlade = EuclideanSpace.Subspace(basis, weight);
                    var expectedRotated = EuclideanSpace.Subspace(sameSpanFrame, weight);
                    var expectedOther = EuclideanSpace.Subspace(independent, weight * 0.5 + 0.5);

                    var errors = 0.0;

                    // Identity: the same blade, the same span with a different basis, a different blade.
                    errors += blade.IsSameSpan(rotated) == expectedBlade.IsSameSpan(expectedRotated) ? 0.0 : 1.0;
                    errors += blade.IsSameSpan(other) == expectedBlade.IsSameSpan(expectedOther) ? 0.0 : 1.0;
                    errors += blade.IsSameOrientedSpan(rotated) == expectedBlade.IsSameOrientedSpan(expectedRotated) ? 0.0 : 1.0;
                    errors += blade.IsSameOrientedSpan(other) == expectedBlade.IsSameOrientedSpan(expectedOther) ? 0.0 : 1.0;
                    errors += blade.IsSameSubspace(rotated) == expectedBlade.IsSameSubspace(expectedRotated) ? 0.0 : 1.0;
                    errors += blade.IsSameSubspace(other) == expectedBlade.IsSameSubspace(expectedOther) ? 0.0 : 1.0;
                    errors += blade.IsNegativeSubspace(blade.Negative()) == expectedBlade.IsNegativeSubspace(expectedBlade.Negative()) ? 0.0 : 1.0;
                    errors += blade.IsSameUnorientedSubspace(rotated) == expectedBlade.IsSameUnorientedSubspace(expectedRotated) ? 0.0 : 1.0;

                    // Relative scale against the rotated blade and the scaled copy.
                    errors += RelativeDeviation(blade.GetRelativeScale(rotated), expectedBlade.GetRelativeScale(expectedRotated));
                    errors += RelativeDeviation(blade.GetRelativeScale(other.Times(2.0)), expectedBlade.GetRelativeScale(expectedOther.Times(2.0)));

                    // Containment: basis vectors and spanning vectors lie inside, an outside vector does not.
                    errors += blade.ContainsVector(basis.Column(0)) == expectedBlade.ContainsVector(basis.Column(0)) ? 0.0 : 1.0;
                    errors += blade.ContainsVector(outside) == expectedBlade.ContainsVector(outside) ? 0.0 : 1.0;
                    errors += blade.Contains(other) == expectedBlade.Contains(expectedOther) ? 0.0 : 1.0;
                    errors += blade.Contains(rotated) == expectedBlade.Contains(expectedRotated) ? 0.0 : 1.0;

                    // Metric orthogonality and isocliny against the independent blade; null-ness of the blade.
                    errors += blade.IsOrthogonalTo(other) == expectedBlade.IsOrthogonalTo(expectedOther) ? 0.0 : 1.0;
                    errors += blade.IsIsoclinicTo(rotated) == expectedBlade.IsIsoclinicTo(expectedRotated) ? 0.0 : 1.0;
                    errors += blade.IsNull() == expectedBlade.IsNull() ? 0.0 : 1.0;

                    statistics[name].Add(errors);
                }

                Measure("Canonical", CanonicalSpace);
                Measure("Sylvester", SylvesterSpace);
                Measure("Witt", WittSpace);
            }
            catch { statistics.AddAll(10.0); }
        }

        PrintResults("Span & Orientation Predicates vs Euclidean (disagreements + scale deviations)", statistics);
    }


    // ---------------------------------------------------------------------
    // 3. Weight algebra and graded involutions
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the weight algebra and the graded involutions of the three representations return the same
    /// blade as the Euclidean class: WithWeight, WithScaledWeight, Clone, Negative, Times, Divide,
    /// DivideByMagnitude, DivideByMagnitudeSquared, GaReverse, GaGradeInvolution, GaCliffordConjugate,
    /// GaHermitianConjugate, GaInverse, GaHermitianInverse — at the default and at an explicit scalar
    /// factor — GetReciprocalSubspace, GaOp with a scalar operand on either side (the grade-0 branches of
    /// the wedge), the scalar and vector additions and subtractions (AddScalarSubspace,
    /// SubtractScalarSubspace, AddVectorSubspace, SubtractVectorSubspace) on a scalar blade and a vector
    /// blade, and AddSubspace / SubtractSubspace on two blades with the same stored basis (which is the
    /// parallel case: the weights combine through the relative orientation of the identical cross-Gram
    /// matrix).
    /// Error = dimension mismatch + weight deviation + span mismatch of each result,
    /// one sample per representation
    /// </summary>
    public void RunWeightAlgebraBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);
        var columns = Math.Min(2, Dimensions);
        var scale = 0.5 + 1.5 * _random.NextDouble();

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var basis = RandomFrame(_random, Dimensions, columns);
                var parallelBasis = DenseMatrix.OfMatrix(basis);
                var vector = _random.GetMathNetRealVector(Dimensions);
                var weight = 0.5 + 1.5 * _random.NextDouble();

                void Measure<TSpace, TSubspace, TBivector, TSimilitude>(string name, QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space)
                    where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
                    where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
                    where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
                    where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
                {
                    var blade = space.Subspace(basis, weight);
                    var parallel = space.Subspace(parallelBasis, weight * 0.5 + 0.25);
                    var scalarBlade = space.Scalar(weight);
                    var vectorBlade = space.Vector(vector, weight);

                    var expectedBlade = EuclideanSpace.Subspace(basis, weight);
                    var expectedParallel = EuclideanSpace.Subspace(parallelBasis, weight * 0.5 + 0.25);
                    var expectedScalar = EuclideanSpace.Scalar(weight);
                    var expectedVector = EuclideanSpace.Vector(vector, weight);

                    var err = 0.0;

                    err += SubspaceMismatch(blade.WithWeight(scale), expectedBlade.WithWeight(scale));
                    err += SubspaceMismatch(blade.WithScaledWeight(scale), expectedBlade.WithScaledWeight(scale));
                    err += SubspaceMismatch(blade.Clone(), expectedBlade.Clone());
                    err += SubspaceMismatch(blade.Negative(), expectedBlade.Negative());
                    err += SubspaceMismatch(blade.Times(scale), expectedBlade.Times(scale));
                    err += SubspaceMismatch(blade.Divide(scale), expectedBlade.Divide(scale));
                    err += SubspaceMismatch(blade.DivideByMagnitude(), expectedBlade.DivideByMagnitude());
                    err += SubspaceMismatch(blade.DivideByMagnitudeSquared(), expectedBlade.DivideByMagnitudeSquared());

                    // Involutions and conjugates, at the default and at an explicit scalar factor.
                    err += SubspaceMismatch(blade.GaReverse(), expectedBlade.GaReverse());
                    err += SubspaceMismatch(blade.GaReverse(scale), expectedBlade.GaReverse(scale));
                    err += SubspaceMismatch(blade.GaGradeInvolution(), expectedBlade.GaGradeInvolution());
                    err += SubspaceMismatch(blade.GaGradeInvolution(scale), expectedBlade.GaGradeInvolution(scale));
                    err += SubspaceMismatch(blade.GaCliffordConjugate(), expectedBlade.GaCliffordConjugate());
                    err += SubspaceMismatch(blade.GaCliffordConjugate(scale), expectedBlade.GaCliffordConjugate(scale));
                    err += SubspaceMismatch(blade.GaHermitianConjugate(), expectedBlade.GaHermitianConjugate());
                    err += SubspaceMismatch(blade.GaHermitianConjugate(scale), expectedBlade.GaHermitianConjugate(scale));
                    err += SubspaceMismatch(blade.GaInverse(), expectedBlade.GaInverse());
                    err += SubspaceMismatch(blade.GaInverse(scale), expectedBlade.GaInverse(scale));
                    err += SubspaceMismatch(blade.GaHermitianInverse(), expectedBlade.GaHermitianInverse());
                    err += SubspaceMismatch(blade.GaHermitianInverse(scale), expectedBlade.GaHermitianInverse(scale));
                    err += SubspaceMismatch(blade.GetReciprocalSubspace(), expectedBlade.GetReciprocalSubspace());

                    // Wedge with a scalar operand: the grade-0 branches of GaOp on both operand sides.
                    err += SubspaceMismatch(scalarBlade.GaOp(blade), expectedScalar.GaOp(expectedBlade));
                    err += SubspaceMismatch(blade.GaOp(scalarBlade), expectedBlade.GaOp(expectedScalar));

                    // Scalar and vector algebra.
                    err += SubspaceMismatch(scalarBlade.AddScalarSubspace(scale), expectedScalar.AddScalarSubspace(scale));
                    err += SubspaceMismatch(scalarBlade.SubtractScalarSubspace(scale), expectedScalar.SubtractScalarSubspace(scale));
                    err += SubspaceMismatch(vectorBlade.AddVectorSubspace(vector), expectedVector.AddVectorSubspace(vector));
                    err += SubspaceMismatch(vectorBlade.SubtractVectorSubspace(vector), expectedVector.SubtractVectorSubspace(vector));

                    // Same-grade addition and subtraction of parallel blades (weights combine by orientation).
                    err += SubspaceMismatch(blade.AddSubspace(parallel), expectedBlade.AddSubspace(expectedParallel));
                    err += SubspaceMismatch(blade.SubtractSubspace(parallel), expectedBlade.SubtractSubspace(expectedParallel));

                    statistics[name].Add(err);
                }

                Measure("Canonical", CanonicalSpace);
                Measure("Sylvester", SylvesterSpace);
                Measure("Witt", WittSpace);
            }
            catch { statistics.AddAll(10.0); }
        }

        PrintResults("Weight Algebra & Involutions vs Euclidean (dimensions / weight / span)", statistics);
    }

    // ---------------------------------------------------------------------
    // 4. Duals, complements and Hodge data
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the dual machinery of the three representations agrees with the Euclidean class: GaUndual,
    /// GaDual, HodgeDual, HodgeUndual and Complement — at the default and at an explicit scaling factor —
    /// GetHodgeDualData (the returned weight and the basis of the orthogonal complement),
    /// GetEuclideanOrientedHyperplaneNormal (of a hyperplane blade), the blade exp of a 2-blade GaExp (its
    /// scalar and blade parts), and the enumeration of basis and spanning vectors (BasisVectors,
    /// SpanningVectors, BasisVectorsAsSubspaces, SpanningVectorsAsSubspaces, the read-only list surface and
    /// both indexers). The duals run through every grade: a scalar (giving the full complement), a mid-grade
    /// blade, a hyperplane, and the pseudoscalar.
    /// Error = subspace mismatches of the dual results + weight and span deviations of the Hodge data +
    /// bit mismatches of the enumerated vectors, one sample per representation
    /// </summary>
    public void RunDualBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);
        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                // Cycle through every grade 0…n so the dual of a scalar, a mid-grade blade, a hyperplane
                // and the pseudoscalar are all exercised.
                var grade = trial % (Dimensions + 1);
                var basis = RandomFrame(_random, Dimensions, Math.Min(grade, Dimensions));
                var weight = 0.5 + 1.5 * _random.NextDouble();
                var scale = 0.5 + 1.5 * _random.NextDouble();

                void Measure<TSpace, TSubspace, TBivector, TSimilitude>(string name, QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space)
                    where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
                    where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
                    where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
                    where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
                {
                    var blade = space.Subspace(basis, weight);
                    var expectedBlade = EuclideanSpace.Subspace(basis, weight);

                    var err = 0.0;

                    err += SubspaceMismatch(blade.GaUndual(), expectedBlade.GaUndual());
                    err += SubspaceMismatch(blade.GaDual(), expectedBlade.GaDual());
                    err += SubspaceMismatch(blade.HodgeDual(), expectedBlade.HodgeDual());
                    err += SubspaceMismatch(blade.HodgeUndual(), expectedBlade.HodgeUndual());
                    err += SubspaceMismatch(blade.Complement(), expectedBlade.Complement());

                    // The same five duals at an explicit scaling factor.
                    err += SubspaceMismatch(blade.GaUndual(scale), expectedBlade.GaUndual(scale));
                    err += SubspaceMismatch(blade.GaDual(scale), expectedBlade.GaDual(scale));
                    err += SubspaceMismatch(blade.HodgeDual(scale), expectedBlade.HodgeDual(scale));
                    err += SubspaceMismatch(blade.HodgeUndual(scale), expectedBlade.HodgeUndual(scale));
                    err += SubspaceMismatch(blade.Complement(scale), expectedBlade.Complement(scale));

                    var (dualWeight, dualBasis) = blade.GetHodgeDualData();
                    var (expectedWeight, expectedBasis) = expectedBlade.GetHodgeDualData();
                    err += RelativeDeviation(dualWeight, expectedWeight);
                    err += SubspaceMismatch(
                        space.Subspace(dualBasis, dualWeight, true),
                        EuclideanSpace.Subspace(expectedBasis, expectedWeight, true));

                    // The oriented normal of a hyperplane blade.
                    if (blade.SubspaceDimensions == Dimensions - 1)
                        err += RelativeDeviation(
                            blade.GetEuclideanOrientedHyperplaneNormal(),
                            expectedBlade.GetEuclideanOrientedHyperplaneNormal());

                    // Exponential of a 2-blade: the pair of scalar and blade parts.
                    if (blade.SubspaceDimensions == 2)
                    {
                        var (scalarPart, bladePart) = blade.GaExp();
                        var (expectedScalar, expectedBladePart) = expectedBlade.GaExp();
                        err += RelativeDeviation(scalarPart, expectedScalar);
                        err += SubspaceMismatch(bladePart, expectedBladePart);
                    }

                    // Vector enumerations: bit-for-bit through the shared basis (a scalar has none).
                    if (blade.SubspaceDimensions > 0)
                    {
                        // Both indexers: the [row, col] entry and the [index] vector column.
                        err += BitMismatches(blade[0, 0], expectedBlade[0, 0]);
                        err += BitMismatches(blade[0], expectedBlade[0]);
                        err += BitMismatches(blade.BasisVector(0), expectedBlade.BasisVector(0));

                        // The read-only list surface (Count, GetEnumerator and the indexer it uses).
                        err += BitMismatches(blade.ToList()[0], expectedBlade.ToList()[0]);

                        // Basis and spanning vectors, as vectors and as grade-1 subspaces.
                        err += SubspaceMismatch(
                            blade.BasisVectorsAsSubspaces().ToList()[0],
                            expectedBlade.BasisVectorsAsSubspaces().ToList()[0]);
                        err += SubspaceMismatch(
                            blade.SpanningVectorsAsSubspaces().ToList()[0],
                            expectedBlade.SpanningVectorsAsSubspaces().ToList()[0]);
                        err += BitMismatches(
                            DenseMatrix.OfColumnVectors(blade.BasisVectors()),
                            DenseMatrix.OfColumnVectors(expectedBlade.BasisVectors()));
                        err += BitMismatches(
                            DenseMatrix.OfColumnVectors(blade.SpanningVectors()),
                            DenseMatrix.OfColumnVectors(expectedBlade.SpanningVectors()));
                    }

                    statistics[name].Add(err);
                }

                Measure("Canonical", CanonicalSpace);
                Measure("Sylvester", SylvesterSpace);
                Measure("Witt", WittSpace);
            }
            catch { statistics.AddAll(10.0); }
        }

        PrintResults("Duals & Hodge Data vs Euclidean (subspace mismatches + deviations)", statistics);
    }


    // ---------------------------------------------------------------------
    // 5. Inner products, contractions and wedge sums
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the product family of the three representations agrees with the Euclidean class: GaOp /
    /// DirectSum (the wedge of two blades, the variadic DirectSum of three blades, and the dependent case
    /// that gives the zero blade), GaSp, GaLcp / LeftContraction (grade(A) at, below and above grade(B)),
    /// GaRcp / RightContraction, GaFdp / SymmetricInnerProduct, VectorLeftContraction and
    /// VectorRightContraction (v inside and outside the blade), and the volume factors
    /// GetVolumeContractionFactor and GetEffectiveVolumeContractionFactor between a blade and its rotated
    /// image.
    /// Error = subspace mismatches of the product blades + relative deviations of the scalar results,
    /// one sample per representation
    /// </summary>
    public void RunProductBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var gradeA = 1 + _random.Next(Math.Max(1, Dimensions));
                var gradeB = 1 + _random.Next(Math.Max(1, Dimensions));
                var basisA = RandomFrame(_random, Dimensions, gradeA);
                var basisB = RandomFrame(_random, Dimensions, gradeB);
                var vector = _random.GetMathNetRealVector(Dimensions);
                var inside = (basisA * RandomFrame(_random, gradeA, 1)).Column(0);
                var weight = 0.5 + 1.5 * _random.NextDouble();
                var otherWeight = 0.25 + 0.5 * _random.NextDouble();
                var rotation = ReferenceExp(0.2 * RandomSkew(_random, Dimensions, 0.1));
                var extraBasis = RandomFrame(_random, Dimensions, 1);

                void Measure<TSpace, TSubspace, TBivector, TSimilitude>(string name, QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space)
                    where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
                    where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
                    where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
                    where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
                {
                    var a = space.Subspace(basisA, weight);
                    var b = space.Subspace(basisB, otherWeight);

                    var expectedA = EuclideanSpace.Subspace(basisA, weight);
                    var expectedB = EuclideanSpace.Subspace(basisB, otherWeight);

                    var err = 0.0;

                    // Wedge: the sum of grades, or the zero blade when the vectors are dependent.
                    if (gradeA + gradeB <= Dimensions)
                    {
                        err += SubspaceMismatch(a.GaOp(b), expectedA.GaOp(expectedB));
                        err += SubspaceMismatch(a.DirectSum(b), expectedA.DirectSum(expectedB));

                        // Variadic direct sum of three blades (the params overload), when one
                        // direction of capacity is left.
                        if (gradeA + gradeB < Dimensions)
                        {
                            var c = space.Subspace(extraBasis, 1.0);
                            var expectedC = EuclideanSpace.Subspace(extraBasis, 1.0);
                            err += SubspaceMismatch(a.DirectSum(b, c), expectedA.DirectSum(expectedB, expectedC));
                        }
                    }

                    // Scalar product and the inner products through InnerProduct (equal grades).
                    err += SubspaceMismatch(a.GaSp(b), expectedA.GaSp(expectedB));

                    // Contractions: gradeA below, at and above gradeB (zero and scalar results included).
                    err += SubspaceMismatch(a.GaLcp(b), expectedA.GaLcp(expectedB));
                    err += SubspaceMismatch(a.GaRcp(b), expectedA.GaRcp(expectedB));
                    err += SubspaceMismatch(a.GaFdp(b), expectedA.GaFdp(expectedB));
                    err += SubspaceMismatch(a.LeftContraction(b), expectedA.LeftContraction(expectedB));
                    err += SubspaceMismatch(a.RightContraction(b), expectedA.RightContraction(expectedB));

                    // Vector contractions with v inside the blade (full result) and v outside (zero or scalar).
                    err += SubspaceMismatch(a.VectorLeftContraction(inside), expectedA.VectorLeftContraction(inside));
                    err += SubspaceMismatch(a.VectorRightContraction(inside), expectedA.VectorRightContraction(inside));
                    err += SubspaceMismatch(a.VectorLeftContraction(vector), expectedA.VectorLeftContraction(vector));
                    err += SubspaceMismatch(a.VectorRightContraction(vector), expectedA.VectorRightContraction(vector));

                    // Volume factors between the blade and its rotated image.
                    var rotatedA = a.MapUsing(rotation);
                    var expectedRotatedA = expectedA.MapUsing(rotation);
                    err += RelativeDeviation(a.GetVolumeContractionFactor(rotatedA), expectedA.GetVolumeContractionFactor(expectedRotatedA));
                    err += RelativeDeviation(a.GetEffectiveVolumeContractionFactor(rotatedA), expectedA.GetEffectiveVolumeContractionFactor(expectedRotatedA));

                    statistics[name].Add(err);
                }

                Measure("Canonical", CanonicalSpace);
                Measure("Sylvester", SylvesterSpace);
                Measure("Witt", WittSpace);
            }
            catch { statistics.AddAll(10.0); }
        }

        PrintResults("Products & Contractions vs Euclidean (subspace mismatches + deviations)", statistics);
    }

    // ---------------------------------------------------------------------
    // 6. Projections, rejections and reflections
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the projection and reflection family of the three representations agrees with the Euclidean
    /// class: ProjectVector and ProjectColumnVectors (a vector / columns inside the blade, outside it, and the
    /// blade basis itself), RejectVector, ProjectSubspace and RejectSubspace (a same-grade blade and an
    /// independent blade), GetProjectionMatrix and GetReflectionMatrix, ReflectVector and
    /// ReflectColumnVectors, ReflectSubspace / ReflectInSubspace and the OPNS/IPNS reflection wrappers
    /// (OpnsReflectInOpnsSubspace, OpnsReflectInIpnsSubspace, IpnsReflectInOpnsSubspace,
    /// IpnsReflectInIpnsSubspace), and ReflectInHyperPlane / ProjectOnHyperPlane with a random non-null normal.
    /// Error = relative deviations of the vectors and matrices + subspace mismatches of the blade results,
    /// one sample per representation
    /// </summary>
    public void RunProjectionReflectionBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);
        var columns = Math.Min(Dimensions, 2);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var basis = RandomFrame(_random, Dimensions, columns);
                var sameGrade = RandomFrame(_random, Dimensions, columns);
                var normal = _random.GetMathNetRealVector(Dimensions);
                var vector = _random.GetMathNetRealVector(Dimensions);
                var inside = (basis * RandomFrame(_random, columns, 1)).Column(0);
                var targets = _random.GetMathNetRealDenseMatrix(Dimensions, Math.Min(Dimensions, 3));
                var weight = 0.5 + 1.5 * _random.NextDouble();

                void Measure<TSpace, TSubspace, TBivector, TSimilitude>(string name, QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space)
                    where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
                    where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
                    where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
                    where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
                {
                    var blade = space.Subspace(basis, weight);
                    var other = space.Subspace(sameGrade, 1.0);

                    var expectedBlade = EuclideanSpace.Subspace(basis, weight);
                    var expectedOther = EuclideanSpace.Subspace(sameGrade, 1.0);

                    var err = 0.0;

                    // Projections of a vector and of columns, both inside and outside the blade.
                    err += RelativeDeviation(blade.ProjectVector(vector), expectedBlade.ProjectVector(vector));
                    err += RelativeDeviation(blade.ProjectVector(inside), expectedBlade.ProjectVector(inside));
                    err += RelativeDeviation(blade.ProjectColumnVectors(targets), expectedBlade.ProjectColumnVectors(targets));
                    err += RelativeDeviation(blade.RejectVector(vector), expectedBlade.RejectVector(vector));

                    // Projections of another blade: same grade and independent.
                    err += SubspaceMismatch(blade.ProjectSubspace(other), expectedBlade.ProjectSubspace(expectedOther));
                    err += SubspaceMismatch(blade.RejectSubspace(other), expectedBlade.RejectSubspace(expectedOther));

                    // The projection and reflection matrices.
                    err += RelativeDeviation(blade.GetProjectionMatrix(), expectedBlade.GetProjectionMatrix());
                    err += RelativeDeviation(blade.GetReflectionMatrix(), expectedBlade.GetReflectionMatrix());

                    // Reflections of vectors, columns and blades.
                    err += RelativeDeviation(blade.ReflectVector(vector), expectedBlade.ReflectVector(vector));
                    err += RelativeDeviation(blade.ReflectColumnVectors(targets), expectedBlade.ReflectColumnVectors(targets));
                    err += SubspaceMismatch(blade.ReflectSubspace(other), expectedBlade.ReflectSubspace(expectedOther));
                    err += SubspaceMismatch(blade.ReflectInSubspace(other), expectedBlade.ReflectInSubspace(expectedOther));

                    // OPNS / IPNS wrappers around the same reflection.
                    err += SubspaceMismatch(blade.OpnsReflectInOpnsSubspace(other), expectedBlade.OpnsReflectInOpnsSubspace(expectedOther));
                    err += SubspaceMismatch(blade.OpnsReflectInIpnsSubspace(other), expectedBlade.OpnsReflectInIpnsSubspace(expectedOther));
                    err += SubspaceMismatch(blade.IpnsReflectInOpnsSubspace(other), expectedBlade.IpnsReflectInOpnsSubspace(expectedOther));
                    err += SubspaceMismatch(blade.IpnsReflectInIpnsSubspace(other), expectedBlade.IpnsReflectInIpnsSubspace(expectedOther));

                    // Hyperplane reflection and projection of the blade with a non-null normal.
                    err += SubspaceMismatch(blade.ReflectInHyperPlane(normal), expectedBlade.ReflectInHyperPlane(normal));
                    err += SubspaceMismatch(blade.ProjectOnHyperPlane(normal), expectedBlade.ProjectOnHyperPlane(normal));

                    statistics[name].Add(err);
                }

                Measure("Canonical", CanonicalSpace);
                Measure("Sylvester", SylvesterSpace);
                Measure("Witt", WittSpace);
            }
            catch { statistics.AddAll(10.0); }
        }

        PrintResults("Projections & Reflections vs Euclidean (deviations + subspace mismatches)", statistics);
    }


    // ---------------------------------------------------------------------
    // 7. Joins, meets, factoring and reciprocals
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the lattice and factoring family of the three representations agrees with the Euclidean
    /// class: Join / Union, Meet / Intersection and SymmetricDifference of two blades whose bases are
    /// partly shared (a common frame block of one vector, so the meet is non-trivial), FactorOut of a
    /// subspace of the blade (the blade's own first basis column as a vector subspace, and the blade
    /// re-wedged with a second blade), FactorOutVector and FactorOutProjectionOfVector with a vector inside
    /// the blade, InverseProjectionOfVector, and the coordinate pair ToLocalCoordinates /
    /// ToWorldCoordinates. Also verified: the filtered and randomized basis (FilterBasisVectors and
    /// RandomizeBasis with the same seeded Random, which must reproduce the same basis bit-for-bit).
    /// Error = subspace mismatches of the resulting blades + relative deviations of the coordinate vectors,
    /// one sample per representation
    /// </summary>
    public void RunJoinFactorBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);
        var columns = Math.Min(2, Dimensions);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var shared = RandomFrame(_random, Dimensions, 1);
                var restA = RandomFrame(_random, Dimensions, Math.Max(0, columns - 1));
                var restB = RandomFrame(_random, Dimensions, Math.Max(0, columns - 1));

                var basisA = ConcatenateColumns(shared, restA);
                var basisB = ConcatenateColumns(shared, restB);

                var factorVector = basisA.Column(0);
                var inside = (basisA * RandomFrame(_random, columns, 1)).Column(0);
                var outside = _random.GetMathNetRealVector(Dimensions);
                var weight = 0.5 + 1.5 * _random.NextDouble();

                void Measure<TSpace, TSubspace, TBivector, TSimilitude>(string name, QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space)
                    where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
                    where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
                    where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
                    where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
                {
                    var a = space.Subspace(basisA, weight);
                    var b = space.Subspace(basisB, 1.0);
                    var factor = space.Vector(factorVector);

                    var expectedA = EuclideanSpace.Subspace(basisA, weight);
                    var expectedB = EuclideanSpace.Subspace(basisB, 1.0);
                    var expectedFactor = EuclideanSpace.Vector(factorVector);

                    var err = 0.0;

                    // Join / meet / symmetric difference on partly shared bases.
                    err += SubspaceMismatch(a.Join(b), expectedA.Join(expectedB));
                    err += SubspaceMismatch(a.Union(b), expectedA.Union(expectedB));
                    err += SubspaceMismatch(a.Meet(b), expectedA.Meet(expectedB));
                    err += SubspaceMismatch(a.Intersection(b), expectedA.Intersection(expectedB));
                    err += SubspaceMismatch(a.SymmetricDifference(b), expectedA.SymmetricDifference(expectedB));

                    // Factoring out a vector subspace and a factor blade.
                    err += SubspaceMismatch(a.FactorOut(factor), expectedA.FactorOut(expectedFactor));
                    if (columns > 1)
                        err += SubspaceMismatch(a.FactorOutVector(inside), expectedA.FactorOutVector(inside));
                    err += SubspaceMismatch(a.FactorOutProjectionOfVector(inside), expectedA.FactorOutProjectionOfVector(inside));

                    // Inverse projection of a vector in the blade.
                    err += SubspaceMismatch(a.InverseProjectionOfVector(inside), expectedA.InverseProjectionOfVector(inside));

                    // Local / world coordinates.
                    err += RelativeDeviation(a.ToLocalCoordinates(outside), expectedA.ToLocalCoordinates(outside));
                    err += RelativeDeviation(a.ToWorldCoordinates(a.ToLocalCoordinates(outside)), expectedA.ToWorldCoordinates(expectedA.ToLocalCoordinates(outside)));

                    // Filtered and randomized basis (identically seeded).
                    err += SubspaceMismatch(
                        a.FilterBasisVectors(v => v.L2Norm() > 0.5),
                        expectedA.FilterBasisVectors(v => v.L2Norm() > 0.5));
                    err += SubspaceBitMismatches(
                        a.RandomizeBasis(new Random(2024 + Dimensions), ignoreOrientation: true),
                        expectedA.RandomizeBasis(new Random(2024 + Dimensions), ignoreOrientation: true));
                    // RandomizeBasis with orientation: the weight picks up det(Q₀) the same way; the two
                    // seeded generators start from the same seed, so the drawn matrices are identical.
                    err += SubspaceBitMismatches(
                        a.RandomizeBasis(new Random(2025 + Dimensions)),
                        expectedA.RandomizeBasis(new Random(2025 + Dimensions)));

                    statistics[name].Add(err);
                }

                Measure("Canonical", CanonicalSpace);
                Measure("Sylvester", SylvesterSpace);
                Measure("Witt", WittSpace);
            }
            catch { statistics.AddAll(10.0); }
        }

        PrintResults("Joins, Meets & Factoring vs Euclidean (subspace mismatches + deviations)", statistics);
    }

    // ---------------------------------------------------------------------
    // 8. Principal angles and subspace distances
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the angle and distance family of the three representations agrees with the Euclidean class:
    /// GetPrincipalAngles, GetGapDistance, GetGeodesicDistance, GetChordalDistance, GetBladeDistance,
    /// GetVolumeOverlap and GetFrechetVariance between two blades of equal dimension with different bases,
    /// plus a rotated copy of the first blade (small angles, where the sine-based paths are exercised).
    /// Error = sum of relative angle and distance deviations, one sample per representation
    /// </summary>
        public void RunAngleDistanceBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);
        var columns = Math.Min(2, Dimensions);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var basisA = RandomFrame(_random, Dimensions, columns);
                var basisB = RandomFrame(_random, Dimensions, columns);
                var rotation = ReferenceExp(0.05 * RandomSkew(_random, Dimensions, 0.1));
                var rotatedBasis = rotation * basisA;
                var weight = 0.5 + 1.5 * _random.NextDouble();

                void Measure<TSpace, TSubspace, TBivector, TSimilitude>(string name, QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space)
                    where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
                    where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
                    where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
                    where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
                {
                    var a = space.Subspace(basisA, weight);
                    var b = space.Subspace(basisB, 1.0);
                    var rotated = space.Subspace(rotatedBasis, 1.0);

                    var expectedA = EuclideanSpace.Subspace(basisA, weight);
                    var expectedB = EuclideanSpace.Subspace(basisB, 1.0);
                    var expectedRotated = EuclideanSpace.Subspace(rotatedBasis, 1.0);

                    var err = 0.0;

                    err += EnumerableDeviation(a.GetPrincipalAngles(b), expectedA.GetPrincipalAngles(expectedB));
                    err += EnumerableDeviation(a.GetPrincipalAngles(rotated), expectedA.GetPrincipalAngles(expectedRotated));
                    err += RelativeDeviation(a.GetGapDistance(b), expectedA.GetGapDistance(expectedB));
                    err += RelativeDeviation(a.GetGapDistance(rotated), expectedA.GetGapDistance(expectedRotated));
                    err += RelativeDeviation(a.GetGeodesicDistance(b), expectedA.GetGeodesicDistance(expectedB));
                    err += RelativeDeviation(a.GetChordalDistance(b), expectedA.GetChordalDistance(expectedB));
                    err += RelativeDeviation(a.GetBladeDistance(b), expectedA.GetBladeDistance(expectedB));
                    err += RelativeDeviation(a.GetVolumeOverlap(b), expectedA.GetVolumeOverlap(expectedB));

                    var group = new[] { a, b, rotated }.ToList();
                    var expectedGroup = new[] { expectedA, expectedB, expectedRotated }.ToList();
                    err += RelativeDeviation(a.GetFrechetVariance(group), expectedA.GetFrechetVariance(expectedGroup));

                    statistics[name].Add(err);
                }

                Measure("Canonical", CanonicalSpace);
                Measure("Sylvester", SylvesterSpace);
                Measure("Witt", WittSpace);
            }
            catch { statistics.AddAll(10.0); }
        }

        PrintResults("Principal Angles & Distances vs Euclidean (relative deviations)", statistics);
    }


    // ---------------------------------------------------------------------
    // 9. Linear maps and basis manipulation
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the linear-map and basis-manipulation family of the three representations agrees with the
    /// Euclidean class: MapUsing with a rotor exponential, an improper reflection product and a random dense
    /// matrix (a rank-preserving and, with small dimensions, a possibly rank-dropping map),
    /// ZeroOutFirstRows / ZeroOutLastRows at k = 1 and half the dimension, and
    /// MapUsingCGaMusicalIsomorphism (which is the identity map in a Euclidean space). Also compared:
    /// GetMetricCrossMatrix and GetMetricCrossVector of the blade against the other blade's basis and an
    /// outside vector, and GetCrossGramMatrix.
    /// Error = subspace mismatches + relative deviations of the cross matrices, one sample per representation
    /// </summary>
    public void RunLinearMapBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);
        var columns = Math.Min(2, Dimensions);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var basis = RandomFrame(_random, Dimensions, columns);
                var target = RandomFrame(_random, Dimensions, columns);
                var rotor = ReferenceExp(0.3 * RandomSkew(_random, Dimensions, 0.5));
                var improper = ReferenceReflectionProduct(
                    _random.GetMathNetRealDenseMatrix(Dimensions, Math.Min(Dimensions, 3)));
                var dense = _random.GetMathNetRealDenseMatrix(Dimensions, Dimensions);
                var vector = _random.GetMathNetRealVector(Dimensions);
                var k = 1 + Dimensions / 2;
                var weight = 0.5 + 1.5 * _random.NextDouble();

                void Measure<TSpace, TSubspace, TBivector, TSimilitude>(string name, QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space)
                    where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
                    where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
                    where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
                    where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
                {
                    var blade = space.Subspace(basis, weight);
                    var other = space.Subspace(target, 1.0);

                    var expectedBlade = EuclideanSpace.Subspace(basis, weight);
                    var expectedOther = EuclideanSpace.Subspace(target, 1.0);

                    var err = 0.0;

                    err += SubspaceMismatch(blade.MapUsing(rotor), expectedBlade.MapUsing(rotor));
                    err += SubspaceMismatch(blade.MapUsing(improper), expectedBlade.MapUsing(improper));
                    err += SubspaceMismatch(blade.MapUsing(dense), expectedBlade.MapUsing(dense));
                    err += SubspaceMismatch(blade.MapUsingCGaMusicalIsomorphism(), expectedBlade.MapUsingCGaMusicalIsomorphism());

                    err += SubspaceMismatch(blade.ZeroOutFirstRows(1), expectedBlade.ZeroOutFirstRows(1));
                    err += SubspaceMismatch(blade.ZeroOutLastRows(1), expectedBlade.ZeroOutLastRows(1));
                    err += SubspaceMismatch(blade.ZeroOutFirstRows(k), expectedBlade.ZeroOutFirstRows(k));
                    err += SubspaceMismatch(blade.ZeroOutLastRows(k), expectedBlade.ZeroOutLastRows(k));

                    // Cross-Gram data of the blade against the other blade's basis and a vector.
                    err += RelativeDeviation(blade.GetMetricCrossMatrix(target), expectedBlade.GetMetricCrossMatrix(target));
                    err += RelativeDeviation(blade.GetMetricCrossVector(vector), expectedBlade.GetMetricCrossVector(vector));
                    err += RelativeDeviation(blade.GetCrossGramMatrix(other), expectedBlade.GetCrossGramMatrix(expectedOther));

                    statistics[name].Add(err);
                }

                Measure("Canonical", CanonicalSpace);
                Measure("Sylvester", SylvesterSpace);
                Measure("Witt", WittSpace);
            }
            catch { statistics.AddAll(10.0); }
        }

        PrintResults("Linear Maps & Basis Manipulation vs Euclidean (subspace mismatches + deviations)", statistics);
    }

    // ---------------------------------------------------------------------
    // 10. Decomposition, interpolation and the Karcher mean
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the decomposition and interpolation family of the three representations agrees with the
    /// Euclidean class: Decompose of a vector into its two M-orthogonal components against two blades whose
    /// combined frame has full rank, Slerp between two same-grade blades at a random interior t, and
    /// GetKarcherMean of a list of same-grade blades. Also covered: the least-squares solvers
    /// SolveConstrainedLeastSquares and SolveConstrainedTotalLeastSquares on a random overdetermined system.
    /// Error = relative deviations of the component vectors + subspace mismatches of the interpolated and
    /// averaged blades + deviations of the solutions, one sample per representation
    /// </summary>
    public void RunDecomposeInterpolateBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);
        var columns = Math.Min(2, Dimensions);
        var rows = Dimensions + 3;

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var basisA = RandomFrame(_random, Dimensions, columns);
                var basisB = RandomFrame(_random, Dimensions, Math.Max(0, Dimensions - columns));
                var vector = _random.GetMathNetRealVector(Dimensions);
                var targetBasis = RandomFrame(_random, Dimensions, columns);
                var targetWeight = 0.5 + 1.5 * _random.NextDouble();
                var t = 0.25 + 0.5 * _random.NextDouble();
                var system = _random.GetMathNetRealDenseMatrix(rows, Dimensions);
                var rhs = _random.GetMathNetRealVector(rows);
                var weight = 0.5 + 1.5 * _random.NextDouble();
                var randomizeSeed = 2024 + Dimensions;

                void Measure<TSpace, TSubspace, TBivector, TSimilitude>(string name, QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space)
                    where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
                    where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
                    where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
                    where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
                {
                    var bladeA = space.Subspace(basisA, weight);
                    var bladeB = space.Subspace(basisB, 1.0);
                    var target = space.Subspace(targetBasis, targetWeight);
                    var expectedBladeA = EuclideanSpace.Subspace(basisA, weight);
                    var expectedBladeB = EuclideanSpace.Subspace(basisB, 1.0);
                    var expectedTarget = EuclideanSpace.Subspace(targetBasis, targetWeight);

                    var err = 0.0;

                    // Two-blade decomposition of a vector (blades chosen so the combined frame has full rank).
                    var (componentThis, componentOther) = bladeA.Decompose(vector, bladeB);
                    var (expectedThis, expectedOther) = expectedBladeA.Decompose(vector, expectedBladeB);
                    err += RelativeDeviation(componentThis, expectedThis);
                    err += RelativeDeviation(componentOther, expectedOther);

                    // Geodesic interpolation between the same-grade blades at a random interior t.
                    err += SubspaceMismatch(bladeA.Slerp(target, t), expectedBladeA.Slerp(expectedTarget, t));

                    // Karcher mean of a list of same-grade blades, one with a randomized basis.
                    var group = new[]
                    {
                        bladeA,
                        target,
                        target.RandomizeBasis(new Random(randomizeSeed), ignoreOrientation: true)
                    }.ToList();

                    var expectedGroup = new[]
                    {
                        expectedBladeA,
                        expectedTarget,
                        expectedTarget.RandomizeBasis(new Random(randomizeSeed), ignoreOrientation: true)
                    }.ToList();

                    err += SubspaceMismatch(bladeA.GetKarcherMean(group), expectedBladeA.GetKarcherMean(expectedGroup));

                    // Constrained least-squares systems.
                    err += RelativeDeviation(bladeA.SolveConstrainedLeastSquares(system, rhs), expectedBladeA.SolveConstrainedLeastSquares(system, rhs));
                    err += RelativeDeviation(bladeA.SolveConstrainedTotalLeastSquares(system, rhs), expectedBladeA.SolveConstrainedTotalLeastSquares(system, rhs));

                    statistics[name].Add(err);
                }

                Measure("Canonical", CanonicalSpace);
                Measure("Sylvester", SylvesterSpace);
                Measure("Witt", WittSpace);
            }
            catch { statistics.AddAll(10.0); }
        }

        PrintResults("Decompose, Slerp & Karcher Mean vs Euclidean (deviations + subspace mismatches)", statistics);
    }


    // ---------------------------------------------------------------------
    // 11. Alignment of a blade with the standard basis and a target
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the alignment family of the three representations agrees with the Euclidean class:
    /// AlignWithBasis(k) for k = 1 and the full subspace dimension, and AlignWithSubspace(target) for a target
    /// blade of the same grade, plus the returned similitude's transformation matrix, scaling factor and
    /// reflection normals.
    /// Error = subspace mismatches of the aligned blades + relative deviations of the similitude matrices,
    /// one sample per representation
    /// </summary>
    public void RunAlignmentBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);
        var columns = Math.Min(3, Dimensions);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var basis = RandomFrame(_random, Dimensions, columns);
                var targetBasis = RandomFrame(_random, Dimensions, columns);
                var weight = 0.5 + 1.5 * _random.NextDouble();

                void Measure<TSpace, TSubspace, TBivector, TSimilitude>(string name, QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space)
                    where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
                    where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
                    where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
                    where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
                {
                    var blade = space.Subspace(basis, weight);
                    var target = space.Subspace(targetBasis, 1.0);

                    var expectedBlade = EuclideanSpace.Subspace(basis, weight);
                    var expectedTarget = EuclideanSpace.Subspace(targetBasis, 1.0);

                    var err = 0.0;

                    var (alignedBasis, similitudeBasis) = blade.AlignWithBasis(1);
                    var (expectedAlignedBasis, expectedSimilitudeBasis) = expectedBlade.AlignWithBasis(1);
                    err += SubspaceMismatch(alignedBasis, expectedAlignedBasis);
                    err += RelativeDeviation(similitudeBasis.GetSimilarityMatrix(), expectedSimilitudeBasis.GetSimilarityMatrix());
                    err += RelativeDeviation(similitudeBasis.ScalingFactor, expectedSimilitudeBasis.ScalingFactor);
                    err += BitMismatches(similitudeBasis.ReflectionVectorsMatrix, expectedSimilitudeBasis.ReflectionVectorsMatrix);

                    var (alignedSubspace, similitudeSubspace) = blade.AlignWithSubspace(target);
                    var (expectedAlignedSubspace, expectedSimilitudeSubspace) = expectedBlade.AlignWithSubspace(expectedTarget);
                    err += SubspaceMismatch(alignedSubspace, expectedAlignedSubspace);
                    err += RelativeDeviation(similitudeSubspace.GetSimilarityMatrix(), expectedSimilitudeSubspace.GetSimilarityMatrix());
                    err += RelativeDeviation(similitudeSubspace.ScalingFactor, expectedSimilitudeSubspace.ScalingFactor);
                    err += BitMismatches(similitudeSubspace.ReflectionVectorsMatrix, expectedSimilitudeSubspace.ReflectionVectorsMatrix);

                    statistics[name].Add(err);
                }

                Measure("Canonical", CanonicalSpace);
                Measure("Sylvester", SylvesterSpace);
                Measure("Witt", WittSpace);
            }
            catch { statistics.AddAll(10.0); }
        }

        PrintResults("Alignment vs Euclidean (subspace mismatches + similitude deviations)", statistics);
    }

    // ---------------------------------------------------------------------
    // 12. Coordinates, exports and random basis replacement
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the export and conversion family of the three representations agrees with the Euclidean
    /// class: the GA basis-scalar dictionary GetGaBasisScalarDictionary (same keys, same values), at the
    /// default and at an explicit scaling factor, ToGaText / ToGaLaTeX with the default and with custom
    /// basis subscripts (exact string equality), the GA object conversions ToVGaScalar / ToVGaVector /
    /// ToVGaBivector / ToVGaKVector / ToVGaMultivector of scalar, vector and bivector blades — at the
    /// default and at an explicit scaling factor, and of a grade-3 blade when the dimension allows —
    /// the vector forms ToVector / ToVectorAsArray1D / ToVectorNd of a vector blade, ToVector2D / ToVector3D
    /// (n = 2, 3) and ToVector4D (n = 4), ToVectorCopyToArray1D, GetBasisMatrix / GetWeightedBasisMatrix /
    /// GetBivectorMatrix, and the ConcatenateBases stacking of a blade and a vector subspace.
    /// Error = dictionary mismatches + text mismatches + relative deviations + bit mismatches,
    /// one sample per representation
    /// </summary>
    public void RunExportRandomBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);
        var columns = Math.Min(2, Dimensions);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var vectorBasis = RandomFrame(_random, Dimensions, 1);
                var bladeBasis = RandomFrame(_random, Dimensions, columns);
                var trivectorBasis = RandomFrame(_random, Dimensions, Math.Min(3, Dimensions));
                var labels = Enumerable.Range(0, Dimensions).Select(i => ((char)('a' + i % 26)).ToString()).ToArray();
                var vectorWeight = 0.5 + 1.5 * _random.NextDouble();
                var scale = 0.5 + 1.5 * _random.NextDouble();

                void Measure<TSpace, TSubspace, TBivector, TSimilitude>(string name, QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space)
                    where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
                    where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
                    where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
                    where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
                {
                    var vectorBlade = space.Subspace(vectorBasis, vectorWeight);
                    var blade = space.Subspace(bladeBasis, 1.0);

                    var expectedVectorBlade = EuclideanSpace.Subspace(vectorBasis, vectorWeight);
                    var expectedBlade = EuclideanSpace.Subspace(bladeBasis, 1.0);

                    var err = 0.0;

                    // GA basis dictionary: identical keys and values, at the default and at an explicit scale.
                    var dictionary = blade.GetGaBasisScalarDictionary();
                    var expectedDictionary = expectedBlade.GetGaBasisScalarDictionary();
                    err += dictionary.Count == expectedDictionary.Count ? 0.0 : 1.0;
                    foreach (var (key, value) in expectedDictionary)
                        err += dictionary.TryGetValue(key, out var actual) && actual == value ? 0.0 : 1.0;

                    var scaledDictionary = blade.GetGaBasisScalarDictionary(scale);
                    var expectedScaledDictionary = expectedBlade.GetGaBasisScalarDictionary(scale);
                    err += scaledDictionary.Count == expectedScaledDictionary.Count ? 0.0 : 1.0;
                    foreach (var (key, value) in expectedScaledDictionary)
                        err += scaledDictionary.TryGetValue(key, out var scaledActual) && scaledActual == value ? 0.0 : 1.0;

                    // Text exports with default and custom labels.
                    err += blade.ToGaText() == expectedBlade.ToGaText() ? 0.0 : 1.0;
                    err += blade.ToGaLaTeX() == expectedBlade.ToGaLaTeX() ? 0.0 : 1.0;
                    err += blade.ToGaText(labels) == expectedBlade.ToGaText(labels) ? 0.0 : 1.0;
                    err += blade.ToGaLaTeX(labels) == expectedBlade.ToGaLaTeX(labels) ? 0.0 : 1.0;
                    err += blade.ToString() == expectedBlade.ToString() ? 0.0 : 1.0;

                    // GA object conversions compared through their text form, at the default and at an explicit scale.
                    err += space.Scalar(vectorBlade.Weight).ToVGaScalar().ToString()
                           == EuclideanSpace.Scalar(vectorBlade.Weight).ToVGaScalar().ToString() ? 0.0 : 1.0;
                    err += space.Scalar(vectorBlade.Weight).ToVGaScalar(scale).ToString()
                           == EuclideanSpace.Scalar(vectorBlade.Weight).ToVGaScalar(scale).ToString() ? 0.0 : 1.0;
                    err += vectorBlade.ToVGaVector().ToString() == expectedVectorBlade.ToVGaVector().ToString() ? 0.0 : 1.0;
                    err += vectorBlade.ToVGaVector(scale).ToString() == expectedVectorBlade.ToVGaVector(scale).ToString() ? 0.0 : 1.0;
                    if (blade.SubspaceDimensions == 2)
                    {
                        err += blade.ToVGaBivector().ToString() == expectedBlade.ToVGaBivector().ToString() ? 0.0 : 1.0;
                        err += blade.ToVGaBivector(scale).ToString() == expectedBlade.ToVGaBivector(scale).ToString() ? 0.0 : 1.0;
                        err += blade.ToVGaKVector().ToString() == expectedBlade.ToVGaKVector().ToString() ? 0.0 : 1.0;
                        err += blade.ToVGaMultivector().ToString() == expectedBlade.ToVGaMultivector().ToString() ? 0.0 : 1.0;
                    }

                    // A grade-3 blade exercises the k-vector and multivector conversions beyond grade 2.
                    if (Dimensions >= 3)
                    {
                        var trivector = space.Subspace(trivectorBasis, 1.0);
                        var expectedTrivector = EuclideanSpace.Subspace(trivectorBasis, 1.0);
                        err += trivector.ToVGaKVector().ToString() == expectedTrivector.ToVGaKVector().ToString() ? 0.0 : 1.0;
                        err += trivector.ToVGaMultivector().ToString() == expectedTrivector.ToVGaMultivector().ToString() ? 0.0 : 1.0;
                        err += trivector.ToGaText() == expectedTrivector.ToGaText() ? 0.0 : 1.0;
                    }

                    // Vector forms of a grade-1 blade.
                    err += RelativeDeviation(vectorBlade.ToVector(), expectedVectorBlade.ToVector());
                    err += BitMismatches(vectorBlade.ToVectorAsArray1D(), expectedVectorBlade.ToVectorAsArray1D());
                    err += vectorBlade.ToVectorNd().ToString() == expectedVectorBlade.ToVectorNd().ToString() ? 0.0 : 1.0;

                    var destination = new double[Dimensions];
                    var expectedDestination = new double[Dimensions];
                    vectorBlade.ToVectorCopyToArray1D(destination, 0, Dimensions);
                    expectedVectorBlade.ToVectorCopyToArray1D(expectedDestination, 0, Dimensions);
                    err += BitMismatches(destination, expectedDestination);

                    if (Dimensions == 2)
                        err += vectorBlade.ToVector2D().ToString() == expectedVectorBlade.ToVector2D().ToString() ? 0.0 : 1.0;
                    if (Dimensions == 3)
                        err += vectorBlade.ToVector3D().ToString() == expectedVectorBlade.ToVector3D().ToString() ? 0.0 : 1.0;
                    if (Dimensions == 4)
                        err += vectorBlade.ToVector4D().ToString() == expectedVectorBlade.ToVector4D().ToString() ? 0.0 : 1.0;

                    // Basis matrices and the bivector matrix of a 2-blade.
                    err += BitMismatches(blade.GetBasisMatrix(), expectedBlade.GetBasisMatrix());
                    err += BitMismatches(blade.GetWeightedBasisMatrix(), expectedBlade.GetWeightedBasisMatrix());
                    if (blade.SubspaceDimensions == 2)
                        err += RelativeDeviation(blade.GetBivectorMatrix(), expectedBlade.GetBivectorMatrix());

                    // Concatenation of a blade and a vector subspace.
                    var concatenation = space.ConcatenateBases(blade, vectorBlade);
                    var expectedConcatenation = EuclideanSpace.ConcatenateBases(expectedBlade, expectedVectorBlade);
                    err += BitMismatches(concatenation, expectedConcatenation);

                    statistics[name].Add(err);
                }

                Measure("Canonical", CanonicalSpace);
                Measure("Sylvester", SylvesterSpace);
                Measure("Witt", WittSpace);
            }
            catch { statistics.AddAll(10.0); }
        }

        PrintResults("Exports & Conversions vs Euclidean (dictionary / text / matrix mismatches)", statistics);
    }


    // ---------------------------------------------------------------------
    // 13. Static factories and the operator surface of the four classes
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the construction entry points that are not reached through the space factories: the public
    /// static factories FromColumnVectors and FromVectors of the Euclidean, Canonical and Witt classes
    /// (Sylvester defines none; its construction entry, the space's Subspace, is compared in benchmark 1),
    /// bit-for-bit against the Euclidean factory because the construction is delegated to the shared
    /// Grassmann kernel; and the operator surface of all four classes — unary ±, the scalar additions and
    /// subtractions on a scalar blade with both operand orders, the vector additions and subtractions on a
    /// vector blade with both operand orders, the same-grade addition and subtraction of parallel blades,
    /// and the left and right scalar products and the scalar division — against the same operators of the
    /// Euclidean class on identical operands.
    /// Error = bit mismatches of the factory results + subspace mismatches of the operator results,
    /// one sample per representation
    /// </summary>
    public void RunFactoryOperatorBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);
        var columns = Math.Min(2, Dimensions);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var inputs = new FactoryInputs(
                    RandomFrame(_random, Dimensions, columns),
                    _random.GetMathNetRealVector(Dimensions),
                    0.5 + 1.5 * _random.NextDouble(),
                    0.25 + 0.5 * _random.NextDouble(),
                    0.5 + 1.5 * _random.NextDouble());

                statistics["Canonical"].Add(CanonicalFactoryOperatorErrors(inputs));
                statistics["Sylvester"].Add(SylvesterOperatorErrors(inputs));
                statistics["Witt"].Add(WittFactoryOperatorErrors(inputs));
            }
            catch { statistics.AddAll(10.0); }
        }

        PrintResults("Factories & Operators vs Euclidean (bit / subspace mismatches)", statistics);
    }

    /// <summary>Inputs of <see cref="RunFactoryOperatorBenchmark"/>, drawn once per trial in user coordinates.</summary>
    private readonly record struct FactoryInputs(
        Matrix<double> Basis,
        Vector<double> Vector,
        double Weight,
        double OtherWeight,
        double Scale);

    /// <summary>
    /// Runs one trial of <see cref="RunFactoryOperatorBenchmark"/> for the Canonical representation: the
    /// static factories and the operator surface against the Euclidean class.
    /// </summary>
    private double CanonicalFactoryOperatorErrors(FactoryInputs inputs)
    {
        var err = 0.0;

        // Static factories, bit-for-bit against the Euclidean factory (shared construction kernel).
        err += SubspaceBitMismatches(
            CanonicalSubspace.FromColumnVectors(CanonicalSpace, inputs.Basis, inputs.Weight),
            EuclideanSubspace.FromColumnVectors(EuclideanSpace, inputs.Basis, inputs.Weight));
        err += SubspaceBitMismatches(
            CanonicalSubspace.FromVectors(CanonicalSpace, inputs.Basis.EnumerateColumns(), inputs.Weight),
            EuclideanSubspace.FromVectors(EuclideanSpace, inputs.Basis.EnumerateColumns(), inputs.Weight));

        var scalarBlade = CanonicalSpace.Scalar(inputs.Weight);
        var vectorBlade = CanonicalSpace.Vector(inputs.Vector, inputs.Weight);
        var blade = CanonicalSpace.Subspace(inputs.Basis, inputs.Weight);
        var parallel = CanonicalSpace.Subspace(inputs.Basis, inputs.OtherWeight);

        var expectedScalar = EuclideanSpace.Scalar(inputs.Weight);
        var expectedVector = EuclideanSpace.Vector(inputs.Vector, inputs.Weight);
        var expectedBlade = EuclideanSpace.Subspace(inputs.Basis, inputs.Weight);
        var expectedParallel = EuclideanSpace.Subspace(inputs.Basis, inputs.OtherWeight);

        // Unary operators.
        err += SubspaceMismatch(+blade, +expectedBlade);
        err += SubspaceMismatch(-blade, -expectedBlade);

        // Scalar arithmetic on a scalar blade, both operand orders.
        err += SubspaceMismatch(scalarBlade + inputs.Scale, expectedScalar + inputs.Scale);
        err += SubspaceMismatch(inputs.Scale + scalarBlade, inputs.Scale + expectedScalar);
        err += SubspaceMismatch(scalarBlade - inputs.Scale, expectedScalar - inputs.Scale);
        err += SubspaceMismatch(inputs.Scale - scalarBlade, inputs.Scale - expectedScalar);

        // Vector arithmetic on a vector blade, both operand orders.
        err += SubspaceMismatch(vectorBlade + inputs.Vector, expectedVector + inputs.Vector);
        err += SubspaceMismatch(inputs.Vector + vectorBlade, inputs.Vector + expectedVector);
        err += SubspaceMismatch(vectorBlade - inputs.Vector, expectedVector - inputs.Vector);
        err += SubspaceMismatch(inputs.Vector - vectorBlade, inputs.Vector - expectedVector);

        // Same-grade addition and subtraction of parallel blades.
        err += SubspaceMismatch(blade + parallel, expectedBlade + expectedParallel);
        err += SubspaceMismatch(blade - parallel, expectedBlade - expectedParallel);

        // Scalar scaling and division, both operand orders.
        err += SubspaceMismatch(inputs.Scale * blade, inputs.Scale * expectedBlade);
        err += SubspaceMismatch(blade * inputs.Scale, expectedBlade * inputs.Scale);
        err += SubspaceMismatch(blade / inputs.Scale, expectedBlade / inputs.Scale);

        return err;
    }

    /// <summary>
    /// Runs one trial of <see cref="RunFactoryOperatorBenchmark"/> for the Sylvester representation. It has
    /// no public static factories, so only the operator surface is compared against the Euclidean class.
    /// </summary>
    private double SylvesterOperatorErrors(FactoryInputs inputs)
    {
        var scalarBlade = SylvesterSpace.Scalar(inputs.Weight);
        var vectorBlade = SylvesterSpace.Vector(inputs.Vector, inputs.Weight);
        var blade = SylvesterSpace.Subspace(inputs.Basis, inputs.Weight);
        var parallel = SylvesterSpace.Subspace(inputs.Basis, inputs.OtherWeight);

        var expectedScalar = EuclideanSpace.Scalar(inputs.Weight);
        var expectedVector = EuclideanSpace.Vector(inputs.Vector, inputs.Weight);
        var expectedBlade = EuclideanSpace.Subspace(inputs.Basis, inputs.Weight);
        var expectedParallel = EuclideanSpace.Subspace(inputs.Basis, inputs.OtherWeight);

        var err = 0.0;

        // Unary operators.
        err += SubspaceMismatch(+blade, +expectedBlade);
        err += SubspaceMismatch(-blade, -expectedBlade);

        // Scalar arithmetic on a scalar blade, both operand orders.
        err += SubspaceMismatch(scalarBlade + inputs.Scale, expectedScalar + inputs.Scale);
        err += SubspaceMismatch(inputs.Scale + scalarBlade, inputs.Scale + expectedScalar);
        err += SubspaceMismatch(scalarBlade - inputs.Scale, expectedScalar - inputs.Scale);
        err += SubspaceMismatch(inputs.Scale - scalarBlade, inputs.Scale - expectedScalar);

        // Vector arithmetic on a vector blade, both operand orders.
        err += SubspaceMismatch(vectorBlade + inputs.Vector, expectedVector + inputs.Vector);
        err += SubspaceMismatch(inputs.Vector + vectorBlade, inputs.Vector + expectedVector);
        err += SubspaceMismatch(vectorBlade - inputs.Vector, expectedVector - inputs.Vector);
        err += SubspaceMismatch(inputs.Vector - vectorBlade, inputs.Vector - expectedVector);

        // Same-grade addition and subtraction of parallel blades.
        err += SubspaceMismatch(blade + parallel, expectedBlade + expectedParallel);
        err += SubspaceMismatch(blade - parallel, expectedBlade - expectedParallel);

        // Scalar scaling and division, both operand orders.
        err += SubspaceMismatch(inputs.Scale * blade, inputs.Scale * expectedBlade);
        err += SubspaceMismatch(blade * inputs.Scale, expectedBlade * inputs.Scale);
        err += SubspaceMismatch(blade / inputs.Scale, expectedBlade / inputs.Scale);

        return err;
    }

    /// <summary>
    /// Runs one trial of <see cref="RunFactoryOperatorBenchmark"/> for the Witt representation: the static
    /// factories and the operator surface against the Euclidean class.
    /// </summary>
    private double WittFactoryOperatorErrors(FactoryInputs inputs)
    {
        var err = 0.0;

        // Static factories, bit-for-bit against the Euclidean factory (shared construction kernel).
        err += SubspaceBitMismatches(
            WittSubspace.FromColumnVectors(WittSpace, inputs.Basis, inputs.Weight),
            EuclideanSubspace.FromColumnVectors(EuclideanSpace, inputs.Basis, inputs.Weight));
        err += SubspaceBitMismatches(
            WittSubspace.FromVectors(WittSpace, inputs.Basis.EnumerateColumns(), inputs.Weight),
            EuclideanSubspace.FromVectors(EuclideanSpace, inputs.Basis.EnumerateColumns(), inputs.Weight));

        var scalarBlade = WittSpace.Scalar(inputs.Weight);
        var vectorBlade = WittSpace.Vector(inputs.Vector, inputs.Weight);
        var blade = WittSpace.Subspace(inputs.Basis, inputs.Weight);
        var parallel = WittSpace.Subspace(inputs.Basis, inputs.OtherWeight);

        var expectedScalar = EuclideanSpace.Scalar(inputs.Weight);
        var expectedVector = EuclideanSpace.Vector(inputs.Vector, inputs.Weight);
        var expectedBlade = EuclideanSpace.Subspace(inputs.Basis, inputs.Weight);
        var expectedParallel = EuclideanSpace.Subspace(inputs.Basis, inputs.OtherWeight);

        // Unary operators.
        err += SubspaceMismatch(+blade, +expectedBlade);
        err += SubspaceMismatch(-blade, -expectedBlade);

        // Scalar arithmetic on a scalar blade, both operand orders.
        err += SubspaceMismatch(scalarBlade + inputs.Scale, expectedScalar + inputs.Scale);
        err += SubspaceMismatch(inputs.Scale + scalarBlade, inputs.Scale + expectedScalar);
        err += SubspaceMismatch(scalarBlade - inputs.Scale, expectedScalar - inputs.Scale);
        err += SubspaceMismatch(inputs.Scale - scalarBlade, inputs.Scale - expectedScalar);

        // Vector arithmetic on a vector blade, both operand orders.
        err += SubspaceMismatch(vectorBlade + inputs.Vector, expectedVector + inputs.Vector);
        err += SubspaceMismatch(inputs.Vector + vectorBlade, inputs.Vector + expectedVector);
        err += SubspaceMismatch(vectorBlade - inputs.Vector, expectedVector - inputs.Vector);
        err += SubspaceMismatch(inputs.Vector - vectorBlade, inputs.Vector - expectedVector);

        // Same-grade addition and subtraction of parallel blades.
        err += SubspaceMismatch(blade + parallel, expectedBlade + expectedParallel);
        err += SubspaceMismatch(blade - parallel, expectedBlade - expectedParallel);

        // Scalar scaling and division, both operand orders.
        err += SubspaceMismatch(inputs.Scale * blade, inputs.Scale * expectedBlade);
        err += SubspaceMismatch(blade * inputs.Scale, expectedBlade * inputs.Scale);
        err += SubspaceMismatch(blade / inputs.Scale, expectedBlade / inputs.Scale);

        return err;
    }


    // ---------------------------------------------------------------------
    // Shared inputs of the generic per-representation helpers
    // ---------------------------------------------------------------------

    /// <summary>Inputs of <see cref="ConstructionStateErrors"/>, drawn once per trial in user coordinates.</summary>
    private readonly record struct BladeInputs(
        Matrix<double> Basis,
        Matrix<double> OtherBasis,
        double Weight,
        double OtherWeight,
        double UnitWeight,
        Matrix<double> PseudoscalarBasis,
        int Grade);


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

    /// <summary>H(n₀)·H(n₁)⋯H(n_{k−1}) with H(n) = I − 2nnᵀ/(nᵀn) (Euclidean hyperplane reflections).</summary>
    private Matrix<double> ReferenceReflectionProduct(Matrix<double> normals)
    {
        Matrix<double> result = DenseMatrix.CreateIdentity(Dimensions);

        for (var c = 0; c < normals.ColumnCount; c++)
        {
            var normal = normals.Column(c);
            Matrix<double> reflection = DenseMatrix.CreateIdentity(Dimensions)
                             - (2.0 / normal.DotProduct(normal)) * normal.OuterProduct(normal);
            result *= reflection;
        }

        return result;
    }

    /// <summary>Column-wise concatenation of two frames with the same row count.</summary>
    private static DenseMatrix ConcatenateColumns(Matrix<double> left, Matrix<double> right)
        => DenseMatrix.OfColumnVectors(left.EnumerateColumns().Concat(right.EnumerateColumns()));

    /// <summary>Uniform skew matrix scaled to the given Frobenius norm.</summary>
    private static DenseMatrix RandomSkew(Random random, int n, double frobeniusNorm)
    {
        var c = new DenseMatrix(n, n);
        for (var j = 1; j < n; j++)
            for (var i = 0; i < j; i++)
            {
                var x = 2.0 * random.NextDouble() - 1.0;
                c[i, j] = x;
                c[j, i] = -x;
            }

        var norm = c.FrobeniusNorm();
        if (norm > 0.0)
            c.Multiply(frobeniusNorm / norm, c);

        return c;
    }

    /// <summary>Random orthonormal frame of the given column count, from the seeded orthogonal-matrix generator.</summary>
    private static DenseMatrix RandomFrame(Random random, int rows, int columns)
    {
        if (columns <= 0) return new DenseMatrix(rows, 0);
        return random.GetMathNetOrthogonalMatrix(rows, Math.Min(rows, Math.Max(1, columns))).ToDense();
    }

    // ---------------------------------------------------------------------
    // Comparison helpers
    // ---------------------------------------------------------------------

    /// <summary>‖actual − expected‖_F / max(1, ‖expected‖_F): 0 exactly when the matrices are identical.</summary>
    private static double RelativeDeviation(Matrix<double> actual, Matrix<double> expected)
        => (actual - expected).FrobeniusNorm() / Math.Max(1.0, expected.FrobeniusNorm());

    /// <summary>‖actual − expected‖₂ / max(1, ‖expected‖₂): 0 exactly when the vectors are identical.</summary>
    private static double RelativeDeviation(Vector<double> actual, Vector<double> expected)
        => (actual - expected).L2Norm() / Math.Max(1.0, expected.L2Norm());

    /// <summary>|actual − expected| / max(1, |expected|).</summary>
    private static double RelativeDeviation(double actual, double expected)
        => Math.Abs(actual - expected) / Math.Max(1.0, Math.Abs(expected));

    /// <summary>Σ |actualᵢ − expectedᵢ| / max(1, |expectedᵢ|) over two angle or distance lists.</summary>
    private static double EnumerableDeviation(IEnumerable<double> actual, IEnumerable<double> expected)
    {
        var err = 0.0;
        using var e1 = actual.GetEnumerator();
        using var e2 = expected.GetEnumerator();
        while (e1.MoveNext() && e2.MoveNext())
            err += RelativeDeviation(e1.Current, e2.Current);

        return err;
    }

    /// <summary>Number of entries of two matrices that differ in any bit (plus the size difference).</summary>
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

    /// <summary>Number of entries of two vectors that differ in any bit (plus the size difference).</summary>
    private static double BitMismatches(Vector<double> a, Vector<double> b)
    {
        if (a.Count != b.Count)
            return 1.0 + Math.Max(a.Count, b.Count);

        var mismatches = 0.0;
        for (var i = 0; i < a.Count; i++)
            if (a[i] != b[i]) mismatches += 1.0;

        return mismatches;
    }

    /// <summary>Number of entries of two arrays that differ in any bit (plus the size difference).</summary>
    private static double BitMismatches(double[] a, double[] b)
    {
        if (a.Length != b.Length)
            return 1.0 + Math.Max(a.Length, b.Length);

        var mismatches = 0.0;
        for (var i = 0; i < a.Length; i++)
            if (a[i] != b[i]) mismatches += 1.0;

        return mismatches;
    }

    /// <summary>Bit mismatch of a scalar pair (0 when the values are identical).</summary>
    private static double BitMismatches(double a, double b)
        => a == b ? 0.0 : 1.0;

    /// <summary>
    /// Residual of span equality: ‖(I − P_B)X‖/‖X‖ + ‖(I − P_X)B‖/‖B‖ (+1 if the dimensions differ).
    /// </summary>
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

    /// <summary>
    /// Subspace equality: dimension mismatch + relative weight deviation + span mismatch of the bases
    /// (the basis itself may be any orthonormal basis of the span).
    /// </summary>
    private static double SubspaceMismatch(QuadraticSubspaceBase actual, QuadraticSubspaceBase expected)
    {
        return (actual.SubspaceDimensions == expected.SubspaceDimensions ? 0.0 : 1.0)
             + RelativeDeviation(actual.Weight, expected.Weight)
             + SpanMismatch(actual.BasisMatrix, expected.BasisMatrix);
    }

    /// <summary>
    /// Bit-level subspace comparison: dimension mismatch + weight difference + basis entry mismatches
    /// (0 wherever the construction goes through the shared kernel).
    /// </summary>
    private static double SubspaceBitMismatches(QuadraticSubspaceBase actual, QuadraticSubspaceBase expected)
    {
        return (actual.SubspaceDimensions == expected.SubspaceDimensions ? 0.0 : 1.0)
             + (actual.Weight == expected.Weight ? 0.0 : 1.0)
             + BitMismatches(actual.BasisMatrix, expected.BasisMatrix);
    }


    // ---------------------------------------------------------------------
    // Reporting
    // ---------------------------------------------------------------------

    /// <summary>
    /// One <see cref="DataStatistics"/> per compared representation, so the error of each space kind
    /// against the Euclidean class is measured and displayed separately.
    /// </summary>
    private sealed class PerSpaceStatistics(int capacity)
    {
        public Dictionary<string, DataStatistics> Items { get; }
            = new(StringComparer.Ordinal)
            {
                { "Canonical", new DataStatistics(capacity) },
                { "Sylvester", new DataStatistics(capacity) },
                { "Witt", new DataStatistics(capacity) }
            };

        public DataStatistics this[string name]
            => Items[name];

        /// <summary>Adds the same value to every representation's statistics (exception path).</summary>
        public void AddAll(double value)
        {
            foreach (var stats in Items.Values)
                stats.Add(value);
        }
    }

    /// <summary>
    /// Prints the measured error of each compared representation on its own line — always, also when the
    /// error is zero, so the actual agreement of every space kind with the Euclidean class is visible.
    /// A representation whose maximum error exceeds DisplayTolerance is flagged.
    /// </summary>
    private void PrintResults(string testName, PerSpaceStatistics statistics)
    {
        Console.WriteLine($"\nDimension: {Dimensions}, [{testName}]");

        foreach (var name in RepresentationNames)
        {
            var stats = statistics[name];
            var maxError = stats.GetMax();
            var flag = maxError > DisplayTolerance ? "  [> display tolerance]" : string.Empty;

            Console.WriteLine(
                $"  {name,-9} | min {stats.GetMin(),12:E5} | median {stats.GetMedian(),12:E5} | max {maxError,12:E5} | outlier-ratio {stats.GetModifiedZScoreOutlierRatio(),9:E5}{flag}");
        }

        Console.WriteLine();
    }
}
