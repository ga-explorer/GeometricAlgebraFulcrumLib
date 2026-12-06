using System.Runtime.CompilerServices;
using FluentAssertions;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;
// ReSharper disable SwapViaDeconstruction
// ReSharper disable InconsistentNaming

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions;

using RealMatrix = Matrix<double>;

/// <summary>
/// Computes the hyperbolic (J-orthogonal) Schur decomposition of matrices associated with
/// the indefinite orthogonal group O(p, q): M = H·T·H⁻¹, where the Schur vectors H are
/// J-orthogonal (Hᵀ·J_orig·H = J_final for the signature diagonals J_orig, J_final with
/// entries ±1) and T is upper quasi-triangular (real Schur form with 1×1 and 2×2 diagonal
/// blocks). The matrix is first reduced to J-Hessenberg form by hyperbolic Givens similarity
/// transforms, after which a single-shift HR iteration deflates the eigenvalues.
/// </summary>
public static class HyperbolicSchurReduction
{
    /// <summary>
    /// Configuration of the hyperbolic Schur reduction: the signature of the indefinite
    /// metric, the tolerances and the iteration budget.
    /// </summary>
    public sealed class Config
    {
        /// <summary>
        /// Base tolerance of the computation: used for the deflation tests of the HR iteration
        /// and for zeroing negligible entries of the final factor T.
        /// Default: Float64Utils.DefaultTolerance.
        /// </summary>
        public double Tolerance { get; set; } = Float64Utils.DefaultTolerance;

        /// <summary>
        /// Diagonal of the signature matrix J (e.g. +1 for spatial and −1 for temporal
        /// dimensions). Its length must equal the matrix dimension n.
        /// </summary>
        public double[] Signature { get; set; } = [];

        /// <summary>
        /// Iteration budget per eigenvalue: the HR iteration performs at most MaxIter·n
        /// single-shift steps in total. Default: 300.
        /// </summary>
        public int MaxIter { get; set; } = 300;

        /// <summary>
        /// Tolerance for guarding the construction of hyperbolic rotations against numerical
        /// breakdown (division by a near-zero hyperbolic norm). Default: 1e-12.
        /// </summary>
        public double BreakdownTolerance { get; set; } = 1e-12;

        /// <summary>
        /// Returns the tolerance scaled by the problem dimension:
        /// Tolerance·max(1, dimension/10).
        /// </summary>
        /// <param name="dimension">The matrix dimension n.</param>
        /// <returns>Tolerance·max(1, dimension/10).</returns>
        public double GetTolerance(int dimension)
        {
            return Tolerance * Math.Max(1, dimension / 10.0);
        }
    }

    /// <summary>
    /// Outcome of a hyperbolic Schur decomposition M = H·T·H⁻¹: the J-orthogonal Schur
    /// vectors H, the upper quasi-triangular factor T, the final (possibly permuted)
    /// signature, the originating configuration and a convergence flag.
    /// </summary>
    /// <param name="config">The configuration that produced this result.</param>
    /// <param name="success">True if the HR iteration converged.</param>
    /// <param name="h">The matrix of Schur vectors H.</param>
    /// <param name="t">The upper quasi-triangular factor T.</param>
    /// <param name="finalSignature">The signature diagonal after all axis permutations.</param>
    public sealed class Result(Config config, bool success, RealMatrix h, RealMatrix t, double[] finalSignature)
    {
        /// <summary>
        /// The configuration that produced this result.
        /// </summary>
        public Config Config { get; } = config;

        /// <summary>
        /// Tolerance of the computation; equals Config.Tolerance.
        /// </summary>
        public double Tolerance => Config.Tolerance;

        /// <summary>
        /// True if the HR iteration converged within the MaxIter·n step budget; if false,
        /// T is not (fully) quasi-triangular and the result should not be used.
        /// </summary>
        public bool Success { get; } = success;

        /// <summary>
        /// The matrix H of Schur vectors; J-orthogonal: Hᵀ·J_orig·H = J_final with
        /// J_orig = diag(Config.Signature) and J_final = diag(FinalSignature).
        /// </summary>
        public RealMatrix SchurVectors { get; } = h;

