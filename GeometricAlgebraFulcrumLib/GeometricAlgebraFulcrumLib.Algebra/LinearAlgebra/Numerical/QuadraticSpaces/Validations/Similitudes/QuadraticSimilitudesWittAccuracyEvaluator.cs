// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator

using System.Numerics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Similitudes;

using RealMatrix = Matrix<double>;
using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

/// <summary>
/// Cross-representation accuracy evaluator for similitudes (a scale times a product of reflections) in Witt layout.
/// WittSimilitude of WittQuadraticSpace(p, q) is the reference. CanonicalSimilitude and SylvesterSimilitude carry the
/// same maps in other coordinates. A similitude is transported by mapping its reflection normals through the frame
/// (Hᵀ·N for Canonical, N for Sylvester) and keeping its scale, because the reflection along a transported normal is
/// the transported reflection. Data results (stored normals, scales, counts, parity flags) are compared bit for bit on
/// the same numbers. Invariants (scales, reflection counts, classification flags, metric signatures) are compared
/// directly. Map results (mapped vectors and column matrices, isometry and similarity matrices, logarithms, bivector
/// coefficient matrices) are compared in Witt coordinates, matrices by the congruence A ↦ H·A·Hᵀ. Subspace results
/// (subspace images, reflection hyperplanes) are compared in Witt coordinates through Plücker coordinates; Hodge-type
/// results (the reflection hyperplanes) carry the pseudoscalar orientation det(H). Eigen-analysis results are compared
/// by matched eigenvalues, span residuals of matched eigenspaces and invariant planes, and eigen-equation residuals
/// against the Witt isometry matrix. The in-place and aliased map overloads are checked bit for bit against the
/// functional forms, and the similarity matrix is checked bit for bit against the map of the identity columns.
/// Errors: normwise relative deviations for geometric results (0 exactly when identical), bit mismatches for
/// index-defined results, and counts of disagreeing decisions. A thrown exception counts as a decision, so both
/// representations must throw or both must return. Every section keeps a separate DataStatistics for Canonical and
/// Sylvester and prints them side by side. A maximum error above DisplayTolerance is flagged.
/// Not covered: the Euclidean-only and Grassmann-only similitude API (EuclideanSimilitude.GetPrimaryRotationAngle and
/// the GrassmannSimilitude-specific members), which the Euclidean and Grassmann evaluators cover. CanonicalSimilitude,
/// SylvesterSimilitude and WittSimilitude add only the * and / operators over the shared implementation, and those are
/// exercised through delegates. The logarithm of a scaled rotation in an indefinite metric may not exist; both
/// representations must agree on existence, and the exponentiated logarithm is checked against the isometry.
/// </summary>
public class QuadraticSimilitudesWittAccuracyEvaluator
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
            new QuadraticSimilitudesWittAccuracyEvaluator(space, name, trials, seed).RunFullBenchmark();
    }

    public static void RunFullBenchmarks(int trials = 1000, int seed = 42, int minDimensions = 2, int maxDimensions = 12)
    {
        foreach (var (name, space) in GetSpaces(minDimensions, maxDimensions))
            new QuadraticSimilitudesWittAccuracyEvaluator(space, name, trials, seed).RunFullBenchmark();
    }

    private readonly Random _random;

    /// <summary>
    /// Cross-representation accuracy evaluator for similitudes of an indefinite, non-degenerate metric in Witt layout.
    /// </summary>
    public QuadraticSimilitudesWittAccuracyEvaluator(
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
    }

    public QuadraticSimilitudesWittAccuracyEvaluator(int positiveDimensions, int negativeDimensions, int trials = 1000, int seed = 42)
        : this(WittQuadraticSpace.Witt(positiveDimensions, negativeDimensions), $"Witt({positiveDimensions},{negativeDimensions})", trials, seed)
    {
    }

    public QuadraticSimilitudesWittAccuracyEvaluator(int dimensions, int trials = 1000, int seed = 42)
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

    private CoordinateFrame CanonicalFrame { get; }

    private static CoordinateFrame IdentityFrame => CoordinateFrame.Identity;

    /// <summary>Relative tolerance for matching eigenvalues of the isometry part across representations.</summary>
    private const double EigenMatchTolerance = 1e-6;

    /// <summary>
    /// Random inputs drawn once per trial, in Witt coordinates. The number of reflections of A cycles through 0…n+1,
    /// so the empty product (a pure scale), single reflections and redundant chains are all exercised. The rotor is a
    /// scaled rotation by construction, and the zero-scale similitude exercises the singular paths.
    /// </summary>
    private readonly record struct SimilitudeInputs(
        WittSimilitude A,
        WittSimilitude B,
        WittSimilitude Rotor,
        WittSimilitude ZeroScale,
        WittSubspace Subspace,
        WittSubspace InvariantSubspace,
        WittBivector Bivector,
        RealVector Ambient,
        RealVector Normal,
        RealVector? NullNormal,
        RealMatrix Columns,
        RealMatrix SameNumbersNormals,
        double Scale,
        int Index);

    /// <summary>
    /// Operator forms of one representation, passed as delegates so that the generic error functions can exercise the
    /// * and / operator overloads of the concrete similitude type.
    /// </summary>
    private sealed record SimilitudeOperators<T>(
        Func<T, T, T> Multiply,
        Func<T, T, T> Divide);

    private static readonly SimilitudeOperators<WittSimilitude> WittOperators = new(
        (x, y) => x * y, (x, y) => x / y);

    private static readonly SimilitudeOperators<CanonicalSimilitude> CanonicalOperators = new(
        (x, y) => x * y, (x, y) => x / y);

    private static readonly SimilitudeOperators<SylvesterSimilitude> SylvesterOperators = new(
        (x, y) => x * y, (x, y) => x / y);

    public void RunFullBenchmark()
    {
        Console.WriteLine($"--- Accuracy Benchmark: Witt Similitude Cross-Representation [{SpaceName}] (dim={Dimensions}, signature ({WittSpace.PositiveDimensions}, {WittSpace.NegativeDimensions}, 0)) over {Trials} trials ---");
        Console.WriteLine("    WittSimilitude (reference) vs CanonicalSimilitude / SylvesterSimilitude");
        Console.WriteLine();

        // 0. Witt construction, storage and validation
        RunWittLayoutBenchmark();
        // 1. Metric data and classification flags
        RunDataBenchmark();
        // 2. Vector and column maps, isometry and similarity matrices
        RunMapBenchmark();
        // 3. Group operations: composition, operators, inverse, conjugation
        RunGroupBenchmark();
        // 4. Subspace and bivector images, hyperplanes, invariance
        RunBladeBenchmark();
        // 5. Eigen-analysis of the isometry part
        RunEigenBenchmark();
        // 6. Logarithm of the isometry part
        RunLogarithmBenchmark();
        // 7. Index-defined results (bit mismatches on the same numbers)
        RunIndexBenchmark();
    }

    // ---------------------------------------------------------------------
    // 0. Witt construction, storage and validation
    // ---------------------------------------------------------------------

    /// <summary>
    /// Checks the Witt space's Similitude factory on its own line, because it has no representation to compare with.
    /// The stored normals, the scale, the counts and the parity flag must be exactly the constructor inputs, and
    /// invalid inputs (zero, NaN and null normals, wrong row counts, non-finite scales) must be rejected.
    /// </summary>
    public void RunWittLayoutBenchmark()
    {
        var statistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var inputs = DrawInputs(trial % (Dimensions + 2));
                var normals = inputs.A.GetReflectionVectorsMatrix();
                var scale = inputs.A.ScalingFactor;
                var err = 0.0;

                // The stored normals and the scale are exactly the constructor inputs
                err += BitMismatches(inputs.A.GetReflectionVectorsMatrix(), normals);
                for (var i = 0; i < inputs.A.Count; i++)
                {
                    err += BitMismatches(inputs.A.GetReflectionVector(i), normals.Column(i));
                    err += BitMismatches(inputs.A[i], normals.Column(i));
                }

                err += Mismatch(inputs.A.ScalingFactor == scale);
                err += Mismatch(inputs.A.Count == normals.ColumnCount);
                err += Mismatch(inputs.A.SpaceDimensions == normals.RowCount);
                err += Mismatch(inputs.A.IsProperRotation == (normals.ColumnCount % 2 == 0));

                // Invalid inputs are rejected
                err += Threw(() => WittSpace.Similitude(WithZeroColumn(normals), scale)) ? 0.0 : 1.0;
                err += Threw(() => WittSpace.Similitude(WithNaNColumn(normals), scale)) ? 0.0 : 1.0;
                err += Threw(() => WittSpace.Similitude(new DenseMatrix(Dimensions + 1, normals.ColumnCount), scale)) ? 0.0 : 1.0;
                err += Threw(() => WittSpace.Similitude(normals, double.NaN)) ? 0.0 : 1.0;
                err += Threw(() => WittSpace.Similitude(normals, double.PositiveInfinity)) ? 0.0 : 1.0;
                if (inputs.NullNormal is { } nullNormal)
                    err += Threw(() => WittSpace.Similitude(ColumnMatrix(nullNormal), 1.0)) ? 0.0 : 1.0;

                statistics.Add(err);
            }
            catch
            {
                statistics.Add(10.0);
            }
        }

        var maxError = statistics.GetMax();
        var flag = maxError > DisplayTolerance ? "  [> display tolerance]" : string.Empty;
        Console.WriteLine($"\n[{SpaceName}] Dimension: {Dimensions}, [Witt Similitude Construction & Validation (bit mismatches)]");
        Console.WriteLine(
            $"  {"Witt ref",-9} | min {statistics.GetMin(),12:E5} | median {statistics.GetMedian(),12:E5} | max {maxError,12:E5}{flag}");
        Console.WriteLine();
    }

    // ---------------------------------------------------------------------
    // 1. Metric data and classification flags
    // ---------------------------------------------------------------------

    public void RunDataBenchmark() => RunSection(
        "Similitude Data & Flags vs Witt (deviations + mismatches)",
        i => DataErrors(CanonicalSpace, CanonicalFrame, i),
        i => DataErrors(SylvesterSpace, IdentityFrame, i));

    /// <summary>
    /// Dimensions, counts, the scale, the tolerances and the metric classification of the base space, the stored
    /// normals (transported back through the frame), and the classification decisions that depend on the metric:
    /// the identity component, the scaled-rotation and rotation tests, and the existence of a bivector logarithm.
    /// </summary>
    private static double DataErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space, CoordinateFrame c, SimilitudeInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var w = inputs.A;
        var o = TransportSimilitude(space, c, w);
        var err = 0.0;

        err += Mismatch(o.BaseSpace.Dimensions == w.BaseSpace.Dimensions);
        err += Mismatch(o.BaseSpace.IsEuclidean == w.BaseSpace.IsEuclidean);
        err += Mismatch(o.BaseSpace.IsPositiveDefinite == w.BaseSpace.IsPositiveDefinite);
        err += Mismatch(o.BaseSpace.IsNegativeDefinite == w.BaseSpace.IsNegativeDefinite);
        err += Mismatch(o.SpaceDimensions == w.SpaceDimensions);
        err += Mismatch(o.Count == w.Count);
        err += Mismatch(o.ScalingFactor == w.ScalingFactor);
        err += Mismatch(o.IsProperRotation == w.IsProperRotation);
        err += Mismatch(o.Tolerances.Zero == w.Tolerances.Zero);
        err += Mismatch(o.Tolerances.Geometric == w.Tolerances.Geometric);
        err += Mismatch(o.Tolerances.Equivalence == w.Tolerances.Equivalence);
        err += Mismatch(o.Tolerances.Rank == w.Tolerances.Rank);

        // The stored normals, both through the copy accessors and through the enumerator
        err += MatrixError(() => w.GetReflectionVectorsMatrix(), () => o.GetReflectionVectorsMatrix(), c, congruence: false);
        err += MatrixError(() => EnumeratedColumns(w), () => EnumeratedColumns(o), c, congruence: false);
        for (var i = 0; i < w.Count; i++)
        {
            err += VectorError(() => w.GetReflectionVector(i), () => o.GetReflectionVector(i), c);
            err += VectorError(() => w[i], () => o[i], c);
        }

        // Classification decisions, which depend on the signs of the squared norms of the normals
        err += DecisionError(() => w.IsInIdentityComponent(), () => o.IsInIdentityComponent());
        err += DecisionError(() => w.IsScaledRotation(), () => o.IsScaledRotation());
        err += DecisionError(() => w.IsRotation(), () => o.IsRotation());
        err += DecisionError(() => w.HasBivectorLogarithm(), () => o.HasBivectorLogarithm());

        return err;
    }

    // ---------------------------------------------------------------------
    // 2. Vector and column maps, isometry and similarity matrices
    // ---------------------------------------------------------------------

    public void RunMapBenchmark() => RunSection(
        "Similitude Maps, Isometry & Similarity Matrices vs Witt (relative deviations)",
        i => MapErrors(CanonicalSpace, CanonicalFrame, i),
        i => MapErrors(SylvesterSpace, IdentityFrame, i));

    /// <summary>
    /// The vector and column maps are compared in Witt coordinates (columns are vectors, not operators). The isometry
    /// and similarity matrices are operators, so they are transported by the congruence. The in-place and aliased
    /// overloads run the same kernel as the functional forms on the same numbers, so they must agree bit for bit, and
    /// the similarity matrix must equal the map of the identity columns with the own scale, bit for bit.
    /// </summary>
    private static double MapErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space, CoordinateFrame c, SimilitudeInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var w = inputs.A;
        var o = TransportSimilitude(space, c, w);
        var v = inputs.Ambient;
        var ov = c.FromWitt(v);
        var x = inputs.Columns;
        var ox = c.ColumnsFromWitt(x);
        var n = w.SpaceDimensions;
        var err = 0.0;

        // Vector and column maps, compared in Witt coordinates
        err += VectorError(() => w.MapVector(v), () => o.MapVector(ov), c);
        err += MatrixError(() => w.MapColumnVectors(x), () => o.MapColumnVectors(ox), c, congruence: false);

        // The in-place and aliased forms are bit-identical to the functional forms on the same numbers
        err += InPlaceVectorBits(w, v);
        err += InPlaceVectorBits(o, ov);
        err += InPlaceMatrixBits(w, x);
        err += InPlaceMatrixBits(o, ox);

        // The isometry part is an operator, and so is the full similarity matrix
        err += MatrixError(w.GetIsometryMatrix, () => o.GetIsometryMatrix(), c, congruence: true);
        err += MatrixError(w.GetSimilarityMatrix, () => o.GetSimilarityMatrix(), c, congruence: true);

        // Self-consistency of the matrix forms, per representation
        err += SimilaritySelfBits<WittQuadraticSpace, WittSubspace, WittBivector, WittSimilitude>(w);
        err += SimilaritySelfBits<TSpace, TSubspace, TBivector, TSimilitude>(o);

        // Wrong dimensions are rejected identically
        var wrongVector = RealVector.Build.Dense(n + 1);
        var wrongMatrix = new DenseMatrix(n + 1, 2);
        err += ThrowAgreement(() => w.MapVector(wrongVector, wrongVector), () => o.MapVector(wrongVector, wrongVector));
        err += ThrowAgreement(() => w.MapColumnVectors(wrongMatrix, wrongMatrix), () => o.MapColumnVectors(wrongMatrix, wrongMatrix));

        return err;
    }

    // ---------------------------------------------------------------------
    // 3. Group operations
    // ---------------------------------------------------------------------

    public void RunGroupBenchmark() => RunSection(
        "Similitude Group Operations vs Witt (normals + scale)",
        i => GroupErrors(CanonicalSpace, CanonicalFrame, i, WittOperators, CanonicalOperators),
        i => GroupErrors(SylvesterSpace, IdentityFrame, i, WittOperators, SylvesterOperators));

    /// <summary>
    /// Composition (named and through the * and / operators), the inverse, rescaling, normalisation of the normals,
    /// and the conjugations by a hyperplane reflection, by a subspace reflection and by another similitude. The
    /// results are compared by their normals and scale after transport. The inverse is additionally checked against
    /// the identity map, and the singular and invalid inputs (zero scales, null normals) must be rejected identically.
    /// </summary>
    private double GroupErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space, CoordinateFrame c, SimilitudeInputs inputs,
        SimilitudeOperators<WittSimilitude> refOps, SimilitudeOperators<TSimilitude> ops)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var w = inputs.A; var o = TransportSimilitude(space, c, w);
        var b = inputs.B; var ob = TransportSimilitude(space, c, b);
        var zero = inputs.ZeroScale; var ozero = TransportSimilitude(space, c, zero);
        var sub = inputs.Subspace; var osub = TransportSubspace(space, c, sub);
        var m = inputs.Normal; var om = c.FromWitt(m);
        var s = inputs.Scale;
        var n = w.SpaceDimensions;
        var err = 0.0;

        // Composition, and the operator forms exercised through delegates
        err += SimilitudeError(() => w.Compose(b), () => o.Compose(ob), c);
        err += SimilitudeError(() => refOps.Multiply(w, b), () => ops.Multiply(o, ob), c);
        err += SimilitudeError(() => refOps.Divide(w, b), () => ops.Divide(o, ob), c);

        // Inverse, rescaling and normalisation of the normals
        err += SimilitudeError(w.GetInverse, () => o.GetInverse(), c);
        err += SimilitudeError(() => w.WithScalingFactor(s), () => o.WithScalingFactor(s), c);
        err += SimilitudeError(w.NormalizeReflections, () => o.NormalizeReflections(), c);

        // The inverse composes back to the identity map on the isometry part (per representation)
        err += IdentityMapError(() => w.Compose(w.GetInverse()).GetIsometryMatrix());
        err += IdentityMapError(() => o.Compose(o.GetInverse()).GetIsometryMatrix());

        // Conjugations
        err += SimilitudeError(() => w.ReflectInHyperplane(m), () => o.ReflectInHyperplane(om), c);
        err += SimilitudeError(() => w.ReflectInSubspace(sub), () => o.ReflectInSubspace(osub), c);
        err += SimilitudeError(() => w.MapSimilitude(b), () => o.MapSimilitude(ob), c);

        // Reflecting in the zero and the whole subspace returns the similitude unchanged
        var whole = WittSpace.Subspace(DenseMatrix.CreateIdentity(n), 1.0, assumeOrthonormal: true);
        var owhole = space.Subspace(DenseMatrix.CreateIdentity(n), 1.0, assumeOrthonormal: true);
        err += SimilitudeError(
            () => w.ReflectInSubspace(WittSpace.Scalar(1.0)),
            () => o.ReflectInSubspace(space.Scalar(1.0)), c);
        err += SimilitudeError(() => w.ReflectInSubspace(whole), () => o.ReflectInSubspace(owhole), c);

        // Singular and invalid inputs are rejected identically
        err += ThrowAgreement(() => zero.GetInverse(), () => ozero.GetInverse());
        err += ThrowAgreement(() => refOps.Divide(w, zero), () => ops.Divide(o, ozero));
        err += ThrowAgreement(() => zero.MapSimilitude(b), () => ozero.MapSimilitude(ob));
        if (inputs.NullNormal is { } nullNormal)
            err += ThrowAgreement(
                () => w.ReflectInHyperplane(nullNormal),
                () => o.ReflectInHyperplane(c.FromWitt(nullNormal)));

        return err;
    }

    // ---------------------------------------------------------------------
    // 4. Subspace and bivector images, hyperplanes, invariance
    // ---------------------------------------------------------------------

    public void RunBladeBenchmark() => RunSection(
        "Subspace & Bivector Images, Hyperplanes, Invariance vs Witt",
        i => BladeErrors(CanonicalSpace, CanonicalFrame, i),
        i => BladeErrors(SylvesterSpace, IdentityFrame, i));

    /// <summary>
    /// Subspace images are blades and are compared through Plücker coordinates with no orientation factor, because a
    /// linear image involves no pseudoscalar. A zero scale sends every nonempty blade to the zero blade on both sides.
    /// Bivector images are compared by their coefficient matrices, which transport by the congruence like operators.
    /// The reflection hyperplanes are Hodge-type results and carry the pseudoscalar orientation det(H). The invariance
    /// decisions cover a generic blade, an eigenspace of the isometry (invariant by construction) and the two trivial
    /// subspaces.
    /// </summary>
    private double BladeErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space, CoordinateFrame c, SimilitudeInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var w = inputs.A; var o = TransportSimilitude(space, c, w);
        var zero = inputs.ZeroScale; var ozero = TransportSimilitude(space, c, zero);
        var sub = inputs.Subspace; var osub = TransportSubspace(space, c, sub);
        var inv = inputs.InvariantSubspace; var oinv = TransportSubspace(space, c, inv);
        var bw = inputs.Bivector;
        var bo = space.BivectorFromCoefficientsMatrix(DenseMatrix.OfMatrix(c.OperatorFromWitt(bw.CoefficientsMatrix)));
        var n = w.SpaceDimensions;
        var d = c.Orientation;
        var err = 0.0;

        // Images of subspaces; a zero scale sends every nonempty blade to the zero blade
        err += SubspaceError(() => w.MapSubspace(sub), () => o.MapSubspace(osub), c);
        err += SubspaceError(() => zero.MapSubspace(sub), () => ozero.MapSubspace(osub), c);

        // Images of bivectors, compared by their coefficient matrices as operators
        err += MatrixError(
            () => w.MapBivector(bw).CoefficientsMatrix,
            () => o.MapBivector(bo).CoefficientsMatrix,
            c, congruence: true);

        // Reflection hyperplanes carry the pseudoscalar orientation det(H) of the frame
        if (w.Count > 0)
        {
            var i = Math.Min(inputs.Index, w.Count - 1);
            err += SubspaceError(() => w.GetReflectionHyperplane(i), () => o.GetReflectionHyperplane(i), c, d);
            err += SubspaceListError(() => w.GetReflectionHyperplanes(), () => o.GetReflectionHyperplanes(), c, d);
        }

        // Invariance decisions: a generic blade is not invariant, an eigenspace and the trivial subspaces are
        var whole = WittSpace.Subspace(DenseMatrix.CreateIdentity(n), 1.0, assumeOrthonormal: true);
        var owhole = space.Subspace(DenseMatrix.CreateIdentity(n), 1.0, assumeOrthonormal: true);
        err += DecisionError(() => w.IsInvariantSubspace(sub), () => o.IsInvariantSubspace(osub));
        err += DecisionError(() => w.IsInvariantSubspace(inv), () => o.IsInvariantSubspace(oinv));
        err += DecisionError(() => w.IsInvariantSubspace(whole), () => o.IsInvariantSubspace(owhole));
        err += DecisionError(
            () => w.IsInvariantSubspace(WittSpace.Scalar(1.0)),
            () => o.IsInvariantSubspace(space.Scalar(1.0)));

        return err;
    }

    // ---------------------------------------------------------------------
    // 5. Eigen-analysis of the isometry part
    // ---------------------------------------------------------------------

    public void RunEigenBenchmark() => RunSection(
        "Eigen-Analysis of the Isometry Part vs Witt",
        i => EigenErrors(CanonicalSpace, CanonicalFrame, i),
        i => EigenErrors(SylvesterSpace, IdentityFrame, i));

    // ---------------------------------------------------------------------
    // 6. Logarithm of the isometry part
    // ---------------------------------------------------------------------

    public void RunLogarithmBenchmark() => RunSection(
        "Logarithm of the Isometry Part vs Witt",
        i => LogarithmErrors(CanonicalSpace, CanonicalFrame, i),
        i => LogarithmErrors(SylvesterSpace, IdentityFrame, i));

    /// <summary>
    /// A similitude that is not a scaled rotation has no real logarithm, and both representations must agree on the
    /// decision and on the throw. The rotor input is a scaled rotation by construction (a positive scale and an even
    /// number of reflections with an even number of negative-norm normals), so its logarithm matrix and logarithm
    /// bivector are compared after operator transport. In an indefinite metric the logarithm of a given scaled
    /// rotation may still fail to exist; both representations must agree, and when it exists, exponentiating it
    /// through the space must return the isometry part.
    /// </summary>
    private static double LogarithmErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space, CoordinateFrame c, SimilitudeInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var w = inputs.A; var o = TransportSimilitude(space, c, w);
        var rotor = inputs.Rotor; var orotor = TransportSimilitude(space, c, rotor);
        var err = 0.0;

        // Agreement on the existence of the logarithm for the arbitrary input
        err += DecisionError(() => w.IsScaledRotation(), () => o.IsScaledRotation());
        err += DecisionError(() => w.HasBivectorLogarithm(), () => o.HasBivectorLogarithm());
        err += ThrowAgreement(() => w.GetLogarithmMatrix(), () => o.GetLogarithmMatrix());
        err += ThrowAgreement(() => w.GetLogarithmBivector(), () => o.GetLogarithmBivector());

        // The logarithm matrix and the logarithm bivector of the rotor, transported as operators
        err += MatrixError(rotor.GetLogarithmMatrix, orotor.GetLogarithmMatrix, c, congruence: true);
        err += MatrixError(
            () => rotor.GetLogarithmBivector().CoefficientsMatrix,
            () => orotor.GetLogarithmBivector().CoefficientsMatrix,
            c, congruence: true);

        // Exponentiating the logarithm through the space returns the isometry, in both representations
        err += ExpBackError<WittQuadraticSpace, WittSubspace, WittBivector, WittSimilitude>(rotor.BaseSpace, rotor);
        err += ExpBackError<TSpace, TSubspace, TBivector, TSimilitude>((TSpace)space, orotor);

        return err;
    }

    // ---------------------------------------------------------------------
    // 7. Index-defined results
    // ---------------------------------------------------------------------

    public void RunIndexBenchmark() => RunSection(
        "Index-Defined Results vs Witt (bit mismatches, same numbers)",
        i => IndexErrors(CanonicalSpace, i),
        i => IndexErrors(SylvesterSpace, i));

    /// <summary>
    /// The representation receives the same numbers as the Witt reference (no frame), so the stored data must be
    /// bit-identical: the normal matrix, the individual normals through the copy accessor and the indexer, the
    /// enumerator, the scale, the counts and the parity flag. The maps themselves differ, because the two metrics
    /// interpret the same numbers differently, so they are not compared here. The normals are drawn so that they are
    /// non-null under both the Witt and the canonical reading of the numbers.
    /// </summary>
    private double IndexErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space, SimilitudeInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var numbers = inputs.SameNumbersNormals;
        var scale = inputs.A.ScalingFactor;
        var w = WittSpace.Similitude(numbers, scale);
        var o = space.Similitude(numbers, scale);
        var err = 0.0;

        err += BitMismatches(o.GetReflectionVectorsMatrix(), w.GetReflectionVectorsMatrix());
        for (var i = 0; i < w.Count; i++)
        {
            err += BitMismatches(o.GetReflectionVector(i), w.GetReflectionVector(i));
            err += BitMismatches(o[i], w[i]);
        }

        err += VectorListBits(o, w);
        err += Mismatch(o.Count == w.Count);
        err += Mismatch(o.SpaceDimensions == w.SpaceDimensions);
        err += Mismatch(o.ScalingFactor == w.ScalingFactor);
        err += Mismatch(o.IsProperRotation == w.IsProperRotation);

        return err;
    }

    // ---------------------------------------------------------------------
    // Shared drivers, input generation and transport
    // ---------------------------------------------------------------------

    private SimilitudeInputs DrawInputs(int reflectionsCount)
    {
        var n = Dimensions;
        var a = RandomSimilitude(reflectionsCount, RandomScale());

        return new SimilitudeInputs(
            A: a,
            B: RandomSimilitude(_random.Next(n + 2), RandomScale()),
            Rotor: RandomRotor(2 * _random.Next(n / 2 + 1), 0.5 + 1.5 * _random.NextDouble()),
            ZeroScale: WittSpace.Similitude(a.GetReflectionVectorsMatrix(), 0.0),
            Subspace: RandomBlade(_random.Next(n + 1), RandomScale()),
            InvariantSubspace: InvariantSubspaceOf(a),
            Bivector: WittSpace.BivectorFromCoefficientsMatrix(RandomSkewMatrix()),
            Ambient: _random.GetMathNetRealVector(n),
            Normal: NonNullColumn().Vector,
            NullNormal: NullNormalVector(),
            Columns: _random.GetMathNetRealDenseMatrix(n, Math.Min(n, 3)),
            SameNumbersNormals: SameNumbersNormals(_random.Next(n + 2)),
            Scale: RandomScale(),
            Index: _random.Next(Math.Max(1, a.Count)));
    }

    private WittSimilitude RandomSimilitude(int reflectionsCount, double scale)
    {
        var normals = new DenseMatrix(Dimensions, reflectionsCount);
        for (var i = 0; i < reflectionsCount; i++)
            normals.SetColumn(i, NonNullColumn().Vector);

        return WittSpace.Similitude(normals, scale);
    }

    /// <summary>
    /// A similitude whose isometry part lies in the identity component: an even number of reflections grouped into
    /// same-sign pairs, so the number of negative-norm normals is even as well, with a positive scale.
    /// </summary>
    private WittSimilitude RandomRotor(int reflectionsCount, double scale)
    {
        var normals = new DenseMatrix(Dimensions, reflectionsCount);
        var column = 0;
        for (var pair = 0; pair < reflectionsCount / 2; pair++)
        {
            var negative = _random.Next(2) == 1;
            normals.SetColumn(column++, NonNullColumnOfSign(negative).Vector);
            normals.SetColumn(column++, NonNullColumnOfSign(negative).Vector);
        }

        return WittSpace.Similitude(normals, scale);
    }

    private double RandomScale()
        => (_random.Next(2) == 0 ? -1.0 : 1.0) * (0.5 + 1.5 * _random.NextDouble());

    /// <summary>An exactly skew-symmetric random matrix, as the coefficients of a bivector.</summary>
    private DenseMatrix RandomSkewMatrix()
    {
        var m = _random.GetMathNetRealDenseMatrix(Dimensions, Dimensions);
        return DenseMatrix.OfMatrix(m - m.Transpose());
    }

    /// <summary>A non-null column whose squared norm has the requested sign, when the signature provides one.</summary>
    private (RealVector Vector, double NormSq) NonNullColumnOfSign(bool negative)
    {
        for (var attempt = 0; attempt < 1000; attempt++)
        {
            var column = NonNullColumn();
            if (negative == (column.NormSq < 0.0))
                return column;
        }

        return NonNullColumn();
    }

    /// <summary>The squared norm ⟨v, v⟩ under the Witt metric, or NaN when it cannot be computed.</summary>
    private double WittNormSq(RealVector vector)
    {
        try
        {
            return WittSpace.Subspace(ColumnMatrix(vector), 1.0, assumeOrthonormal: false)
                .WeightedMetricGramMatrix[0, 0];
        }
        catch
        {
            return double.NaN;
        }
    }

    /// <summary>The squared norm ⟨v, v⟩ when the same numbers are read in canonical coordinates, or NaN.</summary>
    private double CanonicalNormSq(RealVector vector)
    {
        try
        {
            return CanonicalSpace.Subspace(ColumnMatrix(vector), 1.0, assumeOrthonormal: false)
                .WeightedMetricGramMatrix[0, 0];
        }
        catch
        {
            return double.NaN;
        }
    }

    /// <summary>
    /// A null vector of the Witt metric, built from two vectors v₁, v₂ of opposite-sign squared norms as
    /// u = v₁ + t·v₂, where t is a root of q₁ + 2tc + t²q₂ = 0. The cross term c = ⟨v₁, v₂⟩ is obtained by
    /// polarisation, c = ½(q(v₁ + v₂) − q₁ − q₂). The result is null when the metric is definite and indefinite
    /// metrics get a genuinely null direction.
    /// </summary>
    private RealVector? NullNormalVector()
    {
        var (v1, q1) = NonNullColumnOfSign(false);
        var (v2, q2) = NonNullColumnOfSign(true);
        if (q1 * q2 >= 0.0)
            return null;

        var c = 0.5 * (WittNormSq(v1 + v2) - q1 - q2);
        var discriminant = c * c - q1 * q2;
        if (!(discriminant > 0.0))
            return null;

        var root = Math.Sqrt(discriminant);
        var u1 = v1 + ((-c + root) / q2) * v2;
        var u2 = v1 + ((-c - root) / q2) * v2;
        var u = Math.Abs(WittNormSq(u1)) <= Math.Abs(WittNormSq(u2)) ? u1 : u2;

        var normSq = WittNormSq(u);
        var euclidean = u.L2Norm() * u.L2Norm();
        return double.IsFinite(normSq) && Math.Abs(normSq) <= 1e-8 * euclidean ? u : null;
    }

    /// <summary>
    /// Normals that are non-null under both the Witt and the canonical reading of the same numbers, so that the
    /// same-numbers comparison can construct the similitude in every representation.
    /// </summary>
    private RealMatrix SameNumbersNormals(int reflectionsCount)
    {
        var normals = new DenseMatrix(Dimensions, reflectionsCount);
        for (var i = 0; i < reflectionsCount; i++)
        {
            var column = _random.GetMathNetRealVector(Dimensions);
            var euclidean = column.L2Norm() * column.L2Norm();
            if (Math.Abs(WittNormSq(column)) < 1e-6 * euclidean ||
                Math.Abs(CanonicalNormSq(column)) < 1e-6 * euclidean)
            {
                i--;
                continue;
            }

            normals.SetColumn(i, column);
        }

        return normals;
    }

    /// <summary>An invariant subspace of the isometry part: the first eigenspace, or the whole space as a fallback.</summary>
    private WittSubspace InvariantSubspaceOf(WittSimilitude similitude)
    {
        try
        {
            foreach (var subspace in similitude.GetStandardEigenspaces().Values)
                if (subspace.SubspaceDimensions > 0)
                    return subspace;
        }
        catch
        {
            // Fall through to the whole space, which is always invariant.
        }

        return WittSpace.Subspace(DenseMatrix.CreateIdentity(Dimensions), 1.0, assumeOrthonormal: true);
    }

    /// <summary>Transports a Witt similitude into another representation: the normals through the frame, the scale unchanged.</summary>
    private static TSimilitude TransportSimilitude<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space, CoordinateFrame c, QuadraticSimilitudeBase source)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
        => space.Similitude(c.ColumnsFromWitt(source.GetReflectionVectorsMatrix()), source.ScalingFactor);

    /// <summary>Transports a Witt blade into another representation: the basis through the frame, the weight unchanged.</summary>
    private static TSubspace TransportSubspace<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space, CoordinateFrame c, QuadraticSubspaceBase source)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
        => source.SubspaceDimensions == 0
            ? space.Scalar(source.Weight)
            : space.Subspace(c.ColumnsFromWitt(source.GetBasisMatrix()), source.Weight, assumeOrthonormal: true);

    /// <summary>The vector as a one-column matrix, which is the form the subspace factories take.</summary>
    private static DenseMatrix ColumnMatrix(RealVector vector)
    {
        var result = new DenseMatrix(vector.Count, 1);
        result.SetColumn(0, vector);
        return result;
    }

    /// <summary>A copy of the normals with the first column zeroed, or a single zero column when there are none.</summary>
    private static RealMatrix WithZeroColumn(RealMatrix normals)
    {
        var result = normals.ColumnCount == 0
            ? new DenseMatrix(normals.RowCount, 1)
            : (DenseMatrix)normals.Clone();

        result.SetColumn(0, DenseVector.Build.Dense(result.RowCount, 0.0));
        return result;
    }

    /// <summary>A copy of the normals with NaN in the first column, or a single NaN column when there are none.</summary>
    private static RealMatrix WithNaNColumn(RealMatrix normals)
    {
        var result = normals.ColumnCount == 0
            ? new DenseMatrix(normals.RowCount, 1)
            : (DenseMatrix)normals.Clone();

        result.SetColumn(0, DenseVector.Build.Dense(result.RowCount, double.NaN));
        return result;
    }

    /// <summary>The reflection normals as a matrix, collected through the IEnumerable interface.</summary>
    private static RealMatrix EnumeratedColumns(QuadraticSimilitudeBase similitude)
    {
        var columns = similitude.ToList();
        var result = new DenseMatrix(similitude.SpaceDimensions, columns.Count);
        for (var i = 0; i < columns.Count; i++)
            result.SetColumn(i, columns[i]);

        return result;
    }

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

    /// <summary>Agreement of throwing behaviour: 0 when both throw or both return.</summary>
    private static double ThrowAgreement(Action witt, Action other)
        => Threw(witt) == Threw(other) ? 0.0 : 1.0;

    private static double DecisionError<T>(Func<T> witt, Func<T> other)
    {
        var (wittThrew, expected) = Attempt(witt);
        var (otherThrew, actual) = Attempt(other);
        if (wittThrew || otherThrew)
            return wittThrew == otherThrew ? 0.0 : 1.0;

        return EqualityComparer<T>.Default.Equals(expected, actual) ? 0.0 : 1.0;
    }

    /// <summary>Vector error in Witt coordinates: the actual vector is transported back and compared by norm.</summary>
    private static double VectorError(Func<RealVector> witt, Func<RealVector> other, CoordinateFrame c)
    {
        var (wittThrew, expected) = Attempt(witt);
        var (otherThrew, actual) = Attempt(other);
        if (wittThrew || otherThrew)
            return wittThrew == otherThrew ? 0.0 : 1.0;

        return RelativeDeviation(c.ToWitt(actual), expected);
    }

    /// <summary>
    /// Matrix error in Witt coordinates. Operators are transported by the congruence A ↦ H·A·Hᵀ, column matrices by
    /// left multiplication.
    /// </summary>
    private static double MatrixError(Func<RealMatrix> witt, Func<RealMatrix> other, CoordinateFrame c, bool congruence)
    {
        var (wittThrew, expected) = Attempt(witt);
        var (otherThrew, actual) = Attempt(other);
        if (wittThrew || otherThrew)
            return wittThrew == otherThrew ? 0.0 : 1.0;

        var transported = congruence ? c.OperatorToWitt(actual) : c.ColumnsToWitt(actual);
        return RelativeDeviation(transported, expected);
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

    private static double BitMismatches(RealVector a, RealVector b)
    {
        if (a.Count != b.Count)
            return 1.0 + Math.Max(a.Count, b.Count);

        var mismatches = 0.0;
        for (var i = 0; i < a.Count; i++)
            if (a[i] != b[i]) mismatches += 1.0;

        return mismatches;
    }

    /// <summary>Bit comparison of the normal lists of two similitudes, element by element.</summary>
    private static double VectorListBits(QuadraticSimilitudeBase a, QuadraticSimilitudeBase b)
    {
        if (a.Count != b.Count)
            return 1.0 + Math.Max(a.Count, b.Count);

        var mismatches = 0.0;
        for (var i = 0; i < a.Count; i++)
            mismatches += BitMismatches(a[i], b[i]);

        return mismatches;
    }

    /// <summary>
    /// The in-place and the aliased vector maps run the same kernel as the functional form on the same numbers, so
    /// they must agree with it bit for bit.
    /// </summary>
    private static double InPlaceVectorBits(QuadraticSimilitudeBase similitude, RealVector vector)
    {
        var expected = similitude.MapVector(vector);

        var buffer = vector.Clone();
        similitude.MapVector(vector, buffer);

        var aliased = vector.Clone();
        similitude.MapVector(aliased, aliased);

        return BitMismatches(buffer, expected) + BitMismatches(aliased, expected);
    }

    /// <summary>The column-matrix form of <see cref="InPlaceVectorBits"/>.</summary>
    private static double InPlaceMatrixBits(QuadraticSimilitudeBase similitude, RealMatrix columns)
    {
        var expected = similitude.MapColumnVectors(columns);

        var buffer = columns.Clone();
        similitude.MapColumnVectors(columns, buffer);

        var aliased = columns.Clone();
        similitude.MapColumnVectors(aliased, aliased);

        return BitMismatches(buffer, expected) + BitMismatches(aliased, expected);
    }

    /// <summary>
    /// Self-consistency of the matrix forms: the similarity matrix equals the map of the identity columns with the
    /// own scale bit for bit, and the isometry matrix equals the unit-scale map of the identity columns bit for bit.
    /// </summary>
    private static double SimilaritySelfBits<TSpace, TSubspace, TBivector, TSimilitude>(TSimilitude similitude)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var identity = DenseMatrix.CreateIdentity(similitude.SpaceDimensions);

        return BitMismatches(similitude.GetSimilarityMatrix(), similitude.MapColumnVectors(identity))
             + BitMismatches(similitude.GetIsometryMatrix(), similitude.WithScalingFactor(1.0).MapColumnVectors(identity));
    }

    /// <summary>Residual of the isometry part of S·S⁻¹ against the identity map.</summary>
    private static double IdentityMapError(Func<RealMatrix> mapFactory)
    {
        var (threw, matrix) = Attempt(mapFactory);
        if (threw)
            return 1.0;

        return RelativeDeviation(matrix, DenseMatrix.CreateIdentity(matrix.RowCount));
    }

    /// <summary>
    /// Similitude error in Witt coordinates: the reflection count must match, and the scale and the normals of the
    /// actual result are transported back through the frame and compared with the Witt result.
    /// </summary>
    private static double SimilitudeError<TWitt, TOther>(
        Func<TWitt> witt, Func<TOther> other, CoordinateFrame c)
        where TWitt : QuadraticSimilitudeBase
        where TOther : QuadraticSimilitudeBase
    {
        var (wittThrew, expected) = Attempt(witt);
        var (otherThrew, actual) = Attempt(other);
        if (wittThrew || otherThrew)
            return wittThrew == otherThrew ? 0.0 : 1.0;

        return SimilitudeMismatch(actual, expected, c);
    }

    private static double SimilitudeMismatch(QuadraticSimilitudeBase actual, QuadraticSimilitudeBase expected, CoordinateFrame c)
    {
        // A different number of reflections changes the map structurally.
        if (actual.Count != expected.Count)
            return 2.0;

        var err = Math.Abs(actual.ScalingFactor - expected.ScalingFactor)
            / Math.Max(1.0, Math.Abs(expected.ScalingFactor));

        return err + RelativeDeviation(c.ColumnsToWitt(actual.GetReflectionVectorsMatrix()), expected.GetReflectionVectorsMatrix());
    }

    /// <summary>List form of <see cref="SubspaceError"/>: the counts must match and the elements are compared in order.</summary>
    private static double SubspaceListError<TWitt, TOther>(
        Func<TWitt[]> witt, Func<TOther[]> other, CoordinateFrame c, double orientation)
        where TWitt : QuadraticSubspaceBase
        where TOther : QuadraticSubspaceBase
    {
        var (wittThrew, expected) = Attempt(witt);
        var (otherThrew, actual) = Attempt(other);
        if (wittThrew || otherThrew)
            return wittThrew == otherThrew ? 0.0 : 1.0;

        if (expected.Length != actual.Length)
            return 1.0 + Math.Max(expected.Length, actual.Length);

        var err = 0.0;
        for (var i = 0; i < expected.Length; i++)
            err += SubspaceMismatch(actual[i], expected[i], c, orientation);

        return err;
    }

    private static double SubspaceMismatch(
        QuadraticSubspaceBase actual,
        QuadraticSubspaceBase expected,
        CoordinateFrame c,
        double orientation = 1.0,
        bool unoriented = false)
    {
        var dimensionError = actual.SubspaceDimensions == expected.SubspaceDimensions ? 0.0 : 1.0;
        if (dimensionError > 0.0)
            return dimensionError + 1.0;

        var actualPlucker = PluckerCoordinates(c.ColumnsToWitt(actual.GetBasisMatrix()), actual.Weight) * orientation;
        var expectedPlucker = PluckerCoordinates(expected.GetBasisMatrix(), expected.Weight);

        var deviation = unoriented
            ? Math.Min((actualPlucker - expectedPlucker).L2Norm(), (actualPlucker + expectedPlucker).L2Norm())
              / Math.Max(1.0, expectedPlucker.L2Norm())
            : RelativeDeviation(actualPlucker, expectedPlucker);

        return dimensionError + deviation;
    }

    /// <summary>Plücker coordinates w·det(B[mask, :]) of the blade w·∧B, for every index set of the grade of B.</summary>
    private static RealVector PluckerCoordinates(RealMatrix basis, double weight)
    {
        var grade = basis.ColumnCount;
        if (grade == 0)
            return RealVector.Build.DenseOfArray(new[] { weight });

        var rows = basis.RowCount;
        var coordinates = new List<double>();
        for (var mask = 0UL; mask < 1UL << rows; mask++)
            if (System.Numerics.BitOperations.PopCount(mask) == grade)
                coordinates.Add(weight * Minor(basis, mask, grade));

        return RealVector.Build.DenseOfArray(coordinates.ToArray());
    }

    /// <summary>det of the k × k submatrix of rows in mask (ascending), all k columns; 1 for k = 0.</summary>
    private static double Minor(RealMatrix basis, ulong mask, int k)
    {
        if (k == 0)
            return 1.0;

        var rows = new int[k];
        var count = 0;
        for (var i = 0; i < 64 && count < k; i++)
            if ((mask & (1UL << i)) != 0)
                rows[count++] = i;

        var sub = new DenseMatrix(k, k);
        for (var c = 0; c < k; c++)
        for (var r = 0; r < k; r++)
            sub[r, c] = basis[rows[r], c];

        return sub.Determinant();
    }

    /// <summary>
    /// Residual of span equality: ‖(I − P_B)X‖/‖X‖ + ‖(I − P_X)B‖/‖B‖ (+1 if the column counts differ).
    /// </summary>
    private static double SpanResidual(RealMatrix basis, RealMatrix expected)
    {
        if (basis.ColumnCount != expected.ColumnCount)
            return 1.0;

        if (expected.ColumnCount == 0)
            return 0.0;

        static double Residual(RealMatrix b, RealMatrix x)
            => (x - b * (b.PseudoInverse() * x)).FrobeniusNorm() / Math.Max(x.FrobeniusNorm(), double.Epsilon);

        return Residual(basis, expected) + Residual(expected, basis);
    }

    /// <summary>
    /// Comparison of two eigenspace dictionaries: every expected eigenvalue must have a matched actual eigenvalue
    /// within the matching tolerance, the matched eigenspaces are compared by span in Witt coordinates, and every
    /// unmatched eigenvalue on either side counts as one error.
    /// </summary>
    private static double EigenspaceErrors<TWitt, TOther>(
        Func<Dictionary<Complex, TWitt>> witt, Func<Dictionary<Complex, TOther>> other, CoordinateFrame c)
        where TWitt : QuadraticSubspaceBase
        where TOther : QuadraticSubspaceBase
    {
        var (wittThrew, expected) = Attempt(witt);
        var (otherThrew, actual) = Attempt(other);
        if (wittThrew || otherThrew)
            return wittThrew == otherThrew ? 0.0 : 1.0;

        var err = 0.0;
        var used = new HashSet<Complex>();

        foreach (var (lambda, subspace) in expected)
        {
            Complex? bestKey = null;
            var bestDiff = double.PositiveInfinity;
            foreach (var (mu, _) in actual)
            {
                if (used.Contains(mu)) continue;

                var diff = Complex.Abs(mu - lambda);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    bestKey = mu;
                }
            }

            if (bestKey is null || bestDiff > EigenMatchTolerance * Math.Max(1.0, Complex.Abs(lambda)))
            {
                err += 1.0;
                continue;
            }

            used.Add(bestKey.Value);
            err += SpanResidual(c.ColumnsToWitt(actual[bestKey.Value].GetBasisMatrix()), subspace.GetBasisMatrix());
        }

        // Extra eigenvalues on the actual side are unmatched
        err += actual.Count - used.Count;

        return err;
    }

    /// <summary>
    /// Comparison of two lists of invariant subspaces (lines or planes): each expected subspace is matched with the
    /// unused actual subspace of least span residual, and unmatched subspaces on either side count as errors.
    /// </summary>
    private static double InvariantListErrors<TWitt, TOther>(
        Func<List<TWitt>> witt, Func<List<TOther>> other, CoordinateFrame c)
        where TWitt : QuadraticSubspaceBase
        where TOther : QuadraticSubspaceBase
    {
        var (wittThrew, expected) = Attempt(witt);
        var (otherThrew, actual) = Attempt(other);
        if (wittThrew || otherThrew)
            return wittThrew == otherThrew ? 0.0 : 1.0;

        var err = (double)Math.Abs(expected.Count - actual.Count);
        var used = new bool[actual.Count];

        foreach (var expectedSubspace in expected)
        {
            var best = double.PositiveInfinity;
            var bestIndex = -1;
            for (var i = 0; i < actual.Count; i++)
            {
                if (used[i]) continue;

                var residual = SpanResidual(c.ColumnsToWitt(actual[i].GetBasisMatrix()), expectedSubspace.GetBasisMatrix());
                if (residual < best)
                {
                    best = residual;
                    bestIndex = i;
                }
            }

            if (bestIndex < 0)
            {
                err += 1.0;
                continue;
            }

            used[bestIndex] = true;
            err += Math.Min(best, 1.0);
        }

        return err;
    }

    /// <summary>Every subspace the representation reports as invariant must be invariant under its own isometry.</summary>
    private static double InvarianceSelfCheck<TSpace, TSubspace, TBivector, TSimilitude>(
        Func<List<TSubspace>> factory, TSimilitude similitude)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var (threw, subspaces) = Attempt(factory);
        if (threw)
            return 0.0;

        var failures = 0.0;
        foreach (var subspace in subspaces)
            if (!similitude.IsInvariantSubspace(subspace))
                failures++;

        return failures;
    }

    /// <summary>
    /// Comparison of the eigenvector lists: the eigenvalues must agree as multisets, and each list must satisfy the
    /// eigen-equations of the Witt isometry matrix, the Witt list directly and the other list after transport. A real
    /// pair (λ, v) must satisfy A·v = λ·v, and a complex pair a ± ib with the vectors vRe and vIm of the conjugate
    /// entries must satisfy A·vRe = a·vRe − b·vIm and A·vIm = b·vRe + a·vIm.
    /// </summary>
    private static double EigenvectorErrors(
        Func<List<(Complex eigenvalue, RealVector vector)>> witt,
        Func<List<(Complex eigenvalue, RealVector vector)>> other,
        RealMatrix wittIsometry,
        CoordinateFrame c,
        double zeroTolerance)
    {
        var (wittThrew, expected) = Attempt(witt);
        var (otherThrew, actual) = Attempt(other);
        if (wittThrew || otherThrew)
            return wittThrew == otherThrew ? 0.0 : 1.0;

        var err = EigenvalueListError(expected, actual);
        err += EigenpairResidual(wittIsometry, expected, CoordinateFrame.Identity, zeroTolerance);
        err += EigenpairResidual(wittIsometry, actual, c, zeroTolerance);

        return err;
    }

    /// <summary>Greedy matching of two eigenvalue multisets within the matching tolerance; unmatched entries are errors.</summary>
    private static double EigenvalueListError(
        List<(Complex eigenvalue, RealVector vector)> expected,
        List<(Complex eigenvalue, RealVector vector)> actual)
    {
        var used = new bool[actual.Count];
        var err = 0.0;

        foreach (var (lambda, _) in expected)
        {
            var best = double.PositiveInfinity;
            var bestIndex = -1;
            for (var i = 0; i < actual.Count; i++)
            {
                if (used[i]) continue;

                var diff = Complex.Abs(actual[i].eigenvalue - lambda);
                if (diff < best)
                {
                    best = diff;
                    bestIndex = i;
                }
            }

            if (bestIndex < 0 || best > EigenMatchTolerance * Math.Max(1.0, Complex.Abs(lambda)))
                err += 1.0;
            else
                used[bestIndex] = true;
        }

        for (var i = 0; i < actual.Count; i++)
            if (!used[i])
                err += 1.0;

        return err;
    }

    /// <summary>
    /// Exponentiates the logarithm of a scaled rotation back through its own space and compares the result with the
    /// isometry part. A logarithm that fails to exist was already compared for agreement by the caller.
    /// </summary>
    private static double ExpBackError<TSpace, TSubspace, TBivector, TSimilitude>(
        TSpace space, TSimilitude similitude)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var (threw, logarithm) = Attempt(() => similitude.GetLogarithmMatrix());
        if (threw)
            return 0.0;

        var isometry = similitude.GetIsometryMatrix();
        return RelativeDeviation(space.ExpOfIsometryGeneratorCore(logarithm), isometry);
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
    /// representation's coordinates to Witt coordinates (H, or the identity). FromWitt is its inverse. Operators are
    /// transported by the congruence A ↦ H·A·Hᵀ, and vectors and frames by left multiplication. Orientation is the
    /// determinant of H, which is the factor relating the two pseudoscalars.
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

        /// <summary>det(H) for a Hadamard frame, 1 for the identity frame.</summary>
        public double Orientation { get; }

        public RealVector ToWitt(RealVector x) => _toWitt is null ? x : _toWitt * x;

        public RealVector FromWitt(RealVector x) => _fromWitt is null ? x : _fromWitt * x;

        public RealMatrix ColumnsToWitt(RealMatrix columns) => _toWitt is null ? columns : _toWitt * columns;

        public RealMatrix ColumnsFromWitt(RealMatrix columns) => _fromWitt is null ? columns : _fromWitt * columns;

        public RealMatrix OperatorToWitt(RealMatrix op) => _toWitt is null ? op : _toWitt * op * _fromWitt!;

        public RealMatrix OperatorFromWitt(RealMatrix op) => _fromWitt is null ? op : _fromWitt * op * _toWitt!;
    }

    /// <summary>
    /// One <see cref="DataStatistics"/> per compared representation, so the error of each representation against the
    /// Witt class is measured and displayed separately.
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
    // Input generation
    // ---------------------------------------------------------------------

    /// <summary>
    /// Smallest accepted |⟨v, v⟩|/‖v‖² for a random reflection normal. A reflection along v has Euclidean norm up to
    /// about 2‖v‖²/|⟨v, v⟩|, and a chain of k reflections multiplies these factors. The previous ratio of 1e-6
    /// allowed isometries with ‖R‖ up to 3e7, for which an eps-level change of the normals (the rounding of the
    /// coordinate transport) moves log(R) by up to 1e-3 relative and the eigenvalues by far more than the matching
    /// tolerance. Those errors appear equally in Canonical and Sylvester because they are conditioning, not
    /// representation. With 0.1, ‖R‖ stays below about 1e3 for n ≤ 7.
    /// </summary>
    private const double MinNormRatio = 0.1;

    /// <summary>
    /// Smallest accepted singular value of the metric Gram matrix QᵀMQ of a random blade with Euclidean-orthonormal
    /// basis Q. The reflection in a subspace divides by that Gram matrix, so a nearly null blade amplifies rounding by
    /// 1/σ_min(QᵀMQ); this was the source of the 1e-5…1e-3 rows of the group section.
    /// </summary>
    private const double MinGramRatio = 0.1;

    /// <summary>
    /// A random column with |⟨v, v⟩| ≥ MinNormRatio·‖v‖², so that it defines a well-conditioned reflection in every
    /// representation. The squared norm is read from the weighted metric Gram matrix of the one-column subspace.
    /// </summary>
    private (RealVector Vector, double NormSq) NonNullColumn()
    {
        for (var attempt = 0; attempt < 1000; attempt++)
        {
            var v = _random.GetMathNetRealVector(Dimensions);
            var q = WittNormSq(v);
            var euclidean = v.L2Norm() * v.L2Norm();
            if (double.IsFinite(q) && Math.Abs(q) >= MinNormRatio * euclidean)
                return (v, q);
        }

        // Definite metrics never reach this point; the fallback keeps the drawing total.
        var fallback = _random.GetMathNetRealVector(Dimensions);
        return (fallback, WittNormSq(fallback));
    }

    /// <summary>
    /// A random blade of the given grade whose metric Gram matrix QᵀMQ has all singular values ≥ MinGramRatio, so that
    /// the reflection in it is well conditioned. Grades 0 and n are always accepted.
    /// </summary>
    private WittSubspace RandomBlade(int grade, double weight)
    {
        if (grade == 0)
            return WittSpace.Scalar(weight);

        RealMatrix q = _random.GetMathNetOrthogonalMatrix(Dimensions, grade);
        if (grade == Dimensions)
            return WittSpace.Subspace(q, weight, assumeOrthonormal: true);

        for (var attempt = 0; attempt < 1000; attempt++)
        {
            var gram = q.TransposeThisAndMultiply(WittSpace.GetMetricWeightedColumnVectors(q));
            var singularValues = gram.Svd(computeVectors: false).S;
            if (singularValues[singularValues.Count - 1] >= MinGramRatio)
                break;

            q = _random.GetMathNetOrthogonalMatrix(Dimensions, grade);
        }

        return WittSpace.Subspace(q, weight, assumeOrthonormal: true);
    }


    // ---------------------------------------------------------------------
    // Shared driver
    // ---------------------------------------------------------------------

    /// <summary>Worst value of each check of the representation being evaluated, keyed by its source text.</summary>
    private static Dictionary<string, double>? _recorder;

    /// <summary>Sum of the values recorded during the current trial, used to name the unrecorded remainder.</summary>
    private static double _trialRecordedSum;

    /// <summary>
    /// Runs one section for both compared representations, with the same inputs for each trial. Each representation
    /// runs in its own guard, so an exception in the Canonical evaluation no longer gives Sylvester a score of 10
    /// without running it. The worst value of every check above DisplayTolerance is printed for each representation.
    /// </summary>
    private void RunSection(string title, Func<SimilitudeInputs, double> canonical, Func<SimilitudeInputs, double> sylvester)
    {
        var statistics = new PerSpaceStatistics(Trials);
        var worst = new Dictionary<string, Dictionary<string, double>>(StringComparer.Ordinal)
        {
            ["Canonical"] = new(StringComparer.Ordinal),
            ["Sylvester"] = new(StringComparer.Ordinal)
        };

        for (var trial = 0; trial < Trials; trial++)
        {
            SimilitudeInputs inputs;
            try
            {
                inputs = DrawInputs(trial % (Dimensions + 2));
            }
            catch
            {
                statistics.AddAll(10.0);
                continue;
            }

            statistics["Canonical"].Add(RunRepresentation(canonical, inputs, worst["Canonical"], DisplayTolerance));
            statistics["Sylvester"].Add(RunRepresentation(sylvester, inputs, worst["Sylvester"], DisplayTolerance));
        }

        PrintResults(title, statistics);
        PrintFlaggedChecks(worst);
    }

    /// <summary>
    /// Evaluates one representation for one trial with its own recorder. An exception that escapes every comparison
    /// helper scores 10 for this representation only and is recorded under its exception type. Error terms added
    /// directly by a section (the bit comparisons) are recorded together as "(direct comparisons)" when they exceed
    /// the tolerance.
    /// </summary>
    private static double RunRepresentation(
        Func<SimilitudeInputs, double> errors, SimilitudeInputs inputs, Dictionary<string, double> worst, double tolerance)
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
    /// Runs the comparison part of a check. A comparison that throws scores 10 for this check only, and no longer
    /// aborts the whole trial. A NaN result also scores 10.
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
    // 5. Eigen-analysis — replaces EigenErrors
    // ---------------------------------------------------------------------

    /// <summary>
    /// The eigenvalues of the isometry part are representation-independent, so they are matched across the two
    /// representations and every matched pair of eigenspaces is compared by span. The invariant lines and planes are
    /// not compared one by one: when an eigenspace has dimension above 1 (λ = 1 has multiplicity n − k for k
    /// reflections, and the identity for k = 0 has the whole space), the library splits it along a basis that depends
    /// on the coordinates, so the individual lines and planes are a choice, not a geometric result. They are compared
    /// by their count, by the span of their union, and by the invariance of each one under the Witt isometry. The
    /// eigenvector lists are compared by their eigenvalue multisets and validated against the eigen-equations of the
    /// Witt isometry.
    /// </summary>
    private static double EigenErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space, CoordinateFrame c, SimilitudeInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var w = inputs.A;
        var o = TransportSimilitude(space, c, w);
        var isometry = w.GetIsometryMatrix();
        var err = 0.0;

        // Standard and generalised eigenspaces: eigenvalues matched, spans compared
        err += EigenspaceErrors(w.GetStandardEigenspaces, o.GetStandardEigenspaces, c);
        err += EigenspaceErrors(w.GetGeneralizedEigenspaces, o.GetGeneralizedEigenspaces, c);

        // Invariant lines and planes: count, span of the union, invariance of each under the Witt isometry
        err += InvariantListErrors(w.GetInvariantVectorSubspaces, o.GetInvariantVectorSubspaces, isometry, c);
        err += InvariantListErrors(w.GetInvariantBivectorSubspaces, o.GetInvariantBivectorSubspaces, isometry, c);

        // Everything the other representation reports as invariant must be invariant under its own isometry
        err += InvarianceSelfCheck<TSpace, TSubspace, TBivector, TSimilitude>(o.GetInvariantVectorSubspaces, o);
        err += InvarianceSelfCheck<TSpace, TSubspace, TBivector, TSimilitude>(o.GetInvariantBivectorSubspaces, o);

        // Eigenvectors: eigenvalues agree as multisets, both lists satisfy the Witt eigen-equations
        err += EigenvectorErrors(w.GetEigenvectors, o.GetEigenvectors, isometry, c, w.Tolerances.Zero);

        return err;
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

    private static double DecisionError<T>(
        Func<T> witt, Func<T> other, [CallerArgumentExpression(nameof(witt))] string check = "")
    {
        var (wittThrew, expected) = Attempt(witt);
        var (otherThrew, actual) = Attempt(other);

        return Guard(check, () =>
        {
            if (wittThrew || otherThrew)
                return wittThrew == otherThrew ? 0.0 : 1.0;

            return EqualityComparer<T>.Default.Equals(expected, actual) ? 0.0 : 1.0;
        });
    }

    /// <summary>Vector error in Witt coordinates: the actual vector is transported back and compared by norm.</summary>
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

    /// <summary>
    /// Matrix error in Witt coordinates. Operators are transported by the congruence A ↦ H·A·Hᵀ, column matrices by
    /// left multiplication.
    /// </summary>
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

    /// <summary>Residual of the isometry part of S·S⁻¹ against the identity map.</summary>
    private static double IdentityMapError(
        Func<RealMatrix> mapFactory, [CallerArgumentExpression(nameof(mapFactory))] string check = "")
    {
        var (threw, matrix) = Attempt(mapFactory);

        return Guard(check, () => threw
            ? 1.0
            : RelativeDeviation(matrix, DenseMatrix.CreateIdentity(matrix.RowCount)));
    }

    /// <summary>
    /// Similitude error in Witt coordinates: the reflection count must match, and the scale and the normals of the
    /// actual result are transported back through the frame and compared with the Witt result.
    /// </summary>
    private static double SimilitudeError<TWitt, TOther>(
        Func<TWitt> witt, Func<TOther> other, CoordinateFrame c,
        [CallerArgumentExpression(nameof(witt))] string check = "")
        where TWitt : QuadraticSimilitudeBase
        where TOther : QuadraticSimilitudeBase
    {
        var (wittThrew, expected) = Attempt(witt);
        var (otherThrew, actual) = Attempt(other);

        return Guard(check, () =>
        {
            if (wittThrew || otherThrew)
                return wittThrew == otherThrew ? 0.0 : 1.0;

            return SimilitudeMismatch(actual, expected, c);
        });
    }

    /// <summary>
    /// Subspace error in Witt coordinates through Plücker coordinates. The actual subspace is transported back and
    /// multiplied by the orientation factor first. When unoriented is set, the blade is compared up to sign.
    /// </summary>
    private static double SubspaceError<TWitt, TOther>(
        Func<TWitt> witt, Func<TOther> other, CoordinateFrame c,
        double orientation = 1.0, bool unoriented = false,
        [CallerArgumentExpression(nameof(witt))] string check = "")
        where TWitt : QuadraticSubspaceBase
        where TOther : QuadraticSubspaceBase
    {
        var (wittThrew, expected) = Attempt(witt);
        var (otherThrew, actual) = Attempt(other);

        return Guard(check, () =>
        {
            if (wittThrew || otherThrew)
                return wittThrew == otherThrew ? 0.0 : 1.0;

            return SubspaceMismatch(actual, expected, c, orientation, unoriented);
        });
    }

    /// <summary>List form of <see cref="SubspaceError"/>: the counts must match and the elements are compared in order.</summary>
    private static double SubspaceListError<TWitt, TOther>(
        Func<TWitt[]> witt, Func<TOther[]> other, CoordinateFrame c, double orientation,
        [CallerArgumentExpression(nameof(witt))] string check = "")
        where TWitt : QuadraticSubspaceBase
        where TOther : QuadraticSubspaceBase
    {
        var (wittThrew, expected) = Attempt(witt);
        var (otherThrew, actual) = Attempt(other);

        return Guard(check, () =>
        {
            if (wittThrew || otherThrew)
                return wittThrew == otherThrew ? 0.0 : 1.0;

            if (expected.Length != actual.Length)
                return 1.0 + Math.Max(expected.Length, actual.Length);

            var err = 0.0;
            for (var i = 0; i < expected.Length; i++)
                err += SubspaceMismatch(actual[i], expected[i], c, orientation);

            return err;
        });
    }

    /// <summary>
    /// Comparison of two eigenspace dictionaries: every expected eigenvalue must have a matched actual eigenvalue
    /// within the matching tolerance, the matched eigenspaces are compared by span in Witt coordinates, and every
    /// unmatched eigenvalue on either side counts as one error.
    /// </summary>
    private static double EigenspaceErrors<TWitt, TOther>(
        Func<Dictionary<Complex, TWitt>> witt, Func<Dictionary<Complex, TOther>> other, CoordinateFrame c,
        [CallerArgumentExpression(nameof(witt))] string check = "")
        where TWitt : QuadraticSubspaceBase
        where TOther : QuadraticSubspaceBase
    {
        var (wittThrew, expected) = Attempt(witt);
        var (otherThrew, actual) = Attempt(other);

        return Guard(check, () =>
        {
            if (wittThrew || otherThrew)
                return wittThrew == otherThrew ? 0.0 : 1.0;

            var err = 0.0;
            var used = new HashSet<Complex>();

            foreach (var (lambda, subspace) in expected)
            {
                Complex? bestKey = null;
                var bestDiff = double.PositiveInfinity;
                foreach (var (mu, _) in actual)
                {
                    if (used.Contains(mu)) continue;

                    var diff = Complex.Abs(mu - lambda);
                    if (diff < bestDiff)
                    {
                        bestDiff = diff;
                        bestKey = mu;
                    }
                }

                if (bestKey is null || bestDiff > EigenMatchTolerance * Math.Max(1.0, Complex.Abs(lambda)))
                {
                    err += 1.0;
                    continue;
                }

                used.Add(bestKey.Value);
                err += SpanResidual(c.ColumnsToWitt(actual[bestKey.Value].GetBasisMatrix()), subspace.GetBasisMatrix());
            }

            // Extra eigenvalues on the actual side are unmatched
            err += actual.Count - used.Count;

            return err;
        });
    }

    /// <summary>
    /// Comparison of two lists of invariant subspaces (lines or planes) that does not depend on how a multiple
    /// eigenspace was split. The counts must agree (each difference is one error), the union of the actual subspaces
    /// must span the same space as the union of the expected ones (span residual), and every actual subspace,
    /// transported to Witt coordinates, must be invariant under the Witt isometry (relative invariance residual).
    /// </summary>
    private static double InvariantListErrors<TWitt, TOther>(
        Func<List<TWitt>> witt, Func<List<TOther>> other, RealMatrix wittIsometry, CoordinateFrame c,
        [CallerArgumentExpression(nameof(witt))] string check = "")
        where TWitt : QuadraticSubspaceBase
        where TOther : QuadraticSubspaceBase
    {
        var (wittThrew, expected) = Attempt(witt);
        var (otherThrew, actual) = Attempt(other);

        return Guard(check, () =>
        {
            if (wittThrew || otherThrew)
                return wittThrew == otherThrew ? 0.0 : 1.0;

            if (expected.Count != actual.Count)
                return Math.Abs(expected.Count - actual.Count);

            if (expected.Count == 0)
                return 0.0;

            var actualBases = actual.Select(s => c.ColumnsToWitt(s.GetBasisMatrix())).ToList();
            var err = SpanResidual(StackBases(actualBases), StackBases(expected.Select(s => s.GetBasisMatrix())));

            foreach (var basis in actualBases)
                err += InvarianceResidual(wittIsometry, basis);

            return err;
        });
    }

    /// <summary>Every subspace the representation reports as invariant must be invariant under its own isometry.</summary>
    private static double InvarianceSelfCheck<TSpace, TSubspace, TBivector, TSimilitude>(
        Func<List<TSubspace>> factory, TSimilitude similitude,
        [CallerArgumentExpression(nameof(factory))] string check = "")
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var (threw, subspaces) = Attempt(factory);

        return Guard($"self-invariance of {check}", () =>
        {
            if (threw)
                return 0.0;

            var failures = 0.0;
            foreach (var subspace in subspaces)
                if (!similitude.IsInvariantSubspace(subspace))
                    failures++;

            return failures;
        });
    }

    /// <summary>
    /// Comparison of the eigenvector lists: the eigenvalues must agree as multisets, and each list must satisfy the
    /// eigen-equations of the Witt isometry matrix, the Witt list directly and the other list after transport.
    /// </summary>
    private static double EigenvectorErrors(
        Func<List<(Complex eigenvalue, RealVector vector)>> witt,
        Func<List<(Complex eigenvalue, RealVector vector)>> other,
        RealMatrix wittIsometry,
        CoordinateFrame c,
        double zeroTolerance,
        [CallerArgumentExpression(nameof(witt))] string check = "")
    {
        var (wittThrew, expected) = Attempt(witt);
        var (otherThrew, actual) = Attempt(other);

        return Guard(check, () =>
        {
            if (wittThrew || otherThrew)
                return wittThrew == otherThrew ? 0.0 : 1.0;

            var err = EigenvalueListError(expected, actual);
            err += EigenpairResidual(wittIsometry, expected, CoordinateFrame.Identity, zeroTolerance);
            err += EigenpairResidual(wittIsometry, actual, c, zeroTolerance);

            return err;
        });
    }

    /// <summary>
    /// Residuals of a list of eigenpairs against the Witt isometry matrix. The vectors are transported to Witt
    /// coordinates first; complex conjugate entries are validated together through the two real eigen-equations.
    /// GetEigenvectors stores each complex pair as two consecutive entries (a + ib, vRe), (a − ib, vIm), so the
    /// partner is taken from the next entry when its eigenvalue is the conjugate. The previous search took the first
    /// conjugate anywhere in the list, which for two planes with the same eigenvalue paired the second plane's vRe
    /// with the first plane's vIm and gave an O(1) residual.
    /// </summary>
    private static double EigenpairResidual(
        RealMatrix isometry,
        List<(Complex eigenvalue, RealVector vector)> pairs,
        CoordinateFrame c,
        double zeroTolerance)
    {
        var err = 0.0;

        for (var i = 0; i < pairs.Count; i++)
        {
            var (lambda, v) = pairs[i];
            var vW = c.ToWitt(v);
            var matchTolerance = EigenMatchTolerance * Math.Max(1.0, Complex.Abs(lambda));

            if (Math.Abs(lambda.Imaginary) <= zeroTolerance * Math.Max(1.0, Complex.Abs(lambda)))
            {
                // Real eigenvalue: A·v = λ·v.
                var residual = isometry * vW - vW * lambda.Real;
                err += residual.L2Norm() / Math.Max(1.0, vW.L2Norm());
                continue;
            }

            // The conjugate entry is validated together with this one.
            if (lambda.Imaginary < 0.0)
                continue;

            // Partner: the next entry when it holds the conjugate eigenvalue, otherwise the nearest conjugate.
            RealVector? partner = null;
            if (i + 1 < pairs.Count &&
                Complex.Abs(pairs[i + 1].eigenvalue - Complex.Conjugate(lambda)) <= matchTolerance)
            {
                partner = pairs[i + 1].vector;
            }
            else
            {
                var bestGap = double.PositiveInfinity;
                for (var j = 0; j < pairs.Count; j++)
                {
                    if (j == i) continue;

                    var gap = Complex.Abs(pairs[j].eigenvalue - Complex.Conjugate(lambda));
                    if (gap < bestGap)
                    {
                        bestGap = gap;
                        partner = pairs[j].vector;
                    }
                }

                if (bestGap > matchTolerance)
                    partner = null;
            }

            if (partner is null)
            {
                err += 1.0;
                continue;
            }

            var wW = c.ToWitt(partner);
            var re = lambda.Real;
            var im = lambda.Imaginary;

            // A·vRe = a·vRe − b·vIm and A·vIm = b·vRe + a·vIm.
            var r1 = isometry * vW - (vW * re - wW * im);
            var r2 = isometry * wW - (vW * im + wW * re);
            err += (r1.L2Norm() + r2.L2Norm()) / Math.Max(1.0, vW.L2Norm() + wW.L2Norm());
        }

        return err;
    }

    /// <summary>
    /// Exponentiates the logarithm of a scaled rotation back through its own space and compares the result with the
    /// isometry part. A logarithm that fails to exist was already compared for agreement by the caller.
    /// </summary>
    private static double ExpBackError<TSpace, TSubspace, TBivector, TSimilitude>(
        TSpace space, TSimilitude similitude,
        [CallerArgumentExpression(nameof(similitude))] string check = "")
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var (threw, logarithm) = Attempt(() => similitude.GetLogarithmMatrix());

        return Guard($"exp(log) round trip of {check}", () =>
        {
            if (threw)
                return 0.0;

            var isometry = similitude.GetIsometryMatrix();
            return RelativeDeviation(space.ExpOfIsometryGeneratorCore(logarithm), isometry);
        });
    }

    /// <summary>
    /// ‖A·Q − Q·(Q⁺·A·Q)‖_F / ‖A·Q‖_F: how far the image of span(Q) under A lies outside span(Q). Zero for an
    /// invariant subspace; the pseudo-inverse makes it independent of the basis chosen for the span.
    /// </summary>
    private static double InvarianceResidual(RealMatrix map, RealMatrix basis)
    {
        if (basis.ColumnCount == 0)
            return 0.0;

        var image = map * basis;
        var rejection = image - basis * (basis.PseudoInverse() * image);
        return rejection.FrobeniusNorm() / Math.Max(image.FrobeniusNorm(), double.Epsilon);
    }

    /// <summary>The bases placed side by side as one matrix, or an empty n×0 matrix when there are none.</summary>
    private static RealMatrix StackBases(IEnumerable<RealMatrix> bases)
    {
        RealMatrix? result = null;
        foreach (var basis in bases)
            result = result is null ? basis : result.Append(basis);

        return result ?? new DenseMatrix(0, 0);
    }
}
