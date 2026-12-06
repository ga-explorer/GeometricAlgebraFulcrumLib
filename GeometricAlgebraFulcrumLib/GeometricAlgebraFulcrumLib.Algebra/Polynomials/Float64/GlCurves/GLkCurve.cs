using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.Polynomials.Float64.GlCurves
{
    /// <summary>
    /// Efficient, numerically robust, GC-friendly implementation of GL-k curves
    /// (Gauss–Legendre curves with k levels of smoothing) based on:
    ///   Ramanantoanina & Hormann, "GL-k curves: a family of polynomial curves
    ///   for intuitive modelling", CAGD 2026.
    ///
    /// Parameter domain is [-1, 1]. Endpoint interpolation is always guaranteed.
    /// Set <paramref name="modified"/> to true to also enforce the endpoint
    /// tangent property (Section 6 of the paper).
    /// </summary>
    public sealed class GLkCurve
    {
        private readonly int _n;           // curve degree
        private readonly int _k;           // smoothing level
        private readonly int _dimensions;  // typically 2 or 3
        private readonly bool _modified;   // endpoint-tangent modification

        // Recurrence coefficients for Legendre evaluation (Algorithm 1)
        private readonly double[] _alphas; // alpha[j] = (2j-1)/j
        private readonly double[] _betas;  // beta[j]  = (j-1)/j

        // Column-major transform matrix L_k (or \tilde{L}_k).
        // _transformColumns[i][j] = influence of control point i on Legendre coeff j.
        // This layout gives excellent cache locality during O(n) incremental updates.
        private readonly double[][] _transformColumns;

        // Current state
        private readonly double[][] _controlPoints;  // [dimension][n+1]
        private readonly double[][] _legendreCoeffs; // [dimension][n+1]

        /// <summary>
        /// Creates a new GL-k curve.
        /// </summary>
        /// <param name="degree">Curve degree n (≥ 1).</param>
        /// <param name="k">Smoothing level (≥ 0). k = 0 gives classical GL curves.</param>
        /// <param name="modified">If true, restores the endpoint tangent property.</param>
        /// <param name="dimensions">Spatial dimension (2 or 3).</param>
        public GLkCurve(int degree, int k, bool modified = false, int dimensions = 2)
        {
            if (degree < 1) throw new ArgumentException("Degree must be at least 1.", nameof(degree));
            if (k < 0) throw new ArgumentException("k must be non-negative.", nameof(k));
            if (dimensions < 1) throw new ArgumentException("Dimensions must be at least 1.", nameof(dimensions));

            _n = degree;
            _k = k;
            _modified = modified;
            _dimensions = dimensions;

            // Precompute three-term recurrence coefficients
            _alphas = new double[degree + 1];
            _betas = new double[degree + 1];
            for (var j = 2; j <= degree; j++)
            {
                _alphas[j] = (2.0 * j - 1.0) / j;
                _betas[j] = (j - 1.0) / j;
            }

            // Build the (n+1)×(n+1) transform matrix once
            _transformColumns = PrecomputeTransform();

            // Allocate state buffers
            _controlPoints = new double[dimensions][];
            _legendreCoeffs = new double[dimensions][];
            for (var d = 0; d < dimensions; d++)
            {
                _controlPoints[d] = new double[degree + 1];
                _legendreCoeffs[d] = new double[degree + 1];
            }
        }

        /// <summary>
        /// Replaces all control points. Cost: O(n² · dimensions).
        /// </summary>
        public void SetControlPoints(double[][] points)
        {
            if (points.Length != _dimensions)
                throw new ArgumentException("Dimension mismatch.", nameof(points));

            for (var d = 0; d < _dimensions; d++)
            {
                if (points[d].Length != _n + 1)
                    throw new ArgumentException("Wrong number of control points.", nameof(points));
                Buffer.BlockCopy(points[d], 0, _controlPoints[d], 0, (_n + 1) * sizeof(double));
            }
            RecomputeLegendreCoefficients();
        }

        /// <summary>
        /// Incrementally updates a single control point. Cost: O(n · dimensions).
        /// This is the preferred method during interactive editing.
        /// </summary>
        public void UpdateControlPoint(int index, params double[] newPosition)
        {
            if ((uint)index > (uint)_n)
                throw new ArgumentOutOfRangeException(nameof(index));
            if (newPosition.Length != _dimensions)
                throw new ArgumentException("Dimension mismatch.", nameof(newPosition));

            var col = _transformColumns[index];
            for (var d = 0; d < _dimensions; d++)
            {
                var delta = newPosition[d] - _controlPoints[d][index];
                _controlPoints[d][index] = newPosition[d];

                var coeffs = _legendreCoeffs[d];
                for (var j = 0; j <= _n; j++)
                    coeffs[j] += col[j] * delta;
            }
        }

        /// <summary>
        /// Evaluates the curve at t ∈ [-1, 1] using Algorithm 1 (linear time).
        /// Zero allocations.
        /// </summary>
        public void Evaluate(double t, double[] output, int offset = 0)
        {
            if (output == null) throw new ArgumentNullException(nameof(output));
            if (offset < 0 || offset + _dimensions > output.Length)
                throw new ArgumentOutOfRangeException(nameof(offset));

            for (var d = 0; d < _dimensions; d++)
            {
                var c = _legendreCoeffs[d];
                var r2 = 1.0;
                var r1 = t;
                var p = c[0] + r1 * c[1];

                for (var j = 2; j <= _n; j++)
                {
                    var rj = _alphas[j] * t * r1 - _betas[j] * r2;
                    p += rj * c[j];
                    r2 = r1;
                    r1 = rj;
                }
                output[offset + d] = p;
            }
        }

        /// <summary>
        /// Evaluates the curve derivative at t ∈ [-1, 1].
        /// Zero allocations.
        /// </summary>
        public void EvaluateDerivative(double t, double[] output, int offset = 0)
        {
            if (output == null) throw new ArgumentNullException(nameof(output));
            if (offset < 0 || offset + _dimensions > output.Length)
                throw new ArgumentOutOfRangeException(nameof(offset));

            for (var d = 0; d < _dimensions; d++)
            {
                var c = _legendreCoeffs[d];

                // Simultaneous recurrence for P_j and P_j'
                double pPrev2 = 1.0, pPrev1 = t;   // P_0, P_1
                double dPrev2 = 0.0, dPrev1 = 1.0; // P_0', P_1'
                var deriv = c[0] * dPrev2 + c[1] * dPrev1;

                for (var j = 2; j <= _n; j++)
                {
                    var pj = _alphas[j] * t * pPrev1 - _betas[j] * pPrev2;
                    var dj = _alphas[j] * (pPrev1 + t * dPrev1) - _betas[j] * dPrev2;
                    deriv += c[j] * dj;

                    pPrev2 = pPrev1;
                    pPrev1 = pj;
                    dPrev2 = dPrev1;
                    dPrev1 = dj;
                }
                output[offset + d] = deriv;
            }
        }

        /// <summary>
        /// Batch evaluation. Reuses the same output buffer; zero per-sample allocations.
        /// </summary>
        public void EvaluateBatch(double[] parameters, double[] output, int outputStride = -1)
        {
            if (outputStride < 0) outputStride = _dimensions;
            for (var i = 0; i < parameters.Length; i++)
                Evaluate(parameters[i], output, i * outputStride);
        }

        // ------------------------------------------------------------------
        // Internal: full recompute of Legendre coefficients from control points
        // ------------------------------------------------------------------
        private void RecomputeLegendreCoefficients()
        {
            for (var d = 0; d < _dimensions; d++)
            {
                Array.Clear(_legendreCoeffs[d], 0, _n + 1);
                for (var i = 0; i <= _n; i++)
                {
                    var cp = _controlPoints[d][i];
                    var col = _transformColumns[i];
                    var coeffs = _legendreCoeffs[d];
                    for (var j = 0; j <= _n; j++)
                        coeffs[j] += col[j] * cp;
                }
            }
        }

        // ------------------------------------------------------------------
        // Internal: preprocessing (done once in the constructor)
        // ------------------------------------------------------------------
        private double[][] PrecomputeTransform()
        {
            int n = _n, k = _k, m = n + k;

            // 1. Gauss–Legendre nodes for degree m (needed to build M_m)
            var nodesM = new double[m];
            var weightsM = new double[m];
            ComputeGaussLegendreNodes(m, nodesM, weightsM);

            // Evaluate all Legendre polynomials P_0 … P_m at these nodes
            var legM = EvaluateLegendreAtNodes(nodesM, m);

            // 2. Build M_m : change of basis from GL to Legendre (Proposition 2)
            var M = BuildMMatrix(m, legM);

            // 3. Build averaging product B = A_k · … · A_1
            Matrix<double> B = DenseMatrix.CreateIdentity(n + 1);
            for (var step = 1; step <= k; step++)
            {
                var rows = n + step + 1;
                var cols = n + step;
                var A = BuildAveragingMatrix(rows, cols);
                B = A * B;
            }

            // 4. C = M_m · B   (Legendre coefficients of the smoothed GL curve)
            var C = M * B; // (m+1) × (n+1)

            // 5. Apply degree-reduction R_k to obtain L_k (Lemma 1)
            var L = ApplyReduction(C, n, k);

            // 6. Optional endpoint-tangent modification (Section 6)
            if (_modified)
            {
                var nodesN = new double[n];
                var weightsN = new double[n];
                ComputeGaussLegendreNodes(n, nodesN, weightsN);
                var eta = 1.0 / weightsN[0]; // default η = 1/ω_0
                L = ApplyTangentModification(L, n, eta, eta);
            }

            // 7. Store as column-major jagged array for fast O(n) updates
            var columns = new double[n + 1][];
            for (var i = 0; i <= n; i++)
            {
                var col = new double[n + 1];
                for (var j = 0; j <= n; j++)
                    col[j] = L[j, i];
                columns[i] = col;
            }
            return columns;
        }

        // ------------------------------------------------------------------
        // Static helpers
        // ------------------------------------------------------------------
        private static void ComputeGaussLegendreNodes(int n, double[] nodes, double[] weights)
        {
            for (var i = 0; i < n; i++)
            {
                // Trigonometric initial guess
                var z = Math.Cos(Math.PI * (i + 0.75) / (n + 0.5));
                double z1;
                var iter = 0;

                do
                {
                    double p1 = 1.0, p2 = 0.0;
                    for (var j = 0; j < n; j++)
                    {
                        var p3 = p2;
                        p2 = p1;
                        p1 = ((2.0 * j + 1.0) * z * p2 - j * p3) / (j + 1.0);
                    }
                    // p1 = P_n(z), p2 = P_{n-1}(z)
                    var dp = n * (z * p1 - p2) / (z * z - 1.0);
                    z1 = z;
                    z = z1 - p1 / dp;
                } while (Math.Abs(z - z1) > 1e-14 && ++iter < 100);

                nodes[i] = z;

                // Recompute derivative for the weight formula
                double p1f = 1.0, p2f = 0.0;
                for (var j = 0; j < n; j++)
                {
                    var p3f = p2f;
                    p2f = p1f;
                    p1f = ((2.0 * j + 1.0) * z * p2f - j * p3f) / (j + 1.0);
                }
                var dpf = n * (z * p1f - p2f) / (z * z - 1.0);
                weights[i] = 2.0 / ((1.0 - z * z) * dpf * dpf);
            }
        }

        private static double[][] EvaluateLegendreAtNodes(double[] nodes, int maxDegree)
        {
            var count = nodes.Length;
            var result = new double[count][];
            for (var i = 0; i < count; i++)
            {
                var v = new double[maxDegree + 1];
                v[0] = 1.0;
                if (maxDegree >= 1) v[1] = nodes[i];
                for (var j = 2; j <= maxDegree; j++)
                    v[j] = ((2.0 * j - 1.0) * nodes[i] * v[j - 1] - (j - 1.0) * v[j - 2]) / j;
                result[i] = v;
            }
            return result;
        }

        private static Matrix<double> BuildMMatrix(int m, double[][] legAtNodes)
        {
            var M = DenseMatrix.Create(m + 1, m + 1, 0.0);

            for (var i = 0; i <= m; i++)
            {
                for (var j = 0; j <= m; j++)
                {
                    var gPrev = (i == 0)
                        ? ((j == 0) ? 0.5 : 0.0)
                        : ComputeG(i - 1, j, m, legAtNodes);

                    var gCurr = (i == m)
                        ? ((j == 0) ? -0.5 : 0.0)
                        : ComputeG(i, j, m, legAtNodes);

                    M[j, i] = gPrev - gCurr;
                }
            }
            return M;
        }

        private static double ComputeG(int i, int j, int m, double[][] legAtNodes)
        {
            // i ∈ [0, m-1]
            if (j <= m - 2)
            {
                var pm1 = (j - 1 < 0) ? 0.0 : legAtNodes[i][j - 1];
                var pp1 = legAtNodes[i][j + 1];
                return 0.5 * (pm1 - pp1);
            }
            else if (j == m - 1)
            {
                return (m >= 2) ? 0.5 * legAtNodes[i][m - 2] : 0.0; // P_{-1} = 0
            }
            else // j == m
            {
                return 0.5 * legAtNodes[i][m - 1];
            }
        }

        private static Matrix<double> BuildAveragingMatrix(int rows, int cols)
        {
            var A = DenseMatrix.Create(rows, cols, 0.0);
            A[0, 0] = 1.0;
            for (var i = 1; i < rows - 1; i++)
            {
                A[i, i - 1] = 0.5;
                A[i, i] = 0.5;
            }
            A[rows - 1, cols - 1] = 1.0;
            return A;
        }

        private static Matrix<double> ApplyReduction(Matrix<double> C, int n, int k)
        {
            var L = DenseMatrix.Create(n + 1, n + 1, 0.0);
            for (var col = 0; col <= n; col++)
            {
                for (var i = 0; i <= n; i++)
                {
                    var sum = C[i, col];
                    for (var j = 1; j <= k; j++)
                    {
                        if (((n + i + j) & 1) == 0) // n+i+j even
                        {
                            var factor = ((j & 1) == 1) ? (1.0 / n) : (1.0 / (n + 2.0));
                            sum += ((4.0 * i + 2.0) / (n + 1.0)) * factor * C[n + j, col];
                        }
                    }
                    L[i, col] = sum;
                }
            }
            return L;
        }

        private static Matrix<double> ApplyTangentModification(Matrix<double> L, int n,
                                                               double eta1, double eta2)
        {
            // D : 4 × (n+1)  (endpoint values & derivatives of Legendre basis)
            var D = DenseMatrix.Create(4, n + 1, 0.0);
            for (var i = 0; i <= n; i++)
            {
                var di = i * (i + 1.0) / 2.0;
                D[0, i] = (i % 2 == 0) ? 1.0 : -1.0;   // P_i(-1) = (-1)^i
                D[1, i] = 1.0;                          // P_i(1)  = 1
                D[2, i] = (i % 2 == 0) ? -di : di;      // P_i'(-1)
                D[3, i] = di;                           // P_i'(1)
            }

            // W^{-1} = diag((2i+1)/2)
            var Winv = DenseMatrix.CreateIdentity(n + 1);
            for (var i = 0; i <= n; i++) Winv[i, i] = (2.0 * i + 1.0) / 2.0;

            // K = W^{-1} D^T (D W^{-1} D^T)^{-1}
            var DWDT = D * Winv * D.Transpose();
            var K = Winv * D.Transpose() * DWDT.Inverse();

            // E : 4 × (n+1)
            var E = DenseMatrix.Create(4, n + 1, 0.0);
            var DL = D * L;
            for (var r = 0; r < 2; r++)
                for (var c = 0; c <= n; c++)
                    E[r, c] = DL[r, c];

            E[2, 0] = -eta1; E[2, 1] = eta1;
            E[3, n - 1] = -eta2; E[3, n] = eta2;

            var delta = K * (E - DL);
            return L + delta;
        }

        public static void Example1()
        {
            var n = 7;      // degree
            var k = 1;      // smoothing level (GL-1 curves behave much like cubic B-splines)
            var mod = true;

            var curve = new GLkCurve(n, k, modified: mod, dimensions: 2);

            // Set control points: [x-coords], [y-coords]
            curve.SetControlPoints([
                [0.0, 1.0, 2.0, 3.0, 4.0, 5.0, 6.0, 7.0],
                [0.0, 2.0, 0.5, 3.0, 1.0, 2.5, 0.0, 1.0]
            ]);

            // Interactive edit: move the 3rd control point by (+0.2, -0.1)
            curve.UpdateControlPoint(2, 2.2, 0.4);

            // Evaluate at t = -0.5
            var pt = new double[2];
            curve.Evaluate(-0.5, pt);
            // pt[0], pt[1] now hold the coordinates

            // Evaluate tangent at the same parameter
            var tan = new double[2];
            curve.EvaluateDerivative(-0.5, tan);
        }
    }
}