        /// <summary>
        /// The upper quasi-triangular factor T (real Schur form); M = H·T·H⁻¹.
        /// </summary>
        public RealMatrix QuasiTriangularMatrix { get; } = t;

        /// <summary>
        /// The signature diagonal after resolving time-like vectors; H maps J_orig onto J_final.
        /// </summary>
        public double[] FinalSignature { get; } = finalSignature;

        /// <summary>
        /// Asserts the defining properties of the decomposition for the original matrix M:
        /// J-orthogonality ‖Hᵀ·J_orig·H − J_final‖∞ &lt; GetTolerance(n), reconstruction
        /// ‖H·T·H⁻¹ − M‖∞ &lt; GetTolerance(n) with H⁻¹ = J_final·Hᵀ·J_orig, and upper
        /// quasi-triangularity max |T[i, j]| over i ≥ j + 2 &lt; Tolerance.
        /// </summary>
        /// <param name="matrix">The original matrix M that was decomposed.</param>
        /// <exception cref="FluentAssertions.Execution.AssertionFailedException">
        /// Thrown when any of the three assertions fails.
        /// </exception>
        public void Validate(RealMatrix matrix)
        {
            var n = SchurVectors.RowCount;
            var H = SchurVectors;
            var T = QuasiTriangularMatrix;

            // Signature diagonals of the original and of the final (permuted) metric.
            var J_orig = DenseMatrix.CreateDiagonal(n, n, i => Config.Signature[i]);
            var J_final = DenseMatrix.CreateDiagonal(n, n, i => FinalSignature[i]);

            // Check 1: H must be J-orthogonal, mapping the initial signature to the final one.
            var hOrthogonalityError = (H.Transpose() * J_orig * H - J_final).InfinityNorm();
            hOrthogonalityError.Should().BeLessThan(
                Config.GetTolerance(n),
                $"Schur vectors H must be J-orthogonal, mapping the initial signature to the final signature."
            );

            // Check 2: H·T·H⁻¹ must recover M, with H⁻¹ = J_final·Hᵀ·J_orig.
            var H_inv = J_final * H.Transpose() * J_orig;
            var recoveryError = (H * T * H_inv - matrix).InfinityNorm();
            recoveryError.Should().BeLessThan(
                Config.GetTolerance(n),
                $"Hyperbolic Schur decomposition H * T * H^-1 must recover the original matrix M."
            );

            // Check 3: every entry below the first sub-diagonal (i ≥ j + 2) must be negligible.
            double subDiagError = 0.0;
            for (int j = 0; j < n - 2; j++)
            for (int i = j + 2; i < n; i++)
            {
                subDiagError = Math.Max(subDiagError, Math.Abs(T[i, j]));
            }

            subDiagError.Should().BeLessThan(
                Tolerance,
                $"Hyperbolic Schur matrix T must be upper quasi-triangular."
            );
        }
    }

    /// <summary>
    /// Computes the hyperbolic Schur decomposition M = H·T·H⁻¹ via the HR algorithm: H is
    /// J-orthogonal with respect to the signature carried by the configuration and T is upper
    /// quasi-triangular.
    /// </summary>
    /// <param name="matrix">The real square matrix M to decompose; it is not modified.</param>
    /// <param name="config">The signature and tolerances of the indefinite metric.</param>
    /// <returns>The decomposition result; check Success before using H and T.</returns>
    /// <exception cref="ArgumentException">Thrown when the signature length does not equal
    /// the matrix dimension.</exception>
    public static Result HyperbolicSchur(this RealMatrix matrix, Config config)
    {
        var n = matrix.RowCount;
        // The signature must supply one entry (+1 or −1) per matrix axis.
        if (config.Signature.Length != n)
            throw new ArgumentException("Signature array length must match matrix dimensions.");

        // Copy M into a dense column-major T so the backing array can be mutated directly;
        // H starts as the identity and accumulates the right factors of all transforms.
        var T = DenseMatrix.OfMatrix(matrix);
        var H = DenseMatrix.CreateIdentity(n);

        // Working copy of the signature: axis swaps during the reduction exchange its entries.
        var J = (double[])config.Signature.Clone();

        // Column-major backing arrays enabling the fast rotation path.
        var tArr = T.AsColumnMajorArray();
        var hArr = H.AsColumnMajorArray();

        // Stage 1: reduce T to J-Hessenberg form; stage 2: deflate by single-shift HR steps.
        ReduceToHessenberg(T, tArr, H, hArr, J, config.BreakdownTolerance);
        bool success = PerformHRIteration(T, tArr, H, hArr, J, config);

        // Zero negligible entries so that the quasi-triangular structure of T is exact.
        T.RemoveSmallScalars(config.Tolerance);

        return new Result(config, success, H, T, J);
    }

