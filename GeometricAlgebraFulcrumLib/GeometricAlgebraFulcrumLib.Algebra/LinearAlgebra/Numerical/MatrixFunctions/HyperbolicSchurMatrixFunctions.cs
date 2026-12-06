using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;
// ReSharper disable InconsistentNaming

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions;

using RealMatrix = Matrix<double>;

/// <summary>
/// Computes matrix functions (square root, exponential, logarithm and arbitrary block
/// functions) of a real matrix M through the hyperbolic (J-orthogonal) Schur decomposition
/// M = H·T·H⁻¹: the function is evaluated on the quasi-triangular factor T by Parlett's
/// block recurrence and mapped back to the original basis as f(M) = H·f(T)·H⁻¹ with
/// H⁻¹ = J_final·Hᵀ·J_orig.
/// </summary>
public static class HyperbolicSchurMatrixFunctions
{
    /// <summary>
    /// Evaluates a matrix function on a single 1×1 or 2×2 diagonal block of the
    /// quasi-triangular Schur factor T.
    /// </summary>
    /// <param name="block">The diagonal block Tᵢᵢ (1×1 or 2×2).</param>
    /// <param name="tolerance">Tolerance used by the block-internal fallback algorithms.</param>
    /// <returns>The block value f(Tᵢᵢ), of the same size as the input block.</returns>
    public delegate RealMatrix DiagonalBlockFunction(RealMatrix block, double tolerance);

    /// <summary>
    /// Computes the principal matrix square root √M via the hyperbolic Schur decomposition:
    /// √T is obtained from the quasi-triangular factor by the Björck–Hammarling recurrence
    /// and √M = H·√T·H⁻¹.
    /// </summary>
    /// <param name="M">The matrix M; must have no real negative eigenvalues.</param>
    /// <param name="config">The signature and tolerances of the indefinite metric.</param>
    /// <returns>The principal square root √M.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the hyperbolic Schur reduction
    /// does not converge.</exception>
    /// <exception cref="ArgumentException">Thrown when M has a real negative eigenvalue and
    /// therefore no real principal square root.</exception>
    public static RealMatrix SqrtOfMatrix(this RealMatrix M, HyperbolicSchurReduction.Config config)
    {
        // Reduce M = H·T·H⁻¹; abort if the HR iteration failed.
        var schur = M.HyperbolicSchur(config);
        if (!schur.Success) throw new InvalidOperationException("Hyperbolic Schur reduction failed.");

        // Evaluate the root on the quasi-triangular factor and map back to the original basis.
        var sqrtT = ComputePrincipalSquareRoot(schur.QuasiTriangularMatrix);
        return ReconstructHyperbolic(schur, sqrtT);
    }

    /// <summary>
    /// Computes the matrix exponential e^M via the hyperbolic Schur decomposition: e^T is
    /// evaluated block-wise by Parlett's recurrence with closed-form 2×2 exponentials and
    /// e^M = H·e^T·H⁻¹. If the reduction does not converge, a Padé scaling-and-squaring
    /// exponential is applied to M directly.
    /// </summary>
    /// <param name="M">The matrix M.</param>
    /// <param name="config">The signature and tolerances of the indefinite metric.</param>
    /// <returns>The matrix exponential e^M.</returns>
    public static RealMatrix ExpOfMatrix(this RealMatrix M, HyperbolicSchurReduction.Config config)
    {
        var schur = M.HyperbolicSchur(config);
        // Fallback: without a converged Schur form, use the Padé exponential on M itself.
        if (!schur.Success) return RealSchurMatrixFunctions.ExpViaPade(M, new RealSchurReduction.Config { Tolerance = config.Tolerance });

        // Block structure of T, then Parlett's recurrence with the block exponential.
        var blocks = GetBlocks(schur.QuasiTriangularMatrix, config.Tolerance);
        var expT = ComputeParlettRecurrence(
            schur.QuasiTriangularMatrix,
            blocks.Sizes,
            blocks.Starts,
            ComputeDiagonalBlockExp,
            config.Tolerance
        );

        // Map e^T back to the original basis.
        return ReconstructHyperbolic(schur, expT);
    }

