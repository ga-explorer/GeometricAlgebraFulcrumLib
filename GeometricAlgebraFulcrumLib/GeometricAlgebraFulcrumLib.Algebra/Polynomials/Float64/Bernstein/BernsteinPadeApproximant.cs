// =============================================================================================
//  BernsteinPadeApproximant.cs
// ---------------------------------------------------------------------------------------------
//  Construction of RATIONAL Bernstein-form approximants (RationalBernsteinPolynomial)
//  by Pade-type methods. Two families are provided:
//
//   §1  CHEBYSHEV-PADE  (GenerateChebyshevPade)
//       Input: an arbitrary function f on [0, 1]; output: a rational approximant
//       P(t)/Q(t) in Bernstein form whose accuracy is distributed over the WHOLE
//       interval (near-minimax flavor). Pipeline:
//         (a) expand f on [0,1] as a Chebyshev series in x = 2t - 1 on [-1, 1]
//             (DCT-II interpolation at Chebyshev-Gauss nodes, length n, default 64);
//         (b) solve the N x N linear system for the denominator Chebyshev coefficients
//             b_1..b_N (b_0 = 1) from the "annihilation" conditions
//             Coeff_{T_k}(f*Q) = 0,  k = M+1 .. M+N,
//             using the Chebyshev product identity 2 T_i T_j = T_{i+j} + T_{|i-j|};
//         (c) define the numerator coefficients p_k := Coeff_{T_k}(f*Q), k = 0..M;
//         (d) convert P, Q from Chebyshev-T form (on [-1,1]) to Bernstein form
//             (on [0,1]) via the exact basis change x = 2t - 1, and simplify.
//
//   §2  TAYLOR-PADE  (GenerateTaylorPade)
//       Input: an existing BernsteinPolynomial and an expansion point t0 (default 0.5);
//       output: the CLASSICAL [M/N] Pade approximant of the Taylor series of the
//       polynomial at t0, converted back to global Bernstein form. The Taylor
//       coefficients c_k = f^(k)(t0)/k! are computed EXACTLY by repeated symbolic
//       Bernstein differentiation (no finite differences). The denominator system is
//       the classical Toeplitz system  sum_{j=1}^N q_j c_{M+k-j} = -c_{M+k},
//       k = 1..N  -  an EXACT implementation of the textbook construction.
//
//  KEY MATHEMATICAL FACTS
//  ----------------------
//  Pade parameter count: the [M/N] approximant P/Q with Q's constant term normalized
//  to 1 has M + N + 1 free parameters (p_0..p_M, q_1..q_N), matching the M + N + 1
//  coefficient conditions imposed.
//
//  Chebyshev product coefficients (EXACT theorem; see the reference document §2.3):
//  with f = sum_k a_k T_k (a = TRUE coefficients, a_0 = mean of f) and
//  Q = sum_j b_j T_j, b_0 = 1, the coefficient of T_m in f*Q is
//      c_m = a_m + (1/2) sum_{j>=1} b_j (a_{|m-j|} + a_{m+j}) + (1/2) a_0 b_m [m <= N]
//  for m >= 1, and  c_0 = a_0 + (1/2) sum_{j>=1} a_j b_j.
//  Equivalently, with the RAW DCT array d (d_0 = 2 a_0, d_k = a_k for k >= 1):
//      c_m = (1/2) sum_{j=0}^N b_j (d_{|m-j|} + d_{m+j})   (m >= 1),
//      c_0 = (1/2) sum_{j=0}^N d_j b_j .
//  I.e. THE IMPLEMENTED PRODUCT FORMULA IS EXACT UNDER THE RAW CONVENTION. The helper
//  ComputeChebyshevCoefficients, however, explicitly halves c[0] (converting to the
//  TRUE convention), which makes the downstream algebra miss the (1/2) a_0 b_m terms;
//  in addition the k = 0 numerator row aliases |k-j| with k+j and overcounts by
//  (1/2) sum_{j>=1} a_j q_j. Consequences (full analysis + worked example + the
//  two-line fix in the reference document §4):
//    * denominator system: exact iff N <= M (the missing term needs k = M+1..M+N <= N);
//    * numerator: systematically perturbed for every N >= 1;
//    * N = 0 (pure polynomial) is exact.
//
//  NUMERICAL NOTES
//  ---------------
//   * The linear systems are solved with MathNet's dense LU (mat.Solve); the inline
//     comment "Use SVD" is aspirational - no SVD is performed.
//   * Both generators carry try/catch fallbacks to POLYNOMIAL approximants for
//     (near-)singular Pade tables (a well-known phenomenon: singular blocks of the
//     Pade table).
//   * The Chebyshev equations index coefficients up to M + 2N; the truncated
//     n-term series silently supplies zeros beyond n-1, so n >= M + 2N + 1 is
//     required for the equations to see unaliased coefficients (default 64 is ample
//     for small degrees).
//   * Neither method checks the denominator for zeros on [0, 1] (Pade poles inside
//     the approximation interval are possible; RationalBernsteinPolynomial
//     evaluation would be undefined there).
//
//  FILE ORGANIZATION (original order kept - it was already grouped)
//  ----------------------------------------------------------------
//   §1  GenerateChebyshevPade          - robust global approximant from a Func
//   §2  GenerateTaylorPade             - classical local approximant from a polynomial
//   §3  Chebyshev-side helpers         - GetCoeff, ComputeChebyshevCoefficients
//   §4  Taylor-side helper             - ConstructFromCenteredMonomial
// =============================================================================================

