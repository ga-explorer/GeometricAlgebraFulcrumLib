using System.Numerics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float256;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Similitudes;

internal sealed class QuadraticSimilitudeAccuracyEvaluator<TSpace, TSubspace, TBivector, TSimilitude>
    where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
    where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
    where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
    where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
{
    private const double FailureScore = 10.0;
    private const double MachineEpsilon = 2.220446049250313e-16;


    private readonly TSpace _space;
    private readonly ReferenceMetricContext _reference;
    private readonly Random _random;
    private readonly int _trials;
    private readonly Action<string, DataStatistics> _printResults;

    
    private static int _guardReports;

    private static double Guard(Func<double> check, [CallerMemberName] string member = "", [CallerLineNumber] int line = 0)
    {
        try
        {
            var e = check();
            if (double.IsFinite(e)) return e;
            ReportGuard(member, line, "non-finite result");
            return FailureScore;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            ReportGuard(member, line, $"{ex.GetType().Name}: {ex.Message}");
            return FailureScore;
        }
    }

    private static void ReportGuard(string member, int line, string what)
    {
        if (Interlocked.Increment(ref _guardReports) > 50) return;
        Console.WriteLine($"  [guard] {member}:{line} -> {what}");
    }
    
    
    public QuadraticSimilitudeAccuracyEvaluator(TSpace space, ReferenceMetricContext reference, Random random, int trials, Action<string, DataStatistics> printResults)
    {
        ArgumentNullException.ThrowIfNull(space);
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(printResults);

        if (reference.Dimensions != space.Dimensions)
            throw new ArgumentException("The reference metric must have the dimensions of the space.", nameof(reference));

        _space = space;
        _reference = reference;
        _random = random;
        _trials = Math.Max(1, trials);
        _printResults = printResults;
    }


    private int N => _space.Dimensions;

    private DenseMatrix M => _reference.Metric;

    private double MetricNorm => _reference.MetricScale;

    private int Trials => _trials;

    private int HeavyTrials => Math.Max(1, Math.Min(_trials, 200));


    public void RunAll()
    {
        if (_reference.Rank == 0) return;

        RunConstructionContracts();
        RunMatrixReference();
        RunCompensatedKernelAccuracy();
        RunGroupOperationsReference();
        RunOutermorphismReference();
        RunReflectionHyperplanesReference();
        RunOrientationAndLogarithmReference();
        RunEigenReference();
    }


    // =================================================================================================
    //  Inputs and references
    // =================================================================================================

    private MathNet.Numerics.LinearAlgebra.Vector<double> RandomNormal() => QuadraticSpaceAccuracyChecks.RandomNonNullNormal(_reference, _random, 0.25);

    private TSimilitude RandomSimilitude(int? count = null, double? scale = null)
    {
        var k = count ?? _random.Next(0, N + 1);
        var s = scale ?? 1.0 + 0.5 * _random.NextDouble();

        var normals = new DenseMatrix(N, k);
        for (var c = 0; c < k; c++)
            normals.SetColumn(c, RandomNormal());

        return _space.Similitude(normals, s);
    }

    /// <summary>s·H(n₀)⋯H(n_{k−1}) with the reference metric.</summary>
    private Matrix<double> ReferenceMatrix(TSimilitude sim)
    {
        Matrix<double> result = DenseMatrix.CreateIdentity(N);
        for (var i = 0; i < sim.Count; i++)
            result *= QuadraticSpaceAccuracyChecks.ReferenceReflection(_reference, sim.GetReflectionVector(i));

        return result * sim.ScalingFactor;
    }

    /// <summary>(1/s)·H(n_{k−1})⋯H(n₀).</summary>
    private Matrix<double> ReferenceInverse(TSimilitude sim)
    {
        Matrix<double> result = DenseMatrix.CreateIdentity(N);
        for (var i = sim.Count - 1; i >= 0; i--)
            result *= QuadraticSpaceAccuracyChecks.ReferenceReflection(_reference, sim.GetReflectionVector(i));

        return result / sim.ScalingFactor;
    }

    /// <summary>Π‖H(nᵢ)‖₂ (without s): the rounding amplification of applying the chain.</summary>
    private double IsometryChainNorm(TSimilitude sim)
    {
        var chain = 1.0;
        for (var i = 0; i < sim.Count; i++)
            chain *= QuadraticSpaceAccuracyChecks.ReferenceReflection(_reference, sim.GetReflectionVector(i)).L2Norm();

        return chain;
    }

    private double ChainNorm(TSimilitude sim)
        => Math.Max(Math.Abs(sim.ScalingFactor) * IsometryChainNorm(sim), double.Epsilon);

    private int ReferenceNegativeCount(TSimilitude sim)
    {
        var count = 0;
        for (var i = 0; i < sim.Count; i++)
        {
            var n = sim.GetReflectionVector(i);
            if (n.DotProduct(M * n) < 0.0) count++;
        }

        return count;
    }

    // private static double Guard(Func<double> check)
    // {
    //     try
    //     {
    //         var e = check();
    //         return double.IsFinite(e) ? e : FailureScore;
    //     }
    //     catch (Exception e) when (e is not OutOfMemoryException)
    //     {
    //         return FailureScore;
    //     }
    // }

    private static double Decision(bool actual, bool expected) => actual == expected ? 0.0 : 1.0;

    private static double SameBits(Matrix<double> a, Matrix<double> b)
        => a.RowCount == b.RowCount && a.ColumnCount == b.ColumnCount && a.ToColumnMajorArray().SequenceEqual(b.ToColumnMajorArray()) ? 0.0 : 1.0;

    private static double SameBits(MathNet.Numerics.LinearAlgebra.Vector<double> a, MathNet.Numerics.LinearAlgebra.Vector<double> b)
        => a.Count == b.Count && a.ToArray().SequenceEqual(b.ToArray()) ? 0.0 : 1.0;

    private static double RelativeTo(Matrix<double> actual, Matrix<double> expected, double scale)
        => (actual - expected).FrobeniusNorm() / Math.Max(scale, double.Epsilon);


    // =================================================================================================
    //  Construction
    // =================================================================================================

    /// <summary>
    /// Constructor contracts: NaN/∞ normals and zero normals throw InvalidOperationException, a wrong row count
    /// ArgumentException, a non-finite scaling factor ArgumentException; null normals (radical axes and f_p + f_q
    /// light-like vectors of the reference frame, dense in general) throw InvalidOperationException (the old tests only
    /// built coordinate null vectors, which never exist in a dense Sylvester metric or the Witt null pairs).
    /// Second line: H(c·n) = H(n) for c = 10^±150 (relative); third: for c = 10^±170 — mathematically the same map,
    /// but ⟨cn, cn⟩ under/overflows, so the "relative null test" rejects a perfectly non-null normal.
    /// </summary>
    public void RunConstructionContracts()
    {
        var contracts = new DataStatistics(1);
        var scaled = new DataStatistics(HeavyTrials);
        var extreme = new DataStatistics(HeavyTrials);

        var err = 0.0;
        var nan = RandomNormal().ToColumnMatrix();
        nan[0, 0] = double.NaN;
        err += QuadraticSpaceAccuracyChecks.ExpectThrows<InvalidOperationException>(() => _space.Similitude(nan));

        var infinite = RandomNormal().ToColumnMatrix();
        infinite[0, 0] = double.PositiveInfinity;
        err += QuadraticSpaceAccuracyChecks.ExpectThrows<InvalidOperationException>(() => _space.Similitude(infinite));

        err += QuadraticSpaceAccuracyChecks.ExpectThrows<InvalidOperationException>(() => _space.Similitude(new DenseMatrix(N, 1)));
        err += QuadraticSpaceAccuracyChecks.ExpectThrows<ArgumentException>(() => _space.Similitude(QuadraticSpaceAccuracyChecks.RandomDense(_random, N + 1, 1)));
        err += QuadraticSpaceAccuracyChecks.ExpectThrows<ArgumentException>(() => _space.Similitude(RandomNormal().ToColumnMatrix(), double.NaN));

        foreach (var r in _reference.RadicalAxes)
            err += QuadraticSpaceAccuracyChecks.ExpectThrows<InvalidOperationException>(() => _space.Similitude(_reference.Axis(r).ToColumnMatrix()));

        if (_reference.PositiveAxes.Length > 0 && _reference.NegativeAxes.Length > 0)
        {
            var lightLike = _reference.Axis(_reference.PositiveAxes[0]) + _reference.Axis(_reference.NegativeAxes[0]);
            err += QuadraticSpaceAccuracyChecks.ExpectThrows<InvalidOperationException>(() => _space.Similitude(lightLike.ToColumnMatrix()));
        }

        contracts.Add(err);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var n = RandomNormal();
            var reference = QuadraticSpaceAccuracyChecks.ReferenceReflection(_reference, n);
            var scale = Math.Max(1.0, reference.FrobeniusNorm());

            double ScaledError(double c) =>
                Guard(() => RelativeTo(_space.Similitude((n * c).ToColumnMatrix()).GetSimilarityMatrix(), reference, scale));

            scaled.Add(ScaledError(1e-150) + ScaledError(1e150));
            extreme.Add(ScaledError(1e-170) + ScaledError(1e170));
        }

        _printResults("Similitude constructor contracts (NaN/∞/zero/null normals, wrong size, non-finite scale)", contracts);
        _printResults("Reflection invariant under normal scaling c = 10^±150", scaled);
        _printResults("Reflection invariant under normal scaling c = 10^±170 (⟨n,n⟩ under/overflows)", extreme);
    }


    // =================================================================================================
    //  Matrix, mapping, kernels
    // =================================================================================================

    /// <summary>
    /// GetSimilarityMatrix = s·ΠH(nᵢ) with M_ref (relative to χ; Euclidean/Canonical/Witt only compared the library
    /// with itself); documented bit identities: column j of GetSimilarityMatrix = MapVector(e_j), GetSimilarityMatrix
    /// = s·GetIsometryMatrix, MapColumnVectors column j = MapVector(column j), MapVector(v, v) = MapVector(v);
    /// SᵀMS = s²M (relative to χ²‖M‖); det S = sⁿ(−1)^k (own LU, relative to κ(S), degenerate metrics included —
    /// the old tests skipped them although reflections there are invertible); IdentitySimilitude(s) = s·I exactly.
    /// </summary>
    public void RunMatrixReference()
    {
        var reference = new DataStatistics(Trials);
        var bits = new DataStatistics(HeavyTrials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var sim = RandomSimilitude();
            var chain = ChainNorm(sim);

            reference.Add(Guard(() =>
            {
                var s = sim.GetSimilarityMatrix();
                var err = RelativeTo(s, ReferenceMatrix(sim), chain * Math.Sqrt(N));
                err += RelativeTo(s.TransposeThisAndMultiply(M) * s, M * (sim.ScalingFactor * sim.ScalingFactor), chain * chain * MetricNorm * N);

                var expectedDet = Math.Pow(sim.ScalingFactor, N) * (sim.Count % 2 == 0 ? 1.0 : -1.0);
                var conditioning = Math.Max(1.0, ReferenceSubspace.ConditionNumber(s)) * Math.Max(1.0, chain / Math.Max(s.L2Norm(), double.Epsilon));
                err += Math.Abs(ReferenceSubspace.Determinant(s) - expectedDet) / (Math.Abs(expectedDet) * conditioning);
                return err;
            }));
        }

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var sim = RandomSimilitude();

            bits.Add(Guard(() =>
            {
                var s = sim.GetSimilarityMatrix();
                var err = 0.0;

                for (var j = 0; j < N; j++)
                {
                    var e = new DenseVector(N);
                    e[j] = 1.0;
                    err += SameBits(s.Column(j), sim.MapVector(e));
                }

                var isometry = DenseMatrix.OfMatrix(sim.GetIsometryMatrix());
                if (sim.ScalingFactor != 1.0) isometry.Multiply(sim.ScalingFactor, isometry);
                err += SameBits(s, isometry);

                var x = QuadraticSpaceAccuracyChecks.RandomDense(_random, N, 3);
                var mapped = sim.MapColumnVectors(x);
                for (var j = 0; j < 3; j++)
                    err += SameBits(mapped.Column(j), sim.MapVector(x.Column(j)));

                var v = QuadraticSpaceAccuracyChecks.RandomVector(_random, N);
                var aliased = DenseVector.OfVector(v);
                sim.MapVector(aliased, aliased);
                err += SameBits(aliased, sim.MapVector(v));

                var scale = 0.5 + _random.NextDouble();
                err += SameBits(_space.IdentitySimilitude(scale).GetSimilarityMatrix(), DenseMatrix.CreateIdentity(N) * scale);
                return err;
            }));
        }

        _printResults("GetSimilarityMatrix vs s·ΠH(nᵢ)_ref, SᵀMS = s²M, det = sⁿ(−1)^k (relative to χ, κ)", reference);
        _printResults("Documented bit identities (columns = MapVector(e_j), s·R, MapColumnVectors, aliasing, identity)", bits);
    }

    /// <summary>
    /// The versor kernel compensates every dot product and update (TwoProduct + TwoSum, Dot2). Against a double-double
    /// evaluation of the same chain (k up to n reflections, wide-range input vectors), the relative error of MapVector
    /// must stay within 32·(k + 1)·n·eps·max(1, χ‖v‖/‖Sv‖). Error = max(0, observed/budget − 1), i.e. 0 inside the
    /// budget; a kernel that silently loses its compensation (or the error folding) exceeds it.
    /// </summary>
    public void RunCompensatedKernelAccuracy()
    {
        var stats = new DataStatistics(HeavyTrials);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var sim = RandomSimilitude(_random.Next(1, N + 1));
            var v = DenseVector.OfArray(QuadraticSpaceAccuracyChecks.RandomWideRangeArray(_random, N));

            stats.Add(Guard(() =>
            {
                var expected = DoubleDoubleMap(sim, v);
                var actual = sim.MapVector(v);
                var expectedNorm = expected.L2Norm();
                if (!(expectedNorm > 0.0)) return 0.0;

                var relative = (actual - expected).L2Norm() / expectedNorm;
                var budget = 32.0 * (sim.Count + 1) * N * MachineEpsilon
                             * Math.Max(1.0, ChainNorm(sim) * v.L2Norm() / expectedNorm)
                             * ReflectionSensitivity(sim);

                return Math.Max(0.0, relative / budget - 1.0);
            }));
        }

        _printResults("MapVector vs double-double reference (excess over the compensated-kernel error budget)", stats);
    }

    /// Σᵣ ‖M‖·‖nᵣ‖² / |nᵣᵀMnᵣ| (≥ 1): how much rounding in M·n is amplified by the reflection coefficient.
    private double ReflectionSensitivity(TSimilitude sim)
    {
        var total = 0.0;
        for (var i = 0; i < sim.Count; i++)
        {
            var n = sim.GetReflectionVector(i);
            var normSq = Math.Abs(n.DotProduct(M * n));
            total += MetricNorm * n.DotProduct(n) / Math.Max(normSq, double.Epsilon);
        }
        return Math.Max(1.0, total);
    }

    private MathNet.Numerics.LinearAlgebra.Vector<double> DoubleDoubleMap(TSimilitude sim, MathNet.Numerics.LinearAlgebra.Vector<double> v)
    {
        var x = v.Select(d => (Float128)d).ToArray();
        var m = M;

        for (var r = sim.Count - 1; r >= 0; r--)
        {
            var n = sim.GetReflectionVector(r);

            var mn = new Float128[N];
            for (var i = 0; i < N; i++)
            {
                var sum = Float128.Zero;
                for (var j = 0; j < N; j++)
                    sum += new Float128(m[i, j]) * new Float128(n[j]);
                mn[i] = sum;
            }

            var normSq = Float128.Zero;
            var dot = Float128.Zero;
            for (var i = 0; i < N; i++)
            {
                normSq += new Float128(n[i]) * mn[i];
                dot += x[i] * mn[i];
            }

            var tau = new Float128(-2.0) * dot / normSq;
            for (var i = 0; i < N; i++)
                x[i] += tau * new Float128(n[i]);
        }

        var scale = new Float128(sim.ScalingFactor);
        return DenseVector.OfArray(x.Select(e => (e * scale).ToDouble()).ToArray());
    }


    // =================================================================================================
    //  Group operations
    // =================================================================================================

    /// <summary>
    /// Group structure against reference matrices (relative to the chain norms): Compose(B) = S_A·S_B,
    /// GetInverse = S⁻¹ (and S·S⁻¹ = I), (AB)⁻¹ = B⁻¹A⁻¹, MapSimilitude(X) = S_T·S_X·S_T⁻¹, ReflectInHyperplane(m) =
    /// H_m·S·H_m, ReflectInSubspace(A) = R_A·S·R_A with R_A = 2P_A − I for every metric (the old tests ran it for
    /// positive-definite metrics only), a null subspace throwing InvalidOperationException, k = 0 and k = n returning
    /// the same normals; WithScalingFactor(s′) = s′·R with the normals bit for bit; NormalizeReflections: |⟨n,n⟩| = 1,
    /// normals parallel, same map. s = 0: GetInverse and MapSimilitude throw DivideByZeroException.
    /// </summary>
    public void RunGroupOperationsReference()
    {
        var stats = new DataStatistics(Trials);
        var subspaces = new DataStatistics(HeavyTrials);
        var normalization = new DataStatistics(HeavyTrials);
        var identity = DenseMatrix.CreateIdentity(N);

        for (var trial = 0; trial < Trials; trial++)
        {
            var a = RandomSimilitude();
            var b = RandomSimilitude();

            stats.Add(Guard(() =>
            {
                var sa = ReferenceMatrix(a);
                var sb = ReferenceMatrix(b);
                var chainA = ChainNorm(a);
                var chainB = ChainNorm(b);
                var inverseChain = IsometryChainNorm(a) / Math.Abs(a.ScalingFactor);

                var err = RelativeTo(a.Compose(b).GetSimilarityMatrix(), sa * sb, chainA * chainB * N);
                err += RelativeTo(a.GetInverse().GetSimilarityMatrix(), ReferenceInverse(a), inverseChain * N);
                err += RelativeTo(a.Compose(a.GetInverse()).GetSimilarityMatrix(), identity, chainA * inverseChain * N);
                var inverseProductChain = IsometryChainNorm(a) * IsometryChainNorm(b) / Math.Abs(a.ScalingFactor * b.ScalingFactor);
                err += RelativeTo(a.Compose(b).GetInverse().GetSimilarityMatrix(), b.GetInverse().Compose(a.GetInverse()).GetSimilarityMatrix(), inverseProductChain * N);

                var conjugated = a.MapSimilitude(b).GetSimilarityMatrix();
                err += RelativeTo(conjugated, sa * sb * ReferenceInverse(a), chainA * chainB * inverseChain * N * Math.Max(1.0, IsometryChainNorm(a)));

                var m = RandomNormal();
                var h = QuadraticSpaceAccuracyChecks.ReferenceReflection(_reference, m);
                var hNorm = h.L2Norm();
                err += RelativeTo(a.ReflectInHyperplane(m).GetSimilarityMatrix(), h * sa * h, chainA * Math.Pow(hNorm, 2 * Math.Max(1, a.Count)) * N);

                var newScale = 0.5 + _random.NextDouble();
                var rescaled = a.WithScalingFactor(newScale);
                err += SameBits(rescaled.GetReflectionVectorsMatrix(), a.GetReflectionVectorsMatrix());
                err += RelativeTo(rescaled.GetSimilarityMatrix(), sa * (newScale / a.ScalingFactor), chainA * newScale / a.ScalingFactor * N);

                var zero = a.WithScalingFactor(0.0);
                err += QuadraticSpaceAccuracyChecks.ExpectThrows<DivideByZeroException>(() => zero.GetInverse());
                err += QuadraticSpaceAccuracyChecks.ExpectThrows<DivideByZeroException>(() => zero.MapSimilitude(b));
                return err;
            }));
        }

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var sim = RandomSimilitude();

            subspaces.Add(Guard(() =>
            {
                var err = 0.0;

                if (N >= 2)
                {
                    var k = _random.Next(1, N);
                    var subspace = _space.Subspace(QuadraticSpaceAccuracyChecks.RandomDense(_random, N, k));
                    var q = subspace.BasisMatrix;
                    var gram = q.TransposeThisAndMultiply(M) * q;

                    if (ReferenceSubspace.ConditionNumber(gram) <= 1e4)
                    {
                        var reflector = 2.0 * (q * gram.Inverse() * q.TransposeThisAndMultiply(M)) - identity;
                        var rNorm = reflector.L2Norm();
                        err += RelativeTo(sim.ReflectInSubspace(subspace).GetSimilarityMatrix(), reflector * ReferenceMatrix(sim) * reflector,
                            ChainNorm(sim) * Math.Pow(rNorm, 2 * Math.Max(1, sim.Count)) * N);
                    }
                }

                err += SameBits(sim.ReflectInSubspace(_space.Scalar(1.0)).GetReflectionVectorsMatrix(), sim.GetReflectionVectorsMatrix());
                err += SameBits(sim.ReflectInSubspace(_space.Pseudoscalar()).GetReflectionVectorsMatrix(), sim.GetReflectionVectorsMatrix());

                var nullSubspace = NullSubspaceOrDefault();
                if (nullSubspace is not null && N >= 2)
                    err += QuadraticSpaceAccuracyChecks.ExpectThrows<InvalidOperationException>(() => sim.ReflectInSubspace(nullSubspace));

                return err;
            }));

            normalization.Add(Guard(() =>
            {
                var normalized = sim.NormalizeReflections();
                var err = Math.Abs(normalized.ScalingFactor - sim.ScalingFactor);

                for (var i = 0; i < sim.Count; i++)
                {
                    var n = normalized.GetReflectionVector(i);
                    var original = sim.GetReflectionVector(i);
                    err += Math.Abs(Math.Abs(n.DotProduct(M * n)) - 1.0);
                    err += (n - original * (n.DotProduct(original) / original.DotProduct(original))).L2Norm() / n.L2Norm();
                }

                err += RelativeTo(normalized.GetSimilarityMatrix(), sim.GetSimilarityMatrix(), ChainNorm(sim) * N);
                return err;
            }));
        }

        _printResults("Compose / GetInverse / MapSimilitude / ReflectInHyperplane / WithScalingFactor vs reference matrices", stats);
        _printResults("ReflectInSubspace = R_A·S·R_A (all metrics), k = 0 / n unchanged, null subspace throws", subspaces);
        _printResults("NormalizeReflections (|⟨n,n⟩| = 1, parallel normals, same map)", normalization);
    }

    /// <summary>A null 2-blade span(u, f) (u light-like or radical), or null if the metric is definite.</summary>
    private TSubspace? NullSubspaceOrDefault()
    {
        MathNet.Numerics.LinearAlgebra.Vector<double>? u = null;
        if (_reference.RadicalAxes.Length > 0)
            u = _reference.Axis(_reference.RadicalAxes[0]);
        else if (_reference.PositiveAxes.Length > 0 && _reference.NegativeAxes.Length > 0)
            u = _reference.Axis(_reference.PositiveAxes[0]) + _reference.Axis(_reference.NegativeAxes[0]);

        return u is null ? null : _space.Subspace(u.ToColumnMatrix());
    }


    // =================================================================================================
    //  Outermorphism
    // =================================================================================================

    /// <summary>
    /// MapSubspace(A) = the blade w·(S q₁)∧…∧(S q_k) for every grade 0…n (Plücker, relative to |w|·χ^k; the old tests
    /// checked Gram volumes through the library's own MetricGramMatrix); s = 0 gives the zero blade for k ≥ 1.
    /// MapBivector(B) = S·C·Sᵀ (= s²R·C·Rᵀ; only Sylvester tested it), exactly skew, and equal to
    /// B.MapUsing(similitude) (relative to χ²‖C‖).
    /// </summary>
    public void RunOutermorphismReference()
    {
        var blades = new DataStatistics(HeavyTrials);
        var bivectors = new DataStatistics(HeavyTrials);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var sim = RandomSimilitude();
            var k = _random.Next(0, N + 1);
            var subspace = k == 0 ? _space.Scalar(0.5 + _random.NextDouble()) : _space.Subspace(QuadraticSpaceAccuracyChecks.RandomDense(_random, N, k), 0.5 + _random.NextDouble());

            blades.Add(Guard(() =>
            {
                var s = ReferenceMatrix(sim);
                var expected = k == 0
                    ? new ReferenceBlade(0, [subspace.Weight])
                    : ReferenceSubspace.Blade(s * subspace.BasisMatrix, subspace.Weight);

                var scale = Math.Abs(subspace.Weight) * Math.Pow(ChainNorm(sim), k);
                var err = ReferenceSubspace.Error(ReferenceSubspace.Blade(sim.MapSubspace(subspace)), expected, scale);

                if (k >= 1)
                {
                    var zero = sim.WithScalingFactor(0.0).MapSubspace(subspace);
                    err += zero.SubspaceDimensions == 0 && zero.Weight == 0.0 ? 0.0 : 1.0;
                }

                return err;
            }));

            var bivector = _space.BivectorFromCoefficientsMatrix(QuadraticSpaceAccuracyChecks.RandomSkew(_random, N, 1.0));
            bivectors.Add(Guard(() =>
            {
                var s = ReferenceMatrix(sim);
                var c = bivector.CoefficientsMatrix;
                var scale = Math.Pow(ChainNorm(sim), 2) * c.FrobeniusNorm();

                var mapped = sim.MapBivector(bivector).CoefficientsMatrix;
                var err = RelativeTo(mapped, s * c * s.Transpose(), scale);
                err += SameBits(mapped, -mapped.Transpose());
                err += RelativeTo(mapped, bivector.MapUsing(sim).CoefficientsMatrix, scale);
                return err;
            }));
        }

        _printResults("MapSubspace = outermorphism of S_ref (Plücker, all grades; s = 0 → zero blade)", blades);
        _printResults("MapBivector = S·C·Sᵀ, exactly skew, = Bivector.MapUsing(similitude)", bivectors);
    }


    // =================================================================================================
    //  Reflection hyperplanes
    // =================================================================================================

    /// <summary>
    /// GetReflectionHyperplanes: dimension n − 1 and M-orthogonal to the normal ((Mn)ᵀb = 0, relative); the
    /// single reflection H(n) fixes the hyperplane pointwise and maps n to −n; GetReflectionHyperplane(i) equals
    /// element i bit for bit. The old tests recorded the smaller of the metric and Euclidean errors, which passes if
    /// either holds.
    /// </summary>
    public void RunReflectionHyperplanesReference()
    {
        var stats = new DataStatistics(HeavyTrials);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var sim = RandomSimilitude(_random.Next(1, Math.Min(N, 4) + 1));

            stats.Add(Guard(() =>
            {
                var planes = sim.GetReflectionHyperplanes();
                var err = (double)Math.Abs(planes.Length - sim.Count);

                for (var i = 0; i < Math.Min(planes.Length, sim.Count); i++)
                {
                    var plane = planes[i];
                    var n = sim.GetReflectionVector(i);
                    var mn = M * n;
                    var basis = plane.BasisMatrix;

                    err += Math.Abs(plane.SubspaceDimensions - (N - 1));
                    err += mn.ToRowMatrix().Multiply(basis).FrobeniusNorm() / mn.L2Norm();

                    var reflection = _space.Similitude(n.ToColumnMatrix());
                    err += (reflection.MapColumnVectors(basis) - basis).FrobeniusNorm() / (QuadraticSpaceAccuracyChecks.ReferenceReflection(_reference, n).L2Norm() * Math.Sqrt(N));
                    err += (reflection.MapVector(n) + n).L2Norm() / n.L2Norm();

                    var single = sim.GetReflectionHyperplane(i);
                    err += SameBits(single.BasisMatrix, basis) + (single.Weight == plane.Weight ? 0.0 : 1.0);
                }

                return err;
            }));
        }

        _printResults("Reflection hyperplanes: M-orthogonal to n, fixed pointwise by H(n), H(n)·n = −n", stats);
    }


    // =================================================================================================
    //  Orientation, identity component, logarithm
    // =================================================================================================

    /// <summary>
    /// Decisions against the reference signs of ⟨nᵢ,nᵢ⟩: IsProperRotation ⇔ k even; IsInIdentityComponent ⇔ k even and
    /// an even number of negative-norm normals; IsScaledRotation additionally s &gt; 0 (s &lt; 0 tested: the old tests
    /// used s ∈ [1, 1.5] only); IsRotation ⇔ that and s = 1; GetLogarithmMatrix throws InvalidOperationException
    /// whenever IsScaledRotation is false. Second line: for S = s·exp(L₀) (‖L₀‖ = 0.3, and 4 in definite metrics, i.e.
    /// rotation angles up to ≈2.8 rad) GetLogarithmMatrix = L₀, GetLogarithmBivector = C₀ (non-degenerate) and
    /// s·exp(log) = S. Third line: the documented contract "HasBivectorLogarithm ⇔ GetLogarithmMatrix succeeds" on
    /// random identity-component rotors (wrong answers: has-but-fails, or fails-to-report a logarithm that exists).
    /// </summary>
    public void RunOrientationAndLogarithmReference()
    {
        var decisions = new DataStatistics(Trials);
        var known = new DataStatistics(HeavyTrials);
        var contract = new DataStatistics(HeavyTrials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var count = _random.Next(0, N + 1);
            var scale = (trial % 4 == 0 ? -1.0 : 1.0) * (trial % 3 == 0 ? 1.0 : 1.0 + 0.5 * _random.NextDouble());
            var sim = RandomSimilitude(count, scale);

            decisions.Add(Guard(() =>
            {
                var identityComponent = count % 2 == 0 && ReferenceNegativeCount(sim) % 2 == 0;
                var scaledRotation = identityComponent && scale > 0.0;

                var err = Decision(sim.IsProperRotation, count % 2 == 0);
                err += Decision(sim.IsInIdentityComponent(), identityComponent);
                err += Decision(sim.IsScaledRotation(), scaledRotation);
                err += Decision(sim.IsRotation(), scaledRotation && scale == 1.0);

                if (!scaledRotation)
                    err += QuadraticSpaceAccuracyChecks.ExpectThrows<InvalidOperationException>(() => sim.GetLogarithmMatrix());

                return err;
            }));
        }

        var definite = _reference.NegativeAxes.Length == 0 || _reference.PositiveAxes.Length == 0;

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var norm = definite && trial % 2 == 1 ? 4.0 : 0.3;
            var (c0, l0) = QuadraticSpaceAccuracyChecks.RandomGenerator(_reference, _random, norm);
            var scale = 0.5 + _random.NextDouble();

            known.Add(Guard(() =>
            {
                var sim = _space.BivectorFromCoefficientsMatrix(c0).Exp().WithScalingFactor(scale);
                if (!sim.HasBivectorLogarithm()) return 1.0;

                var log = sim.GetLogarithmMatrix();
                var lScale = Math.Max(1.0, l0.FrobeniusNorm());
                var err = RelativeTo(log, l0, lScale);

                if (_reference.IsNonDegenerate)
                    err += RelativeTo(sim.GetLogarithmBivector().CoefficientsMatrix, c0, Math.Max(c0.FrobeniusNorm(), double.Epsilon));

                var s = ReferenceMatrix(sim);
                err += RelativeTo(QuadraticSpaceAccuracyChecks.ReferenceExp(log) * scale, s, Math.Max(1.0, s.FrobeniusNorm()));
                return err;
            }));

            contract.Add(Guard(() =>
            {
                TSimilitude? rotor = null;
                for (var attempt = 0; attempt < 20 && rotor is null; attempt++)
                {
                    var candidate = RandomSimilitude(2 * _random.Next(1, Math.Max(1, N / 2) + 1), 1.0);
                    if (ReferenceNegativeCount(candidate) % 2 == 0) rotor = candidate;
                }

                if (rotor is null) return 0.0;

                var has = rotor.HasBivectorLogarithm();
                var succeeds = false;
                try
                {
                    var log = rotor.GetLogarithmMatrix();
                    var r = ReferenceMatrix(rotor);
                    succeeds = RelativeTo(QuadraticSpaceAccuracyChecks.ReferenceExp(log), r, Math.Max(1.0, r.FrobeniusNorm())) <= rotor.Tolerances.Geometric;
                }
                catch (InvalidOperationException)
                {
                }
                catch (ArgumentException)
                {
                }

                return Decision(has, succeeds);
            }));
        }

        _printResults("Orientation decisions (proper, identity component, scaled rotation incl. s < 0, rotation) + log contract", decisions);
        _printResults("Logarithm of s·exp(L₀) recovers L₀ / C₀ and exp(log)·s = S (‖L₀‖ = 0.3; 4 in definite metrics)", known);
        _printResults("HasBivectorLogarithm ⇔ GetLogarithmMatrix succeeds (random identity-component rotors)", contract);
    }


    // =================================================================================================
    //  Eigen-structure
    // =================================================================================================

    /// <summary>
    /// GetEigenvectors on random rotors: relative residuals (‖A v − λ v‖/(‖A‖‖v‖), complex pairs as v_re ± i v_im),
    /// every complex pair listed as (a + ib, a − ib) with b &gt; 0, at most n vectors, and |λ| = 1 for definite metrics;
    /// GetStandardEigenspaces / GetGeneralizedEigenspaces (invariance and Σ dim = n via the shared checks);
    /// GetInvariantVector/BivectorSubspaces: relative invariance residual of each subspace, IsInvariantSubspace true for
    /// them and false for a random 2-plane that is visibly not invariant (residual &gt; 1e-3).
    /// The old Euclidean/Witt tests were absolute and checked subspace dimensions only.
    /// </summary>
    public void RunEigenReference()
    {
        var eigen = new DataStatistics(HeavyTrials);
        var spaces = new DataStatistics(HeavyTrials);
        var definite = _reference.NegativeAxes.Length == 0 || _reference.PositiveAxes.Length == 0;

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var sim = RandomSimilitude(2 * _random.Next(1, Math.Max(1, N / 2) + 1), 1.0);

            eigen.Add(Guard(() =>
            {
                var a = sim.GetIsometryMatrix();
                var aNorm = Math.Max(1.0, a.FrobeniusNorm());
                var pairs = sim.GetEigenvectors();
                var err = pairs.Count > N ? 1.0 : 0.0;

                for (var i = 0; i < pairs.Count; i++)
                {
                    var (lambda, v) = pairs[i];

                    if (definite) err += Math.Abs(Complex.Abs(lambda) - 1.0);

                    if (Math.Abs(lambda.Imaginary) <= _space.Tolerances.Zero * Math.Max(1.0, Complex.Abs(lambda)))
                    {
                        err += (a * v - lambda.Real * v).L2Norm() / (aNorm * Math.Max(v.L2Norm(), double.Epsilon));
                        continue;
                    }

                    if (i + 1 >= pairs.Count || !(lambda.Imaginary > 0.0) || pairs[i + 1].eigenvalue != Complex.Conjugate(lambda))
                    {
                        err += 1.0;
                        continue;
                    }

                    var vr = v;
                    var vi = pairs[i + 1].vector;
                    var scale = aNorm * Math.Max(Math.Sqrt(vr.DotProduct(vr) + vi.DotProduct(vi)), double.Epsilon);
                    err += (a * vr - (lambda.Real * vr - lambda.Imaginary * vi)).L2Norm() / scale;
                    err += (a * vi - (lambda.Imaginary * vr + lambda.Real * vi)).L2Norm() / scale;
                    i++;
                }

                return err;
            }));

            spaces.Add(Guard(() =>
            {
                var a = sim.GetIsometryMatrix();
                var aNorm = Math.Max(1.0, a.FrobeniusNorm());
                var err = QuadraticSpaceAccuracyChecks.StandardEigenspaceError(a, sim.GetStandardEigenspaces());
                err += QuadraticSpaceAccuracyChecks.GeneralizedEigenspaceError(a, sim.GetGeneralizedEigenspaces());

                foreach (var subspace in sim.GetInvariantVectorSubspaces().Concat(sim.GetInvariantBivectorSubspaces()))
                {
                    var q = subspace.BasisMatrix;
                    var aq = a * q;
                    err += (aq - q * q.TransposeThisAndMultiply(aq)).FrobeniusNorm() / aNorm;
                    err += Decision(sim.IsInvariantSubspace(subspace), true);
                }

                if (N >= 3)
                {
                    var random = _space.Subspace(QuadraticSpaceAccuracyChecks.RandomDense(_random, N, 2));
                    var q = random.BasisMatrix;
                    var aq = a * q;
                    var residual = (aq - q * q.TransposeThisAndMultiply(aq)).FrobeniusNorm() / Math.Max(aq.FrobeniusNorm(), double.Epsilon);
                    if (residual > 1e-3)
                        err += Decision(sim.IsInvariantSubspace(random), false);
                }

                return err;
            }));
        }

        _printResults("GetEigenvectors: relative residuals, conjugate-pair layout, |λ| = 1 (definite)", eigen);
        _printResults("Eigenspaces and invariant subspaces (invariance residuals, IsInvariantSubspace decisions)", spaces);
    }
}