    /// <summary>
    /// Computes the real matrix logarithm log M via the hyperbolic Schur decomposition:
    /// log T is evaluated block-wise by Parlett's recurrence with closed-form 2×2 logarithms
    /// and log M = H·log T·H⁻¹.
    /// </summary>
    /// <param name="M">The matrix M; must have no real negative eigenvalues.</param>
    /// <param name="config">The signature and tolerances of the indefinite metric.</param>
    /// <returns>The matrix logarithm log M.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the hyperbolic Schur reduction
    /// does not converge.</exception>
    /// <exception cref="ArgumentException">Thrown when a diagonal block has a negative real
    /// eigenvalue or a negative determinant, for which no real logarithm exists.</exception>
    public static RealMatrix LogOfMatrix(this RealMatrix M, HyperbolicSchurReduction.Config config)
    {
        var schur = M.HyperbolicSchur(config);
        if (!schur.Success) throw new InvalidOperationException("Hyperbolic Schur reduction failed.");

        // Block structure of T, then Parlett's recurrence with the block logarithm.
        var blocks = GetBlocks(schur.QuasiTriangularMatrix, config.Tolerance);
        var logT = ComputeParlettRecurrence(
            schur.QuasiTriangularMatrix,
            blocks.Sizes,
            blocks.Starts,
            ComputeDiagonalBlockLog,
            config.Tolerance
        );

        // Map log T back to the original basis.
        return ReconstructHyperbolic(schur, logT);
    }

    /// <summary>
    /// Evaluates the arbitrary matrix function f(M) = H·f(T)·H⁻¹ via the hyperbolic Schur
    /// decomposition, where f on the quasi-triangular factor T is computed by Parlett's block
    /// recurrence using the supplied diagonal block evaluator.
    /// </summary>
    /// <param name="M">The matrix M.</param>
    /// <param name="blockFunc">Evaluates f on each 1×1 or 2×2 diagonal block of T.</param>
    /// <param name="config">The signature and tolerances of the indefinite metric.</param>
    /// <returns>The matrix f(M).</returns>
    /// <exception cref="InvalidOperationException">Thrown when the hyperbolic Schur reduction
    /// does not converge.</exception>
    public static RealMatrix MatrixFunction(this RealMatrix M, DiagonalBlockFunction blockFunc, HyperbolicSchurReduction.Config config)
    {
        var schur = M.HyperbolicSchur(config);
        if (!schur.Success) throw new InvalidOperationException("Hyperbolic Schur reduction failed.");

        // Block structure of T, then Parlett's recurrence with the user-supplied block function.
        var blocks = GetBlocks(schur.QuasiTriangularMatrix, config.Tolerance);
        var fT = ComputeParlettRecurrence(schur.QuasiTriangularMatrix, blocks.Sizes, blocks.Starts, blockFunc, config.Tolerance);

        // Map f(T) back to the original basis.
        return ReconstructHyperbolic(schur, fT);
    }

    /// <summary>
    /// Maps a function of the quasi-triangular factor back to the original matrix:
    /// f(M) = H·f(T)·H⁻¹ with H⁻¹ = J_final·Hᵀ·J_orig.
    /// </summary>
    /// <param name="schur">The hyperbolic Schur result supplying H, J_orig and J_final.</param>
    /// <param name="functionOfT">The matrix f(T).</param>
    /// <returns>The matrix f(M).</returns>
    private static RealMatrix ReconstructHyperbolic(HyperbolicSchurReduction.Result schur, RealMatrix functionOfT)
    {
        var n = schur.SchurVectors.RowCount;
        var H = schur.SchurVectors;

        // Signature diagonals: J_orig from the configuration, J_final after the permutations.
        var J_orig = DenseMatrix.CreateDiagonal(n, n, i => schur.Config.Signature[i]);
        var J_final = DenseMatrix.CreateDiagonal(n, n, i => schur.FinalSignature[i]);

        // H is J-orthogonal: Hᵀ·J_orig·H = J_final. Inverting this identity (using
        // J_orig⁻¹ = J_orig and J_final⁻¹ = J_final) gives H⁻¹ = J_final·Hᵀ·J_orig.
        var H_inv = J_final * H.Transpose() * J_orig;

        return H * functionOfT * H_inv;
    }

