// =====================================================================================================
//  NEW FILE — QuadraticSpaceAccuracyChecks.cs
//
//  Shared, representation-independent reference data and contract checks for the four quadratic-space
//  accuracy evaluators (Euclidean, Canonical, Witt, Sylvester).
//
//  Every expected value is computed from a ReferenceMetricContext — the intended metric M and a frame F
//  with FᵀMF = J = diag(±1, 0) — and never from the code under test. Because the same check runs against
//  every representation, a result that differs between representations of the same metric is a bug in
//  one of them, not a difference between hand-written tests.
//
//  Covered here (previously untested in every evaluator):
//    * IsBivectorExp: identity component of O(p,q), negative-eigenvalue (no real log) maps, radical fixing.
//    * SimilitudeFromIsometryMatrix: improper isometries, signed permutations, large rotations/boosts,
//      reflection-count parity, and the "does not fix the radical" contract for degenerate metrics.
//    * Input-validation contracts (non-isometries, non-skew input, non-simple bivectors, NaN, sizes).
//    * Coefficient ↔ generator conversion, its projection property and radical–radical loss.
//    * Every branch of PlaneExponential (elliptic, hyperbolic, exact/near parabolic, null, near-null,
//      radical planes) against an independent matrix exponential.
//    * Subspace(IReadOnlyDictionary<IndexSet, double>) against exact Plücker coordinates.
//    * The documented summation order of QuadraticSpaceKernels (bit-for-bit, any CPU).
//    * Dense vs sparse input paths (bit-for-bit where the library's arithmetic is exact).
//    * Random generator contracts and optimal frame isometries (rotation and isometry variants).
// =====================================================================================================

using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Utilities.Structures.IndexSets;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations.Spaces;

using RealMatrix = MathNet.Numerics.LinearAlgebra.Matrix<double>;
using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

// ReSharper disable InconsistentNaming
// ReSharper disable CompareOfFloatsByEqualityOperator
/// <summary>Representation-independent reference implementations and contract checks.</summary>
internal static class QuadraticSpaceAccuracyChecks
{
    public const double MachineEpsilon = 2.220446049250313e-16;

    public const int FactorizationCaseCount = 5;


    // =================================================================================================
    //  Reference implementations
    // =================================================================================================

