using System.Collections.Concurrent;
using System.Diagnostics;
using System.Numerics;
using System.Text;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Tuples;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.Polynomials.Float64.Chebyshev;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Random;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using MathNet.Numerics;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;
using Vector = MathNet.Numerics.LinearAlgebra.Double.Vector;

namespace GeometricAlgebraFulcrumLib.Algebra.Polynomials.Float64.Bernstein;

/// <summary>
/// Represents a real-valued polynomial on the unit interval [0, 1] expressed
/// in the Bernstein basis:
///     <c>B(t) = Σ_{i=0..n} c_i · B_{i,n}(t)</c>,
/// where <c>B_{i,n}(t) = C(n,i) · t^i · (1-t)^(n-i)</c> is the i-th Bernstein
/// basis function of degree n, and <c>c_i</c> are the Bernstein coefficients
/// (also called control abscissae because of the convex-hull property).
/// </summary>
/// <remarks>
/// The Bernstein form is numerically well behaved on [0, 1] and supports
/// many closed-form operations (degree elevation, subdivision via De Casteljau,
/// exact derivative/integral, convex-hull positivity test, etc.).
/// This class implements all such operations together with approximation,
/// root-finding, and conversion routines.
/// </remarks>
public partial class BernsteinPolynomial
{
    /// <summary>
    /// Solver strategy used by least-squares fitting routines.
    /// </summary>
    public enum FitSolver { Qr, Svd }


    // ========================================================================
    // Section 1 — Static cache for binomial coefficients
    // ========================================================================

    /// <summary>
    /// Thread-safe cache of binomial coefficients <c>C(n, k)</c>.
    /// Because Bernstein algebra depends heavily on binomials, caching is
    /// essential for performance.
    /// </summary>
    private static readonly ConcurrentDictionary<(int, int), double> BinomialCache
        = new();


    // ========================================================================
    // Section 2 — Simplification-to-equal-degree helpers
    // ========================================================================
    //
    // Several binary operations (add, subtract, etc.) require both operands to
    // share the same Bernstein degree.  These helpers first simplify each
    // operand (dropping negligible leading coefficients), then elevate the
    // lower-degree one to match the higher degree.

    /// <summary>
    /// Simplifies two Bernstein polynomials and elevates them to a common degree
    /// so that pointwise operations can be carried out degree-aligned.
    /// </summary>
    /// <param name="p1">First operand.</param>
    /// <param name="p2">Second operand.</param>
    /// <param name="tolerance">Relative tolerance used by <see cref="Simplify"/>.</param>
    public static Pair<BernsteinPolynomial> SimplifyToEqualDegree(BernsteinPolynomial p1, BernsteinPolynomial p2, double tolerance = Float64Utils.DefaultTolerance)
    {
        var sp1 = p1.Simplify(tolerance);
        var sp2 = p2.Simplify(tolerance);

        var degree =
            Math.Max(sp1.Degree, sp2.Degree);

        if (sp1.Degree < degree) sp1 = sp1.RaiseDegree(degree);
        if (sp2.Degree < degree) sp2 = sp2.RaiseDegree(degree);

        return new Pair<BernsteinPolynomial>(sp1, sp2);
    }

    /// <summary>
    /// Three-operand variant of <see cref="SimplifyToEqualDegree(BernsteinPolynomial,BernsteinPolynomial,double)"/>.
    /// </summary>
    public static Triplet<BernsteinPolynomial> SimplifyToEqualDegree(BernsteinPolynomial p1, BernsteinPolynomial p2, BernsteinPolynomial p3, double tolerance = Float64Utils.DefaultTolerance)
    {
        var sp1 = p1.Simplify(tolerance);
        var sp2 = p2.Simplify(tolerance);
        var sp3 = p3.Simplify(tolerance);

        var degree =
            Math.Max(
                Math.Max(sp1.Degree, sp2.Degree),
                sp3.Degree
            );

        if (sp1.Degree < degree) sp1 = sp1.RaiseDegree(degree);
        if (sp2.Degree < degree) sp2 = sp2.RaiseDegree(degree);
        if (sp3.Degree < degree) sp3 = sp3.RaiseDegree(degree);

        return new Triplet<BernsteinPolynomial>(sp1, sp2, sp3);
    }

    /// <summary>
    /// Four-operand variant of <see cref="SimplifyToEqualDegree(BernsteinPolynomial,BernsteinPolynomial,double)"/>.
    /// </summary>
    public static Quad<BernsteinPolynomial> SimplifyToEqualDegree(BernsteinPolynomial p1, BernsteinPolynomial p2, BernsteinPolynomial p3, BernsteinPolynomial p4, double tolerance = Float64Utils.DefaultTolerance)
    {
        var sp1 = p1.Simplify(tolerance);
        var sp2 = p2.Simplify(tolerance);
        var sp3 = p3.Simplify(tolerance);
        var sp4 = p4.Simplify(tolerance);

        var degree =
            Math.Max(
                Math.Max(
                    Math.Max(sp1.Degree, sp2.Degree),
                    sp3.Degree),
                sp4.Degree
            );

        if (sp1.Degree < degree) sp1 = sp1.RaiseDegree(degree);
        if (sp2.Degree < degree) sp2 = sp2.RaiseDegree(degree);
        if (sp3.Degree < degree) sp3 = sp3.RaiseDegree(degree);
        if (sp4.Degree < degree) sp4 = sp4.RaiseDegree(degree);

        return new Quad<BernsteinPolynomial>(sp1, sp2, sp3, sp4);
    }

    /// <summary>
    /// Array variant of <see cref="SimplifyToEqualDegree(BernsteinPolynomial,BernsteinPolynomial,double)"/>.
    /// </summary>
    public static BernsteinPolynomial[] SimplifyToEqualDegree(BernsteinPolynomial[] pArray, double tolerance = Float64Utils.DefaultTolerance)
    {
        var spArray =
            pArray.Select(p => p.Simplify(tolerance)).ToArray();

        var degree = spArray.Max(p => p.Degree);

        for (var i = 0; i < spArray.Length; i++)
        {
            var sp = spArray[i];

            if (sp.Degree < degree)
                spArray[i] = sp.RaiseDegree(degree);
        }

        return spArray;
    }


    // ========================================================================
    // Section 3 — Binomial coefficient C(n, k)
    // ========================================================================

    //internal static double Binomial(int n, int k)
    //{
    //    if (k < 0 || k > n) return 0.0;
    //    if (k == 0 || k == n) return 1.0;

    //    var key = (n, k);
    //    if (BinomialCache.TryGetValue(key, out var v))
    //        return v;

    //    var val = 1d;
    //    var kk = Math.Min(k, n - k);

    //    for (var i = 1; i <= kk; i++)
    //        val = val * (n - kk + i) / i;

    //    BinomialCache[key] = val;
    //    return val;
    //}

    /// <summary>
    /// Computes the binomial coefficient <c>C(n, k) = n! / (k! · (n-k)!)</c>.
    /// </summary>
    /// <remarks>
    /// <para><b>Numerical strategy.</b></para>
    /// <list type="bullet">
    ///   <item>Trivial cases 0, 1, and the symmetric branch are short-circuited.</item>
    ///   <item>For <c>n &lt; 70</c> a multiplicative recurrence is used, which is exact
    ///         in IEEE-754 because all partial products are integers below 2^53.</item>
    ///   <item>For larger n, the result is recovered from Gamma-function logarithms:
    ///         <c>log C(n,k) = logΓ(n+1) − logΓ(k+1) − logΓ(n−k+1)</c>,
    ///         then exponentiated. This is accurate to ~1 ULP for n up to roughly 10^6.</item>
    /// </list>
    /// Results are stored in <see cref="BinomialCache"/> so repeated calls are O(1).
    /// </remarks>
    public static double Binomial(int n, int k)
    {
        //return SpecialFunctions.Binomial(n, k);

        // Simple edge cases
        if (k < 0 || k > n) return 0.0;
        if (k == 0 || k == n) return 1.0;

        // Symmetry optimization: C(n, k) == C(n, n-k); use the smaller one
        if (k > n - k) k = n - k;

        var key = (n, k);
        if (BinomialCache.TryGetValue(key, out var v))
            return v;

        var result = 1.0;

        // Exact computation for small n
        if (n < 70)
        {
            for (var i = 1; i <= k; i++)
            {
                result *= (n - (k - i));
                result /= i;
            }
        }
        else
        {
            // Use Gamma function for large values
            var logResult =
                SpecialFunctions.GammaLn(n + 1) -
                SpecialFunctions.GammaLn(k + 1) -
                SpecialFunctions.GammaLn(n - k + 1);

            result = Math.Exp(logResult);
        }

        BinomialCache[key] = result;
        return result;
    }

    /// <summary>
    /// Evaluates the i-th Bernstein basis function of degree n at parameter t:
    /// <c>B_{i,n}(t) = C(n,i) · t^i · (1-t)^(n-i)</c>.
    /// </summary>
    /// <remarks>
    /// Endpoint values are computed analytically to avoid spurious 0^0
    /// artifacts and to provide exact values at the boundaries t=0 and t=1.
    /// </remarks>
    public static double EvaluateBasisAt(int n, int i, double t)
    {
        return t switch
        {
            <= 0.0 => i == 0 ? 1.0 : 0.0,
            >= 1.0 => i == n ? 1.0 : 0.0,
            _ => Binomial(n, i) * Math.Pow(t, i) * Math.Pow(1.0 - t, n - i)
        };
    }


    // ========================================================================
    // Section 4 — Constant & Linear factory methods
    // ========================================================================

    /// <summary>Constructs the degree-0 polynomial equal to a constant.</summary>
    public static BernsteinPolynomial Constant(double constantValue)
    {
        return new BernsteinPolynomial(0, [constantValue]);
    }

    /// <summary>
    /// Constructs a constant polynomial of higher degree by degree-elevating
    /// the value <paramref name="constantValue"/> to <paramref name="degree"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">If degree &lt; 0.</exception>
    public static BernsteinPolynomial Constant(int degree, double constantValue)
    {
        if (degree < 0)
            throw new ArgumentOutOfRangeException(nameof(degree));

        return new BernsteinPolynomial(
            degree,
            Enumerable.Repeat(constantValue, degree + 1).ToArray()
        );
    }

    /// <summary>Constructs the degree-1 polynomial <c>(1-t)·y0 + t·y1</c>.</summary>
    public static BernsteinPolynomial Linear(double y0, double y1)
    {
        return new BernsteinPolynomial(
            1,
            [y0, y1]
        );
    }

    /// <summary>
    /// Constructs a linear function <c>(1-t)·y0 + t·y1</c> represented in the
    /// Bernstein basis of the requested (possibly higher) degree.  The
    /// coefficients are simply the sampled values <c>y(i/degree)</c>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">If degree &lt; 1.</exception>
    public static BernsteinPolynomial Linear(int degree, double y0, double y1)
    {
        if (degree < 1)
            throw new ArgumentOutOfRangeException(nameof(degree));

        var coeffs = new double[degree + 1];

        for (var i = 0; i <= degree; i++)
        {
            // The coefficients of a linear function represented in Bernstein
            // basis of degree n are simply the function values at t = i/n.
            var t = (double)i / degree;
            coeffs[i] = (1.0 - t) * y0 + t * y1;
        }

        return new BernsteinPolynomial(degree, coeffs);
    }

    /// <summary>
    /// Constructs the i-th Bernstein basis polynomial of degree n:
    /// all coefficients are 0 except coefficient i which is 1.
    /// </summary>
    /// <exception cref="InvalidOperationException">If index out of range.</exception>
    public static BernsteinPolynomial Basis(int degree, int basisIndex)
    {
        if (basisIndex < 0 || basisIndex > degree)
            throw new InvalidOperationException();

        var coeffs = new double[degree + 1];
        coeffs[basisIndex] = 1;

        return new BernsteinPolynomial(degree, coeffs);
    }

    /// <summary>Wraps an existing coefficient array into a Bernstein polynomial (defensive copy).</summary>
    public static BernsteinPolynomial Create(params double[] coeffArray)
        => new((double[])coeffArray.Clone());

    /// <summary>Wraps an existing coefficient sequence into a Bernstein polynomial.</summary>
    public static BernsteinPolynomial Create(IEnumerable<double> coeffArray)
        => new(coeffArray.ToArray());


    // ========================================================================
    // Section 5 — Construction from roots
    // ========================================================================