    /// <summary>
    /// Detects the quasi-triangular block structure of T: a 2×2 block starts at index i when
    /// the sub-diagonal entry satisfies |T[i+1, i]| > tolerance; otherwise the block is 1×1.
    /// </summary>
    /// <param name="T">Upper quasi-triangular matrix.</param>
    /// <param name="tolerance">Threshold separating an irreducible 2×2 block from two 1×1 blocks.</param>
    /// <returns>The block sizes (each 1 or 2) and, for each block, the row/column index at
    /// which it starts.</returns>
    private static (List<int> Sizes, int[] Starts) GetBlocks(RealMatrix T, double tolerance)
    {
        var sizes = new List<int>();
        var starts = new List<int>();
        int n = T.RowCount;
        int i = 0;

        // Single pass over the diagonal: a significant sub-diagonal entry |T[i+1, i]| > tolerance
        // means rows i, i+1 form an irreducible 2×2 block (a complex conjugate eigenvalue pair);
        // otherwise the diagonal entry is a 1×1 block.
        while (i < n)
        {
            starts.Add(i);
            if (i + 1 < n && Math.Abs(T[i + 1, i]) > tolerance)
            {
                sizes.Add(2);
                i += 2;
            }
            else
            {
                sizes.Add(1);
                i += 1;
            }
        }
        return (sizes, starts.ToArray());
    }

