using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Spaces;
using GeometricAlgebraFulcrumLib.Utilities.Structures.IndexSets;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Subspaces;

internal sealed class QuadraticSubspaceAccuracyEvaluator<TSpace, TSubspace, TBivector, TSimilitude>
    where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
    where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
    where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
    where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
{
    private const double FailureScore = 10.0;

    /// <summary>Largest Gram condition number for which a reference projector is formed.</summary>
    private const double MaxReferenceConditioning = 1e4;

    /// <summary>Principal angles of the constructed pairs, from far below √eps to close to π/2.</summary>
    private static readonly double[] ConstructedAngles = [1e-12, 1e-9, 1e-6, 1e-3, 0.1, 0.7, 1.3];

    /// <summary>Denominator floor for angle-type errors: an accurate O(eps) result scores ≤ 1e-8.</summary>
    private const double AngleFloor = 1e-8;


    private readonly TSpace _space;
    private readonly ReferenceMetricContext _reference;
    private readonly Random _random;
    private readonly int _trials;
    private readonly Action<string, DataStatistics> _printResults;


    public QuadraticSubspaceAccuracyEvaluator(TSpace space, ReferenceMetricContext reference, Random random, int trials, Action<string, DataStatistics> printResults)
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

    private double MetricNorm => Math.Max(_reference.MetricNorm, double.Epsilon);

    private int Trials => _trials;

    /// <summary>Trials for checks that enumerate all C(n, k) coordinates.</summary>
    private int HeavyTrials => Math.Max(1, Math.Min(_trials, 200));


    public void RunAll()
    {
        // construction and export
        RunConstructorReference();
        RunPluckerDictionaryReference();

        // metric scalars, signature, kernels
        RunMetricScalarsReference();
        RunSignatureRules();
        RunCrossMatrixKernels();

        // linear maps
        RunProjectorReference();
        RunOutermorphismReference();

        // geometric algebra
        RunInvolutionSigns();
        RunOuterProductReference();
        RunContractionReference();
        RunDualityReference();
        RunComplementReference();
        RunInverseReference();
        RunGaExpReference();

        // subspace algebra
        RunSetOperationsReference();
        RunAdditionReference();
        RunFactorizationReference();
        RunOrientationAndIncidenceReference();

        // distances and interpolation
        RunChordalDistanceReference();
        RunPrincipalAnglesReference();
        RunSlerpReference();
        RunKarcherMeanReference();
        RunVolumeContractionReference();

        // solvers
        RunDecomposeReference();
        RunLeastSquaresReference();
    }


    // =================================================================================================
    //  Random inputs and reference quantities
    // =================================================================================================

    private double RandomSign() => _random.Next(2) == 0 ? -1.0 : 1.0;

    private double RandomWeight() => RandomSign() * (0.5 + 1.5 * _random.NextDouble());

    private DenseMatrix RandomMatrix(int rows, int columns) => QuadraticSpaceAccuracyChecks.RandomDense(_random, rows, columns);

    private DenseVector RandomVector() => QuadraticSpaceAccuracyChecks.RandomVector(_random, N);

    private Matrix<double> OrthonormalColumns(int k) => QuadraticSpaceAccuracyChecks.RandomOrthonormalColumns(_random, N, k);

    /// <summary>Random blade from a non-orthonormal basis (its weight absorbs the basis volume).</summary>
    private TSubspace RandomBlade(int k, double weight)
        => k == 0 ? _space.Scalar(weight) : _space.Subspace(RandomMatrix(N, k), weight);

    private TSubspace RandomBlade(int k) => RandomBlade(k, RandomWeight());

    /// <summary>Blade with an exactly known weight (orthonormal basis passed with assumeOrthonormal).</summary>
    private TSubspace UnitBasisBlade(int k, double weight)
        => k == 0 ? _space.Scalar(weight) : _space.Subspace(OrthonormalColumns(k), weight, assumeOrthonormal: true);

    /// <summary>Random k×k rotation (orthogonal, det = +1).</summary>
    private DenseMatrix RandomRotation(int k)
    {
        if (k == 0) return new DenseMatrix(0, 0);

        var q = DenseMatrix.OfMatrix(RandomMatrix(k, k).QR().Q);
        if (ReferenceSubspace.Determinant(q) < 0.0)
            for (var i = 0; i < k; i++) q[i, 0] = -q[i, 0];

        return q;
    }

    private int[] RandomSubset(int[] pool, int count)
        => pool.OrderBy(_ => _random.Next()).Take(count).ToArray();

    private DenseMatrix FrameColumns(IReadOnlyList<int> axes)
    {
        var result = new DenseMatrix(N, axes.Count);
        for (var c = 0; c < axes.Count; c++)
            result.SetColumn(c, _reference.Axis(axes[c]));

        return result;
    }

    /// <summary>Unit vector Euclidean-orthogonal to the columns of q.</summary>
    private Vector<double> OrthogonalUnitVector(Matrix<double> q)
    {
        for (var attempt = 0; attempt < 8; attempt++)
        {
            Vector<double> v = RandomVector();
            if (q.ColumnCount > 0) v -= q * q.TransposeThisAndMultiply(v);
            if (q.ColumnCount > 0) v -= q * q.TransposeThisAndMultiply(v);

            var norm = v.L2Norm();
            if (norm > 1e-3) return v / norm;
        }

        throw new InvalidOperationException("No orthogonal direction found.");
    }

    private ReferenceBlade LoweredBlade(QuadraticSubspaceBase s)
        => s.SubspaceDimensions == 0
            ? ReferenceSubspace.Blade(s)
            : ReferenceSubspace.Blade(M * s.BasisMatrix, s.Weight);

    private DenseMatrix ReferenceGram(Matrix<double> q)
        => DenseMatrix.OfMatrix(q.TransposeThisAndMultiply(M) * q);

    private double ReferenceGramDeterminant(Matrix<double> q)
        => q.ColumnCount == 0 ? 1.0 : ReferenceSubspace.Determinant(ReferenceGram(q));

    private double GramScale(int k) => Math.Pow(MetricNorm, k);

    /// <summary>P = Q·G⁻¹·QᵀM_ref if κ(G) ≤ MaxReferenceConditioning, else null.</summary>
    private Matrix<double>? ReferenceProjector(Matrix<double> q, out double conditioning)
    {
        if (q.ColumnCount == 0)
        {
            conditioning = 1.0;
            return new DenseMatrix(N, N);
        }

        var g = ReferenceGram(q);
        conditioning = ReferenceSubspace.ConditionNumber(g);
        if (!(conditioning <= MaxReferenceConditioning)) return null;

        return q * g.Inverse() * q.TransposeThisAndMultiply(M);
    }

    private static double Guard(Func<double> check)
    {
        try
        {
            var e = check();
            return double.IsFinite(e) ? e : FailureScore;
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return FailureScore;
        }
    }

    private static double Decision(bool actual, bool expected) => actual == expected ? 0.0 : 1.0;

    private static double AngleError(double actual, double expected)
        => Math.Abs(actual - expected) / Math.Max(Math.Abs(expected), AngleFloor);

    private static double Relative(double actual, double expected, double scale)
        => Math.Abs(actual - expected) / Math.Max(Math.Max(Math.Abs(expected), scale), double.Epsilon);


    // =================================================================================================
    //  Construction and export
    // =================================================================================================

    /// <summary>
    /// Subspace(B, w) must represent the blade w·b₁∧…∧b_k: Plücker coordinates equal w·det(B[S, :]) (relative to the
    /// Hadamard bound w·Π‖bⱼ‖; every fourth B has cond ≈ 1e4), with B = Q·R, QᵀQ = I, R upper triangular and
    /// diag(R) &gt; 0 (the convention that makes Q unique). The old test compared |weight| with w·Πσ, which accepts
    /// a wrong orientation and any basis of the wrong span.
    /// Contracts: NaN/∞ entries and a wrong row count throw ArgumentException, WithWeight(NaN) throws, the zero
    /// vector is the zero blade, assumeOrthonormal keeps Q and w unchanged.
    /// </summary>
    public void RunConstructorReference()
    {
        var values = new DataStatistics(HeavyTrials);
        var structure = new DataStatistics(HeavyTrials);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var k = _random.Next(1, N + 1);
            var basis = RandomMatrix(N, k);

            if (k >= 2 && trial % 4 == 0)
                for (var i = 0; i < N; i++)
                    basis[i, k - 1] = basis[i, 0] + 1e-4 * (2.0 * _random.NextDouble() - 1.0);

            var weight = RandomSign() * Math.Pow(10.0, 6.0 * _random.NextDouble() - 3.0);

            var hadamard = Math.Abs(weight);
            for (var j = 0; j < k; j++) hadamard *= basis.Column(j).L2Norm();

            var expected = ReferenceSubspace.Blade(basis, weight);

            values.Add(Guard(() => ReferenceSubspace.Error(ReferenceSubspace.Blade(_space.Subspace(basis, weight)), expected, hadamard)));

            structure.Add(Guard(() =>
            {
                var sub = _space.Subspace(basis, weight);
                if (sub.SubspaceDimensions != k) return 1.0;

                var q = sub.BasisMatrix;
                var r = q.TransposeThisAndMultiply(basis);

                var err = (q.TransposeThisAndMultiply(q) - DenseMatrix.CreateIdentity(k)).FrobeniusNorm();

                var lowerSq = 0.0;
                for (var c = 0; c < k; c++)
                for (var row = c + 1; row < k; row++)
                    lowerSq += r[row, c] * r[row, c];

                err += Math.Sqrt(lowerSq) / basis.FrobeniusNorm();

                for (var j = 0; j < k; j++)
                    if (!(r[j, j] > 0.0)) err += 1.0;

                return err;
            }));
        }

        _printResults("Constructor: Plücker coordinates = w·det(B[S,:]) (relative to w·Π‖bⱼ‖, cond(B) up to ~1e4)", values);
        _printResults("Constructor: B = Q·R with QᵀQ = I, R upper triangular, diag(R) > 0", structure);

        var contracts = new DataStatistics(1);
        var errors = 0.0;

        var nan = RandomMatrix(N, 1);
        nan[0, 0] = double.NaN;
        errors += QuadraticSpaceAccuracyChecks.ExpectThrows<ArgumentException>(() => _space.Subspace(nan));

        var infinite = RandomMatrix(N, 1);
        infinite[N - 1, 0] = double.PositiveInfinity;
        errors += QuadraticSpaceAccuracyChecks.ExpectThrows<ArgumentException>(() => _space.Subspace(infinite));

        errors += QuadraticSpaceAccuracyChecks.ExpectThrows<ArgumentException>(() => _space.Subspace(RandomMatrix(N + 1, 1)));
        errors += QuadraticSpaceAccuracyChecks.ExpectThrows<ArgumentException>(() => _space.Subspace(RandomMatrix(N, 1)).WithWeight(double.NaN));

        errors += Guard(() =>
        {
            var zero = _space.Vector(new DenseVector(N));
            return zero.SubspaceDimensions == 0 && zero.Weight == 0.0 ? 0.0 : 1.0;
        });

        errors += Guard(() =>
        {
            var q = OrthonormalColumns(Math.Min(2, N));
            var w = RandomWeight();
            var sub = _space.Subspace(q, w, assumeOrthonormal: true);
            return sub.Weight == w && ReferenceSubspace.SameValues(sub.BasisMatrix, q) ? 0.0 : 1.0;
        });

        contracts.Add(errors);
        _printResults("Constructor contracts (non-finite / wrong size throw, zero vector, assumeOrthonormal)", contracts);
    }

    /// <summary>
    /// GetGaBasisScalarDictionary against the minors w·det(Q[S, :]) for every grade 0…n (the k ≥ 4 generic path was
    /// never compared), missing keys read as 0 and extra keys count 1. Second line: the same over |w| ∈ [1e-10, 1e10]:
    /// entries are dropped below the absolute Zero tolerance, so a small-weight blade loses coordinates (or all of
    /// them) and Subspace(dictionary) cannot rebuild it. Third line: Subspace(GetGaBasisScalarDictionary(A)) = A.
    /// </summary>
    public void RunPluckerDictionaryReference()
    {
        var normal = new DataStatistics(HeavyTrials);
        var wide = new DataStatistics(HeavyTrials);
        var roundTrip = new DataStatistics(HeavyTrials);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var k = _random.Next(0, N + 1);

            normal.Add(Guard(() => DictionaryError(UnitBasisBlade(k, RandomWeight()))));

            var tiny = RandomSign() * Math.Pow(10.0, 20.0 * _random.NextDouble() - 10.0);
            wide.Add(Guard(() => DictionaryError(UnitBasisBlade(k, tiny))));

            roundTrip.Add(Guard(() =>
            {
                var a = RandomBlade(k);
                var back = _space.Subspace(a.GetGaBasisScalarDictionary());
                return ReferenceSubspace.Error(ReferenceSubspace.Blade(back), ReferenceSubspace.Blade(a), Math.Abs(a.Weight));
            }));
        }

        _printResults("GetGaBasisScalarDictionary = Plücker minors (all grades)", normal);
        _printResults("GetGaBasisScalarDictionary over |w| ∈ [1e-10, 1e10] (absolute Zero drop threshold)", wide);
        _printResults("Subspace(GetGaBasisScalarDictionary(A)) = A", roundTrip);
    }

    private double DictionaryError(TSubspace a)
    {
        var k = a.SubspaceDimensions;
        var dictionary = a.GetGaBasisScalarDictionary();
        var expected = ReferenceSubspace.Blade(a);
        var masks = ReferenceSubspace.Masks(N, k);

        var diff = new double[masks.Length];
        var found = 0;

        for (var t = 0; t < masks.Length; t++)
        {
            var key = masks[t] == 0UL ? IndexSet.EmptySet : IndexSet.CreateFromUInt64Pattern(masks[t]);
            var actual = 0.0;
            if (dictionary.TryGetValue(key, out var value))
            {
                actual = value;
                found++;
            }

            diff[t] = actual - expected.Coordinates[t];
        }

        return ReferenceSubspace.Norm(diff) / Math.Max(Math.Abs(a.Weight), double.Epsilon) + (dictionary.Count - found);
    }


    // =================================================================================================
    //  Metric scalars, signature rules, kernels
    // =================================================================================================

    /// <summary>
    /// Against det G_ref = det(QᵀM_refQ) for every grade 0…n and |w| ∈ [1e-2, 1e2]:
    /// MagnitudeSquared = w²·det G, Squared = (−1)^(k(k−1)/2)·w²·det G, Magnitude = √|w²det G|, InnerProduct(A, A) =
    /// Squared bit for bit (documented); HermitianNormSquared = w²|det G|, HermitianNorm, MetricVolume = √|det G|;
    /// MetricGramMatrix = G_ref (exactly symmetric) and MetricGramMatrixDeterminant = det G_ref. All relative to
    /// w²·‖M‖₂^k (the bound for an orthonormal frame). Euclidean and Witt only compared Magnitude with
    /// √|MagnitudeSquared|, which cannot fail.
    /// </summary>
    public void RunMetricScalarsReference()
    {
        var magnitude = new DataStatistics(Trials);
        var hermitian = new DataStatistics(Trials);
        var gram = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var k = _random.Next(0, N + 1);
            var a = RandomBlade(k, RandomSign() * Math.Pow(10.0, 4.0 * _random.NextDouble() - 2.0));
            var q = a.BasisMatrix;
            var w = a.Weight;
            var det = ReferenceGramDeterminant(q);
            var gs = GramScale(k);
            var scale = Math.Max(w * w, double.Epsilon) * gs;
            var s = ReferenceSubspace.ReverseSign(k);

            magnitude.Add(Guard(() =>
                Math.Abs(a.MagnitudeSquared() - w * w * det) / scale
                + Math.Abs(a.Squared() - s * w * w * det) / scale
                + Math.Abs(a.Magnitude() - Math.Sqrt(Math.Abs(w * w * det))) / Math.Sqrt(scale)
                + Decision(a.InnerProduct(a) == a.Squared(), true)));

            hermitian.Add(Guard(() =>
                Math.Abs(a.HermitianNormSquared() - w * w * Math.Abs(det)) / scale
                + Math.Abs(a.HermitianNorm() - Math.Abs(w) * Math.Sqrt(Math.Abs(det))) / Math.Sqrt(scale)
                + Math.Abs(a.MetricVolume() - Math.Sqrt(Math.Abs(det))) / Math.Sqrt(gs)));

            gram.Add(Guard(() =>
            {
                if (k == 0) return Math.Abs(a.MetricGramMatrixDeterminant.Value - 1.0);

                var g = a.MetricGramMatrix;
                var err = (g - ReferenceGram(q)).FrobeniusNorm() / MetricNorm;
                err += Decision(ReferenceSubspace.IsExactlySymmetric(g), true);
                err += Math.Abs(a.MetricGramMatrixDeterminant.Value - det) / gs;
                return err;
            }));
        }

        _printResults("MagnitudeSquared / Squared / Magnitude vs w²·det(QᵀM_refQ) (relative to w²‖M‖^k)", magnitude);
        _printResults("HermitianNormSquared / HermitianNorm / MetricVolume vs |det G_ref| (relative)", hermitian);
        _printResults("MetricGramMatrix (exact symmetry) and its determinant vs QᵀM_refQ (relative)", gram);
    }

    /// <summary>
    /// Exact signature rules from the reference frame (FᵀMF = J): ⟨w f_i, w f_i⟩ = w²J_i and IsNull ⇔ J_i = 0; a frame
    /// k-blade (randomly re-based inside its span) has MagnitudeSquared = w²·Π J_S and is null ⇔ some J = 0; for J_p =
    /// +1, J_q = −1: u = f_p + f_q is null and self-orthogonal, span(f_p, f_q) is not null with Squared = +w², span(u,
    /// f_p′) is null; a plane through a radical axis is null. Decisions count 1 per wrong answer; values are relative.
    /// Replaces the IsNull / positivity / negative-magnitude / null-pair checks (the Witt one assumed q null pairs and
    /// tested only even axes; NullPairCount is min(p, q)).
    /// </summary>
    public void RunSignatureRules()
    {
        var decisions = new DataStatistics(Trials);
        var values = new DataStatistics(Trials);
        var signs = _reference.Signs;
        var positive = _reference.PositiveAxes;
        var negative = _reference.NegativeAxes;
        var radical = _reference.RadicalAxes;
        var allAxes = Enumerable.Range(0, N).ToArray();

        for (var trial = 0; trial < Trials; trial++)
        {
            var decisionErrors = 0.0;
            var valueErrors = 0.0;
            var w = RandomWeight();

            var i = _random.Next(N);
            var f = _reference.Axis(i);
            decisionErrors += Guard(() => Decision(_space.Vector(f, w).IsNull(), signs[i] == 0.0));
            valueErrors += Guard(() => Math.Abs(_space.Vector(f, w).MagnitudeSquared() - w * w * signs[i]) / (w * w * f.DotProduct(f) * MetricNorm));

            var k = _random.Next(1, N + 1);
            var subset = RandomSubset(allAxes, k);
            var basis = FrameColumns(subset) * RandomRotation(k);
            var product = subset.Aggregate(1.0, (acc, axis) => acc * signs[axis]);
            var hadamard = w * w * Math.Pow(MetricNorm, k);
            for (var c = 0; c < k; c++) hadamard *= basis.Column(c).DotProduct(basis.Column(c));

            decisionErrors += Guard(() => Decision(_space.Subspace(basis, w).IsNull(), product == 0.0));
            valueErrors += Guard(() => Math.Abs(_space.Subspace(basis, w).MagnitudeSquared() - w * w * product) / hadamard);

            if (positive.Length > 0 && negative.Length > 0)
            {
                var p = positive[_random.Next(positive.Length)];
                var qn = negative[_random.Next(negative.Length)];
                var fp = _reference.Axis(p);
                var fq = _reference.Axis(qn);
                var u = fp + fq;

                decisionErrors += Guard(() =>
                {
                    var nullVector = _space.Vector(u, w);
                    return Decision(nullVector.IsNull(), true) + Decision(nullVector.IsOrthogonalTo(nullVector), true);
                });
                valueErrors += Guard(() => Math.Abs(_space.Vector(u, w).MagnitudeSquared()) / (w * w * u.DotProduct(u) * MetricNorm));

                var mixed = DenseMatrix.OfColumnVectors(fp, fq);
                decisionErrors += Guard(() => Decision(_space.Subspace(mixed, w).IsNull(), false));
                valueErrors += Guard(() => Math.Abs(_space.Subspace(mixed, w).Squared() - w * w)
                                           / (w * w * fp.DotProduct(fp) * fq.DotProduct(fq) * MetricNorm * MetricNorm));

                var others = positive.Where(x => x != p).ToArray();
                if (others.Length > 0)
                {
                    var fo = _reference.Axis(others[_random.Next(others.Length)]);
                    decisionErrors += Guard(() => Decision(_space.Subspace(DenseMatrix.OfColumnVectors(u, fo), w).IsNull(), true));
                }
            }

            if (radical.Length > 0 && N >= 2)
            {
                var r = radical[_random.Next(radical.Length)];
                var other = allAxes.Where(x => x != r).ElementAt(_random.Next(N - 1));
                var plane = DenseMatrix.OfColumnVectors(_reference.Axis(r), _reference.Axis(other));
                decisionErrors += Guard(() => Decision(_space.Subspace(plane, w).IsNull(), true));
            }

            decisions.Add(decisionErrors);
            values.Add(valueErrors);
        }

        _printResults("Signature rules: IsNull / IsOrthogonalTo decisions on frame constructions (wrong answers)", decisions);
        _printResults("Signature rules: MagnitudeSquared = w²·Π J of frame blades (relative)", values);
    }

    /// <summary>
    /// GetMetricCrossMatrix / GetMetricCrossVector / GetCrossGramMatrix against Q_AᵀM_refX (relative to ‖M‖‖X‖_F) on
    /// wide-range inputs (|x| ∈ 10^[−8, 8]), and bit identity with the documented 4-lane kernel: every entry must equal
    /// LaneDot((M·Q)_i, X_j), the vector product the matrix column, GetCrossGramMatrix(B) the cross matrix of B's
    /// basis, GetCrossGramMatrix(A) the (exactly symmetric) MetricGramMatrix.
    /// </summary>
    public void RunCrossMatrixKernels()
    {
        var accuracy = new DataStatistics(HeavyTrials);
        var bits = new DataStatistics(HeavyTrials);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var k = _random.Next(1, N + 1);
            var a = RandomBlade(k);
            var b = RandomBlade(_random.Next(1, N + 1));
            var m = _random.Next(1, 4);

            var x = new DenseMatrix(N, m);
            for (var c = 0; c < m; c++)
                x.SetColumn(c, QuadraticSpaceAccuracyChecks.RandomWideRangeArray(_random, N));

            accuracy.Add(Guard(() =>
            {
                var cross = a.GetMetricCrossMatrix(x);
                var err = (cross - a.BasisMatrix.TransposeThisAndMultiply(M) * x).FrobeniusNorm() / (MetricNorm * x.FrobeniusNorm());
                err += (a.GetCrossGramMatrix(b) - a.BasisMatrix.TransposeThisAndMultiply(M) * b.BasisMatrix).FrobeniusNorm() / MetricNorm;
                return err;
            }));

            bits.Add(Guard(() =>
            {
                var cross = a.GetMetricCrossMatrix(x);
                var mq = DenseMatrix.OfMatrix(_space.GetMetricWeightedColumnVectors(a.BasisMatrix));
                var mismatches = 0.0;

                for (var i = 0; i < k; i++)
                {
                    var row = mq.Column(i).ToArray();
                    for (var j = 0; j < m; j++)
                        if (cross[i, j] != QuadraticSpaceAccuracyChecks.LaneDot(row, x.Column(j).ToArray())) mismatches++;
                }

                var crossVector = a.GetMetricCrossVector(x.Column(0));
                for (var i = 0; i < k; i++)
                    if (crossVector[i] != cross[i, 0]) mismatches++;

                if (!ReferenceSubspace.SameValues(a.GetCrossGramMatrix(b), a.GetMetricCrossMatrix(b.BasisMatrix))) mismatches++;
                if (!ReferenceSubspace.SameValues(a.GetCrossGramMatrix(a), a.MetricGramMatrix)) mismatches++;
                if (!ReferenceSubspace.IsExactlySymmetric(a.MetricGramMatrix)) mismatches++;

                return mismatches;
            }));
        }

        _printResults("Metric cross products vs Q_AᵀM_refX (relative, wide-range X)", accuracy);
        _printResults("Metric cross products: bit identity with the 4-lane kernel (mismatching entries)", bits);
    }


    // =================================================================================================
    //  Linear maps
    // =================================================================================================

    /// <summary>
    /// The M-orthogonal projector family against P_ref = Q·G⁻¹·QᵀM_ref (κ(G) ≤ 1e4; the old tests only checked
    /// P² = P and proj + rej = v, which every oblique projector onto any subspace satisfies):
    /// GetProjectionMatrix, ProjectVector, ProjectColumnVectors, RejectVector = (I − P)v, ReflectVector and
    /// GetReflectionMatrix = 2P − I, GetReciprocalBasis = Q·G⁻¹, and (2P − I)ᵀM(2P − I) = M (an M-isometry even for
    /// degenerate M). Relative to max(1, ‖P_ref‖_F). Second line: k = 0 gives 0 and k = n gives I exactly.
    /// </summary>
    public void RunProjectorReference()
    {
        var stats = new DataStatistics(Trials);
        var edges = new DataStatistics(1);

        if (N >= 2)
        {
            for (var trial = 0; trial < Trials; trial++)
            {
                var k = _random.Next(1, N);
                var a = RandomBlade(k);
                var q = a.BasisMatrix;
                if (ReferenceProjector(q, out _) is not { } p)
                {
                    stats.Add(0.0);
                    continue;
                }

                var identity = DenseMatrix.CreateIdentity(N);
                var reflection = 2.0 * p - identity;
                var scale = Math.Max(1.0, p.FrobeniusNorm());
                var v = RandomVector();
                var x = RandomMatrix(N, 3);
                var vScale = scale * v.L2Norm();

                stats.Add(Guard(() =>
                {
                    var err = (a.GetProjectionMatrix() - p).FrobeniusNorm() / scale;
                    err += (a.ProjectVector(v) - p * v).L2Norm() / vScale;
                    err += (a.ProjectColumnVectors(x) - p * x).FrobeniusNorm() / (scale * x.FrobeniusNorm());
                    err += (a.RejectVector(v) - (v - p * v)).L2Norm() / vScale;
                    err += (a.ReflectVector(v) - reflection * v).L2Norm() / vScale;
                    err += (a.ReflectColumnVectors(x) - reflection * x).FrobeniusNorm() / (scale * x.FrobeniusNorm());
                    err += (a.GetReflectionMatrix() - reflection).FrobeniusNorm() / scale;

                    var reciprocal = q * ReferenceGram(q).Inverse();
                    err += (a.GetReciprocalBasis() - reciprocal).FrobeniusNorm() / Math.Max(1.0, reciprocal.FrobeniusNorm());

                    var r = a.GetReflectionMatrix();
                    err += (r.TransposeThisAndMultiply(M) * r - M).FrobeniusNorm() / (MetricNorm * Math.Max(1.0, Math.Pow(r.FrobeniusNorm(), 2)));
                    return err;
                }));
            }
        }

        var edgeErrors = Guard(() =>
        {
            var err = 0.0;
            err += _space.Scalar(RandomWeight()).GetProjectionMatrix().FrobeniusNorm() == 0.0 ? 0.0 : 1.0;

            var full = RandomBlade(N);
            err += ReferenceSubspace.SameValues(full.GetProjectionMatrix(), DenseMatrix.CreateIdentity(N)) ? 0.0 : 1.0;

            var v = RandomVector();
            err += ReferenceSubspace.SameValues(ReferenceSubspace.Column(full.ProjectVector(v)), ReferenceSubspace.Column(v)) ? 0.0 : 1.0;
            return err;
        });
        edges.Add(edgeErrors);

        _printResults("Projector family vs Q·G⁻¹·QᵀM_ref (projection, rejection, reflection, reciprocal basis, M-isometry)", stats);
        _printResults("Projector edge cases (k = 0 → 0, k = n → I exactly)", edges);
    }

    /// <summary>
    /// Subspace maps are outermorphisms: the result must be the blade w·(L q₁)∧…∧(L q_k) for L = a random dense map
    /// (MapUsing), P_B / I − P_B / 2P_B − I of a mirror B (ProjectSubspace, RejectSubspace, ReflectSubspace and
    /// ReflectInSubspace), I − c·n·nᵀM/⟨n, n⟩ (ReflectInHyperPlane c = 2, ProjectOnHyperPlane c = 1) and the row
    /// masks of ZeroOutFirstRows / ZeroOutLastRows, including rank loss (→ zero blade). Error = Plücker distance
    /// relative to |w|·max(1, ‖L‖_F)^k. The old tests checked validity, grade bounds and round trips only.
    /// </summary>
    public void RunOutermorphismReference()
    {
        var names = new[] { "MapUsing", "ProjectSubspace", "RejectSubspace", "ReflectSubspace / ReflectInSubspace", "ReflectInHyperPlane", "ProjectOnHyperPlane", "ZeroOutFirstRows / ZeroOutLastRows" };
        var stats = names.ToDictionary(name => name, _ => new DataStatistics(HeavyTrials));
        var counts = names.ToDictionary(name => name, _ => 0);

        void Add(string name, double error)
        {
            stats[name].Add(error);
            counts[name]++;
        }
        var identity = DenseMatrix.CreateIdentity(N);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var k = _random.Next(1, N + 1);
            var a = RandomBlade(k);
            var qa = a.BasisMatrix;
            var w = a.Weight;

            double Image(Matrix<double> map, TSubspace actual)
            {
                var expected = ReferenceSubspace.Blade(map * qa, w);
                var scale = Math.Abs(w) * Math.Pow(Math.Max(1.0, map.FrobeniusNorm()), k);
                return ReferenceSubspace.Error(ReferenceSubspace.Blade(actual), expected, scale);
            }

            var l = RandomMatrix(N, N);
            Add("MapUsing", Guard(() => Image(l, a.MapUsing(l))));

            if (N >= 2)
            {
                var mirror = RandomBlade(_random.Next(1, N));
                if (ReferenceProjector(mirror.BasisMatrix, out _) is { } p)
                {
                    Add("ProjectSubspace", Guard(() => Image(p, mirror.ProjectSubspace(a))));
                    Add("RejectSubspace", Guard(() => Image(identity - p, mirror.RejectSubspace(a))));
                    Add("ReflectSubspace / ReflectInSubspace", Guard(() =>
                        Image(2.0 * p - identity, mirror.ReflectSubspace(a)) + Image(2.0 * p - identity, a.ReflectInSubspace(mirror))));
                }
            }

            var normal = RandomVector();
            var metricNormal = M * normal;
            var normalSq = normal.DotProduct(metricNormal);
            if (Math.Abs(normalSq) > 1e-3 * MetricNorm * normal.DotProduct(normal))
            {
                var outer = normal.OuterProduct(metricNormal) / normalSq;
                Add("ReflectInHyperPlane", Guard(() => Image(identity - 2.0 * outer, a.ReflectInHyperPlane(normal))));
                Add("ProjectOnHyperPlane", Guard(() => Image(identity - outer, a.ProjectOnHyperPlane(normal))));
            }

            if (N >= 2)
            {
                var rows = _random.Next(1, N);
                var first = DenseMatrix.CreateIdentity(N);
                var last = DenseMatrix.CreateIdentity(N);
                for (var i = 0; i < rows; i++)
                {
                    first[i, i] = 0.0;
                    last[N - 1 - i, N - 1 - i] = 0.0;
                }

                Add("ZeroOutFirstRows / ZeroOutLastRows", Guard(() =>
                    Image(first, a.ZeroOutFirstRows(rows)) + Image(last, a.ZeroOutLastRows(rows))));
            }
        }

        foreach (var name in names)
            if (counts[name] > 0)
                _printResults($"{name} = outermorphism of the reference map (Plücker, relative)", stats[name]);
    }


    // =================================================================================================
    //  Geometric algebra
    // =================================================================================================

    /// <summary>
    /// Exact sign rules on the stored representation (bit for bit, basis untouched): reverse (−1)^(k(k−1)/2),
    /// grade involution (−1)^k, Clifford conjugate (product), Negative, Times, Divide, Clone, WithWeight and the
    /// scalar argument of GaReverse. The old tests applied each involution twice, which is the identity for any sign.
    /// </summary>
    public void RunInvolutionSigns()
    {
        var stats = new DataStatistics(HeavyTrials);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var k = _random.Next(0, N + 1);
            var a = RandomBlade(k);
            var w = a.Weight;
            var rev = ReferenceSubspace.ReverseSign(k);
            var inv = ReferenceSubspace.GradeInvolutionSign(k);

            double Same(TSubspace actual, double expectedWeight)
                => actual.Weight == expectedWeight && actual.SubspaceDimensions == k && ReferenceSubspace.SameValues(actual.BasisMatrix, a.BasisMatrix) ? 0.0 : 1.0;

            stats.Add(Guard(() =>
                Same(a.GaReverse(), rev * w)
                + Same(a.GaGradeInvolution(), inv * w)
                + Same(a.GaCliffordConjugate(), rev * inv * w)
                + Same(a.GaReverse(2.0), rev * 2.0 * w)
                + Same(a.Negative(), -w)
                + Same(a.Times(3.0), 3.0 * w)
                + Same(a.Divide(4.0), w / 4.0)
                + Same(a.Clone(), w)
                + Same(a.WithWeight(7.0), 7.0)));
        }

        _printResults("Involution and scaling sign rules (bit-exact weight, unchanged basis)", stats);
    }

    /// <summary>
    /// GaOp and DirectSum against the wedge Plücker coordinates of [Q_A | Q_B]·w_A w_B for every pair of grades
    /// (a + b &gt; n → zero blade, scalars scale), anticommutation B∧A = (−1)^(ab)·A∧B, the three-operand DirectSum,
    /// and linearly dependent operands → zero. The old tests checked grades and |w₁₂| = |w₂₁| on basis vectors.
    /// </summary>
    public void RunOuterProductReference()
    {
        var wedge = new DataStatistics(HeavyTrials);
        var anti = new DataStatistics(HeavyTrials);
        var dependent = new DataStatistics(HeavyTrials);
        var dependentCount = 0;

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var ga = _random.Next(0, N + 1);
            var gb = _random.Next(0, Math.Min(N, N - ga + 1) + 1);
            var a = RandomBlade(ga);
            var b = RandomBlade(gb);
            var scale = Math.Abs(a.Weight * b.Weight);

            var expected = Wedge(a, b);
            wedge.Add(Guard(() =>
                ReferenceSubspace.Error(ReferenceSubspace.Blade(a.GaOp(b)), expected, scale)
                + ReferenceSubspace.Error(ReferenceSubspace.Blade(a.DirectSum(b)), expected, scale)));

            var sign = (ga * gb) % 2 == 0 ? 1.0 : -1.0;
            anti.Add(Guard(() => ReferenceSubspace.Error(ReferenceSubspace.Blade(b.GaOp(a)), expected.Scale(sign), scale)));

            var gc = _random.Next(0, 3);
            if (ga + gb + gc <= N)
            {
                var c = RandomBlade(gc);
                var expected3 = ReferenceSubspace.Blade(ReferenceSubspace.Concat(N, a.BasisMatrix, b.BasisMatrix, c.BasisMatrix), a.Weight * b.Weight * c.Weight);
                wedge.Add(Guard(() => ReferenceSubspace.Error(ReferenceSubspace.Blade(a.DirectSum(b, c)), expected3, scale * Math.Abs(c.Weight))));
            }

            if (ga >= 1 && gb >= 1 && ga + gb <= N)
            {
                var basis = ReferenceSubspace.Concat(N, ReferenceSubspace.Columns(a.BasisMatrix, 0, 1), RandomMatrix(N, gb - 1));
                var shared = _space.Subspace(basis, RandomWeight());
                dependent.Add(Guard(() => ReferenceSubspace.Error(ReferenceSubspace.Blade(a.GaOp(shared)), ReferenceBlade.Zero, Math.Abs(a.Weight * shared.Weight))));
                dependentCount++;
            }
        }

        _printResults("GaOp / DirectSum = w_A w_B·Q_A∧Q_B (Plücker, all grade pairs)", wedge);
        _printResults("GaOp anticommutation B∧A = (−1)^(ab)·A∧B (Plücker)", anti);
        if (dependentCount > 0)
            _printResults("GaOp of linearly dependent blades = 0", dependent);
    }

    private ReferenceBlade Wedge(TSubspace a, TSubspace b)
    {
        var ga = a.SubspaceDimensions;
        var gb = b.SubspaceDimensions;

        if (ga + gb > N) return ReferenceBlade.Zero;
        if (ga == 0) return ReferenceSubspace.Blade(b).Scale(a.Weight);
        if (gb == 0) return ReferenceSubspace.Blade(a).Scale(b.Weight);

        return ReferenceSubspace.Blade(ReferenceSubspace.Concat(N, a.BasisMatrix, b.BasisMatrix), a.Weight * b.Weight);
    }

    /// <summary>
    /// Contractions against the independent reference A⌋B = (M̃A)⌋_E B and A⌊B = (B̃⌋Ã)~ for all grade pairs a ≤ b ≤ 7:
    /// LeftContraction, GaLcp and GaFdp; RightContraction, GaRcp and GaFdp; InnerProduct and GaSp (equal grades the
    /// scalar product, different grades 0); B⌋A = 0 for a &lt; b; VectorLeftContraction v⌋B and VectorRightContraction
    /// B⌊v = (−1)^(b−1)·v⌋B. Every fourth A has a vector M-orthogonal to B (exact zero). Relative to
    /// |w_A w_B|·‖M‖^a. The old tests checked grades only (and InnerProduct symmetry).
    /// </summary>
    public void RunContractionReference()
    {
        var left = new DataStatistics(HeavyTrials);
        var right = new DataStatistics(HeavyTrials);
        var scalar = new DataStatistics(HeavyTrials);
        var vector = new DataStatistics(HeavyTrials);
        var maxGrade = Math.Min(N, 7);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var gb = _random.Next(0, maxGrade + 1);
            var ga = _random.Next(0, gb + 1);
            var b = RandomBlade(gb);
            var a = RandomBlade(ga);

            if (ga >= 1 && gb >= 1 && trial % 4 == 0)
            {
                if (ReferenceProjector(b.BasisMatrix, out _) is { } pb)
                {
                    var basis = DenseMatrix.OfMatrix(a.BasisMatrix);
                    var first = basis.Column(0);
                    basis.SetColumn(0, first - pb * first);
                    if (basis.Column(0).L2Norm() > 1e-3)
                        a = _space.Subspace(basis, a.Weight);
                }
            }

            ga = a.SubspaceDimensions;
            var bladeB = ReferenceSubspace.Blade(b);
            var expectedLeft = ReferenceSubspace.LeftContraction(N, LoweredBlade(a), bladeB);
            var scale = Math.Abs(a.Weight * b.Weight) * GramScale(ga);

            left.Add(Guard(() =>
            {
                var err = ReferenceSubspace.Error(ReferenceSubspace.Blade(a.LeftContraction(b)), expectedLeft, scale);
                err += ReferenceSubspace.Error(ReferenceSubspace.Blade(a.GaLcp(b)), expectedLeft, scale);
                err += ReferenceSubspace.Error(ReferenceSubspace.Blade(a.GaFdp(b)), expectedLeft, scale);

                if (ga < gb)
                    err += ReferenceSubspace.Error(ReferenceSubspace.Blade(b.LeftContraction(a)), ReferenceBlade.Zero, Math.Abs(a.Weight * b.Weight) * GramScale(gb));

                return err;
            }));

            var rightSign = ReferenceSubspace.ReverseSign(gb - ga) * ReferenceSubspace.ReverseSign(ga) * ReferenceSubspace.ReverseSign(gb);
            var expectedRight = expectedLeft.Scale(rightSign);

            right.Add(Guard(() =>
            {
                var err = ReferenceSubspace.Error(ReferenceSubspace.Blade(b.RightContraction(a)), expectedRight, scale);
                err += ReferenceSubspace.Error(ReferenceSubspace.Blade(b.GaRcp(a)), expectedRight, scale);
                if (ga < gb)
                {
                    err += ReferenceSubspace.Error(ReferenceSubspace.Blade(b.GaFdp(a)), expectedRight, scale);
                    err += ReferenceSubspace.Error(ReferenceSubspace.Blade(a.RightContraction(b)), ReferenceBlade.Zero, scale);
                }

                return err;
            }));

            scalar.Add(Guard(() =>
            {
                if (ga != gb)
                    return Math.Abs(a.InnerProduct(b)) + Math.Abs(a.GaSp(b).Weight);

                var expected = expectedLeft.Coordinates[0];
                return Math.Abs(a.InnerProduct(b) - expected) / scale
                       + Math.Abs(b.InnerProduct(a) - expected) / scale
                       + Math.Abs(a.GaSp(b).Weight - expected) / scale;
            }));

            var gv = _random.Next(0, N + 1);
            var target = RandomBlade(gv);
            var v = RandomVector();
            var lowered = ReferenceSubspace.Blade(ReferenceSubspace.Column(M * v), 1.0);
            var expectedVector = ReferenceSubspace.LeftContraction(N, lowered, ReferenceSubspace.Blade(target));
            var vectorScale = Math.Abs(target.Weight) * MetricNorm * v.L2Norm();
            var vectorSign = gv >= 1 && (gv - 1) % 2 != 0 ? -1.0 : 1.0;

            vector.Add(Guard(() =>
                ReferenceSubspace.Error(ReferenceSubspace.Blade(target.VectorLeftContraction(v)), expectedVector, vectorScale)
                + ReferenceSubspace.Error(ReferenceSubspace.Blade(target.VectorRightContraction(v)), expectedVector.Scale(vectorSign), vectorScale)));
        }

        _printResults("LeftContraction / GaLcp / GaFdp = (M̃A)⌋_E B (Plücker, grades ≤ 7)", left);
        _printResults("RightContraction / GaRcp / GaFdp = (B̃⌋Ã)~ (Plücker)", right);
        _printResults("InnerProduct / GaSp = scalar product (relative)", scalar);
        _printResults("VectorLeftContraction / VectorRightContraction (Plücker)", vector);
    }

    /// <summary>
    /// Duality against the reference contraction with I = e₀∧…∧e_(n−1):
    /// GaUndual = A⌋I = (M̃A)⌋_E I (also degenerate metrics, with a scaling factor); HodgeDual = (−1)^(k(k−1)/2)·A⌋_E I,
    /// HodgeUndual∘HodgeDual = HodgeDual∘HodgeUndual = identity (Plücker, not span), GetHodgeDualData (orthonormal,
    /// ⟂ Q, Plücker of the dual) and the hyperplane normal (k = n − 1); GaDual = (−1)^(n(n−1)/2)/det M·A⌋I with
    /// GaUndual∘GaDual = identity for non-degenerate M, InvalidOperationException for degenerate M.
    /// </summary>
    public void RunDualityReference()
    {
        var undual = new DataStatistics(HeavyTrials);
        var hodge = new DataStatistics(HeavyTrials);
        var dual = new DataStatistics(HeavyTrials);
        var pseudoscalar = ReferenceSubspace.Pseudoscalar(N);
        var determinant = ReferenceSubspace.Determinant(M);
        var metricConditioning = MetricNorm * Math.Max(1.0, _reference.MetricPseudoInverse.L2Norm());

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var k = _random.Next(0, N + 1);
            var a = RandomBlade(k);
            var w = a.Weight;
            var blade = ReferenceSubspace.Blade(a);

            var expectedUndual = ReferenceSubspace.LeftContraction(N, LoweredBlade(a), pseudoscalar);
            var undualScale = Math.Abs(w) * GramScale(k);

            undual.Add(Guard(() =>
                ReferenceSubspace.Error(ReferenceSubspace.Blade(a.GaUndual()), expectedUndual, undualScale)
                + ReferenceSubspace.Error(ReferenceSubspace.Blade(a.GaUndual(2.5)), expectedUndual.Scale(2.5), 2.5 * undualScale)));

            var expectedHodge = ReferenceSubspace.LeftContraction(N, blade, pseudoscalar).Scale(ReferenceSubspace.ReverseSign(k));
            var scale = Math.Abs(w);

            hodge.Add(Guard(() =>
            {
                var err = ReferenceSubspace.Error(ReferenceSubspace.Blade(a.HodgeDual()), expectedHodge, scale);
                err += ReferenceSubspace.Error(ReferenceSubspace.Blade(a.HodgeDual().HodgeUndual()), blade, scale);
                err += ReferenceSubspace.Error(ReferenceSubspace.Blade(a.HodgeUndual().HodgeDual()), blade, scale);

                if (k > 0 && k < N)
                {
                    var (dualWeight, dualBasis) = a.GetHodgeDualData();
                    err += ReferenceSubspace.Error(ReferenceSubspace.Blade(dualBasis, dualWeight), expectedHodge, scale);
                    err += (dualBasis.TransposeThisAndMultiply(dualBasis) - DenseMatrix.CreateIdentity(N - k)).FrobeniusNorm();
                    err += a.BasisMatrix.TransposeThisAndMultiply(dualBasis).FrobeniusNorm();
                }

                if (k == N - 1 && N >= 2)
                    err += ReferenceSubspace.Error(ReferenceSubspace.Blade(ReferenceSubspace.Column(a.GetEuclideanOrientedHyperplaneNormal()), 1.0), expectedHodge, scale);

                return err;
            }));

            if (_reference.IsNonDegenerate)
            {
                var factor = ReferenceSubspace.ReverseSign(N) / determinant;
                dual.Add(Guard(() =>
                    ReferenceSubspace.Error(ReferenceSubspace.Blade(a.GaDual()), expectedUndual.Scale(factor), undualScale * Math.Abs(factor))
                    + ReferenceSubspace.Error(ReferenceSubspace.Blade(a.GaDual().GaUndual()), blade, scale * metricConditioning)));
            }
            else
            {
                dual.Add(QuadraticSpaceAccuracyChecks.ExpectThrows<InvalidOperationException>(() => a.GaDual()));
            }
        }

        _printResults("GaUndual = A⌋I = (M̃A)⌋_E I (Plücker, degenerate metrics included)", undual);
        _printResults("HodgeDual = (−1)^(k(k−1)/2)·A⌋_E I, HodgeUndual inverse, GetHodgeDualData, hyperplane normal", hodge);
        _printResults(_reference.IsNonDegenerate
            ? "GaDual = A⌋I⁻¹ and GaUndual(GaDual(A)) = A (Plücker)"
            : "GaDual throws InvalidOperationException (degenerate metric)", dual);
    }

    /// <summary>
    /// Complement(s) = M-orthogonal complement {x : QᵀM_ref x = 0}: dimension n − rank(M_ref Q) (larger than n − k when
    /// A meets the radical), QᵀM C = 0 (relative), orthonormal basis, weight s, and det[Q | C] &gt; 0 whenever the
    /// complement is exact (the documented orientation; the old Canonical/Sylvester tests skipped degenerate metrics and
    /// none checked the orientation or the weight). k = 0 → Pseudoscalar(s), k = n → Scalar(s).
    /// </summary>
    public void RunComplementReference()
    {
        var stats = new DataStatistics(HeavyTrials);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var k = _random.Next(0, N + 1);
            var a = RandomBlade(k);
            var s = RandomWeight();

            stats.Add(Guard(() =>
            {
                var c = a.Complement(s);

                if (k == 0)
                    return ReferenceSubspace.Error(ReferenceSubspace.Blade(c), ReferenceSubspace.Pseudoscalar(N).Scale(s), Math.Abs(s));

                if (k == N)
                    return ReferenceSubspace.Error(ReferenceSubspace.Blade(c), new ReferenceBlade(0, [s]), Math.Abs(s));

                var q = a.BasisMatrix;
                var mq = M * q;
                var sv = mq.Svd(computeVectors: false).S;
                var rank = sv.Count(x => x > 1e-9 * MetricNorm);
                var expectedDimensions = N - rank;

                double err = Math.Abs(c.SubspaceDimensions - expectedDimensions);
                err += Math.Abs(c.Weight - s) / Math.Abs(s);

                if (c.SubspaceDimensions > 0)
                {
                    var basis = c.BasisMatrix;
                    err += mq.TransposeThisAndMultiply(basis).FrobeniusNorm() / MetricNorm;
                    err += (basis.TransposeThisAndMultiply(basis) - DenseMatrix.CreateIdentity(c.SubspaceDimensions)).FrobeniusNorm();

                    if (rank == k && c.SubspaceDimensions == N - k)
                        err += ReferenceSubspace.Determinant(ReferenceSubspace.Concat(N, q, basis)) > 0.0 ? 0.0 : 1.0;
                }

                return err;
            }));
        }

        _printResults("Complement: M-orthogonal, dimension n − rank(MQ), weight, det[Q|C] > 0", stats);
    }

    /// <summary>
    /// For non-null blades (|det G|/‖M‖^k &gt; 1e-6): GaInverse = GetReciprocalSubspace = GaHermitianInverse =
    /// (−1)^(k(k−1)/2)/(w²det G)·A (Plücker, relative to κ(G)), A⌋A⁻¹ = 1, GaHermitianConjugate = sign(det G)·Ã.
    /// Contracts: a null blade (frame null vector or radical axis) makes GaInverse and GetReciprocalSubspace throw
    /// InvalidOperationException and GaHermitianConjugate zero; a zero-weight blade has no reciprocal.
    /// The old tests used ⟨A, A⁻¹⟩ = 1 only, which a wrong orientation of A⁻¹ in its own span also satisfies for k = 1.
    /// </summary>
    public void RunInverseReference()
    {
        var values = new DataStatistics(HeavyTrials);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var k = _random.Next(0, N + 1);
            var a = RandomBlade(k);
            var q = a.BasisMatrix;
            var w = a.Weight;
            var det = ReferenceGramDeterminant(q);

            if (k > 0 && !(Math.Abs(det) / GramScale(k) > 1e-6))
            {
                values.Add(0.0);
                continue;
            }

            var conditioning = k == 0 ? 1.0 : ReferenceSubspace.ConditionNumber(ReferenceGram(q));
            var blade = ReferenceSubspace.Blade(a);
            var expected = blade.Scale(ReferenceSubspace.ReverseSign(k) / (w * w * det));
            var scale = expected.Norm;
            var conjugate = blade.Scale(Math.Sign(det) * ReferenceSubspace.ReverseSign(k));

            values.Add(Guard(() =>
            {
                var err = ReferenceSubspace.Error(ReferenceSubspace.Blade(a.GaInverse()), expected, scale);
                err += ReferenceSubspace.Error(ReferenceSubspace.Blade(a.GetReciprocalSubspace()), expected, scale);
                err += ReferenceSubspace.Error(ReferenceSubspace.Blade(a.GaHermitianInverse()), expected, scale);
                err += Math.Abs(a.LeftContraction(a.GaInverse()).Weight - 1.0);
                err += ReferenceSubspace.Error(ReferenceSubspace.Blade(a.GaHermitianConjugate()), conjugate, Math.Abs(w));
                return err / conditioning;
            }));
        }

        _printResults("GaInverse / GetReciprocalSubspace / GaHermitianInverse / GaHermitianConjugate (Plücker, relative to κ(G))", values);

        var contracts = new DataStatistics(1);
        var errors = 0.0;

        var nullVector = NullVectorOrDefault();
        if (nullVector is not null)
        {
            var n = _space.Vector(nullVector, RandomWeight());
            errors += QuadraticSpaceAccuracyChecks.ExpectThrows<InvalidOperationException>(() => n.GaInverse());
            errors += QuadraticSpaceAccuracyChecks.ExpectThrows<InvalidOperationException>(() => n.GetReciprocalSubspace());
            errors += Guard(() => n.GaHermitianConjugate().Weight == 0.0 ? 0.0 : 1.0);
        }

        var zero = UnitBasisBlade(Math.Min(2, N), 1.0).WithWeight(0.0);
        errors += QuadraticSpaceAccuracyChecks.ExpectThrows<InvalidOperationException>(() => zero.GetReciprocalSubspace());
        errors += QuadraticSpaceAccuracyChecks.ExpectThrows<InvalidOperationException>(() => zero.GaInverse());

        contracts.Add(errors);
        _printResults("Inverse contracts (null and zero-weight blades throw, conjugate of null is 0)", contracts);
    }

    /// <summary>A null vector of the reference frame (f_p + f_q, or a radical axis), or null for definite metrics.</summary>
    private Vector<double>? NullVectorOrDefault()
    {
        if (_reference.PositiveAxes.Length > 0 && _reference.NegativeAxes.Length > 0)
            return _reference.Axis(_reference.PositiveAxes[0]) + _reference.Axis(_reference.NegativeAxes[0]);

        return _reference.RadicalAxes.Length > 0 ? _reference.Axis(_reference.RadicalAxes[0]) : null;
    }

    /// <summary>
    /// GaExp of a 2-blade A with A² = −w²det G_ref: (cos α, A·sin α/α) for A² &lt; 0 and (cosh α, A·sinh α/α) for A² &gt; 0,
    /// α = √|A²| ≤ 2 (weights scaled by 1/‖M‖), all metrics including degenerate ones (the old Sylvester/Canonical
    /// tests skipped them; Euclidean/Witt only checked for NaN). Error = |s − s_ref|/max(1, |s_ref|) + Plücker error.
    /// Non-2-blades throw InvalidOperationException.
    /// </summary>
    public void RunGaExpReference()
    {
        if (N < 2) return;

        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var a = UnitBasisBlade(2, RandomSign() * 2.0 * _random.NextDouble() / MetricNorm);
            var w = a.Weight;
            var square = -w * w * ReferenceGramDeterminant(a.BasisMatrix);
            var alpha = Math.Sqrt(Math.Abs(square));

            double expectedScalar, factor;
            if (alpha < 1e-8)
            {
                expectedScalar = 1.0;
                factor = 1.0;
            }
            else if (square < 0.0)
            {
                expectedScalar = Math.Cos(alpha);
                factor = Math.Sin(alpha) / alpha;
            }
            else
            {
                expectedScalar = Math.Cosh(alpha);
                factor = Math.Sinh(alpha) / alpha;
            }

            var expectedBlade = ReferenceSubspace.Blade(a).Scale(factor);

            stats.Add(Guard(() =>
            {
                var (s, b) = a.GaExp();
                return Math.Abs(s - expectedScalar) / Math.Max(1.0, Math.Abs(expectedScalar))
                       + ReferenceSubspace.Error(ReferenceSubspace.Blade(b), expectedBlade, Math.Max(Math.Abs(w * factor), double.Epsilon));
            }));
        }

        var contract = new DataStatistics(1);
        contract.Add(QuadraticSpaceAccuracyChecks.ExpectThrows<InvalidOperationException>(() => RandomBlade(1).GaExp()));

        _printResults("GaExp = (cos/cosh α, A·sin/sinh α/α) with α² = |w²det G_ref| (relative)", stats);
        _printResults("GaExp of a non-2-blade throws InvalidOperationException", contract);
    }


    // =================================================================================================
    //  Subspace algebra
    // =================================================================================================

    /// <summary>
    /// Constructed pairs A = span(C, X), B = span(C, Y) with random non-orthonormal bases (C, X, Y orthonormal blocks,
    /// r = dim C ≥ 0): Join = span(C, X, Y), Meet = span(C) (zero blade for r = 0), SymmetricDifference = span(X, Y)
    /// (zero for equal spans), each with unit weight; Union/Intersection identical to Join/Meet; DirectSum = 0 for r ≥ 1.
    /// Error = |dim − expected| + ‖Q Qᵀ − P_ref‖_F + |w − 1|. The old tests used two coordinate axes.
    /// </summary>
    public void RunSetOperationsReference()
    {
        if (N < 2) return;

        var join = new DataStatistics(HeavyTrials);
        var meet = new DataStatistics(HeavyTrials);
        var symmetric = new DataStatistics(HeavyTrials);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            int r, xa, yb;
            do
            {
                r = _random.Next(0, N + 1);
                xa = _random.Next(0, N - r + 1);
                yb = _random.Next(0, N - r - xa + 1);
            } while (r + xa == 0 || r + yb == 0);

            var total = r + xa + yb;
            var w = OrthonormalColumns(total);
            var c = ReferenceSubspace.Columns(w, 0, r);
            var x = ReferenceSubspace.Columns(w, r, xa);
            var y = ReferenceSubspace.Columns(w, r + xa, yb);

            var a = _space.Subspace(ReferenceSubspace.Concat(N, c, x) * RandomMatrix(r + xa, r + xa), RandomWeight());
            var b = _space.Subspace(ReferenceSubspace.Concat(N, c, y) * RandomMatrix(r + yb, r + yb), RandomWeight());

            join.Add(Guard(() =>
            {
                var result = a.Join(b);
                var err = SpanError(result, total, ReferenceSubspace.SpanProjector(w));
                err += SameBlade(a.Union(b), result);
                if (r >= 1)
                    err += ReferenceSubspace.Error(ReferenceSubspace.Blade(a.DirectSum(b)), ReferenceBlade.Zero, Math.Abs(a.Weight * b.Weight));
                return err;
            }));

            meet.Add(Guard(() =>
            {
                var result = a.Meet(b);
                var err = r == 0 ? ZeroBladeError(result) : SpanError(result, r, ReferenceSubspace.SpanProjector(c));
                err += SameBlade(a.Intersection(b), result);
                return err;
            }));

            symmetric.Add(Guard(() =>
            {
                var result = a.SymmetricDifference(b);
                if (xa + yb == 0) return ZeroBladeError(result);
                return SpanError(result, xa + yb, ReferenceSubspace.SpanProjector(ReferenceSubspace.Concat(N, x, y)));
            }));
        }

        _printResults("Join = span(A ∪ B) with unit weight (constructed intersections)", join);
        _printResults("Meet = span(A ∩ B) with unit weight (constructed intersections)", meet);
        _printResults("SymmetricDifference = join ⊖ meet with unit weight", symmetric);
    }

    private static double SpanError(QuadraticSubspaceBase actual, int expectedDimensions, Matrix<double> expectedProjector)
    {
        if (actual.SubspaceDimensions != expectedDimensions)
            return 1.0 + Math.Abs(actual.SubspaceDimensions - expectedDimensions);

        var q = actual.BasisMatrix;
        return (ReferenceSubspace.SpanProjector(q) - expectedProjector).FrobeniusNorm() + Math.Abs(actual.Weight - 1.0);
    }

    private static double ZeroBladeError(QuadraticSubspaceBase actual)
        => actual.SubspaceDimensions == 0 && actual.Weight == 0.0 ? 0.0 : 1.0;

    private static double SameBlade(QuadraticSubspaceBase actual, QuadraticSubspaceBase expected)
        => actual.Weight == expected.Weight && ReferenceSubspace.SameValues(actual.BasisMatrix, expected.BasisMatrix) ? 0.0 : 1.0;

    /// <summary>
    /// AddSubspace / SubtractSubspace are the coordinate sums p(A) ± p(B) whenever the sum is a blade: any two scalars,
    /// vectors, hyperplanes (k = n − 1, through the oriented normals) and pseudoscalars, and parallel k-blades of
    /// any grade (B = s·A re-based, both orientations). Non-parallel k-blades (2 ≤ k ≤ n − 2) and different grades
    /// throw InvalidOperationException. The old tests used A.WithWeight(w₁) + A.WithWeight(w₂) on the same basis.
    /// </summary>
    public void RunAdditionReference()
    {
        var values = new DataStatistics(HeavyTrials);
        var grades = new[] { 0, 1, N - 1, N };

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            TSubspace a, b;
            if (trial % 5 < 4)
            {
                var k = Math.Max(0, grades[trial % 5]);
                a = RandomBlade(k);
                b = RandomBlade(k);
            }
            else
            {
                var k = _random.Next(1, N + 1);
                a = RandomBlade(k);
                b = a.RandomizeBasis(_random).WithScaledWeight(RandomSign() * (0.5 + _random.NextDouble()));
            }

            var bladeA = ReferenceSubspace.Blade(a);
            var bladeB = ReferenceSubspace.Blade(b);
            var scale = Math.Abs(a.Weight) + Math.Abs(b.Weight);

            values.Add(Guard(() =>
                ReferenceSubspace.Error(ReferenceSubspace.Blade(a.AddSubspace(b)), bladeA.Add(bladeB), scale)
                + ReferenceSubspace.Error(ReferenceSubspace.Blade(a.SubtractSubspace(b)), bladeA.Add(bladeB, -1.0), scale)));
        }

        _printResults("AddSubspace / SubtractSubspace = p(A) ± p(B) (Plücker; k ∈ {0, 1, n−1, n} and parallel blades)", values);

        var contracts = new DataStatistics(1);
        var errors = 0.0;

        for (var k = 2; k <= N - 2; k++)
        {
            var grade = k;
            errors += QuadraticSpaceAccuracyChecks.ExpectThrows<InvalidOperationException>(() => RandomBlade(grade).AddSubspace(RandomBlade(grade)));
            errors += QuadraticSpaceAccuracyChecks.ExpectThrows<InvalidOperationException>(() => RandomBlade(grade).SubtractSubspace(RandomBlade(grade)));
        }

        if (N >= 2)
            errors += QuadraticSpaceAccuracyChecks.ExpectThrows<InvalidOperationException>(() => RandomBlade(1).AddSubspace(RandomBlade(2)));

        contracts.Add(errors);
        _printResults("AddSubspace contracts (non-parallel and mixed grades throw)", contracts);
    }

    /// <summary>
    /// Factorizations are checked by multiplying back (Plücker, relative to |w|):
    /// FactorOutVector(v ∈ A) = B with B∧v = A; FactorOut(C ⊆ A) = B with B∧C = A (also m = 0 and m = k);
    /// FactorOutProjectionOfVector(v) = B with B∧(P_ref v) = A; InverseProjectionOfVector(v) = P v/⟨P v, P v⟩
    /// (κ(G) ≤ 1e4). Contracts: v ∉ A, C ⊄ A and a scalar subspace throw InvalidOperationException.
    /// The old tests checked the grade of the result.
    /// </summary>
    public void RunFactorizationReference()
    {
        var vectorStats = new DataStatistics(HeavyTrials);
        var subspaceStats = new DataStatistics(HeavyTrials);
        var projectionStats = new DataStatistics(HeavyTrials);
        var contracts = new DataStatistics(HeavyTrials);
        var projectionCount = 0;
        var contractCount = 0;

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var k = _random.Next(1, N + 1);
            var a = RandomBlade(k);
            var q = a.BasisMatrix;
            var blade = ReferenceSubspace.Blade(a);
            var scale = Math.Abs(a.Weight);

            var v = q * QuadraticSpaceAccuracyChecks.RandomVector(_random, k);
            vectorStats.Add(Guard(() =>
            {
                var b = a.FactorOutVector(v);
                return Decision(b.SubspaceDimensions == k - 1, true)
                       + ReferenceSubspace.Error(WedgeWithColumns(b, ReferenceSubspace.Column(v), 1.0), blade, scale);
            }));

            var m = _random.Next(0, k + 1);
            var u = m == 0 ? new DenseMatrix(k, 0) : DenseMatrix.OfMatrix(QuadraticSpaceAccuracyChecks.RandomOrthonormalColumns(_random, k, m));
            var wc = RandomWeight();
            subspaceStats.Add(Guard(() =>
            {
                var c = m == 0 ? _space.Scalar(wc) : _space.Subspace(q * u, wc, assumeOrthonormal: true);
                var b = a.FactorOut(c);
                return ReferenceSubspace.Error(WedgeWithColumns(b, c.BasisMatrix, c.Weight), blade, scale);
            }));

            var x = RandomVector();
            if (ReferenceProjector(q, out _) is { } p)
            {
                var px = p * x;
                if (px.L2Norm() > 1e-3 * x.L2Norm())
                {
                    projectionStats.Add(Guard(() =>
                    {
                        var err = ReferenceSubspace.Error(WedgeWithColumns(a.FactorOutProjectionOfVector(x), ReferenceSubspace.Column(px), 1.0), blade, scale);

                        var normSq = px.DotProduct(M * px);
                        if (Math.Abs(normSq) > 1e-3 * MetricNorm * px.DotProduct(px))
                        {
                            var expected = px / normSq;
                            err += (a.InverseProjectionOfVector(x).ToVector() - expected).L2Norm() / expected.L2Norm();
                        }

                        return err;
                    }));
                    projectionCount++;
                }
            }

            if (k < N)
            {
                var outside = v + OrthogonalUnitVector(q) * Math.Max(v.L2Norm(), 1.0);
                contracts.Add(
                    QuadraticSpaceAccuracyChecks.ExpectThrows<InvalidOperationException>(() => a.FactorOutVector(outside))
                    + QuadraticSpaceAccuracyChecks.ExpectThrows<InvalidOperationException>(() => a.FactorOut(_space.Vector(outside)))
                    + QuadraticSpaceAccuracyChecks.ExpectThrows<InvalidOperationException>(() => _space.Scalar(2.0).FactorOutVector(v)));
                contractCount++;
            }
        }

        _printResults("FactorOutVector: B∧v = A (Plücker)", vectorStats);
        _printResults("FactorOut(C ⊆ A): B∧C = A (Plücker, m = 0 … k)", subspaceStats);
        if (projectionCount > 0)
            _printResults("FactorOutProjectionOfVector: B∧(P v) = A; InverseProjectionOfVector = P v/⟨P v, P v⟩", projectionStats);
        if (contractCount > 0)
            _printResults("Factorization contracts (v ∉ A, C ⊄ A, scalar subspace throw)", contracts);
    }

    private ReferenceBlade WedgeWithColumns(QuadraticSubspaceBase b, Matrix<double> columns, double columnsWeight)
        => b.SubspaceDimensions == 0
            ? columns.ColumnCount == 0
                ? new ReferenceBlade(0, [b.Weight * columnsWeight])
                : ReferenceSubspace.Blade(columns, b.Weight * columnsWeight)
            : ReferenceSubspace.Blade(ReferenceSubspace.Concat(N, b.BasisMatrix, columns), b.Weight * columnsWeight);

    /// <summary>
    /// Relations on distinct objects (the old tests compared a subspace with itself, which ReferenceEquals
    /// short-circuits): A′ = A re-based is the same blade (Plücker), IsSameSpan / IsSameOrientedSpan / IsSameSubspace,
    /// GetRelativeScale(A′) = 1, −1 for −A′, s for s·A′; a 0.01-rad perturbation is a different span; Contains(C ⊆ A)
    /// and not a perturbed C; ContainsVector inside and 0.01 outside; IsOrthogonalTo for M-orthogonal frame blocks
    /// (true) and a non-null blade with itself (false).
    /// </summary>
    public void RunOrientationAndIncidenceReference()
    {
        var decisions = new DataStatistics(HeavyTrials);
        var values = new DataStatistics(HeavyTrials);
        var nonNullAxes = _reference.PositiveAxes.Concat(_reference.NegativeAxes).ToArray();

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var k = _random.Next(1, N + 1);
            var a = RandomBlade(k);
            var q = a.BasisMatrix;
            var s = RandomSign() * (1.5 + _random.NextDouble());

            values.Add(Guard(() =>
            {
                var rebased = a.RandomizeBasis(_random);
                var err = ReferenceSubspace.Error(ReferenceSubspace.Blade(rebased), ReferenceSubspace.Blade(a), Math.Abs(a.Weight));
                err += Math.Abs(a.GetRelativeScale(rebased) - 1.0);
                err += Math.Abs(a.GetRelativeScale(a.Negative().RandomizeBasis(_random)) + 1.0);
                err += Math.Abs(a.Times(s).RandomizeBasis(_random).GetRelativeScale(a) - s) / Math.Abs(s);
                return err;
            }));

            decisions.Add(Guard(() =>
            {
                var rebased = a.RandomizeBasis(_random);
                var negative = a.Negative().RandomizeBasis(_random);
                var err = Decision(a.IsSameSpan(rebased), true)
                          + Decision(a.IsSameOrientedSpan(rebased), true)
                          + Decision(a.IsSameSubspace(rebased), true)
                          + Decision(a.IsNegativeSubspace(negative), true)
                          + Decision(a.IsSameOrientedSpan(negative), false)
                          + Decision(a.IsSameSubspace(a.Times(s).RandomizeBasis(_random)), false);

                var inside = q * QuadraticSpaceAccuracyChecks.RandomVector(_random, k);
                err += Decision(a.ContainsVector(inside), true);

                var m = _random.Next(1, k + 1);
                var sub = _space.Subspace(q * QuadraticSpaceAccuracyChecks.RandomOrthonormalColumns(_random, k, m), RandomWeight(), assumeOrthonormal: true);
                err += Decision(a.Contains(sub), true);

                if (k < N)
                {
                    var u = OrthogonalUnitVector(q);
                    var perturbed = DenseMatrix.OfMatrix(q);
                    perturbed.SetColumn(0, Math.Cos(0.01) * q.Column(0) + Math.Sin(0.01) * u);
                    var b = _space.Subspace(perturbed, a.Weight);

                    err += Decision(a.IsSameSpan(b), false) + Decision(a.IsSameOrientedSpan(b), false);
                    err += Decision(a.Contains(b), false);
                    err += Decision(a.ContainsVector(inside + 0.01 * inside.L2Norm() * u), false);
                }

                return err;
            }));

            if (nonNullAxes.Length >= 2)
            {
                decisions.Add(Guard(() =>
                {
                    var shuffled = RandomSubset(nonNullAxes, nonNullAxes.Length);
                    var k1 = _random.Next(1, shuffled.Length);
                    var k2 = _random.Next(1, shuffled.Length - k1 + 1);
                    var first = _space.Subspace(FrameColumns(shuffled.Take(k1).ToArray()) * RandomRotation(k1));
                    var second = _space.Subspace(FrameColumns(shuffled.Skip(k1).Take(k2).ToArray()) * RandomRotation(k2));

                    return Decision(first.IsOrthogonalTo(second), true) + Decision(first.IsOrthogonalTo(first), false);
                }));
            }
        }

        _printResults("Orientation relations on re-based copies: Plücker identity and GetRelativeScale", values);
        _printResults("Span / orientation / incidence / M-orthogonality decisions (wrong answers)", decisions);
    }


    // =================================================================================================
    //  Distances and interpolation
    // =================================================================================================

    /// <summary>
    /// Constructed pairs with one Euclidean principal angle θ ∈ {1e-12, …, 1.3} (both bases scrambled by rotations):
    /// GetChordalDistance = sin θ, GetBladeDistance = 2|w|sin(θ/2), GetVolumeOverlap = cos θ, GetFrechetVariance([A,
    /// B]) = sin²θ/2, and in Euclidean spaces GetPrincipalAngles = {θ, 0, …}, GetGapDistance = sin θ,
    /// GetGeodesicDistance = θ/√k. Error = |x − x_ref|/max(x_ref, 1e-8): an acos- or 1 − cos-based formula fails for
    /// θ ≲ 1e-8. Second line: IsIsoclinicTo is false for one rotated column (θ ≥ 0.1, k ≥ 2), true for all columns
    /// rotated by the same θ and for a re-based copy. The old tests compared a subspace with itself (short-circuited).
    /// </summary>
    public void RunChordalDistanceReference()
    {
        if (N < 2) return;

        var distances = new DataStatistics(HeavyTrials * ConstructedAngles.Length);
        var isoclinic = new DataStatistics(HeavyTrials);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var k = _random.Next(1, N);
            var w = OrthonormalColumns(k + 1);
            var q = ReferenceSubspace.Columns(w, 0, k);
            var weight = Math.Abs(RandomWeight());

            foreach (var theta in ConstructedAngles)
            {
                var rotated = DenseMatrix.OfMatrix(q);
                rotated.SetColumn(0, Math.Cos(theta) * q.Column(0) + Math.Sin(theta) * w.Column(k));

                distances.Add(Guard(() =>
                {
                    var a = _space.Subspace(q * RandomRotation(k), weight, assumeOrthonormal: true);
                    var b = _space.Subspace(rotated * RandomRotation(k), weight, assumeOrthonormal: true);

                    var err = AngleError(a.GetChordalDistance(b), Math.Sin(theta));
                    err += AngleError(a.GetBladeDistance(b) / weight, 2.0 * Math.Sin(0.5 * theta));
                    err += Math.Abs(a.GetVolumeOverlap(b) - Math.Cos(theta));
                    var variance = 0.5 * Math.Sin(theta) * Math.Sin(theta);
                    err += Math.Abs(a.GetFrechetVariance(new QuadraticSubspaceBase[] { a, b }) - variance) / Math.Max(variance, AngleFloor * AngleFloor);

                    if (_space.IsEuclidean)
                    {
                        var angles = a.GetPrincipalAngles(b).OrderBy(x => x).ToArray();
                        err += Math.Abs(angles.Length - k);
                        err += AngleError(angles[^1], theta);
                        for (var i = 0; i < angles.Length - 1; i++) err += angles[i] / AngleFloor;
                        err += AngleError(a.GetGapDistance(b), Math.Sin(theta));
                        err += AngleError(a.GetGeodesicDistance(b), theta / Math.Sqrt(k));
                    }

                    return err;
                }));
            }

            isoclinic.Add(Guard(() =>
            {
                var a = _space.Subspace(q, weight, assumeOrthonormal: true);
                var err = Decision(a.IsIsoclinicTo(a.RandomizeBasis(_random)), true);

                if (k >= 2)
                {
                    var rotated = DenseMatrix.OfMatrix(q);
                    rotated.SetColumn(0, Math.Cos(0.3) * q.Column(0) + Math.Sin(0.3) * w.Column(k));
                    err += Decision(a.IsIsoclinicTo(_space.Subspace(rotated)), false);
                }

                if (2 * k <= N)
                {
                    var frame = OrthonormalColumns(2 * k);
                    var first = ReferenceSubspace.Columns(frame, 0, k);
                    var second = ReferenceSubspace.Columns(frame, k, k);
                    var theta = 0.05 + 1.2 * _random.NextDouble();
                    var tilted = Math.Cos(theta) * first + Math.Sin(theta) * second;
                    err += Decision(_space.Subspace(first).IsIsoclinicTo(_space.Subspace(tilted * RandomRotation(k))), true);
                }

                return err;
            }));
        }

        _printResults("Chordal / blade distance / volume overlap / Fréchet variance at θ ∈ [1e-12, 1.3] (relative, floor 1e-8)", distances);
        _printResults("IsIsoclinicTo decisions (one tilted column / equal tilts / re-based copy)", isoclinic);
    }

    /// <summary>
    /// Metric principal angles from frame constructions inside a definite block (k + 1 axes of one sign): A = span(f_S),
    /// B = A with f_(i₀) → cos θ f_(i₀) + sin θ f_(i_k): GetPrincipalAngles = {θ, 0, …} in the metric, GetGapDistance =
    /// sin θ, GetGeodesicDistance = θ/√k (θ ∈ {1e-12, …, 1.3}; error relative with floor 1e-8). The metric branch
    /// computes acos(σ) (σ of |G_A|^(−½)C|G_B|^(−½)), which returns ~1.5e-8 instead of 0 and loses every θ ≲ 1e-8,
    /// so this line fails for every non-Euclidean space until it uses sines (as the Euclidean branch does).
    /// Second line: hyperbolic angle φ ∈ {0.5, 1, 2} between span(f_p) and span(cosh φ f_p + sinh φ f_q).
    /// </summary>
    public void RunPrincipalAnglesReference()
    {
        var positive = _reference.PositiveAxes;
        var negative = _reference.NegativeAxes;
        var block = positive.Length >= negative.Length ? positive : negative;

        if (block.Length >= 2)
        {
            var stats = new DataStatistics(HeavyTrials * ConstructedAngles.Length);

            for (var trial = 0; trial < HeavyTrials; trial++)
            {
                var k = _random.Next(1, block.Length);
                var axes = RandomSubset(block, k + 1);
                var frame = FrameColumns(axes);
                var basis = ReferenceSubspace.Columns(frame, 0, k);

                foreach (var theta in ConstructedAngles)
                {
                    var rotated = DenseMatrix.OfMatrix(basis);
                    rotated.SetColumn(0, Math.Cos(theta) * frame.Column(0) + Math.Sin(theta) * frame.Column(k));

                    stats.Add(Guard(() =>
                    {
                        var a = _space.Subspace(basis * RandomRotation(k));
                        var b = _space.Subspace(rotated * RandomRotation(k));

                        var angles = a.GetPrincipalAngles(b).OrderBy(x => x).ToArray();
                        var err = (double)Math.Abs(angles.Length - k);
                        err += AngleError(angles[^1], theta);
                        for (var i = 0; i < angles.Length - 1; i++) err += angles[i] / AngleFloor;

                        err += AngleError(a.GetGapDistance(b), Math.Sin(theta));
                        err += AngleError(a.GetGeodesicDistance(b), theta / Math.Sqrt(k));
                        return err;
                    }));
                }
            }

            _printResults("Metric principal angles / gap / geodesic distance at θ ∈ [1e-12, 1.3] (relative, floor 1e-8)", stats);
        }

        if (positive.Length > 0 && negative.Length > 0)
        {
            var hyperbolic = new DataStatistics(3 * HeavyTrials);

            for (var trial = 0; trial < HeavyTrials; trial++)
            {
                var fp = _reference.Axis(positive[_random.Next(positive.Length)]);
                var fq = _reference.Axis(negative[_random.Next(negative.Length)]);

                foreach (var phi in new[] { 0.5, 1.0, 2.0 })
                {
                    hyperbolic.Add(Guard(() =>
                    {
                        var a = _space.Vector(fp, RandomWeight());
                        var b = _space.Vector(Math.Cosh(phi) * fp + Math.Sinh(phi) * fq, RandomWeight());
                        var angles = a.GetPrincipalAngles(b).ToArray();
                        return angles.Length == 1 ? Math.Abs(angles[0] - phi) / phi : 1.0;
                    }));
                }
            }

            _printResults("Hyperbolic principal angle between space-like lines (acosh branch, relative)", hyperbolic);
        }
    }

    /// <summary>
    /// Slerp along a constructed geodesic (2k ≤ n; principal angles θᵢ ∈ [0.05, 1.25], bases scrambled): Slerp(B, t) =
    /// |w_A|^(1−t)|w_B|^t·∧(cos tθᵢ qᵢ + sin tθᵢ uᵢ) with the documented orientation rule (constant if A and B are
    /// equally oriented along the geodesic, switching at t = ½ otherwise), t ∈ {0, 0.2, 0.5, 0.8, 1}. Plücker error
    /// relative to |w(t)|. The old test checked the endpoints' spans and QᵀQ = I.
    /// </summary>
    public void RunSlerpReference()
    {
        if (N < 2) return;

        var times = new[] { 0.0, 0.2, 0.5, 0.8, 1.0 };
        var stats = new DataStatistics(HeavyTrials * times.Length);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var k = _random.Next(1, N / 2 + 1);
            var frame = OrthonormalColumns(2 * k);
            var q = ReferenceSubspace.Columns(frame, 0, k);
            var u = ReferenceSubspace.Columns(frame, k, k);
            var thetas = Enumerable.Range(0, k).Select(_ => 0.05 + 1.2 * _random.NextDouble()).ToArray();

            DenseMatrix Geodesic(double t)
            {
                var g = new DenseMatrix(N, k);
                for (var j = 0; j < k; j++)
                    g.SetColumn(j, Math.Cos(t * thetas[j]) * q.Column(j) + Math.Sin(t * thetas[j]) * u.Column(j));
                return g;
            }

            var wa = RandomWeight();
            var wb = RandomWeight();
            var a = _space.Subspace(q * RandomRotation(k), wa, assumeOrthonormal: true);
            var b = _space.Subspace(Geodesic(1.0) * RandomRotation(k), wb, assumeOrthonormal: true);

            foreach (var t in times)
            {
                var magnitude = Math.Exp((1.0 - t) * Math.Log(Math.Abs(wa)) + t * Math.Log(Math.Abs(wb)));
                var sign = Math.Sign(wa) == Math.Sign(wb) ? Math.Sign(wa) : t < 0.5 ? Math.Sign(wa) : Math.Sign(wb);
                var expected = ReferenceSubspace.Blade(Geodesic(t), sign * magnitude);

                stats.Add(Guard(() => ReferenceSubspace.Error(ReferenceSubspace.Blade(a.Slerp(b, t)), expected, magnitude)));
            }
        }

        _printResults("Slerp = constructed Grassmann geodesic with log-linear weight (Plücker)", stats);
    }

    /// <summary>
    /// Karcher mean of the symmetric pair Exp_C(±Δ), Δ = U·Σ·Vᵀ (U ⟂ C, σᵢ ∈ [0.05, 0.65]), weights w₁, w₂ &gt; 0: the
    /// mean is C with weight (w₁ + w₂)/2 (Plücker, relative). The old test averaged three identical subspaces.
    /// </summary>
    public void RunKarcherMeanReference()
    {
        if (N < 2) return;

        var stats = new DataStatistics(HeavyTrials);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var k = _random.Next(1, N / 2 + 1);
            var frame = OrthonormalColumns(2 * k);
            var c = ReferenceSubspace.Columns(frame, 0, k);
            var u = ReferenceSubspace.Columns(frame, k, k);
            var v = RandomRotation(k);
            var sigma = Enumerable.Range(0, k).Select(_ => 0.05 + 0.6 * _random.NextDouble()).ToArray();

            var cv = c * v;
            DenseMatrix Point(double direction)
            {
                var p = new DenseMatrix(N, k);
                for (var j = 0; j < k; j++)
                    p.SetColumn(j, Math.Cos(sigma[j]) * cv.Column(j) + direction * Math.Sin(sigma[j]) * u.Column(j));
                return DenseMatrix.OfMatrix(p * v.Transpose());
            }

            var w1 = 0.5 + 1.5 * _random.NextDouble();
            var w2 = 0.5 + 1.5 * _random.NextDouble();
            var plus = _space.Subspace(Point(1.0), w1, assumeOrthonormal: true);
            var minus = _space.Subspace(Point(-1.0), w2, assumeOrthonormal: true);
            var expected = ReferenceSubspace.Blade(c, 0.5 * (w1 + w2));

            stats.Add(Guard(() =>
                ReferenceSubspace.Error(ReferenceSubspace.Blade(plus.GetKarcherMean([plus, minus])), expected, 0.5 * (w1 + w2))));
        }

        _printResults("Karcher mean of Exp_C(±Δ) = C with the mean weight (Plücker)", stats);
    }

    /// <summary>
    /// GetVolumeContractionFactor(B) = √(|det G_B|/|det G_A|) and GetEffectiveVolumeContractionFactor = |w_B/w_A| times
    /// that, from reference Gram determinants (relative to κ); 0 for a null or zero-weight operand. The old tests used
    /// A against itself only.
    /// </summary>
    public void RunVolumeContractionReference()
    {
        var stats = new DataStatistics(Trials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var k = _random.Next(1, N + 1);
            var a = RandomBlade(k);
            var b = RandomBlade(_random.Next(1, N + 1));
            var detA = ReferenceGramDeterminant(a.BasisMatrix);
            var detB = ReferenceGramDeterminant(b.BasisMatrix);

            if (!(Math.Abs(detA) / GramScale(k) > 1e-6) || !(Math.Abs(detB) / GramScale(b.SubspaceDimensions) > 1e-6))
            {
                stats.Add(0.0);
                continue;
            }

            var conditioning = Math.Max(ReferenceSubspace.ConditionNumber(ReferenceGram(a.BasisMatrix)), ReferenceSubspace.ConditionNumber(ReferenceGram(b.BasisMatrix)));
            var expected = Math.Sqrt(Math.Abs(detB) / Math.Abs(detA));
            var expectedEffective = Math.Abs(b.Weight / a.Weight) * expected;

            stats.Add(Guard(() =>
                (Relative(a.GetVolumeContractionFactor(b), expected, 0.0)
                 + Relative(a.GetEffectiveVolumeContractionFactor(b), expectedEffective, 0.0)) / conditioning));
        }

        _printResults("GetVolumeContractionFactor / Effective vs reference Gram determinants (relative to κ)", stats);

        var zeros = new DataStatistics(1);
        var errors = 0.0;
        var any = RandomBlade(Math.Min(2, N));

        errors += Guard(() => any.GetVolumeContractionFactor(any.WithWeight(0.0)) == 0.0 ? 0.0 : 1.0);

        var nullVector = NullVectorOrDefault();
        if (nullVector is not null)
        {
            var n = _space.Vector(nullVector);
            var v = RandomBlade(1);
            errors += Guard(() => v.GetVolumeContractionFactor(n) == 0.0 && v.GetEffectiveVolumeContractionFactor(n) == 0.0 ? 0.0 : 1.0);
        }

        zeros.Add(errors);
        _printResults("Volume contraction of null / zero-weight blades = 0", zeros);
    }


    // =================================================================================================
    //  Solvers
    // =================================================================================================

    /// <summary>
    /// Decompose(v, B) for A ⊕ B = ℝⁿ (non-degenerate metrics): c_A + c_B = v (relative to κ of the Gram system),
    /// c_A ∈ A, c_B ∈ B; intersecting subspaces throw InvalidOperationException.
    /// </summary>
    public void RunDecomposeReference()
    {
        if (N < 2 || !_reference.IsNonDegenerate) return;

        var stats = new DataStatistics(HeavyTrials);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var ka = _random.Next(1, N);
            var a = RandomBlade(ka);
            var b = RandomBlade(N - ka);
            var v = RandomVector();
            var t = ReferenceSubspace.Concat(N, a.BasisMatrix, b.BasisMatrix);
            var conditioning = ReferenceSubspace.ConditionNumber(t.TransposeThisAndMultiply(M) * t);

            stats.Add(Guard(() =>
            {
                var (ca, cb) = a.Decompose(v, b);
                var err = (ca + cb - v).L2Norm() / (v.L2Norm() * conditioning);
                err += (ca - a.BasisMatrix * a.BasisMatrix.TransposeThisAndMultiply(ca)).L2Norm() / (v.L2Norm() * conditioning);
                err += (cb - b.BasisMatrix * b.BasisMatrix.TransposeThisAndMultiply(cb)).L2Norm() / (v.L2Norm() * conditioning);

                var shared = _space.Subspace(ReferenceSubspace.Concat(N, ReferenceSubspace.Columns(a.BasisMatrix, 0, 1), RandomMatrix(N, N - ka - 1)));
                err += QuadraticSpaceAccuracyChecks.ExpectThrows<InvalidOperationException>(() => a.Decompose(v, shared));
                return err;
            }));
        }

        _printResults("Decompose: c_A + c_B = v, c_A ∈ A, c_B ∈ B (relative to κ); intersecting throw", stats);
    }

    /// <summary>
    /// SolveConstrainedLeastSquares / SolveConstrainedTotalLeastSquares on consistent systems b = A·Q·z₀ (the exact
    /// answer Q·z₀, relative to κ(AQ)), the least-squares normal equations (AQ)ᵀ(A x − b) = 0 for inconsistent b, and
    /// ArgumentException for a wrong column count.
    /// </summary>
    public void RunLeastSquaresReference()
    {
        var stats = new DataStatistics(HeavyTrials);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var k = _random.Next(1, N + 1);
            var sub = RandomBlade(k);
            var q = sub.BasisMatrix;
            var a = RandomMatrix(N + 3, N);
            var aq = a * q;
            var conditioning = ReferenceSubspace.ConditionNumber(aq);
            var z = QuadraticSpaceAccuracyChecks.RandomVector(_random, k);
            var exact = q * z;
            var b = a * exact;
            var noisy = b + QuadraticSpaceAccuracyChecks.RandomVector(_random, N + 3);

            stats.Add(Guard(() =>
            {
                var err = (sub.SolveConstrainedLeastSquares(a, b) - exact).L2Norm() / (exact.L2Norm() * conditioning);
                err += (sub.SolveConstrainedTotalLeastSquares(a, b) - exact).L2Norm() / (exact.L2Norm() * conditioning);

                var x = sub.SolveConstrainedLeastSquares(a, noisy);
                err += aq.TransposeThisAndMultiply(a * x - noisy).L2Norm() / (aq.FrobeniusNorm() * noisy.L2Norm() * conditioning);
                err += (x - q * q.TransposeThisAndMultiply(x)).L2Norm() / Math.Max(x.L2Norm(), double.Epsilon);

                err += QuadraticSpaceAccuracyChecks.ExpectThrows<ArgumentException>(() => sub.SolveConstrainedLeastSquares(RandomMatrix(N + 3, N + 1), b));
                return err;
            }));
        }

        _printResults("Constrained (total) least squares: exact recovery, normal equations, x ∈ span", stats);
    }
}