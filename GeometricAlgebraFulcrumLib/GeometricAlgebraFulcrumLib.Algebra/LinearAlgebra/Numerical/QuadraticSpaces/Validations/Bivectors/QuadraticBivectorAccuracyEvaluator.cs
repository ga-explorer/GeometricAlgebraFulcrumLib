// =====================================================================================================
//  QuadraticBivectorAccuracySuite — reference-based checks shared by the four bivector evaluators.
//
//  References are independent of the code under test:
//    * the metric M and a frame F with FᵀMF = J come from ReferenceMetricContext;
//    * "frame bivectors" C = F′·D·F′ᵀ (F′ = R·F, R a random isometry, D a sum of r coordinate planes) have exact
//      closed forms: L = F′·(D·J)·F′⁻¹, ⟨B, B⟩ = Σ w²·JₐJ_b, exp(L) block-wise (cos/sin, cosh/sinh, I + K),
//      Pf(C) = det F′·sgn(σ)·Π w, support P = U·J_S·UᵀM, commuting invariant planes span(f′ₐ, f′_b);
//    * exponentials of random bivectors use the scaling-and-squaring Taylor reference, products and traces use
//      MathNet with M_ref, and BCH is checked through its convergence order.
//  Each check prints one line through the evaluator's PrintResults (shown only if max error > its tolerance).
//  An exception inside a check scores 10.
// =====================================================================================================

using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Spaces;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Statistics;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Bivectors;

using RealMatrix = MathNet.Numerics.LinearAlgebra.Matrix<double>;
using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;
using Checks = QuadraticSpaceAccuracyChecks;

// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator

internal sealed class QuadraticBivectorAccuracyEvaluator<TSpace, TSubspace, TBivector, TSimilitude>
    where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
    where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
    where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
    where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
{
    private const double FailureScore = 10.0;


    /// <summary>A plane f′ₐ∧f′_b of a frame bivector with weight W and type S = JₐJ_b (+1 elliptic, −1 hyperbolic, 0 null).</summary>
    private readonly record struct FramePlane(int A, int B, double W, double S);

    /// <summary>C = F′·D·F′ᵀ with D = Σ W (eₐe_bᵀ − e_beₐᵀ); F′ᵀMF′ = J.</summary>
    private sealed record FrameBivector(TBivector Bivector, DenseMatrix Coefficients, DenseMatrix Frame, DenseMatrix FrameInverse, FramePlane[] Planes);


    private readonly TSpace _space;
    private readonly ReferenceMetricContext _reference;
    private readonly Random _random;
    private readonly int _trials;
    private readonly Action<string, DataStatistics> _printResults;


    public QuadraticBivectorAccuracyEvaluator(TSpace space, ReferenceMetricContext reference, Random random, int trials, Action<string, DataStatistics> printResults)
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
        RunStorageAndFactoriesReference();
        RunGeneratorReference();
        RunInnerProductReference();
        RunLieAlgebraReference();
        RunBchOrderReference();
        RunExponentialReference();
        RunApplyExponentialReference();
        RunSlerpReference();
        RunCayleyReference();
        RunPfaffianDeterminantReference();
        RunSimpleBladeReference();
        RunDecompositionReference();
        RunProjectionAndSupportReference();
        RunMapReference();
        RunInPlaceCacheInvalidation();
    }


    // =================================================================================================
    //  Inputs and references
    // =================================================================================================

    private double RandomSign() => _random.Next(2) == 0 ? -1.0 : 1.0;

    /// <summary>Random bivector whose generator L = C·M has norm ≈ targetNorm in every space.</summary>
    private TBivector GeneratorScaledBivector(double targetNorm)
        => _space.BivectorFromCoefficientsMatrix(Checks.RandomGenerator(_reference, _random, targetNorm).Coefficients);

    private RealMatrix Generator(TBivector b) => b.CoefficientsMatrix * M;

    private static double Norm(RealMatrix a) => Math.Max(a.FrobeniusNorm(), double.Epsilon);

    private static double Relative(RealMatrix actual, RealMatrix expected)
        => (actual - expected).FrobeniusNorm() / Math.Max(1.0, expected.FrobeniusNorm());

    private static double RelativeTo(RealMatrix actual, RealMatrix expected, double scale)
        => (actual - expected).FrobeniusNorm() / Math.Max(scale, double.Epsilon);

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

    private static double SameBits(RealMatrix a, RealMatrix b)
        => a.RowCount == b.RowCount && a.ColumnCount == b.ColumnCount && a.ToColumnMajorArray().SequenceEqual(b.ToColumnMajorArray()) ? 0.0 : 1.0;

    private static RealMatrix BladeMatrix(QuadraticSubspaceBase blade)
    {
        var u = blade.BasisMatrix.Column(0);
        var v = blade.BasisMatrix.Column(1);
        return (u.OuterProduct(v) - v.OuterProduct(u)) * blade.Weight;
    }

    /// <summary>Random isometry R = exp(L), ‖L‖ ≈ 0.5, and its inverse exp(−L) (reference exponential).</summary>
    private (RealMatrix R, RealMatrix Inverse) RandomIsometry(double norm = 0.5)
    {
        var generator = Checks.RandomGenerator(_reference, _random, norm).Generator;
        return (Checks.ReferenceExp(generator), Checks.ReferenceExp(-generator));
    }

    /// <summary>
    /// Frame bivector with planeCount planes on random disjoint axis pairs whose type satisfies the filter
    /// (null if the frame has too few such axes). Weights w ∈ ±[0.3, 1.3]·weightScale, all distinct in |w|.
    /// </summary>
    private FrameBivector? RandomFrameBivector(int planeCount, Func<double, double, bool> allowPair, double weightScale = 1.0, bool scrambleFrame = true)
    {
        var axes = Enumerable.Range(0, N).OrderBy(_ => _random.Next()).ToList();
        var signs = _reference.Signs;
        var pairs = new List<(int, int)>();

        while (pairs.Count < planeCount && axes.Count >= 2)
        {
            var found = false;
            for (var i = 0; i < axes.Count && !found; i++)
            for (var j = i + 1; j < axes.Count && !found; j++)
            {
                if (!allowPair(signs[axes[i]], signs[axes[j]])) continue;

                pairs.Add((axes[i], axes[j]));
                var (ai, aj) = (axes[i], axes[j]);
                axes.Remove(ai);
                axes.Remove(aj);
                found = true;
            }

            if (!found) break;
        }

        if (pairs.Count < planeCount) return null;

        var planes = new FramePlane[pairs.Count];
        var d = new DenseMatrix(N, N);
        for (var k = 0; k < pairs.Count; k++)
        {
            var (a, b) = pairs[k];
            var w = RandomSign() * (0.3 + 1.0 * (k + _random.NextDouble()) / pairs.Count) * weightScale;
            planes[k] = new FramePlane(a, b, w, signs[a] * signs[b]);
            d[a, b] = w;
            d[b, a] = -w;
        }

        DenseMatrix frame, frameInverse;
        if (scrambleFrame)
        {
            var (r, rInverse) = RandomIsometry();
            frame = DenseMatrix.OfMatrix(r * _reference.Frame);
            frameInverse = DenseMatrix.OfMatrix(_reference.FrameInverse * rInverse);
        }
        else
        {
            frame = DenseMatrix.OfMatrix(_reference.Frame);
            frameInverse = DenseMatrix.OfMatrix(_reference.FrameInverse);
        }

        var c = DenseMatrix.OfMatrix(frame * d * frame.Transpose());
        return new FrameBivector(_space.BivectorFromCoefficientsMatrix(c), c, frame, frameInverse, planes);
    }

    private static bool AnyPair(double ja, double jb) => true;

    private static bool NonNullPair(double ja, double jb) => ja * jb != 0.0;

    /// <summary>exp(L) = F′·exp(D·J)·F′⁻¹ with the closed 2×2 block exponentials.</summary>
    private RealMatrix FrameExponential(FrameBivector f, double t = 1.0)
    {
        var e = DenseMatrix.CreateIdentity(N);
        var signs = _reference.Signs;

        foreach (var p in f.Planes)
        {
            var w = t * p.W;
            double c, s;
            if (p.S > 0.0)
            {
                c = Math.Cos(w);
                s = Math.Sin(w) / w;
            }
            else if (p.S < 0.0)
            {
                c = Math.Cosh(w);
                s = Math.Sinh(w) / w;
            }
            else
            {
                c = 1.0;
                s = 1.0;
            }

            e[p.A, p.A] = c;
            e[p.B, p.B] = c;
            e[p.A, p.B] = s * w * signs[p.B];
            e[p.B, p.A] = -s * w * signs[p.A];
        }

        return f.Frame * e * f.FrameInverse;
    }

    /// <summary>⟨B, B⟩ = Σ w²·JₐJ_b.</summary>
    private static double FrameNormSquared(FrameBivector f)
        => f.Planes.Sum(p => p.W * p.W * p.S);

    /// <summary>M-orthogonal projector onto span{f′ₐ, f′_b of all planes} (non-null planes): U·J_S·UᵀM.</summary>
    private RealMatrix FrameSupportProjector(FrameBivector f)
    {
        var axes = f.Planes.SelectMany(p => new[] { p.A, p.B }).ToArray();
        var u = new DenseMatrix(N, axes.Length);
        var j = new DenseMatrix(axes.Length, axes.Length);

        for (var c = 0; c < axes.Length; c++)
        {
            u.SetColumn(c, f.Frame.Column(axes[c]));
            j[c, c] = _reference.Signs[axes[c]];
        }

        return u * j * u.TransposeThisAndMultiply(M);
    }


    // =================================================================================================
    //  Storage, construction, factories
    // =================================================================================================

    /// <summary>
    /// Construction and factories, which no old test checked:
    /// stored coefficients are exactly skew (C_ji = −C_ij and C_ii = 0 bit for bit) and equal ½(C − Cᵀ) of an input
    /// with a 1e-14 symmetric perturbation; the input is copied (mutating it afterwards changes nothing);
    /// non-skew (1e-3), wrong-size and NaN inputs throw ArgumentException; BivectorFromOuterProduct = u vᵀ − v uᵀ;
    /// BivectorFromSubspace = w(q₁q₂ᵀ − q₂q₁ᵀ) (grade ≠ 2 throws); BivectorFromSubspaceSum(DecomposeToBlades()) = C;
    /// GetCanonicalSubspaces reconstructs C; EnumerateIndexed lists every C_ij (i &lt; j) once, also for ‖C‖ = 1e-14
    /// (second line: its zero test is the absolute Tolerances.Zero); ScaleInPlace(NaN/∞) throws.
    /// </summary>
    public void RunStorageAndFactoriesReference()
    {
        var stats = new DataStatistics(HeavyTrials);
        var enumeration = new DataStatistics(HeavyTrials);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var skew = Checks.RandomSkew(_random, N, 1.0);

            stats.Add(Guard(() =>
            {
                var err = 0.0;

                var perturbed = DenseMatrix.OfMatrix(skew);
                var symmetric = Checks.RandomDense(_random, N, N);
                perturbed.Add((symmetric + symmetric.Transpose()) * 1e-14, perturbed);

                var b = _space.BivectorFromCoefficientsMatrix(perturbed);
                var c = b.CoefficientsMatrix;
                for (var j = 0; j < N; j++)
                {
                    if (c[j, j] != 0.0) err += 1.0;
                    for (var i = 0; i < j; i++)
                        if (c[i, j] != -c[j, i]) err += 1.0;
                }

                err += Relative(c, 0.5 * (perturbed - perturbed.Transpose()));

                var before = c.Clone();
                perturbed[0, Math.Min(1, N - 1)] += 1.0;
                err += SameBits(b.CoefficientsMatrix, before);

                var nonSkew = DenseMatrix.OfMatrix(skew);
                nonSkew[0, Math.Min(1, N - 1)] += 1e-3;
                err += Checks.ExpectThrows<ArgumentException>(() => _space.BivectorFromCoefficientsMatrix(nonSkew));
                err += Checks.ExpectThrows<ArgumentException>(() => _space.BivectorFromCoefficientsMatrix(Checks.RandomSkew(_random, N + 1, 1.0)));

                var nan = DenseMatrix.OfMatrix(skew);
                nan[0, Math.Min(1, N - 1)] = double.NaN;
                nan[Math.Min(1, N - 1), 0] = double.NaN;
                err += Checks.ExpectThrows<ArgumentException>(() => _space.BivectorFromCoefficientsMatrix(nan));

                var u = Checks.RandomVector(_random, N);
                var v = Checks.RandomVector(_random, N);
                err += Relative(_space.BivectorFromOuterProduct(u, v).CoefficientsMatrix, u.OuterProduct(v) - v.OuterProduct(u));
                err += Checks.ExpectThrows<ArgumentException>(() => _space.BivectorFromOuterProduct(Checks.RandomVector(_random, N + 1), v));

                if (N >= 2)
                {
                    var blade = _space.Subspace(Checks.RandomDense(_random, N, 2), 0.5 + _random.NextDouble());
                    err += Relative(_space.BivectorFromSubspace(blade).CoefficientsMatrix, BladeMatrix(blade));
                    err += Checks.ExpectThrows<ArgumentException>(() => _space.BivectorFromSubspace(_space.Subspace(Checks.RandomDense(_random, N, 1))));
                }

                err += RelativeTo(_space.BivectorFromSubspaceSum(b.DecomposeToBlades()).CoefficientsMatrix, c, Norm(c));

                var canonical = new DenseMatrix(N, N);
                foreach (var s in b.GetCanonicalSubspaces()) canonical.Add(BladeMatrix(s), canonical);
                err += RelativeTo(canonical, c, Norm(c));

                err += Checks.ExpectThrows<ArgumentException>(() => b.ScaleInPlace(double.NaN));
                err += Checks.ExpectThrows<ArgumentException>(() => b.ScaleInPlace(double.PositiveInfinity));
                err += Decision(_space.ZeroBivector().CoefficientsMatrix.FrobeniusNorm() == 0.0, true);
                return err;
            }));

            enumeration.Add(Guard(() =>
            {
                var tiny = _space.BivectorFromCoefficientsMatrix(skew * 1e-14);
                var err = EnumerationError(_space.BivectorFromCoefficientsMatrix(skew));
                err += EnumerationError(tiny);
                return err;
            }));
        }

        _printResults("Storage (exact skew, copy), validation, OuterProduct / FromSubspace / SubspaceSum / canonical subspaces", stats);
        _printResults("EnumerateIndexed lists every upper-triangle entry (‖C‖ = 1 and ‖C‖ = 1e-14; absolute Zero threshold)", enumeration);
    }

    private double EnumerationError(TBivector b)
    {
        var c = b.CoefficientsMatrix;
        var rebuilt = new DenseMatrix(N, N);
        var duplicates = 0.0;

        foreach (var (i, j, value) in b.EnumerateIndexed())
        {
            if (i >= j || rebuilt[i, j] != 0.0) duplicates++;
            rebuilt[i, j] = value;
            rebuilt[j, i] = -value;
        }

        return (rebuilt - c).FrobeniusNorm() / Norm(c) + duplicates;
    }


    // =================================================================================================
    //  Generator, application, contractions
    // =================================================================================================

    /// <summary>
    /// Against M_ref (Canonical/Witt/Euclidean used the space's own MetricMatrix and absolute errors):
    /// GetIsometryGeneratorMatrix = C·M; ApplyMatrix (vector, span, and aliased vector == result) = C·M·v;
    /// RightContractionWithVector = C·M·v, LeftContractionWithVector = −C·M·v; Get2FormMatrix = M·C·M (exactly skew);
    /// BivectorCoefficientsFromIsometryGeneratorMatrix(L) = C and BivectorFromIsometryGeneratorMatrix (non-degenerate,
    /// relative to κ(M)); IsMetricSkewSymmetric(L) true and false for L + ‖L‖·I. Relative to ‖C‖‖M‖(‖v‖).
    /// </summary>
    public void RunGeneratorReference()
    {
        var stats = new DataStatistics(Trials);
        var conditioning = MetricNorm * Math.Max(1.0, _reference.MetricPseudoInverse.L2Norm());

        for (var trial = 0; trial < Trials; trial++)
        {
            var b = GeneratorScaledBivector(1.0 + 4.0 * _random.NextDouble());
            var c = b.CoefficientsMatrix;
            var cScale = Norm(c) * MetricNorm;
            var v = Checks.RandomVector(_random, N);
            var expectedL = c * M;
            var expectedLv = expectedL * v;
            var vScale = cScale * v.L2Norm();

            stats.Add(Guard(() =>
            {
                var err = RelativeTo(b.GetIsometryGeneratorMatrix(), expectedL, cScale);

                err += (b.ApplyMatrix(v) - expectedLv).L2Norm() / vScale;

                var span = new double[N];
                b.ApplyMatrix(v.ToArray(), span.AsSpan());
                err += (DenseVector.OfArray(span) - expectedLv).L2Norm() / vScale;

                var aliased = DenseVector.OfVector(v);
                b.ApplyMatrix(aliased, aliased);
                err += (aliased - expectedLv).L2Norm() / vScale;

                var inPlace = v.ToArray();
                b.ApplyMatrix(inPlace, inPlace.AsSpan());
                err += (DenseVector.OfArray(inPlace) - expectedLv).L2Norm() / vScale;

                err += (b.RightContractionWithVector(v) - expectedLv).L2Norm() / vScale;
                err += (b.LeftContractionWithVector(v) + expectedLv).L2Norm() / vScale;

                var omega = b.Get2FormMatrix();
                err += RelativeTo(omega, M * c * M, cScale * MetricNorm);
                err += SameBits(omega, -omega.Transpose());

                err += Decision(_space.IsMetricSkewSymmetric(expectedL), true);
                err += Decision(_space.IsMetricSkewSymmetric(expectedL + DenseMatrix.CreateIdentity(N) * expectedL.FrobeniusNorm()), false);

                if (_reference.IsNonDegenerate)
                {
                    err += RelativeTo(_space.BivectorCoefficientsFromIsometryGeneratorMatrix(expectedL), c, Norm(c) * conditioning);
                    err += RelativeTo(_space.BivectorFromIsometryGeneratorMatrix(expectedL).CoefficientsMatrix, c, Norm(c) * conditioning);
                }

                return err;
            }));
        }

        _printResults("Generator L = C·M_ref, ApplyMatrix (incl. aliasing), contractions, 2-form, generator ↔ coefficients", stats);
    }


    // =================================================================================================
    //  Inner product, norms, distances
    // =================================================================================================

    /// <summary>
    /// NormSquared / InnerProduct = −½ tr(C_A M C_B M), Magnitude = √|⟨B,B⟩|, MetricDistanceTo = √|⟨A−B, A−B⟩|,
    /// EuclideanDistanceTo = GetDistanceTo = ‖C_A − C_B‖_F/√2, KillingForm = (n − 2)·tr(L_A L_B) (0 for n ≤ 2),
    /// all relative; for frame bivectors ⟨B, B⟩ = Σ w²JₐJ_b exactly in the reference (elliptic, hyperbolic and null
    /// planes). Normalize / NormalizeInPlace give |⟨N, N⟩| = 1 and leave a null bivector unchanged.
    /// The old Euclidean/Witt tests compared NormSquared with InnerProduct(self) (the same routine).
    /// </summary>
    public void RunInnerProductReference()
    {
        var stats = new DataStatistics(Trials);
        var frameStats = new DataStatistics(HeavyTrials);
        var normalize = new DataStatistics(HeavyTrials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var a = GeneratorScaledBivector(1.0);
            var b = GeneratorScaledBivector(1.0);
            var la = Generator(a);
            var lb = Generator(b);
            var scale = Norm(la) * Norm(lb);
            var diff = la - lb;

            stats.Add(Guard(() =>
            {
                var err = Math.Abs(a.NormSquared() + 0.5 * (la * la).Trace()) / (Norm(la) * Norm(la));
                err += Math.Abs(a.InnerProduct(b) + 0.5 * (la * lb).Trace()) / scale;
                err += Math.Abs(a.InnerProduct(b) - b.InnerProduct(a)) / scale;
                err += Math.Abs(a.Magnitude() - Math.Sqrt(Math.Abs(0.5 * (la * la).Trace()))) / Norm(la);
                err += Math.Abs(a.MetricDistanceTo(b) - Math.Sqrt(Math.Abs(0.5 * (diff * diff).Trace()))) / Math.Max(Norm(la), Norm(lb));

                var coefficientDistance = (a.CoefficientsMatrix - b.CoefficientsMatrix).FrobeniusNorm() / Math.Sqrt(2.0);
                err += Math.Abs(a.EuclideanDistanceTo(b) - coefficientDistance) / Norm(a.CoefficientsMatrix);
                err += Math.Abs(a.GetDistanceTo(b) - coefficientDistance) / Norm(a.CoefficientsMatrix);

                var killing = N <= 2 ? 0.0 : (N - 2) * (la * lb).Trace();
                err += Math.Abs(a.KillingForm(b) - killing) / (Math.Max(1, N - 2) * scale);
                return err;
            }));
        }

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var f = RandomFrameBivector(_random.Next(1, Math.Max(1, N / 2) + 1), AnyPair);
            if (f is null) continue;

            var expected = FrameNormSquared(f);
            var scale = f.Planes.Sum(p => p.W * p.W);
            frameStats.Add(Guard(() => Math.Abs(f.Bivector.NormSquared() - expected) / scale));

            normalize.Add(Guard(() =>
            {
                var b = f.Bivector;
                if (Math.Abs(expected) <= 1e-6 * scale)
                {
                    var copy = _space.BivectorFromCoefficientsMatrix(b.CoefficientsMatrix);
                    copy.NormalizeInPlace();
                    return SameBits(b.Normalize().CoefficientsMatrix, b.CoefficientsMatrix) + SameBits(copy.CoefficientsMatrix, b.CoefficientsMatrix);
                }

                var n1 = b.Normalize();
                var n2 = _space.BivectorFromCoefficientsMatrix(b.CoefficientsMatrix);
                n2.NormalizeInPlace();

                return Math.Abs(Math.Abs(n1.NormSquared()) - 1.0) + Math.Abs(Math.Abs(n2.NormSquared()) - 1.0)
                       + Relative(n1.CoefficientsMatrix, b.CoefficientsMatrix / Math.Sqrt(Math.Abs(expected)));
            }));
        }

        _printResults("NormSquared / InnerProduct / Magnitude / distances / KillingForm vs −½tr(L_A L_B) (relative)", stats);
        _printResults("Frame bivectors: ⟨B, B⟩ = Σ w²·JₐJ_b (elliptic, hyperbolic, null planes)", frameStats);
        _printResults("Normalize / NormalizeInPlace (|⟨N,N⟩| = 1; null bivectors unchanged)", normalize);
    }


    // =================================================================================================
    //  Lie algebra
    // =================================================================================================

    /// <summary>
    /// The coefficient bracket must be the Lie bracket of the generators: L_[A,B] = L_A L_B − L_B L_A (relative to
    /// ‖L_A‖‖L_B‖; the old tests checked skewness and antisymmetry, which any skew bilinear map satisfies); the buffer
    /// overload equals Commutator; Jacobi (relative); AdjointAction = Commutator; and the adjoint action of the group,
    /// MapUsing(exp(L_A))(B) = Σ ad_A^k(B)/k! (Hadamard lemma, ‖L_A‖ = 0.3), which ties MapUsing, the exponential and
    /// the bracket together.
    /// </summary>
    public void RunLieAlgebraReference()
    {
        var bracket = new DataStatistics(Trials);
        var adjoint = new DataStatistics(HeavyTrials);

        for (var trial = 0; trial < Trials; trial++)
        {
            var a = GeneratorScaledBivector(1.0);
            var b = GeneratorScaledBivector(1.0);
            var c = GeneratorScaledBivector(1.0);
            var la = Generator(a);
            var lb = Generator(b);

            bracket.Add(Guard(() =>
            {
                var commutator = a.Commutator(b);
                var err = RelativeTo(Generator(commutator), la * lb - lb * la, Norm(la) * Norm(lb));

                var result = new DenseMatrix(N, N);
                var temp = new DenseMatrix(N, N);
                a.Commutator(b, result, temp);
                err += RelativeTo(result, commutator.CoefficientsMatrix, Norm(commutator.CoefficientsMatrix));

                var jacobi = a.Commutator(b.Commutator(c)).CoefficientsMatrix
                             + b.Commutator(c.Commutator(a)).CoefficientsMatrix
                             + c.Commutator(a.Commutator(b)).CoefficientsMatrix;
                err += (jacobi * M).FrobeniusNorm() / (Norm(la) * Norm(lb) * Norm(Generator(c)));

                err += SameBits(a.AdjointAction(b).CoefficientsMatrix, commutator.CoefficientsMatrix);
                return err;
            }));
        }

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var a = GeneratorScaledBivector(0.3);
            var b = GeneratorScaledBivector(1.0);

            adjoint.Add(Guard(() =>
            {
                var mapped = b.MapUsing(Checks.ReferenceExp(Generator(a))).CoefficientsMatrix;

                var series = DenseMatrix.OfMatrix(b.CoefficientsMatrix);
                var term = b;
                var factorial = 1.0;
                for (var k = 1; k <= 25; k++)
                {
                    term = a.Commutator(term);
                    factorial *= k;
                    series.Add(term.CoefficientsMatrix / factorial, series);
                }

                return RelativeTo(mapped, series, Norm(series));
            }));
        }

        _printResults("Commutator = generator bracket L_A L_B − L_B L_A, buffer overload, Jacobi, AdjointAction", bracket);
        _printResults("Group adjoint action: MapUsing(exp L_A)(B) = Σ ad_A^k(B)/k!", adjoint);
    }

    /// <summary>
    /// BchCombinator is the 4th-order Baker–Campbell–Hausdorff series, so ‖exp(L_Z) − exp(L_X)exp(L_Y)‖ must fall as
    /// ε⁵: the observed order log₂(err(ε)/err(ε/2)) at ε = 0.04 must be ≥ 4.5 (a wrong 1/12 or 1/24 term gives 3 or 4).
    /// Error = max(0, 4.5 − order) + commuting case BCH(A, 2A) = 3A (relative). The old test only had the commuting case,
    /// where every bracket vanishes.
    /// </summary>
    public void RunBchOrderReference()
    {
        var trials = Math.Max(1, Math.Min(Trials, 100));
        var stats = new DataStatistics(trials);

        for (var trial = 0; trial < trials; trial++)
        {
            var (cx, _) = Checks.RandomGenerator(_reference, _random, 1.0);
            var (cy, _) = Checks.RandomGenerator(_reference, _random, 1.0);

            stats.Add(Guard(() =>
            {
                double Residual(double epsilon)
                {
                    var x = _space.BivectorFromCoefficientsMatrix(cx * epsilon);
                    var y = _space.BivectorFromCoefficientsMatrix(cy * epsilon);
                    var z = x.BchCombinator(y);
                    var product = Checks.ReferenceExp(Generator(x)) * Checks.ReferenceExp(Generator(y));
                    return (Checks.ReferenceExp(Generator(z)) - product).FrobeniusNorm();
                }

                var coarse = Residual(0.04);
                var fine = Residual(0.02);
                var order = coarse > 0.0 && fine > 0.0 ? Math.Log2(coarse / fine) : 10.0;

                var a = _space.BivectorFromCoefficientsMatrix(cx * 0.1);
                var doubled = _space.BivectorFromCoefficientsMatrix(a.CoefficientsMatrix * 2.0);
                var commuting = RelativeTo(a.BchCombinator(doubled).CoefficientsMatrix, a.CoefficientsMatrix * 3.0, Norm(a.CoefficientsMatrix) * 3.0);

                return Math.Max(0.0, 4.5 - order) + commuting;
            }));
        }

        _printResults("BchCombinator convergence order ≥ 4.5 (ε = 0.04 → 0.02) and commuting case", stats);
    }


    // =================================================================================================
    //  Exponential
    // =================================================================================================

    /// <summary>
    /// ExpAsMatrix against the reference exponential of L = C·M_ref for ‖L‖ ∈ {0.1, 1, 3, 10} (the old tests only checked
    /// RᵀMR = M, which R = I also passes), relative to max(1, ‖exp‖_F); Exp().GetSimilarityMatrix() = ExpAsMatrix; the
    /// result is an isometry (degenerate metrics included). Frame bivectors: ExpAsMatrix = the closed form F′·exp(DJ)·F′⁻¹
    /// for rotation angles up to 20 rad and rapidities up to 3, and null (parabolic) planes. Non-degenerate, ‖L‖ = 0.1:
    /// GetLogarithmMatrix = L (Canonical/Witt compared it with C, equal only for M = I) and BivectorFromRotorMatrix(exp B) = B.
    /// </summary>
    public void RunExponentialReference()
    {
        var random = new DataStatistics(HeavyTrials);
        var frame = new DataStatistics(HeavyTrials);
        var logarithm = new DataStatistics(HeavyTrials);
        var norms = new[] { 0.1, 1.0, 3.0, 10.0 };

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var b = GeneratorScaledBivector(norms[trial % norms.Length]);
            var l = Generator(b);
            var expected = Checks.ReferenceExp(l);

            random.Add(Guard(() =>
            {
                var r = b.ExpAsMatrix();
                var err = Relative(r, expected) + Checks.IsometryError(_reference, r);
                err += Relative(b.Exp().GetSimilarityMatrix(), r);
                return err;
            }));

            var elliptic = trial % 2 == 0;
            Func<double, double, bool> filter = elliptic ? (ja, jb) => ja * jb > 0.0 : AnyPair;
            var f = RandomFrameBivector(_random.Next(1, Math.Max(1, N / 2) + 1), filter, elliptic ? 15.0 : 2.0);

            if (f is not null)
                frame.Add(Guard(() => Relative(f.Bivector.ExpAsMatrix(), FrameExponential(f))));

            if (_reference.IsNonDegenerate)
            {
                var small = GeneratorScaledBivector(0.1);
                var smallL = Generator(small);
                logarithm.Add(Guard(() =>
                {
                    var err = RelativeTo(small.Exp().GetLogarithmMatrix(), smallL, Norm(smallL));
                    err += RelativeTo(_space.BivectorFromRotorMatrix(small.ExpAsMatrix()).CoefficientsMatrix, small.CoefficientsMatrix, Norm(small.CoefficientsMatrix));
                    return err;
                }));
            }
        }

        _printResults("ExpAsMatrix vs reference exp(C·M), ‖L‖ ∈ {0.1, 1, 3, 10}; Exp() similitude; isometry", random);
        _printResults("ExpAsMatrix vs closed form of frame bivectors (angles ≤ 20 rad, rapidities ≤ 3, null planes)", frame);
        if (_reference.IsNonDegenerate)
            _printResults("GetLogarithmMatrix = L and BivectorFromRotorMatrix(exp B) = B (‖L‖ = 0.1)", logarithm);
    }

    /// <summary>
    /// ApplyExponential(t, v) against the reference exp(t·L)·v for ‖tL‖_∞ below and above the n/2 Taylor/Padé switch
    /// (the old tests used ‖L‖ ≈ 0.5, i.e. the Taylor branch only), t ∈ {−0.7, 0.5, 1, 2}, including the documented
    /// aliasing vector == result, t = 0 (copy) and ApplyExponentialViaTaylor (= t 1); ApplyExponentialViaKrylov with
    /// m = n (exact Arnoldi) and v = 0. Relative to max(1, ‖exp(tL)‖_F)·‖v‖.
    /// </summary>
    public void RunApplyExponentialReference()
    {
        var stats = new DataStatistics(HeavyTrials);
        var krylov = new DataStatistics(HeavyTrials);
        var times = new[] { -0.7, 0.5, 1.0, 2.0 };

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var targetNorm = trial % 3 == 0 ? 0.3 : trial % 3 == 1 ? 0.4 * N : 3.0 * N;
            var b = GeneratorScaledBivector(Math.Min(targetNorm, 12.0));
            var l = Generator(b);
            var v = Checks.RandomVector(_random, N);

            stats.Add(Guard(() =>
            {
                var err = 0.0;
                foreach (var t in times)
                {
                    var exp = Checks.ReferenceExp(l * t);
                    var expected = exp * v;
                    var scale = Math.Max(1.0, exp.FrobeniusNorm()) * v.L2Norm();

                    var result = new DenseVector(N);
                    b.ApplyExponential(t, v, result);
                    err += (result - expected).L2Norm() / scale;

                    var aliased = DenseVector.OfVector(v);
                    b.ApplyExponential(t, aliased, aliased);
                    err += (aliased - expected).L2Norm() / scale;
                }

                var copy = new DenseVector(N);
                b.ApplyExponential(0.0, v, copy);
                err += (copy - v).L2Norm() / v.L2Norm();

                var taylor = new DenseVector(N);
                b.ApplyExponentialViaTaylor(v, taylor);
                var exp1 = Checks.ReferenceExp(l);
                err += (taylor - exp1 * v).L2Norm() / (Math.Max(1.0, exp1.FrobeniusNorm()) * v.L2Norm());
                return err;
            }));

            krylov.Add(Guard(() =>
            {
                var t = times[trial % times.Length];
                var exp = Checks.ReferenceExp(l * t);
                var workspace = new QuadraticBivectorBase.KrylovWorkspace(N, N);
                var result = b.ApplyExponentialViaKrylov(v, t, N, workspace);
                var err = (result - exp * v).L2Norm() / (Math.Max(1.0, exp.FrobeniusNorm()) * v.L2Norm());
                err += b.ApplyExponentialViaKrylov(new DenseVector(N), t, N, workspace).L2Norm();
                return err;
            }));
        }

        _printResults("ApplyExponential (Taylor and Padé branches, t < 0, aliasing, t = 0) vs reference exp(tL)·v", stats);
        _printResults("ApplyExponentialViaKrylov (m = n) vs reference exp(tL)·v", krylov);
    }

    /// <summary>
    /// Slerp(B, t) = log(R₀·(R₀⁻¹R₁)^t): for t = p/q ∈ {¼, ⅓, ½, ⅔, ¾}, (R₀⁻¹R_t)^q = (R₀⁻¹R₁)^p with R = exp of the
    /// reference generators (‖L‖ = 0.3; degenerate metrics use the BCH fallback, so ‖L‖ = 0.02 there); t ≤ 0 and t ≥ 1
    /// return exact copies of the endpoints; a non-finite t throws ArgumentOutOfRangeException. The old Euclidean/Witt
    /// tests only flagged a null midpoint.
    /// </summary>
    public void RunSlerpReference()
    {
        var stats = new DataStatistics(HeavyTrials);
        var fractions = new[] { (1, 4), (1, 3), (1, 2), (2, 3), (3, 4) };
        var norm = _reference.IsNonDegenerate ? 0.3 : 0.02;

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var a = GeneratorScaledBivector(norm);
            var b = GeneratorScaledBivector(norm);

            stats.Add(Guard(() =>
            {
                var la = Generator(a);
                var r0Inverse = Checks.ReferenceExp(-la);
                var relative = r0Inverse * Checks.ReferenceExp(Generator(b));
                var err = 0.0;

                foreach (var (p, q) in fractions)
                {
                    var rt = Checks.ReferenceExp(Generator(a.Slerp(b, (double)p / q)));
                    var step = r0Inverse * rt;
                    err += Relative(Power(step, q), Power(relative, p));
                }

                err += SameBits(a.Slerp(b, 0.0).CoefficientsMatrix, a.CoefficientsMatrix);
                err += SameBits(a.Slerp(b, -0.5).CoefficientsMatrix, a.CoefficientsMatrix);
                err += SameBits(a.Slerp(b, 1.0).CoefficientsMatrix, b.CoefficientsMatrix);
                err += SameBits(a.Slerp(b, 1.5).CoefficientsMatrix, b.CoefficientsMatrix);
                err += Checks.ExpectThrows<ArgumentOutOfRangeException>(() => a.Slerp(b, double.NaN));
                return err;
            }));
        }

        _printResults("Slerp: (R₀⁻¹R_t)^q = (R₀⁻¹R₁)^p for t = p/q; exact endpoints; NaN throws", stats);
    }

    private static RealMatrix Power(RealMatrix a, int k)
    {
        RealMatrix result = DenseMatrix.CreateIdentity(a.RowCount);
        for (var i = 0; i < k; i++) result *= a;
        return result;
    }

    /// <summary>
    /// GetCayleyTransformRotor = (I + L)⁻¹(I − L): (I + L)·R = I − L (relative) and R is an isometry, ‖L‖ ∈ [0.1, 2]
    /// (the old test checked the isometry only).
    /// </summary>
    public void RunCayleyReference()
    {
        var stats = new DataStatistics(Trials);
        var identity = DenseMatrix.CreateIdentity(N);

        for (var trial = 0; trial < Trials; trial++)
        {
            var b = GeneratorScaledBivector(0.1 + 1.9 * _random.NextDouble());
            var l = Generator(b);

            stats.Add(Guard(() =>
            {
                var r = b.GetCayleyTransformRotor();
                return Relative((identity + l) * r, identity - l) + Checks.IsometryError(_reference, r);
            }));
        }

        _printResults("Cayley rotor: (I + L)·R = I − L and isometry", stats);
    }


    // =================================================================================================
    //  Pfaffian, determinant, simple blades
    // =================================================================================================

    /// <summary>
    /// Frame bivectors with exact values: for n even and n/2 planes, Pf(C) = det F′·sgn(σ)·Π w (σ the pairing
    /// permutation) — sign and value — and Determinant() = Pf² = det(F′)²Π w²; with fewer planes (or odd n) both are
    /// zero. Random bivectors: Pf² = Determinant() (the old tests compared Pf² with MathNet's determinant only and never
    /// the sign or the bivector's own Determinant(); the trace test checked a stored zero diagonal).
    /// </summary>
    public void RunPfaffianDeterminantReference()
    {
        var stats = new DataStatistics(HeavyTrials);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var full = N % 2 == 0 && trial % 3 != 0;
            var planeCount = full ? N / 2 : _random.Next(1, Math.Max(1, (N - 1) / 2) + 1);
            var f = RandomFrameBivector(planeCount, NonNullPair, 1.0, scrambleFrame: true) ?? RandomFrameBivector(planeCount, AnyPair);
            if (f is null) continue;

            stats.Add(Guard(() =>
            {
                var pf = f.Bivector.Pfaffian();
                var det = f.Bivector.Determinant();
                var covers = 2 * f.Planes.Length == N;

                if (!covers)
                    return (pf.Sign.IsZero ? 0.0 : Math.Abs(pf.Value) / Math.Pow(Norm(f.Coefficients), 0.5 * N))
                           + Math.Abs(det.Value) / Math.Pow(Norm(f.Coefficients), N);

                var permutation = f.Planes.SelectMany(p => new[] { p.A, p.B }).ToArray();
                var expectedPf = ReferenceSubspace.Determinant(f.Frame) * PermutationSign(permutation) * f.Planes.Aggregate(1.0, (acc, p) => acc * p.W);

                var err = Math.Abs(pf.Value - expectedPf) / Math.Abs(expectedPf);
                err += Math.Abs(det.Value - expectedPf * expectedPf) / (expectedPf * expectedPf);

                var random = _space.BivectorFromCoefficientsMatrix(Checks.RandomSkew(_random, N, 1.0));
                var randomPf = random.Pfaffian().Value;
                err += Math.Abs(randomPf * randomPf - random.Determinant().Value) / Math.Max(Math.Abs(random.Determinant().Value), double.Epsilon);
                return err;
            }));
        }

        _printResults("Pfaffian (sign and value) and Determinant() of frame bivectors; Pf² = det", stats);
    }

    private static double PermutationSign(int[] permutation)
    {
        var visited = new bool[permutation.Length];
        var sign = 1.0;

        for (var i = 0; i < permutation.Length; i++)
        {
            if (visited[i]) continue;

            var length = 0;
            for (var j = i; !visited[j]; j = permutation[j])
            {
                visited[j] = true;
                length++;
            }

            if (length % 2 == 0) sign = -sign;
        }

        return sign;
    }

    /// <summary>
    /// IsSimpleBlade on frame bivectors (non-orthonormal frame): one plane → true, two planes with weight ratio 1 or
    /// 1e-3 → false (the old tests only had positive cases, so "always true" passed); QuadBladeNormSquared =
    /// 2⟨B,B⟩² − tr(L⁴) = 4·Σ_(k&lt;l) s_k s_l, s_k = w_k²JₐJ_b (0 for one plane), relative to (Σ|s|)².
    /// </summary>
    public void RunSimpleBladeReference()
    {
        var stats = new DataStatistics(HeavyTrials);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var planeCount = N >= 4 && trial % 2 == 0 ? 2 : 1;
            var f = RandomFrameBivector(planeCount, AnyPair);
            if (f is null) continue;

            stats.Add(Guard(() =>
            {
                var err = Decision(f.Bivector.IsSimpleBlade(), planeCount == 1);

                var s = f.Planes.Select(p => p.W * p.W * p.S).ToArray();
                var expected = 0.0;
                for (var k = 0; k < s.Length; k++)
                    for (var l = k + 1; l < s.Length; l++)
                        expected += 4.0 * s[k] * s[l];

                var scale = Math.Pow(f.Planes.Sum(p => p.W * p.W), 2);
                err += Math.Abs(f.Bivector.QuadBladeNormSquared() - expected) / scale;

                if (planeCount == 2)
                {
                    var unbalanced = DenseMatrix.OfMatrix(f.Frame * PlaneMatrix(f.Planes[0], 1.0) * f.Frame.Transpose()
                                                          + f.Frame * PlaneMatrix(f.Planes[1], 1e-3) * f.Frame.Transpose());
                    err += Decision(_space.BivectorFromCoefficientsMatrix(unbalanced).IsSimpleBlade(), false);
                }

                return err;
            }));
        }

        _printResults("IsSimpleBlade decisions (1 plane / 2 planes, ratio 1e-3) and QuadBladeNormSquared = 4Σ s_k s_l", stats);
    }

    private DenseMatrix PlaneMatrix(FramePlane p, double weightFactor)
    {
        var d = new DenseMatrix(N, N);
        d[p.A, p.B] = p.W * weightFactor;
        d[p.B, p.A] = -p.W * weightFactor;
        return d;
    }


    // =================================================================================================
    //  Decompositions
    // =================================================================================================

    /// <summary>
    /// DecomposeToBlades / GetInvariantSubspaces / GetCommutingSubspaces:
    /// (1) random bivectors in every metric: Σ wᵢ(q₁q₂ᵀ − q₂q₁ᵀ) = C (the old tests ran this for Euclidean or positive-
    /// definite spaces only, never for the Krylov/spectral indefinite path or the Witt/Sylvester canonical mapping);
    /// (2) commuting frame bivectors (r planes of any type, scrambled by an isometry): reconstruction, every blade is
    /// L-invariant (‖(I − QQᵀ)LQ‖/‖L‖), blades pairwise commute ([L_i, L_j] = 0) and are M-orthogonal (tr(L_i L_j) = 0),
    /// at most n/2 blades. (3) a "screw" (rotation plane + commuting null plane u∧f, u = f_p + f_q, whose generator has
    /// a nilpotent Jordan block of size 3), the case the indefinite path was rewritten for. Degenerate metrics use the
    /// Euclidean Schur planes of C, which are not L-invariant in general; line (2) exposes that.
    /// </summary>
    public void RunDecompositionReference()
    {
        var random = new DataStatistics(HeavyTrials);
        var commuting = new DataStatistics(HeavyTrials);
        var screw = new DataStatistics(HeavyTrials);
        var screwCount = 0;

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var b = GeneratorScaledBivector(1.0);
            random.Add(Guard(() =>
            {
                var c = b.CoefficientsMatrix;
                return ReconstructionError(b.DecomposeToBlades(), c) + ReconstructionError(b.GetInvariantSubspaces(), c) + ReconstructionError(b.GetCommutingSubspaces(), c);
            }));

            var f = RandomFrameBivector(_random.Next(1, Math.Max(1, N / 2) + 1), AnyPair);
            if (f is not null)
                commuting.Add(Guard(() => CommutingDecompositionError(f.Bivector, f.Bivector.DecomposeToBlades().ToList())
                                          + CommutingDecompositionError(f.Bivector, f.Bivector.GetInvariantSubspaces().ToList())
                                          + CommutingDecompositionError(f.Bivector, f.Bivector.GetCommutingSubspaces().ToList())));

            var screwBivector = ScrewBivector();
            if (screwBivector is not null)
            {
                screwCount++;
                screw.Add(Guard(() => CommutingDecompositionError(screwBivector, screwBivector.DecomposeToBlades().ToList())));
            }
        }

        _printResults("Decompositions of random bivectors reconstruct C (all metrics)", random);
        _printResults("Commuting frame bivectors: reconstruction + L-invariance + commutation + M-orthogonality", commuting);
        if (screwCount > 0)
            _printResults("Screw bivector (rotation + commuting null plane, nilpotent L-block): commuting decomposition", screw);
    }

    private static double ReconstructionError(IEnumerable<TSubspace> blades, RealMatrix c)
    {
        var n = c.RowCount;
        var sum = new DenseMatrix(n, n);
        var err = 0.0;

        foreach (var blade in blades)
        {
            if (blade.SubspaceDimensions != 2)
            {
                err += 1.0;
                continue;
            }

            sum.Add(BladeMatrix(blade), sum);
        }

        return err + (sum - c).FrobeniusNorm() / Norm(c);
    }

    private double CommutingDecompositionError(TBivector bivector, List<TSubspace> blades)
    {
        var c = bivector.CoefficientsMatrix;
        var l = Generator(bivector);
        var lNorm = Norm(l);

        var err = ReconstructionError(blades, c);
        if (blades.Count > N / 2) err += 1.0;

        var generators = new List<RealMatrix>(blades.Count);
        foreach (var blade in blades)
        {
            if (blade.SubspaceDimensions != 2) continue;

            var q = blade.BasisMatrix;
            var lq = l * q;
            err += (lq - q * q.TransposeThisAndMultiply(lq)).FrobeniusNorm() / lNorm;
            generators.Add(BladeMatrix(blade) * M);
        }

        var scale = lNorm * lNorm;
        for (var i = 0; i < generators.Count; i++)
        for (var j = i + 1; j < generators.Count; j++)
        {
            err += (generators[i] * generators[j] - generators[j] * generators[i]).FrobeniusNorm() / scale;
            err += Math.Abs((generators[i] * generators[j]).Trace()) / scale;
        }
        
        return err;
    }

    /// <summary>w₁·f′ₐ∧f′_b (Jₐ = J_b = +1) + w₂·u∧f′_c with u = f′_p + f′_q (J_p = +1, J_q = −1), J_c = +1, disjoint axes.</summary>
    private TBivector? ScrewBivector()
    {
        var positive = _reference.PositiveAxes.OrderBy(_ => _random.Next()).ToArray();
        var negative = _reference.NegativeAxes;
        if (positive.Length < 4 || negative.Length < 1) return null;

        var (r, _) = RandomIsometry();
        var frame = r * _reference.Frame;
        var fa = frame.Column(positive[0]);
        var fb = frame.Column(positive[1]);
        var fp = frame.Column(positive[2]);
        var fc = frame.Column(positive[3]);
        var fq = frame.Column(negative[_random.Next(negative.Length)]);
        var u = fp + fq;

        var w1 = RandomSign() * (0.5 + _random.NextDouble());
        var w2 = RandomSign() * (0.5 + _random.NextDouble());
        var c = (fa.OuterProduct(fb) - fb.OuterProduct(fa)) * w1 + (u.OuterProduct(fc) - fc.OuterProduct(u)) * w2;

        return _space.BivectorFromCoefficientsMatrix(c);
    }


    // =================================================================================================
    //  Projection and support solving
    // =================================================================================================

    /// <summary>
    /// ProjectVector on frame bivectors with r non-null planes (r = 1 uses the simple-blade path, r ≥ 2 the
    /// pseudo-inverse path): p = P v with the M-orthogonal support projector P = U·J_S·UᵀM (relative to ‖P‖‖v‖), and
    /// P(p) = p. The old Euclidean/Witt tests checked proj + rej = v, which holds by definition of RejectionOfVector.
    /// SolveSupport(y = L²z): L·x = y and x ∈ range(L) (P x = x), relative to ‖y‖ and ‖x‖.
    /// </summary>
    public void RunProjectionAndSupportReference()
    {
        var projection = new DataStatistics(HeavyTrials);
        var support = new DataStatistics(HeavyTrials);
        var count = 0;

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var f = RandomFrameBivector(_random.Next(1, Math.Max(1, N / 2) + 1), NonNullPair);
            if (f is null) continue;
            count++;

            var p = FrameSupportProjector(f);
            var pScale = Math.Max(1.0, p.FrobeniusNorm());
            var v = Checks.RandomVector(_random, N);
            var b = f.Bivector;

            projection.Add(Guard(() =>
            {
                var projected = b.ProjectVector(v);
                var err = (projected - p * v).L2Norm() / (pScale * v.L2Norm());
                err += (b.ProjectVector(projected) - projected).L2Norm() / (pScale * v.L2Norm());
                err += (b.RejectionOfVector(v) - (v - projected)).L2Norm() / v.L2Norm();
                return err;
            }));

            support.Add(Guard(() =>
            {
                var z = Checks.RandomVector(_random, N);
                var y = b.ApplyMatrix(b.ApplyMatrix(z));
                var x = b.SolveSupport(y);
                var err = (b.ApplyMatrix(x) - y).L2Norm() / Math.Max(y.L2Norm(), double.Epsilon);
                err += (p * x - x).L2Norm() / (pScale * Math.Max(x.L2Norm(), double.Epsilon));
                return err;
            }));
        }

        if (count == 0) return;

        _printResults("ProjectVector = M-orthogonal support projector U·J·UᵀM (simple and general paths), idempotent", projection);
        _printResults("SolveSupport(L²z): L·x = y and x ∈ range(L)", support);
    }


    // =================================================================================================
    //  Maps
    // =================================================================================================

    /// <summary>
    /// MapUsing(S) = S·C·Sᵀ for any S (relative to ‖S‖²‖C‖); for an isometry S its generator is S·L·S⁻¹;
    /// (non-degenerate) MapUsing(similitude) = MapUsing(matrix) bit for bit, the buffer overload equals it and aliased buffers throw;
    /// ReflectInHyperplane(n) = H·C·Hᵀ with H = I − 2n(Mn)ᵀ/⟨n,n⟩ and ReflectInSubspace(A) = R·C·Rᵀ with R = 2P_A − I
    /// (both never tested), k = 0 and k = n returning C exactly.
    /// </summary>
    public void RunMapReference()
    {
        var stats = new DataStatistics(HeavyTrials);
        var reflections = new DataStatistics(HeavyTrials);
        var identity = DenseMatrix.CreateIdentity(N);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var b = GeneratorScaledBivector(1.0);
            var c = b.CoefficientsMatrix;
            var cNorm = Norm(c);

            stats.Add(Guard(() =>
            {
                var s = identity + Checks.RandomDense(_random, N, N) * 0.3;
                var sNorm = Math.Max(1.0, s.FrobeniusNorm());
                var err = RelativeTo(b.MapUsing(s).CoefficientsMatrix, s * c * s.Transpose(), sNorm * sNorm * cNorm);

                var (r, rInverse) = RandomIsometry();
                var mapped = b.MapUsing(r);
                var expectedL = r * Generator(b) * rInverse;
                err += RelativeTo(Generator(mapped), expectedL, Math.Max(1.0, Math.Pow(r.FrobeniusNorm(), 2)) * Norm(Generator(b)));

                if (!_reference.IsNonDegenerate) return err;

                var similitude = _space.RandomSimilitude(_random, _random.Next(1, N + 1));
                var viaSimilitude = b.MapUsing(similitude);
                err += SameBits(viaSimilitude.CoefficientsMatrix, b.MapUsing(similitude.GetSimilarityMatrix()).CoefficientsMatrix);

                var result = new DenseMatrix(N, N);
                var temp = new DenseMatrix(N, N);
                b.MapUsing(similitude, result, temp);
                err += SameBits(result, viaSimilitude.CoefficientsMatrix);
                err += Checks.ExpectThrows<ArgumentException>(() => b.MapUsing(similitude, result, result));
                return err;
            }));

            if (_reference.Rank == 0) continue;

            reflections.Add(Guard(() =>
            {
                var normal = Checks.RandomNonNullNormal(_reference, _random, 0.3);
                var h = Checks.ReferenceReflection(_reference, normal);
                var hNorm = Math.Max(1.0, h.FrobeniusNorm());
                var err = RelativeTo(b.ReflectInHyperplane(normal).CoefficientsMatrix, h * c * h.Transpose(), hNorm * hNorm * cNorm);

                if (N >= 2)
                {
                    var k = _random.Next(1, N);
                    var subspace = _space.Subspace(Checks.RandomDense(_random, N, k));
                    var q = subspace.BasisMatrix;
                    var gram = q.TransposeThisAndMultiply(M) * q;

                    if (ReferenceSubspace.ConditionNumber(gram) <= 1e4)
                    {
                        var reflector = 2.0 * (q * gram.Inverse() * q.TransposeThisAndMultiply(M)) - identity;
                        var rNorm = Math.Max(1.0, reflector.FrobeniusNorm());
                        err += RelativeTo(b.ReflectInSubspace(subspace).CoefficientsMatrix, reflector * c * reflector.Transpose(), rNorm * rNorm * cNorm);
                    }
                }

                err += SameBits(b.ReflectInSubspace(_space.Scalar(1.0)).CoefficientsMatrix, c);
                err += SameBits(b.ReflectInSubspace(_space.Pseudoscalar()).CoefficientsMatrix, c);
                return err;
            }));
        }

        _printResults("MapUsing = S·C·Sᵀ (any S), isometry ⇒ S·L·S⁻¹, similitude/buffer overloads, aliasing throws", stats);
        if (_reference.Rank > 0)
            _printResults("ReflectInHyperplane = H·C·Hᵀ and ReflectInSubspace = (2P − I)·C·(2P − I)ᵀ", reflections);
    }


    // =================================================================================================
    //  In-place operations and caches
    // =================================================================================================

    /// <summary>
    /// The bivector caches its generator, simplicity flag, support solvers and blades. After AddInPlace, SubtractInPlace,
    /// ScaleInPlace and NormalizeInPlace on a bivector whose caches were filled (generator, NormSquared, ProjectVector,
    /// SolveSupport, ExpAsMatrix, DecomposeToBlades), every result must equal (bit for bit) that of a fresh bivector
    /// with the same coefficients. The start is a simple blade and the update makes it non-simple, so a stale
    /// simplicity flag sends ProjectVector/SolveSupport down the wrong path. The old in-place tests mutated fresh
    /// objects whose caches were empty. Error = number of differing results.
    /// </summary>
    public void RunInPlaceCacheInvalidation()
    {
        if (N < 4) return;

        var stats = new DataStatistics(HeavyTrials);

        for (var trial = 0; trial < HeavyTrials; trial++)
        {
            var u = Checks.RandomVector(_random, N);
            var w = Checks.RandomVector(_random, N);
            var other = GeneratorScaledBivector(1.0);
            var v = Checks.RandomVector(_random, N);

            stats.Add(Guard(() =>
            {
                var err = 0.0;
                var operations = new Action<TBivector>[]
                {
                    x => x.AddInPlace(other),
                    x => x.SubtractInPlace(other),
                    x =>
                    {
                        x.AddInPlace(other);
                        x.ScaleInPlace(-1.75);
                    },
                    x =>
                    {
                        x.AddInPlace(other);
                        x.NormalizeInPlace();
                    }
                };

                foreach (var operation in operations)
                {
                    var b = _space.BivectorFromOuterProduct(u, w);
                    Touch(b, v);
                    operation(b);

                    var fresh = _space.BivectorFromCoefficientsMatrix(b.CoefficientsMatrix.Clone());
                    err += Fingerprint(b, v).Zip(Fingerprint(fresh, v), (x, y) => x == y ? 0.0 : 1.0).Sum();
                }

                return err;
            }));
        }

        _printResults("Cache invalidation after Add/Subtract/Scale/NormalizeInPlace (differing results vs fresh bivector)", stats);
    }

    private static void Touch(TBivector b, RealVector v)
    {
        _ = b.GetIsometryGeneratorMatrix();
        _ = b.NormSquared();
        _ = b.ProjectVector(v);
        _ = b.SolveSupport(v);
        _ = b.ExpAsMatrix();
        _ = b.DecomposeToBlades().ToList();
        _ = b.AsSparseSkewSymmetric();
    }

    private static List<double> Fingerprint(TBivector b, RealVector v)
    {
        var values = new List<double>();
        values.AddRange(b.GetIsometryGeneratorMatrix().ToColumnMajorArray());
        values.Add(b.NormSquared());
        values.AddRange(b.ProjectVector(v).ToArray());
        values.AddRange(b.SolveSupport(v).ToArray());
        values.AddRange(b.ExpAsMatrix().ToColumnMajorArray());
        values.AddRange(b.ApplyMatrix(v).ToArray());

        foreach (var blade in b.DecomposeToBlades())
        {
            values.Add(blade.Weight);
            values.AddRange(blade.BasisMatrix.ToColumnMajorArray());
        }

        return values;
    }
}