    /// <summary>
    /// Computes the hyperbolic Schur decomposition M = H·T·H⁻¹ for the given signature and
    /// base tolerance; equivalent to the Config-based overload with
    /// Config { Tolerance = tolerance, Signature = signature }.
    /// </summary>
    /// <param name="matrix">The real square matrix M to decompose; it is not modified.</param>
    /// <param name="signature">The signature diagonal J of the indefinite metric (+1/−1 per axis).</param>
    /// <param name="tolerance">The base convergence tolerance.</param>
    /// <returns>The decomposition result; check Success before using H and T.</returns>
    /// <exception cref="ArgumentException">Thrown when the signature length does not equal
    /// the matrix dimension.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result HyperbolicSchur(this RealMatrix matrix, double[] signature, double tolerance)
    {
        return HyperbolicSchur(
            matrix,
            new Config { Tolerance = tolerance, Signature = signature }
        );
    }


    /// <summary>
    /// Reduces T to upper J-Hessenberg form (all entries below the first sub-diagonal zero)
    /// by a sequence of hyperbolic Givens similarity transforms, accumulating them into H.
    /// </summary>
    /// <param name="T">The matrix being reduced; updated in place.</param>
    /// <param name="tArr">Column-major backing array of T, or null for the dense path.</param>
    /// <param name="H">The accumulator of Schur vectors; updated in place.</param>
    /// <param name="hArr">Column-major backing array of H, or null for the dense path.</param>
    /// <param name="J">The working signature; its entries are swapped by axis permutations.</param>
    /// <param name="tol">Breakdown tolerance forwarded to each Givens step.</param>
    private static void ReduceToHessenberg(RealMatrix T, double[]? tArr, RealMatrix H, double[]? hArr, double[] J, double tol)
    {
        int n = T.RowCount;
        // Outer loop over the columns k = 0, ..., n−3, the only columns with entries below the
        // first sub-diagonal. Inner loop bottom-up over the rows i = n−1, ..., k+2: each step
        // applies the Givens transform in the (i−1, i) plane that zeroes T[i, k] against
        // T[i−1, k], together with the matching column transform (columns i−1, i) completing
        // the similarity, which is accumulated into H. The bottom-up order matters: a rotation
        // only mixes rows i−1 and i, so the entries T[i+1, k], ..., T[n−1, k] zeroed by the
        // earlier steps remain untouched.
        for (int k = 0; k < n - 2; k++)
        for (int i = n - 1; i > k + 1; i--)
            ApplyHyperbolicGivens(T, tArr, H, hArr, J, i - 1, i, k, tol);
    }