using GeometricAlgebraFulcrumLib.Algebra.Polynomials.Float64.Chebyshev;
using MathNet.Numerics.LinearAlgebra;
// ReSharper disable InconsistentNaming

namespace GeometricAlgebraFulcrumLib.Algebra.Polynomials.Float64.Bernstein
{
    /// <summary>
    /// Provides production-ready methods to construct Rational Bernstein Padé Approximants.
    /// Supports both Robust Chebyshev-Padé (for global accuracy on [0,1]) 
    /// and Classic Taylor-Padé (for asymptotic accuracy).
    /// </summary>
    /// <remarks>
    /// ADDITIONAL NOTES:
    /// <list type="bullet">
    /// <item><b>Output form.</b> Both generators return a
    /// <see cref="RationalBernsteinPolynomial"/> with numerator/denominator in
    /// Bernstein form on [0, 1]; a final <c>Simplify()</c> call reduces common
    /// structure where the library supports it.</item>
    /// <item><b>Exactness.</b> The Taylor-Padé path is an exact implementation of the
    /// classical construction (exact Bernstein derivatives, exact classical linear
    /// system). The Chebyshev-Padé path follows the standard construction but with a
    /// systematic coefficient-convention deviation (see the file banner and the
    /// reference document §4): exact for N = 0 and for the denominator system when
    /// N ≤ M, perturbed otherwise.</item>
    /// <item><b>Choosing between them.</b> Chebyshev-Padé distributes error over
    /// [0, 1] and captures poles just outside the interval (its classical strength);
    /// Taylor-Padé is maximally accurate near t0 and is the right tool when local
    /// asymptotics matter.</item>
    /// </list>
    /// </remarks>
    public static class BernsteinPadeApproximant
    {
        // =========================================================================================
        // §1. CHEBYSHEV-PADE GENERATOR
        //
        //  Approximates f(t), t in [0,1], by P(t)/Q(t) with P of degree M and Q of degree
        //  N (both in Bernstein form after an exact Chebyshev->Bernstein conversion).
        //  The construction works entirely in the Chebyshev basis on x = 2t - 1 in
        //  [-1, 1]:
        //      f ~ sum_k a_k T_k(x),      Q(x) = sum_{j=0}^N b_j T_j(x),  b_0 = 1,
        //      P(x) = sum_{k=0}^M p_k T_k(x),
        //  with the Padé conditions
        //      Coeff_{T_k}(f*Q) = 0   for k = M+1 .. M+N     (N equations for b_1..b_N),
        //      p_k := Coeff_{T_k}(f*Q)   for k = 0 .. M      (numerator definition).
        //  The Chebyshev coefficients of the product f*Q are expressed through the
        //  identity 2 T_i T_j = T_{i+j} + T_{|i-j|}. NOTE the convention caveat in the
        //  file banner: with the halved (TRUE) a-array produced by step 1 below, the
        //  implemented product formula omits the (1/2) a_0 b_k correction terms (and
        //  the k = 0 row aliases) - see the annotations at steps 2 and 4.
        // =========================================================================================