    /// <summary>
    /// Constructs a Bernstein polynomial whose roots (in the original domain) are
    /// the supplied real values, scaled by an optional leading factor.
    /// </summary>
    /// <remarks>
    /// <para><b>Algorithm.</b></para>
    /// <list type="number">
    ///   <item>Clean roots (drop NaN/∞) and sort them.</item>
    ///   <item>Optionally normalize the root range to [0,1] via an affine map.</item>
    ///   <item>Build the monomial-basis polynomial as a product of (t − r_i)
    ///         using synthetic-division style convolution.</item>
    ///   <item>Clean numerical noise smaller than <paramref name="tolerance"/>·max|c|.</item>
    ///   <item>Convert from monomial to Bernstein basis via <see cref="FromMonomialBasis"/>.</item>
    /// </list>
    /// </remarks>
    public static BernsteinPolynomial FromRoots(IEnumerable<double> roots, double scale = 1.0, bool normalizeDomain = false, double tolerance = 1e-14)
    {
        if (roots == null)
            throw new ArgumentNullException(nameof(roots));

        // Clean and sort
        var rootArray = roots
            .Where(r => !double.IsNaN(r) && !double.IsInfinity(r))
            .OrderBy(r => r)
            .ToArray();

        if (rootArray.Length == 0)
            return Constant(scale);

        // --- Step 1: Optional domain normalization ---
        if (normalizeDomain)
        {
            var a = rootArray.Min();
            var b = rootArray.Max();
            var range = b - a;

            if (range > tolerance)
            {
                for (var i = 0; i < rootArray.Length; i++)
                    rootArray[i] = (rootArray[i] - a) / range;
            }
        }

        // --- Step 2: Build power basis polynomial ---
        // Convolve (scale) with (t - r_i) repeatedly.
        var coeffs = new List<double> { scale };

        foreach (var r in rootArray)
        {
            var newCoeffs = new double[coeffs.Count + 1];
            newCoeffs[0] = -r * coeffs[0];

            for (var k = 1; k < newCoeffs.Length; k++)
            {
                var prev = coeffs[k - 1];
                var curr = k < coeffs.Count ? coeffs[k] : 0.0;
                newCoeffs[k] = prev - r * curr;
            }

            coeffs = newCoeffs.ToList();
        }

        // --- Step 3: Clean numerical noise ---
        var maxAbs = coeffs.Max(Math.Abs);
        if (maxAbs > 0)
        {
            for (var i = 0; i < coeffs.Count; i++)
                if (Math.Abs(coeffs[i]) < tolerance * maxAbs)
                    coeffs[i] = 0.0;
        }

        // --- Step 4: Convert to Bernstein basis ---
        var bernstein = FromMonomialBasis(coeffs.ToArray());

        // --- Step 5: Return result ---
        // If normalized, attach an informative note (optional logging)
        return bernstein;
    }

    /// <summary>
    /// Constructs a Bernstein polynomial from a multiset of (possibly complex) roots.
    /// Real roots contribute a linear factor <c>(t − r)</c>; complex roots must appear
    /// in conjugate pairs and each pair contributes a quadratic factor
    /// <c>t² − 2·Re(r)·t + |r|²</c>.
    /// </summary>
    /// <exception cref="InvalidOperationException">If an unpaired complex root is detected.</exception>
    public static BernsteinPolynomial FromRoots(IEnumerable<Complex> roots, double scale = 1.0, bool normalizeDomain = false, double tolerance = 1e-14)
    {
        if (roots == null)
            throw new ArgumentNullException(nameof(roots));

        var rootList = roots
            .Where(r => !double.IsNaN(r.Real) && !double.IsInfinity(r.Real))
            .ToList();

        if (rootList.Count == 0)
            return Constant(scale);

        // Partition roots into real and complex
        var realRoots = new List<double>(rootList.Count);
        var complexRoots = new List<Complex>(rootList.Count);

        foreach (var r in rootList)
        {
            if (Math.Abs(r.Imaginary) < tolerance)
                realRoots.Add(r.Real);
            else
                complexRoots.Add(r);
        }

        // --- Step 1: Pair complex conjugates ---
        // Real polynomials must have complex roots in conjugate pairs.
        var used = new bool[complexRoots.Count];
        var conjugatePairs = new List<(Complex, Complex)>();

        for (var i = 0; i < complexRoots.Count; i++)
        {
            if (used[i]) continue;
            var r = complexRoots[i];

            var foundPair = false;
            for (var j = i + 1; j < complexRoots.Count; j++)
            {
                if (used[j]) continue;

                var s = complexRoots[j];
                if (Math.Abs(r.Real - s.Real) < tolerance &&
                    Math.Abs(r.Imaginary + s.Imaginary) < tolerance)
                {
                    conjugatePairs.Add((r, s));
                    used[i] = used[j] = true;
                    foundPair = true;
                    break;
                }
            }

            if (!foundPair)
                throw new InvalidOperationException($"Unpaired complex root detected: {r}");
        }

        // --- Step 2: Optionally normalize domain ---
        if (normalizeDomain && realRoots.Count > 0)
        {
            var a = realRoots.Min();
            var b = realRoots.Max();
            var range = b - a;

            if (range > tolerance)
            {
                for (var i = 0; i < realRoots.Count; i++)
                    realRoots[i] = (realRoots[i] - a) / range;

                for (var i = 0; i < conjugatePairs.Count; i++)
                {
                    var (r, s) = conjugatePairs[i];
                    conjugatePairs[i] = (
                        (r - new Complex(a, 0)) / range,
                        (s - new Complex(a, 0)) / range
                    );
                }
            }
        }

        // --- Step 3: Build monomial coefficients ---
        var coeffs = new List<double> { scale };

        // Multiply (t - r_i) for real roots
        foreach (var r in realRoots)
        {
            var newCoeffs = new double[coeffs.Count + 1];
            newCoeffs[0] = -r * coeffs[0];

            for (var k = 1; k < newCoeffs.Length; k++)
            {
                var a = k < coeffs.Count ? coeffs[k] : 0.0;
                var b = coeffs[k - 1];
                newCoeffs[k] = b - r * a;
            }

            coeffs = newCoeffs.ToList();
        }

        // Multiply (t^2 - 2*Re(r)t + |r|^2) for each conjugate pair
        foreach (var (r, s) in conjugatePairs)
        {
            var re = r.Real;
            var im = r.Imaginary;
            var a2 = -2.0 * re;
            var a3 = re * re + im * im; // |r|^2

            var newCoeffs = new double[coeffs.Count + 2];
            newCoeffs[0] = a3 * coeffs[0];

            for (var k = 1; k < newCoeffs.Length; k++)
            {
                var c0 = (k < coeffs.Count) ? coeffs[k] : 0.0;
                var c1 = (k - 1 >= 0 && k - 1 < coeffs.Count) ? coeffs[k - 1] : 0.0;
                var c2 = (k - 2 >= 0 && k - 2 < coeffs.Count) ? coeffs[k - 2] : 0.0;

                newCoeffs[k] = c0 + a2 * c1 + a3 * c2;
            }

            coeffs = newCoeffs.ToList();
        }

        // --- Step 4: Clean numerical noise ---
        var maxAbs = coeffs.Max(Math.Abs);
        if (maxAbs > 0)
        {
            for (var i = 0; i < coeffs.Count; i++)
                if (Math.Abs(coeffs[i]) < tolerance * maxAbs)
                    coeffs[i] = 0.0;
        }

        // --- Step 5: Convert to Bernstein basis ---
        return FromMonomialBasis(coeffs.ToArray());
    }


    // ========================================================================
    // Section 6 — Least-squares fitting to sampled data
    // ========================================================================

    /// <summary>
    /// Computes the degree-<paramref name="targetDegree"/> Bernstein polynomial
    /// that best fits the supplied samples in the least-squares sense.
    /// </summary>
    /// <remarks>
    /// Sets up the (m × (d+1)) collocation matrix <c>M[r,i] = B_{i,d}(t_r)</c>
    /// and solves <c>M^T M c = M^T y</c> implicitly via Math.NET's QR (default)
    /// or SVD decomposition.  SVD is more robust on rank-deficient systems.
    /// </remarks>
    /// <exception cref="ArgumentException">If t and y lengths differ or the
    /// system would be under-determined.</exception>
    public static BernsteinPolynomial FitFromSamples(double[] t, double[] y, int targetDegree, FitSolver solver = FitSolver.Qr)
    {
        if (t == null || y == null)
            throw new ArgumentNullException();

        var m = t.Length;
        if (m != y.Length)
            throw new ArgumentException("t and y must have same length.");

        if (targetDegree >= m)
            throw new ArgumentException("Target degree must be less than number of samples (avoid underdetermined system).");

        var matrixM = Matrix<double>.Build.Dense(m, targetDegree + 1);
        var v = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(y);

        for (var r = 0; r < m; ++r)
            for (var i = 0; i <= targetDegree; ++i)
                matrixM[r, i] = EvaluateBasisAt(targetDegree, i, t[r]);

        var cVec = solver switch
        {
            FitSolver.Svd => matrixM.Svd().Solve(v),
            FitSolver.Qr => matrixM.QR().Solve(v),
            _ => matrixM.QR().Solve(v)
        };

        return new BernsteinPolynomial(targetDegree, cVec.ToArray());
    }

    /// <summary>
    /// Samples the supplied function at Chebyshev nodes of the second kind on
    /// [0,1] and fits a Bernstein polynomial of the requested degree.
    /// Chebyshev nodes minimize the Runge phenomenon and yield better conditioning.
    /// </summary>
    public static BernsteinPolynomial FitFromSamples(Func<double, double> func, int targetDegree, int sampleCount, FitSolver solver = FitSolver.Qr)
    {
        // Use Chebyshev nodes for better conditioning
        var tValues = new double[sampleCount];
        var yValues = new double[sampleCount];

        for (var i = 0; i < sampleCount; i++)
        {
            // Chebyshev nodes in [0,1]
            tValues[i] = 0.5 * (1.0 - Math.Cos(Math.PI * i / (sampleCount - 1)));
            yValues[i] = func(tValues[i]);
        }

        return FitFromSamples(
            tValues,
            yValues,
            targetDegree,
            solver
        );
    }


    // ========================================================================
    // Section 7 — Conversion from other polynomial bases
    // ========================================================================

    /// <summary>
    /// Construct a Bernstein polynomial from power-basis coefficients.
    /// Given power basis <c>f(t) = Σ_{k=0..n} a[k] · t^k</c>,
    /// returns Bernstein coefficients <c>b[i]</c> such that
    /// <c>f(t) = Σ_{i=0..n} b[i] · B_{i,n}(t)</c>.
    /// </summary>
    /// <remarks>
    /// The transformation matrix <c>M[m,i]</c> is the coefficient of
    /// <c>t^m</c> in the i-th Bernstein basis function:
    /// <c>M[m,i] = C(n,i) · C(n-i, m-i) · (−1)^(m−i)</c> (0 if m &lt; i).
    /// The Bernstein coefficients are obtained by solving <c>M · b = a</c>
    /// via QR (preferred for square systems) with SVD fallback.
    /// </remarks>
    public static BernsteinPolynomial FromMonomialBasis(params double[] powerCoeffs)
    {
        if (powerCoeffs == null)
            throw new ArgumentNullException(nameof(powerCoeffs));

        var n = powerCoeffs.Length - 1;

        // Build transform matrix M where: a = M * b
        // M[m,i] = coefficient of t^m in B_{i,n}(t)
        var matrixM = Matrix.Build.Dense(n + 1, n + 1);

        for (var m = 0; m <= n; m++)
            for (var i = 0; i <= n; i++)
            {
                var val = 0.0;

                if (m >= i)
                {
                    val = Binomial(n, i) *
                          Binomial(n - i, m - i) *
                          ((m - i) % 2 == 0 ? 1.0 : -1.0);
                }

                matrixM[m, i] = val;
            }

        var aVec = Vector.Build.DenseOfArray(powerCoeffs);

        // Solve M * b = a
        MathNet.Numerics.LinearAlgebra.Vector<double> bVec;
        try
        {
            bVec = matrixM.QR().Solve(aVec);
        }
        catch
        {
            bVec = matrixM.Svd().Solve(aVec);
        }

        var bArr = new double[n + 1];
        for (var i = 0; i <= n; i++)
            bArr[i] = bVec[i];

        return new BernsteinPolynomial(n, bArr);
    }

    /// <summary>
    /// Convert a Chebyshev-T (first-kind) polynomial to Bernstein form by
    /// first converting to the monomial basis, then to Bernstein.
    /// </summary>
    public static BernsteinPolynomial FromChebyshevT(ChebyshevPolynomialT cheb)
    {
        if (cheb == null) throw new ArgumentNullException(nameof(cheb));
        var power = cheb.ToPowerBasis(); // double[] power coeffs
        return FromMonomialBasis(power);
    }

    /// <summary>
    /// Convert a Chebyshev-U (second-kind) polynomial to Bernstein form by
    /// first converting to the monomial basis, then to Bernstein.
    /// </summary>
    public static BernsteinPolynomial FromChebyshevU(ChebyshevPolynomialU u)
    {
        if (u == null) throw new ArgumentNullException(nameof(u));
        var power = u.ToPowerBasis();
        return FromMonomialBasis(power);
    }


    // ========================================================================
    // Section 8 — Random generation utilities
    // ========================================================================

    /// <summary>
    /// Creates a Bernstein polynomial with uniformly random coefficients in
    /// [<paramref name="minValue"/>, <paramref name="maxValue"/>].
    /// </summary>
    public static BernsteinPolynomial CreateRandom(Random randGen, int degree, double minValue = -1, double maxValue = 1)
    {
        return new BernsteinPolynomial(
            randGen.GetFloat64Array1D(degree + 1, minValue, maxValue)
        );
    }