    /// <summary>
    /// Drives the single-shift HR iteration on the J-Hessenberg matrix T, deflating converged
    /// 1×1 and 2×2 blocks from the bottom until the matrix is quasi-triangular. Every rotation
    /// is applied as a similarity transform T ← G⁻¹·T·G and accumulated as H ← H·G.
    /// </summary>
    /// <param name="T">The J-Hessenberg matrix; updated in place.</param>
    /// <param name="tArr">Column-major backing array of T, or null for the dense path.</param>
    /// <param name="H">The accumulator of Schur vectors; updated in place.</param>
    /// <param name="hArr">Column-major backing array of H, or null for the dense path.</param>
    /// <param name="J">The working signature; its entries are swapped by axis permutations.</param>
    /// <param name="config">Tolerances and iteration budget.</param>
    /// <returns>True if all eigenvalues deflated within MaxIter·n iterations; false on stagnation.</returns>
    private static bool PerformHRIteration(RealMatrix T, double[]? tArr, RealMatrix H, double[]? hArr, double[] J, Config config)
    {
        int n = T.RowCount;
        // Global step budget: MaxIter steps per eigenvalue.
        int maxIter = config.MaxIter * n;
        int iterations = 0;
        // m is the last row/column of the active trailing block; converged eigenvalues are
        // deflated away from the bottom.
        int m = n - 1;

        while (m >= 1)
        {
            // Iteration budget exhausted: report failure to the caller.
            if (iterations > maxIter) return false;

            // Deflation test on T[m, m−1]: when the connector is negligible relative to its
            // neighboring diagonal entries, |T[m, m−1]| ≤ Tolerance·(|T[m−1, m−1]| + |T[m, m]|),
            // the trailing 1×1 block has converged; zero the connector and deflate one row.
            if (Math.Abs(T[m, m - 1]) <= config.Tolerance * (Math.Abs(T[m - 1, m - 1]) + Math.Abs(T[m, m])))
            {
                T[m, m - 1] = 0.0;
                m--;
                continue;
            }

            // A trailing 2×2 block is isolated when it sits at the top of the matrix (m == 1)
            // or the connector T[m−1, m−2] above it is negligible.
            bool isTop2x2 = (m == 1);
            bool isIsolated2x2 = isTop2x2 ||
                                 Math.Abs(T[m - 1, m - 2]) <= config.Tolerance * (Math.Abs(T[m - 2, m - 2]) + Math.Abs(T[m - 1, m - 1]));

            if (isIsolated2x2)
            {
                double t_m1m1_iso = T[m - 1, m - 1];
                double t_mm_iso = T[m, m];
                double t_m1m_iso = T[m - 1, m];
                double t_mm1_iso = T[m, m - 1];

                // Eigenvalues of the isolated block from its trace and determinant:
                // λ± = tr/2 ± √(tr²/4 − det).
                double tr_iso = t_m1m1_iso + t_mm_iso;
                double det_iso = t_m1m1_iso * t_mm_iso - t_m1m_iso * t_mm1_iso;
                double disc_iso = tr_iso * tr_iso / 4.0 - det_iso;

                // disc < 0 ⇒ a complex conjugate pair: the block is final. Zero the connector
                // above it (unless it is the top block) and deflate both rows at once.
                if (disc_iso < 0)
                {
                    if (!isTop2x2) T[m - 1, m - 2] = 0.0;
                    m -= 2;
                    continue;
                }

                // disc ≥ 0 ⇒ two real eigenvalues: no deflation here, fall through to a
                // single-shift step that separates them.
            }

            // Find the top l of the unreduced block ending at m: walk upward while the
            // connector T[l, l−1] is significant; l is the first index whose connector is
            // negligible (or 0).
            int l = m - 1;
            while (l > 0 && Math.Abs(T[l, l - 1]) > config.Tolerance * (Math.Abs(T[l - 1, l - 1]) + Math.Abs(T[l, l])))
            {
                l--;
            }

            double shift;
            if (iterations > 0 && iterations % 10 == 0)
            {
                // Exceptional shift every 10 iterations to break stagnation:
                // shift = T[m, m] + |T[m, m−1]|.
                shift = T[m, m] + Math.Abs(T[m, m - 1]);
            }
            else
            {
                double t_m1m1 = T[m - 1, m - 1];
                double t_mm = T[m, m];
                double t_m1m = T[m - 1, m];
                double t_mm1 = T[m, m - 1];

                // Shift candidate from the trailing 2×2 block: tr, det, disc = tr²/4 − det.
                double tr = t_m1m1 + t_mm;
                double det = t_m1m1 * t_mm - t_m1m * t_mm1;
                double disc = tr * tr / 4.0 - det;

                if (disc >= 0)
                {
                    // Real eigenvalues eig₁,₂ = tr/2 ± √disc of the trailing block; use the
                    // one closer to T[m, m] (Francis double-shift style selection).
                    double root = Math.Sqrt(disc);
                    double eig1 = tr / 2.0 + root;
                    double eig2 = tr / 2.0 - root;
                    shift = Math.Abs(eig1 - t_mm) < Math.Abs(eig2 - t_mm) ? eig1 : eig2;
                }
                else
                {
                    // Complex conjugate pair: a single real shift cannot converge to both
                    // eigenvalues, so alternate the asymmetric shift
                    // T[m, m] + |T[m, m−1]|·(1.25 or −0.75) (1.25 on even iterations), which
                    // breaks the continuous real orbit of the pair and forces its deflation.
                    shift = t_mm + Math.Abs(t_mm1) * (iterations % 2 == 0 ? 1.25 : -0.75);
                }
            }

            // First column of T − shift·I restricted to the rows (l, l+1); it determines the
            // initial rotation of the implicit single-shift step.
            double x = T[l, l] - shift;
            double y = T[l + 1, l];

            ApplyCoreRotation(T, tArr, H, hArr, J, l, l + 1, x, y, config.BreakdownTolerance);

            // Bulge chase: the initial similarity creates a bulge at T[l+2, l]. For
            // i = l, ..., m−2 the rotation in the (i+1, i+2) plane zeroes T[i+2, i] against
            // T[i+1, i] and pushes the bulge one step down and right, restoring J-Hessenberg
            // form once the bulge leaves the active block at row m.
            for (int i = l; i < m - 1; i++)
            {
                ApplyHyperbolicGivens(T, tArr, H, hArr, J, i + 1, i + 2, i, config.BreakdownTolerance);
            }

            iterations++;
        }

        return true;
    }