        /// <summary>
        /// Constructs a Robust Chebyshev-Padé approximant for an arbitrary function on [0, 1].
        /// This method is preferred for general approximation as it minimizes error over the whole interval
        /// rather than just at a single point.
        /// </summary>
        /// <param name="func">The target function to approximate.</param>
        /// <param name="degreeNum">Degree of the numerator (M).</param>
        /// <param name="degreeDen">Degree of the denominator (N).</param>
        /// <param name="chebyshevSeriesLength">Precision for the internal Chebyshev series expansion (default 64).</param>
        /// <returns>A RationalBernsteinPolynomial approximating the function.</returns>
        /// <remarks>
        /// <list type="bullet">
        /// <item>Requires <paramref name="chebyshevSeriesLength"/> &gt; M + 2N for the
        /// linear system to see unaliased coefficients (no validation is performed;
        /// coefficients beyond n−1 are silently treated as zero).</item>
        /// <item>On solver failure the method degrades gracefully to a pure polynomial
        /// least-squares approximant (degree M, 4M samples, unit denominator).</item>
        /// <item>The denominator is NOT checked for zeros on [0, 1] (Padé poles).</item>
        /// <item>See the reference document §4 for the coefficient-convention deviation
        /// analysis: exact for N = 0 and for the denominator system when N ≤ M;
        /// the numerator is perturbed by (1/2)a₀qₖ-type terms whenever N ≥ 1.</item>
        /// </list>
        /// </remarks>
        public static RationalBernsteinPolynomial GenerateChebyshevPade(
            Func<double, double> func, 
            int degreeNum, 
            int degreeDen, 
            int chebyshevSeriesLength = 64)
        {
            // Degree validation (NOTE: the exception always names degreeNum even when
            // degreeDen is the offender).
            if (degreeNum < 0 || degreeDen < 0)
                throw new ArgumentOutOfRangeException(nameof(degreeNum), "Degrees must be non-negative.");

            // 1. Compute Chebyshev expansion coefficients of f(t) mapped to x in [-1, 1].
            //    Mapping: t = 0.5 * (x + 1)
            // Returns the TRUE-convention array (c_0 halved): f ~ sum_k c_k T_k with
            // c_0 the actual T_0 coefficient. See the convention analysis in the
            // reference document §4 - the raw (unhalved) array is the convention under
            // which the product formula of steps 2/4 is exact.
            var chebCoeffs = ComputeChebyshevCoefficients(func, chebyshevSeriesLength);

            // 2. Set up the linear system for Denominator Q coeffs (b_j).
            //    The condition is that coefficients of f(x)Q(x) - P(x) vanish for orders > M.
            //    Using Chebyshev product relation:  2*T_i*T_j = T_{i+j} + T_{|i-j|}
            
            // System size is N (solving for b_1...b_N, assuming b_0 = 1).
            var mat = Matrix<double>.Build.Dense(degreeDen, degreeDen);
            var rhs = Vector<double>.Build.Dense(degreeDen);

            for (var i = 0; i < degreeDen; i++)
            {
                // Row i corresponds to the annihilation order k = M + 1 + i.
                var k = degreeNum + 1 + i; // Equation index corresponding to Chebyshev coeff k

                for (var j = 1; j <= degreeDen; j++)
                {
                    // Contribution of b_j to the k-th coefficient of product f*Q
                    // Coeff(f*Q, k) = 0.5 * sum_j b_j * (a_{|k-j|} + a_{k+j})
                    // [ANALYSIS NOTE] This formula is the EXACT product coefficient
                    // only under the RAW convention (a_0 = 2 * true T_0 coefficient).
                    // With the halved (true) array produced in step 1, each row omits
                    // the additional term 0.5 * a_0 * b_k (nonzero only when k <= N,
                    // i.e. when N >= M + 1). See the reference document §4.
                    var term = 0.5 * (GetCoeff(chebCoeffs, Math.Abs(k - j)) + GetCoeff(chebCoeffs, k + j));
                    mat[i, j - 1] = term;
                }

                // Move b_0 term (where b_0 = 1) to RHS
                // RHS = -1 * Coeff(f*1, k)
                // (The j = 0 contribution of the product formula: 0.5*(a_k + a_k) = a_k
                //  for k >= 1, which holds under both conventions.)
                rhs[i] = -GetCoeff(chebCoeffs, k);
            }

            // 3. Solve for Denominator coefficients
            //    Use SVD for robustness in case of near-degenerate Padé table
            // [ANALYSIS NOTE] Stale comment: mat.Solve performs a dense LU
            // factorization (MathNet default), not SVD. The try/catch below is the
            // actual robustness mechanism - and it does NOT catch a solver that
            // returns non-finite values without throwing (no finiteness check on
            // bSol is performed).
            Vector<double> bSol;
            try 
            {
                bSol = mat.Solve(rhs);
            }
            catch
            {
                // Fallback: degenerate case, return polynomial approximation
                // (Degree-M least-squares Bernstein fit through 4M samples, unit
                //  denominator - a pure polynomial approximant. Note: degreeNum = 0
                //  yields a zero-sample fit request, an unvalidated edge case.)
                return new RationalBernsteinPolynomial(
                     BernsteinPolynomial.FitFromSamples(func, degreeNum, degreeNum * 4),
                     BernsteinPolynomial.Constant(1.0)
                );
            }

            // Assemble the full denominator coefficient array with the b_0 = 1
            // normalization (the Padé normalization: Q's constant Chebyshev term is 1).
            var qCoeffs = new double[degreeDen + 1];
            qCoeffs[0] = 1.0;
            for (var i = 0; i < degreeDen; i++) qCoeffs[i + 1] = bSol[i];

            // 4. Compute Numerator P coefficients (a_0 ... a_M)
            //    p_k is DEFINED as the k-th Chebyshev coefficient of the product f*Q.
            // [ANALYSIS NOTE] Same convention caveat as step 2: with the halved
            // array, (i) rows k = 1..min(M,N) omit the term 0.5 * a_0 * q_k, and
            // (ii) the k = 0 row aliases |k-j| = k+j = j, giving
            //      code:    p_0 = a_0 + sum_{j>=1} a_j q_j
            //      exact:   p_0 = a_0 + 0.5 * sum_{j>=1} a_j q_j
            // (overcount 0.5 * sum a_j q_j). Both deviations vanish under the raw
            // convention except (ii), which in the raw convention becomes
            // p_0 = 0.5 * sum_j d_j q_j (the code's k=0 value is exactly 2x too large
            // there as well). See the reference document §4 for the corrected
            // formulas and a worked example.
            var pCoeffs = new double[degreeNum + 1];
            for (var k = 0; k <= degreeNum; k++)
            {
                var sum = 0.0;
                for (var j = 0; j <= degreeDen; j++)
                {
                    // Product f * Q again
                    sum += 0.5 * qCoeffs[j] * (GetCoeff(chebCoeffs, Math.Abs(k - j)) + GetCoeff(chebCoeffs, k + j));
                }
                pCoeffs[k] = sum;
            }

            // 5. Construct Chebyshev Polynomials
            //    (Note: GeometricAlgebraFulcrumLib Chebyshev polynomials are usually defined on [-1,1])
            var P_cheb = ChebyshevPolynomialT.Create(pCoeffs);
            var Q_cheb = ChebyshevPolynomialT.Create(qCoeffs);

            // 6. Convert Chebyshev T (on [-1,1]) directly to Bernstein (on [0,1])
            //    The math: T_k(2t - 1) corresponds to mapping [-1,1] -> [0,1]
            // Exact basis conversion via the composition x = 2t - 1 (the same mapping
            // used in step 1, so the round trip is consistent: the approximant in t
            // is P(2t-1)/Q(2t-1)).
            var P_bern = BernsteinPolynomial.FromChebyshevT(P_cheb);
            var Q_bern = BernsteinPolynomial.FromChebyshevT(Q_cheb);

            // 7. Return Rational
            //    (Simplify attempts common-structure reduction; it does NOT remove
            //     zeros of Q on [0,1] - Padé poles persist.)
            return new RationalBernsteinPolynomial(P_bern, Q_bern).Simplify();
        }

