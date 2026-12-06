using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Bivectors;

using RealMatrix = Matrix<double>;
using RealVector = Vector<double>;

/// <summary>
/// Cross-representation accuracy evaluator for the Euclidean metric, operating on bivector classes:
/// EuclideanBivector, CanonicalBivector, SylvesterBivector and WittBivector over EuclideanQuadraticSpace(n),
/// CanonicalQuadraticSpace.Euclidean(n), SylvesterQuadraticSpace.Euclidean(n) and WittQuadraticSpace.Euclidean(n).
/// All four carry the metric M = I, so every bivector computation they expose must agree with the Euclidean class.
/// Each trial draws one set of inputs (skew coefficient matrices, vectors, a two-frame, a mapping matrix, a rotation)
/// and feeds identical data to the Euclidean class and to each of the three representations.
/// Every benchmark keeps a separate statistics record per representation. Exceptions and non-finite errors are
/// counted and reported with their first message, instead of being folded into the error statistics, so a
/// failing computation cannot pass unnoticed.
/// Covered: construction from coefficients, the zero bivector, outer products, subspaces and rotor and isometry
/// generator matrices; the 2-form and isometry generator; enumerated entries; the grade; the determinant and the
/// Pfaffian in log-sign form; the sparse skew-symmetric export with the default and a raised tolerance; norms,
/// inner products, distances and the Killing form; the operators and the in-place mutators; the commutator in both
/// overloads, the adjoint action, and the BCH combination and slerp with and without workspaces; exponential,
/// Cayley rotor, the Taylor exponential action with and without a workspace, and the Krylov exponential action;
/// mapping by matrix and similitude including the buffer overload, hyperplane and subspace reflections; vector
/// contractions, projections, rejection and support solves (even dimensions only, since odd-dimensional bivectors
/// are singular), in every overload: implicit and explicit result buffers, the span action and the projection
/// workspaces; and simple-blade tests with and without a workspace, blade decompositions and their
/// reconstructions.
/// Not covered, because it has no counterpart on the other three classes: the Euclidean-only Schur reduction,
/// IsSimpleBladeDeterministic, ApplyExponentialClosedForm and the XGa exports.
/// </summary>
public sealed class QuadraticBivectorsEuclideanAccuracyEvaluator
{
    private static readonly string[] RepresentationNames = ["Canonical", "Sylvester", "Witt"];

    private readonly Random _random;

    /// <summary>Creates an evaluator for bivectors of the given dimension (at least two).</summary>
    public QuadraticBivectorsEuclideanAccuracyEvaluator(int dimensions, int trials = 1000, int seed = 42)
    {
        if (dimensions < 2)
            throw new ArgumentOutOfRangeException(nameof(dimensions), "Bivectors require at least two dimensions.");
        if (trials <= 0)
            throw new ArgumentOutOfRangeException(nameof(trials), "The number of trials must be positive.");

        Dimensions = dimensions;
        Trials = trials;
        _random = new Random(seed + dimensions);

        EuclideanSpace = EuclideanQuadraticSpace.Euclidean(dimensions);
        CanonicalSpace = CanonicalQuadraticSpace.Euclidean(dimensions);
        SylvesterSpace = SylvesterQuadraticSpace.Euclidean(dimensions);
        WittSpace = WittQuadraticSpace.Euclidean(dimensions);
    }

    /// <summary>The reference space: every computation of the other three is compared against this one.</summary>
    public EuclideanQuadraticSpace EuclideanSpace { get; }

    public CanonicalQuadraticSpace CanonicalSpace { get; }

    public SylvesterQuadraticSpace SylvesterSpace { get; }

    public WittQuadraticSpace WittSpace { get; }

    public int Dimensions { get; }

    public int Trials { get; }

    /// <summary>Errors above this value are flagged on the printed line.</summary>
    public double DisplayTolerance { get; set; } = 1e-7;

    /// <summary>Runs the full benchmark suite for each dimension in the list.</summary>
    public static void RunFullBenchmarks(int[] dimensionsList, int trials = 1000, int seed = 42)
    {
        foreach (var n in dimensionsList)
            new QuadraticBivectorsEuclideanAccuracyEvaluator(n, trials, seed).RunFullBenchmark();
    }

    /// <summary>Runs the full benchmark suite for every dimension from <paramref name="minDimensions"/> to <paramref name="maxDimensions"/>.</summary>
    public static void RunFullBenchmarks(int trials = 1000, int seed = 42, int minDimensions = 2, int maxDimensions = 13)
    {
        var dimensionsList = Enumerable.Range(minDimensions, maxDimensions - minDimensions + 1).ToArray();
        RunFullBenchmarks(dimensionsList, trials, seed);
    }

    /// <summary>Runs all eight benchmark sections for this dimension and prints one block per section.</summary>
    public void RunFullBenchmark()
    {
        Console.WriteLine($"--- Accuracy Benchmark: Euclidean Metric Cross-Representation, Bivectors (dim={Dimensions}) over {Trials} trials ---");
        Console.WriteLine("    EuclideanBivector vs CanonicalBivector / SylvesterBivector / WittBivector");
        Console.WriteLine();

        RunConstructionBenchmark();
        RunNormInnerProductBenchmark();
        RunAlgebraBenchmark();
        RunCommutatorInterpolationBenchmark();
        RunExponentialBenchmark();
        RunMappingReflectionBenchmark();
        RunContractionProjectionBenchmark();
        RunDecompositionBenchmark();
    }