    /// <summary>
    /// Builds and applies the Givens step in the (row1, row2) plane that annihilates the
    /// entry T[row2, col] against T[row1, col]; the rotation coefficients are derived from
    /// the pair (x₁, x₂) = (T[row1, col], T[row2, col]).
    /// </summary>
    /// <param name="T">The matrix being transformed; updated in place.</param>
    /// <param name="tArr">Column-major backing array of T, or null for the dense path.</param>
    /// <param name="H">The accumulator of Schur vectors; updated in place.</param>
    /// <param name="hArr">Column-major backing array of H, or null for the dense path.</param>
    /// <param name="J">The working signature; its entries are swapped by axis permutations.</param>
    /// <param name="row1">First (pivot) row of the rotation plane.</param>
    /// <param name="row2">Second row of the rotation plane; its entry in column col is annihilated.</param>
    /// <param name="col">The column supplying the rotation coefficients.</param>
    /// <param name="tol">Breakdown tolerance for the rotation construction.</param>
    private static void ApplyHyperbolicGivens(RealMatrix T, double[]? tArr, RealMatrix H, double[]? hArr, double[] J, int row1, int row2, int col, double tol)
    {
        ApplyCoreRotation(T, tArr, H, hArr, J, row1, row2, T[row1, col], T[row2, col], tol);
    }

