using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.Polynomials.Float64.Chebyshev
{
    /// <summary>
    /// Rational Chebyshev polynomial of the first kind: R(x) = P(x) / Q(x) where P and Q are T_n expansions.
    /// Defined on the domain x \in [-1, 1].
    /// Features: Numerical safeguards, SVD-based rational approximation, adaptive integration, and simplification.
    /// </summary>
    public class RationalChebyshevPolynomialT
    {
        // Small machine tolerance used as baseline for relative checks.
        private const double DefaultEpsilon = 1e-14;
        private const double InternalMinDenominator = 1e-16;

        #region Gauss-Legendre Tables
        private static readonly double[] Gauss16Nodes =
        [
            -0.9894009349916499, -0.9445750230732326, -0.8656312023878318,
            -0.7554044083550030, -0.6178762444026438, -0.4580167776572274,
            -0.2816035507792589, -0.0950125098376374,  0.0950125098376374,
             0.2816035507792589,  0.4580167776572274,  0.6178762444026438,
             0.7554044083550030,  0.8656312023878318,  0.9445750230732326,
             0.9894009349916499
        ];

        private static readonly double[] Gauss16Weights =
        [
            0.0271524594117541, 0.0622535239386479, 0.0951585116824928,
            0.1246289712555339, 0.1495959888165767, 0.1691565193950025,
            0.1826034150449236, 0.1894506104550685, 0.1894506104550685,
            0.1826034150449236, 0.1691565193950025, 0.1495959888165767,
            0.1246289712555339, 0.0951585116824928, 0.0622535239386479,
            0.0271524594117541
        ];
        
        private static readonly double[] Gauss32Nodes =
        [
            -0.9972638618494816, -0.9856115115452684, -0.9647622555875064,
            -0.9349060759377397, -0.8963211557660521, -0.8493676137325700,
            -0.7944837959679424, -0.7321821187402897, -0.6630442669302152,
            -0.5877157572407623, -0.5068999089322294, -0.4213512761306353,
            -0.3318686022821277, -0.2392873622521371, -0.1444719615827965,
            -0.0483076656877383,  0.0483076656877383,  0.1444719615827965,
            0.2392873622521371,  0.3318686022821277,  0.4213512761306353,
            0.5068999089322294,  0.5877157572407623,  0.6630442669302152,
            0.7321821187402897,  0.7944837959679424,  0.8493676137325700,
            0.8963211557660521,  0.9349060759377397,  0.9647622555875064,
            0.9856115115452684,  0.9972638618494816
        ];

        private static readonly double[] Gauss32Weights =
        [
            0.0070186100094701, 0.0162743947309057, 0.0253920653092621,
            0.0342738629130214, 0.0428358980222267, 0.0509980592623762,
            0.0586840934785355, 0.0658222227763618, 0.0723457941088485,
            0.0781938957870703, 0.0833119242269467, 0.0876520930044038,
            0.0911738786957639, 0.0938443990808046, 0.0956387200792749,
            0.0965400885147278, 0.0965400885147278, 0.0956387200792749,
            0.0938443990808046, 0.0911738786957639, 0.0876520930044038,
            0.0833119242269467, 0.0781938957870703, 0.0723457941088485,
            0.0658222227763618, 0.0586840934785355, 0.0509980592623762,
            0.0428358980222267, 0.0342738629130214, 0.0253920653092621,
            0.0162743947309057, 0.0070186100094701
        ];

        private static readonly IReadOnlyDictionary<int, (double[] nodes, double[] weights)> GaussLegendreTable
             = new Dictionary<int, (double[], double[])> 
             {
                 { 16, (Gauss16Nodes, Gauss16Weights) },
                 { 32, (Gauss32Nodes, Gauss32Weights) }
             };

        #endregion

        public ChebyshevPolynomialT Numerator { get; private set; }

        public ChebyshevPolynomialT Denominator { get; private set; }

        public RationalChebyshevPolynomialT(ChebyshevPolynomialT num, ChebyshevPolynomialT den, double tolerance = 1e-14)
        {
            if (num == null || den == null) throw new ArgumentNullException();
            Numerator = num.Simplify(tolerance);
            Denominator = den.Simplify(tolerance);
        }

        #region Padé Approximation Factory

        /// <summary>
        /// Creates a Chebyshev Padé Approximant R(x) = P(x)/Q(x) for the given function.
        /// Uses the Clenshaw-Lord algorithm to solve the linear system in Chebyshev space.
        /// </summary>
        /// <param name="func">Function to approximate.</param>
        /// <param name="m">Degree of numerator P.</param>
        /// <param name="n">Degree of denominator Q.</param>
        /// <param name="a">Lower bound of domain.</param>
        /// <param name="b">Upper bound of domain.</param>
        public static RationalChebyshevPolynomialT PadeApproximate(Func<double, double> func, int m, int n, double a = -1.0, double b = 1.0)
        {
            if (func == null) throw new ArgumentNullException(nameof(func));
            if (m < 0 || n < 0) throw new ArgumentException("Degrees must be non-negative.");

            // 1. Map func if domain is not standard [-1, 1]
            var mappedFunc = func;
            var isStandard = Math.Abs(a + 1.0) < 1e-14 && Math.Abs(b - 1.0) < 1e-14;

            if (!isStandard)
            {
                mappedFunc = xCheb =>
                {
                    var t = 0.5 * ((b - a) * xCheb + (b + a));
                    return func(t);
                };
            }

            // 2. Compute high-order Chebyshev expansion of f
            // We need coefficients up to m + 2n to form the matrix reliably.
            var requiredDegree = m + 2 * n;
            var fPoly = ChebyshevPolynomialT.Fit(mappedFunc, requiredDegree);
            var c = fPoly.Coeffs;

            // Helper to get c_k safely
            double GetC(int k) => (k >= 0 && k < c.Length) ? c[k] : 0.0;

            // 3. Solve for Denominator Q coeffs (q_0 ... q_n)
            double[] qCoeffs;
            if (n == 0)
            {
                qCoeffs = [1.0];
            }
            else
            {
                // Solve A * q_rest = RHS for q_1...q_n, assuming q_0 = 1.
                // Condition: [f*Q]_k = 0 for k = m+1 ... m+n
                var matrixA = Matrix<double>.Build.Dense(n, n);
                var vectorB = Vector<double>.Build.Dense(n);

                for (var row = 0; row < n; row++)
                {
                    var k = m + 1 + row; 
                    // Eq: sum_{j=0}^n q_j (c_{|k-j|} + c_{k+j}) = 0
                    // Separate q_0 term: q_0 * (c_k + c_k) = 2 c_k
                    // RHS = -2 * c_k
                    vectorB[row] = -2.0 * GetC(k);

                    for (var col = 0; col < n; col++)
                    {
                        var j = col + 1; // q_j
                        var val = GetC(Math.Abs(k - j)) + GetC(k + j);
                        matrixA[row, col] = val;
                    }
                }

                var qRest = matrixA.Solve(vectorB);
                
                qCoeffs = new double[n + 1];
                qCoeffs[0] = 1.0;
                for (var i = 0; i < n; i++) qCoeffs[i + 1] = qRest[i];
            }

            var polyQ = new ChebyshevPolynomialT(n, qCoeffs);

            // 4. Solve for Numerator P coeffs (p_0 ... p_m)
            // P_k = [f * Q]_k for k = 0 ... m
            var pCoeffs = new double[m + 1];
            for (var k = 0; k <= m; k++)
            {
                var sum = 0.0;
                for (var j = 0; j <= n; j++)
                {
                    sum += qCoeffs[j] * (GetC(Math.Abs(k - j)) + GetC(k + j));
                }
                pCoeffs[k] = 0.5 * sum;
            }

            var polyP = new ChebyshevPolynomialT(m, pCoeffs);

            var result = new RationalChebyshevPolynomialT(polyP, polyQ);

            // 5. If domain was non-standard, we must reparameterize the result back to [a, b].
            // Note: The P and Q we computed are T_k(x') where x' is in [-1,1].
            // To evaluate at t in [a,b], we map t -> x'.
            // The class RationalChebyshevPolynomialT stores coefficients relative to [-1,1].
            // If the user wants an object that "just works" for [a,b], we usually wrap it 
            // or return the specific object.
            // *However*, typically T-polynomial classes assume the domain is [-1,1] for the basis functions T_n(x).
            // If the user intends to evaluate this object, they must pass x in [-1,1].
            // If we want to return a polynomial defined on x in [a,b], we would need a general polynomial class.
            // 
            // Current standard practice for this library structure: 
            // The returned object represents R(x') on [-1,1]. 
            // The caller handles the domain mapping x = (2t - (a+b))/(b-a).
            
            return result;
        }

        #endregion

        #region Basic ops

        public static RationalChebyshevPolynomialT operator -(RationalChebyshevPolynomialT a)
            => new RationalChebyshevPolynomialT(a.Numerator.Scale(-1.0), a.Denominator);

        public static RationalChebyshevPolynomialT operator +(RationalChebyshevPolynomialT a, RationalChebyshevPolynomialT b)
            => a.Add(b);

        public static RationalChebyshevPolynomialT operator -(RationalChebyshevPolynomialT a, RationalChebyshevPolynomialT b)
            => a.Subtract(b);

        public static RationalChebyshevPolynomialT operator *(RationalChebyshevPolynomialT a, RationalChebyshevPolynomialT b)
        {
            var num = a.Numerator * b.Numerator;
            var den = a.Denominator * b.Denominator;
            return new RationalChebyshevPolynomialT(num, den);
        }

        public static RationalChebyshevPolynomialT operator /(RationalChebyshevPolynomialT a, RationalChebyshevPolynomialT b)
        {
            var num = a.Numerator * b.Denominator;
            var den = a.Denominator * b.Numerator;
            return new RationalChebyshevPolynomialT(num, den);
        }

        public RationalChebyshevPolynomialT Add(RationalChebyshevPolynomialT b)
        {
            var ad = Numerator * b.Denominator;
            var bc = b.Numerator * Denominator;
            return new RationalChebyshevPolynomialT(ad + bc, Denominator * b.Denominator);
        }

        public RationalChebyshevPolynomialT Subtract(RationalChebyshevPolynomialT b)
        {
            var ad = Numerator * b.Denominator;
            var bc = b.Numerator * Denominator;
            return new RationalChebyshevPolynomialT(ad - bc, Denominator * b.Denominator);
        }

        public RationalChebyshevPolynomialT Square()
            => new RationalChebyshevPolynomialT(Numerator.Square(), Denominator.Square());

        #endregion

        #region Evaluation, derivative, validity

        public bool IsValid() 
            => Numerator.Coeffs.Length > 0 && 
               Denominator.Coeffs.Length > 0;

        public double EvaluateAt(double x)
        {
            var n = Numerator.EvaluateAt(x);
            var d = Denominator.EvaluateAt(x);
            var relTol = DefaultEpsilon * Math.Max(1.0, Math.Abs(d));
            if (Math.Abs(d) <= relTol)
                throw new DivideByZeroException($"Denominator too small at x={x}");
            return n / d;
        }

        public RationalChebyshevPolynomialT Derivative(bool normalize = true)
        {
            var nPrime = Numerator.Derivative();
            var dPrime = Denominator.Derivative();
            var top = (nPrime * Denominator) - (Numerator * dPrime);
            var bottom = Denominator.Square();

            if (normalize)
            {
                var scale = bottom.Coeffs.Max(Math.Abs);
                if (scale > 0)
                {
                    top = top.Scale(1.0 / scale);
                    bottom = bottom.Scale(1.0 / scale);
                }
            }
            return new RationalChebyshevPolynomialT(top, bottom);
        }

        #endregion

        #region Approximation: SVD Fit

        public ChebyshevPolynomialT ApproximateAsChebyshev(int degree, int samplesMin = 512, bool tryRationalFit = true)
        {
            degree = Math.Max(0, degree);
            var samples = Math.Max(samplesMin, 4 * (degree + 1));
            var m = samples;
            var xNodes = new double[m];
            for (var k = 0; k < m; k++) xNodes[k] = Math.Cos(Math.PI * (k + 0.5) / m);

            var y = new double[m];
            for (var i = 0; i < m; ++i)
            {
                var den = Denominator.EvaluateAt(xNodes[i]);
                var num = Numerator.EvaluateAt(xNodes[i]);
                var absDen = Math.Abs(den);
                if (absDen < InternalMinDenominator)
                    y[i] = num / Math.CopySign(InternalMinDenominator, den != 0.0 ? den : num);
                else
                    y[i] = num / den;
            }

            if (tryRationalFit)
            {
                try
                {
                    // SVD Fit logic (identical to previous version)
                    var degP = degree;
                    var degQ = degree;
                    var M = Matrix<double>.Build.Dense(m, degP + 1 + degQ + 1);

                    for (var i = 0; i < m; i++)
                    {
                        var xi = xNodes[i];
                        var yi = y[i];
                        // T recurrence
                        var t_prev1 = 1.0;
                        if (degP >= 0) M[i, 0] = 1.0;
                        if (degQ >= 0) M[i, degP + 1] = -yi;

                        var t_curr = xi;
                        var maxK = Math.Max(degP, degQ);
                        for (var k = 1; k <= maxK; k++)
                        {
                            if (k <= degP) M[i, k] = t_curr;
                            if (k <= degQ) M[i, degP + 1 + k] = -yi * t_curr;
                            var t_next = 2.0 * xi * t_curr - t_prev1;
                            t_prev1 = t_curr; t_curr = t_next;
                        }
                    }

                    var svd = M.Svd();
                    var xVec = svd.VT.Row(svd.VT.RowCount - 1).ToArray();

                    var pCoeffs = xVec.Take(degP + 1).ToArray();
                    var qCoeffs = xVec.Skip(degP + 1).ToArray();

                    var idx = Array.FindIndex(qCoeffs, v => Math.Abs(v) > 1e-24);
                    if (idx >= 0)
                    {
                        var scale = qCoeffs[idx];
                        for (var k = 0; k < pCoeffs.Length; k++) pCoeffs[k] /= scale;
                        for (var k = 0; k < qCoeffs.Length; k++) qCoeffs[k] /= scale;

                        var pPoly = new ChebyshevPolynomialT(degP, pCoeffs);
                        var qPoly = new ChebyshevPolynomialT(degQ, qCoeffs);

                        if (ValidateRationalFit(pPoly, qPoly, xNodes, y, 1e-10))
                        {
                            return ConvertRationalToChebyshev(pPoly, qPoly, degree, xNodes);
                        }
                    }
                }
                catch { /* Fallback */ }
            }

            return FitFromSamples(xNodes, y, degree);
        }

        private static bool ValidateRationalFit(ChebyshevPolynomialT p, ChebyshevPolynomialT q, double[] tAll, double[] yAll, double tol)
        {
            var step = Math.Max(1, tAll.Length / 200);
            for (var i = 0; i < tAll.Length; i += step)
            {
                var qv = q.EvaluateAt(tAll[i]);
                if (Math.Abs(qv) < InternalMinDenominator) return false;
                var err = Math.Abs((p.EvaluateAt(tAll[i]) / qv) - yAll[i]);
                if (err > tol) return false;
            }
            return true;
        }

        private static ChebyshevPolynomialT ConvertRationalToChebyshev(ChebyshevPolynomialT p, ChebyshevPolynomialT q, int degree, double[] x)
        {
            var y = new double[x.Length];
            for (var i = 0; i < x.Length; i++)
            {
                var qv = q.EvaluateAt(x[i]);
                y[i] = p.EvaluateAt(x[i]) / (Math.Abs(qv) < InternalMinDenominator ? Math.CopySign(InternalMinDenominator, qv) : qv);
            }
            return FitFromSamples(x, y, degree);
        }

        private static ChebyshevPolynomialT FitFromSamples(double[] x, double[] y, int degree)
        {
            var n = degree + 1;
            var A = Matrix<double>.Build.Dense(x.Length, n);
            for (var i = 0; i < x.Length; i++)
            {
                double t_prev = 1.0, t_curr = x[i];
                if (n > 0) A[i, 0] = 1.0;
                if (n > 1) A[i, 1] = t_curr;
                for (var j = 2; j < n; j++)
                {
                    var t_next = 2.0 * x[i] * t_curr - t_prev;
                    A[i, j] = t_next;
                    t_prev = t_curr; t_curr = t_next;
                }
            }
            var c = A.QR().Solve(Vector<double>.Build.DenseOfArray(y)).ToArray();
            return new ChebyshevPolynomialT(degree, c);
        }

        #endregion

        #region Simplify & Integration

        public RationalChebyshevPolynomialT Simplify(double tolerance = 1e-14)
        {
            if (tolerance <= 0.0) return this;
            // Constant check
            var isDenConst = true;
            for (var i = 1; i < Denominator.Coeffs.Length; i++)
                if (Math.Abs(Denominator.Coeffs[i]) > tolerance) { isDenConst = false; break; }

            if (isDenConst)
            {
                var c0 = Denominator.Coeffs.Length > 0 ? Denominator.Coeffs[0] : 0.0;
                return new RationalChebyshevPolynomialT(Numerator.Simplify(tolerance).Scale(1.0 / c0), ChebyshevPolynomialT.Constant(1.0));
            }
            return new RationalChebyshevPolynomialT(Numerator.Simplify(tolerance), Denominator.Simplify(tolerance));
        }

        public double Integrate(double a, double b, int order = 32, int maxDepth = 8)
        {
            if (!(a < b)) return 0.0;
            if (!GaussLegendreTable.TryGetValue(order, out var data)) data = GaussLegendreTable[16];
            try
            {
                var (nodes, weights) = data;
                var half = 0.5 * (b - a);
                var mid = 0.5 * (b + a);
                var sum = 0.0;
                for (var i = 0; i < nodes.Length; i++)
                    sum += weights[i] * EvaluateAt(mid + half * nodes[i]);
                return half * sum;
            }
            catch (DivideByZeroException)
            {
                if (maxDepth <= 0) throw;
                var mid = 0.5 * (a + b);
                return Integrate(a, mid, order, maxDepth - 1) + Integrate(mid, b, order, maxDepth - 1);
            }
        }

        #endregion
        
        #region Evaluation, derivative, validity

        /// <summary>
        /// Returns the numerator of the derivative (top of quotient rule).
        /// Useful for root finding of critical points.
        /// </summary>
        public ChebyshevPolynomialT DerivativeNumerator()
        {
            var nPrime = Numerator.Derivative();
            var dPrime = Denominator.Derivative();
            return (nPrime * Denominator) - (Numerator * dPrime);
        }

        #endregion

        #region Utility

        public bool IsPolynomial(double tolerance = 1e-14)
        {
            // Check if Denominator is effectively T0 (constant)
            for (var i = 1; i < Denominator.Coeffs.Length; i++)
                if (Math.Abs(Denominator.Coeffs[i]) > tolerance) return false;
            return true;
        }

        public ChebyshevPolynomialT ToChebyshevPolynomial(double tolerance = 1e-14)
        {
            if (IsPolynomial(tolerance))
            {
                var c0 = Denominator.Coeffs.Length > 0 ? Denominator.Coeffs[0] : 0.0;
                if (Math.Abs(c0) < InternalMinDenominator) throw new DivideByZeroException("Denominator is zero.");
                return Numerator.Scale(1.0 / c0);
            }
            throw new InvalidOperationException("Rational function is not a polynomial.");
        }

        /// <summary>
        /// Convenience wrapper to approximate as a polynomial using Fit.
        /// </summary>
        public ChebyshevPolynomialT ApproximatePolynomialAsChebyshev(int degree, int samplesMin = 512)
        {
            return ApproximateAsChebyshev(degree, samplesMin, tryRationalFit: false);
        }

        #endregion
    }
}