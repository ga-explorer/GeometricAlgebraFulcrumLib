using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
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

using RealMatrix = Matrix<double>;
using RealVector = Vector<double>;

/// <summary>
/// Cross-representation accuracy evaluator for an indefinite, non-degenerate metric in Witt layout.
/// WittQuadraticSpace(p, q) is the reference. CanonicalQuadraticSpace (WittSpace.ToMetricSpace()) and
/// SylvesterQuadraticSpace (WittSpace.ToSylvesterSpace()) carry the same signature in other coordinates.
/// The Witt metric is M_W = H뿯½M_C뿯½Hᵀ, where H = WittSpace.GetHadamardMatrix() is orthogonal and y_C = Hᵀ뿯½x_W
/// maps Witt coordinates to canonical ones. The Sylvester space built from the Witt space has the same metric in
/// the same coordinates, so its frame is the identity.
/// Geometric results (kernels, metric predicates, subspaces built from vectors, bivectors, similitudes, optimal
/// maps, eigenspaces) are compared in Witt coordinates. Inputs go into a representation through FromWitt
/// (Hᵀ뿯½x, Hᵀ뿯½A뿯½H, Hᵀ뿯½F); outputs come back through ToWitt (H뿯½y, H뿯½A뿯½Hᵀ, H뿯½F). Blades are compared with their
/// orientation fixed by the reference basis, because det H = 뿯½1 can reverse the orientation of a blade.
/// Index-defined results are compared number for number: BasisVector, BasisColumnVectors, BasisSubspace(s),
/// Pseudoscalar, the coordinate-based BivectorSubspace2D/3D and Trivector3D constructors, the numeric random draws
/// and the GA text. Each class defines these by its own coordinates, so the same index is the same numeric object
/// in every representation.
/// Errors: normwise relative deviations for geometric results (0 exactly when identical), bit mismatches for
/// index-defined results, and counts of disagreeing decisions. Every benchmark keeps a separate DataStatistics for
/// Canonical and Sylvester and prints them side by side. A maximum error above DisplayTolerance is flagged.
/// Not covered: the Euclidean-only API (covered by the Euclidean evaluators), IsSameMetric (its parameter type is
/// the concrete class), Subspace(GrassmannSubspace), the LinFloat64 BivectorSubspace2D/3D wrappers (forwarders of
/// the tested double overloads; Trivector3D itself is tested), MetricMatrixKind (a storage classification), the
/// coordinate-dependent flags IsDiagonal, IsCanonical, IsGalilean, IsMinkowski and their derivatives
/// IsNonDiagonal and IsNonEuclideanDiagonal, which legitimately differ between representations of the same
/// metric, the GrassmannSpace instance API behind BaseGrassmannSpace (its identity is checked here; its
/// algorithms are the Euclidean core covered by the Euclidean evaluators), and the named signature factories
/// (Minkowski(n), Lorentzian(n), Galilean(n), ...) that create their own input spaces rather than an instance of
/// the compared metric. The ValidateFramePair guard and the ToSylvesterSpace frame parameter are covered in the
/// basis-frame and Sylvester-conversion benchmarks.
/// </summary>
public class QuadraticSpacesWittAccuracyEvaluator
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
            new QuadraticSpacesWittAccuracyEvaluator(space, name, trials, seed).RunFullBenchmark();
    }
    
    public static void RunFullBenchmarks(int trials = 1000, int seed = 42, int minDimensions = 2, int maxDimensions = 12)
    {
        foreach (var (name, space) in GetSpaces(minDimensions, maxDimensions))
            new QuadraticSpacesWittAccuracyEvaluator(space, name, trials, seed).RunFullBenchmark();
    }


    private readonly Random _random;

    /// <summary>
    /// Cross-representation accuracy evaluator for an indefinite, non-degenerate metric in Witt layout.
    /// WittQuadraticSpace(p, q) is the reference. CanonicalQuadraticSpace (WittSpace.ToMetricSpace()) and
    /// SylvesterQuadraticSpace (WittSpace.ToSylvesterSpace()) carry the same signature in other coordinates.
    /// The Witt metric is M_W = H뿯½M_C뿯½Hᵀ, where H = WittSpace.GetHadamardMatrix() is orthogonal and y_C = Hᵀ뿯½x_W
    /// maps Witt coordinates to canonical ones. The Sylvester space built from the Witt space has the same metric in
    /// the same coordinates, so its frame is the identity.
    /// Geometric results (kernels, metric predicates, subspaces built from vectors, bivectors, similitudes, optimal
    /// maps, eigenspaces) are compared in Witt coordinates. Inputs go into a representation through FromWitt
    /// (Hᵀ뿯½x, Hᵀ뿯½A뿯½H, Hᵀ뿯½F); outputs come back through ToWitt (H뿯½y, H뿯½A뿯½Hᵀ, H뿯½F). Blades are compared with their
    /// orientation fixed by the reference basis, because det H = 뿯½1 can reverse the orientation of a blade.
    /// Index-defined results are compared number for number: BasisVector, BasisColumnVectors, BasisSubspace(s),
    /// Pseudoscalar, the coordinate-based BivectorSubspace2D/3D and Trivector3D constructors, the numeric random draws
    /// and the GA text. Each class defines these by its own coordinates, so the same index is the same numeric object
    /// in every representation.
    /// Errors: normwise relative deviations for geometric results (0 exactly when identical), bit mismatches for
    /// index-defined results, and counts of disagreeing decisions. Every benchmark keeps a separate DataStatistics for
    /// Canonical and Sylvester and prints them side by side. A maximum error above DisplayTolerance is flagged.
    /// Not covered: the Euclidean-only API (covered by the Euclidean evaluators), IsSameMetric (its parameter type is
    /// the concrete class), Subspace(GrassmannSubspace), the LinFloat64 BivectorSubspace2D/3D wrappers (forwarders of
    /// the tested double overloads; Trivector3D itself is tested), MetricMatrixKind (a storage classification), the
    /// coordinate-dependent flags IsDiagonal, IsCanonical, IsGalilean, IsMinkowski and their derivatives
    /// IsNonDiagonal and IsNonEuclideanDiagonal, which legitimately differ between representations of the same
    /// metric, the GrassmannSpace instance API behind BaseGrassmannSpace (its identity is checked here; its
    /// algorithms are the Euclidean core covered by the Euclidean evaluators), and the named signature factories
    /// (Minkowski(n), Lorentzian(n), Galilean(n), ...) that create their own input spaces rather than an instance of
    /// the compared metric. The ValidateFramePair guard and the ToSylvesterSpace frame parameter are covered in the
    /// basis-frame and Sylvester-conversion benchmarks.
    /// </summary>
    public QuadraticSpacesWittAccuracyEvaluator(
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
        WittMetric = DenseMatrix.OfMatrix(WittSpace.GetMetricMatrix());
        WittMetricInverse = DenseMatrix.OfMatrix(WittSpace.GetMetricMatrixInverse());
        Hadamard = DenseMatrix.OfMatrix(WittSpace.GetHadamardMatrix());
        CanonicalFrame = new CoordinateFrame(DenseMatrix.OfMatrix(WittSpace.GetHadamardMatrix()));
    }

    public QuadraticSpacesWittAccuracyEvaluator(int positiveDimensions, int negativeDimensions, int trials = 1000, int seed = 42)
        : this(WittQuadraticSpace.Witt(positiveDimensions, negativeDimensions), $"Witt({positiveDimensions},{negativeDimensions})", trials, seed)
    {
    }

    public QuadraticSpacesWittAccuracyEvaluator(int dimensions, int trials = 1000, int seed = 42)
        : this(WittQuadraticSpace.Witt((dimensions + 1) / 2, dimensions / 2), $"Witt({(dimensions + 1) / 2},{dimensions / 2})", trials, seed)
    {
    }
    

    public int Dimensions { get; }

    public int Trials { get; }

    public string SpaceName { get; }
    
    public double DisplayTolerance { get; set; } = 1e-7;

    /// <summary>
    /// The reference space, with p = ⌈n/2⌉ positive and q = ⌊n/2⌋ negative directions. For n ≥ 2 it has at least one null pair.
    /// </summary>
    public WittQuadraticSpace WittSpace { get; }

    /// <summary>The canonical space with the same signature, in canonical coordinates.</summary>
    public CanonicalQuadraticSpace CanonicalSpace { get; }

    /// <summary>The Sylvester space with the same metric as the Witt space, in the same coordinates.</summary>
    public SylvesterQuadraticSpace SylvesterSpace { get; }

    private RealMatrix WittMetric { get; }

    private RealMatrix WittMetricInverse { get; }

    /// <summary>The orthogonal Hadamard-type matrix H: Witt coordinates = H 뿯½ canonical coordinates.</summary>
    private RealMatrix Hadamard { get; }

    private CoordinateFrame CanonicalFrame { get; }

    private CoordinateFrame IdentityFrame { get; } = CoordinateFrame.Identity;

    /// <summary>
    /// The compared representations, each with the frame that maps Witt coordinates into its own coordinates.
    /// </summary>
    private (string Name, QuadraticSpaceBase Space, CoordinateFrame Coordinates)[] NamedOthers =>
    [
        ("Canonical", CanonicalSpace, CanonicalFrame),
        ("Sylvester", SylvesterSpace, IdentityFrame)
    ];


    public void RunFullBenchmark()
    {
        Console.WriteLine($"--- Accuracy Benchmark: Witt Metric Cross-Representation [{SpaceName}] (dim={Dimensions}, signature ({WittSpace.PositiveDimensions}, {WittSpace.NegativeDimensions}, 0)) over {Trials} trials ---");
        Console.WriteLine("    WittQuadraticSpace (reference) vs CanonicalQuadraticSpace / SylvesterQuadraticSpace");
        Console.WriteLine();

        // 1. Constant metric data and classification flags
        RunMetricDataBenchmark();

        // 2. Kernel arithmetic (inner products, norms, distances, Gram matrices)
        RunKernelArithmeticBenchmark();

        // 3. Null-vector decisions near the zero tolerance
        RunNullVectorDecisionBenchmark();

        // 4. Basis vectors, basis columns, reciprocal frames
        RunBasisFrameBenchmark();

        // 5. Metric predicate decisions (isometry, orthonormality, skew symmetry, exp image)
        RunPredicateDecisionBenchmark();

        // 6. Similarity-map detection and scale estimation
        RunSimilarityDetectionBenchmark();

        // 7. Optimal maps and basis alignment
        RunOptimalMapsBenchmark();

        // 8. Subspace construction
        RunSubspaceConstructionBenchmark();

        // 9. Complete basis-subspace catalogues
        RunBasisSubspacesCatalogBenchmark();

        // 10. Subspace construction from blade terms (Pl뿯½cker coordinates)
        RunSubspaceFromDictionaryBenchmark();

        // 11. Bivector construction
        RunBivectorConstructionBenchmark();

        // 12. Similitude construction
        RunSimilitudeConstructionBenchmark();

        // 13. Generator 뿯↽ coefficient conversion and rotor logarithms
        RunGeneratorConversionBenchmark();

        // 14. Eigenspace decompositions
        RunEigenspacesBenchmark();

        // 15. Random generators
        RunRandomGeneratorBenchmark();

        // 16. Coordinate transforms and GA text export
        RunCoordinateTransformTextBenchmark();

        // 17. Sylvester conversion with an explicit orthogonal frame
        RunSylvesterConversionBenchmark();

        // 18. Sylvester base-space coordinate maps and metric orthogonalisation
        RunSylvesterBaseSpaceMapBenchmark();
    }


    // ---------------------------------------------------------------------
    // 1. Constant metric data and classification flags
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the metric data of the Canonical and Sylvester representations against the Witt metric, transported
    /// by the frame: GetMetricMatrix, GetMetricMatrixInverse, GetMetricMatrixDiagonal, MetricMatrixItem(i, j),
    /// MetricMatrixDiagonalItem(i), MetricMatrixDeterminant, MetricRank, MetricEntryScale, IsValid, the
    /// representation-invariant flags (including IsNonEuclidean), MetricCheckTolerance, the identity of the inner
    /// Grassmann space, InversePseudoscalarWeight and Tolerances. The class-specific layout data (ToSylvesterSpace,
    /// the Sylvester base and its spectral factory, and the Witt layout) are checked as well.
    /// Error = deviations + mismatches + wrong flags, one sample per representation
    /// </summary>
    public void RunMetricDataBenchmark()
    {
        var statistics = new PerSpaceStatistics(1);
        var determinant = WittSpace.MetricMatrixDeterminant;

        foreach (var (name, other, coordinates) in NamedOthers)
        {
            var err = 0.0;

            // The metric of the other representation, in its own coordinates: Hᵀ뿯½M_W뿯½H (identity for Sylvester).
            var expectedMetric = coordinates.OperatorFromWitt(WittMetric);
            var expectedInverse = coordinates.OperatorFromWitt(WittMetricInverse);

            err += other.IsEuclidean == WittSpace.IsEuclidean ? 0.0 : 10.0;
            err += RelativeDeviation(other.GetMetricMatrix(), expectedMetric);
            err += RelativeDeviation(other.GetMetricMatrixInverse(), expectedInverse);
            err += RelativeDeviation(other.GetMetricMatrixDiagonal(), expectedMetric.Diagonal());

            var otherDeterminant = other.MetricMatrixDeterminant;
            err += Math.Abs(otherDeterminant.Value - determinant.Value);
            err += Math.Abs(otherDeterminant.ValueInverse - determinant.ValueInverse);
            err += Math.Abs(otherDeterminant.LogOfAbs - determinant.LogOfAbs);

            for (var i = 0; i < Dimensions; i++)
            {
                err += Math.Abs(other.MetricMatrixDiagonalItem(i) - expectedMetric[i, i]);

                for (var j = 0; j < Dimensions; j++)
                    err += Math.Abs(other.MetricMatrixItem(i, j) - expectedMetric[i, j]);
            }

            err += other.MetricRank == WittSpace.MetricRank ? 0.0 : 1.0;
            err += Math.Abs(other.MetricEntryScale - WittSpace.MetricEntryScale);
            err += other.IsValid() == WittSpace.IsValid() ? 0.0 : 1.0;

            err += other.IsPositiveDefinite == WittSpace.IsPositiveDefinite ? 0.0 : 1.0;
            err += other.IsNegativeDefinite == WittSpace.IsNegativeDefinite ? 0.0 : 1.0;
            err += other.IsDefinite == WittSpace.IsDefinite ? 0.0 : 1.0;
            err += other.IsDegenerate == WittSpace.IsDegenerate ? 0.0 : 1.0;
            err += other.IsPseudoEuclidean == WittSpace.IsPseudoEuclidean ? 0.0 : 1.0;
            err += other.IsNonEuclidean == WittSpace.IsNonEuclidean ? 0.0 : 1.0;

            // MetricCheckTolerance feeds every Gram-based test, so the representations must agree on it
            err += other.MetricCheckTolerance == WittSpace.MetricCheckTolerance ? 0.0 : 1.0;

            // The inner Grassmann space is public API: its identity must match this space
            err += other.BaseGrassmannSpace.Dimensions == WittSpace.BaseGrassmannSpace.Dimensions ? 0.0 : 1.0;
            err += other.BaseGrassmannSpace.Tolerances.Zero == WittSpace.BaseGrassmannSpace.Tolerances.Zero ? 0.0 : 1.0;
            err += other.BaseGrassmannSpace.MetricCheckTolerance == WittSpace.BaseGrassmannSpace.MetricCheckTolerance ? 0.0 : 1.0;

            err += Math.Abs(other.InversePseudoscalarWeight() - WittSpace.InversePseudoscalarWeight());
            err += other.Tolerances.Zero == WittSpace.Tolerances.Zero ? 0.0 : 1.0;
            err += other.Tolerances.Geometric == WittSpace.Tolerances.Geometric ? 0.0 : 1.0;

            err += RepresentationMetricDataErrors(name);

            statistics[name].Add(err);
        }

        PrintResults("Metric Data & Classification Flags vs Witt (mismatches + deviations)", statistics);
        PrintWittLayoutErrors();
    }

    /// <summary>
    /// Per-representation metric data: ToSylvesterSpace() carries the metric over. The Sylvester class must have unit
    /// scales, and its base must be the canonical space of the same signature. The Canonical diagonal factories must
    /// rebuild the same metric from the stored diagonal, and the Sylvester spectral factory must factorise the Witt
    /// metric back into the same metric through each of its three overloads.
    /// </summary>
    private double RepresentationMetricDataErrors(string name)
    {
        switch (name)
        {
            case "Canonical":
                return RelativeDeviation(CanonicalSpace.ToSylvesterSpace().GetMetricMatrix(), CanonicalSpace.GetMetricMatrix())
                     // Diagonal factory round-trips: the array and the vector overload rebuild the same metric
                     + BitMismatches(
                         CanonicalQuadraticSpace.Canonical(CanonicalSpace.GetMetricMatrixDiagonal().ToArray()).GetMetricMatrix(),
                         CanonicalSpace.GetMetricMatrix())
                     + BitMismatches(
                         CanonicalQuadraticSpace.Canonical(CanonicalSpace.GetMetricMatrixDiagonal()).GetMetricMatrix(),
                         CanonicalSpace.GetMetricMatrix());

            case "Sylvester":
                return RelativeDeviation(SylvesterSpace.ToSylvesterSpace().GetMetricMatrix(), SylvesterSpace.GetMetricMatrix())
                     + RelativeDeviation(SylvesterSpace.GetMetricMatrix(), WittMetric)
                     + (SylvesterSpace.IsUnitScaling ? 0.0 : 1.0)
                     + BitMismatches(SylvesterSpace.BaseMetricSpace.GetMetricMatrix(), CanonicalSpace.GetMetricMatrix())
                     + (SylvesterSpace.BaseMetricSpace.IsEuclidean == CanonicalSpace.IsEuclidean ? 0.0 : 1.0)
                     // The spectral factory must factorise the Witt metric, through every overload
                     + RelativeDeviation(
                         SylvesterQuadraticSpace.Sylvester(WittMetric).GetMetricMatrix(),
                         WittMetric)
                     + RelativeDeviation(
                         SylvesterQuadraticSpace.Sylvester(WittMetric, WittSpace.Tolerances.Zero).GetMetricMatrix(),
                         WittMetric)
                     + RelativeDeviation(
                         SylvesterQuadraticSpace.Sylvester(WittMetric, WittSpace.Tolerances).GetMetricMatrix(),
                         WittMetric);

            default:
                throw new ArgumentOutOfRangeException(nameof(name));
        }
    }

    /// <summary>
    /// Checks the Witt reference against its own layout and the Hadamard correspondence with the canonical class:
    /// the signature counts and layout properties, the orthogonality of H, H·M_C·Hᵀ = M_W and the ToMetricSpace
    /// layout. The factory overloads with an explicit tolerance or tolerance set must rebuild the same metric and
    /// carry the tolerance that NumericalLinearAlgebraTolerances itself builds from the same arguments.
    /// FromDimensions(n, zeroTolerance) is not required to store zeroTolerance unchanged, so the factory is compared
    /// with that value, not with the raw argument. Each check is recorded under its own name. When the total
    /// exceeds DisplayTolerance, every check above it is printed, so the failing one is named.
    /// </summary>
    private void PrintWittLayoutErrors()
    {
        var identity = DenseMatrix.CreateIdentity(Dimensions);
        var p = WittSpace.PositiveDimensions;
        var q = WittSpace.NegativeDimensions;
        var checks = new List<(string Check, double Error)>();

        void Flag(string check, bool passed) => checks.Add((check, passed ? 0.0 : 1.0));
        void Value(string check, double error) => checks.Add((check, error));

        Flag("p + q = n", p + q == Dimensions);
        Flag("NullPairCount = min(p, q)", WittSpace.NullPairCount == Math.Min(p, q));
        Flag("TailDimensions = |p - q|", WittSpace.TailDimensions == Math.Abs(p - q));
        Flag("EuclideanDimensions = TailDimensions", WittSpace.EuclideanDimensions == WittSpace.TailDimensions);
        Flag("TailSign", WittSpace.TailSign == (p >= q ? 1.0 : -1.0));

        Value("H^T H - I", (Hadamard.TransposeThisAndMultiply(Hadamard) - identity).FrobeniusNorm());
        Value("H M_C H^T - M_W",
            (Hadamard * CanonicalSpace.GetMetricMatrix() * Hadamard.Transpose() - WittMetric).FrobeniusNorm()
            / Math.Max(1.0, WittMetric.FrobeniusNorm()));
        Value("GetHadamardMatrixInverse = H^T (bits)", BitMismatches(WittSpace.GetHadamardMatrixInverse(), Hadamard.Transpose()));
        Value("ToSylvesterSpace() metric", RelativeDeviation(WittSpace.ToSylvesterSpace().GetMetricMatrix(), WittMetric));
        Value("ToMetricSpace() metric (bits)", BitMismatches(WittSpace.ToCanonicalSpace().GetMetricMatrix(), CanonicalSpace.GetMetricMatrix()));

        const double factoryTolerance = 1e-9;
        var withTolerance = WittQuadraticSpace.Witt(p, q, factoryTolerance);
        var withToleranceSet = WittQuadraticSpace.Witt(p, q, WittSpace.Tolerances);
        var expectedTolerances = NumericalLinearAlgebraTolerances.FromDimensions(Dimensions, factoryTolerance);

        Value("Witt(p, q, tol) metric (bits)", BitMismatches(withTolerance.GetMetricMatrix(), WittMetric));
        Value("Witt(p, q, tolerances) metric (bits)", BitMismatches(withToleranceSet.GetMetricMatrix(), WittMetric));
        Flag("Witt(p, q, tol).Tolerances.Zero", withTolerance.Tolerances.Zero == expectedTolerances.Zero);
        Flag("Witt(p, q, tolerances).Tolerances.Zero", withToleranceSet.Tolerances.Zero == WittSpace.Tolerances.Zero);

        // The named factories whose signature matches the current space, through their tolerance overloads
        if (q == 0)
            Value("Euclidean(n, tol) metric (bits)",
                BitMismatches(WittQuadraticSpace.Euclidean(Dimensions, factoryTolerance).GetMetricMatrix(), WittMetric));
        if (p == Dimensions - 1 && q == 1)
            Value("Minkowski(n, tol) metric (bits)",
                BitMismatches(WittQuadraticSpace.Minkowski(Dimensions, factoryTolerance).GetMetricMatrix(), WittMetric));

        var err = checks.Sum(entry => entry.Error);
        var flag = err > DisplayTolerance ? "  [> display tolerance]" : string.Empty;
        Console.WriteLine($"  {"Witt ref",-9} | layout / Hadamard consistency error {err,12:E5}{flag}");

        if (err > DisplayTolerance)
            foreach (var (name, error) in checks.Where(entry => entry.Error > DisplayTolerance))
                Console.WriteLine($"    {name,-44} {error,12:E5}");

        Console.WriteLine();
    }


    // ---------------------------------------------------------------------
    // 2. Kernel arithmetic
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies Norm, Distance, the squared kernels, GetMetricGramMatrix, GetMetricWeightedVector and
    /// GetMetricWeightedColumnVectors on wide-range vectors, and separates two error sources that were mixed before:
    /// <list type="bullet">
    /// <item>Arithmetic: each representation, the Witt reference included, is compared with a compensated
    /// (double-double) evaluation of the same quantity, on the input it actually received and with its own metric
    /// matrix. This is the accuracy of the class itself.</item>
    /// <item>Transport: the compensated values on FromWitt(x) are compared with the compensated values on x in Witt
    /// coordinates. This is the rounding of the change of coordinates. The caller does it, not the class. It is the
    /// rounding of the stored metric for Sylvester, whose frame is the identity, and the rounding of Hᵀ·x for
    /// Canonical.</item>
    /// </list>
    /// Inner products are scaled by the product of the input norms and squared forms by the squared input norms. Norm
    /// and Distance are square roots of indefinite forms. Near a null vector an absolute error eps·‖x‖² of the form
    /// moves its square root by up to √eps·‖x‖, so they are scaled by the input norms, not by the output.
    /// Error = normwise relative errors, one sample per representation
    /// </summary>
    public void RunKernelArithmeticBenchmark()
    {
        var arithmeticStatistics = new PerSpaceStatistics(Trials);
        var transportStatistics = new PerSpaceStatistics(Trials);
        var wittStatistics = new DataStatistics(Trials);
        var columns = Math.Min(Dimensions, 4);

        // Each representation's own metric matrix, in its own coordinates
        var otherMetrics = NamedOthers.ToDictionary(
            other => other.Name,
            other => (RealMatrix)DenseMatrix.OfMatrix(other.Space.GetMetricMatrix()),
            StringComparer.Ordinal);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var u = DenseVector.OfArray(RandomWideRangeArray(_random, Dimensions));
                var v = DenseVector.OfArray(RandomWideRangeArray(_random, Dimensions));
                var b = RandomDense(_random, Dimensions, columns);

                wittStatistics.Add(KernelArithmeticError(WittSpace, WittMetric, u, v, b));

                foreach (var (name, other, coordinates) in NamedOthers)
                {
                    var uOther = coordinates.FromWitt(u);
                    var vOther = coordinates.FromWitt(v);
                    var bOther = coordinates.ColumnsFromWitt(b);
                    var metric = otherMetrics[name];

                    arithmeticStatistics[name].Add(KernelArithmeticError(other, metric, uOther, vOther, bOther));
                    transportStatistics[name].Add(KernelTransportError(metric, uOther, vOther, u, v));
                }
            }
            catch
            {
                arithmeticStatistics.AddAll(10.0);
                transportStatistics.AddAll(10.0);
                wittStatistics.Add(10.0);
            }
        }

        PrintResults("Kernel Arithmetic vs Compensated Reference on Own Input (normwise relative errors)", arithmeticStatistics);

        var wittFlag = wittStatistics.GetMax() > DisplayTolerance ? "  [> display tolerance]" : string.Empty;
        Console.WriteLine(
            $"  {"Witt ref",-9} | min {wittStatistics.GetMin(),12:E5} | median {wittStatistics.GetMedian(),12:E5} | max {wittStatistics.GetMax(),12:E5}{wittFlag}");
        Console.WriteLine();

        PrintResults("Kernel Input Transport: exact values on FromWitt(x) vs on x (normwise relative errors)", transportStatistics);
    }


    /// <summary>
    /// Arithmetic error of one representation's kernels on the input it received, against compensated references
    /// computed with that representation's own metric matrix. The normalisation is the one described in
    /// <see cref="RunKernelArithmeticBenchmark"/>.
    /// </summary>
    private static double KernelArithmeticError(
        QuadraticSpaceBase space,
        RealMatrix metric,
        RealVector u,
        RealVector v,
        RealMatrix b)
    {
        var uNorm = u.L2Norm();
        var vNorm = v.L2Norm();

        var uu = CompensatedBilinear(metric, u, u);
        var uv = CompensatedBilinear(metric, u, v);
        var vv = CompensatedBilinear(metric, v, v);

        // ⟨u − v, u − v⟩ = ⟨u, u⟩ − 2⟨u, v⟩ + ⟨v, v⟩, combined in double-double (the factor −2 is exact)
        var distanceSquared = DoubleDoubleSum(uu, (-2.0 * uv.Hi, -2.0 * uv.Lo), vv);

        var error = 0.0;
        error += Math.Abs(space.InnerProduct(u, v) - uv.Hi) / (uNorm * vNorm);
        error += Math.Abs(space.NormSquared(v) - vv.Hi) / (vNorm * vNorm);
        error += Math.Abs(space.DistanceSquared(u, v) - distanceSquared) / (uNorm * uNorm + vNorm * vNorm);
        error += Math.Abs(space.Norm(u) - Math.Sqrt(Math.Abs(uu.Hi))) / uNorm;
        error += Math.Abs(space.Distance(u, v) - Math.Sqrt(Math.Abs(distanceSquared))) / (uNorm + vNorm);
        error += RelativeDeviation(space.GetMetricGramMatrix(b), CompensatedGram(metric, b));
        error += RelativeDeviation(space.GetMetricWeightedVector(u), CompensatedProduct(metric, u.ToColumnMatrix()).Column(0));
        error += RelativeDeviation(space.GetMetricWeightedColumnVectors(b), CompensatedProduct(metric, b));

        return error;
    }


    /// <summary>
    /// Difference between the exact (compensated) values of the form on the transported input FromWitt(x), with the
    /// representation's metric, and on x, with the Witt metric. It measures what the change of coordinates costs
    /// before any kernel of the representation runs. The last term is the induced change of Norm.
    /// </summary>
    private double KernelTransportError(RealMatrix metricOther, RealVector uOther, RealVector vOther, RealVector u, RealVector v)
    {
        var uNorm = u.L2Norm();
        var vNorm = v.L2Norm();

        var uvOther = CompensatedBilinear(metricOther, uOther, vOther).Hi;
        var uvWitt = CompensatedBilinear(WittMetric, u, v).Hi;
        var vvOther = CompensatedBilinear(metricOther, vOther, vOther).Hi;
        var vvWitt = CompensatedBilinear(WittMetric, v, v).Hi;

        return Math.Abs(uvOther - uvWitt) / (uNorm * vNorm)
             + Math.Abs(vvOther - vvWitt) / (vNorm * vNorm)
             + Math.Abs(Math.Sqrt(Math.Abs(vvOther)) - Math.Sqrt(Math.Abs(vvWitt))) / vNorm;
    }


    // ---------------------------------------------------------------------
    // 3. Null-vector decisions
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies IsNullVector decisions agree with the Witt class on inputs placed around the zero threshold: the zero
    /// vector, a vector of norm Zero/2 (null), a vector of norm (2 + 2뿯½r)뿯½Zero (not null), a random vector (not null),
    /// and the isotropic basis vector e뿯₽ of the Witt layout (exactly null, and only approximately null after the
    /// frame change, so it probes the relative test).
    /// Error = number of disagreeing decisions per trial and representation (0–5)
    /// </summary>
    public void RunNullVectorDecisionBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);
        var zeroTolerance = WittSpace.Tolerances.Zero;
        var zeroVector = RealVector.Build.Dense(Dimensions);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var v = _random.GetMathNetRealVector(Dimensions);
                var direction = v / v.L2Norm();
                var nearNull = direction * (2.0 * _random.NextDouble() * zeroTolerance);
                var nearNonNull = direction * ((2.0 + 2.0 * _random.NextDouble()) * zeroTolerance);
                var isotropic = WittSpace.BasisVector(0);

                foreach (var (name, other, coordinates) in NamedOthers)
                {
                    var errors = 0.0;
                    errors += WittSpace.IsNullVector(zeroVector) == other.IsNullVector(coordinates.FromWitt(zeroVector)) ? 0.0 : 1.0;
                    errors += WittSpace.IsNullVector(nearNull) == other.IsNullVector(coordinates.FromWitt(nearNull)) ? 0.0 : 1.0;
                    errors += WittSpace.IsNullVector(nearNonNull) == other.IsNullVector(coordinates.FromWitt(nearNonNull)) ? 0.0 : 1.0;
                    errors += WittSpace.IsNullVector(v) == other.IsNullVector(coordinates.FromWitt(v)) ? 0.0 : 1.0;
                    errors += WittSpace.IsNullVector(isotropic) == other.IsNullVector(coordinates.FromWitt(isotropic)) ? 0.0 : 1.0;
                    statistics[name].Add(errors);
                }
            }
            catch
            {
                statistics.AddAll(10.0);
            }
        }

        PrintResults("Null Vector Decisions vs Witt (disagreements)", statistics);
    }


    // ---------------------------------------------------------------------
    // 4. Basis vectors, basis columns, reciprocal frames
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies BasisVector(i) and BasisColumnVectors(...) number for number against the Witt class. These are
    /// index-defined: the i-th basis vector is e_i in each class's own coordinates. GetReciprocalFrame is geometric,
    /// so the frame goes in through FromWitt and the result comes back through ToWitt. ValidateFramePair is a pure
    /// shape guard: a matching frame pair is accepted and a column-count mismatch is rejected, in agreement with the
    /// Witt class.
    /// Error = bit mismatches (index-defined) + relative deviations (reciprocal frame) + guard disagreements
    /// </summary>
    public void RunBasisFrameBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);
        var columns = Math.Min(Dimensions, 4);
        var indices = new[] { 0, Dimensions / 2, Dimensions - 1 }.Distinct().ToArray();

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var frame = RandomDense(_random, Dimensions, columns);
                var mismatched = RandomDense(_random, Dimensions, columns + 1);

                // The Witt reference decisions for the guard
                var wittAccepts = false;
                try
                {
                    WittSpace.ValidateFramePair(frame, frame);
                    wittAccepts = true;
                }
                catch (ArgumentException)
                {
                    wittAccepts = false;
                }

                var wittRejects = false;
                try
                {
                    WittSpace.ValidateFramePair(frame, mismatched);
                }
                catch (ArgumentException)
                {
                    wittRejects = true;
                }

                foreach (var (name, other, coordinates) in NamedOthers)
                {
                    var err = 0.0;

                    for (var i = 0; i < Dimensions; i++)
                        err += BitMismatches(other.BasisVector(i), WittSpace.BasisVector(i));

                    if (Dimensions >= 2)
                        err += BitMismatches(other.BasisColumnVectors(0, Dimensions - 1), WittSpace.BasisColumnVectors(0, Dimensions - 1));

                    err += BitMismatches(other.BasisColumnVectors(indices), WittSpace.BasisColumnVectors(indices));

                    err += RelativeDeviation(
                        coordinates.ColumnsToWitt(other.GetReciprocalFrame(coordinates.ColumnsFromWitt(frame))),
                        WittSpace.GetReciprocalFrame(frame));

                    // ValidateFramePair: a valid pair is accepted (wittAccepts), a column-count mismatch is
                    // rejected (wittRejects)
                    var otherAccepts = false;
                    try
                    {
                        other.ValidateFramePair(coordinates.ColumnsFromWitt(frame), coordinates.ColumnsFromWitt(frame));
                        otherAccepts = true;
                    }
                    catch (ArgumentException)
                    {
                        otherAccepts = false;
                    }

                    var otherRejects = false;
                    try
                    {
                        other.ValidateFramePair(
                            coordinates.ColumnsFromWitt(frame),
                            coordinates.ColumnsFromWitt(mismatched));
                    }
                    catch (ArgumentException)
                    {
                        otherRejects = true;
                    }

                    err += otherAccepts == wittAccepts ? 0.0 : 1.0;
                    err += otherRejects == wittRejects ? 0.0 : 1.0;

                    statistics[name].Add(err);
                }
            }
            catch
            {
                statistics.AddAll(10.0);
            }
        }

        PrintResults("Basis Frames & Reciprocal Frames vs Witt (bit mismatches + deviations)", statistics);
    }


    // ---------------------------------------------------------------------
    // 5. Metric predicate decisions
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the predicate decisions agree with the Witt class on inputs that select every branch. The metric
    /// generators are metric-skew matrices L = C뿯½M_W, so their exponentials are metric isometries; the reflections
    /// are metric reflections H(n) = I − 2뿯½n뿯½(Mn)ᵀ/뿯➽n, n뿯➽. The frames are metric-orthonormal (the positive columns
    /// of H). Threshold inputs sit a factor of four from their threshold on either side, so the rounding introduced
    /// by the frame change cannot move them across it. Exp-image decisions are skipped for operators with a real
    /// negative eigenvalue: they lie on the branch cut of the principal logarithm, where the answer depends on the
    /// sign of rounding noise and is not a property of the metric. Every metric reflection has eigenvalue −1, so the
    /// reflection products and −I fall in this class.
    /// Error = number of disagreeing decisions per trial and representation
    /// </summary>
    public void RunPredicateDecisionBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);
        var columns = Math.Min(WittSpace.PositiveDimensions, 3);
        var identity = DenseMatrix.CreateIdentity(Dimensions);
        var negIdentity = -1.0 * identity;
        var isometryTolerance = Math.Max(WittSpace.Tolerances.Geometric, 64.0 * Float64Utils.MachineEpsilon * Math.Max(1, Dimensions));
        var zeroTolerance = WittSpace.Tolerances.Zero;
        var negIdentityOnCut = HasEigenvalueOnNegativeAxis(negIdentity);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var generator = RandomMetricSkewGenerator(1.0);
                var rotor = ReferenceExp(generator);
                var reflectionCount = 1 + _random.Next(Math.Max(1, Dimensions));
                var improper = ReferenceMetricReflectionProduct(RandomDense(_random, Dimensions, reflectionCount));
                var rotorOnCut = HasEigenvalueOnNegativeAxis(rotor);
                var improperOnCut = HasEigenvalueOnNegativeAxis(improper);

                var isometryMargin = _random.Next(2) == 0 ? 0.25 : 4.0;
                var nearIsometry = (1.0 + isometryMargin * isometryTolerance) * rotor;

                var dense = _random.GetMathNetRealDenseMatrix(Dimensions, Dimensions);
                var orthonormal = columns > 0
                    ? RandomStrictOrthonormalFrame(columns)
                    : new DenseMatrix(Dimensions, 0);

                // Unit Frobenius norm, so the perturbation below is measured in units of the zero tolerance.
                var symmetric = RandomDense(_random, Dimensions, Dimensions) + RandomDense(_random, Dimensions, Dimensions).Transpose();
                symmetric /= symmetric.FrobeniusNorm();

                var skewMargin = _random.Next(2) == 0 ? 0.1 : 10.0;
                var nearSkew = generator + (skewMargin * zeroTolerance) * symmetric;
                var euclideanSkew = RandomSkew(_random, Dimensions, 1.0);

                foreach (var (name, other, c) in NamedOthers)
                {
                    var errors = 0.0;

                    // Isometry / anti-isometry
                    errors += WittSpace.IsMetricIsometry(nearIsometry) == other.IsMetricIsometry(c.OperatorFromWitt(nearIsometry)) ? 0.0 : 1.0;
                    errors += WittSpace.IsIsometryMap(rotor) == other.IsIsometryMap(c.OperatorFromWitt(rotor)) ? 0.0 : 1.0;
                    errors += WittSpace.IsIsometryMap(improper) == other.IsIsometryMap(c.OperatorFromWitt(improper)) ? 0.0 : 1.0;
                    errors += WittSpace.IsIsometryMap(dense) == other.IsIsometryMap(c.OperatorFromWitt(dense)) ? 0.0 : 1.0;
                    errors += WittSpace.IsAntiIsometryMap(negIdentity) == other.IsAntiIsometryMap(c.OperatorFromWitt(negIdentity)) ? 0.0 : 1.0;
                    errors += WittSpace.IsAntiIsometryMap(dense) == other.IsAntiIsometryMap(c.OperatorFromWitt(dense)) ? 0.0 : 1.0;

                    // Orthonormality and Gram patterns
                    if (columns > 0)
                    {
                        errors += WittSpace.IsMetricOrthonormal(orthonormal) == other.IsMetricOrthonormal(c.ColumnsFromWitt(orthonormal)) ? 0.0 : 1.0;
                        errors += WittSpace.IsMetricPseudoOrthonormal(orthonormal) == other.IsMetricPseudoOrthonormal(c.ColumnsFromWitt(orthonormal)) ? 0.0 : 1.0;
                        errors += WittSpace.CheckColumnEuclideanGram(orthonormal, false) == other.CheckColumnEuclideanGram(c.ColumnsFromWitt(orthonormal), false) ? 0.0 : 1.0;
                        errors += WittSpace.CheckColumnEuclideanGram(orthonormal, true) == other.CheckColumnEuclideanGram(c.ColumnsFromWitt(orthonormal), true) ? 0.0 : 1.0;
                    }
                    errors += WittSpace.IsMetricOrthonormal(dense) == other.IsMetricOrthonormal(c.ColumnsFromWitt(dense)) ? 0.0 : 1.0;
                    errors += WittSpace.GramMatchesEuclidean(rotor, 1.0) == other.GramMatchesEuclidean(c.OperatorFromWitt(rotor), 1.0) ? 0.0 : 1.0;
                    errors += WittSpace.GramMatchesEuclidean(dense, 1.0) == other.GramMatchesEuclidean(c.OperatorFromWitt(dense), 1.0) ? 0.0 : 1.0;
                    errors += WittSpace.GramMatchesEuclidean(dense, -1.0) == other.GramMatchesEuclidean(c.OperatorFromWitt(dense), -1.0) ? 0.0 : 1.0;

                    // Metric skew symmetry
                    errors += WittSpace.IsMetricSkewSymmetric(generator) == other.IsMetricSkewSymmetric(c.OperatorFromWitt(generator)) ? 0.0 : 1.0;
                    errors += WittSpace.IsMetricSkewSymmetric(symmetric) == other.IsMetricSkewSymmetric(c.OperatorFromWitt(symmetric)) ? 0.0 : 1.0;
                    errors += WittSpace.IsMetricSkewSymmetric(nearSkew) == other.IsMetricSkewSymmetric(c.OperatorFromWitt(nearSkew)) ? 0.0 : 1.0;
                    errors += WittSpace.IsMetricSkewSymmetric(euclideanSkew) == other.IsMetricSkewSymmetric(c.OperatorFromWitt(euclideanSkew)) ? 0.0 : 1.0;

                    // Exp image, skipped where the operator lies on the branch cut
                    if (!rotorOnCut)
                        errors += WittSpace.IsBivectorExp(rotor) == other.IsBivectorExp(c.OperatorFromWitt(rotor)) ? 0.0 : 1.0;
                    if (!improperOnCut)
                        errors += WittSpace.IsBivectorExp(improper) == other.IsBivectorExp(c.OperatorFromWitt(improper)) ? 0.0 : 1.0;
                    if (!negIdentityOnCut)
                        errors += WittSpace.IsBivectorExp(negIdentity) == other.IsBivectorExp(c.OperatorFromWitt(negIdentity)) ? 0.0 : 1.0;

                    statistics[name].Add(errors);
                }
            }
            catch
            {
                statistics.AddAll(10.0);
            }
        }

        PrintResults("Metric Predicate Decisions vs Witt (disagreements)", statistics);
    }


    // ---------------------------------------------------------------------
    // 6. Similarity-map detection and scale estimation
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies GetSimilarityMapRatio, GetEuclideanSimilarityMapRatio, IsSimilarityMap, EstimateSimilarityScale and
    /// EstimateSimilarityScaleSquared on S = scale뿯½R, with R a metric isometry, and on a random matrix (rejected).
    /// The residuals are Frobenius norms, which are invariant under the orthogonal frame change.
    /// Error = |residual − residual_Witt|/scale뿯½ + |뿯ν − 뿯ν_Witt|/뿯ν_Witt + decision disagreements +
    /// |estimate − estimate_Witt|/scale, one sample per representation
    /// </summary>
    public void RunSimilarityDetectionBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var scale = 1.0 + _random.NextDouble();
                var scaleSquared = scale * scale;
                var s = scale * ReferenceExp(RandomMetricSkewGenerator(1.0));
                var dense = _random.GetMathNetRealDenseMatrix(Dimensions, Dimensions);

                var ratioResidual = WittSpace.GetSimilarityMapRatio(s, out var ratioSigma);
                var euclideanResidual = WittSpace.GetEuclideanSimilarityMapRatio(s, out var euclideanSigma);
                var isSimilarity = WittSpace.IsSimilarityMap(s, out var similaritySigma);
                var rejectSimilarity = WittSpace.IsSimilarityMap(dense, out _);
                var scaleEstimate = WittSpace.EstimateSimilarityScale(s);
                var scaleSquaredEstimate = WittSpace.EstimateSimilarityScaleSquared(s);

                foreach (var (name, other, c) in NamedOthers)
                {
                    var sOther = c.OperatorFromWitt(s);
                    var denseOther = c.OperatorFromWitt(dense);
                    var err = 0.0;

                    err += Math.Abs(other.GetSimilarityMapRatio(sOther, out var sigma) - ratioResidual) / Math.Max(1.0, scaleSquared);
                    err += Math.Abs(sigma - ratioSigma) / ratioSigma;

                    err += Math.Abs(other.GetEuclideanSimilarityMapRatio(sOther, out var euclideanSigmaOther) - euclideanResidual) / Math.Max(1.0, scaleSquared);
                    err += Math.Abs(euclideanSigmaOther - euclideanSigma) / euclideanSigma;

                    err += other.IsSimilarityMap(sOther, out var similaritySigmaOther) == isSimilarity ? 0.0 : 1.0;
                    err += Math.Abs(similaritySigmaOther - similaritySigma) / similaritySigma;
                    err += other.IsSimilarityMap(denseOther, out _) == rejectSimilarity ? 0.0 : 1.0;

                    err += Math.Abs(other.EstimateSimilarityScale(sOther) - scaleEstimate) / scale;
                    err += Math.Abs(other.EstimateSimilarityScaleSquared(sOther) - scaleSquaredEstimate) / scaleSquared;

                    statistics[name].Add(err);
                }
            }
            catch
            {
                statistics.AddAll(10.0);
            }
        }

        PrintResults("Similarity Detection vs Witt (deviations + decision disagreements)", statistics);
    }


    // ---------------------------------------------------------------------
    // 7. Optimal maps and basis alignment
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the optimal maps.
    /// Exact-fit problems: aRotated ↦ bRotated by a metric isometry, and aRotated ↦ bImproper by a metric reflection
    /// product. These are judged against the exact fit, ‖R·A − B‖_F / max(1, ‖B‖_F) in Witt coordinates, plus the
    /// metric isometry residual of R. The weighted overloads are judged the same way, because an exact solution is
    /// optimal under any weighting.
    /// The subspace rotation between two unrelated frames is not an exact-fit problem. Its minimiser can be
    /// ill-conditioned, and the Newton iteration stops at a convergence tolerance. Two representations that follow
    /// different rounding paths can therefore return matrices that differ far more than the rounding and are still
    /// equally good. The subspace rotation is compared through the quality of its result, not through the matrix: the
    /// Euclidean distance of R·span(A) from span(B), and the metric isometry residual, each compared with the Witt value.
    /// AlignBases is judged by its contract: alignedBasis = S·source, S·source = target for an exact fit, and S is
    /// a metric isometry.
    /// Every call is isolated. When the Witt reference throws, the representation is not charged: the check scores
    /// agreement, 0 when the representation throws too and 1 when it does not. When a representation throws or returns
    /// a non-finite value and Witt does not, that check alone scores 10. The worst value of each check over all trials is
    /// printed for each representation.
    /// Error = Σ check scores, one sample per representation
    /// </summary>
    public void RunOptimalMapsBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);
        var worst = NamedOthers.ToDictionary(
            other => other.Name,
            _ => new Dictionary<string, double>(StringComparer.Ordinal),
            StringComparer.Ordinal);
        var columns = Math.Min(Dimensions, 4);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var a = RandomDense(_random, Dimensions, columns);
                var b = RandomDense(_random, Dimensions, columns);
                var rotor = ReferenceExp(RandomMetricSkewGenerator(0.3));
                var aRotated = RandomDense(_random, Dimensions, columns);
                var bRotated = rotor * aRotated;
                var improper = ReferenceMetricReflectionProduct(RandomDense(_random, Dimensions, 1 + _random.Next(Math.Max(1, Dimensions))));
                var bImproper = improper * aRotated;

                // A random positive weight vector, drawn once per trial so every representation sees the same weights
                var weights = Enumerable.Range(0, columns).Select(_ => 0.5 + _random.NextDouble()).ToArray();

                var rotationScale = Math.Max(1.0, bRotated.FrobeniusNorm());
                var isometryScale = Math.Max(1.0, bImproper.FrobeniusNorm());

                // Euclidean orthonormal bases of span(A) and span(B) in Witt coordinates, for the subspace objective
                var basisA = EuclideanOrthonormalBasis(a);
                var basisB = EuclideanOrthonormalBasis(b);

                double SubspaceObjective(RealMatrix r)
                {
                    var image = r * basisA;
                    return (image - basisB * basisB.TransposeThisAndMultiply(image)).FrobeniusNorm();
                }

                double ExactFit(RealMatrix r, RealMatrix target, double scale)
                    => FitResidual(r, aRotated, target) / scale + MetricIsometryResidual(r);

                double SameQuality(RealMatrix r, RealMatrix reference)
                {
                    var objective = SubspaceObjective(r);
                    var referenceObjective = SubspaceObjective(reference);

                    return Math.Abs(objective - referenceObjective) / Math.Max(1.0, referenceObjective)
                         + Math.Abs(MetricIsometryResidual(r) - MetricIsometryResidual(reference));
                }

                // Witt reference results in Witt coordinates. null marks a reference that threw.
                var reference = new Dictionary<string, RealMatrix?>(StringComparer.Ordinal)
                {
                    ["GetOptimalFrameRotationMatrix"] =
                        TryReference(() => WittSpace.GetOptimalFrameRotationMatrix(aRotated, bRotated)),
                    ["GetOptimalFrameIsometryMatrix"] =
                        TryReference(() => WittSpace.GetOptimalFrameIsometryMatrix(aRotated, bImproper)),
                    ["GetOptimalFrameRotationMatrixViaNewton"] =
                        TryReference(() => WittSpace.GetOptimalFrameRotationMatrixViaNewton(aRotated, bRotated)),
                    ["GetOptimalFrameIsometryMatrixViaNewton"] =
                        TryReference(() => WittSpace.GetOptimalFrameIsometryMatrixViaNewton(aRotated, bImproper)),
                    ["GetOptimalFrameRotationMatrix (weighted)"] =
                        TryReference(() => WittSpace.GetOptimalFrameRotationMatrix(aRotated, bRotated, weights)),
                    ["GetOptimalFrameIsometryMatrix (weighted)"] =
                        TryReference(() => WittSpace.GetOptimalFrameIsometryMatrix(aRotated, bImproper, weights)),
                    ["GetOptimalSubspaceRotationMatrix"] =
                        TryReference(() => WittSpace.GetOptimalSubspaceRotationMatrix(a, b)),
                    ["GetOptimalSubspaceRotationMatrix (weighted)"] =
                        TryReference(() => WittSpace.GetOptimalSubspaceRotationMatrix(a, b, weights)),
                    ["AlignBases"] =
                        TryReference(() => WittSpace.AlignBases(aRotated, bRotated).similitudeMatrix)
                };

                foreach (var (name, other, c) in NamedOthers)
                {
                    var aOther = c.ColumnsFromWitt(a);
                    var bOther = c.ColumnsFromWitt(b);
                    var aRotatedOther = c.ColumnsFromWitt(aRotated);
                    var bRotatedOther = c.ColumnsFromWitt(bRotated);
                    var bImproperOther = c.ColumnsFromWitt(bImproper);
                    var worstOther = worst[name];
                    RealMatrix? alignedWitt = null;
                    var total = 0.0;

                    // Runs one check: the representation's result is brought to Witt coordinates and scored against
                    // the Witt reference of the same name.
                    void Score(string check, Func<RealMatrix> solve, Func<RealMatrix, RealMatrix, double> quality)
                    {
                        var wittResult = reference[check];

                        RealMatrix? result;
                        try
                        {
                            result = c.OperatorToWitt(solve());
                        }
                        catch (Exception e) when (e is not OutOfMemoryException)
                        {
                            result = null;
                        }

                        double value;
                        if (wittResult is null)
                            value = result is null ? 0.0 : 1.0;
                        else if (result is null)
                            value = 10.0;
                        else
                        {
                            try
                            {
                                value = quality(result, wittResult);
                            }
                            catch (Exception e) when (e is not OutOfMemoryException)
                            {
                                value = 10.0;
                            }

                            if (!double.IsFinite(value))
                                value = 10.0;
                        }

                        total += value;
                        worstOther[check] = Math.Max(worstOther.GetValueOrDefault(check), value);
                    }

                    Score("GetOptimalFrameRotationMatrix",
                        () => other.GetOptimalFrameRotationMatrix(aRotatedOther, bRotatedOther),
                        (r, _) => ExactFit(r, bRotated, rotationScale));
                    Score("GetOptimalFrameIsometryMatrix",
                        () => other.GetOptimalFrameIsometryMatrix(aRotatedOther, bImproperOther),
                        (r, _) => ExactFit(r, bImproper, isometryScale));
                    Score("GetOptimalFrameRotationMatrixViaNewton",
                        () => other.GetOptimalFrameRotationMatrixViaNewton(aRotatedOther, bRotatedOther),
                        (r, _) => ExactFit(r, bRotated, rotationScale));
                    Score("GetOptimalFrameIsometryMatrixViaNewton",
                        () => other.GetOptimalFrameIsometryMatrixViaNewton(aRotatedOther, bImproperOther),
                        (r, _) => ExactFit(r, bImproper, isometryScale));
                    Score("GetOptimalFrameRotationMatrix (weighted)",
                        () => other.GetOptimalFrameRotationMatrix(aRotatedOther, bRotatedOther, weights),
                        (r, _) => ExactFit(r, bRotated, rotationScale));
                    Score("GetOptimalFrameIsometryMatrix (weighted)",
                        () => other.GetOptimalFrameIsometryMatrix(aRotatedOther, bImproperOther, weights),
                        (r, _) => ExactFit(r, bImproper, isometryScale));
                    Score("GetOptimalSubspaceRotationMatrix",
                        () => other.GetOptimalSubspaceRotationMatrix(aOther, bOther),
                        SameQuality);
                    Score("GetOptimalSubspaceRotationMatrix (weighted)",
                        () => other.GetOptimalSubspaceRotationMatrix(aOther, bOther, weights),
                        SameQuality);
                    Score("AlignBases",
                        () =>
                        {
                            var (aligned, similitudeMatrix) = other.AlignBases(aRotatedOther, bRotatedOther);
                            alignedWitt = c.ColumnsToWitt(aligned);
                            return similitudeMatrix;
                        },
                        (s, _) => RelativeDeviation(alignedWitt!, s * aRotated)
                                + RelativeDeviation(alignedWitt!, bRotated)
                                + MetricIsometryResidual(s));

                    statistics[name].Add(total);
                }
            }
            catch
            {
                statistics.AddAll(10.0);
            }
        }

        PrintResults("Optimal Maps & Alignment vs Exact Fit / Witt Quality (residuals + agreement)", statistics);

        foreach (var (name, _, _) in NamedOthers)
            PrintWorstPerCheck(name, worst[name]);
    }


    // ---------------------------------------------------------------------
    // 8. Subspace construction
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the subspace constructors against the Witt class. Geometric constructions take their vectors, bases
    /// and normals through FromWitt and return through ToWitt. Index-defined constructions are compared number for
    /// number. The frame passed with assumeOrthonormal: true is metric-orthonormal. When a breakdown list is given,
    /// every construction is recorded under its name, so a failing construction can be identified.
    /// First report: dimension mismatch + oriented weight deviation + span mismatch (geometric);
    /// second report: bit mismatches (index-defined).
    /// </summary>
    public void RunSubspaceConstructionBenchmark()
    {
        var mismatchStatistics = new PerSpaceStatistics(Trials);
        var bitStatistics = new PerSpaceStatistics(Trials);
        var columns = Math.Min(Dimensions, 3);
        var planeColumns = Math.Min(2, Dimensions);
        var orthonormalColumns = Math.Min(2, WittSpace.PositiveDimensions);
        var canonicalBreakdown = new List<(string Check, double Error)>();

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var planeBasis = _random.GetMathNetOrthogonalMatrix(Dimensions, planeColumns);

                Matrix<double> planeSkew;
                if (Dimensions >= 2)
                {
                    var a = planeBasis.Column(0);
                    var b1 = planeBasis.Column(1);
                    planeSkew = a.OuterProduct(b1) - b1.OuterProduct(a);
                }
                else
                {
                    planeSkew = new DenseMatrix(1, 1);
                }

                var metricOrthonormal = orthonormalColumns > 0
                    ? RandomStrictOrthonormalFrame(orthonormalColumns)
                    : new DenseMatrix(Dimensions, 0);
                var vectorArray = Enumerable.Range(0, Dimensions).Select(_ => 2.0 * _random.NextDouble() - 1.0).ToArray();

                var inputs = new SubspaceInputs(
                    1.5 + _random.NextDouble(),
                    _random.GetMathNetRealVector(Dimensions),
                    _random.GetMathNetRealVector(Dimensions),
                    _random.GetMathNetRealVector(Dimensions),
                    vectorArray,
                    vectorArray.Take(Math.Max(1, Dimensions - 1)).ToArray(),
                    _random.GetMathNetRealDenseMatrix(Dimensions, columns),
                    metricOrthonormal,
                    planeSkew);

                var (m, b) = SubspaceConstructionErrors(
                    CanonicalSpace, CanonicalFrame, inputs, trial == 0 ? canonicalBreakdown : null);
                mismatchStatistics["Canonical"].Add(m);
                bitStatistics["Canonical"].Add(b);

                (m, b) = SubspaceConstructionErrors(SylvesterSpace, IdentityFrame, inputs);
                mismatchStatistics["Sylvester"].Add(m);
                bitStatistics["Sylvester"].Add(b);
            }
            catch
            {
                mismatchStatistics.AddAll(10.0);
                bitStatistics.AddAll(10.0);
            }
        }

        PrintResults("Subspace Construction vs Witt (dimensions / oriented weight / span)", mismatchStatistics);
        PrintResults("Subspace Construction vs Witt (index-defined constructions, bit mismatches)", bitStatistics);
        PrintBreakdown("Canonical (per construction, trial 0)", canonicalBreakdown);
    }

    /// <summary>
    /// Verifies the subspace constructors against the Witt class. Geometric constructions take their vectors, bases
    /// and normals through FromWitt and return through ToWitt. Index-defined constructions are compared number for
    /// number. The frame passed with assumeOrthonormal: true is metric-orthonormal. The array overload of
    /// BivectorSubspace takes its two coordinate arrays through FromWitt as well. HyperplaneFromEuclideanNormal
    /// is defined through the pseudoscalar, so its orientation follows the pseudoscalar of each representation; the
    /// canonical pseudoscalar is det(H) times the Witt pseudoscalar, and the hyperplane is corrected by that sign.
    /// When a breakdown list is given, every construction is recorded under its name.
    /// First report: dimension mismatch + oriented weight deviation + span mismatch (geometric);
    /// second report: bit mismatches (index-defined).
    /// </summary>
    private (double Mismatch, double Bits) SubspaceConstructionErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        CoordinateFrame c,
        SubspaceInputs inputs,
        List<(string Check, double Error)>? breakdown = null)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var mismatch = 0.0;
        var bits = 0.0;

        void Geometric(string check, QuadraticSubspaceBase actual, QuadraticSubspaceBase expected, double orientation = 1.0)
        {
            var error = SubspaceMismatch(actual, expected, c, orientation);
            mismatch += error;
            breakdown?.Add((check, error));
        }

        void IndexDefined(string check, QuadraticSubspaceBase actual, QuadraticSubspaceBase expected)
        {
            var error = RawSubspaceBitMismatches(actual, expected);
            bits += error;
            breakdown?.Add((check, error));
        }

        // Pseudoscalar orientation of this representation relative to the Witt pseudoscalar: 1 for the identity frame,
        // det(H) for the canonical frame (the transported pseudoscalar is det(H) times the Witt pseudoscalar).
        var pseudoscalarOrientation = ReferenceEquals(c, IdentityFrame) ? 1.0 : (double)Math.Sign(Hadamard.Determinant());

        var fVector = c.FromWitt(inputs.Vector);
        var fSecond = c.FromWitt(inputs.SecondVector);
        var fNormal = c.FromWitt(inputs.Normal);
        var fBasis = c.ColumnsFromWitt(inputs.Basis);
        var fOrthonormal = c.ColumnsFromWitt(inputs.OrthonormalBasis);
        var fPlaneSkew = c.OperatorFromWitt(inputs.PlaneSkewMatrix);

        var fVectorArray = c.FromWitt(RealVector.Build.DenseOfArray(inputs.VectorArray)).ToArray();
        var fSecondArray = c.FromWitt(inputs.SecondVector).ToArray();
        var paddedShort = new double[Dimensions];
        Array.Copy(inputs.ShortArray, paddedShort, inputs.ShortArray.Length);
        var fShortArray = c.FromWitt(RealVector.Build.DenseOfArray(paddedShort)).ToArray();

        // Geometric constructions
        Geometric("Scalar", space.Scalar(inputs.Weight), WittSpace.Scalar(inputs.Weight));
        Geometric("ScalarZero", space.ScalarZero(), WittSpace.ScalarZero());
        Geometric("VectorZero", space.VectorZero(), WittSpace.VectorZero());
        Geometric("Vector(v, w)", space.Vector(fVector, inputs.Weight), WittSpace.Vector(inputs.Vector, inputs.Weight));
        Geometric("Vector(array)", space.Vector(fVectorArray), WittSpace.Vector(inputs.VectorArray));
        Geometric("Vector(short array)", space.Vector(fShortArray), WittSpace.Vector(inputs.ShortArray));
        Geometric("Vector()", space.Vector(), WittSpace.Vector());

        Geometric(
            "HyperplaneFromEuclideanNormal",
            space.HyperplaneFromEuclideanNormal(fNormal, inputs.Weight),
            WittSpace.HyperplaneFromEuclideanNormal(inputs.Normal, inputs.Weight),
            pseudoscalarOrientation);

        Geometric("Subspace(basis)", space.Subspace(fBasis, inputs.Weight), WittSpace.Subspace(inputs.Basis, inputs.Weight));
        Geometric(
            "Subspace(orthonormal)",
            space.Subspace(fOrthonormal, inputs.Weight, assumeOrthonormal: true),
            WittSpace.Subspace(inputs.OrthonormalBasis, inputs.Weight, assumeOrthonormal: true));

        Geometric("SubspaceFromColumns", space.SubspaceFromColumns(fBasis.ToArray()), WittSpace.SubspaceFromColumns(inputs.Basis.ToArray()));
        Geometric(
            "SubspaceFromRows",
            space.SubspaceFromRows(fBasis.Transpose().ToArray()),
            WittSpace.SubspaceFromRows(inputs.Basis.Transpose().ToArray()));
        Geometric(
            "Subspace(IEnumerable)",
            space.Subspace(fBasis.EnumerateColumns().ToList()),
            WittSpace.Subspace(inputs.Basis.EnumerateColumns().ToList()));

        if (Dimensions >= 2)
        {
            Geometric(
                "BivectorSubspace(u, v, w)",
                space.BivectorSubspace(fVector, fSecond, inputs.Weight),
                WittSpace.BivectorSubspace(inputs.Vector, inputs.SecondVector, inputs.Weight));
            Geometric(
                "BivectorSubspace(double[], double[], w)",
                space.BivectorSubspace(fVectorArray, fSecondArray, inputs.Weight),
                WittSpace.BivectorSubspace(inputs.VectorArray, inputs.SecondVector.ToArray(), inputs.Weight));
            Geometric(
                "BivectorSubspaceFromMatrix",
                space.BivectorSubspaceFromMatrix(fPlaneSkew),
                WittSpace.BivectorSubspaceFromMatrix(inputs.PlaneSkewMatrix));
        }

        // Index-defined constructions
        IndexDefined("Pseudoscalar", space.Pseudoscalar(inputs.Weight), WittSpace.Pseudoscalar(inputs.Weight));
        IndexDefined("BasisSubspace(0)", space.BasisSubspace(0), WittSpace.BasisSubspace(0));
        IndexDefined("BasisSubspace(1, w)", space.BasisSubspace(1, inputs.Weight), WittSpace.BasisSubspace(1, inputs.Weight));

        if (Dimensions >= 2)
            IndexDefined("BasisSubspace(0, n−1)", space.BasisSubspace(0, Dimensions - 1), WittSpace.BasisSubspace(0, Dimensions - 1));

        var indices = new[] { 0, Dimensions / 2, Dimensions - 1 }.Distinct().ToArray();
        IndexDefined("BasisSubspace(indices)", space.BasisSubspace(indices), WittSpace.BasisSubspace(indices));

        if (Dimensions == 2)
            IndexDefined("BivectorSubspace2D", space.BivectorSubspace2D(1.5), WittSpace.BivectorSubspace2D(1.5));

        if (Dimensions == 3)
        {
            IndexDefined("BivectorSubspace3D", space.BivectorSubspace3D(1.0, 2.0, 3.0), WittSpace.BivectorSubspace3D(1.0, 2.0, 3.0));
            IndexDefined(
                "Trivector3D",
                space.Trivector3D(LinFloat64Trivector3D.Create(5.0)),
                WittSpace.Trivector3D(LinFloat64Trivector3D.Create(5.0)));
        }

        // ConcatenateBases is compared by span, because the stacked bases are orthonormalised differently.
        var concatenation = space.ConcatenateBases(
            space.Subspace(fOrthonormal, 1.0, assumeOrthonormal: true),
            space.Vector(fVector, inputs.Weight));
        var expectedConcatenation = WittSpace.ConcatenateBases(
            WittSpace.Subspace(inputs.OrthonormalBasis, 1.0, assumeOrthonormal: true),
            WittSpace.Vector(inputs.Vector, inputs.Weight));
        var concatenationError = SpanMismatch(c.ColumnsToWitt(concatenation), expectedConcatenation);
        mismatch += concatenationError;
        breakdown?.Add(("ConcatenateBases (span)", concatenationError));

        return (mismatch, bits);
    }


    // ---------------------------------------------------------------------
    // 9. Basis-subspace catalogues
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies BasisSubspaces() and BasisSubspaces(grade) enumerate the same coordinate blades, in the same order,
    /// as the Witt class. These are index-defined selectors, so they are compared number for number.
    /// Error = count mismatches + bit mismatches of dimensions / weights / basis entries, one sample per representation
    /// </summary>
    public void RunBasisSubspacesCatalogBenchmark()
    {
        var statistics = new PerSpaceStatistics(1);

        statistics["Canonical"].Add(BasisSubspacesCatalogErrors(CanonicalSpace));
        statistics["Sylvester"].Add(BasisSubspacesCatalogErrors(SylvesterSpace));

        PrintResults("Basis Subspace Catalogues vs Witt (bit mismatches)", statistics);
    }

    /// <summary>Runs <see cref="RunBasisSubspacesCatalogBenchmark"/> for one representation.</summary>
    private double BasisSubspacesCatalogErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var err = 0.0;

        var expectedAll = WittSpace.BasisSubspaces().ToList();
        var actualAll = space.BasisSubspaces().ToList();
        err += actualAll.Count == expectedAll.Count ? 0.0 : 1.0;
        for (var i = 0; i < Math.Min(actualAll.Count, expectedAll.Count); i++)
            err += RawSubspaceBitMismatches(actualAll[i], expectedAll[i]);

        for (var grade = 0; grade <= Dimensions; grade++)
        {
            var expectedGrade = WittSpace.BasisSubspaces(grade).ToList();
            var actualGrade = space.BasisSubspaces(grade).ToList();
            err += actualGrade.Count == expectedGrade.Count ? 0.0 : 1.0;
            for (var i = 0; i < Math.Min(actualGrade.Count, expectedGrade.Count); i++)
                err += RawSubspaceBitMismatches(actualGrade[i], expectedGrade[i]);
        }

        return err;
    }


    // ---------------------------------------------------------------------
    // 10. Subspace from blade terms (Pl뿯½cker coordinates)
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies Subspace(IReadOnlyDictionary) reconstructs the same blade as the Witt class. The Pl뿯½cker coordinates
    /// w뿯½det(B[mask, :]) are taken in each class's own coordinates, FromWitt(B) for the other representations, so the
    /// blade is the same geometric object. The empty dictionary (zero subspace) is included.
    /// Error = dimension mismatch + oriented weight deviation + span mismatch, one sample per representation
    /// </summary>
    public void RunSubspaceFromDictionaryBenchmark()
    {
        var mismatchStatistics = new PerSpaceStatistics(Trials);
        var dictionaryTrials = Math.Min(Trials, 20 * (Dimensions + 1));

        if (Dimensions > 62)
        {
            Console.WriteLine($"\nDimension: {Dimensions}, [Subspace From Blade Terms vs Witt] skipped (dimension above the 62-bit mask range).");
            return;
        }

        for (var trial = 0; trial < dictionaryTrials; trial++)
        {
            try
            {
                var grade = trial % (Dimensions + 1);
                var weight = (_random.Next(2) == 0 ? -1.0 : 1.0) * (0.5 + 1.5 * _random.NextDouble());
                var basis = RandomDense(_random, Dimensions, grade);

                mismatchStatistics["Canonical"].Add(SubspaceFromDictionaryErrors(CanonicalSpace, CanonicalFrame, basis, grade, weight));
                mismatchStatistics["Sylvester"].Add(SubspaceFromDictionaryErrors(SylvesterSpace, IdentityFrame, basis, grade, weight));
            }
            catch
            {
                mismatchStatistics.AddAll(10.0);
            }
        }

        PrintResults("Subspace From Blade Terms vs Witt (dimensions / oriented weight / span)", mismatchStatistics);
    }

    /// <summary>Runs one trial of <see cref="RunSubspaceFromDictionaryBenchmark"/> for one representation.</summary>
    private double SubspaceFromDictionaryErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        CoordinateFrame c,
        RealMatrix basis,
        int grade,
        double weight)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var expected = WittSpace.Subspace(PluckerTerms(basis, grade, weight));
        var actual = space.Subspace(PluckerTerms(c.ColumnsFromWitt(basis), grade, weight));

        var empty = new Dictionary<IndexSet, double>();
        var emptySubspace = space.Subspace(empty);
        var expectedEmpty = WittSpace.Subspace(empty);

        return SubspaceMismatch(actual, expected, c)
             + SubspaceMismatch(emptySubspace, expectedEmpty, c);
    }


    // ---------------------------------------------------------------------
    // 11. Bivector construction
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the bivector constructors against the Witt class: ZeroBivector, BivectorFromCoefficientsMatrix,
    /// BivectorFromIsometryGeneratorMatrix, BivectorFromOuterProduct, BivectorFromSubspace, BivectorFromSubspaceSum,
    /// BivectorFromRotorMatrix and BivectorFromRotorSimilitude (the rotor wrapped as a scale-1 proper-rotation
    /// similitude first). Bivectors are 2-tensors, so their coefficient matrices are compared after the
    /// congruence Hᵀ뿯½C뿯½H, the same transport as for linear maps.
    /// Error = 뿯ν ‖C − C_Witt‖_F / max(1, ‖C_Witt‖_F), one sample per representation
    /// </summary>
    public void RunBivectorConstructionBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var inputs = new BivectorInputs(
                    RandomSkew(_random, Dimensions, 1.0),
                    ReferenceExp(0.5 * RandomMetricSkewGenerator(1.0)),
                    _random.GetMathNetRealVector(Dimensions),
                    _random.GetMathNetRealVector(Dimensions),
                    0.5 + 1.5 * _random.NextDouble());

                statistics["Canonical"].Add(BivectorConstructionErrors(CanonicalSpace, CanonicalFrame, inputs));
                statistics["Sylvester"].Add(BivectorConstructionErrors(SylvesterSpace, IdentityFrame, inputs));
            }
            catch
            {
                statistics.AddAll(10.0);
            }
        }

        PrintResults("Bivector Construction vs Witt (relative deviations)", statistics);
    }

    /// <summary>Runs one trial of <see cref="RunBivectorConstructionBenchmark"/> for one representation.</summary>
    private double BivectorConstructionErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        CoordinateFrame c,
        BivectorInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var err = 0.0;

        double Compare(TBivector actual, WittBivector expected) =>
            RelativeDeviation(c.OperatorToWitt(actual.CoefficientsMatrix), expected.CoefficientsMatrix);

        err += Compare(space.ZeroBivector(), WittSpace.ZeroBivector());
        err += Compare(
            space.BivectorFromCoefficientsMatrix(c.OperatorFromWitt(inputs.Coefficients)),
            WittSpace.BivectorFromCoefficientsMatrix(inputs.Coefficients));
        err += Compare(
            space.BivectorFromIsometryGeneratorMatrix(c.OperatorFromWitt(inputs.Coefficients)),
            WittSpace.BivectorFromIsometryGeneratorMatrix(inputs.Coefficients));
        err += Compare(
            space.BivectorFromOuterProduct(c.FromWitt(inputs.U), c.FromWitt(inputs.V)),
            WittSpace.BivectorFromOuterProduct(inputs.U, inputs.V));

        if (Dimensions >= 2)
        {
            var plane = space.BivectorSubspace(c.FromWitt(inputs.U), c.FromWitt(inputs.V), inputs.PlaneWeight);
            var expectedPlane = WittSpace.BivectorSubspace(inputs.U, inputs.V, inputs.PlaneWeight);

            err += Compare(space.BivectorFromSubspace(plane), WittSpace.BivectorFromSubspace(expectedPlane));
            err += Compare(
                space.BivectorFromSubspaceSum(new[] { plane, plane }),
                WittSpace.BivectorFromSubspaceSum(new[] { expectedPlane, expectedPlane }));
        }

        err += Compare(
            space.BivectorFromRotorMatrix(c.OperatorFromWitt(inputs.Rotor)),
            WittSpace.BivectorFromRotorMatrix(inputs.Rotor));

        // The rotor is first wrapped as a scale-1 similitude, which must be a proper rotation because the
        // exponential of a metric-skew generator lies in the identity component.
        err += Compare(
            space.BivectorFromRotorSimilitude(space.SimilitudeFromIsometryMatrix(c.OperatorFromWitt(inputs.Rotor), 1.0)),
            WittSpace.BivectorFromRotorSimilitude(WittSpace.SimilitudeFromIsometryMatrix(inputs.Rotor, 1.0)));

        return err;
    }


    // ---------------------------------------------------------------------
    // 12. Similitude construction
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the similitude constructors against the Witt class: IdentitySimilitude, Similitude(normals, s),
    /// SimilitudeFromBivectorCoefficientsMatrix, SimilitudeFromBivectorIsometryGeneratorMatrix (a metric-skew
    /// generator), SimilitudeFromIsometryMatrix (a metric isometry and a metric reflection product),
    /// SimilitudeFromSimilarityMatrix, SimilitudeFromBivector(plane, s) and SimilitudeFromBivector(TBivector).
    /// The similarity matrices are compared as operators in Witt coordinates. The reflection normals are compared only
    /// for Similitude(normals, s), where the normals are carried over. The factorised normals have a scale and
    /// order that depend on the coordinates, so they are not compared.
    /// Error = 뿯ν [‖R − R_Witt‖_F/max(1, ‖R_Witt‖_F) + |s − s_Witt|/s + normal deviations], one sample per representation
    /// </summary>
    public void RunSimilitudeConstructionBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);
        var planeColumns = Math.Min(2, Dimensions);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var planeBasis = _random.GetMathNetOrthogonalMatrix(Dimensions, planeColumns);

                Matrix<double> planeSkew;
                if (Dimensions >= 2)
                {
                    var a = planeBasis.Column(0);
                    var b = planeBasis.Column(1);
                    planeSkew = 0.4 * (a.OuterProduct(b) - b.OuterProduct(a));
                }
                else
                {
                    planeSkew = new DenseMatrix(1, 1);
                }

                var inputs = new SimilitudeInputs(
                    0.5 + _random.NextDouble(),
                    0.5 + _random.NextDouble(),
                    _random.GetMathNetRealVector(Dimensions),
                    _random.GetMathNetRealVector(Dimensions),
                    RandomMetricSkewGenerator(0.5),
                    planeSkew,
                    _random.GetMathNetRealDenseMatrix(Dimensions, Math.Min(Dimensions, 3)),
                    ReferenceExp(RandomMetricSkewGenerator(0.5)),
                    ReferenceMetricReflectionProduct(
                        _random.GetMathNetRealDenseMatrix(Dimensions, Math.Min(Dimensions, 3))));

                statistics["Canonical"].Add(SimilitudeConstructionErrors(CanonicalSpace, CanonicalFrame, inputs));
                statistics["Sylvester"].Add(SimilitudeConstructionErrors(SylvesterSpace, IdentityFrame, inputs));
            }
            catch
            {
                statistics.AddAll(10.0);
            }
        }

        PrintResults("Similitude Construction vs Witt (relative deviations)", statistics);
    }

    /// <summary>Runs one trial of <see cref="RunSimilitudeConstructionBenchmark"/> for one representation.</summary>
    private double SimilitudeConstructionErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        CoordinateFrame c,
        SimilitudeInputs inputs)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        double Compare(TSimilitude actual, WittSimilitude expected, bool withNormals)
        {
            var err = RelativeDeviation(c.OperatorToWitt(actual.GetSimilarityMatrix()), expected.GetSimilarityMatrix())
                    + RelativeDeviation(actual.ScalingFactor, expected.ScalingFactor);

            if (withNormals)
                err += RelativeDeviation(c.ColumnsToWitt(actual.ReflectionVectorsMatrix), expected.ReflectionVectorsMatrix);

            return err;
        }

        var err = 0.0;

        err += Compare(space.IdentitySimilitude(inputs.Scale), WittSpace.IdentitySimilitude(inputs.Scale), false);
        err += Compare(
            space.Similitude(c.ColumnsFromWitt(inputs.Normals), inputs.Scale),
            WittSpace.Similitude(inputs.Normals, inputs.Scale),
            true);
        err += Compare(
            space.SimilitudeFromBivectorCoefficientsMatrix(c.OperatorFromWitt(inputs.PlaneSkew)),
            WittSpace.SimilitudeFromBivectorCoefficientsMatrix(inputs.PlaneSkew),
            false);
        err += Compare(
            space.SimilitudeFromBivectorIsometryGeneratorMatrix(c.OperatorFromWitt(inputs.Generator)),
            WittSpace.SimilitudeFromBivectorIsometryGeneratorMatrix(inputs.Generator),
            false);
        err += Compare(
            space.SimilitudeFromIsometryMatrix(c.OperatorFromWitt(inputs.Rotor), inputs.Scale),
            WittSpace.SimilitudeFromIsometryMatrix(inputs.Rotor, inputs.Scale),
            false);
        err += Compare(
            space.SimilitudeFromIsometryMatrix(c.OperatorFromWitt(inputs.Improper), inputs.Scale),
            WittSpace.SimilitudeFromIsometryMatrix(inputs.Improper, inputs.Scale),
            false);
        err += Compare(
            space.SimilitudeFromSimilarityMatrix(c.OperatorFromWitt(inputs.Scale * inputs.Rotor)),
            WittSpace.SimilitudeFromSimilarityMatrix(inputs.Scale * inputs.Rotor),
            false);

        if (Dimensions >= 2)
        {
            var plane = space.BivectorSubspace(c.FromWitt(inputs.U), c.FromWitt(inputs.V), inputs.PlaneWeight);
            var expectedPlane = WittSpace.BivectorSubspace(inputs.U, inputs.V, inputs.PlaneWeight);

            err += Compare(
                space.SimilitudeFromBivector(plane, inputs.Scale),
                WittSpace.SimilitudeFromBivector(expectedPlane, inputs.Scale),
                false);
            err += Compare(
                space.SimilitudeFromBivector(space.BivectorFromCoefficientsMatrix(c.OperatorFromWitt(inputs.PlaneSkew))),
                WittSpace.SimilitudeFromBivector(WittSpace.BivectorFromCoefficientsMatrix(inputs.PlaneSkew)),
                false);
        }

        return err;
    }


    // ---------------------------------------------------------------------
    // 13. Generator 뿯↽ coefficient conversion and rotor logarithms
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the conversions against the Witt class: BivectorIsometryGeneratorFromCoefficientsMatrix(C),
    /// BivectorCoefficientsFromIsometryGeneratorMatrix(L) (also for L plus a symmetric perturbation, whose
    /// metric-symmetric part must be discarded the same way), BivectorCoefficientsMatrixFromRotorMatrix(exp(0.2뿯½L))
    /// (the principal logarithm branch) and BivectorIsometryGeneratorMatrixFromRotorMatrix(exp(L)). All are compared
    /// as 2-tensors in Witt coordinates.
    /// Error = 뿯ν ‖result − result_Witt‖_F / max(1, ‖result_Witt‖_F), one sample per representation
    /// </summary>
    public void RunGeneratorConversionBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var coefficients = RandomSkew(_random, Dimensions, 1.0);
                var generator = RandomMetricSkewGenerator(1.0);
                var symmetric = RandomDense(_random, Dimensions, Dimensions) + RandomDense(_random, Dimensions, Dimensions).Transpose();
                var perturbed = generator + 1e-3 * symmetric;
                var smallRotor = ReferenceExp(0.2 * generator);
                var rotor = ReferenceExp(generator);

                foreach (var (name, other, c) in NamedOthers)
                {
                    var err = 0.0;

                    err += RelativeDeviation(
                        c.OperatorToWitt(other.BivectorIsometryGeneratorFromCoefficientsMatrix(c.OperatorFromWitt(coefficients))),
                        WittSpace.BivectorIsometryGeneratorFromCoefficientsMatrix(coefficients));
                    err += RelativeDeviation(
                        c.OperatorToWitt(other.BivectorCoefficientsFromIsometryGeneratorMatrix(c.OperatorFromWitt(generator))),
                        WittSpace.BivectorCoefficientsFromIsometryGeneratorMatrix(generator));
                    err += RelativeDeviation(
                        c.OperatorToWitt(other.BivectorCoefficientsFromIsometryGeneratorMatrix(c.OperatorFromWitt(perturbed))),
                        WittSpace.BivectorCoefficientsFromIsometryGeneratorMatrix(perturbed));
                    err += RelativeDeviation(
                        c.OperatorToWitt(other.BivectorCoefficientsMatrixFromRotorMatrix(c.OperatorFromWitt(smallRotor))),
                        WittSpace.BivectorCoefficientsMatrixFromRotorMatrix(smallRotor));
                    err += RelativeDeviation(
                        c.OperatorToWitt(other.BivectorIsometryGeneratorMatrixFromRotorMatrix(c.OperatorFromWitt(rotor))),
                        WittSpace.BivectorIsometryGeneratorMatrixFromRotorMatrix(rotor));

                    statistics[name].Add(err);
                }
            }
            catch
            {
                statistics.AddAll(10.0);
            }
        }

        PrintResults("Generator Conversion & Rotor Logarithms vs Witt (relative deviations)", statistics);
    }


    // ---------------------------------------------------------------------
    // 14. Eigenspace decompositions
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the eigenspace decompositions on a random linear map and on a diagonalisable map with distinct real
    /// eigenvalues. The map is transported as the operator Hᵀ뿯½A뿯½H.
    /// A defective (Jordan) map is not used here. Its repeated eigenvalue splits by about √eps under rounding, so
    /// whether it is classified as real or as a complex pair depends on rounding noise. That varies with the
    /// coordinates, so the comparison would measure rounding rather than the implementation. The Jordan case is a
    /// same-representation property and belongs in a single-class test.
    /// Eigenvalues are invariant and must match pairwise within 10⁻⁶. The paired subspaces are compared in Witt
    /// coordinates by dimension, oriented weight and span.
    /// Error = unmatched eigenvalues (1 each) + subspace mismatches of the matched pairs, one sample per representation
    /// </summary>
    public void RunEigenspacesBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var map = _random.GetMathNetRealDenseMatrix(Dimensions, Dimensions);
                var separated = SeparatedRealMap();

                statistics["Canonical"].Add(
                    EigenspaceErrors(CanonicalSpace, CanonicalFrame, map) + EigenspaceErrors(CanonicalSpace, CanonicalFrame, separated));
                statistics["Sylvester"].Add(
                    EigenspaceErrors(SylvesterSpace, IdentityFrame, map) + EigenspaceErrors(SylvesterSpace, IdentityFrame, separated));
            }
            catch
            {
                statistics.AddAll(10.0);
            }
        }

        PrintResults("Eigenspace Decompositions vs Witt (eigenvalue pairs + subspace mismatches)", statistics);
    }

    /// <summary>
    /// Q뿯½D뿯½Qᵀ with D = diag(2, 3, …, n + 1) and Q a random orthogonal matrix: n distinct real eigenvalues, each simple,
    /// so the real eigenstructure is stable under rounding.
    /// </summary>
    private Matrix<double> SeparatedRealMap()
    {
        var n = Dimensions;
        var d = new DenseMatrix(n, n);
        for (var i = 0; i < n; i++)
            d[i, i] = i + 2.0;

        var q = _random.GetMathNetOrthogonalMatrix(n);
        return q * (d * q.Transpose());
    }
    
    /// <summary>Runs one decomposition set of <see cref="RunEigenspacesBenchmark"/> for one representation.</summary>
    private double EigenspaceErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        CoordinateFrame c,
        RealMatrix linearMap)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var err = 0.0;
        var mapOther = c.OperatorFromWitt(linearMap);

        err += EigenspaceMismatch(WittSpace.GetStandardEigenspaces(linearMap), space.GetStandardEigenspaces(mapOther), c);
        err += EigenspaceMismatch(WittSpace.GetInvariantEigenspaces(linearMap), space.GetInvariantEigenspaces(mapOther), c);
        err += EigenspaceMismatch(WittSpace.GetGeneralizedEigenspaces(linearMap), space.GetGeneralizedEigenspaces(mapOther), c);

        return err;
    }

    /// <summary>
    /// Greedily pairs each expected eigenvalue with an unused actual key within 10⁻⁶ (relative to the eigenvalue
    /// magnitude) and compares the paired subspaces in Witt coordinates, up to sign: an eigenspace is a subspace, and
    /// the orientation of its stored blade follows the sign convention of the eigenvector basis. Unpaired keys count
    /// 1 each.
    /// </summary>
    private static double EigenspaceMismatch<TExpected, TActual>(
        Dictionary<System.Numerics.Complex, TExpected> expected,
        Dictionary<System.Numerics.Complex, TActual> actual,
        CoordinateFrame c)
        where TExpected : QuadraticSubspaceBase
        where TActual : QuadraticSubspaceBase
    {
        var err = 0.0;
        var actualEntries = actual.ToList();
        var used = new bool[actualEntries.Count];

        foreach (var (lambda, expectedSubspace) in expected)
        {
            var tolerance = 1e-6 * Math.Max(1.0, System.Numerics.Complex.Abs(lambda));

            var index = -1;
            for (var j = 0; j < actualEntries.Count; j++)
            {
                if (used[j]) continue;
                if (System.Numerics.Complex.Abs(actualEntries[j].Key - lambda) <= tolerance)
                {
                    index = j;
                    break;
                }
            }

            if (index < 0)
            {
                err += 1.0;
                continue;
            }

            used[index] = true;
            err += SubspaceMismatch(actualEntries[index].Value, expectedSubspace, c, unoriented: true);
        }

        for (var j = 0; j < actualEntries.Count; j++)
            if (!used[j]) err += 1.0;

        return err;
    }


    // ---------------------------------------------------------------------
    // 15. Random generators
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the random generators with identically seeded Random instances, using the non-default range
    /// (−2, 3) so the (minValue, maxValue) parameters are exercised. Numeric draws are compared number for
    /// number. Metric-dependent draws are compared through the coefficients they generate, transported to Witt
    /// coordinates. RandomSimilitude is checked through its scale and the metric residual Sᵀ뿯½M_W뿯½S − s뿯½뿯½M_W, with S
    /// carried to Witt coordinates, so every representation uses the same metric. The scale is drawn from the seed,
    /// so it is identical for every representation. The parameterless RandomOrthonormalMatrix() uses the shared
    /// default random source, so it is judged by its defining property (orthogonality) instead of a comparison.
    /// The first trial's per-draw breakdown is printed to locate any disagreeing draw.
    /// Error = bit mismatches + deviations + residuals, one sample per representation
    /// </summary>
    public void RunRandomGeneratorBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);
        var grade = Math.Min(2, Math.Max(1, Dimensions - 1));
        var canonicalBreakdown = new List<(string Check, double Error)>();
        var sylvesterBreakdown = new List<(string Check, double Error)>();

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var first = trial == 0;
                statistics["Canonical"].Add(RandomGeneratorErrors(
                    CanonicalSpace, CanonicalFrame, trial, grade, first ? canonicalBreakdown : null));
                statistics["Sylvester"].Add(RandomGeneratorErrors(
                    SylvesterSpace, IdentityFrame, trial, grade, first ? sylvesterBreakdown : null));
            }
            catch
            {
                statistics.AddAll(10.0);
            }
        }

        PrintResults("Random Generators vs Witt (same seed: bit mismatches + deviations + residuals)", statistics);
        PrintBreakdown("Canonical", canonicalBreakdown);
        PrintBreakdown("Sylvester", sylvesterBreakdown);
    }

    /// <summary>
    /// Runs one trial of <see cref="RunRandomGeneratorBenchmark"/> for one representation. The draws use the
    /// non-default range (−2, 3) so the (minValue, maxValue) parameters are exercised on both sides of every
    /// comparison. Metric-dependent draws are not compared raw, because two representations need not use the same
    /// raw definition. The isometry generator is checked by the property that defines it: after transport to Witt
    /// coordinates it must satisfy M_W·L + Lᵀ·M_W = 0. The parameterless RandomOrthonormalMatrix() draws from the
    /// shared default source. It is checked by the property that defines it in this space, AᵀM_WA = M_W after
    /// transport. For an indefinite metric such a matrix is not Euclidean-orthogonal, because boosts have cosh/sinh
    /// entries. RandomSimilitude is checked through its scale and the metric residual SᵀM_WS − s²·M_W, normalised by
    /// ‖S‖², the size of its rounding.
    /// Error = bit mismatches + deviations + residuals, one sample per representation
    /// </summary>
    private double RandomGeneratorErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        CoordinateFrame c,
        int trial,
        int grade,
        List<(string Check, double Error)>? breakdown = null)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var drawSeed = 7919 * (trial + 1) + Dimensions;
        var reflectionCount = Math.Max(1, Math.Min(Dimensions, 1 + trial % 3));
        var scale = 0.5 + new Random(drawSeed + 1).NextDouble();
        var err = 0.0;

        void Check(string check, double value)
        {
            err += value;
            breakdown?.Add((check, value));
        }

        // Non-default ranges, identical on both sides of every comparison
        Check("RandomScalar",
            space.RandomScalar(new Random(drawSeed), -2.0, 3.0).Weight == WittSpace.RandomScalar(new Random(drawSeed), -2.0, 3.0).Weight ? 0.0 : 1.0);

        Check("RandomVector", RawSubspaceBitMismatches(
            space.RandomVector(new Random(drawSeed), -2.0, 3.0),
            WittSpace.RandomVector(new Random(drawSeed), -2.0, 3.0)));

        if (Dimensions >= 2)
            Check("RandomBivectorSubspace", RawSubspaceBitMismatches(
                space.RandomBivectorSubspace(new Random(drawSeed), -2.0, 3.0),
                WittSpace.RandomBivectorSubspace(new Random(drawSeed), -2.0, 3.0)));

        Check("RandomHyperplane", RawSubspaceBitMismatches(
            space.RandomHyperplane(new Random(drawSeed), -2.0, 3.0),
            WittSpace.RandomHyperplane(new Random(drawSeed), -2.0, 3.0)));

        Check("RandomSubspace", RawSubspaceBitMismatches(
            space.RandomSubspace(grade, new Random(drawSeed), -2.0, 3.0),
            WittSpace.RandomSubspace(grade, new Random(drawSeed), -2.0, 3.0)));

        Check("RandomBivector", BitMismatches(
            space.RandomBivector(new Random(drawSeed), -2.0, 3.0).CoefficientsMatrix,
            WittSpace.RandomBivector(new Random(drawSeed), -2.0, 3.0).CoefficientsMatrix));

        // Metric-skew property in Witt coordinates, independent of how each class defines its raw draw
        var generatorWitt = c.OperatorToWitt(space.RandomBivectorIsometryGeneratorMatrix(new Random(drawSeed), -2.0, 3.0));
        Check("RandomBivectorIsometryGenerator",
            (WittMetric * generatorWitt + generatorWitt.Transpose() * WittMetric).FrobeniusNorm()
            / Math.Max(1.0, generatorWitt.FrobeniusNorm()));

        Check("RandomOrthonormalMatrix", RelativeDeviation(
            c.OperatorToWitt(space.RandomOrthonormalMatrix(new Random(drawSeed), -2.0, 3.0)),
            WittSpace.RandomOrthonormalMatrix(new Random(drawSeed), -2.0, 3.0)));

        // The parameterless overload draws from the shared default source, so it is judged by the metric isometry
        // property, not by Euclidean orthogonality
        Check("RandomOrthonormalMatrix()", MetricIsometryResidual(c.OperatorToWitt(space.RandomOrthonormalMatrix())));

        var similitude = space.RandomSimilitude(new Random(drawSeed), reflectionCount, scale);
        var similarityWitt = c.OperatorToWitt(similitude.GetSimilarityMatrix());
        var similarityNorm = similarityWitt.FrobeniusNorm();

        Check("RandomSimilitude scale", Math.Abs(similitude.ScalingFactor - scale) / scale);
        Check("RandomSimilitude residual",
            (similarityWitt.Transpose() * WittMetric * similarityWitt - (scale * scale) * WittMetric).FrobeniusNorm()
            / Math.Max(1.0, similarityNorm * similarityNorm));

        return err;
    }

    /// <summary>Prints the per-draw errors of the first trial of one representation.</summary>
    private static void PrintBreakdown(string name, List<(string Check, double Error)> entries)
    {
        Console.WriteLine($"  {name} draw breakdown (trial 0):");
        foreach (var (check, error) in entries)
            Console.WriteLine($"    {check,-32} {error,12:E5}");
        Console.WriteLine();
    }


    /// <summary>
    /// True when the operator has a real negative eigenvalue within tolerance, that is, it lies on the branch cut of
    /// the principal logarithm. Products of metric reflections and −I always have eigenvalue −1 in this class.
    /// </summary>
    private static bool HasEigenvalueOnNegativeAxis(RealMatrix op, double tolerance = 1e-8)
    {
        var eigenvalues = op.Evd().EigenValues;
        for (var i = 0; i < eigenvalues.Count; i++)
        {
            var lambda = eigenvalues[i];
            var scale = Math.Max(1.0, System.Numerics.Complex.Abs(lambda));
            if (lambda.Real < 0.0 && Math.Abs(lambda.Imaginary) <= tolerance * scale)
                return true;
        }

        return false;
    }

    /// <summary>‖map뿯½a − target‖_F in Witt coordinates: the residual of a fit, zero for an exact solution.</summary>
    private static double FitResidual(RealMatrix map, RealMatrix a, RealMatrix target)
        => (map * a - target).FrobeniusNorm();

    // ---------------------------------------------------------------------
    // 16. Metric coordinate transforms and GA text export
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies that GetMetricCoordinateTransform is available in the same cases as the Witt class (for an indefinite
    /// metric none of the representations has a transform) and that ToGaText and ToGaLaTeX produce the same strings
    /// for the same numeric vector, both with the default subscripts and with an explicit basisSubscripts array.
    /// The text renders each class's coordinates, so it is compared number for number.
    /// Error = availability disagreement + relative transform deviation + text mismatches, one sample per representation
    /// </summary>
    public void RunCoordinateTransformTextBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var vector = _random.GetMathNetRealVector(Dimensions);

                statistics["Canonical"].Add(CoordinateTransformTextErrors(CanonicalSpace, vector));
                statistics["Sylvester"].Add(CoordinateTransformTextErrors(SylvesterSpace, vector));
            }
            catch
            {
                statistics.AddAll(10.0);
            }
        }

        PrintResults("Coordinate Transform & GA Text vs Witt (deviations + text mismatches)", statistics);
    }

    /// <summary>Runs one trial of <see cref="RunCoordinateTransformTextBenchmark"/> for one representation.</summary>
    private double CoordinateTransformTextErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        RealVector vector)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var err = 0.0;

        var transform = space.GetMetricCoordinateTransform();
        var expectedTransform = WittSpace.GetMetricCoordinateTransform();

        err += (transform is null) == (expectedTransform is null) ? 0.0 : 1.0;
        if (transform is not null && expectedTransform is not null)
            err += RelativeDeviation(transform, expectedTransform);

        err += space.ToGaText(vector) == WittSpace.ToGaText(vector) ? 0.0 : 1.0;
        err += space.ToGaLaTeX(vector) == WittSpace.ToGaLaTeX(vector) ? 0.0 : 1.0;

        // The basisSubscripts parameter must be honoured identically by every representation
        var subscripts = Enumerable.Range(1, Dimensions).Select(i => $"{{{i}}}").ToArray();
        err += space.ToGaText(vector, subscripts) == WittSpace.ToGaText(vector, subscripts) ? 0.0 : 1.0;
        err += space.ToGaLaTeX(vector, subscripts) == WittSpace.ToGaLaTeX(vector, subscripts) ? 0.0 : 1.0;

        return err;
    }


    // ---------------------------------------------------------------------
    // 17. Sylvester conversion with an explicit orthogonal frame
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies ToSylvesterSpace(orthogonalMatrix) with a non-null orthogonal matrix Q, for every representation
    /// including the Witt reference. The conversion is a congruence: the metric of the converted space must equal
    /// Q뿯½M뿯½Qᵀ, where M is the metric of the source space in its own coordinates (for the Witt class the frame is
    /// U뿯½H, so the converted metric is U뿯½M_W뿯½Uᵀ). Q is drawn in Witt coordinates and transported into each
    /// representation's coordinates, and the result is brought back to Witt coordinates for the comparison.
    /// Error = relative deviation of the converted metric from the congruence, one sample per representation
    /// </summary>
    public void RunSylvesterConversionBenchmark()
    {
        var statistics = new PerSpaceStatistics(Trials);
        var wittStatistics = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                var u = _random.GetMathNetOrthogonalMatrix(Dimensions);
                var expected = u * WittMetric * u.Transpose();

                wittStatistics.Add(RelativeDeviation(
                    WittSpace.ToSylvesterSpace(u).GetMetricMatrix(),
                    expected));

                foreach (var (name, other, c) in NamedOthers)
                {
                    // The orthogonal matrix in the representation's own coordinates, and the converted metric
                    // brought back to Witt coordinates. The Sylvester frame is the identity, so its Q is u itself.
                    var converted = other switch
                    {
                        CanonicalQuadraticSpace canonicalSpace =>
                            canonicalSpace.ToSylvesterSpace(c.OperatorFromWitt(u)).GetMetricMatrix(),
                        SylvesterQuadraticSpace sylvesterSpace =>
                            sylvesterSpace.ToSylvesterSpace(u).GetMetricMatrix(),
                        _ => throw new ArgumentOutOfRangeException(nameof(name))
                    };

                    statistics[name].Add(RelativeDeviation(
                        c.OperatorToWitt(converted),
                        expected));
                }
            }
            catch
            {
                statistics.AddAll(10.0);
                wittStatistics.Add(10.0);
            }
        }

        PrintResults("Sylvester Conversion with Explicit Frame vs Congruence (relative deviations)", statistics);

        Console.WriteLine(
            $"  {"Witt ref",-9} | min {wittStatistics.GetMin(),12:E5} | median {wittStatistics.GetMedian(),12:E5} | max {wittStatistics.GetMax(),12:E5}{(wittStatistics.GetMax() > DisplayTolerance ? "  [> display tolerance]" : string.Empty)}");
        Console.WriteLine();
    }


    // ---------------------------------------------------------------------
    // 18. Sylvester base-space coordinate maps and metric orthogonalisation
    // ---------------------------------------------------------------------

    /// <summary>
    /// Verifies the Sylvester-specific coordinate API against the Hadamard correspondence. The base coordinates of
    /// the Sylvester space built from the Witt space are the canonical coordinates, so every Map*ToBaseSpace member
    /// must agree with the Hadamard transport of the same operand (Hᵀ뿯½x for vectors and column frames, Hᵀ뿯½A뿯½H for
    /// operators, bilinear forms and bivector coefficient matrices), every Map*FromBaseSpace member with the inverse
    /// transport, and the MapToDiagonal / MapFromDiagonal aliases with the same maps.
    /// GetMetricOrthogonalBasis and GetMetricOrthogonalBasisViaMgs are judged by their defining properties: the
    /// output spans the input columns, and its metric Gram matrix is diagonal. The MGS input is built so that no
    /// metric norm can vanish: an M-orthonormal frame taken from the larger sign block of H, right-multiplied by an
    /// upper-triangular factor whose diagonal is bounded away from zero.
    /// Error = relative deviations + span residuals + off-diagonal Gram residuals, one sample per trial
    /// </summary>
    public void RunSylvesterBaseSpaceMapBenchmark()
    {
        var statistics = new DataStatistics(Trials);
        var columns = Math.Min(3, Dimensions);

        for (var trial = 0; trial < Trials; trial++)
        {
            try
            {
                statistics.Add(SylvesterBaseSpaceMapErrors(columns));
            }
            catch
            {
                statistics.Add(10.0);
            }
        }

        Console.WriteLine($"\n[{SpaceName}] Dimension: {Dimensions}, [Sylvester Base-Space Maps & Metric Orthogonalisation vs Hadamard Transport]");

        var maxError = statistics.GetMax();
        var flag = maxError > DisplayTolerance ? "  [> display tolerance]" : string.Empty;
        Console.WriteLine(
            $"  {"Sylvester",-9} | min {statistics.GetMin(),12:E5} | median {statistics.GetMedian(),12:E5} | max {maxError,12:E5} | outlier-ratio {statistics.GetModifiedZScoreOutlierRatio(),9:E5}{flag}");

        Console.WriteLine();
    }

    /// <summary>Runs one trial of <see cref="RunSylvesterBaseSpaceMapBenchmark"/>.</summary>
    private double SylvesterBaseSpaceMapErrors(int columns)
    {
        var n = Dimensions;
        var err = 0.0;

        // Random operands in Witt (user) coordinates
        var v = DenseVector.OfArray(RandomWideRangeArray(_random, n));
        var columnFrame = RandomDense(_random, n, columns);
        var op = RandomDense(_random, n, n);
        var symmetric = RandomDense(_random, n, n) + RandomDense(_random, n, n).Transpose();
        var skew = RandomSkew(_random, n, 1.0);

        // Base-space maps versus the Hadamard transport, and the round trip through the base space
        err += RelativeDeviation(SylvesterSpace.MapVectorToBaseSpace(v), CanonicalFrame.FromWitt(v));
        err += RelativeDeviation(SylvesterSpace.MapVectorFromBaseSpace(CanonicalFrame.FromWitt(v)), v);
        err += RelativeDeviation(SylvesterSpace.MapColumnVectorsToBaseSpace(columnFrame), CanonicalFrame.ColumnsFromWitt(columnFrame));
        err += RelativeDeviation(SylvesterSpace.MapColumnVectorsFromBaseSpace(CanonicalFrame.ColumnsFromWitt(columnFrame)), columnFrame);
        err += RelativeDeviation(SylvesterSpace.MapOperatorToBaseSpace(op), CanonicalFrame.OperatorFromWitt(op));
        err += RelativeDeviation(SylvesterSpace.MapOperatorFromBaseSpace(CanonicalFrame.OperatorFromWitt(op)), op);
        err += RelativeDeviation(SylvesterSpace.MapBilinearFormToBaseSpace(symmetric), CanonicalFrame.OperatorFromWitt(symmetric));
        err += RelativeDeviation(SylvesterSpace.MapBilinearFormFromBaseSpace(CanonicalFrame.OperatorFromWitt(symmetric)), symmetric);
        err += RelativeDeviation(SylvesterSpace.MapBivectorToBaseSpace(skew), CanonicalFrame.OperatorFromWitt(skew));
        err += RelativeDeviation(SylvesterSpace.MapBivectorFromBaseSpace(CanonicalFrame.OperatorFromWitt(skew)), skew);

        // The diagonal aliases forward to the same maps
        err += RelativeDeviation(SylvesterSpace.MapToDiagonal(v), CanonicalFrame.FromWitt(v));
        err += RelativeDeviation(SylvesterSpace.MapFromDiagonal(CanonicalFrame.FromWitt(v)), v);
        err += RelativeDeviation(SylvesterSpace.MapToDiagonal(columnFrame), CanonicalFrame.ColumnsFromWitt(columnFrame));
        err += RelativeDeviation(SylvesterSpace.MapFromDiagonal(CanonicalFrame.ColumnsFromWitt(columnFrame)), columnFrame);

        // Metric orthogonalisation, judged by span preservation and a diagonal metric Gram matrix
        double OffDiagonalGramResidual(RealMatrix basis)
        {
            var gram = SylvesterSpace.GetMetricGramMatrix(basis);
            var scale = Math.Max(1.0, gram.FrobeniusNorm());
            var offDiagonalSq = 0.0;
            for (var i = 0; i < gram.RowCount; i++)
                for (var j = 0; j < gram.ColumnCount; j++)
                    if (i != j)
                        offDiagonalSq += gram[i, j] * gram[i, j];
            return Math.Sqrt(offDiagonalSq) / scale;
        }

        // The spectral orthogonaliser never rejects an input
        var dense = RandomDense(_random, n, columns);
        var spectral = SylvesterSpace.GetMetricOrthogonalBasis(dense);
        err += SpanMismatch(spectral, dense);
        err += OffDiagonalGramResidual(spectral);

        // The MGS input: an M-orthonormal frame from the larger sign block of H (columns 0..p−1 are the positive
        // directions, columns p..p+q−1 the negative ones), times an upper-triangular factor with a bounded diagonal.
        // Every intermediate metric norm then stays at |t_ii| ≥ 1/4, so the null-column guard cannot trigger.
        var positive = WittSpace.PositiveDimensions;
        var negative = WittSpace.NegativeDimensions;
        var blockColumns = Math.Min(columns, Math.Max(positive, negative));
        var blockStart = negative > positive ? positive : 0;
        var block = Hadamard.SubMatrix(0, n, blockStart, blockColumns);
        var rotation = _random.GetMathNetOrthogonalMatrix(blockColumns, blockColumns);
        var frame = block * rotation;

        var upper = new DenseMatrix(blockColumns, blockColumns);
        for (var i = 0; i < blockColumns; i++)
        {
            upper[i, i] = 0.5 + _random.NextDouble();
            for (var j = i + 1; j < blockColumns; j++)
                upper[i, j] = 2.0 * _random.NextDouble() - 1.0;
        }
        var mgsInput = frame * upper;

        var mgs = SylvesterSpace.GetMetricOrthogonalBasisViaMgs(mgsInput);
        err += SpanMismatch(mgs, mgsInput);
        err += OffDiagonalGramResidual(mgs);

        return err;
    }


    // ---------------------------------------------------------------------
    // Shared inputs of the generic per-representation helpers
    // ---------------------------------------------------------------------

    /// <summary>Inputs of <see cref="SubspaceConstructionErrors"/>, drawn once per trial in Witt coordinates.</summary>
    private readonly record struct SubspaceInputs(
        double Weight,
        RealVector Vector,
        RealVector SecondVector,
        RealVector Normal,
        double[] VectorArray,
        double[] ShortArray,
        Matrix<double> Basis,
        Matrix<double> OrthonormalBasis,
        Matrix<double> PlaneSkewMatrix);

    /// <summary>Inputs of <see cref="BivectorConstructionErrors"/>, in Witt coordinates.</summary>
    private readonly record struct BivectorInputs(
        Matrix<double> Coefficients,
        Matrix<double> Rotor,
        RealVector U,
        RealVector V,
        double PlaneWeight);

    /// <summary>Inputs of <see cref="SimilitudeConstructionErrors"/>, in Witt coordinates.</summary>
    private readonly record struct SimilitudeInputs(
        double Scale,
        double PlaneWeight,
        RealVector U,
        RealVector V,
        Matrix<double> Generator,
        Matrix<double> PlaneSkew,
        Matrix<double> Normals,
        Matrix<double> Rotor,
        Matrix<double> Improper);


    // ---------------------------------------------------------------------
    // Reference implementations (independent of the code under test)
    // ---------------------------------------------------------------------

    /// <summary>
    /// A random metric-skew generator L = C뿯½M_W, with C a random Euclidean skew matrix. It satisfies M뿯½L + Lᵀ뿯½M = 0
    /// because M is symmetric and Cᵀ = −C, so exp(L) is a metric isometry.
    /// </summary>
    private RealMatrix RandomMetricSkewGenerator(double frobeniusNorm) =>
        RandomSkew(_random, Dimensions, frobeniusNorm) * WittMetric;

    /// <summary>Metric reflection H(n) = I − 2뿯½n뿯½(Mn)ᵀ/뿯➽n, n뿯➽, written directly from the formula.</summary>
    private RealMatrix ReferenceMetricReflection(RealVector normal)
    {
        var metricNormal = WittMetric * normal;
        return DenseMatrix.CreateIdentity(Dimensions) - (2.0 / normal.DotProduct(metricNormal)) * normal.OuterProduct(metricNormal);
    }

    /// <summary>
    /// H(n₀)·H(n₁)⋯H(n_{k−1}) with metric reflections H(n). A normal close to the null cone, with
    /// |⟨n, n⟩| &lt; ‖n‖²/4, gives a reflection with a huge norm. Every comparison that uses it then measures the
    /// conditioning of the input instead of the implementation. Such a normal is replaced by n + M_W·n. Because
    /// M_W² = I, this is twice the projection onto the +1 eigenspace of M_W, so its metric norm equals its squared
    /// Euclidean norm. The replacement is deterministic, so every representation sees the same input.
    /// </summary>
    private RealMatrix ReferenceMetricReflectionProduct(Matrix<double> normals)
    {
        RealMatrix result = DenseMatrix.CreateIdentity(Dimensions);

        for (var column = 0; column < normals.ColumnCount; column++)
        {
            var normal = normals.Column(column);
            var metricNormal = WittMetric * normal;

            if (Math.Abs(normal.DotProduct(metricNormal)) < 0.25 * normal.DotProduct(normal))
                normal = normal + metricNormal;

            result *= ReferenceMetricReflection(normal);
        }

        return result;
    }


    /// <summary>‖AᵀM_WA − M_W‖_F / max(1, ‖A‖_F²) for a map in Witt coordinates: 0 for an exact metric isometry.</summary>
    private double MetricIsometryResidual(RealMatrix map)
    {
        var norm = map.FrobeniusNorm();
        return (map.TransposeThisAndMultiply(WittMetric * map) - WittMetric).FrobeniusNorm() / Math.Max(1.0, norm * norm);
    }


    /// <summary>The result of a Witt reference computation, or null when it throws.</summary>
    private static RealMatrix? TryReference(Func<RealMatrix> compute)
    {
        try
        {
            return compute();
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return null;
        }
    }


    /// <summary>Euclidean orthonormal basis of span(frame): the leading left singular vectors.</summary>
    private static RealMatrix EuclideanOrthonormalBasis(RealMatrix frame)
        => frame.Svd(computeVectors: true).U.SubMatrix(0, frame.RowCount, 0, frame.ColumnCount);


    /// <summary>Prints the worst value of each check over all trials of one representation.</summary>
    private void PrintWorstPerCheck(string name, IReadOnlyDictionary<string, double> worst)
    {
        Console.WriteLine($"  {name} worst per check (all trials):");
        foreach (var (check, error) in worst)
            Console.WriteLine($"    {check,-44} {error,12:E5}{(error > DisplayTolerance ? "  [> display tolerance]" : string.Empty)}");
        Console.WriteLine();
    }


    /// <summary>
    /// uᵀ·M·v in double-double arithmetic. Every product mᵢⱼ·vⱼ and uᵢ·(mᵢⱼ·vⱼ) is split exactly with a fused
    /// multiply-add, and the terms are summed with TwoSum. The result (Hi, Lo) satisfies Hi = fl(Hi + Lo) and is
    /// accurate to about eps·|result| + eps²·Σ|uᵢ·mᵢⱼ·vⱼ|. That is far below the double-precision errors measured here.
    /// </summary>
    private static (double Hi, double Lo) CompensatedBilinear(RealMatrix metric, RealVector u, RealVector v)
    {
        var n = u.Count;
        var hi = 0.0;
        var lo = 0.0;

        for (var i = 0; i < n; i++)
        {
            var ui = u[i];
            if (ui == 0.0) continue;

            for (var j = 0; j < n; j++)
            {
                var mij = metric[i, j];
                if (mij == 0.0) continue;

                // mᵢⱼ·vⱼ = p + pError exactly; uᵢ·p = t + tError exactly; uᵢ·pError is second order
                var vj = v[j];
                var p = mij * vj;
                var pError = Math.FusedMultiplyAdd(mij, vj, -p);
                var t = ui * p;
                var tError = Math.FusedMultiplyAdd(ui, p, -t) + ui * pError;

                AccumulateTwoSum(ref hi, ref lo, t, tError);
            }
        }

        var value = hi + lo;
        return (value, lo - (value - hi));
    }


    /// <summary>Gram matrix BᵀMB with every entry evaluated by <see cref="CompensatedBilinear"/>.</summary>
    private static DenseMatrix CompensatedGram(RealMatrix metric, RealMatrix basis)
    {
        var k = basis.ColumnCount;
        var gram = new DenseMatrix(k, k);

        for (var j = 0; j < k; j++)
        for (var i = 0; i <= j; i++)
        {
            var value = CompensatedBilinear(metric, basis.Column(i), basis.Column(j)).Hi;
            gram[i, j] = value;
            gram[j, i] = value;
        }

        return gram;
    }


    /// <summary>M·X with every entry accumulated in double-double and rounded once.</summary>
    private static DenseMatrix CompensatedProduct(RealMatrix metric, RealMatrix columns)
    {
        var n = metric.RowCount;
        var k = columns.ColumnCount;
        var result = new DenseMatrix(n, k);

        for (var column = 0; column < k; column++)
        for (var i = 0; i < n; i++)
        {
            var hi = 0.0;
            var lo = 0.0;

            for (var j = 0; j < n; j++)
            {
                var mij = metric[i, j];
                if (mij == 0.0) continue;

                var xj = columns[j, column];
                var p = mij * xj;
                AccumulateTwoSum(ref hi, ref lo, p, Math.FusedMultiplyAdd(mij, xj, -p));
            }

            result[i, column] = hi + lo;
        }

        return result;
    }


    /// <summary>Sum of double-double values, accumulated with TwoSum and rounded once.</summary>
    private static double DoubleDoubleSum(params (double Hi, double Lo)[] terms)
    {
        var hi = 0.0;
        var lo = 0.0;

        foreach (var (termHi, termLo) in terms)
            AccumulateTwoSum(ref hi, ref lo, termHi, termLo);

        return hi + lo;
    }


    /// <summary>
    /// Adds term + termError to the running double-double (hi, lo). TwoSum recovers the rounding error of hi + term
    /// exactly, and that error is added to lo together with termError.
    /// </summary>
    private static void AccumulateTwoSum(ref double hi, ref double lo, double term, double termError)
    {
        var sum = hi + term;
        var z = sum - hi;
        lo += (hi - (sum - z)) + (term - z) + termError;
        hi = sum;
    }

    /// <summary>
    /// A strictly metric-orthonormal frame, FᵀMF = I, with Euclidean-orthonormal columns. The positive columns of H
    /// (indices 0 … PositiveDimensions − 1) have metric norm +1, and a random orthogonal rotation of that block keeps
    /// them metric-orthonormal.
    /// </summary>
    private RealMatrix RandomStrictOrthonormalFrame(int columns)
    {
        var positive = WittSpace.PositiveDimensions;
        var positiveBlock = Hadamard.SubMatrix(0, Dimensions, 0, positive);
        var rotation = _random.GetMathNetOrthogonalMatrix(positive, columns);

        return positiveBlock * rotation;
    }

    /// <summary>
    /// exp(A) by scaling and squaring a Taylor series: A is scaled by 2⁻뿯ʽ so that ‖A뿯½2⁻뿯ʽ‖뿯₽ ≤ 뿯½, the series is summed
    /// until the next term is negligible, and the result is squared s times.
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

    /// <summary>Uniform matrix with entries in [−1, 1].</summary>
    private static DenseMatrix RandomDense(Random random, int rows, int columns)
    {
        var a = new DenseMatrix(rows, columns);
        for (var j = 0; j < columns; j++)
            for (var i = 0; i < rows; i++)
                a[i, j] = 2.0 * random.NextDouble() - 1.0;

        return a;
    }

    /// <summary>Random entries of random sign and magnitude 10^[−8, 8]: summation-order differences become visible.</summary>
    private static double[] RandomWideRangeArray(Random random, int n)
    {
        var values = new double[n];
        for (var i = 0; i < n; i++)
        {
            var sign = random.Next(2) == 0 ? -1.0 : 1.0;
            values[i] = sign * (0.5 + random.NextDouble()) * Math.Pow(10.0, 16.0 * random.NextDouble() - 8.0);
        }

        return values;
    }

    /// <summary>det of the k뿯½k submatrix of rows in mask (ascending), all k columns; 1 for k = 0.</summary>
    private static double Minor(Matrix<double> basis, ulong mask, int k)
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
    /// Pl뿯½cker coordinates w뿯½det(B[mask, :]) of the blade w뿯½∧B, for every index set of the given grade, in the
    /// coordinates in which B is given.
    /// </summary>
    private Dictionary<IndexSet, double> PluckerTerms(RealMatrix basis, int grade, double weight)
    {
        var terms = new Dictionary<IndexSet, double>();

        for (var mask = 0UL; mask < 1UL << Dimensions; mask++)
            if (System.Numerics.BitOperations.PopCount(mask) == grade)
                terms[IndexSet.CreateFromUInt64Pattern(mask)] = weight * Minor(basis, mask, grade);

        return terms;
    }

    /// <summary>
    /// Q뿯½J뿯½Qᵀ with J upper triangular: a 2뿯½2 Jordan block at 0.5 followed by the distinct eigenvalues 2, 3, …, and Q a
    /// random orthogonal matrix. The eigenvalue 0.5 has algebraic multiplicity 2 and geometric multiplicity 1.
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


    // ---------------------------------------------------------------------
    // Comparison helpers
    // ---------------------------------------------------------------------

    /// <summary>‖actual − expected‖_F / max(1, ‖expected‖_F): 0 exactly when the matrices are identical.</summary>
    private static double RelativeDeviation(Matrix<double> actual, Matrix<double> expected)
        => (actual - expected).FrobeniusNorm() / Math.Max(1.0, expected.FrobeniusNorm());

    /// <summary>‖actual − expected‖뿯₽ / max(1, ‖expected‖뿯₽): 0 exactly when the vectors are identical.</summary>
    private static double RelativeDeviation(Vector<double> actual, Vector<double> expected)
        => (actual - expected).L2Norm() / Math.Max(1.0, expected.L2Norm());

    /// <summary>|actual − expected| / max(1, |expected|).</summary>
    private static double RelativeDeviation(double actual, double expected)
        => Math.Abs(actual - expected) / Math.Max(1.0, Math.Abs(expected));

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

    /// <summary>
    /// The sign of a blade relative to a reference basis. If candidate and reference span the same k-plane with
    /// orthonormal bases, ∧candidate = det(referenceᵀ뿯½candidate)뿯½∧reference, so the weight of the candidate is
    /// returned in the orientation of the reference.
    /// </summary>
    private static double OrientedWeight(RealMatrix referenceBasis, RealMatrix candidateBasis, double candidateWeight)
    {
        if (referenceBasis.ColumnCount == 0 || referenceBasis.ColumnCount != candidateBasis.ColumnCount)
            return candidateWeight;

        var orientation = referenceBasis.TransposeThisAndMultiply(candidateBasis).Determinant();
        return orientation < 0.0 ? -candidateWeight : candidateWeight;
    }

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
    /// Subspace equality in Witt coordinates, compared through Pl뿯½cker coordinates w뿯½det(B[mask, :]). These are
    /// independent of the basis chosen to span the subspace, so a basis that is not orthonormal does not change the
    /// result. The actual subspace is brought back through ToWitt and multiplied by the orientation factor first:
    /// 1 when the representation's pseudoscalar agrees with the Witt pseudoscalar, det(H) when it does not.
    /// When unoriented is set, the blade is compared up to sign, for subspaces whose orientation is a storage
    /// convention (eigenspaces) rather than part of their definition.
    /// Error = dimension mismatch + span/weight deviation (2 when the dimensions differ)
    /// </summary>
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

        var actualPlucker = PluckerCoordinates(c.ColumnsToWitt(actual.BasisMatrix), actual.Weight) * orientation;
        var expectedPlucker = PluckerCoordinates(expected.BasisMatrix, expected.Weight);

        var deviation = unoriented
            ? Math.Min((actualPlucker - expectedPlucker).L2Norm(), (actualPlucker + expectedPlucker).L2Norm())
              / Math.Max(1.0, expectedPlucker.L2Norm())
            : RelativeDeviation(actualPlucker, expectedPlucker);

        return dimensionError + deviation;
    }

    /// <summary>
    /// Pl뿯½cker coordinates w뿯½det(B[mask, :]) of the blade w뿯½∧B, for every index set of the grade of B (the column
    /// count). A grade-0 subspace is the scalar w.
    /// </summary>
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
    
    /// <summary>
    /// Bit-level subspace comparison for index-defined constructions: dimension mismatch + weight difference + basis
    /// entry mismatches.
    /// </summary>
    private static double RawSubspaceBitMismatches(QuadraticSubspaceBase actual, QuadraticSubspaceBase expected)
        => (actual.SubspaceDimensions == expected.SubspaceDimensions ? 0.0 : 1.0)
         + (actual.Weight == expected.Weight ? 0.0 : 1.0)
         + BitMismatches(actual.BasisMatrix, expected.BasisMatrix);


    // ---------------------------------------------------------------------
    // Coordinate frames
    // ---------------------------------------------------------------------

    /// <summary>
    /// The coordinate correspondence between the Witt reference and one representation. ToWitt maps the
    /// representation's coordinates to Witt coordinates (H, or the identity); FromWitt is its inverse (Hᵀ, or the
    /// identity). Operators, bivector coefficient matrices and metric matrices are transported by the congruence
    /// A 뿯↽ H뿯½A뿯½Hᵀ; vectors and frames are transported by left multiplication.
    /// </summary>
    private sealed class CoordinateFrame
    {
        private readonly RealMatrix? _toWitt;
        private readonly RealMatrix? _fromWitt;

        public CoordinateFrame(RealMatrix? hadamard)
        {
            _toWitt = hadamard;
            _fromWitt = hadamard?.Transpose();
        }

        /// <summary>The frame of a representation that already uses Witt coordinates.</summary>
        public static CoordinateFrame Identity { get; } = new(null);

        public RealVector ToWitt(RealVector x) => _toWitt is null ? x : _toWitt * x;

        public RealVector FromWitt(RealVector x) => _fromWitt is null ? x : _fromWitt * x;

        public RealMatrix ColumnsToWitt(RealMatrix columns) => _toWitt is null ? columns : _toWitt * columns;

        public RealMatrix ColumnsFromWitt(RealMatrix columns) => _fromWitt is null ? columns : _fromWitt * columns;

        public RealMatrix OperatorToWitt(RealMatrix op) => _toWitt is null ? op : _toWitt * op * _fromWitt!;

        public RealMatrix OperatorFromWitt(RealMatrix op) => _fromWitt is null ? op : _fromWitt * op * _toWitt!;
    }


    // ---------------------------------------------------------------------
    // Reporting
    // ---------------------------------------------------------------------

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

    /// <summary>
    /// Prints the measured error of each compared representation on its own line, also when the error is zero, so the
    /// agreement with the Witt class is visible. A representation whose maximum error exceeds DisplayTolerance is flagged.
    /// </summary>
    private void PrintResults(string testName, PerSpaceStatistics statistics)
    {
        Console.WriteLine($"\n[{SpaceName}] Dimension: {Dimensions}, [{testName}]");

        foreach (var (name, _, _) in NamedOthers)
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
