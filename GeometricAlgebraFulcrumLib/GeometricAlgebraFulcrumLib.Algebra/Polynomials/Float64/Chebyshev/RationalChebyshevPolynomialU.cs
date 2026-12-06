using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.Polynomials.Float64.Chebyshev
{
    /// <summary>
    /// Rational Chebyshev polynomial of the second kind: R(x) = P(x) / Q(x) where P and Q are U_n expansions.
    /// Defined on the domain x \in [-1, 1].
    /// Features: Numerical safeguards, SVD-based rational approximation in U-basis, adaptive integration, and simplification.
    /// </summary>
    public class RationalChebyshevPolynomialU
    {
        // Small machine tolerance used as baseline for relative checks.
        private const double DefaultEpsilon = 1e-14;
        private const double InternalMinDenominator = 1e-16;

        #region Gauss-Legendre Tables (Shared for Integration)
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

        public ChebyshevPolynomialU Numerator { get; }
        
        public ChebyshevPolynomialU Denominator { get; }

        public RationalChebyshevPolynomialU(ChebyshevPolynomialU num, ChebyshevPolynomialU den, double tolerance = 1e-14)
        {
            if (num == null || den == null) throw new ArgumentNullException();
            Numerator = num.Simplify(tolerance);
            Denominator = den.Simplify(tolerance);
        }

        #region Padé Approximation Factory

        /// <summary>
        /// Creates a Chebyshev U-basis Padé Approximant via T-basis conversion.
        /// (Stable computation performed in T-basis, then converted to U).
        /// </summary>
        public static RationalChebyshevPolynomialU PadeApproximate(Func<double, double> func, int m, int n, double a = -1.0, double b = 1.0)
        {
            // 1. Compute in T basis (numerical standard for Padé)
            var padeT = RationalChebyshevPolynomialT.PadeApproximate(func, m, n, a, b);

            // 2. Convert T numerator and denominator to U basis
            // Note: Use FromChebyshevT for exact combinatorial conversion
            var numU = ChebyshevPolynomialU.FromChebyshevT(padeT.Numerator);
            var denU = ChebyshevPolynomialU.FromChebyshevT(padeT.Denominator);

            return new RationalChebyshevPolynomialU(numU, denU);
        }

        #endregion

        #region Basic Ops
        public static RationalChebyshevPolynomialU operator -(RationalChebyshevPolynomialU a)
            => new RationalChebyshevPolynomialU(a.Numerator.Scale(-1.0), a.Denominator);

        public static RationalChebyshevPolynomialU operator +(RationalChebyshevPolynomialU a, RationalChebyshevPolynomialU b)
            => a.Add(b);

        public static RationalChebyshevPolynomialU operator -(RationalChebyshevPolynomialU a, RationalChebyshevPolynomialU b)
            => a.Subtract(b);

        public static RationalChebyshevPolynomialU operator *(RationalChebyshevPolynomialU a, RationalChebyshevPolynomialU b)
        {
            var num = a.Numerator * b.Numerator;
            var den = a.Denominator * b.Denominator;
            return new RationalChebyshevPolynomialU(num, den);
        }

        public static RationalChebyshevPolynomialU operator /(RationalChebyshevPolynomialU a, RationalChebyshevPolynomialU b)
        {
            var num = a.Numerator * b.Denominator;
            var den = a.Denominator * b.Numerator;
            return new RationalChebyshevPolynomialU(num, den);
        }

        public RationalChebyshevPolynomialU Add(RationalChebyshevPolynomialU b)
        {
            var ad = Numerator * b.Denominator;
            var bc = b.Numerator * Denominator;
            return new RationalChebyshevPolynomialU(ad + bc, Denominator * b.Denominator);
        }

        public RationalChebyshevPolynomialU Subtract(RationalChebyshevPolynomialU b)
        {
            var ad = Numerator * b.Denominator;
            var bc = b.Numerator * Denominator;
            return new RationalChebyshevPolynomialU(ad - bc, Denominator * b.Denominator);
        }

        public RationalChebyshevPolynomialU Square()
            => new RationalChebyshevPolynomialU(Numerator.Square(), Denominator.Square());

        #endregion

        #region Evaluation & Derivative

        public bool IsValid() 
            => Numerator.Coeffs.Length > 0 && 
               Denominator.Coeffs.Length > 0;

        public double EvaluateAt(double x)
        {
            var n = Numerator.EvaluateAt(x);
            var d = Denominator.EvaluateAt(x);
            if (Math.Abs(d) <= DefaultEpsilon * Math.Max(1.0, Math.Abs(d)))
                throw new DivideByZeroException($"Denominator too small at x={x}");
            return n / d;
        }

        public RationalChebyshevPolynomialU Derivative(bool normalize = true)
        {
            // Derivative returns T, convert back to U
            var nPrime = ChebyshevPolynomialU.FromChebyshevT(Numerator.Derivative());
            var dPrime = ChebyshevPolynomialU.FromChebyshevT(Denominator.Derivative());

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
            return new RationalChebyshevPolynomialU(top, bottom);
        }

        #endregion

        #region Approximation: SVD Fit in U-Basis

        public ChebyshevPolynomialU ApproximateAsChebyshevU(int degree, int samplesMin = 512, bool tryRationalFit = true)
        {
            degree = Math.Max(0, degree);
            var samples = Math.Max(samplesMin, 4 * (degree + 1));
            // Chebyshev Nodes of Second Kind: x_k = cos(pi*(k+1)/(m+1))
            var m = samples;
            var xNodes = new double[m];
            for (var k = 0; k < m; k++) xNodes[k] = Math.Cos(Math.PI * (k + 1) / (m + 1));

            var y = new double[m];
            for (var i = 0; i < m; ++i)
            {
                var den = Denominator.EvaluateAt(xNodes[i]);
                var num = Numerator.EvaluateAt(xNodes[i]);
                if (Math.Abs(den) < InternalMinDenominator)
                    y[i] = num / Math.CopySign(InternalMinDenominator, den != 0.0 ? den : num);
                else
                    y[i] = num / den;
            }

            if (tryRationalFit)
            {
                try
                {
                    var degP = degree;
                    var degQ = degree;
                    var M = Matrix<double>.Build.Dense(m, degP + 1 + degQ + 1);

                    for (var i = 0; i < m; i++)
                    {
                        var xi = xNodes[i];
                        var yi = y[i];
                        // U recurrence: U0=1, U1=2x, U{k}=2xU{k-1}-U{k-2}
                        double u_prev = 0.0, u_curr = 1.0; 
                        
                        // k=0 term
                        if (degP >= 0) M[i, 0] = 1.0;
                        if (degQ >= 0) M[i, degP + 1] = -yi * 1.0;

                        u_prev = 1.0; u_curr = 2.0 * xi;
                        var maxK = Math.Max(degP, degQ);
                        for (var k = 1; k <= maxK; k++)
                        {
                            if (k <= degP) M[i, k] = u_curr;
                            if (k <= degQ) M[i, degP + 1 + k] = -yi * u_curr;
                            var u_next = 2.0 * xi * u_curr - u_prev;
                            u_prev = u_curr; u_curr = u_next;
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
                        
                        var pPoly = new ChebyshevPolynomialU(degP, pCoeffs);
                        var qPoly = new ChebyshevPolynomialU(degQ, qCoeffs);

                        if (ValidateRationalFit(pPoly, qPoly, xNodes, y, 1e-10))
                        {
                            return ConvertRationalToChebyshevU(pPoly, qPoly, degree, xNodes);
                        }
                    }
                }
                catch { /* Fallback */ }
            }
            return FitFromSamplesU(xNodes, y, degree);
        }

        private static bool ValidateRationalFit(ChebyshevPolynomialU p, ChebyshevPolynomialU q, double[] x, double[] y, double tol)
        {
            var step = Math.Max(1, x.Length / 200);
            for (var i = 0; i < x.Length; i += step)
            {
                var qv = q.EvaluateAt(x[i]);
                if (Math.Abs(qv) < InternalMinDenominator) return false;
                if (Math.Abs((p.EvaluateAt(x[i]) / qv) - y[i]) > tol) return false;
            }
            return true;
        }

        private static ChebyshevPolynomialU ConvertRationalToChebyshevU(ChebyshevPolynomialU p, ChebyshevPolynomialU q, int degree, double[] x)
        {
            var y = new double[x.Length];
            for (var i = 0; i < x.Length; i++)
            {
                var qv = q.EvaluateAt(x[i]);
                y[i] = p.EvaluateAt(x[i]) / (Math.Abs(qv) < InternalMinDenominator ? Math.CopySign(InternalMinDenominator, qv) : qv);
            }
            return FitFromSamplesU(x, y, degree);
        }

        private static ChebyshevPolynomialU FitFromSamplesU(double[] x, double[] y, int degree)
        {
            var n = degree + 1;
            var A = Matrix<double>.Build.Dense(x.Length, n);
            for (var i = 0; i < x.Length; i++)
            {
                var u_prev = 1.0; 
                if (n > 0) A[i, 0] = u_prev;
                if (n > 1)
                {
                    var u_curr = 2.0 * x[i];
                    A[i, 1] = u_curr;
                    for (var j = 2; j < n; j++)
                    {
                        var u_next = 2.0 * x[i] * u_curr - u_prev;
                        A[i, j] = u_next;
                        u_prev = u_curr; u_curr = u_next;
                    }
                }
            }
            var c = A.QR().Solve(Vector<double>.Build.DenseOfArray(y)).ToArray();
            return new ChebyshevPolynomialU(degree, c);
        }

        #endregion

        #region Simplify & Integration

        public RationalChebyshevPolynomialU Simplify(double tolerance = 1e-14)
        {
            if (tolerance <= 0.0) return this;
            var isDenConst = true;
            for (var i = 1; i < Denominator.Coeffs.Length; i++)
                if (Math.Abs(Denominator.Coeffs[i]) > tolerance) { isDenConst = false; break; }

            if (isDenConst)
            {
                var c0 = Denominator.Coeffs.Length > 0 ? Denominator.Coeffs[0] : 0.0;
                return new RationalChebyshevPolynomialU(Numerator.Simplify(tolerance).Scale(1.0 / c0), ChebyshevPolynomialU.Constant(1.0));
            }
            return new RationalChebyshevPolynomialU(Numerator.Simplify(tolerance), Denominator.Simplify(tolerance));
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
        public ChebyshevPolynomialU DerivativeNumerator()
        {
            var nPrime = ChebyshevPolynomialU.FromChebyshevT(Numerator.Derivative());
            var dPrime = ChebyshevPolynomialU.FromChebyshevT(Denominator.Derivative());
            return (nPrime * Denominator) - (Numerator * dPrime);
        }

        #endregion

        #region Utility

        public bool IsPolynomial(double tolerance = 1e-14)
        {
            // Check if Denominator is effectively U0 (constant)
            for (var i = 1; i < Denominator.Coeffs.Length; i++)
                if (Math.Abs(Denominator.Coeffs[i]) > tolerance) return false;
            return true;
        }

        public ChebyshevPolynomialU ToChebyshevPolynomialU(double tolerance = 1e-14)
        {
            if (IsPolynomial(tolerance))
            {
                var c0 = Denominator.Coeffs.Length > 0 ? Denominator.Coeffs[0] : 0.0;
                if (Math.Abs(c0) < InternalMinDenominator) throw new DivideByZeroException("Denominator is zero.");
                return Numerator.Scale(1.0 / c0);
            }
            throw new InvalidOperationException("Rational function is not a polynomial.");
        }

        public ChebyshevPolynomialU ApproximatePolynomialAsChebyshevU(int degree, int samplesMin = 512)
        {
            return ApproximateAsChebyshevU(degree, samplesMin, tryRationalFit: false);
        }

        #endregion
    }
}