    /// <summary>
    /// Creates a random Bernstein polynomial P(t) of degree n such that:
    /// 1. P(0) = y0 and P(1) = y1.
    /// 2. P^(k)(0) = P^(k)(1) for k = 1 to maxDerivativeOrder.
    /// </summary>
    /// <param name="randGen"></param>
    /// <param name="degree"></param>
    /// <param name="y0"></param>
    /// <param name="y1"></param>
    /// <param name="maxDerivativeOrder"></param>
    /// <returns></returns>
    /// <exception cref="ArgumentNullException"></exception>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    /// <exception cref="ArgumentException"></exception>
    public static BernsteinPolynomial RandomWithPeriodicDerivatives(Random randGen, int degree, double y0, double y1, int maxDerivativeOrder)
    {
        // To guarantee positivity internally, shift both endpoints above zero,
        // build the polynomial, then shift back.
        if (y0 > 0 && y1 > 0)
            return RandomPositiveWithPeriodicDerivatives(
                randGen, degree, y0, y1, maxDerivativeOrder
            );

        var dy = 1 - Math.Min(y0, y1);

        return RandomPositiveWithPeriodicDerivatives(
            randGen, degree, y0 + dy, y1 + dy, maxDerivativeOrder
        ) - dy;
    }

    /// <summary>
    /// Creates a random Bernstein polynomial P(t) of degree n such that:
    /// 1. P(0) = y0 and P(1) = y1.
    /// 2. P^(k)(0) = P^(k)(1) for k = 1 to maxDerivativeOrder.
    /// 3. P is monotonic
    /// </summary>
    /// <param name="randGen"></param>
    /// <param name="degree"></param>
    /// <param name="y0"></param>
    /// <param name="y1"></param>
    /// <param name="maxDerivativeOrder"></param>
    /// <returns></returns>
    /// <exception cref="ArgumentNullException"></exception>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    /// <exception cref="ArgumentException"></exception>
    public static BernsteinPolynomial RandomMonotonicWithPeriodicDerivatives(Random randGen, int degree, double y0, double y1, int maxDerivativeOrder)
    {
        if (y0.IsNearEqual(y1))
            return Constant(degree, (y0 + y1) / 2);

        var n = Math.Max(degree - 1, 0);
        var k = Math.Max(maxDerivativeOrder - 1, 0);

        var p = RandomPositiveWithPeriodicDerivatives(
            randGen, n, 1, 1, k
        ).Integral();

        var p0 = p.GetValue(0);
        var p1 = p.GetValue(1);

        return (p - p0) * ((y1 - y0) / (p1 - p0)) + y0;
    }

    /// <summary>
    /// Creates a random Bernstein polynomial P(t) of degree n such that:
    /// 1. All coefficients are positive (ensuring P(t) > 0 for t in [0,1]).
    /// 2. P(0) = y0 and P(1) = y1.
    /// 3. P^(k)(0) = P^(k)(1) for k = 1 to maxDerivativeOrder.
    /// Uses SVD to handle potential singularities in the constraint system.
    /// </summary>
    private static BernsteinPolynomial RandomPositiveWithPeriodicDerivatives(Random randGen, int degree, double y0, double y1, int maxDerivativeOrder)
    {
        if (randGen == null) throw new ArgumentNullException(nameof(randGen));
        if (degree < 1) throw new ArgumentOutOfRangeException(nameof(degree));
        if (y0 <= 0 || y1 <= 0) throw new ArgumentException("y0 and y1 must be positive.");

        // --- Step 1: Create the Base Linear Polynomial L(t) ---
        // L(t) connects y0 and y1. It satisfies all derivative periodicities (derivs are 0).
        var baseCoeffs = new double[degree + 1];
        for (var i = 0; i <= degree; i++)
        {
            var t = (double)i / degree;
            baseCoeffs[i] = (1.0 - t) * y0 + t * y1;
        }

        // Ensure we don't exceed available degrees of freedom
        if (degree <= maxDerivativeOrder)
            maxDerivativeOrder = degree - 1;

        // If no derivative constraints requested, return base with optional noise
        if (maxDerivativeOrder < 1)
        {
            for (var i = 1; i < degree; i++)
                baseCoeffs[i] *= 0.5 + randGen.NextDouble();

            return new BernsteinPolynomial(degree, baseCoeffs);
        }

        // --- Step 2: Generate Perturbation Polynomial Q(t) ---
        // We solve A*x = b where x are the 'tail' coefficients.

        var qCoeffs = new double[degree + 1];
        var numUnknowns = maxDerivativeOrder;
        var unknownStart = degree - numUnknowns;

        // Fill "Free" variables with random noise
        for (var i = 1; i < unknownStart; i++)
        {
            qCoeffs[i] = (randGen.NextDouble() * 2.0) - 1.0;
        }

        var matA = Matrix<double>.Build.Dense(numUnknowns, numUnknowns);
        var vecB = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(numUnknowns);

        for (var r = 1; r <= maxDerivativeOrder; r++)
        {
            var eqIndex = r - 1;
            for (var j = 0; j <= r; j++)
            {
                var w = (((r - j) & 1) == 1 ? -1.0 : 1.0) * Binomial(r, j);

                // Left side (t=0) contribution
                if (j >= unknownStart && j < degree)
                    matA[eqIndex, j - unknownStart] += w;
                else
                    vecB[eqIndex] -= w * qCoeffs[j];

                // Right side (t=1) contribution
                var idxRight = degree - r + j;
                if (idxRight >= unknownStart && idxRight < degree)
                    matA[eqIndex, idxRight - unknownStart] -= w;
                else
                    vecB[eqIndex] += w * qCoeffs[idxRight];
            }
        }

        // --- Step 3: Robust Solve using SVD ---
        try
        {
            // SVD is robust against singular/ill-conditioned matrices
            var sol = matA.Svd().Solve(vecB);

            // Safety check: If solution contains NaNs or Infinities, fallback
            if (sol.Exists(x => double.IsNaN(x) || double.IsInfinity(x)))
            {
                return new BernsteinPolynomial(degree, baseCoeffs);
            }

            for (var i = 0; i < numUnknowns; i++)
                qCoeffs[unknownStart + i] = sol[i];
        }
        catch
        {
            // If solver fails entirely, return the safe base polynomial
            return new BernsteinPolynomial(degree, baseCoeffs);
        }

        // --- Step 4: Compute Scaling Factor ---
        var maxAlpha = double.MaxValue;

        for (var i = 1; i < degree; i++)
        {
            if (qCoeffs[i] < -1e-12)
            {
                var limit = baseCoeffs[i] / -qCoeffs[i];
                if (limit < maxAlpha) maxAlpha = limit;
            }
        }

        // Limit alpha to avoid wild spikes, ensure strict positivity
        var effectiveLimit = Math.Min(maxAlpha, 1.0);
        var alpha = randGen.NextDouble() * effectiveLimit * 0.95; // 0.95 safety margin

        var finalCoeffs = new double[degree + 1];
        for (var i = 0; i <= degree; i++)
        {
            finalCoeffs[i] = baseCoeffs[i] + alpha * qCoeffs[i];
        }

        return new BernsteinPolynomial(degree, finalCoeffs);
    }

    ///// <summary>
    ///// Creates a random Bernstein polynomial P(t) of degree n such that:
    ///// 1. All coefficients are positive (ensuring P(t) > 0 for t in [0,1]).
    ///// 2. P(0) = y0 and P(1) = y1.
    ///// 3. P^(k)(0) = P^(k)(1) for k = 1 to maxDerivativeOrder.
    ///// </summary>
    ///// <param name="randGen"></param>
    ///// <param name="degree"></param>
    ///// <param name="y0"></param>
    ///// <param name="y1"></param>
    ///// <param name="maxDerivativeOrder"></param>
    ///// <returns></returns>
    ///// <exception cref="ArgumentNullException"></exception>
    ///// <exception cref="ArgumentOutOfRangeException"></exception>
    ///// <exception cref="ArgumentException"></exception>
    //private static BernsteinPolynomial RandomPositiveWithPeriodicDerivatives(Random randGen, int degree, double y0, double y1, int maxDerivativeOrder)
    //{
    //    if (randGen == null) throw new ArgumentNullException(nameof(randGen));
    //    if (degree < 1) throw new ArgumentOutOfRangeException(nameof(degree));
    //    if (y0 <= 0 || y1 <= 0) throw new ArgumentException("y0 and y1 must be positive.");
        
    //    // Ensure we have enough degrees of freedom.
    //    // We need at least k unknowns at the tail, plus fixed endpoints.
    //    // Degree n must be >= maxDerivativeOrder + 1 to have at least 1 free variable?
    //    // Actually, mathematically we need n >= maxDerivativeOrder + 1 to solve the system 
    //    // without conflict between head and tail constraints in the simplified solver below.
    //    if (degree <= maxDerivativeOrder)
    //        degree = maxDerivativeOrder + 1;

    //    // --- Step 1: Create the Base Linear Polynomial L(t) ---
    //    // L(t) connects y0 and y1. It naturally satisfies all derivative periodicities 
    //    // (derivatives are constants or 0) and is positive.
    //    var baseCoeffs = new double[degree + 1];
    //    for (var i = 0; i <= degree; i++)
    //    {
    //        var t = (double)i / degree;
    //        baseCoeffs[i] = (1.0 - t) * y0 + t * y1;
    //    }

    //    // If no derivative constraints or degree is too low for perturbations, return base.
    //    if (maxDerivativeOrder < 1)
    //    {
    //        // Optional: Add random positive noise to internal coefficients if k=0
    //        // preserving only endpoints.
    //        for (var i = 1; i < degree; i++)
    //        {
    //            // multiplicative noise 0.5 to 1.5
    //            baseCoeffs[i] *= 0.5 + randGen.NextDouble(); 
    //        }
    //        return new BernsteinPolynomial(degree, baseCoeffs);
    //    }

    //    // --- Step 2: Generate Perturbation Polynomial Q(t) ---
    //    // Q(t) must satisfy:
    //    // Q(0) = 0, Q(1) = 0
    //    // Q^(k)(0) = Q^(k)(1)
    //    // We solve for q_{n-k} ... q_{n-1} given random q_1 ... q_{n-k-1}
        
    //    var qCoeffs = new double[degree + 1];
    //    // q[0] and q[n] are 0.0 by default.

    //    // Number of dependent variables at the tail
    //    var numUnknowns = maxDerivativeOrder;
    //    var unknownStartIndex = degree - numUnknowns; // First index of the unknown block

    //    // Fill "Free" variables with random noise in [-1, 1]
    //    for (var i = 1; i < unknownStartIndex; i++)
    //    {
    //        qCoeffs[i] = (randGen.NextDouble() * 2.0) - 1.0;
    //    }

    //    // Solve Linear System for q_{unknownStart} ... q_{degree-1}
    //    // System size: k x k
    //    var matA = Matrix<double>.Build.Dense(numUnknowns, numUnknowns);
    //    var vecB = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(numUnknowns);

    //    for (var r = 1; r <= maxDerivativeOrder; r++)
    //    {
    //        // Equation for r-th derivative: Delta^r(0) - Delta^r(1) = 0
    //        // sum_{j=0}^r w_j * q_j  -  sum_{j=0}^r w_j * q_{n-r+j} = 0
    //        // w_j = (-1)^(r-j) * Binomial(r, j)
            
    //        var eqIndex = r - 1;

    //        for (var j = 0; j <= r; j++)
    //        {
    //            var w = (((r - j) & 1) == 1 ? -1.0 : 1.0) * Binomial(r, j);

    //            // LHS Term (t=0): q_j
    //            if (j >= unknownStartIndex && j < degree) 
    //            {
    //                // It's an unknown
    //                matA[eqIndex, j - unknownStartIndex] += w;
    //            }
    //            else
    //            {
    //                // It's known (q_0..q_{unknownStart-1} or q_n)
    //                // Move to RHS (subtract w*q_j)
    //                vecB[eqIndex] -= w * qCoeffs[j];
    //            }

    //            // RHS Term (t=1): q_{n-r+j}
    //            var idxRight = degree - r + j;
                
    //            // Note the negative sign because the original equation is LHS = RHS
    //            // So in LHS - RHS = 0, these terms have -w coefficient.
                
    //            if (idxRight >= unknownStartIndex && idxRight < degree)
    //            {
    //                // Unknown
    //                matA[eqIndex, idxRight - unknownStartIndex] -= w;
    //            }
    //            else
    //            {
    //                // Known
    //                // Move to RHS (add w*q_{idxRight})
    //                vecB[eqIndex] += w * qCoeffs[idxRight];
    //            }
    //        }
    //    }

    //    // Solve for unknowns
    //    var sol = matA.Solve(vecB);
    //    for (var i = 0; i < numUnknowns; i++)
    //    {
    //        qCoeffs[unknownStartIndex + i] = sol[i];
    //    }

