// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator

using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Bivectors;

using RealMatrix = Matrix<double>;
using RealVector = Vector<double>;

/// <summary>
/// Cross-representation accuracy evaluator for bivectors in Witt layout.
/// WittBivector of WittQuadraticSpace(p, q) is the reference. CanonicalBivector and SylvesterBivector carry the
/// same bivector in other coordinates. A bivector is transported by mapping its coefficient matrix through the
/// frame (Hᵀ·C·H for Canonical, C for Sylvester). Because the frame is orthogonal, coefficients, 2-forms,
/// isometry generators and rotors all transport by the same congruence, so scalar invariants (norms, inner
/// products, metric and Euclidean distances, the Killing form, determinants) are compared directly, and matrix
/// results (generators, 2-forms, exponentials, Cayley rotors) after transporting them back into Witt
/// coordinates. The Pfaffian carries the orientation factor det(H) of the canonical frame, as in the
/// Hodge-type sections of the subspace evaluator. Vector results (generator actions, contractions,
/// projections, support solves, exponential actions) are compared in Witt coordinates. Blade families
/// (DecomposeToBlades, GetInvariantSubspaces, GetCommutingSubspaces, GetCanonicalSubspaces) are compared by
/// reconstructing the coefficient matrix from the returned blades and transporting it back, because the
/// decomposition algorithms may choose different planes in different coordinates. Index-defined results (the
/// stored coefficient matrix, EnumerateIndexed) are checked bit for bit on the same numbers for Sylvester, and
/// the exact skew storage is checked on every representation.
/// Errors: normwise relative deviations for geometric results (0 exactly when identical), bit mismatches for
/// index-defined results, and counts of disagreeing decisions. A thrown exception counts as a decision, so both
/// representations must throw or both must return. Every section keeps a separate DataStatistics for Canonical
/// and Sylvester and prints them side by side. A maximum error above DisplayTolerance is flagged.
/// Not covered: the Euclidean-only bivector API (EuclideanBivector and GrassmannBivector members such as
/// GetSchurReduction, IsSimpleBladeDeterministic, ApplyExponentialClosedForm, the deterministic Pfaffian
/// overload, GrassmannDistanceTo and the ToXGa* family), which the Euclidean evaluators cover.
/// AsSparseSkewSymmetric is checked for shape and agreement of throwing behaviour only, because the sparse
/// container does not export its entries through its public API. Slerp is exercised on down-scaled operands,
/// where both the rotor path and the BCH fallback are well conditioned.
/// </summary>
public class QuadraticBivectorsWittAccuracyEvaluator
{
    private static List<(string Name, WittQuadraticSpace Space)> GetSpaces(int minDim, int maxDim)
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

    public static void RunFullBenchmarks(int[] dimensionsList, int trials = 1000, int seed = 42)
    {
        foreach (var n in dimensionsList)
        foreach (var (name, space) in GetSpaces(n, n))
            new QuadraticBivectorsWittAccuracyEvaluator(space, name, trials, seed).RunFullBenchmark();
    }

    public static void RunFullBenchmarks(int trials = 1000, int seed = 42, int minDimensions = 2, int maxDimensions = 12)
    {
        foreach (var (name, space) in GetSpaces(minDimensions, maxDimensions))
            new QuadraticBivectorsWittAccuracyEvaluator(space, name, trials, seed).RunFullBenchmark();
    }

    private readonly Random _random;

    /// <summary>
    /// Cross-representation accuracy evaluator for bivectors of an indefinite, non-degenerate metric in Witt layout.
    /// </summary>
    public QuadraticBivectorsWittAccuracyEvaluator(
        WittQuadraticSpace wittSpace,
        string spaceName = "",
        int trials = 1000,
        int seed = 42)
    {
        ArgumentNullException.ThrowIfNull(wittSpace);

        _random = new Random(seed + wittSpace.Dimensions);
        SpaceName = string.IsNullOrWhiteSpace(spaceName)
            ? $"Witt({wittSpace.PositiveDimensions},{wittSpace.NegativeDimensions})"
            : spaceName;
        Dimensions = wittSpace.Dimensions;
        Trials = trials;
        WittSpace = wittSpace;
        CanonicalSpace = WittSpace.ToCanonicalSpace();
        SylvesterSpace = WittSpace.ToSylvesterSpace();
        CanonicalFrame = new CoordinateFrame(DenseMatrix.OfMatrix(WittSpace.GetHadamardMatrix()));

        // A bivector of the wrong dimension, used to check that dimension mismatches are rejected.
        var foreignSpace = WittQuadraticSpace.Euclidean(Dimensions + 1);
        var foreignCoefficients = new DenseMatrix(Dimensions + 1, Dimensions + 1);
        for (var i = 0; i < Dimensions; i++)
        {
            foreignCoefficients[i, i + 1] = 1.0;
            foreignCoefficients[i + 1, i] = -1.0;
        }

        ForeignBivector = foreignSpace.BivectorFromCoefficientsMatrix(foreignCoefficients);
    }

    public QuadraticBivectorsWittAccuracyEvaluator(int positiveDimensions, int negativeDimensions, int trials = 1000, int seed = 42)
        : this(WittQuadraticSpace.Witt(positiveDimensions, negativeDimensions), $"Witt({positiveDimensions},{negativeDimensions})", trials, seed)
    {
    }

    public QuadraticBivectorsWittAccuracyEvaluator(int dimensions, int trials = 1000, int seed = 42)
        : this(WittQuadraticSpace.Witt((dimensions + 1) / 2, dimensions / 2), $"Witt({(dimensions + 1) / 2},{dimensions / 2})", trials, seed)
    {
    }

    public int Dimensions { get; }

    public int Trials { get; }

    public string SpaceName { get; }

    public double DisplayTolerance { get; set; } = 1e-7;

    /// <summary>The reference space, with p = ⌈n/2⌉ positive and q = ⌊n/2⌋ negative directions.</summary>
    public WittQuadraticSpace WittSpace { get; }

    /// <summary>The canonical space with the same signature, in canonical coordinates.</summary>
    public CanonicalQuadraticSpace CanonicalSpace { get; }

    /// <summary>The Sylvester space with the same metric as the Witt space, in the same coordinates.</summary>
    public SylvesterQuadraticSpace SylvesterSpace { get; }

    /// <summary>A bivector of dimension n + 1, which every dimension-checked member must reject.</summary>
    private WittBivector ForeignBivector { get; }

    private CoordinateFrame CanonicalFrame { get; }

    private static CoordinateFrame IdentityFrame => CoordinateFrame.Identity;

    /// <summary>
    /// Random inputs drawn once per trial, in Witt coordinates. The kinds cycle through generic random
    /// bivectors, simple blades, the zero bivector and small-norm bivectors, so definite, simple, null and
    /// BCH-friendly inputs are all exercised.
    /// </summary>
    private readonly record struct BivectorInputs(
        WittBivector A,
        WittBivector B,
        WittBivector Scaled,
        WittBivector Foreign,
        RealVector Vector,
        RealVector Normal,
        RealVector Support,
        RealMatrix Map,
        WittSubspace Subspace,
        double Scalar,
        double Interpolation,
        double Exponent,
        int KrylovDimension);

    /// <summary>
    /// Operator forms of one representation, passed as delegates so that the generic error functions can
    /// exercise every operator overload of the concrete bivector type.
    /// </summary>
    private sealed record BivectorOperators<T>(
        Func<T, T, T> Add,
        Func<T, T, T> Subtract,
        Func<T, double, T> Multiply,
        Func<double, T, T> ScalarMultiply,
        Func<T, double, T> Divide);

    private static readonly BivectorOperators<WittBivector> WittOperators = new(
        (x, y) => x + y, (x, y) => x - y,
        (x, s) => x * s, (s, x) => s * x, (x, s) => x / s);

    private static readonly BivectorOperators<CanonicalBivector> CanonicalOperators = new(
        (x, y) => x + y, (x, y) => x - y,
        (x, s) => x * s, (s, x) => s * x, (x, s) => x / s);