        // =========================================================================================
        // §2. TAYLOR-PADE GENERATOR
        //
        //  Classical [M/N] Padé approximant of a POLYNOMIAL at an expansion point t0:
        //      f(t) ~ sum_{k>=0} c_k u^k,   u = t - t0,   c_k = f^(k)(t0)/k!,
        //      P(u)/Q(u),  Q(u) = 1 + q_1 u + ... + q_N u^N,
        //  with the moment-matching conditions
        //      sum_{j=0}^N q_j c_{k-j} = 0   for k = M+1 .. M+N,
        //      p_k = sum_{j=0}^{min(k,N)} q_j c_{k-j}   for k = 0 .. M,
        //  i.e. f*Q - P = O(u^{M+N+1}) - the defining property of the Padé approximant.
        //  Unlike §1, this construction is EXACT as implemented: the c_k are computed
        //  by exact symbolic Bernstein differentiation, the denominator system below
        //  is precisely the classical Toeplitz system, and the numerator convolution
        //  is the classical definition. (Matrix entries c_{M+i-j} are constant along
        //  diagonals i-j = const - a Toeplitz matrix; negative indices correspond to
        //  coefficients of negative powers of u, which are zero - handled by the
        //  boundary guard.)
        // =========================================================================================

        /// <summary>
        /// Constructs a Classic Taylor-Padé Approximant for an existing Bernstein Polynomial.
        /// Uses exact derivatives computed from the Bernstein basis.
        /// Recommended when asymptotic behavior at a specific point (t0) is critical.
        /// </summary>
        /// <remarks>
        /// ADDITIONAL NOTES: the input must be a polynomial (exact Taylor coefficients
        /// via symbolic differentiation - contrast with §1, which accepts any
        /// <c>Func&lt;double,double&gt;</c>); degrees are not validated (negative
        /// values fail downstream); t0 is not validated; the denominator is not
        /// checked for zeros on [0, 1]; on a singular Padé table the method degrades
        /// to the input polynomial itself (<c>ToRational()</c>, unit denominator).
        /// Because the input is a polynomial of finite degree D, all c_k with
        /// k &gt; D vanish identically and the [M/N] approximant of a polynomial is
        /// the polynomial itself whenever M + N ≥ D - the method is most useful as a
        /// degree-compression (rational re-representation) tool or on truncated /
        /// degree-reduced inputs.
        /// </remarks>
        public static RationalBernsteinPolynomial GenerateTaylorPade(
            BernsteinPolynomial poly,
            int degreeNum,
            int degreeDen,
            double t0 = 0.5)
        {
            // 1. Compute Taylor coefficients: c_k = f^(k)(t0) / k!
            var maxOrder = degreeNum + degreeDen;
            var c = new double[maxOrder + 1];
            
            // Efficient derivative computation:
            // Instead of repeatedly differentiating the polynomial object, 
            // we can compute derivatives using de Casteljau-like reduction or repeated Derivative().
            // Since maxOrder is usually small (< 20), repeated symbolic derivative is acceptable 
            // and numerically safer than generic finite differences.
            // (Each Derivative() is an exact degree-dropping Bernstein operation; the
            //  k-th iterate has degree D - k and evaluates exactly at t0.)
            var currentPoly = poly;
            var factorial = 1.0;
            
            c[0] = currentPoly.GetValue(t0);
            for (var k = 1; k <= maxOrder; k++)
            {
                currentPoly = currentPoly.Derivative();
                factorial *= k;
                c[k] = currentPoly.GetValue(t0) / factorial;
            }

            // 2. Solve Toeplitz/Hankel system for Denominator Q
            //    System: sum_{j=1}^N c_{M-j+k} * q_j = -c_{M+k}  for k=1..N
            // (Classical Padé denominator equations with the order index k' = M + k:
            //  sum_{j=1}^N q_j c_{k'-j} = -c_{k'}; the entry c_{M+i-j} depends only
            //  on i - j, hence Toeplitz.)
            var mat = Matrix<double>.Build.Dense(degreeDen, degreeDen);
            var rhs = Vector<double>.Build.Dense(degreeDen);

            for (var i = 0; i < degreeDen; i++)
            {
                for (var j = 0; j < degreeDen; j++)
                {
                    // q_1 corresponds to index j=0 in solution vector
                    // We need coeff c_{M - (j+1) + (i+1)} = c_{M - j + i}
                    // (Negative indices - coefficients of negative powers of u - are
                    //  zero; they occur only when N > M + i + 1.)
                    var idx = degreeNum - j + i;
                    mat[i, j] = (idx >= 0 && idx < c.Length) ? c[idx] : 0.0;
                }
                
                var idxRhs = degreeNum + i + 1;
                rhs[i] = (idxRhs < c.Length) ? -c[idxRhs] : 0.0;
            }

            // Solve for q (q_0 is 1.0)
            // (Dense LU solve; the try/catch guards a singular Padé table. As in §1,
            //  a non-throwing solver returning non-finite values is NOT detected.)
            Vector<double> qSol;
            try
            {
                qSol = mat.Solve(rhs);
            }
            catch
            {
                // Fallback to polynomial if Pade table is singular
                return poly.ToRational();
            }

            var qCoeffsMonomial = new double[degreeDen + 1];
            qCoeffsMonomial[0] = 1.0;
            for(var i=0; i < degreeDen; i++) qCoeffsMonomial[i+1] = qSol[i];

            // 3. Compute Numerator P
            //    p_k = sum_{j=0}^k c_{k-j} * q_j
            // (Classical convolution; exact definition of the numerator.)
            var pCoeffsMonomial = new double[degreeNum + 1];
            for (var k = 0; k <= degreeNum; k++)
            {
                var sum = 0.0;
                for (var j = 0; j <= k; j++)
                {
                    if (j <= degreeDen)
                        sum += c[k - j] * qCoeffsMonomial[j];
                }
                pCoeffsMonomial[k] = sum;
            }

            // 4. Convert Monomials (centered at t0) to Bernstein
            //    The coefficients computed are for P(u) where u = t - t0.
            //    We need to reconstruct the polynomial in global t.
            //    P(t) = sum p_k * (t - t0)^k
            
            var P = ConstructFromCenteredMonomial(pCoeffsMonomial, t0, degreeNum);
            var Q = ConstructFromCenteredMonomial(qCoeffsMonomial, t0, degreeDen);

            return new RationalBernsteinPolynomial(P, Q).Simplify();
        }