    /// <summary>
    /// Evaluates f(T) for the upper quasi-triangular T by Parlett's block recurrence. The
    /// diagonal blocks are Fᵢᵢ = f(Tᵢᵢ); each off-diagonal block Fᵢⱼ (i &lt; j) solves the
    /// Sylvester equation Tᵢᵢ·Fᵢⱼ − Fᵢⱼ·Tⱼⱼ = Fᵢᵢ·Tᵢⱼ − Tᵢⱼ·Fⱼⱼ + Σₖ (Fᵢₖ·Tₖⱼ − Tᵢₖ·Fₖⱼ)
    /// with i &lt; k &lt; j. Blocks are processed by increasing super-diagonal offset, which
    /// guarantees that every term on the right-hand side is already known.
    /// </summary>
    /// <param name="T">Upper quasi-triangular matrix.</param>
    /// <param name="blockSizes">Sizes (1 or 2) of the diagonal blocks.</param>
    /// <param name="blockStarts">Row/column index at which each diagonal block starts.</param>
    /// <param name="computeDiagBlock">Evaluates f on each diagonal block.</param>
    /// <param name="tolerance">Tolerance passed to the diagonal block evaluator.</param>
    /// <returns>The matrix f(T), upper quasi-triangular.</returns>
    private static RealMatrix ComputeParlettRecurrence(RealMatrix T, List<int> blockSizes, int[] blockStarts, DiagonalBlockFunction computeDiagBlock, double tolerance)
    {
        int n = T.RowCount;
        var F = DenseMatrix.Create(n, n, 0);

        // Diagonal blocks: Fᵢᵢ = f(Tᵢᵢ).
        for (int i = 0; i < blockSizes.Count; i++)
        {
            int start = blockStarts[i], size = blockSizes[i];
            F.SetSubMatrix(start, size, start, size, computeDiagBlock(T.SubMatrix(start, size, start, size), tolerance));
        }

        // Reusable workspaces of the maximal block size; their leading iSize × jSize
        // submatrices act as views for the block products below, avoiding reallocation.
        int maxBlockSize = blockSizes.Max();
        var tempMult1 = DenseMatrix.Create(maxBlockSize, maxBlockSize, 0.0);
        var tempMult2 = DenseMatrix.Create(maxBlockSize, maxBlockSize, 0.0);

        // Sweep the block super-diagonals by offset diagOffset = j − i, starting at 1, so all
        // blocks strictly closer to the diagonal are final when Fᵢⱼ is computed.
        for (int diagOffset = 1; diagOffset < blockSizes.Count; diagOffset++)
        {
            for (int i = 0; i < blockSizes.Count - diagOffset; i++)
            {
                int j = i + diagOffset;
                int iStart = blockStarts[i], iSize = blockSizes[i];
                int jStart = blockStarts[j], jSize = blockSizes[j];

                var Tii = T.SubMatrix(iStart, iSize, iStart, iSize);
                var Tjj = T.SubMatrix(jStart, jSize, jStart, jSize);
                var Tij = T.SubMatrix(iStart, iSize, jStart, jSize);
                var Fii = F.SubMatrix(iStart, iSize, iStart, iSize);
                var Fjj = F.SubMatrix(jStart, jSize, jStart, jSize);

                // Right-hand side of the Sylvester equation for Fᵢⱼ:
                // RHS = Fᵢᵢ·Tᵢⱼ − Tᵢⱼ·Fⱼⱼ + Σₖ (Fᵢₖ·Tₖⱼ − Tᵢₖ·Fₖⱼ) with i < k < j.
                var RHS = DenseMatrix.Create(iSize, jSize, 0.0);
                var view1 = tempMult1.SubMatrix(0, iSize, 0, jSize);
                var view2 = tempMult2.SubMatrix(0, iSize, 0, jSize);

                // First two terms: Fᵢᵢ·Tᵢⱼ − Tᵢⱼ·Fⱼⱼ.
                Fii.Multiply(Tij, view1);
                Tij.Multiply(Fjj, view2);
                view1.Subtract(view2, RHS);

                // Remaining terms: accumulate Fᵢₖ·Tₖⱼ − Tᵢₖ·Fₖⱼ over the intermediate blocks
                // i < k < j into RHS (each contribution formed in the reusable views).
                for (int k = i + 1; k < j; k++)
                {
                    int kStart = blockStarts[k], kSize = blockSizes[k];
                    var Fik = F.SubMatrix(iStart, iSize, kStart, kSize);
                    var Tkj = T.SubMatrix(kStart, kSize, jStart, jSize);
                    var Tik = T.SubMatrix(iStart, iSize, kStart, kSize);
                    var Fkj = F.SubMatrix(kStart, kSize, jStart, jSize);

                    Fik.Multiply(Tkj, view1);
                    Tik.Multiply(Fkj, view2);
                    view1.Subtract(view2, view1);
                    RHS.Add(view1, RHS);
                }

                // Solve Tᵢᵢ·Fᵢⱼ − Fᵢⱼ·Tⱼⱼ = RHS for the block Fᵢⱼ and store it.
                var Fij = RealSchurReduction.SolveSylvester(Tii, Tjj, RHS);
                F.SetSubMatrix(iStart, iSize, jStart, jSize, Fij);
            }
        }
        return F;
    }