    /// <summary>
    /// Builds the rotation coefficients (c, s) annihilating the pair (x₁, x₂) and applies the
    /// corresponding similarity transform to T, accumulating it into H. The branch is selected
    /// by the signature: J[row1]·J[row2] &lt; 0 gives a hyperbolic rotation with c² − s² = 1,
    /// otherwise an orthogonal rotation with c² + s² = 1.
    /// </summary>
    /// <param name="T">The matrix being transformed; updated in place.</param>
    /// <param name="tArr">Column-major backing array of T, or null for the dense path.</param>
    /// <param name="H">The accumulator of Schur vectors; updated in place.</param>
    /// <param name="hArr">Column-major backing array of H, or null for the dense path.</param>
    /// <param name="J">The working signature; its entries are swapped by axis permutations.</param>
    /// <param name="row1">First (pivot) row of the rotation plane.</param>
    /// <param name="row2">Second row of the rotation plane.</param>
    /// <param name="x1">Pivot value; determines the rotation cosine.</param>
    /// <param name="x2">Value to be annihilated; determines the rotation sine.</param>
    /// <param name="tol">Breakdown tolerance of the rotation construction.</param>
    private static void ApplyCoreRotation(RealMatrix T, double[]? tArr, RealMatrix H, double[]? hArr, double[] J, int row1, int row2, double x1, double x2, double tol)
    {
        // Reject an infinitesimally small annihilation target: normalizing by it would only
        // underflow to NaN, and the entry is already negligible at double precision.
        if (Math.Abs(x2) <= 1e-50) return;

        // The plane spans opposite signature sectors iff J[row1]·J[row2] < 0; then the
        // J-orthogonal annihilator is hyperbolic (c² − s² = 1), otherwise orthogonal
        // (c² + s² = 1).
        bool isHyperbolic = (J[row1] * J[row2] < 0);

        if (!isHyperbolic)
        {
            // Orthogonal case: Euclidean normalization r = √(x₁² + x₂²), so c = x₁/r and
            // s = x₂/r with c² + s² = 1. If r itself is negligible there is nothing to rotate.
            double r = Math.Sqrt(x1 * x1 + x2 * x2);
            if (r <= 1e-50) return;
            ApplyRotation(T, tArr, H, hArr, row1, row2, x1 / r, x2 / r, false);
        }
        else
        {
            // Hyperbolic case: the normalization is r = √(x₁² − x₂²) = √((x₁ − x₂)·(x₁ + x₂)),
            // giving c = x₁/r, s = x₂/r with c² − s² = 1.
            double normSq = (x1 - x2) * (x1 + x2);
            // Cap on the magnitude of the rotation: |c| = |x₁|/r stays bounded by cMax = 100
            // as long as |x₁² − x₂²| ≥ x₁²/cMax².
            double cMax = 100.0;
            double threshold = (x1 * x1) / (cMax * cMax);

            if (Math.Abs(normSq) <= threshold)
            {
                // The hyperbolic norm is too small: the coefficients would be enormous and
                // catastrophically amplify rounding errors. Perturb x₁ (keeping its sign) so
                // that the norm moves out to threshold·sign(normSq), i.e.
                // |x₁² − x₂²| = x₁²/cMax²; x₂ is left untouched.
                double targetNormSq = threshold * (normSq >= 0 ? 1.0 : -1.0);

                double newX1Sq = x2 * x2 + targetNormSq;
                if (newX1Sq < 0) newX1Sq = 0.0;

                x1 = Math.Sqrt(newX1Sq) * (x1 >= 0 ? 1.0 : -1.0);
                normSq = (x1 - x2) * (x1 + x2);
            }

            if (normSq > 0)
            {
                // Positive hyperbolic norm: normalize and apply; guard the division against
                // a near-zero r.
                double r = Math.Sqrt(normSq);
                if (r <= 1e-50) return;
                ApplyRotation(T, tArr, H, hArr, row1, row2, x1 / r, x2 / r, true);
            }
            else
            {
                // Negative norm: |x₂| dominates, so no hyperbolic normalization exists in this
                // plane. Swap the two axes — a signature-preserving permutation exchanging
                // J[row1] ↔ J[row2], rows/columns row1 ↔ row2 of T and columns of H — after
                // which the swapped pair (x₂, x₁) has positive norm. r is clamped away from
                // zero before dividing.
                PermuteAxes(T, tArr, H, hArr, J, row1, row2);

                double temp = x1; x1 = x2; x2 = temp;

                double r = Math.Sqrt((x1 - x2) * (x1 + x2));
                if (r <= 1e-50) r = 1e-50;
                ApplyRotation(T, tArr, H, hArr, row1, row2, x1 / r, x2 / r, true);
            }
        }
    }