        // =========================================================================================
        // §3. CHEBYSHEV-SIDE HELPERS
        // =========================================================================================

        // Helper: Get coefficient with boundary check
        /// <summary>
        /// Boundary-checked Chebyshev-coefficient accessor: returns the coefficient at
        /// <paramref name="index"/> when it lies inside the truncated series and 0
        /// otherwise. The zero extension is what makes the product formula of §1
        /// well-defined on the truncated n-term series (coefficients beyond n−1 -
        /// including everything past the DCT's Nyquist-like limit - are treated as
        /// absent).
        /// </summary>
        private static double GetCoeff(double[] coeffs, int index)
        {
            return (index >= 0 && index < coeffs.Length) ? coeffs[index] : 0.0;
        }

        // Helper: Compute Chebyshev coefficients via DCT type sampling
        /// <summary>
        /// Computes the Chebyshev-series coefficients of g(x) = f((x+1)/2) on
        /// [-1, 1] by DCT-II interpolation at the n Chebyshev-Gauss nodes
        /// x_k = cos(pi (k + 1/2) / n) (the roots of T_n).
        /// </summary>
        /// <param name="func">Target function on [0, 1] (mapped internally).</param>
        /// <param name="n">Series length / node count.</param>
        /// <returns>The TRUE-convention coefficient array: f ~ sum_k c_k T_k with c_0
        /// the actual T_0 coefficient (the raw DCT value halved - see the convention
        /// deliberation preserved below and the reference document §4).</returns>
        /// <remarks>
        /// EXACTNESS: the resulting degree-(n−1) Chebyshev polynomial INTERPOLATES f
        /// at all n nodes; for f resolved by n nodes (coefficients decaying rapidly
        /// before index n) it is the near-minimax Chebyshev truncation. Coefficients
        /// beyond n−1 are aliased by the DCT and never computed - the Padé equations
        /// of §1 see them as zero (GetCoeff), which is why
        /// n &gt; M + 2N is required there.
        /// COST: direct O(n^2) evaluation of the DCT-II sum (no FFT) - appropriate
        /// for the default n = 64.
        /// </remarks>
        private static double[] ComputeChebyshevCoefficients(Func<double, double> func, int n)
        {
            var c = new double[n];
            
            // Sampling at Chebyshev nodes: x_k = cos(pi * (k + 0.5) / n)
            // Note: func takes t in [0,1], nodes are in [-1,1].
            // (x_k descends from ~+1 to ~-1 as k grows; t = (x+1)/2 maps them into
            //  (0, 1) with the same orientation convention as the final conversion
            //  x = 2t - 1 in §1 step 6.)
            var fVals = new double[n];
            for (var k = 0; k < n; k++)
            {
                var x = Math.Cos(Math.PI * (k + 0.5) / n);
                var t = 0.5 * (x + 1.0); // Map [-1,1] to [0,1]
                fVals[k] = func(t);
            }

            // Discrete Cosine Transform (Type II)
            // c_j = (2/n) * sum_k f(x_k) * cos(pi * j * (k + 0.5) / n)
            // - the standard interpolation-coefficient formula: the polynomial
            //   c_0/2 + sum_{j>=1} c_j T_j matches f at ALL n nodes.
            for (var j = 0; j < n; j++)
            {
                var sum = 0.0;
                for (var k = 0; k < n; k++)
                {
                    sum += fVals[k] * Math.Cos(Math.PI * j * (k + 0.5) / n);
                }
                c[j] = sum * 2.0 / n;
            }
            // c[0] is typically 1/N sum, but DCT formula usually requires correction for a0
            // Standard definition: a_j = (2/N) sum... but a_0 = (1/N) sum...
            // The loop above gives (2/N). So divide c[0] by 2? 
            // Actually, for T_0, the weight is 1, for T_k it's 2 in orthogonality relation?
            // Standard convention: f(x) = c0/2 + sum_{k=1} ck Tk(x).
            // This implementation assumes the array 'c' will be used with that convention,
            // or we simply halve c[0] here to standardize to f(x) = sum_{k=0} c'k Tk(x).
            // Let's halve c[0] so c represents exact coefficients of T_k.
            // (Since T_0(x)=1, its coeff is usually handled specially in formulas).
            
            // However, the Pade logic uses `GetCoeff`. If we define f = sum c_k T_k, 
            // then c[0] must be the coefficient of T_0.
            // The orthogonality sum gives 2/N for non-zero, but need to check 0.
            // sum(cos(0)) = N. Formula gives N * 2/N = 2. So we must divide c[0] by 2 if we want the actual projection.
            c[0] *= 0.5;

            // [ANALYSIS NOTE - CONVENTION] The halving above converts the RAW DCT
            // array (raw c_0 = 2 * true T_0 coefficient; series written
            // f = c_0/2 + sum_{k>=1} c_k T_k) into the TRUE array (f = sum c_k T_k).
            // The deliberation preserved above arrives at the TRUE convention - but
            // the Padé product algebra of §1 (steps 2 and 4) is exact only under the
            // RAW convention. Under the TRUE convention actually delivered here, the
            // denominator equations miss the 0.5*a_0*b_k terms and the k = 0
            // numerator row overcounts by 0.5*sum_{j>=1} a_j*q_j. See the reference
            // document §4 for the full analysis, a worked example, and the minimal
            // fix (drop the halving AND halve the k = 0 numerator term).

            return c;
        }