    private static readonly BivectorOperators<SylvesterBivector> SylvesterOperators = new(
        (x, y) => x + y, (x, y) => x - y,
        (x, s) => x * s, (s, x) => s * x, (x, s) => x / s);

    public void RunFullBenchmark()
    {
        Console.WriteLine($"--- Accuracy Benchmark: Witt Bivector Cross-Representation [{SpaceName}] (dim={Dimensions}, signature ({WittSpace.PositiveDimensions}, {WittSpace.NegativeDimensions}, 0)) over {Trials} trials ---");
        Console.WriteLine("    WittBivector (reference) vs CanonicalBivector / SylvesterBivector");
        Console.WriteLine();

        // 0. Witt factory, validation and skew storage
        RunWittLayoutBenchmark();
        // 1. Metric data, coefficient storage and classification flags
        RunDataBenchmark();
        // 2. Scalar invariants, distances and the Killing form
        RunInvariantBenchmark();
        // 3. Generator, 2-form, commutators and BCH algebra
        RunAlgebraBenchmark();
        // 4. Operators and named arithmetic
        RunArithmeticBenchmark();
        // 5. Contractions, projections, solves, reflections and maps
        RunTransformBenchmark();
        // 6. Exponential actions and rotors
        RunExponentialBenchmark();
        // 7. Interpolation
        RunInterpolationBenchmark();
        // 8. Blade decompositions and coordinate subspaces
        RunBladeBenchmark();
    }

    // ---------------------------------------------------------------------
    // 0. Witt factory, validation and skew storage
    // ---------------------------------------------------------------------

    /// <summary>
    /// Checks the Witt-class bivector factory against the coefficients it is given. Like
    /// PrintWittLayoutErrors in the space evaluator, the result is printed on its own line because it has no
    /// representation to compare with. The factory must round-trip the coefficients bit for bit, reject null,
    /// non-square and non-skew input, and store a nearly-skew input as its exact skew average.
    /// </summary>
    public void RunWittLayoutBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var inputs = DrawInputs(trial % 4);
                var err = 0.0;

                // The public factory round-trips the coefficients bit for bit
                var copy = WittSpace.BivectorFromCoefficientsMatrix(inputs.A.CoefficientsMatrix);
                err += BitMismatches(copy.CoefficientsMatrix, inputs.A.CoefficientsMatrix);

                // Null, non-square and non-skew inputs are rejected
                err += Threw(() => WittSpace.BivectorFromCoefficientsMatrix(null!)) ? 0.0 : 1.0;
                err += Threw(() => WittSpace.BivectorFromCoefficientsMatrix(new DenseMatrix(Dimensions + 1, Dimensions))) ? 0.0 : 1.0;
                err += Threw(() => WittSpace.BivectorFromCoefficientsMatrix(DenseMatrix.Build.Dense(Dimensions, Dimensions, 1.0))) ? 0.0 : 1.0;

                // A nearly-skew input is accepted and stored as its exact skew average. The break in
                // symmetry is relative to max|C|, so it stays below the factory's relative skew tolerance.
                var raw = DenseMatrix.OfMatrix(inputs.A.CoefficientsMatrix);
                var delta = 1e-13 * MaxAbs(raw);
                if (Dimensions >= 2 && delta > 0.0)
                {
                    raw[0, 1] += delta;

                    var averaged = WittSpace.BivectorFromCoefficientsMatrix(raw);
                    var expected01 = 0.5 * (raw[0, 1] - raw[1, 0]);
                    err += averaged.CoefficientsMatrix[0, 1] == expected01 ? 0.0 : 1.0;
                    err += averaged.CoefficientsMatrix[1, 0] == -expected01 ? 0.0 : 1.0;
                }