    /// <summary>exp(A) by scaling and squaring a Taylor series (‖A·2⁻ˢ‖₁ ≤ ½).</summary>
    public static RealMatrix ReferenceExp(RealMatrix a)
    {
        ArgumentNullException.ThrowIfNull(a);

        var n = a.RowCount;
        var norm = a.L1Norm();

        var squarings = norm > 0.5 ? (int)Math.Ceiling(Math.Log2(norm / 0.5)) : 0;
        var scaled = a / Math.Pow(2.0, squarings);

        RealMatrix result = DenseMatrix.CreateIdentity(n);
        RealMatrix term = DenseMatrix.CreateIdentity(n);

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

    /// <summary>‖RᵀMR − M‖_F / (‖M‖₂·max(1, ‖R‖_F²)).</summary>
    public static double IsometryError(ReferenceMetricContext reference, RealMatrix r)
    {
        var m = reference.Metric;
        var normSq = Math.Pow(r.FrobeniusNorm(), 2);
        return (r.TransposeThisAndMultiply(m) * r - m).FrobeniusNorm() / (reference.MetricScale * Math.Max(1.0, normSq));
    }

    /// <summary>H(w) = I − 2·w·(Mw)ᵀ/(wᵀMw); an isometry (det −1) for any non-null w, degenerate metrics included.</summary>
    public static RealMatrix ReferenceReflection(ReferenceMetricContext reference, RealVector w)
    {
        var mw = reference.Metric * w;
        var q = w.DotProduct(mw);
        if (q == 0.0)
            throw new ArgumentException("Reflection normal is null.", nameof(w));

        return DenseMatrix.CreateIdentity(reference.Dimensions) - (2.0 / q) * w.OuterProduct(mw);
    }

    /// <summary>Uniform skew matrix scaled to the given Frobenius norm.</summary>
    public static DenseMatrix RandomSkew(Random random, int n, double frobeniusNorm)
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
    public static DenseMatrix RandomDense(Random random, int rows, int columns)
    {
        var a = new DenseMatrix(rows, columns);
        for (var j = 0; j < columns; j++)
            for (var i = 0; i < rows; i++)
                a[i, j] = 2.0 * random.NextDouble() - 1.0;

        return a;
    }

    public static DenseVector RandomVector(Random random, int n)
    {
        var v = new DenseVector(n);
        for (var i = 0; i < n; i++)
            v[i] = 2.0 * random.NextDouble() - 1.0;

        return v;
    }

    /// <summary>n×k matrix with Euclidean-orthonormal columns (thin QR of a random matrix).</summary>
    public static RealMatrix RandomOrthonormalColumns(Random random, int n, int k)
    {
        if (k == 0)
            return new DenseMatrix(n, 0);

        return RandomDense(random, n, k).QR().Q.SubMatrix(0, n, 0, k);
    }

    /// <summary>Random entries of random sign and magnitude 10^[−8, 8]: summation-order differences become visible.</summary>
    public static double[] RandomWideRangeArray(Random random, int n)
    {
        var values = new double[n];
        for (var i = 0; i < n; i++)
        {
            var sign = random.Next(2) == 0 ? -1.0 : 1.0;
            values[i] = sign * (0.5 + random.NextDouble()) * Math.Pow(10.0, 16.0 * random.NextDouble() - 8.0);
        }

        return values;
    }

    /// <summary>
    /// Bivector coefficients C (skew, ‖C‖_F = targetNorm/‖M‖₂) and the reference generator L = C·M (‖L‖ ≲ targetNorm).
    /// </summary>
    public static (DenseMatrix Coefficients, RealMatrix Generator) RandomGenerator(ReferenceMetricContext reference, Random random, double targetNorm)
    {
        var c = RandomSkew(random, reference.Dimensions, targetNorm / reference.MetricScale);
        return (c, c * reference.Metric);
    }

    /// <summary>
    /// Vector with wᵀMw of the requested sign (+1/−1) and |wᵀMw| ≥ ratio·‖w‖·‖Mw‖ (so ‖H(w)‖₂ ≤ 1 + 2/ratio).
    /// Built in frame coordinates (wᵀMw = Σ Jᵢyᵢ²); falls back to a pure frame axis of that sign.
    /// </summary>
    public static RealVector RandomSignedNormal(ReferenceMetricContext reference, Random random, int sign, double ratio)
    {
        var axes = sign > 0 ? reference.PositiveAxes : reference.NegativeAxes;
        if (axes.Length == 0)
            throw new InvalidOperationException("The metric has no direction of the requested sign.");

        var n = reference.Dimensions;
        var y = new DenseVector(n);

        for (var attempt = 0; attempt < 200; attempt++)
        {
            for (var i = 0; i < n; i++)
            {
                var bias = reference.Signs[i] == sign ? 1.5 : 0.5;
                y[i] = bias * (2.0 * random.NextDouble() - 1.0);
            }

            var w = reference.Frame * y;
            var mw = reference.Metric * w;
            var q = w.DotProduct(mw);

            if (Math.Sign(q) == sign && Math.Abs(q) >= ratio * w.L2Norm() * mw.L2Norm())
                return w;
        }

        return reference.Axis(axes[random.Next(axes.Length)]);
    }

    /// <summary>Non-null normal of random sign (see <see cref="RandomSignedNormal"/>).</summary>
    public static RealVector RandomNonNullNormal(ReferenceMetricContext reference, Random random, double ratio)
    {
        if (reference.Rank == 0)
            throw new InvalidOperationException("The metric has no non-null direction.");

        int sign;
        if (reference.PositiveCount == 0) sign = -1;
        else if (reference.NegativeCount == 0) sign = 1;
        else sign = random.Next(2) == 0 ? 1 : -1;

        return RandomSignedNormal(reference, random, sign, ratio);
    }

    /// <summary>H(n₀)·H(n₁)⋯H(n_{count−1}) with well-conditioned random normals.</summary>
    public static RealMatrix RandomReflectionProduct(ReferenceMetricContext reference, Random random, int count, double ratio)
    {
        RealMatrix result = DenseMatrix.CreateIdentity(reference.Dimensions);
        for (var c = 0; c < count; c++)
            result *= ReferenceReflection(reference, RandomNonNullNormal(reference, random, ratio));

        return result;
    }

    /// <summary>Permutation within each sign class with random signs; radical axes fixed. A J-isometry.</summary>
    public static RealMatrix SignedPermutationIsometry(ReferenceMetricContext reference, Random random)
    {
        var n = reference.Dimensions;
        var d = new DenseMatrix(n, n);

        foreach (var axes in new[] { reference.PositiveAxes, reference.NegativeAxes })
        {
            var permuted = axes.OrderBy(_ => random.Next()).ToArray();
            for (var i = 0; i < axes.Length; i++)
                d[permuted[i], axes[i]] = random.Next(2) == 0 ? -1.0 : 1.0;
        }

        foreach (var z in reference.RadicalAxes)
            d[z, z] = 1.0;

        return reference.FromCanonicalOperator(d);
    }

    /// <summary>Isometry that maps the first radical axis f_z to 2·f_z (not radical-fixing; not a product of reflections).</summary>
    public static RealMatrix RadicalScalingIsometry(ReferenceMetricContext reference)
    {
        if (reference.RadicalCount == 0)
            throw new InvalidOperationException("The metric has no radical.");

        var d = DenseMatrix.CreateIdentity(reference.Dimensions);
        d[reference.RadicalAxes[0], reference.RadicalAxes[0]] = 2.0;
        return reference.FromCanonicalOperator(d);
    }

    /// <summary>Negates one positive and one negative axis: det = +1, outside the identity component (p, q ≥ 1).</summary>
    public static RealMatrix PositiveNegativeFlipIsometry(ReferenceMetricContext reference, Random random)
    {
        var d = DenseMatrix.CreateIdentity(reference.Dimensions);
        var a = reference.PositiveAxes[random.Next(reference.PositiveCount)];
        var b = reference.NegativeAxes[random.Next(reference.NegativeCount)];
        d[a, a] = -1.0;
        d[b, b] = -1.0;
        return reference.FromCanonicalOperator(d);
    }

    /// <summary>
    /// −boost(φ) on (f_a₁, f_b₁) ⊕ −I on (f_a₂, f_b₂) (p, q ≥ 2): identity component of O(p, q), but the simple negative
    /// eigenvalues −e^{±φ} admit no real logarithm, so it is not the exponential of any generator.
    /// </summary>
    public static RealMatrix NegatedBoostIsometry(ReferenceMetricContext reference, Random random, double rapidity)
    {
        var positive = reference.PositiveAxes.OrderBy(_ => random.Next()).Take(2).ToArray();
        var negative = reference.NegativeAxes.OrderBy(_ => random.Next()).Take(2).ToArray();

        var ch = Math.Cosh(rapidity);
        var sh = Math.Sinh(rapidity);

        var d = DenseMatrix.CreateIdentity(reference.Dimensions);
        d[positive[0], positive[0]] = -ch;
        d[positive[0], negative[0]] = -sh;
        d[negative[0], positive[0]] = -sh;
        d[negative[0], negative[0]] = -ch;
        d[positive[1], positive[1]] = -1.0;
        d[negative[1], negative[1]] = -1.0;

        return reference.FromCanonicalOperator(d);
    }

    /// <summary>
    /// Σ aᵢbᵢ in the order documented by QuadraticSpaceKernels: 4 interleaved lanes over the largest multiple of 4,
    /// combined as (l0 + l1) + (l2 + l3), then the tail sequentially.
    /// </summary>
    public static double LaneDot(ReadOnlySpan<double> a, ReadOnlySpan<double> b)
    {
        var n = a.Length;
        if (b.Length != n)
            throw new ArgumentException("Vector lengths differ.");

        double l0 = 0.0, l1 = 0.0, l2 = 0.0, l3 = 0.0;
        var i = 0;

        for (; i <= n - 4; i += 4)
        {
            l0 += a[i] * b[i];
            l1 += a[i + 1] * b[i + 1];
            l2 += a[i + 2] * b[i + 2];
            l3 += a[i + 3] * b[i + 3];
        }

        var sum = (l0 + l1) + (l2 + l3);
        for (; i < n; i++)
            sum += a[i] * b[i];

        return sum;
    }

    /// <summary>1 if the throw expectation is not met (no exception, or another type), else 0.</summary>
    public static double ExpectThrows<TException>(Action action) where TException : Exception
    {
        try
        {
            action();
            return 1.0;
        }
        catch (TException)
        {
            return 0.0;
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return 1.0;
        }
    }

    private static double Decision(bool actual, bool expected)
        => actual == expected ? 0.0 : 1.0;

    private static double BitDiffers(double actual, double expected)
        => actual == expected || (double.IsNaN(actual) && double.IsNaN(expected)) ? 0.0 : 1.0;


    // =================================================================================================
    //  Exp image (IsBivectorExp)
    // =================================================================================================

    /// <summary>
    /// Wrong decisions of IsBivectorExp on maps whose answer is known:
    /// I (yes); −I (yes iff no radical and p, q both even); exp(C·M) (yes, degenerate metrics included — it fixes the
    /// radical); one reflection (no, det −1); H(n₊)H(n₊′) and H(n₋)H(n₋′) (yes: a plane rotation of the identity
    /// component); H(n₊)H(n₋) (no: other component); the ± axis flip (no); −boost ⊕ −I for p, q ≥ 2 (no: no real
    /// logarithm); radical scaling (no: does not fix the radical). The old evaluators never called IsBivectorExp.
    /// </summary>
    public static double ExpImageDecisionErrors(QuadraticSpaceBase space, ReferenceMetricContext reference, Random random)
    {
        var n = reference.Dimensions;
        var p = reference.PositiveCount;
        var q = reference.NegativeCount;
        var r = reference.RadicalCount;
        var identity = DenseMatrix.CreateIdentity(n);
        var errors = 0.0;

        errors += Decision(space.IsBivectorExp(identity), true);
        errors += Decision(space.IsBivectorExp(-1.0 * identity), r == 0 && p % 2 == 0 && q % 2 == 0);

        if (reference.Rank > 0)
        {
            var (_, generator) = RandomGenerator(reference, random, 0.5);
            errors += Decision(space.IsBivectorExp(ReferenceExp(generator)), true);

            var w = RandomNonNullNormal(reference, random, 0.25);
            errors += Decision(space.IsBivectorExp(ReferenceReflection(reference, w)), false);
        }

        if (p >= 1)
        {
            var product = ReferenceReflection(reference, RandomSignedNormal(reference, random, 1, 0.25)) *
                          ReferenceReflection(reference, RandomSignedNormal(reference, random, 1, 0.25));
            errors += Decision(space.IsBivectorExp(product), true);
        }

        if (q >= 1)
        {
            var product = ReferenceReflection(reference, RandomSignedNormal(reference, random, -1, 0.25)) *
                          ReferenceReflection(reference, RandomSignedNormal(reference, random, -1, 0.25));
            errors += Decision(space.IsBivectorExp(product), true);
        }

        if (p >= 1 && q >= 1)
        {
            var mixed = ReferenceReflection(reference, RandomSignedNormal(reference, random, 1, 0.25)) *
                        ReferenceReflection(reference, RandomSignedNormal(reference, random, -1, 0.25));
            errors += Decision(space.IsBivectorExp(mixed), false);
            errors += Decision(space.IsBivectorExp(PositiveNegativeFlipIsometry(reference, random)), false);
        }

        if (p >= 2 && q >= 2)
            errors += Decision(space.IsBivectorExp(NegatedBoostIsometry(reference, random, 0.7)), false);

        if (r >= 1)
            errors += Decision(space.IsBivectorExp(RadicalScalingIsometry(reference)), false);

        return errors;
    }


    // =================================================================================================
    //  Isometry factorisation (SimilitudeFromIsometryMatrix)
    // =================================================================================================

    /// <summary>
    /// One factorisation trial on a hard input (cases cycle with caseIndex): 0 = product of 1…rank random reflections
    /// (proper and improper); 1 = signed permutation (exact columns, v_j ∈ {−1, 0, 1}: the v_j ≤ 0 branches);
    /// 2 = exp of a large generator (‖L‖ ≈ 3: large angles / boosts); 3 = −I (non-degenerate) or reflections along
    /// every non-radical frame axis (degenerate); 4 = frame-axis reflections mixed with a random one.
    /// Error = ‖S − sR‖_F/(s·max(1, ‖R‖_F²)) + |ScalingFactor − s|/s + 1 if (−1)^count ≠ sign det R; 10 = exception.
    /// The old evaluators only factorised small rotations, which exercise one branch of the algorithm.
    /// </summary>
    public static double IsometryFactorizationError<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        ReferenceMetricContext reference,
        Random random,
        int caseIndex)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        if (reference.Rank == 0)
            return 0.0;