    // ---------------------------------------------------------------------
    // 1. Construction, factories and coefficient exports
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies that construction from coefficients, the zero bivector, outer products, subspaces, rotor and isometry
    /// generator matrices, the isometry generator round trip, the 2-form matrix, the enumerated entries, the grade,
    /// the determinant and the Pfaffian in log-sign form, and the sparse skew-symmetric export agree with the
    /// Euclidean class. Error = relative deviations of the matrices + entry and value mismatches, one sample per
    /// representation.
    /// </summary>
    public void RunConstructionBenchmark()
    {
        var statistics = new RepresentationStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var inputs = DrawInputs();
            Record(statistics, "Canonical", () => ConstructionErrors(CanonicalSpace, inputs));
            Record(statistics, "Sylvester", () => ConstructionErrors(SylvesterSpace, inputs));
            Record(statistics, "Witt", () => ConstructionErrors(WittSpace, inputs));
        }

        PrintResults("Construction, Factories & Exports vs Euclidean (relative deviations + mismatches)", statistics);
    }

    private double ConstructionErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        BivectorInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var bivector = space.BivectorFromCoefficientsMatrix(inputs.CoefficientsA.Clone());
        var expected = EuclideanSpace.BivectorFromCoefficientsMatrix(inputs.CoefficientsA.Clone());
        var subspace = space.Subspace(inputs.Frame.Clone(), inputs.Scale);
        var expectedSubspace = EuclideanSpace.Subspace(inputs.Frame.Clone(), inputs.Scale);

        var err = 0.0;

        // Factories, against the same factories of the Euclidean class.
        err += RelativeDeviation(bivector.CoefficientsMatrix, expected.CoefficientsMatrix);
        err += RelativeDeviation(space.ZeroBivector().CoefficientsMatrix, EuclideanSpace.ZeroBivector().CoefficientsMatrix);
        err += RelativeDeviation(
            space.BivectorFromOuterProduct(inputs.VectorA, inputs.VectorB).CoefficientsMatrix,
            EuclideanSpace.BivectorFromOuterProduct(inputs.VectorA, inputs.VectorB).CoefficientsMatrix);
        err += RelativeDeviation(
            space.BivectorFromSubspace(subspace).CoefficientsMatrix,
            EuclideanSpace.BivectorFromSubspace(expectedSubspace).CoefficientsMatrix);
        err += RelativeDeviation(
            space.BivectorFromRotorMatrix(inputs.Rotation.Clone()).CoefficientsMatrix,
            EuclideanSpace.BivectorFromRotorMatrix(inputs.Rotation.Clone()).CoefficientsMatrix);

        // Isometry generator: the round trip coefficients -> generator -> coefficients must return the input.
        var generator = bivector.GetIsometryGeneratorMatrix();
        err += RelativeDeviation(generator, expected.GetIsometryGeneratorMatrix());
        err += RelativeDeviation(
            space.BivectorFromIsometryGeneratorMatrix(generator).CoefficientsMatrix,
            bivector.CoefficientsMatrix);

        err += RelativeDeviation(bivector.Get2FormMatrix(), expected.Get2FormMatrix());

        // Enumerated coordinate entries: same count, same index pairs, same values.
        var entries = bivector.EnumerateIndexed().ToList();
        var expectedEntries = expected.EnumerateIndexed().ToList();
        err += entries.Count == expectedEntries.Count ? 0.0 : 1.0;
        for (var k = 0; k < Math.Min(entries.Count, expectedEntries.Count); k++)
        {
            var (i, j, value) = entries[k];
            var (expectedI, expectedJ, expectedValue) = expectedEntries[k];
            err += (i == expectedI && j == expectedJ) ? 0.0 : 1.0;
            err += Math.Abs(value - expectedValue);
        }

        // The grade of every bivector is 2 on every representation.
        err += bivector.Grade == 2 && expected.Grade == 2 ? 0.0 : 1.0;

        // Determinant and Pfaffian of the coefficient matrix, in log-sign form. Both are computed from the same
        // coefficients on every representation, so the results must agree as values. The Euclidean class serves
        // as the reference for both, including for its Pfaffian override.
        err += bivector.Determinant().Equals(expected.Determinant()) ? 0.0 : 1.0;
        err += bivector.Pfaffian().Equals(expected.Pfaffian()) ? 0.0 : 1.0;

        // Sparse skew-symmetric export, with the default tolerance and with one that drops the small entries.
        // The entries are a deterministic function of the coefficients compared above, so the comparison checks
        // the sizes; executing both calls still surfaces failures through the failure counter.
        var sparse = bivector.AsSparseSkewSymmetric();
        var expectedSparse = expected.AsSparseSkewSymmetric();
        err += sparse.Size == expectedSparse.Size ? 0.0 : 1.0;

        var cutTolerance = 0.05 * inputs.CoefficientsA.Enumerate().Select(Math.Abs).Max();
        err += bivector.AsSparseSkewSymmetric(cutTolerance).Size == expected.AsSparseSkewSymmetric(cutTolerance).Size
            ? 0.0
            : 1.0;

        return err;
    }

    // ---------------------------------------------------------------------
    // 2. Norms, inner products and distances
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the scalar invariants of two bivectors agree with the Euclidean class: NormSquared, Magnitude,
    /// QuadBladeNormSquared, InnerProduct, MetricDistanceTo, GetDistanceTo, EuclideanDistanceTo and KillingForm.
    /// Error = sum of relative deviations of the scalars, one sample per representation.
    /// </summary>
    public void RunNormInnerProductBenchmark()
    {
        var statistics = new RepresentationStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var inputs = DrawInputs();
            Record(statistics, "Canonical", () => NormInnerProductErrors(CanonicalSpace, inputs));
            Record(statistics, "Sylvester", () => NormInnerProductErrors(SylvesterSpace, inputs));
            Record(statistics, "Witt", () => NormInnerProductErrors(WittSpace, inputs));
        }

        PrintResults("Norms, Inner Products & Distances vs Euclidean (relative deviations)", statistics);
    }

    private double NormInnerProductErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        BivectorInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var bivector = space.BivectorFromCoefficientsMatrix(inputs.CoefficientsA.Clone());
        var other = space.BivectorFromCoefficientsMatrix(inputs.CoefficientsB.Clone());
        var expected = EuclideanSpace.BivectorFromCoefficientsMatrix(inputs.CoefficientsA.Clone());
        var expectedOther = EuclideanSpace.BivectorFromCoefficientsMatrix(inputs.CoefficientsB.Clone());

        var err = 0.0;
        err += RelativeDeviation(bivector.NormSquared(), expected.NormSquared());
        err += RelativeDeviation(bivector.Magnitude(), expected.Magnitude());
        err += RelativeDeviation(bivector.QuadBladeNormSquared(), expected.QuadBladeNormSquared());
        err += RelativeDeviation(bivector.InnerProduct(other), expected.InnerProduct(expectedOther));
        err += RelativeDeviation(bivector.MetricDistanceTo(other), expected.MetricDistanceTo(expectedOther));
        err += RelativeDeviation(bivector.GetDistanceTo(other), expected.GetDistanceTo(expectedOther));
        err += RelativeDeviation(bivector.EuclideanDistanceTo(other), expected.EuclideanDistanceTo(expectedOther));
        err += RelativeDeviation(bivector.KillingForm(other), expected.KillingForm(expectedOther));
        return err;
    }

    // ---------------------------------------------------------------------
    // 3. Operators, in-place mutators and normalisation
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the operators and the in-place mutators of the three representations. The operators are passed in
    /// as delegates, since generic code cannot apply them to a type parameter. Their reference is the coefficient
    /// arithmetic of the Euclidean class, which is what its operators compute. Error = sum of relative deviations,
    /// one sample per representation.
    /// </summary>
    public void RunAlgebraBenchmark()
    {
        var statistics = new RepresentationStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var inputs = DrawInputs();

            Record(statistics, "Canonical", () => AlgebraErrors(CanonicalSpace, inputs,
                (x, y) => x + y, (x, y) => x - y, (x, s) => x * s, (s, x) => s * x, (x, s) => x / s));
            Record(statistics, "Sylvester", () => AlgebraErrors(SylvesterSpace, inputs,
                (x, y) => x + y, (x, y) => x - y, (x, s) => x * s, (s, x) => s * x, (x, s) => x / s));
            Record(statistics, "Witt", () => AlgebraErrors(WittSpace, inputs,
                (x, y) => x + y, (x, y) => x - y, (x, s) => x * s, (s, x) => s * x, (x, s) => x / s));
        }

        PrintResults("Operators & In-Place Mutators vs Euclidean (relative deviations)", statistics);
    }

    private double AlgebraErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        BivectorInputs inputs,
        Func<TBivector, TBivector, TBivector> add,
        Func<TBivector, TBivector, TBivector> subtract,
        Func<TBivector, double, TBivector> multiply,
        Func<double, TBivector, TBivector> scaleLeft,
        Func<TBivector, double, TBivector> divide)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var a = space.BivectorFromCoefficientsMatrix(inputs.CoefficientsA.Clone());
        var b = space.BivectorFromCoefficientsMatrix(inputs.CoefficientsB.Clone());
        var expectedA = EuclideanSpace.BivectorFromCoefficientsMatrix(inputs.CoefficientsA.Clone());
        var expectedB = EuclideanSpace.BivectorFromCoefficientsMatrix(inputs.CoefficientsB.Clone());
        var s = inputs.Scale;

        var err = 0.0;

        // Operators.
        err += RelativeDeviation(add(a, b).CoefficientsMatrix, expectedA.CoefficientsMatrix + expectedB.CoefficientsMatrix);
        err += RelativeDeviation(subtract(a, b).CoefficientsMatrix, expectedA.CoefficientsMatrix - expectedB.CoefficientsMatrix);
        err += RelativeDeviation(multiply(a, s).CoefficientsMatrix, expectedA.CoefficientsMatrix * s);
        err += RelativeDeviation(scaleLeft(s, a).CoefficientsMatrix, s * expectedA.CoefficientsMatrix);
        err += RelativeDeviation(divide(a, s).CoefficientsMatrix, expectedA.CoefficientsMatrix / s);

        // In-place mutators, applied to fresh copies so the inputs stay unchanged.
        var addCopy = space.BivectorFromCoefficientsMatrix(inputs.CoefficientsA.Clone());
        var expectedAddCopy = EuclideanSpace.BivectorFromCoefficientsMatrix(inputs.CoefficientsA.Clone());
        addCopy.AddInPlace(b);
        expectedAddCopy.AddInPlace(expectedB);
        err += RelativeDeviation(addCopy.CoefficientsMatrix, expectedAddCopy.CoefficientsMatrix);

        var subtractCopy = space.BivectorFromCoefficientsMatrix(inputs.CoefficientsA.Clone());
        var expectedSubtractCopy = EuclideanSpace.BivectorFromCoefficientsMatrix(inputs.CoefficientsA.Clone());
        subtractCopy.SubtractInPlace(b);
        expectedSubtractCopy.SubtractInPlace(expectedB);
        err += RelativeDeviation(subtractCopy.CoefficientsMatrix, expectedSubtractCopy.CoefficientsMatrix);

        var scaleCopy = space.BivectorFromCoefficientsMatrix(inputs.CoefficientsA.Clone());
        var expectedScaleCopy = EuclideanSpace.BivectorFromCoefficientsMatrix(inputs.CoefficientsA.Clone());
        scaleCopy.ScaleInPlace(s);
        expectedScaleCopy.ScaleInPlace(s);
        err += RelativeDeviation(scaleCopy.CoefficientsMatrix, expectedScaleCopy.CoefficientsMatrix);

        // Normalisation, functional and in place.
        err += RelativeDeviation(a.Normalize().CoefficientsMatrix, expectedA.Normalize().CoefficientsMatrix);

        var normalizeCopy = space.BivectorFromCoefficientsMatrix(inputs.CoefficientsA.Clone());
        var expectedNormalizeCopy = EuclideanSpace.BivectorFromCoefficientsMatrix(inputs.CoefficientsA.Clone());
        normalizeCopy.NormalizeInPlace();
        expectedNormalizeCopy.NormalizeInPlace();
        err += RelativeDeviation(normalizeCopy.CoefficientsMatrix, expectedNormalizeCopy.CoefficientsMatrix);

        return err;
    }

    // ---------------------------------------------------------------------
    // 4. Commutator, adjoint action, BCH combination and slerp
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the bivector Lie-algebra operations and the geodesic interpolation agree with the Euclidean class:
    /// the Commutator in both its value and its buffer overload, AdjointAction, and BchCombinator and Slerp with
    /// and without explicit workspaces, at a random interior parameter.
    /// Error = sum of relative deviations of the resulting bivectors, one sample per representation.
    /// </summary>
    public void RunCommutatorInterpolationBenchmark()
    {
        var statistics = new RepresentationStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var inputs = DrawInputs();
            Record(statistics, "Canonical", () => CommutatorErrors(CanonicalSpace, inputs));
            Record(statistics, "Sylvester", () => CommutatorErrors(SylvesterSpace, inputs));
            Record(statistics, "Witt", () => CommutatorErrors(WittSpace, inputs));
        }

        PrintResults("Commutator, Adjoint, BCH & Slerp vs Euclidean (relative deviations)", statistics);
    }

    private double CommutatorErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        BivectorInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var a = space.BivectorFromCoefficientsMatrix(inputs.CoefficientsA.Clone());
        var b = space.BivectorFromCoefficientsMatrix(inputs.CoefficientsB.Clone());
        var expectedA = EuclideanSpace.BivectorFromCoefficientsMatrix(inputs.CoefficientsA.Clone());
        var expectedB = EuclideanSpace.BivectorFromCoefficientsMatrix(inputs.CoefficientsB.Clone());

        var err = 0.0;
        err += RelativeDeviation(a.Commutator(b).CoefficientsMatrix, expectedA.Commutator(expectedB).CoefficientsMatrix);
        err += RelativeDeviation(a.AdjointAction(b).CoefficientsMatrix, expectedA.AdjointAction(expectedB).CoefficientsMatrix);
        err += RelativeDeviation(a.BchCombinator(b).CoefficientsMatrix, expectedA.BchCombinator(expectedB).CoefficientsMatrix);
        err += RelativeDeviation(a.Slerp(b, inputs.Parameter).CoefficientsMatrix, expectedA.Slerp(expectedB, inputs.Parameter).CoefficientsMatrix);

        // Buffer overload of the commutator, which writes the skew coefficients into a caller's matrix.
        RealMatrix commutatorBuffer = new DenseMatrix(Dimensions, Dimensions);
        RealMatrix commutatorTemp = new DenseMatrix(Dimensions, Dimensions);
        RealMatrix expectedCommutatorBuffer = new DenseMatrix(Dimensions, Dimensions);
        RealMatrix expectedCommutatorTemp = new DenseMatrix(Dimensions, Dimensions);
        a.Commutator(b, commutatorBuffer, commutatorTemp);
        expectedA.Commutator(expectedB, expectedCommutatorBuffer, expectedCommutatorTemp);
        err += RelativeDeviation(commutatorBuffer, expectedCommutatorBuffer);

        // Workspace overloads of the BCH combination and the slerp.
        var workspace = new QuadraticBivectorBase.BchWorkspace(Dimensions);
        var expectedWorkspace = new QuadraticBivectorBase.BchWorkspace(Dimensions);
        err += RelativeDeviation(a.BchCombinator(b, workspace).CoefficientsMatrix,
                                 expectedA.BchCombinator(expectedB, expectedWorkspace).CoefficientsMatrix);
        err += RelativeDeviation(a.Slerp(b, inputs.Parameter, workspace).CoefficientsMatrix,
                                 expectedA.Slerp(expectedB, inputs.Parameter, expectedWorkspace).CoefficientsMatrix);
        return err;
    }

    // ---------------------------------------------------------------------
    // 5. Exponentials and rotors
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the exponential family agrees with the Euclidean class: ExpAsMatrix, the Cayley transform rotor,
    /// the exponential action ApplyExponential with and without a Taylor workspace, the Taylor exponential action
    /// ApplyExponentialViaTaylor, and the Krylov exponential action ApplyExponentialViaKrylov.
    /// Error = sum of relative deviations of the matrices and vectors, one sample per representation.
    /// </summary>
    public void RunExponentialBenchmark()
    {
        var statistics = new RepresentationStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var inputs = DrawInputs();
            Record(statistics, "Canonical", () => ExponentialErrors(CanonicalSpace, inputs));
            Record(statistics, "Sylvester", () => ExponentialErrors(SylvesterSpace, inputs));
            Record(statistics, "Witt", () => ExponentialErrors(WittSpace, inputs));
        }

        PrintResults("Exponentials & Rotors vs Euclidean (relative deviations)", statistics);
    }

    private double ExponentialErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        BivectorInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var a = space.BivectorFromCoefficientsMatrix(inputs.CoefficientsA.Clone());
        var expected = EuclideanSpace.BivectorFromCoefficientsMatrix(inputs.CoefficientsA.Clone());

        var err = 0.0;
        err += RelativeDeviation(a.ExpAsMatrix(), expected.ExpAsMatrix());
        err += RelativeDeviation(a.GetCayleyTransformRotor(), expected.GetCayleyTransformRotor());

        RealVector result = new DenseVector(Dimensions);
        RealVector expectedResult = new DenseVector(Dimensions);
        a.ApplyExponential(inputs.Parameter, inputs.Probe, result);
        expected.ApplyExponential(inputs.Parameter, inputs.Probe, expectedResult);
        err += RelativeDeviation(result, expectedResult);

        a.ApplyExponentialViaTaylor(inputs.Probe, result);
        expected.ApplyExponentialViaTaylor(inputs.Probe, expectedResult);
        err += RelativeDeviation(result, expectedResult);

        // Explicit Taylor workspace overload of the exponential action.
        var workspace = new QuadraticBivectorBase.TaylorWorkspace(Dimensions);
        var expectedWorkspace = new QuadraticBivectorBase.TaylorWorkspace(Dimensions);
        a.ApplyExponential(inputs.Parameter, inputs.Probe, result, workspace);
        expected.ApplyExponential(inputs.Parameter, inputs.Probe, expectedResult, expectedWorkspace);
        err += RelativeDeviation(result, expectedResult);

        // Krylov (Arnoldi) exponential action, with its own workspace. The Krylov dimension is capped so that the
        // truncated basis path is exercised in every dimension.
        var krylovDimension = Math.Max(1, Math.Min(Dimensions, 6));
        var krylovWorkspace = new QuadraticBivectorBase.KrylovWorkspace(Dimensions, krylovDimension);
        var expectedKrylovWorkspace = new QuadraticBivectorBase.KrylovWorkspace(Dimensions, krylovDimension);
        err += RelativeDeviation(
            a.ApplyExponentialViaKrylov(inputs.Probe, inputs.Parameter, krylovDimension, krylovWorkspace),
            expected.ApplyExponentialViaKrylov(inputs.Probe, inputs.Parameter, krylovDimension, expectedKrylovWorkspace));

        return err;
    }

    // ---------------------------------------------------------------------
    // 6. Mapping and reflections
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the mapping and reflection family agrees with the Euclidean class: MapUsing with a general matrix,
    /// with a rotation and with the similitude of the bivector's own exponential, the last also through its buffer
    /// overload, ReflectInHyperplane and ReflectInSubspace. Error = sum of relative deviations of the mapped
    /// bivectors, one sample per representation.
    /// </summary>
    public void RunMappingReflectionBenchmark()
    {
        var statistics = new RepresentationStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var inputs = DrawInputs();
            Record(statistics, "Canonical", () => MappingErrors(CanonicalSpace, inputs));
            Record(statistics, "Sylvester", () => MappingErrors(SylvesterSpace, inputs));
            Record(statistics, "Witt", () => MappingErrors(WittSpace, inputs));
        }

        PrintResults("Mappings & Reflections vs Euclidean (relative deviations)", statistics);
    }

    private double MappingErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        BivectorInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var a = space.BivectorFromCoefficientsMatrix(inputs.CoefficientsA.Clone());
        var expected = EuclideanSpace.BivectorFromCoefficientsMatrix(inputs.CoefficientsA.Clone());
        var subspace = space.Subspace(inputs.Frame.Clone(), 1.0);
        var expectedSubspace = EuclideanSpace.Subspace(inputs.Frame.Clone(), 1.0);

        var err = 0.0;
        err += RelativeDeviation(a.MapUsing(inputs.Mapping.Clone()).CoefficientsMatrix,
                                 expected.MapUsing(inputs.Mapping.Clone()).CoefficientsMatrix);
        err += RelativeDeviation(a.MapUsing(inputs.Rotation.Clone()).CoefficientsMatrix,
                                 expected.MapUsing(inputs.Rotation.Clone()).CoefficientsMatrix);

        var similitude = a.Exp();
        var expectedSimilitude = expected.Exp();
        err += RelativeDeviation(a.MapUsing(similitude).CoefficientsMatrix,
                                 expected.MapUsing(expectedSimilitude).CoefficientsMatrix);

        // Buffer overload of the similitude mapping, which writes the mapped coefficients into a caller's matrix.
        RealMatrix mappedBuffer = new DenseMatrix(Dimensions, Dimensions);
        RealMatrix mappedTemp = new DenseMatrix(Dimensions, Dimensions);
        RealMatrix expectedMappedBuffer = new DenseMatrix(Dimensions, Dimensions);
        RealMatrix expectedMappedTemp = new DenseMatrix(Dimensions, Dimensions);
        a.MapUsing(similitude, mappedBuffer, mappedTemp);
        expected.MapUsing(expectedSimilitude, expectedMappedBuffer, expectedMappedTemp);
        err += RelativeDeviation(mappedBuffer, expectedMappedBuffer);

        err += RelativeDeviation(a.ReflectInHyperplane(inputs.Normal).CoefficientsMatrix,
                                 expected.ReflectInHyperplane(inputs.Normal).CoefficientsMatrix);
        err += RelativeDeviation(a.ReflectInSubspace(subspace).CoefficientsMatrix,
                                 expected.ReflectInSubspace(expectedSubspace).CoefficientsMatrix);
        return err;
    }

    // ---------------------------------------------------------------------
    // 7. Contractions, projections and support
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the vector-level operations agree with the Euclidean class, in every overload: ApplyMatrix with its
    /// return value, its explicit result buffer and its span form, left and right contraction with a vector with and
    /// without result buffers, ProjectVector and RejectionOfVector with and without workspaces and, in even
    /// dimensions only, SolveSupport with and without a result buffer (odd-dimensional bivectors are singular, so
    /// their support solve is not defined). Error = sum of relative deviations of the vectors, one sample per
    /// representation.
    /// </summary>
    public void RunContractionProjectionBenchmark()
    {
        var statistics = new RepresentationStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var inputs = DrawInputs();
            Record(statistics, "Canonical", () => ContractionErrors(CanonicalSpace, inputs));
            Record(statistics, "Sylvester", () => ContractionErrors(SylvesterSpace, inputs));
            Record(statistics, "Witt", () => ContractionErrors(WittSpace, inputs));
        }

        PrintResults("Contractions, Projections & Support vs Euclidean (relative deviations)", statistics);
    }

    private double ContractionErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        BivectorInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var a = space.BivectorFromCoefficientsMatrix(inputs.CoefficientsA.Clone());
        var expected = EuclideanSpace.BivectorFromCoefficientsMatrix(inputs.CoefficientsA.Clone());
        var v = inputs.Probe;

        var err = 0.0;
        err += RelativeDeviation(a.ApplyMatrix(v), expected.ApplyMatrix(v));
        err += RelativeDeviation(a.LeftContractionWithVector(v), expected.LeftContractionWithVector(v));
        err += RelativeDeviation(a.RightContractionWithVector(v), expected.RightContractionWithVector(v));
        err += RelativeDeviation(a.ProjectVector(v), expected.ProjectVector(v));
        err += RelativeDeviation(a.RejectionOfVector(v), expected.RejectionOfVector(v));

        // Explicit result-buffer overloads; the returned vector is the buffer itself, so comparing the returns
        // also compares the buffers.
        RealVector buffer = new DenseVector(Dimensions);
        RealVector expectedBuffer = new DenseVector(Dimensions);
        err += RelativeDeviation(a.ApplyMatrix(v, buffer), expected.ApplyMatrix(v, expectedBuffer));
        err += RelativeDeviation(a.LeftContractionWithVector(v, buffer), expected.LeftContractionWithVector(v, expectedBuffer));
        err += RelativeDeviation(a.RightContractionWithVector(v, buffer), expected.RightContractionWithVector(v, expectedBuffer));

        // Span overload of the generator action.
        var inputArray = v.ToArray();
        var outputArray = new double[Dimensions];
        var expectedOutputArray = new double[Dimensions];
        a.ApplyMatrix(inputArray, outputArray);
        expected.ApplyMatrix(inputArray, expectedOutputArray);
        err += RelativeDeviation(new DenseVector(outputArray), new DenseVector(expectedOutputArray));

        // Workspace overloads of the projection and the rejection.
        var workspace = new QuadraticBivectorBase.ProjectionWorkspace(Dimensions);
        var expectedWorkspace = new QuadraticBivectorBase.ProjectionWorkspace(Dimensions);
        err += RelativeDeviation(a.ProjectVector(v, workspace), expected.ProjectVector(v, expectedWorkspace));
        err += RelativeDeviation(a.RejectionOfVector(v, workspace), expected.RejectionOfVector(v, expectedWorkspace));

        if (Dimensions % 2 == 0)
        {
            err += RelativeDeviation(a.SolveSupport(v), expected.SolveSupport(v));

            // Result-buffer overload of the support solve.
            err += RelativeDeviation(a.SolveSupport(v, buffer), expected.SolveSupport(v, expectedBuffer));
        }

        return err;
    }

    // ---------------------------------------------------------------------
    // 8. Simple-blade tests and blade decompositions
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the simple-blade test, with and without a workspace, and the blade decompositions agree with the
    /// Euclidean class: IsSimpleBlade, DecomposeToBlades, GetInvariantSubspaces, GetCommutingSubspaces and
    /// GetCanonicalSubspaces. Each decomposition is checked by its blade count and by the bivector rebuilt from its
    /// blades with BivectorFromSubspaceSum, which is compared with the Euclidean rebuild and with the bivector
    /// itself. Error = mismatches + relative deviations, one sample per representation.
    /// </summary>
    public void RunDecompositionBenchmark()
    {
        var statistics = new RepresentationStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var inputs = DrawInputs();
            Record(statistics, "Canonical", () => DecompositionErrors(CanonicalSpace, inputs));
            Record(statistics, "Sylvester", () => DecompositionErrors(SylvesterSpace, inputs));
            Record(statistics, "Witt", () => DecompositionErrors(WittSpace, inputs));
        }

        PrintResults("Simple Blades & Decompositions vs Euclidean (mismatches + deviations)", statistics);
    }

    private double DecompositionErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        BivectorInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var bivector = space.BivectorFromCoefficientsMatrix(inputs.CoefficientsA.Clone());
        var expected = EuclideanSpace.BivectorFromCoefficientsMatrix(inputs.CoefficientsA.Clone());

        var err = bivector.IsSimpleBlade() == expected.IsSimpleBlade() ? 0.0 : 1.0;

        // Workspace overload of the simple-blade test.
        var workspace = new QuadraticBivectorBase.SimpleBladeWorkspace(Dimensions);
        var expectedWorkspace = new QuadraticBivectorBase.SimpleBladeWorkspace(Dimensions);
        err += bivector.IsSimpleBlade(workspace) == expected.IsSimpleBlade(expectedWorkspace) ? 0.0 : 1.0;

        err += BladeSetErrors(space, bivector, bivector.DecomposeToBlades(), expected.DecomposeToBlades());
        err += BladeSetErrors(space, bivector, bivector.GetInvariantSubspaces(), expected.GetInvariantSubspaces());
        err += BladeSetErrors(space, bivector, bivector.GetCommutingSubspaces(), expected.GetCommutingSubspaces());
        err += BladeSetErrors(space, bivector, bivector.GetCanonicalSubspaces(), expected.GetCanonicalSubspaces());
        return err;
    }

    /// <summary>
    /// Compares one decomposition: the blade count with the Euclidean count, the bivector rebuilt from the blades with
    /// the Euclidean rebuild, and the rebuild with the bivector itself.
    /// </summary>
    private double BladeSetErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        TBivector bivector,
        IEnumerable<TSubspace> blades,
        IEnumerable<EuclideanSubspace> expectedBlades)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var list = blades.ToList();
        var expectedList = expectedBlades.ToList();

        var reconstruction = space.BivectorFromSubspaceSum(list).CoefficientsMatrix;
        var expectedReconstruction = EuclideanSpace.BivectorFromSubspaceSum(expectedList).CoefficientsMatrix;

        var err = list.Count == expectedList.Count ? 0.0 : 1.0;
        err += RelativeDeviation(reconstruction, expectedReconstruction);
        err += RelativeDeviation(reconstruction, bivector.CoefficientsMatrix);
        return err;
    }

    // ---------------------------------------------------------------------
    // Shared inputs
    // ---------------------------------------------------------------------

    /// <summary>Inputs drawn once per trial and fed identically to the Euclidean class and to every representation.</summary>
    private readonly record struct BivectorInputs(
        RealMatrix CoefficientsA,
        RealMatrix CoefficientsB,
        double Scale,
        double Parameter,
        RealVector VectorA,
        RealVector VectorB,
        RealVector Probe,
        RealVector Normal,
        RealMatrix Frame,
        RealMatrix Mapping,
        RealMatrix Rotation);

    private BivectorInputs DrawInputs()
    {
        var n = Dimensions;
        return new BivectorInputs(
            RandomSkew(_random, n, 1.0),
            RandomSkew(_random, n, 1.0),
            0.5 + 1.5 * _random.NextDouble(),
            0.25 + 0.5 * _random.NextDouble(),
            RandomVector(_random, n),
            RandomVector(_random, n),
            RandomVector(_random, n),
            RandomVector(_random, n),
            RandomFrame(_random, n, 2),
            RandomMatrix(_random, n, n),
            ReferenceExp(0.3 * RandomSkew(_random, n, 0.5)));
    }

    // ---------------------------------------------------------------------
    // Reference implementations (independent of the code under test)
    // ---------------------------------------------------------------------

    /// <summary>
    /// exp(A) by scaling and squaring a Taylor series: A is scaled by 2⁻ˢ so that ‖A·2⁻ˢ‖₁ ≤ ½, the series is summed
    /// until the next term is negligible, and the result is squared s times.
    /// </summary>
    private static RealMatrix ReferenceExp(RealMatrix a)
    {
        var n = a.RowCount;
        var norm = a.L1Norm();

        var squarings = norm > 0.5 ? (int)Math.Ceiling(Math.Log2(norm / 0.5)) : 0;
        var scaled = a / Math.Pow(2.0, squarings);

        RealMatrix result = DenseMatrix.CreateIdentity(n);
        RealMatrix term = DenseMatrix.CreateIdentity(n);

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

    /// <summary>Random vector with entries uniform in [−1, 1).</summary>
    private static RealVector RandomVector(Random random, int n)
    {
        var v = new DenseVector(n);
        for (var i = 0; i < n; i++)
            v[i] = 2.0 * random.NextDouble() - 1.0;
        return v;
    }

    /// <summary>Random matrix with entries uniform in [−1, 1).</summary>
    private static RealMatrix RandomMatrix(Random random, int rows, int columns)
    {
        var m = new DenseMatrix(rows, columns);
        for (var j = 0; j < columns; j++)
            for (var i = 0; i < rows; i++)
                m[i, j] = 2.0 * random.NextDouble() - 1.0;
        return m;
    }

    /// <summary>Random skew-symmetric matrix scaled to the given Frobenius norm.</summary>
    private static RealMatrix RandomSkew(Random random, int n, double frobeniusNorm)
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
        return norm > 0.0 ? c * (frobeniusNorm / norm) : c;
    }

    /// <summary>Random n × columns frame with orthonormal columns, by modified Gram–Schmidt on random vectors.</summary>
    private static RealMatrix RandomFrame(Random random, int rows, int columns)
    {
        var basis = new List<RealVector>(columns);
        for (var j = 0; j < columns; j++)
        {
            var v = RandomVector(random, rows);
            foreach (var u in basis)
                v = v - u.DotProduct(v) * u;
            v = v / v.L2Norm();
            basis.Add(v);
        }

        return DenseMatrix.OfColumnVectors(basis);
    }

    // ---------------------------------------------------------------------
    // Comparison helpers
    // ---------------------------------------------------------------------

    /// <summary>‖actual − expected‖_F / max(1, ‖expected‖_F): 0 exactly when the matrices are identical.</summary>
    private static double RelativeDeviation(RealMatrix actual, RealMatrix expected)
        => (actual - expected).FrobeniusNorm() / Math.Max(1.0, expected.FrobeniusNorm());

    /// <summary>‖actual − expected‖₂ / max(1, ‖expected‖₂): 0 exactly when the vectors are identical.</summary>
    private static double RelativeDeviation(RealVector actual, RealVector expected)
        => (actual - expected).L2Norm() / Math.Max(1.0, expected.L2Norm());

    /// <summary>|actual − expected| / max(1, |expected|).</summary>
    private static double RelativeDeviation(double actual, double expected)
        => Math.Abs(actual - expected) / Math.Max(1.0, Math.Abs(expected));

    /// <summary>Runs one trial for one representation; a failure is recorded with its message rather than as a value.</summary>
    private static void Record(RepresentationStatistics statistics, string name, Func<double> measure)
    {
        try
        {
            var error = measure();
            if (!double.IsFinite(error))
                throw new InvalidOperationException("Non-finite error value.");

            statistics.Add(name, error);
        }
        catch (Exception exception)
        {
            statistics.AddFailure(name, exception);
        }
    }

    // ---------------------------------------------------------------------
    // Reporting
    // ---------------------------------------------------------------------

    /// <summary>
    /// Error statistics and failure counts per compared representation. Only successful trials enter the
    /// <see cref="DataStatistics"/>; failures are counted separately with the first message.
    /// </summary>
    private sealed class RepresentationStatistics
    {
        private readonly Dictionary<string, DataStatistics> _errors;
        private readonly Dictionary<string, int> _successes;
        private readonly Dictionary<string, int> _failures;
        private readonly Dictionary<string, string> _firstFailure;

        public RepresentationStatistics(int capacity)
        {
            _errors = RepresentationNames.ToDictionary(name => name, _ => new DataStatistics(capacity), StringComparer.Ordinal);
            _successes = RepresentationNames.ToDictionary(name => name, _ => 0, StringComparer.Ordinal);
            _failures = RepresentationNames.ToDictionary(name => name, _ => 0, StringComparer.Ordinal);
            _firstFailure = RepresentationNames.ToDictionary(name => name, _ => string.Empty, StringComparer.Ordinal);
        }

        public void Add(string name, double error)
        {
            _errors[name].Add(error);
            _successes[name]++;
        }

        public void AddFailure(string name, Exception exception)
        {
            _failures[name]++;
            if (_firstFailure[name].Length == 0)
                _firstFailure[name] = $"{exception.GetType().Name}: {exception.Message}";
        }

        public DataStatistics Errors(string name) => _errors[name];

        public int SuccessCount(string name) => _successes[name];

        public int FailureCount(string name) => _failures[name];

        public string FirstFailure(string name) => _firstFailure[name];
    }

    /// <summary>Prints the measured error of each compared representation on its own line, always, including zero.</summary>
    private void PrintResults(string testName, RepresentationStatistics statistics)
    {
        Console.WriteLine($"\nDimension: {Dimensions}, [{testName}]");

        foreach (var name in RepresentationNames)
        {
            var successes = statistics.SuccessCount(name);
            var failures = statistics.FailureCount(name);

            if (successes == 0)
            {
                Console.WriteLine($"  {name,-9} | no successful trials, {failures} failed: {statistics.FirstFailure(name)}");
                continue;
            }

            var stats = statistics.Errors(name);
            var maxError = stats.GetMax();
            var flag = maxError > DisplayTolerance ? "  [> display tolerance]" : string.Empty;
            var failureNote = failures > 0 ? $"  [{failures} failed, first: {statistics.FirstFailure(name)}]" : string.Empty;

            Console.WriteLine(
                $"  {name,-9} | min {stats.GetMin(),12:E5} | median {stats.GetMedian(),12:E5} | max {maxError,12:E5} | outlier-ratio {stats.GetModifiedZScoreOutlierRatio(),9:E5}{flag}{failureNote}");
        }

        Console.WriteLine();
    }
}
