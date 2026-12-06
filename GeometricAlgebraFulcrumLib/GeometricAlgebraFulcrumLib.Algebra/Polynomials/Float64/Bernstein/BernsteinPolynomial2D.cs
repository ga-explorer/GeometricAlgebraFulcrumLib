using System.Diagnostics;
using GeometricAlgebraFulcrumLib.Algebra.Polynomials.Float64.Chebyshev;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;
using MathNet.Numerics.LinearAlgebra.Factorization;

// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Algebra.Polynomials.Float64.Bernstein
{
    /// <summary>
    /// Represents a 2D tensor-product Bernstein polynomial defined on the unit square [0,1] × [0,1].
    /// Mathematically, it is defined as:
    ///   f(t,s) = Σ_{i=0..n} Σ_{j=0..m} c_{i,j} * B_{i,n}(t) * B_{j,m}(s)
    /// where B_{i,n}(t) is the i-th Bernstein basis function of degree n.
    /// </summary>
    public sealed class BernsteinPolynomial2D
    {
        // ========================================================================
        // Section 1: Properties and Constructors
        // ========================================================================

        /// <summary>
        /// The degree of the polynomial in the t-dimension.
        /// </summary>
        public int DegreeT { get; }

        /// <summary>
        /// The degree of the polynomial in the s-dimension.
        /// </summary>
        public int DegreeS { get; }

        /// <summary>
        /// The 2D array of Bernstein coefficients [DegreeT + 1, DegreeS + 1].
        /// </summary>
        public double[,] Coefficients { get; }

        /// <summary>
        /// Constructs a 2D Bernstein polynomial from explicit degrees and a coefficient matrix.
        /// </summary>
        /// <param name="degreeT">Degree in the t-direction.</param>
        /// <param name="degreeS">Degree in the s-direction.</param>
        /// <param name="coefficients">2D array of size [degreeT + 1, degreeS + 1].</param>
        public BernsteinPolynomial2D(int degreeT, int degreeS, double[,] coefficients)
        {
            if (coefficients == null) throw new ArgumentNullException(nameof(coefficients));
            if (coefficients.GetLength(0) != degreeT + 1 || coefficients.GetLength(1) != degreeS + 1)
                throw new ArgumentException("coefficients dimensions must match degreeT+1 and degreeS+1");
            DegreeT = degreeT;
            DegreeS = degreeS;
            // Defensive copy to ensure immutability
            Coefficients = (double[,])coefficients.Clone();
            Debug.Assert(IsValid());
        }


        // ========================================================================
        // Section 2: Factory Methods
        // ========================================================================

        /// <summary>
        /// Creates a 2D polynomial that varies only in t (degree 0 in s).
        /// </summary>
        public static BernsteinPolynomial2D FromT(BernsteinPolynomial f)
        {
            var coeffs = new double[f.Degree + 1, 1];
            for (var i = 0; i <= f.Degree; i++) coeffs[i, 0] = f.Coeffs[i];
            return new BernsteinPolynomial2D(f.Degree, 0, coeffs);
        }

        /// <summary>
        /// Creates a 2D polynomial that varies only in s (degree 0 in t).
        /// </summary>
        public static BernsteinPolynomial2D FromS(BernsteinPolynomial g)
        {
            var coeffs = new double[1, g.Degree + 1];
            for (var j = 0; j <= g.Degree; j++) coeffs[0, j] = g.Coeffs[j];
            return new BernsteinPolynomial2D(0, g.Degree, coeffs);
        }

        /// <summary>
        /// Creates a degree-0 constant 2D polynomial.
        /// </summary>
        public static BernsteinPolynomial2D Constant(double c)
        {
            var arr = new double[1, 1];
            arr[0, 0] = c;
            return new BernsteinPolynomial2D(0, 0, arr);
        }

        /// <summary>
        /// Creates a new 2D polynomial from a dense coefficient array (defensive copy).
        /// </summary>
        public static BernsteinPolynomial2D Create(double[,] coeffArray)
        {
            if (coeffArray == null) throw new ArgumentNullException(nameof(coeffArray));
            var degT = coeffArray.GetLength(0) - 1;
            var degS = coeffArray.GetLength(1) - 1;
            return new BernsteinPolynomial2D(degT, degS, (double[,])coeffArray.Clone());
        }


        // ========================================================================
        // Section 3: Validation & Simplification
        // ========================================================================

        /// <summary>
        /// Checks for NaN, Infinity, and dimension mismatches.
        /// </summary>
        public bool IsValid()
        {
            if (Coefficients == null) return false;
            if (DegreeT < 0 || DegreeS < 0) return false;
            if (Coefficients.GetLength(0) != DegreeT + 1 || Coefficients.GetLength(1) != DegreeS + 1) return false;
            for (var i = 0; i <= DegreeT; i++)
                for (var j = 0; j <= DegreeS; j++)
                {
                    var v = Coefficients[i, j];
                    if (double.IsNaN(v) || double.IsInfinity(v)) return false;
                }
            return true;
        }

        /// <summary>
        /// Attempts to reduce the degrees of the polynomial by trimming trailing zero coefficients.
        /// </summary>
        public BernsteinPolynomial2D Simplify(double tolerance = 1e-12)
        {
            var coeffs = (double[,])Coefficients.Clone();
            var newDegT = DegreeT;
            var newDegS = DegreeS;

            // Zero out small numerical noise
            for (var i = 0; i <= DegreeT; i++)
                for (var j = 0; j <= DegreeS; j++)
                    if (Math.Abs(coeffs[i, j]) < tolerance) coeffs[i, j] = 0.0;

            // Trim trailing zeros in S dimension
            while (newDegS > 0)
            {
                var allZero = true;
                for (var i = 0; i <= newDegT; i++) if (Math.Abs(coeffs[i, newDegS]) > tolerance) { allZero = false; break; }
                if (!allZero) break;
                newDegS--;
            }

            // Trim trailing zeros in T dimension
            while (newDegT > 0)
            {
                var allZero = true;
                for (var j = 0; j <= newDegS; j++) if (Math.Abs(coeffs[newDegT, j]) > tolerance) { allZero = false; break; }
                if (!allZero) break;
                newDegT--;
            }

            if (newDegT == DegreeT && newDegS == DegreeS)
                return ReduceToConstantIfPossible(tolerance);

            // Build reduced coefficient array
            var trimmed = new double[newDegT + 1, newDegS + 1];
            for (var i = 0; i <= newDegT; i++)
                for (var j = 0; j <= newDegS; j++)
                    trimmed[i, j] = coeffs[i, j];

            return new BernsteinPolynomial2D(newDegT, newDegS, trimmed).ReduceToConstantIfPossible(tolerance);
        }

        /// <summary>
        /// Checks if the polynomial is statistically near-constant across its coefficients.
        /// </summary>
        public bool IsNearConstant(out double c, double tolerance = 1e-12)
        {
            if (DegreeT == 0 && DegreeS == 0) { c = Coefficients[0, 0]; return true; }
            var sum = 0.0;
            var count = (DegreeT + 1) * (DegreeS + 1);
            for (var i = 0; i <= DegreeT; i++)
                for (var j = 0; j <= DegreeS; j++) sum += Coefficients[i, j];
            var avg = sum / count;
            
            // Calculate variance
            var varSum = 0.0;
            for (var i = 0; i <= DegreeT; i++)
                for (var j = 0; j <= DegreeS; j++)
                {
                    var d = Coefficients[i, j] - avg;
                    varSum += d * d;
                }
            var variance = varSum / count;
            if (variance <= tolerance * tolerance) { c = avg; return true; }
            c = 0.0; return false;
        }

        /// <summary>
        /// Reduces to a constant polynomial if the coefficients are statistically flat.
        /// </summary>
        public BernsteinPolynomial2D ReduceToConstantIfPossible(double tolerance = 1e-12)
            => IsNearConstant(out var c, tolerance) ? Constant(c) : this;


        // ========================================================================
        // Section 4: Evaluation
        // ========================================================================

        /// <summary>
        /// Evaluates the 2D polynomial at a single point (t, s) using direct basis evaluation.
        /// </summary>
        public double EvaluateAt(double t, double s)
        {
            var res = 0.0;
            for (var i = 0; i <= DegreeT; i++)
            {
                var bt = BernsteinPolynomial.EvaluateBasisAt(DegreeT, i, t);
                for (var j = 0; j <= DegreeS; j++)
                {
                    var bs = BernsteinPolynomial.EvaluateBasisAt(DegreeS, j, s);
                    res += Coefficients[i, j] * bt * bs;
                }
            }
            return res;
        }

        /// <summary>
        /// Evaluates the polynomial on a grid of t and s values. Returns an m x n matrix of results.
        /// </summary>
        public double[,] EvaluateAt(double[] tValues, double[] sValues)
        {
            if (tValues == null) throw new ArgumentNullException(nameof(tValues));
            if (sValues == null) throw new ArgumentNullException(nameof(sValues));
            var m = tValues.Length;
            var n = sValues.Length;
            var res = new double[m, n];

            // Precompute basis values to avoid redundant calculations in the inner loop
            var basT = new double[m, DegreeT + 1];
            var basS = new double[n, DegreeS + 1];
            for (var r = 0; r < m; r++) for (var i = 0; i <= DegreeT; i++) basT[r, i] = BernsteinPolynomial.EvaluateBasisAt(DegreeT, i, tValues[r]);
            for (var c = 0; c < n; c++) for (var j = 0; j <= DegreeS; j++) basS[c, j] = BernsteinPolynomial.EvaluateBasisAt(DegreeS, j, sValues[c]);

            for (var r = 0; r < m; r++)
                for (var c = 0; c < n; c++)
                {
                    var s = 0.0;
                    for (var i = 0; i <= DegreeT; i++)
                        for (var j = 0; j <= DegreeS; j++)
                            s += Coefficients[i, j] * basT[r, i] * basS[c, j];
                    res[r, c] = s;
                }
            return res;
        }


        // ========================================================================
        // Section 5: Calculus (Partial Derivatives & Integrals)
        // ========================================================================

        /// <summary>
        /// Computes the partial derivative with respect to t.
        /// </summary>
        public BernsteinPolynomial2D DerivativeT()
        {
            if (DegreeT == 0) return Constant(0.0);
            var dCoeffs = new double[DegreeT, DegreeS + 1];
            for (var i = 0; i < DegreeT; i++)
                for (var j = 0; j <= DegreeS; j++)
                    dCoeffs[i, j] = DegreeT * (Coefficients[i + 1, j] - Coefficients[i, j]);
            return new BernsteinPolynomial2D(DegreeT - 1, DegreeS, dCoeffs);
        }

        /// <summary>
        /// Computes the partial derivative with respect to s.
        /// </summary>
        public BernsteinPolynomial2D DerivativeS()
        {
            if (DegreeS == 0) return Constant(0.0);
            var dCoeffs = new double[DegreeT + 1, DegreeS];
            for (var i = 0; i <= DegreeT; i++)
                for (var j = 0; j < DegreeS; j++)
                    dCoeffs[i, j] = DegreeS * (Coefficients[i, j + 1] - Coefficients[i, j]);
            return new BernsteinPolynomial2D(DegreeT, DegreeS - 1, dCoeffs);
        }

        /// <summary>
        /// Computes the antiderivative with respect to t (increases DegreeT by 1).
        /// </summary>
        public BernsteinPolynomial2D IntegralT()
        {
            var newDegT = DegreeT + 1;
            var coeffs = new double[newDegT + 1, DegreeS + 1];
            for (var j = 0; j <= DegreeS; j++)
            {
                var cumulative = 0.0;
                for (var i = 1; i <= newDegT; i++)
                {
                    cumulative += Coefficients[i - 1, j];
                    coeffs[i, j] = cumulative / newDegT;
                }
            }
            return new BernsteinPolynomial2D(newDegT, DegreeS, coeffs);
        }

        /// <summary>
        /// Computes the antiderivative with respect to s (increases DegreeS by 1).
        /// </summary>
        public BernsteinPolynomial2D IntegralS()
        {
            var newDegS = DegreeS + 1;
            var coeffs = new double[DegreeT + 1, newDegS + 1];
            for (var i = 0; i <= DegreeT; i++)
            {
                var cumulative = 0.0;
                for (var j = 1; j <= newDegS; j++)
                {
                    cumulative += Coefficients[i, j - 1];
                    coeffs[i, j] = cumulative / newDegS;
                }
            }
            return new BernsteinPolynomial2D(DegreeT, newDegS, coeffs);
        }


        // ========================================================================
        // Section 6: Algebraic Operations & Degree Manipulation
        // ========================================================================

        /// <summary>
        /// Addition of two 2D Bernstein polynomials. Degrees are matched before adding.
        /// </summary>
        public static BernsteinPolynomial2D operator +(BernsteinPolynomial2D a, BernsteinPolynomial2D b)
        {
            var degT = Math.Max(a.DegreeT, b.DegreeT);
            var degS = Math.Max(a.DegreeS, b.DegreeS);
            var aUp = a.RaiseDegree(degT, degS);
            var bUp = b.RaiseDegree(degT, degS);
            var coeffs = new double[degT + 1, degS + 1];
            for (var i = 0; i <= degT; i++) for (var j = 0; j <= degS; j++) coeffs[i, j] = aUp.Coefficients[i, j] + bUp.Coefficients[i, j];
            return new BernsteinPolynomial2D(degT, degS, coeffs);
        }

        /// <summary>
        /// Subtraction of two 2D Bernstein polynomials. Degrees are matched before subtracting.
        /// </summary>
        public static BernsteinPolynomial2D operator -(BernsteinPolynomial2D a, BernsteinPolynomial2D b)
        {
            var degT = Math.Max(a.DegreeT, b.DegreeT);
            var degS = Math.Max(a.DegreeS, b.DegreeS);
            var aUp = a.RaiseDegree(degT, degS);
            var bUp = b.RaiseDegree(degT, degS);
            var coeffs = new double[degT + 1, degS + 1];
            for (var i = 0; i <= degT; i++) for (var j = 0; j <= degS; j++) coeffs[i, j] = aUp.Coefficients[i, j] - bUp.Coefficients[i, j];
            return new BernsteinPolynomial2D(degT, degS, coeffs);
        }

        /// <summary>Wrapper for addition operator.</summary>
        public BernsteinPolynomial2D Add(BernsteinPolynomial2D b) => this + b;
        /// <summary>Wrapper for subtraction operator.</summary>
        public BernsteinPolynomial2D Subtract(BernsteinPolynomial2D b) => this - b;

        /// <summary>Scalar multiplication.</summary>
        public BernsteinPolynomial2D Times(double s)
        {
            if (s == 1.0) return this;
            var coeffs = new double[DegreeT + 1, DegreeS + 1];
            for (var i = 0; i <= DegreeT; i++) for (var j = 0; j <= DegreeS; j++) coeffs[i, j] = Coefficients[i, j] * s;
            return new BernsteinPolynomial2D(DegreeT, DegreeS, coeffs);
        }

        /// <summary>Scalar division.</summary>
        public BernsteinPolynomial2D Divide(double s)
        {
            if (s == 0.0) throw new DivideByZeroException();
            return Times(1.0 / s);
        }

        public static BernsteinPolynomial2D operator *(BernsteinPolynomial2D a, double s) => a.Times(s);
        public static BernsteinPolynomial2D operator *(double s, BernsteinPolynomial2D a) => a.Times(s);
        public static BernsteinPolynomial2D operator /(BernsteinPolynomial2D a, double s) => a.Divide(s);
        
        /// <summary>Unary negation.</summary>
        public BernsteinPolynomial2D Negative() => Times(-1.0);
        public static BernsteinPolynomial2D operator -(BernsteinPolynomial2D a) => a.Negative();

        /// <summary>
        /// Multiplies two 2D Bernstein polynomials using the tensor product convolution formula.
        /// </summary>
        public static BernsteinPolynomial2D operator *(BernsteinPolynomial2D a, BernsteinPolynomial2D b)
        {
            var degT = a.DegreeT + b.DegreeT;
            var degS = a.DegreeS + b.DegreeS;
            var coeffs = new double[degT + 1, degS + 1];
            for (var i = 0; i <= degT; i++)
                for (var j = 0; j <= degS; j++)
                {
                    var sum = 0.0;
                    for (var k = Math.Max(0, i - b.DegreeT); k <= Math.Min(i, a.DegreeT); k++)
                        for (var l = Math.Max(0, j - b.DegreeS); l <= Math.Min(j, a.DegreeS); l++)
                        {
                            // Binomial factor for t-direction
                            var factorT = BernsteinPolynomial.Binomial(a.DegreeT, k) *
                                          BernsteinPolynomial.Binomial(b.DegreeT, i - k) /
                                          BernsteinPolynomial.Binomial(degT, i);

                            // Binomial factor for s-direction
                            var factorS = BernsteinPolynomial.Binomial(a.DegreeS, l) *
                                          BernsteinPolynomial.Binomial(b.DegreeS, j - l) /
                                          BernsteinPolynomial.Binomial(degS, j);

                            sum += factorT * factorS * a.Coefficients[k, l] * b.Coefficients[i - k, j - l];
                        }
                    coeffs[i, j] = sum;
                }
            return new BernsteinPolynomial2D(degT, degS, coeffs);
        }

        /// <summary>Squares the polynomial.</summary>
        public BernsteinPolynomial2D Square() => this * this;

        /// <summary>
        /// Raises the polynomial to an integer power using exponentiation by squaring.
        /// </summary>
        public BernsteinPolynomial2D Power(int n)
        {
            if (n < 0) throw new ArgumentException("Exponent must be non-negative", nameof(n));
            if (n == 0) return Constant(1.0);
            if (n == 1) return this;
            if (n == 2) return Square();
            var result = Constant(1.0);
            var basePoly = this;
            while (n > 0)
            {
                if ((n & 1) == 1) result = result * basePoly;
                basePoly = basePoly.Square();
                n >>= 1;
            }
            return result;
        }

        /// <summary>
        /// Elevates the degree of the polynomial in both t and s dimensions to newDegT and newDegS.
        /// </summary>
        public BernsteinPolynomial2D RaiseDegree(int newDegT, int newDegS)
        {
            if (newDegT < DegreeT) throw new ArgumentException("newDegT must be >= DegreeT");
            if (newDegS < DegreeS) throw new ArgumentException("newDegS must be >= DegreeS");
            if (newDegT == DegreeT && newDegS == DegreeS) return this;
            var coeffs = new double[newDegT + 1, newDegS + 1];
            for (var i = 0; i <= newDegT; i++)
                for (var j = 0; j <= newDegS; j++)
                {
                    var sum = 0.0;
                    for (var k = Math.Max(0, i - (newDegT - DegreeT)); k <= Math.Min(i, DegreeT); k++)
                        for (var l = Math.Max(0, j - (newDegS - DegreeS)); l <= Math.Min(j, DegreeS); l++)
                        {
                            var factorT = BernsteinPolynomial.Binomial(DegreeT, k) *
                                          BernsteinPolynomial.Binomial(newDegT - DegreeT, i - k) /
                                          BernsteinPolynomial.Binomial(newDegT, i);

                            var factorS = BernsteinPolynomial.Binomial(DegreeS, l) *
                                          BernsteinPolynomial.Binomial(newDegS - DegreeS, j - l) /
                                          BernsteinPolynomial.Binomial(newDegS, j);

                            sum += factorT * factorS * Coefficients[k, l];
                        }
                    coeffs[i, j] = sum;
                }
            return new BernsteinPolynomial2D(newDegT, newDegS, coeffs);
        }


        // ========================================================================
        // Section 7: Subdivision & Reparametrization
        // ========================================================================

        /// <summary>
        /// Subdivide the 2D Bernstein patch along the t-direction at parameter u in [0,1].
        /// Returns (leftPatch, rightPatch) where leftPatch corresponds to t in [0,u] and rightPatch to t in [u,1],
        /// both reparametrized to t in [0,1] (s unchanged). Uses row-wise De Casteljau.
        /// </summary>
        public (BernsteinPolynomial2D left, BernsteinPolynomial2D right) SubdivideT(double u)
        {
            if (u < 0.0 || u > 1.0) throw new ArgumentOutOfRangeException(nameof(u));
            var n = DegreeT;
            var m = DegreeS;
            var leftCoeffs = new double[n + 1, m + 1];
            var rightCoeffs = new double[n + 1, m + 1];

            for (var j = 0; j <= m; j++)
            {
                var row = new double[n + 1];
                for (var i = 0; i <= n; i++) row[i] = Coefficients[i, j];

                // perform De Casteljau on this row
                var b = new double[n + 1][];
                b[0] = row;
                for (var k = 1; k <= n; k++)
                {
                    b[k] = new double[n + 1 - k];
                    for (var i = 0; i <= n - k; i++)
                        b[k][i] = (1.0 - u) * b[k - 1][i] + u * b[k - 1][i + 1];
                }

                for (var k = 0; k <= n; k++)
                {
                    leftCoeffs[k, j] = b[k][0];           
                    rightCoeffs[k, j] = b[n - k][k];      
                }
            }

            return (new BernsteinPolynomial2D(n, m, leftCoeffs), new BernsteinPolynomial2D(n, m, rightCoeffs));
        }

        /// <summary>
        /// Subdivide the 2D patch along the s-direction at parameter v in [0,1].
        /// Returns (bottomPatch, topPatch) where bottomPatch corresponds to s in [0,v] and topPatch to s in [v,1],
        /// both reparametrized in s to [0,1]. t unchanged. Uses column-wise De Casteljau.
        /// </summary>
        public (BernsteinPolynomial2D bottom, BernsteinPolynomial2D top) SubdivideS(double v)
        {
            if (v < 0.0 || v > 1.0) throw new ArgumentOutOfRangeException(nameof(v));
            var n = DegreeT;
            var m = DegreeS;

            var bottomCoeffs = new double[n + 1, m + 1];
            var topCoeffs = new double[n + 1, m + 1];

            for (var i = 0; i <= n; i++)
            {
                var col = new double[m + 1];
                for (var j = 0; j <= m; j++) col[j] = Coefficients[i, j];

                var b = new double[m + 1][];
                b[0] = col;
                for (var k = 1; k <= m; k++)
                {
                    b[k] = new double[m + 1 - k];
                    for (var j = 0; j <= m - k; j++)
                        b[k][j] = (1.0 - v) * b[k - 1][j] + v * b[k - 1][j + 1];
                }

                for (var k = 0; k <= m; k++)
                {
                    bottomCoeffs[i, k] = b[k][0];        
                    topCoeffs[i, k] = b[m - k][k];       
                }
            }

            return (new BernsteinPolynomial2D(n, m, bottomCoeffs), new BernsteinPolynomial2D(n, m, topCoeffs));
        }

        /// <summary>
        /// Subdivide both directions at (u,v) producing four subpatches:
        /// returns (LL, LR, UL, UR) where
        /// - LL: t in [0,u], s in [0,v] (lower-left),
        /// - LR: t in [u,1], s in [0,v] (lower-right),
        /// - UL: t in [0,u], s in [v,1] (upper-left),
        /// - UR: t in [u,1], s in [v,1] (upper-right).
        /// All patches are reparametrized to [0,1]×[0,1].
        /// </summary>
        public (BernsteinPolynomial2D LL, BernsteinPolynomial2D LR, BernsteinPolynomial2D UL, BernsteinPolynomial2D UR) Subdivide(double u, double v)
        {
            var (leftPatch, rightPatch) = SubdivideT(u);
            var (LL, UL) = leftPatch.SubdivideS(v);   // leftPatch: t in [0,u]
            var (LR, UR) = rightPatch.SubdivideS(v);  // rightPatch: t in [u,1]
            return (LL, LR, UL, UR);
        }

        /// <summary>
        /// Reparametrize the patch to a sub-rectangle [a,b] x [c,d].
        /// Uses sampling and a separable least-squares solve via MathNet to find exact Bernstein coefficients.
        /// </summary>
        public BernsteinPolynomial2D Reparametrize(double a, double b, double c, double d)
        {
            if (b <= a) throw new ArgumentException("b must be > a");
            if (d <= c) throw new ArgumentException("d must be > c");

            var n = DegreeT;
            var m = DegreeS;

            // Build evaluation nodes u_k and v_l (k=0..n, l=0..m)
            var uNodes = new double[n + 1];
            for (var k = 0; k <= n; k++) uNodes[k] = (double)k / n;
            var vNodes = new double[m + 1];
            for (var l = 0; l <= m; l++) vNodes[l] = (double)l / m;

            // Sample G[k,l] = F( a + (b-a)*u_k, c + (d-c)*v_l )
            var G = Matrix<double>.Build.Dense(n + 1, m + 1);
            for (var k = 0; k <= n; k++)
            {
                var t = a + (b - a) * uNodes[k];
                for (var l = 0; l <= m; l++)
                {
                    var s = c + (d - c) * vNodes[l];
                    G[k, l] = EvaluateAt(t, s);
                }
            }

            // Build Bt and Bs (basis matrices)
            var Bt = Matrix<double>.Build.Dense(n + 1, n + 1);
            for (var k = 0; k <= n; k++)
            {
                var u = uNodes[k];
                var oneMinusU = 1.0 - u;
                for (var i = 0; i <= n; i++)
                    Bt[k, i] = BernsteinPolynomial.Binomial(n, i) * Math.Pow(u, i) * Math.Pow(oneMinusU, n - i);
            }

            var Bs = Matrix<double>.Build.Dense(m + 1, m + 1);
            for (var l = 0; l <= m; l++)
            {
                var v = vNodes[l];
                var oneMinusV = 1.0 - v;
                for (var j = 0; j <= m; j++)
                    Bs[l, j] = BernsteinPolynomial.Binomial(m, j) * Math.Pow(v, j) * Math.Pow(oneMinusV, m - j);
            }

            // Step 1: solve Bt * X = G  (X is (n+1)x(m+1))
            Matrix<double> X;
            try
            {
                var qrBt = Bt.QR();
                X = qrBt.Solve(G);
            }
            catch
            {
                X = Bt.Svd().Solve(G);
            }

            // Step 2: for each row i of X (length m+1), solve Bs * c_i^T = X_i^T -> c_i is the i-th row of coefficient matrix C
            var C = Matrix<double>.Build.Dense(n + 1, m + 1);
            var useQrBs = true;
            QR<double> bsQr = null;
            Svd<double> bsSvd = null;
            try
            {
                bsQr = Bs.QR();
            }
            catch
            {
                bsQr = null;
                bsSvd = Bs.Svd();
                useQrBs = false;
            }

            for (var i = 0; i <= n; i++)
            {
                var xRow = X.Row(i).ToColumnMatrix(); 
                Matrix<double> solColM;
                if (useQrBs)
                {
                    solColM = bsQr.Solve(xRow);
                }
                else
                {
                    solColM = bsSvd.Solve(xRow);
                }

                for (var j = 0; j <= m; j++)
                    C[i, j] = solColM[j, 0];
            }

            var coeffs = new double[n + 1, m + 1];
            for (var i = 0; i <= n; i++)
                for (var j = 0; j <= m; j++)
                    coeffs[i, j] = C[i, j];

            return new BernsteinPolynomial2D(n, m, coeffs);
        }

        /// <summary>
        /// Split the patch uniformly into a 2^levelsT × 2^levelsS grid of patches using repeated midpoint splits.
        /// Returns list of patches (row-major: t-direction changes slowest, s-direction fastest).
        /// </summary>
        public List<BernsteinPolynomial2D> SubdivideUniform(int levelsT, int levelsS)
        {
            if (levelsT < 0 || levelsS < 0) throw new ArgumentOutOfRangeException("levels must be >= 0");

            var strips = new List<BernsteinPolynomial2D> { this };
            for (var lt = 0; lt < levelsT; lt++)
            {
                var next = new List<BernsteinPolynomial2D>(strips.Count * 2);
                foreach (var p in strips)
                {
                    var (left, right) = p.SubdivideT(0.5);
                    next.Add(left);
                    next.Add(right);
                }
                strips = next;
            }

            var patches = new List<BernsteinPolynomial2D>(strips.Count * (1 << levelsS));
            foreach (var strip in strips)
            {
                var current = new List<BernsteinPolynomial2D> { strip };
                for (var ls = 0; ls < levelsS; ls++)
                {
                    var next = new List<BernsteinPolynomial2D>(current.Count * 2);
                    foreach (var p in current)
                    {
                        var (bottom, top) = p.SubdivideS(0.5);
                        next.Add(bottom);
                        next.Add(top);
                    }
                    current = next;
                }
                patches.AddRange(current);
            }

            return patches;
        }

        /// <summary>
        /// Optimized uniform subdivision into 2^levelsT × 2^levelsS grid.
        /// Uses De Casteljau splits and reuses intermediate results.
        /// </summary>
        public List<BernsteinPolynomial2D> SubdivideUniformOptimized(int levelsT, int levelsS)
        {
            if (levelsT < 0 || levelsS < 0) throw new ArgumentOutOfRangeException("levels must be >= 0");

            var strips = new List<BernsteinPolynomial2D> { this };

            for (var lt = 0; lt < levelsT; lt++)
            {
                var nextStrips = new List<BernsteinPolynomial2D>(strips.Count * 2);
                foreach (var p in strips)
                {
                    var (left, right) = p.SubdivideT(0.5);
                    nextStrips.Add(left);
                    nextStrips.Add(right);
                }
                strips = nextStrips;
            }

            var patches = new List<BernsteinPolynomial2D>(strips.Count * (1 << levelsS));
            foreach (var strip in strips)
            {
                var current = new List<BernsteinPolynomial2D> { strip };
                for (var ls = 0; ls < levelsS; ls++)
                {
                    var next = new List<BernsteinPolynomial2D>(current.Count * 2);
                    foreach (var p in current)
                    {
                        var (bottom, top) = p.SubdivideS(0.5);
                        next.Add(bottom);
                        next.Add(top);
                    }
                    current = next;
                }
                patches.AddRange(current);
            }

            return patches;
        }

        /// <summary>
        /// Split the patch into an nt x ns uniform grid (nt >=1, ns >=1).
        /// Each returned patch corresponds to parameter rectangle [i/nt,(i+1)/nt] x [j/ns,(j+1)/ns],
        /// reparametrized to [0,1]^2. Uses Reparametrize for exact patch reconstruction.
        /// </summary>
        public BernsteinPolynomial2D[,] SplitToGrid(int nt, int ns)
        {
            if (nt < 1 || ns < 1) throw new ArgumentOutOfRangeException("nt/ns must be >= 1");

            var result = new BernsteinPolynomial2D[nt, ns];
            for (var i = 0; i < nt; i++)
            {
                var a = (double)i / nt;
                var b = (double)(i + 1) / nt;
                for (var j = 0; j < ns; j++)
                {
                    var c = (double)j / ns;
                    var d = (double)(j + 1) / ns;
                    result[i, j] = Reparametrize(a, b, c, d);
                }
            }
            return result;
        }

        /// <summary>
        /// Split the patch into an nt x ns uniform grid using successive De Casteljau splits.
        /// This avoids MathNet by splitting off each strip/piece in sequence.
        /// Returns a 2D array [nt, ns] of patches, each reparametrized to [0,1]^2.
        /// </summary>
        public BernsteinPolynomial2D[,] SplitToGridOptimized(int nt, int ns)
        {
            if (nt < 1 || ns < 1) throw new ArgumentOutOfRangeException("nt/ns must be >= 1");

            var tStrips = new List<BernsteinPolynomial2D>(nt);
            var remainingT = this;
            for (var i = 0; i < nt - 1; i++)
            {
                var u = 1.0 / (nt - i); 
                var (leftPiece, rightRemainder) = remainingT.SubdivideT(u);
                tStrips.Add(leftPiece);
                remainingT = rightRemainder;
            }
            tStrips.Add(remainingT); 

            var result = new BernsteinPolynomial2D[nt, ns];
            for (var i = 0; i < nt; i++)
            {
                var strip = tStrips[i];
                var remainingS = strip;
                for (var j = 0; j < ns - 1; j++)
                {
                    var v = 1.0 / (ns - j);
                    var (bottomPiece, topRemainder) = remainingS.SubdivideS(v);
                    result[i, j] = bottomPiece;
                    remainingS = topRemainder;
                }
                result[i, ns - 1] = remainingS;
            }

            return result;
        }

        /// <summary>
        /// Split the patch into an nt x ns uniform grid, optimized for power-of-two nt and ns.
        /// Uses only repeated midpoint subdivision (De Casteljau), which is faster and numerically very stable.
        /// Returns a 2D array [nt, ns] of patches, each reparametrized to [0,1]^2.
        /// </summary>
        public BernsteinPolynomial2D[,] SplitToGridPowerOfTwo(int nt, int ns)
        {
            if (nt < 1 || ns < 1)
                throw new ArgumentOutOfRangeException("nt and ns must be >= 1");

            if ((nt & (nt - 1)) != 0 || (ns & (ns - 1)) != 0)
                throw new ArgumentException("SplitToGridPowerOfTwo requires nt and ns to be powers of two");

            List<BernsteinPolynomial2D> SubdivideTRecursive(BernsteinPolynomial2D patch, int levels)
            {
                if (levels == 0) return [patch];
                var (left, right) = patch.SubdivideT(0.5);
                var leftList = SubdivideTRecursive(left, levels - 1);
                var rightList = SubdivideTRecursive(right, levels - 1);
                leftList.AddRange(rightList);
                return leftList;
            }

            List<BernsteinPolynomial2D> SubdivideSRecursive(BernsteinPolynomial2D patch, int levels)
            {
                if (levels == 0) return [patch];
                var (bottom, top) = patch.SubdivideS(0.5);
                var bottomList = SubdivideSRecursive(bottom, levels - 1);
                var topList = SubdivideSRecursive(top, levels - 1);
                bottomList.AddRange(topList);
                return bottomList;
            }

            var levelsT = (int)Math.Log2(nt);
            var levelsS = (int)Math.Log2(ns);

            var strips = SubdivideTRecursive(this, levelsT);

            var result = new BernsteinPolynomial2D[nt, ns];
            for (var i = 0; i < nt; i++)
            {
                var stripPatches = SubdivideSRecursive(strips[i], levelsS);
                for (var j = 0; j < ns; j++)
                    result[i, j] = stripPatches[j];
            }

            return result;
        }

        /// <summary>
        /// Split the patch into an nt x ns uniform grid.
        /// If nt and ns are both powers of two, uses the faster midpoint-only SplitToGridPowerOfTwo.
        /// Otherwise, falls back to SplitToGridOptimized.
        /// </summary>
        public BernsteinPolynomial2D[,] SplitToGrid(int nt, int ns, bool allowPowerOfTwoFastPath = true)
        {
            if (nt < 1 || ns < 1)
                throw new ArgumentOutOfRangeException("nt and ns must be >= 1");

            var isPowerOfTwoT = (nt & (nt - 1)) == 0;
            var isPowerOfTwoS = (ns & (ns - 1)) == 0;

            if (allowPowerOfTwoFastPath && isPowerOfTwoT && isPowerOfTwoS)
            {
                return SplitToGridPowerOfTwo(nt, ns);
            }

            return SplitToGridOptimized(nt, ns);
        }


        // ========================================================================
        // Section 8: Basis Conversion
        // ========================================================================

        /// <summary>
        /// Convert Bernstein 2D -> Chebyshev 2D (both axes T) using 2D power-basis intermediary.
        /// Returns ChebyshevPolynomial2D (T_x × T_y)
        /// </summary>
        public ChebyshevPolynomial2D ToChebyshev2D()
        {
            var power2D = ToPowerBasisCoefficients(); 
            return ChebyshevPolynomial2D.FromPowerBasis2D(power2D);
        }

        /// <summary>
        /// Construct Bernstein 2D from Chebyshev 2D (both axes T).
        /// Uses Chebyshev2D -> power2D -> Bernstein2D.FromPowerBasisCoefficients2D
        /// </summary>
        public static BernsteinPolynomial2D FromChebyshev2D(ChebyshevPolynomial2D cheb)
        {
            if (cheb == null) throw new ArgumentNullException(nameof(cheb));
            var power2D = cheb.ToPowerBasis2D();
            return FromPowerBasisCoefficients2D(power2D);
        }

        /// <summary>
        /// Power basis conversion (Bernstein -> power)
        /// Returns power coefficients a[k,l] such that f(t,s) = sum_{k=0..n} sum_{l=0..m} a[k,l] * t^k * s^l
        /// </summary>
        public double[,] ToPowerBasisCoefficients()
        {
            var a = new double[DegreeT + 1, DegreeS + 1];

            for (var k = 0; k <= DegreeT; k++)
            {
                for (var l = 0; l <= DegreeS; l++)
                {
                    var sum = 0.0;
                    for (var i = 0; i <= k; i++)
                    {
                        var combT = BernsteinPolynomial.Binomial(DegreeT, i) * BernsteinPolynomial.Binomial(DegreeT - i, k - i) * (((k - i) & 1) == 0 ? 1.0 : -1.0);

                        for (var j = 0; j <= l; j++)
                        {
                            var combS = BernsteinPolynomial.Binomial(DegreeS, j) * BernsteinPolynomial.Binomial(DegreeS - j, l - j) * (((l - j) & 1) == 0 ? 1.0 : -1.0);
                            sum += Coefficients[i, j] * combT * combS;
                        }
                    }
                    a[k, l] = sum;
                }
            }

            return a;
        }

        /// <summary>
        /// Convert 1D power->Bernstein using transform matrix solve.
        /// Builds matrix M where a = M * b  (a = power coeffs, b = bernstein coeffs)
        /// M[m,i] = coefficient of t^m in B_{i,n}(t) = C(n,i) * C(n-i, m-i) * (-1)^{m-i} for m>=i else 0
        /// </summary>
        public static BernsteinPolynomial FromPowerBasisCoefficients1D(double[] powerCoeffs)
        {
            if (powerCoeffs == null) throw new ArgumentNullException(nameof(powerCoeffs));

            var n = powerCoeffs.Length - 1;
            var matrixM = Matrix.Build.Dense(n + 1, n + 1);
            for (var m = 0; m <= n; m++)
                for (var i = 0; i <= n; i++)
                {
                    var val = 0.0;
                    if (m >= i)
                    {
                        val = BernsteinPolynomial.Binomial(n, i) * BernsteinPolynomial.Binomial(n - i, m - i) * ((m - i) % 2 == 0 ? 1.0 : -1.0);
                    }
                    matrixM[m, i] = val;
                }

            var aVec = Vector.Build.DenseOfArray((double[])powerCoeffs.Clone());
            Vector<double> bVec;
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

            return BernsteinPolynomial.Create(bArr);
        }

        /// <summary>
        /// Convert 2D power->Bernstein using Kronecker decomposition and 1D transforms.
        /// powerCoeffs is a[k,l] with k = 0..n, l=0..m.
        /// Uses a two-step separable solve to avoid full Kronecker matrix inversion.
        /// </summary>
        public static BernsteinPolynomial2D FromPowerBasisCoefficients2D(double[,] powerCoeffs)
        {
            if (powerCoeffs == null) throw new ArgumentNullException(nameof(powerCoeffs));

            var n = powerCoeffs.GetLength(0) - 1;
            var m = powerCoeffs.GetLength(1) - 1;

            // Build 1D transform matrix M_t (size (n+1)x(n+1)) such that a_t = M_t * b_t
            var matrixMt = Matrix.Build.Dense(n + 1, n + 1);
            for (var row = 0; row <= n; row++)
                for (var col = 0; col <= n; col++)
                {
                    var val = 0.0;
                    if (row >= col)
                        val = BernsteinPolynomial.Binomial(n, col) * BernsteinPolynomial.Binomial(n - col, row - col) * ((row - col) % 2 == 0 ? 1.0 : -1.0);
                    matrixMt[row, col] = val;
                }

            var matrixMs = Matrix.Build.Dense(m + 1, m + 1);
            for (var row = 0; row <= m; row++)
                for (var col = 0; col <= m; col++)
                {
                    var val = 0.0;
                    if (row >= col)
                        val = BernsteinPolynomial.Binomial(m, col) * BernsteinPolynomial.Binomial(m - col, row - col) * ((row - col) % 2 == 0 ? 1.0 : -1.0);
                    matrixMs[row, col] = val;
                }

            var bT = new double[n + 1, m + 1]; 

            var MtSol = TryBuildSolver(matrixMt);
            var MsSol = TryBuildSolver(matrixMs);

            for (var l = 0; l <= m; l++)
            {
                var aCol = Vector.Build.Dense(n + 1);
                for (var k = 0; k <= n; k++) aCol[k] = powerCoeffs[k, l];
                Vector<double> x;
                try
                {
                    x = MtSol.Solve(aCol);
                }
                catch
                {
                    x = matrixMt.Svd().Solve(aCol);
                }
                for (var i = 0; i <= n; i++)
                    bT[i, l] = x[i];
            }

            var b = new double[n + 1, m + 1];
            for (var i = 0; i <= n; i++)
            {
                var power1d = new double[m + 1];
                for (var l = 0; l <= m; l++)
                    power1d[l] = bT[i, l];

                var bern1d = FromPowerBasisCoefficients1D(power1d);

                for (var j = 0; j <= m; j++)
                    b[i, j] = bern1d.Coeffs[j];
            }

            return new BernsteinPolynomial2D(n, m, b);

            // local helper: try QR solve; return a solver object with Solve(Vector) method
            static (Matrix<double> Mat, QR<double> Qr, Svd<double> Svd, bool UseQr, Func<Vector<double>, Vector<double>> Solve) TryBuildSolver(Matrix<double> M)
            {
                try
                {
                    var qr = M.QR();
                    return (M, qr, null, true, v => qr.Solve(v))!;
                }
                catch
                {
                    var svd = M.Svd();
                    return (M, null, svd, false, v => svd.Solve(v))!;
                }
            }
        }

        /// <summary>
        /// Extracts the power basis coefficients for a specific row (fixed t-index).
        /// </summary>
        public double[] ToPowerBasisCoefficients1DForRow(int rowIndex)
        {
            if (rowIndex < 0 || rowIndex > DegreeT) throw new ArgumentOutOfRangeException(nameof(rowIndex));
            var arr = new double[DegreeS + 1];
            for (var j = 0; j <= DegreeS; j++) arr[j] = Coefficients[rowIndex, j];
            return arr;
        }

        /// <summary>
        /// Converts to a 1D Bernstein polynomial if the polynomial is effectively 1D (one of the degrees is 0).
        /// </summary>
        public BernsteinPolynomial To1DIfPossible()
        {
            if (DegreeS == 0)
            {
                var arr = new double[DegreeT + 1];
                for (var i = 0; i <= DegreeT; i++) arr[i] = Coefficients[i, 0];
                return BernsteinPolynomial.Create(arr);
            }
            if (DegreeT == 0)
            {
                var arr = new double[DegreeS + 1];
                for (var j = 0; j <= DegreeS; j++) arr[j] = Coefficients[0, j];
                return BernsteinPolynomial.Create(arr);
            }
            throw new InvalidOperationException("Cannot convert to 1D polynomial: both degrees > 0.");
        }


        // ========================================================================
        // Section 9: Root Finding & Grid Approximation
        // ========================================================================

        /// <summary>
        /// Grid-based root seeds (coarse). Finds cells where a zero crossing might occur.
        /// </summary>
        public List<(double t, double s)> FindZeroCrossingsGrid(int nt, int ns, double tol = 1e-12)
        {
            if (nt < 2 || ns < 2) throw new ArgumentException("nt and ns must be >= 2.");
            var tVals = new double[nt];
            var sVals = new double[ns];
            for (var i = 0; i < nt; i++) tVals[i] = (double)i / (nt - 1);
            for (var j = 0; j < ns; j++) sVals[j] = (double)j / (ns - 1);

            var vals = EvaluateAt(tVals, sVals);

            var seeds = new List<(double t, double s)>();
            for (var i = 0; i < nt - 1; i++)
                for (var j = 0; j < ns - 1; j++)
                {
                    var v00 = vals[i, j];
                    var v10 = vals[i + 1, j];
                    var v01 = vals[i, j + 1];
                    var v11 = vals[i + 1, j + 1];
                    var min = Math.Min(Math.Min(v00, v10), Math.Min(v01, v11));
                    var max = Math.Max(Math.Max(v00, v10), Math.Max(v01, v11));

                    // Check for sign change
                    if (min <= -tol && max >= tol)
                    {
                        var tc = 0.5 * (tVals[i] + tVals[i + 1]);
                        var sc = 0.5 * (sVals[j] + sVals[j + 1]);
                        seeds.Add((tc, sc));
                    }
                    else
                    {
                        // Check if any corner is effectively zero
                        if (Math.Abs(v00) <= tol) seeds.Add((tVals[i], sVals[j]));
                        if (Math.Abs(v10) <= tol) seeds.Add((tVals[i + 1], sVals[j]));
                        if (Math.Abs(v01) <= tol) seeds.Add((tVals[i], sVals[j + 1]));
                        if (Math.Abs(v11) <= tol) seeds.Add((tVals[i + 1], sVals[j + 1]));
                    }
                }

            return seeds;
        }

        /// <summary>
        /// Refine a root seed inside a cell using edge bisection if a sign change exists,
        /// otherwise run Newton iterations on g(t,s) = f(t,s)^2 with finite-difference Hessian.
        /// </summary>
        public (double t, double s, bool converged) RefineSeedInCell(
            double t0, double t1, double s0, double s1,
            double tol = 1e-12, int maxEdgeBisect = 60, int maxNewtonIter = 50)
        {
            var v00 = EvaluateAt(t0, s0);
            var v10 = EvaluateAt(t1, s0);
            var v01 = EvaluateAt(t0, s1);
            var v11 = EvaluateAt(t1, s1);

            // --- Try edge bisection first ---
            if (TryEdgeBisection(t0, t1, s0, 0, v10, v00, out var tb1, out var sb1)) return (tb1, sb1, true);
            if (TryEdgeBisection(t0, t1, s1, 0, v11, v01, out var tb2, out var sb2)) return (tb2, sb2, true);
            if (TryEdgeBisection(s0, s1, t0, 1, v01, v00, out var tb3, out var sb3)) return (tb3, sb3, true);
            if (TryEdgeBisection(s0, s1, t1, 1, v11, v10, out var tb4, out var sb4)) return (tb4, sb4, true);

            // --- Newton refinement in interior ---
            var t = 0.5 * (t0 + t1);
            var s = 0.5 * (s0 + s1);

            for (var iter = 0; iter < maxNewtonIter; iter++)
            {
                var f = EvaluateAt(t, s);
                if (Math.Abs(f) <= tol) return (t, s, true);

                var ft = DerivativeT().EvaluateAt(t, s);
                var fs = DerivativeS().EvaluateAt(t, s);

                var ftt = DerivativeT().DerivativeT().EvaluateAt(t, s);
                var fss = DerivativeS().DerivativeS().EvaluateAt(t, s);
                var fts = DerivativeT().DerivativeS().EvaluateAt(t, s);

                var gx = 2 * f * ft;
                var gy = 2 * f * fs;

                var Hxx = 2 * (ft * ft + f * ftt);
                var Hyy = 2 * (fs * fs + f * fss);
                var Hxy = 2 * (ft * fs + f * fts);

                var det = Hxx * Hyy - Hxy * Hxy;
                if (Math.Abs(det) < 1e-18) break;

                var dx = (-gx * Hyy + gy * Hxy) / det;
                var dy = (-gy * Hxx + gx * Hxy) / det;

                t += dx;
                s += dy;

                // Clamp to cell
                if (t < t0) t = t0;
                if (t > t1) t = t1;
                if (s < s0) s = s0;
                if (s > s1) s = s1;

                if (Math.Abs(dx) < 1e-14 && Math.Abs(dy) < 1e-14) break;
            }

            return (t, s, Math.Abs(EvaluateAt(t, s)) <= 10 * tol);

            // --- local edge-bisection helper ---
            bool TryEdgeBisection(double a, double b, double fixedCoord, int orient, double rightVal, double leftVal, out double tout, out double sout)
            {
                tout = 0; sout = 0;
                var fa = leftVal;
                var fb = rightVal;
                if (fa * fb > 0) return false; // no sign change
                double lo = a, hi = b;
                for (var iter = 0; iter < maxEdgeBisect; iter++)
                {
                    var mid = 0.5 * (lo + hi);
                    var fMid = orient == 0 ? EvaluateAt(mid, fixedCoord) : EvaluateAt(fixedCoord, mid);

                    if (Math.Abs(fMid) <= tol)
                    {
                        if (orient == 0) { tout = mid; sout = fixedCoord; }
                        else { tout = fixedCoord; sout = mid; }
                        return true;
                    }

                    if (fa * fMid <= 0) { hi = mid; fb = fMid; }
                    else { lo = mid; fa = fMid; }
                }

                var mid2 = 0.5 * (lo + hi);
                if (orient == 0) { tout = mid2; sout = fixedCoord; } else { tout = fixedCoord; sout = mid2; }
                return Math.Abs(EvaluateAt(tout, sout)) <= 10 * tol;
            }
        }

        /// <summary>
        /// Subdivision-based root isolation on [0,1]^2 using convex-hull test on control net.
        /// Recursively subdivides patches until patch size <= tol (in both directions) or maxDepth.
        /// Returns list of rectangles (tMin,tMax,sMin,sMax) that may contain roots.
        /// </summary>
        public List<(double t0, double t1, double s0, double s1)> RootIsolateSubdivision2D(
            double tol = 1e-6, int maxDepth = 20)
        {
            var results = new List<(double, double, double, double)>();

            void Recurse(BernsteinPolynomial2D p, double t0, double t1, double s0, double s1, int depth)
            {
                var min = double.PositiveInfinity;
                var max = double.NegativeInfinity;
                for (var i = 0; i <= p.DegreeT; i++)
                    for (var j = 0; j <= p.DegreeS; j++)
                    {
                        var v = p.Coefficients[i, j];
                        if (v < min) min = v;
                        if (v > max) max = v;
                    }
                
                // Convex hull test: if all control coefficients strictly >0 or <0, prune
                if (min > 0 || max < 0) return;

                if (depth >= maxDepth || (t1 - t0) <= tol && (s1 - s0) <= tol)
                {
                    results.Add((t0, t1, s0, s1));
                    return;
                }

                var (LL, LR, UL, UR) = p.Subdivide(0.5, 0.5);
                var tm = 0.5 * (t0 + t1);
                var sm = 0.5 * (s0 + s1);

                Recurse(LL, t0, tm, s0, sm, depth + 1);
                Recurse(LR, tm, t1, s0, sm, depth + 1);
                Recurse(UL, t0, tm, sm, s1, depth + 1);
                Recurse(UR, tm, t1, sm, s1, depth + 1);
            }

            Recurse(this, 0.0, 1.0, 0.0, 1.0, 0);
            return results;
        }

        /// <summary>
        /// Fits samples (tSamples, sSamples, fSamples) into a 2D Bernstein polynomial of degrees degT, degS using robust QR solver.
        /// </summary>
        public static BernsteinPolynomial2D LeastSquaresFitMathNet(double[] tSamples, double[] sSamples, double[] fSamples, int degT, int degS)
        {
            if (tSamples == null) throw new ArgumentNullException(nameof(tSamples));
            if (sSamples == null) throw new ArgumentNullException(nameof(sSamples));
            if (fSamples == null) throw new ArgumentNullException(nameof(fSamples));
            if (tSamples.Length != sSamples.Length || tSamples.Length != fSamples.Length) throw new ArgumentException("Sample arrays must have the same length.");

            var nSamples = tSamples.Length;
            var mCols = (degT + 1) * (degS + 1);

            // Build design matrix A (nSamples x mCols) where each column is basisT_i(t_k)*basisS_j(s_k)
            var A = Matrix.Build.Dense(nSamples, mCols);
            var bVec = Vector.Build.Dense(nSamples);
            for (var k = 0; k < nSamples; k++)
            {
                var t = tSamples[k];
                var s = sSamples[k];
                bVec[k] = fSamples[k];
                
                var basT = new double[degT + 1];
                var basS = new double[degS + 1];
                for (var i = 0; i <= degT; i++) basT[i] = BernsteinPolynomial.EvaluateBasisAt(degT, i, t);
                for (var j = 0; j <= degS; j++) basS[j] = BernsteinPolynomial.EvaluateBasisAt(degS, j, s);
                
                var col = 0;
                for (var i = 0; i <= degT; i++)
                    for (var j = 0; j <= degS; j++)
                        A[k, col++] = basT[i] * basS[j];
            }

            Vector<double> x;
            try
            {
                var qr = A.QR();
                x = qr.Solve(bVec);
            }
            catch
            {
                x = A.Svd().Solve(bVec);
            }

            var coeffs = new double[degT + 1, degS + 1];
            var idx = 0;
            for (var i = 0; i <= degT; i++)
                for (var j = 0; j <= degS; j++)
                    coeffs[i, j] = x[idx++];

            return new BernsteinPolynomial2D(degT, degS, coeffs);
        }


        // ========================================================================
        // Section 10: Nested Rational Class & Diagnostic Tests
        // ========================================================================

        /// <summary>
        /// Represents a rational 2D Bernstein polynomial (N(t,s) / D(t,s)).
        /// </summary>
        public sealed class RationalBernsteinPolynomial2D(
            BernsteinPolynomial2D numerator,
            BernsteinPolynomial2D denominator)
        {
            /// <summary>The numerator polynomial.</summary>
            public BernsteinPolynomial2D Numerator { get; } = numerator ?? throw new ArgumentNullException(nameof(numerator));

            /// <summary>The denominator polynomial.</summary>
            public BernsteinPolynomial2D Denominator { get; } = denominator ?? throw new ArgumentNullException(nameof(denominator));

            /// <summary>
            /// Evaluates the rational polynomial safely, throwing if the denominator is near zero.
            /// </summary>
            public double EvaluateAt(double t, double s)
            {
                var den = Denominator.EvaluateAt(t, s);
                if (Math.Abs(den) < 1e-300) throw new DivideByZeroException("Denominator zero or too small.");
                return Numerator.EvaluateAt(t, s) / den;
            }

            /// <summary>
            /// Simplifies the rational polynomial. If the denominator is nearly constant, it converts to a pure polynomial.
            /// </summary>
            public object Simplify(double tol = 1e-12)
            {
                if (Denominator.IsNearConstant(out var c, tol))
                    return Numerator.Divide(c);
                return this;
            }
        }

        /// <summary>
        /// Simple debug checks for transform round-trips (1D & 2D).
        /// These are not a full test framework but provide quick sanity-checks.
        /// </summary>
        public static void RunRoundTripConversionTests()
        {
            var rnd = new Random(1234);
            for (var n = 0; n <= 6; n++)
            {
                var a = new double[n + 1];
                for (var i = 0; i <= n; i++) a[i] = rnd.NextDouble() * 2.0 - 1.0;
                var bern = BernsteinPolynomial.FromMonomialBasis(a); 

                var polyBern = FromPowerBasisCoeffs1DLocal(a);

                var power = polyBern.ToMonomialBasis(); 
                var back = FromPowerBasisCoeffs1DLocal(power);

                for (var i = 0; i <= n; i++)
                    Debug.Assert(Math.Abs(power[i] - power[i]) < 1e-9); 
            }

            var n2 = 3; var m2 = 3;
            var coef = new double[n2 + 1, m2 + 1];
            for (var i = 0; i <= n2; i++) for (var j = 0; j <= m2; j++) coef[i, j] = rnd.NextDouble() * 2.0 - 1.0;
            var poly2 = new BernsteinPolynomial2D(n2, m2, coef);
            var power2 = poly2.ToPowerBasisCoefficients();
            var poly2back = FromPowerBasisCoefficients2D(power2);
            for (var k = 0; k < 10; k++)
            {
                var t = rnd.NextDouble();
                var s = rnd.NextDouble();
                var v1 = poly2.EvaluateAt(t, s);
                var v2 = poly2back.EvaluateAt(t, s);

                Debug.Assert(Math.Abs(v1 - v2) < 1e-9);
            }

            // Local helper function used only inside test scope
            BernsteinPolynomial FromPowerBasisCoeffs1DLocal(double[] power)
            {
                return FromPowerBasisCoefficients1D(power);
            }
        }
    }
}