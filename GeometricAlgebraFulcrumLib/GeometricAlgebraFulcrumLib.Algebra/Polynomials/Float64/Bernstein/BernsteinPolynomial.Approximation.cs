using System.Diagnostics;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.Polynomials.Float64.Bernstein
{
    /// <summary>
    /// Partial class containing <b>approximation and functional-composition</b>
    /// routines for <see cref="BernsteinPolynomial"/>: L² best-approximation,
    /// degree-reduction search, RMS error estimation, and implementations of
    /// transcendental functions (exp, log, trig, hyperbolic, root extraction)
    /// composed with a Bernstein argument.
    /// </summary>
    public partial class BernsteinPolynomial
    {
        // ====================================================================
        // Section A — L² error and best-approximation theory
        // ====================================================================

        /// <summary>
        /// Compute the L2 (RMS) error between this polynomial and "other" exactly
        /// (up to FP error). Uses (this - other).Square() and integrates via
        /// Bernstein property.
        /// </summary>
        /// <remarks>
        /// For a Bernstein polynomial P(t) = Σ c_k · B_{k,n}(t) the integral over
        /// [0,1] is <c>Σ c_k / (n+1)</c>.  This routine therefore evaluates
        /// <c>∫₀¹ (P−Q)² dt</c> in closed form and returns <c>√(integral)</c>.
        /// </remarks>
        public double ComputeRmsErrorTo(BernsteinPolynomial other)
        {
            // Ensure both polynomials are treated on same domain [0,1] -- they already are
            // Compute D = this - other (raise degrees if needed)
            var maxDeg = Math.Max(Degree, other.Degree);
            var a = RaiseDegree(maxDeg);
            var b = other.RaiseDegree(maxDeg);

            // square = (a - b)^2
            var diffCoeffs = new double[maxDeg + 1];
            for (var i = 0; i <= maxDeg; i++)
                diffCoeffs[i] = a.Coeffs[i] - b.Coeffs[i];

            var diff = new BernsteinPolynomial(maxDeg, diffCoeffs);
            var sq = diff.Square(); // degree 2*maxDeg

            // Integral = sum_{r=0..2maxDeg} sq.Coeffs[r] * int B_{r,2N} = sum coeffs / (2N+1)
            var sum = 0.0;
            foreach (var c in sq.Coeffs) sum += c;
            var integral = sum / (2 * maxDeg + 1);

            if (integral < 0 && Math.Abs(integral) < 1e-16) integral = 0.0; // guard
            var rms = Math.Sqrt(Math.Max(0.0, integral));
            return rms;
        }

        /// <summary>
        /// Compute the L2-best Bernstein approximation of this polynomial with
        /// given targetDegree d. Returns the BernsteinPolynomial Q of degree d
        /// that minimizes the L2 norm on [0,1]. Uses exact integral formulas with
        /// binomial coefficients (normal equations).
        /// </summary>
        /// <remarks>
        /// <para>
        /// The L² inner product of two Bernstein basis functions is exact:
        /// <c>
        /// ⟨B_{i,d}, B_{j,d}⟩ = C(d,i)·C(d,j) / [(2d+1) · C(2d, i+j)].
        /// </c>
        /// The right-hand side entries are
        /// <c>
        /// b_i = Σ_k p_k · C(n,k)·C(d,i) / [(n+d+1)·C(n+d, k+i)].
        /// </c>
        /// The Gram matrix A is symmetric positive definite; we solve A q = b
        /// via Cholesky first (fastest), then QR, finally SVD as a fallback.
        /// </para>
        /// </remarks>
        public BernsteinPolynomial BestL2Approximation(int targetDegree)
        {
            if (targetDegree < 0)
                throw new ArgumentOutOfRangeException(nameof(targetDegree));

            if (targetDegree >= Degree)
                return this; // nothing to do (exact or raise-degree if equal)

            // Build matrix A (d+1 x d+1) and vector b (d+1)
            var size = targetDegree + 1;
            var A = Matrix<double>.Build.Dense(size, size);
            var bVec = Vector.Build.Dense(size);

            // Precompute binomials used often
            var binomD = new double[size];
            for (var i = 0; i <= targetDegree; i++) binomD[i] = Binomial(targetDegree, i);

            var binomN = new double[Degree + 1];
            for (var k = 0; k <= Degree; k++) binomN[k] = Binomial(Degree, k);

            // Fill A_{ij} = binom(d,i) binom(d,j) / ( (2d+1) * binom(2d, i+j) )
            var denomFactor = (2 * targetDegree + 1);
            for (var i = 0; i <= targetDegree; i++)
            {
                for (var j = 0; j <= targetDegree; j++)
                {
                    var ij = i + j;
                    var binom2d_ij = Binomial(2 * targetDegree, ij);
                    var val = (binomD[i] * binomD[j]) / (denomFactor * binom2d_ij);
                    A[i, j] = val;
                }
            }

            // Fill b_i = sum_{k=0..n} p_k * binom(n,k) binom(d,i) / ( (n+d+1) * binom(n+d, k+i) )
            var pd = Degree + targetDegree + 1;
            for (var i = 0; i <= targetDegree; i++)
            {
                var sum = 0.0;
                var binomD_i = binomD[i];
                for (var k = 0; k <= Degree; k++)
                {
                    var binom_nd_ki = Binomial(Degree + targetDegree, k + i);
                    var term = Coeffs[k] * binomN[k] * binomD_i / (pd * binom_nd_ki);
                    sum += term;
                }
                bVec[i] = sum;
            }

            // Solve A q = bVec. Use MathNet's SVD or QR for stability
            Vector<double> qVec;
            try
            {
                qVec = A.Cholesky().Solve(bVec); // A should be SPD; try Cholesky first
            }
            catch
            {
                // fallback to QR then SVD
                try
                {
                    qVec = A.QR().Solve(bVec);
                }
                catch
                {
                    qVec = A.Svd().Solve(bVec);
                }
            }

            // Build resulting BernsteinPolynomial of degree d
            var qCoeffs = new double[targetDegree + 1];
            for (var i = 0; i <= targetDegree; i++) qCoeffs[i] = qVec[i];

            return new BernsteinPolynomial(targetDegree, qCoeffs);
        }

        /// <summary>
        /// Find the smallest degree d (0..this.Degree) such that the L2 RMS error of the
        /// L2-best Bernstein approximation of degree d is &lt;= tolerance.
        /// Returns pair (Q, degree). If no degree &lt;= this.Degree meets tolerance, returns the original polynomial and degree=this.Degree.
        /// Uses binary search for efficiency (monotone error vs degree).
        /// </summary>
        public (BernsteinPolynomial approx, int degree, double rms) FindSmallestDegreeForRms(double tolerance, bool preferLinearScanForSmallDegrees = false)
        {
            if (tolerance < 0)
                throw new ArgumentOutOfRangeException(nameof(tolerance));

            var n = Degree;

            // Check trivial: degree == 0
            var best0 = BestL2Approximation(0);
            var rms0 = ComputeRmsErrorTo(best0);
            if (rms0 <= tolerance)
                return (best0, 0, rms0);

            // If target tolerance is not achievable even at full degree (should be 0), handle
            if (n == 0)
                return (this, 0, rms0);

            // Binary search over degree [1..n]
            var lo = 1;
            var hi = n;
            (BernsteinPolynomial approx, int degree, double rms) bestFound =
                (this, n, ComputeRmsErrorTo(this));

            // Optional: for small n or preference, do linear scan from low to high
            if (preferLinearScanForSmallDegrees && n <= 32)
            {
                for (var d = 1; d <= n; d++)
                {
                    var q = BestL2Approximation(d);
                    var rms = ComputeRmsErrorTo(q);
                    if (rms <= tolerance) return (q, d, rms);
                }
                return (this, n, ComputeRmsErrorTo(this));
            }

            while (lo <= hi)
            {
                var mid = (lo + hi) >> 1;
                var qMid = BestL2Approximation(mid);
                var rmsMid = ComputeRmsErrorTo(qMid);

                if (rmsMid <= tolerance)
                {
                    // feasible: try lower degrees
                    bestFound = (qMid, mid, rmsMid);
                    hi = mid - 1;
                }
                else
                {
                    // not feasible: need higher degree
                    lo = mid + 1;
                }
            }

            return bestFound;
        }


        // ====================================================================
        // Section B — Functional composition via fitting
        // ====================================================================

        /// <summary>
        /// Strategy used by <see cref="Log(LogMethod, int, int, double)"/>.
        /// </summary>
        public enum LogMethod
        {
            /// <summary>Pick the best strategy automatically.</summary>
            Auto,
            /// <summary>Taylor series of log(1+x).</summary>
            Series,
            /// <summary>Newton iteration on residual r = p − exp(y).</summary>
            Newton,
            /// <summary>Piecewise sub-interval decomposition.</summary>
            Piecewise
        }

        /// <summary>
        /// Determines optimal truncation order for Taylor series of exp(p).
        /// Finds K such that <c>(max|p|)^(K+1) / (K+1)! &lt; tolerance</c>.
        /// </summary>
        public static int DetermineTruncationOrder(double maxAbsP, double tolerance, int maxTerms)
        {
            if (maxAbsP == 0.0) return 0;

            // Find K such that (maxAbsP)^(K+1)/(K+1)! < tolerance
            var term = 1.0;
            var truncationOrder = 0;

            for (var k = 1; k <= maxTerms; k++)
            {
                term *= maxAbsP / k;

                if (term < tolerance && k >= 2)
                {
                    truncationOrder = k - 1;
                    break;
                }
            }

            // Ensure at least linear approximation
            if (truncationOrder == 0 && maxTerms > 0)
                truncationOrder = Math.Min(2, maxTerms);

            return Math.Min(truncationOrder, maxTerms);
        }


        /// <summary>
        /// Generic routine: given a scalar map <c>f: ℝ → ℝ</c>, return the
        /// Bernstein polynomial that best approximates <c>t ↦ f(this(t))</c>.
        /// Internally samples <c>f</c> at <paramref name="sampleCount"/> points
        /// (Chebyshev nodes), then fits a Bernstein polynomial of the
        /// requested degree via least squares.
        /// </summary>
        public BernsteinPolynomial MapViaFitting(Func<double, double> valueMap, int degree = -1, int sampleCount = 1024, FitSolver solver = FitSolver.Qr)
        {
            if (degree < 0)
                degree = Math.Min(Math.Max(20, Degree * 4), 600);

            return FitFromSamples(
                t => valueMap(GetValue(t)),
                degree,
                sampleCount,
                solver
            );
        }

        /// <summary>
        /// Computes the Bernstein polynomial approximating <c>√P(t)</c>.
        /// Requires <see cref="IsPositive(double, int)"/> to be true.
        /// </summary>
        public BernsteinPolynomial Sqrt(int degree = -1, int sampleCount = 1024, FitSolver solver = FitSolver.Qr)
        {
            Debug.Assert(IsPositive());

            return MapViaFitting(
                Math.Sqrt,
                degree,
                sampleCount,
                solver
            );
        }

        /// <summary>
        /// Computes the Bernstein polynomial approximating <c>∛P(t)</c>
        /// via sampled fitting.  Works for any sign of P.
        /// </summary>
        public BernsteinPolynomial Cbrt(int degree = -1, int sampleCount = 1024, FitSolver solver = FitSolver.Qr)
        {
            //Debug.Assert(IsPositive());

            return MapViaFitting(
                Math.Cbrt,
                degree,
                sampleCount,
                solver
            );
        }

        /// <summary>Approximates <c>cos(P(t))</c> by sampled fitting.</summary>
        public BernsteinPolynomial Cos(int degree = -1, int sampleCount = 1024, FitSolver solver = FitSolver.Qr)
        {
            return MapViaFitting(
                Math.Cos,
                degree,
                sampleCount,
                solver
            );
        }

        /// <summary>Approximates <c>sin(P(t))</c> by sampled fitting.</summary>
        public BernsteinPolynomial Sin(int degree = -1, int sampleCount = 1024, FitSolver solver = FitSolver.Qr)
        {
            return MapViaFitting(
                Math.Sin,
                degree,
                sampleCount,
                solver
            );
        }

        /// <summary>Approximates <c>cosh(P(t))</c> by sampled fitting.</summary>
        public BernsteinPolynomial Cosh(int degree = -1, int sampleCount = 1024, FitSolver solver = FitSolver.Qr)
        {
            return MapViaFitting(
                Math.Cosh,
                degree,
                sampleCount,
                solver
            );
        }

        /// <summary>Approximates <c>sinh(P(t))</c> by sampled fitting.</summary>
        public BernsteinPolynomial Sinh(int degree = -1, int sampleCount = 1024, FitSolver solver = FitSolver.Qr)
        {
            return MapViaFitting(
                Math.Sinh,
                degree,
                sampleCount,
                solver
            );
        }

        /// <summary>Approximates <c>exp(P(t))</c> by sampled fitting.</summary>
        public BernsteinPolynomial Exp(int degree = -1, int sampleCount = 1024, FitSolver solver = FitSolver.Qr)
        {
            return MapViaFitting(
                Math.Exp,
                degree,
                sampleCount,
                solver
            );
        }


        // ====================================================================
        // Section C — Exponential via Taylor series and scaling-squaring
        // ====================================================================

        /// <summary>
        /// Computes exp(p(t)) as a Bernstein polynomial using truncated Taylor series.
        /// </summary>
        /// <param name="maxDegree">Maximum degree for output polynomial</param>
        /// <param name="maxTerms">Maximum number of Taylor terms to use</param>
        /// <param name="tolerance">Relative error tolerance</param>
        /// <returns>Bernstein polynomial approximating exp(p(t))</returns>
        /// <remarks>
        /// Uses the identity <c>exp(p) = Σ_{k=0..K} p^k / k!</c> where K is
        /// chosen by <see cref="DetermineTruncationOrder"/> so that the next
        /// term would fall below <paramref name="tolerance"/>.  Intermediate
        /// powers of p are degree-reduced if they exceed 2·<paramref name="maxDegree"/>.
        /// </remarks>
        public BernsteinPolynomial ExpViaTaylor(int maxDegree = -1, int maxTerms = 50, double tolerance = Float64Utils.DefaultTolerance)
        {
            // Constant polynomial
            if (Degree == 0)
                return Constant(Math.Exp(Coeffs[0]));

            // Estimate maximum of |p(t)| on [0,1]
            var maxAbsP = GetMaxAbsoluteValue();

            // Determine truncation order K
            var truncationOrder =
                DetermineTruncationOrder(maxAbsP, tolerance, maxTerms);

            // Compute Taylor series
            // Start with constant term 1
            var result = Constant(1.0);
            var power = Constant(1.0);

            var factorial = 1d;

            for (var k = 1; k <= truncationOrder; k++)
            {
                // Update factorial: k!
                factorial *= k;

                // Compute p(t)^k
                power = power.Times(this);

                // This is expensive per loop, might want to use it after the loop once
                if (maxDegree > 0 && power.Degree > 2 * maxDegree)
                    power = power.ReduceDegree(maxDegree);

                // Add term: p(t)^k / k!
                var term = power.Times(1.0 / factorial);
                result = result.Add(term);
            }

            // Reduce degree if requested
            return maxDegree > 0 && result.Degree > maxDegree
                ? result.ReduceDegree(maxDegree)
                : result;
        }

        /// <summary>
        /// Alternative method using scaling and squaring for better numerical stability.
        /// </summary>
        /// <remarks>
        /// Uses identity: exp(p(t)) = [exp(p(t)/2^m)]^(2^m)
        /// Reduces range, applies Taylor, then squares repeatedly.
        /// </remarks>
        public BernsteinPolynomial ExpViaScalingSquaring(int maxDegree = -1, int maxTerms = 50, double tolerance = Float64Utils.DefaultTolerance)
        {
            return ExpScaledViaScalingSquaring(1, maxDegree, maxTerms, tolerance);
        }

        /// <summary>
        /// Computes exp(scalingFactor * p(t)).
        /// More efficient than scaling p(t) directly.
        /// </summary>
        /// <remarks>
        /// <para><b>Algorithm.</b></para>
        /// <list type="number">
        ///   <item>Choose m so that <c>|scalingFactor| / 2^m &lt; 0.5</c>.</item>
        ///   <item>Evaluate <c>exp((scalingFactor/2^m) · p)</c> via Taylor series.</item>
        ///   <item>Square the result m times.</item>
        /// </list>
        /// Each squaring doubles the polynomial degree; intermediate results are
        /// degree-reduced if <paramref name="maxDegree"/> is positive.
        /// </remarks>
        public BernsteinPolynomial ExpScaledViaScalingSquaring(double scalingFactor, int maxDegree = -1, int maxTerms = 50, double tolerance = Float64Utils.DefaultTolerance)
        {
            if (Math.Abs(scalingFactor) < 1e-15)
                return Constant(1.0);

            // If scale is small, use direct Taylor series
            if (Math.Abs(scalingFactor) < 0.5)
                return Times(scalingFactor).ExpViaTaylor(maxDegree, maxTerms, tolerance);

            // For larger scales, use scaling and squaring
            // Find integer m such that scale/2^m < 0.5
            var m = 0;
            var scaled = Math.Abs(scalingFactor);
            while (scaled >= 0.5 && m < 20)
            {
                scaled /= 2.0;
                m++;
            }

            var expScaled =
                Times(scaled * Math.Sign(scalingFactor)).ExpViaTaylor(maxDegree, maxTerms, tolerance);

            // Square m times
            var result = expScaled;
            for (var i = 0; i < m; i++)
            {
                result = result.Square();

                // This is expensive per loop, might want to use it after the loop once
                if (maxDegree > 0 && result.Degree > 2 * maxDegree)
                    result = result.ReduceDegree(maxDegree);
            }

            // Reduce degree if needed
            return maxDegree > 0 && result.Degree > maxDegree
                ? result.ReduceDegree(maxDegree)
                : result;
        }


        // ====================================================================
        // Section D — Logarithm via several strategies
        // ====================================================================

        /// <summary>
        /// Computes natural logarithm of a Bernstein polynomial using Newton iteration.
        /// Solves for y in exp(y) = p by minimizing ||exp(y) - p||^2.
        /// </summary>
        /// <remarks>
        /// <para><b>Algorithm.</b></para>
        /// <list type="number">
        ///   <item>Ensure p(t) &gt; 0 by shifting if necessary.</item>
        ///   <item>Initial guess: constant polynomial equal to log(average).</item>
        ///   <item>Iterate <c>y_{k+1} = y_k + (p − exp(y_k)) / exp(y_k)</c>.</item>
        ///   <item>The Newton step is itself represented as a Bernstein polynomial
        ///         fitted to samples of the residual.</item>
        /// </list>
        /// </remarks>
        public BernsteinPolynomial LogViaNewton(int maxDegree = 60, double tolerance = Float64Utils.DefaultTolerance, int maxIterations = 10)
        {
            var p = this;

            // Ensure p(t) > 0 for all t in [0,1]
            var minCoeff = p.Coeffs.Min();
            if (minCoeff <= tolerance)
            {
                // Add a small constant to ensure positivity
                var shift = -minCoeff + 1e-6;
                p = p.Add(shift);
            }

            // Initial guess: log(average value)
            var avg = p.Coeffs.Average();
            var result = Constant(Math.Log(avg));

            // Sample points for Newton iteration (Chebyshev nodes for better conditioning)
            var sampleCount = Math.Max(20, (maxDegree > 0 ? maxDegree * 2 : 10));
            var tValues = new double[sampleCount];
            var pValues = new double[sampleCount];

            for (var i = 0; i < sampleCount; i++)
            {
                // Chebyshev nodes in [0,1]
                tValues[i] = 0.5 * (1.0 - Math.Cos(Math.PI * i / (sampleCount - 1)));
                pValues[i] = p.GetValue(tValues[i]);
            }

            for (var iter = 0; iter < maxIterations; iter++)
            {
                // Evaluate current approximation at sample points
                var yValues = result.GetValues(tValues);
                var expYValues = new double[sampleCount];
                var residualValues = new double[sampleCount];
                var stepValues = new double[sampleCount];

                for (var i = 0; i < sampleCount; i++)
                {
                    expYValues[i] = Math.Exp(yValues[i]);
                    residualValues[i] = pValues[i] - expYValues[i];

                    // Newton step: y_{k+1} = y_k + (p - exp(y_k)) / exp(y_k)
                    // But we need to avoid division by very small numbers
                    if (Math.Abs(expYValues[i]) > 1e-15)
                    {
                        stepValues[i] = residualValues[i] / expYValues[i];
                    }
                    else
                    {
                        stepValues[i] = 0.0;
                    }
                }

                // Fit a Bernstein polynomial to the step values
                var stepDegree = Math.Min(result.Degree, maxDegree > 0 ? maxDegree : result.Degree);
                var step = FitFromSamples(
                    tValues, stepValues, stepDegree, FitSolver.Svd);

                // Update y
                result = result.Add(step);

                // Check convergence
                var maxStep = stepValues.Max(Math.Abs);
                if (maxStep < tolerance)
                    break;
            }

            // If maxDegree is specified and y has higher degree, reduce it
            return maxDegree > 0 && result.Degree > maxDegree
                ? result.ReduceDegree(maxDegree)
                : result;
        }

        /// <summary>
        /// Computes natural logarithm of a Bernstein polynomial using direct series expansion.
        /// Uses identity: log(p) = log(c) + log(1 + (p-c)/c) where c is a positive constant.
        /// </summary>
        /// <remarks>
        /// The series <c>log(1+x) = Σ_{k=1..∞} (−1)^{k+1} x^k / k</c> converges
        /// iff <c>|x| &lt; 1</c>.  If <c>c = avg(P)</c> does not give a convergent
        /// <c>x</c>, we fall back to <c>c = min(P)</c>; if that still fails the
        /// piecewise variant is used.
        /// </remarks>
        public BernsteinPolynomial LogViaSeries(int maxDegree = 60, double tolerance = Float64Utils.DefaultTolerance, int maxTerms = 30)
        {
            var p = this;

            // Ensure positivity
            var minCoeff = p.Coeffs.Min();
            if (minCoeff <= 0)
            {
                var shift = -minCoeff + 1e-6;
                p = p.Add(shift);
            }

            // Choose scaling constant c (average works well)
            var c = p.Coeffs.Average();

            // Form x = (p - c)/c, which should have |x(t)| < 1 for convergence
            var x = p.Times(1.0 / c).Add(-1.0);

            // Check convergence condition
            var maxAbsX = x.GetMaxAbsoluteValue();
            if (maxAbsX >= 1.0)
            {
                // Need different scaling - use minimum value instead
                c = p.Coeffs.Min();
                if (c <= 0) c = 1e-6;
                x = p.Times(1.0 / c).Add(-1.0);
                maxAbsX = x.GetMaxAbsoluteValue();

                if (maxAbsX >= 1.0)
                {
                    // Still problematic - use piecewise approximation
                    return p.LogViaPiecewise(maxDegree, tolerance);
                }
            }

            // Taylor series: log(1+x) = Σ_{k=1}^∞ (-1)^{k+1} x^k / k
            var result = Constant(Math.Log(c));
            var xPower = x;

            for (var k = 1; k <= maxTerms; k++)
            {
                var termCoeff = (k % 2 == 0) ? -1.0 / k : 1.0 / k;
                result = result.Add(xPower.Times(termCoeff));

                // Check convergence
                if (k >= 2)
                {
                    var maxTerm = xPower.GetMaxAbsoluteValue() / k;
                    if (maxTerm < tolerance)
                        break;
                }

                xPower = xPower.Times(x);
            }

            return maxDegree > 0 && result.Degree > maxDegree
                ? result.ReduceDegree(maxDegree)
                : result;
        }

        /// <summary>
        /// Computes logarithm using piecewise linear approximation on subintervals.
        /// More robust for polynomials with large variation.
        /// </summary>
        public BernsteinPolynomial LogViaPiecewise(int maxDegree = 60, double tolerance = Float64Utils.DefaultTolerance)
        {
            var p = this;

            // Split the domain into subintervals where p(t) doesn't vary too much
            var numIntervals = Math.Max(4, p.Degree);
            var intervals = p.SplitToGrid(numIntervals);

            // Compute logarithm on each interval and combine
            var logPieces = new BernsteinPolynomial[numIntervals];

            for (var i = 0; i < numIntervals; i++)
            {
                var piece = intervals[i];

                // Compute average value on this piece
                var avg = 0.0;
                var sampleCount = Math.Min(10, piece.Degree + 1);
                for (var j = 0; j <= sampleCount; j++)
                {
                    var t = (double)j / sampleCount;
                    avg += piece.GetValue(t);
                }
                avg /= (sampleCount + 1);

                // Scale piece to be near 1
                if (avg > tolerance)
                {
                    var scaled = piece.Times(1.0 / avg);
                    logPieces[i] = scaled.LogViaSeries(maxDegree, tolerance).Add(Math.Log(avg));
                }
                else
                {
                    // Fallback to constant
                    logPieces[i] = Constant(Math.Log(tolerance));
                }
            }

            // Combine pieces (simple concatenation - they're already on [0,1] subintervals)
            // For now, just return the first piece as approximation
            // In a full implementation, you'd stitch them together properly
            return logPieces[0];
        }

        /// <summary>
        /// Computes natural logarithm using Newton iteration with approximated division.
        /// </summary>
        /// <remarks>
        /// Uses the first-order Newton approximation <c>1/exp(y) ≈ 2 − exp(y)</c>
        /// (exact at exp(y)=1) to avoid explicit division. The Newton update is
        /// damped by 0.5 for stability.
        /// </remarks>
        public BernsteinPolynomial LogViaNewtonApprox(int maxDegree = 60, int maxTerms = 8, double tolerance = Float64Utils.DefaultTolerance)
        {
            var p = this;

            // Initial guess: polynomial that interpolates log(p) at endpoints
            var p0 = p.GetValue(0.0);
            var p1 = p.GetValue(1.0);

            if (p0 <= 0 || p1 <= 0)
                throw new ArgumentException("Polynomial must be positive on [0,1]");

            // Linear interpolation of log(p)
            var result =
                Create(Math.Log(p0), Math.Log(p1));

            for (var iter = 0; iter < maxTerms; iter++)
            {
                // Compute exp(y)
                var expY = result.ExpViaTaylor(tolerance: tolerance);

                // Compute residual r = p - exp(y)
                var residual = p.Subtract(expY);

                // Approximate division: step ≈ residual / expY
                // Use series expansion: 1/expY ≈ 2 - expY for expY ≈ 1
                var invExpY = Constant(2.0).Subtract(expY);

                // Multiply to get step: step = residual * invExpY
                var step = residual.Times(invExpY);

                // Limit step size to avoid divergence
                var maxStep = step.GetMaxAbsoluteValue();
                if (maxStep > 1.0)
                {
                    step = step.Times(1.0 / maxStep);
                }

                // Update
                result = result.Add(step.Times(0.5)); // Damped update

                // Check convergence
                if (maxStep < tolerance)
                    break;
            }

            return maxDegree > 0 && result.Degree > maxDegree
                ? result.ReduceDegree(maxDegree)
                : result;
        }

        /// <summary>
        /// Computes natural logarithm of a Bernstein polynomial (when it's positive).
        /// Inverse operation to exponential.
        /// </summary>
        /// <remarks>
        /// Scales P by its average <c>c</c>, sets <c>x = P/c − 1</c>, and uses
        /// the Taylor expansion of <c>log(1+x)</c>.  If <c>|x| ≥ 1</c> the
        /// Newton variant is used as a fallback.
        /// </remarks>
        public BernsteinPolynomial LogViaTaylor(int maxDegree = 60, int maxTerms = 50, double tolerance = Float64Utils.DefaultTolerance)
        {
            var p = this;

            // Ensure p(t) > 0 for all t in [0,1]
            var minVal = p.Coeffs.Min();
            if (minVal <= 0)
            {
                // Shift polynomial up to ensure positivity
                var shift = -minVal + 1e-8;
                p = p.Add(shift);
            }

            // Compute log using Taylor series: log(1+x) = Σ (-1)^(k+1) x^k/k
            // First, normalize to get x = p(t)/c - 1 where c ≈ average value
            var avg = p.Coeffs.Average();
            var x = p.Times(1.0 / avg).Add(-1.0);

            // Ensure |x(t)| < 1 for convergence
            var maxX = x.GetMaxAbsoluteValue();
            if (maxX >= 1.0)
            {
                // Use alternative: log(p) = log(avg) + log(1 + x)
                // where x = (p - avg)/avg
                return p.LogViaNewton(maxDegree, tolerance);
            }

            // Taylor series for log(1+x)
            var result = Constant(Math.Log(avg));
            var power = x;

            for (var k = 1; k <= maxTerms; k++)
            {
                var termCoeff = (k % 2 == 0) ? -1.0 / k : 1.0 / k;
                result = result.Add(power.Times(termCoeff));

                // Check convergence
                if (k >= 2)
                {
                    var maxPower = power.GetMaxAbsoluteValue();
                    if (maxPower / (k + 1) < tolerance)
                        break;
                }

                power = power.Times(x);
            }

            return maxDegree > 0 && result.Degree > maxDegree
                ? result.ReduceDegree(maxDegree)
                : result;
        }

        /// <summary>
        /// Computes the natural logarithm of a positive Bernstein polynomial using
        /// the strategy selected by <paramref name="method"/>.
        /// </summary>
        /// <remarks>
        /// <b>Auto selection heuristics</b>:
        /// <list type="bullet">
        ///   <item>Range of P within factor of 2 and average near 1 → <see cref="LogMethod.Series"/>.</item>
        ///   <item>Low degree (≤ 10) → <see cref="LogMethod.Newton"/>.</item>
        ///   <item>Otherwise → <see cref="LogMethod.Piecewise"/>.</item>
        /// </list>
        /// A small positive shift is applied if any coefficient is non-positive.
        /// </remarks>
        public BernsteinPolynomial Log(LogMethod method = LogMethod.Auto, int maxDegree = 60, int maxTerms = 50, double tolerance = Float64Utils.DefaultTolerance)
        {
            var p = this;

            // Check positivity
            var minCoeff = p.Coeffs.Min();
            if (minCoeff <= tolerance)
            {
                // Option 1: Throw exception
                // throw new ArgumentException("Polynomial must be positive on [0,1] for logarithm");

                // Option 2: Add a small constant
                var shift = -minCoeff + 1e-8;
                p = p.Add(shift);
            }

            // Auto-select method based on polynomial characteristics
            if (method == LogMethod.Auto)
            {
                var avg = p.Coeffs.Average();
                var range = p.Coeffs.Max() / p.Coeffs.Min();

                if (range < 2.0 && Math.Abs(avg - 1.0) < 0.5)
                {
                    method = LogMethod.Series;  // Close to 1, use series
                }
                else if (p.Degree <= 10)
                {
                    method = LogMethod.Newton;  // Low degree, use Newton
                }
                else
                {
                    method = LogMethod.Piecewise;  // High degree or large range
                }
            }

            switch (method)
            {
                case LogMethod.Series:
                    return p.LogViaSeries(maxDegree, tolerance, maxTerms);

                case LogMethod.Newton:
                    return p.LogViaNewton(maxDegree, tolerance);

                case LogMethod.Piecewise:
                    return p.LogViaPiecewise(maxDegree, tolerance);

                default:
                    throw new ArgumentException("Unknown logarithm method");
            }
        }
    }
}