    /// <summary>
    /// Computes the principal square root U = √M of a quasi-triangular matrix by the
    /// Björck–Hammarling recurrence. Diagonal blocks: 1×1 blocks give √λ; 2×2 blocks use
    /// s = √det, t = √(a + d + 2s) and U = (1/t)·(block + s·I). Off-diagonal blocks solve
    /// the Sylvester equation Uᵢᵢ·Uᵢₖ + Uᵢₖ·Uₖₖ = Mᵢₖ − Σₘ Uᵢₘ·Uₘₖ with the coefficient pair
    /// (Uᵢᵢ, −Uₖₖ).
    /// </summary>
    /// <param name="M">Upper quasi-triangular matrix (real Schur form).</param>
    /// <returns>The principal square root √M, upper quasi-triangular.</returns>
    /// <exception cref="ArgumentException">Thrown when M has a real negative eigenvalue or an
    /// irreducible 2×2 block with negative determinant, for which no real square root exists.</exception>
    private static RealMatrix ComputePrincipalSquareRoot(RealMatrix M)
    {
        int n = M.RowCount;
        var U = DenseMatrix.Create(n, n, 0.0);
        int j = 0;

        // Diagonal blocks, detected by the sub-diagonal entry |M[j+1, j]| > 1e-14.
        while (j < n)
        {
            bool is2x2 = (j + 1 < n) && Math.Abs(M[j + 1, j]) > 1e-14;
            if (!is2x2)
            {
                // 1×1 block: √λ requires the eigenvalue λ = M[j, j] ≥ 0.
                if (M[j, j] < 0) throw new ArgumentException($"Negative real eigenvalue ({M[j, j]}); no real root.");
                U[j, j] = Math.Sqrt(M[j, j]);
                j += 1;
            }
            else
            {
                // 2×2 block [[a, b], [c, d]]: with s = √(a·d − b·c) and
                // t = √(a + d + 2s) > 0, the root is U = (1/t)·(block + s·I), i.e.
                // U = (1/t)·[[a + s, b], [c, d + s]].
                double a = M[j, j], b = M[j, j + 1], c = M[j + 1, j], d = M[j + 1, j + 1];
                double det = a * d - b * c;
                if (det < 0) throw new ArgumentException("Negative determinant; no real root for 2x2 block.");

                double s = Math.Sqrt(det);
                double t_sq = a + d + 2.0 * s;
                if (t_sq <= 0) throw new ArgumentException("Invalid 2x2 block for real square root.");

                double inv_t = 1.0 / Math.Sqrt(t_sq);
                U[j, j] = inv_t * (a + s);
                U[j, j + 1] = inv_t * b;
                U[j + 1, j] = inv_t * c;
                U[j + 1, j + 1] = inv_t * (d + s);
                j += 2;
            }
        }

        var blocks = GetBlocks(M, 1e-14);
        int maxBlockSize = blocks.Sizes.Max();
        var tempWorkspace = DenseMatrix.Create(maxBlockSize, maxBlockSize, 0.0);

        // Off-diagonal blocks by increasing super-diagonal offset: U·U = M restricted to the
        // block pair (i, k) reads Uᵢᵢ·Uᵢₖ + Uᵢₖ·Uₖₖ = Mᵢₖ − Σₘ Uᵢₘ·Uₘₖ (i < m < k), and all
        // terms on the right are already known at this point.
        for (int diagOffset = 1; diagOffset < blocks.Sizes.Count; diagOffset++)
        {
            for (int i = 0; i < blocks.Sizes.Count - diagOffset; i++)
            {
                int k = i + diagOffset;
                int iStart = blocks.Starts[i], iSize = blocks.Sizes[i];
                int kStart = blocks.Starts[k], kSize = blocks.Sizes[k];

                var U_ii = U.SubMatrix(iStart, iSize, iStart, iSize);
                var U_kk = U.SubMatrix(kStart, kSize, kStart, kSize);
                var RHS = M.SubMatrix(iStart, iSize, kStart, kSize);
                var view = tempWorkspace.SubMatrix(0, iSize, 0, kSize);

                // Subtract the intermediate products Σₘ Uᵢₘ·Uₘₖ from Mᵢₖ to form the right-hand side.
                for (int m_idx = i + 1; m_idx < k; m_idx++)
                {
                    int mStart = blocks.Starts[m_idx], mSize = blocks.Sizes[m_idx];
                    U.SubMatrix(iStart, iSize, mStart, mSize).Multiply(U.SubMatrix(mStart, mSize, kStart, kSize), view);
                    RHS.Subtract(view, RHS);
                }

                // Sylvester system Uᵢᵢ·Uᵢₖ + Uᵢₖ·Uₖₖ = RHS, passed with the coefficient pair
                // (Uᵢᵢ, −Uₖₖ) since the solver has the form A·X − X·B = C.
                var U_ik = RealSchurReduction.SolveSylvester(U_ii, -U_kk, RHS);
                U.SetSubMatrix(iStart, iSize, kStart, kSize, U_ik);
            }
        }
        return U;
    }