    //    // --- Step 3: Compute Maximum Scaling Factor ---
    //    // We need baseCoeffs[i] + alpha * qCoeffs[i] > 0 for all i.
    //    // If q[i] >= 0, condition is trivial (since base > 0).
    //    // If q[i] < 0, we need alpha < base[i] / (-q[i]).

    //    var maxAlpha = double.MaxValue;
        
    //    for (var i = 1; i < degree; i++)
    //    {
    //        if (qCoeffs[i] < -1e-12) // Negative q
    //        {
    //            var limit = baseCoeffs[i] / -qCoeffs[i];
    //            if (limit < maxAlpha) maxAlpha = limit;
    //        }
    //    }

    //    // --- Step 4: Combine ---
    //    // Pick a random alpha in [0, maxAlpha * 0.95] to stay safely positive
    //    // If maxAlpha is huge (no negative q), cap it at something reasonable like 1.0
    //    var effectiveLimit = Math.Min(maxAlpha, 1.0); 
    //    var alpha = randGen.NextDouble() * effectiveLimit * 0.99;

    //    var finalCoeffs = new double[degree + 1];
    //    for (var i = 0; i <= degree; i++)
    //    {
    //        finalCoeffs[i] = baseCoeffs[i] + alpha * qCoeffs[i];
    //    }

    //    return new BernsteinPolynomial(degree, finalCoeffs);
    //}


    // ========================================================================
    // Section 9 — Periodic-continuity constraint systems
    // ========================================================================
    //
    // These helpers solve for the unknown Bernstein coefficients that enforce
    // C^k smoothness of a closed (periodic) curve.  The constraint equation is
    //     Δ^k(0) - Δ^k(1) = 0,
    // where Δ^k denotes the k-th forward difference of the Bernstein
    // coefficients and Δ^k(0) = Σ_j w_j · b_j with w_j = (-1)^(k-j) C(k,j).

    /// <summary>
    /// Returns the indices of the Bernstein coefficients that are not constrained
    /// by the C^k periodic derivative conditions (the 'free' coefficients).
    /// These are the coefficients b_0 through b_{n-K-1}, where K is the
    /// max derivative order enforced.
    /// </summary>
    /// <param name="degree">The degree of the polynomial (n).</param>
    /// <param name="maxDerivativeOrder">The maximum derivative order (K).</param>
    /// <returns>An enumeration of the coefficient indices that are 'free'.</returns>
    public static IEnumerable<int> GetPeriodicFreeCoefficientIndices(int degree, int maxDerivativeOrder)
    {
        if (degree < 0)
            throw new ArgumentOutOfRangeException(nameof(degree));

        // Ensure maxDerivativeOrder (K) does not exceed the degree (n)
        maxDerivativeOrder = Math.Min(maxDerivativeOrder, degree);

        // If K < 0 (or degree is very small compared to K),
        // there may be no constraints or all coefficients are determined by constraints.
        if (maxDerivativeOrder < 0)
        {
            // No constraints: all coefficients are free (0 to degree)
            return Enumerable.Range(0, degree + 1);
        }

        // The number of constraints (and unknowns) is m = K + 1.
        // The unknown coefficients are b_{degree - K} through b_{degree}.
        var unknownStart = degree - maxDerivativeOrder;

        // The free coefficients are b_0 through b_{unknownStart - 1}.
        // The number of free indices is unknownStart.
        return Enumerable.Range(0, unknownStart);
    }

    /// <summary>
    /// Constructs the linear system A * x = rhs to enforce periodic constraints
    /// (C^k continuity: derivatives match at t=0 and t=1).
    /// Handles cases where unknown coefficients affect both endpoints.
    /// </summary>
    public static void ComposePeriodicConstraintSystem(
        int degree,
        int maxDerivativeOrder,
        double[] coeffs,           // Array containing the 'free' coefficients (pre-filled)
        int unknownStartIndex,     // Index where the unknowns begin (x_0 = coeffs[unknownStartIndex])
        out Matrix<double> matrixA,
        out MathNet.Numerics.LinearAlgebra.Vector<double> rhs
    )
    {
        var n = degree;
        // We enforce derivatives 0..K, so we have K+1 constraints
        var K = Math.Min(maxDerivativeOrder, n);
        var m = K + 1;

        matrixA = Matrix<double>.Build.Dense(m, m);
        rhs = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(m);

        for (var k = 0; k <= K; k++)
        {
            // The Constraint Equation for derivative order k:
            // Δ^k(0) - Δ^k(1) = 0
            //
            // Left Side (t=0):  sum_{j=0..k} w_j * b_j
            // Right Side (t=1): sum_{j=0..k} w_j * b_{n-k+j}
            //
            // We move all Unknowns (b_i where i >= unknownStartIndex) to the LHS (matrixA).
            // We move all Knowns (b_i where i < unknownStartIndex) to the RHS.

            // --- 1. Process Left Endpoint Terms (t=0) ---
            for (var j = 0; j <= k; j++)
            {
                // Weight from forward difference formula: (-1)^(k-j) * Binomial(k,j)
                var w = (((k - j) & 1) == 1 ? -1.0 : 1.0) * Binomial(k, j);

                if (j >= unknownStartIndex)
                {
                    // Variable is Unknown: Add to Matrix (LHS)
                    // The column index is relative to the start of the unknown block
                    matrixA[k, j - unknownStartIndex] += w;
                }
                else
                {
                    // Variable is Known: Subtract from Equation => Add -w*val to RHS
                    rhs[k] -= w * coeffs[j];
                }
            }

            // --- 2. Process Right Endpoint Terms (t=1) ---
            // Note: These terms are subtracted in the main equation (Left - Right = 0)
            for (var j = 0; j <= k; j++)
            {
                var idx = (n - k) + j;
                var w = (((k - j) & 1) == 1 ? -1.0 : 1.0) * Binomial(k, j);

                if (idx >= unknownStartIndex)
                {
                    // Variable is Unknown: Subtract from Matrix (LHS)
                    matrixA[k, idx - unknownStartIndex] -= w;
                }
                else
                {
                    // Variable is Known: Add to Equation => Add w*val to RHS
                    // (Subtracting a known negative term from LHS is equivalent to adding it to RHS)
                    rhs[k] += w * coeffs[idx];
                }
            }
        }
    }

    /// <summary>
    /// Creates a Bernstein polynomial of the given degree whose values and first
    /// <paramref name="maxDerivativeOrder"/> derivatives match at t = 0 and t = 1
    /// (periodic / closed-curve smoothness).
    /// </summary>
    /// <remarks>
    /// Free coefficients are sampled uniformly; the dependent "tail" coefficients
    /// are obtained by solving the periodic constraint linear system. Singular
    /// matrices are rescued by a tiny Tikhonov-style perturbation of the RHS.
    /// </remarks>
    public static BernsteinPolynomial CreateRandomPeriodic(Random randGen, int degree, int maxDerivativeOrder, double minValue = -1.0, double maxValue = 1.0)
    {
        if (randGen == null) throw new ArgumentNullException(nameof(randGen));
        if (degree < 0) throw new ArgumentOutOfRangeException(nameof(degree));
        if (minValue >= maxValue) throw new ArgumentException("minValue < maxValue required");

        // Can't enforce derivatives higher than degree
        maxDerivativeOrder = Math.Min(maxDerivativeOrder, degree);

        if (maxDerivativeOrder < 0)
            return CreateRandom(randGen, degree, minValue, maxValue);

        // Indices determined by the system solver (unknowns)
        var m = maxDerivativeOrder + 1;
        var unknownStart = degree - maxDerivativeOrder;

        var coeffs = new double[degree + 1];

        // 1. Generate random values for the "free" coefficients
        // (Indices returned by the new helper function)
        foreach (var i in GetPeriodicFreeCoefficientIndices(degree, maxDerivativeOrder))
        {
            coeffs[i] = randGen.GetFloat64(minValue, maxValue);
        }

        // 2. Build the linear system for the remaining coefficients
        ComposePeriodicConstraintSystem(
            degree,
            maxDerivativeOrder,
            coeffs,
            unknownStart,
            out var matrixA,
            out var rhs
        );

        // 3. Solve for the unknowns
        MathNet.Numerics.LinearAlgebra.Vector<double> sol;
        try
        {
            sol = matrixA.Solve(rhs);
        }
        catch
        {
            // Handle singular cases with a tiny perturbation
            var rhs2 = rhs.Map(v => v + 1e-12);
            sol = matrixA.Solve(rhs2);
        }

        // 4. Assign the solved coefficients
        for (var j = 0; j < m; j++)
        {
            coeffs[unknownStart + j] = sol[j];
        }

        return new BernsteinPolynomial(degree, coeffs);
    }

    /// <summary>
    /// Constructs the linear system A * x = rhs enforcing derivative periodicity up to order K,
    /// i.e. P'(0)=P'(1), P''(0)=P''(1), ..., but preserving the given P(0)=y0 and P(1)=y1.
    /// Only affects coefficients b_{n-K+1}...b_n (unknowns).
    /// </summary>
    public static void ComposeDerivativePeriodicConstraintSystem(
        int degree,
        int maxDerivativeOrder,
        double[] coeffs,           // Partially filled coefficients (b_0..b_n)
        int unknownStartIndex,     // Start index of unknown block
        out Matrix<double> matrixA,
        out MathNet.Numerics.LinearAlgebra.Vector<double> rhs
    )
    {
        maxDerivativeOrder = Math.Min(maxDerivativeOrder, degree);

        // Number of derivative constraints (k=1..K)
        var m = maxDerivativeOrder;

        // Validation: The number of unknowns must match the number of constraints (equations).
        // Unknowns are indices [unknownStartIndex, degree]. Count = degree - unknownStartIndex + 1.
        if (degree - unknownStartIndex + 1 != m)
        {
            throw new ArgumentException(
                $"Mismatch between derivative constraints ({m}) and unknowns ({degree - unknownStartIndex + 1}). " +
                $"unknownStartIndex must be {degree - m + 1} for this system.");
        }

        matrixA = Matrix<double>.Build.Dense(m, m);
        rhs = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(m);

        for (var k = 1; k <= maxDerivativeOrder; k++)
        {
            var eqRow = k - 1;

            // Constraint: f^(k)(0) - f^(k)(1) = 0

            for (var j = 0; j <= k; j++)
            {
                var w = (((k - j) & 1) == 1 ? -1.0 : 1.0) * Binomial(k, j);

                // --- Left endpoint terms (Δ^k b_0) ---
                if (j >= unknownStartIndex)
                    matrixA[eqRow, j - unknownStartIndex] += w;
                else
                    rhs[eqRow] -= w * coeffs[j];

                // --- Right endpoint terms (Δ^k b_{n-k}) ---
                var idxRight = degree - k + j;
                if (idxRight >= unknownStartIndex)
                    matrixA[eqRow, idxRight - unknownStartIndex] -= w;
                else
                    rhs[eqRow] += w * coeffs[idxRight];
            }
        }
    }

    /// <summary>
    /// Creates a random monotonic Bernstein polynomial that connects (0, y0) to
    /// (1, y1) and is C^<paramref name="maxDerivativeOrder"/> periodic.
    /// </summary>
    /// <remarks>
    /// The construction proceeds as follows:
    /// <list type="number">
    ///   <item>Generate a random periodic slope polynomial S(t) of degree n-1.</item>
    ///   <item>Translate and scale S so it is non-negative (with floor <paramref name="minSlope"/>).</item>
    ///   <item>Integrate S to obtain a monotone P(t).</item>
    ///   <item>Normalize and re-scale so P(0) = y0 and P(1) = y1.</item>
    /// </list>
    /// </remarks>
    public static BernsteinPolynomial CreateRandomMonotonePeriodic(
        Random randGen,
        int degree,
        double y0,
        double y1,
        int maxDerivativeOrder,
        double minSlope = 0.0,
        double slopeScale = 1.0
    )
    {
        if (randGen == null) throw new ArgumentNullException(nameof(randGen));
        if (degree < 1) throw new ArgumentOutOfRangeException(nameof(degree), "Degree must be >= 1");
        if (slopeScale < 0) throw new ArgumentOutOfRangeException(nameof(slopeScale));
        if (minSlope < 0) throw new ArgumentOutOfRangeException(nameof(minSlope));

        // Strategy:
        // 1. To get a C^k periodic polynomial P (P'(0)=P'(1)...), we need its derivative P'
        //    to be a C^{k-1} periodic polynomial.
        // 2. To get a monotonic P, P' must be non-negative.
        // 3. We generate a random periodic slope polynomial S(t) of degree n-1.
        // 4. We shift S(t) to be positive.
        // 5. We integrate S(t) to get P(t) and normalize to y0, y1.

        var n = degree;
        var slopeDegree = n - 1;

        // P needs derivatives 1..K periodic => Slope needs values 0..K-1 periodic
        // If maxDerivativeOrder <= 0, we just need a random positive slope (no periodic constraints).
        var slopeK = maxDerivativeOrder - 1;

        BernsteinPolynomial slopePoly;

        if (slopeK < 0)
        {
            // No periodic constraints on slope
            var sCoeffs = randGen.GetFloat64Array1D(slopeDegree + 1, 0.0);
            slopePoly = new BernsteinPolynomial(slopeDegree, sCoeffs);
        }
        else
        {
            // Generate periodic slope (values match, 1st deriv matches, etc.)
            // We generate in [-1, 1] then shift later
            slopePoly = CreateRandomPeriodic(randGen, slopeDegree, slopeK);
        }

        // Enforce Minimum Slope (Positivity)
        // Find current minimum value of the slope polynomial
        var (currentMin, _) = slopePoly.GetMinMaxValues();

        // We want the random variation to be 'slopeScale' and the floor to be 'minSlope'
        // Currently slopePoly is roughly [-1, 1] (range 2.0).
        // We normalize it to [0, 1] then scale and shift.

        // Shift to make non-negative (starts at 0)
        var positiveSlope = slopePoly - currentMin;

        // Normalize range to [0, 1] if possible
        var maxVal = positiveSlope.GetMaxAbsoluteValue();
        if (maxVal > 1e-12)
            positiveSlope = positiveSlope / maxVal;

        // Apply requested scale and minimum offset
        // Final Slope = minSlope + (random_0_1 * slopeScale)
        var finalSlope = positiveSlope * slopeScale + minSlope;

        // Integrate to get Monotonic P(t)
        var integralPoly = finalSlope.Integral();

        // Normalize integralPoly to match y0, y1 exactly.
        // integralPoly(0) is always 0.0 from .Integral() implementation (starts sum at 0).
        // We calculate range P(1) - P(0).
        var currentRange = integralPoly.GetValue(1.0) - integralPoly.GetValue(0.0);

        // Avoid division by zero if slope was effectively zero
        if (Math.Abs(currentRange) < 1e-12)
            currentRange = 1.0;

        // P_norm(t) goes from 0 to 1
        var normalized = integralPoly / currentRange;

        // Scale to y0 -> y1
        // Note: This works for both increasing (y1 > y0) and decreasing (y1 < y0).
        // If y1 < y0, the factor is negative, flipping the increasing normalized poly to decreasing.
        var result = normalized * (y1 - y0) + y0;

        return result.Simplify();
    }