                statistics.Add(err);
            }
            catch
            {
                statistics.Add(10.0);
            }
        }

        var maxError = statistics.GetMax();
        var flag = maxError > DisplayTolerance ? "  [> display tolerance]" : string.Empty;
        Console.WriteLine($"\n[{SpaceName}] Dimension: {Dimensions}, [Witt Bivector Factory & Validation (bit mismatches)]");
        Console.WriteLine(
            $"  {"Witt ref",-9} | min {statistics.GetMin(),12:E5} | median {statistics.GetMedian(),12:E5} | max {maxError,12:E5}{flag}");
        Console.WriteLine();
    }

    // ---------------------------------------------------------------------
    // 1. Metric data, coefficient storage and classification flags
    // ---------------------------------------------------------------------

    public void RunDataBenchmark() => RunSection(
        "Bivector Metric Data & Flags vs Witt (deviations + mismatches)",
        i => DataErrors(CanonicalSpace, CanonicalFrame, i),
        i => DataErrors(SylvesterSpace, IdentityFrame, i));

    /// <summary>
    /// Dimensions, tolerances, the exactly-skew storage of the coefficient matrix, the indexed enumeration,
    /// the sparse form, the simple-blade test, the norms and the determinant-type invariants. The Pfaffian of
    /// the transported coefficients carries the orientation factor det(H), because pf(Hᵀ·C·H) = det(H)·pf(C).
    /// </summary>
    private static double DataErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space, CoordinateFrame c, BivectorInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var w = inputs.A;
        var o = Transport(space, c, w);
        var err = 0.0;

        err += Mismatch(o.Dimensions == w.Dimensions);
        err += Mismatch(o.Grade == w.Grade);
        err += Mismatch(o.BaseSpace.Dimensions == w.BaseSpace.Dimensions);
        err += Mismatch(o.Tolerances.Zero == w.Tolerances.Zero);
        err += Mismatch(o.Tolerances.Geometric == w.Tolerances.Geometric);
        err += Mismatch(o.Tolerances.Equivalence == w.Tolerances.Equivalence);
        err += Mismatch(o.Tolerances.Rank == w.Tolerances.Rank);

        // The stored coefficient matrix is exactly skew, and a representation that shares the Witt
        // coordinates receives the same numbers bit for bit
        err += SkewStorageBitMismatches(o.CoefficientsMatrix);
        if (c.IsIdentity)
            err += BitMismatches(o.CoefficientsMatrix, w.CoefficientsMatrix);

        // EnumerateIndexed lists the strict upper triangle, which reconstructs the stored matrix bit for bit
        err += EnumerationBitMismatches(o);

        // The sparse skew form has the same shape and the same throwing behaviour
        err += Mismatch(o.AsSparseSkewSymmetric().Size == w.AsSparseSkewSymmetric().Size);
        err += ThrowAgreement(() => w.AsSparseSkewSymmetric(), () => o.AsSparseSkewSymmetric());
        err += ThrowAgreement(() => w.AsSparseSkewSymmetric(1e-14), () => o.AsSparseSkewSymmetric(1e-14));

        // The simple-blade test is metric-free, so the two representations must agree
        err += Mismatch(o.IsSimpleBlade() == w.IsSimpleBlade());
        err += Mismatch(
            o.IsSimpleBlade(new QuadraticBivectorBase.SimpleBladeWorkspace(o.Dimensions))
            == w.IsSimpleBlade(new QuadraticBivectorBase.SimpleBladeWorkspace(w.Dimensions)));

        // Norms and determinant-type invariants
        err += ScalarError(() => w.NormSquared(), () => o.NormSquared());
        err += ScalarError(() => w.Magnitude(), () => o.Magnitude());
        err += ScalarError(() => w.QuadBladeNormSquared(), () => o.QuadBladeNormSquared());
        err += PfaffianError(w, o, c.Orientation);
        err += DeterminantError(w, o);

        return err;
    }

    // ---------------------------------------------------------------------
    // 2. Scalar invariants, distances and the Killing form
    // ---------------------------------------------------------------------

    public void RunInvariantBenchmark() => RunSection(
        "Bivector Invariants & Distances vs Witt (relative deviations)",
        i => InvariantErrors(CanonicalSpace, CanonicalFrame, i),
        i => InvariantErrors(SylvesterSpace, IdentityFrame, i));

    /// <summary>
    /// The inner product on related and unrelated pairs, the metric distance, the Euclidean coefficient
    /// distance (invariant because the frame is orthogonal), and the Killing form. A bivector of the wrong
    /// dimension must be rejected by both representations.
    /// </summary>
    private static double InvariantErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space, CoordinateFrame c, BivectorInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var w = inputs.A; var o = Transport(space, c, w);
        var b = inputs.B; var ob = Transport(space, c, b);
        var sc = inputs.Scaled; var osc = Transport(space, c, sc);
        var foreign = inputs.Foreign;
        var err = 0.0;

        err += ScalarError(() => w.InnerProduct(b), () => o.InnerProduct(ob));
        err += ScalarError(() => w.InnerProduct(sc), () => o.InnerProduct(osc));
        err += ScalarError(() => w.MetricDistanceTo(b), () => o.MetricDistanceTo(ob));
        err += ScalarError(() => w.EuclideanDistanceTo(b), () => o.EuclideanDistanceTo(ob));
        err += ScalarError(() => w.GetDistanceTo(b), () => o.GetDistanceTo(ob));
        err += ScalarError(() => w.KillingForm(b), () => o.KillingForm(ob));

        // A bivector of the wrong dimension is rejected by both
        err += ThrowAgreement(() => w.EuclideanDistanceTo(foreign), () => o.EuclideanDistanceTo(foreign));

        return err;
    }

    // ---------------------------------------------------------------------
    // 3. Generator, 2-form, commutators and BCH algebra
    // ---------------------------------------------------------------------

    public void RunAlgebraBenchmark() => RunSection(
        "Bivector Generator, 2-Form & Lie Algebra vs Witt (coefficient deviations)",
        i => AlgebraErrors(CanonicalSpace, CanonicalFrame, i),
        i => AlgebraErrors(SylvesterSpace, IdentityFrame, i));

    /// <summary>
    /// The isometry generator L = C·M and the 2-form ω = M·C·M are transported by the frame congruence and
    /// compared in Witt coordinates, as are the commutator, the adjoint action and the BCH combination. The
    /// buffer form of the commutator is checked against the Witt result through the same transport.
    /// </summary>
    private static double AlgebraErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space, CoordinateFrame c, BivectorInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var w = inputs.A; var o = Transport(space, c, w);
        var b = inputs.B; var ob = Transport(space, c, b);
        var n = w.Dimensions;
        var err = 0.0;

        err += MatrixError(() => w.GetIsometryGeneratorMatrix(), () => o.GetIsometryGeneratorMatrix(), c, congruence: true);
        err += MatrixError(() => w.Get2FormMatrix(), () => o.Get2FormMatrix(), c, congruence: true);

        err += BivectorError(() => w.Commutator(b), () => o.Commutator(ob), c);
        err += BivectorError(() => w.AdjointAction(b), () => o.AdjointAction(ob), c);
        err += BivectorError(() => w.BchCombinator(b), () => o.BchCombinator(ob), c);
        err += BivectorError(
            () => w.BchCombinator(b, new QuadraticBivectorBase.BchWorkspace(n)),
            () => o.BchCombinator(ob, new QuadraticBivectorBase.BchWorkspace(n)),
            c);

        // The buffer form of the commutator writes the same coefficients
        var resultBuffer = new DenseMatrix(n, n);
        var tempBuffer = new DenseMatrix(n, n);
        o.Commutator(ob, resultBuffer, tempBuffer);
        err += RelativeDeviation(c.BivectorToWitt(resultBuffer), w.Commutator(b).CoefficientsMatrix);

        // Null operands are rejected by both
        err += ThrowAgreement(() => w.Commutator(null!), () => o.Commutator(null!));
        err += ThrowAgreement(() => w.BchCombinator(null!), () => o.BchCombinator(null!));

        return err;
    }

    // ---------------------------------------------------------------------
    // 4. Operators and named arithmetic
    // ---------------------------------------------------------------------

    public void RunArithmeticBenchmark() => RunSection(
        "Bivector Arithmetic & Operators vs Witt (coefficient deviations)",
        i => ArithmeticErrors(CanonicalSpace, CanonicalFrame, i, WittOperators, CanonicalOperators),
        i => ArithmeticErrors(SylvesterSpace, IdentityFrame, i, WittOperators, SylvesterOperators));

    /// <summary>
    /// Every operator overload, the normalisations and the in-place arithmetic members. The operators are
    /// called through delegates so the same code exercises the Witt reference and the other representation;
    /// the in-place members are applied to fresh copies and compared after the same mutation sequence.
    /// </summary>
    private static double ArithmeticErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space, CoordinateFrame c, BivectorInputs inputs,
        BivectorOperators<WittBivector> refOps, BivectorOperators<TBivector> ops)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var w = inputs.A; var o = Transport(space, c, w);
        var b = inputs.B; var ob = Transport(space, c, b);
        var s = inputs.Scalar;
        var err = 0.0;

        err += BivectorError(() => refOps.Add(w, b), () => ops.Add(o, ob), c);
        err += BivectorError(() => refOps.Subtract(w, b), () => ops.Subtract(o, ob), c);
        err += BivectorError(() => refOps.Multiply(w, s), () => ops.Multiply(o, s), c);
        err += BivectorError(() => refOps.ScalarMultiply(s, w), () => ops.ScalarMultiply(s, o), c);
        err += BivectorError(() => refOps.Divide(w, s), () => ops.Divide(o, s), c);

        err += BivectorError(() => w.Normalize(), () => o.Normalize(), c);

        // In-place arithmetic on fresh copies
        var wAdd = CopyWitt(w); var oAdd = Transport(space, c, w);
        wAdd.AddInPlace(b); oAdd.AddInPlace(ob);
        err += BivectorError(() => wAdd, () => oAdd, c);

        var wSubtract = CopyWitt(w); var oSubtract = Transport(space, c, w);
        wSubtract.SubtractInPlace(b); oSubtract.SubtractInPlace(ob);
        err += BivectorError(() => wSubtract, () => oSubtract, c);

        var wScale = CopyWitt(w); var oScale = Transport(space, c, w);
        wScale.ScaleInPlace(s); oScale.ScaleInPlace(s);
        err += BivectorError(() => wScale, () => oScale, c);

        var wNormalize = CopyWitt(w); var oNormalize = Transport(space, c, w);
        wNormalize.NormalizeInPlace(); oNormalize.NormalizeInPlace();
        err += BivectorError(() => wNormalize, () => oNormalize, c);

        // Invalid inputs are rejected by both
        err += ThrowAgreement(() => CopyWitt(w).ScaleInPlace(double.NaN), () => Transport(space, c, w).ScaleInPlace(double.NaN));
        err += ThrowAgreement(() => w.AddInPlace(null!), () => o.AddInPlace(null!));
        err += ThrowAgreement(() => w.SubtractInPlace(null!), () => o.SubtractInPlace(null!));

        return err;
    }

    // ---------------------------------------------------------------------
    // 5. Contractions, projections, solves, reflections and maps
    // ---------------------------------------------------------------------

    public void RunTransformBenchmark() => RunSection(
        "Bivector Contractions, Projections, Reflections & Maps vs Witt",
        i => TransformErrors(CanonicalSpace, CanonicalFrame, i),
        i => TransformErrors(SylvesterSpace, IdentityFrame, i));

    /// <summary>
    /// Generator actions and contractions (vector, buffer and span forms), projections, rejections and
    /// support solves in Witt coordinates, reflections in hyperplanes and through subspaces, and the matrix
    /// and similitude maps. The map matrix is transported as an operator; the reflection normal as a vector;
    /// the subspace basis through the frame with its weight. The buffer form of MapUsing is checked against
    /// the Witt result, and aliased buffers and wrong dimensions must be rejected.
    /// </summary>
    private static double TransformErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space, CoordinateFrame c, BivectorInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var w = inputs.A; var o = Transport(space, c, w);
        var b = inputs.B; var ob = Transport(space, c, b);
        var v = inputs.Vector; var ov = c.FromWitt(v);
        var nrm = inputs.Normal; var onrm = c.FromWitt(nrm);
        var y = inputs.Support; var oy = c.FromWitt(y);
        var map = inputs.Map; var omap = c.OperatorFromWitt(map);
        var sub = inputs.Subspace; var osub = TransportSubspace(space, c, sub);
        var n = w.Dimensions;
        var wRotor = w.Exp();
        var oRotor = o.Exp();
        var err = 0.0;

        // Generator actions and contractions
        err += VectorError(() => w.ApplyMatrix(v), () => o.ApplyMatrix(ov), c);
        err += VectorError(() => w.ApplyMatrix(v, new DenseVector(n)), () => o.ApplyMatrix(ov, new DenseVector(n)), c);
        err += VectorError(() => SpanApply(w, v), () => SpanApply(o, ov), c);
        err += VectorError(() => w.LeftContractionWithVector(v), () => o.LeftContractionWithVector(ov), c);
        err += VectorError(() => w.LeftContractionWithVector(v, new DenseVector(n)), () => o.LeftContractionWithVector(ov, new DenseVector(n)), c);
        err += VectorError(() => w.RightContractionWithVector(v), () => o.RightContractionWithVector(ov), c);
        err += VectorError(() => w.RightContractionWithVector(v, new DenseVector(n)), () => o.RightContractionWithVector(ov, new DenseVector(n)), c);

        // Projections, rejections and support solves
        err += VectorError(() => w.ProjectVector(v), () => o.ProjectVector(ov), c);
        err += VectorError(
            () => w.ProjectVector(v, new QuadraticBivectorBase.ProjectionWorkspace(n)),
            () => o.ProjectVector(ov, new QuadraticBivectorBase.ProjectionWorkspace(n)), c);
        err += VectorError(() => w.RejectionOfVector(v), () => o.RejectionOfVector(ov), c);
        err += VectorError(
            () => w.RejectionOfVector(v, new QuadraticBivectorBase.ProjectionWorkspace(n)),
            () => o.RejectionOfVector(ov, new QuadraticBivectorBase.ProjectionWorkspace(n)), c);
        err += VectorError(() => w.SolveSupport(y), () => o.SolveSupport(oy), c);
        err += VectorError(() => w.SolveSupport(y, new DenseVector(n)), () => o.SolveSupport(oy, new DenseVector(n)), c);

        // Reflections and maps
        err += BivectorError(() => w.ReflectInHyperplane(nrm), () => o.ReflectInHyperplane(onrm), c);
        err += BivectorError(() => w.ReflectInSubspace(sub), () => o.ReflectInSubspace(osub), c);
        err += BivectorError(() => w.MapUsing(map), () => o.MapUsing(omap), c);
        err += BivectorError(() => b.MapUsing(wRotor), () => ob.MapUsing(oRotor), c);

        // The buffer form of MapUsing writes the same coefficients
        var resultBuffer = new DenseMatrix(n, n);
        var tempBuffer = new DenseMatrix(n, n);
        o.MapUsing(oRotor, resultBuffer, tempBuffer);
        err += RelativeDeviation(c.BivectorToWitt(resultBuffer), w.MapUsing(wRotor).CoefficientsMatrix);

        // Aliased buffers are rejected by both
        err += ThrowAgreement(
            () => w.MapUsing(wRotor, resultBuffer, resultBuffer),
            () => o.MapUsing(oRotor, tempBuffer, tempBuffer));

        // Wrong dimensions are rejected by both
        var wrongSize = RealVector.Build.Dense(n + 1);
        err += ThrowAgreement(() => w.ApplyMatrix(wrongSize), () => o.ApplyMatrix(wrongSize));
        err += ThrowAgreement(() => w.ProjectVector(wrongSize), () => o.ProjectVector(wrongSize));
        err += ThrowAgreement(() => w.SolveSupport(wrongSize), () => o.SolveSupport(wrongSize));
        err += ThrowAgreement(() => w.ReflectInHyperplane(wrongSize), () => o.ReflectInHyperplane(wrongSize));

        return err;
    }

    // ---------------------------------------------------------------------
    // 6. Exponential actions and rotors
    // ---------------------------------------------------------------------

    public void RunExponentialBenchmark() => RunSection(
        "Bivector Exponential Actions & Rotors vs Witt",
        i => ExponentialErrors(CanonicalSpace, CanonicalFrame, i),
        i => ExponentialErrors(SylvesterSpace, IdentityFrame, i));

    /// <summary>
    /// exp(t·L)·v through the Taylor/Padé path (with and without a workspace, and with aliased input and
    /// output) and through the Arnoldi (Krylov) path. The Krylov basis of the transported generator is the
    /// transported Krylov basis, so both representations approximate the same geometric exponential and are
    /// compared in Witt coordinates. The rotor matrices exp(L), ExpAsMatrix and the Cayley transform are
    /// transported by the frame congruence. Non-finite exponents and invalid Krylov dimensions or workspaces
    /// must be rejected.
    /// </summary>
    private static double ExponentialErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space, CoordinateFrame c, BivectorInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var w = inputs.A; var o = Transport(space, c, w);
        var v = inputs.Vector; var ov = c.FromWitt(v);
        var t = inputs.Exponent;
        var m = inputs.KrylovDimension;
        var n = w.Dimensions;
        var err = 0.0;

        // exp(t·L)·v through the Taylor/Padé path, with and without a workspace, and with aliased buffers
        err += VectorError(() => TaylorApply(w, t, v), () => TaylorApply(o, t, ov), c);
        err += VectorError(() => TaylorApply(w, 0.0, v), () => TaylorApply(o, 0.0, ov), c);
        err += VectorError(() => ViaTaylor(w, v), () => ViaTaylor(o, ov), c);
        err += VectorError(() => AliasedApply(w, t, v), () => AliasedApply(o, t, ov), c);

        // exp(t·L)·v through the Arnoldi (Krylov) path
        err += VectorError(() => KrylovApply(w, t, v, m), () => KrylovApply(o, t, ov, m), c);

        // The rotor matrices
        err += MatrixError(() => w.ExpAsMatrix(), () => o.ExpAsMatrix(), c, congruence: true);
        err += MatrixError(() => w.Exp().GetSimilarityMatrix(), () => o.Exp().GetSimilarityMatrix(), c, congruence: true);
        err += MatrixError(() => w.GetCayleyTransformRotor(), () => o.GetCayleyTransformRotor(), c, congruence: true);

        // Non-finite exponents and invalid Krylov dimensions or workspaces are rejected by both
        var result = new DenseVector(n);
        err += ThrowAgreement(
            () => w.ApplyExponential(double.NaN, v, result),
            () => o.ApplyExponential(double.NaN, ov, result));
        err += ThrowAgreement(
            () => w.ApplyExponentialViaKrylov(v, double.NaN, m, new QuadraticBivectorBase.KrylovWorkspace(n, m)),
            () => o.ApplyExponentialViaKrylov(ov, double.NaN, m, new QuadraticBivectorBase.KrylovWorkspace(n, m)));
        err += ThrowAgreement(
            () => w.ApplyExponentialViaKrylov(v, t, 0, new QuadraticBivectorBase.KrylovWorkspace(n, 1)),
            () => o.ApplyExponentialViaKrylov(ov, t, 0, new QuadraticBivectorBase.KrylovWorkspace(n, 1)));
        err += ThrowAgreement(
            () => w.ApplyExponentialViaKrylov(v, t, Math.Min(n, 2), new QuadraticBivectorBase.KrylovWorkspace(n, 1)),
            () => o.ApplyExponentialViaKrylov(ov, t, Math.Min(n, 2), new QuadraticBivectorBase.KrylovWorkspace(n, 1)));

        return err;
    }

    // ---------------------------------------------------------------------
    // 7. Interpolation
    // ---------------------------------------------------------------------

    public void RunInterpolationBenchmark() => RunSection(
        "Bivector Interpolation (Slerp) vs Witt (coefficient deviations)",
        i => InterpolationErrors(CanonicalSpace, CanonicalFrame, i),
        i => InterpolationErrors(SylvesterSpace, IdentityFrame, i));

    /// <summary>
    /// Slerp between this bivector and another. The operands are down-scaled first, so that both the rotor
    /// path and the BCH fallback are well conditioned and the two representations pick the same path. The
    /// endpoints, the interior parameters, the explicit workspace and the rejection of a non-finite parameter
    /// are all covered.
    /// </summary>
    private static double InterpolationErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space, CoordinateFrame c, BivectorInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var w = inputs.A * 0.05;
        var b = inputs.B * 0.05;
        var o = Transport(space, c, w);
        var ob = Transport(space, c, b);
        var t = inputs.Interpolation;
        var n = w.Dimensions;
        var err = 0.0;

        err += BivectorError(() => w.Slerp(b, t), () => o.Slerp(ob, t), c);
        err += BivectorError(
            () => w.Slerp(b, t, new QuadraticBivectorBase.BchWorkspace(n)),
            () => o.Slerp(ob, t, new QuadraticBivectorBase.BchWorkspace(n)),
            c);

        // The endpoints are returned as copies
        err += BivectorError(() => w.Slerp(b, 0.0), () => o.Slerp(ob, 0.0), c);
        err += BivectorError(() => w.Slerp(b, 1.0), () => o.Slerp(ob, 1.0), c);
        err += BivectorError(() => w.Slerp(b, -0.5), () => o.Slerp(ob, -0.5), c);
        err += BivectorError(() => w.Slerp(b, 1.5), () => o.Slerp(ob, 1.5), c);

        // A non-finite parameter is rejected by both
        err += ThrowAgreement(() => w.Slerp(b, double.NaN), () => o.Slerp(ob, double.NaN));

        return err;
    }

    // ---------------------------------------------------------------------
    // 8. Blade decompositions and coordinate subspaces
    // ---------------------------------------------------------------------

    public void RunBladeBenchmark() => RunSection(
        "Bivector Blade Decompositions vs Witt (blade reconstructions)",
        i => BladeErrors(CanonicalSpace, CanonicalFrame, i),
        i => BladeErrors(SylvesterSpace, IdentityFrame, i));

    /// <summary>
    /// Every blade family (DecomposeToBlades, GetInvariantSubspaces, GetCommutingSubspaces and
    /// GetCanonicalSubspaces) is checked by reconstructing the coefficient matrix Σ wₖ·(u1ₖ∧u2ₖ) from the
    /// returned blades and transporting it back into Witt coordinates, because the decomposition algorithms
    /// may choose different planes in different coordinates. Every blade must be a 2-dimensional subspace,
    /// and the three blade families must agree in count on the same object.
    /// </summary>
    private static double BladeErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space, CoordinateFrame c, BivectorInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var w = inputs.A;
        var o = Transport(space, c, w);
        var err = 0.0;

        err += BladeReconstructionError(o, o.DecomposeToBlades(), c, w);
        err += BladeReconstructionError(o, o.GetInvariantSubspaces(), c, w);
        err += BladeReconstructionError(o, o.GetCommutingSubspaces(), c, w);
        err += BladeReconstructionError(o, o.GetCanonicalSubspaces(), c, w);

        // The three blade families agree in count on the same object
        var bladeCount = o.DecomposeToBlades().ToList().Count;
        err += Mismatch(bladeCount == o.GetInvariantSubspaces().ToList().Count);
        err += Mismatch(bladeCount == o.GetCommutingSubspaces().ToList().Count);

        return err;
    }

    // ---------------------------------------------------------------------
    // Shared drivers, input generation and transport
    // ---------------------------------------------------------------------

    /// <summary>Runs one section for both compared representations, with the same inputs for each trial.</summary>
    private void RunSection(string title, Func<BivectorInputs, double> canonical, Func<BivectorInputs, double> sylvester)
    {
        var statistics = new PerSpaceStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var inputs = DrawInputs(trial % 4);
                statistics["Canonical"].Add(canonical(inputs));
                statistics["Sylvester"].Add(sylvester(inputs));
            }
            catch
            {
                statistics.AddAll(10.0);
            }
        }

        PrintResults(title, statistics);
    }

    private BivectorInputs DrawInputs(int kind)
    {
        var n = Dimensions;
        WittBivector a;
        WittBivector b;

        switch (kind)
        {
            // Simple blades, so the simple paths of the projections and solves are exercised
            case 1:
                a = SimpleBlade(RandomScale());
                b = SimpleBlade(RandomScale());
                break;

            // The zero bivector, whose blades, solves and normalisation are all degenerate
            case 2:
                a = WittSpace.BivectorFromCoefficientsMatrix(new DenseMatrix(n, n));
                b = RandomBivector(1.0);
                break;

            // Small-norm bivectors, which keep the rotor and BCH paths of Slerp well conditioned
            case 3:
                a = RandomBivector(0.05);
                b = RandomBivector(0.05);
                break;

            default:
                a = RandomBivector(1.0);
                b = RandomBivector(1.0);
                break;
        }

        return new BivectorInputs(
            A: a,
            B: b,
            Scaled: a * 0.25,
            Foreign: ForeignBivector,
            Vector: _random.GetMathNetRealVector(n),
            Normal: _random.GetMathNetRealVector(n),
            Support: _random.GetMathNetRealVector(n),
            Map: _random.GetMathNetRealDenseMatrix(n, n),
            Subspace: RandomSubspace(),
            Scalar: RandomScale(),
            Interpolation: _random.NextDouble(),
            Exponent: 2.0 * _random.NextDouble() - 1.0,
            KrylovDimension: 1 + _random.Next(n));
    }

    private WittBivector RandomBivector(double scale)
    {
        var n = Dimensions;
        var coefficients = new DenseMatrix(n, n);

        for (var j = 1; j < n; j++)
        for (var i = 0; i < j; i++)
        {
            var value = scale * (2.0 * _random.NextDouble() - 1.0);
            coefficients[i, j] = value;
            coefficients[j, i] = -value;
        }

        return WittSpace.BivectorFromCoefficientsMatrix(coefficients);
    }

    /// <summary>A simple blade w·(u1 ∧ u2) with Euclidean-orthonormal directions and a random weight.</summary>
    private WittBivector SimpleBlade(double scale)
    {
        var q = _random.GetMathNetOrthogonalMatrix(Dimensions, 2);
        var coefficients = q.Column(0).OuterProduct(q.Column(1))
            .Subtract(q.Column(1).OuterProduct(q.Column(0)));

        coefficients.Multiply(scale, coefficients);
        return WittSpace.BivectorFromCoefficientsMatrix(coefficients);
    }

    /// <summary>A random subspace of grade 0…n, used as the reflection target of ReflectInSubspace.</summary>
    private WittSubspace RandomSubspace()
    {
        var k = _random.Next(Dimensions + 1);
        return k == 0
            ? WittSpace.Scalar(RandomScale())
            : WittSpace.Subspace(_random.GetMathNetOrthogonalMatrix(Dimensions, k), RandomScale(), assumeOrthonormal: true);
    }

    private double RandomScale()
        => (_random.Next(2) == 0 ? -1.0 : 1.0) * (0.5 + 1.5 * _random.NextDouble());

    private static WittBivector CopyWitt(WittBivector w)
        => w.BaseSpace.BivectorFromCoefficientsMatrix(w.CoefficientsMatrix);

    /// <summary>Transports a Witt bivector into another representation: the coefficient matrix through the
    /// frame congruence, into a bivector of the target space.</summary>
    private static TBivector Transport<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space, CoordinateFrame c, QuadraticBivectorBase source)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
        => space.BivectorFromCoefficientsMatrix(c.BivectorFromWitt(source.CoefficientsMatrix));

    /// <summary>Transports a Witt subspace into another representation: the basis through the frame, the
    /// weight unchanged, as in the subspace evaluator.</summary>
    private static TSubspace TransportSubspace<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space, CoordinateFrame c, QuadraticSubspaceBase source)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
        => source.SubspaceDimensions == 0
            ? space.Scalar(source.Weight)
            : space.Subspace(c.ColumnsFromWitt(source.GetBasisMatrix()), source.Weight, assumeOrthonormal: true);

    /// <summary>The span form of ApplyMatrix, which exercises the ReadOnlySpan/Span overload.</summary>
    private static RealVector SpanApply(QuadraticBivectorBase bivector, RealVector vector)
    {
        var output = new double[bivector.Dimensions];
        bivector.ApplyMatrix(vector.ToArray(), output);
        return RealVector.Build.Dense(output);
    }

    /// <summary>exp(t·L)·v through ApplyExponential, with a caller-supplied Taylor workspace.</summary>
    private static RealVector TaylorApply(QuadraticBivectorBase bivector, double t, RealVector vector)
    {
        var result = new DenseVector(bivector.Dimensions);
        bivector.ApplyExponential(t, vector, result, new QuadraticBivectorBase.TaylorWorkspace(bivector.Dimensions));
        return result;
    }

    /// <summary>exp(L)·v through ApplyExponentialViaTaylor.</summary>
    private static RealVector ViaTaylor(QuadraticBivectorBase bivector, RealVector vector)
    {
        var result = new DenseVector(bivector.Dimensions);
        bivector.ApplyExponentialViaTaylor(vector, result);
        return result;
    }

    /// <summary>exp(t·L)·v with the input vector aliased with the result buffer.</summary>
    private static RealVector AliasedApply(QuadraticBivectorBase bivector, double t, RealVector vector)
    {
        var result = DenseVector.OfVector(vector);
        bivector.ApplyExponential(t, result, result, null);
        return result;
    }

    /// <summary>exp(t·L)·v through ApplyExponentialViaKrylov, with a matching Krylov workspace.</summary>
    private static RealVector KrylovApply(QuadraticBivectorBase bivector, double t, RealVector vector, int krylovDimension)
        => bivector.ApplyExponentialViaKrylov(
            vector, t, krylovDimension,
            new QuadraticBivectorBase.KrylovWorkspace(bivector.Dimensions, krylovDimension));

    // ---------------------------------------------------------------------
    // Error functions
    // ---------------------------------------------------------------------

    /// <summary>Runs an action and reports whether it threw.</summary>
    private static (bool Threw, T Value) Attempt<T>(Func<T> f)
    {
        try
        {
            return (false, f());
        }
        catch (Exception)
        {
            return (true, default!);
        }
    }

    private static bool Threw(Action a)
    {
        try
        {
            a();
            return false;
        }
        catch (Exception)
        {
            return true;
        }
    }

    private static double Mismatch(bool same) => same ? 0.0 : 1.0;

    private static int SignCode(IntegerSign s) => s.IsZero ? 0 : s.IsPositive ? 1 : -1;

    /// <summary>Agreement of throwing behaviour: 0 when both throw or both return.</summary>
    private static double ThrowAgreement(Action witt, Action other)
        => Threw(witt) == Threw(other) ? 0.0 : 1.0;

    private static double ScalarError(Func<double> witt, Func<double> other)
    {
        var (wittThrew, expected) = Attempt(witt);
        var (otherThrew, actual) = Attempt(other);
        if (wittThrew || otherThrew)
            return wittThrew == otherThrew ? 0.0 : 1.0;

        if (expected == actual)
            return 0.0;
        if (double.IsNaN(expected) || double.IsNaN(actual))
            return 1.0;

        return Math.Abs(actual - expected) / Math.Max(1.0, Math.Abs(expected));
    }

    /// <summary>Vector error in Witt coordinates: the actual result is transported back through the frame
    /// before it is compared with the Witt result.</summary>
    private static double VectorError(Func<RealVector> witt, Func<RealVector> other, CoordinateFrame c)
    {
        var (wittThrew, expected) = Attempt(witt);
        var (otherThrew, actual) = Attempt(other);
        if (wittThrew || otherThrew)
            return wittThrew == otherThrew ? 0.0 : 1.0;

        return RelativeDeviation(c.ToWitt(actual), expected);
    }

    private static double MatrixError(
        Func<RealMatrix> witt, Func<RealMatrix> other, CoordinateFrame c, bool congruence)
    {
        var (wittThrew, expected) = Attempt(witt);
        var (otherThrew, actual) = Attempt(other);
        if (wittThrew || otherThrew)
            return wittThrew == otherThrew ? 0.0 : 1.0;

        var transported = congruence ? c.OperatorToWitt(actual) : c.ColumnsToWitt(actual);
        return RelativeDeviation(transported, expected);
    }

    /// <summary>
    /// Bivector error in Witt coordinates. The actual coefficients are transported back through the frame
    /// before they are compared with the Witt result, coefficient matrix against coefficient matrix.
    /// </summary>
    private static double BivectorError<TWitt, TOther>(Func<TWitt> witt, Func<TOther> other, CoordinateFrame c)
        where TWitt : QuadraticBivectorBase
        where TOther : QuadraticBivectorBase
    {
        var (wittThrew, expected) = Attempt(witt);
        var (otherThrew, actual) = Attempt(other);
        if (wittThrew || otherThrew)
            return wittThrew == otherThrew ? 0.0 : 1.0;

        return RelativeDeviation(c.BivectorToWitt(actual.CoefficientsMatrix), expected.CoefficientsMatrix);
    }

    /// <summary>The largest absolute entry of a matrix.</summary>
    private static double MaxAbs(RealMatrix matrix)
    {
        var max = 0.0;
        for (var j = 0; j < matrix.ColumnCount; j++)
        for (var i = 0; i < matrix.RowCount; i++)
            max = Math.Max(max, Math.Abs(matrix[i, j]));

        return max;
    }

    /// <summary>
    /// Reconstruction error of a blade family: the coefficient matrix Σ wₖ·(u1ₖ·u2ₖᵀ − u2ₖ·u1ₖᵀ) rebuilt from
    /// the returned blades, transported back into Witt coordinates and compared with the reference
    /// coefficients. Every blade must be a 2-dimensional subspace.
    /// </summary>
    private static double BladeReconstructionError(
        QuadraticBivectorBase actual,
        IEnumerable<QuadraticSubspaceBase> blades,
        CoordinateFrame c,
        QuadraticBivectorBase expected)
    {
        var n = actual.Dimensions;
        var reconstruction = new DenseMatrix(n, n);
        var gradeMismatches = 0.0;

        foreach (var blade in blades)
        {
            gradeMismatches += Mismatch(blade.SubspaceDimensions == 2);
            if (blade.SubspaceDimensions != 2)
                continue;

            var basis = blade.GetBasisMatrix();
            var plane = basis.Column(0).OuterProduct(basis.Column(1))
                .Subtract(basis.Column(1).OuterProduct(basis.Column(0)));
            plane.Multiply(blade.Weight, plane);
            reconstruction.Add(plane, reconstruction);
        }

        return gradeMismatches + RelativeDeviation(c.BivectorToWitt(reconstruction), expected.CoefficientsMatrix);
    }

    private static double RelativeDeviation(RealMatrix actual, RealMatrix expected)
        => (actual - expected).FrobeniusNorm() / Math.Max(1.0, expected.FrobeniusNorm());

    private static double RelativeDeviation(RealVector actual, RealVector expected)
        => (actual - expected).L2Norm() / Math.Max(1.0, expected.L2Norm());

    private static double BitMismatches(RealMatrix a, RealMatrix b)
    {
        if (a.RowCount != b.RowCount || a.ColumnCount != b.ColumnCount)
            return 1.0 + Math.Max(a.RowCount * a.ColumnCount, b.RowCount * b.ColumnCount);

        var mismatches = 0.0;
        for (var j = 0; j < a.ColumnCount; j++)
        for (var i = 0; i < a.RowCount; i++)
            if (a[i, j] != b[i, j]) mismatches += 1.0;

        return mismatches;
    }

    private void PrintResults(string testName, PerSpaceStatistics statistics)
    {
        Console.WriteLine($"\n[{SpaceName}] Dimension: {Dimensions}, [{testName}]");

        foreach (var name in new[] { "Canonical", "Sylvester" })
        {
            var stats = statistics[name];
            var maxError = stats.GetMax();
            var flag = maxError > DisplayTolerance ? "  [> display tolerance]" : string.Empty;

            Console.WriteLine(
                $"  {name,-9} | min {stats.GetMin(),12:E5} | median {stats.GetMedian(),12:E5} | max {maxError,12:E5} | outlier-ratio {stats.GetModifiedZScoreOutlierRatio(),9:E5}{flag}");
        }

        Console.WriteLine();
    }

    /// <summary>
    /// The coordinate correspondence between the Witt reference and one representation. ToWitt maps the
    /// representation's coordinates to Witt coordinates (H, or the identity). FromWitt is its inverse. Operators
    /// are transported by the congruence A ↦ H·A·Hᵀ, and vectors and frames by left multiplication. Bivector
    /// coefficient matrices, 2-forms and rotors transport by the same congruence, because the coefficient
    /// matrix is used bilinearly against the metric. Orientation is the determinant of H, which is the factor
    /// relating the two pseudoscalars and the two Pfaffians.
    /// </summary>
    private sealed class CoordinateFrame
    {
        private readonly RealMatrix? _toWitt;
        private readonly RealMatrix? _fromWitt;

        public CoordinateFrame(RealMatrix? hadamard)
        {
            _toWitt = hadamard;
            _fromWitt = hadamard?.Transpose();
            Orientation = hadamard is null ? 1.0 : (double)Math.Sign(hadamard.Determinant());
        }

        /// <summary>The frame of a representation that already uses Witt coordinates.</summary>
        public static CoordinateFrame Identity { get; } = new(null);

        /// <summary>True when the representation already uses Witt coordinates.</summary>
        public bool IsIdentity => _toWitt is null;

        /// <summary>det(H) for a Hadamard frame, 1 for the identity frame.</summary>
        public double Orientation { get; }

        public RealVector ToWitt(RealVector x) => _toWitt is null ? x : _toWitt * x;

        public RealVector FromWitt(RealVector x) => _fromWitt is null ? x : _fromWitt * x;

        public RealMatrix ColumnsToWitt(RealMatrix columns) => _toWitt is null ? columns : _toWitt * columns;

        public RealMatrix ColumnsFromWitt(RealMatrix columns) => _fromWitt is null ? columns : _fromWitt * columns;

        public RealMatrix OperatorToWitt(RealMatrix op) => _toWitt is null ? op : _toWitt * op * _fromWitt!;

        public RealMatrix OperatorFromWitt(RealMatrix op) => _fromWitt is null ? op : _fromWitt * op * _toWitt!;

        /// <summary>The coefficient matrix of the same bivector in Witt coordinates: H·C·Hᵀ.</summary>
        public RealMatrix BivectorToWitt(RealMatrix coefficients) => OperatorToWitt(coefficients);

        /// <summary>The coefficient matrix of the Witt bivector in this representation's coordinates: Hᵀ·C·H.</summary>
        public RealMatrix BivectorFromWitt(RealMatrix coefficients) => OperatorFromWitt(coefficients);
    }

    /// <summary>
    /// One <see cref="DataStatistics"/> per compared representation, so the error of each representation
    /// against the Witt class is measured and displayed separately.
    /// </summary>
    private sealed class PerSpaceStatistics(int capacity)
    {
        public Dictionary<string, DataStatistics> Items { get; }
            = new(StringComparer.Ordinal)
            {
                { "Canonical", new DataStatistics(capacity) },
                { "Sylvester", new DataStatistics(capacity) }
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
    
    
    // ---------------------------------------------------------------------
    // Shared driver
    // ---------------------------------------------------------------------

    /// <summary>
    /// Worst value of each check of the representation being evaluated, keyed by the source text of the Witt-side
    /// expression. Set by <see cref="RunRepresentation"/> and written by every comparison helper. Sections run one
    /// after another on one thread, so a single static field is enough.
    /// </summary>
    private static Dictionary<string, double>? _recorder;

    /// <summary>Sum of the values recorded during the current trial, used to name the unrecorded remainder.</summary>
    private static double _trialRecordedSum;

    /// <summary>
    /// Evaluates one representation for one trial with its own recorder. An exception that escapes every comparison
    /// helper scores 10 for this representation only and is recorded under its exception type. Error terms added
    /// directly by a section (the buffer comparisons through RelativeDeviation) are not named by a helper; when they
    /// exceed the tolerance they are recorded together as "(direct comparisons)".
    /// </summary>
    private static double RunRepresentation(
        Func<BivectorInputs, double> errors, BivectorInputs inputs, Dictionary<string, double> worst, double tolerance)
    {
        _recorder = worst;
        _trialRecordedSum = 0.0;
        try
        {
            var total = errors(inputs);
            var remainder = total - _trialRecordedSum;
            if (remainder > tolerance)
                Record("(direct comparisons)", remainder);

            return total;
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return Record($"(unguarded {e.GetType().Name})", 10.0);
        }
        finally
        {
            _recorder = null;
        }
    }

    /// <summary>Records the value of a check in the current recorder (worst value kept) and returns it.</summary>
    private static double Record(string check, double value)
    {
        if (_recorder is not null)
        {
            _recorder[check] = Math.Max(_recorder.GetValueOrDefault(check), value);
            _trialRecordedSum += value;
        }

        return value;
    }

    /// <summary>
    /// Runs the comparison part of a check. A comparison that throws (for example a shape mismatch in a matrix
    /// difference) scores 10 for this check only, and no longer aborts the whole trial. A NaN result also scores 10.
    /// </summary>
    private static double Guard(string check, Func<double> comparison)
    {
        double value;
        try
        {
            value = comparison();
            if (double.IsNaN(value))
                value = 10.0;
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            value = 10.0;
        }

        return Record(check, value);
    }

    /// <summary>Prints, for each representation, the checks whose worst value exceeds DisplayTolerance (at most 8).</summary>
    private void PrintFlaggedChecks(Dictionary<string, Dictionary<string, double>> worst)
    {
        foreach (var (name, checks) in worst)
        {
            var flagged = checks
                .Where(entry => entry.Value > DisplayTolerance)
                .OrderByDescending(entry => entry.Value)
                .Take(8)
                .ToList();

            if (flagged.Count == 0)
                continue;

            Console.WriteLine($"  {name} checks above display tolerance (worst over all trials):");
            foreach (var (check, value) in flagged)
                Console.WriteLine($"    {value,12:E5}  {check}");
            Console.WriteLine();
        }
    }


    // ---------------------------------------------------------------------
    // Error functions — replace the existing versions
    // ---------------------------------------------------------------------

    private static double Mismatch(bool same, [CallerArgumentExpression(nameof(same))] string check = "")
        => Record(check, same ? 0.0 : 1.0);

    /// <summary>Agreement of throwing behaviour: 0 when both throw or both return.</summary>
    private static double ThrowAgreement(
        Action witt, Action other, [CallerArgumentExpression(nameof(witt))] string check = "")
        => Guard(check, () => Threw(witt) == Threw(other) ? 0.0 : 1.0);

    private static double ScalarError(
        Func<double> witt, Func<double> other, [CallerArgumentExpression(nameof(witt))] string check = "")
    {
        var (wittThrew, expected) = Attempt(witt);
        var (otherThrew, actual) = Attempt(other);

        return Guard(check, () =>
        {
            if (wittThrew || otherThrew)
                return wittThrew == otherThrew ? 0.0 : 1.0;

            if (expected == actual)
                return 0.0;
            if (double.IsNaN(expected) || double.IsNaN(actual))
                return 1.0;

            return Math.Abs(actual - expected) / Math.Max(1.0, Math.Abs(expected));
        });
    }

    /// <summary>Vector error in Witt coordinates: the actual result is transported back through the frame
    /// before it is compared with the Witt result.</summary>
    private static double VectorError(
        Func<RealVector> witt, Func<RealVector> other, CoordinateFrame c,
        [CallerArgumentExpression(nameof(witt))] string check = "")
    {
        var (wittThrew, expected) = Attempt(witt);
        var (otherThrew, actual) = Attempt(other);

        return Guard(check, () =>
        {
            if (wittThrew || otherThrew)
                return wittThrew == otherThrew ? 0.0 : 1.0;

            return RelativeDeviation(c.ToWitt(actual), expected);
        });
    }

    private static double MatrixError(
        Func<RealMatrix> witt, Func<RealMatrix> other, CoordinateFrame c, bool congruence,
        [CallerArgumentExpression(nameof(witt))] string check = "")
    {
        var (wittThrew, expected) = Attempt(witt);
        var (otherThrew, actual) = Attempt(other);

        return Guard(check, () =>
        {
            if (wittThrew || otherThrew)
                return wittThrew == otherThrew ? 0.0 : 1.0;

            var transported = congruence ? c.OperatorToWitt(actual) : c.ColumnsToWitt(actual);
            return RelativeDeviation(transported, expected);
        });
    }

    /// <summary>
    /// Bivector error in Witt coordinates. The actual coefficients are transported back through the frame
    /// before they are compared with the Witt result, coefficient matrix against coefficient matrix.
    /// </summary>
    private static double BivectorError<TWitt, TOther>(
        Func<TWitt> witt, Func<TOther> other, CoordinateFrame c,
        [CallerArgumentExpression(nameof(witt))] string check = "")
        where TWitt : QuadraticBivectorBase
        where TOther : QuadraticBivectorBase
    {
        var (wittThrew, expected) = Attempt(witt);
        var (otherThrew, actual) = Attempt(other);

        return Guard(check, () =>
        {
            if (wittThrew || otherThrew)
                return wittThrew == otherThrew ? 0.0 : 1.0;

            return RelativeDeviation(c.BivectorToWitt(actual.CoefficientsMatrix), expected.CoefficientsMatrix);
        });
    }

    /// <summary>
    /// Pfaffian agreement: pf(Hᵀ·C·H) = det(H)·pf(C), so the transported Pfaffian carries the orientation det(H).
    /// The Pfaffian is compared as a scaled value pf/(‖C‖_F/√n)^(n/2), which lies in [−1, 1] because
    /// |pf(C)| ≤ (‖C‖_F/√n)^(n/2) (equality when all plane weights are equal). The deviation is therefore normwise
    /// relative. The old check compared log|pf| and the sign separately. For a simple blade with n ≥ 4 the Pfaffian
    /// is zero exactly, and the computed values are round-off: one coordinate system can return an exact zero
    /// (log|pf| = −∞) while the other returns 1e-17 (log|pf| ≈ −39), which scored ∞, and two round-off values have
    /// unrelated logarithms and signs. On the scaled value both are about 1e-16 and agree to round-off.
    /// </summary>
    private static double PfaffianError(QuadraticBivectorBase w, QuadraticBivectorBase o, double orientation)
        => Guard("Pfaffian (scaled by (‖C‖/√n)^(n/2))", () =>
        {
            var logScale = 0.5 * w.Dimensions * LogUnitScale(w);
            return ScaledInvariantError(w.Pfaffian(), o.Pfaffian(), Math.Sign(orientation), logScale);
        });

    /// <summary>
    /// Determinant agreement: det(Hᵀ·C·H) = det(C)·det(H)² = det(C), so the determinant is invariant. It is
    /// compared as det/(‖C‖_F/√n)^n, which lies in [−1, 1] because det(C) = pf(C)² for even n and det(C) = 0 for
    /// odd n. See <see cref="PfaffianError"/> for why the logarithm is not compared.
    /// </summary>
    private static double DeterminantError(QuadraticBivectorBase w, QuadraticBivectorBase o)
        => Guard("Determinant (scaled by (‖C‖/√n)^n)", () =>
        {
            var logScale = w.Dimensions * LogUnitScale(w);
            return ScaledInvariantError(w.Determinant(), o.Determinant(), 1, logScale);
        });

    /// <summary>ln(‖C‖_F/√n) of the reference bivector; −∞ for the zero bivector. The frame is orthogonal, so
    /// ‖C‖_F is the same in every representation.</summary>
    private static double LogUnitScale(QuadraticBivectorBase w)
        => Math.Log(w.CoefficientsMatrix.FrobeniusNorm() / Math.Sqrt(w.Dimensions));

    /// <summary>
    /// Absolute deviation of two log-sign invariants after scaling both by exp(−logScale). For the zero bivector
    /// (logScale = −∞) both must be exactly zero.
    /// </summary>
    private static double ScaledInvariantError(DeterminantData expected, DeterminantData actual, int orientation, double logScale)
    {
        if (double.IsNegativeInfinity(logScale))
            return SignCode(expected.Sign) == 0 && SignCode(actual.Sign) == 0 ? 0.0 : 1.0;

        var e = ScaledInvariant(expected, logScale);
        var a = orientation * ScaledInvariant(actual, logScale);

        if (e == a)
            return 0.0;
        if (!double.IsFinite(e) || !double.IsFinite(a))
            return 1.0;

        return Math.Abs(a - e);
    }

    /// <summary>sign·exp(log|value| − logScale), or 0 for a zero value.</summary>
    private static double ScaledInvariant(DeterminantData value, double logScale)
    {
        var sign = SignCode(value.Sign);
        return sign == 0 ? 0.0 : sign * Math.Exp(value.LogOfAbs - logScale);
    }

    /// <summary>
    /// The stored coefficient matrix must be exactly skew: a zero diagonal and Cⱼᵢ = −Cᵢⱼ bit for bit.
    /// </summary>
    private static double SkewStorageBitMismatches(RealMatrix coefficients)
    {
        var n = coefficients.RowCount;
        var mismatches = 0.0;

        for (var j = 0; j < n; j++)
        {
            if (coefficients[j, j] != 0.0)
                mismatches += 1.0;

            for (var i = 0; i < j; i++)
                if (coefficients[j, i] != -coefficients[i, j])
                    mismatches += 1.0;
        }

        return Record("exact skew storage of CoefficientsMatrix (bit mismatches)", mismatches);
    }

    /// <summary>
    /// Bit-level check that EnumerateIndexed lists every strictly upper-triangular entry of the stored
    /// coefficient matrix and nothing else.
    /// </summary>
    private static double EnumerationBitMismatches(QuadraticBivectorBase bivector)
        => Guard("EnumerateIndexed reconstruction (bit mismatches)", () =>
        {
            var reconstruction = new DenseMatrix(bivector.Dimensions, bivector.Dimensions);

            foreach (var (i, j, value) in bivector.EnumerateIndexed())
            {
                reconstruction[i, j] = value;
                reconstruction[j, i] = -value;
            }

            return BitMismatches(reconstruction, bivector.CoefficientsMatrix);
        });

    /// <summary>
    /// Reconstruction error of a blade family: the coefficient matrix Σ wₖ·(u1ₖ·u2ₖᵀ − u2ₖ·u1ₖᵀ) rebuilt from
    /// the returned blades, transported back into Witt coordinates and compared with the reference
    /// coefficients. Every blade must be a 2-dimensional subspace.
    /// </summary>
    private static double BladeReconstructionError(
        QuadraticBivectorBase actual,
        IEnumerable<QuadraticSubspaceBase> blades,
        CoordinateFrame c,
        QuadraticBivectorBase expected,
        [CallerArgumentExpression(nameof(blades))] string check = "")
        => Guard(check, () =>
        {
            var n = actual.Dimensions;
            var reconstruction = new DenseMatrix(n, n);
            var gradeMismatches = 0.0;

            foreach (var blade in blades)
            {
                if (blade.SubspaceDimensions != 2)
                {
                    gradeMismatches += 1.0;
                    continue;
                }

                var basis = blade.GetBasisMatrix();
                var plane = basis.Column(0).OuterProduct(basis.Column(1))
                    .Subtract(basis.Column(1).OuterProduct(basis.Column(0)));
                plane.Multiply(blade.Weight, plane);
                reconstruction.Add(plane, reconstruction);
            }

            return gradeMismatches + RelativeDeviation(c.BivectorToWitt(reconstruction), expected.CoefficientsMatrix);
        });
}