    /// <summary>
    /// Computes the exponential of a diagonal block of T. A 1×1 block gives e^λ. A 2×2 block
    /// with complex conjugate eigenvalues (discriminant disc = (a − d)² + 4bc &lt; 0, eigenvalues
    /// α ± iβ with α = (a + d)/2 and β = ½√(−disc)) uses the closed form
    /// e^B = e^α·(cos β·I + (sin β/β)·(B − α·I)). All other blocks (real eigenvalues or larger
    /// sizes) fall back to a Padé scaling-and-squaring exponential.
    /// </summary>
    /// <param name="block">The diagonal block of T (1×1, 2×2 or larger).</param>
    /// <param name="tolerance">Tolerance for the Padé fallback.</param>
    /// <returns>The block exponential e^B.</returns>
    private static RealMatrix ComputeDiagonalBlockExp(RealMatrix block, double tolerance)
    {
        int size = block.RowCount;
        // 1×1 block: e^λ with λ = block[0, 0].
        if (size == 1) return DenseMatrix.OfArray(new[,] { { Math.Exp(block[0, 0]) } });

        if (size == 2)
        {
            double a = block[0, 0], b = block[0, 1], c = block[1, 0], d = block[1, 1];
            // Eigenvalue data: α = (a + d)/2 and the discriminant (a − d)² + 4bc.
            double alpha = 0.5 * (a + d);
            double disc = (a - d) * (a - d) + 4.0 * b * c;

            if (disc < 0)
            {
                // Complex conjugate eigenvalues α ± iβ, β = ½√(−disc); the closed form is
                // e^B = e^α·(cos β·I + (sin β/β)·(B − α·I)) with
                // B − α·I = [[(a − d)/2, b], [c, −(a − d)/2]]. The factor sin(β)/β is replaced
                // by its limit 1 when β is negligible (β ≤ 1e-14).
                double beta = 0.5 * Math.Sqrt(-disc);
                double expAlpha = Math.Exp(alpha);
                double cosBeta = Math.Cos(beta);
                double sinBetaDivBeta = beta > 1e-14 ? Math.Sin(beta) / beta : 1.0;
                double halfDiff = 0.5 * (a - d);

                return DenseMatrix.OfArray(new[,] {
                    { expAlpha * (cosBeta + sinBetaDivBeta * halfDiff), expAlpha * (sinBetaDivBeta * b) },
                    { expAlpha * (sinBetaDivBeta * c), expAlpha * (cosBeta - sinBetaDivBeta * halfDiff) }
                });
            }

            // disc ≥ 0 (real eigenvalues): Padé scaling-and-squaring fallback.
        }

        var config = new RealSchurReduction.Config { Tolerance = tolerance };
        return RealSchurMatrixFunctions.ExpViaPade(block, config);
    }