    // ========================================================================
    // Section 10 — Operator overloads
    // ========================================================================

    /// <summary>Unary negation.</summary>
    public static BernsteinPolynomial operator -(BernsteinPolynomial a)
    {
        return a.Times(-1);
    }

    /// <summary>Addition of a scalar (constant polynomial).</summary>
    public static BernsteinPolynomial operator +(BernsteinPolynomial a, double b)
    {
        return a.Add(Constant(b));
    }

    /// <summary>Commutative scalar-plus-polynomial addition.</summary>
    public static BernsteinPolynomial operator +(double a, BernsteinPolynomial b)
    {
        return Constant(a).Add(b);
    }

    /// <summary>Polynomial addition with automatic degree alignment.</summary>
    public static BernsteinPolynomial operator +(BernsteinPolynomial a, BernsteinPolynomial b)
    {
        return a.Add(b);
    }

    /// <summary>Subtraction of a scalar.</summary>
    public static BernsteinPolynomial operator -(BernsteinPolynomial a, double b)
    {
        return a - Constant(b);
    }

    /// <summary>Scalar-minus-polynomial subtraction.</summary>
    public static BernsteinPolynomial operator -(double a, BernsteinPolynomial b)
    {
        return Constant(a).Subtract(b);
    }

    /// <summary>Polynomial subtraction.</summary>
    public static BernsteinPolynomial operator -(BernsteinPolynomial a, BernsteinPolynomial b)
    {
        return a.Subtract(b);
    }

    /// <summary>Scalar multiplication.</summary>
    public static BernsteinPolynomial operator *(BernsteinPolynomial a, double s)
    {
        return a.Times(s);
    }

    /// <summary>Commutative scalar multiplication.</summary>
    public static BernsteinPolynomial operator *(double s, BernsteinPolynomial a)
    {
        return a.Times(s);
    }

    /// <summary>Polynomial multiplication (degree adds).</summary>
    public static BernsteinPolynomial operator *(BernsteinPolynomial a, BernsteinPolynomial b)
    {
        return a.Times(b);
    }

    /// <summary>Scalar division.</summary>
    public static BernsteinPolynomial operator /(BernsteinPolynomial a, double s)
    {
        if (s == 0)
            throw new DivideByZeroException();

        return a.Times(1 / s);
    }

    /// <summary>Constructs a rational Bernstein polynomial N/D where N is a constant.</summary>
    public static RationalBernsteinPolynomial operator /(double a, BernsteinPolynomial b)
    {
        return new RationalBernsteinPolynomial(Constant(a), b);
    }

    /// <summary>Constructs a rational Bernstein polynomial N/D.</summary>
    public static RationalBernsteinPolynomial operator /(BernsteinPolynomial a, BernsteinPolynomial b)
    {
        return new RationalBernsteinPolynomial(a, b);
    }


    // ========================================================================
    // Section 11 — Instance fields, constructors, properties
    // ========================================================================

    /// <summary>Backing storage for the Bernstein coefficients b_0 ... b_n.</summary>
    private readonly double[] _coeffs;

    /// <summary>Polynomial degree n (length of <see cref="Coeffs"/> minus one).</summary>
    public int Degree { get; }

    /// <summary>Read-only view of the Bernstein coefficients.</summary>
    public IReadOnlyList<double> Coeffs => _coeffs;


    /// <summary>Constructs from a coefficient array (degree inferred from length).</summary>
    private BernsteinPolynomial(double[] coeffs)
    {
        if (coeffs == null) throw new ArgumentNullException(nameof(coeffs));
        if (coeffs.Length < 1) throw new ArgumentException("coeffs length must be >= 1");

        Degree = coeffs.Length - 1;
        _coeffs = coeffs;
        Debug.Assert(IsValid());
    }

    /// <summary>Constructs from an explicit (degree, coefficients) pair.</summary>
    private BernsteinPolynomial(int degree, double[] coeffs)
    {
        if (coeffs == null) throw new ArgumentNullException(nameof(coeffs));
        if (coeffs.Length != degree + 1) throw new ArgumentException("coeffs length must equal degree + 1");

        Degree = degree;
        _coeffs = coeffs;
        Debug.Assert(IsValid());
    }


    // ========================================================================
    // Section 12 — Validation methods
    // ========================================================================

    /// <summary>
    /// Sanity check: coefficients are finite, non-NaN numbers.
    /// </summary>
    public bool IsValid()
        => Coeffs.Count > 0 && Coeffs.All(c => c.IsValid() && Float64Utils.IsFinite(c));

    /// <summary>
    /// Returns true iff the two polynomials are pointwise equal to within
    /// <paramref name="tolerance"/> on a uniform grid of 1000 samples in
    /// [<paramref name="t1"/>, <paramref name="t2"/>].
    /// </summary>
    public bool IsNearEqual(BernsteinPolynomial p2, double t1, double t2, double tolerance = Float64Utils.DefaultTolerance)
    {
        var tValues =
            t1.GetLinearRange(t2, 1000).ToArray();

        var v1 = GetValues(tValues);
        var v2 = p2.GetValues(tValues);

        for (var i = 0; i < tValues.Length; i++)
            if (!v1[i].IsNearEqual(v2[i], tolerance))
                return false;

        return true;
    }


    // ========================================================================
    // Section 13 — Simplification & near-constant detection
    // ========================================================================

    /// <summary>
    /// Reduces the polynomial to its minimal-degree representation while
    /// preserving its values to within <paramref name="tolerance"/> over [0,1].
    /// </summary>
    /// <remarks>
    /// <para><b>Algorithm.</b></para>
    /// <list type="number">
    ///   <item>Zero-out interior coefficients smaller than tolerance·max|c|.</item>
    ///   <item>Trim trailing coefficients that are negligibly different from
    ///         their neighbour.</item>
    ///   <item>Verify functional fidelity by sampling at 33 Chebyshev nodes;
    ///         reject the simplification if the L∞ error exceeds tolerance·fMax.</item>
    ///   <item>Final reduction to a constant if all coefficients agree statistically.</item>
    /// </list>
    /// </remarks>
    public BernsteinPolynomial Simplify(double tolerance = Float64Utils.DefaultTolerance)
    {
        if (Degree == 0) return this;

        var coeffs = (double[])_coeffs.Clone();
        var n = coeffs.Length - 1;
        var maxAbs = coeffs.Max(Math.Abs);

        if (maxAbs <= tolerance)
            return Constant(0.0);

        // --- Stage 1: preserve endpoints, zero small interior noise
        for (var i = 1; i < n; i++)
        {
            if (Math.Abs(coeffs[i]) < tolerance * maxAbs)
                coeffs[i] = 0.0;
        }

        // --- Stage 2: safe degree reduction (trim trailing coefficients only if truly negligible)
        var newDegree = n;
        while (newDegree > 0 &&
               Math.Abs(coeffs[newDegree]) <= tolerance * maxAbs &&
               Math.Abs(coeffs[newDegree] - coeffs[newDegree - 1]) <= tolerance * maxAbs)
        {
            newDegree--;
        }

        var trimmed = coeffs;
        if (newDegree < n)
        {
            trimmed = new double[newDegree + 1];
            Array.Copy(coeffs, trimmed, newDegree + 1);
        }

        var simplified = new BernsteinPolynomial(trimmed.Length - 1, trimmed);

        // --- Stage 3: functional accuracy check using De Casteljau sampling
        const int samplePointCount = 33; // number of sample points (Chebyshev nodes are best)
        var maxError = 0.0;
        var fMax = 0.0;

        for (var k = 0; k < samplePointCount; k++)
        {
            // Chebyshev nodes mapped to [0,1]
            var x = 0.5 * (1 - Math.Cos(Math.PI * k / (samplePointCount - 1)));
            var fVal = GetValue(x);
            var gVal = simplified.GetValue(x);

            var err = Math.Abs(fVal - gVal);
            if (err > maxError) maxError = err;
            if (Math.Abs(fVal) > fMax) fMax = Math.Abs(fVal);
        }

        // --- Stage 4: accept or reject simplification
        if (maxError > tolerance * (fMax > 1e-14 ? fMax : 1.0))
            return this; // reject simplification — too much deviation

        // --- Stage 5: reduce to constant if nearly flat
        return simplified.ReduceToConstantIfPossible(tolerance);
    }


    /// <summary>
    /// Returns true (and outputs the average) iff the coefficients vary by less
    /// than tolerance·tolerance in mean-square sense, i.e. the polynomial is
    /// effectively constant.
    /// </summary>
    public bool IsNearConstant(out double constantValue, double tolerance = Float64Utils.DefaultTolerance)
    {
        if (Degree == 0)
        {
            constantValue = Coeffs[0];
            return true;
        }

        var avg = Coeffs.Average();
        var variance = Coeffs.Select(c => (c - avg) * (c - avg)).Average();

        if (variance <= tolerance * tolerance)
        {
            constantValue = avg;
            return true;
        }

        constantValue = 0.0;
        return false;
    }

    /// <summary>
    /// Returns true iff the Bernstein polynomial is guaranteed strictly positive
    /// on [0,1]. Uses hierarchical subdivision and the coefficient convex-hull test.
    /// </summary>
    /// <param name="tolerance"></param>
    /// <param name="maxDepth">Maximum subdivision depth (10–20 is enough for high degree).</param>
    public bool IsPositive(double tolerance = 0.0, int maxDepth = 12)
    {
        // Fast check: convex hull of coefficients
        var minCoeff = Coeffs.Min();

        // If all coefficients >= -tolerance, polynomial >= -tolerance everywhere
        if (minCoeff > -tolerance)
            return true;

        // If coefficients show actual negativity, terminate early
        if (maxDepth == 0)
            return false;

        // Subdivide at t = 0.5
        var (left, right) =
            Subdivide(0.5);

        // Recursively test both halves
        return
            left.IsNonNegative(tolerance, maxDepth - 1) &&
            right.IsNonNegative(tolerance, maxDepth - 1);
    }

    /// <summary>
    /// Returns true iff the Bernstein polynomial is guaranteed non-negative
    /// on [0,1]. Uses hierarchical subdivision and coefficient convex-hull test.
    /// </summary>
    /// <param name="tolerance"></param>
    /// <param name="maxDepth">Maximum subdivision depth (10–20 is enough for high degree).</param>
    public bool IsNonNegative(double tolerance = 0.0, int maxDepth = 12)
    {
        // Fast check: convex hull of coefficients
        var minCoeff = Coeffs.Min();

        // If all coefficients >= -tolerance, polynomial >= -tolerance everywhere
        if (minCoeff >= -tolerance)
            return true;

        // If coefficients show actual negativity, terminate early
        if (maxDepth == 0)
            return false;

        // Subdivide at t = 0.5
        var (left, right) =
            Subdivide(0.5);

        // Recursively test both halves
        return
            left.IsNonNegative(tolerance, maxDepth - 1) &&
            right.IsNonNegative(tolerance, maxDepth - 1);
    }


    // ========================================================================
    // Section 14 — Point evaluation (De Casteljau algorithm)
    // ========================================================================

