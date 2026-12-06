// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator

using System.Collections;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float256;
using GeometricAlgebraFulcrumLib.Utilities.Text.Loggers;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Bivectors;

using RealMatrix = Matrix<double>;
using RealVector = Vector<double>;

/// <summary>
/// Accuracy evaluator for the shared bivector API of the quadratic-space representations (QuadraticBivectorBase
/// and QuadraticBivector&lt;,,,&gt;). WittBivector, SylvesterBivector and CanonicalBivector are contestants on equal
/// terms, joined by EuclideanBivector when the metric is Euclidean (positive definite, the only metric a Euclidean
/// space represents), each scored against a double-double oracle that evaluates the defining formula of every
/// operation: invariants
/// (−½·tr(L₁L₂), the Pfaffian and determinant, the quad-blade norm), the generator L = C·M and the 2-form M·C·M, the
/// commutator and the fourth-order BCH formula, arithmetic, generator actions and contractions, the M-orthogonal
/// projector onto the support and the support solve, reflections and congruence maps X·C·Xᵀ, exp(t·L)·v (Taylor/Padé and
/// the Arnoldi approximation of the requested Krylov dimension), rotor matrices and the Cayley transform, Slerp (the
/// rotor path for pseudo-Euclidean metrics, the BCH path otherwise), and blade decompositions by the coefficient matrix
/// they reconstruct. See <see cref="AccuracyEvaluatorBase{TInput,TProblem}"/> for the measurement protocol.
/// <para>
/// Fairness: each trial defines its exact problem in a home frame that alternates between Witt and canonical
/// coordinates. Every contestant receives the problem rounded once into its own coordinates (Witt, Sylvester and
/// Euclidean share Witt coordinates: the metric of a Euclidean space is the identity, which is the Witt metric of a
/// definite space). Coefficient matrices and linear maps transport by T·X·Tᵀ, vectors and bases by T·X, scalars are
/// unchanged. The rounded coefficient matrix is exactly skew in every frame.
/// </para>
/// <para>
/// Strata: generic random bivectors; structured bivectors (simple blades, the zero bivector, null blades of indefinite
/// metrics, and rank-deficient sums of orthogonal planes), where the simple, null and support paths are exercised; and
/// wide-range bivectors (coefficients scaled by 10^±20, vectors by 10^±100, and exponentiated bivectors scaled down to
/// 10⁻⁸). Rank-type truths (support, blade count) are taken at a relative threshold of 1e-10 and reported as ambiguous
/// when a singular value lies between 1e-14 and 1e-7 of the largest.
/// </para>
/// <para>
/// Not scored against a truth: AsSparseSkewSymmetric (shape only, as its container does not export entries). The
/// operators +, −, * and / are exercised through dynamic dispatch on the concrete types; they are reported under their
/// own rows but are outside the coverage reflection of the two base types. Not covered: the Euclidean-only members of
/// EuclideanBivector (the Schur reduction, the closed-form exponential action, the deterministic simple-blade test and
/// the XGa conversions), which the Euclidean evaluators cover; the Euclidean contestant here exercises the shared API,
/// and only when the metric is Euclidean.
/// </para>
/// </summary>
public sealed class BivectorsAccuracyEvaluator
    : AccuracyEvaluatorBase<BivectorsAccuracyEvaluator.Input, BivectorsAccuracyEvaluator.Problem>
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
        var consoleFilePath = Path.Combine(@"D:\", "BivectorsAccuracyEvaluator.txt");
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
                var evaluator = new BivectorsAccuracyEvaluator(space, name, trials, seed) { CsvPath = csvPath };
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
        RealMatrix A,
        RealMatrix B,
        RealMatrix E,
        RealMatrix SmallA,
        RealMatrix SmallB,
        RealVector V,
        RealVector Normal,
        RealVector Support,
        RealMatrix Map,
        RealMatrix SubBasis,
        double SubWeight,
        double Scalar,
        double Interpolation,
        double Exponent,
        int Krylov);

    /// <summary>
    /// The inputs of one trial in double-double, in one frame, with the frame's metric and the library tolerances: what
    /// the oracle evaluates. Generators, the numerical support and the Pfaffians are computed once and cached.
    /// </summary>
    public sealed class Problem
    {
        public required OracleFrame Frame { get; init; }
        public required int Stratum { get; init; }
        public required Float128Matrix A { get; init; }
        public required Float128Matrix B { get; init; }
        public required Float128Matrix E { get; init; }
        public required Float128Matrix SmallA { get; init; }
        public required Float128Matrix SmallB { get; init; }
        public required Float128Matrix V { get; init; }
        public required Float128Matrix Normal { get; init; }
        public required Float128Matrix Support { get; init; }
        public required Float128Matrix Map { get; init; }
        public required Float128Matrix SubBasis { get; init; }
        public required Float128 SubWeight { get; init; }
        public required Float128 Scalar { get; init; }
        public required double Interpolation { get; init; }
        public required Float128 Exponent { get; init; }
        public required int Krylov { get; init; }
        public required BivectorTolerances Tol { get; init; }

        public int N => Frame.Metric.Rows;

        public Float128Matrix M => Frame.Metric;

        public double Mu => Frame.MetricEntryScale;

        private Float128Matrix? _la, _lb, _le;
        private NumericalSupport? _supportA;

        public Float128Matrix LA => _la ??= A * M;

        public Float128Matrix LB => _lb ??= B * M;

        public Float128Matrix LE => _le ??= E * M;

        public NumericalSupport SupportA => _supportA ??= NumericalSupport.Of(A, M);
    }

    /// <summary>The library tolerances of the space under test (identical in all representations).</summary>
    public sealed record BivectorTolerances(double Zero, double Geometric, double Equivalence, double Rank, bool PseudoEuclidean);

    /// <summary>
    /// The numerical support of a coefficient matrix C (its range, which is the range of L = C·M): an orthonormal basis
    /// Q of the dominant singular subspace at the relative threshold 1e-10, refined in double-double, and the
    /// M-orthogonal projector P = Q·G⁻¹·Qᵀ·M with G = Qᵀ·M·Q when the support is non-degenerate.
    /// </summary>
    public sealed class NumericalSupport
    {
        public required Float128Matrix Q { get; init; }
        public required int Rank { get; init; }
        public required bool Ambiguous { get; init; }
        public required Float128Matrix? Projector { get; init; }

        public static NumericalSupport Of(Float128Matrix c, Float128Matrix metric)
        {
            var n = c.Rows;
            var svd = c.ToReal().Svd(true);
            var s = svd.S;
            var largest = s.Count == 0 ? 0.0 : s[0];
            if (!(largest > 0.0))
                return new NumericalSupport { Q = new Float128Matrix(n, 0), Rank = 0, Ambiguous = false, Projector = new Float128Matrix(n, n) };

            var rank = 0;
            var ambiguous = false;
            for (var i = 0; i < s.Count; i++)
            {
                var ratio = s[i] / largest;
                if (ratio > 1e-10) rank++;
                if (ratio >= 1e-14 && ratio <= 1e-7) ambiguous = true;
            }

            // Two steps of subspace iteration with C·Cᵀ in double-double: the gap is at least 1e3 between the kept and the
            // dropped singular values (squared 1e6 per step) and much larger for every input this evaluator draws.
            var q = Float128Matrix.FromReal(svd.U.SubMatrix(0, n, 0, rank)).Orthonormalize();
            for (var step = 0; step < 2 && q.Columns == rank; step++)
                q = (c * (c.Transpose() * q)).Orthonormalize();

            Float128Matrix? projector = null;
            if (q.Columns == rank)
            {
                var gram = q.Transpose() * (metric * q);
                var singular = gram.ToReal().Svd(false).S;
                var conditioned = singular[0] > 0.0 && singular[singular.Count - 1] / singular[0] > 1e-8;
                if (conditioned)
                    projector = q * gram.Solve(q.Transpose() * metric);
            }

            return new NumericalSupport { Q = q, Rank = q.Columns == rank ? rank : -1, Ambiguous = ambiguous, Projector = projector };
        }
    }

    // -----------------------------------------------------------------------------------------------------------------
    // Construction
    // -----------------------------------------------------------------------------------------------------------------

    private readonly List<Contestant> _contestants;
    private readonly List<Operation<Input, Problem>> _catalog;
    private readonly BivectorTolerances _tolerances;
    private readonly double[] _canonicalDiagonal;

    public BivectorsAccuracyEvaluator(WittQuadraticSpace wittSpace, string spaceName = "", int trials = 200, int seed = 42)
        : base("Bivectors", ConfigurationNameOf(wittSpace, spaceName), wittSpace.Dimensions, trials, seed)
    {
        ArgumentNullException.ThrowIfNull(wittSpace);

        WittSpace = wittSpace;
        CanonicalSpace = wittSpace.ToCanonicalSpace();
        SylvesterSpace = wittSpace.ToSylvesterSpace();

        var n = Dimensions;
        var identity = DenseMatrix.CreateIdentity(n);
        var wittMetricDouble = WittSpace.GetMetricWeightedColumnVectors(identity);
        var canonicalMetricDouble = CanonicalSpace.GetMetricWeightedColumnVectors(identity);
        var wittMetric = Float128Matrix.FromReal(wittMetricDouble);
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

        _canonicalDiagonal = new double[n];
        for (var i = 0; i < n; i++)
            _canonicalDiagonal[i] = canonicalMetricDouble[i, i];

        var t = WittSpace.Tolerances;
        _tolerances = new BivectorTolerances(t.Zero, t.Geometric, t.Equivalence, t.Rank, WittSpace.IsPseudoEuclidean);

        // A bivector of dimension n + 1, which every dimension-checked member must reject.
        var foreignCoefficients = new DenseMatrix(n + 1, n + 1);
        for (var i = 0; i < n; i++)
        {
            foreignCoefficients[i, i + 1] = 1.0;
            foreignCoefficients[i + 1, i] = -1.0;
        }

        ForeignBivector = WittQuadraticSpace.Euclidean(n + 1).BivectorFromCoefficientsMatrix(foreignCoefficients);

        // The Euclidean representation exists only for the Euclidean (positive-definite) metric. Its coordinates carry
        // the identity metric, so the contestant joins the frame whose metric is the identity: the Witt frame (the Witt
        // basis of a definite metric is orthonormal), or else the canonical frame, whose metric is then the identity.
        EuclideanSpace = IsEuclidean ? wittSpace.ToEuclideanSpace() : null;

        _contestants =
        [
            new Contestant("Witt", "W", WittFrame, WittSpace),
            new Contestant("Sylvester", "S", WittFrame, SylvesterSpace),
            new Contestant("Canonical", "C", CanonicalFrame, CanonicalSpace)
        ];

        if (EuclideanSpace is { } euclideanSpace)
        {
            var identityDefect = Float128Matrix.RelativeDistance(wittMetric, Float128Matrix.Identity(n));
            if (identityDefect > 1e-28)
            {
                Console.WriteLine($"[{ConfigurationName}] note: the Witt metric of the definite space differs from the " +
                                  $"identity by {identityDefect:E3} (relative); the Euclidean contestant uses the canonical frame instead.");
                _contestants.Add(new Contestant("Euclidean", "E", CanonicalFrame, euclideanSpace));
            }
            else
                _contestants.Add(new Contestant("Euclidean", "E", WittFrame, euclideanSpace));
        }

        _catalog = BuildCatalog();
    }

    public WittQuadraticSpace WittSpace { get; }

    public CanonicalQuadraticSpace CanonicalSpace { get; }

    public SylvesterQuadraticSpace SylvesterSpace { get; }

    /// <summary>The Euclidean space of the same metric, when the metric is Euclidean; null otherwise.</summary>
    public EuclideanQuadraticSpace? EuclideanSpace { get; }

    /// <summary>True when the metric is positive definite, the only metric a Euclidean space represents.</summary>
    public bool IsEuclidean => _canonicalDiagonal.All(d => d > 0.0);

    public OracleFrame WittFrame { get; }

    public OracleFrame CanonicalFrame { get; }

    private QuadraticBivectorBase ForeignBivector { get; }

    private bool HasPositive => _canonicalDiagonal.Any(d => d > 0.0);

    private bool HasNegative => _canonicalDiagonal.Any(d => d < 0.0);

    private bool IsIndefinite => HasPositive && HasNegative;

    protected override IReadOnlyList<Contestant> Contestants => _contestants;

    protected override IReadOnlyList<OracleFrame> HomeFrames => [WittFrame, CanonicalFrame];

    protected override IReadOnlyList<string> Strata { get; } = ["generic", "structured", "wide-range"];

    protected override IReadOnlyList<Operation<Input, Problem>> Catalog => _catalog;

    protected override IEnumerable<Type> CoveredApiTypes => [typeof(QuadraticBivectorBase), typeof(QuadraticBivector<,,,>)];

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
    // Oracle kernels (double-double, in the problem's frame)
    // -----------------------------------------------------------------------------------------------------------------

    private static Float128 Trace(Float128Matrix a)
    {
        var t = Float128.Zero;
        for (var i = 0; i < a.Rows; i++)
            t += a[i, i];
        return t;
    }

    /// <summary>⟨B₁, B₂⟩ = −½·tr(L₁·L₂).</summary>
    private static Float128 Inner(Float128Matrix l1, Float128Matrix l2) => -0.5 * Trace(l1 * l2);

    private static Float128 NormSq(Float128Matrix metric, Float128Matrix v) => (v.Transpose() * (metric * v))[0, 0];

    /// <summary>The bracket [X, Y] with coefficients L_X·C_Y − L_Y·C_X.</summary>
    private static Float128Matrix Bracket(Float128Matrix metric, Float128Matrix x, Float128Matrix y) => x * metric * y - y * metric * x;

    /// <summary>The fourth-order BCH combination X + Y + ½[X,Y] + 1/12[X,[X,Y]] − 1/12[Y,[X,Y]] − 1/24[Y,[X,[X,Y]]].</summary>
    private static Float128Matrix Bch(Float128Matrix metric, Float128Matrix x, Float128Matrix y)
    {
        var xy = Bracket(metric, x, y);
        var xxy = Bracket(metric, x, xy);
        var yxy = Bracket(metric, y, xy);
        var yxxy = Bracket(metric, y, xxy);
        return x + y + (Float128)0.5 * xy + (Float128.One / 12.0) * xxy - (Float128.One / 12.0) * yxy - (Float128.One / 24.0) * yxxy;
    }

    /// <summary>The Pfaffian by expansion along the first remaining row, memoised over index subsets (n ≤ 16).</summary>
    private static Float128 Pfaffian(Float128Matrix c)
    {
        var n = c.Rows;
        if (n % 2 == 1) return Float128.Zero;

        var memo = new Dictionary<int, Float128>();
        return Pf((1 << n) - 1);

        Float128 Pf(int mask)
        {
            if (mask == 0) return Float128.One;
            if (memo.TryGetValue(mask, out var cached)) return cached;

            var i = System.Numerics.BitOperations.TrailingZeroCount(mask);
            var rest = mask & ~(1 << i);
            var sum = Float128.Zero;
            var position = 0;
            for (var j = i + 1; j < n; j++)
            {
                if ((rest & (1 << j)) == 0) continue;
                var term = c[i, j] * Pf(rest & ~(1 << j));
                sum = position % 2 == 0 ? sum + term : sum - term;
                position++;
            }

            memo[mask] = sum;
            return sum;
        }
    }

    /// <summary>ln(‖C‖_F/√n), the scale of the Pfaffian and determinant comparisons; −∞ for C = 0.</summary>
    private static double LogUnitScale(RealMatrix c) => Math.Log(c.FrobeniusNorm() / Math.Sqrt(c.RowCount));

    /// <summary>A log-sign invariant (DeterminantData) as sign·exp(log|x| − logScale), or 0 for a zero value.</summary>
    private static OracleValue ScaledInvariant(object data, double logScale)
    {
        dynamic d = data;
        bool isZero = d.Sign.IsZero;
        bool isPositive = d.Sign.IsPositive;
        var sign = isZero ? 0 : isPositive ? 1 : -1;
        if (double.IsNegativeInfinity(logScale))
            return new ScalarValue(sign == 0 ? 0.0 : double.PositiveInfinity);

        double logAbs = d.LogOfAbs;
        return new ScalarValue(sign == 0 ? 0.0 : sign * Math.Exp(logAbs - logScale));
    }

    private static OracleValue ScaledTruth(Float128 value, double logScale)
        => double.IsNegativeInfinity(logScale)
            ? new ScalarValue(value, 1.0)
            : new ScalarValue(value * Math.Exp(-logScale), 1.0);

    /// <summary>
    /// The Arnoldi approximation of exp(t·L)·v of Krylov dimension m: ‖v‖·V_m·exp(t·H_m)·e₁, with modified Gram–Schmidt in
    /// double-double (the Krylov space, and so the result, does not depend on the orthogonal frame). A breakdown
    /// (h_{j+1,j} ≤ 1e-13·‖L‖_F, where the space is invariant and the result exact) ends the iteration early.
    /// </summary>
    private static Float128Matrix Arnoldi(Float128Matrix l, Float128Matrix v, Float128 t, int m)
    {
        var n = l.Rows;
        m = Math.Min(m, n);
        var beta = Float128.Sqrt((v.Transpose() * v)[0, 0]);
        if (beta.IsZero()) return new Float128Matrix(n, 1);

        var basis = new List<Float128Matrix> { v.Map(z => z / beta) };
        var h = new Float128Matrix(m + 1, m);
        var size = m;
        var scale = l.Norm;
        for (var j = 0; j < m; j++)
        {
            var w = l * basis[j];
            for (var pass = 0; pass < 2; pass++)
                for (var i = 0; i <= j; i++)
                {
                    var d = (basis[i].Transpose() * w)[0, 0];
                    h[i, j] += d;
                    w -= d * basis[i];
                }

            var norm = Float128.Sqrt((w.Transpose() * w)[0, 0]);
            if (j + 1 == m) break;
            if (!(norm.ToDouble() > 1e-13 * scale))
            {
                size = j + 1;
                break;
            }

            h[j + 1, j] = norm;
            basis.Add(w.Map(z => z / norm));
        }

        var hm = new Float128Matrix(size, size);
        for (var j = 0; j < size; j++)
        for (var i = 0; i < size; i++)
            hm[i, j] = h[i, j];

        var expH = Float128Matrix.Exp(t * hm);
        var result = new Float128Matrix(n, 1);
        for (var j = 0; j < size; j++)
            result += (beta * expH[j, 0]) * basis[j];
        return result;
    }

    /// <summary>The reflection R = I − 2·n·nᵀ·M/⟨n, n⟩ applied to C as R·C·Rᵀ.</summary>
    private static Float128Matrix ReflectHyperplane(Float128Matrix metric, Float128Matrix c, Float128Matrix normal)
    {
        var n = metric.Rows;
        var r = Float128Matrix.Identity(n) - ((Float128)2.0 / NormSq(metric, normal)) * (normal * (metric * normal).Transpose());
        return r * c * r.Transpose();
    }

    /// <summary>The coefficient matrix Σ w·(u₁u₂ᵀ − u₂u₁ᵀ) rebuilt from a family of 2-blades; NaN entries flag a wrong grade.</summary>
    private OracleValue Reconstruction(object blades)
    {
        var n = Dimensions;
        var sum = new Float128Matrix(n, n);
        foreach (var blade in ((IEnumerable)blades).Cast<QuadraticSubspaceBase>())
        {
            if (blade.SubspaceDimensions != 2)
                return new MatrixValue(sum.Map(_ => (Float128)double.NaN));

            var q = Float128Matrix.FromReal(blade.GetBasisMatrix());
            var u1 = q.Column(0);
            var u2 = q.Column(1);
            sum += (Float128)blade.Weight * (u1 * u2.Transpose() - u2 * u1.Transpose());
        }

        return new MatrixValue(sum);
    }

    private static int Count(object blades) => ((IEnumerable)blades).Cast<object>().Count();

    // -----------------------------------------------------------------------------------------------------------------
    // Problem generation (home frame, doubles; structured inputs are built in double-double and rounded once)
    // -----------------------------------------------------------------------------------------------------------------

    private RealVector Uniform(Random random)
    {
        var v = new DenseVector(Dimensions);
        for (var i = 0; i < Dimensions; i++)
            v[i] = 2.0 * random.NextDouble() - 1.0;
        return v;
    }

    private RealMatrix UniformMatrix(Random random, int columns)
    {
        var m = new DenseMatrix(Dimensions, columns);
        for (var j = 0; j < columns; j++)
            m.SetColumn(j, Uniform(random));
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

    /// <summary>The upper triangle mirrored with a minus sign and a zero diagonal: an exactly skew matrix.</summary>
    private static RealMatrix Skew(RealMatrix m)
    {
        var result = m.Clone();
        for (var j = 0; j < result.ColumnCount; j++)
        {
            result[j, j] = 0.0;
            for (var i = 0; i < j; i++)
                result[j, i] = -result[i, j];
        }

        return result;
    }

    private Float128Matrix RandomSkew(Random random, double scale)
        => Float128Matrix.FromReal(Skew(UniformMatrix(random, Dimensions) * scale));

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

    private static Float128Matrix Wedge(Float128Matrix u, Float128Matrix v) => u * v.Transpose() - v * u.Transpose();

    /// <summary>A simple blade w·(u ∧ v) with Euclidean-orthonormal u, v.</summary>
    private Float128Matrix SimpleBlade(Random random, double weight)
    {
        var q = Float128Matrix.FromReal(Orthonormal(UniformMatrix(random, 2)));
        return (Float128)weight * Wedge(q.Column(0), q.Column(1));
    }

    private static double NormRatio(OracleFrame frame, Float128Matrix v)
    {
        var e = (v.Transpose() * v)[0, 0];
        return e.IsZero() ? 0.0 : (NormSq(frame.Metric, v) / e).ToDouble();
    }

    private Float128Matrix GenericVector(Random random, OracleFrame frame, int sign)
    {
        for (var attempt = 0; attempt < 5000; attempt++)
        {
            var v = Float128Matrix.FromVector(Uniform(random));
            var ratio = NormRatio(frame, v);
            if (sign != 0 && Math.Sign(ratio) != sign) continue;
            if (Math.Abs(ratio) >= 0.1) return v;
        }

        throw new InvalidOperationException("Could not draw a generic vector.");
    }

    /// <summary>
    /// A null blade u ∧ v of an indefinite metric: u is a null direction and v is M-orthogonal to u, so the plane is
    /// degenerate and ⟨B, B⟩ = 0.
    /// </summary>
    private Float128Matrix NullBlade(Random random, OracleFrame frame)
    {
        var m = frame.Metric;
        var a = GenericVector(random, frame, +1);
        var b = GenericVector(random, frame, -1);
        var qa = NormSq(m, a);
        var qb = NormSq(m, b);
        var c = (a.Transpose() * (m * b))[0, 0];
        var t = (-c + Float128.Sqrt(c * c - qa * qb)) / qb;
        var u = a + t * b;

        var r = Float128Matrix.FromVector(Uniform(random));
        var s = Float128Matrix.FromVector(Uniform(random));
        var mu = m * u;
        var v = r - ((mu.Transpose() * r)[0, 0] / (mu.Transpose() * s)[0, 0]) * s;
        return Wedge(u, v);
    }

    /// <summary>A sum of ⌊n/2⌋ − 1 orthogonal planes with distinct weights (rank n − 2 or n − 3).</summary>
    private Float128Matrix RankDeficient(Random random)
    {
        var n = Dimensions;
        var planes = n / 2 - 1;
        if (planes < 1) return SimpleBlade(random, SignedWeight(random));

        var q = Float128Matrix.FromReal(Orthonormal(UniformMatrix(random, 2 * planes)));
        var c = new Float128Matrix(n, n);
        for (var k = 0; k < planes; k++)
            c += (Float128)((k + 1) * SignedWeight(random)) * Wedge(q.Column(2 * k), q.Column(2 * k + 1));
        return c;
    }

    protected override Input Generate(Random random, OracleFrame home, int stratum)
    {
        var n = Dimensions;
        var m = home.Metric;

        Float128Matrix a, e;
        var wideScale = stratum == 2 ? WideScale(random, 20.0) : 1.0;
        switch (stratum)
        {
            case 1:
                a = random.Next(4) switch
                {
                    0 => SimpleBlade(random, SignedWeight(random)),
                    1 => new Float128Matrix(n, n),
                    2 => IsIndefinite ? NullBlade(random, home) : SimpleBlade(random, SignedWeight(random)),
                    _ => RankDeficient(random)
                };
                e = SimpleBlade(random, SignedWeight(random));
                break;

            case 2:
                a = RandomSkew(random, wideScale);
                e = RandomSkew(random, Math.Pow(10.0, -8.0 * random.NextDouble()) / Math.Sqrt(n));
                break;

            default:
                a = RandomSkew(random, 1.0);
                e = RandomSkew(random, 1.0 / Math.Sqrt(n));
                break;
        }

        // A and B share one wide-range factor, so their sums, brackets and BCH combinations stay well conditioned.
        var b = stratum == 2 ? RandomSkew(random, wideScale) : RandomSkew(random, 1.0);
        var smallA = stratum == 1 ? SimpleBlade(random, 0.05 * SignedWeight(random)) : RandomSkew(random, 0.05);
        var smallB = RandomSkew(random, 0.05);

        var v = Float128Matrix.FromVector(Uniform(random));
        if (stratum == 2) v = (Float128)WideScale(random, 60.0) * v;

        // A right-hand side in the range of L_A, so that the support solve has an exact solution.
        var support = a * (m * Float128Matrix.FromVector(Uniform(random)));

        var subGrade = random.Next(n + 1);
        var subBasis = subGrade == 0 ? new DenseMatrix(n, 0) : Orthonormal(UniformMatrix(random, subGrade));

        return new Input(
            Stratum: stratum,
            A: Skew(a.ToReal()),
            B: Skew(b.ToReal()),
            E: Skew(e.ToReal()),
            SmallA: Skew(smallA.ToReal()),
            SmallB: Skew(smallB.ToReal()),
            V: v.ToRealVector(),
            Normal: GenericVector(random, home, 0).ToRealVector(),
            Support: support.ToRealVector(),
            Map: UniformMatrix(random, n),
            SubBasis: subBasis,
            SubWeight: SignedWeight(random),
            Scalar: stratum == 2 ? SignedWideScale(random, 20.0) : SignedWeight(random),
            Interpolation: random.NextDouble(),
            Exponent: 2.0 * random.NextDouble() - 1.0,
            Krylov: 1 + random.Next(n));
    }

    // -----------------------------------------------------------------------------------------------------------------
    // Conversions between doubles and double-double, transport and perturbation
    // -----------------------------------------------------------------------------------------------------------------

    protected override Problem ToProblem(Input x, OracleFrame frame) => new()
    {
        Frame = frame,
        Stratum = x.Stratum,
        A = Float128Matrix.FromReal(x.A),
        B = Float128Matrix.FromReal(x.B),
        E = Float128Matrix.FromReal(x.E),
        SmallA = Float128Matrix.FromReal(x.SmallA),
        SmallB = Float128Matrix.FromReal(x.SmallB),
        V = Float128Matrix.FromVector(x.V),
        Normal = Float128Matrix.FromVector(x.Normal),
        Support = Float128Matrix.FromVector(x.Support),
        Map = Float128Matrix.FromReal(x.Map),
        SubBasis = Float128Matrix.FromReal(x.SubBasis),
        SubWeight = x.SubWeight,
        Scalar = x.Scalar,
        Interpolation = x.Interpolation,
        Exponent = x.Exponent,
        Krylov = x.Krylov,
        Tol = _tolerances
    };

    private static Problem MapProblem(
        Problem p, OracleFrame frame, Func<Float128Matrix, Float128Matrix> skew, Func<Float128Matrix, Float128Matrix> columns,
        Func<Float128Matrix, Float128Matrix> map, Func<Float128, Float128> scalar) => new()
    {
        Frame = frame,
        Stratum = p.Stratum,
        A = skew(p.A),
        B = skew(p.B),
        E = skew(p.E),
        SmallA = skew(p.SmallA),
        SmallB = skew(p.SmallB),
        V = columns(p.V),
        Normal = columns(p.Normal),
        Support = columns(p.Support),
        Map = map(p.Map),
        SubBasis = columns(p.SubBasis),
        SubWeight = scalar(p.SubWeight),
        Scalar = scalar(p.Scalar),
        Interpolation = p.Interpolation,
        Exponent = scalar(p.Exponent),
        Krylov = p.Krylov,
        Tol = p.Tol
    };

    /// <summary>Coefficient matrices and maps transport by T·X·Tᵀ, vectors and bases by T·X; scalars are unchanged.</summary>
    protected override Problem Transport(Problem p, OracleFrame from, OracleFrame to)
    {
        var t = from.TransportTo(to);
        var tt = t.Transpose();
        return MapProblem(p, to, x => t * x * tt, x => t * x, x => t * x * tt, s => s);
    }

    protected override Input Round(Problem p) => new(
        p.Stratum,
        Skew(p.A.ToReal()), Skew(p.B.ToReal()), Skew(p.E.ToReal()), Skew(p.SmallA.ToReal()), Skew(p.SmallB.ToReal()),
        p.V.ToRealVector(), p.Normal.ToRealVector(), p.Support.ToRealVector(),
        p.Map.ToReal(), p.SubBasis.ToReal(), p.SubWeight.ToDouble(), p.Scalar.ToDouble(),
        p.Interpolation, p.Exponent.ToDouble(), p.Krylov);

    protected override Problem Perturb(Problem p, Random random, double delta)
    {
        Float128 Factor() => Float128.One + delta * (2.0 * random.NextDouble() - 1.0);

        Float128Matrix SkewPerturbation(Float128Matrix c)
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

        Float128Matrix Entries(Float128Matrix x) => x.Map(v => v * Factor());

        return MapProblem(p, p.Frame, SkewPerturbation, Entries, Entries, s => s * Factor());
    }

    // -----------------------------------------------------------------------------------------------------------------
    // Invocation helpers (dynamic dispatch, so one descriptor drives every bivector type)
    // -----------------------------------------------------------------------------------------------------------------

    private static dynamic Biv(Contestant k, RealMatrix coefficients) => k.Space.BivectorFromCoefficientsMatrix(coefficients);

    private static OracleValue Coefficients(object bivector)
        => new MatrixValue(Float128Matrix.FromReal(((QuadraticBivectorBase)bivector).CoefficientsMatrix));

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

    private static dynamic SubspaceOf(Contestant k, Input x)
        => x.SubBasis.ColumnCount == 0 ? k.Space.Scalar(x.SubWeight) : k.Space.Subspace(x.SubBasis, x.SubWeight, true);

    private static OracleValue Run(Action action, OracleValue result)
    {
        action();
        return result;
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

        double CNorm(Float128Matrix c) => c.Norm;

        double LNorm(Problem p, Float128Matrix c) => p.Mu * c.Norm;

        // ---- Data and storage -------------------------------------------------------------------------------------------

        Add("Data", "Dimensions, grade, base space and tolerances", ["Dimensions", "Grade", "BaseSpace", "Tolerances"],
            (k, x) =>
            {
                var b = Biv(k, x.A);
                var t = b.Tolerances;
                return Flags(b.Dimensions, b.Grade, b.BaseSpace.Dimensions, (double)t.Zero, (double)t.Geometric,
                    (double)t.Equivalence, (double)t.Rank);
            },
            p => Flags(p.N, 2, p.N, p.Tol.Zero, p.Tol.Geometric, p.Tol.Equivalence, p.Tol.Rank),
            OperationKind.Consistency);

        Add("Data", "CoefficientsMatrix", ["CoefficientsMatrix"],
            (k, x) => Coefficients(Biv(k, x.A)),
            p => new MatrixValue(p.A));

        Add("Data", "Exact skew storage of CoefficientsMatrix", ["CoefficientsMatrix"],
            (k, x) =>
            {
                RealMatrix c = Biv(k, x.A).CoefficientsMatrix;
                var mismatches = 0;
                for (var j = 0; j < n; j++)
                {
                    if (c[j, j] != 0.0) mismatches++; // ±0 both count as zero
                    for (var i = 0; i < j; i++)
                        if (c[j, i] != -c[i, j]) mismatches++;
                }

                return Flags(mismatches);
            },
            _ => Flags(0),
            OperationKind.Consistency);

        Add("Data", "EnumerateIndexed", ["EnumerateIndexed"],
            (k, x) =>
            {
                var entries = new List<(int I, int J, double V)>();
                foreach (var (i, j, v) in (IEnumerable<(int, int, double)>)Biv(k, x.A).EnumerateIndexed())
                    entries.Add((i, j, v));
                return new StorageValue(entries.OrderBy(e => e.J).ThenBy(e => e.I)
                    .SelectMany(e => new[] { e.I, e.J, e.V == 0.0 ? 0.0 : e.V }).ToArray());
            },
            p =>
            {
                var data = new List<double>();
                for (var j = 1; j < p.N; j++)
                for (var i = 0; i < j; i++)
                    data.AddRange([i, j, p.A[i, j].High == 0.0 ? 0.0 : p.A[i, j].High]);
                return new StorageValue(data.ToArray());
            },
            OperationKind.Consistency);

        Add("Data", "AsSparseSkewSymmetric (shape)", ["AsSparseSkewSymmetric"],
            (k, x) =>
            {
                var b = Biv(k, x.A);
                return Flags(b.AsSparseSkewSymmetric().Size, b.AsSparseSkewSymmetric(1e-14).Size);
            },
            p => Flags(p.N, p.N),
            OperationKind.Consistency);

        DecisionValue SimpleDecision(Problem p)
        {
            // B ∧ B = 0 ⟺ C³ = −(‖C‖²_F/2)·C; quantity ‖C³ + ½‖C‖²C‖_F/(½‖C‖³_F) against the Equivalence tolerance.
            var c = p.A;
            var norm = c.Norm;
            if (norm == 0.0) return new DecisionValue(true, 0.0, p.Tol.Equivalence);

            var half = (Float128)(0.5) * c.FrobeniusNormSquared();
            var residual = (c * c * c + half * c).Norm;
            var q = residual / (0.5 * norm * norm * norm);
            return new DecisionValue(q <= p.Tol.Equivalence, q, p.Tol.Equivalence);
        }

        Add("Data", "IsSimpleBlade", ["IsSimpleBlade"],
            (k, x) => Decision(Biv(k, x.A).IsSimpleBlade(null)),
            SimpleDecision, OperationKind.Decision);

        Add("Data", "IsSimpleBlade (workspace)", ["IsSimpleBlade"],
            (k, x) => Decision(Biv(k, x.A).IsSimpleBlade(new QuadraticBivectorBase.SimpleBladeWorkspace(n))),
            SimpleDecision, OperationKind.Decision);

        // ---- Invariants ------------------------------------------------------------------------------------------------

        Add("Invariants", "NormSquared", ["NormSquared"],
            (k, x) => Num(Biv(k, x.A).NormSquared()),
            p => new ScalarValue(Inner(p.LA, p.LA), 0.5 * LNorm(p, p.A) * LNorm(p, p.A)));

        Add("Invariants", "Magnitude", ["Magnitude"],
            (k, x) => Num(Biv(k, x.A).Magnitude()),
            p => new ScalarValue(Float128.Sqrt(Float128.Abs(Inner(p.LA, p.LA)))));

        Add("Invariants", "QuadBladeNormSquared", ["QuadBladeNormSquared"],
            (k, x) => Num(Biv(k, x.A).QuadBladeNormSquared()),
            p =>
            {
                var normSq = Inner(p.LA, p.LA);
                var l2 = p.LA * p.LA;
                var scale = LNorm(p, p.A);
                return new ScalarValue((Float128)2.0 * normSq * normSq - Trace(l2 * l2), scale * scale * scale * scale);
            });

        Add("Invariants", "Pfaffian (scaled by (‖C‖/√n)^(n/2))", ["Pfaffian"],
            (k, x) => ScaledInvariant(Biv(k, x.A).Pfaffian(), 0.5 * n * LogUnitScale(x.A)),
            p => ScaledTruth(Pfaffian(p.A), 0.5 * p.N * LogUnitScale(p.A.ToReal())));

        Add("Invariants", "Determinant (scaled by (‖C‖/√n)^n)", ["Determinant"],
            (k, x) => ScaledInvariant(Biv(k, x.A).Determinant(), n * LogUnitScale(x.A)),
            p => ScaledTruth(p.A.Determinant(), p.N * LogUnitScale(p.A.ToReal())));

        Add("Invariants", "InnerProduct", ["InnerProduct"],
            (k, x) => Num(Biv(k, x.A).InnerProduct(Biv(k, x.B))),
            p => new ScalarValue(Inner(p.LA, p.LB), 0.5 * LNorm(p, p.A) * LNorm(p, p.B)));

        Add("Invariants", "MetricDistanceTo", ["MetricDistanceTo"],
            (k, x) => Num(Biv(k, x.A).MetricDistanceTo(Biv(k, x.B))),
            p =>
            {
                var d = p.LA - p.LB;
                return new ScalarValue(Float128.Sqrt(Float128.Abs(Inner(d, d))));
            });

        OracleValue EuclideanDistance(Problem p)
            => new ScalarValue(Float128.Sqrt((Float128)0.5 * (p.A - p.B).FrobeniusNormSquared()));

        Add("Invariants", "EuclideanDistanceTo", ["EuclideanDistanceTo"],
            (k, x) => Num(Biv(k, x.A).EuclideanDistanceTo((QuadraticBivectorBase)Biv(k, x.B))),
            EuclideanDistance);

        Add("Invariants", "GetDistanceTo", ["GetDistanceTo"],
            (k, x) => Num(Biv(k, x.A).GetDistanceTo((QuadraticBivectorBase)Biv(k, x.B))),
            EuclideanDistance);

        Add("Invariants", "EuclideanDistanceTo (wrong dimension)", ["EuclideanDistanceTo"],
            (k, x) => Num(Biv(k, x.A).EuclideanDistanceTo(ForeignBivector)),
            _ => new UndefinedValue("dimension mismatch"));

        Add("Invariants", "KillingForm", ["KillingForm"],
            (k, x) => Num(Biv(k, x.A).KillingForm(Biv(k, x.B))),
            p => new ScalarValue(p.N <= 2 ? Float128.Zero : (Float128)(-2.0 * (p.N - 2)) * Inner(p.LA, p.LB),
                2.0 * Math.Max(p.N - 2, 0) * 0.5 * LNorm(p, p.A) * LNorm(p, p.B)));

        // ---- Lie algebra ------------------------------------------------------------------------------------------------

        Add("Algebra", "GetIsometryGeneratorMatrix", ["GetIsometryGeneratorMatrix"],
            (k, x) => Mat(Biv(k, x.A).GetIsometryGeneratorMatrix()),
            p => new MatrixValue(p.LA, LNorm(p, p.A)));

        Add("Algebra", "Get2FormMatrix", ["Get2FormMatrix"],
            (k, x) => Mat(Biv(k, x.A).Get2FormMatrix()),
            p => new MatrixValue(p.M * p.LA, p.Mu * LNorm(p, p.A)));

        double BracketScale(Problem p) => 2.0 * LNorm(p, p.A) * CNorm(p.B);

        Add("Algebra", "Commutator", ["Commutator"],
            (k, x) => Coefficients(Biv(k, x.A).Commutator(Biv(k, x.B))),
            p => new MatrixValue(Bracket(p.M, p.A, p.B), BracketScale(p)));

        Add("Algebra", "Commutator (buffers)", ["Commutator"],
            (k, x) =>
            {
                RealMatrix result = new DenseMatrix(n, n);
                RealMatrix temp = new DenseMatrix(n, n);
                Biv(k, x.A).Commutator(Biv(k, x.B), result, temp);
                return Mat(result);
            },
            p => new MatrixValue(Bracket(p.M, p.A, p.B), BracketScale(p)));

        Add("Algebra", "AdjointAction", ["AdjointAction"],
            (k, x) => Coefficients(Biv(k, x.A).AdjointAction(Biv(k, x.B))),
            p => new MatrixValue(Bracket(p.M, p.A, p.B), BracketScale(p)));

        Add("Algebra", "BchCombinator", ["BchCombinator"],
            (k, x) => Coefficients(Biv(k, x.A).BchCombinator(Biv(k, x.B), null)),
            p => new MatrixValue(Bch(p.M, p.A, p.B)));

        Add("Algebra", "BchCombinator (workspace)", ["BchCombinator"],
            (k, x) => Coefficients(Biv(k, x.A).BchCombinator(Biv(k, x.B), new QuadraticBivectorBase.BchWorkspace(n))),
            p => new MatrixValue(Bch(p.M, p.A, p.B)));

        Add("Algebra", "Commutator (null operand)", ["Commutator"],
            (k, x) => Coefficients(Biv(k, x.A).Commutator(null)),
            _ => new UndefinedValue("null operand"));

        Add("Algebra", "BchCombinator (null operand)", ["BchCombinator"],
            (k, x) => Coefficients(Biv(k, x.A).BchCombinator(null, null)),
            _ => new UndefinedValue("null operand"));

        // ---- Arithmetic ------------------------------------------------------------------------------------------------

        double SumScale(Problem p) => CNorm(p.A) + CNorm(p.B);

        Add("Arithmetic", "operator +", ["op_Addition"],
            (k, x) => Coefficients(Biv(k, x.A) + Biv(k, x.B)),
            p => new MatrixValue(p.A + p.B, SumScale(p)));

        Add("Arithmetic", "operator −", ["op_Subtraction"],
            (k, x) => Coefficients(Biv(k, x.A) - Biv(k, x.B)),
            p => new MatrixValue(p.A - p.B, SumScale(p)));

        Add("Arithmetic", "operator * (bivector, scalar)", ["op_Multiply"],
            (k, x) => Coefficients(Biv(k, x.A) * x.Scalar),
            p => new MatrixValue(p.Scalar * p.A));

        Add("Arithmetic", "operator * (scalar, bivector)", ["op_Multiply"],
            (k, x) => Coefficients(x.Scalar * Biv(k, x.A)),
            p => new MatrixValue(p.Scalar * p.A));

        Add("Arithmetic", "operator /", ["op_Division"],
            (k, x) => Coefficients(Biv(k, x.A) / x.Scalar),
            p => new MatrixValue((Float128.One / p.Scalar) * p.A));

        OracleValue? NormalizeTruth(Problem p)
        {
            // The library's null test: |⟨B,B⟩| > Zero·μ²·½‖C‖²_F. Within a factor 100 of the threshold the oracle abstains.
            var normSq = Inner(p.LA, p.LA);
            var reference = p.Tol.Zero * p.Mu * p.Mu * 0.5 * p.A.FrobeniusNormSquared().ToDouble();
            var magnitude = Math.Abs(normSq.ToDouble());
            if (reference == 0.0 || magnitude <= 1e-2 * reference)
                return new MatrixValue(p.A);
            if (magnitude < 1e2 * reference)
                return null;
            return new MatrixValue((Float128.One / Float128.Sqrt(Float128.Abs(normSq))) * p.A);
        }

        Add("Arithmetic", "Normalize", ["Normalize"],
            (k, x) => Coefficients(Biv(k, x.A).Normalize()),
            NormalizeTruth);

        Add("Arithmetic", "NormalizeInPlace", ["NormalizeInPlace"],
            (k, x) =>
            {
                var b = Biv(k, x.A);
                b.NormalizeInPlace();
                return Coefficients(b);
            },
            NormalizeTruth);

        Add("Arithmetic", "AddInPlace", ["AddInPlace"],
            (k, x) =>
            {
                var b = Biv(k, x.A);
                b.AddInPlace(Biv(k, x.B));
                return Coefficients(b);
            },
            p => new MatrixValue(p.A + p.B, SumScale(p)));

        Add("Arithmetic", "SubtractInPlace", ["SubtractInPlace"],
            (k, x) =>
            {
                var b = Biv(k, x.A);
                b.SubtractInPlace(Biv(k, x.B));
                return Coefficients(b);
            },
            p => new MatrixValue(p.A - p.B, SumScale(p)));

        Add("Arithmetic", "ScaleInPlace", ["ScaleInPlace"],
            (k, x) =>
            {
                var b = Biv(k, x.A);
                b.ScaleInPlace(x.Scalar);
                return Coefficients(b);
            },
            p => new MatrixValue(p.Scalar * p.A));

        Add("Arithmetic", "ScaleInPlace (NaN)", ["ScaleInPlace"],
            (k, x) =>
            {
                var b = Biv(k, x.A);
                b.ScaleInPlace(double.NaN);
                return Coefficients(b);
            },
            _ => new UndefinedValue("non-finite scale"));

        Add("Arithmetic", "AddInPlace and SubtractInPlace (null operand)", ["AddInPlace", "SubtractInPlace"],
            (k, x) =>
            {
                var b = Biv(k, x.A);
                b.AddInPlace(null);
                return Coefficients(b);
            },
            _ => new UndefinedValue("null operand"));

        // ---- Generator actions, contractions and the support -----------------------------------------------------------

        double ActionScale(Problem p) => LNorm(p, p.A) * p.V.Norm;

        OracleValue Action(Problem p, int sign)
            => new MatrixValue((Float128)sign * (p.LA * p.V), ActionScale(p));

        Add("Actions", "ApplyMatrix", ["ApplyMatrix"],
            (k, x) => Vec(Biv(k, x.A).ApplyMatrix(x.V, null)),
            p => Action(p, 1));

        Add("Actions", "ApplyMatrix (output buffer)", ["ApplyMatrix"],
            (k, x) => Vec(Biv(k, x.A).ApplyMatrix(x.V, new DenseVector(n))),
            p => Action(p, 1));

        Add("Actions", "ApplyMatrix (aliased buffer)", ["ApplyMatrix"],
            (k, x) =>
            {
                RealVector buffer = x.V.Clone();
                return Vec(Biv(k, x.A).ApplyMatrix(buffer, buffer));
            },
            p => Action(p, 1));

        Add("Actions", "ApplyMatrix (spans)", ["ApplyMatrix"],
            (k, x) =>
            {
                var output = new double[n];
                ((QuadraticBivectorBase)Biv(k, x.A)).ApplyMatrix(x.V.ToArray(), output);
                return new MatrixValue(Float128Matrix.FromVector(RealVector.Build.Dense(output)));
            },
            p => Action(p, 1));

        Add("Actions", "ApplyMatrix (overlapping spans)", ["ApplyMatrix"],
            (k, x) =>
            {
                var buffer = x.V.ToArray();
                ((QuadraticBivectorBase)Biv(k, x.A)).ApplyMatrix(buffer, buffer);
                return new MatrixValue(Float128Matrix.FromVector(RealVector.Build.Dense(buffer)));
            },
            p => Action(p, 1));

        Add("Actions", "LeftContractionWithVector", ["LeftContractionWithVector"],
            (k, x) => Vec(Biv(k, x.A).LeftContractionWithVector(x.V, null)),
            p => Action(p, -1));

        Add("Actions", "LeftContractionWithVector (output buffer)", ["LeftContractionWithVector"],
            (k, x) => Vec(Biv(k, x.A).LeftContractionWithVector(x.V, new DenseVector(n))),
            p => Action(p, -1));

        Add("Actions", "RightContractionWithVector", ["RightContractionWithVector"],
            (k, x) => Vec(Biv(k, x.A).RightContractionWithVector(x.V, null)),
            p => Action(p, 1));

        Add("Actions", "RightContractionWithVector (output buffer)", ["RightContractionWithVector"],
            (k, x) => Vec(Biv(k, x.A).RightContractionWithVector(x.V, new DenseVector(n))),
            p => Action(p, 1));

        OracleValue? ProjectionTruth(Problem p, bool rejection)
        {
            var support = p.SupportA;
            if (support.Rank < 0 || support.Ambiguous || support.Projector is null)
                return null; // Degenerate or numerically ambiguous support: outside this benchmark.

            var projected = support.Projector * p.V;
            return rejection
                ? new MatrixValue(p.V - projected, p.V.Norm)
                : new MatrixValue(projected, p.V.Norm);
        }

        Add("Support", "ProjectVector", ["ProjectVector"],
            (k, x) => Vec(Biv(k, x.A).ProjectVector(x.V, null)),
            p => ProjectionTruth(p, false));

        Add("Support", "ProjectVector (workspace)", ["ProjectVector"],
            (k, x) => Vec(Biv(k, x.A).ProjectVector(x.V, new QuadraticBivectorBase.ProjectionWorkspace(n))),
            p => ProjectionTruth(p, false));

        Add("Support", "RejectionOfVector", ["RejectionOfVector"],
            (k, x) => Vec(Biv(k, x.A).RejectionOfVector(x.V, null)),
            p => ProjectionTruth(p, true));

        Add("Support", "RejectionOfVector (workspace)", ["RejectionOfVector"],
            (k, x) => Vec(Biv(k, x.A).RejectionOfVector(x.V, new QuadraticBivectorBase.ProjectionWorkspace(n))),
            p => ProjectionTruth(p, true));

        OracleValue? SolveTruth(Problem p)
        {
            // L·x = y with x in the support: x = Q·z, z the least-squares solution of (L·Q)·z = y (exact for y in range(L)).
            var support = p.SupportA;
            if (support.Rank < 0 || support.Ambiguous || support.Projector is null)
                return null;
            if (support.Rank == 0)
                return new MatrixValue(new Float128Matrix(p.N, 1), p.Support.Norm);

            var lq = p.LA * support.Q;
            var z = (lq.Transpose() * lq).Solve(lq.Transpose() * p.Support);
            return new MatrixValue(support.Q * z);
        }

        Add("Support", "SolveSupport", ["SolveSupport"],
            (k, x) => Vec(Biv(k, x.A).SolveSupport(x.Support, null)),
            SolveTruth);

        Add("Support", "SolveSupport (output buffer)", ["SolveSupport"],
            (k, x) => Vec(Biv(k, x.A).SolveSupport(x.Support, new DenseVector(n))),
            SolveTruth);

        // ---- Reflections and maps ------------------------------------------------------------------------------------

        Add("Maps", "ReflectInHyperplane", ["ReflectInHyperplane"],
            (k, x) => Coefficients(Biv(k, x.A).ReflectInHyperplane(x.Normal)),
            p => new MatrixValue(ReflectHyperplane(p.M, p.A, p.Normal)));

        Add("Maps", "ReflectInSubspace", ["ReflectInSubspace"],
            (k, x) => Coefficients(Biv(k, x.A).ReflectInSubspace(SubspaceOf(k, x))),
            p =>
            {
                var q = p.SubBasis;
                if (q.Columns == 0 || q.Columns == p.N)
                    return new MatrixValue(p.A);

                var gram = q.Transpose() * (p.M * q);
                var singular = gram.ToReal().Svd(false).S;
                if (!(singular[singular.Count - 1] > 1e-8 * singular[0]))
                    return null; // Null (degenerate) subspace: the library uses a pseudo-inverse, outside this benchmark.

                var projector = q * gram.Solve(q.Transpose() * p.M);
                var r = (Float128)2.0 * projector - Float128Matrix.Identity(p.N);
                return new MatrixValue(r * p.A * r.Transpose());
            });

        Add("Maps", "MapUsing (matrix)", ["MapUsing"],
            (k, x) => Coefficients(Biv(k, x.A).MapUsing(x.Map)),
            p => new MatrixValue(p.Map * p.A * p.Map.Transpose()));

        OracleValue RotorMapTruth(Problem p)
        {
            var rotor = Float128Matrix.Exp(p.LE);
            return new MatrixValue(rotor * p.A * rotor.Transpose());
        }

        Add("Maps", "MapUsing (similitude exp(E))", ["MapUsing"],
            (k, x) => Coefficients(Biv(k, x.A).MapUsing(Biv(k, x.E).Exp())),
            RotorMapTruth);

        Add("Maps", "MapUsing (similitude, buffers)", ["MapUsing"],
            (k, x) =>
            {
                RealMatrix result = new DenseMatrix(n, n);
                RealMatrix temp = new DenseMatrix(n, n);
                Biv(k, x.A).MapUsing(Biv(k, x.E).Exp(), result, temp);
                return Mat(result);
            },
            RotorMapTruth);

        Add("Maps", "MapUsing (aliased buffers)", ["MapUsing"],
            (k, x) =>
            {
                RealMatrix buffer = new DenseMatrix(n, n);
                Biv(k, x.A).MapUsing(Biv(k, x.E).Exp(), buffer, buffer);
                return Mat(buffer);
            },
            _ => new UndefinedValue("aliased buffers"));

        var wrongSize = RealVector.Build.Dense(n + 1);

        Add("Maps", "Wrong vector dimension (ApplyMatrix)", ["ApplyMatrix"],
            (k, x) => Vec(Biv(k, x.A).ApplyMatrix(wrongSize, null)),
            _ => new UndefinedValue("dimension mismatch"));

        Add("Maps", "Wrong vector dimension (ProjectVector)", ["ProjectVector"],
            (k, x) => Vec(Biv(k, x.A).ProjectVector(wrongSize, null)),
            _ => new UndefinedValue("dimension mismatch"));

        Add("Maps", "Wrong vector dimension (SolveSupport)", ["SolveSupport"],
            (k, x) => Vec(Biv(k, x.A).SolveSupport(wrongSize, null)),
            _ => new UndefinedValue("dimension mismatch"));

        Add("Maps", "Wrong vector dimension (ReflectInHyperplane)", ["ReflectInHyperplane"],
            (k, x) => Coefficients(Biv(k, x.A).ReflectInHyperplane(wrongSize)),
            _ => new UndefinedValue("dimension mismatch"));

        // ---- Exponentials and rotors (on E, a bivector of moderate or small size) ---------------------------------------

        OracleValue ExpAction(Problem p, Float128 t) => new MatrixValue(Float128Matrix.Exp(t * p.LE) * p.V);

        Add("Exponentials", "ApplyExponential (workspace)", ["ApplyExponential"],
            (k, x) =>
            {
                RealVector result = new DenseVector(n);
                Biv(k, x.E).ApplyExponential(x.Exponent, x.V, result, new QuadraticBivectorBase.TaylorWorkspace(n));
                return Vec(result);
            },
            p => ExpAction(p, p.Exponent));

        Add("Exponentials", "ApplyExponential (t = 0)", ["ApplyExponential"],
            (k, x) =>
            {
                RealVector result = new DenseVector(n);
                Biv(k, x.E).ApplyExponential(0.0, x.V, result, null);
                return Vec(result);
            },
            p => new MatrixValue(p.V));

        Add("Exponentials", "ApplyExponential (aliased)", ["ApplyExponential"],
            (k, x) =>
            {
                RealVector buffer = x.V.Clone();
                Biv(k, x.E).ApplyExponential(x.Exponent, buffer, buffer, null);
                return Vec(buffer);
            },
            p => ExpAction(p, p.Exponent));

        Add("Exponentials", "ApplyExponentialViaTaylor", ["ApplyExponentialViaTaylor"],
            (k, x) =>
            {
                RealVector result = new DenseVector(n);
                Biv(k, x.E).ApplyExponentialViaTaylor(x.V, result, null);
                return Vec(result);
            },
            p => ExpAction(p, Float128.One));

        Add("Exponentials", "ApplyExponentialViaKrylov", ["ApplyExponentialViaKrylov"],
            (k, x) => Vec(Biv(k, x.E).ApplyExponentialViaKrylov(x.V, x.Exponent, x.Krylov,
                new QuadraticBivectorBase.KrylovWorkspace(n, x.Krylov))),
            p => new MatrixValue(Arnoldi(p.LE, p.V, p.Exponent, p.Krylov)));

        Add("Exponentials", "ExpAsMatrix", ["ExpAsMatrix"],
            (k, x) => Mat(Biv(k, x.E).ExpAsMatrix()),
            p => new MatrixValue(Float128Matrix.Exp(p.LE)));

        Add("Exponentials", "Exp (similarity matrix)", ["Exp"],
            (k, x) => Mat(Biv(k, x.E).Exp().GetSimilarityMatrix()),
            p => new MatrixValue(Float128Matrix.Exp(p.LE)));

        Add("Exponentials", "GetCayleyTransformRotor", ["GetCayleyTransformRotor"],
            (k, x) => Mat(Biv(k, x.E).GetCayleyTransformRotor()),
            p =>
            {
                var identity = Float128Matrix.Identity(p.N);
                var plus = identity + p.LE;
                var singular = plus.ToReal().Svd(false).S;
                if (!(singular[singular.Count - 1] > 1e-10 * singular[0]))
                    return null; // Near the Cayley singularity: outside this benchmark.
                return new MatrixValue(plus.Solve(identity - p.LE));
            });

        Add("Exponentials", "ApplyExponential (NaN exponent)", ["ApplyExponential"],
            (k, x) => Run(() => Biv(k, x.E).ApplyExponential(double.NaN, x.V, new DenseVector(n), null), Flags(true)),
            _ => new UndefinedValue("non-finite exponent"));

        Add("Exponentials", "ApplyExponentialViaKrylov (NaN exponent)", ["ApplyExponentialViaKrylov"],
            (k, x) => Vec(Biv(k, x.E).ApplyExponentialViaKrylov(x.V, double.NaN, x.Krylov,
                new QuadraticBivectorBase.KrylovWorkspace(n, x.Krylov))),
            _ => new UndefinedValue("non-finite exponent"));

        Add("Exponentials", "ApplyExponentialViaKrylov (m = 0)", ["ApplyExponentialViaKrylov"],
            (k, x) => Vec(Biv(k, x.E).ApplyExponentialViaKrylov(x.V, x.Exponent, 0, new QuadraticBivectorBase.KrylovWorkspace(n, 1))),
            _ => new UndefinedValue("Krylov dimension 0"));

        Add("Exponentials", "ApplyExponentialViaKrylov (workspace too small)", ["ApplyExponentialViaKrylov"],
            (k, x) => Vec(Biv(k, x.E).ApplyExponentialViaKrylov(x.V, x.Exponent, 2, new QuadraticBivectorBase.KrylovWorkspace(n, 1))),
            _ => new UndefinedValue("workspace does not match the Krylov dimension"));

        // ---- Interpolation (on SmallA and SmallB, where both Slerp paths are well conditioned) ----------------------------

        OracleValue SlerpTruth(Problem p, double t)
        {
            if (t <= 0.0) return new MatrixValue(p.SmallA);
            if (t >= 1.0) return new MatrixValue(p.SmallB);

            if (p.Tol.PseudoEuclidean)
            {
                // log(R₀·(R₀⁻¹R₁)^t) with R = exp(C·M), R₀⁻¹ = M⁻¹R₀ᵀM, and principal logarithms.
                var r0 = Float128Matrix.Exp(p.SmallA * p.M);
                var r1 = Float128Matrix.Exp(p.SmallB * p.M);
                var inverse = p.Frame.MetricInverse * r0.Transpose() * p.M;
                var relative = Float128Matrix.PrincipalLog(inverse * r1);
                var step = Float128Matrix.Exp((Float128)t * relative);
                var l = Float128Matrix.PrincipalLog(r0 * step);
                return new MatrixValue(l * p.Frame.MetricInverse);
            }

            var z = (Float128)t * Bch(p.M, -p.SmallA, p.SmallB);
            return new MatrixValue(Bch(p.M, p.SmallA, z));
        }

        Add("Interpolation", "Slerp", ["Slerp"],
            (k, x) => Coefficients(Biv(k, x.SmallA).Slerp(Biv(k, x.SmallB), x.Interpolation, null)),
            p => SlerpTruth(p, p.Interpolation));

        Add("Interpolation", "Slerp (workspace)", ["Slerp"],
            (k, x) => Coefficients(Biv(k, x.SmallA).Slerp(Biv(k, x.SmallB), x.Interpolation, new QuadraticBivectorBase.BchWorkspace(n))),
            p => SlerpTruth(p, p.Interpolation));

        foreach (var t in new[] { 0.0, 1.0, -0.5, 1.5 })
        {
            var parameter = t;
            Add("Interpolation", $"Slerp (t = {parameter})", ["Slerp"],
                (k, x) => Coefficients(Biv(k, x.SmallA).Slerp(Biv(k, x.SmallB), parameter, null)),
                p => SlerpTruth(p, parameter));
        }

        Add("Interpolation", "Slerp (NaN parameter)", ["Slerp"],
            (k, x) => Coefficients(Biv(k, x.SmallA).Slerp(Biv(k, x.SmallB), double.NaN, null)),
            _ => new UndefinedValue("non-finite parameter"));

        // ---- Blade families (compared by the coefficient matrix they reconstruct) ---------------------------------------

        Add("Blades", "DecomposeToBlades", ["DecomposeToBlades"],
            (k, x) => Reconstruction(Biv(k, x.A).DecomposeToBlades()),
            p => new MatrixValue(p.A));

        Add("Blades", "GetInvariantSubspaces", ["GetInvariantSubspaces"],
            (k, x) => Reconstruction(Biv(k, x.A).GetInvariantSubspaces()),
            p => new MatrixValue(p.A));

        Add("Blades", "GetCommutingSubspaces", ["GetCommutingSubspaces"],
            (k, x) => Reconstruction(Biv(k, x.A).GetCommutingSubspaces()),
            p => new MatrixValue(p.A));

        Add("Blades", "GetCanonicalSubspaces", ["GetCanonicalSubspaces"],
            (k, x) => Reconstruction(Biv(k, x.A).GetCanonicalSubspaces()),
            p =>
            {
                // Coordinate blades C_ij·e_i∧e_j with |C_ij| > Zero·max|C|; the dropped entries are below the threshold.
                var threshold = p.Tol.Zero * p.A.MaxAbs();
                return new MatrixValue(p.A.Map(z => Math.Abs(z.ToDouble()) > threshold ? z : Float128.Zero));
            });

        Add("Blades", "Blade counts (rank / 2)", ["DecomposeToBlades", "GetInvariantSubspaces", "GetCommutingSubspaces"],
            (k, x) =>
            {
                var b = Biv(k, x.A);
                return Flags(Count(b.DecomposeToBlades()), Count(b.GetInvariantSubspaces()), Count(b.GetCommutingSubspaces()));
            },
            p =>
            {
                var support = p.SupportA;
                if (support.Rank < 0 || support.Ambiguous) return null;
                var planes = support.Rank / 2;
                return Flags(planes, planes, planes);
            },
            OperationKind.Consistency);

        return catalog;
    }
}