        var n = reference.Dimensions;
        RealMatrix isometry;

        switch (((caseIndex % FactorizationCaseCount) + FactorizationCaseCount) % FactorizationCaseCount)
        {
            case 0:
                isometry = RandomReflectionProduct(reference, random, 1 + random.Next(Math.Min(reference.Rank, n)), 0.25);
                break;

            case 1:
                isometry = SignedPermutationIsometry(reference, random);
                break;

            case 2:
                isometry = ReferenceExp(RandomGenerator(reference, random, 3.0).Generator);
                break;

            case 3:
                if (reference.IsNonDegenerate)
                {
                    isometry = -1.0 * DenseMatrix.CreateIdentity(n);
                }
                else
                {
                    RealMatrix product = DenseMatrix.CreateIdentity(n);
                    foreach (var axis in reference.PositiveAxes.Concat(reference.NegativeAxes))
                        product *= ReferenceReflection(reference, reference.Axis(axis));
                    isometry = product;
                }
                break;

            default:
            {
                RealMatrix product = DenseMatrix.CreateIdentity(n);
                foreach (var axis in reference.PositiveAxes.Concat(reference.NegativeAxes).Where(_ => random.Next(2) == 0))
                    product *= ReferenceReflection(reference, reference.Axis(axis));
                isometry = product * ReferenceReflection(reference, RandomNonNullNormal(reference, random, 0.25));
                break;
            }
        }

        var scale = 0.5 + 1.5 * random.NextDouble();