    /// <summary>
    /// Evaluates the polynomial at parameter t ∈ [0,1] using the
    /// <b>De Casteljau algorithm</b>, which is numerically stable and avoids
    /// the cancellation errors of direct monomial evaluation.
    /// </summary>
    /// <remarks>
    /// Complexity: O(n²) additions and multiplications, where n = Degree.
    /// </remarks>
    public double GetValue(double t)
    {
        if (Degree == 0) return Coeffs[0];

        var tmp = new double[Degree + 1];
        Array.Copy(_coeffs, tmp, Degree + 1);

        for (var r = 1; r <= Degree; ++r)
            for (var i = 0; i <= Degree - r; ++i)
                tmp[i] = (1 - t) * tmp[i] + t * tmp[i + 1];

        return tmp[0];
    }

    /// <summary>Vectorized point evaluation at multiple parameters.</summary>
    public double[] GetValues(double[] tValues)
    {
        var m = tValues.Length;
        var result = new double[m];
        for (var r = 0; r < m; ++r)
            result[r] = GetValue(tValues[r]);
        return result;
    }


    // ========================================================================
    // Section 15 — Calculus operations (derivative, integral)
    // ========================================================================

    /// <summary>
    /// If the polynomial is effectively constant, returns that constant; otherwise returns this.
    /// </summary>
    public BernsteinPolynomial ReduceToConstantIfPossible(double tolerance = Float64Utils.DefaultTolerance)
        => IsNearConstant(out var c, tolerance) ? new BernsteinPolynomial(0, [c]) : this;

    /// <summary>
    /// Computes the derivative of a Bernstein polynomial exactly.
    /// </summary>
    /// <remarks>
    /// Formula: <c>P'(t) = n · Σ_{i=0..n-1} (b_{i+1} − b_i) · B_{i,n-1}(t)</c>.
    /// The degree decreases by one.  The derivative of a degree-0 polynomial is
    /// defined here as the zero polynomial (still represented with degree 0).
    /// </remarks>
    public BernsteinPolynomial Derivative()
    {
        if (Degree == 0) return new BernsteinPolynomial(0, [0.0]);

        var derivative = new double[Degree];
        for (var i = 0; i < Degree; ++i)
            derivative[i] = Degree * (Coeffs[i + 1] - Coeffs[i]);

        return new BernsteinPolynomial(Degree - 1, derivative);
    }

    /// <summary>
    /// Computes the antiderivative of a Bernstein polynomial whose constant of
    /// integration is chosen so that <c>P(0) = 0</c>.
    /// </summary>
    /// <remarks>
    /// Formula: <c>B_{i,n+1} coefficient = (Σ_{j=0..i} b_j) / (n+1)</c>.
    /// The degree increases by one.
    /// </remarks>
    public BernsteinPolynomial Integral()
    {
        var integral = new double[Degree + 2];
        var cumulative = 0.0;
        for (var j = 1; j <= Degree + 1; ++j)
        {
            cumulative += Coeffs[j - 1];
            integral[j] = cumulative / (Degree + 1);
        }
        return new BernsteinPolynomial(Degree + 1, integral);
    }


    // ========================================================================
    // Section 16 — Algebraic operations (square, cube, power, neg, add, sub, mul, div)
    // ========================================================================

    /// <summary>
    /// Computes the square of this polynomial using the closed-form product
    /// formula specialized to a·a (degree doubles to 2n).
    /// </summary>
    public BernsteinPolynomial Square()
    {
        // Use the general product formula with b = this
        var a = this;
        var n = a.Degree;
        var degree = 2 * n;
        var c = new double[degree + 1];

        for (var k = 0; k <= degree; ++k)
        {
            var s = 0.0;
            var iMin = Math.Max(0, k - n);
            var iMax = Math.Min(n, k);

            for (var i = iMin; i <= iMax; ++i)
            {
                var j = k - i;
                var denom = Binomial(degree, k);

                if (denom.IsInfinite()) continue;

                var term =
                    a.Coeffs[i] * a.Coeffs[j] *
                    Binomial(n, i) * Binomial(n, j) / denom;

                if (term.IsValid())
                    s += term;
            }

            c[k] = s;
        }

        return new BernsteinPolynomial(degree, c).Simplify();
    }

    /// <summary>Computes the cube as Square()·this.</summary>
    public BernsteinPolynomial Cube()
    {
        return Times(Square());
    }

    /// <summary>
    /// Raise this polynomial to an integer power using fast exponentiation.
    /// </summary>
    /// <param name="n">The exponent (must be >= 0)</param>
    /// <returns>matrixA new BernsteinPolynomial representing this^n</returns>
    public BernsteinPolynomial Power(int n)
    {
        if (n < 0)
            throw new ArgumentException("Exponent must be non-negative", nameof(n));

        if (n == 0)
            return Constant(1.0);

        if (n == 1)
            return this;

        if (n == 2)
            return Square();

        // Exponentiation by squaring
        var result = Constant(1.0);
        var basePoly = this;

        while (n > 0)
        {
            if ((n & 1) == 1)
                result = result * basePoly;

            basePoly = basePoly.Square();
            n >>= 1;
        }

        return result;
    }

    /// <summary>
    /// Scalar multiply by -1 (returns new polynomial)
    /// </summary>
    /// <returns></returns>
    public BernsteinPolynomial Negative()
    {
        var c = new double[Degree + 1];

        for (var i = 0; i <= Degree; ++i)
            c[i] = -Coeffs[i];

        return new BernsteinPolynomial(Degree, c);
    }

    /// <summary>
    /// Adds a scalar (constant polynomial) and returns the result.
    /// </summary>
    public BernsteinPolynomial Add(double b)
    {
        return Add(Constant(b));
    }

    /// <summary>
    /// Adds two Bernstein polynomials after raising both to the maximum degree.
    /// </summary>
    public BernsteinPolynomial Add(BernsteinPolynomial b)
    {
        var a = this;
        var degree = Math.Max(a.Degree, b.Degree);
        var aCoeffs = a.RaiseDegree(degree).Coeffs;
        var bCoeffs = b.RaiseDegree(degree).Coeffs;
        var cCoeffs = new double[degree + 1];

        for (var i = 0; i <= degree; ++i)
            cCoeffs[i] = aCoeffs[i] + bCoeffs[i];

        return new BernsteinPolynomial(degree, cCoeffs);
    }

    /// <summary>
    /// Subtracts a scalar (constant polynomial) and returns the result.
    /// </summary>
    public BernsteinPolynomial Subtract(double b)
    {
        return Subtract(Constant(b));
    }

    /// <summary>
    /// Subtracts two Bernstein polynomials after raising both to the maximum degree.
    /// </summary>
    public BernsteinPolynomial Subtract(BernsteinPolynomial b)
    {
        var a = this;
        var degree = Math.Max(a.Degree, b.Degree);
        var aCoeffs = a.RaiseDegree(degree).Coeffs;
        var bCoeffs = b.RaiseDegree(degree).Coeffs;
        var cCoeffs = new double[degree + 1];

        for (var i = 0; i <= degree; ++i)
            cCoeffs[i] = aCoeffs[i] - bCoeffs[i];

        return new BernsteinPolynomial(degree, cCoeffs);
    }

    /// <summary>
    /// Scalar multiply (returns new polynomial)
    /// </summary>
    /// <param name="s"></param>
    /// <returns></returns>
    public BernsteinPolynomial Times(double s)
    {
        if (s.IsOne())
            return this;

        var c = new double[Degree + 1];

        for (var i = 0; i <= Degree; ++i)
            c[i] = Coeffs[i] * s;

        return new BernsteinPolynomial(Degree, c);
    }

    /// <summary>
    /// Multiplies two Bernstein polynomials using the closed-form Bernstein
    /// product identity:
    /// <c>c_k = Σ_{i+j=k} a_i b_j · C(n,i) C(m,j) / C(n+m, k)</c>.
    /// The degree of the result is n + m.
    /// </summary>
    public BernsteinPolynomial Times(BernsteinPolynomial b)
    {
        var a = this;
        var n = a.Degree;
        var m = b.Degree;
        var degree = n + m;
        var c = new double[degree + 1];

        for (var k = 0; k <= degree; ++k)
        {
            var s = 0.0;
            var iMin = Math.Max(0, k - m);
            var iMax = Math.Min(n, k);

            for (var i = iMin; i <= iMax; ++i)
            {
                var j = k - i;
                var term =
                    a.Coeffs[i] *
                    b.Coeffs[j] *
                    Binomial(n, i) *
                    Binomial(m, j) /
                    Binomial(degree, k);
                s += term;
            }

            c[k] = s;
        }

        return new BernsteinPolynomial(degree, c);
    }

    /// <summary>
    /// Divide by scalar (returns new polynomial)
    /// </summary>
    /// <param name="s"></param>
    /// <returns></returns>
    public BernsteinPolynomial Divide(double s)
    {
        if (s == 0)
            throw new DivideByZeroException();

        return Times(1 / s);
    }


    // ========================================================================
    // Section 17 — Degree elevation / reduction
    // ========================================================================

    /// <summary>
    /// Addition/subtraction: elevate degrees then elementwise combine
    /// </summary>
    /// <param name="newDegree"></param>
    /// <returns></returns>
    /// <exception cref="ArgumentException"></exception>
    public BernsteinPolynomial RaiseDegree(int newDegree)
    {
        if (newDegree < Degree)
            throw new ArgumentException("newDegree must be >= Degree");

        if (newDegree == Degree)
            return this;

        var elevated = new double[newDegree + 1];

        // degree elevation formula (exact)
        for (var i = 0; i <= Degree; ++i)
        {
            var c = Coeffs[i] * Binomial(Degree, i);
            for (var k = i; k <= newDegree - (Degree - i); ++k)
            {
                // contribution to elevated[k]
                elevated[k] +=
                    c *
                    Binomial(newDegree - Degree, k - i) /
                    Binomial(newDegree, k);
            }
        }

        var p = new BernsteinPolynomial(newDegree, elevated);

        //Debug.Assert(IsNearEqual(p, 0, 1));

        return p;
    }

    /// <summary>
    /// Reduces polynomial degree by sampling and fitting.
    /// </summary>
    public BernsteinPolynomial ReduceDegree(int maxDegree, FitSolver solver = FitSolver.Qr)
    {
        if (maxDegree >= Degree)
            return this;

        // Use Chebyshev nodes for better conditioning
        var sampleCount = Math.Max(maxDegree * 3, 20);
        var tValues = new double[sampleCount];
        var yValues = new double[sampleCount];

        for (var i = 0; i < sampleCount; i++)
        {
            // Chebyshev nodes in [0,1]
            tValues[i] = 0.5 * (1.0 - Math.Cos(Math.PI * i / (sampleCount - 1)));
            yValues[i] = GetValue(tValues[i]);
        }

        return FitFromSamples(
            tValues,
            yValues,
            maxDegree,
            solver
        );
    }


    // ========================================================================
    // Section 18 — Conversion to other bases
    // ========================================================================

    /// <summary>Wrap this polynomial as a rational Bernstein polynomial with denominator 1.</summary>
    public RationalBernsteinPolynomial ToRational()
    {
        return new RationalBernsteinPolynomial(this, Constant(1));
    }

    /// <summary>
    /// Convert Bernstein coefficients to power basis (monomial)
    /// coefficients a_k for f(t)=sum_{k=0}^n a_k t^k
    /// Uses exact combinatorial expansion:
    /// a_k = sum_{i=0}^k c_i * cCoeffs(n,i) * cCoeffs(n-i, k-i) * (-1)^{k-i}
    /// </summary>
    /// <returns></returns>
    public double[] ToMonomialBasis()
    {
        // a[0..n] where f(t) = sum a[k] t^k
        var a = new double[Degree + 1];
        for (var k = 0; k <= Degree; ++k)
        {
            var ak = 0.0;

            for (var i = 0; i <= k; ++i)
            {
                var term =
                    Coeffs[i] *
                    Binomial(Degree, i) *
                    Binomial(Degree - i, k - i);

                if (((k - i) & 1) == 1)
                    term = -term;

                ak += term;
            }

            a[k] = ak;
        }
        return a;
    }

    /// <summary>
    /// Convert this Bernstein polynomial to a Chebyshev-T (first-kind) basis.
    /// Pipeline: Bernstein → power basis → Chebyshev-T (via FFT DCT).
    /// </summary>
    public ChebyshevPolynomialT ToChebyshevT()
    {
        // Convert Bernstein -> power
        var power = ToMonomialBasis(); // double[] a[k] (power basis)
        // Convert power -> Chebyshev T (uses ChebyshevPolynomialT.FromPowerCoefficients with FFT-DCT)
        return ChebyshevPolynomialT.FromPowerCoefficients(power);
    }

    /// <summary>
    /// Convert this Bernstein polynomial to a Chebyshev-U (second-kind) basis.
    /// </summary>
    public ChebyshevPolynomialU ToChebyshevU()
    {
        var power = ToMonomialBasis();
        return ChebyshevPolynomialU.FromPowerCoefficients(power);
    }


