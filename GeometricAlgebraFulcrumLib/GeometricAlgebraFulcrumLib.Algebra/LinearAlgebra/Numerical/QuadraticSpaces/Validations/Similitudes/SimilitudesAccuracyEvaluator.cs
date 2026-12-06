// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator

using System.Collections;
using System.Numerics;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float256;
using GeometricAlgebraFulcrumLib.Utilities.Text.Loggers;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Similitudes;

using RealMatrix = Matrix<double>;
using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

/// <summary>
/// Accuracy evaluator for the shared similitude API of the quadratic-space representations. WittSimilitude,
/// SylvesterSimilitude and CanonicalSimilitude are contestants on equal terms, each scored against a double-double oracle
/// that evaluates the defining formula of every operation (reflection chains, conjugations, outermorphisms, spans,
/// decisions, eigen-structure and logarithms). For the Euclidean metric a fourth contestant, EuclideanSimilitude, joins
/// them on the same terms: the identity metric of its space is the canonical metric of that configuration, so it shares
/// the canonical frame and the rounded input with the canonical contestant, and their paired comparison isolates its
/// identity-metric kernels. See <see cref="AccuracyEvaluatorBase{TInput,TProblem}"/> for the
/// measurement protocol; this class supplies the problems, the oracle and the operation catalog.
/// <para>
/// Fairness: each trial defines its exact problem in a home frame that alternates between Witt and canonical
/// coordinates. Every contestant receives the problem rounded once into its own coordinates (Witt and Sylvester share
/// Witt coordinates, canonical and Euclidean share canonical coordinates). The algorithmic error is measured against
/// the truth for the rounded input the contestant actually received; the end-to-end error against the truth for the
/// exact problem; the difference between those two truths is the transport floor, the cost of storing the problem in
/// that frame.
/// </para>
/// <para>
/// Strata: generic inputs (normals with |⟨v,v⟩| ≥ 0.1·‖v‖², blades with a well-conditioned metric Gram matrix),
/// near-null inputs (normals with |⟨v,v⟩|/‖v‖² between 1e-9 and 1e-3, unfiltered blades; indefinite metrics only), and
/// wide-range inputs (vectors, normals and bases scaled by up to 10^±100, scales by up to 10^±20). Errors are reported in
/// κ·eps units, so ill-conditioned inputs stay in the benchmark instead of being filtered out.
/// </para>
/// </summary>
public sealed class SimilitudesAccuracyEvaluator
    : AccuracyEvaluatorBase<SimilitudesAccuracyEvaluator.Input, SimilitudesAccuracyEvaluator.Problem>
{
    // -----------------------------------------------------------------------------------------------------------------
    // Configurations and entry points
    // -----------------------------------------------------------------------------------------------------------------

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

    public static void RunFullBenchmarks(int[] dimensionsList, int trials = 200, int seed = 42, string? csvPath = null)
        => RunAll(dimensionsList.SelectMany(n => GetSpaces(n, n)), trials, seed, csvPath);

    public static void RunFullBenchmarks(int trials = 200, int seed = 42, int minDimensions = 2, int maxDimensions = 7, string? csvPath = null)
        => RunAll(GetSpaces(minDimensions, maxDimensions), trials, seed, csvPath);

    private static void RunAll(IEnumerable<(string Name, WittQuadraticSpace Space)> configs, int trials, int seed, string? csvPath)
    {
        var consoleFilePath = Path.Combine(@"D:\", "SpacesAccuracyEvaluator.txt");
        var originalOut = Console.Out;
        var fileWriter = new StreamWriter(consoleFilePath, append: false) { AutoFlush = true };
        using var writer = new CompositeTextWriter(originalOut, fileWriter);
        
        Console.WriteLine($"Sharing Console output with file: {consoleFilePath}");
        
        try
        {
            Console.SetOut(writer);
            
            var first = true;
            foreach (var (name, space) in configs)
            {
                var evaluator = new SimilitudesAccuracyEvaluator(space, name, trials, seed) { CsvPath = csvPath };
                if (first)
                {
                    evaluator.PrintCoverage();
                    first = false;
                }

                evaluator.Run();
            }
        }
        finally
        {
            // Restore original console output when done
            Console.SetOut(originalOut);
        }

        Console.WriteLine("Console output restored.");
    }

    private static string ConfigurationNameOf(WittQuadraticSpace space, string name)
        => string.IsNullOrWhiteSpace(name)
            ? $"Witt({space.PositiveDimensions},{space.NegativeDimensions})"
            : $"{name} ({space.PositiveDimensions},{space.NegativeDimensions})";

    // -----------------------------------------------------------------------------------------------------------------
    // Problem types
    // -----------------------------------------------------------------------------------------------------------------

    /// <summary>The inputs of one trial in doubles, in one frame: what a contestant receives.</summary>
    public sealed record Input(
        RealMatrix NormalsA,
        double ScaleA,
        RealMatrix NormalsB,
        double ScaleB,
        RealMatrix NormalsRotor,
        double ScaleRotor,
        RealVector Vector,
        RealMatrix Columns,
        RealVector HyperplaneNormal,
        RealVector? NullNormal,
        RealMatrix SubspaceBasis,
        double SubspaceWeight,
        RealMatrix InvariantBasis,
        RealMatrix Bivector,
        double NewScale,
        int Index);

    /// <summary>
    /// The inputs of one trial in double-double, in one frame, with the frame's metric and the library tolerances: what
    /// the oracle evaluates. Derived quantities (isometries, eigen-structure, validity) are computed once and cached.
    /// </summary>
    public sealed class Problem
    {
        public required OracleFrame Frame { get; init; }
        public required Float128Matrix NormalsA { get; init; }
        public required Float128 ScaleA { get; init; }
        public required Float128Matrix NormalsB { get; init; }
        public required Float128 ScaleB { get; init; }
        public required Float128Matrix NormalsRotor { get; init; }
        public required Float128 ScaleRotor { get; init; }
        public required Float128Matrix Vector { get; init; }
        public required Float128Matrix Columns { get; init; }
        public required Float128Matrix HyperplaneNormal { get; init; }
        public required Float128Matrix? NullNormal { get; init; }
        public required Float128Matrix SubspaceBasis { get; init; }
        public required Float128 SubspaceWeight { get; init; }
        public required Float128Matrix InvariantBasis { get; init; }
        public required Float128Matrix Bivector { get; init; }
        public required Float128 NewScale { get; init; }
        public required int Index { get; init; }
        public required double Zero { get; init; }
        public required double Geometric { get; init; }
        public required double Equivalence { get; init; }
        public required double Rank { get; init; }

        public int N => Frame.Metric.Rows;

        public Float128Matrix M => Frame.Metric;

        private Float128Matrix? _isometryA;
        private Float128Matrix? _isometryRotor;
        private List<EigenTruth>? _eigenA;
        private List<EigenTruth>? _eigenRotor;
        private (bool Valid, bool Ambiguous)? _validA;
        private (bool Valid, bool Ambiguous)? _validB;
        private (bool Valid, bool Ambiguous)? _validRotor;

        /// <summary>The isometry part R₀⋯R_{k−1} of A.</summary>
        public Float128Matrix IsometryA => _isometryA ??= Versor(M, NormalsA, Float128Matrix.Identity(N));

        /// <summary>The isometry part of the rotor input.</summary>
        public Float128Matrix IsometryRotor => _isometryRotor ??= Versor(M, NormalsRotor, Float128Matrix.Identity(N));

        public List<EigenTruth> EigenA => _eigenA ??= MarkUnresolved(EigenOracle.Analyze(IsometryA), IsometryA);

        public List<EigenTruth> EigenRotor => _eigenRotor ??= MarkUnresolved(EigenOracle.Analyze(IsometryRotor), IsometryRotor);

        public (bool Valid, bool Ambiguous) ValidA => _validA ??= NormalsValid(this, NormalsA);

        public (bool Valid, bool Ambiguous) ValidB => _validB ??= NormalsValid(this, NormalsB);

        public (bool Valid, bool Ambiguous) ValidRotor => _validRotor ??= NormalsValid(this, NormalsRotor);
    }

    // -----------------------------------------------------------------------------------------------------------------
    // Construction
    // -----------------------------------------------------------------------------------------------------------------

    private readonly List<Contestant> _contestants;
    private readonly List<Operation<Input, Problem>> _catalog;
    private readonly RealMatrix _canonicalMetricDouble;
    private readonly RealMatrix _wittMetricDouble;
    private readonly double _zero, _geometric, _equivalence, _rank;

    public SimilitudesAccuracyEvaluator(WittQuadraticSpace wittSpace, string spaceName = "", int trials = 200, int seed = 42)
        : base("Similitudes", ConfigurationNameOf(wittSpace, spaceName), wittSpace.Dimensions, trials, seed)
    {
        ArgumentNullException.ThrowIfNull(wittSpace);

        WittSpace = wittSpace;
        CanonicalSpace = wittSpace.ToCanonicalSpace();
        SylvesterSpace = wittSpace.ToSylvesterSpace();

        var n = Dimensions;
        var identity = DenseMatrix.CreateIdentity(n);
        _wittMetricDouble = WittSpace.GetMetricWeightedColumnVectors(identity);
        _canonicalMetricDouble = CanonicalSpace.GetMetricWeightedColumnVectors(identity);
        var wittMetric = Float128Matrix.FromReal(_wittMetricDouble);
        var canonicalMetric = Float128Matrix.FromReal(_canonicalMetricDouble);
        var hadamard = ExactHadamard(WittSpace.GetHadamardMatrix());

        WittFrame = new OracleFrame("Witt", wittMetric, Float128Matrix.Identity(n));
        CanonicalFrame = new OracleFrame("canonical", canonicalMetric, hadamard);

        // The frames must describe the same metric: Hᵀ·M_W·H = M_C to double-double precision.
        var frameDefect = Float128Matrix.RelativeDistance(hadamard.Transpose() * wittMetric * hadamard, canonicalMetric);
        if (frameDefect > 1e-28)
            Console.WriteLine($"[{ConfigurationName}] warning: Hᵀ·M_W·H differs from M_C by {frameDefect:E3} (relative).");

        // Sylvester shares the Witt coordinates; report whether it stores the same metric numbers.
        var sylvesterMetric = Float128Matrix.FromReal(SylvesterSpace.GetMetricWeightedColumnVectors(identity));
        var sylvesterDefect = Float128Matrix.RelativeDistance(sylvesterMetric, wittMetric);
        if (sylvesterDefect > 0.0)
            Console.WriteLine($"[{ConfigurationName}] note: the Sylvester metric differs from the Witt metric by {sylvesterDefect:E3} " +
                              "(relative); this rounding is charged to Sylvester's algorithmic error.");

        // The Euclidean representation exists only for the Euclidean metric, where the canonical metric is the identity:
        // EuclideanQuadraticSpace stores the identity metric, so its natural coordinates are the canonical ones and the
        // Euclidean contestant shares the canonical frame (and its rounded input) with the canonical contestant. Their
        // paired comparison then isolates the Euclidean identity-metric kernels.
        IsEuclideanMetric = IsIdentityMetric(_canonicalMetricDouble);
        EuclideanSpace = IsEuclideanMetric ? EuclideanQuadraticSpace.Euclidean(n) : null;

        var tolerances = WittSpace.Tolerances;
        _zero = tolerances.Zero;
        _geometric = tolerances.Geometric;
        _equivalence = tolerances.Equivalence;
        _rank = tolerances.Rank;

        for (var i = 0; i < n; i++)
        {
            if (_canonicalMetricDouble[i, i] > 0.0) HasPositive = true;
            if (_canonicalMetricDouble[i, i] < 0.0) HasNegative = true;
        }

        _contestants =
        [
            new Contestant("Witt", "W", WittFrame, WittSpace),
            new Contestant("Sylvester", "S", WittFrame, SylvesterSpace),
            new Contestant("Canonical", "C", CanonicalFrame, CanonicalSpace)
        ];

        // The Euclidean contestant joins only for the Euclidean metric, and shares the canonical frame.
        if (EuclideanSpace is { } euclideanSpace)
            _contestants.Add(new Contestant("Euclidean", "E", CanonicalFrame, euclideanSpace));

        _catalog = BuildCatalog();
    }

    public WittQuadraticSpace WittSpace { get; }

    public CanonicalQuadraticSpace CanonicalSpace { get; }

    public SylvesterQuadraticSpace SylvesterSpace { get; }

    /// <summary>The Euclidean space of this configuration; null unless the metric is Euclidean (positive definite).</summary>
    public EuclideanQuadraticSpace? EuclideanSpace { get; }

    public OracleFrame WittFrame { get; }

    public OracleFrame CanonicalFrame { get; }

    private bool HasPositive { get; }

    private bool HasNegative { get; }

    private bool IsIndefinite => HasPositive && HasNegative;

    /// <summary>True when the canonical metric is exactly the identity, so the Euclidean representation applies.</summary>
    private bool IsEuclideanMetric { get; }

    protected override IReadOnlyList<Contestant> Contestants => _contestants;

    protected override IReadOnlyList<OracleFrame> HomeFrames => [WittFrame, CanonicalFrame];

    protected override IReadOnlyList<string> Strata { get; } = ["generic", "near-null", "wide-range"];

    protected override IReadOnlyList<Operation<Input, Problem>> Catalog => _catalog;

    protected override IEnumerable<Type> CoveredApiTypes =>
    [
        typeof(QuadraticSimilitudeBase),
        typeof(QuadraticSimilitude<,,,>),
        typeof(WittSimilitude),
        typeof(CanonicalSimilitude),
        typeof(SylvesterSimilitude)
    ];

    /// <summary>The Hadamard matrix with its ±1/√2 entries replaced by their double-double values.</summary>
    private static Float128Matrix ExactHadamard(RealMatrix h)
    {
        var result = new Float128Matrix(h.RowCount, h.ColumnCount);
        for (var j = 0; j < h.ColumnCount; j++)
        for (var i = 0; i < h.RowCount; i++)
        {
            var v = h[i, j];
            var a = Math.Abs(v);
            if (a != 0.0 && a != 1.0 && Math.Abs(a - 0.70710678118654752) <= 1e-15)
                result[i, j] = v < 0.0 ? -Float128.InvSqrt2 : Float128.InvSqrt2;
            else
                result[i, j] = v;
        }

        return result;
    }

    /// <summary>
    /// True when the matrix is exactly the identity. A canonical metric is diagonal with entries ±1 or 0, so its being
    /// the identity means the metric is positive definite (Euclidean), which is exactly when EuclideanQuadraticSpace —
    /// whose metric is the identity — describes the same geometry in the same coordinates.
    /// </summary>
    private static bool IsIdentityMetric(RealMatrix metric)
    {
        for (var j = 0; j < metric.ColumnCount; j++)
        for (var i = 0; i < metric.RowCount; i++)
            if (metric[i, j] != (i == j ? 1.0 : 0.0))
                return false;

        return true;
    }

    // -----------------------------------------------------------------------------------------------------------------
    // Problem generation (home frame, doubles)
    // -----------------------------------------------------------------------------------------------------------------

    private const double GenericNormRatio = 0.1;
    private const double GenericGramRatio = 0.1;

    private RealVector Uniform(Random random)
    {
        var v = new DenseVector(Dimensions);
        for (var i = 0; i < Dimensions; i++)
            v[i] = 2.0 * random.NextDouble() - 1.0;
        return v;
    }

    /// <summary>
    /// A common scale factor 10^e, e uniform in [−6, maxExponent], for the wide-range stratum. One factor per input
    /// keeps the input's conditioning (independent per-column or per-operand factors make inputs ill-conditioned by up
    /// to 10^(2·maxExponent), which tests rank decisions rather than scale invariance), and the lower bound 10⁻⁶ keeps the
    /// inputs well above the library's absolute thresholds (Zero, Rank), whose decisions are tested separately.
    /// </summary>
    private static double WideScale(Random random, double maxExponent)
        => Math.Pow(10.0, -6.0 + (maxExponent + 6.0) * random.NextDouble());

    /// <summary>A wide-range magnitude with a random sign.</summary>
    private static double SignedWideScale(Random random, double maxExponent)
        => (random.Next(2) == 0 ? -1.0 : 1.0) * WideScale(random, maxExponent);

    private static double PowerOfTen(Random random, double maxExponent)
        => Math.Pow(10.0, maxExponent * (2.0 * random.NextDouble() - 1.0));

    /// <summary>⟨v, v⟩/‖v‖² in the frame's metric, evaluated in double-double.</summary>
    private static double NormRatio(OracleFrame frame, RealVector vector)
    {
        var v = Float128Matrix.FromVector(vector);
        var q = (v.Transpose() * (frame.Metric * v))[0, 0];
        var e = (v.Transpose() * v)[0, 0];
        return e.IsZero() ? 0.0 : (q / e).ToDouble();
    }

    /// <summary>A random normal with |⟨v,v⟩| ≥ 0.1·‖v‖² (any metric) and the requested sign (0: any).</summary>
    private RealVector GenericNormal(Random random, OracleFrame frame, int sign)
    {
        for (var attempt = 0; attempt < 5000; attempt++)
        {
            var v = Uniform(random);
            var ratio = NormRatio(frame, v);
            if (sign != 0 && Math.Sign(ratio) != sign) continue;
            if (Math.Abs(ratio) >= GenericNormRatio) return v;
        }

        throw new InvalidOperationException("Could not draw a generic normal.");
    }

    /// <summary>A null direction a + t·b of an indefinite metric, solved in double-double and rounded.</summary>
    private RealVector NullDirection(Random random, OracleFrame frame)
    {
        var a = Float128Matrix.FromVector(GenericNormal(random, frame, +1));
        var b = Float128Matrix.FromVector(GenericNormal(random, frame, -1));
        var qa = NormSq(frame.Metric, a);
        var qb = NormSq(frame.Metric, b);
        var c = (a.Transpose() * (frame.Metric * b))[0, 0];
        var t = (-c + Float128.Sqrt(c * c - qa * qb)) / qb;
        return (a + t * b).ToRealVector();
    }

    /// <summary>A reflection normal of the stratum, with the requested sign of ⟨v, v⟩ (0: any).</summary>
    private RealVector Normal(Random random, OracleFrame frame, int stratum, int sign = 0)
    {
        if (stratum == 1 && IsIndefinite)
        {
            for (var attempt = 0; attempt < 500; attempt++)
            {
                var x = NullDirection(random, frame);
                var perturbation = Uniform(random);
                var size = Math.Pow(10.0, -8.0 + 4.0 * random.NextDouble()) * x.L2Norm() / perturbation.L2Norm();
                var v = x + size * perturbation;
                var ratio = NormRatio(frame, v);
                if (sign != 0 && Math.Sign(ratio) != sign) continue;
                if (Math.Abs(ratio) >= 1e-9 && Math.Abs(ratio) <= 1e-3) return v;
            }
        }

        var normal = GenericNormal(random, frame, sign);
        return stratum == 2 ? normal * WideScale(random, 60.0) : normal;
    }

    private RealMatrix NormalsMatrix(Random random, OracleFrame frame, int stratum, int count)
    {
        var normals = new DenseMatrix(Dimensions, count);
        for (var j = 0; j < count; j++)
            normals.SetColumn(j, Normal(random, frame, stratum));
        return normals;
    }

    /// <summary>
    /// Normals of a scaled rotation: same-sign pairs, so both the count and the number of negative-norm normals are
    /// even. The sign of each pair is drawn among the signs the metric provides.
    /// </summary>
    private RealMatrix RotorNormals(Random random, OracleFrame frame, int stratum, int pairs)
    {
        var normals = new DenseMatrix(Dimensions, 2 * pairs);
        for (var p = 0; p < pairs; p++)
        {
            var sign = IsIndefinite ? (random.Next(2) == 0 ? 1 : -1) : HasPositive ? 1 : -1;
            normals.SetColumn(2 * p, Normal(random, frame, stratum, sign));
            normals.SetColumn(2 * p + 1, Normal(random, frame, stratum, sign));
        }

        return normals;
    }

    private static double Scale(Random random, int stratum, bool positive = false)
    {
        var magnitude = stratum == 2 ? WideScale(random, 20.0) : 0.5 + 1.5 * random.NextDouble();
        return positive || random.Next(2) == 0 ? magnitude : -magnitude;
    }

    /// <summary>Euclidean-orthonormal columns by modified Gram–Schmidt applied twice.</summary>
    private static RealMatrix Orthonormal(RealMatrix columns)
    {
        var result = DenseMatrix.OfMatrix(columns);
        for (var j = 0; j < result.ColumnCount; j++)
        {
            var v = result.Column(j);
            for (var pass = 0; pass < 2; pass++)
                for (var i = 0; i < j; i++)
                {
                    var q = result.Column(i);
                    v -= q.DotProduct(v) * q;
                }

            result.SetColumn(j, v / v.L2Norm());
        }

        return result;
    }

    /// <summary>A random blade basis of random grade; generic blades have σ_min(QᵀMQ) ≥ 0.1.</summary>
    private RealMatrix SubspaceBasis(Random random, OracleFrame frame, int stratum)
    {
        var n = Dimensions;
        var k = random.Next(n + 1);
        if (k == 0)
            return new DenseMatrix(n, 0);

        var metric = frame.Metric.ToReal();
        RealMatrix q = new DenseMatrix(n, k);
        for (var attempt = 0; attempt < 1000; attempt++)
        {
            var raw = new DenseMatrix(n, k);
            for (var j = 0; j < k; j++)
                raw.SetColumn(j, Uniform(random));
            q = Orthonormal(raw);

            if (stratum != 0 || k == n) break;

            var gram = q.TransposeThisAndMultiply(metric * q);
            var singular = gram.Svd(false).S;
            if (singular[singular.Count - 1] >= GenericGramRatio) break;
        }

        // One common factor: the blade is built with orthonormalisation, so independent column factors would make the
        // basis ill-conditioned and exercise the library's rank rule instead of scale invariance.
        if (stratum == 2)
            q *= WideScale(random, 50.0);

        return q;
    }

    /// <summary>An eigenspace of the isometry part of A (from the oracle), or the whole space when none is usable.</summary>
    private RealMatrix InvariantBasis(OracleFrame frame, RealMatrix normalsA)
    {
        var n = Dimensions;
        try
        {
            var isometry = Versor(frame.Metric, Float128Matrix.FromReal(normalsA), Float128Matrix.Identity(n));
            foreach (var e in EigenOracle.Analyze(isometry))
                if (e is { IsReal: true, Ambiguous: false } && e.Standard.Columns > 0 && e.Standard.Columns < n)
                    return e.Standard.ToReal();
        }
        catch (Exception)
        {
            // Fall back to the whole space, which is always invariant.
        }

        return DenseMatrix.CreateIdentity(n);
    }

    protected override Input Generate(Random random, OracleFrame home, int stratum)
    {
        var n = Dimensions;
        var normalsA = NormalsMatrix(random, home, stratum, random.Next(n + 2));
        var normalsB = NormalsMatrix(random, home, stratum, random.Next(n + 2));
        var normalsRotor = RotorNormals(random, home, stratum, random.Next(n / 2 + 1));

        var vector = Uniform(random);
        RealMatrix columns = new DenseMatrix(n, Math.Min(n, 3));
        for (var j = 0; j < columns.ColumnCount; j++)
            columns.SetColumn(j, Uniform(random));

        if (stratum == 2)
        {
            vector *= WideScale(random, 60.0);
            columns *= WideScale(random, 50.0);
        }

        var bivector = new DenseMatrix(n, n);
        var bivectorScale = stratum == 2 ? WideScale(random, 50.0) : 1.0;
        for (var j = 1; j < n; j++)
        for (var i = 0; i < j; i++)
        {
            var value = bivectorScale * (2.0 * random.NextDouble() - 1.0);
            bivector[i, j] = value;
            bivector[j, i] = -value;
        }

        return new Input(
            NormalsA: normalsA,
            ScaleA: Scale(random, stratum),
            NormalsB: normalsB,
            ScaleB: Scale(random, stratum),
            NormalsRotor: normalsRotor,
            ScaleRotor: Scale(random, stratum, positive: true),
            Vector: vector,
            Columns: columns,
            HyperplaneNormal: Normal(random, home, stratum),
            NullNormal: IsIndefinite ? NullDirection(random, home) : null,
            SubspaceBasis: SubspaceBasis(random, home, stratum),
            SubspaceWeight: Scale(random, 0),
            InvariantBasis: InvariantBasis(home, normalsA),
            Bivector: bivector,
            NewScale: Scale(random, stratum),
            Index: random.Next(Math.Max(1, normalsA.ColumnCount)));
    }

    // -----------------------------------------------------------------------------------------------------------------
    // Conversions between doubles and double-double, transport and perturbation
    // -----------------------------------------------------------------------------------------------------------------

    protected override Problem ToProblem(Input x, OracleFrame frame) => new()
    {
        Frame = frame,
        NormalsA = Float128Matrix.FromReal(x.NormalsA),
        ScaleA = x.ScaleA,
        NormalsB = Float128Matrix.FromReal(x.NormalsB),
        ScaleB = x.ScaleB,
        NormalsRotor = Float128Matrix.FromReal(x.NormalsRotor),
        ScaleRotor = x.ScaleRotor,
        Vector = Float128Matrix.FromVector(x.Vector),
        Columns = Float128Matrix.FromReal(x.Columns),
        HyperplaneNormal = Float128Matrix.FromVector(x.HyperplaneNormal),
        NullNormal = x.NullNormal is null ? null : Float128Matrix.FromVector(x.NullNormal),
        SubspaceBasis = Float128Matrix.FromReal(x.SubspaceBasis),
        SubspaceWeight = x.SubspaceWeight,
        InvariantBasis = Float128Matrix.FromReal(x.InvariantBasis),
        Bivector = Float128Matrix.FromReal(x.Bivector),
        NewScale = x.NewScale,
        Index = x.Index,
        Zero = _zero,
        Geometric = _geometric,
        Equivalence = _equivalence,
        Rank = _rank
    };

    private static Problem MapProblem(
        Problem p, OracleFrame frame, Func<Float128Matrix, Float128Matrix> columns, Func<Float128Matrix, Float128Matrix> bivector, Func<Float128, Float128> scalar,
        bool mapNullNormal) => new()
    {
        Frame = frame,
        NormalsA = columns(p.NormalsA),
        ScaleA = scalar(p.ScaleA),
        NormalsB = columns(p.NormalsB),
        ScaleB = scalar(p.ScaleB),
        NormalsRotor = columns(p.NormalsRotor),
        ScaleRotor = scalar(p.ScaleRotor),
        Vector = columns(p.Vector),
        Columns = columns(p.Columns),
        HyperplaneNormal = columns(p.HyperplaneNormal),
        NullNormal = p.NullNormal is null ? null : mapNullNormal ? columns(p.NullNormal) : p.NullNormal,
        SubspaceBasis = columns(p.SubspaceBasis),
        SubspaceWeight = scalar(p.SubspaceWeight),
        InvariantBasis = columns(p.InvariantBasis),
        Bivector = bivector(p.Bivector),
        NewScale = scalar(p.NewScale),
        Index = p.Index,
        Zero = p.Zero,
        Geometric = p.Geometric,
        Equivalence = p.Equivalence,
        Rank = p.Rank
    };

    /// <summary>Vectors and bases transport by T·X, bivector coefficients by T·C·Tᵀ, scales are unchanged.</summary>
    protected override Problem Transport(Problem p, OracleFrame from, OracleFrame to)
    {
        var t = from.TransportTo(to);
        var tt = t.Transpose();
        return MapProblem(p, to, x => t * x, c => t * c * tt, s => s, mapNullNormal: true);
    }

    protected override Input Round(Problem p)
    {
        // Round the bivector's upper triangle and mirror it, so the contestant receives an exactly skew matrix.
        var bivector = p.Bivector.ToReal();
        for (var j = 0; j < bivector.ColumnCount; j++)
        {
            bivector[j, j] = 0.0;
            for (var i = 0; i < j; i++)
                bivector[j, i] = -bivector[i, j];
        }

        return new Input(
            p.NormalsA.ToReal(), p.ScaleA.ToDouble(),
            p.NormalsB.ToReal(), p.ScaleB.ToDouble(),
            p.NormalsRotor.ToReal(), p.ScaleRotor.ToDouble(),
            p.Vector.ToRealVector(), p.Columns.ToReal(),
            p.HyperplaneNormal.ToRealVector(), p.NullNormal?.ToRealVector(),
            p.SubspaceBasis.ToReal(), p.SubspaceWeight.ToDouble(),
            p.InvariantBasis.ToReal(), bivector,
            p.NewScale.ToDouble(), p.Index);
    }

    protected override Problem Perturb(Problem p, Random random, double delta)
    {
        Float128 Factor() => Float128.One + delta * (2.0 * random.NextDouble() - 1.0);

        Float128Matrix Skew(Float128Matrix c)
        {
            var result = new Float128Matrix(c.Rows, c.Columns);
            for (var j = 1; j < c.Columns; j++)
            for (var i = 0; i < j; i++)
            {
                var v = c[i, j] * Factor();
                result[i, j] = v;
                result[j, i] = -v;
            }

            return result;
        }

        return MapProblem(p, p.Frame, x => x.Map(v => v * Factor()), Skew, s => s * Factor(), mapNullNormal: false);
    }

    // -----------------------------------------------------------------------------------------------------------------
    // Oracle kernels (double-double, in the problem's frame)
    // -----------------------------------------------------------------------------------------------------------------

    private static Float128 NormSq(Float128Matrix metric, Float128Matrix v) => (v.Transpose() * (metric * v))[0, 0];

    /// <summary>R_n·X = X − 2·n·(nᵀ·M·X)/⟨n, n⟩ for every column of X.</summary>
    private static Float128Matrix Reflect(Float128Matrix metric, Float128Matrix normal, Float128Matrix x)
    {
        var mn = metric * normal;
        var factor = new Float128(2.0, 0.0) / (normal.Transpose() * mn)[0, 0];
        var coefficients = (mn.Transpose() * x).Map(c => c * factor);
        return x - normal * coefficients;
    }

    /// <summary>R₀·R₁⋯R_{k−1}·X, with the last reflection applied first, as the library defines the versor.</summary>
    private static Float128Matrix Versor(Float128Matrix metric, Float128Matrix normals, Float128Matrix x)
    {
        var result = x;
        for (var r = normals.Columns - 1; r >= 0; r--)
            result = Reflect(metric, normals.Column(r), result);
        return result;
    }

    /// <summary>
    /// The library's construction test |⟨u,u⟩|/‖u‖² &gt; Zero·μ for every normal. The test is reported as ambiguous when a
    /// ratio lies within a factor 100 of the threshold.
    /// </summary>
    private static (bool Valid, bool Ambiguous) NormalsValid(Problem p, Float128Matrix normals)
    {
        var threshold = p.Zero * p.Frame.MetricEntryScale;
        var (valid, ambiguous) = (true, false);
        for (var j = 0; j < normals.Columns; j++)
        {
            var n = normals.Column(j);
            var e = (n.Transpose() * n)[0, 0];
            if (e.IsZero())
            {
                valid = false;
                continue;
            }

            var ratio = Math.Abs((NormSq(p.M, n) / e).ToDouble());
            if (!(ratio > threshold)) valid = false;
            if (ratio >= 1e-2 * threshold && ratio <= 1e2 * threshold) ambiguous = true;
        }

        return (valid, ambiguous);
    }

    private static UndefinedValue InvalidNormals((bool Valid, bool Ambiguous) validity)
        => new("a normal is zero, null or light-like", validity.Ambiguous);

    /// <summary>Identity component: an even count and an even number of negative-norm normals; decisive margin min |⟨n,n⟩|/‖n‖².</summary>
    private static DecisionValue IdentityComponent(Problem p, Float128Matrix normals)
    {
        if (normals.Columns % 2 != 0)
            return new DecisionValue(false, double.PositiveInfinity, 0.0);

        var negatives = 0;
        var margin = double.PositiveInfinity;
        for (var j = 0; j < normals.Columns; j++)
        {
            var n = normals.Column(j);
            var ratio = (NormSq(p.M, n) / (n.Transpose() * n)[0, 0]).ToDouble();
            if (ratio < 0.0) negatives++;
            margin = Math.Min(margin, Math.Abs(ratio));
        }

        return new DecisionValue(negatives % 2 == 0, margin, 0.0);
    }

    private static DecisionValue ScaledRotation(Problem p, Float128Matrix normals, Float128 scale)
        => scale.High > 0.0 ? IdentityComponent(p, normals) : new DecisionValue(false, double.PositiveInfinity, 0.0);

    /// <summary>
    /// Culver's criterion for a real logarithm of a real matrix: every Jordan block of a negative real eigenvalue occurs
    /// an even number of times. With the multiplicities available, a semisimple negative eigenvalue needs an even
    /// multiplicity; a defective one, or an eigenvalue the oracle could not resolve near the negative axis, is ambiguous.
    /// </summary>
    private static (bool Exists, bool Ambiguous) RealLogarithmExists(List<EigenTruth> eigen)
    {
        var (exists, ambiguous) = (true, false);
        foreach (var e in eigen)
        {
            var re = e.Lambda.Re.ToDouble();
            if (re >= 0.0) continue;

            if (e.Ambiguous)
            {
                ambiguous = true;
                continue;
            }

            if (e.IsReal)
            {
                if (e.Algebraic != e.Geometric) ambiguous = true;
                else if (e.Algebraic % 2 != 0) exists = false;
            }
            else if (Math.Abs(e.Lambda.Im.ToDouble()) <= 1e-8 * e.Lambda.AbsDouble())
            {
                ambiguous = true;
            }
        }

        return (exists, ambiguous);
    }

    /// <summary>
    /// Truth of GetLogarithmMatrix (coefficients: false) or GetLogarithmBivector (coefficients: true) for the given
    /// similitude. Undefined when the similitude is not a scaled rotation or has no real logarithm. When the principal
    /// logarithm exists it is the target; otherwise the result is scored by the exponential residual.
    /// </summary>
    private static OracleValue LogarithmTruth(
        Problem p, Float128Matrix normals, Float128 scale, Float128Matrix rotor, List<EigenTruth> eigen, bool coefficients,
        (bool Valid, bool Ambiguous) validity)
    {
        if (!validity.Valid)
            return InvalidNormals(validity);

        if (!ScaledRotation(p, normals, scale).Value)
            return new UndefinedValue("not a scaled rotation");

        var (exists, ambiguous) = RealLogarithmExists(eigen);
        if (!exists)
            return new UndefinedValue("no real logarithm (Culver)", ambiguous);

        Float128Matrix? target = null;
        if (!eigen.Any(e => e.IsReal && e.Lambda.Re.High < 0.0))
        {
            var log = Float128Matrix.PrincipalLog(rotor);
            target = coefficients ? log * p.Frame.MetricInverse : log;
        }

        return new LogarithmValue(rotor, target, coefficients ? p.M : null) { DomainAmbiguous = ambiguous || validity.Ambiguous };
    }

    /// <summary>‖(I − Q·Qᵀ)·R·Q‖_F/‖R·Q‖_F against the library's Geometric tolerance; trivial subspaces are invariant.</summary>
    private static DecisionValue Invariance(Problem p, Float128Matrix basis)
    {
        var q = basis.Orthonormalize();
        if (q.Columns == 0 || q.Columns == p.N)
            return new DecisionValue(true, 0.0, p.Geometric);

        var image = p.IsometryA * q;
        var rejection = image - q * (q.Transpose() * image);
        var rho = rejection.Norm / image.Norm;
        return new DecisionValue(rho <= p.Geometric, rho, p.Geometric);
    }

    /// <summary>The hyperplane {x : nᵀ·M·x = 0} as a span.</summary>
    private static SpanValue Hyperplane(Problem p, Float128Matrix normal)
    {
        var covector = p.M * normal;
        var q = covector.Append(Float128Matrix.Identity(p.N)).Orthonormalize();
        return new SpanValue(q.SubColumns(1, q.Columns - 1), false);
    }

    private static Float128Matrix NormalizedNormals(Problem p, Float128Matrix normals)
    {
        var result = new Float128Matrix(normals.Rows, normals.Columns);
        for (var j = 0; j < normals.Columns; j++)
        {
            var n = normals.Column(j);
            var factor = Float128.One / Float128.Sqrt(Float128.Abs(NormSq(p.M, n)));
            for (var i = 0; i < normals.Rows; i++)
                result[i, j] = n[i, 0] * factor;
        }

        return result;
    }

    private static OracleValue ReflectInSubspaceTruth(Problem p)
    {
        if (!p.ValidA.Valid) return InvalidNormals(p.ValidA);

        var basis = p.SubspaceBasis;
        var k = basis.Columns;
        if (k == 0 || k == p.N)
            return new SimilitudeValue(p.NormalsA, p.ScaleA);

        // The reflection R_A = 2P − I needs a nonsingular metric Gram matrix G = QᵀMQ (the library's IsNull test).
        var gram = basis.Transpose() * (p.M * basis);
        var singular = gram.ToReal().Svd(false).S;
        var ratio = singular[0] > 0.0 ? singular[singular.Count - 1] / singular[0] : 0.0;
        var ambiguous = ratio >= 1e-2 * p.Zero && ratio <= 1e2 * p.Zero;
        if (!(ratio > p.Zero))
            return new UndefinedValue("null (degenerate) subspace", ambiguous);

        var projector = basis * gram.Solve(basis.Transpose() * p.M);
        var reflected = new Float128(2.0, 0.0) * (projector * p.NormalsA) - p.NormalsA;
        return new SimilitudeValue(reflected, p.ScaleA) { DomainAmbiguous = ambiguous };
    }

    private static OracleValue MapSubspaceTruth(Problem p)
    {
        if (!p.ValidA.Valid) return InvalidNormals(p.ValidA);

        var basis = p.SubspaceBasis;
        if (basis.Columns > 0 && p.ScaleA.IsZero())
            return new SpanValue(new Float128Matrix(p.N, 0), true);

        return new SpanValue(Versor(p.M, p.NormalsA, basis), false);
    }

    /// <summary>
    /// Marks the eigenvalues the double input does not resolve as ambiguous: rounding the matrix moves an eigenvalue by
    /// about eps·‖A‖_F, so an eigenvalue whose matching window 1e-6·max(1, |λ|) is smaller than 100·eps·‖A‖_F cannot be
    /// compared against the truth of the rounded matrix. This happens for the small eigenvalues 1/λ of strongly hyperbolic
    /// isometries (products of reflections in near-null normals), whose rounded determinant is no longer ±1. The marks
    /// also make Culver's criterion and the eigenspace and eigenpair comparisons ambiguous for such eigenvalues.
    /// </summary>
    private static List<EigenTruth> MarkUnresolved(List<EigenTruth> eigen, Float128Matrix matrix)
    {
        var norm = matrix.Norm;
        return eigen.Select(e =>
            100.0 * Eps * norm > EigenSetValue.MatchTolerance * Math.Max(1.0, e.Lambda.AbsDouble()) && !e.Ambiguous
                ? e with { Ambiguous = true }
                : e).ToList();
    }

    private static EigenSetValue StandardSet(List<EigenTruth> eigen)
        => new(eigen.Select(e => new EigenEntry(e.Lambda, e.Standard, e.Ambiguous)).ToList());

    private static EigenSetValue GeneralizedSet(List<EigenTruth> eigen)
        => new(eigen.Select(e => new EigenEntry(e.Lambda, e.Generalized, e.Ambiguous)).ToList());

    private static InvariantListValue InvariantLines(List<EigenTruth> eigen)
    {
        var real = eigen.Where(e => e.IsReal).ToList();
        return new InvariantListValue(StandardSet(eigen), real.Select(e => e.Standard).ToList(), 1,
            real.Sum(e => e.Geometric), eigen.Any(e => e.Ambiguous));
    }

    private static InvariantListValue InvariantPlanes(List<EigenTruth> eigen)
    {
        var complex = eigen.Where(e => !e.IsReal).ToList();
        return new InvariantListValue(StandardSet(eigen), complex.Select(e => e.Standard).ToList(), 2,
            complex.Sum(e => e.Geometric), eigen.Any(e => e.Ambiguous));
    }

    // -----------------------------------------------------------------------------------------------------------------
    // Invocation helpers (dynamic dispatch, so one descriptor drives every similitude type)
    // -----------------------------------------------------------------------------------------------------------------

    private static dynamic A(Contestant k, Input x) => k.Space.Similitude(x.NormalsA, x.ScaleA);

    private static dynamic B(Contestant k, Input x) => k.Space.Similitude(x.NormalsB, x.ScaleB);

    private static dynamic Rotor(Contestant k, Input x) => k.Space.Similitude(x.NormalsRotor, x.ScaleRotor);

    private static dynamic Blade(Contestant k, RealMatrix basis, double weight)
        => basis.ColumnCount == 0 ? k.Space.Scalar(weight) : k.Space.Subspace(basis, weight, false);

    private static OracleValue Mat(object matrix) => new MatrixValue(Float128Matrix.FromReal((RealMatrix)matrix));

    private static OracleValue Vec(object vector) => new MatrixValue(Float128Matrix.FromVector((RealVector)vector));

    private static OracleValue Sim(object similitude)
    {
        var s = (QuadraticSimilitudeBase)similitude;
        return new SimilitudeValue(Float128Matrix.FromReal(s.GetReflectionVectorsMatrix()), s.ScalingFactor);
    }

    private static OracleValue Decision(object value) => DecisionValue.Actual((bool)value);

    private Float128Matrix BasisOf(QuadraticSubspaceBase subspace)
        => subspace.SubspaceDimensions == 0 ? new Float128Matrix(Dimensions, 0) : Float128Matrix.FromReal(subspace.GetBasisMatrix());

    private OracleValue Span(object subspace)
    {
        var s = (QuadraticSubspaceBase)subspace;
        return new SpanValue(BasisOf(s), s.SubspaceDimensions == 0 && s.Weight == 0.0);
    }

    private OracleValue SpanList(object subspaces)
        => new SpanListValue(((IEnumerable)subspaces).Cast<QuadraticSubspaceBase>()
            .Select(s => new SpanValue(BasisOf(s), s.SubspaceDimensions == 0 && s.Weight == 0.0)).ToList());

    private OracleValue SubspaceList(object subspaces)
        => new SubspaceListValue(((IEnumerable)subspaces).Cast<QuadraticSubspaceBase>().Select(BasisOf).ToList());

    private OracleValue EigenDictionary(object dictionary)
    {
        var entries = new List<EigenEntry>();
        foreach (DictionaryEntry entry in (IDictionary)dictionary)
            entries.Add(new EigenEntry(Float128Complex.FromComplex((Complex)entry.Key), BasisOf((QuadraticSubspaceBase)entry.Value!), false));
        return new EigenSetValue(entries);
    }

    /// <summary>The eigenpair list; an eigenvalue with |Im| ≤ 1e-8·max(1, |λ|) is a real entry (the library's real test is tighter).</summary>
    private static OracleValue Eigenpairs(object list)
    {
        var pairs = new List<(Float128Complex, Float128Matrix)>();
        foreach (var (eigenvalue, vector) in (IEnumerable<(Complex eigenvalue, RealVector vector)>)list)
        {
            var lambda = Math.Abs(eigenvalue.Imaginary) <= 1e-8 * Math.Max(1.0, Complex.Abs(eigenvalue))
                ? new Complex(eigenvalue.Real, 0.0)
                : eigenvalue;
            pairs.Add((Float128Complex.FromComplex(lambda), Float128Matrix.FromVector(vector)));
        }

        return new EigenpairListValue(pairs);
    }

    private static double[] Flatten(RealMatrix matrix) => matrix.ToColumnMajorArray();

    private static OracleValue Storage(dynamic similitude)
    {
        var data = new List<double>();
        RealMatrix normals = similitude.GetReflectionVectorsMatrix();
        data.AddRange(Flatten(normals));

        int count = similitude.Count;
        for (var j = 0; j < count; j++)
        {
            RealVector v = similitude.GetReflectionVector(j);
            data.AddRange(v.ToArray());
        }

        for (var j = 0; j < count; j++)
        {
            RealVector v = similitude[j];
            data.AddRange(v.ToArray());
        }

        foreach (var v in (IEnumerable<RealVector>)similitude)
            data.AddRange(v.ToArray());

        double scale = similitude.ScalingFactor;
        int dimensions = similitude.SpaceDimensions;
        bool proper = similitude.IsProperRotation;
        data.Add(scale);
        data.Add(count);
        data.Add(dimensions);
        data.Add(proper ? 1.0 : 0.0);
        return new StorageValue(data.ToArray());
    }

    private static OracleValue StorageTruth(Problem p)
    {
        var data = new List<double>();
        var normals = p.NormalsA;
        for (var copy = 0; copy < 4; copy++)
            for (var j = 0; j < normals.Columns; j++)
                for (var i = 0; i < normals.Rows; i++)
                    data.Add(normals[i, j].High);

        data.Add(p.ScaleA.High);
        data.Add(normals.Columns);
        data.Add(p.N);
        data.Add(normals.Columns % 2 == 0 ? 1.0 : 0.0);
        return new StorageValue(data.ToArray());
    }

    private static int BitMismatches(RealMatrix a, RealMatrix b)
    {
        if (a.RowCount != b.RowCount || a.ColumnCount != b.ColumnCount)
            return a.RowCount * a.ColumnCount + 1;

        var mismatches = 0;
        for (var j = 0; j < a.ColumnCount; j++)
        for (var i = 0; i < a.RowCount; i++)
            if (BitConverter.DoubleToInt64Bits(a[i, j]) != BitConverter.DoubleToInt64Bits(b[i, j]))
                mismatches++;
        return mismatches;
    }

    // -----------------------------------------------------------------------------------------------------------------
    // Operation catalog
    // -----------------------------------------------------------------------------------------------------------------

    private List<Operation<Input, Problem>> BuildCatalog()
    {
        var n = Dimensions;
        var catalog = new List<Operation<Input, Problem>>();

        void Add(string group, string name, string[] covers, Func<Contestant, Input, OracleValue> invoke,
            Func<Problem, OracleValue?> oracle, OperationKind kind = OperationKind.Value)
            => catalog.Add(new Operation<Input, Problem>
            {
                Name = name, Group = group, Covers = covers, Invoke = invoke, Oracle = oracle, Kind = kind
            });

        // ---- Storage and metadata ----------------------------------------------------------------------------------

        Add("Storage", "Stored normals, scale and counts",
            ["GetReflectionVectorsMatrix", "GetReflectionVector", "Item", "GetEnumerator", "Count", "SpaceDimensions",
             "ScalingFactor", "IsProperRotation"],
            (k, x) => Storage(A(k, x)),
            p => p.ValidA.Valid ? StorageTruth(p) : InvalidNormals(p.ValidA),
            OperationKind.Consistency);

        Add("Storage", "Tolerances and base space", ["Tolerances", "BaseSpace"],
            (k, x) =>
            {
                var s = A(k, x);
                var t = s.Tolerances;
                return new StorageValue([(double)t.Zero, (double)t.Geometric, (double)t.Equivalence, (double)t.Rank,
                    (double)(int)s.BaseSpace.Dimensions]);
            },
            p => p.ValidA.Valid
                ? new StorageValue([p.Zero, p.Geometric, p.Equivalence, p.Rank, p.N])
                : InvalidNormals(p.ValidA),
            OperationKind.Consistency);

        // ---- Maps -----------------------------------------------------------------------------------------------------

        OracleValue MapTruth(Problem p, Float128Matrix x)
            => p.ValidA.Valid ? new MatrixValue(p.ScaleA * Versor(p.M, p.NormalsA, x)) : InvalidNormals(p.ValidA);

        Add("Maps", "MapVector", ["MapVector"],
            (k, x) => Vec(A(k, x).MapVector(x.Vector)),
            p => MapTruth(p, p.Vector));

        Add("Maps", "MapVector (output buffer)", ["MapVector"],
            (k, x) =>
            {
                RealVector buffer = new DenseVector(n);
                A(k, x).MapVector(x.Vector, buffer);
                return Vec(buffer);
            },
            p => MapTruth(p, p.Vector));

        Add("Maps", "MapVector (aliased)", ["MapVector"],
            (k, x) =>
            {
                var buffer = x.Vector.Clone();
                A(k, x).MapVector(buffer, buffer);
                return Vec(buffer);
            },
            p => MapTruth(p, p.Vector));

        Add("Maps", "MapColumnVectors", ["MapColumnVectors"],
            (k, x) => Mat(A(k, x).MapColumnVectors(x.Columns)),
            p => MapTruth(p, p.Columns));

        Add("Maps", "MapColumnVectors (output buffer)", ["MapColumnVectors"],
            (k, x) =>
            {
                RealMatrix buffer = new DenseMatrix(n, x.Columns.ColumnCount);
                A(k, x).MapColumnVectors(x.Columns, buffer);
                return Mat(buffer);
            },
            p => MapTruth(p, p.Columns));

        Add("Maps", "MapColumnVectors (aliased)", ["MapColumnVectors"],
            (k, x) =>
            {
                var buffer = x.Columns.Clone();
                A(k, x).MapColumnVectors(buffer, buffer);
                return Mat(buffer);
            },
            p => MapTruth(p, p.Columns));

        Add("Maps", "GetIsometryMatrix", ["GetIsometryMatrix"],
            (k, x) => Mat(A(k, x).GetIsometryMatrix()),
            p => p.ValidA.Valid ? new MatrixValue(p.IsometryA) : InvalidNormals(p.ValidA));

        Add("Maps", "GetSimilarityMatrix", ["GetSimilarityMatrix"],
            (k, x) => Mat(A(k, x).GetSimilarityMatrix()),
            p => p.ValidA.Valid ? new MatrixValue(p.ScaleA * p.IsometryA) : InvalidNormals(p.ValidA));

        Add("Maps", "Matrix forms = maps of the identity (bits)", ["GetSimilarityMatrix", "GetIsometryMatrix"],
            (k, x) =>
            {
                var s = A(k, x);
                var identity = DenseMatrix.CreateIdentity(n);
                RealMatrix similarity = s.GetSimilarityMatrix();
                RealMatrix mapped = s.MapColumnVectors(identity);
                RealMatrix isometry = s.GetIsometryMatrix();
                RealMatrix unitMapped = s.WithScalingFactor(1.0).MapColumnVectors(identity);
                return new StorageValue([BitMismatches(similarity, mapped) + BitMismatches(isometry, unitMapped)]);
            },
            p => p.ValidA.Valid ? new StorageValue([0.0]) : InvalidNormals(p.ValidA),
            OperationKind.Consistency);

        Add("Maps", "MapVector (wrong dimension)", ["MapVector"],
            (k, x) => Vec(A(k, x).MapVector((RealVector)new DenseVector(n + 1))),
            _ => new UndefinedValue("vector of the wrong dimension"));

        // ---- Group operations -------------------------------------------------------------------------------------------

        Add("Group", "Compose", ["Compose"],
            (k, x) => Sim(A(k, x).Compose(B(k, x))),
            p => !p.ValidA.Valid ? InvalidNormals(p.ValidA)
                : !p.ValidB.Valid ? InvalidNormals(p.ValidB)
                : new SimilitudeValue(p.NormalsA.Append(p.NormalsB), p.ScaleA * p.ScaleB));

        Add("Group", "operator *", ["op_Multiply"],
            (k, x) => Sim((object)(A(k, x) * B(k, x))),
            p => !p.ValidA.Valid ? InvalidNormals(p.ValidA)
                : !p.ValidB.Valid ? InvalidNormals(p.ValidB)
                : new SimilitudeValue(p.NormalsA.Append(p.NormalsB), p.ScaleA * p.ScaleB));

        Add("Group", "operator /", ["op_Division"],
            (k, x) => Sim((object)(A(k, x) / B(k, x))),
            p => !p.ValidA.Valid ? InvalidNormals(p.ValidA)
                : !p.ValidB.Valid ? InvalidNormals(p.ValidB)
                : p.ScaleB.IsZero() ? new UndefinedValue("zero scale")
                : new SimilitudeValue(p.NormalsA.Append(p.NormalsB.ReverseColumns()), p.ScaleA / p.ScaleB));

        Add("Group", "GetInverse", ["GetInverse"],
            (k, x) => Sim(A(k, x).GetInverse()),
            p => !p.ValidA.Valid ? InvalidNormals(p.ValidA)
                : p.ScaleA.IsZero() ? new UndefinedValue("zero scale")
                : new SimilitudeValue(p.NormalsA.ReverseColumns(), Float128.One / p.ScaleA));

        Add("Group", "GetInverse (zero scale)", ["GetInverse"],
            (k, x) => Sim(k.Space.Similitude(x.NormalsA, 0.0).GetInverse()),
            p => p.ValidA.Valid ? new UndefinedValue("zero scale") : InvalidNormals(p.ValidA));

        Add("Group", "WithScalingFactor", ["WithScalingFactor"],
            (k, x) => Sim(A(k, x).WithScalingFactor(x.NewScale)),
            p => p.ValidA.Valid ? new SimilitudeValue(p.NormalsA, p.NewScale) : InvalidNormals(p.ValidA));

        Add("Group", "NormalizeReflections", ["NormalizeReflections"],
            (k, x) => Sim(A(k, x).NormalizeReflections()),
            p => p.ValidA.Valid ? new SimilitudeValue(NormalizedNormals(p, p.NormalsA), p.ScaleA) : InvalidNormals(p.ValidA));

        Add("Group", "ReflectInHyperplane", ["ReflectInHyperplane"],
            (k, x) => Sim(A(k, x).ReflectInHyperplane(x.HyperplaneNormal)),
            p =>
            {
                if (!p.ValidA.Valid) return InvalidNormals(p.ValidA);
                var validity = NormalsValid(p, p.HyperplaneNormal);
                return validity.Valid
                    ? new SimilitudeValue(Reflect(p.M, p.HyperplaneNormal, p.NormalsA), p.ScaleA) { DomainAmbiguous = validity.Ambiguous }
                    : InvalidNormals(validity);
            });

        Add("Group", "ReflectInHyperplane (null normal)", ["ReflectInHyperplane"],
            (k, x) => Sim(A(k, x).ReflectInHyperplane(x.NullNormal!)),
            p =>
            {
                if (p.NullNormal is null) return null;
                if (!p.ValidA.Valid) return InvalidNormals(p.ValidA);

                var validity = NormalsValid(p, p.NullNormal);
                return validity.Valid
                    ? new SimilitudeValue(Reflect(p.M, p.NullNormal, p.NormalsA), p.ScaleA) { DomainAmbiguous = validity.Ambiguous }
                    : InvalidNormals(validity);
            });

        Add("Group", "ReflectInSubspace", ["ReflectInSubspace"],
            (k, x) => Sim(A(k, x).ReflectInSubspace(Blade(k, x.SubspaceBasis, x.SubspaceWeight))),
            ReflectInSubspaceTruth);

        Add("Group", "MapSimilitude", ["MapSimilitude"],
            (k, x) => Sim(A(k, x).MapSimilitude(B(k, x))),
            p => !p.ValidA.Valid ? InvalidNormals(p.ValidA)
                : !p.ValidB.Valid ? InvalidNormals(p.ValidB)
                : p.ScaleA.IsZero() ? new UndefinedValue("zero scale")
                : new SimilitudeValue(Versor(p.M, p.NormalsA, p.NormalsB), p.ScaleB));

        // ---- Blades -----------------------------------------------------------------------------------------------------

        Add("Blades", "MapSubspace", ["MapSubspace"],
            (k, x) => Span(A(k, x).MapSubspace(Blade(k, x.SubspaceBasis, x.SubspaceWeight))),
            MapSubspaceTruth);

        Add("Blades", "MapBivector", ["MapBivector"],
            (k, x) => Mat(A(k, x).MapBivector(k.Space.BivectorFromCoefficientsMatrix(x.Bivector)).CoefficientsMatrix),
            p => p.ValidA.Valid
                ? new MatrixValue((p.ScaleA * p.ScaleA) * (p.IsometryA * p.Bivector * p.IsometryA.Transpose()))
                : InvalidNormals(p.ValidA));

        Add("Blades", "GetReflectionHyperplane", ["GetReflectionHyperplane"],
            (k, x) => Span(A(k, x).GetReflectionHyperplane(Math.Min(x.Index, x.NormalsA.ColumnCount - 1))),
            p => p.NormalsA.Columns == 0 ? null
                : p.ValidA.Valid ? Hyperplane(p, p.NormalsA.Column(Math.Min(p.Index, p.NormalsA.Columns - 1)))
                : InvalidNormals(p.ValidA));

        Add("Blades", "GetReflectionHyperplanes", ["GetReflectionHyperplanes"],
            (k, x) => SpanList(A(k, x).GetReflectionHyperplanes()),
            p => p.ValidA.Valid
                ? new SpanListValue(Enumerable.Range(0, p.NormalsA.Columns).Select(j => Hyperplane(p, p.NormalsA.Column(j))).ToList())
                : InvalidNormals(p.ValidA));

        Add("Blades", "IsInvariantSubspace (random blade)", ["IsInvariantSubspace"],
            (k, x) => Decision(A(k, x).IsInvariantSubspace(Blade(k, x.SubspaceBasis, x.SubspaceWeight))),
            p => p.ValidA.Valid ? Invariance(p, p.SubspaceBasis) : InvalidNormals(p.ValidA),
            OperationKind.Decision);

        Add("Blades", "IsInvariantSubspace (eigenspace)", ["IsInvariantSubspace"],
            (k, x) => Decision(A(k, x).IsInvariantSubspace(Blade(k, x.InvariantBasis, 1.0))),
            p => p.ValidA.Valid ? Invariance(p, p.InvariantBasis) : InvalidNormals(p.ValidA),
            OperationKind.Decision);

        // ---- Classification -------------------------------------------------------------------------------------------

        Add("Classification", "IsInIdentityComponent", ["IsInIdentityComponent"],
            (k, x) => Decision(A(k, x).IsInIdentityComponent()),
            p => p.ValidA.Valid ? IdentityComponent(p, p.NormalsA) : InvalidNormals(p.ValidA),
            OperationKind.Decision);

        Add("Classification", "IsScaledRotation", ["IsScaledRotation"],
            (k, x) => Decision(A(k, x).IsScaledRotation()),
            p => p.ValidA.Valid ? ScaledRotation(p, p.NormalsA, p.ScaleA) : InvalidNormals(p.ValidA),
            OperationKind.Decision);

        Add("Classification", "IsRotation", ["IsRotation"],
            (k, x) => Decision(A(k, x).IsRotation()),
            p =>
            {
                if (!p.ValidA.Valid) return InvalidNormals(p.ValidA);

                var scaledRotation = ScaledRotation(p, p.NormalsA, p.ScaleA);
                var distance = Math.Abs((p.ScaleA - Float128.One).ToDouble());
                var nearOne = distance <= p.Zero;
                return (nearOne, scaledRotation.Value) switch
                {
                    (false, false) => new DecisionValue(false, double.PositiveInfinity, 0.0),
                    (false, true) => new DecisionValue(false, distance, p.Zero),
                    (true, false) => scaledRotation,
                    _ => new DecisionValue(true, distance, p.Zero)
                };
            },
            OperationKind.Decision);

        Add("Classification", "HasBivectorLogarithm", ["HasBivectorLogarithm"],
            (k, x) => Decision(A(k, x).HasBivectorLogarithm()),
            p =>
            {
                if (!p.ValidA.Valid) return InvalidNormals(p.ValidA);

                var scaledRotation = ScaledRotation(p, p.NormalsA, p.ScaleA);
                if (!scaledRotation.Value) return scaledRotation;

                var (exists, ambiguous) = RealLogarithmExists(p.EigenA);
                return new DecisionValue(exists, scaledRotation.Quantity, scaledRotation.Threshold, ambiguous);
            },
            OperationKind.Decision);

        // ---- Logarithm ----------------------------------------------------------------------------------------------

        Add("Logarithm", "GetLogarithmMatrix (rotor)", ["GetLogarithmMatrix"],
            (k, x) => Mat(Rotor(k, x).GetLogarithmMatrix()),
            p => LogarithmTruth(p, p.NormalsRotor, p.ScaleRotor, p.IsometryRotor, p.EigenRotor, false, p.ValidRotor));

        Add("Logarithm", "GetLogarithmBivector (rotor)", ["GetLogarithmBivector"],
            (k, x) => Mat(Rotor(k, x).GetLogarithmBivector().CoefficientsMatrix),
            p => LogarithmTruth(p, p.NormalsRotor, p.ScaleRotor, p.IsometryRotor, p.EigenRotor, true, p.ValidRotor));

        Add("Logarithm", "GetLogarithmMatrix (arbitrary similitude)", ["GetLogarithmMatrix"],
            (k, x) => Mat(A(k, x).GetLogarithmMatrix()),
            p => LogarithmTruth(p, p.NormalsA, p.ScaleA, p.IsometryA, p.EigenA, false, p.ValidA));

        // ---- Eigen-analysis ---------------------------------------------------------------------------------------------

        Add("Eigen-analysis", "GetStandardEigenspaces", ["GetStandardEigenspaces"],
            (k, x) => EigenDictionary(A(k, x).GetStandardEigenspaces()),
            p => p.ValidA.Valid ? StandardSet(p.EigenA) : InvalidNormals(p.ValidA));

        Add("Eigen-analysis", "GetGeneralizedEigenspaces", ["GetGeneralizedEigenspaces"],
            (k, x) => EigenDictionary(A(k, x).GetGeneralizedEigenspaces()),
            p => p.ValidA.Valid ? GeneralizedSet(p.EigenA) : InvalidNormals(p.ValidA));

        Add("Eigen-analysis", "GetInvariantVectorSubspaces", ["GetInvariantVectorSubspaces"],
            (k, x) => SubspaceList(A(k, x).GetInvariantVectorSubspaces()),
            p => p.ValidA.Valid ? InvariantLines(p.EigenA) : InvalidNormals(p.ValidA));

        Add("Eigen-analysis", "GetInvariantBivectorSubspaces", ["GetInvariantBivectorSubspaces"],
            (k, x) => SubspaceList(A(k, x).GetInvariantBivectorSubspaces()),
            p => p.ValidA.Valid ? InvariantPlanes(p.EigenA) : InvalidNormals(p.ValidA));

        Add("Eigen-analysis", "GetEigenvectors", ["GetEigenvectors"],
            (k, x) => Eigenpairs(A(k, x).GetEigenvectors()),
            p => p.ValidA.Valid ? new EigenpairTruthValue(p.IsometryA, StandardSet(p.EigenA), p.EigenA) : InvalidNormals(p.ValidA));

        return catalog;
    }
}