    /// <summary>
    /// Applies the rotation with coefficients (c, s) in the (i, j) plane as a similarity
    /// transform T ← G⁻¹·T·G and accumulates the right factor into H (H ← H·G), where G is
    /// the orthogonal or hyperbolic Givens matrix of the (i, j) plane. Uses the column-major
    /// backing arrays when available (fast path) and the dense indexer otherwise.
    /// </summary>
    /// <param name="T">The matrix being transformed; updated in place.</param>
    /// <param name="tArr">Column-major backing array of T, or null for the dense path.</param>
    /// <param name="H">The accumulator of Schur vectors; updated in place.</param>
    /// <param name="hArr">Column-major backing array of H, or null for the dense path.</param>
    /// <param name="i">First index of the rotation plane.</param>
    /// <param name="j">Second index of the rotation plane.</param>
    /// <param name="c">Rotation cosine: c = x₁/r (c² + s² = 1 in the orthogonal case,
    /// c² − s² = 1 in the hyperbolic case).</param>
    /// <param name="s">Rotation sine: s = x₂/r.</param>
    /// <param name="isHyperbolic">Selects the hyperbolic update formulas instead of the
    /// orthogonal ones.</param>
    private static void ApplyRotation(RealMatrix T, double[]? tArr, RealMatrix H, double[]? hArr, int i, int j, double c, double s, bool isHyperbolic)
    {
        int n = T.RowCount;

        // Fast path on the column-major backing arrays: the element (row, col) of a matrix
        // lives at index col·n + row.
        if (tArr != null && hArr != null)
        {
            if (!isHyperbolic)
            {
                // Rows first (left factor): for every column k, update the entries (i, k) and
                // (j, k) of T with tᵢ ← c·t₁ + s·t₂, tⱼ ← −s·t₁ + c·t₂.
                for (int k = 0; k < n; k++)
                {
                    int idxI = k * n + i;
                    int idxJ = k * n + j;
                    double t1 = tArr[idxI];
                    double t2 = tArr[idxJ];
                    tArr[idxI] = c * t1 + s * t2;
                    tArr[idxJ] = -s * t1 + c * t2;
                }

                // Columns second (right factor): for every row k, update the entries (k, i)
                // and (k, j) of T with the same formulas, and accumulate H ← H·G by updating
                // the columns i, j of H identically: hᵢ ← c·h₁ + s·h₂, hⱼ ← −s·h₁ + c·h₂.
                int colI = i * n;
                int colJ = j * n;
                for (int k = 0; k < n; k++)
                {
                    int idxI = colI + k;
                    int idxJ = colJ + k;

                    double t1 = tArr[idxI];
                    double t2 = tArr[idxJ];
                    tArr[idxI] = c * t1 + s * t2;
                    tArr[idxJ] = -s * t1 + c * t2;

                    double h1 = hArr[idxI];
                    double h2 = hArr[idxJ];
                    hArr[idxI] = c * h1 + s * h2;
                    hArr[idxJ] = -s * h1 + c * h2;
                }
            }
            else
            {
                // Hyperbolic rows (left factor): for every column k, update the entries
                // (i, k) and (j, k) of T with tᵢ ← c·t₁ − s·t₂, tⱼ ← −s·t₁ + c·t₂.
                for (int k = 0; k < n; k++)
                {
                    int idxI = k * n + i;
                    int idxJ = k * n + j;
                    double t1 = tArr[idxI];
                    double t2 = tArr[idxJ];
                    tArr[idxI] = c * t1 - s * t2;
                    tArr[idxJ] = -s * t1 + c * t2;
                }

                // Hyperbolic columns (right factor): for every row k, update the entries
                // (k, i) and (k, j) of T with tᵢ ← c·t₁ + s·t₂, tⱼ ← s·t₁ + c·t₂, and
                // accumulate H ← H·G on the columns i, j of H with the same formulas:
                // hᵢ ← c·h₁ + s·h₂, hⱼ ← s·h₁ + c·h₂.
                int colI = i * n;
                int colJ = j * n;
                for (int k = 0; k < n; k++)
                {
                    int idxI = colI + k;
                    int idxJ = colJ + k;

                    double t1 = tArr[idxI];
                    double t2 = tArr[idxJ];
                    tArr[idxI] = c * t1 + s * t2;
                    tArr[idxJ] = s * t1 + c * t2;

                    double h1 = hArr[idxI];
                    double h2 = hArr[idxJ];
                    hArr[idxI] = c * h1 + s * h2;
                    hArr[idxJ] = s * h1 + c * h2;
                }
            }
            return;
        }

        // Dense fallback through the indexer; the update formulas are identical to the fast
        // path: orthogonal rows tᵢ ← c·t₁ + s·t₂, tⱼ ← −s·t₁ + c·t₂; hyperbolic rows
        // tᵢ ← c·t₁ − s·t₂; hyperbolic columns and H tᵢ ← c·t₁ + s·t₂, tⱼ ← s·t₁ + c·t₂.
        if (!isHyperbolic)
        {
            for (int k = 0; k < n; k++)
            {
                double t1 = T[i, k];
                double t2 = T[j, k];
                T[i, k] = c * t1 + s * t2;
                T[j, k] = -s * t1 + c * t2;
            }
            for (int k = 0; k < n; k++)
            {
                double t1 = T[k, i];
                double t2 = T[k, j];
                T[k, i] = c * t1 + s * t2;
                T[k, j] = -s * t1 + c * t2;

                double h1 = H[k, i];
                double h2 = H[k, j];
                H[k, i] = c * h1 + s * h2;
                H[k, j] = -s * h1 + c * h2;
            }
        }
        else
        {
            for (int k = 0; k < n; k++)
            {
                double t1 = T[i, k];
                double t2 = T[j, k];
                T[i, k] = c * t1 - s * t2;
                T[j, k] = -s * t1 + c * t2;
            }
            for (int k = 0; k < n; k++)
            {
                double t1 = T[k, i];
                double t2 = T[k, j];
                T[k, i] = c * t1 + s * t2;
                T[k, j] = s * t1 + c * t2;

                double h1 = H[k, i];
                double h2 = H[k, j];
                H[k, i] = c * h1 + s * h2;
                H[k, j] = s * h1 + c * h2;
            }
        }
    }