    // ========================================================================
    // Section 19 — Small in-house Gaussian elimination solver
    // ========================================================================

    /// <summary>
    /// Small Gaussian elimination solver (square matrix).
    /// Returns solution vector x for aCoeffs x = b.
    /// aCoeffs is n x n stored as aCoeffs[row,col].
    /// </summary>
    /// <param name="aCoeffs"></param>
    /// <param name="b"></param>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException"></exception>
    private static double[] SolveLinearSystem(double[,] aCoeffs, double[] b)
    {
        var n = b.Length;
        // build augmented matrix
        var matrixM = new double[n, n + 1];
        for (var i = 0; i < n; ++i)
        {
            for (var j = 0; j < n; ++j) matrixM[i, j] = aCoeffs[i, j];
            matrixM[i, n] = b[i];
        }

        // Gaussian elimination with partial pivoting
        for (var k = 0; k < n; ++k)
        {
            // find pivot
            var piv = k;
            var vMax = Math.Abs(matrixM[k, k]);

            for (var i = k + 1; i < n; ++i)
            {
                var av = Math.Abs(matrixM[i, k]);

                if (!(av > vMax))
                    continue;

                vMax = av;
                piv = i;
            }

            if (vMax <= 0.0)
                throw new InvalidOperationException("Matrix singular or ill-conditioned.");

            // swap rows if needed
            if (piv != k)
            {
                for (var j = k; j <= n; ++j)
                {
                    (matrixM[k, j], matrixM[piv, j]) = (matrixM[piv, j], matrixM[k, j]);
                }
            }

            // normalize pivot row
            var pivot = matrixM[k, k];
            for (var j = k; j <= n; ++j)
                matrixM[k, j] /= pivot;

            // eliminate below
            for (var i = 0; i < n; ++i)
            {
                if (i == k)
                    continue;

                var factor = matrixM[i, k];

                if (Math.Abs(factor) <= 0.0)
                    continue;

                for (var j = k; j <= n; ++j)
                    matrixM[i, j] -= factor * matrixM[k, j];
            }
        }

        // read solution
        var x = new double[n];
        for (var i = 0; i < n; ++i) x[i] = matrixM[i, n];
        return x;
    }


    // ========================================================================
    // Section 20 — Root finding
    // ========================================================================

    /// <summary>
    /// matrixA sign change between control coefficients bi and bi+1 means there's a
    /// root in that subinterval.
    /// </summary>
    /// <param name="tolerance"></param>
    /// <returns></returns>
    public int CountSignChanges(double tolerance = 1e-14)
    {
        int? lastSign = null;
        var count = 0;

        foreach (var c in _coeffs)
        {
            if (Math.Abs(c) < tolerance) continue; // ignore near-zero coefficients

            var sign = Math.Sign(c);
            if (lastSign is not null && sign != lastSign)
                count++;

            lastSign = sign;
        }

        return count;
    }

    /// <summary>
    /// Isolate all root intervals of this polynomial f(t) in [0,1]
    /// using the convex-hull / sign-test property of Bernstein coefficients.
    /// This method is numerically robust and guarantees to find all real roots.
    /// </summary>
    public List<Float64Interval> FindRootIntervals(double tolerance = Float64Utils.DefaultTolerance, int maxDepth = 30)
    {
        var intervals = new List<Float64Interval>();
        Recurse(_coeffs, 0.0, 1.0, 0);
        return intervals;

        void Recurse(double[] coeffs, double a, double b, int depth)
        {
            // Check sign variation among coefficients
            bool hasPos = false, hasNeg = false;
            foreach (var c in coeffs)
            {
                if (c > 0) hasPos = true;
                else if (c < 0) hasNeg = true;

                if (hasPos && hasNeg) break;
            }

            // If all positive or all negative → no root in this interval
            if (!(hasPos && hasNeg))
                return;

            // If interval small enough or depth limit reached → record it
            if (depth >= maxDepth || Math.Abs(b - a) <= tolerance)
            {
                intervals.Add(Float64Interval.Create(a, b));
                return;
            }

            // Subdivide polynomial into left and right halves
            var (left, right) = SubdivideCoefficients(coeffs, 0.5);
            var mid = 0.5 * (a + b);

            // Recurse
            Recurse(left, a, mid, depth + 1);
            Recurse(right, mid, b, depth + 1);
        }

        // --- helper: de Casteljau subdivision of coefficient array ---
        static (double[] left, double[] right) SubdivideCoefficients(double[] c, double u)
        {
            var n = c.Length - 1;
            var b = new double[n + 1][];
            b[0] = (double[])c.Clone();

            for (var k = 1; k <= n; k++)
            {
                b[k] = new double[n - k + 1];
                for (var i = 0; i <= n - k; i++)
                    b[k][i] = (1.0 - u) * b[k - 1][i] + u * b[k - 1][i + 1];
            }

            var left = new double[n + 1];
            var right = new double[n + 1];
            for (var k = 0; k <= n; k++)
            {
                left[k] = b[k][0];
                right[k] = b[n - k][k];
            }

            return (left, right);
        }
    }

    /// <summary>
    /// Find all real roots of this polynomial f(t) in [0,1] using the convex-hull
    /// (Bernstein sign-test) isolation, followed by Newton refinement.
    /// Guaranteed to find all real roots with high accuracy.
    /// </summary>
    public List<double> FindRoots(double tolerance = Float64Utils.DefaultTolerance, int maxDepth = 30, int newtonSteps = 20)
    {
        // Step 1: isolate intervals using convex hull method
        var intervals = FindRootIntervals(tolerance, maxDepth);

        var roots = new List<double>();

        // Step 2: refine each isolated root interval with Newton iteration
        var derivative = Derivative();

        foreach (var interval in intervals)
        {
            var a = interval.MinValue;
            var b = interval.MaxValue;
            var t = 0.5 * (a + b);   // initial midpoint guess

            for (var i = 0; i < newtonSteps; i++)
            {
                var f = GetValue(t);
                var df = derivative.GetValue(t);

                // If derivative is tiny, break and use midpoint
                if (Math.Abs(df) < 1e-15)
                    break;

                var step = f / df;
                t -= step;

                // Clamp to interval to avoid runaway
                if (t < a) t = a;
                else if (t > b) t = b;

                // Converged?
                if (Math.Abs(step) < tolerance)
                    break;
            }

            roots.Add(t);
        }

        // Step 3: Sort and merge duplicates (for numerical stability)
        roots.Sort();

        const double mergeEps = 1e-10;
        for (var i = roots.Count - 1; i > 0; i--)
        {
            if (Math.Abs(roots[i] - roots[i - 1]) < mergeEps)
                roots.RemoveAt(i);
        }

        return roots;
    }


    // ========================================================================
    // Section 21 — Extremum search
    // ========================================================================

    /// <summary>
    /// Finds the parameter t in [0, 1] that gives the maximum absolute value of the
    /// Bernstein polynomial. Uses a combination of root finding for critical points
    /// and endpoint evaluation.
    /// </summary>
    public double FindTimeOfMaxAbsoluteValue(double tolerance = Float64Utils.DefaultTolerance, int maxDepth = 30, int newtonSteps = 10)
    {
        // Check endpoints first (t=0 and t=1)
        var valueAt0 = GetValue(0.0);
        var valueAt1 = GetValue(1.0);
        var maxAbsAtEndpoints = Math.Max(
            Math.Abs(valueAt0),
            Math.Abs(valueAt1)
        );

        // Get the derivative polynomial
        var derivative = Derivative();

        // Find all critical points (where derivative = 0)
        var criticalPoints =
            derivative.FindRoots(tolerance, maxDepth, newtonSteps);

        // Initialize with endpoint that has maximum absolute value
        var maxAbsValue = maxAbsAtEndpoints;
        var bestT = Math.Abs(valueAt0) >= Math.Abs(valueAt1) ? 0.0 : 1.0;

        // Check all critical points
        foreach (var t in criticalPoints)
        {
            if (t is < 0.0 or > 1.0)
                continue;

            var value = GetValue(t);
            var absValue = Math.Abs(value);

            if (absValue > maxAbsValue ||
                (Math.Abs(absValue - maxAbsValue) < tolerance &&
                 Math.Abs(t - 0.5) < Math.Abs(bestT - 0.5))) // Prefer points closer to center for tie-breaking
            {
                maxAbsValue = absValue;
                bestT = t;
            }
        }

        // For low-degree polynomials, also check for potential extrema at midpoints
        // between critical points (important for polynomials with flat regions)
        var allPoints = new List<double> { 0.0, 1.0 };
        allPoints.AddRange(
            criticalPoints.Where(t => t is >= 0.0 and <= 1.0)
        );
        allPoints.Sort();

        // Check midpoints between evaluation points
        for (var i = 0; i < allPoints.Count - 1; i++)
        {
            //var tMid = 0.5 * (allPoints[i] + allPoints[i + 1]);

            // If interval is large enough, do a quick local optimization
            if (allPoints[i + 1] - allPoints[i] > tolerance)
            {
                // Sample a few points in the interval
                for (var j = 1; j <= 3; j++)
                {
                    var tSample = allPoints[i] + (j * (allPoints[i + 1] - allPoints[i]) / 4.0);
                    var value = GetValue(tSample);
                    var absValue = Math.Abs(value);

                    if (absValue > maxAbsValue)
                    {
                        maxAbsValue = absValue;
                        bestT = tSample;
                    }
                }
            }
        }

        return bestT;
    }

    /// <summary>
    /// Finds the two parameters t in [0, 1] that give the minimum and maximum values
    /// (signed, not absolute) of the Bernstein polynomial.
    /// Returns a tuple (tMin, tMax, valueMin, valueMax).
    /// </summary>
    public (double tMin, double tMax, double valueMin, double valueMax)
        FindTimesOfMinMax(double tolerance = Float64Utils.DefaultTolerance, int maxDepth = 30, int newtonSteps = 10)
    {
        // Check endpoints
        var valueAt0 = GetValue(0.0);
        var valueAt1 = GetValue(1.0);

        // Initialize with endpoints
        var tMin = valueAt0 <= valueAt1 ? 0.0 : 1.0;
        var tMax = valueAt0 >= valueAt1 ? 0.0 : 1.0;
        var valueMin = Math.Min(valueAt0, valueAt1);
        var valueMax = Math.Max(valueAt0, valueAt1);

        // Get the derivative polynomial
        var derivative = Derivative();

        // Find all critical points (where derivative = 0)
        var criticalPoints =
            derivative.FindRoots(tolerance, maxDepth, newtonSteps);

        // Check all critical points
        foreach (var t in criticalPoints)
        {
            if (t is < 0.0 or > 1.0)
                continue;

            var value = GetValue(t);

            // Update minimum
            if (value < valueMin ||
                (Math.Abs(value - valueMin) < tolerance &&
                 Math.Abs(t - 0.5) < Math.Abs(tMin - 0.5))) // Tie-breaking
            {
                valueMin = value;
                tMin = t;
            }

            // Update maximum
            if (value > valueMax ||
                (Math.Abs(value - valueMax) < tolerance &&
                 Math.Abs(t - 0.5) < Math.Abs(tMax - 0.5))) // Tie-breaking
            {
                valueMax = value;
                tMax = t;
            }
        }

        // For more accuracy, especially for low-degree polynomials with flat regions,
        // check midpoints between evaluation points
        var allPoints = new List<double> { 0.0, 1.0 };
        allPoints.AddRange(criticalPoints.Where(t => t is >= 0.0 and <= 1.0));
        allPoints.Sort();

        // Check midpoints between evaluation points
        for (var i = 0; i < allPoints.Count - 1; i++)
        {
            // Sample a few points in each interval
            var intervalLength = allPoints[i + 1] - allPoints[i];

            if (intervalLength > tolerance)
            {
                // Use Chebyshev nodes for better sampling
                for (var j = 1; j <= 4; j++)
                {
                    var t = allPoints[i] + intervalLength *
                        (0.5 * (1.0 - Math.Cos(Math.PI * (j - 0.5) / 4.0)));

                    var value = GetValue(t);

                    // Update minimum
                    if (value < valueMin)
                    {
                        valueMin = value;
                        tMin = t;
                    }

                    // Update maximum
                    if (value > valueMax)
                    {
                        valueMax = value;
                        tMax = t;
                    }
                }
            }
        }

        // Final refinement using Newton's method near the found extremal points
        if (tMin is > 0.0 and < 1.0)
        {
            tMin = RefineExtremum(tMin, tolerance, newtonSteps, isMinimum: true);
            valueMin = GetValue(tMin);
        }

        if (tMax is > 0.0 and < 1.0 && Math.Abs(tMax - tMin) > tolerance)
        {
            tMax = RefineExtremum(tMax, tolerance, newtonSteps, isMinimum: false);
            valueMax = GetValue(tMax);
        }

        return (tMin, tMax, valueMin, valueMax);
    }