        // =========================================================================================
        // §4. TAYLOR-SIDE HELPER
        // =========================================================================================

        // Helper: Construct Bernstein polynomial from centered monomial coefficients: sum a_i (t - t0)^i
        /// <summary>
        /// Rebuilds a polynomial given in CENTERED monomial form
        /// P(t) = sum_i coeffs[i] * (t - t0)^i as an exact Bernstein polynomial of the
        /// requested degree on [0, 1].
        /// </summary>
        /// <param name="coeffs">Centered monomial coefficients (ascending powers).</param>
        /// <param name="t0">Expansion center.</param>
        /// <param name="degree">Target Bernstein degree (the result is padded or
        /// reduced to exactly this degree).</param>
        /// <remarks>
        /// MECHANISM: forms X = t - t0 in Bernstein form (the identity map minus the
        /// constant), then accumulates sum coeffs[i] * X^i by exact Bernstein products
        /// (power accumulation - Horner-like in the polynomial X). Coefficients below
        /// the absolute threshold 1e-18 are skipped (the power is still advanced for
        /// the next term). The final RaiseDegree is an EXACT degree elevation; the
        /// ReduceDegree branch is an APPROXIMATE degree reduction that by construction
        /// should never trigger (degree of the accumulated sum ≤ coeffs.Length − 1 =
        /// the requested degree) - it exists only as a defensive normalization.
        /// </remarks>
        private static BernsteinPolynomial ConstructFromCenteredMonomial(double[] coeffs, double t0, int degree)
        {
            // Result accumulator
            var result = BernsteinPolynomial.Constant(0.0);
            
            // Create polynomial X = (t - t0)
            // t in Bernstein is Linear(0, 1)
            // (Identity map t in Bernstein form; X = t - t0 follows by constant
            //  subtraction - an exact degree-1 Bernstein operation.)
            var T = BernsteinPolynomial.Linear(1, 0.0, 1.0);
            var X = T.Subtract(t0);

            // Running power X^i (exact Bernstein products; degree grows by 1 per step).
            var powerX = BernsteinPolynomial.Constant(1.0);

            for (var i = 0; i < coeffs.Length; i++)
            {
                // Skip negligible coefficients (absolute threshold; scale-dependent).
                if (Math.Abs(coeffs[i]) > 1e-18)
                {
                    result = result.Add(powerX.Times(coeffs[i]));
                }
                
                // Prepare next power if needed
                // (Outside the coefficient check, so skipping a term does not corrupt
                //  the powers.)
                if (i < coeffs.Length - 1)
                {
                    powerX = powerX.Times(X);
                    // Optional: keep degree manageable during intermediate multiplications
                    // if (powerX.Degree > degree) powerX = powerX.ReduceDegree(degree);
                }
            }

            // Ensure the result is exactly the requested degree (pad or reduce)
            // (RaiseDegree: exact elevation. ReduceDegree: approximate reduction -
            //  defensive only, see the remarks.)
            if (result.Degree < degree) result = result.RaiseDegree(degree);
            else if (result.Degree > degree) result = result.ReduceDegree(degree);

            return result;
        }
    }
}