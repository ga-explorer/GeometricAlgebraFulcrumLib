// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator

using System.Collections;
using System.Numerics;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float256;
using GeometricAlgebraFulcrumLib.Utilities.Structures.IndexSets;
using GeometricAlgebraFulcrumLib.Utilities.Text.Loggers;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Spaces;

using RealMatrix = Matrix<double>;
using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

/// <summary>
/// Accuracy evaluator for the shared space API of the four quadratic-space representations (QuadraticSpaceBase and
/// QuadraticSpace&lt;,,,&gt;). WittQuadraticSpace, SylvesterQuadraticSpace and CanonicalQuadraticSpace are contestants on
/// equal terms; EuclideanQuadraticSpace joins them for the Euclidean metric only (its metric matrix is the identity of
/// the standard basis, so it represents no other signature), and it is skipped for every non-Euclidean configuration.
/// Each contestant is scored against a double-double oracle that evaluates the defining formula of every operation:
/// metric kernels, metric data, the library's decision formulas (with their decisive quantity and threshold), similarity
/// fits, reciprocal frames, optimal maps (by fit residual and isometry defect), subspace, bivector and similitude
/// builders (by Plücker coordinates, coefficient matrices and similarity maps), generator conversions and rotor
/// logarithms, eigenspaces and the defining properties of random draws. See
/// <see cref="AccuracyEvaluatorBase{TInput,TProblem}"/> for the measurement protocol.
/// <para>
/// Fairness: each trial defines its exact problem in a home frame that alternates between Witt and canonical
/// coordinates. Every contestant receives the problem rounded once into its own coordinates (Witt, Sylvester and —
/// when the metric is Euclidean — Euclidean share Witt coordinates). Vectors and bases transport by T·X, linear maps
/// and bivector coefficients by T·X·Tᵀ, Plücker
/// coordinates by the compound matrix of T, scalars and weights unchanged.
/// </para>
/// <para>
/// Strata: generic inputs; near-threshold inputs (near-null vectors and normals, and test matrices whose decisive
/// quantity lies within a factor 30 of the library threshold, so that decisions are measured where they are hard); and
/// wide-range inputs (vectors, frames and bases scaled by one common factor between 10⁻⁶ and 10^50 or 10^60, test
/// maps by up to 10^±20, null-test vectors by up to 10^±100, small rotor generators down to 10⁻⁸). A common factor
/// keeps each input's conditioning, so the stratum tests scale invariance; ill-conditioned frames are scored through
/// κ = cond(A) where they occur.
/// </para>
/// <para>
/// Not scored against a truth: GA text (consensus of the contestants that share a frame), the representation tags
/// MetricMatrixKind and IsCanonical (checked to evaluate without throwing), and the signature flags (consensus of all
/// contestants, since their conventions belong to the library). Not covered: Subspace(GrassmannSubspace) and the LinFloat64 2D/3D wrappers (forwarders of covered
/// overloads), and the class-specific API (Witt layout, Sylvester base maps, Canonical factories, Euclidean rotations,
/// reflections, affine flats and sphere fits).
/// </para>
/// </summary>
public sealed class SpacesAccuracyEvaluator
    : AccuracyEvaluatorBase<SpacesAccuracyEvaluator.Input, SpacesAccuracyEvaluator.Problem>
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
                var evaluator = new SpacesAccuracyEvaluator(space, name, trials, seed) { CsvPath = csvPath };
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
        RealVector U,
        RealVector V,
        RealVector Nullish,
        RealMatrix Columns,
        RealMatrix FrameA,
        RealMatrix FrameB,
        double[] FrameWeights,
        RealMatrix SubA,
        RealMatrix SubB,
        double[] SubWeights,
        RealMatrix Coefficients,
        RealMatrix Generator,
        RealMatrix Rotor,
        RealMatrix Reflections,
        int ReflectionCount,
        RealMatrix Dense,
        RealMatrix TestIsometry,
        RealMatrix TestSkew,
        RealMatrix TestBasis,
        bool TestBasisStrict,
        RealMatrix TestEuclideanBasis,
        RealMatrix Similarity,
        RealMatrix Orthogonal,
        double Scale,
        double Weight,
        double[] Plucker,
        int PluckerGrade,
        RealVector EuclideanNormal,
        RealVector PlaneU,
        RealVector PlaneV,
        RealMatrix SimpleBivector,
        int Seed,
        int Index,
        int Index2,
        int RandomGrade,
        int RandomReflections);

    /// <summary>
    /// The inputs of one trial in double-double, in one frame, with the frame's metric and the library tolerances: what
    /// the oracle evaluates. Eigen-structures are computed once and cached.
    /// </summary>
    public sealed class Problem
    {
        public required OracleFrame Frame { get; init; }
        public required int Stratum { get; init; }
        public required Float128Matrix U { get; init; }
        public required Float128Matrix V { get; init; }
        public required Float128Matrix Nullish { get; init; }
        public required Float128Matrix Columns { get; init; }
        public required Float128Matrix FrameA { get; init; }
        public required Float128Matrix FrameB { get; init; }
        public required double[] FrameWeights { get; init; }
        public required Float128Matrix SubA { get; init; }
        public required Float128Matrix SubB { get; init; }
        public required double[] SubWeights { get; init; }
        public required Float128Matrix Coefficients { get; init; }
        public required Float128Matrix Generator { get; init; }
        public required Float128Matrix Rotor { get; init; }
        public required Float128Matrix Reflections { get; init; }
        public required int ReflectionCount { get; init; }
        public required Float128Matrix Dense { get; init; }
        public required Float128Matrix TestIsometry { get; init; }
        public required Float128Matrix TestSkew { get; init; }
        public required Float128Matrix TestBasis { get; init; }
        public required bool TestBasisStrict { get; init; }
        public required Float128Matrix TestEuclideanBasis { get; init; }
        public required Float128Matrix Similarity { get; init; }
        public required Float128Matrix Orthogonal { get; init; }
        public required Float128 Scale { get; init; }
        public required Float128 Weight { get; init; }
        public required Float128Matrix Plucker { get; init; }
        public required int PluckerGrade { get; init; }
        public required Float128Matrix EuclideanNormal { get; init; }
        public required Float128Matrix PlaneU { get; init; }
        public required Float128Matrix PlaneV { get; init; }
        public required Float128Matrix SimpleBivector { get; init; }
        public required int Seed { get; init; }
        public required int Index { get; init; }
        public required int Index2 { get; init; }
        public required int RandomGrade { get; init; }
        public required int RandomReflections { get; init; }
        public required SpaceTolerances Tol { get; init; }

        public int N => Frame.Metric.Rows;

        public Float128Matrix M => Frame.Metric;

        public double Mu => Frame.MetricEntryScale;

        private List<EigenTruth>? _eigenReflections;
        private List<EigenTruth>? _eigenDense;
        private List<EigenTruth>? _eigenRotor;

        public List<EigenTruth> EigenReflections => _eigenReflections ??= EigenOracle.Analyze(Reflections);

        public List<EigenTruth> EigenDense => _eigenDense ??= EigenOracle.Analyze(Dense);

        public List<EigenTruth> EigenRotor => _eigenRotor ??= EigenOracle.Analyze(Rotor);
    }

    /// <summary>The library tolerances of the space under test (identical in all contestant representations).</summary>
    public sealed record SpaceTolerances(double Zero, double Geometric, double Equivalence, double Rank, double MetricCheck, int Positive, int Negative);

    // -----------------------------------------------------------------------------------------------------------------
    // Construction
    // -----------------------------------------------------------------------------------------------------------------

    private readonly List<Contestant> _contestants;
    private readonly List<Operation<Input, Problem>> _catalog;
    private readonly SpaceTolerances _tolerances;
    private readonly double[] _canonicalDiagonal;

    public SpacesAccuracyEvaluator(WittQuadraticSpace wittSpace, string spaceName = "", int trials = 200, int seed = 42)
        : base("Spaces", ConfigurationNameOf(wittSpace, spaceName), wittSpace.Dimensions, trials, seed)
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
        int positive = 0, negative = 0;
        for (var i = 0; i < n; i++)
        {
            _canonicalDiagonal[i] = canonicalMetricDouble[i, i];
            if (_canonicalDiagonal[i] > 0.0) positive++;
            if (_canonicalDiagonal[i] < 0.0) negative++;
        }

        var t = WittSpace.Tolerances;
        _tolerances = new SpaceTolerances(t.Zero, t.Geometric, t.Equivalence, t.Rank, WittSpace.MetricCheckTolerance, positive, negative);

        _contestants =
        [
            new Contestant("Witt", "W", WittFrame, WittSpace),
            new Contestant("Sylvester", "S", WittFrame, SylvesterSpace),
            new Contestant("Canonical", "C", CanonicalFrame, CanonicalSpace)
        ];

        // The Euclidean representation carries exactly one metric: the identity in the standard basis. That is also
        // the Witt metric of a positive-definite Witt space, so the Euclidean contestant shares the Witt frame and is
        // scored on exactly the same problems as Witt and Sylvester. For every other signature there is no Euclidean
        // representation of the configuration, and the contestant is skipped.
        if (IsEuclideanSignature)
        {
            EuclideanSpace = EuclideanQuadraticSpace.Euclidean(n, WittSpace.Tolerances);

            var euclideanMetric = Float128Matrix.FromReal(EuclideanSpace.GetMetricWeightedColumnVectors(identity));
            var euclideanDefect = Float128Matrix.RelativeDistance(euclideanMetric, wittMetric);
            if (euclideanDefect > 1e-28)
                Console.WriteLine($"[{ConfigurationName}] warning: the Euclidean metric differs from the Witt metric by " +
                                  $"{euclideanDefect:E3} (relative); this difference is charged to Euclidean's algorithmic error.");

            _contestants.Add(new Contestant("Euclidean", "E", WittFrame, EuclideanSpace));
        }

        _catalog = BuildCatalog();
    }

    public WittQuadraticSpace WittSpace { get; }

    public CanonicalQuadraticSpace CanonicalSpace { get; }

    public SylvesterQuadraticSpace SylvesterSpace { get; }

    /// <summary>The Euclidean representation of the configuration, or null when the metric is not Euclidean.</summary>
    public EuclideanQuadraticSpace? EuclideanSpace { get; }

    public OracleFrame WittFrame { get; }

    public OracleFrame CanonicalFrame { get; }

    private bool HasPositive => _tolerances.Positive > 0;

    private bool IsIndefinite => _tolerances.Positive > 0 && _tolerances.Negative > 0;

    private bool IsEuclideanSignature => _tolerances.Negative == 0;

    protected override IReadOnlyList<Contestant> Contestants => _contestants;

    protected override IReadOnlyList<OracleFrame> HomeFrames => [WittFrame, CanonicalFrame];

    protected override IReadOnlyList<string> Strata { get; } = ["generic", "near-threshold", "wide-range"];

    protected override IReadOnlyList<Operation<Input, Problem>> Catalog => _catalog;

    protected override IEnumerable<Type> CoveredApiTypes => [typeof(QuadraticSpaceBase), typeof(QuadraticSpace<,,,>)];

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
    // Oracle kernels: the library's decisive quantities, evaluated in double-double
    // -----------------------------------------------------------------------------------------------------------------

    private static Float128 NormSq(Float128Matrix metric, Float128Matrix v) => (v.Transpose() * (metric * v))[0, 0];

    private static Float128 Dot(Float128Matrix u, Float128Matrix v) => (u.Transpose() * v)[0, 0];

    private static double EuclideanNorm(Float128Matrix v) => v.Norm;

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
    /// The quantity of GramMatchesMetric(A, sign): max over j ≤ i of |(AᵀMA)_ij − sign·M_ij| / max(|sign·M_ij|,
    /// μ·‖a_i‖·‖a_j‖), compared with MetricCheckTolerance. With metric = I and μ = 1 it is GramMatchesEuclidean.
    /// </summary>
    private static double GramQuantity(Float128Matrix metric, double mu, Float128Matrix a, double sign)
    {
        var gram = a.Transpose() * (metric * a);
        var norms = Enumerable.Range(0, a.Columns).Select(j => EuclideanNorm(a.Column(j))).ToArray();
        var q = 0.0;
        for (var i = 0; i < a.Columns; i++)
        for (var j = 0; j <= i; j++)
        {
            var target = sign * metric[i, j].ToDouble();
            var difference = Float128.Abs(gram[i, j] - sign * metric[i, j]).ToDouble();
            var scale = Math.Max(Math.Abs(target), mu * norms[i] * norms[j]);
            q = Math.Max(q, scale > 0.0 ? difference / scale : difference > 0.0 ? double.PositiveInfinity : 0.0);
        }

        return q;
    }

    /// <summary>
    /// The quantity of CheckColumnGram (pseudo or strict): diagonal |g − 1|/max(1, μ‖b‖²) (strict) or the smaller of
    /// |g|/(μ‖b‖²) and ||g| − 1|/max(1, μ‖b‖²) (pseudo); off-diagonal |g_ij|/(μ‖b_i‖‖b_j‖). Compared with
    /// MetricCheckTolerance.
    /// </summary>
    private static double ColumnGramQuantity(Float128Matrix metric, double mu, Float128Matrix b, bool pseudo)
    {
        var gram = b.Transpose() * (metric * b);
        var norms = Enumerable.Range(0, b.Columns).Select(j => EuclideanNorm(b.Column(j))).ToArray();
        var q = 0.0;
        for (var i = 0; i < b.Columns; i++)
        {
            var g = gram[i, i];
            var sizeSq = mu * norms[i] * norms[i];
            var unit = (Float128.Abs(Float128.Abs(g) - Float128.One).ToDouble()) / Math.Max(1.0, sizeSq);
            double diagonal;
            if (pseudo)
            {
                var nullRatio = sizeSq > 0.0 ? Float128.Abs(g).ToDouble() / sizeSq : 0.0;
                diagonal = Math.Min(nullRatio, unit);
            }
            else
            {
                diagonal = Float128.Abs(g - Float128.One).ToDouble() / Math.Max(1.0, sizeSq);
            }

            q = Math.Max(q, diagonal);

            for (var j = 0; j < i; j++)
            {
                var scale = mu * norms[i] * norms[j];
                var off = Float128.Abs(gram[i, j]).ToDouble();
                q = Math.Max(q, scale > 0.0 ? off / scale : off > 0.0 ? double.PositiveInfinity : 0.0);
            }
        }

        return q;
    }

    /// <summary>IsMetricSkewSymmetric: K = M·L, max over i ≤ j of |K_ij + K_ji| / max|K|, compared with Zero.</summary>
    private static double SkewQuantity(Float128Matrix metric, Float128Matrix l)
    {
        var k = metric * l;
        var scale = k.MaxAbs();
        if (scale == 0.0) return 0.0;

        var q = 0.0;
        for (var j = 0; j < k.Columns; j++)
        for (var i = 0; i <= j; i++)
            q = Math.Max(q, Float128.Abs(k[i, j] + k[j, i]).ToDouble() / scale);
        return q;
    }

    /// <summary>GetSimilarityMapRatio: σ = ⟨AᵀMA, M⟩_F/‖M‖²_F and the residual ‖AᵀMA − σM‖_F.</summary>
    private static (Float128 Sigma, Float128 Residual) SimilarityFit(Float128Matrix metric, Float128Matrix a)
    {
        var g = a.Transpose() * (metric * a);
        var inner = Float128.Zero;
        var metricSq = Float128.Zero;
        for (var j = 0; j < g.Columns; j++)
        for (var i = 0; i < g.Rows; i++)
        {
            inner += g[i, j] * metric[i, j];
            metricSq += metric[i, j] * metric[i, j];
        }

        var sigma = metricSq.IsZero() ? Float128.One : inner / metricSq;
        return (sigma, (g - sigma * metric).FrobeniusNorm());
    }

    /// <summary>IsSimilarityMap: residual / max(|σ|·‖M‖_F, μ·‖A‖²_F), compared with MetricCheckTolerance.</summary>
    private static double SimilarityQuantity(Float128Matrix metric, double mu, Float128Matrix a)
    {
        var (sigma, residual) = SimilarityFit(metric, a);
        var normA = a.Norm;
        var scale = Math.Max(Math.Abs(sigma.ToDouble()) * metric.Norm, mu * normA * normA);
        return scale > 0.0 ? residual.ToDouble() / scale : double.PositiveInfinity;
    }

    /// <summary>EstimateSimilarityScaleSquared: tr(M⁺·AᵀMA)/rank(M) (M is nonsingular here).</summary>
    private static Float128 ScaleSquared(Problem p, Float128Matrix a)
    {
        var product = p.Frame.MetricInverse * (a.Transpose() * (p.M * a));
        var trace = Float128.Zero;
        for (var i = 0; i < p.N; i++)
            trace += product[i, i];
        return trace / new Float128(p.N, 0.0);
    }

    /// <summary>The library's null test (first a size test against Zero², then the ratio test against Equivalence).</summary>
    private DecisionValue NullDecision(Problem p, Float128Matrix v)
    {
        var sizeSq = Dot(v, v).ToDouble();
        var zeroSq = p.Tol.Zero * p.Tol.Zero;
        if (IsEuclideanSignature)
            return new DecisionValue(sizeSq <= zeroSq, sizeSq, zeroSq);

        if (sizeSq <= zeroSq)
            return new DecisionValue(true, sizeSq, zeroSq);

        var ratio = Float128.Abs(NormSq(p.M, v)).ToDouble() / (p.Mu * sizeSq);
        var decision = ratio <= p.Tol.Equivalence;
        // Close to the size threshold the first stage could also decide, which is acceptable when the stages differ.
        var ambiguous = !decision && sizeSq <= 100.0 * zeroSq;
        return new DecisionValue(decision, ratio, p.Tol.Equivalence, ambiguous);
    }

    /// <summary>
    /// Culver's criterion for a real logarithm: every negative real eigenvalue needs an even multiplicity (semisimple);
    /// unresolved or defective negative eigenvalues are ambiguous.
    /// </summary>
    private static (bool Exists, bool Ambiguous) RealLogarithmExists(List<EigenTruth> eigen)
    {
        var (exists, ambiguous) = (true, false);
        foreach (var e in eigen)
        {
            if (e.Lambda.Re.ToDouble() >= 0.0) continue;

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
    /// Truth of a rotor logarithm: the principal logarithm when the rotor has no negative real eigenvalue, otherwise the
    /// exponential residual. With coefficients the generator is converted by C = L·M⁻¹ (and back by L = C·M).
    /// </summary>
    private static OracleValue RotorLogTruth(Problem p, bool coefficients)
    {
        var eigen = p.EigenRotor;
        var (exists, ambiguous) = RealLogarithmExists(eigen);
        if (!exists)
            return new UndefinedValue("no real logarithm (Culver)", ambiguous);

        Float128Matrix? target = null;
        if (!eigen.Any(e => e.IsReal && e.Lambda.Re.High < 0.0))
        {
            var log = Float128Matrix.PrincipalLog(p.Rotor);
            target = coefficients ? log * p.Frame.MetricInverse : log;
        }

        return new LogarithmValue(p.Rotor, target, coefficients ? p.M : null) { DomainAmbiguous = ambiguous };
    }

    /// <summary>The blade of the hyperplane Euclidean-orthogonal to a normal, with weight w·‖normal‖, up to orientation.</summary>
    private static BladeValue EuclideanHyperplane(Float128Matrix normal, Float128 weight)
    {
        var n = normal.Rows;
        var q = normal.Append(Float128Matrix.Identity(n)).Orthonormalize();
        var basis = q.SubColumns(1, n - 1);
        return BladeValue.FromBasis(basis, weight * Float128.Sqrt(Dot(normal, normal)), unoriented: true);
    }

    /// <summary>The 2-blade with coefficient matrix C (simple): Plücker coordinates C_ij, i &lt; j, in ascending mask order.</summary>
    private static BladeValue BladeOfSimpleBivector(Float128Matrix c)
    {
        var n = c.Rows;
        var plucker = OracleKernels.Subsets(n, 2).Select(mask =>
        {
            var idx = OracleKernels.MaskIndices(mask);
            return c[idx[0], idx[1]];
        }).ToArray();
        return new BladeValue(n, 2, plucker);
    }

    private static Float128Matrix OuterProduct(Float128Matrix a, Float128Matrix b) => a * b.Transpose() - b * a.Transpose();

    /// <summary>The number of Plücker coordinates of a k-blade in n dimensions, C(n, k).</summary>
    private static int KVectorCount(int n, int k) => OracleKernels.Subsets(n, k).Count;

    private static Float128Matrix UnitColumns(int n, params int[] indices)
    {
        var result = new Float128Matrix(n, indices.Length);
        for (var j = 0; j < indices.Length; j++)
            result[indices[j], j] = Float128.One;
        return result;
    }

    /// <summary>
    /// True when an eigenvalue is not resolved by the double input: rounding the matrix moves an eigenvalue by about
    /// eps·‖A‖_F (times its eigenvector conditioning), so an eigenvalue whose matching window 1e-6·max(1, |λ|) is
    /// smaller than 100·eps·‖A‖_F cannot be compared against the truth of the rounded matrix. This happens for the
    /// small eigenvalues 1/λ of strongly hyperbolic isometries (products of reflections in near-null normals), whose
    /// rounded determinant is no longer ±1.
    /// </summary>
    private static bool Unresolved(EigenTruth e, double matrixNorm)
        => 100.0 * Eps * matrixNorm > EigenSetValue.MatchTolerance * Math.Max(1.0, e.Lambda.AbsDouble());

    private static EigenSetValue StandardSet(List<EigenTruth> eigen, Float128Matrix matrix)
    {
        var norm = matrix.Norm;
        return new EigenSetValue(eigen.Select(e => new EigenEntry(e.Lambda, e.Standard, e.Ambiguous || Unresolved(e, norm))).ToList());
    }

    private static EigenSetValue GeneralizedSet(List<EigenTruth> eigen, Float128Matrix matrix)
    {
        var norm = matrix.Norm;
        return new EigenSetValue(eigen.Select(e => new EigenEntry(e.Lambda, e.Generalized, e.Ambiguous || Unresolved(e, norm))).ToList());
    }

    /// <summary>The 2-norm condition number σ_max/σ_min of a frame (+∞ when rank deficient).</summary>
    private static double ConditionNumber(Float128Matrix a)
    {
        if (a.Columns == 0) return 1.0;
        var s = a.ToReal().Svd(false).S;
        var smallest = s[Math.Min(a.Rows, a.Columns) - 1];
        return smallest > 0.0 ? s[0] / smallest : double.PositiveInfinity;
    }

    /// <summary>
    /// The library's orthonormalisation rule for Subspace(basis, w, false) with k ≥ 2 columns (thin QR, diagonal of R
    /// significant when it exceeds max(Rank·max diag R, Rank)). True when every diagonal entry is above 100 times
    /// that threshold, so that the library keeps the full grade; false when the input is rank-deficient by the rule
    /// or within a factor 100 of it (outside this benchmark: the library then returns a blade of lower grade).
    /// A single column only has to exceed 100·Zero.
    /// </summary>
    private static bool FullRankByLibraryRule(Problem p, Float128Matrix columns)
    {
        var k = columns.Columns;
        if (k == 0) return true;
        if (k == 1) return columns.Norm > 100.0 * p.Tol.Zero;

        // The diagonal of R from Gram–Schmidt in double-double (the QR diagonal up to sign).
        var diagonal = new double[k];
        var q = new List<Float128Matrix>(k);
        for (var j = 0; j < k; j++)
        {
            var v = columns.Column(j);
            for (var pass = 0; pass < 2; pass++)
                foreach (var qi in q)
                    v -= (qi.Transpose() * v)[0, 0] * qi;

            var norm = v.FrobeniusNorm();
            diagonal[j] = norm.ToDouble();
            if (norm.IsZero()) return false;
            q.Add(v.Map(z => z / norm));
        }

        var threshold = Math.Max(p.Tol.Rank * diagonal.Max(), p.Tol.Rank);
        return diagonal.All(d => d > 100.0 * threshold);
    }

    /// <summary>
    /// Fit residual of an optimal map R for the consistent pair B = R₀·A: the larger of the isometry defect
    /// ‖RᵀMR − M‖_F/(μ·max(1, ‖R‖²_F)) and the fit ‖R·A − B‖_F/‖B‖_F (or the span distance of R·A and B). A rotation
    /// must have a positive determinant.
    /// </summary>
    private static Score MapResidual(Problem p, OracleValue actual, Float128Matrix a, Float128Matrix b, bool proper, bool spanOnly)
    {
        if (actual is not MatrixValue m)
            return new Score(double.PositiveInfinity, $"unexpected output type {actual.GetType().Name}");

        var r = m.Matrix;
        if (r.Rows != p.N || r.Columns != p.N)
            return new Score(double.PositiveInfinity, $"shape {r.Rows}×{r.Columns}");
        if (!r.IsFinite())
            return new Score(double.PositiveInfinity, "non-finite result");
        if (proper && r.Determinant().High < 0.0)
            return new Score(double.PositiveInfinity, "improper (det < 0) where a rotation is required");

        var normR = r.Norm;
        var isometry = (r.Transpose() * (p.M * r) - p.M).Norm / (p.Mu * Math.Max(1.0, normR * normR));
        var image = r * a;
        var fit = spanOnly ? Float128Matrix.SpanDistance(image, b) : (image - b).Norm / Math.Max(b.Norm, 1e-300);
        return new Score(Math.Max(isometry, fit));
    }

    /// <summary>A truth scored by the defect a contestant computed from its own output (+∞ marks a violated property).</summary>
    private static ResidualValue PropertyTruth(string description)
        => new(actual => actual switch
        {
            ScalarValue { Value: var v } when double.IsPositiveInfinity(v.ToDouble()) => new Score(double.PositiveInfinity, "property violated"),
            ScalarValue { Value: var v } => new Score(v.ToDouble()),
            _ => new Score(double.PositiveInfinity, $"unexpected output type {actual.GetType().Name}")
        }, description);

    // -----------------------------------------------------------------------------------------------------------------
    // Problem generation (home frame, doubles; structured inputs are built in double-double and rounded once)
    // -----------------------------------------------------------------------------------------------------------------

    private const double GenericNormRatio = 0.1;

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

    private static double PowerOfTen(Random random, double maxExponent)
        => Math.Pow(10.0, maxExponent * (2.0 * random.NextDouble() - 1.0));

    private static double Weight(Random random) => 0.5 + 1.5 * random.NextDouble();

    private static double Scale(Random random, int stratum)
    {
        var magnitude = stratum == 2 ? PowerOfTen(random, 20.0) : Weight(random);
        return random.Next(2) == 0 ? magnitude : -magnitude;
    }

    /// <summary>
    /// A common scale factor 10^e, e uniform in [−6, maxExponent], for the wide-range stratum. One factor per input
    /// keeps the input's conditioning (a per-column factor makes frames ill-conditioned by up to 10^(2·maxExponent),
    /// which tests rank decisions rather than scale invariance), and the lower bound 10⁻⁶ keeps the inputs well above
    /// the library's absolute thresholds (Zero for vectors, Rank for orthonormalisation), whose own decisions are
    /// tested separately.
    /// </summary>
    private static double WideScale(Random random, double maxExponent)
        => Math.Pow(10.0, -6.0 + (maxExponent + 6.0) * random.NextDouble());

    /// <summary>⟨v, v⟩/‖v‖² in the frame's metric, evaluated in double-double.</summary>
    private static double NormRatio(OracleFrame frame, RealVector vector)
    {
        var v = Float128Matrix.FromVector(vector);
        var e = Dot(v, v);
        return e.IsZero() ? 0.0 : (NormSq(frame.Metric, v) / e).ToDouble();
    }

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

    /// <summary>A null direction a + t·b of an indefinite metric, solved in double-double.</summary>
    private Float128Matrix NullDirection(Random random, OracleFrame frame)
    {
        var a = Float128Matrix.FromVector(GenericNormal(random, frame, +1));
        var b = Float128Matrix.FromVector(GenericNormal(random, frame, -1));
        var qa = NormSq(frame.Metric, a);
        var qb = NormSq(frame.Metric, b);
        var c = (a.Transpose() * (frame.Metric * b))[0, 0];
        var t = (-c + Float128.Sqrt(c * c - qa * qb)) / qb;
        return a + t * b;
    }

    /// <summary>A reflection normal: generic, or near-null (ratio 1e-6 to 1e-3) in the near-threshold stratum.</summary>
    private RealVector Normal(Random random, OracleFrame frame, int stratum)
    {
        if (stratum == 1 && IsIndefinite)
        {
            var x = NullDirection(random, frame);
            var e = Float128Matrix.FromVector(Uniform(random));
            var target = Math.Pow(10.0, -6.0 + 3.0 * random.NextDouble());
            var v = Tune(x, e.Map(z => z * (Float128)(x.Norm / e.Norm)), m => Math.Abs(NormRatio(frame, m.ToRealVector())), target);
            return v.ToRealVector();
        }

        return GenericNormal(random, frame, 0);
    }

    /// <summary>
    /// x₀ + δ·e with δ chosen so that the quantity reaches the target (the quantity is close to linear in δ once δ
    /// dominates the quantity of x₀). Used to place test inputs within a factor 30 of a library threshold.
    /// </summary>
    private static Float128Matrix Tune(Float128Matrix x0, Float128Matrix e, Func<Float128Matrix, double> quantity, double target)
    {
        var delta = target;
        var x = x0 + (Float128)delta * e;
        for (var iteration = 0; iteration < 8; iteration++)
        {
            var value = quantity(x);
            if (!(value > 0.0) || !double.IsFinite(value)) break;
            var ratio = target / value;
            delta *= ratio;
            x = x0 + (Float128)delta * e;
            if (Math.Abs(ratio - 1.0) < 1e-3) break;
        }

        return x;
    }

    /// <summary>A random matrix with the Frobenius norm of the reference, as a perturbation direction.</summary>
    private Float128Matrix Direction(Random random, Float128Matrix reference)
    {
        var e = Float128Matrix.FromReal(UniformMatrix(random, reference.Columns));
        return e.Map(z => z * (Float128)(reference.Norm / e.Norm));
    }

    private static double NearTarget(Random random, double threshold) => threshold * PowerOfTen(random, 1.5);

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

    protected override Input Generate(Random random, OracleFrame home, int stratum)
    {
        var n = Dimensions;
        var m = home.Metric;
        var mu = home.MetricEntryScale;
        var tol = _tolerances;

        // Vectors and generic columns.
        var u = Uniform(random);
        var v = Uniform(random);
        var columns = UniformMatrix(random, Math.Min(n, 3));
        if (stratum == 2)
        {
            var vectorScale = WideScale(random, 60.0);
            u *= vectorScale;
            v *= vectorScale;
            columns *= WideScale(random, 50.0);
        }

        // A vector for the null test: null, near the threshold, or generic.
        Float128Matrix nullish;
        if (IsIndefinite)
        {
            nullish = stratum switch
            {
                0 => random.Next(2) == 0 ? NullDirection(random, home) : Float128Matrix.FromVector(GenericNormal(random, home, 0)),
                1 => TuneNull(random, home),
                _ => (random.Next(2) == 0 ? NullDirection(random, home) : Float128Matrix.FromVector(GenericNormal(random, home, 0)))
                    .Map(z => z * (Float128)PowerOfTen(random, 100.0))
            };
        }
        else
        {
            var g = Float128Matrix.FromVector(Uniform(random));
            var size = stratum switch
            {
                0 => 1.0,
                1 => NearTarget(random, tol.Zero),
                _ => PowerOfTen(random, 100.0)
            };
            nullish = g.Map(z => z * (Float128)(size / g.Norm));
        }

        // A rotor exp(L) of a metric-skew generator L = C·M (small generators in the wide-range stratum).
        var coefficientScale = 1.0 / Math.Sqrt(n) * (stratum == 2 ? Math.Pow(10.0, -8.0 * random.NextDouble()) : 1.0);
        var coefficients = Skew(UniformMatrix(random, n) * coefficientScale);
        var coefficientsDD = Float128Matrix.FromReal(coefficients);
        var generator = coefficientsDD * m;
        var rotor = Float128Matrix.Exp(generator);

        // Frames for the optimal maps: B = R₀·A, exactly consistent before rounding.
        var frameA = UniformMatrix(random, n);
        if (stratum == 2) frameA *= WideScale(random, 50.0);
        var frameB = rotor * Float128Matrix.FromReal(frameA);
        var subGrade = 1 + random.Next(Math.Max(1, n - 1));
        var subA = UniformMatrix(random, subGrade);
        if (stratum == 2) subA *= WideScale(random, 50.0);
        var subB = rotor * Float128Matrix.FromReal(subA);
        var frameWeights = Enumerable.Range(0, n).Select(_ => Weight(random)).ToArray();
        var subWeights = Enumerable.Range(0, subGrade).Select(_ => Weight(random)).ToArray();

        // A product of reflections (an isometry; near-null normals in the near-threshold stratum).
        var reflectionCount = 1 + random.Next(n + 1);
        var normals = new DenseMatrix(n, reflectionCount);
        for (var j = 0; j < reflectionCount; j++)
            normals.SetColumn(j, Normal(random, home, stratum));
        var reflections = Versor(m, Float128Matrix.FromReal(normals), Float128Matrix.Identity(n));

        var dense = Float128Matrix.FromReal(UniformMatrix(random, n));

        // Test matrices for the decisions.
        var testIsometry = stratum switch
        {
            0 => random.Next(2) == 0 ? reflections : dense,
            1 => Tune(reflections, Direction(random, reflections), x => GramQuantity(m, mu, x, +1.0), NearTarget(random, tol.MetricCheck)),
            _ => (Float128)PowerOfTen(random, 20.0) * reflections
        };

        var testSkew = stratum switch
        {
            0 => random.Next(2) == 0 ? generator : dense,
            1 => Tune(generator, Direction(random, generator), x => SkewQuantity(m, x), NearTarget(random, tol.Zero)),
            _ => (Float128)PowerOfTen(random, 100.0) * generator
        };

        // A metric pseudo-orthonormal basis: reflections applied to canonical basis vectors; strict when they are positive.
        var strict = HasPositive && random.Next(2) == 0;
        var candidates = Enumerable.Range(0, n).Where(i => !strict || _canonicalDiagonal[i] > 0.0).ToList();
        var basisGrade = 1 + random.Next(candidates.Count);
        var chosen = candidates.OrderBy(_ => random.Next()).Take(basisGrade).OrderBy(i => i).ToArray();
        var canonicalToHome = CanonicalFrame.TransportTo(home);
        var basisColumns = new Float128Matrix(n, basisGrade);
        for (var j = 0; j < basisGrade; j++)
            for (var i = 0; i < n; i++)
                basisColumns[i, j] = canonicalToHome[i, chosen[j]];
        var testBasis = reflections * basisColumns;
        testBasis = stratum switch
        {
            0 => testBasis,
            1 => Tune(testBasis, Direction(random, testBasis), x => ColumnGramQuantity(m, mu, x, !strict), NearTarget(random, tol.MetricCheck)),
            _ => (Float128)PowerOfTen(random, 20.0) * testBasis
        };

        // Square in half of the trials, so that GramMatchesEuclidean (defined for n × n matrices) is exercised.
        var euclideanGrade = random.Next(2) == 0 ? n : 1 + random.Next(n);
        var euclideanBasis = Float128Matrix.FromReal(Orthonormal(UniformMatrix(random, euclideanGrade)));
        euclideanBasis = stratum switch
        {
            0 => euclideanBasis,
            1 => Tune(euclideanBasis, Direction(random, euclideanBasis), x => ColumnGramQuantity(Float128Matrix.Identity(n), 1.0, x, false),
                NearTarget(random, tol.MetricCheck)),
            _ => (Float128)PowerOfTen(random, 20.0) * euclideanBasis
        };

        var scale = Scale(random, stratum);
        var similarity = stratum == 1
            ? (Float128)scale * Tune(reflections, Direction(random, reflections), x => SimilarityQuantity(m, mu, x), NearTarget(random, tol.MetricCheck))
            : (Float128)scale * reflections;

        // A blade given by its Plücker coordinates.
        var bladeGrade = random.Next(n + 1);
        var weight = Scale(random, 0);
        var bladeBasis = Float128Matrix.FromReal(UniformMatrix(random, bladeGrade));
        var plucker = OracleKernels.PluckerCoordinates(bladeBasis, weight).Select(z => z.ToDouble()).ToArray();

        var euclideanNormal = Uniform(random);
        if (stratum == 2) euclideanNormal *= WideScale(random, 60.0);

        var planeU = Uniform(random);
        var planeV = Uniform(random);
        var simple = OuterProduct(Float128Matrix.FromVector(planeU), Float128Matrix.FromVector(planeV));

        var index = random.Next(n);
        var index2 = (index + 1 + random.Next(n - 1)) % n;

        return new Input(
            Stratum: stratum,
            U: u,
            V: v,
            Nullish: nullish.ToRealVector(),
            Columns: columns,
            FrameA: frameA,
            FrameB: frameB.ToReal(),
            FrameWeights: frameWeights,
            SubA: subA,
            SubB: subB.ToReal(),
            SubWeights: subWeights,
            Coefficients: coefficients,
            Generator: generator.ToReal(),
            Rotor: rotor.ToReal(),
            Reflections: reflections.ToReal(),
            ReflectionCount: reflectionCount,
            Dense: dense.ToReal(),
            TestIsometry: testIsometry.ToReal(),
            TestSkew: testSkew.ToReal(),
            TestBasis: testBasis.ToReal(),
            TestBasisStrict: strict,
            TestEuclideanBasis: euclideanBasis.ToReal(),
            Similarity: similarity.ToReal(),
            Orthogonal: Orthonormal(UniformMatrix(random, n)),
            Scale: scale,
            Weight: weight,
            Plucker: plucker,
            PluckerGrade: bladeGrade,
            EuclideanNormal: euclideanNormal,
            PlaneU: planeU,
            PlaneV: planeV,
            SimpleBivector: Skew(simple.ToReal()),
            Seed: random.Next(),
            Index: index,
            Index2: index2,
            RandomGrade: random.Next(n + 1),
            RandomReflections: 1 + random.Next(n));

        Float128Matrix TuneNull(Random r, OracleFrame frame)
        {
            var x = NullDirection(r, frame);
            var e = Float128Matrix.FromVector(Uniform(r));
            e = e.Map(z => z * (Float128)(x.Norm / e.Norm));
            return Tune(x, e, y => Float128.Abs(NormSq(frame.Metric, y)).ToDouble() / (frame.MetricEntryScale * Dot(y, y).ToDouble()),
                NearTarget(r, tol.Equivalence));
        }
    }

    // -----------------------------------------------------------------------------------------------------------------
    // Conversions between doubles and double-double, transport and perturbation
    // -----------------------------------------------------------------------------------------------------------------

    private static Float128Matrix Column(double[] values)
    {
        var result = new Float128Matrix(values.Length, 1);
        for (var i = 0; i < values.Length; i++)
            result[i, 0] = values[i];
        return result;
    }

    protected override Problem ToProblem(Input x, OracleFrame frame) => new()
    {
        Frame = frame,
        Stratum = x.Stratum,
        U = Float128Matrix.FromVector(x.U),
        V = Float128Matrix.FromVector(x.V),
        Nullish = Float128Matrix.FromVector(x.Nullish),
        Columns = Float128Matrix.FromReal(x.Columns),
        FrameA = Float128Matrix.FromReal(x.FrameA),
        FrameB = Float128Matrix.FromReal(x.FrameB),
        FrameWeights = x.FrameWeights,
        SubA = Float128Matrix.FromReal(x.SubA),
        SubB = Float128Matrix.FromReal(x.SubB),
        SubWeights = x.SubWeights,
        Coefficients = Float128Matrix.FromReal(x.Coefficients),
        Generator = Float128Matrix.FromReal(x.Generator),
        Rotor = Float128Matrix.FromReal(x.Rotor),
        Reflections = Float128Matrix.FromReal(x.Reflections),
        ReflectionCount = x.ReflectionCount,
        Dense = Float128Matrix.FromReal(x.Dense),
        TestIsometry = Float128Matrix.FromReal(x.TestIsometry),
        TestSkew = Float128Matrix.FromReal(x.TestSkew),
        TestBasis = Float128Matrix.FromReal(x.TestBasis),
        TestBasisStrict = x.TestBasisStrict,
        TestEuclideanBasis = Float128Matrix.FromReal(x.TestEuclideanBasis),
        Similarity = Float128Matrix.FromReal(x.Similarity),
        Orthogonal = Float128Matrix.FromReal(x.Orthogonal),
        Scale = x.Scale,
        Weight = x.Weight,
        Plucker = Column(x.Plucker),
        PluckerGrade = x.PluckerGrade,
        EuclideanNormal = Float128Matrix.FromVector(x.EuclideanNormal),
        PlaneU = Float128Matrix.FromVector(x.PlaneU),
        PlaneV = Float128Matrix.FromVector(x.PlaneV),
        SimpleBivector = Float128Matrix.FromReal(x.SimpleBivector),
        Seed = x.Seed,
        Index = x.Index,
        Index2 = x.Index2,
        RandomGrade = x.RandomGrade,
        RandomReflections = x.RandomReflections,
        Tol = _tolerances
    };

    /// <summary>
    /// Maps every input of a problem: vectors and bases by <paramref name="columns"/>, linear maps by
    /// <paramref name="map"/>, skew coefficient matrices by <paramref name="skew"/>, Plücker coordinates by
    /// <paramref name="plucker"/> and scalars by <paramref name="scalar"/>.
    /// </summary>
    private static Problem MapProblem(
        Problem p, OracleFrame frame, Func<Float128Matrix, Float128Matrix> columns, Func<Float128Matrix, Float128Matrix> map,
        Func<Float128Matrix, Float128Matrix> skew, Func<Float128Matrix, Float128Matrix> plucker, Func<Float128, Float128> scalar) => new()
    {
        Frame = frame,
        Stratum = p.Stratum,
        U = columns(p.U),
        V = columns(p.V),
        Nullish = columns(p.Nullish),
        Columns = columns(p.Columns),
        FrameA = columns(p.FrameA),
        FrameB = columns(p.FrameB),
        FrameWeights = p.FrameWeights,
        SubA = columns(p.SubA),
        SubB = columns(p.SubB),
        SubWeights = p.SubWeights,
        Coefficients = skew(p.Coefficients),
        Generator = map(p.Generator),
        Rotor = map(p.Rotor),
        Reflections = map(p.Reflections),
        ReflectionCount = p.ReflectionCount,
        Dense = map(p.Dense),
        TestIsometry = map(p.TestIsometry),
        TestSkew = map(p.TestSkew),
        TestBasis = columns(p.TestBasis),
        TestBasisStrict = p.TestBasisStrict,
        TestEuclideanBasis = columns(p.TestEuclideanBasis),
        Similarity = map(p.Similarity),
        Orthogonal = map(p.Orthogonal),
        Scale = scalar(p.Scale),
        Weight = scalar(p.Weight),
        Plucker = plucker(p.Plucker),
        PluckerGrade = p.PluckerGrade,
        EuclideanNormal = columns(p.EuclideanNormal),
        PlaneU = columns(p.PlaneU),
        PlaneV = columns(p.PlaneV),
        SimpleBivector = skew(p.SimpleBivector),
        Seed = p.Seed,
        Index = p.Index,
        Index2 = p.Index2,
        RandomGrade = p.RandomGrade,
        RandomReflections = p.RandomReflections,
        Tol = p.Tol
    };

    /// <summary>
    /// Vectors and bases transport by T·X, linear maps and bivector coefficients by T·X·Tᵀ (T is orthogonal), Plücker
    /// coordinates by the compound matrix of T. Index-defined data (Index, the random seed) is not transported: it
    /// addresses each representation's own coordinates.
    /// </summary>
    protected override Problem Transport(Problem p, OracleFrame from, OracleFrame to)
    {
        var t = from.TransportTo(to);
        var tt = t.Transpose();
        var compound = OracleKernels.Compound(t, p.PluckerGrade);
        return MapProblem(p, to, x => t * x, x => t * x * tt, x => t * x * tt, x => compound * x, s => s);
    }

    protected override Input Round(Problem p) => new(
        p.Stratum,
        p.U.ToRealVector(), p.V.ToRealVector(), p.Nullish.ToRealVector(),
        p.Columns.ToReal(), p.FrameA.ToReal(), p.FrameB.ToReal(), p.FrameWeights,
        p.SubA.ToReal(), p.SubB.ToReal(), p.SubWeights,
        Skew(p.Coefficients.ToReal()), p.Generator.ToReal(), p.Rotor.ToReal(),
        p.Reflections.ToReal(), p.ReflectionCount, p.Dense.ToReal(),
        p.TestIsometry.ToReal(), p.TestSkew.ToReal(), p.TestBasis.ToReal(), p.TestBasisStrict,
        p.TestEuclideanBasis.ToReal(), p.Similarity.ToReal(), p.Orthogonal.ToReal(),
        p.Scale.ToDouble(), p.Weight.ToDouble(),
        p.Plucker.ToReal().Column(0).ToArray(), p.PluckerGrade,
        p.EuclideanNormal.ToRealVector(), p.PlaneU.ToRealVector(), p.PlaneV.ToRealVector(),
        Skew(p.SimpleBivector.ToReal()),
        p.Seed, p.Index, p.Index2, p.RandomGrade, p.RandomReflections);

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

        return MapProblem(p, p.Frame, Entries, Entries, SkewPerturbation, Entries, s => s * Factor());
    }

    // -----------------------------------------------------------------------------------------------------------------
    // Invocation helpers (dynamic dispatch, so one descriptor drives all contestant space types)
    // -----------------------------------------------------------------------------------------------------------------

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

    private Float128Matrix BasisOf(QuadraticSubspaceBase subspace)
        => subspace.SubspaceDimensions == 0 ? new Float128Matrix(Dimensions, 0) : Float128Matrix.FromReal(subspace.GetBasisMatrix());

    private OracleValue Blade(object subspace)
    {
        var s = (QuadraticSubspaceBase)subspace;
        return BladeValue.FromBasis(BasisOf(s), s.Weight);
    }

    private OracleValue UnorientedBlade(object subspace)
    {
        var s = (QuadraticSubspaceBase)subspace;
        return BladeValue.FromBasis(BasisOf(s), s.Weight, unoriented: true);
    }

    private OracleValue BladeList(object subspaces)
        => new BladeListValue(((IEnumerable)subspaces).Cast<QuadraticSubspaceBase>()
            .Select(s => BladeValue.FromBasis(BasisOf(s), s.Weight, unoriented: true)).ToList());

    private OracleValue Span(object matrix)
        => new SpanValue(Float128Matrix.FromReal((RealMatrix)matrix), false);

    private static OracleValue Bivector(object bivector) => Mat(((QuadraticBivectorBase)bivector).CoefficientsMatrix);

    /// <summary>The similarity map s·R₀⋯R_{k−1} of a similitude, evaluated in double-double in the contestant's frame.</summary>
    private static OracleValue SimilitudeMap(Contestant k, object similitude)
    {
        var s = (QuadraticSimilitudeBase)similitude;
        var normals = Float128Matrix.FromReal(s.GetReflectionVectorsMatrix());
        var n = k.Frame.Metric.Rows;
        return new MatrixValue((Float128)s.ScalingFactor * Versor(k.Frame.Metric, normals, Float128Matrix.Identity(n)));
    }

    private OracleValue EigenDictionary(object dictionary)
    {
        var entries = new List<EigenEntry>();
        foreach (DictionaryEntry entry in (IDictionary)dictionary)
            entries.Add(new EigenEntry(Float128Complex.FromComplex((Complex)entry.Key), BasisOf((QuadraticSubspaceBase)entry.Value!), false));
        return new EigenSetValue(entries);
    }

    /// <summary>The defect of a random subspace: +∞ for a wrong grade, else ‖QᵀQ − I‖_F of its stored basis (in eps units).</summary>
    private OracleValue SubspaceDraw(object subspace, int grade)
    {
        var s = (QuadraticSubspaceBase)subspace;
        if (s.SubspaceDimensions != grade || !double.IsFinite(s.Weight))
            return new ScalarValue(double.PositiveInfinity);

        var q = BasisOf(s);
        return new ScalarValue((q.Transpose() * q - Float128Matrix.Identity(grade)).Norm);
    }

    /// <summary>The isometry defect ‖QᵀMQ − M‖_F/(μ·max(1, ‖Q‖²_F)) of a matrix in the contestant's frame.</summary>
    private static double IsometryDefect(Contestant k, Float128Matrix q)
    {
        var m = k.Frame.Metric;
        var norm = q.Norm;
        return (q.Transpose() * (m * q) - m).Norm / (k.Frame.MetricEntryScale * Math.Max(1.0, norm * norm));
    }

    /// <summary>The subspace builders' input shapes: double[,] by rows and by columns.</summary>
    private static double[,] ToArray2D(RealMatrix m, bool rows)
        => rows ? m.Transpose().ToArray() : m.ToArray();

    private Dictionary<IndexSet, double> PluckerTerms(double[] plucker, int grade)
    {
        var terms = new Dictionary<IndexSet, double>();
        var masks = OracleKernels.Subsets(Dimensions, grade);
        for (var i = 0; i < masks.Count; i++)
            terms[IndexSet.CreateFromUInt64Pattern(masks[i])] = plucker[i];
        return terms;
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

        Float128Matrix Diagonal(Float128Matrix m)
        {
            var d = new Float128Matrix(m.Rows, 1);
            for (var i = 0; i < m.Rows; i++)
                d[i, 0] = m[i, i];
            return d;
        }

        bool IsDiagonalMetric(Float128Matrix m)
        {
            for (var j = 0; j < m.Columns; j++)
            for (var i = 0; i < m.Rows; i++)
                if (i != j && !m[i, j].IsZero())
                    return false;
            return true;
        }

        // ---- Metric data ---------------------------------------------------------------------------------------------

        Add("Metric data", "GetMetricMatrix", ["GetMetricMatrix"],
            (k, _) => Mat(k.Space.GetMetricMatrix()),
            p => new MatrixValue(p.M));

        Add("Metric data", "GetMetricMatrixInverse", ["GetMetricMatrixInverse"],
            (k, _) => Mat(k.Space.GetMetricMatrixInverse()),
            p => new MatrixValue(p.Frame.MetricInverse));

        Add("Metric data", "GetMetricMatrixDiagonal", ["GetMetricMatrixDiagonal"],
            (k, _) => Vec(k.Space.GetMetricMatrixDiagonal()),
            p => new MatrixValue(Diagonal(p.M)));

        Add("Metric data", "MetricMatrixItem and MetricMatrixDiagonalItem", ["MetricMatrixItem", "MetricMatrixDiagonalItem"],
            (k, _) =>
            {
                var result = new Float128Matrix(n, n + 1);
                for (var j = 0; j < n; j++)
                {
                    for (var i = 0; i < n; i++)
                        result[i, j] = (double)k.Space.MetricMatrixItem(i, j);
                    result[j, n] = (double)k.Space.MetricMatrixDiagonalItem(j);
                }

                return new MatrixValue(result);
            },
            p => new MatrixValue(p.M.Append(Diagonal(p.M))));

        Add("Metric data", "Entry scale, rank, validity and dimensions",
            ["MetricEntryScale", "MetricRank", "IsValid", "Dimensions", "BaseGrassmannSpace"],
            (k, _) => Flags(k.Space.MetricEntryScale, k.Space.MetricRank, k.Space.IsValid(), k.Space.Dimensions,
                k.Space.BaseGrassmannSpace.Dimensions),
            p => Flags(p.Mu, p.N, true, p.N, p.N),
            OperationKind.Consistency);

        Add("Metric data", "Tolerances and MetricCheckTolerance", ["Tolerances", "MetricCheckTolerance"],
            (k, _) =>
            {
                var t = k.Space.Tolerances;
                return Flags((double)t.Zero, (double)t.Geometric, (double)t.Equivalence, (double)t.Rank,
                    (double)k.Space.MetricCheckTolerance);
            },
            p => Flags(p.Tol.Zero, p.Tol.Geometric, p.Tol.Equivalence, p.Tol.Rank, p.Tol.MetricCheck),
            OperationKind.Consistency);

        Add("Metric data", "InversePseudoscalarWeight", ["InversePseudoscalarWeight"],
            (k, _) => Num(k.Space.InversePseudoscalarWeight()),
            p =>
            {
                // 1/det(M), negated when reversion negates the grade-n pseudoscalar (n mod 4 ∈ {2, 3}).
                var weight = Float128.One / p.M.Determinant();
                return new ScalarValue(p.N % 4 is 2 or 3 ? -weight : weight);
            });

        Add("Metric data", "MetricMatrixDeterminant", ["MetricMatrixDeterminant"],
            (k, _) =>
            {
                // DeterminantData: sign and log|det|, rebuilt as a value (|det M| = 1 for the configured metrics).
                var d = k.Space.MetricMatrixDeterminant;
                bool isZero = d.Sign.IsZero;
                bool isPositive = d.Sign.IsPositive;
                double logAbs = d.LogOfAbs;
                return new ScalarValue(isZero ? 0.0 : (isPositive ? 1.0 : -1.0) * Math.Exp(logAbs));
            },
            p => new ScalarValue(p.M.Determinant()));

        Add("Metric data", "MetricMatrixDeterminant (inverse value)", ["MetricMatrixDeterminant"],
            (k, _) => Num(k.Space.MetricMatrixDeterminant.ValueInverse),
            p => new ScalarValue(Float128.One / p.M.Determinant()));

        // Signature flags are basis independent: the truth follows from the signature (p, q) of the non-degenerate metric.
        // IsMinkowski is not among them: the library defines it on the metric matrix in the user's coordinates.
        Add("Metric data", "Signature flags",
            ["IsDegenerate", "IsPositiveDefinite", "IsNegativeDefinite", "IsDefinite", "IsEuclidean", "IsNonEuclidean",
             "IsGalilean", "IsPseudoEuclidean"],
            (k, _) => Flags(k.Space.IsDegenerate, k.Space.IsPositiveDefinite, k.Space.IsNegativeDefinite, k.Space.IsDefinite,
                k.Space.IsEuclidean, k.Space.IsNonEuclidean, k.Space.IsGalilean, k.Space.IsPseudoEuclidean),
            p =>
            {
                var (positive, negative) = (p.Tol.Positive, p.Tol.Negative);
                return Flags(false, negative == 0, positive == 0, negative == 0 || positive == 0, negative == 0, negative > 0,
                    false, true);
            },
            OperationKind.Consistency);

        // Representation flags describe the metric matrix in the contestant's own coordinates.
        Add("Metric data", "Representation flags", ["IsDiagonal", "IsNonDiagonal", "IsNonEuclideanDiagonal", "IsMinkowski"],
            (k, _) => Flags(k.Space.IsDiagonal, k.Space.IsNonDiagonal, k.Space.IsNonEuclideanDiagonal, k.Space.IsMinkowski),
            p =>
            {
                var diagonal = IsDiagonalMetric(p.M);
                var minkowski = diagonal && p.N > 0 && p.M[p.N - 1, p.N - 1].ToDouble() == -1.0 &&
                                Enumerable.Range(0, p.N - 1).All(i => p.M[i, i].ToDouble() == 1.0);
                return Flags(diagonal, !diagonal, diagonal && p.Tol.Negative > 0, minkowski);
            },
            OperationKind.Consistency);

        Add("Metric data", "Representation tags (evaluated only)", ["MetricMatrixKind", "IsCanonical"],
            (k, _) =>
            {
                // Representation tags differ by design; they are read so that a throwing getter is reported.
                var a = (object)k.Space.MetricMatrixKind;
                var b = (bool)k.Space.IsCanonical;
                return Flags(true, true);
            },
            _ => Flags(true, true),
            OperationKind.Consistency);

        Add("Metric data", "IsSameMetric (itself)", ["IsSameMetric"],
            (k, _) => Flags(k.Space.IsSameMetric(k.Space)),
            _ => Flags(true),
            OperationKind.Consistency);

        OracleValue SylvesterSpectrum(object sylvester)
        {
            RealMatrix metric = ((dynamic)sylvester).GetMetricMatrix();
            var values = metric.Evd(Symmetricity.Symmetric).EigenValues.Select(z => z.Real).OrderBy(z => z).ToArray();
            return new MatrixValue(Column(values));
        }

        OracleValue CanonicalSpectrum() => new MatrixValue(Column(_canonicalDiagonal.OrderBy(z => z).ToArray()));

        Add("Metric data", "ToSylvesterSpace (metric spectrum)", ["ToSylvesterSpace"],
            (k, _) => SylvesterSpectrum(k.Space.ToSylvesterSpace()),
            _ => CanonicalSpectrum());

        Add("Metric data", "ToSylvesterSpace (orthogonal frame, metric spectrum)", ["ToSylvesterSpace"],
            (k, x) => SylvesterSpectrum(k.Space.ToSylvesterSpace(x.Orthogonal)),
            _ => CanonicalSpectrum());

        // ---- Kernels -----------------------------------------------------------------------------------------------------

        Add("Kernels", "InnerProduct", ["InnerProduct"],
            (k, x) => Num(k.Space.InnerProduct(x.U, x.V)),
            p => new ScalarValue(Dot(p.U, p.M * p.V), p.Mu * p.U.Norm * p.V.Norm));

        Add("Kernels", "NormSquared", ["NormSquared"],
            (k, x) => Num(k.Space.NormSquared(x.U)),
            p => new ScalarValue(NormSq(p.M, p.U), p.Mu * p.U.Norm * p.U.Norm));

        Add("Kernels", "NormSquared (null-test vector)", ["NormSquared"],
            (k, x) => Num(k.Space.NormSquared(x.Nullish)),
            p => new ScalarValue(NormSq(p.M, p.Nullish), p.Mu * p.Nullish.Norm * p.Nullish.Norm));

        Add("Kernels", "DistanceSquared", ["DistanceSquared"],
            (k, x) => Num(k.Space.DistanceSquared(x.U, x.V)),
            p =>
            {
                var d = p.U - p.V;
                return new ScalarValue(NormSq(p.M, d), p.Mu * d.Norm * d.Norm);
            });

        Add("Kernels", "Norm", ["Norm"],
            (k, x) => Num(k.Space.Norm(x.U)),
            p => new ScalarValue(Float128.Sqrt(Float128.Abs(NormSq(p.M, p.U)))));

        Add("Kernels", "Distance", ["Distance"],
            (k, x) => Num(k.Space.Distance(x.U, x.V)),
            p => new ScalarValue(Float128.Sqrt(Float128.Abs(NormSq(p.M, p.U - p.V)))));

        Add("Kernels", "GetMetricWeightedVector", ["GetMetricWeightedVector"],
            (k, x) => Vec(k.Space.GetMetricWeightedVector(x.U)),
            p => new MatrixValue(p.M * p.U, p.Mu * p.U.Norm));

        Add("Kernels", "GetMetricWeightedColumnVectors", ["GetMetricWeightedColumnVectors"],
            (k, x) => Mat(k.Space.GetMetricWeightedColumnVectors(x.Columns)),
            p => new MatrixValue(p.M * p.Columns, p.Mu * p.Columns.Norm));

        Add("Kernels", "GetMetricGramMatrix", ["GetMetricGramMatrix"],
            (k, x) => Mat(k.Space.GetMetricGramMatrix(x.Columns)),
            p => new MatrixValue(p.Columns.Transpose() * (p.M * p.Columns), p.Mu * p.Columns.Norm * p.Columns.Norm));

        // ---- Bases and frames ------------------------------------------------------------------------------------------

        Add("Bases", "BasisVector", ["BasisVector"],
            (k, x) => new StorageValue(((RealVector)k.Space.BasisVector(x.Index)).ToArray()),
            p => new StorageValue(UnitColumns(p.N, p.Index).ToReal().ToColumnMajorArray()),
            OperationKind.Consistency);

        Add("Bases", "BasisColumnVectors (pair and list)", ["BasisColumnVectors"],
            (k, x) => new StorageValue(((RealMatrix)k.Space.BasisColumnVectors(x.Index, x.Index2)).ToColumnMajorArray()
                .Concat(((RealMatrix)k.Space.BasisColumnVectors(new[] { x.Index2, x.Index })).ToColumnMajorArray()).ToArray()),
            p => new StorageValue(UnitColumns(p.N, p.Index, p.Index2).ToReal().ToColumnMajorArray()
                .Concat(UnitColumns(p.N, p.Index2, p.Index).ToReal().ToColumnMajorArray()).ToArray()),
            OperationKind.Consistency);

        OracleValue? ReciprocalTruth(Problem p, Float128Matrix frame)
        {
            var gram = frame.Transpose() * (p.M * frame);
            var singular = gram.ToReal().Svd(false).S;
            var ratio = singular[0] > 0.0 ? singular[singular.Count - 1] / singular[0] : 0.0;
            if (!(ratio > 100.0 * p.Tol.Rank))
                return null; // The library's pseudo-inverse would truncate: outside this benchmark.

            return new MatrixValue(gram.Solve(frame.Transpose()).Transpose());
        }

        Add("Bases", "GetReciprocalFrame (square frame)", ["GetReciprocalFrame"],
            (k, x) => Mat(k.Space.GetReciprocalFrame(x.FrameA)),
            p => ReciprocalTruth(p, p.FrameA));

        Add("Bases", "GetReciprocalFrame (columns)", ["GetReciprocalFrame"],
            (k, x) => Mat(k.Space.GetReciprocalFrame(x.Columns)),
            p => ReciprocalTruth(p, p.Columns));

        Add("Bases", "ConcatenateBases", ["ConcatenateBases"],
            (k, x) => Span(k.Space.ConcatenateBases(new QuadraticSubspaceBase[] { k.Space.Vector(x.U, 1.0), k.Space.Vector(x.V, 1.0) })),
            p =>
            {
                // Vector(v) gives the zero vector subspace (no basis column) when ‖v‖ ≤ Zero; abstain near that threshold.
                var parts = new List<Float128Matrix>();
                foreach (var v in new[] { p.U, p.V })
                {
                    var norm = v.Norm;
                    if (norm >= 1e-2 * p.Tol.Zero && norm <= 1e2 * p.Tol.Zero) return null;
                    if (norm > p.Tol.Zero) parts.Add(v);
                }

                var basis = parts.Aggregate(new Float128Matrix(p.N, 0), (all, v) => all.Append(v));
                return new SpanValue(basis, false);
            });

        // ---- Decisions ---------------------------------------------------------------------------------------------------

        Add("Decisions", "IsNullVector", ["IsNullVector"],
            (k, x) => Decision(k.Space.IsNullVector(x.Nullish)),
            p => NullDecision(p, p.Nullish),
            OperationKind.Decision);

        DecisionValue GramDecision(Problem p, Float128Matrix a, double sign, bool euclidean = false)
        {
            var q = euclidean
                ? GramQuantity(Float128Matrix.Identity(p.N), 1.0, a, sign)
                : GramQuantity(p.M, p.Mu, a, sign);
            return new DecisionValue(q <= p.Tol.MetricCheck, q, p.Tol.MetricCheck);
        }

        Add("Decisions", "IsMetricIsometry", ["IsMetricIsometry"],
            (k, x) => Decision(k.Space.IsMetricIsometry(x.TestIsometry)),
            p => GramDecision(p, p.TestIsometry, +1.0),
            OperationKind.Decision);

        Add("Decisions", "IsIsometryMap", ["IsIsometryMap"],
            (k, x) => Decision(k.Space.IsIsometryMap(x.TestIsometry)),
            p => GramDecision(p, p.TestIsometry, +1.0),
            OperationKind.Decision);

        Add("Decisions", "IsAntiIsometryMap", ["IsAntiIsometryMap"],
            (k, x) => Decision(k.Space.IsAntiIsometryMap(x.TestIsometry)),
            p => GramDecision(p, p.TestIsometry, -1.0),
            OperationKind.Decision);

        // GramMatchesEuclidean is defined for n × n matrices only.
        Add("Decisions", "GramMatchesEuclidean", ["GramMatchesEuclidean"],
            (k, x) => Decision(k.Space.GramMatchesEuclidean(x.TestEuclideanBasis, 1.0)),
            p => p.TestEuclideanBasis.Columns == p.N ? GramDecision(p, p.TestEuclideanBasis, +1.0, euclidean: true) : null,
            OperationKind.Decision);

        Add("Decisions", "GramMatchesEuclidean (anti-isometry test)", ["GramMatchesEuclidean"],
            (k, x) => Decision(k.Space.GramMatchesEuclidean(x.TestEuclideanBasis, -1.0)),
            p => p.TestEuclideanBasis.Columns == p.N ? GramDecision(p, p.TestEuclideanBasis, -1.0, euclidean: true) : null,
            OperationKind.Decision);

        DecisionValue ColumnDecision(Problem p, Float128Matrix b, bool pseudo, bool euclidean)
        {
            var q = euclidean
                ? ColumnGramQuantity(Float128Matrix.Identity(p.N), 1.0, b, pseudo)
                : ColumnGramQuantity(p.M, p.Mu, b, pseudo);
            return new DecisionValue(q <= p.Tol.MetricCheck, q, p.Tol.MetricCheck);
        }

        Add("Decisions", "CheckColumnEuclideanGram (strict)", ["CheckColumnEuclideanGram"],
            (k, x) => Decision(k.Space.CheckColumnEuclideanGram(x.TestEuclideanBasis, false)),
            p => ColumnDecision(p, p.TestEuclideanBasis, false, true),
            OperationKind.Decision);

        Add("Decisions", "CheckColumnEuclideanGram (pseudo)", ["CheckColumnEuclideanGram"],
            (k, x) => Decision(k.Space.CheckColumnEuclideanGram(x.TestEuclideanBasis, true)),
            p => ColumnDecision(p, p.TestEuclideanBasis, true, true),
            OperationKind.Decision);

        Add("Decisions", "IsMetricOrthonormal", ["IsMetricOrthonormal"],
            (k, x) => Decision(k.Space.IsMetricOrthonormal(x.TestBasis)),
            p => ColumnDecision(p, p.TestBasis, false, false),
            OperationKind.Decision);

        Add("Decisions", "IsMetricPseudoOrthonormal", ["IsMetricPseudoOrthonormal"],
            (k, x) => Decision(k.Space.IsMetricPseudoOrthonormal(x.TestBasis)),
            p => ColumnDecision(p, p.TestBasis, true, false),
            OperationKind.Decision);

        Add("Decisions", "IsMetricSkewSymmetric", ["IsMetricSkewSymmetric"],
            (k, x) => Decision(k.Space.IsMetricSkewSymmetric(x.TestSkew)),
            p =>
            {
                var q = SkewQuantity(p.M, p.TestSkew);
                return new DecisionValue(q <= p.Tol.Zero, q, p.Tol.Zero);
            },
            OperationKind.Decision);

        Add("Decisions", "IsSimilarityMap", ["IsSimilarityMap"],
            (k, x) =>
            {
                double sigma = 0.0;
                return Decision(k.Space.IsSimilarityMap(x.Similarity, out sigma));
            },
            p =>
            {
                var q = SimilarityQuantity(p.M, p.Mu, p.Similarity);
                return new DecisionValue(q <= p.Tol.MetricCheck, q, p.Tol.MetricCheck);
            },
            OperationKind.Decision);

        Add("Decisions", "IsBivectorExp (rotor exp(L))", ["IsBivectorExp"],
            (k, x) => Decision(k.Space.IsBivectorExp(x.Rotor)),
            p => GramDecision(p, p.Rotor, +1.0),
            OperationKind.Decision);

        Add("Decisions", "IsBivectorExp (odd reflection product)", ["IsBivectorExp"],
            (k, x) => Decision(k.Space.IsBivectorExp(x.Reflections)),
            p => p.ReflectionCount % 2 == 1 && p.Stratum != 1
                ? new DecisionValue(false, double.PositiveInfinity, 0.0)
                : null,
            OperationKind.Decision);

        Add("Decisions", "IsBivectorExp (dense map)", ["IsBivectorExp"],
            (k, x) => Decision(k.Space.IsBivectorExp(x.Dense)),
            p => GramDecision(p, p.Dense, +1.0),
            OperationKind.Decision);

        // ---- Similarity fits -----------------------------------------------------------------------------------------------

        Add("Similarity", "GetSimilarityMapRatio (residual)", ["GetSimilarityMapRatio"],
            (k, x) =>
            {
                double sigma = 0.0;
                return Num(k.Space.GetSimilarityMapRatio(x.Similarity, out sigma));
            },
            p =>
            {
                var normA = p.Similarity.Norm;
                return new ScalarValue(SimilarityFit(p.M, p.Similarity).Residual, p.Mu * normA * normA);
            });

        Add("Similarity", "GetSimilarityMapRatio (σ)", ["GetSimilarityMapRatio"],
            (k, x) =>
            {
                double sigma = 0.0;
                k.Space.GetSimilarityMapRatio(x.Similarity, out sigma);
                return new ScalarValue(sigma);
            },
            p => new ScalarValue(SimilarityFit(p.M, p.Similarity).Sigma));

        (Float128 Sigma, Float128 Residual) EuclideanFit(Float128Matrix a)
        {
            var g = a.Transpose() * a;
            var sigma = a.FrobeniusNormSquared() / new Float128(a.Columns, 0.0);
            return (sigma, (g - sigma * Float128Matrix.Identity(a.Columns)).FrobeniusNorm());
        }

        Add("Similarity", "GetEuclideanSimilarityMapRatio (residual)", ["GetEuclideanSimilarityMapRatio"],
            (k, x) =>
            {
                double sigma = 0.0;
                return Num(k.Space.GetEuclideanSimilarityMapRatio(x.Similarity, out sigma));
            },
            p =>
            {
                var normA = p.Similarity.Norm;
                return new ScalarValue(EuclideanFit(p.Similarity).Residual, normA * normA);
            });

        Add("Similarity", "GetEuclideanSimilarityMapRatio (σ)", ["GetEuclideanSimilarityMapRatio"],
            (k, x) =>
            {
                double sigma = 0.0;
                k.Space.GetEuclideanSimilarityMapRatio(x.Similarity, out sigma);
                return new ScalarValue(sigma);
            },
            p => new ScalarValue(EuclideanFit(p.Similarity).Sigma));

        Add("Similarity", "EstimateSimilarityScaleSquared (similarity)", ["EstimateSimilarityScaleSquared"],
            (k, x) => Num(k.Space.EstimateSimilarityScaleSquared(x.Similarity)),
            p => new ScalarValue(ScaleSquared(p, p.Similarity)));

        Add("Similarity", "EstimateSimilarityScaleSquared (dense map)", ["EstimateSimilarityScaleSquared"],
            (k, x) => Num(k.Space.EstimateSimilarityScaleSquared(x.Dense)),
            p =>
            {
                var normA = p.Dense.Norm;
                return new ScalarValue(ScaleSquared(p, p.Dense), p.Mu * normA * normA / p.N);
            });

        OracleValue ScaleTruth(Problem p, Float128Matrix a)
        {
            var s2 = ScaleSquared(p, a);
            if (s2.High > 0.0)
                return new ScalarValue(Float128.Sqrt(s2));

            return new ResidualValue(actual => actual is ScalarValue { Value: var v } && double.IsNaN(v.ToDouble())
                ? new Score(0.0)
                : new Score(double.PositiveInfinity, "expected NaN (s² ≤ 0)"), "NaN (s² ≤ 0)");
        }

        Add("Similarity", "EstimateSimilarityScale (similarity)", ["EstimateSimilarityScale"],
            (k, x) => Num(k.Space.EstimateSimilarityScale(x.Similarity)),
            p => ScaleTruth(p, p.Similarity));

        Add("Similarity", "EstimateSimilarityScale (dense map)", ["EstimateSimilarityScale"],
            (k, x) => Num(k.Space.EstimateSimilarityScale(x.Dense)),
            p => ScaleTruth(p, p.Dense));

        // ---- Optimal maps (fit residual and isometry defect for a consistent pair B = R₀·A) ---------------------------

        // The fit is as well conditioned as the source frame: rounding the frames moves the optimal map by about
        // eps·cond(A), so the residual is normalised by κ = cond(A).
        OracleValue MapTruth(Problem p, Float128Matrix a, Float128Matrix b, bool proper, bool spanOnly, string what)
            => new ResidualValue(actual => MapResidual(p, actual, a, b, proper, spanOnly), what, ConditionNumber(a));

        Add("Optimal maps", "GetOptimalFrameRotationMatrix", ["GetOptimalFrameRotationMatrix"],
            (k, x) => Mat(k.Space.GetOptimalFrameRotationMatrix(x.FrameA, x.FrameB, null)),
            p => MapTruth(p, p.FrameA, p.FrameB, true, false, "rotation fit"));

        Add("Optimal maps", "GetOptimalFrameRotationMatrix (weighted)", ["GetOptimalFrameRotationMatrix"],
            (k, x) => Mat(k.Space.GetOptimalFrameRotationMatrix(x.FrameA, x.FrameB, x.FrameWeights)),
            p => MapTruth(p, p.FrameA, p.FrameB, true, false, "weighted rotation fit"));

        Add("Optimal maps", "GetOptimalFrameIsometryMatrix", ["GetOptimalFrameIsometryMatrix"],
            (k, x) => Mat(k.Space.GetOptimalFrameIsometryMatrix(x.FrameA, x.FrameB, null)),
            p => MapTruth(p, p.FrameA, p.FrameB, false, false, "isometry fit"));

        Add("Optimal maps", "GetOptimalFrameIsometryMatrix (weighted)", ["GetOptimalFrameIsometryMatrix"],
            (k, x) => Mat(k.Space.GetOptimalFrameIsometryMatrix(x.FrameA, x.FrameB, x.FrameWeights)),
            p => MapTruth(p, p.FrameA, p.FrameB, false, false, "weighted isometry fit"));

        Add("Optimal maps", "GetOptimalSubspaceRotationMatrix", ["GetOptimalSubspaceRotationMatrix"],
            (k, x) => Mat(k.Space.GetOptimalSubspaceRotationMatrix(x.SubA, x.SubB, null)),
            p => MapTruth(p, p.SubA, p.SubB, true, true, "subspace rotation fit"));

        Add("Optimal maps", "GetOptimalSubspaceRotationMatrix (weighted)", ["GetOptimalSubspaceRotationMatrix"],
            (k, x) => Mat(k.Space.GetOptimalSubspaceRotationMatrix(x.SubA, x.SubB, x.SubWeights)),
            p => MapTruth(p, p.SubA, p.SubB, true, true, "weighted subspace rotation fit"));

        Add("Optimal maps", "GetOptimalFrameRotationMatrixViaNewton", ["GetOptimalFrameRotationMatrixViaNewton"],
            (k, x) => Mat(k.Space.GetOptimalFrameRotationMatrixViaNewton(x.FrameA, x.FrameB)),
            p => MapTruth(p, p.FrameA, p.FrameB, true, false, "Newton rotation fit"));

        Add("Optimal maps", "GetOptimalFrameIsometryMatrixViaNewton", ["GetOptimalFrameIsometryMatrixViaNewton"],
            (k, x) => Mat(k.Space.GetOptimalFrameIsometryMatrixViaNewton(x.FrameA, x.FrameB)),
            p => MapTruth(p, p.FrameA, p.FrameB, false, false, "Newton isometry fit"));

        // AlignBases aligns orthonormal frames (the Euclidean branch is AlignOrthonormalFrame), so it is given the
        // Euclidean-orthonormal frame Q and the target R₀·Q, formed in double exactly as the contestant receives it.
        Float128Matrix AlignTarget(Problem p) => Float128Matrix.FromReal(p.Rotor.ToReal() * p.Orthogonal.ToReal());

        Add("Optimal maps", "AlignBases", ["AlignBases"],
            (k, x) =>
            {
                var result = k.Space.AlignBases(x.Orthogonal, x.Rotor * x.Orthogonal);
                RealMatrix aligned = result.Item1;
                RealMatrix map = result.Item2;
                if (map.RowCount != n || map.ColumnCount != n || aligned.RowCount != n || aligned.ColumnCount != n)
                    return new TextValue($"aligned basis {aligned.RowCount}×{aligned.ColumnCount}, map {map.RowCount}×{map.ColumnCount}");
                return new MatrixValue(Float128Matrix.FromReal(map).Append(Float128Matrix.FromReal(aligned)));
            },
            p =>
            {
                var target = AlignTarget(p);
                return new ResidualValue(actual =>
                {
                    if (actual is TextValue t)
                        return new Score(double.PositiveInfinity, $"unexpected shapes: {t.Text}");
                    if (actual is not MatrixValue { Matrix: var m } || m.Columns != 2 * p.N)
                        return new Score(double.PositiveInfinity, "unexpected output");

                    var map = m.SubColumns(0, p.N);
                    var aligned = m.SubColumns(p.N, p.N);
                    var fit = MapResidual(p, new MatrixValue(map), p.Orthogonal, target, false, false);
                    var consistency = Float128Matrix.RelativeDistance(aligned, map * p.Orthogonal);
                    return fit.Structural is not null ? fit : new Score(Math.Max(fit.Error, consistency));
                }, "alignment fit");
            });

        Add("Optimal maps", "ValidateFramePair (valid pair)", ["ValidateFramePair"],
            (k, x) =>
            {
                k.Space.ValidateFramePair(x.SubA, x.SubB);
                return Flags(true);
            },
            _ => Flags(true),
            OperationKind.Consistency);

        Add("Optimal maps", "ValidateFramePair (column mismatch)", ["ValidateFramePair"],
            (k, x) =>
            {
                k.Space.ValidateFramePair(x.FrameA, x.SubB);
                return Flags(true);
            },
            p => p.SubB.Columns != p.FrameA.Columns ? new UndefinedValue("column counts differ") : null,
            OperationKind.Consistency);

        // ---- Subspace builders (blades compared by Plücker coordinates) --------------------------------------------------

        Add("Subspace builders", "Scalar", ["Scalar"],
            (k, x) => Blade(k.Space.Scalar(x.Weight)),
            p => BladeValue.FromBasis(new Float128Matrix(p.N, 0), p.Weight));

        Add("Subspace builders", "ScalarZero", ["ScalarZero"],
            (k, _) => Blade(k.Space.ScalarZero()),
            p => BladeValue.FromBasis(new Float128Matrix(p.N, 0), Float128.Zero));

        Add("Subspace builders", "Pseudoscalar", ["Pseudoscalar"],
            (k, x) => Blade(k.Space.Pseudoscalar(x.Weight)),
            p => BladeValue.FromBasis(Float128Matrix.Identity(p.N), p.Weight));

        // The library's zero vector subspace is the empty basis with weight 0 (a grade-0 blade).
        BladeValue ZeroVectorBlade(int dimensions) => new(dimensions, 0, [Float128.Zero]);

        // Vector(v, w): the zero vector subspace when ‖v‖ ≤ Zero (abstaining within a factor 100 of that threshold).
        OracleValue? VectorTruth(Problem p, Float128 weight)
        {
            var norm = p.U.Norm;
            if (norm >= 1e-2 * p.Tol.Zero && norm <= 1e2 * p.Tol.Zero) return null;
            return norm <= p.Tol.Zero ? ZeroVectorBlade(p.N) : BladeValue.FromBasis(p.U, weight);
        }

        Add("Subspace builders", "Vector (vector, weight)", ["Vector"],
            (k, x) => Blade(k.Space.Vector(x.U, x.Weight)),
            p => VectorTruth(p, p.Weight));

        Add("Subspace builders", "Vector (coordinates)", ["Vector"],
            (k, x) => Blade(k.Space.Vector(x.U.ToArray())),
            p => VectorTruth(p, Float128.One));

        Add("Subspace builders", "VectorZero", ["VectorZero"],
            (k, _) => Blade(k.Space.VectorZero()),
            p => ZeroVectorBlade(p.N));

        Add("Subspace builders", "BasisSubspace (one index)", ["BasisSubspace"],
            (k, x) => Blade(k.Space.BasisSubspace(x.Index, x.Weight)),
            p => BladeValue.FromBasis(UnitColumns(p.N, p.Index), p.Weight));

        Add("Subspace builders", "BasisSubspace (two indices)", ["BasisSubspace"],
            (k, x) => Blade(k.Space.BasisSubspace(x.Index, x.Index2, x.Weight)),
            p => BladeValue.FromBasis(UnitColumns(p.N, p.Index, p.Index2), p.Weight));

        Add("Subspace builders", "BasisSubspace (index list)", ["BasisSubspace"],
            (k, x) => Blade(k.Space.BasisSubspace(new[] { x.Index2, x.Index })),
            p => BladeValue.FromBasis(UnitColumns(p.N, p.Index2, p.Index), Float128.One));

        BladeListValue CoordinateBlades(int dimensions, IEnumerable<int> grades)
            => new(grades.SelectMany(g => OracleKernels.Subsets(dimensions, g)
                    .Select(mask => BladeValue.FromBasis(UnitColumns(dimensions, OracleKernels.MaskIndices(mask)), Float128.One, unoriented: true)))
                .ToList());

        Add("Subspace builders", "BasisSubspaces (all grades)", ["BasisSubspaces"],
            (k, _) => BladeList(k.Space.BasisSubspaces()),
            p => CoordinateBlades(p.N, Enumerable.Range(0, p.N + 1)));

        Add("Subspace builders", "BasisSubspaces (one grade)", ["BasisSubspaces"],
            (k, x) => BladeList(k.Space.BasisSubspaces(x.RandomGrade)),
            p => CoordinateBlades(p.N, [p.RandomGrade]));

        // Subspace(basis, w, false) and the builders that call it: the blade w·∧basis when the library's
        // orthonormalisation keeps the full grade (see FullRankByLibraryRule); not scored otherwise.
        OracleValue? BuiltBlade(Problem p, Float128Matrix basis, Float128 weight)
            => FullRankByLibraryRule(p, basis) ? BladeValue.FromBasis(basis, weight) : null;

        Add("Subspace builders", "BivectorSubspace (vectors)", ["BivectorSubspace"],
            (k, x) => Blade(k.Space.BivectorSubspace(x.U, x.V, x.Weight)),
            p => BuiltBlade(p, p.U.Append(p.V), p.Weight));

        Add("Subspace builders", "BivectorSubspace (arrays)", ["BivectorSubspace"],
            (k, x) => Blade(k.Space.BivectorSubspace(x.U.ToArray(), x.V.ToArray(), x.Weight)),
            p => BuiltBlade(p, p.U.Append(p.V), p.Weight));

        if (n == 2)
            Add("Subspace builders", "BivectorSubspace2D", ["BivectorSubspace2D"],
                (k, x) => Blade(k.Space.BivectorSubspace2D(x.Coefficients[0, 1])),
                p => BladeValue.FromBasis(Float128Matrix.Identity(2), p.Coefficients[0, 1]));

        if (n == 3)
            Add("Subspace builders", "BivectorSubspace3D (unoriented)", ["BivectorSubspace3D"],
                (k, x) => UnorientedBlade(k.Space.BivectorSubspace3D(x.Coefficients[0, 1], x.Coefficients[0, 2], x.Coefficients[1, 2])),
                p =>
                {
                    var c = p.Coefficients;
                    var normal = new Float128Matrix(3, 1);
                    normal[0, 0] = c[1, 2];
                    normal[1, 0] = -c[0, 2];
                    normal[2, 0] = c[0, 1];
                    return EuclideanHyperplane(normal, Float128.One);
                });

        Add("Subspace builders", "BivectorSubspaceFromMatrix (simple)", ["BivectorSubspaceFromMatrix"],
            (k, x) => Blade(k.Space.BivectorSubspaceFromMatrix(x.SimpleBivector)),
            p => BladeOfSimpleBivector(p.SimpleBivector));

        Add("Subspace builders", "BivectorSubspaceFromMatrix (general skew)", ["BivectorSubspaceFromMatrix"],
            (k, x) => Blade(k.Space.BivectorSubspaceFromMatrix(x.Coefficients)),
            p => p.N <= 3 ? BladeOfSimpleBivector(p.Coefficients) : new UndefinedValue("not a simple bivector"));

        Add("Subspace builders", "Subspace (matrix)", ["Subspace"],
            (k, x) => Blade(k.Space.Subspace(x.Columns, x.Weight, false)),
            p => BuiltBlade(p, p.Columns, p.Weight));

        Add("Subspace builders", "Subspace (matrix, assumed orthonormal)", ["Subspace"],
            (k, x) => Blade(k.Space.Subspace(x.TestEuclideanBasis, x.Weight, true)),
            p => p.Stratum == 0 ? BladeValue.FromBasis(p.TestEuclideanBasis, p.Weight) : null);

        Add("Subspace builders", "Subspace (vector list)", ["Subspace"],
            (k, x) => Blade(k.Space.Subspace(x.Columns.EnumerateColumns().ToList(), x.Weight, false)),
            p => BuiltBlade(p, p.Columns, p.Weight));

        Add("Subspace builders", "SubspaceFromRows", ["SubspaceFromRows"],
            (k, x) => Blade(k.Space.SubspaceFromRows(ToArray2D(x.Columns, rows: true), x.Weight, false)),
            p => BuiltBlade(p, p.Columns, p.Weight));

        Add("Subspace builders", "SubspaceFromColumns", ["SubspaceFromColumns"],
            (k, x) => Blade(k.Space.SubspaceFromColumns(ToArray2D(x.Columns, rows: false), x.Weight, false)),
            p => BuiltBlade(p, p.Columns, p.Weight));

        Add("Subspace builders", "Subspace (Plücker dictionary)", ["Subspace"],
            (k, x) => Blade(k.Space.Subspace(PluckerTerms(x.Plucker, x.PluckerGrade))),
            p => new BladeValue(p.N, p.PluckerGrade, Enumerable.Range(0, p.Plucker.Rows).Select(i => p.Plucker[i, 0]).ToArray()));

        Add("Subspace builders", "HyperplaneFromEuclideanNormal (unoriented)", ["HyperplaneFromEuclideanNormal"],
            (k, x) => UnorientedBlade(k.Space.HyperplaneFromEuclideanNormal(x.EuclideanNormal, x.Weight)),
            p =>
            {
                // A normal with ‖n‖ < Zero gives the zero-weight hyperplane e₁∧⋯∧e_{n−1} (abstaining near the threshold).
                var norm = p.EuclideanNormal.Norm;
                if (norm >= 1e-2 * p.Tol.Zero && norm <= 1e2 * p.Tol.Zero) return null;
                return norm < p.Tol.Zero
                    ? new BladeValue(p.N, p.N - 1, new Float128[KVectorCount(p.N, p.N - 1)])
                    : EuclideanHyperplane(p.EuclideanNormal, p.Weight);
            });

        // ---- Bivector builders (coefficient matrices) -----------------------------------------------------------------

        Add("Bivector builders", "BivectorFromCoefficientsMatrix", ["BivectorFromCoefficientsMatrix"],
            (k, x) => Bivector(k.Space.BivectorFromCoefficientsMatrix(x.Coefficients)),
            p => new MatrixValue(p.Coefficients));

        Add("Bivector builders", "BivectorFromIsometryGeneratorMatrix", ["BivectorFromIsometryGeneratorMatrix"],
            (k, x) => Bivector(k.Space.BivectorFromIsometryGeneratorMatrix(x.Generator)),
            p => new MatrixValue(p.Generator * p.Frame.MetricInverse));

        Add("Bivector builders", "BivectorFromRotorMatrix", ["BivectorFromRotorMatrix"],
            (k, x) => Bivector(k.Space.BivectorFromRotorMatrix(x.Rotor)),
            p => RotorLogTruth(p, coefficients: true));

        Add("Bivector builders", "BivectorFromRotorSimilitude", ["BivectorFromRotorSimilitude"],
            (k, x) => Bivector(k.Space.BivectorFromRotorSimilitude(k.Space.SimilitudeFromIsometryMatrix(x.Rotor, 1.0))),
            p => RotorLogTruth(p, coefficients: true));

        Add("Bivector builders", "ZeroBivector", ["ZeroBivector"],
            // Compared as numbers: −0.0 (the mirrored lower triangle of an exactly skew matrix) counts as zero.
            (k, _) => new StorageValue(((QuadraticBivectorBase)k.Space.ZeroBivector()).CoefficientsMatrix.ToColumnMajorArray()
                .Select(v => v == 0.0 ? 0.0 : v).ToArray()),
            p => new StorageValue(new double[p.N * p.N]),
            OperationKind.Consistency);

        Add("Bivector builders", "BivectorFromOuterProduct", ["BivectorFromOuterProduct"],
            (k, x) => Bivector(k.Space.BivectorFromOuterProduct(x.U, x.V)),
            p => new MatrixValue(OuterProduct(p.U, p.V), p.U.Norm * p.V.Norm));

        Add("Bivector builders", "BivectorFromSubspace", ["BivectorFromSubspace"],
            (k, x) => Bivector(k.Space.BivectorFromSubspace(k.Space.BivectorSubspace(x.U, x.V, 1.0))),
            p => FullRankByLibraryRule(p, p.U.Append(p.V))
                ? new MatrixValue(OuterProduct(p.U, p.V), p.U.Norm * p.V.Norm)
                : null);

        Add("Bivector builders", "BivectorFromSubspaceSum", ["BivectorFromSubspaceSum"],
            (k, x) =>
            {
                object first = k.Space.BivectorSubspace(x.U, x.V, 1.0);
                object second = k.Space.BivectorSubspace(x.PlaneU, x.PlaneV, 1.0);
                return Bivector(k.Space.BivectorFromSubspaceSum((dynamic)TypedArray(first, second)));
            },
            p => FullRankByLibraryRule(p, p.U.Append(p.V)) && FullRankByLibraryRule(p, p.PlaneU.Append(p.PlaneV))
                ? new MatrixValue(OuterProduct(p.U, p.V) + OuterProduct(p.PlaneU, p.PlaneV),
                    p.U.Norm * p.V.Norm + p.PlaneU.Norm * p.PlaneV.Norm)
                : null);

        // ---- Similitude builders (similarity maps) ------------------------------------------------------------------------

        OracleValue SimilitudeTruth(Problem p, Float128Matrix normals, Float128 scale)
        {
            var threshold = p.Tol.Zero * p.Mu;
            var ambiguous = false;
            for (var j = 0; j < normals.Columns; j++)
            {
                var c = normals.Column(j);
                var e = Dot(c, c);
                var ratio = e.IsZero() ? 0.0 : Math.Abs((NormSq(p.M, c) / e).ToDouble());
                if (ratio >= 1e-2 * threshold && ratio <= 1e2 * threshold) ambiguous = true;
                if (!(ratio > threshold)) return new UndefinedValue("a normal is zero or null", ambiguous);
            }

            return new MatrixValue(scale * Versor(p.M, normals, Float128Matrix.Identity(p.N))) { DomainAmbiguous = ambiguous };
        }

        Add("Similitude builders", "Similitude", ["Similitude"],
            (k, x) => SimilitudeMap(k, k.Space.Similitude(x.Columns, x.Scale)),
            p => SimilitudeTruth(p, p.Columns, p.Scale));

        Add("Similitude builders", "SimilitudeFromIsometryMatrix", ["SimilitudeFromIsometryMatrix"],
            (k, x) => SimilitudeMap(k, k.Space.SimilitudeFromIsometryMatrix(x.Reflections, x.Scale)),
            p =>
            {
                // The library first applies IsMetricIsometry to the received matrix. A strongly hyperbolic product of
                // reflections (near-null normals) is an isometry only to the rounding of its large entries, so the
                // decision is taken with the library's quantity: a throw is required above 100·tolerance and
                // acceptable within a factor 100 of it.
                var quantity = p.Tol.Negative == 0
                    ? GramQuantity(Float128Matrix.Identity(p.N), 1.0, p.Reflections, +1.0)
                    : GramQuantity(p.M, p.Mu, p.Reflections, +1.0);
                if (quantity > 1e2 * p.Tol.MetricCheck)
                    return new UndefinedValue("not a metric isometry of this space");
                return new MatrixValue(p.Scale * p.Reflections) { DomainAmbiguous = quantity >= 1e-2 * p.Tol.MetricCheck };
            });

        Add("Similitude builders", "SimilitudeFromSimilarityMatrix", ["SimilitudeFromSimilarityMatrix"],
            (k, x) => SimilitudeMap(k, k.Space.SimilitudeFromSimilarityMatrix(x.Similarity)),
            p => p.Stratum == 1 ? null : new MatrixValue(p.Similarity));

        Add("Similitude builders", "SimilitudeFromBivectorCoefficientsMatrix", ["SimilitudeFromBivectorCoefficientsMatrix"],
            (k, x) => SimilitudeMap(k, k.Space.SimilitudeFromBivectorCoefficientsMatrix(x.Coefficients)),
            p => new MatrixValue(Float128Matrix.Exp(p.Coefficients * p.M)));

        Add("Similitude builders", "SimilitudeFromBivectorIsometryGeneratorMatrix", ["SimilitudeFromBivectorIsometryGeneratorMatrix"],
            (k, x) => SimilitudeMap(k, k.Space.SimilitudeFromBivectorIsometryGeneratorMatrix(x.Generator)),
            p => new MatrixValue(Float128Matrix.Exp(p.Generator)));

        Add("Similitude builders", "SimilitudeFromBivector (2-blade, scale)", ["SimilitudeFromBivector"],
            (k, x) => SimilitudeMap(k, k.Space.SimilitudeFromBivector(k.Space.BivectorSubspace(x.PlaneU, x.PlaneV, 1.0), x.Scale)),
            p => new MatrixValue(p.Scale * Float128Matrix.Exp(OuterProduct(p.PlaneU, p.PlaneV) * p.M)));

        Add("Similitude builders", "SimilitudeFromBivector (bivector)", ["SimilitudeFromBivector"],
            (k, x) => SimilitudeMap(k, k.Space.SimilitudeFromBivector(k.Space.BivectorFromCoefficientsMatrix(x.Coefficients))),
            p => new MatrixValue(Float128Matrix.Exp(p.Coefficients * p.M)));

        Add("Similitude builders", "IdentitySimilitude", ["IdentitySimilitude"],
            (k, x) => SimilitudeMap(k, k.Space.IdentitySimilitude(x.Scale)),
            p => new MatrixValue(p.Scale * Float128Matrix.Identity(p.N)));

        // ---- Generator conversions and rotor logarithms -----------------------------------------------------------------

        Add("Generators", "BivectorIsometryGeneratorFromCoefficientsMatrix", ["BivectorIsometryGeneratorFromCoefficientsMatrix"],
            (k, x) => Mat(k.Space.BivectorIsometryGeneratorFromCoefficientsMatrix(x.Coefficients)),
            p => new MatrixValue(p.Coefficients * p.M));

        Add("Generators", "BivectorCoefficientsFromIsometryGeneratorMatrix", ["BivectorCoefficientsFromIsometryGeneratorMatrix"],
            (k, x) => Mat(k.Space.BivectorCoefficientsFromIsometryGeneratorMatrix(x.Generator)),
            p => new MatrixValue(p.Generator * p.Frame.MetricInverse));

        Add("Generators", "BivectorCoefficientsMatrixFromRotorMatrix", ["BivectorCoefficientsMatrixFromRotorMatrix"],
            (k, x) => Mat(k.Space.BivectorCoefficientsMatrixFromRotorMatrix(x.Rotor)),
            p => RotorLogTruth(p, coefficients: true));

        Add("Generators", "BivectorIsometryGeneratorMatrixFromRotorMatrix", ["BivectorIsometryGeneratorMatrixFromRotorMatrix"],
            (k, x) => Mat(k.Space.BivectorIsometryGeneratorMatrixFromRotorMatrix(x.Rotor)),
            p => RotorLogTruth(p, coefficients: false));

        // ---- Eigenspaces ------------------------------------------------------------------------------------------------------

        Add("Eigenspaces", "GetStandardEigenspaces (reflection product)", ["GetStandardEigenspaces"],
            (k, x) => EigenDictionary(k.Space.GetStandardEigenspaces(x.Reflections)),
            p => StandardSet(p.EigenReflections, p.Reflections));

        Add("Eigenspaces", "GetGeneralizedEigenspaces (reflection product)", ["GetGeneralizedEigenspaces"],
            (k, x) => EigenDictionary(k.Space.GetGeneralizedEigenspaces(x.Reflections)),
            p => GeneralizedSet(p.EigenReflections, p.Reflections));

        Add("Eigenspaces", "GetInvariantEigenspaces (reflection product)", ["GetInvariantEigenspaces"],
            (k, x) => EigenDictionary(k.Space.GetInvariantEigenspaces(x.Reflections)),
            p => GeneralizedSet(p.EigenReflections, p.Reflections));

        Add("Eigenspaces", "GetStandardEigenspaces (dense map)", ["GetStandardEigenspaces"],
            (k, x) => EigenDictionary(k.Space.GetStandardEigenspaces(x.Dense)),
            p => StandardSet(p.EigenDense, p.Dense));

        Add("Eigenspaces", "GetInvariantEigenspaces (dense map)", ["GetInvariantEigenspaces"],
            (k, x) => EigenDictionary(k.Space.GetInvariantEigenspaces(x.Dense)),
            p => GeneralizedSet(p.EigenDense, p.Dense));

        // ---- Random draws (defining properties, computed in double-double from each output) --------------------------

        Add("Random draws", "RandomScalar", ["RandomScalar"],
            (k, x) =>
            {
                var s = (QuadraticSubspaceBase)k.Space.RandomScalar(new Random(x.Seed), -1.0, 1.0);
                return new ScalarValue(s.SubspaceDimensions == 0 && Math.Abs(s.Weight) <= 1.0 ? 0.0 : double.PositiveInfinity);
            },
            _ => PropertyTruth("grade 0, weight in [−1, 1]"));

        Add("Random draws", "RandomVector", ["RandomVector"],
            (k, x) => SubspaceDraw(k.Space.RandomVector(new Random(x.Seed), -1.0, 1.0), 1),
            _ => PropertyTruth("grade 1, orthonormal basis"));

        Add("Random draws", "RandomBivectorSubspace", ["RandomBivectorSubspace"],
            (k, x) => SubspaceDraw(k.Space.RandomBivectorSubspace(new Random(x.Seed), -1.0, 1.0), 2),
            _ => PropertyTruth("grade 2, orthonormal basis"));

        Add("Random draws", "RandomHyperplane", ["RandomHyperplane"],
            (k, x) => SubspaceDraw(k.Space.RandomHyperplane(new Random(x.Seed), -1.0, 1.0), n - 1),
            _ => PropertyTruth("grade n − 1, orthonormal basis"));

        Add("Random draws", "RandomSubspace", ["RandomSubspace"],
            (k, x) => SubspaceDraw(k.Space.RandomSubspace(x.RandomGrade, new Random(x.Seed), -1.0, 1.0), x.RandomGrade),
            _ => PropertyTruth("requested grade, orthonormal basis"));

        Add("Random draws", "RandomBivector", ["RandomBivector"],
            (k, x) =>
            {
                var c = Float128Matrix.FromReal(((QuadraticBivectorBase)k.Space.RandomBivector(new Random(x.Seed), -1.0, 1.0)).CoefficientsMatrix);
                var norm = c.Norm;
                return new ScalarValue(norm > 0.0 ? (c + c.Transpose()).Norm / norm : 0.0);
            },
            _ => PropertyTruth("skew-symmetric coefficients"));

        Add("Random draws", "RandomBivectorIsometryGeneratorMatrix", ["RandomBivectorIsometryGeneratorMatrix"],
            (k, x) =>
            {
                var l = Float128Matrix.FromReal((RealMatrix)k.Space.RandomBivectorIsometryGeneratorMatrix(new Random(x.Seed), -1.0, 1.0));
                var m = k.Frame.Metric;
                var norm = l.Norm;
                return new ScalarValue(norm > 0.0 ? (m * l + l.Transpose() * m).Norm / (k.Frame.MetricEntryScale * norm) : 0.0);
            },
            _ => PropertyTruth("metric-skew generator"));

        Add("Random draws", "RandomOrthonormalMatrix (seeded)", ["RandomOrthonormalMatrix"],
            (k, x) => new ScalarValue(IsometryDefect(k, Float128Matrix.FromReal((RealMatrix)k.Space.RandomOrthonormalMatrix(new Random(x.Seed), -1.0, 1.0)))),
            _ => PropertyTruth("isometry of the metric"));

        Add("Random draws", "RandomOrthonormalMatrix (default source)", ["RandomOrthonormalMatrix"],
            (k, _) => new ScalarValue(IsometryDefect(k, Float128Matrix.FromReal((RealMatrix)k.Space.RandomOrthonormalMatrix()))),
            _ => PropertyTruth("isometry of the metric"));

        Add("Random draws", "RandomSimilitude", ["RandomSimilitude"],
            (k, x) =>
            {
                var s = (QuadraticSimilitudeBase)k.Space.RandomSimilitude(new Random(x.Seed), x.RandomReflections, x.Scale);
                var normals = Float128Matrix.FromReal(s.GetReflectionVectorsMatrix());
                if (normals.Columns != x.RandomReflections)
                    return new ScalarValue(double.PositiveInfinity);

                var m = k.Frame.Metric;
                var isometry = Versor(m, normals, Float128Matrix.Identity(n));
                var scale = (Float128)s.ScalingFactor;
                var defect = IsometryDefect(k, isometry) + Float128.Abs((scale - (Float128)x.Scale) / (Float128)x.Scale).ToDouble();

                // The normals are mutually metric-orthogonal.
                for (var j = 0; j < normals.Columns; j++)
                for (var i = 0; i < j; i++)
                {
                    var a = normals.Column(i);
                    var b = normals.Column(j);
                    var size = Math.Sqrt(Math.Abs(NormSq(m, a).ToDouble() * NormSq(m, b).ToDouble()));
                    defect = Math.Max(defect, Float128.Abs(Dot(a, m * b)).ToDouble() / Math.Max(size, 1e-300));
                }

                return new ScalarValue(defect);
            },
            _ => PropertyTruth("isometry of mutually orthogonal non-null normals, requested scale"));

        // ---- Text (no oracle: consensus of the contestants that share coordinates) -------------------------------------

        var subscripts = Enumerable.Range(0, n).Select(i => $"b{i}").ToArray();

        Add("Text", "ToGaText", ["ToGaText"],
            (k, x) => new TextValue((string)k.Space.ToGaText(x.U, null)),
            _ => Applies,
            OperationKind.Consensus);

        Add("Text", "ToGaText (subscripts)", ["ToGaText"],
            (k, x) => new TextValue((string)k.Space.ToGaText(x.U, subscripts)),
            _ => Applies,
            OperationKind.Consensus);

        Add("Text", "ToGaLaTeX", ["ToGaLaTeX"],
            (k, x) => new TextValue((string)k.Space.ToGaLaTeX(x.U, null)),
            _ => Applies,
            OperationKind.Consensus);

        Add("Text", "ToGaLaTeX (subscripts)", ["ToGaLaTeX"],
            (k, x) => new TextValue((string)k.Space.ToGaLaTeX(x.U, subscripts)),
            _ => Applies,
            OperationKind.Consensus);

        return catalog;
    }
}
