// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator

using System.Collections;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float256;
using GeometricAlgebraFulcrumLib.Utilities.Structures.IndexSets;
using GeometricAlgebraFulcrumLib.Utilities.Text.Loggers;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Subspaces;

using RealMatrix = Matrix<double>;
using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

/// <summary>
/// Accuracy evaluator for the shared subspace (blade) API of the quadratic-space representations
/// (QuadraticSubspaceBase and QuadraticSubspace&lt;,,,&gt;). WittSubspace, SylvesterSubspace and CanonicalSubspace are
/// contestants on equal terms, each scored against a double-double oracle. When the metric is Euclidean (the identity
/// I), EuclideanSubspace joins as a fourth contestant on the same terms, sharing the Witt frame; for every other
/// metric the Euclidean space does not exist and no Euclidean contestant is entered.
/// <para>
/// The oracle works on blades as k-vectors: a blade w·q₁∧⋯∧q_k is held by its Plücker coordinates, and products are
/// evaluated by their algebraic definitions in that representation. The left contraction is the repeated vector
/// contraction a⌋(e_{j₁}∧⋯) = Σ (−1)^m ⟨a, e_{j_m}⟩ (⋯), which holds for any metric; the right contraction follows by
/// reversion; duals are contractions onto the coordinate pseudoscalar of the contestant's own frame; sums are sums of
/// Plücker coordinates. Metric projections, reflections, factorisations, decompositions and the constrained solves use
/// their defining linear algebra. The Euclidean-geometry members (principal angles, Slerp, the Karcher mean, the
/// span predicates) are evaluated with double-double trigonometric functions obtained from the matrix exponential and
/// logarithm. Results are compared through Plücker coordinates, so the stored basis of a blade never matters, only
/// the blade.
/// </para>
/// <para>
/// Fairness: each trial defines its exact problem in a home frame that alternates between Witt and canonical
/// coordinates. Every contestant receives the problem rounded once into its own coordinates (Witt, Sylvester and
/// Euclidean share Witt coordinates); blades are passed with assumeOrthonormal set, so the stored basis and weight
/// are exactly the numbers received and index-defined results have an exact per-frame truth. Bases and vectors transport by T·X,
/// maps by T·X·Tᵀ, weights, local coordinates and indices are unchanged.
/// </para>
/// <para>
/// Strata: generic blades of every grade; structured inputs (a second blade at principal angles 10⁻⁹ to 10⁻³ from the
/// first, null blades of indefinite metrics, blades contained in the first); and wide-range inputs (weights scaled by
/// 10^±20, vectors by 10^±100). Decisions carry the library's decisive quantity and threshold.
/// </para>
/// <para>
/// Restricted: principal angles and the distances built on them are scored for definite metrics only (for indefinite
/// metrics the library's arccos/arccosh branch has no reference here). AlignWithBasis and AlignWithSubspace are
/// scored by the span and magnitude of the aligned blade and by consistency with the returned similitude. GA text and
/// the LinFloat64/XGa exports are scored by agreement. Not covered: MapUsingCGaMusicalIsomorphism (its Minkowski
/// convention is representation-specific), RotateUsing beyond the empty rotation sequence, and the class-specific API
/// (CGa members of CanonicalSubspace, the metric-orthogonal bases of SylvesterSubspace, the Witt factories, and the
/// Grassmann-delegated members of EuclideanSubspace: AlignTo, the optimal rotation matrices, the min and max principal
/// angles, FromPoints and GetInvariantEigenspaces). SetSpace(EuclideanQuadraticSpace) is covered in the Euclidean
/// configurations, the only ones that build an EuclideanQuadraticSpace.
/// </para>
/// </summary>
public sealed class SubspacesAccuracyEvaluator
    : AccuracyEvaluatorBase<SubspacesAccuracyEvaluator.Input, SubspacesAccuracyEvaluator.Problem>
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
        var consoleFilePath = Path.Combine(@"D:\", "SubspacesAccuracyEvaluator.txt");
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
                var evaluator = new SubspacesAccuracyEvaluator(space, name, trials, seed) { CsvPath = csvPath };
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
        int Stratum,
        RealMatrix QA, double WA,
        RealMatrix QB, double WB,
        RealMatrix QC, double WC,
        RealMatrix QN, double WN,
        RealMatrix QH, double WH,
        RealVector V,
        RealVector Normal,
        RealVector Local,
        RealVector InSpan,
        RealMatrix Map,
        RealMatrix X,
        double S,
        double T,
        int Index,
        int Seed);

    /// <summary>
    /// The inputs of one trial in double-double, in one frame, with the frame's metric and the library tolerances: what
    /// the oracle evaluates. A is the main blade, B a blade of the same grade, C a blade of another grade, N a null blade
    /// (indefinite metrics; otherwise a generic blade) and H a hyperplane.
    /// </summary>
    public sealed class Problem
    {
        public required OracleFrame Frame { get; init; }
        public required int Stratum { get; init; }
        public required Float128Matrix QA { get; init; }
        public required Float128 WA { get; init; }
        public required Float128Matrix QB { get; init; }
        public required Float128 WB { get; init; }
        public required Float128Matrix QC { get; init; }
        public required Float128 WC { get; init; }
        public required Float128Matrix QN { get; init; }
        public required Float128 WN { get; init; }
        public required Float128Matrix QH { get; init; }
        public required Float128 WH { get; init; }
        public required Float128Matrix V { get; init; }
        public required Float128Matrix Normal { get; init; }
        public required Float128Matrix Local { get; init; }
        public required Float128Matrix InSpan { get; init; }
        public required Float128Matrix Map { get; init; }
        public required Float128Matrix X { get; init; }
        public required Float128 S { get; init; }
        public required double T { get; init; }
        public required int Index { get; init; }
        public required int Seed { get; init; }
        public required SubspaceTolerances Tol { get; init; }

        public int N => Frame.Metric.Rows;

        public int K => QA.Columns;

        public Float128Matrix M => Frame.Metric;

        public double Mu => Frame.MetricEntryScale;

        /// <summary>A as a k-vector (Plücker coordinates of w·∧Q).</summary>
        public KVector A => KVector.Of(QA, WA);

        public KVector B => KVector.Of(QB, WB);

        public KVector C => KVector.Of(QC, WC);

        /// <summary>The first k − 1 columns of A with weight 1 (a blade contained in A).</summary>
        public Float128Matrix QFactor => QA.SubColumns(0, Math.Max(QA.Columns - 1, 0));

        /// <summary>A with its first basis vector negated (the reversed orientation).</summary>
        public Float128Matrix QReversed
        {
            get
            {
                var q = QA.Clone();
                if (q.Columns > 0)
                    for (var i = 0; i < q.Rows; i++)
                        q[i, 0] = -q[i, 0];
                return q;
            }
        }

        /// <summary>The weight of the reversed blade (the scalar case negates the weight instead).</summary>
        public Float128 WReversed => QA.Columns == 0 ? -WA : WA;
    }

    /// <summary>The library tolerances of the space under test, and its signature.</summary>
    public sealed record SubspaceTolerances(
        double Zero, double Geometric, double Equivalence, double Rank, int Positive, int Negative)
    {
        public bool Definite => Positive == 0 || Negative == 0;

        public bool Euclidean => Negative == 0;
    }

    // -----------------------------------------------------------------------------------------------------------------
    // Construction
    // -----------------------------------------------------------------------------------------------------------------

    private readonly List<Contestant> _contestants;
    private readonly List<Operation<Input, Problem>> _catalog;
    private readonly SubspaceTolerances _tolerances;

    public SubspacesAccuracyEvaluator(WittQuadraticSpace wittSpace, string spaceName = "", int trials = 200, int seed = 42)
        : base("Subspaces", ConfigurationNameOf(wittSpace, spaceName), wittSpace.Dimensions, trials, seed)
    {
        ArgumentNullException.ThrowIfNull(wittSpace);

        WittSpace = wittSpace;
        CanonicalSpace = wittSpace.ToCanonicalSpace();
        SylvesterSpace = wittSpace.ToSylvesterSpace();

        var n = Dimensions;
        var identity = DenseMatrix.CreateIdentity(n);
        var wittMetric = Float128Matrix.FromReal(WittSpace.GetMetricWeightedColumnVectors(identity));
        var canonicalMetricDouble = CanonicalSpace.GetMetricWeightedColumnVectors(identity);
        var canonicalMetric = Float128Matrix.FromReal(canonicalMetricDouble);
        var hadamard = ExactHadamard(WittSpace.GetHadamardMatrix());

        WittFrame = new OracleFrame("Witt", wittMetric, Float128Matrix.Identity(n));
        CanonicalFrame = new OracleFrame("canonical", canonicalMetric, hadamard);

        var frameDefect = Float128Matrix.RelativeDistance(hadamard.Transpose() * wittMetric * hadamard, canonicalMetric);
        if (frameDefect > 1e-28)
            Console.WriteLine($"[{ConfigurationName}] warning: Hᵀ·M_W·H differs from M_C by {frameDefect:E3} (relative).");

        var sylvesterMetric = Float128Matrix.FromReal(SylvesterSpace.GetMetricWeightedColumnVectors(identity));
        var sylvesterDefect = Float128Matrix.RelativeDistance(sylvesterMetric, wittMetric);
        if (sylvesterDefect > 0.0)
            Console.WriteLine($"[{ConfigurationName}] note: the Sylvester metric differs from the Witt metric by {sylvesterDefect:E3} " +
                              "(relative); this rounding is charged to Sylvester's algorithmic error.");

        int positive = 0, negative = 0;
        for (var i = 0; i < n; i++)
        {
            if (canonicalMetricDouble[i, i] > 0.0) positive++;
            if (canonicalMetricDouble[i, i] < 0.0) negative++;
        }

        var t = WittSpace.Tolerances;
        _tolerances = new SubspaceTolerances(t.Zero, t.Geometric, t.Equivalence, t.Rank, positive, negative);

        // The Euclidean representation exists only for the Euclidean metric, where the Witt metric is exactly the
        // identity I; it keeps the Witt coordinates, in which that metric is already exact.
        EuclideanSpace = wittSpace.IsEuclidean && _tolerances.Euclidean ? wittSpace.ToEuclideanSpace() : null;

        if (EuclideanSpace is { } euclideanSpace)
        {
            var euclideanMetric = Float128Matrix.FromReal(euclideanSpace.GetMetricWeightedColumnVectors(identity));
            var euclideanDefect = Float128Matrix.RelativeDistance(euclideanMetric, wittMetric);
            if (euclideanDefect > 0.0)
                Console.WriteLine($"[{ConfigurationName}] note: the Euclidean metric differs from the Witt metric by {euclideanDefect:E3} " +
                                  "(relative); this rounding is charged to Euclidean's algorithmic error.");
        }

        _contestants =
        [
            new Contestant("Witt", "W", WittFrame, WittSpace),
            new Contestant("Sylvester", "S", WittFrame, SylvesterSpace),
            new Contestant("Canonical", "C", CanonicalFrame, CanonicalSpace)
        ];

        // The Euclidean contestant is entered only for the Euclidean metric. It shares the Witt frame, so it receives
        // exactly the rounded input of Witt and Sylvester and is scored against the same frame truth.
        if (EuclideanSpace is { } contestantSpace)
            _contestants.Add(new Contestant("Euclidean", "E", WittFrame, contestantSpace));

        _catalog = BuildCatalog();
    }

    public WittQuadraticSpace WittSpace { get; }

    public CanonicalQuadraticSpace CanonicalSpace { get; }

    public SylvesterQuadraticSpace SylvesterSpace { get; }

    /// <summary>The Euclidean space the Euclidean contestant lives in; null unless the metric is exactly the identity.</summary>
    public EuclideanQuadraticSpace? EuclideanSpace { get; }

    public OracleFrame WittFrame { get; }

    public OracleFrame CanonicalFrame { get; }

    private bool IsIndefinite => _tolerances.Positive > 0 && _tolerances.Negative > 0;

    protected override IReadOnlyList<Contestant> Contestants => _contestants;

    protected override IReadOnlyList<OracleFrame> HomeFrames => [WittFrame, CanonicalFrame];

    protected override IReadOnlyList<string> Strata { get; } = ["generic", "structured", "wide-range"];

    protected override IReadOnlyList<Operation<Input, Problem>> Catalog => _catalog;

    protected override IEnumerable<Type> CoveredApiTypes => [typeof(QuadraticSubspaceBase), typeof(QuadraticSubspace<,,,>)];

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

    // -----------------------------------------------------------------------------------------------------------------
    // k-vectors (Plücker coordinates) and their algebra, in double-double
    // -----------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// A k-vector of an n-dimensional space by its coefficients on the coordinate k-blades e_{i₁}∧⋯∧e_{i_k}
    /// (i₁ &lt; ⋯ &lt; i_k), in ascending mask order. Blades are the decomposable k-vectors.
    /// </summary>
    public sealed class KVector
    {
        private static readonly Dictionary<(int, int), (List<ulong> Masks, Dictionary<ulong, int> Index)> Layouts = new();

        public KVector(int dimensions, int grade, Float128[] coefficients)
        {
            Dimensions = dimensions;
            Grade = grade;
            Coefficients = coefficients;
        }

        public int Dimensions { get; }

        public int Grade { get; }

        public Float128[] Coefficients { get; }

        public static (List<ulong> Masks, Dictionary<ulong, int> Index) Layout(int n, int k)
        {
            lock (Layouts)
            {
                if (Layouts.TryGetValue((n, k), out var layout)) return layout;
                var masks = OracleKernels.Subsets(n, k);
                var index = new Dictionary<ulong, int>();
                for (var i = 0; i < masks.Count; i++) index[masks[i]] = i;
                layout = (masks, index);
                Layouts[(n, k)] = layout;
                return layout;
            }
        }

        public static KVector Of(Float128Matrix basis, Float128 weight)
            => new(basis.Rows, basis.Columns, OracleKernels.PluckerCoordinates(basis, weight));

        public static KVector Zero(int n, int k) => new(n, k, new Float128[Layout(n, k).Masks.Count]);

        public static KVector Scalar(int n, Float128 value) => new(n, 0, [value]);

        public KVector Scale(Float128 factor) => new(Dimensions, Grade, Coefficients.Select(c => c * factor).ToArray());

        public KVector Add(KVector other, int sign = 1)
            => new(Dimensions, Grade, Coefficients.Zip(other.Coefficients, (a, b) => sign > 0 ? a + b : a - b).ToArray());

        public double Norm => Math.Sqrt(Coefficients.Sum(c => c.ToDouble() * c.ToDouble()));

        /// <summary>
        /// The vector contraction a⌋X, given the covector m = M·a: a⌋(e_{j₀}∧⋯∧e_{j_{g−1}}) = Σ_m (−1)^m ⟨a, e_{j_m}⟩ (⋯ without
        /// e_{j_m}), and ⟨a, e_j⟩ = (M·a)_j for any metric.
        /// </summary>
        public KVector Contract(Float128Matrix covector)
        {
            var n = Dimensions;
            if (Grade == 0) return Zero(n, 0);

            var (masks, _) = Layout(n, Grade - 1);
            var (_, sourceIndex) = Layout(n, Grade);
            var result = new Float128[masks.Count];
            for (var t = 0; t < masks.Count; t++)
            {
                var mask = masks[t];
                var sum = Float128.Zero;
                for (var i = 0; i < n; i++)
                {
                    if ((mask & (1UL << i)) != 0) continue;
                    var position = System.Numerics.BitOperations.PopCount(mask & ((1UL << i) - 1));
                    var term = covector[i, 0] * Coefficients[sourceIndex[mask | (1UL << i)]];
                    sum = position % 2 == 0 ? sum + term : sum - term;
                }

                result[t] = sum;
            }

            return new KVector(n, Grade - 1, result);
        }
    }

    private enum ImageRankKind { Full, ExactLoss, Undecided }

    /// <summary>
    /// Classifies the columns of an image X·Q by the library's orthonormalisation rule (thin QR; the diagonal of R is
    /// significant when it exceeds max(Rank·max diag R, Rank)): Full when every diagonal entry exceeds 100 times that
    /// threshold, ExactLoss when a diagonal entry vanishes to double-double precision (an exact rank loss, such as a
    /// projection onto a smaller subspace or zeroed coordinates), Undecided otherwise.
    /// </summary>
    private static ImageRankKind ImageRank(Float128Matrix columns, double rankTolerance)
    {
        var k = columns.Columns;
        if (k == 0) return ImageRankKind.Full;

        var diagonal = new double[k];
        var q = new List<Float128Matrix>(k);
        var largest = 0.0;
        for (var j = 0; j < k; j++)
        {
            var v = columns.Column(j);
            var original = Math.Max(v.Norm, 1e-300);
            for (var pass = 0; pass < 2; pass++)
                foreach (var qi in q)
                    v -= (qi.Transpose() * v)[0, 0] * qi;

            var norm = v.FrobeniusNorm();
            diagonal[j] = norm.ToDouble();
            largest = Math.Max(largest, diagonal[j]);
            if (diagonal[j] <= 1e-24 * original) return ImageRankKind.ExactLoss;
            q.Add(v.Map(z => z / norm));
        }

        if (k == 1) return diagonal[0] > 0.0 ? ImageRankKind.Full : ImageRankKind.ExactLoss;
        var threshold = Math.Max(rankTolerance * largest, rankTolerance);
        return diagonal.All(d => d > 100.0 * threshold) ? ImageRankKind.Full : ImageRankKind.Undecided;
    }

    private static int ReverseSign(int grade) => grade * (grade - 1) / 2 % 2 == 0 ? 1 : -1;

    /// <summary>The left contraction A⌋X = w·a₁⌋(a₂⌋(⋯(a_r⌋X))) of the blade A = w·∧Q; the scalar zero if grade A exceeds grade X.</summary>
    private static KVector LeftContraction(Float128Matrix metric, Float128Matrix q, Float128 weight, KVector x)
    {
        if (q.Columns > x.Grade) return KVector.Scalar(x.Dimensions, Float128.Zero);

        var result = x;
        for (var j = q.Columns - 1; j >= 0; j--)
            result = result.Contract(metric * q.Column(j));
        return result.Scale(weight);
    }

    /// <summary>The right contraction A⌊B = (B̃⌋Ã)~ for blades A (grade r) and B (grade s ≤ r).</summary>
    private static KVector RightContraction(Float128Matrix metric, Float128Matrix qa, Float128 wa, Float128Matrix qb, Float128 wb)
    {
        var r = qa.Columns;
        var s = qb.Columns;
        var n = metric.Rows;
        if (s > r) return KVector.Scalar(n, Float128.Zero);

        var reversedA = KVector.Of(qa, wa).Scale(ReverseSign(r));
        var inner = LeftContraction(metric, qb, wb * ReverseSign(s), reversedA);
        return inner.Scale(ReverseSign(r - s));
    }

    // -----------------------------------------------------------------------------------------------------------------
    // Double-double scalar functions, through the matrix exponential and logarithm
    // -----------------------------------------------------------------------------------------------------------------

    private static Float128Matrix Scalar1(Float128 x)
    {
        var m = new Float128Matrix(1, 1);
        m[0, 0] = x;
        return m;
    }

    private static Float128 Exp(Float128 x) => Float128Matrix.Exp(Scalar1(x))[0, 0];

    private static Float128 Log(Float128 x) => Float128Matrix.PrincipalLog(Scalar1(x))[0, 0];

    /// <summary>(cos x, sin x) from exp of the rotation generator [[0, −x], [x, 0]].</summary>
    private static (Float128 Cos, Float128 Sin) CosSin(Float128 x)
    {
        var g = new Float128Matrix(2, 2);
        g[0, 1] = -x;
        g[1, 0] = x;
        var r = Float128Matrix.Exp(g);
        return (r[0, 0], r[1, 0]);
    }

    private static readonly Lazy<Float128> PiLazy = new(() => (Float128)4.0 * Atan2(Float128.One, Float128.One));

    private static Float128 Pi => PiLazy.Value;

    /// <summary>atan2(y, x) from the principal logarithm of [[x, −y], [y, x]] = r·rotation(θ).</summary>
    private static Float128 Atan2(Float128 y, Float128 x)
    {
        if (y.IsZero()) return x.High >= 0.0 ? Float128.Zero : Pi;
        var m = new Float128Matrix(2, 2);
        m[0, 0] = x;
        m[0, 1] = -y;
        m[1, 0] = y;
        m[1, 1] = x;
        return Float128Matrix.PrincipalLog(m)[1, 0];
    }

    // -----------------------------------------------------------------------------------------------------------------
    // Double-double linear algebra: one-sided Jacobi SVD and symmetric eigenvalues
    // -----------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// Thin SVD D = U·diag(σ)·Vᵀ of an m × k matrix by one-sided (Hestenes) Jacobi, in double-double, with σ in
    /// descending order. A zero singular value has a zero column of U.
    /// </summary>
    private static (Float128Matrix U, Float128[] Sigma, Float128Matrix V) Svd(Float128Matrix d)
    {
        var m = d.Rows;
        var k = d.Columns;
        var u = d.Clone();
        var v = Float128Matrix.Identity(k);

        for (var sweep = 0; sweep < 80; sweep++)
        {
            var rotated = false;
            for (var p = 0; p < k - 1; p++)
            for (var q = p + 1; q < k; q++)
            {
                Float128 alpha = Float128.Zero, beta = Float128.Zero, gamma = Float128.Zero;
                for (var i = 0; i < m; i++)
                {
                    alpha += u[i, p] * u[i, p];
                    beta += u[i, q] * u[i, q];
                    gamma += u[i, p] * u[i, q];
                }

                if (gamma.IsZero() || Float128.Abs(gamma).ToDouble() <= 1e-33 * Math.Sqrt(alpha.ToDouble() * beta.ToDouble()))
                    continue;

                rotated = true;
                var zeta = (beta - alpha) / ((Float128)2.0 * gamma);
                var t = (zeta.High >= 0.0 ? Float128.One : -Float128.One) / (Float128.Abs(zeta) + Float128.Sqrt(Float128.One + zeta * zeta));
                var c = Float128.One / Float128.Sqrt(Float128.One + t * t);
                var s = c * t;
                for (var i = 0; i < m; i++)
                {
                    var a = u[i, p];
                    var b = u[i, q];
                    u[i, p] = c * a - s * b;
                    u[i, q] = s * a + c * b;
                }

                for (var i = 0; i < k; i++)
                {
                    var a = v[i, p];
                    var b = v[i, q];
                    v[i, p] = c * a - s * b;
                    v[i, q] = s * a + c * b;
                }
            }

            if (!rotated) break;
        }

        var sigma = new Float128[k];
        for (var j = 0; j < k; j++)
        {
            var norm = Float128.Zero;
            for (var i = 0; i < m; i++) norm += u[i, j] * u[i, j];
            sigma[j] = Float128.Sqrt(norm);
            for (var i = 0; i < m; i++)
                u[i, j] = sigma[j].IsZero() ? Float128.Zero : u[i, j] / sigma[j];
        }

        var order = Enumerable.Range(0, k).OrderByDescending(j => sigma[j].ToDouble()).ToArray();
        var su = new Float128Matrix(m, k);
        var sv = new Float128Matrix(k, k);
        var ss = new Float128[k];
        for (var j = 0; j < k; j++)
        {
            ss[j] = sigma[order[j]];
            for (var i = 0; i < m; i++) su[i, j] = u[i, order[j]];
            for (var i = 0; i < k; i++) sv[i, j] = v[i, order[j]];
        }

        return (su, ss, sv);
    }

    /// <summary>
    /// The principal angles (ascending) between span(QA) and span(QB) in the Euclidean structure: cos θ from the
    /// singular values of QAᵀQB, sin θ from the singular values of (I − QA·QAᵀ)·QB, combined by atan2.
    /// </summary>
    private static Float128[] PrincipalAngles(Float128Matrix qa, Float128Matrix qb)
    {
        var (_, cos, _) = Svd(qa.Transpose() * qb);
        var rejected = qb - qa * (qa.Transpose() * qb);
        var (_, sin, _) = Svd(rejected);
        var k = cos.Length;
        var angles = new Float128[k];
        for (var i = 0; i < k; i++)
            angles[i] = Atan2(sin[k - 1 - i], cos[i]);
        return angles;
    }

    /// <summary>The eigenvalues of the metric Gram matrix QᵀMQ (double precision), for rank and null decisions.</summary>
    private static double[] GramEigenvalues(Float128Matrix metric, Float128Matrix q)
    {
        if (q.Columns == 0) return [];
        var gram = (q.Transpose() * (metric * q)).ToReal();
        return gram.Evd(Symmetricity.Symmetric).EigenValues.Select(z => z.Real).ToArray();
    }

    /// <summary>
    /// The library's rank rule: an eigenvalue counts as zero when |λ| ≤ τ = Rank·max(μ, max|λ|). Returns the rank and
    /// whether an eigenvalue lies within a factor 100 of τ.
    /// </summary>
    private static (int Rank, bool Ambiguous, double Quantity, double Threshold) GramRank(Problem p, Float128Matrix q)
    {
        var eigenvalues = GramEigenvalues(p.M, q);
        if (eigenvalues.Length == 0) return (0, false, double.PositiveInfinity, 0.0);

        var largest = eigenvalues.Max(Math.Abs);
        var tau = p.Tol.Rank * Math.Max(p.Mu, largest);
        var smallest = eigenvalues.Min(Math.Abs);
        var rank = eigenvalues.Count(l => Math.Abs(l) > tau);
        var ambiguous = eigenvalues.Any(l => Math.Abs(l) >= 1e-2 * tau && Math.Abs(l) <= 1e2 * tau);
        return (rank, ambiguous, smallest, tau);
    }

    /// <summary>The M-orthogonal projector P = Q·G⁻¹·QᵀM (I for k = n, 0 for k = 0); null for a degenerate blade.</summary>
    private static Float128Matrix? Projector(Problem p, Float128Matrix q)
    {
        var n = p.N;
        if (q.Columns == 0) return new Float128Matrix(n, n);
        if (q.Columns == n) return Float128Matrix.Identity(n);

        var (rank, ambiguous, _, _) = GramRank(p, q);
        if (rank < q.Columns || ambiguous) return null;

        var gram = q.Transpose() * (p.M * q);
        return q * gram.Solve(q.Transpose() * p.M);
    }

    private static Float128 GramDeterminant(Problem p, Float128Matrix q)
        => q.Columns == 0 ? Float128.One : (q.Transpose() * (p.M * q)).Determinant();

    /// <summary>
    /// The blade B with B ∧ C = A, for a blade C = wC·∧QC contained in A = wA·∧QA: B = λ·∧K, where K is an orthonormal
    /// basis of the part of span(QA) Euclidean-orthogonal to span(QC) and λ = ⟨A, K∧C⟩/‖K∧C‖² in Plücker coordinates.
    /// </summary>
    private static KVector? FactorTruth(Float128Matrix qa, Float128 wa, Float128Matrix qc, Float128 wc)
    {
        var k = qa.Columns;
        var j = qc.Columns;
        if (j > k) return null;
        if (j == 0) return KVector.Of(qa, wa / wc);

        var qcOrthonormal = qc.Orthonormalize();
        if (qcOrthonormal.Columns != j) return null;

        var rest = qa - qcOrthonormal * (qcOrthonormal.Transpose() * qa);
        var (u, sigma, _) = Svd(rest);
        var basis = u.SubColumns(0, k - j);
        for (var i = 0; i < k - j; i++)
            if (!(sigma[i].ToDouble() > 1e-8)) return null;

        var product = KVector.Of(basis.Append(qc), wc);
        var a = KVector.Of(qa, wa);
        var dot = Float128.Zero;
        var normSq = Float128.Zero;
        for (var i = 0; i < a.Coefficients.Length; i++)
        {
            dot += a.Coefficients[i] * product.Coefficients[i];
            normSq += product.Coefficients[i] * product.Coefficients[i];
        }

        return KVector.Of(basis, dot / normSq);
    }

    /// <summary>A k-vector truth: the blade (oriented or not), or any zero blade when the coefficients vanish.</summary>
    private static OracleValue BladeTruth(KVector x, double scale, bool unoriented = false)
    {
        if (!(x.Norm > 1e-20 * Math.Max(scale, 1e-300)))
            return ZeroBladeTruth(scale);
        return new BladeValue(x.Dimensions, x.Grade, x.Coefficients, unoriented);
    }

    /// <summary>The zero blade: any grade, with Plücker coordinates of size zero relative to the input scale.</summary>
    private static OracleValue ZeroBladeTruth(double scale)
        => new ResidualValue(actual => actual is BladeValue b
            ? new Score(Math.Sqrt(b.Plucker.Sum(c => c.ToDouble() * c.ToDouble())) / Math.Max(scale, 1e-300))
            : new Score(double.PositiveInfinity, $"unexpected output type {actual.GetType().Name}"), "zero blade");

    /// <summary>
    /// A compound decision: the value, and the part whose quantity lies closest to its threshold (on a log scale) as the
    /// decisive one. Ambiguous when that quantity is within a factor 100 of its threshold.
    /// </summary>
    private static DecisionValue Decide(bool value, params (double Quantity, double Threshold)[] parts)
    {
        if (parts.Length == 0) return new DecisionValue(value, double.PositiveInfinity, 0.0);

        var decisive = parts.OrderBy(t => Math.Abs(Math.Log(Math.Max(t.Quantity, 1e-300) / Math.Max(t.Threshold, 1e-300)))).First();
        var ratio = decisive.Quantity / Math.Max(decisive.Threshold, 1e-300);
        return new DecisionValue(value, decisive.Quantity, decisive.Threshold, ratio >= 1e-2 && ratio <= 1e2);
    }

    // -----------------------------------------------------------------------------------------------------------------
    // Problem generation (home frame; bases are built Euclidean-orthonormal in double-double and rounded once)
    // -----------------------------------------------------------------------------------------------------------------

    private RealVector Uniform(Random random, int count)
    {
        var v = new DenseVector(count);
        for (var i = 0; i < count; i++)
            v[i] = 2.0 * random.NextDouble() - 1.0;
        return v;
    }

    private Float128Matrix UniformMatrix(Random random, int columns)
    {
        var m = new Float128Matrix(Dimensions, columns);
        for (var j = 0; j < columns; j++)
        for (var i = 0; i < Dimensions; i++)
            m[i, j] = 2.0 * random.NextDouble() - 1.0;
        return m;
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

    private static double SignedWeight(Random random)
        => (random.Next(2) == 0 ? -1.0 : 1.0) * (0.5 + 1.5 * random.NextDouble());

    private double Weight(Random random, int stratum)
        => stratum == 2 ? SignedWideScale(random, 20.0) : SignedWeight(random);

    /// <summary>A Euclidean-orthonormal basis of a random k-dimensional subspace.</summary>
    private Float128Matrix RandomBasis(Random random, int k)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            var q = UniformMatrix(random, k).Orthonormalize();
            if (q.Columns == k) return q;
        }

        throw new InvalidOperationException("Could not draw a basis.");
    }

    private static double NormRatio(OracleFrame frame, Float128Matrix v)
    {
        var e = (v.Transpose() * v)[0, 0];
        return e.IsZero() ? 0.0 : ((v.Transpose() * (frame.Metric * v))[0, 0] / e).ToDouble();
    }

    private Float128Matrix GenericVector(Random random, OracleFrame frame, int sign)
    {
        for (var attempt = 0; attempt < 5000; attempt++)
        {
            var v = UniformMatrix(random, 1);
            var ratio = NormRatio(frame, v);
            if (sign != 0 && Math.Sign(ratio) != sign) continue;
            if (Math.Abs(ratio) >= 0.1) return v;
        }

        throw new InvalidOperationException("Could not draw a generic vector.");
    }

    /// <summary>
    /// A null blade of grade k ≥ 1 of an indefinite metric: a null direction u and k − 1 directions M-orthogonal to u,
    /// so that u lies in the radical of the blade's metric Gram matrix.
    /// </summary>
    private Float128Matrix NullBasis(Random random, OracleFrame frame, int k)
    {
        var m = frame.Metric;
        var a = GenericVector(random, frame, +1);
        var b = GenericVector(random, frame, -1);
        var qa = (a.Transpose() * (m * a))[0, 0];
        var qb = (b.Transpose() * (m * b))[0, 0];
        var c = (a.Transpose() * (m * b))[0, 0];
        var t = (-c + Float128.Sqrt(c * c - qa * qb)) / qb;
        var u = a + t * b;

        var mu = m * u;
        var s = UniformMatrix(random, 1);
        var basis = u;
        for (var j = 1; j < k; j++)
        {
            var r = UniformMatrix(random, 1);
            basis = basis.Append(r - ((mu.Transpose() * r)[0, 0] / (mu.Transpose() * s)[0, 0]) * s);
        }

        return basis.Orthonormalize();
    }

    /// <summary>A basis at small principal angles (10⁻⁹ to 10⁻³) from the given one.</summary>
    private Float128Matrix NearBasis(Random random, Float128Matrix q)
    {
        if (q.Columns == 0) return q;
        var size = Math.Pow(10.0, -9.0 + 6.0 * random.NextDouble());
        var perturbed = q + (Float128)size * UniformMatrix(random, q.Columns);
        return perturbed.Orthonormalize();
    }

    protected override Input Generate(Random random, OracleFrame home, int stratum)
    {
        var n = Dimensions;
        var k = random.Next(n + 1);

        var qa = k == 0 ? new Float128Matrix(n, 0) : RandomBasis(random, k);
        var qb = k == 0 ? new Float128Matrix(n, 0) : RandomBasis(random, k);
        var j = random.Next(n + 1);
        var qc = j == 0 ? new Float128Matrix(n, 0) : RandomBasis(random, j);

        if (stratum == 1)
        {
            switch (random.Next(3))
            {
                case 0:
                    qb = NearBasis(random, qa);
                    break;
                case 1:
                    if (IsIndefinite && k > 0) qa = NullBasis(random, home, k);
                    break;
                default:
                    if (k > 0)
                    {
                        // C contained in A: a random subspace of span(A).
                        var inner = random.Next(1, k + 1);
                        qc = (qa * RandomCoefficients(random, k, inner)).Orthonormalize();
                    }

                    break;
            }
        }

        var kn = Math.Max(k, 1);
        var qn = IsIndefinite ? NullBasis(random, home, kn) : RandomBasis(random, kn);

        // A hyperplane, with a Euclidean-orthonormal basis of the complement of a random normal.
        var normalH = UniformMatrix(random, 1);
        var qh = normalH.Append(Float128Matrix.Identity(n)).Orthonormalize().SubColumns(1, n - 1);

        var v = UniformMatrix(random, 1);
        var local = new Float128Matrix(k, 1);
        for (var i = 0; i < k; i++) local[i, 0] = 2.0 * random.NextDouble() - 1.0;
        if (stratum == 2)
        {
            v = (Float128)WideScale(random, 60.0) * v;
            local = (Float128)WideScale(random, 60.0) * local;
        }

        var inSpan = qa * local;

        return new Input(
            Stratum: stratum,
            QA: qa.ToReal(), WA: Weight(random, stratum),
            QB: qb.ToReal(), WB: Weight(random, stratum),
            QC: qc.ToReal(), WC: Weight(random, stratum),
            QN: qn.ToReal(), WN: SignedWeight(random),
            QH: qh.ToReal(), WH: SignedWeight(random),
            V: v.ToRealVector(),
            Normal: GenericVector(random, home, 0).ToRealVector(),
            Local: k == 0 ? new DenseVector(0) : local.ToRealVector(),
            InSpan: k == 0 ? new DenseVector(n) : inSpan.ToRealVector(),
            Map: UniformMatrix(random, n).ToReal(),
            X: UniformMatrix(random, Math.Min(n, 3)).ToReal(),
            S: SignedWeight(random),
            T: 0.05 + 0.9 * random.NextDouble(),
            Index: random.Next(n + 1),
            Seed: random.Next());
    }

    private static Float128Matrix RandomCoefficients(Random random, int rows, int columns)
    {
        var m = new Float128Matrix(rows, columns);
        for (var j = 0; j < columns; j++)
        for (var i = 0; i < rows; i++)
            m[i, j] = 2.0 * random.NextDouble() - 1.0;
        return m;
    }

    // -----------------------------------------------------------------------------------------------------------------
    // Conversions between doubles and double-double, transport and perturbation
    // -----------------------------------------------------------------------------------------------------------------

    private static Float128Matrix ColumnOf(RealVector v)
        => v.Count == 0 ? new Float128Matrix(0, 1) : Float128Matrix.FromVector(v);

    protected override Problem ToProblem(Input x, OracleFrame frame) => new()
    {
        Frame = frame,
        Stratum = x.Stratum,
        QA = Float128Matrix.FromReal(x.QA), WA = x.WA,
        QB = Float128Matrix.FromReal(x.QB), WB = x.WB,
        QC = Float128Matrix.FromReal(x.QC), WC = x.WC,
        QN = Float128Matrix.FromReal(x.QN), WN = x.WN,
        QH = Float128Matrix.FromReal(x.QH), WH = x.WH,
        V = Float128Matrix.FromVector(x.V),
        Normal = Float128Matrix.FromVector(x.Normal),
        Local = ColumnOf(x.Local),
        InSpan = Float128Matrix.FromVector(x.InSpan),
        Map = Float128Matrix.FromReal(x.Map),
        X = Float128Matrix.FromReal(x.X),
        S = x.S,
        T = x.T,
        Index = x.Index,
        Seed = x.Seed,
        Tol = _tolerances
    };

    private static Problem MapProblem(
        Problem p, OracleFrame frame, Func<Float128Matrix, Float128Matrix> columns, Func<Float128Matrix, Float128Matrix> map,
        Func<Float128Matrix, Float128Matrix> local, Func<Float128, Float128> scalar) => new()
    {
        Frame = frame,
        Stratum = p.Stratum,
        QA = columns(p.QA), WA = scalar(p.WA),
        QB = columns(p.QB), WB = scalar(p.WB),
        QC = columns(p.QC), WC = scalar(p.WC),
        QN = columns(p.QN), WN = scalar(p.WN),
        QH = columns(p.QH), WH = scalar(p.WH),
        V = columns(p.V),
        Normal = columns(p.Normal),
        Local = local(p.Local),
        InSpan = columns(p.InSpan),
        Map = map(p.Map),
        X = columns(p.X),
        S = scalar(p.S),
        T = p.T,
        Index = p.Index,
        Seed = p.Seed,
        Tol = p.Tol
    };

    /// <summary>Bases and vectors transport by T·X, maps by T·X·Tᵀ; weights, local coordinates and indices are unchanged.</summary>
    protected override Problem Transport(Problem p, OracleFrame from, OracleFrame to)
    {
        var t = from.TransportTo(to);
        var tt = t.Transpose();
        return MapProblem(p, to, x => x.Columns == 0 ? x : t * x, x => t * x * tt, x => x, s => s);
    }

    protected override Input Round(Problem p) => new(
        p.Stratum,
        p.QA.ToReal(), p.WA.ToDouble(),
        p.QB.ToReal(), p.WB.ToDouble(),
        p.QC.ToReal(), p.WC.ToDouble(),
        p.QN.ToReal(), p.WN.ToDouble(),
        p.QH.ToReal(), p.WH.ToDouble(),
        p.V.ToRealVector(), p.Normal.ToRealVector(),
        p.Local.Rows == 0 ? new DenseVector(0) : p.Local.ToRealVector(),
        p.InSpan.ToRealVector(),
        p.Map.ToReal(), p.X.ToReal(),
        p.S.ToDouble(), p.T, p.Index, p.Seed);

    /// <summary>
    /// Perturbs every entry by a relative 2⁻⁶⁰. Blade bases are perturbed too, which perturbs the blade (span and
    /// magnitude) within the class of nearly orthonormal bases the library accepts with assumeOrthonormal.
    /// </summary>
    protected override Problem Perturb(Problem p, Random random, double delta)
    {
        Float128 Factor() => Float128.One + delta * (2.0 * random.NextDouble() - 1.0);
        Float128Matrix Entries(Float128Matrix x) => x.Map(v => v * Factor());
        return MapProblem(p, p.Frame, Entries, Entries, Entries, s => s * Factor());
    }

    // -----------------------------------------------------------------------------------------------------------------
    // Composite truths
    // -----------------------------------------------------------------------------------------------------------------

    private static Float128Matrix UnitPseudoscalarBasis(int n) => Float128Matrix.Identity(n);

    /// <summary>A⌋I with I = e₁∧⋯∧e_n, the coordinate pseudoscalar of the frame, in the given metric.</summary>
    private static KVector ContractOntoPseudoscalar(Float128Matrix metric, Float128Matrix q, Float128 w)
        => LeftContraction(metric, q, w, KVector.Of(UnitPseudoscalarBasis(metric.Rows), Float128.One));

    /// <summary>The Euclidean Hodge dual ⋆A = (−1)^(k(k−1)/2)·(A ⌋_E I).</summary>
    private static KVector HodgeDual(Float128Matrix q, Float128 w)
        => ContractOntoPseudoscalar(Float128Matrix.Identity(q.Rows), q, w).Scale(ReverseSign(q.Columns));

    /// <summary>
    /// An orthonormal basis of the dominant column space of [Q₁ Q₂] (singular values above 1e-10 of the largest); null
    /// when a singular value lies between 1e-14 and 1e-7 of the largest (a numerically ambiguous rank).
    /// </summary>
    private static Float128Matrix? JoinBasis(Float128Matrix q1, Float128Matrix q2)
    {
        var all = q1.Append(q2);
        if (all.Columns == 0) return all;
        var (u, sigma, _) = Svd(all);
        var largest = sigma[0].ToDouble();
        if (!(largest > 0.0)) return new Float128Matrix(q1.Rows, 0);
        var rank = 0;
        foreach (var s in sigma)
        {
            var ratio = s.ToDouble() / largest;
            if (ratio >= 1e-14 && ratio <= 1e-7) return null;
            if (ratio > 1e-10) rank++;
        }

        return u.SubColumns(0, rank);
    }

    /// <summary>
    /// An orthonormal basis of span(QA) ∩ span(QB): QA·U for the singular values of QAᵀQB equal to 1 (1 − σ ≤ 1e-12);
    /// null when 1 − σ lies between 1e-16 and 1e-4 for some σ (numerically ambiguous).
    /// </summary>
    private static Float128Matrix? MeetBasis(Float128Matrix qa, Float128Matrix qb)
    {
        if (qa.Columns == 0 || qb.Columns == 0) return new Float128Matrix(qa.Rows, 0);
        var (u, sigma, _) = Svd(qa.Transpose() * qb);
        var count = 0;
        foreach (var s in sigma)
        {
            var gap = 1.0 - s.ToDouble();
            if (gap > 1e-12 && gap <= 1e-4) return null;
            if (gap <= 1e-12) count++;
        }

        return (qa * u).SubColumns(0, count);
    }

    /// <summary>Geodesic interpolation of blades as the library defines it (Euclidean principal directions, geometric weights).</summary>
    private static OracleValue? SlerpTruth(Problem p, double t)
    {
        var k = p.K;
        if (t <= p.Tol.Zero) return BladeTruth(p.A, Math.Abs(p.WA.ToDouble()));
        if (t >= 1.0 - p.Tol.Zero) return BladeTruth(p.B, Math.Abs(p.WB.ToDouble()));

        var magnitude = Exp((Float128)(1.0 - t) * Log(Float128.Abs(p.WA)) + (Float128)t * Log(Float128.Abs(p.WB)));
        var signA = Math.Sign(p.WA.High);
        var signB = Math.Sign(p.WB.High);
        if (k == 0)
        {
            var scalarSign = signA == signB ? signA : t < 0.5 ? signA : signB;
            return BladeTruth(KVector.Scalar(p.N, (Float128)scalarSign * magnitude), magnitude.ToDouble());
        }

        var (u, sigma, v) = Svd(p.QA.Transpose() * p.QB);
        if (sigma.Any(s => !(s.ToDouble() > 1e-6))) return null; // Principal angle near π/2: the frame is not unique.

        var ua = p.QA * u;
        var w = p.QB * v;
        var basis = new Float128Matrix(p.N, k);
        for (var j = 0; j < k; j++)
        {
            var wj = w.Column(j) - sigma[j] * ua.Column(j);
            var sinTheta = Float128.Sqrt((wj.Transpose() * wj)[0, 0]);
            Float128Matrix column;
            if (sinTheta.IsZero())
            {
                column = ua.Column(j);
            }
            else
            {
                var theta = Atan2(sinTheta, sigma[j]);
                var (cos, sin) = CosSin((Float128)t * theta);
                column = cos * ua.Column(j) + (sin / sinTheta) * wj;
            }

            for (var i = 0; i < p.N; i++) basis[i, j] = column[i, 0];
        }

        var orientationA = signA * Math.Sign(u.Determinant().High);
        var orientationB = signB * Math.Sign(v.Determinant().High);
        var sign = orientationA == orientationB ? orientationA : t < 0.5 ? orientationA : orientationB;
        return BladeTruth(KVector.Of(basis, (Float128)sign * magnitude), magnitude.ToDouble());
    }

    /// <summary>
    /// The Karcher mean span of subspaces on the Grassmannian, by the library's Riemannian gradient iteration run to
    /// convergence in double-double (Log_Q(P) = U·atan(Σ)·Vᵀ for the thin SVD of P(QᵀP)⁻¹ − Q, Exp_Q(Δ) =
    /// (Q·V·cos Σ + U·sin Σ)·Vᵀ), started at the first subspace.
    /// </summary>
    private static Float128Matrix? KarcherSpan(IReadOnlyList<Float128Matrix> subspaces)
    {
        var q = subspaces[0];
        var k = q.Columns;
        var n = q.Rows;
        for (var iteration = 0; iteration < 300; iteration++)
        {
            var delta = new Float128Matrix(n, k);
            foreach (var s in subspaces)
            {
                var cross = q.Transpose() * s;
                var d = s * cross.Inverse() - q;
                var (u, sigma, v) = Svd(d);
                var atan = new Float128Matrix(k, k);
                for (var j = 0; j < k; j++) atan[j, j] = Atan2(sigma[j], Float128.One);
                delta += u * atan * v.Transpose();
            }

            delta = (Float128.One / new Float128(subspaces.Count, 0.0)) * delta;
            var step = delta.Norm;
            {
                var (u, sigma, v) = Svd(delta);
                var cos = new Float128Matrix(k, k);
                var sin = new Float128Matrix(k, k);
                for (var j = 0; j < k; j++)
                {
                    var (c, s) = CosSin(sigma[j]);
                    cos[j, j] = c;
                    sin[j, j] = s;
                }

                q = ((q * v * cos + u * sin) * v.Transpose()).Orthonormalize();
                if (q.Columns != k) return null;
            }

            if (step < 1e-30) break;
        }

        return q;
    }

    // -----------------------------------------------------------------------------------------------------------------
    // Invocation helpers (dynamic dispatch, so one descriptor drives every subspace type)
    // -----------------------------------------------------------------------------------------------------------------

    private static RealMatrix Columns(RealMatrix q, int count)
    {
        var result = new DenseMatrix(q.RowCount, count);
        for (var j = 0; j < count; j++)
            result.SetColumn(j, q.Column(j));
        return result;
    }

    private static dynamic Sub(Contestant k, RealMatrix q, double w)
        => q.ColumnCount == 0 ? k.Space.Scalar(w) : k.Space.Subspace(q, w, true);

    private static dynamic A(Contestant k, Input x) => Sub(k, x.QA, x.WA);

    private static dynamic B(Contestant k, Input x) => Sub(k, x.QB, x.WB);

    private static dynamic C(Contestant k, Input x) => Sub(k, x.QC, x.WC);

    private static dynamic NullBlade(Contestant k, Input x) => Sub(k, x.QN, x.WN);

    private static dynamic Hyperplane(Contestant k, Input x) => Sub(k, x.QH, x.WH);

    private static dynamic Factor(Contestant k, Input x) => Sub(k, Columns(x.QA, Math.Max(x.QA.ColumnCount - 1, 0)), 1.0);

    private static dynamic Scaled(Contestant k, Input x, double factor) => Sub(k, x.QA, factor * x.WA);

    private static dynamic Reversed(Contestant k, Input x)
    {
        if (x.QA.ColumnCount == 0) return k.Space.Scalar(-x.WA);
        var q = x.QA.Clone();
        q.SetColumn(0, -q.Column(0));
        return k.Space.Subspace(q, x.WA, true);
    }

    private Float128Matrix BasisOf(QuadraticSubspaceBase s)
        => s.SubspaceDimensions == 0 ? new Float128Matrix(Dimensions, 0) : Float128Matrix.FromReal(s.GetBasisMatrix());

    private OracleValue Blade(object subspace)
    {
        var s = (QuadraticSubspaceBase)subspace;
        return BladeValue.FromBasis(BasisOf(s), s.Weight);
    }

    private OracleValue UBlade(object subspace)
    {
        var s = (QuadraticSubspaceBase)subspace;
        return BladeValue.FromBasis(BasisOf(s), s.Weight, unoriented: true);
    }

    private OracleValue SpanOf(object subspace)
    {
        var s = (QuadraticSubspaceBase)subspace;
        return new SpanValue(BasisOf(s), false);
    }

    private OracleValue BladeList(object subspaces)
        => new BladeListValue(((IEnumerable)subspaces).Cast<QuadraticSubspaceBase>()
            .Select(s => BladeValue.FromBasis(BasisOf(s), s.Weight, unoriented: true)).ToList());

    /// <summary>Grade, weight and basis entries of a subspace, bit for bit.</summary>
    private static double[] Raw(object subspace)
    {
        var s = (QuadraticSubspaceBase)subspace;
        var data = new List<double> { s.SubspaceDimensions, s.Weight };
        if (s.SubspaceDimensions > 0) data.AddRange(s.GetBasisMatrix().ToColumnMajorArray());
        return data.ToArray();
    }

    private static double[] RawTruth(Float128Matrix q, double w)
    {
        var data = new List<double> { q.Columns, w };
        if (q.Columns > 0) data.AddRange(q.ToReal().ToColumnMajorArray());
        return data.ToArray();
    }

    private static OracleValue Mat(object matrix) => new MatrixValue(Float128Matrix.FromReal((RealMatrix)matrix));

    private static OracleValue Vec(object vector) => new MatrixValue(Float128Matrix.FromVector((RealVector)vector));

    private static OracleValue Num(object value) => new ScalarValue((double)value);

    private static OracleValue Decision(object value) => DecisionValue.Actual((bool)value);

    private static OracleValue Flags(params object[] values)
        => new StorageValue(values.Select(v => v switch
        {
            bool b => b ? 1.0 : 0.0,
            int i => i,
            double d => d,
            _ => Convert.ToDouble(v)
        }).ToArray());

    /// <summary>A log-sign DeterminantData as a value.</summary>
    private static OracleValue DeterminantValue(object data)
    {
        dynamic d = data;
        bool isZero = d.Sign.IsZero;
        bool isPositive = d.Sign.IsPositive;
        double logAbs = d.LogOfAbs;
        return new ScalarValue(isZero ? 0.0 : (isPositive ? 1.0 : -1.0) * Math.Exp(logAbs));
    }

    private static OracleValue Threw(Action action)
    {
        try
        {
            action();
            return Flags(false);
        }
        catch (Exception)
        {
            return Flags(true);
        }
    }

    private static Array TypedArray(params object[] items)
    {
        var array = Array.CreateInstance(items[0].GetType(), items.Length);
        for (var i = 0; i < items.Length; i++)
            array.SetValue(items[i], i);
        return array;
    }

    private static readonly OracleValue Applies = new TextValue("");

    // -----------------------------------------------------------------------------------------------------------------
    // Operation catalog
    // -----------------------------------------------------------------------------------------------------------------

    private List<Operation<Input, Problem>> BuildCatalog()
    {
        var n = Dimensions;
        var catalog = new List<Operation<Input, Problem>>();

        void Add(string group, string name, string[] covers, Func<Contestant, Input, OracleValue> invoke,
            Func<Problem, OracleValue?> oracle, OperationKind kind = OperationKind.Value, bool acrossFrames = false)
            => catalog.Add(new Operation<Input, Problem>
            {
                Name = name, Group = group, Covers = covers, Invoke = invoke, Oracle = oracle, Kind = kind,
                ConsensusAcrossFrames = acrossFrames
            });

        double Abs(Float128 w) => Math.Abs(w.ToDouble());

        // The library's null rule on A: rank of the metric Gram matrix below k (ambiguous near the threshold).
        bool Degenerate(Problem p, Float128Matrix q)
        {
            if (q.Columns == 0) return false;
            var (rank, ambiguous, _, _) = GramRank(p, q);
            return rank < q.Columns || ambiguous;
        }

        Float128 MagnitudeSquared(Problem p) => p.WA * p.WA * GramDeterminant(p, p.QA);

        double GramScale(Problem p, int k) => Math.Pow(p.Mu, k);

        // ---- Data -----------------------------------------------------------------------------------------------------

        Add("Data", "Shape and counts",
            ["SpaceDimensions", "SubspaceDimensions", "DualSubspaceDimensions", "Grade", "Count", "BaseSpace", "BaseGrassmannSpace"],
            (k, x) =>
            {
                var a = A(k, x);
                return Flags(a.SpaceDimensions, a.SubspaceDimensions, a.DualSubspaceDimensions, a.Grade, a.Count,
                    a.BaseSpace.Dimensions, a.BaseGrassmannSpace.Dimensions);
            },
            p => Flags(p.N, p.K, p.N - p.K, p.K, p.K, p.N, p.N),
            OperationKind.Consistency);

        Add("Data", "Tolerances", ["Tolerances"],
            (k, x) =>
            {
                var t = A(k, x).Tolerances;
                return Flags((double)t.Zero, (double)t.Geometric, (double)t.Equivalence, (double)t.Rank);
            },
            p => Flags(p.Tol.Zero, p.Tol.Geometric, p.Tol.Equivalence, p.Tol.Rank),
            OperationKind.Consistency);

        Add("Data", "Weights", ["Weight", "AbsWeight", "BaseGrassmannSubspace"],
            (k, x) =>
            {
                var a = A(k, x);
                return Flags(a.Weight, a.AbsWeight, a.BaseGrassmannSubspace.Weight);
            },
            p => Flags(p.WA.High, Math.Abs(p.WA.High), p.WA.High),
            OperationKind.Consistency);

        Add("Data", "Grade and weight flags",
            ["IsScalar", "IsVector", "IsBivector", "IsTrivector", "IsOfGrade", "IsZero", "IsNearZero", "IsNearUnitWeight"],
            (k, x) =>
            {
                var a = A(k, x);
                return Flags(a.IsScalar(), a.IsVector(), a.IsBivector(), a.IsTrivector(), a.IsOfGrade(x.Index),
                    a.IsZero(), a.IsNearZero(), a.IsNearZero(1e-9), a.IsNearUnitWeight());
            },
            p =>
            {
                var w = Math.Abs(p.WA.High);
                return Flags(p.K == 0, p.K == 1, p.K == 2, p.K == 3, p.K == p.Index, w == 0.0, w <= p.Tol.Zero, w <= 1e-9,
                    Math.Abs(w - 1.0) <= p.Tol.Equivalence);
            },
            OperationKind.Consistency);

        Add("Data", "IsValid", ["IsValid"],
            (k, x) =>
            {
                var a = A(k, x);
                return Flags(a.IsValid(), a.IsValid(1e-6));
            },
            _ => Flags(true, true),
            OperationKind.Consistency);

        Add("Data", "WeightedMetricGramMatrix", ["WeightedMetricGramMatrix"],
            (k, x) => Mat(A(k, x).WeightedMetricGramMatrix),
            p =>
            {
                if (p.K == 0) return null;
                var gram = p.QA.Transpose() * (p.M * p.QA);
                var c2 = Exp(Log(Float128.Abs(p.WA)) * (Float128)(2.0 / p.K));
                var weighted = c2 * gram;
                if (p.WA.High < 0.0)
                    for (var i = 0; i < p.K; i++)
                    {
                        weighted[p.K - 1, i] = -weighted[p.K - 1, i];
                        weighted[i, p.K - 1] = -weighted[i, p.K - 1];
                    }

                return new MatrixValue(weighted);
            });

        Add("Data", "MetricGramMatrixDeterminant", ["MetricGramMatrixDeterminant"],
            (k, x) => DeterminantValue(A(k, x).MetricGramMatrixDeterminant),
            p => new ScalarValue(GramDeterminant(p, p.QA), GramScale(p, p.K)));

        Add("Data", "MetricGramRank", ["MetricGramRank"],
            (k, x) => Flags(A(k, x).MetricGramRank),
            p =>
            {
                var (rank, ambiguous, _, _) = GramRank(p, p.QA);
                return ambiguous ? null : Flags(rank);
            },
            OperationKind.Consistency);

        DecisionValue NullDecision(Problem p, Float128Matrix q)
        {
            if (q.Columns == 0) return new DecisionValue(false, double.PositiveInfinity, 0.0);
            var (rank, _, smallest, tau) = GramRank(p, q);
            return Decide(rank < q.Columns, (smallest, tau));
        }

        Add("Data", "IsNull", ["IsNull"],
            (k, x) => Decision(A(k, x).IsNull()),
            p => NullDecision(p, p.QA),
            OperationKind.Decision);

        Add("Data", "IsNull (null blade)", ["IsNull"],
            (k, x) => Decision(NullBlade(k, x).IsNull()),
            p => NullDecision(p, p.QN),
            OperationKind.Decision);

        Add("Data", "MetricVolume", ["MetricVolume"],
            (k, x) => Num(A(k, x).MetricVolume()),
            p => Degenerate(p, p.QA) ? null : new ScalarValue(Float128.Sqrt(Float128.Abs(GramDeterminant(p, p.QA)))));

        // ---- Index-defined data (exact per-frame truths: the stored basis is the basis received) ----------------------

        Add("Index-defined", "Indexers", ["Item"],
            (k, x) =>
            {
                var a = A(k, x);
                var data = new List<double>();
                for (var i = 0; i < x.QA.ColumnCount; i++)
                    data.AddRange(((RealVector)a[i]).ToArray());
                for (var c = 0; c < x.QA.ColumnCount; c++)
                for (var r = 0; r < n; r++)
                    data.Add((double)a[r, c]);
                return new StorageValue(data.ToArray());
            },
            p =>
            {
                var q = p.QA.ToReal().ToColumnMajorArray();
                return new StorageValue(q.Concat(q).ToArray());
            },
            OperationKind.Consistency);

        Add("Index-defined", "BasisVector, BasisVectors and GetEnumerator", ["BasisVector", "BasisVectors", "GetEnumerator"],
            (k, x) =>
            {
                var a = A(k, x);
                var data = new List<double>();
                for (var i = 0; i < x.QA.ColumnCount; i++)
                    data.AddRange(((RealVector)a.BasisVector(i)).ToArray());
                foreach (var v in (IEnumerable<RealVector>)a.BasisVectors())
                    data.AddRange(v.ToArray());
                foreach (var v in (IEnumerable<RealVector>)a)
                    data.AddRange(v.ToArray());
                return new StorageValue(data.ToArray());
            },
            p =>
            {
                var q = p.QA.ToReal().ToColumnMajorArray();
                return new StorageValue(q.Concat(q).Concat(q).ToArray());
            },
            OperationKind.Consistency);

        Add("Index-defined", "GetBasisMatrix and GetWeightedBasisMatrix", ["GetBasisMatrix", "GetWeightedBasisMatrix"],
            (k, x) =>
            {
                var a = A(k, x);
                RealMatrix basis = a.GetBasisMatrix();
                RealMatrix weighted = a.GetWeightedBasisMatrix();
                return new StorageValue(basis.ToColumnMajorArray().Concat(weighted.ToColumnMajorArray()).ToArray());
            },
            p =>
            {
                var q = p.QA.ToReal().ToColumnMajorArray();
                return new StorageValue(q.Concat(q.Select(v => p.WA.High * v)).ToArray());
            },
            OperationKind.Consistency);

        Add("Index-defined", "Clone and WithWeight", ["Clone", "WithWeight"],
            (k, x) => new StorageValue(Raw(A(k, x).Clone()).Concat(Raw(A(k, x).WithWeight(x.S))).ToArray()),
            p => new StorageValue(RawTruth(p.QA, p.WA.High).Concat(RawTruth(p.QA, p.S.High)).ToArray()),
            OperationKind.Consistency);

        Add("Index-defined", "SetSpace (all representations, with and without weight)", ["SetSpace"],
            (k, x) =>
            {
                var a = (QuadraticSubspaceBase)A(k, x);
                return new StorageValue(
                    Raw(a.SetSpace(WittSpace)).Concat(Raw(a.SetSpace(WittSpace, x.S)))
                        .Concat(Raw(a.SetSpace(CanonicalSpace))).Concat(Raw(a.SetSpace(CanonicalSpace, x.S)))
                        .Concat(Raw(a.SetSpace(SylvesterSpace))).Concat(Raw(a.SetSpace(SylvesterSpace, x.S))).ToArray());
            },
            p =>
            {
                var plain = RawTruth(p.QA, p.WA.High);
                var weighted = RawTruth(p.QA, p.S.High);
                return new StorageValue(plain.Concat(weighted).Concat(plain).Concat(weighted).Concat(plain).Concat(weighted).ToArray());
            },
            OperationKind.Consistency);

        // The Euclidean target exists only in the Euclidean configurations, so this operation is entered into the
        // catalog there alone; like the targets above, it keeps the basis and the weight bit for bit.
        if (EuclideanSpace is { } euclideanSpace)
            Add("Index-defined", "SetSpace (Euclidean, with and without weight)", ["SetSpace"],
                (k, x) =>
                {
                    var a = (QuadraticSubspaceBase)A(k, x);
                    return new StorageValue(
                        Raw(a.SetSpace(euclideanSpace)).Concat(Raw(a.SetSpace(euclideanSpace, x.S))).ToArray());
                },
                p =>
                {
                    var plain = RawTruth(p.QA, p.WA.High);
                    var weighted = RawTruth(p.QA, p.S.High);
                    return new StorageValue(plain.Concat(weighted).ToArray());
                },
                OperationKind.Consistency);

        OracleValue VectorTruth(Problem p) => p.K == 1
            ? new MatrixValue(p.WA * p.QA.Column(0))
            : new UndefinedValue("not a vector");

        Add("Index-defined", "ToVector", ["ToVector"],
            (k, x) => Vec(A(k, x).ToVector()),
            VectorTruth);

        Add("Index-defined", "ToVectorAsArray1D", ["ToVectorAsArray1D"],
            (k, x) => new MatrixValue(Float128Matrix.FromVector(RealVector.Build.Dense((double[])A(k, x).ToVectorAsArray1D()))),
            VectorTruth);

        Add("Index-defined", "ToVectorCopyToArray1D", ["ToVectorCopyToArray1D"],
            (k, x) =>
            {
                var destination = new double[n];
                A(k, x).ToVectorCopyToArray1D(destination, 0, n);
                return new MatrixValue(Float128Matrix.FromVector(RealVector.Build.Dense(destination)));
            },
            VectorTruth);

        Add("Index-defined", "Vector and XGa exports (throwing behaviour, consensus)",
            ["ToVector2D", "ToVector3D", "ToVector4D", "ToVectorNd", "ToVGaScalar", "ToVGaVector", "ToVGaBivector", "ToVGaKVector", "ToVGaMultivector"],
            (k, x) =>
            {
                var a = A(k, x);
                var parts = new[]
                {
                    Threw(() => a.ToVector2D()), Threw(() => a.ToVector3D()), Threw(() => a.ToVector4D()), Threw(() => a.ToVectorNd()),
                    Threw(() => a.ToVGaScalar(1.0)), Threw(() => a.ToVGaVector(1.0)), Threw(() => a.ToVGaBivector(1.0)),
                    Threw(() => a.ToVGaKVector(1.0)), Threw(() => a.ToVGaMultivector(1.0))
                };
                return new StorageValue(parts.SelectMany(v => ((StorageValue)v).Data).ToArray());
            },
            _ => Applies,
            OperationKind.Consensus, acrossFrames: true);

        Add("Index-defined", "GetBivectorMatrix", ["GetBivectorMatrix"],
            (k, x) => Mat(A(k, x).GetBivectorMatrix()),
            p =>
            {
                if (p.K != 2) return new UndefinedValue("not a bivector");
                var u = p.QA.Column(0);
                var v = p.QA.Column(1);
                return new MatrixValue(p.WA * (u * v.Transpose() - v * u.Transpose()));
            });

        Add("Index-defined", "SpanningVectors", ["SpanningVectors"],
            (k, x) =>
            {
                var vectors = ((IEnumerable<RealVector>)A(k, x).SpanningVectors()).ToList();
                var m = new Float128Matrix(n, vectors.Count);
                for (var j = 0; j < vectors.Count; j++)
                for (var i = 0; i < n; i++)
                    m[i, j] = vectors[j][i];
                return new MatrixValue(m);
            },
            p =>
            {
                if (p.K == 0) return null;
                var c = Exp(Log(Float128.Abs(p.WA)) / new Float128(p.K, 0.0));
                var m = c * p.QA;
                if (p.WA.High < 0.0)
                    for (var i = 0; i < p.N; i++)
                        m[i, p.K - 1] = -m[i, p.K - 1];
                return new MatrixValue(m);
            });

        Add("Index-defined", "BasisVectorsAsSubspaces", ["BasisVectorsAsSubspaces"],
            (k, x) => BladeList(A(k, x).BasisVectorsAsSubspaces()),
            p => new BladeListValue(Enumerable.Range(0, p.K)
                .Select(j => BladeValue.FromBasis(p.QA.Column(j), Float128.One, unoriented: true)).ToList()));

        Add("Index-defined", "SpanningVectorsAsSubspaces", ["SpanningVectorsAsSubspaces"],
            (k, x) => BladeList(A(k, x).SpanningVectorsAsSubspaces()),
            p =>
            {
                if (p.K == 0) return new BladeListValue([]);
                var c = Exp(Log(Float128.Abs(p.WA)) / new Float128(p.K, 0.0));
                return new BladeListValue(Enumerable.Range(0, p.K)
                    .Select(j => BladeValue.FromBasis(p.QA.Column(j), c, unoriented: true)).ToList());
            });

        OracleValue DictionaryValue(object dictionary, int grade)
        {
            var dict = (Dictionary<IndexSet, double>)dictionary;
            var (masks, _) = KVector.Layout(n, grade);
            var result = new Float128Matrix(masks.Count, 1);
            var found = 0;
            for (var i = 0; i < masks.Count; i++)
                if (dict.TryGetValue(IndexSet.CreateFromUInt64Pattern(masks[i]), out var value))
                {
                    result[i, 0] = value;
                    found++;
                }

            return found == dict.Count
                ? new MatrixValue(result)
                : new MatrixValue(result.Map(_ => (Float128)double.NaN)); // A key outside the grade: structural.
        }

        OracleValue DictionaryTruth(Problem p, Float128 scale)
        {
            var coefficients = p.A.Scale(scale).Coefficients;
            var threshold = p.Tol.Zero * coefficients.Max(c => Math.Abs(c.ToDouble()));
            var result = new Float128Matrix(coefficients.Length, 1);
            for (var i = 0; i < coefficients.Length; i++)
                result[i, 0] = Math.Abs(coefficients[i].ToDouble()) > threshold ? coefficients[i] : Float128.Zero;
            return new MatrixValue(result, Abs(p.WA) * Abs(scale));
        }

        Add("Index-defined", "GetGaBasisScalarDictionary", ["GetGaBasisScalarDictionary"],
            (k, x) => DictionaryValue(A(k, x).GetGaBasisScalarDictionary(1.0), x.QA.ColumnCount),
            p => DictionaryTruth(p, Float128.One));

        Add("Index-defined", "GetGaBasisScalarDictionary (scaled)", ["GetGaBasisScalarDictionary"],
            (k, x) => DictionaryValue(A(k, x).GetGaBasisScalarDictionary(x.S), x.QA.ColumnCount),
            p => DictionaryTruth(p, p.S));

        var labels = Enumerable.Range(1, n).Select(i => $"b{i}").ToArray();

        Add("Index-defined", "ToGaText", ["ToGaText", "ToString"],
            (k, x) =>
            {
                var a = A(k, x);
                return new TextValue((string)a.ToGaText(null) + "|" + (string)a.ToString());
            },
            _ => Applies, OperationKind.Consensus);

        Add("Index-defined", "ToGaText (labels)", ["ToGaText"],
            (k, x) => new TextValue((string)A(k, x).ToGaText(labels)),
            _ => Applies, OperationKind.Consensus);

        Add("Index-defined", "ToGaLaTeX", ["ToGaLaTeX"],
            (k, x) => new TextValue((string)A(k, x).ToGaLaTeX(null)),
            _ => Applies, OperationKind.Consensus);

        Add("Index-defined", "ToGaLaTeX (labels)", ["ToGaLaTeX"],
            (k, x) => new TextValue((string)A(k, x).ToGaLaTeX(labels)),
            _ => Applies, OperationKind.Consensus);

        Add("Index-defined", "RandomizeBasis", ["RandomizeBasis"],
            (k, x) => Blade(A(k, x).RandomizeBasis(new Random(x.Seed), false)),
            p => BladeTruth(p.A, Abs(p.WA)));

        Add("Index-defined", "RandomizeBasis (orientation ignored)", ["RandomizeBasis"],
            (k, x) => UBlade(A(k, x).RandomizeBasis(new Random(x.Seed), true)),
            p => BladeTruth(p.A, Abs(p.WA), unoriented: true));

        Add("Index-defined", "FilterBasisVectors", ["FilterBasisVectors"],
            (k, x) => Blade(A(k, x).FilterBasisVectors((Func<RealVector, bool>)(v => v[0] > 0.0))),
            p =>
            {
                var kept = Enumerable.Range(0, p.K).Where(j => p.QA[0, j].ToDouble() > 0.0).ToArray();
                var q = new Float128Matrix(p.N, kept.Length);
                for (var j = 0; j < kept.Length; j++)
                for (var i = 0; i < p.N; i++)
                    q[i, j] = p.QA[i, kept[j]];
                return BladeTruth(KVector.Of(q, p.WA), Abs(p.WA));
            });

        // ---- Invariants -------------------------------------------------------------------------------------------------

        Add("Invariants", "MagnitudeSquared", ["MagnitudeSquared"],
            (k, x) => Num(A(k, x).MagnitudeSquared()),
            p => new ScalarValue(MagnitudeSquared(p), Abs(p.WA) * Abs(p.WA) * GramScale(p, p.K)));

        Add("Invariants", "Magnitude", ["Magnitude"],
            (k, x) => Num(A(k, x).Magnitude()),
            p => new ScalarValue(Float128.Sqrt(Float128.Abs(MagnitudeSquared(p)))));

        Add("Invariants", "Squared", ["Squared"],
            (k, x) => Num(A(k, x).Squared()),
            p => new ScalarValue((Float128)ReverseSign(p.K) * MagnitudeSquared(p), Abs(p.WA) * Abs(p.WA) * GramScale(p, p.K)));

        Add("Invariants", "HermitianNormSquared", ["HermitianNormSquared"],
            (k, x) => Num(A(k, x).HermitianNormSquared()),
            p => new ScalarValue(Float128.Abs(MagnitudeSquared(p)), Abs(p.WA) * Abs(p.WA) * GramScale(p, p.K)));

        Add("Invariants", "HermitianNorm", ["HermitianNorm"],
            (k, x) => Num(A(k, x).HermitianNorm()),
            p => new ScalarValue(Float128.Sqrt(Float128.Abs(MagnitudeSquared(p)))));

        Add("Invariants", "PseudoscalarScalingFactor", ["PseudoscalarScalingFactor"],
            (k, x) => Num(A(k, x).PseudoscalarScalingFactor()),
            p => p.K != p.N
                ? null
                : new ScalarValue((Float128)Math.Sign(p.QA.Determinant().High) * p.WA * Float128.Sqrt(Float128.Abs(GramDeterminant(p, p.QA)))));

        Add("Invariants", "PseudoscalarOrientation", ["PseudoscalarOrientation"],
            (k, x) =>
            {
                var sign = A(k, x).PseudoscalarOrientation();
                bool isZero = sign.IsZero;
                bool isPositive = sign.IsPositive;
                return new ScalarValue(isZero ? 0.0 : isPositive ? 1.0 : -1.0);
            },
            p => p.K != p.N
                ? new UndefinedValue("not a full-grade subspace")
                : new ScalarValue(Math.Sign(p.QA.Determinant().High), 1.0));

        Add("Invariants", "InnerProduct (same grade)", ["InnerProduct"],
            (k, x) => Num(A(k, x).InnerProduct(B(k, x))),
            p => new ScalarValue((Float128)ReverseSign(p.K) * p.WA * p.WB *
                                 (p.K == 0 ? Float128.One : (p.QA.Transpose() * (p.M * p.QB)).Determinant()),
                Abs(p.WA) * Abs(p.WB) * GramScale(p, p.K)));

        Add("Invariants", "InnerProduct (other grade)", ["InnerProduct"],
            (k, x) => Num(A(k, x).InnerProduct(C(k, x))),
            p => new ScalarValue(p.QC.Columns != p.K
                    ? Float128.Zero
                    : (Float128)ReverseSign(p.K) * p.WA * p.WC * (p.K == 0 ? Float128.One : (p.QA.Transpose() * (p.M * p.QC)).Determinant()),
                Abs(p.WA) * Abs(p.WC) * GramScale(p, p.K)));

        Float128? VolumeFactor(Problem p)
        {
            if (Degenerate(p, p.QA) || Degenerate(p, p.QB)) return null;
            return Float128.Sqrt(Float128.Abs(GramDeterminant(p, p.QB)) / Float128.Abs(GramDeterminant(p, p.QA)));
        }

        Add("Invariants", "GetVolumeContractionFactor", ["GetVolumeContractionFactor"],
            (k, x) => Num(A(k, x).GetVolumeContractionFactor(B(k, x))),
            p => VolumeFactor(p) is { } f ? new ScalarValue(f) : null);

        Add("Invariants", "GetEffectiveVolumeContractionFactor", ["GetEffectiveVolumeContractionFactor"],
            (k, x) => Num(A(k, x).GetEffectiveVolumeContractionFactor(B(k, x))),
            p => VolumeFactor(p) is { } f ? new ScalarValue(Float128.Abs(p.WB / p.WA) * f) : null);

        Add("Invariants", "GetVolumeOverlap", ["GetVolumeOverlap"],
            (k, x) => Num(A(k, x).GetVolumeOverlap(B(k, x))),
            p => new ScalarValue(p.K == 0 ? Float128.One : Float128.Abs((p.QA.Transpose() * p.QB).Determinant()), 1.0));

        Add("Invariants", "GetBladeDistance (same grade)", ["GetBladeDistance"],
            (k, x) => Num(A(k, x).GetBladeDistance(B(k, x))),
            p =>
            {
                var det = p.K == 0 ? Float128.One : (p.QA.Transpose() * p.QB).Determinant();
                var d = p.WA - p.WB;
                var squared = d * d + (Float128)2.0 * p.WA * p.WB * (Float128.One - det);
                return new ScalarValue(Float128.Sqrt(Float128.Abs(squared)), Abs(p.WA) + Abs(p.WB));
            });

        Add("Invariants", "GetBladeDistance (other grade)", ["GetBladeDistance"],
            (k, x) => Num(A(k, x).GetBladeDistance(C(k, x))),
            p => p.QC.Columns == p.K ? null : new ScalarValue(Float128.Sqrt(p.WA * p.WA + p.WC * p.WC)));

        OracleValue? RelativeScaleTruth(Problem p, Float128Matrix q, Float128 w)
        {
            if (p.K == 0) return new ScalarValue(p.WA / w);
            var det = (p.QA.Transpose() * q).Determinant();
            if (!(Math.Abs(det.ToDouble()) > 1e-8)) return null;
            return new ScalarValue((Float128)Math.Sign(det.High) * p.WA / w);
        }

        Add("Invariants", "GetRelativeScale (reversed)", ["GetRelativeScale"],
            (k, x) => Num(A(k, x).GetRelativeScale(Reversed(k, x))),
            p => RelativeScaleTruth(p, p.QReversed, p.WReversed));

        Add("Invariants", "GetRelativeScale (scaled by −2)", ["GetRelativeScale"],
            (k, x) => Num(A(k, x).GetRelativeScale(Scaled(k, x, -2.0))),
            p => RelativeScaleTruth(p, p.QA, (Float128)(-2.0) * p.WA));

        Add("Invariants", "GetRelativeScale (other blade)", ["GetRelativeScale"],
            (k, x) => Num(A(k, x).GetRelativeScale(B(k, x))),
            p => RelativeScaleTruth(p, p.QB, p.WB));

        // Principal angles and the distances built on them: definite metrics only.
        Float128[]? Angles(Problem p) => !p.Tol.Definite || p.K == 0 ? null : PrincipalAngles(p.QA, p.QB);

        Add("Angles", "GetPrincipalAngles", ["GetPrincipalAngles"],
            (k, x) =>
            {
                var angles = ((IEnumerable<double>)A(k, x).GetPrincipalAngles(B(k, x))).ToArray();
                return new MatrixValue(Float128Matrix.FromVector(RealVector.Build.Dense(angles)));
            },
            p => Angles(p) is { } a ? new MatrixValue(Column(a), 1.0) : null);

        Float128 ChordalSq(Float128[] angles) => angles.Aggregate(Float128.Zero, (s, t) => { var (_, sin) = CosSin(t); return s + sin * sin; });

        Add("Angles", "GetChordalDistance", ["GetChordalDistance"],
            (k, x) => Num(A(k, x).GetChordalDistance(B(k, x))),
            p => Angles(p) is { } a ? new ScalarValue(Float128.Sqrt(ChordalSq(a)), 1.0) : null);

        Add("Angles", "GetGapDistance", ["GetGapDistance"],
            (k, x) => Num(A(k, x).GetGapDistance(B(k, x))),
            p => Angles(p) is { } a ? new ScalarValue(CosSin(a[^1]).Sin, 1.0) : null);

        Add("Angles", "GetGeodesicDistance", ["GetGeodesicDistance"],
            (k, x) => Num(A(k, x).GetGeodesicDistance(B(k, x))),
            p => Angles(p) is { } a
                ? new ScalarValue(Float128.Sqrt(a.Aggregate(Float128.Zero, (s, t) => s + t * t) / new Float128(a.Length, 0.0)), 1.0)
                : null);

        Add("Angles", "GetFrechetVariance", ["GetFrechetVariance"],
            (k, x) => Num(A(k, x).GetFrechetVariance(new List<QuadraticSubspaceBase> { B(k, x), Scaled(k, x, -2.0) })),
            p => Angles(p) is { } a ? new ScalarValue(ChordalSq(a) / (Float128)2.0, 1.0) : null);

        // ---- Predicates -------------------------------------------------------------------------------------------------

        (bool Same, double Quantity) SpanTest(Problem p, Float128Matrix q)
        {
            if (p.K != q.Columns) return (false, double.PositiveInfinity);
            if (p.K == 0 || p.K == p.N) return (true, 0.0);
            var cross = p.QA.Transpose() * q;
            var quantity = Math.Abs((new Float128(p.K, 0.0) - cross.FrobeniusNormSquared()).ToDouble()) / p.K;
            return (quantity <= p.Tol.Geometric, quantity);
        }

        double OrientationSign(Problem p, Float128Matrix q, Float128 w)
        {
            if (p.K == 0) return Math.Sign(p.WA.High) * Math.Sign(w.High);
            return Math.Sign(p.WA.High) * Math.Sign(w.High) * Math.Sign((p.QA.Transpose() * q).Determinant().High);
        }

        DecisionValue SameOriented(Problem p, Float128Matrix q, Float128 w)
        {
            var (same, quantity) = SpanTest(p, q);
            if (p.K == 0 || p.K == p.N) return Decide(OrientationSign(p, q, w) > 0.0);
            return Decide(same && OrientationSign(p, q, w) > 0.0, (quantity, p.Tol.Geometric));
        }

        DecisionValue SameSubspace(Problem p, Float128Matrix q, Float128 w)
        {
            var oriented = SameOriented(p, q, w);
            var difference = Math.Abs(Abs(p.WA) - Abs(w));
            var tolerance = p.Tol.Geometric * Math.Max(1.0, Math.Max(Abs(p.WA), Abs(w)));
            return Decide(oriented.Value && difference <= tolerance, (oriented.Quantity, oriented.Threshold), (difference, tolerance));
        }

        DecisionValue RelativeScaleDecision(Problem p, Float128Matrix q, Float128 w, bool negative)
        {
            var (same, quantity) = SpanTest(p, q);
            if (!same) return Decide(false, (quantity, p.Tol.Geometric));
            var lambda = (Float128)OrientationSign(p, q, w) * Float128.Abs(p.WA / w);
            var deviation = negative
                ? Math.Abs((lambda + Float128.One).ToDouble())
                : Math.Abs(Math.Abs(lambda.ToDouble()) - 1.0);
            return Decide(deviation <= p.Tol.Geometric, (quantity, p.Tol.Geometric), (deviation, p.Tol.Geometric));
        }

        Add("Predicates", "IsSameSpan (other blade)", ["IsSameSpan"],
            (k, x) => Decision(A(k, x).IsSameSpan(B(k, x))),
            p => { var (s, q) = SpanTest(p, p.QB); return Decide(s, (q, p.Tol.Geometric)); },
            OperationKind.Decision);

        Add("Predicates", "IsSameSpan (scaled)", ["IsSameSpan"],
            (k, x) => Decision(A(k, x).IsSameSpan(Scaled(k, x, -2.0))),
            p => { var (s, q) = SpanTest(p, p.QA); return Decide(s, (q, p.Tol.Geometric)); },
            OperationKind.Decision);

        Add("Predicates", "IsSameOrientedSpan (reversed)", ["IsSameOrientedSpan"],
            (k, x) => Decision(A(k, x).IsSameOrientedSpan(Reversed(k, x))),
            p => SameOriented(p, p.QReversed, p.WReversed),
            OperationKind.Decision);

        Add("Predicates", "IsSameOrientedSpan (scaled by 3)", ["IsSameOrientedSpan"],
            (k, x) => Decision(A(k, x).IsSameOrientedSpan(Scaled(k, x, 3.0))),
            p => SameOriented(p, p.QA, (Float128)3.0 * p.WA),
            OperationKind.Decision);

        Add("Predicates", "IsSameOrientedSpan (other blade)", ["IsSameOrientedSpan"],
            (k, x) => Decision(A(k, x).IsSameOrientedSpan(B(k, x))),
            p => SameOriented(p, p.QB, p.WB),
            OperationKind.Decision);

        Add("Predicates", "IsSameSubspace (clone)", ["IsSameSubspace"],
            (k, x) => Decision(A(k, x).IsSameSubspace(Scaled(k, x, 1.0))),
            p => SameSubspace(p, p.QA, p.WA),
            OperationKind.Decision);

        Add("Predicates", "IsSameSubspace (scaled by −2)", ["IsSameSubspace"],
            (k, x) => Decision(A(k, x).IsSameSubspace(Scaled(k, x, -2.0))),
            p => SameSubspace(p, p.QA, (Float128)(-2.0) * p.WA),
            OperationKind.Decision);

        Add("Predicates", "IsNegativeSubspace (reversed)", ["IsNegativeSubspace"],
            (k, x) => Decision(A(k, x).IsNegativeSubspace(Reversed(k, x))),
            p => RelativeScaleDecision(p, p.QReversed, p.WReversed, negative: true),
            OperationKind.Decision);

        Add("Predicates", "IsNegativeSubspace (scaled by −2)", ["IsNegativeSubspace"],
            (k, x) => Decision(A(k, x).IsNegativeSubspace(Scaled(k, x, -2.0))),
            p => RelativeScaleDecision(p, p.QA, (Float128)(-2.0) * p.WA, negative: true),
            OperationKind.Decision);

        Add("Predicates", "IsSameUnorientedSubspace (reversed)", ["IsSameUnorientedSubspace"],
            (k, x) => Decision(A(k, x).IsSameUnorientedSubspace(Reversed(k, x))),
            p => RelativeScaleDecision(p, p.QReversed, p.WReversed, negative: false),
            OperationKind.Decision);

        Add("Predicates", "IsSameUnorientedSubspace (other blade)", ["IsSameUnorientedSubspace"],
            (k, x) => Decision(A(k, x).IsSameUnorientedSubspace(B(k, x))),
            p => RelativeScaleDecision(p, p.QB, p.WB, negative: false),
            OperationKind.Decision);

        Add("Predicates", "IsOrthogonalTo", ["IsOrthogonalTo"],
            (k, x) => Decision(A(k, x).IsOrthogonalTo(C(k, x))),
            p =>
            {
                var quantity = p.K == 0 || p.QC.Columns == 0 ? 0.0 : (p.QA.Transpose() * (p.M * p.QC)).Norm;
                var threshold = p.Tol.Geometric * p.Mu;
                return Decide(quantity < threshold, (quantity, threshold));
            },
            OperationKind.Decision);

        Add("Predicates", "IsIsoclinicTo", ["IsIsoclinicTo"],
            (k, x) => Decision(A(k, x).IsIsoclinicTo(B(k, x))),
            p =>
            {
                if (p.K == 0) return Decide(true);
                var (_, sigma, _) = Svd(p.QA.Transpose() * p.QB);
                var quantity = (sigma[0] - sigma[^1]).ToDouble();
                return Decide(quantity < p.Tol.Geometric, (quantity, p.Tol.Geometric));
            },
            OperationKind.Decision);

        DecisionValue ContainsDecision(Problem p, Float128Matrix q)
        {
            var residual = (q - p.QA * (p.QA.Transpose() * q)).Norm;
            return Decide(residual < p.Tol.Geometric, (residual, p.Tol.Geometric));
        }

        Add("Predicates", "Contains (factor of A)", ["Contains"],
            (k, x) => Decision(A(k, x).Contains(Factor(k, x))),
            p => ContainsDecision(p, p.QFactor),
            OperationKind.Decision);

        Add("Predicates", "Contains (other blade)", ["Contains"],
            (k, x) => Decision(A(k, x).Contains(C(k, x))),
            p => ContainsDecision(p, p.QC),
            OperationKind.Decision);

        DecisionValue ContainsVectorDecision(Problem p, Float128Matrix v)
        {
            var norm = v.Norm;
            if (norm == 0.0) return Decide(true);
            if (p.K == 0) return Decide(false);
            var residual = (v - p.QA * (p.QA.Transpose() * v)).Norm;
            return Decide(residual <= p.Tol.Geometric * norm, (residual / norm, p.Tol.Geometric));
        }

        Add("Predicates", "ContainsVector (in the span)", ["ContainsVector"],
            (k, x) => Decision(A(k, x).ContainsVector(x.InSpan)),
            p => ContainsVectorDecision(p, p.InSpan),
            OperationKind.Decision);

        Add("Predicates", "ContainsVector (ambient)", ["ContainsVector"],
            (k, x) => Decision(A(k, x).ContainsVector(x.V)),
            p => ContainsVectorDecision(p, p.V),
            OperationKind.Decision);

        // ---- Products, contractions and conjugations ---------------------------------------------------------------

        double ProductScale(Problem p) => Abs(p.WA) * Abs(p.WC) * Math.Pow(Math.Max(p.Mu, 1.0), Math.Min(p.K, p.QC.Columns));

        OracleValue Wedge(Problem p) => BladeTruth(KVector.Of(p.QA.Append(p.QC), p.WA * p.WC), Abs(p.WA) * Abs(p.WC));

        Add("Products", "GaOp", ["GaOp"],
            (k, x) => Blade(A(k, x).GaOp(C(k, x))),
            Wedge);

        Add("Products", "DirectSum", ["DirectSum"],
            (k, x) => Blade(A(k, x).DirectSum(C(k, x))),
            Wedge);

        Add("Products", "DirectSum (two operands)", ["DirectSum"],
            (k, x) => Blade(A(k, x).DirectSum((dynamic)TypedArray((object)C(k, x), (object)B(k, x)))),
            p => BladeTruth(KVector.Of(p.QA.Append(p.QC).Append(p.QB), p.WA * p.WC * p.WB), Abs(p.WA) * Abs(p.WC) * Abs(p.WB)));

        Add("Products", "GaSp", ["GaSp"],
            (k, x) => Blade(A(k, x).GaSp(B(k, x))),
            p => BladeTruth(KVector.Scalar(p.N, (Float128)ReverseSign(p.K) * p.WA * p.WB *
                                                (p.K == 0 ? Float128.One : (p.QA.Transpose() * (p.M * p.QB)).Determinant())),
                Abs(p.WA) * Abs(p.WB) * GramScale(p, p.K)));

        OracleValue LeftTruth(Problem p) => BladeTruth(LeftContraction(p.M, p.QA, p.WA, p.C), ProductScale(p));

        OracleValue RightTruth(Problem p) => BladeTruth(RightContraction(p.M, p.QA, p.WA, p.QC, p.WC), ProductScale(p));

        Add("Products", "LeftContraction", ["LeftContraction"],
            (k, x) => Blade(A(k, x).LeftContraction(C(k, x))),
            LeftTruth);

        Add("Products", "GaLcp", ["GaLcp"],
            (k, x) => Blade(A(k, x).GaLcp(C(k, x))),
            LeftTruth);

        Add("Products", "LeftContraction (same grade)", ["LeftContraction"],
            (k, x) => Blade(A(k, x).LeftContraction(B(k, x))),
            p => BladeTruth(LeftContraction(p.M, p.QA, p.WA, p.B), Abs(p.WA) * Abs(p.WB) * GramScale(p, p.K)));

        Add("Products", "RightContraction", ["RightContraction"],
            (k, x) => Blade(A(k, x).RightContraction(C(k, x))),
            RightTruth);

        Add("Products", "GaRcp", ["GaRcp"],
            (k, x) => Blade(A(k, x).GaRcp(C(k, x))),
            RightTruth);

        Add("Products", "SymmetricInnerProduct", ["SymmetricInnerProduct"],
            (k, x) => Blade(A(k, x).SymmetricInnerProduct(C(k, x))),
            p => p.K <= p.QC.Columns ? LeftTruth(p) : RightTruth(p));

        Add("Products", "GaFdp", ["GaFdp"],
            (k, x) => Blade(A(k, x).GaFdp(C(k, x))),
            p => p.K <= p.QC.Columns ? LeftTruth(p) : RightTruth(p));

        Add("Products", "VectorLeftContraction", ["VectorLeftContraction"],
            (k, x) => Blade(A(k, x).VectorLeftContraction(x.V)),
            p => BladeTruth(p.A.Contract(p.M * p.V), Abs(p.WA) * p.Mu * p.V.Norm));

        Add("Products", "VectorRightContraction", ["VectorRightContraction"],
            (k, x) => Blade(A(k, x).VectorRightContraction(x.V)),
            p => BladeTruth(p.A.Contract(p.M * p.V).Scale(p.K % 2 == 1 ? Float128.One : -Float128.One), Abs(p.WA) * p.Mu * p.V.Norm));

        OracleValue SignedA(Problem p, Float128 factor) => BladeTruth(p.A.Scale(factor), Abs(p.WA) * Abs(factor));

        Add("Products", "GaReverse", ["GaReverse"],
            (k, x) => Blade(A(k, x).GaReverse(x.S)),
            p => SignedA(p, (Float128)ReverseSign(p.K) * p.S));

        Add("Products", "GaGradeInvolution", ["GaGradeInvolution"],
            (k, x) => Blade(A(k, x).GaGradeInvolution(x.S)),
            p => SignedA(p, (Float128)(p.K % 2 == 0 ? 1.0 : -1.0) * p.S));

        Add("Products", "GaCliffordConjugate", ["GaCliffordConjugate"],
            (k, x) => Blade(A(k, x).GaCliffordConjugate(x.S)),
            p => SignedA(p, (Float128)(p.K * (p.K + 1) / 2 % 2 == 0 ? 1.0 : -1.0) * p.S));

        Add("Products", "GaHermitianConjugate", ["GaHermitianConjugate"],
            (k, x) => Blade(A(k, x).GaHermitianConjugate(x.S)),
            p => Degenerate(p, p.QA)
                ? null
                : SignedA(p, (Float128)(ReverseSign(p.K) * Math.Sign(GramDeterminant(p, p.QA).High)) * p.S));

        OracleValue? InverseTruth(Problem p, Float128 scale)
            => Degenerate(p, p.QA) ? null : SignedA(p, (Float128)ReverseSign(p.K) * scale / MagnitudeSquared(p));

        Add("Products", "GaInverse", ["GaInverse"],
            (k, x) => Blade(A(k, x).GaInverse(x.S)),
            p => InverseTruth(p, p.S));

        Add("Products", "GetReciprocalSubspace", ["GetReciprocalSubspace"],
            (k, x) => Blade(A(k, x).GetReciprocalSubspace()),
            p => InverseTruth(p, Float128.One));

        Add("Products", "GaHermitianInverse", ["GaHermitianInverse"],
            (k, x) => Blade(A(k, x).GaHermitianInverse(x.S)),
            p => Degenerate(p, p.QA)
                ? null
                : SignedA(p, (Float128)(ReverseSign(p.K) * Math.Sign(GramDeterminant(p, p.QA).High)) * p.S / Float128.Abs(MagnitudeSquared(p))));

        (Float128 Scalar, KVector Blade)? ExpTruth(Problem p)
        {
            if (p.K != 2) return null;
            var s = -MagnitudeSquared(p);
            var w2 = Abs(p.WA) * Abs(p.WA);
            if (!(Math.Abs(s.ToDouble()) > 1e-10 * w2)) return null; // The library's s ≈ 0 branch: outside this benchmark.
            var alpha = Float128.Sqrt(Float128.Abs(s));
            if (s.High < 0.0)
            {
                var (cos, sin) = CosSin(alpha);
                return (cos, p.A.Scale(sin / alpha));
            }

            var e = Exp(alpha);
            var ei = Float128.One / e;
            return ((e + ei) / (Float128)2.0, p.A.Scale((e - ei) / ((Float128)2.0 * alpha)));
        }

        Add("Products", "GaExp (scalar part)", ["GaExp"],
            (k, x) => Num(A(k, x).GaExp().Item1),
            p => p.K != 2 ? new UndefinedValue("not a bivector") : ExpTruth(p) is { } e ? new ScalarValue(e.Scalar, 1.0) : null);

        Add("Products", "GaExp (bivector part)", ["GaExp"],
            (k, x) => Blade(A(k, x).GaExp().Item2),
            p => p.K != 2 ? new UndefinedValue("not a bivector") : ExpTruth(p) is { } e ? BladeTruth(e.Blade, Abs(p.WA)) : null);

        // ---- Duals and complements --------------------------------------------------------------------------------------

        double DualScale(Problem p) => Abs(p.WA) * Abs(p.S) * Math.Pow(Math.Max(p.Mu, 1.0), p.K);

        Add("Duals", "GaUndual", ["GaUndual"],
            (k, x) => Blade(A(k, x).GaUndual(x.S)),
            p => BladeTruth(ContractOntoPseudoscalar(p.M, p.QA, p.WA).Scale(p.S), DualScale(p)));

        Add("Duals", "GaDual", ["GaDual"],
            (k, x) => Blade(A(k, x).GaDual(x.S)),
            p => BladeTruth(ContractOntoPseudoscalar(p.M, p.QA, p.WA).Scale((Float128)ReverseSign(p.N) * p.S / p.M.Determinant()), DualScale(p)));

        Add("Duals", "HodgeDual", ["HodgeDual"],
            (k, x) => Blade(A(k, x).HodgeDual(x.S)),
            p => BladeTruth(HodgeDual(p.QA, p.WA).Scale(p.S), DualScale(p)));

        Add("Duals", "HodgeUndual", ["HodgeUndual"],
            (k, x) => Blade(A(k, x).HodgeUndual(x.S)),
            p => BladeTruth(HodgeDual(p.QA, p.WA).Scale((p.K % 2 == 1 && p.N % 2 == 0 ? -Float128.One : Float128.One) * p.S), DualScale(p)));

        Add("Duals", "GetHodgeDualData", ["GetHodgeDualData"],
            (k, x) =>
            {
                var data = A(k, x).GetHodgeDualData();
                double weight = data.Item1;
                RealMatrix basis = data.Item2;
                return BladeValue.FromBasis(basis.ColumnCount == 0 ? new Float128Matrix(n, 0) : Float128Matrix.FromReal(basis), weight);
            },
            p => BladeTruth(HodgeDual(p.QA, p.WA), Abs(p.WA)));

        Add("Duals", "GetEuclideanOrientedHyperplaneNormal", ["GetEuclideanOrientedHyperplaneNormal"],
            (k, x) => Vec(Hyperplane(k, x).GetEuclideanOrientedHyperplaneNormal()),
            p => new MatrixValue(Column(HodgeDual(p.QH, p.WH).Coefficients)));

        Add("Duals", "GetEuclideanOrientedHyperplaneNormal (not a hyperplane)", ["GetEuclideanOrientedHyperplaneNormal"],
            (k, x) => Vec(A(k, x).GetEuclideanOrientedHyperplaneNormal()),
            p => p.K == p.N - 1 ? null : new UndefinedValue("not a hyperplane"));

        Add("Duals", "Complement", ["Complement"],
            (k, x) => Blade(A(k, x).Complement(x.S)),
            p =>
            {
                if (Degenerate(p, p.QA)) return null;
                var mq = p.M * p.QA;
                var all = mq.Append(Float128Matrix.Identity(p.N)).Orthonormalize();
                var complement = all.SubColumns(p.K, all.Columns - p.K);
                if (complement.Columns != p.N - p.K) return null;
                if (p.K > 0 && complement.Columns > 0 && p.QA.Append(complement).Determinant().High < 0.0)
                    for (var i = 0; i < p.N; i++)
                        complement[i, 0] = -complement[i, 0];
                return BladeTruth(KVector.Of(complement, p.S), Abs(p.S));
            });

        // ---- Join, meet and symmetric difference (unit weight, unoriented) -----------------------------------------------

        Add("Join and meet", "Join", ["Join", "Union"],
            (k, x) => UBlade(A(k, x).Join(B(k, x))),
            p => JoinBasis(p.QA, p.QB) is { } q ? BladeTruth(KVector.Of(q, Float128.One), 1.0, unoriented: true) : null);

        Add("Join and meet", "Union", ["Union"],
            (k, x) => UBlade(A(k, x).Union(B(k, x))),
            p => JoinBasis(p.QA, p.QB) is { } q ? BladeTruth(KVector.Of(q, Float128.One), 1.0, unoriented: true) : null);

        OracleValue? MeetTruth(Problem p)
        {
            var q = MeetBasis(p.QA, p.QB);
            if (q is null) return null;
            return q.Columns == 0 ? ZeroBladeTruth(1.0) : BladeTruth(KVector.Of(q, Float128.One), 1.0, unoriented: true);
        }

        Add("Join and meet", "Meet", ["Meet"],
            (k, x) => UBlade(A(k, x).Meet(B(k, x))),
            MeetTruth);

        Add("Join and meet", "Intersection", ["Intersection"],
            (k, x) => UBlade(A(k, x).Intersection(B(k, x))),
            MeetTruth);

        Add("Join and meet", "SymmetricDifference", ["SymmetricDifference"],
            (k, x) => UBlade(A(k, x).SymmetricDifference(B(k, x))),
            p =>
            {
                var join = JoinBasis(p.QA, p.QB);
                var meet = MeetBasis(p.QA, p.QB);
                if (join is null || meet is null) return null;
                if (meet.Columns == 0) return BladeTruth(KVector.Of(join, Float128.One), 1.0, unoriented: true);
                if (join.Columns == meet.Columns) return ZeroBladeTruth(1.0);
                var rest = join - meet * (meet.Transpose() * join);
                var (u, _, _) = Svd(rest);
                return BladeTruth(KVector.Of(u.SubColumns(0, join.Columns - meet.Columns), Float128.One), 1.0, unoriented: true);
            });

        // ---- Projections and reflections (metric) ------------------------------------------------------------------------

        Add("Projections", "ProjectVector", ["ProjectVector"],
            (k, x) => Vec(A(k, x).ProjectVector(x.V)),
            p => Projector(p, p.QA) is { } proj ? new MatrixValue(proj * p.V, p.V.Norm) : null);

        Add("Projections", "RejectVector", ["RejectVector"],
            (k, x) => Vec(A(k, x).RejectVector(x.V)),
            p =>
            {
                if (Projector(p, p.QA) is not { } proj) return null;
                var rejection = p.V - proj * p.V;
                if (rejection.Norm <= 1e-8 * p.V.Norm) return null; // The library's negligible-rejection rule.
                return new MatrixValue(rejection, p.V.Norm);
            });

        Add("Projections", "ProjectColumnVectors", ["ProjectColumnVectors"],
            (k, x) => Mat(A(k, x).ProjectColumnVectors(x.X)),
            p => Projector(p, p.QA) is { } proj ? new MatrixValue(proj * p.X, p.X.Norm) : null);

        Add("Projections", "GetProjectionMatrix", ["GetProjectionMatrix"],
            (k, x) => Mat(A(k, x).GetProjectionMatrix()),
            p => Projector(p, p.QA) is { } proj ? new MatrixValue(proj, Math.Sqrt(p.N)) : null);

        Add("Projections", "ReflectVector", ["ReflectVector"],
            (k, x) => Vec(A(k, x).ReflectVector(x.V)),
            p => Projector(p, p.QA) is { } proj ? new MatrixValue((Float128)2.0 * (proj * p.V) - p.V, p.V.Norm) : null);

        Add("Projections", "ReflectColumnVectors", ["ReflectColumnVectors"],
            (k, x) => Mat(A(k, x).ReflectColumnVectors(x.X)),
            p => Projector(p, p.QA) is { } proj ? new MatrixValue((Float128)2.0 * (proj * p.X) - p.X, p.X.Norm) : null);

        Add("Projections", "GetReflectionMatrix", ["GetReflectionMatrix"],
            (k, x) => Mat(A(k, x).GetReflectionMatrix()),
            p => Projector(p, p.QA) is { } proj ? new MatrixValue((Float128)2.0 * proj - Float128Matrix.Identity(p.N), Math.Sqrt(p.N)) : null);

        // The image blade w·∧(X·Q). The library orthonormalises X·Q with its rank rule, so the truth is scored only where
        // that rule clearly keeps the full grade; an exact rank loss gives the zero blade for the outermorphism maps
        // (MapUsing, ZeroOutFirstRows/LastRows, as documented) and is not scored for the projections and reflections.
        OracleValue? MappedTruth(Float128Matrix? map, Float128Matrix q, Float128 w, bool zeroOnRankLoss = false)
        {
            if (map is null) return null;
            var image = map * q;
            var scale = Math.Abs(w.ToDouble()) * Math.Pow(Math.Max(map.Norm, 1.0), q.Columns);
            return ImageRank(image, _tolerances.Rank) switch
            {
                ImageRankKind.Full => BladeTruth(KVector.Of(image, w), scale),
                ImageRankKind.ExactLoss => zeroOnRankLoss ? ZeroBladeTruth(scale) : null,
                _ => null
            };
        }

        Add("Projections", "ProjectSubspace", ["ProjectSubspace"],
            (k, x) => Blade(A(k, x).ProjectSubspace(B(k, x))),
            p => MappedTruth(Projector(p, p.QA), p.QB, p.WB));

        Add("Projections", "RejectSubspace", ["RejectSubspace"],
            (k, x) => Blade(A(k, x).RejectSubspace(B(k, x))),
            p => MappedTruth(Projector(p, p.QA) is { } proj ? Float128Matrix.Identity(p.N) - proj : null, p.QB, p.WB));

        Float128Matrix? Reflection(Problem p, Float128Matrix q)
            => Projector(p, q) is { } proj ? (Float128)2.0 * proj - Float128Matrix.Identity(p.N) : null;

        Add("Projections", "ReflectSubspace", ["ReflectSubspace"],
            (k, x) => Blade(A(k, x).ReflectSubspace(B(k, x))),
            p => MappedTruth(Reflection(p, p.QA), p.QB, p.WB));

        OracleValue? MirrorTruth(Problem p, int sign)
            => MappedTruth(Reflection(p, p.QB), p.QA, (Float128)sign * p.WA);

        Add("Projections", "ReflectInSubspace", ["ReflectInSubspace"],
            (k, x) => Blade(A(k, x).ReflectInSubspace(B(k, x))),
            p => MirrorTruth(p, 1));

        Add("Projections", "OpnsReflectInOpnsSubspace", ["OpnsReflectInOpnsSubspace"],
            (k, x) => Blade(A(k, x).OpnsReflectInOpnsSubspace(B(k, x))),
            p => MirrorTruth(p, 1));

        Add("Projections", "OpnsReflectInIpnsSubspace", ["OpnsReflectInIpnsSubspace"],
            (k, x) => Blade(A(k, x).OpnsReflectInIpnsSubspace(B(k, x))),
            p => MirrorTruth(p, p.K % 2 == 1 ? -1 : 1));

        Add("Projections", "IpnsReflectInOpnsSubspace", ["IpnsReflectInOpnsSubspace"],
            (k, x) => Blade(A(k, x).IpnsReflectInOpnsSubspace(B(k, x))),
            p => MirrorTruth(p, (p.QB.Columns + p.N) % 2 == 1 ? -1 : 1));

        Add("Projections", "IpnsReflectInIpnsSubspace", ["IpnsReflectInIpnsSubspace"],
            (k, x) => Blade(A(k, x).IpnsReflectInIpnsSubspace(B(k, x))),
            p => MirrorTruth(p, (p.QB.Columns + p.K) % 2 == 1 ? -1 : 1));

        Float128Matrix HyperplaneMap(Problem p, Float128 factor)
        {
            var mn = p.M * p.Normal;
            var normSq = (p.Normal.Transpose() * mn)[0, 0];
            return Float128Matrix.Identity(p.N) - (factor / normSq) * (p.Normal * mn.Transpose());
        }

        Add("Projections", "ReflectInHyperPlane", ["ReflectInHyperPlane"],
            (k, x) => Blade(A(k, x).ReflectInHyperPlane(x.Normal)),
            p => MappedTruth(HyperplaneMap(p, (Float128)2.0), p.QA, p.WA));

        Add("Projections", "ProjectOnHyperPlane", ["ProjectOnHyperPlane"],
            (k, x) => Blade(A(k, x).ProjectOnHyperPlane(x.Normal)),
            p => MappedTruth(HyperplaneMap(p, Float128.One), p.QA, p.WA));

        // ---- Maps --------------------------------------------------------------------------------------------------------

        Add("Maps", "MapUsing", ["MapUsing"],
            (k, x) => Blade(A(k, x).MapUsing(x.Map)),
            p => MappedTruth(p.Map, p.QA, p.WA, zeroOnRankLoss: true));

        Add("Maps", "RotateUsing (empty sequence)", ["RotateUsing"],
            (k, x) => Blade(A(k, x).RotateUsing(Array.Empty<GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Orthogonal.RotationPlane>())),
            p => BladeTruth(p.A, Abs(p.WA)));

        Float128Matrix Selector(int size, int count, bool first)
        {
            var d = new Float128Matrix(size, size);
            for (var i = 0; i < size; i++)
                d[i, i] = (first ? i < count : i >= size - count) ? Float128.Zero : Float128.One;
            return d;
        }

        Add("Maps", "ZeroOutFirstRows", ["ZeroOutFirstRows"],
            (k, x) => Blade(A(k, x).ZeroOutFirstRows(x.Index)),
            p => MappedTruth(Selector(p.N, p.Index, true), p.QA, p.WA, zeroOnRankLoss: true));

        Add("Maps", "ZeroOutLastRows", ["ZeroOutLastRows"],
            (k, x) => Blade(A(k, x).ZeroOutLastRows(x.Index)),
            p => MappedTruth(Selector(p.N, p.Index, false), p.QA, p.WA, zeroOnRankLoss: true));

        // ---- Coordinates and cross products -------------------------------------------------------------------------------

        Add("Coordinates", "ToLocalCoordinates", ["ToLocalCoordinates"],
            (k, x) => Vec(A(k, x).ToLocalCoordinates(x.V)),
            p => p.K == 0 ? null : new MatrixValue(p.QA.Transpose() * p.V, p.V.Norm));

        Add("Coordinates", "ToWorldCoordinates", ["ToWorldCoordinates"],
            (k, x) => Vec(A(k, x).ToWorldCoordinates(x.Local)),
            p => p.K == 0 ? null : new MatrixValue(p.QA * p.Local, p.Local.Norm));

        Add("Coordinates", "GetReciprocalBasis", ["GetReciprocalBasis"],
            (k, x) => Mat(A(k, x).GetReciprocalBasis()),
            p => p.K == 0 || Degenerate(p, p.QA)
                ? null
                : new MatrixValue((p.QA.Transpose() * (p.M * p.QA)).Solve(p.QA.Transpose()).Transpose()));

        Add("Coordinates", "GetMetricCrossMatrix", ["GetMetricCrossMatrix"],
            (k, x) => Mat(A(k, x).GetMetricCrossMatrix(x.X)),
            p => p.K == 0 ? null : new MatrixValue(p.QA.Transpose() * (p.M * p.X), p.Mu * p.X.Norm));

        Add("Coordinates", "GetMetricCrossVector", ["GetMetricCrossVector"],
            (k, x) => Vec(A(k, x).GetMetricCrossVector(x.V)),
            p => p.K == 0 ? null : new MatrixValue(p.QA.Transpose() * (p.M * p.V), p.Mu * p.V.Norm));

        Add("Coordinates", "GetCrossGramMatrix", ["GetCrossGramMatrix"],
            (k, x) => Mat(A(k, x).GetCrossGramMatrix(B(k, x))),
            p => p.K == 0 ? null : new MatrixValue(p.QA.Transpose() * (p.M * p.QB), p.Mu * Math.Sqrt(p.K)));

        // ---- Factorisation, decomposition and constrained solves -------------------------------------------------------------

        Add("Factorisation", "FactorOut (factor of A)", ["FactorOut"],
            (k, x) => Blade(A(k, x).FactorOut(Factor(k, x))),
            p => FactorTruth(p.QA, p.WA, p.QFactor, Float128.One) is { } f ? BladeTruth(f, Abs(p.WA)) : null);

        Add("Factorisation", "FactorOut (other blade)", ["FactorOut"],
            (k, x) => Blade(A(k, x).FactorOut(C(k, x))),
            p =>
            {
                var containment = ContainsDecision(p, p.QC);
                if (containment.Ambiguous) return null;
                if (!containment.Value || p.QC.Columns > p.K) return new UndefinedValue("not contained");
                return FactorTruth(p.QA, p.WA, p.QC, p.WC) is { } f ? BladeTruth(f, Abs(p.WA / p.WC)) : null;
            });

        Add("Factorisation", "FactorOutVector", ["FactorOutVector"],
            (k, x) => Blade(A(k, x).FactorOutVector(x.InSpan)),
            p => p.K == 0
                ? new UndefinedValue("scalar subspace")
                : FactorTruth(p.QA, p.WA, p.InSpan, Float128.One) is { } f ? BladeTruth(f, Abs(p.WA) / p.InSpan.Norm) : null);

        Add("Factorisation", "FactorOutVector (vector outside)", ["FactorOutVector"],
            (k, x) => Blade(A(k, x).FactorOutVector(x.V)),
            p => p.K == p.N || ContainsVectorDecision(p, p.V) is { Value: true } or { Ambiguous: true }
                ? null
                : new UndefinedValue("vector not in the subspace"));

        Add("Factorisation", "FactorOutProjectionOfVector", ["FactorOutProjectionOfVector"],
            (k, x) => Blade(A(k, x).FactorOutProjectionOfVector(x.V)),
            p =>
            {
                if (p.K == 0) return new UndefinedValue("scalar subspace");
                if (Projector(p, p.QA) is not { } proj) return null;
                var projected = proj * p.V;
                return FactorTruth(p.QA, p.WA, projected, Float128.One) is { } f ? BladeTruth(f, Abs(p.WA) / projected.Norm) : null;
            });

        Add("Factorisation", "InverseProjectionOfVector", ["InverseProjectionOfVector"],
            (k, x) => Blade(A(k, x).InverseProjectionOfVector(x.V)),
            p =>
            {
                if (p.K == 0 || Projector(p, p.QA) is not { } proj) return null;
                var u = proj * p.V;
                var q = (u.Transpose() * (p.M * u))[0, 0];
                if (!(Math.Abs(q.ToDouble()) > 1e-8 * p.Mu * u.Norm * u.Norm)) return null;
                return BladeTruth(KVector.Of(u, Float128.One / q), u.Norm / Math.Abs(q.ToDouble()));
            });

        (Float128Matrix A, Float128Matrix B)? DecomposeTruth(Problem p)
        {
            var qa = p.QA;
            var qb = p.QC;
            var ka = qa.Columns;
            var kb = qb.Columns;
            if (ka == 0 || kb == 0 || ka + kb > p.N) return null;
            var all = qa.Append(qb);
            var system = all.Transpose() * (p.M * all);
            var singular = system.ToReal().Svd(false).S;
            if (!(singular[singular.Count - 1] > 1e-8 * singular[0])) return null;
            var coefficients = system.Solve(all.Transpose() * (p.M * p.V));
            var xa = new Float128Matrix(ka, 1);
            var xb = new Float128Matrix(kb, 1);
            for (var i = 0; i < ka; i++) xa[i, 0] = coefficients[i, 0];
            for (var i = 0; i < kb; i++) xb[i, 0] = coefficients[ka + i, 0];
            return (qa * xa, qb * xb);
        }

        OracleValue? DecomposeOracle(Problem p, bool first)
        {
            if (p.K > 0 && p.QC.Columns > 0 && p.K + p.QC.Columns > p.N)
                return new UndefinedValue("the subspaces intersect");
            return DecomposeTruth(p) is { } d ? new MatrixValue(first ? d.A : d.B, p.V.Norm) : null;
        }

        Add("Factorisation", "Decompose (component in A)", ["Decompose"],
            (k, x) => Vec(A(k, x).Decompose(x.V, C(k, x)).Item1),
            p => DecomposeOracle(p, true));

        Add("Factorisation", "Decompose (component in C)", ["Decompose"],
            (k, x) => Vec(A(k, x).Decompose(x.V, C(k, x)).Item2),
            p => DecomposeOracle(p, false));

        Add("Factorisation", "SolveConstrainedLeastSquares", ["SolveConstrainedLeastSquares"],
            (k, x) => Vec(A(k, x).SolveConstrainedLeastSquares(x.Map, x.V)),
            p =>
            {
                if (p.K == 0) return new MatrixValue(new Float128Matrix(p.N, 1), p.V.Norm);
                var aq = p.Map * p.QA;
                var z = (aq.Transpose() * aq).Solve(aq.Transpose() * p.V);
                return new MatrixValue(p.QA * z);
            });

        Add("Factorisation", "SolveConstrainedTotalLeastSquares", ["SolveConstrainedTotalLeastSquares"],
            (k, x) => Vec(A(k, x).SolveConstrainedTotalLeastSquares(x.Map, x.V)),
            p =>
            {
                if (p.K == 0) return null;
                var augmented = (p.Map * p.QA).Append(p.V);
                var (_, sigma, v) = Svd(augmented);
                var last = p.K;
                if (sigma.Length > 1 && !((sigma[last - 1] - sigma[last]).ToDouble() > 1e-8 * sigma[0].ToDouble()))
                    return null; // A repeated smallest singular value: the solution is not unique.
                var vLast = v[last, last];
                if (!(Math.Abs(vLast.ToDouble()) > 1e-8)) return new UndefinedValue("v_last ≈ 0");
                var z = new Float128Matrix(p.K, 1);
                for (var i = 0; i < p.K; i++) z[i, 0] = -v[i, last] / vLast;
                return new MatrixValue(p.QA * z);
            });

        // ---- Interpolation, means and alignment ----------------------------------------------------------------------------

        Add("Interpolation", "Slerp", ["Slerp"],
            (k, x) => Blade(A(k, x).Slerp(B(k, x), x.T)),
            p => SlerpTruth(p, p.T));

        Add("Interpolation", "GetKarcherMean (span)", ["GetKarcherMean"],
            (k, x) => SpanOf(A(k, x).GetKarcherMean((dynamic)TypedArray((object)A(k, x), (object)B(k, x), (object)Scaled(k, x, -2.0)), 30)),
            p =>
            {
                if (p.K == 0 || p.K == p.N) return null;
                var (_, sigma, _) = Svd(p.QA.Transpose() * p.QB);
                if (!(sigma[^1].ToDouble() > 1e-3)) return null; // Near the cut locus: the mean is not well defined.
                return KarcherSpan([p.QA, p.QB, p.QA]) is { } q ? new SpanValue(q, false) : null;
            });

        Add("Interpolation", "AlignWithBasis (aligned blade)", ["AlignWithBasis"],
            (k, x) => UBlade(A(k, x).AlignWithBasis(x.QA.ColumnCount).Item1),
            p =>
            {
                if (p.K == 0) return null;
                if (!p.Tol.Euclidean) return new UndefinedValue("Euclidean metrics only");
                return BladeTruth(KVector.Of(UnitPseudoscalarBasis(p.N).SubColumns(0, p.K), Float128.Abs(p.WA)), Abs(p.WA), unoriented: true);
            });

        Add("Interpolation", "AlignWithSubspace (aligned blade)", ["AlignWithSubspace"],
            (k, x) => UBlade(A(k, x).AlignWithSubspace(B(k, x)).Item1),
            p =>
            {
                if (p.K == 0) return null;
                if (!p.Tol.Euclidean) return new UndefinedValue("Euclidean metrics only");
                return BladeTruth(KVector.Of(p.QB, Float128.Abs(p.WA)), Abs(p.WA), unoriented: true);
            });

        OracleValue AlignmentConsistency(object aligned, object similitude, Input x, Contestant k)
        {
            // The aligned blade must be the image of A under the returned similitude: compare Plücker coordinates in Float128.
            RealMatrix map = ((dynamic)similitude).GetSimilarityMatrix();
            var image = KVector.Of(Float128Matrix.FromReal(map) * Float128Matrix.FromReal(x.QA), x.WA);
            var actual = (BladeValue)Blade(aligned);
            var truth = new BladeValue(image.Dimensions, image.Grade, image.Coefficients);
            return new ScalarValue(truth.Compare(actual).Error);
        }

        OracleValue ConsistencyTruth(Problem p)
            => p.K == 0 ? null! : !p.Tol.Euclidean
                ? new UndefinedValue("Euclidean metrics only")
                : new ResidualValue(actual => actual is ScalarValue s ? new Score(s.Value.ToDouble()) : new Score(double.PositiveInfinity, "unexpected output"),
                    "aligned blade = S(A)");

        Add("Interpolation", "AlignWithBasis (consistency with the similitude)", ["AlignWithBasis"],
            (k, x) =>
            {
                var result = A(k, x).AlignWithBasis(x.QA.ColumnCount);
                return AlignmentConsistency(result.Item1, result.Item2, x, k);
            },
            p => p.K == 0 ? null : ConsistencyTruth(p));

        Add("Interpolation", "AlignWithSubspace (consistency with the similitude)", ["AlignWithSubspace"],
            (k, x) =>
            {
                var result = A(k, x).AlignWithSubspace(B(k, x));
                return AlignmentConsistency(result.Item1, result.Item2, x, k);
            },
            p => p.K == 0 ? null : ConsistencyTruth(p));

        // ---- Arithmetic: operators and named members ---------------------------------------------------------------------

        OracleValue Scaled_(Problem p, Float128 factor) => BladeTruth(p.A.Scale(factor), Abs(p.WA) * Abs(factor));

        Add("Arithmetic", "operator + (unary)", ["op_UnaryPlus"],
            (k, x) => Blade(+A(k, x)),
            p => Scaled_(p, Float128.One));

        Add("Arithmetic", "operator − (unary)", ["op_UnaryNegation"],
            (k, x) => Blade(-A(k, x)),
            p => Scaled_(p, -Float128.One));

        Add("Arithmetic", "Negative", ["Negative"],
            (k, x) => Blade(A(k, x).Negative()),
            p => Scaled_(p, -Float128.One));

        Add("Arithmetic", "operator * (scalar, blade)", ["op_Multiply"],
            (k, x) => Blade(x.S * A(k, x)),
            p => Scaled_(p, p.S));

        Add("Arithmetic", "operator * (blade, scalar)", ["op_Multiply"],
            (k, x) => Blade(A(k, x) * x.S),
            p => Scaled_(p, p.S));

        Add("Arithmetic", "operator /", ["op_Division"],
            (k, x) => Blade(A(k, x) / x.S),
            p => Scaled_(p, Float128.One / p.S));

        Add("Arithmetic", "Times", ["Times"],
            (k, x) => Blade(A(k, x).Times(x.S)),
            p => Scaled_(p, p.S));

        Add("Arithmetic", "Divide", ["Divide"],
            (k, x) => Blade(A(k, x).Divide(x.S)),
            p => Scaled_(p, Float128.One / p.S));

        Add("Arithmetic", "WithScaledWeight", ["WithScaledWeight"],
            (k, x) => Blade(A(k, x).WithScaledWeight(x.S)),
            p => Scaled_(p, p.S));

        Add("Arithmetic", "WithWeight", ["WithWeight"],
            (k, x) => Blade(A(k, x).WithWeight(x.S)),
            p => BladeTruth(KVector.Of(p.QA, p.S), Abs(p.S)));

        Add("Arithmetic", "WithWeight (NaN)", ["WithWeight"],
            (k, x) => Blade(A(k, x).WithWeight(double.NaN)),
            _ => new UndefinedValue("non-finite weight"));

        Add("Arithmetic", "DivideByMagnitude", ["DivideByMagnitude"],
            (k, x) => Blade(A(k, x).DivideByMagnitude()),
            p => Degenerate(p, p.QA) ? null : Scaled_(p, Float128.One / Float128.Sqrt(Float128.Abs(MagnitudeSquared(p)))));

        Add("Arithmetic", "DivideByMagnitudeSquared", ["DivideByMagnitudeSquared"],
            (k, x) => Blade(A(k, x).DivideByMagnitudeSquared()),
            p => Degenerate(p, p.QA) ? null : Scaled_(p, Float128.One / MagnitudeSquared(p)));

        // Sums of blades: always for grades 0, 1, n − 1 and n; for other grades only between parallel blades.
        OracleValue SumTruth(Problem p, KVector other, bool parallel, int sign)
        {
            var allowed = p.K == 0 || p.K == 1 || p.K == p.N - 1 || p.K == p.N || parallel;
            if (!allowed) return new UndefinedValue("non-parallel blades of an intermediate grade");
            var sum = p.A.Add(other, sign);
            return BladeTruth(sum, other.Norm + p.A.Norm);
        }

        bool Parallel(Problem p) => SpanTest(p, p.QB).Same;

        Add("Arithmetic", "AddSubspace (other blade)", ["AddSubspace"],
            (k, x) => Blade(A(k, x).AddSubspace(B(k, x))),
            p => SpanTest(p, p.QB).Quantity is var q && q >= 1e-2 * p.Tol.Geometric && q <= 1e2 * p.Tol.Geometric
                ? null : SumTruth(p, p.B, Parallel(p), 1));

        Add("Arithmetic", "operator + (blades)", ["op_Addition"],
            (k, x) => Blade(A(k, x) + B(k, x)),
            p => SpanTest(p, p.QB).Quantity is var q && q >= 1e-2 * p.Tol.Geometric && q <= 1e2 * p.Tol.Geometric
                ? null : SumTruth(p, p.B, Parallel(p), 1));

        Add("Arithmetic", "SubtractSubspace (other blade)", ["SubtractSubspace"],
            (k, x) => Blade(A(k, x).SubtractSubspace(B(k, x))),
            p => SpanTest(p, p.QB).Quantity is var q && q >= 1e-2 * p.Tol.Geometric && q <= 1e2 * p.Tol.Geometric
                ? null : SumTruth(p, p.B, Parallel(p), -1));

        Add("Arithmetic", "operator − (blades)", ["op_Subtraction"],
            (k, x) => Blade(A(k, x) - B(k, x)),
            p => SpanTest(p, p.QB).Quantity is var q && q >= 1e-2 * p.Tol.Geometric && q <= 1e2 * p.Tol.Geometric
                ? null : SumTruth(p, p.B, Parallel(p), -1));

        Add("Arithmetic", "AddSubspace (parallel blade)", ["AddSubspace"],
            (k, x) => Blade(A(k, x).AddSubspace(Scaled(k, x, 3.0))),
            p => SumTruth(p, p.A.Scale((Float128)3.0), true, 1));

        Add("Arithmetic", "SubtractSubspace (parallel blade)", ["SubtractSubspace"],
            (k, x) => Blade(A(k, x).SubtractSubspace(Scaled(k, x, 3.0))),
            p => SumTruth(p, p.A.Scale((Float128)3.0), true, -1));

        OracleValue ScalarSum(Problem p, Float128 value) => p.K == 0
            ? BladeTruth(KVector.Scalar(p.N, value), Abs(p.WA) + Abs(p.S))
            : new UndefinedValue("a scalar added to a blade of positive grade");

        Add("Arithmetic", "AddScalarSubspace", ["AddScalarSubspace"],
            (k, x) => Blade(A(k, x).AddScalarSubspace(x.S)),
            p => ScalarSum(p, p.WA + p.S));

        Add("Arithmetic", "operator + (blade, scalar)", ["op_Addition"],
            (k, x) => Blade(A(k, x) + x.S),
            p => ScalarSum(p, p.WA + p.S));

        Add("Arithmetic", "operator + (scalar, blade)", ["op_Addition"],
            (k, x) => Blade(x.S + A(k, x)),
            p => ScalarSum(p, p.WA + p.S));

        Add("Arithmetic", "SubtractScalarSubspace", ["SubtractScalarSubspace"],
            (k, x) => Blade(A(k, x).SubtractScalarSubspace(x.S)),
            p => ScalarSum(p, p.WA - p.S));

        Add("Arithmetic", "operator − (blade, scalar)", ["op_Subtraction"],
            (k, x) => Blade(A(k, x) - x.S),
            p => ScalarSum(p, p.WA - p.S));

        Add("Arithmetic", "operator − (scalar, blade)", ["op_Subtraction"],
            (k, x) => Blade(x.S - A(k, x)),
            p => ScalarSum(p, p.S - p.WA));

        Add("Arithmetic", "AddScalarSubspace (NaN)", ["AddScalarSubspace"],
            (k, x) => Blade(A(k, x).AddScalarSubspace(double.NaN)),
            _ => new UndefinedValue("non-finite scalar"));

        OracleValue VectorSum(Problem p, int signA, int signV) => p.K == 1
            ? BladeTruth(KVector.Of((Float128)signA * p.WA * p.QA.Column(0) + (Float128)signV * p.V, Float128.One), Abs(p.WA) + p.V.Norm)
            : new UndefinedValue("a vector added to a blade that is not a vector");

        Add("Arithmetic", "AddVectorSubspace", ["AddVectorSubspace"],
            (k, x) => Blade(A(k, x).AddVectorSubspace(x.V)),
            p => VectorSum(p, 1, 1));

        Add("Arithmetic", "operator + (blade, vector)", ["op_Addition"],
            (k, x) => Blade(A(k, x) + x.V),
            p => VectorSum(p, 1, 1));

        Add("Arithmetic", "operator + (vector, blade)", ["op_Addition"],
            (k, x) => Blade(x.V + A(k, x)),
            p => VectorSum(p, 1, 1));

        Add("Arithmetic", "SubtractVectorSubspace", ["SubtractVectorSubspace"],
            (k, x) => Blade(A(k, x).SubtractVectorSubspace(x.V)),
            p => VectorSum(p, 1, -1));

        Add("Arithmetic", "operator − (blade, vector)", ["op_Subtraction"],
            (k, x) => Blade(A(k, x) - x.V),
            p => VectorSum(p, 1, -1));

        Add("Arithmetic", "operator − (vector, blade)", ["op_Subtraction"],
            (k, x) => Blade(x.V - A(k, x)),
            p => VectorSum(p, -1, 1));

        return catalog;
    }

    private static Float128Matrix Column(Float128[] values)
    {
        var m = new Float128Matrix(values.Length, 1);
        for (var i = 0; i < values.Length; i++) m[i, 0] = values[i];
        return m;
    }
}