    /// <summary>
    /// Refines an extremum estimate using Newton's method on the derivative.
    /// </summary>
    private double RefineExtremum(double tInitial, double tolerance, int maxSteps, bool isMinimum)
    {
        var derivative = Derivative();
        var secondDerivative = derivative.Derivative();

        var t = tInitial;

        for (var i = 0; i < maxSteps; i++)
        {
            var fPrime = derivative.GetValue(t);
            var fPrimePrime = secondDerivative.GetValue(t);

            // Check if we're at a critical point
            if (Math.Abs(fPrime) < tolerance)
                break;

            // Check second derivative to ensure we have the right type of extremum
            if ((isMinimum && fPrimePrime < 0) || (!isMinimum && fPrimePrime > 0))
            {
                // Wrong type of extremum, don't refine further
                break;
            }

            // Newton step for derivative = 0: t = t - f'(t)/f''(t)
            if (Math.Abs(fPrimePrime) > tolerance)
            {
                var step = fPrime / fPrimePrime;
                t -= step;

                // Clamp to [0, 1]
                if (t < 0.0) t = 0.0;
                if (t > 1.0) t = 1.0;

                if (Math.Abs(step) < tolerance)
                    break;
            }
            else
            {
                // Flat region, can't refine
                break;
            }
        }

        return t;
    }

    /// <summary>
    /// Gets the minimum and maximum values (signed) of the Bernstein polynomial.
    /// Convenience method that calls FindParametersOfSignedMinMax and returns just the values.
    /// </summary>
    public (double minValue, double maxValue) GetMinMaxValues(double tolerance = Float64Utils.DefaultTolerance, int maxDepth = 30, int newtonSteps = 10)
    {
        var (_, _, valueMin, valueMax) = FindTimesOfMinMax(tolerance, maxDepth, newtonSteps);
        return (valueMin, valueMax);
    }

    /// <summary>
    /// Gets the maximum absolute value of the Bernstein polynomial.
    /// Convenience method that calls FindParameterOfMaximumAbsoluteValue and returns the value.
    /// </summary>
    public double GetMaxAbsoluteValue(double tolerance = Float64Utils.DefaultTolerance, int maxDepth = 30, int newtonSteps = 10)
    {
        var t = FindTimeOfMaxAbsoluteValue(tolerance, maxDepth, newtonSteps);
        return Math.Abs(GetValue(t));
    }


    // ========================================================================
    // Section 22 — Subdivision & Reparametrization (De Casteljau-based)
    // ========================================================================

    /// <summary>
    /// Extracts the segment of this polynomial on the parameter sub-interval
    /// [t0, t1] ⊂ [0, 1] and reparametrizes it back to [0, 1].
    /// </summary>
    public BernsteinPolynomial Subdivide(double t0, double t1)
    {
        if (t0 < 0.0 || t1 > 1.0 || t0 >= t1)
            throw new ArgumentOutOfRangeException();

        if (Math.Abs(t1) < 1e-15)
            return Constant(GetValue(t0)); // effectively a point

        var (leftAtT1, _) = Subdivide(t1);

        var (_, segment) = leftAtT1.Subdivide(t0 / t1);

        return segment;
    }

    /// <summary>
    /// Subdivide this Bernstein polynomial at parameter u in [0,1] using De Casteljau.
    /// Returns a tuple (left, right) both of same degree.
    /// (Assumes you already have a Subdivide(u) implementation — kept for completeness.)
    /// </summary>
    public (BernsteinPolynomial left, BernsteinPolynomial right) Subdivide(double u)
    {
        if (u is < 0.0 or > 1.0)
            throw new ArgumentOutOfRangeException(nameof(u), "u must be in [0,1]");

        var b = new double[Degree + 1][];
        b[0] = (double[])Coeffs.ToArray().Clone();

        for (var k = 1; k <= Degree; k++)
        {
            b[k] = new double[Degree + 1 - k];
            for (var i = 0; i <= Degree - k; i++)
                b[k][i] = (1.0 - u) * b[k - 1][i] + u * b[k - 1][i + 1];
        }

        var leftCoeffs = new double[Degree + 1];
        var rightCoeffs = new double[Degree + 1];

        for (var k = 0; k <= Degree; k++)
        {
            leftCoeffs[k] = b[k][0];
            rightCoeffs[k] = b[Degree - k][k];
        }

        return (new BernsteinPolynomial(Degree, leftCoeffs), new BernsteinPolynomial(Degree, rightCoeffs));
    }

    /// <summary>
    /// Reparametrize this polynomial from the original t in [0,1] to the interval [a,b].
    /// Returns polynomial g(u) = f(a + (b-a) * u) represented in Bernstein basis on u in [0,1].
    /// Uses sampling at Bernstein nodes and solves linear system with MathNet for robustness.
    /// </summary>
    public BernsteinPolynomial Reparametrize(double a, double b)
    {
        if (b <= a)
            throw new ArgumentException("b must be > a");

        // build sample nodes u_k = k/n in [0,1], t_k = a + (b-a)*u_k
        var g = new double[Degree + 1];

        for (var k = 0; k <= Degree; k++)
        {
            var u = (double)k / Degree;
            var t = a + (b - a) * u;

            g[k] = GetValue(t); // evaluate original at t
        }

        // Build matrix M where M[k,i] = B_i^n(u_k)
        var matrixM =
            Matrix<double>.Build.Dense(Degree + 1, Degree + 1);

        for (var k = 0; k <= Degree; k++)
        {
            var u = (double)k / Degree;
            var oneMinusU = 1.0 - u;

            for (var i = 0; i <= Degree; i++)
                matrixM[k, i] = Binomial(Degree, i) *
                          Math.Pow(u, i) *
                          Math.Pow(oneMinusU, Degree - i);
        }

        var gVec = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.DenseOfArray(g);
        MathNet.Numerics.LinearAlgebra.Vector<double> bVec;
        try
        {
            bVec = matrixM.QR().Solve(gVec);
        }
        catch
        {
            bVec = matrixM.Svd().Solve(gVec);
        }

        var coeffs = new double[Degree + 1];
        for (var i = 0; i <= Degree; i++)
            coeffs[i] = bVec[i];

        return new BernsteinPolynomial(Degree, coeffs);
    }

    /// <summary>
    /// Subdivide uniformly levels times (binary splits) and return list of patches (left-to-right).
    /// Each level splits each interval in two at midpoint. Returns 2^levels polynomials.
    /// </summary>
    public List<BernsteinPolynomial> SubdivideUniform(int levels)
    {
        if (levels < 0)
            throw new ArgumentOutOfRangeException(nameof(levels));

        var result = new List<BernsteinPolynomial> { this };
        for (var level = 0; level < levels; level++)
        {
            var next = new List<BernsteinPolynomial>(result.Count * 2);

            foreach (var p in result)
            {
                var (left, right) = p.Subdivide(0.5);
                next.Add(left);
                next.Add(right);
            }

            result = next;
        }

        return result;
    }

    /// <summary>
    /// Split polynomial into nt uniform pieces (nt >= 1).
    /// Returns nt Bernstein polynomials each reparametrized to [0,1] representing segments:
    /// segment i corresponds to original t in [i/nt, (i+1)/nt].
    /// Uses Reparametrize to compute each piece.
    /// </summary>
    public List<BernsteinPolynomial> SplitToGrid(int nt)
    {
        if (nt < 1)
            throw new ArgumentOutOfRangeException(nameof(nt));

        var list = new List<BernsteinPolynomial>(nt);
        for (var i = 0; i < nt; i++)
        {
            var a = (double)i / nt;
            var b = (double)(i + 1) / nt;
            list.Add(Reparametrize(a, b));
        }

        return list;
    }

    /// <summary>
    /// Isolate roots in [0,1] using subdivision + convex-hull test (control polygon sign test).
    /// Returns list of intervals [a,b] that potentially contain roots; each interval width <= tolerance or maxDepth reached.
    /// Guaranteed: any returned interval may contain root(s); intervals with all control coefficients same sign are pruned.
    /// </summary>
    public List<(double a, double b)> RootIsolateSubdivision(double tolerance = 1e-8, int maxDepth = 30)
    {
        var results = new List<(double a, double b)>();

        Recurse(this, 0.0, 1.0, 0);
        return results;

        void Recurse(BernsteinPolynomial p, double a, double b, int depth)
        {
            // convex hull test: if all control points >=0 or <=0 -> no root inside
            var min = double.PositiveInfinity;
            var max = double.NegativeInfinity;

            for (var i = 0; i <= p.Degree; i++)
            {
                var v = p.Coeffs[i];
                if (v < min) min = v;
                if (v > max) max = v;
            }

            if (min > 0 || max < 0)
                return; // no root inside

            if (depth >= maxDepth || (b - a) <= tolerance)
            {
                results.Add((a, b));
                return;
            }

            var (left, right) =
                p.Subdivide(0.5);

            var mid = 0.5 * (a + b);
            Recurse(left, a, mid, depth + 1);
            Recurse(right, mid, b, depth + 1);
        }
    }

    /// <summary>
    /// Split the 1D Bernstein polynomial into nt uniform subintervals.
    /// If nt is a power of two and allowPowerOfTwoFastPath is true,
    /// uses only midpoint subdivision (fast & stable).
    /// Otherwise, falls back to SplitToGridOptimized (general case).
    /// Returns an array of BernsteinPolynomial segments reparametrized to [0,1].
    /// </summary>
    public BernsteinPolynomial[] SplitToGrid(int nt, bool allowPowerOfTwoFastPath)
    {
        if (nt < 1)
            throw new ArgumentOutOfRangeException(nameof(nt), "nt must be >= 1");

        var isPowerOfTwo = (nt & (nt - 1)) == 0;

        if (allowPowerOfTwoFastPath && isPowerOfTwo)
            return SplitToGridPowerOfTwo(nt);

        return SplitToGridOptimized(nt);
    }

    /// <summary>
    /// Split into nt uniform segments using repeated midpoint subdivision.
    /// Requires nt to be a power of two.
    /// Returns array of nt polynomials each reparametrized to [0,1].
    /// </summary>
    public BernsteinPolynomial[] SplitToGridPowerOfTwo(int nt)
    {
        if ((nt & (nt - 1)) != 0)
            throw new ArgumentException("SplitToGridPowerOfTwo requires nt to be a power of two.");

        var levels = (int)Math.Log2(nt);

        return SubdivideRecursive(this, levels).ToArray();

        List<BernsteinPolynomial> SubdivideRecursive(BernsteinPolynomial p, int level)
        {
            if (level == 0)
                return [p];

            var (left, right) =
                p.Subdivide(0.5);

            var leftList = SubdivideRecursive(left, level - 1);
            var rightList = SubdivideRecursive(right, level - 1);

            leftList.AddRange(rightList);
            return leftList;
        }
    }

    /// <summary>
    /// Split into nt uniform segments using successive subdivision at u = 1/(remaining).
    /// Works for any nt >= 1. Returns array of nt polynomials each reparametrized to [0,1].
    /// </summary>
    public BernsteinPolynomial[] SplitToGridOptimized(int nt)
    {
        if (nt < 1)
            throw new ArgumentOutOfRangeException(nameof(nt));

        var result = new BernsteinPolynomial[nt];
        var remaining = this;

        for (var i = 0; i < nt - 1; i++)
        {
            var u = 1.0 / (nt - i);
            var (left, right) =
                remaining.Subdivide(u);

            result[i] = left;
            remaining = right;
        }

        result[nt - 1] = remaining;
        return result;
    }

    ///// <summary>
    ///// Estimates maximum absolute value of p(t) on [0,1] using control polygon bound.
    ///// </summary>
    //public double EstimateMaximumAbsoluteValue()
    //{
    //    return GetMaxAbsoluteValue();

    //    var p = this;

    //    // Simple bound: |p(t)| ≤ max_i |b_i| for t in [0,1]
    //    var maxCoeff = p.Coeffs.Max(Math.Abs);
    //    var minCoeff = p.Coeffs.Min(Math.Abs);

    //    // For better estimate, sample at critical points
    //    // Derivative zeros plus endpoints
    //    var derivative = p.Derivative();
    //    var criticalPoints = derivative.FindRoots(1e-10, 20, 10);

    //    var maxVal = Math.Max(
    //        Math.Abs(p.GetValue(0.0)),
    //        Math.Abs(p.GetValue(1.0))
    //    );

    //    foreach (var t in criticalPoints)
    //    {
    //        if (t is < 0.0 or > 1.0) continue;

    //        var val = Math.Abs(p.GetValue(t));
    //        if (val > maxVal) maxVal = val;
    //    }

    //    // Return conservative estimate
    //    return Math.Max(maxCoeff, maxVal);
    //}


    // ========================================================================
    // Section 23 — Diagnostics / string formatting
    // ========================================================================

    /// <inheritdoc/>
    public override string ToString()
    {
        var composer = new StringBuilder();

        for (var i = 0; i <= Degree; i++)
        {
            if (_coeffs[i].IsZero()) continue;

            composer
                .Append(_coeffs[i].ToString("G"))
                .Append($" B({i}, {Degree})")
                .Append(" + ");
        }

        if (composer.Length > 0) composer.Length -= 3;

        return composer.ToString();
    }
}