    /// <summary>
    /// Computes the real logarithm of a diagonal block of T. A 1×1 block gives log λ (λ must
    /// be positive). A 2×2 block with complex conjugate eigenvalues z, z̄ = α ± iβ
    /// (α = (a + d)/2, discriminant (a − d)² + 4bc &lt; 0, β = ½√(−disc)) uses the closed form
    /// log B = log|z|·I + (θ/β)·(B − α·I) with |z|² = det = a·d − b·c, log|z| = ½·log(det) and
    /// θ = atan2(β, α). All other blocks fall back to inverse scaling-and-squaring: repeated
    /// principal square roots until ‖B − I‖∞ ≤ 0.05, the power series
    /// log(I + X) = Σ (−1)^(i+1)·Xⁱ/i, and rescaling by 2^s.
    /// </summary>
    /// <param name="block">The diagonal block of T (1×1, 2×2 or larger).</param>
    /// <param name="tolerance">Convergence tolerance of the logarithm power series.</param>
    /// <returns>The block logarithm log B.</returns>
    /// <exception cref="ArgumentException">Thrown when a negative real eigenvalue or a
    /// negative determinant makes the real logarithm undefined, or when a principal square
    /// root required by the fallback does not exist.</exception>
    private static RealMatrix ComputeDiagonalBlockLog(RealMatrix block, double tolerance)
    {
        int size = block.RowCount;
        if (size == 1)
        {
            // λ = block[0, 0]: a clearly negative λ (λ < −1e-10) has no real logarithm;
            // otherwise λ is clamped away from zero before taking log.
            double val = block[0, 0];
            if (val < -1e-10) throw new ArgumentException("Negative real eigenvalue; real log does not exist.");
            return DenseMatrix.OfArray(new[,] { { Math.Log(Math.Max(val, 1e-15)) } });
        }

        if (size == 2)
        {
            double a = block[0, 0], b = block[0, 1], c = block[1, 0], d = block[1, 1];
            // Eigenvalue data: α = (a + d)/2 and the discriminant (a − d)² + 4bc.
            double alpha = 0.5 * (a + d);
            double disc = (a - d) * (a - d) + 4.0 * b * c;

            if (disc < 0)
            {
                // Complex conjugate eigenvalues z, z̄ = α ± iβ, β = ½√(−disc). Then
                // |z|² = det = a·d − b·c, log|z| = ½·log(det), θ = arg z = atan2(β, α), and
                // log B = log|z|·I + (θ/β)·(B − α·I) with
                // B − α·I = [[(a − d)/2, b], [c, −(a − d)/2]]. The factor θ/β is replaced by
                // its limit 1/α when β is negligible (β ≤ 1e-14).
                double beta = 0.5 * Math.Sqrt(-disc);
                double det = a * d - b * c;
                if (det < -1e-10) throw new ArgumentException("Determinant is negative; real log does not exist.");

                double logNorm = 0.5 * Math.Log(Math.Max(det, 1e-15));
                double theta = Math.Atan2(beta, alpha);
                double v = beta > 1e-14 ? theta / beta : 1.0 / Math.Max(alpha, 1e-15);
                double halfDiff = 0.5 * (a - d);

                return DenseMatrix.OfArray(new[,] {
                    { logNorm + v * halfDiff, v * b },
                    { v * c, logNorm - v * halfDiff }
                });
            }

            // disc ≥ 0 (real eigenvalues): fall through to the series-based fallback.
        }

        // Inverse scaling and squaring.
        var I = DenseMatrix.CreateIdentity(size);
        var currentBlock = block.Clone();
        int s = 0;

        // Scaling: take principal square roots until ‖B − I‖∞ ≤ 0.05 (at most 100 times),
        // bringing the spectrum close to 1 so the logarithm series converges quickly.
        while ((currentBlock - I).InfinityNorm() > 0.05 && s < 100)
        {
            currentBlock = ComputePrincipalSquareRoot(currentBlock);
            s++;
        }

        // Series on the scaled matrix: with X = currentBlock − I,
        // log(I + X) = X − X²/2 + X³/3 − ... . currentTerm holds the power Xⁱ and the signed
        // term Xⁱ·(sign/i) is added to logM; the loop stops before adding a term whose
        // ∞-norm is below the tolerance, or after the 60th power.
        var tempM = currentBlock - I;
        var logM = tempM.Clone();
        var currentTerm = tempM.Clone();
        double sign = -1.0;

        for (int i = 2; i <= 60; i++)
        {
            currentTerm *= tempM;
            var term = currentTerm * (sign / i);
            if (term.InfinityNorm() < tolerance) break;
            logM += term;
            sign = -sign;
        }

        // Undo the s square roots: log B = 2^s·log of the scaled matrix.
        return logM * Math.Pow(2, s);
    }
}