    /// <summary>
    /// Swaps the axes i and j: exchanges the signature entries J[i] ↔ J[j], the rows
    /// i ↔ j and the columns i ↔ j of T (a permutation similarity), and the columns
    /// i ↔ j of H (accumulating the permutation into the Schur vectors).
    /// </summary>
    /// <param name="T">The matrix being permuted; updated in place.</param>
    /// <param name="tArr">Column-major backing array of T, or null for the dense path.</param>
    /// <param name="H">The accumulator of Schur vectors; updated in place.</param>
    /// <param name="hArr">Column-major backing array of H, or null for the dense path.</param>
    /// <param name="J">The working signature; its entries i and j are exchanged.</param>
    /// <param name="i">First axis of the swap.</param>
    /// <param name="j">Second axis of the swap.</param>
    private static void PermuteAxes(RealMatrix T, double[]? tArr, RealMatrix H, double[]? hArr, double[] J, int i, int j)
    {
        // Swap the two signature entries.
        (J[i], J[j]) = (J[j], J[i]);

        int n = T.RowCount;

        // Fast path on the column-major backing arrays.
        if (tArr != null && hArr != null)
        {
            // Swap rows i and j of T across all columns.
            for (int k = 0; k < n; k++)
            {
                int idxI = k * n + i;
                int idxJ = k * n + j;
                (tArr[idxI], tArr[idxJ]) = (tArr[idxJ], tArr[idxI]);
            }

            // Swap columns i and j of T and of H across all rows.
            int colI = i * n;
            int colJ = j * n;
            for (int k = 0; k < n; k++)
            {
                int idxI = colI + k;
                int idxJ = colJ + k;
                (tArr[idxI], tArr[idxJ]) = (tArr[idxJ], tArr[idxI]);
                (hArr[idxI], hArr[idxJ]) = (hArr[idxJ], hArr[idxI]);
            }
            return;
        }

        // Dense fallback through the indexer.
        for (int k = 0; k < n; k++) { (T[i, k], T[j, k]) = (T[j, k], T[i, k]); }
        for (int k = 0; k < n; k++) { (T[k, i], T[k, j]) = (T[k, j], T[k, i]); }
        for (int k = 0; k < n; k++) { (H[k, i], H[k, j]) = (H[k, j], H[k, i]); }
    }


}