        try
        {
            var similitude = space.SimilitudeFromIsometryMatrix(isometry, scale);
            var s = similitude.GetSimilarityMatrix();

            var err = (s - scale * isometry).FrobeniusNorm() / (scale * Math.Max(1.0, Math.Pow(isometry.FrobeniusNorm(), 2)));
            err += Math.Abs(similitude.ScalingFactor - scale) / scale;

            var count = similitude.ReflectionVectorsMatrix.ColumnCount;
            var parity = (count & 1) == 0 ? 1 : -1;
            err += parity == Math.Sign(isometry.Determinant()) ? 0.0 : 1.0;

            return err;
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return 10.0;
        }
    }

    /// <summary>
    /// Degenerate metrics: an isometry that does not fix the radical pointwise (radical scaling, −I) is not a product of
    /// reflections; SimilitudeFromIsometryMatrix must throw InvalidOperationException (it passes the isometry test).
    /// Error = number of unmet expectations.
    /// </summary>
    public static double FactorizationContractErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        ReferenceMetricContext reference)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        if (reference.RadicalCount == 0)
            return 0.0;

        var errors = 0.0;
        var radicalScaling = RadicalScalingIsometry(reference);
        var minusIdentity = -1.0 * DenseMatrix.CreateIdentity(reference.Dimensions);

        errors += space.IsMetricIsometry(radicalScaling) ? 0.0 : 1.0;
        errors += ExpectThrows<InvalidOperationException>(() => space.SimilitudeFromIsometryMatrix(radicalScaling, 1.0));
        errors += ExpectThrows<InvalidOperationException>(() => space.SimilitudeFromIsometryMatrix(minusIdentity, 1.0));

        return errors;
    }


    // =================================================================================================
    //  Input validation contracts
    // =================================================================================================

    /// <summary>
    /// Number of unmet input-validation contracts. Every documented "now validates" path is exercised: non-isometry,
    /// wrong size, non-finite scale or entry, non-skew / non-metric-skew input, non-similarity, non-simple and non-skew
    /// bivector matrices, zero bivector (weight 0, no throw), RandomSimilitude k outside [1, rank], improper rotor
    /// similitude, wrong vector length, non-grade-2 bivector subspace, non-square / NaN eigen-input, zero-matrix scale
    /// (NaN), and size mismatches in the predicates (false, no throw).
    /// </summary>
    public static double InputValidationErrors<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        ReferenceMetricContext reference,
        Random random)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var n = reference.Dimensions;
        var rank = reference.Rank;
        var identity = DenseMatrix.CreateIdentity(n);
        var wrongSize = DenseMatrix.CreateIdentity(n + 1);
        var dense = RandomDense(random, n, n);
        var errors = 0.0;

        // SimilitudeFromIsometryMatrix
        if (rank > 0)
            errors += ExpectThrows<ArgumentException>(() => space.SimilitudeFromIsometryMatrix(dense, 1.0));
        errors += ExpectThrows<ArgumentException>(() => space.SimilitudeFromIsometryMatrix(wrongSize, 1.0));
        errors += ExpectThrows<ArgumentException>(() => space.SimilitudeFromIsometryMatrix(identity, double.NaN));
        errors += ExpectThrows<ArgumentException>(() => space.SimilitudeFromIsometryMatrix(identity, double.PositiveInfinity));

        var withNaN = DenseMatrix.CreateIdentity(n);
        withNaN[0, 0] = double.NaN;
        errors += ExpectThrows<ArgumentException>(() => space.SimilitudeFromIsometryMatrix(withNaN, 1.0));

        // Bivector-based similitudes
        if (n >= 2)
            errors += ExpectThrows<ArgumentException>(() => space.SimilitudeFromBivectorCoefficientsMatrix(dense));
        errors += ExpectThrows<ArgumentException>(() => space.SimilitudeFromBivectorCoefficientsMatrix(new DenseMatrix(n + 1, n + 1)));
        if (rank > 0 && n >= 2)
            errors += ExpectThrows<ArgumentException>(() => space.SimilitudeFromBivectorIsometryGeneratorMatrix(dense));
        errors += ExpectThrows<ArgumentException>(() => space.SimilitudeFromBivectorIsometryGeneratorMatrix(new DenseMatrix(n + 1, n + 1)));

        // SimilitudeFromSimilarityMatrix
        if (rank > 0)
            errors += ExpectThrows<ArgumentException>(() => space.SimilitudeFromSimilarityMatrix(dense));
        errors += ExpectThrows<ArgumentException>(() => space.SimilitudeFromSimilarityMatrix(new DenseMatrix(n, n)));
        errors += double.IsNaN(space.EstimateSimilarityScale(new DenseMatrix(n, n))) ? 0.0 : 1.0;

        // BivectorSubspaceFromMatrix
        if (n >= 2)
        {
            errors += ExpectThrows<ArgumentException>(() => space.BivectorSubspaceFromMatrix(dense));

            try
            {
                var zero = space.BivectorSubspaceFromMatrix(new DenseMatrix(n, n));
                errors += zero.Weight == 0.0 && zero.SubspaceDimensions == 2 ? 0.0 : 1.0;
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                errors += 1.0;
            }
        }

        if (n >= 4)
        {
            var nonSimple = new DenseMatrix(n, n);
            nonSimple[0, 1] = 1.0; nonSimple[1, 0] = -1.0;
            nonSimple[2, 3] = 1.0; nonSimple[3, 2] = -1.0;
            errors += ExpectThrows<ArgumentException>(() => space.BivectorSubspaceFromMatrix(nonSimple));
        }

        // RandomSimilitude
        errors += ExpectThrows<ArgumentOutOfRangeException>(() => space.RandomSimilitude(random, 0, 1.0));
        errors += ExpectThrows<ArgumentOutOfRangeException>(() => space.RandomSimilitude(random, n + 1, 1.0));
        if (rank < n)
            errors += ExpectThrows<ArgumentOutOfRangeException>(() => space.RandomSimilitude(random, rank + 1, 1.0));

        // BivectorFromRotorSimilitude on an improper similitude (one reflection)
        if (rank > 0)
        {
            var normal = RandomNonNullNormal(reference, random, 0.25).ToColumnMatrix();
            errors += ExpectThrows<ArgumentException>(() => space.BivectorFromRotorSimilitude(space.Similitude(normal, 1.0)));
        }

        // Vector-length checks
        var u = RandomVector(random, n);
        var longer = RandomVector(random, n + 1);
        errors += ExpectThrows<ArgumentException>(() => space.InnerProduct(u, longer));
        errors += ExpectThrows<ArgumentException>(() => space.DistanceSquared(longer, u));

        // Predicates answer false for a size mismatch (no exception)
        try
        {
            errors += space.IsMetricIsometry(wrongSize) ? 1.0 : 0.0;
            errors += space.IsMetricSkewSymmetric(wrongSize) ? 1.0 : 0.0;
            errors += space.IsAntiIsometryMap(wrongSize) ? 1.0 : 0.0;
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            errors += 3.0;
        }

        // SimilitudeFromBivector: grade and scale checks
        if (n >= 2)
        {
            var vector = space.Vector(RandomVector(random, n));
            errors += ExpectThrows<InvalidOperationException>(() => space.SimilitudeFromBivector(vector, 1.0));

            var plane = space.BivectorSubspace(RandomVector(random, n), RandomVector(random, n), 0.5);
            errors += ExpectThrows<ArgumentException>(() => space.SimilitudeFromBivector(plane, double.NaN));
        }

        // Eigen-analysis input checks
        var nonSquare = RandomDense(random, n, n + 1);
        errors += ExpectThrows<ArgumentException>(() => space.GetGeneralizedEigenspaces(nonSquare));
        errors += ExpectThrows<ArgumentException>(() => space.GetStandardEigenspaces(nonSquare));
        errors += ExpectThrows<ArgumentException>(() => space.GetGeneralizedEigenspaces(withNaN));

        return errors;
    }


    // =================================================================================================
    //  Coefficient ↔ generator conversion
    // =================================================================================================

    /// <summary>
    /// For L = C·M (reference):
    /// (a) BivectorIsometryGeneratorFromCoefficientsMatrix(C) = C·M;
    /// (b) BivectorCoefficientsFromIsometryGeneratorMatrix(C·M) = C − P_Z·C·P_Z (radical–radical coefficients are not
    ///     encoded in L, P_Z = projector onto ker M; = C for non-degenerate metrics);
    /// (c) non-degenerate: the metric-symmetric part E = M⁻¹S (S symmetric, ‖E‖ ≈ ‖L‖) is discarded:
    ///     coefficients(L + E) = C, and IsMetricSkewSymmetric(L + E) = false while IsMetricSkewSymmetric(L) = true;
    /// (d) BivectorCoefficientsMatrixFromRotorMatrix(exp(C₂·M)) = C₂ − P_Z·C₂·P_Z for a small C₂ (principal log).
    /// Errors relative to ‖C‖_F (+1 per wrong decision; 10 = exception).
    /// </summary>
    public static double GeneratorConversionError(QuadraticSpaceBase space, ReferenceMetricContext reference, Random random)
    {
        if (reference.Rank == 0 || reference.Dimensions < 2)
            return 0.0;

        try
        {
            var n = reference.Dimensions;
            var p = reference.RadicalProjector;
            var (c, l) = RandomGenerator(reference, random, 1.0);
            var cNorm = Math.Max(c.FrobeniusNorm(), double.Epsilon);
            var expected = c - p * c * p;

            var err = (space.BivectorIsometryGeneratorFromCoefficientsMatrix(c) - l).FrobeniusNorm() / (cNorm * reference.MetricScale);
            err += (space.BivectorCoefficientsFromIsometryGeneratorMatrix(l) - expected).FrobeniusNorm() / cNorm;
            err += space.IsMetricSkewSymmetric(l) ? 0.0 : 1.0;

            if (reference.IsNonDegenerate)
            {
                var s = RandomDense(random, n, n);
                s = (DenseMatrix)(s + s.Transpose());
                var e = reference.MetricPseudoInverse * s;
                e = e * (l.FrobeniusNorm() / Math.Max(e.FrobeniusNorm(), double.Epsilon));

                err += (space.BivectorCoefficientsFromIsometryGeneratorMatrix(l + e) - c).FrobeniusNorm() / cNorm;
                err += space.IsMetricSkewSymmetric(l + e) ? 1.0 : 0.0;
            }

            var (c2, l2) = RandomGenerator(reference, random, 0.2);
            var c2Norm = Math.Max(c2.FrobeniusNorm(), double.Epsilon);
            var fromRotor = space.BivectorCoefficientsMatrixFromRotorMatrix(ReferenceExp(l2));
            err += (fromRotor - (c2 - p * c2 * p)).FrobeniusNorm() / c2Norm;

            return err;
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return 10.0;
        }
    }


    // =================================================================================================
    //  PlaneExponential branches (SimilitudeFromBivector)
    // =================================================================================================

    private readonly record struct PlaneCase(string Name, RealVector U, RealVector V, double Parameter, bool AngleWeighted);

    /// <summary>
    /// SimilitudeFromBivector(B, s) = s·exp(C·M), C = w(a bᵀ − b aᵀ), on planes that select every branch of
    /// PlaneExponential (built from frame axes f_i, so the plane type is exact in every representation):
    /// elliptic (+,+) / (−,−) and hyperbolic (+,−) with angle φ = w·√|det G| up to 3.1 / 4; exact parabolic
    /// (u = f_a, v = f_b + f_c); near-parabolic of both signs (v = f_b + (1 ± ε)·f_c, ε down to 1e-9, testing the
    /// claimed continuity of the reflection-pair formula through det G = 0); totally null (G = 0, ClosedForm);
    /// near-null (G = O(ε), ClosedForm); radical planes (u = f_a, v = f_z; u = f_z₁, v = f_z₂ → identity).
    /// Random planes almost never reach the ClosedForm branch, so it was untested.
    /// Returns the largest error over the cases of this trial:
    /// ‖R − s·exp(CM)‖_F/(s·max(1, ‖exp(CM)‖_F)) + |ScalingFactor − s|/s (10 = exception).
    /// </summary>
    public static double PlaneExponentialBranchesError<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        ReferenceMetricContext reference,
        Random random)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        if (reference.Dimensions < 2)
            return 0.0;

        var cases = BuildPlaneCases(reference, random);
        const double scale = 1.25;
        var worst = 0.0;

        foreach (var planeCase in cases)
        {
            try
            {
                var initial = space.BivectorSubspace(planeCase.U, planeCase.V, 1.0);
                var basis = initial.BasisMatrix;
                var a = basis.Column(0);
                var b = basis.Column(1);

                var ma = reference.Metric * a;
                var mb = reference.Metric * b;
                var det = a.DotProduct(ma) * b.DotProduct(mb) - Math.Pow(a.DotProduct(mb), 2);

                var weight = planeCase.AngleWeighted && Math.Abs(det) > 1e-6 * reference.MetricScale * reference.MetricScale
                    ? planeCase.Parameter / Math.Sqrt(Math.Abs(det))
                    : planeCase.Parameter / reference.MetricScale;

                var plane = space.Subspace(basis, weight, assumeOrthonormal: true);
                var similitude = space.SimilitudeFromBivector(plane, scale);
                var r = similitude.GetSimilarityMatrix();

                var pa = plane.BasisMatrix.Column(0);
                var pb = plane.BasisMatrix.Column(1);
                var c = plane.Weight * (pa.OuterProduct(pb) - pb.OuterProduct(pa));
                var expected = ReferenceExp(c * reference.Metric);

                var err = (r - scale * expected).FrobeniusNorm() / (scale * Math.Max(1.0, expected.FrobeniusNorm()));
                err += Math.Abs(similitude.ScalingFactor - scale) / scale;

                worst = Math.Max(worst, err);
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                worst = Math.Max(worst, 10.0);
            }
        }

        return worst;
    }

    private static List<PlaneCase> BuildPlaneCases(ReferenceMetricContext reference, Random random)
    {
        var cases = new List<PlaneCase>();
        var positive = reference.PositiveAxes.OrderBy(_ => random.Next()).ToArray();
        var negative = reference.NegativeAxes.OrderBy(_ => random.Next()).ToArray();
        var radical = reference.RadicalAxes.OrderBy(_ => random.Next()).ToArray();
        var nonRadical = positive.Concat(negative).OrderBy(_ => random.Next()).ToArray();
        var epsilon = new[] { 1e-2, 1e-5, 1e-9 }[random.Next(3)];

        RealVector F(int i) => reference.Axis(i);
        double Uniform(double low, double high) => low + (high - low) * random.NextDouble();

        if (positive.Length >= 2)
            cases.Add(new PlaneCase("elliptic(+,+)", F(positive[0]), F(positive[1]), Uniform(0.1, 3.1), true));

        if (negative.Length >= 2)
            cases.Add(new PlaneCase("elliptic(-,-)", F(negative[0]), F(negative[1]), Uniform(0.1, 3.1), true));

        if (positive.Length >= 1 && negative.Length >= 1)
            cases.Add(new PlaneCase("hyperbolic", F(positive[0]), F(negative[0]), Uniform(0.1, 4.0), true));

        if (positive.Length >= 2 && negative.Length >= 1)
        {
            cases.Add(new PlaneCase("parabolic", F(positive[0]), F(positive[1]) + F(negative[0]), Uniform(0.1, 2.0), false));

            var sign = random.Next(2) == 0 ? -1.0 : 1.0;
            cases.Add(new PlaneCase("near-parabolic", F(positive[0]), F(positive[1]) + (1.0 + sign * epsilon) * F(negative[0]), Uniform(0.1, 2.0), false));
        }

        if (negative.Length >= 2 && positive.Length >= 1)
            cases.Add(new PlaneCase("parabolic(-)", F(negative[0]), F(negative[1]) + F(positive[0]), Uniform(0.1, 2.0), false));

        if (positive.Length >= 2 && negative.Length >= 2)
        {
            cases.Add(new PlaneCase("null", F(positive[0]) + F(negative[0]), F(positive[1]) + F(negative[1]), Uniform(0.1, 2.0), false));
            cases.Add(new PlaneCase("near-null",
                F(positive[0]) + (1.0 - epsilon) * F(negative[0]),
                F(positive[1]) + (1.0 + epsilon) * F(negative[1]),
                Uniform(0.1, 2.0), false));
        }

        if (radical.Length >= 1 && nonRadical.Length >= 1)
            cases.Add(new PlaneCase("radical", F(nonRadical[0]), F(radical[0]), Uniform(0.1, 2.0), false));

        if (radical.Length >= 1 && positive.Length >= 1 && negative.Length >= 1)
            cases.Add(new PlaneCase("near-null(radical)", F(positive[0]) + (1.0 - epsilon) * F(negative[0]), F(radical[0]), Uniform(0.1, 2.0), false));

        if (radical.Length >= 2)
            cases.Add(new PlaneCase("radical-radical", F(radical[0]), F(radical[1]), Uniform(0.1, 2.0), false));

        return cases;
    }


    // =================================================================================================
    //  Subspace from blade terms (Plücker coordinates)
    // =================================================================================================

    /// <summary>
    /// Subspace(IReadOnlyDictionary&lt;IndexSet, double&gt;) on the exact Plücker coordinates P_S = w·det(B[S, :]) of a
    /// random k-blade (all C(n, k) index sets). The result must reproduce them:
    /// max_S |Weight′·det(B′[S, :]) − P_S| / max_S |P_S| (+1 if the grade is wrong; 10 = exception).
    /// This checks the pivot reconstruction, its sign logic, and that the weight absorbs the volume of the
    /// non-orthonormal basis the reconstruction produces. The old test only passed an empty dictionary.
    /// </summary>
    public static double BladeTermsError<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        Random random,
        int grade)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        var n = space.Dimensions;
        if (n > 63 || grade < 0 || grade > n)
            throw new ArgumentOutOfRangeException(nameof(grade));

        var weight = (random.Next(2) == 0 ? -1.0 : 1.0) * (0.5 + 1.5 * random.NextDouble());
        var basis = RandomDense(random, n, grade);

        var masks = new List<ulong>();
        for (var mask = 0UL; mask < 1UL << n; mask++)
            if (System.Numerics.BitOperations.PopCount(mask) == grade)
                masks.Add(mask);

        var terms = new Dictionary<IndexSet, double>(masks.Count);
        var expected = new double[masks.Count];
        var maxExpected = 0.0;

        for (var m = 0; m < masks.Count; m++)
        {
            expected[m] = weight * Minor(basis, masks[m], grade);
            terms[IndexSet.CreateFromUInt64Pattern(masks[m])] = expected[m];
            maxExpected = Math.Max(maxExpected, Math.Abs(expected[m]));
        }

        try
        {
            var subspace = space.Subspace(terms);
            if (subspace.SubspaceDimensions != grade)
                return 1.0;

            var resultBasis = subspace.BasisMatrix;
            var worst = 0.0;

            for (var m = 0; m < masks.Count; m++)
            {
                var actual = subspace.Weight * Minor(resultBasis, masks[m], grade);
                worst = Math.Max(worst, Math.Abs(actual - expected[m]));
            }

            return worst / Math.Max(maxExpected, double.Epsilon);
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return 10.0;
        }
    }

    /// <summary>det of the k×k submatrix of rows in mask (ascending), all k columns; 1 for k = 0.</summary>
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


    // =================================================================================================
    //  Deterministic kernels and storage paths
    // =================================================================================================

    /// <summary>
    /// Bit-for-bit check of the summation order documented by QuadraticSpaceKernels (it claims identical results on
    /// every CPU, with or without Vector256): InnerProduct, NormSquared, DistanceSquared and every entry of
    /// GetMetricGramMatrix must equal <see cref="LaneDot"/> of the exactly metric-weighted operands, on wide-range
    /// inputs where any other order rounds differently; the Gram matrix must be exactly symmetric.
    /// applyMetricExactly must reproduce the library's metric product exactly (it is exact for ±1/0 diagonal and Witt
    /// metrics; for Sylvester pass y_i = LaneDot(M column i, x) on the stored metric).
    /// Error = number of results that differ in any bit.
    /// </summary>
    public static double KernelDeterminismMismatches(QuadraticSpaceBase space, Func<double[], double[]> applyMetricExactly, Random random)
    {
        var n = space.Dimensions;
        var u = RandomWideRangeArray(random, n);
        var v = RandomWideRangeArray(random, n);
        var uVector = DenseVector.OfArray(u);
        var vVector = DenseVector.OfArray(v);

        var mismatches = 0.0;
        mismatches += BitDiffers(space.InnerProduct(uVector, vVector), LaneDot(u, applyMetricExactly(v)));
        mismatches += BitDiffers(space.NormSquared(vVector), LaneDot(v, applyMetricExactly(v)));

        var w = new double[n];
        for (var i = 0; i < n; i++)
            w[i] = u[i] - v[i];
        mismatches += BitDiffers(space.DistanceSquared(uVector, vVector), LaneDot(w, applyMetricExactly(w)));

        var k = Math.Min(n, 4);
        var columns = new double[k][];
        var basis = new DenseMatrix(n, k);
        for (var c = 0; c < k; c++)
        {
            columns[c] = RandomWideRangeArray(random, n);
            basis.SetColumn(c, columns[c]);
        }

        var gram = space.GetMetricGramMatrix(basis);
        for (var i = 0; i < k; i++)
        {
            var weighted = applyMetricExactly(columns[i]);
            for (var j = 0; j <= i; j++)
            {
                var expected = LaneDot(weighted, columns[j]);
                mismatches += BitDiffers(gram[i, j], expected);
                mismatches += BitDiffers(gram[j, i], expected);
            }
        }

        return mismatches;
    }

    /// <summary>
    /// Dense and sparse inputs must give the same results (the library has separate code paths for them): bit-for-bit
    /// for inner products, metric-weighted vectors/columns, Gram matrices and predicate decisions; the generator
    /// C·M (a MathNet product for Sylvester) is returned separately as a relative deviation.
    /// </summary>
    public static (double Mismatches, double GeneratorDeviation) StoragePathConsistency(QuadraticSpaceBase space, Random random)
    {
        var n = space.Dimensions;

        RealVector SparseCopy(RealVector dense) => RealVector.Build.SparseOfVector(dense);

        DenseVector WithZeros()
        {
            var x = RandomVector(random, n);
            for (var i = 0; i < n; i++)
                if (random.Next(3) == 0) x[i] = 0.0;
            return x;
        }

        var ud = WithZeros();
        var vd = WithZeros();
        var us = SparseCopy(ud);
        var vs = SparseCopy(vd);

        var mismatches = 0.0;
        var ipDense = space.InnerProduct(ud, vd);
        mismatches += BitDiffers(space.InnerProduct(us, vs), ipDense);
        mismatches += BitDiffers(space.InnerProduct(ud, vs), ipDense);
        mismatches += BitDiffers(space.NormSquared(us), space.NormSquared(ud));
        mismatches += BitDiffers(space.DistanceSquared(us, vs), space.DistanceSquared(ud, vd));
        mismatches += space.IsNullVector(us) == space.IsNullVector(ud) ? 0.0 : 1.0;

        var weightedDense = space.GetMetricWeightedVector(ud);
        var weightedSparse = space.GetMetricWeightedVector(us);
        for (var i = 0; i < n; i++)
            mismatches += BitDiffers(weightedSparse[i], weightedDense[i]);

        var k = Math.Min(n, 4);
        var bd = RandomDense(random, n, k);
        for (var j = 0; j < k; j++)
            for (var i = 0; i < n; i++)
                if (random.Next(3) == 0) bd[i, j] = 0.0;
        var bs = RealMatrix.Build.SparseOfMatrix(bd);

        var columnsDense = space.GetMetricWeightedColumnVectors(bd);
        var columnsSparse = space.GetMetricWeightedColumnVectors(bs);
        var gramDense = space.GetMetricGramMatrix(bd);
        var gramSparse = space.GetMetricGramMatrix(bs);

        for (var j = 0; j < k; j++)
        {
            for (var i = 0; i < n; i++)
                mismatches += BitDiffers(columnsSparse[i, j], columnsDense[i, j]);

            for (var i = 0; i < k; i++)
                mismatches += BitDiffers(gramSparse[i, j], gramDense[i, j]);
        }

        var square = RandomDense(random, n, n);
        mismatches += space.IsMetricIsometry(RealMatrix.Build.SparseOfMatrix(square)) == space.IsMetricIsometry(square) ? 0.0 : 1.0;

        var c = RandomSkew(random, n, 1.0);
        for (var j = 1; j < n; j++)
            for (var i = 0; i < j; i++)
                if (random.Next(3) == 0)
                {
                    c[i, j] = 0.0;
                    c[j, i] = 0.0;
                }

        var generatorDense = space.BivectorIsometryGeneratorFromCoefficientsMatrix(c);
        var generatorSparse = space.BivectorIsometryGeneratorFromCoefficientsMatrix(RealMatrix.Build.SparseOfMatrix(c));
        var deviation = (generatorSparse - generatorDense).FrobeniusNorm() / Math.Max(generatorDense.FrobeniusNorm(), double.Epsilon);

        return (mismatches, deviation);
    }


    // =================================================================================================
    //  Random generators and optimal frames
    // =================================================================================================

    /// <summary>
    /// Contracts of the random generators: RandomBivectorIsometryGeneratorMatrix is metric-skew (‖ML + LᵀM‖ relative,
    /// and IsMetricSkewSymmetric); both RandomOrthonormalMatrix overloads are isometries (relative residual, and
    /// IsIsometryMap); RandomSimilitude(k ∈ [1, rank], s) satisfies SᵀMS = s²M with k normals and scale s;
    /// RandomBivector coefficients are exactly skew. 10 = exception.
    /// </summary>
    public static double RandomGeneratorsError<TSpace, TSubspace, TBivector, TSimilitude>(
        QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude> space,
        ReferenceMetricContext reference,
        Random random)
        where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
        where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
        where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
        where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
    {
        try
        {
            var err = 0.0;

            var l = space.RandomBivectorIsometryGeneratorMatrix(random);
            var ml = reference.Metric * l;
            err += (ml + ml.Transpose()).FrobeniusNorm() / (reference.MetricScale * Math.Max(l.FrobeniusNorm(), double.Epsilon));
            err += space.IsMetricSkewSymmetric(l) ? 0.0 : 1.0;

            var r1 = space.RandomOrthonormalMatrix(random);
            err += IsometryError(reference, r1) + (space.IsIsometryMap(r1) ? 0.0 : 1.0);

            var r0 = space.RandomOrthonormalMatrix();
            err += IsometryError(reference, r0) + (space.IsIsometryMap(r0) ? 0.0 : 1.0);

            if (reference.Rank > 0)
            {
                const double scale = 1.5;
                var k = 1 + random.Next(reference.Rank);
                var similitude = space.RandomSimilitude(random, k, scale);

                err += IsometryError(reference, similitude.GetSimilarityMatrix() / scale);
                err += similitude.ReflectionVectorsMatrix.ColumnCount == k ? 0.0 : 1.0;
                err += Math.Abs(similitude.ScalingFactor - scale) / scale;
            }

            var coefficients = space.RandomBivector(random).CoefficientsMatrix;
            err += (coefficients + coefficients.Transpose()).FrobeniusNorm() == 0.0 ? 0.0 : 1.0;

            return err;
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return 10.0;
        }
    }

    /// <summary>
    /// Non-degenerate metrics, through the public dispatch (Euclidean / Cholesky / Newton): for A (n×k, k = min(n, 4)),
    /// B = exp(C·M)·A must be reconstructed by GetOptimalFrameRotationMatrix and ...ViaNewton (det &gt; 0), and
    /// B′ = H·A with H an improper product of reflections by GetOptimalFrameIsometryMatrix and ...ViaNewton (the
    /// isometry variants were never tested). Error = Σ (isometry error + ‖X·A − B‖_F/max(1, ‖B‖_F));
    /// Improper = fraction of rotation results with det ≤ 0. 10 = exception.
    /// </summary>
    public static (double Error, double Improper) OptimalFrameMapsError(QuadraticSpaceBase space, ReferenceMetricContext reference, Random random)
    {
        if (!reference.IsNonDegenerate || reference.Dimensions < 2)
            return (0.0, 0.0);

        var n = reference.Dimensions;
        var k = Math.Min(n, 4);

        try
        {
            var a = RandomDense(random, n, k);
            var b = ReferenceExp(RandomGenerator(reference, random, 0.3).Generator) * a;
            var reflections = RandomReflectionProduct(reference, random, Math.Min(reference.Rank, random.Next(2) == 0 ? 1 : 3) | 1, 0.5);
            var bImproper = reflections * a;

            double Fit(RealMatrix x, RealMatrix target)
                => IsometryError(reference, x) + (x * a - target).FrobeniusNorm() / Math.Max(1.0, target.FrobeniusNorm());

            var rotation = space.GetOptimalFrameRotationMatrix(a, b);
            var rotationNewton = space.GetOptimalFrameRotationMatrixViaNewton(a, b);
            var isometry = space.GetOptimalFrameIsometryMatrix(a, bImproper);
            var isometryNewton = space.GetOptimalFrameIsometryMatrixViaNewton(a, bImproper);

            var err = Fit(rotation, b) + Fit(rotationNewton, b) + Fit(isometry, bImproper) + Fit(isometryNewton, bImproper);

            var improper = 0.0;
            improper += rotation.Determinant() > 0.0 ? 0.0 : 0.5;
            improper += rotationNewton.Determinant() > 0.0 ? 0.0 : 0.5;

            return (err, improper);
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return (10.0, 1.0);
        }
    }


    // =================================================================================================
    //  Eigenspace checks (metric independent)
    // =================================================================================================

    /// <summary>Q·J·Qᵀ: a 2×2 Jordan block at 0.5, then the distinct eigenvalues 2, 3, …; Q random orthogonal.</summary>
    public static RealMatrix DefectiveMap(Random random, int n)
    {
        var j = new DenseMatrix(n, n);
        j[0, 0] = 0.5;
        if (n >= 2)
        {
            j[1, 1] = 0.5;
            j[0, 1] = 1.0;
        }

        for (var i = 2; i < n; i++)
            j[i, i] = i;

        var q = RandomDense(random, n, n).QR().Q;
        return q * j.TransposeAndMultiply(q);
    }

    public static int EigenspaceDimensionAt<TSubspace>(Dictionary<System.Numerics.Complex, TSubspace> eigenspaces, double lambda)
        where TSubspace : QuadraticSubspaceBase
    {
        var dimensions = 0;
        foreach (var (key, subspace) in eigenspaces)
            if (System.Numerics.Complex.Abs(key - lambda) <= 1e-6)
                dimensions += subspace.SubspaceDimensions;

        return dimensions;
    }

    /// <summary>Structure (non-empty, non-trivial, Σ dim = n) + Σ ‖AB − B(B⁺AB)‖_F/(‖A‖_F‖B‖_F).</summary>
    public static double GeneralizedEigenspaceError<TSubspace>(RealMatrix a, Dictionary<System.Numerics.Complex, TSubspace> eigenspaces)
        where TSubspace : QuadraticSubspaceBase
    {
        var n = a.RowCount;
        var aNorm = Math.Max(a.FrobeniusNorm(), double.Epsilon);
        var err = eigenspaces.Count == 0 ? 1.0 : 0.0;
        var total = 0;

        foreach (var (_, subspace) in eigenspaces)
        {
            var k = subspace.SubspaceDimensions;
            if (k < 1) { err += 1.0; continue; }

            total += k;
            var basis = subspace.BasisMatrix;
            var ab = a * basis;
            err += (ab - basis * (basis.PseudoInverse() * ab)).FrobeniusNorm() / (aNorm * basis.FrobeniusNorm());
        }

        return err + (total == n ? 0.0 : 1.0);
    }

    /// <summary>
    /// Structure (non-empty, non-trivial, Σ dim ≤ n) + Σ ‖(A − λI)B‖_F/(‖A‖_F‖B‖_F) (real λ) or
    /// ‖((A − σI)² + ω²I)B‖_F/(‖A‖_F²‖B‖_F) (pair σ ± iω).
    /// </summary>
    public static double StandardEigenspaceError<TSubspace>(RealMatrix a, Dictionary<System.Numerics.Complex, TSubspace> eigenspaces)
        where TSubspace : QuadraticSubspaceBase
    {
        var n = a.RowCount;
        var aNorm = Math.Max(a.FrobeniusNorm(), double.Epsilon);
        var identity = DenseMatrix.CreateIdentity(n);
        var err = eigenspaces.Count == 0 ? 1.0 : 0.0;
        var total = 0;

        foreach (var (lambda, subspace) in eigenspaces)
        {
            var k = subspace.SubspaceDimensions;
            var basis = subspace.BasisMatrix;
            if (k < 1 || basis.FrobeniusNorm() == 0.0) { err += 1.0; continue; }

            total += k;
            var shifted = a - lambda.Real * identity;
            var shiftedBasis = shifted * basis;

            var residual = lambda.Imaginary == 0.0
                ? shiftedBasis.FrobeniusNorm() / aNorm
                : (shifted * shiftedBasis + lambda.Imaginary * lambda.Imaginary * basis).FrobeniusNorm() / (aNorm * aNorm);

            err += residual / basis.FrobeniusNorm();
        }

        return err + (total <= n ? 0.0 : 1.0);
    }
}
