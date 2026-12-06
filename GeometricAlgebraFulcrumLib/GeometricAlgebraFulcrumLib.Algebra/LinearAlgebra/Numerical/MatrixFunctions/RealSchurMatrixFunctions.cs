using System.Diagnostics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;


namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions;

using RealVector = Vector<double>;
using RealMatrix = Matrix<double>;

/// <summary>
/// Real-valued matrix functions of a square real matrix M, computed from the real Schur decomposition
/// M = Qï뾽Tï뾽Qᵀ with Q orthogonal and T upper quasi-triangular (elementary 1ï뾽1 and 2ï뾽2 blocks).
/// Contains: √M, Mï뾽, Mᵏ for integer k, e^M, log(M), general f(M) by Parlett's block recurrence, and
/// structure-specialised variants (diagonal, symmetric, skew-symmetric, orthogonal, metric-skew-symmetric),
/// plus heuristic validation helpers and the Frï뾽chet derivative of exp at a skew-symmetric matrix.
/// </summary>
public static class RealSchurMatrixFunctions
{
    /// <summary>
    /// Function f restricted to a diagonal block (1ï뾽1 or 2ï뾽2) of the quasi-triangular Schur factor T; returns f(block).
    /// </summary>
    /// <param name="block">Square diagonal block of T (size 1 or 2).</param>
    /// <param name="config">Schur configuration supplying tolerances.</param>
    /// <returns>The block of f(T) corresponding to <paramref name="block"/>; same size.</returns>
    public delegate RealMatrix DiagonalBlockFunction(RealMatrix block, RealSchurReduction.Config config);


    /// <summary>
    /// Principal real square root √M (X with Xï뾽 = M and Re ϯ뾽(X) ≥ 0) using the tolerance-only configuration shortcut.
    /// </summary>
    /// <param name="M">Square real matrix.</param>
    /// <param name="tolerance">Tolerance for the symmetry test and for the Schur reduction.</param>
    /// <returns>√M.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix SqrtOfMatrix(this RealMatrix M, double tolerance)
    {
        return M.SqrtOfMatrix(new RealSchurReduction.Config { Tolerance = tolerance });
    }


    /// <summary>
    /// Mï뾽 using the tolerance-only configuration shortcut.
    /// </summary>
    /// <param name="M">Square real matrix.</param>
    /// <param name="tolerance">Unused by the square; kept for a uniform call signature.</param>
    /// <returns>Mï뾽M.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix SquareOfMatrix(this RealMatrix M, double tolerance)
    {
        return M.SquareOfMatrix(new RealSchurReduction.Config { Tolerance = tolerance });
    }

    /// <summary>
    /// Mᵏ for an integer k using the tolerance-only configuration shortcut.
    /// </summary>
    /// <param name="M">Square real matrix.</param>
    /// <param name="power">Integer exponent k (negative requires an invertible M).</param>
    /// <param name="tolerance">Unused by binary powering; kept for a uniform call signature.</param>
    /// <returns>M raised to the power <paramref name="power"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix IntegerPowerOfMatrix(this RealMatrix M, int power, double tolerance)
    {
        return M.IntegerPowerOfMatrix(power, new RealSchurReduction.Config { Tolerance = tolerance });
    }

    /// <summary>
    /// Diagonal-block delegate computing the square of a 1ï뾽1 or 2ï뾽2 block in closed form; larger blocks use the
    /// library product.
    /// </summary>
    /// <param name="block">Square diagonal block.</param>
    /// <param name="config">Unused.</param>
    /// <returns>blockï뾽.</returns>
    private static RealMatrix ComputeDiagonalBlockSquare(RealMatrix block, RealSchurReduction.Config config)
    {
        int size = block.RowCount;

        // 1ï뾽1 block: (a)ï뾽 = aï뾽
        if (size == 1)
        {
            double val = block[0, 0];
            return DenseMatrix.OfArray(new[,] { { val * val } });
        }

        // 2ï뾽2 block [[a, b], [c, d]]: entries of the product written out explicitly
        if (size == 2)
        {
            double a = block[0, 0], b = block[0, 1];
            double c = block[1, 0], d = block[1, 1];

            return DenseMatrix.OfArray(new[,] {
                { a * a + b * c, a * b + b * d },
                { c * a + d * c, c * b + d * d }
            });
        }

        return block * block;
    }

    /// <summary>
    /// Diagonal-block delegate computing blockᵏ for a 1ï뾽1 or 2ï뾽2 block in closed form; larger blocks fall back
    /// to binary powering. For a 2ï뾽2 block with ϯ뾽 = (a + d)/2 and discriminant (a − d)ï뾽 + 4bc the eigenvalues are
    /// ϯ뾽⃯뾽,⃯뾽 = ϯ뾽 ï뾽 ϯ뾽 (real, ϯ뾽 = ï뾽√disc) or ϯ뾽 ï뾽 iϯ뾽 (complex, ϯ뾽 = ï뾽√(−disc)); since a 2ï뾽2 function is
    /// f(B) = c⃯뾽ï뾽I + c⃯뾽ï뾽(B − ϯ뾽I), only c⃯뾽 and c⃯뾽 are needed:
    /// real distinct eigenvalues: c⃯뾽 = ϯ뾽⃯뾽ⁿ − c⃯뾽ϯ뾽⃯뾽, c⃯뾽 = (ϯ뾽⃯뾽ⁿ − ϯ뾽⃯뾽ⁿ)/(ϯ뾽⃯뾽 − ϯ뾽⃯뾽);
    /// repeated eigenvalue ϯ뾽: c⃯뾽 = ϯ뾽ⁿ, c⃯뾽 = nï뾽ϯ뾽ⁿ⁻ï뾽;
    /// complex eigenvalues with polar form ϯ뾽 = rï뾽e^(iϯ뾽): c⃯뾽 = rⁿï뾽cos(nϯ뾽), c⃯뾽 = rⁿï뾽sin(nϯ뾽)/ϯ뾽.
    /// </summary>
    /// <param name="block">Square diagonal block.</param>
    /// <param name="power">Integer exponent k.</param>
    /// <param name="config">Supplies the singularity tolerance for negative powers.</param>
    /// <returns>block raised to the power <paramref name="power"/>.</returns>
    /// <exception cref="ArgumentException">k &lt; 0 and the block has a (numerically) zero eigenvalue.</exception>
    private static RealMatrix ComputeDiagonalBlockIntegerPower(RealMatrix block, int power, RealSchurReduction.Config config)
    {
        int size = block.RowCount;

        // 1ï뾽1 block: (a)ⁿ = aⁿ; a negative power needs a ≠ 0
        if (size == 1)
        {
            double val = block[0, 0];

            // compares |a| against config.Tolerance: a zero eigenvalue makes M⁻ï뾽 non-existent
            if (power < 0 && Math.Abs(val) < config.Tolerance)
                throw new ArgumentException(
                    "Matrix is singular; cannot compute negative power of a block with zero eigenvalue.");
            return DenseMatrix.OfArray(new[,] { { Math.Pow(val, power) } });
        }

        if (size == 2)
        {
            double a = block[0, 0], b = block[0, 1];
            double c = block[1, 0], d = block[1, 1];

            double alpha = 0.5 * (a + d);
            double disc = (a - d) * (a - d) + 4.0 * b * c;

            // Complex eigenvalue pair ϯ뾽 ï뾽 iϯ뾽: polar form ϯ뾽 = rï뾽e^(iϯ뾽), r = √(ϯ뾽ï뾽 + ϯ뾽ï뾽), ϯ뾽 = atan2(ϯ뾽, ϯ뾽)
            if (disc < 0)
            {
                double beta = 0.5 * Math.Sqrt(-disc);
                double r = Math.Sqrt(alpha * alpha + beta * beta);
                double theta = Math.Atan2(beta, alpha);

                // de Moivre: ϯ뾽ⁿ = rⁿï뾽e^(inϯ뾽)
                double rn = Math.Pow(r, power);
                double cosNTheta = Math.Cos(power * theta);
                double sinNTheta = Math.Sin(power * theta);

                double c0 = rn * cosNTheta;
                // c⃯뾽 = rⁿï뾽sin(nϯ뾽)/ϯ뾽; as ϯ뾽 ⇯뾽 0 (double real eigenvalue ϯ뾽) use the limit nï뾽ϯ뾽ⁿ⁻ï뾽 (0 for n = 0)
                double c1 = beta > 1e-14
                    ? (rn * sinNTheta) / beta
                    : (power != 0 ? power * Math.Pow(alpha, power - 1) : 0.0);

                // Bⁿ = c⃯뾽ï뾽I + c⃯뾽ï뾽(B − ϯ뾽I)
                return DenseMatrix.OfArray(new[,] {
                    { c0 + c1 * (a - alpha), c1 * b },
                    { c1 * c,                c0 + c1 * (d - alpha) }
                });
            }
            else
            {
                // Real eigenvalues ϯ뾽⃯뾽,⃯뾽 = ϯ뾽 ï뾽 ϯ뾽
                double delta = 0.5 * Math.Sqrt(disc);
                double l1 = alpha + delta;
                double l2 = alpha - delta;

                // negative power: both eigenvalues must be non-zero (compared against config.Tolerance)
                if (power < 0)
                {
                    if (Math.Abs(l1) < config.Tolerance || Math.Abs(l2) < config.Tolerance)
                        throw new ArgumentException(
                            "Matrix is singular; cannot compute negative power of a block with zero eigenvalue.");
                }

                // ϯ뾽 ≈ 0: repeated eigenvalue ϯ뾽⃯뾽 ⇯뾽 Bⁿ = ϯ뾽⃯뾽ⁿï뾽I + nï뾽ϯ뾽⃯뾽ⁿ⁻ï뾽ï뾽(B − ϯ뾽⃯뾽I) (first-order divided difference)
                if (delta < 1e-14)
                {
                    double ln = Math.Pow(l1, power);
                    double ln1 = power * Math.Pow(l1, power - 1);

                    return DenseMatrix.OfArray(new[,] {
                        { ln + ln1 * (a - l1), ln1 * b },
                        { ln1 * c,              ln + ln1 * (d - l1) }
                    });
                }
                else
                {
                    // divided difference c⃯뾽 = (ϯ뾽⃯뾽ⁿ − ϯ뾽⃯뾽ⁿ)/(ϯ뾽⃯뾽 − ϯ뾽⃯뾽) with ϯ뾽⃯뾽 − ϯ뾽⃯뾽 = 2ϯ뾽, then c⃯뾽 = ϯ뾽⃯뾽ⁿ − c⃯뾽ϯ뾽⃯뾽
                    double l1n = Math.Pow(l1, power);
                    double l2n = Math.Pow(l2, power);

                    double c1 = (l1n - l2n) / (l1 - l2);
                    double c0 = l1n - c1 * l1;

                    // Bⁿ = c⃯뾽ï뾽I + c⃯뾽ï뾽B
                    return DenseMatrix.OfArray(new[,] {
                        { c0 + c1 * a, c1 * b },
                        { c1 * c,      c0 + c1 * d }
                    });
                }
            }
        }

        // larger diagonal blocks: generic binary powering
        return ComputeIntegerPowerBySquaring(block, power);
    }

    /// <summary>
    /// Mᵏ by binary (repeated-squaring) powering: ⌊log⃯뾽|k|⌋ squarings and popcount(|k|) − 1 further products.
    /// Negative exponents invert M once (LU) and power the inverse.
    /// </summary>
    /// <param name="matrix">Square real matrix.</param>
    /// <param name="power">Integer exponent k.</param>
    /// <returns>M raised to the power <paramref name="power"/>.</returns>
    private static RealMatrix ComputeIntegerPowerBySquaring(RealMatrix M, int power)
    {
        if (power == 0)
            return DenseMatrix.CreateIdentity(M.RowCount);

        if (power == 1)
            return M.Clone();

        // M⁻ᵏ = (M⁻ï뾽)ᵏ
        if (power < 0)
        {
            var M_inv = M.Inverse();
            return ComputeIntegerPowerBySquaring(M_inv, -power);
        }

        // invariant: result ï뾽 baseMatrixᵖ = Mᵏ throughout the loop
        var result = DenseMatrix.CreateIdentity(M.RowCount);
        var baseMatrix = M.Clone();
        int p = power;

        while (p > 0)
        {
            // low bit of p set: fold the current base power into the result
            if ((p & 1) == 1)
                result = (DenseMatrix)(result * baseMatrix);
            p >>= 1;
            // the last squaring is skipped because baseMatrix is no longer needed
            if (p > 0)
                baseMatrix *= baseMatrix;
        }

        return result;
    }


    /// <summary>
    /// e^M using the tolerance-only configuration shortcut.
    /// </summary>
    /// <param name="M">Square real matrix.</param>
    /// <param name="tolerance">Tolerance for the structure tests (diagonal / symmetric / skew-symmetric).</param>
    /// <returns>The matrix exponential e^M.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix ExpOfMatrix(this RealMatrix M, double tolerance)
    {
        return M.ExpOfMatrix(new RealSchurReduction.Config { Tolerance = tolerance });
    }

    /// <summary>
    /// e^M for a (numerically) diagonal M: exp applied to each diagonal entry.
    /// </summary>
    /// <param name="matrix">Diagonal matrix (asserted in debug builds).</param>
    /// <param name="tolerance">Tolerance of the diagonal test.</param>
    /// <returns>diag(e^(Mᵢᵢ)).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix ExpOfDiagonal(this RealMatrix M, double tolerance = Float64Utils.DefaultTolerance)
    {
        return M.MatrixFunctionOfDiagonal(Math.Exp, tolerance);
    }

    /// <summary>
    /// e^M for a (numerically) symmetric M via the eigendecomposition M = Vï뾽ϯ뾽ï뾽Vᵀ: e^M = Vï뾽e^ϯ뾽ï뾽Vᵀ.
    /// </summary>
    /// <param name="matrix">Symmetric matrix.</param>
    /// <param name="tolerance">Tolerance of the symmetry assertion.</param>
    /// <returns>The matrix exponential e^M.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix ExpOfSymmetric(this RealMatrix M, double tolerance = Float64Utils.DefaultTolerance)
    {
        return M.MatrixFunctionOfSymmetric(Math.Exp, tolerance);
    }


    /// <summary>
    /// e^A of a skew-symmetric A (the result is orthogonal). Sizes 1, 2 and 3 use closed forms; larger sizes
    /// use the real Schur form A = Qï뾽Tï뾽Qᵀ, where T of a skew-symmetric matrix is block diagonal with 2ï뾽2
    /// rotation-generator blocks, so e^A = Qï뾽e^Tï뾽Qᵀ is assembled by rotating the column pairs of Q.
    /// If the Schur reduction fails the general Padï뾽 exponential is used.
    /// </summary>
    /// <param name="matrix">Skew-symmetric matrix (symmetrized in place on a copy).</param>
    /// <param name="tolerance">Tolerance forwarded to the size-specific routines and the Padï뾽 fallback.</param>
    /// <returns>The orthogonal matrix e^A.</returns>
    /// <exception cref="ArgumentNullException">matrix is null.</exception>
    /// <exception cref="ArgumentException">matrix contains NaN or infinity.</exception>
    public static RealMatrix ExpOfSkewSymmetric(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        ArgumentNullException.ThrowIfNull(matrix);

        var n = matrix.Size();
        if (n == 0)
            return DenseMatrix.Create(0, 0, 0.0);

        // work on a dense copy with exact skew-symmetry enforced
        var a = DenseMatrix.OfMatrix(matrix);
        a.EnforceSkewSymmetryInPlace();

        // closed forms for the small sizes
        if (n == 1) return a.ExpOfSkewSymmetric1X1(tolerance);
        if (n == 2) return a.ExpOfSkewSymmetric2X2(tolerance);
        if (n == 3) return a.ExpOfSkewSymmetric3X3(tolerance);

        // ‖A‖F scales the tolerances and detects NaN/∞
        var scale = a.FrobeniusNorm();
        if (!double.IsFinite(scale))
            throw new ArgumentException("Matrix contains NaN or infinity.", nameof(matrix));

        // A = 0 ⇯뾽 e^A = I
        if (scale == 0.0)
            return DenseMatrix.CreateIdentity(n);

        var schurResult = a.RealSchur(MachineEpsilon * scale);
        if (!schurResult.Success)
            return ExpViaPade(a, new RealSchurReduction.Config { Tolerance = tolerance });

        var q = schurResult.SchurVectors;
        var t = schurResult.QuasiTriangularMatrix;

        // 2ï뾽2 blocks are recognised when |t[i+1, i]| exceeds a scale-relative round-off threshold
        var blockTolerance = 64.0 * MachineEpsilon * scale;
        // qExpT starts as Q and receives Qï뾽e^T column pair by column pair
        var qExpT = DenseMatrix.OfMatrix(q);

        var i = 0;
        while (i < n)
        {
            if (i + 1 < n && Math.Abs(t[i + 1, i]) > blockTolerance)
            {
                // skew 2ï뾽2 block [[0, ϯ뾽], [−ϯ뾽, 0]] (ϯ뾽 = ï뾽(t⃯뾽⃯뾽 − t⃯뾽⃯뾽) averages round-off); its exponential is
                // the rotation R(ϯ뾽) = [[cos ϯ뾽, sin ϯ뾽], [−sin ϯ뾽, cos ϯ뾽]]
                var omega = 0.5 * (t[i, i + 1] - t[i + 1, i]);
                var cosA = Math.Cos(omega);
                var sinA = Math.Sin(omega);

                // columns (q⃯뾽, q⃯뾽) of Qï뾽R(ϯ뾽): q⃯뾽 ⇯뾽 q⃯뾽ï뾽cos ϯ뾽 − q⃯뾽ï뾽sin ϯ뾽, q⃯뾽 ⇯뾽 q⃯뾽ï뾽sin ϯ뾽 + q⃯뾽ï뾽cos ϯ뾽
                for (var r = 0; r < n; r++)
                {
                    var q1 = q[r, i];
                    var q2 = q[r, i + 1];

                    qExpT[r, i] = q1 * cosA - q2 * sinA;
                    qExpT[r, i + 1] = q1 * sinA + q2 * cosA;
                }

                i += 2;
            }
            else
            {
                // 1ï뾽1 block of a skew matrix is 0: e^0 = 1, column copied unchanged
                i++;
            }
        }

        // (Qï뾽e^T)ï뾽Qᵀ = e^A
        return qExpT.TransposeAndMultiply(q);
    }

    /// <summary>
    /// e^A of a 1ï뾽1 skew-symmetric matrix: A = [0] so e^A = [1].
    /// </summary>
    /// <param name="matrix">1ï뾽1 skew-symmetric matrix (asserted in debug builds).</param>
    /// <param name="tolerance">Tolerance of the debug assertion.</param>
    /// <returns>The 1ï뾽1 identity.</returns>
    public static RealMatrix ExpOfSkewSymmetric1X1(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        Debug.Assert(matrix.IsSquareOfSize(1) && matrix.IsSkewSymmetric(tolerance));

        return RealMatrix.Build.DenseIdentity(1);
    }

    /// <summary>
    /// e^A of the 2ï뾽2 skew-symmetric matrix A = [[0, a], [−a, 0]]: e^A = [[cos a, sin a], [−sin a, cos a]].
    /// </summary>
    /// <param name="matrix">2ï뾽2 skew-symmetric matrix (asserted in debug builds).</param>
    /// <param name="tolerance">Tolerance of the debug assertion.</param>
    /// <returns>The plane rotation by the angle −a.</returns>
    public static RealMatrix ExpOfSkewSymmetric2X2(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        Debug.Assert(matrix.IsSquareOfSize(2) && matrix.IsSkewSymmetric(tolerance));

        var a = matrix[0, 1];
        var cosA = Math.Cos(a);
        var sinA = Math.Sin(a);

        return RealMatrix.Build.DenseOfArray(new[,] {
            { cosA, sinA },
            { -sinA, cosA }
        });
    }

    /// <summary>
    /// e^A of a 3ï뾽3 skew-symmetric matrix by Rodrigues' formula: with the axis vector w = (w⃯뾽, w⃯뾽, w⃯뾽) defined by
    /// A = [[0, −w⃯뾽, w⃯뾽], [w⃯뾽, 0, −w⃯뾽], [−w⃯뾽, w⃯뾽, 0]], ϯ뾽 = ‖w‖ and ŵ = w/ϯ뾽,
    /// e^A = cos ϯ뾽ï뾽I + (1 − cos ϯ뾽)ï뾽ŵï뾽ŵᵀ + sin ϯ뾽ï뾽[ŵ]ï뾽. For ϯ뾽 &lt; tolerance the first-order expansion I + A is used.
    /// </summary>
    /// <param name="matrix">3ï뾽3 skew-symmetric matrix (asserted in debug builds).</param>
    /// <param name="tolerance">Threshold below which ϯ뾽 is treated as zero.</param>
    /// <returns>The rotation matrix e^A.</returns>
    public static RealMatrix ExpOfSkewSymmetric3X3(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        Debug.Assert(matrix.IsSquareOfSize(3) && matrix.IsSkewSymmetric(tolerance));

        // axis components read from the strictly upper / lower triangle
        var w1 = matrix[2, 1];
        var w2 = matrix[0, 2];
        var w3 = matrix[1, 0];

        // ϯ뾽 = ‖w‖ is the rotation angle
        var theta = Math.Sqrt(w1 * w1 + w2 * w2 + w3 * w3);

        // small angle: cos ϯ뾽 ≈ 1, sin ϯ뾽 ≈ ϯ뾽, so e^A ≈ I + A to first order
        if (theta < tolerance)
            return RealMatrix.Build.DenseIdentity(3) + matrix;

        var cosTheta = Math.Cos(theta);
        var sinTheta = Math.Sin(theta);
        var oneMinusCos = 1.0 - cosTheta;

        // normalise the axis: ŵ = w/ϯ뾽
        w1 /= theta;
        w2 /= theta;
        w3 /= theta;

        var result = RealMatrix.Build.Dense(3, 3);

        // entry (i, j): cos ϯ뾽ï뾽ϯ뾽ᵢⱼ + (1 − cos ϯ뾽)ï뾽ŵᵢŵⱼ + sin ϯ뾽ï뾽[ŵ]ï뾽ᵢⱼ
        result[0, 0] = cosTheta + oneMinusCos * w1 * w1;
        result[0, 1] = oneMinusCos * w1 * w2 - sinTheta * w3;
        result[0, 2] = oneMinusCos * w1 * w3 + sinTheta * w2;

        result[1, 0] = oneMinusCos * w2 * w1 + sinTheta * w3;
        result[1, 1] = cosTheta + oneMinusCos * w2 * w2;
        result[1, 2] = oneMinusCos * w2 * w3 - sinTheta * w1;

        result[2, 0] = oneMinusCos * w3 * w1 - sinTheta * w2;
        result[2, 1] = oneMinusCos * w3 * w2 + sinTheta * w1;
        result[2, 2] = cosTheta + oneMinusCos * w3 * w3;

        return result;
    }


    /// <summary>
    /// e^L of a G-skew-symmetric matrix L (LᵀG + GL = 0) for the diagonal metric G = diag(mᵢ), using the
    /// frame |T|ï뾽Lï뾽|T|⁻ï뾽 with |T| = diag(√|mᵢ|) (entries with |mᵢ| ≤ tolerance are scaled by 1 instead).
    /// For a definite metric the transformed matrix is genuinely skew-symmetric, so when
    /// <paramref name="assumePositiveDefinite"/> is set it is symmetrized and the orthogonal exponential is used;
    /// otherwise the general exponential is applied. The result is mapped back as |T|⁻ï뾽ï뾽e^(L̃)ï뾽|T|.
    /// </summary>
    /// <param name="matrix">G-skew-symmetric matrix L.</param>
    /// <param name="metricDiagonal">Diagonal entries mᵢ of the metric G.</param>
    /// <param name="assumePositiveDefinite">If true, L̃ is forced skew-symmetric and e^L̃ is computed orthogonally.</param>
    /// <param name="tolerance">Threshold below which a metric entry is treated as unscaled (and forwarded to exp).</param>
    /// <returns>The matrix e^L.</returns>
    public static RealMatrix ExpOfMetricSkewSymmetric(this RealMatrix matrix, RealVector metricDiagonal, bool assumePositiveDefinite = false, double tolerance = Float64Utils.DefaultTolerance)
    {
        int n = matrix.RowCount;

        // |T| = diag(√|mᵢ|) and |T|⁻ï뾽 = diag(1/√|mᵢ|); a vanishing metric entry is left at scale 1
        var absTValues = new double[n];
        var absTInvValues = new double[n];

        for (int i = 0; i < n; i++)
        {
            double m = metricDiagonal[i];
            if (Math.Abs(m) > tolerance)
            {
                double sqrtM = Math.Sqrt(Math.Abs(m));
                absTValues[i] = sqrtM;
                absTInvValues[i] = 1.0 / sqrtM;
            }
            else
            {
                absTValues[i] = 1.0;
                absTInvValues[i] = 1.0;
            }
        }

        var absT = RealMatrix.Build.Diagonal(n, n, absTValues);
        var absTInv = RealMatrix.Build.Diagonal(n, n, absTInvValues);

        // normalised generator L̃ = |T|ï뾽Lï뾽|T|⁻ï뾽 (skew-symmetric when all metric signs agree)
        var L_normalized = absT * matrix * absTInv;

        RealMatrix expL_normalized;
        if (assumePositiveDefinite)
        {
            // definite metric: L̃ is exactly skew-symmetric up to round-off
            L_normalized.EnforceSkewSymmetryInPlace();
            expL_normalized = L_normalized.ExpOfSkewSymmetric(tolerance);
        }
        else
        {
            // indefinite metric: L̃ is only sign-twisted skew-symmetric, use the general exponential
            expL_normalized = L_normalized.ExpOfMatrix(tolerance);
        }

        // conjugate back: e^L = |T|⁻ï뾽ï뾽e^L̃ï뾽|T|
        var expL = absTInv * expL_normalized * absT;

        return expL;
    }

    /// <summary>
    /// e^L of a G-skew-symmetric matrix L expressed in a basis V whose coordinates carry the diagonal metric G:
    /// L̃ = Vᵀï뾽Lï뾽V is G-skew-symmetric in the diagonal coordinates, its exponential is computed by the diagonal-metric
    /// overload, and the result is mapped back as Vï뾽e^L̃ï뾽Vᵀ.
    /// </summary>
    /// <param name="matrix">G-skew-symmetric matrix L in the ambient basis.</param>
    /// <param name="metricDiagonal">Diagonal entries mᵢ of the metric in the V-coordinates.</param>
    /// <param name="V">Basis matrix (orthonormal with respect to the ambient Euclidean structure).</param>
    /// <param name="assumePositiveDefinite">Forwarded to the diagonal-metric overload.</param>
    /// <param name="tolerance">Forwarded to the diagonal-metric overload.</param>
    /// <returns>The matrix e^L in the ambient basis.</returns>
    public static RealMatrix ExpOfMetricSkewSymmetric(
        this RealMatrix matrix,
        RealVector metricDiagonal,
        RealMatrix V,
        bool assumePositiveDefinite = false,
        double tolerance = Float64Utils.DefaultTolerance)
    {
        // L̃ = Vᵀï뾽Lï뾽V
        var lTilde = V.TransposeThisAndMultiply(matrix * V);

        var expLTilde =
            lTilde.ExpOfMetricSkewSymmetric(metricDiagonal, assumePositiveDefinite, tolerance);

        // Vï뾽e^L̃ï뾽Vᵀ
        return (V * expLTilde).TransposeAndMultiply(V);
    }

    /// <summary>
    /// e^L of a matrix that is skew-symmetric with respect to a Witt (hyperbolic-split) metric of signature
    /// (p, q) = (<paramref name="positiveDimensions"/>, <paramref name="negativeDimensions"/>): the first
    /// 2ï뾽min(p, q) indices form null pairs (2k, 2k + 1) and the remaining |p − q| indices carry the definite tail.
    /// A definite metric (p = 0 or q = 0) simply uses the orthogonal exponential of the skew-symmetrized input;
    /// otherwise the Witt-skew part is enforced in place on a copy and the general exponential is applied.
    /// </summary>
    /// <param name="matrix">Square matrix of size p + q.</param>
    /// <param name="positiveDimensions">Number p of positive metric directions.</param>
    /// <param name="negativeDimensions">Number q of negative metric directions.</param>
    /// <param name="tolerance">Forwarded to the exponential routines.</param>
    /// <returns>The matrix e^L.</returns>
    /// <exception cref="ArgumentNullException">matrix is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">p or q is negative.</exception>
    /// <exception cref="ArgumentException">p = q = 0, matrix is not square, or its size ≠ p + q.</exception>
    public static RealMatrix ExpOfWittMetricSkewSymmetric(this RealMatrix matrix, int positiveDimensions, int negativeDimensions, double tolerance = Float64Utils.DefaultTolerance)
    {
        ArgumentNullException.ThrowIfNull(matrix);

        if (positiveDimensions < 0)
            throw new ArgumentOutOfRangeException(nameof(positiveDimensions), "Positive dimensions must be >= 0.");
        if (negativeDimensions < 0)
            throw new ArgumentOutOfRangeException(nameof(negativeDimensions), "Negative dimensions must be >= 0.");
        if (positiveDimensions == 0 && negativeDimensions == 0)
            throw new ArgumentException("At least one dimension must be positive.");

        int dim = matrix.RowCount;
        int expectedDim = positiveDimensions + negativeDimensions;
        if (matrix.ColumnCount != dim)
            throw new ArgumentException("Matrix must be square.", nameof(matrix));
        if (dim != expectedDim)
            throw new ArgumentException(
                $"Matrix dimension ({dim}) does not match Witt signature " +
                $"(p={positiveDimensions}, q={negativeDimensions}, expected dim={expectedDim}).",
                nameof(matrix));

        // signature bookkeeping: r = min(p, q) null pairs, |p − q| definite tail dimensions with sign +1 (p ≥ q) or −1
        int nullPairs = Math.Min(positiveDimensions, negativeDimensions);
        int tailDim   = Math.Abs(positiveDimensions - negativeDimensions);
        double tailSign = positiveDimensions >= negativeDimensions ? 1.0 : -1.0;

        // definite metric: ordinary skew-symmetric matrix
        if (nullPairs == 0)
        {
            var sanitized = matrix.Clone();
            sanitized.EnforceSkewSymmetryInPlace();
            return sanitized.ExpOfSkewSymmetric(tolerance);
        }

        // 1ï뾽1 matrix: e^A = [1]
        if (dim == 1)
            return RealMatrix.Build.DenseIdentity(1);

        // project onto the Witt-skew-symmetric subspace, then use the general exponential
        var sanitizedMatrix = matrix.Clone();
        sanitizedMatrix.EnforceWittMetricSkewSymmetryInPlace(nullPairs, tailSign);

        return sanitizedMatrix.ExpOfMatrix(tolerance);
    }

    /// <summary>
    /// Replaces M in place by its projection onto the matrices that are skew-symmetric with respect to a Witt
    /// metric with <paramref name="nullPairCount"/> null pairs occupying the indices 0 … 2r − 1 (partner index
    /// i ⋯뾽 1) and a definite tail with sign <paramref name="tailSign"/>. With ϯ뾽(i) = i ⋯뾽 1 for i &lt; 2r and
    /// ϯ뾽(i) = i otherwise, and factor = 1 when i, j are both inside or both outside the null-pair region and
    /// factor = tailSign otherwise, the enforced relation is M[ϯ뾽(j), ϯ뾽(i)] = −factorï뾽M[i, j], realised as
    /// M[i, j] ⇯뾽 ï뾽(M[i, j] − factorï뾽M[ϯ뾽(j), ϯ뾽(i)]) with the partner entry set to −factorï뾽(that value);
    /// the two off-diagonal entries of each null-pair diagonal 2ï뾽2 block are set to zero.
    /// </summary>
    /// <param name="matrix">Square matrix to modify (must have at least 2ï뾽nullPairCount rows).</param>
    /// <param name="nullPairCount">Number r of null pairs at the leading indices.</param>
    /// <param name="tailSign">Sign (+1 or −1) of the definite part of the metric.</param>
    public static void EnforceWittMetricSkewSymmetryInPlace(this RealMatrix matrix, int nullPairCount, double tailSign)
    {
        var dim  = matrix.RowCount;
        var twoR = 2 * nullPairCount;

        // dense storage: operate on the column-major value array directly
        if (matrix is DenseMatrix dense)
        {
            var values = dense.Values;

            // each four-element orbit {(i,j), (j,i), (ϯ뾽(i),ϯ뾽(j)), (ϯ뾽(j),ϯ뾽(i))} is visited once
            for (var i = 0; i < dim; i++)
            {
                var iInNull = i < twoR;
                var iPrime  = iInNull ? (i ^ 1) : i;

                for (var j = 0; j < dim; j++)
                {
                    var jInNull = j < twoR;
                    var jPrime  = jInNull ? (j ^ 1) : j;

                    // skip the already-processed half of each orbit
                    if (i > jPrime || (i == jPrime && j > iPrime)) continue;

                    // mirrored pair (i, ϯ뾽(i)): the coupling inside a null pair is forced to zero
                    if (i == jPrime && j == iPrime)
                    {
                        values[j * dim + i] = 0.0;
                        continue;
                    }

                    // factor = tailSign when exactly one index lies in the null-pair region
                    var factor = (iInNull == jInNull) ? 1.0 : tailSign;

                    // values[cï뾽dim + r] = M[r, c]: average M[i, j] with −factorï뾽M[ϯ뾽(j), ϯ뾽(i)]
                    var avg = 0.5 * (values[j * dim + i] - factor * values[iPrime * dim + jPrime]);
                    values[j * dim + i]              =  avg;
                    values[iPrime * dim + jPrime]    = -factor * avg;
                }
            }
        }
        else
        {
            // generic storage: the same formula entry by entry from a copy of the original
            var source = matrix.Clone();
            for (var i = 0; i < dim; i++)
            {
                var iInNull = i < twoR;
                var iPrime  = iInNull ? (i ^ 1) : i;
                for (var j = 0; j < dim; j++)
                {
                    var jInNull = j < twoR;
                    var jPrime  = jInNull ? (j ^ 1) : j;
                    var factor  = (iInNull == jInNull) ? 1.0 : tailSign;
                    matrix[i, j] = 0.5 * (source[i, j] - factor * source[jPrime, iPrime]);
                }
            }
        }
    }


    /// <summary>
    /// Block-level fallback for exp or log on a matrix close to the identity (or any matrix for exp).
    /// exp: [13/13] Padï뾽 approximant with numerator coefficients b⃯뾽 … b⃯뾽⃯뾽 in Horner form over Mï뾽, M⁴, M⁶,
    /// r(M) = (V − U)⁻ï뾽(V + U) with U the odd part and V the even part.
    /// log: Mercator series log(M) = ϯ뾽 (i from 1 to 60) (−1)ⁱ⁺ï뾽ï뾽Xⁱ/i with X = M − I, stopping when the
    /// ∞-norm of a term drops below config.PadeTolerance (converges only for ‖X‖ &lt; 1).
    /// </summary>
    /// <param name="M">Square matrix.</param>
    /// <param name="isExp">True for e^M, false for log(M).</param>
    /// <param name="config">Supplies PadeTolerance for the log series.</param>
    /// <returns>e^M or log(M).</returns>
    private static RealMatrix FunctionPadeFallback(RealMatrix M, bool isExp, RealSchurReduction.Config config)
    {
        int n = M.RowCount;
        var I = DenseMatrix.CreateIdentity(n);

        if (isExp)
        {
            // [13/13] Padï뾽 numerator coefficients b⃯뾽 … b⃯뾽⃯뾽, normalised to b⃯뾽 = 1
            double[] c =
            [
                1.0, 0.5, 0.12, 0.0183333333333333, 0.0019927536231884, 1.63043478260869E-04,
                1.0351966873706E-05, 5.175983436853E-07, 2.0431513566525E-08, 6.30602270571759E-10,
                1.48377004840414E-11, 2.52915349159796E-13, 2.81017054621996E-15, 1.54404975067031E-17
            ];

            var M2 = M * M;
            var M4 = M2 * M2;
            var M6 = M4 * M2;

            // U = odd part = Mï뾽ϯ뾽 b⃯뾽⃯뾽⃯뾽⃯뾽ï뾽Mï뾽ᵏ, V = even part = ϯ뾽 b⃯뾽⃯뾽ï뾽Mï뾽ᵏ (Horner grouping by M⁶)
            var U = M * (M6 * (c[13]*M6 + c[11]*M4 + c[9]*M2) + c[7]*M6 + c[5]*M4 + c[3]*M2 + c[1]*I);
            var V = M6 * (c[12]*M6 + c[10]*M4 + c[8]*M2) + c[6]*M6 + c[4]*M4 + c[2]*M2 + c[0]*I;

            // numerator P = V + U, denominator Q = V − U; solves Qï뾽X = P for X = Q⁻ï뾽P
            var P = V + U;
            var Q = V - U;

            return Q.Solve(P);
        }

        // log(M) = log(I + X), X = M − I: partial sum starts with the linear term
        var X = M - I;
        var logM = X.Clone();
        var currentTerm = X.Clone();
        double sign = -1.0;

        // term i is (−1)ⁱ⁺ï뾽ï뾽Xⁱ/i; stop when ‖term‖∞ &lt; config.PadeTolerance
        for (int i = 2; i <= 60; i++)
        {
            // currentTerm ⇯뾽 Xⁱ (invariant at the top of the loop: currentTerm = Xⁱ⁻ï뾽)
            currentTerm *= X;
            var term = currentTerm * (sign / i);
            if (term.InfinityNorm() < config.PadeTolerance) break;
            logM += term;
            sign = -sign;
        }

        return logM;
    }

    /// <summary>
    /// Truncated Taylor series fallback for exp or log, at most 30 terms, stopping when the ∞-norm of the next
    /// term is below config.PadeTolerance.
    /// exp: e^M = ϯ뾽 Mᵏ/k! with the term updated as term ⇯뾽 termï뾽M/k.
    /// log: log(M) = ϯ뾽 (−1)ⁱ⁺ï뾽ï뾽Xⁱ/i with X = M − I (converges only for ‖X‖ &lt; 1).
    /// </summary>
    /// <param name="M">Square matrix.</param>
    /// <param name="isExp">True for e^M, false for log(M).</param>
    /// <param name="config">Supplies PadeTolerance for the stopping test.</param>
    /// <returns>e^M or log(M).</returns>
    private static RealMatrix FunctionTaylorFallback(RealMatrix M, bool isExp, RealSchurReduction.Config config)
    {
        int n = M.RowCount;
        var I = DenseMatrix.CreateIdentity(n);

        // e^M: term⃯뾽 = Mᵏ/k! obtained from term⃯뾽⃯뾽⃯뾽 = Mᵏ⁻ï뾽/(k−1)! by term⃯뾽⃯뾽⃯뾽ï뾽M/k
        if (isExp)
        {
            var term = I.Clone();
            var expM = I.Clone();
            for (int i = 1; i <= 30; i++)
            {
                term = (term * M) / i;
                if (term.InfinityNorm() < config.PadeTolerance) break;
                expM += term;
            }
            return expM;
        }
        else
        {
            // log(M) = log(I + X), X = M − I; alternating Mercator series
            var X = M - I;
            var logM = X.Clone();
            var currentTerm = X.Clone();
            double sign = -1.0;
            // invariant: currentTerm = Xⁱ⁻ï뾽 at the top of iteration i; term = (−1)ⁱ⁺ï뾽ï뾽Xⁱ/i
            for (int i = 2; i <= 30; i++)
            {
                currentTerm *= X;
                var term = currentTerm * (sign / i);
                if (term.InfinityNorm() < config.PadeTolerance) break;
                logM += term;
                sign = -sign;
            }
            return logM;
        }
    }


    /// <summary>
    /// Real logarithm log(M) using the tolerance-only configuration shortcut.
    /// </summary>
    /// <param name="M">Square real matrix.</param>
    /// <param name="tolerance">Tolerance for the definiteness test and for the Schur reduction.</param>
    /// <returns>log(M).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix LogOfMatrix(this RealMatrix M, double tolerance)
    {
        return M.LogOfMatrix(new RealSchurReduction.Config { Tolerance = tolerance });
    }

    /// <summary>
    /// Real logarithm of an orthogonal matrix using the tolerance-only configuration shortcut.
    /// </summary>
    /// <param name="M">Orthogonal matrix with det = +1.</param>
    /// <param name="tolerance">Tolerance of the orthogonality test.</param>
    /// <returns>The skew-symmetric matrix log(M).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix LogOfOrthogonal(this RealMatrix M, double tolerance)
    {
        return M.LogOfOrthogonal(new RealSchurReduction.Config { Tolerance = tolerance });
    }

    /// <summary>
    /// Real logarithm L (e^L = M) of a strictly orthogonal M, i.e. the skew-symmetric generator of the rotation.
    /// Sizes 1 and 2 use the closed forms L = [0] and L = ϯ뾽ï뾽[[0, −1], [1, 0]] with ϯ뾽 = atan2(s, c),
    /// c = ï뾽(m⃯뾽⃯뾽 + m⃯뾽⃯뾽), s = ï뾽(m⃯뾽⃯뾽 − m⃯뾽⃯뾽); size 3 uses <see cref="LogOfRotation3D"/>; larger sizes use the real
    /// Schur form: each 2ï뾽2 block gives a rotation angle ϯ뾽 and each −1 eigenvalue is recorded, −1 eigenvalues must
    /// come in pairs which are coupled by ï뾽ϯ뾽 so that the result is real. The result is symmetrized to exact
    /// skew-symmetry. If the Schur reduction fails the general logarithm (then skew-symmetrized) is used.
    /// </summary>
    /// <param name="M">Orthogonal matrix.</param>
    /// <param name="config">Schur configuration; null selects the default.</param>
    /// <returns>The skew-symmetric matrix log(M).</returns>
    /// <exception cref="ArgumentNullException">M is null.</exception>
    /// <exception cref="ArgumentException">M is not square, not orthogonal to tolerance, or has det = −1.</exception>
    public static RealMatrix LogOfOrthogonal(this RealMatrix M, RealSchurReduction.Config? config = null)
    {
        ArgumentNullException.ThrowIfNull(M);
        config ??= new RealSchurReduction.Config();

        var n = M.RowCount;
        if (M.ColumnCount != n)
            throw new ArgumentException("Matrix must be square.", nameof(M));

        if (n == 0)
            return DenseMatrix.Create(0, 0, 0.0);

        // orthogonality is measured as ‖Mï뾽Mᵀ − I‖∞ and compared against max(config.Tolerance, 64ï뾽ϯ뾽ï뾽n)
        var orthogonalityError = (M.TransposeThisAndMultiply(M) - DenseMatrix.CreateIdentity(n)).InfinityNorm();
        var orthogonalityTolerance = Math.Max(config.Tolerance, 64.0 * MachineEpsilon * n);

        // the negated form also rejects NaN in the error
        if (!(orthogonalityError <= orthogonalityTolerance))
            throw new ArgumentException("Matrix must be strictly orthogonal to cleanly compute its logarithm.");

        // 1ï뾽1: M = [ï뾽1]; only +1 has a real logarithm
        if (n == 1)
        {
            if (M[0, 0] < 0)
                throw new ArgumentException("Real logarithm does not exist for orthogonal matrix with det = -1.");

            return DenseMatrix.Create(1, 1, 0.0);
        }

        // 2ï뾽2: rotation by ϯ뾽 with cos ϯ뾽 = c, sin ϯ뾽 = s; det &lt; 0 is a reflection
        if (n == 2)
        {
            var c = 0.5 * (M[0, 0] + M[1, 1]);
            var s = 0.5 * (M[1, 0] - M[0, 1]);

            if (M[0, 0] * M[1, 1] - M[0, 1] * M[1, 0] < 0)
                throw new ArgumentException("Real logarithm does not exist for orthogonal matrix with det = -1.");

            var theta = Math.Atan2(s, c);

            // log R(ϯ뾽) = ϯ뾽ï뾽[[0, −1], [1, 0]]
            return DenseMatrix.OfArray(new[,] {
                { 0.0, -theta },
                { theta, 0.0 }
            });
        }

        if (n == 3)
            return LogOfRotation3D(M);

        var schur = M.RealSchur(MachineEpsilon);
        if (!schur.Success)
        {
            // general logarithm of M; a rotation has a unique real logarithm, which must be skew-symmetric
            var fallback = M.LogOfMatrix(config);
            fallback.EnforceSkewSymmetryInPlace();
            return fallback;
        }

        var q = schur.SchurVectors;
        var t = schur.QuasiTriangularMatrix;

        // 2ï뾽2 blocks of an orthogonal quasi-triangular matrix are rotations: t = [[c, s], [−s, c]] with
        // c = ï뾽(tᵢᵢ + tᵢ⃯뾽⃯뾽,ᵢ⃯뾽⃯뾽), s = ï뾽(tᵢ,ᵢ⃯뾽⃯뾽 − tᵢ⃯뾽⃯뾽,ᵢ), angle ϯ뾽 = atan2(s, c)
        var blockTolerance = 64.0 * MachineEpsilon;
        var logT = new DenseMatrix(n, n);
        var minusOnes = new List<int>();

        var i = 0;
        while (i < n)
        {
            if (i + 1 < n && Math.Abs(t[i + 1, i]) > blockTolerance)
            {
                var c = 0.5 * (t[i, i] + t[i + 1, i + 1]);
                var s = 0.5 * (t[i, i + 1] - t[i + 1, i]);
                var theta = Math.Atan2(s, c);

                // block B = [[c, s], [−s, c]] = exp(ϯ뾽ï뾽[[0, 1], [−1, 0]]), hence log B = ϯ뾽ï뾽[[0, 1], [−1, 0]]
                logT[i, i + 1] = theta;
                logT[i + 1, i] = -theta;
                i += 2;
            }
            else
            {
                // 1ï뾽1 block is ï뾽1; a −1 eigenvalue needs a partner to admit a real logarithm
                if (t[i, i] < 0.0)
                    minusOnes.Add(i);

                i++;
            }
        }

        // an odd number of −1 eigenvalues means det = −1
        if (minusOnes.Count % 2 != 0)
            throw new ArgumentException("Real logarithm does not exist for orthogonal matrix with det = -1.");

        // each pair of −1 eigenvalues (a, b) is coupled by log of −I⃯뾽 = ϯ뾽ï뾽[[0, 1], [−1, 0]]
        for (var p = 0; p < minusOnes.Count; p += 2)
        {
            var a = minusOnes[p];
            var b = minusOnes[p + 1];
            logT[a, b] = Math.PI;
            logT[b, a] = -Math.PI;
        }

        // L = Qï뾽logTï뾽Qᵀ, then forced exactly skew-symmetric
        var logM = q * logT.TransposeAndMultiply(q);
        logM.EnforceSkewSymmetryInPlace();

        return logM;
    }

    /// <summary>
    /// Real logarithm of a 3ï뾽3 rotation matrix R = e^(ϯ뾽ï뾽[k]ï뾽) (unit axis k, angle ϯ뾽), i.e. the skew-symmetric
    /// matrix ϯ뾽ï뾽[k]ï뾽. The axis-angle pair is obtained from w = (m⃯뾽⃯뾽 − m⃯뾽⃯뾽, m⃯뾽⃯뾽 − m⃯뾽⃯뾽, m⃯뾽⃯뾽 − m⃯뾽⃯뾽) = 2ï뾽sin ϯ뾽ï뾽k
    /// and ϯ뾽 = atan2(‖w‖, trace(R) − 1) = atan2(2ï뾽sin ϯ뾽, 2ï뾽cos ϯ뾽). For ϯ뾽 &lt; 1e-4 the factor ϯ뾽/(2ï뾽sin ϯ뾽) is taken
    /// from its series ï뾽 + ϯ뾽ï뾽/12 + 7ϯ뾽⁴/720; for ϯ뾽 ≤ ϯ뾽/2 as ϯ뾽/‖w‖; for larger ϯ뾽 the axis is recovered from the
    /// symmetric part (R − cos ϯ뾽ï뾽I)/(1 − cos ϯ뾽) = kï뾽kᵀ (largest diagonal entry, then the off-diagonals) and its
    /// sign is fixed against w.
    /// </summary>
    /// <param name="M">3ï뾽3 orthogonal matrix with det = +1.</param>
    /// <returns>The skew-symmetric matrix log(R).</returns>
    /// <exception cref="ArgumentException">det(M) &lt; 0.</exception>
    public static RealMatrix LogOfRotation3D(this RealMatrix M)
    {
        double m00 = M[0, 0], m01 = M[0, 1], m02 = M[0, 2];
        double m10 = M[1, 0], m11 = M[1, 1], m12 = M[1, 2];
        double m20 = M[2, 0], m21 = M[2, 1], m22 = M[2, 2];

        // determinant via the Laplace expansion along the first row
        var det =
            m00 * (m11 * m22 - m12 * m21) -
            m01 * (m10 * m22 - m12 * m20) +
            m02 * (m10 * m21 - m11 * m20);

        // a reflection has no real logarithm
        if (det < 0)
            throw new ArgumentException("Real logarithm does not exist for orthogonal matrix with det = -1.");

        // w = R − Rᵀ (axial vector): ‖w‖ = 2ï뾽sin ϯ뾽
        var wx = m21 - m12;
        var wy = m02 - m20;
        var wz = m10 - m01;

        var r = Math.Sqrt(wx * wx + wy * wy + wz * wz);
        // trace(R) − 1 = 2ï뾽cos ϯ뾽, so atan2 gives ϯ뾽 ∈ [0, ϯ뾽]
        var theta = Math.Atan2(r, m00 + m11 + m22 - 1.0);

        var L = DenseMatrix.Create(3, 3, 0.0);
        double kx, ky, kz;

        // ϯ뾽 ≈ 0: ‖w‖ ≈ 0, use the series of ϯ뾽/(2ï뾽sin ϯ뾽) instead of ϯ뾽/‖w‖
        if (theta < 1e-4)
        {
            var theta2 = theta * theta;
            var multiplier = 0.5 + theta2 / 12.0 + 7.0 * theta2 * theta2 / 720.0;

            // L = (ϯ뾽/(2ï뾽sin ϯ뾽))ï뾽(R − Rᵀ): entries are −ϯ뾽ï뾽kz, ϯ뾽ï뾽ky, −ϯ뾽ï뾽kx above the diagonal
            L[0, 1] = multiplier * (m01 - m10); L[1, 0] = -L[0, 1];
            L[0, 2] = multiplier * (m02 - m20); L[2, 0] = -L[0, 2];
            L[1, 2] = multiplier * (m12 - m21); L[2, 1] = -L[1, 2];
            return L;
        }

        // ϯ뾽 ≤ ϯ뾽/2: sin ϯ뾽 is well conditioned, multiplier = ϯ뾽/(2ï뾽sin ϯ뾽) = ϯ뾽/‖w‖
        if (theta <= 0.5 * Math.PI)
        {
            var multiplier = theta / r;

            L[0, 1] = multiplier * (m01 - m10); L[1, 0] = -L[0, 1];
            L[0, 2] = multiplier * (m02 - m20); L[2, 0] = -L[0, 2];
            L[1, 2] = multiplier * (m12 - m21); L[2, 1] = -L[1, 2];
            return L;
        }

        // ϯ뾽 &gt; ϯ뾽/2: sin ϯ뾽 is small, so recover k from the symmetric part kkᵀ = (R − cos ϯ뾽ï뾽I)/(1 − cos ϯ뾽)
        var oneMinusCos = 1.0 - Math.Cos(theta);
        var b00 = (m00 - Math.Cos(theta)) / oneMinusCos;
        var b11 = (m11 - Math.Cos(theta)) / oneMinusCos;
        var b22 = (m22 - Math.Cos(theta)) / oneMinusCos;
        var b01 = 0.5 * (m01 + m10) / oneMinusCos;
        var b02 = 0.5 * (m02 + m20) / oneMinusCos;
        var b12 = 0.5 * (m12 + m21) / oneMinusCos;

        // take the square root of the largest diagonal entry (best conditioned) and divide the others by it
        if (b00 >= b11 && b00 >= b22)
        {
            kx = Math.Sqrt(Math.Max(0.0, b00));
            ky = b01 / kx;
            kz = b02 / kx;
        }
        else if (b11 >= b22)
        {
            ky = Math.Sqrt(Math.Max(0.0, b11));
            kx = b01 / ky;
            kz = b12 / ky;
        }
        else
        {
            kz = Math.Sqrt(Math.Max(0.0, b22));
            kx = b02 / kz;
            ky = b12 / kz;
        }

        // renormalise k to unit length
        var kNorm = Math.Sqrt(kx * kx + ky * ky + kz * kz);
        kx /= kNorm;
        ky /= kNorm;
        kz /= kNorm;

        // the sign of k is undetermined from kkᵀ; fix it so that k agrees with w = 2ï뾽sin ϯ뾽ï뾽k
        if (kx * wx + ky * wy + kz * wz < 0.0)
        {
            kx = -kx;
            ky = -ky;
            kz = -kz;
        }

        // L = ϯ뾽ï뾽[k]ï뾽 = ϯ뾽ï뾽[[0, −kz, ky], [kz, 0, −kx], [−ky, kx, 0]]
        L[0, 1] = -theta * kz; L[1, 0] = theta * kz;
        L[0, 2] = theta * ky; L[2, 0] = -theta * ky;
        L[1, 2] = -theta * kx; L[2, 1] = theta * kx;

        return L;
    }

    /// <summary>
    /// Real logarithm of a G-orthogonal matrix Q (QᵀGQ = G) for the diagonal metric G = diag(mᵢ), using the same
    /// |T| = diag(√|mᵢ|) normalisation as <see cref="ExpOfMetricSkewSymmetric(RealMatrix, RealVector, bool, double)"/>:
    /// Q̃ = |T|ï뾽Qï뾽|T|⁻ï뾽, log(Q̃) by <see cref="LogOfOrthogonal(RealMatrix, RealSchurReduction.Config?)"/> when
    /// <paramref name="assumePositiveDefinite"/> is set (definite metric ⇯뾽 Q̃ orthogonal) or by the general
    /// logarithm otherwise; then log(Q) = |T|⁻ï뾽ï뾽log(Q̃)ï뾽|T| and the result is projected onto the G-skew-symmetric
    /// matrices.
    /// </summary>
    /// <param name="Q">G-orthogonal matrix.</param>
    /// <param name="metricDiagonal">Diagonal entries mᵢ of the metric G.</param>
    /// <param name="assumePositiveDefinite">If true, Q̃ is treated as orthogonal and its rotation logarithm is used.</param>
    /// <param name="tolerance">Tolerance forwarded to the logarithm routines.</param>
    /// <returns>The G-skew-symmetric matrix log(Q).</returns>
    public static RealMatrix LogOfMetricOrthogonal(this RealMatrix Q, RealVector metricDiagonal, bool assumePositiveDefinite = false, double tolerance = Float64Utils.DefaultTolerance)
    {
        int n = Q.RowCount;

        // |T| = diag(√|mᵢ|) and |T|⁻ï뾽; entries with |mᵢ| ≤ tolerance are left at scale 1
        var absTValues = new double[n];
        var absTInvValues = new double[n];

        for (int i = 0; i < n; i++)
        {
            double m = metricDiagonal[i];
            if (Math.Abs(m) > tolerance)
            {
                double sqrtM = Math.Sqrt(Math.Abs(m));
                absTValues[i] = sqrtM;
                absTInvValues[i] = 1.0 / sqrtM;
            }
            else
            {
                absTValues[i] = 1.0;
                absTInvValues[i] = 1.0;
            }
        }

        var absT = RealMatrix.Build.Diagonal(n, n, absTValues);
        var absTInv = RealMatrix.Build.Diagonal(n, n, absTInvValues);

        // normalised matrix Q̃ = |T|ï뾽Qï뾽|T|⁻ï뾽
        var Q_normalized = absT * Q * absTInv;

        RealMatrix logQ_normalized;

        if (assumePositiveDefinite)
        {
            // definite metric: Q̃ is orthogonal up to round-off, use the rotation logarithm
            logQ_normalized = Q_normalized.LogOfOrthogonal(new RealSchurReduction.Config { Tolerance = tolerance });
        }
        else
        {
            // indefinite metric: general real logarithm (principal branch)
            logQ_normalized = Q_normalized.LogOfMatrix(new RealSchurReduction.Config { Tolerance = tolerance });
        }

        // conjugate back: log(Q) = |T|⁻ï뾽ï뾽log(Q̃)ï뾽|T|, then project onto the G-skew-symmetric subspace
        var logQ = absTInv * logQ_normalized * absT;

        logQ.EnforceMetricSkewSymmetryInPlace(metricDiagonal);

        return logQ;
    }

    /// <summary>
    /// Real logarithm of a G-orthogonal matrix Q expressed in a basis V whose coordinates carry the diagonal
    /// metric G: Q̃ = Vᵀï뾽Qï뾽V is handled by the diagonal-metric overload and the result is mapped back as
    /// Vï뾽log(Q̃)ï뾽Vᵀ and projected onto the G-skew-symmetric matrices in the ambient basis.
    /// </summary>
    /// <param name="Q">G-orthogonal matrix in the ambient basis.</param>
    /// <param name="metricDiagonal">Diagonal entries mᵢ of the metric in the V-coordinates.</param>
    /// <param name="V">Basis matrix (orthonormal with respect to the ambient Euclidean structure).</param>
    /// <param name="assumePositiveDefinite">Forwarded to the diagonal-metric overload.</param>
    /// <param name="tolerance">Forwarded to the diagonal-metric overload.</param>
    /// <returns>The G-skew-symmetric matrix log(Q) in the ambient basis.</returns>
    public static RealMatrix LogOfMetricOrthogonal(this RealMatrix Q, RealVector metricDiagonal, RealMatrix V, bool assumePositiveDefinite = false, double tolerance = Float64Utils.DefaultTolerance)
    {
        // Q̃ = Vᵀï뾽Qï뾽V
        var qTilde = V.TransposeThisAndMultiply(Q * V);

        var logQTilde = qTilde.LogOfMetricOrthogonal(metricDiagonal, assumePositiveDefinite, tolerance);

        // Vï뾽log(Q̃)ï뾽Vᵀ
        var logQ = (V * logQTilde).TransposeAndMultiply(V);

        // project onto the G-skew-symmetric matrices in the ambient basis
        logQ.EnforceMetricSkewSymmetryInPlace(metricDiagonal, V);

        return logQ;
    }


    /// <summary>
    /// Heuristic check of a computed logarithm: verifies that exp(logMatrix) reproduces originalMatrix via
    /// <see cref="ValidateMatrixExp(RealMatrix, RealMatrix, double)"/>.
    /// </summary>
    /// <param name="logMatrix">Candidate log(originalMatrix).</param>
    /// <param name="originalMatrix">The matrix whose logarithm was computed.</param>
    /// <param name="tolerance">Relative tolerance of the identity test.</param>
    /// <returns>True if the pair passes the exponential validation; false otherwise (including on any exception).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool ValidateMatrixLog(this RealMatrix logMatrix, RealMatrix originalMatrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        return originalMatrix.ValidateMatrixExp(logMatrix, tolerance);
    }


    /// <summary>
    /// f(M) for a (numerically) diagonal M: the scalar function f applied to each diagonal entry.
    /// </summary>
    /// <param name="M">Diagonal matrix (asserted in debug builds within tolerance).</param>
    /// <param name="f">Scalar function to apply to the diagonal entries.</param>
    /// <param name="tolerance">Tolerance of the debug diagonal test.</param>
    /// <returns>diag(f(M⃯뾽⃯뾽), …, f(M⃯뾽⃯뾽⃯뾽,⃯뾽⃯뾽⃯뾽)).</returns>
    public static RealMatrix MatrixFunctionOfDiagonal(this RealMatrix M, Func<double, double> f, double tolerance = Float64Utils.DefaultTolerance)
    {
        Debug.Assert(M.IsNearDiagonal(tolerance));

        var n = M.RowCount;
        var result = DenseMatrix.Create(n, n, 0.0);
        // off-diagonal entries stay zero; only the diagonal receives f
        for (int i = 0; i < n; i++)
            result[i, i] = f(M[i, i]);
        return result;
    }


    /// <summary>
    /// f(T) for an upper quasi-triangular T by Parlett's block recurrence over the blocks given by
    /// <paramref name="blockSizes"/> and <paramref name="blockStarts"/>. Diagonal blocks receive f from
    /// <paramref name="computeDiagBlock"/>; each off-diagonal block Fᵢⱼ (i &lt; j) is obtained from
    /// Tᵢᵢï뾽Fᵢⱼ − Fᵢⱼï뾽Tⱼⱼ = Fᵢᵢï뾽Tᵢⱼ − Tᵢⱼï뾽Fⱼⱼ + ϯ뾽⃯뾽 (Fᵢ⃯뾽ï뾽T⃯뾽ⱼ − Tᵢ⃯뾽ï뾽F⃯뾽ⱼ), k strictly between i and j, a Sylvester
    /// equation solved by <see cref="RealSchurReduction.SolveSylvester"/>. Blocks are processed by superdiagonal
    /// offset so that all Fᵢ⃯뾽 and F⃯뾽ⱼ on the right-hand side are already known.
    /// </summary>
    /// <param name="T">Upper quasi-triangular Schur factor.</param>
    /// <param name="blockSizes">Sizes of the diagonal blocks in order.</param>
    /// <param name="blockStarts">Start indices of the diagonal blocks in order.</param>
    /// <param name="computeDiagBlock">Function evaluated on each diagonal block.</param>
    /// <param name="config">Passed to the diagonal block function.</param>
    /// <returns>The upper quasi-triangular matrix f(T).</returns>
    private static RealMatrix ComputeParlettRecurrence(RealMatrix T, List<int> blockSizes, int[] blockStarts, DiagonalBlockFunction computeDiagBlock, RealSchurReduction.Config config)
    {
        int n = T.RowCount;
        var F = DenseMatrix.Create(n, n, 0);

        // stage 1: diagonal blocks f(Tᵢᵢ)
        for (int i = 0; i < blockSizes.Count; i++)
        {
            int start = blockStarts[i];
            int size = blockSizes[i];
            var tBlock = T.SubMatrix(start, size, start, size);
            F.SetSubMatrix(start, size, start, size, computeDiagBlock(tBlock, config));
        }

        // stage 2: off-diagonal blocks by increasing block distance; two scratch buffers of maximal block size are reused
        int maxBlockSize = blockSizes.Max();
        var tempMult1 = DenseMatrix.Create(maxBlockSize, maxBlockSize, 0.0);
        var tempMult2 = DenseMatrix.Create(maxBlockSize, maxBlockSize, 0.0);

        // loop over the block superdiagonals; blocks closer to the diagonal are already complete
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

                var RHS = DenseMatrix.Create(iSize, jSize, 0.0);

                var view1 = tempMult1.SubMatrix(0, iSize, 0, jSize);
                var view2 = tempMult2.SubMatrix(0, iSize, 0, jSize);

                // RHS ⇯뾽 Fᵢᵢï뾽Tᵢⱼ − Tᵢⱼï뾽Fⱼⱼ
                Fii.Multiply(Tij, view1);
                Tij.Multiply(Fjj, view2);
                view1.Subtract(view2, RHS);

                // RHS ⇯뾽 RHS + ϯ뾽⃯뾽 (Fᵢ⃯뾽ï뾽T⃯뾽ⱼ − Tᵢ⃯뾽ï뾽F⃯뾽ⱼ) for i &lt; k &lt; j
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

                // solve Tᵢᵢï뾽Fᵢⱼ − Fᵢⱼï뾽Tⱼⱼ = RHS (the solver's convention is T⃯뾽⃯뾽ï뾽X − Xï뾽T⃯뾽⃯뾽 = C)
                var Fij = RealSchurReduction.SolveSylvester(Tii, Tjj, RHS);
                F.SetSubMatrix(iStart, iSize, jStart, jSize, Fij);
            }
        }

        return F;
    }

    /// <summary>
    /// Diagonal-block delegate computing log(B) of a 1ï뾽1 or 2ï뾽2 block. 1ï뾽1: log(a) for a &gt; 0.
    /// 2ï뾽2 with complex eigenvalues ϯ뾽 ï뾽 iϯ뾽 (ϯ뾽 = (a + d)/2, ϯ뾽 = ï뾽√(−disc), disc = (a − d)ï뾽 + 4bc):
    /// log B = ï뾽ï뾽log(det B)ï뾽I + (ϯ뾽/ϯ뾽)ï뾽(B − ϯ뾽I) with ϯ뾽 = atan2(ϯ뾽, ϯ뾽) (the ϯ뾽/ϯ뾽 factor degenerates to 1/|ϯ뾽| when ϯ뾽 ≈ 0).
    /// 2ï뾽2 with real eigenvalues ϯ뾽⃯뾽,⃯뾽 = ϯ뾽 ï뾽 ϯ뾽: log B = f⃯뾽ï뾽I + f⃯뾽ï뾽(B − ϯ뾽I), f⃯뾽 = ï뾽(log ϯ뾽⃯뾽 + log ϯ뾽⃯뾽),
    /// f⃯뾽 = (log ϯ뾽⃯뾽 − log ϯ뾽⃯뾽)/(2ϯ뾽); for ϯ뾽 ≈ 0: f⃯뾽 = log ϯ뾽, f⃯뾽 = 1/ϯ뾽. A repeated negative eigenvalue ϯ뾽⃯뾽 = ϯ뾽⃯뾽 = −r
    /// without coupling is mapped to log rï뾽I + ϯ뾽ï뾽[[0, −1], [1, 0]]. Larger blocks use inverse scaling and squaring
    /// with repeated Bjï뾽rck–Hammarling square roots until ‖X − I‖∞ ≤ 0.05 and then the Mercator series.
    /// </summary>
    /// <param name="block">Square diagonal block.</param>
    /// <param name="config">Supplies Tolerance (positivity test), MaxSquareRoots and PadeTolerance.</param>
    /// <returns>log(block).</returns>
    /// <exception cref="ArgumentException">The block has no real logarithm (zero or unpaired negative eigenvalue, negative determinant, Jordan block at a negative eigenvalue).</exception>
    private static RealMatrix ComputeDiagonalBlockLog(RealMatrix block, RealSchurReduction.Config config)
    {
        int size = block.RowCount;

        // 1ï뾽1 block: needs a &gt; 0
        if (size == 1)
        {
            double val = block[0, 0];

            // |a| ≤ tolerance: singular
            if (Math.Abs(val) <= config.Tolerance)
                throw new ArgumentException($"Matrix is singular (eigenvalue {val}); real logarithm does not exist.");

            // a &lt; −tolerance: unpaired negative eigenvalue
            if (val < -config.Tolerance)
                throw new ArgumentException($"Matrix has unpaired negative real eigenvalue ({val}); real logarithm does not exist.");

            return DenseMatrix.OfArray(new[,] { { Math.Log(val) } });
        }

        if (size == 2)
        {
            double a = block[0, 0], b = block[0, 1], c = block[1, 0], d = block[1, 1];
            double alpha = 0.5 * (a + d);
            double disc = (a - d) * (a - d) + 4.0 * b * c;

            // complex eigenvalue pair ϯ뾽 ï뾽 iϯ뾽
            if (disc < 0)
            {
                double beta = 0.5 * Math.Sqrt(-disc);
                double det = a * d - b * c;

                // det = |ϯ뾽|ï뾽 &lt; 0 cannot happen for a complex pair; a negative value flags an invalid block
                if (det < -1e-10)
                    throw new ArgumentException("Determinant is negative; real logarithm does not exist for this block.");

                // ï뾽ï뾽log(det) = log|ϯ뾽|; the det is floored at 1e-15 to avoid log(0)
                double logNorm = 0.5 * Math.Log(Math.Max(det, 1e-15));
                // ϯ뾽 = arg ϯ뾽 ∈ (0, ϯ뾽) since ϯ뾽 &gt; 0
                double theta = Math.Atan2(beta, alpha);

                // v = ϯ뾽/ϯ뾽 is the divided difference (log ϯ뾽⃯뾽 − log ϯ뾽⃯뾽)/(ϯ뾽⃯뾽 − ϯ뾽⃯뾽) = 2iϯ뾽/(2iϯ뾽); ϯ뾽 ≈ 0 ⇯뾽 limit 1/|ϯ뾽|
                double v = beta > 1e-14 ? theta / beta : 1.0 / Math.Max(Math.Abs(alpha), 1e-15);
                double halfDiff = 0.5 * (a - d);

                // log B = log|ϯ뾽|ï뾽I + vï뾽(B − ϯ뾽I)
                return DenseMatrix.OfArray(new[,] {
                    { logNorm + v * halfDiff, v * b },
                    { v * c, logNorm - v * halfDiff }
                });
            }
            else
            {
                // real eigenvalues ϯ뾽⃯뾽,⃯뾽 = ϯ뾽 ï뾽 ϯ뾽
                double delta = 0.5 * Math.Sqrt(disc);
                double l1 = alpha + delta;
                double l2 = alpha - delta;

                // both eigenvalues non-positive: a real logarithm exists only for ϯ뾽⃯뾽 = ϯ뾽⃯뾽 = −r with zero coupling
                if (l1 <= config.Tolerance && l2 <= config.Tolerance)
                {
                    if (Math.Abs(l1 - l2) > 1e-10)
                        throw new ArgumentException($"Matrix has distinct negative real eigenvalues ({l1}, {l2}); real logarithm does not exist.");

                    // non-zero off-diagonals with a repeated eigenvalue form a Jordan block: no real logarithm
                    if (Math.Abs(b) > 1e-10 || Math.Abs(c) > 1e-10)
                        throw new ArgumentException("Matrix has a Jordan block for a negative eigenvalue; real logarithm does not exist.");

                    // log(−r) = log r + iϯ뾽 on the pair: real 2ï뾽2 form log rï뾽I + ϯ뾽ï뾽[[0, −1], [1, 0]]
                    double r = -l1;
                    double logR = Math.Log(r);
                    return DenseMatrix.OfArray(new[,] {
                        { logR, -Math.PI },
                        { Math.PI, logR }
                    });
                }

                // exactly one non-positive eigenvalue: unpaired, no real logarithm
                if (l1 <= config.Tolerance || l2 <= config.Tolerance)
                    throw new ArgumentException($"Matrix has non-positive real eigenvalues ({l1}, {l2}); real logarithm does not exist.");

                // ϯ뾽 ≈ 0 (repeated positive eigenvalue ϯ뾽): log B = log ϯ뾽ï뾽I + (1/ϯ뾽)ï뾽(B − ϯ뾽I)
                if (delta < 1e-14)
                {
                    double logAlpha = Math.Log(alpha);
                    double invAlpha = 1.0 / alpha;
                    return DenseMatrix.OfArray(new[,] {
                        { logAlpha + invAlpha * 0.5 * (a - d), invAlpha * b },
                        { invAlpha * c, logAlpha - invAlpha * 0.5 * (a - d) }
                    });
                }
                else
                {
                    // divided difference f⃯뾽 = (log ϯ뾽⃯뾽 − log ϯ뾽⃯뾽)/(ϯ뾽⃯뾽 − ϯ뾽⃯뾽), f⃯뾽 = ï뾽(log ϯ뾽⃯뾽 + log ϯ뾽⃯뾽)
                    double log1 = Math.Log(l1), log2 = Math.Log(l2);
                    double f0 = 0.5 * (log1 + log2);
                    double f1 = (log1 - log2) / (2.0 * delta);

                    // log B = f⃯뾽ï뾽I + f⃯뾽ï뾽(B − ϯ뾽I)
                    double halfDiff = 0.5 * (a - d);
                    return DenseMatrix.OfArray(new[,] {
                        { f0 + f1 * halfDiff, f1 * b },
                        { f1 * c, f0 - f1 * halfDiff }
                    });
                }
            }
        }

        // larger blocks: inverse scaling and squaring; X ⇯뾽 √X until ‖X − I‖∞ ≤ 0.05, at most config.MaxSquareRoots roots
        var currentBlock = block.Clone();
        var identity = DenseMatrix.CreateIdentity(size);
        int s = 0;

        while ((currentBlock - identity).InfinityNorm() > 0.05 && s < config.MaxSquareRoots)
        {
            currentBlock = ComputeRealSquareRoot(currentBlock);
            s++;
        }

        // log B = 2^sï뾽log(X)
        var logScaled = FunctionPadeFallback(currentBlock, isExp: false, config);
        return logScaled * Math.Pow(2, s);
    }

    /// <summary>
    /// Diagonal-block delegate computing e^B of a 1ï뾽1 or 2ï뾽2 block in closed form; larger blocks use
    /// scaling and squaring with the [13/13] Padï뾽 kernel of <see cref="FunctionPadeFallback"/>.
    /// 2ï뾽2 with complex eigenvalues ϯ뾽 ï뾽 iϯ뾽 (ϯ뾽 = (a + d)/2, ϯ뾽 = ï뾽√(−disc), disc = (a − d)ï뾽 + 4bc):
    /// e^B = e^ϯ뾽ï뾽(cos ϯ뾽ï뾽I + (sin ϯ뾽/ϯ뾽)ï뾽(B − ϯ뾽I)), with sin ϯ뾽/ϯ뾽 ⇯뾽 1 as ϯ뾽 ⇯뾽 0.
    /// 2ï뾽2 with real eigenvalues ϯ뾽⃯뾽,⃯뾽 = ϯ뾽 ï뾽 ϯ뾽: e^B = f⃯뾽ï뾽I + f⃯뾽ï뾽(B − ϯ뾽I), f⃯뾽 = ï뾽(e^ϯ뾽⃯뾽 + e^ϯ뾽⃯뾽),
    /// f⃯뾽 = (e^ϯ뾽⃯뾽 − e^ϯ뾽⃯뾽)/(2ϯ뾽); for ϯ뾽 ≈ 0: e^B = e^ϯ뾽ï뾽(I + (B − ϯ뾽I)).
    /// </summary>
    /// <param name="block">Square diagonal block.</param>
    /// <param name="config">Supplies PadeTolerance for larger blocks.</param>
    /// <returns>e^B.</returns>
    private static RealMatrix ComputeDiagonalBlockExp(RealMatrix block, RealSchurReduction.Config config)
    {
        int size = block.RowCount;

        // 1ï뾽1 block: (e^a)
        if (size == 1)
        {
            return DenseMatrix.OfArray(new[,] { { Math.Exp(block[0, 0]) } });
        }

        if (size == 2)
        {
            double a = block[0, 0], b = block[0, 1], c = block[1, 0], d = block[1, 1];
            double alpha = 0.5 * (a + d);
            double disc = (a - d) * (a - d) + 4.0 * b * c;

            // complex pair ϯ뾽 ï뾽 iϯ뾽
            if (disc < 0)
            {
                double beta = 0.5 * Math.Sqrt(-disc);
                double expAlpha = Math.Exp(alpha);
                double cosBeta = Math.Cos(beta);

                // sin(ϯ뾽)/ϯ뾽 with the removable singularity at ϯ뾽 = 0 removed
                double sinBetaDivBeta = beta > 1e-14 ? Math.Sin(beta) / beta : 1.0;
                double halfDiff = 0.5 * (a - d);

                // e^B = e^ϯ뾽ï뾽(cos ϯ뾽ï뾽I + (sin ϯ뾽/ϯ뾽)ï뾽(B − ϯ뾽I))
                double m00 = expAlpha * (cosBeta + sinBetaDivBeta * halfDiff);
                double m01 = expAlpha * (sinBetaDivBeta * b);
                double m10 = expAlpha * (sinBetaDivBeta * c);
                double m11 = expAlpha * (cosBeta - sinBetaDivBeta * halfDiff);

                return DenseMatrix.OfArray(new[,] { { m00, m01 }, { m10, m11 } });
            }
            else
            {
                // real eigenvalues ϯ뾽⃯뾽,⃯뾽 = ϯ뾽 ï뾽 ϯ뾽
                double delta = 0.5 * Math.Sqrt(disc);
                double l1 = alpha + delta;
                double l2 = alpha - delta;

                // ϯ뾽 ≈ 0: repeated eigenvalue, (B − ϯ뾽I)ï뾽 = 0 so e^B = e^ϯ뾽ï뾽(I + (B − ϯ뾽I))
                if (delta < 1e-14)
                {
                    double expAlpha = Math.Exp(alpha);
                    return DenseMatrix.OfArray(new[,] {
                        { expAlpha * (1.0 + 0.5 * (a - d)), expAlpha * b },
                        { expAlpha * c, expAlpha * (1.0 - 0.5 * (a - d)) }
                    });
                }
                else
                {
                    // divided difference f⃯뾽 = (e^ϯ뾽⃯뾽 − e^ϯ뾽⃯뾽)/(2ϯ뾽), f⃯뾽 = ï뾽(e^ϯ뾽⃯뾽 + e^ϯ뾽⃯뾽)
                    double exp1 = Math.Exp(l1), exp2 = Math.Exp(l2);
                    double f0 = 0.5 * (exp1 + exp2);
                    double f1 = (exp1 - exp2) / (2.0 * delta);

                    // e^B = f⃯뾽ï뾽I + f⃯뾽ï뾽(B − ϯ뾽I)
                    double halfDiff = 0.5 * (a - d);
                    return DenseMatrix.OfArray(new[,] {
                        { f0 + f1 * halfDiff, f1 * b },
                        { f1 * c, f0 - f1 * halfDiff }
                    });
                }
            }
        }

        // larger blocks: choose s so that ‖B/2^s‖∞ ≤ 0.05, i.e. s = ⌈log⃯뾽(‖B‖∞/0.05)⌉
        double norm = block.InfinityNorm();
        int s = norm > 0.05 ? (int)Math.Max(0, Math.Ceiling(Math.Log(norm / 0.05, 2))) : 0;

        // Padï뾽 exponential of the scaled block
        var scaledBlock = s > 0 ? block / Math.Pow(2, s) : block.Clone();
        var expScaled = FunctionPadeFallback(scaledBlock, isExp: true, config);

        // undo the scaling by s squarings: e^B = (e^(B/2^s))^(2^s)
        for (int k = 0; k < s; k++)
        {
            expScaled = expScaled * expScaled;
        }
        return expScaled;
    }


    /// <summary>
    /// Real square root U (Uï뾽 = M) of an upper quasi-triangular M by the Bjï뾽rck–Hammarling recurrence on
    /// submatrices. 2ï뾽2 diagonal blocks are detected by |M[j+1, j]| &gt; 1e-14; a negative 1ï뾽1 eigenvalue ϯ뾽 needs a
    /// later equal (within 1e-10, absolute) unpaired negative eigenvalue, and the pair receives the root
    /// √|ϯ뾽|ï뾽[[0, 1], [−1, 0]] spread over the two diagonal positions. 2ï뾽2 diagonal blocks use
    /// U = (B + √det Bï뾽I)/t with t = √(trace B + 2ï뾽√det B). Off-diagonal blocks solve
    /// Uᵢᵢï뾽X + Xï뾽Uⱼⱼ = Mᵢⱼ − ϯ뾽 Uᵢ⃯뾽ï뾽U⃯뾽ⱼ (passed as SolveSylvester(Uᵢᵢ, −Uⱼⱼ, ï뾽)); a block is skipped when its
    /// right-hand side is below 1e-14.
    /// </summary>
    /// <param name="M">Upper quasi-triangular matrix.</param>
    /// <returns>U with Uï뾽 = M.</returns>
    /// <exception cref="ArgumentException">No real square root exists (unpaired negative eigenvalue, Jordan block at a negative eigenvalue, negative determinant 2ï뾽2 block).</exception>
    private static RealMatrix ComputeRealSquareRoot(RealMatrix M)
    {
        int n = M.RowCount;
        var U = DenseMatrix.Create(n, n, 0.0);

        var blockSizes = new List<int>();
        var blockStarts = new List<int>();

        // marks 1ï뾽1 positions already consumed as the partner of a negative eigenvalue
        bool[] paired = new bool[n];

        // stage 1: classify the diagonal blocks and fill the diagonal of U
        int j = 0;
        while (j < n)
        {
            blockStarts.Add(j);

            if (paired[j])
            {
                blockSizes.Add(1);
                j += 1;
                continue;
            }

            // a 2ï뾽2 block is recognised by a non-negligible subdiagonal entry
            bool is2x2 = (j + 1 < n) && Math.Abs(M[j + 1, j]) > 1e-14;

            if (!is2x2)
            {
                // negative 1ï뾽1 eigenvalue: search a later unpaired negative eigenvalue equal to it
                if (M[j, j] < 0)
                {
                    int matchIndex = -1;
                    for (int k = j + 1; k < n; k++)
                    {
                        if (paired[k]) continue;

                        bool is2x2_k = (k + 1 < n) && Math.Abs(M[k + 1, k]) > 1e-14;
                        if (is2x2_k)
                        {
                            k++;
                            continue;
                        }

                        // equality test is absolute (1e-10)
                        if (Math.Abs(M[k, k] - M[j, j]) < 1e-10)
                        {
                            matchIndex = k;
                            break;
                        }
                    }

                    if (matchIndex != -1)
                    {
                        // adjacent pair with coupling is a Jordan block at a negative eigenvalue
                        if (matchIndex == j + 1 && Math.Abs(M[j, matchIndex]) > 1e-10)
                            throw new ArgumentException("Matrix has a Jordan block for a negative eigenvalue; real square root does not exist.");

                        // pair (ϯ뾽, ϯ뾽), ϯ뾽 &lt; 0: root √|ϯ뾽|ï뾽[[0, 1], [−1, 0]] across the two positions
                        double val = Math.Sqrt(Math.Abs(M[j, j]));

                        U[j, j] = 0.0;
                        U[j, matchIndex] = val;
                        U[matchIndex, j] = -val;

                        paired[matchIndex] = true;
                        blockSizes.Add(1);
                        j += 1;
                    }
                    else
                    {
                        throw new ArgumentException($"Matrix has an unpaired negative real eigenvalue ({M[j, j]}); real square root does not exist.");
                    }
                }
                else
                {
                    // non-negative eigenvalue: Uⱼⱼ = √ϯ뾽
                    U[j, j] = Math.Sqrt(M[j, j]);
                    blockSizes.Add(1);
                    j += 1;
                }
            }
            else
            {
                // 2ï뾽2 block [[a, b], [c, d]]: U = (B + sï뾽I)/t, s = √det B, t = √(trace B + 2s)
                double a = M[j, j], b = M[j, j + 1], c = M[j + 1, j], d = M[j + 1, j + 1];
                double det = a * d - b * c;

                if (det < 0) throw new ArgumentException("Determinant is negative; real square root does not exist for this block.");

                double s = Math.Sqrt(det);
                double trace = a + d;
                double t_sq = trace + 2.0 * s;

                // tï뾽 ≤ 0 would mean trace B &lt; −2√det B, i.e. negative real eigenvalues
                if (t_sq <= 0) throw new ArgumentException("Invalid 2x2 block for real square root.");

                double t = Math.Sqrt(t_sq);
                double inv_t = 1.0 / t;

                U[j, j] = inv_t * (a + s);
                U[j, j + 1] = inv_t * b;
                U[j + 1, j] = inv_t * c;
                U[j + 1, j + 1] = inv_t * (d + s);

                blockSizes.Add(2);
                j += 2;
            }
        }

        // a single diagonal block needs no off-diagonal recurrence
        if (blockSizes.Count <= 1) return U;

        // stage 2: off-diagonal blocks by superdiagonal offset, one scratch buffer of maximal block size
        int maxBlockSize = blockSizes.Max();
        var tempWorkspace = DenseMatrix.Create(maxBlockSize, maxBlockSize, 0.0);

        for (int diagOffset = 1; diagOffset < blockSizes.Count; diagOffset++)
        {
            for (int i = 0; i < blockSizes.Count - diagOffset; i++)
            {
                int k = i + diagOffset;

                int iStart = blockStarts[i], iSize = blockSizes[i];
                int kStart = blockStarts[k], kSize = blockSizes[k];

                var U_ii = U.SubMatrix(iStart, iSize, iStart, iSize);
                var U_kk = U.SubMatrix(kStart, kSize, kStart, kSize);
                var RHS = M.SubMatrix(iStart, iSize, kStart, kSize);

                var view = tempWorkspace.SubMatrix(0, iSize, 0, kSize);

                // RHS ⇯뾽 Mᵢ⃯뾽 − ϯ뾽⃯뾽 Uᵢ⃯뾽ï뾽U⃯뾽⃯뾽 for i &lt; m &lt; k
                for (int m_idx = i + 1; m_idx < k; m_idx++)
                {
                    int mStart = blockStarts[m_idx], mSize = blockSizes[m_idx];
                    var U_im = U.SubMatrix(iStart, iSize, mStart, mSize);
                    var U_mk = U.SubMatrix(mStart, mSize, kStart, kSize);

                    U_im.Multiply(U_mk, view);
                    RHS.Subtract(view, RHS);
                }

                // a zero right-hand side gives a zero block without invoking the (possibly singular) Sylvester solve
                bool isRhsZero = true;
                for (int r = 0; r < RHS.RowCount; r++)
                {
                    for (int col = 0; col < RHS.ColumnCount; col++)
                    {
                        if (Math.Abs(RHS[r, col]) > 1e-14)
                        {
                            isRhsZero = false;
                            break;
                        }
                    }
                    if (!isRhsZero) break;
                }

                if (isRhsZero) continue;

                // Uᵢᵢï뾽X + Xï뾽U⃯뾽⃯뾽 = RHS is SolveSylvester's T⃯뾽⃯뾽ï뾽X − Xï뾽T⃯뾽⃯뾽 form with T⃯뾽⃯뾽 = −U⃯뾽⃯뾽
                var neg_U_kk = -U_kk;
                var U_ik = RealSchurReduction.SolveSylvester(U_ii, neg_U_kk, RHS);

                U.SetSubMatrix(iStart, iSize, kStart, kSize, U_ik);
            }
        }

        return U;
    }


    /// <summary>
    /// Machine epsilon of double precision (2⁻⁵ï뾽); the base unit for all round-off thresholds.
    /// </summary>
    private const double MachineEpsilon = 2.220446049250313e-16;


    /// <summary>
    /// Relative tolerance for treating two negative real eigenvalues as an equal (semisimple) pair and for
    /// treating their Schur coupling as zero.
    /// </summary>
    private const double NegativePairTolerance = 1e-10;


    /// <summary>
    /// Real square root X of M (Xï뾽 = M): the principal root when M has no negative real eigenvalues, otherwise a
    /// real non-principal root in which each equal (semisimple) pair of negative eigenvalues ϯ뾽 is sent to ï뾽i√|ϯ뾽|.
    /// Symmetric input within tolerance whose eigenvalues are ≥ −toleranceï뾽max|ϯ뾽| uses the eigendecomposition
    /// X = Vï뾽√ϯ뾽ï뾽Vᵀ (eigenvalues clamped at 0); all other input uses the real Schur form M = Qï뾽Tï뾽Qᵀ and the
    /// Bjï뾽rck–Hammarling recurrence <see cref="ComputeRealSquareRoot(DenseMatrix, RealMatrix)"/> on T, giving
    /// X = Qï뾽Uï뾽Qᵀ.
    /// </summary>
    /// <param name="M">Square real matrix.</param>
    /// <param name="config">Schur configuration; null selects the default.</param>
    /// <returns>The matrix √M.</returns>
    /// <exception cref="ArgumentNullException">M is null.</exception>
    /// <exception cref="ArgumentException">M is not square, or no real square root exists (unpaired negative eigenvalue, Jordan block at a negative or zero eigenvalue).</exception>
    /// <exception cref="InvalidOperationException">The Schur decomposition did not converge.</exception>
    public static RealMatrix SqrtOfMatrix(this RealMatrix M, RealSchurReduction.Config? config = null)
    {
        ArgumentNullException.ThrowIfNull(M);
        config ??= new RealSchurReduction.Config();

        var n = M.RowCount;
        if (M.ColumnCount != n)
            throw new ArgumentException("Matrix must be square.", nameof(M));

        if (n == 0)
            return DenseMatrix.Create(0, 0, 0.0);

        var tolerance = config.Tolerance;

        // symmetric path: eigendecomposition, eigenvalues clamped at zero to absorb tiny negative round-off
        if (IsSymmetricWithin(M, tolerance))
        {
            var evd = M.Evd(Symmetricity.Symmetric);
            var (minEigenValue, maxAbs) = EigenValueRange(evd);

            // positive semi-definite to relative tolerance
            if (minEigenValue >= -tolerance * maxAbs)
                return ComposeSymmetricFunction(evd, x => Math.Sqrt(Math.Max(x, 0.0)));
        }

        // general path: real Schur form
        var schur = M.RealSchur(config);
        if (!schur.Success)
            throw new InvalidOperationException("The real Schur decomposition did not converge.");

        // dense copies because the square root may reorder the blocks of t together with q
        var t = DenseMatrix.OfMatrix(schur.QuasiTriangularMatrix);
        var q = DenseMatrix.OfMatrix(schur.SchurVectors);

        // U = √T; a non-adjacent negative pair triggers orthogonal block exchanges in both t and q
        var u = ComputeRealSquareRoot(t, q);

        // X = Qï뾽Uï뾽Qᵀ
        return q * u.TransposeAndMultiply(q);
    }


    /// <summary>
    /// Mï뾽 as a single matrix product; <paramref name="config"/> is not used.
    /// </summary>
    /// <param name="M">Square real matrix.</param>
    /// <param name="config">Ignored.</param>
    /// <returns>Mï뾽M.</returns>
    /// <exception cref="ArgumentNullException">M is null.</exception>
    /// <exception cref="ArgumentException">M is not square.</exception>
    public static RealMatrix SquareOfMatrix(this RealMatrix M, RealSchurReduction.Config? config = null)
    {
        ArgumentNullException.ThrowIfNull(M);

        if (M.ColumnCount != M.RowCount)
            throw new ArgumentException("Matrix must be square.", nameof(M));

        return M * M;
    }


    /// <summary>
    /// Mᵏ for any integer k by binary powering (<see cref="ComputeIntegerPowerBySquaring(RealMatrix, long)"/>);
    /// k &lt; 0 requires an invertible M. <paramref name="config"/> is not used.
    /// </summary>
    /// <param name="M">Square real matrix.</param>
    /// <param name="power">Integer exponent k.</param>
    /// <param name="config">Ignored.</param>
    /// <returns>M raised to the power <paramref name="power"/>.</returns>
    /// <exception cref="ArgumentNullException">M is null.</exception>
    /// <exception cref="ArgumentException">M is not square, or k &lt; 0 and M is singular.</exception>
    /// <exception cref="OverflowException">The result contains NaN or infinity.</exception>
    public static RealMatrix IntegerPowerOfMatrix(this RealMatrix M, int power, RealSchurReduction.Config? config = null)
    {
        ArgumentNullException.ThrowIfNull(M);

        var n = M.RowCount;
        if (M.ColumnCount != n)
            throw new ArgumentException("Matrix must be square.", nameof(M));

        // M⁰ = I and Mï뾽 = M need no multiplication
        if (power == 0)
            return DenseMatrix.CreateIdentity(n);

        if (power == 1)
            return M.Clone();

        var result = ComputeIntegerPowerBySquaring(M, power);

        // a non-finite result is reported as overflow
        if (!AllFinite(result))
            throw new OverflowException($"Matrix power M^{power} overflowed.");

        return result;
    }


    /// <summary>
    /// Heuristic sanity check of a candidate P ≈ Aᵏ. Tests, with relative = max(tolerance, 64ï뾽nï뾽ϯ뾽):
    /// (1) shapes agree and P has no NaN/∞; (2) commutativity ‖Pï뾽A − Aï뾽P‖F ≤ 100ï뾽relativeï뾽‖A‖Fï뾽‖P‖F (+ ϯ뾽);
    /// (3) for k = 2: ‖P − Aï뾽A‖F ≤ 100ï뾽relativeï뾽‖A‖Fï뾽; for k = −1: ‖Aï뾽P − I‖F ≤ 100ï뾽relativeï뾽max(1, ‖A‖Fï뾽‖P‖F)ï뾽√n;
    /// (4) for k &gt; 0: sub-multiplicativity bound log‖P‖F ≤ kï뾽log‖A‖F + log 1000 (and A = 0 ⇯뾽 P must be 0).
    /// </summary>
    /// <param name="powerMatrix">Candidate power P.</param>
    /// <param name="originalMatrix">Base matrix A.</param>
    /// <param name="power">Exponent k the candidate is supposed to realise.</param>
    /// <param name="tolerance">Relative tolerance of the tests.</param>
    /// <returns>True if all tests pass; false otherwise, including when any test throws.</returns>
    public static bool ValidateMatrixPower(this RealMatrix powerMatrix, RealMatrix originalMatrix, int power, double tolerance = Float64Utils.DefaultTolerance)
    {
        try
        {
            // null inputs or mismatched shapes fail
            if (powerMatrix is null || originalMatrix is null)
                return false;

            var n = originalMatrix.RowCount;
            if (originalMatrix.ColumnCount != n || powerMatrix.RowCount != n || powerMatrix.ColumnCount != n)
                return false;

            if (!AllFinite(powerMatrix))
                return false;

            // tolerance floor of 64ï뾽nï뾽ϯ뾽 against round-off in the products
            var relative = Math.Max(tolerance, 64.0 * n * MachineEpsilon);
            var aNorm = originalMatrix.FrobeniusNorm();
            var pNorm = powerMatrix.FrobeniusNorm();

            // A commutes with every power of A
            var commutatorError = (powerMatrix * originalMatrix - originalMatrix * powerMatrix).FrobeniusNorm();
            if (commutatorError > 100.0 * relative * aNorm * pNorm + double.Epsilon)
                return false;

            // k = 2: direct comparison with Aï뾽A
            if (power == 2)
            {
                var squareError = (powerMatrix - originalMatrix * originalMatrix).FrobeniusNorm();
                if (squareError > 100.0 * relative * aNorm * aNorm + double.Epsilon)
                    return false;
            }

            // k = −1: Aï뾽P must be the identity; the bound includes a √n factor for the accumulated products
            if (power == -1)
            {
                var identityError = (originalMatrix * powerMatrix - DenseMatrix.CreateIdentity(n)).FrobeniusNorm();
                if (identityError > 100.0 * relative * Math.Max(1.0, aNorm * pNorm) * Math.Sqrt(n))
                    return false;
            }

            // k > 0: ‖Aᵏ‖F ≤ ‖A‖Fᵏ in log space, with a factor-1000 slack
            if (power > 0 && pNorm > 0.0)
            {
                // A = 0 with k > 0 ⇯뾽 Aᵏ = 0, so a non-zero P is wrong
                if (aNorm == 0.0)
                    return false;

                if (Math.Log(pNorm) > power * Math.Log(aNorm) + Math.Log(1000.0))
                    return false;
            }

            return true;
        }
        catch
        {
            // any failure (non-finite intermediate, solver error, ...) is a rejected candidate
            return false;
        }
    }

    /// <summary>
    /// Mᵏ by binary powering with the exponent widened to long so that int.MinValue is handled. k &lt; 0 inverts M
    /// once (LU) and powers the inverse; ⌊log⃯뾽|k|⌋ squarings and popcount(|k|) − 1 further products.
    /// </summary>
    /// <param name="M">Square real matrix.</param>
    /// <param name="power">Integer exponent k.</param>
    /// <returns>M raised to the power <paramref name="power"/>.</returns>
    /// <exception cref="ArgumentException">k &lt; 0 and M⁻ï뾽 is non-finite (numerically singular).</exception>
    private static RealMatrix ComputeIntegerPowerBySquaring(RealMatrix M, long power)
    {
        var n = M.RowCount;

        if (power == 0)
            return DenseMatrix.CreateIdentity(n);

        RealMatrix baseMatrix = M;

        // negative exponent: swap the base for its inverse
        if (power < 0)
        {
            baseMatrix = M.Inverse();

            // a non-finite inverse means the LU solver met a (near) zero pivot
            if (!AllFinite(baseMatrix))
                throw new ArgumentException("Matrix is singular; negative powers do not exist.", nameof(M));

            power = -power;
        }

        // result is null until the first set bit of the exponent is seen (avoids one product with I)
        RealMatrix? result = null;

        // invariant: result ï뾽 baseMatrixᵖ = Mᵏ
        while (true)
        {
            if ((power & 1L) == 1L)
                result = result is null ? baseMatrix.Clone() : result * baseMatrix;

            power >>= 1;
            if (power == 0)
                break;

            baseMatrix = baseMatrix * baseMatrix;
        }

        return result!;
    }


    /// <summary>
    /// e^M. The structure tests are relative to max|Mᵢⱼ| with config.Tolerance: diagonal input exponentiates the
    /// diagonal entries, symmetric input uses the eigendecomposition, skew-symmetric input uses the orthogonal
    /// Schur form; everything else uses Higham's scaling and squaring with variable-degree Padï뾽 approximants
    /// (<see cref="ExpViaPade(RealMatrix, RealSchurReduction.Config)"/>).
    /// </summary>
    /// <param name="M">Square real matrix.</param>
    /// <param name="config">Schur configuration supplying Tolerance; null selects the default.</param>
    /// <returns>The matrix exponential e^M.</returns>
    /// <exception cref="ArgumentNullException">M is null.</exception>
    /// <exception cref="ArgumentException">M is not square or contains NaN or infinity.</exception>
    public static RealMatrix ExpOfMatrix(this RealMatrix M, RealSchurReduction.Config? config = null)
    {
        ArgumentNullException.ThrowIfNull(M);
        config ??= new RealSchurReduction.Config();

        var n = M.RowCount;
        if (M.ColumnCount != n)
            throw new ArgumentException("Matrix must be square.", nameof(M));

        if (n == 0)
            return DenseMatrix.Create(0, 0, 0.0);

        if (!AllFinite(M))
            throw new ArgumentException("Matrix contains NaN or infinity.", nameof(M));

        var tolerance = config.Tolerance;

        // diagonal: e^M = diag(e^(Mᵢᵢ))
        if (IsDiagonalWithin(M, tolerance))
        {
            var result = DenseMatrix.Create(n, n, 0.0);
            for (var i = 0; i < n; i++)
                result[i, i] = Math.Exp(M[i, i]);

            return result;
        }

        // symmetric: Vï뾽e^ϯ뾽ï뾽Vᵀ
        if (IsSymmetricWithin(M, tolerance))
            return M.MatrixFunctionOfSymmetric(Math.Exp, tolerance);

        // skew-symmetric: orthogonal exponential from the block-diagonal Schur form
        if (IsSkewSymmetricWithin(M, tolerance))
            return M.ExpOfSkewSymmetric(tolerance);

        // general matrix: scaling and squaring with Padï뾽 approximants
        return ExpViaPade(M, config);
    }


    /// <summary>
    /// Reference e^A by scaling and squaring with a plain Taylor kernel: B = Aï뾽2⁻˯뾽 is chosen with
    /// s = ⌈log⃯뾽(‖A‖⃯뾽/0.25)⌉ so that ‖B‖⃯뾽 ≤ 0.25, then e^B = ϯ뾽 Bᵏ/k! is accumulated term by term
    /// (term⃯뾽 = term⃯뾽⃯뾽⃯뾽ï뾽B/k, at most 30 terms) until ‖term⃯뾽‖⃯뾽 ≤ ϯ뾽ï뾽‖partial sum‖⃯뾽, and s squarings undo the scaling.
    /// Intended for cross-validation of <see cref="ExpViaPade(RealMatrix, RealSchurReduction.Config)"/>.
    /// </summary>
    /// <param name="a">Square real matrix.</param>
    /// <returns>The matrix exponential e^A.</returns>
    /// <exception cref="ArgumentNullException">a is null.</exception>
    /// <exception cref="ArgumentException">a contains NaN or infinity.</exception>
    public static RealMatrix ExpViaScalingAndSquaring(this RealMatrix a)
    {
        ArgumentNullException.ThrowIfNull(a);

        var n = a.RowCount;
        var norm = a.L1Norm();

        if (!double.IsFinite(norm))
            throw new ArgumentException("Matrix contains NaN or infinity.", nameof(a));

        // ‖Aï뾽2⁻˯뾽‖⃯뾽 ≤ 0.25
        var s = norm > 0.25 ? (int)Math.Ceiling(Math.Log2(norm / 0.25)) : 0;
        var b = s == 0 ? a : a.Multiply(Math.ScaleB(1.0, -s));

        // partial sum and current term both start at I (the k = 0 term)
        RealMatrix result = DenseMatrix.CreateIdentity(n);
        RealMatrix term = DenseMatrix.CreateIdentity(n);

        // Taylor series of e^B: term ⇯뾽 termï뾽B/k, result ⇯뾽 result + term; stop when the term is at round-off level
        for (var k = 1; k <= 30; k++)
        {
            term = (term * b).Divide(k);
            result += term;

            if (term.L1Norm() <= MachineEpsilon * result.L1Norm())
                break;
        }

        // undo the scaling: e^A = (e^B)^(2^s)
        for (var i = 0; i < s; i++)
            result *= result;

        return result;
    }


    /// <summary>
    /// e^M by Higham's scaling and squaring method (2005, Algorithm 2.3). If ‖M‖⃯뾽 ≤ ϯ뾽⃯뾽 the cheapest Padï뾽 degree
    /// m ∈ {3, 5, 7, 9} with ‖M‖⃯뾽 ≤ ϯ뾽_m is used without scaling; otherwise the degree-13 approximant is applied to
    /// Mï뾽2⁻˯뾽 with s = ⌈log⃯뾽(‖M‖⃯뾽/ϯ뾽⃯뾽⃯뾽)⌉ followed by s squarings. Each approximant is r_m(M) = (V − U)⁻ï뾽(V + U)
    /// with U the odd part and V the even part of the [m/m] Padï뾽 numerator. <paramref name="config"/> is not used.
    /// </summary>
    /// <param name="M">Square real matrix.</param>
    /// <param name="config">Ignored.</param>
    /// <returns>The matrix exponential e^M.</returns>
    /// <exception cref="ArgumentNullException">M is null.</exception>
    /// <exception cref="ArgumentException">M is not square or contains NaN or infinity.</exception>
    public static RealMatrix ExpViaPade(RealMatrix M, RealSchurReduction.Config config)
    {
        ArgumentNullException.ThrowIfNull(M);

        var n = M.RowCount;
        if (M.ColumnCount != n)
            throw new ArgumentException("Matrix must be square.", nameof(M));

        if (n == 0)
            return DenseMatrix.Create(0, 0, 0.0);

        var a = DenseMatrix.OfMatrix(M);
        var norm = a.L1Norm();
        if (!double.IsFinite(norm))
            throw new ArgumentException("Matrix contains NaN or infinity.", nameof(M));

        var identity = DenseMatrix.CreateIdentity(n);

        // low degrees without scaling
        if (norm <= Theta9)
        {
            double[] b;
            int m;

            // pick the smallest degree whose backward error bound ϯ뾽_m covers ‖M‖⃯뾽
            if (norm <= Theta3) { b = PadeCoefficients3; m = 3; }
            else if (norm <= Theta5) { b = PadeCoefficients5; m = 5; }
            else if (norm <= Theta7) { b = PadeCoefficients7; m = 7; }
            else { b = PadeCoefficients9; m = 9; }


            // even powers I, Mï뾽, M⁴, …, M^(m−1)
            var powerCount = m / 2 + 1;
            var evenPowers = new DenseMatrix[powerCount];
            evenPowers[0] = identity;
            evenPowers[1] = (DenseMatrix)(a * a);
            for (var k = 2; k < powerCount; k++)
                evenPowers[k] = (DenseMatrix)(evenPowers[k - 1] * evenPowers[1]);

            // split the numerator coefficients b⃯뾽 … b_m into odd and even indices
            var oddCoefficients = new double[powerCount];
            var evenCoefficients = new double[powerCount];
            for (var k = 0; k < powerCount; k++)
            {
                evenCoefficients[k] = b[2 * k];
                oddCoefficients[k] = b[2 * k + 1];
            }

            // U = Mï뾽ϯ뾽 b⃯뾽⃯뾽⃯뾽⃯뾽ï뾽Mï뾽ᵏ (odd part), V = ϯ뾽 b⃯뾽⃯뾽ï뾽Mï뾽ᵏ (even part)
            var u = a * LinearCombination(oddCoefficients, evenPowers, n);
            var v = LinearCombination(evenCoefficients, evenPowers, n);

            // r_m = (V − U)⁻ï뾽(V + U): solve (V − U)ï뾽r = V + U
            return (v - u).Solve(v + u);
        }

        // degree 13 with scaling: s so that ‖Mï뾽2⁻˯뾽‖⃯뾽 ≤ ϯ뾽⃯뾽⃯뾽
        var s = Math.Max(0, (int)Math.Ceiling(Math.Log2(norm / Theta13)));
        var scaled = s > 0 ? (DenseMatrix)a.Multiply(Math.ScaleB(1.0, -s)) : a;

        var c = PadeCoefficients13;
        var a2 = (DenseMatrix)(scaled * scaled);
        var a4 = (DenseMatrix)(a2 * a2);
        var a6 = (DenseMatrix)(a4 * a2);
        DenseMatrix[] basis = [identity, a2, a4, a6];

        // U = Aï뾽(A⁶ï뾽(c⃯뾽⃯뾽A⁶ + c⃯뾽⃯뾽A⁴ + c⃯뾽Aï뾽) + c⃯뾽A⁶ + c⃯뾽A⁴ + c⃯뾽Aï뾽 + c⃯뾽I)
        var u13 = scaled * (
            a6 * LinearCombination([0.0, c[9], c[11], c[13]], basis, n) +
            LinearCombination([c[1], c[3], c[5], c[7]], basis, n)
        );

        // V = A⁶ï뾽(c⃯뾽⃯뾽A⁶ + c⃯뾽⃯뾽A⁴ + c⃯뾽Aï뾽) + c⃯뾽A⁶ + c⃯뾽A⁴ + c⃯뾽Aï뾽 + c⃯뾽I
        var v13 =
            a6 * LinearCombination([0.0, c[8], c[10], c[12]], basis, n) +
            LinearCombination([c[0], c[2], c[4], c[6]], basis, n);

        // r⃯뾽⃯뾽 = (V − U)⁻ï뾽(V + U)
        var r = (v13 - u13).Solve(v13 + u13);

        // undo the scaling by s squarings
        for (var k = 0; k < s; k++)
            r = r * r;

        return r;
    }


    /// <summary>
    /// ϯ뾽⃯뾽: largest ‖A‖⃯뾽 for which the [3/3] Padï뾽 approximant of e^A has backward error at most the machine epsilon
    /// (Higham 2005, Table 2.3).
    /// </summary>
    private const double Theta3 = 1.495585217958292e-2;
    /// <summary>
    /// ϯ뾽⃯뾽: largest ‖A‖⃯뾽 for which the [5/5] Padï뾽 approximant of e^A has backward error at most the machine epsilon
    /// (Higham 2005, Table 2.3).
    /// </summary>
    private const double Theta5 = 2.539398330063230e-1;
    /// <summary>
    /// ϯ뾽⃯뾽: largest ‖A‖⃯뾽 for which the [7/7] Padï뾽 approximant of e^A has backward error at most the machine epsilon
    /// (Higham 2005, Table 2.3).
    /// </summary>
    private const double Theta7 = 9.504178996162932e-1;
    /// <summary>
    /// ϯ뾽⃯뾽: largest ‖A‖⃯뾽 for which the [9/9] Padï뾽 approximant of e^A has backward error at most the machine epsilon
    /// (Higham 2005, Table 2.3); above it <see cref="ExpViaPade(RealMatrix, RealSchurReduction.Config)"/> switches to degree 13.
    /// </summary>
    private const double Theta9 = 2.097847961257068e0;
    /// <summary>
    /// ϯ뾽⃯뾽⃯뾽: largest ‖A‖⃯뾽 for which the [13/13] Padï뾽 approximant of e^A has backward error at most the machine epsilon
    /// (Higham 2005, Table 2.3); the scaling in <see cref="ExpViaPade(RealMatrix, RealSchurReduction.Config)"/> targets this bound.
    /// </summary>
    private const double Theta13 = 5.371920351148152e0;


    /// <summary>
    /// Integer-scaled numerator coefficients b⃯뾽 … b⃯뾽 of the [3/3] Padï뾽 approximant of e^A, where
    /// b⃯뾽 ∝ (2m − k)!ï뾽m!/((2m)!ï뾽k!ï뾽(m − k)!) with m = 3 (common factor removed).
    /// </summary>
    private static readonly double[] PadeCoefficients3 = [120.0, 60.0, 12.0, 1.0];
    /// <summary>
    /// Integer-scaled numerator coefficients b⃯뾽 … b⃯뾽 of the [5/5] Padï뾽 approximant of e^A (m = 5).
    /// </summary>
    private static readonly double[] PadeCoefficients5 = [30240.0, 15120.0, 3360.0, 420.0, 30.0, 1.0];
    /// <summary>
    /// Integer-scaled numerator coefficients b⃯뾽 … b⃯뾽 of the [7/7] Padï뾽 approximant of e^A (m = 7).
    /// </summary>
    private static readonly double[] PadeCoefficients7 = [17297280.0, 8648640.0, 1995840.0, 277200.0, 25200.0, 1512.0, 56.0, 1.0];
    /// <summary>
    /// Integer-scaled numerator coefficients b⃯뾽 … b⃯뾽 of the [9/9] Padï뾽 approximant of e^A (m = 9).
    /// </summary>
    private static readonly double[] PadeCoefficients9 =
    [
        17643225600.0, 8821612800.0, 2075673600.0, 302702400.0, 30270240.0,
        2162160.0, 110880.0, 3960.0, 90.0, 1.0
    ];
    /// <summary>
    /// Integer-scaled numerator coefficients b⃯뾽 … b⃯뾽⃯뾽 of the [13/13] Padï뾽 approximant of e^A (m = 13).
    /// </summary>
    private static readonly double[] PadeCoefficients13 =
    [
        64764752532480000.0, 32382376266240000.0, 7771770303897600.0, 1187353796428800.0,
        129060195264000.0, 10559470521600.0, 670442572800.0, 33522128640.0,
        1323241920.0, 40840800.0, 960960.0, 16380.0, 182.0, 1.0
    ];


    /// <summary>
    /// ϯ뾽⃯뾽 c⃯뾽ï뾽M⃯뾽 accumulated in one pass over the column-major storage, without temporaries; zero coefficients are skipped.
    /// </summary>
    /// <param name="coefficients">Scalars c⃯뾽 (same length as <paramref name="matrices"/>).</param>
    /// <param name="matrices">nï뾽n dense matrices M⃯뾽.</param>
    /// <param name="n">Common dimension.</param>
    /// <returns>The nï뾽n dense matrix ϯ뾽⃯뾽 c⃯뾽ï뾽M⃯뾽.</returns>
    private static DenseMatrix LinearCombination(double[] coefficients, DenseMatrix[] matrices, int n)
    {
        var result = new DenseMatrix(n, n);
        var r = result.Values;

        // accumulate term by term directly on the raw arrays
        for (var k = 0; k < coefficients.Length; k++)
        {
            var c = coefficients[k];
            if (c == 0.0) continue;

            var values = matrices[k].Values;
            for (var i = 0; i < r.Length; i++)
                r[i] += c * values[i];
        }

        return result;
    }


    /// <summary>
    /// Real logarithm L with e^L = M. Symmetric input within tolerance whose smallest eigenvalue exceeds
    /// toleranceï뾽max|ϯ뾽| uses the eigendecomposition L = Vï뾽log(ϯ뾽)ï뾽Vᵀ. Otherwise M = Qï뾽Tï뾽Qᵀ is formed and
    /// <see cref="QuasiTriangularLogarithm"/> applies inverse scaling and squaring to T (repeated Bjï뾽rck–Hammarling
    /// square roots until ‖X − I‖⃯뾽 ≤ 0.25, then log X = 2ï뾽atanh((X + I)⁻ï뾽(X − I)) and log T = 2^sï뾽log X), giving
    /// L = Qï뾽log Tï뾽Qᵀ. Without eigenvalues on the closed negative real axis this is the principal logarithm; an equal
    /// (semisimple) pair of negative eigenvalues yields a real non-principal logarithm with imaginary parts ï뾽ϯ뾽 there.
    /// If the Schur reduction fails, a Denman–Beavers-type inverse scaling and squaring on M itself is used.
    /// </summary>
    /// <param name="M">Square real matrix.</param>
    /// <param name="config">Schur configuration; null selects the default.</param>
    /// <returns>The real matrix log(M).</returns>
    /// <exception cref="ArgumentNullException">M is null.</exception>
    /// <exception cref="ArgumentException">M is not square or has no real logarithm (zero or unpaired negative eigenvalue, Jordan block at a negative eigenvalue).</exception>
    public static RealMatrix LogOfMatrix(this RealMatrix M, RealSchurReduction.Config? config = null)
    {
        ArgumentNullException.ThrowIfNull(M);
        config ??= new RealSchurReduction.Config();

        var n = M.RowCount;
        if (M.ColumnCount != n)
            throw new ArgumentException("Matrix must be square.", nameof(M));

        if (n == 0)
            return DenseMatrix.Create(0, 0, 0.0);

        var tolerance = config.Tolerance;

        // symmetric path: eigendecomposition, positive definite to relative tolerance
        if (IsSymmetricWithin(M, tolerance))
        {
            var evd = M.Evd(Symmetricity.Symmetric);
            var (minEigenValue, maxAbs) = EigenValueRange(evd);

            if (minEigenValue > tolerance * maxAbs)
                return ComposeSymmetricFunction(evd, Math.Log);
        }

        // general path: real Schur form
        var schur = M.RealSchur(config);
        if (!schur.Success)
        {
            // Schur failure: inverse scaling and squaring on M itself (principal branch only)
            return M.GetPrincipalMatrixLogarithm();
        }

        // dense copies: the logarithm may reorder the blocks of t together with q
        var t = DenseMatrix.OfMatrix(schur.QuasiTriangularMatrix);
        var q = DenseMatrix.OfMatrix(schur.SchurVectors);

        // log T
        var logT = QuasiTriangularLogarithm(t, q, config);

        // L = Qï뾽log Tï뾽Qᵀ
        return q * logT.TransposeAndMultiply(q);
    }


    /// <summary>
    /// Real logarithm of an upper quasi-triangular T by inverse scaling and squaring. After rejecting a zero matrix
    /// and a (relatively) zero 1ï뾽1 eigenvalue, X ⇯뾽 √X by <see cref="ComputeRealSquareRoot(DenseMatrix, RealMatrix)"/>
    /// is iterated until ‖X − I‖⃯뾽 ≤ 0.25 (at most config.MaxSquareRoots, clamped to [1, 1000] times); then
    /// log X = 2ï뾽atanh(Z) with Z = (X + I)⁻ï뾽(X − I) is evaluated by the odd series ϯ뾽 Zᵐ/m, m = 1, 3, …, 61,
    /// (stop when ‖term‖⃯뾽 ≤ ϯ뾽ï뾽‖sum‖⃯뾽), and log T = 2^sï뾽log X is returned as 2^(s+1)ï뾽atanh(Z).
    /// The first square root may reorder the blocks of <paramref name="t"/> and <paramref name="q"/> in place
    /// (paired negative eigenvalues); both are updated consistently.
    /// </summary>
    /// <param name="t">Dense upper quasi-triangular T; modified in place when a block exchange is needed.</param>
    /// <param name="q">Dense Schur vectors Q; modified in place together with <paramref name="t"/>.</param>
    /// <param name="config">Supplies Tolerance and MaxSquareRoots.</param>
    /// <returns>log(T) as a dense matrix (quasi-triangular structure is not enforced).</returns>
    /// <exception cref="ArgumentException">T is zero, has a zero eigenvalue, or has no real logarithm.</exception>
    /// <exception cref="InvalidOperationException">The square-root budget is exhausted before X is near I.</exception>
    private static RealMatrix QuasiTriangularLogarithm(DenseMatrix t, DenseMatrix q, RealSchurReduction.Config config)
    {
        var n = t.RowCount;
        var values = t.Values;

        // T = 0 has no logarithm
        var scale = MaxAbs(values);
        if (!(scale > 0.0))
            throw new ArgumentException("Matrix is zero; a real logarithm does not exist.");

        // a zero 1ï뾽1 eigenvalue (relative to max|Tᵢⱼ|) must be rejected up front: the square roots would never approach I
        var singularThreshold = Math.Max(config.Tolerance, 64.0 * MachineEpsilon) * scale;
        var sizes = RealSchurReduction.GetElementaryBlockSizes(t);
        for (int b = 0, start = 0; b < sizes.Count; start += sizes[b], b++)
        {
            if (sizes[b] == 1 && Math.Abs(values[start * n + start]) <= singularThreshold)
                throw new ArgumentException(
                    $"Matrix is singular (eigenvalue {values[start * n + start]:G6}); a real logarithm does not exist.");
        }

        var maxSquareRoots = Math.Clamp(config.MaxSquareRoots, 1, 1000);

        // inverse scaling: X ⇯뾽 √X until ‖X − I‖⃯뾽 ≤ 0.25 so that the atanh series converges fast
        var x = t;
        var squareRoots = 0;
        while (OneNormOfDifferenceFromIdentity(x) > 0.25)
        {
            // safeguard: stop instead of iterating forever on a stagnating square root
            if (squareRoots == maxSquareRoots)
                throw new InvalidOperationException(
                    "Inverse scaling and squaring did not reach a neighbourhood of I within the square-root budget.");

            // only the first root can meet a negative pair; later roots have eigenvalues with positive real part
            x = ComputeRealSquareRoot(x, squareRoots == 0 ? q : null);
            squareRoots++;
        }

        // Z = (X + I)⁻ï뾽(X − I); log X = 2ï뾽atanh(Z) = 2ï뾽(Z + Zï뾽/3 + Z⁵/5 + …)
        var identity = DenseMatrix.CreateIdentity(n);
        var z = (x + identity).Solve(x - identity);
        var z2 = z * z;

        // invariant at the top of iteration m: term = Z^(m−2), sum = ϯ뾽 Z˯뾽/j over odd j < m
        var term = z;
        var sum = z.Clone();

        for (var m = 3; m <= 61; m += 2)
        {
            term = term * z2;
            var scaledTerm = term.Divide(m);
            sum += scaledTerm;

            // stop when the term is at round-off level relative to the partial sum
            if (scaledTerm.L1Norm() <= MachineEpsilon * sum.L1Norm())
                break;
        }

        // log T = 2^sï뾽log X = 2^(s+1)ï뾽atanh(Z)
        return sum.Multiply(Math.ScaleB(1.0, squareRoots + 1));
    }


    /// <summary>
    /// Heuristic sanity check of a candidate E ≈ e^A. Tests, with relative = max(tolerance, 64ï뾽nï뾽ϯ뾽):
    /// (1) shapes agree, no NaN/∞, E ≠ 0; (2) norm bounds in log space e^(−‖A‖F) ≤ ‖E‖F ≤ √nï뾽e^(‖A‖F), each with a
    /// factor-1000 slack; (3) commutativity ‖Aï뾽E − Eï뾽A‖F ≤ 100ï뾽relativeï뾽‖A‖Fï뾽‖E‖F (+ ϯ뾽); (4) inverse identity
    /// ‖Eï뾽e^(−A) − I‖F ≤ 100ï뾽relativeï뾽max(1, ‖E‖Fï뾽‖e^(−A)‖F), where e^(−A) is recomputed with
    /// <see cref="ExpViaPade(RealMatrix, RealSchurReduction.Config)"/>.
    /// </summary>
    /// <param name="expMatrix">Candidate exponential E.</param>
    /// <param name="originalMatrix">Generator A.</param>
    /// <param name="tolerance">Relative tolerance of the tests.</param>
    /// <returns>True if all tests pass; false otherwise, including when any test throws.</returns>
    public static bool ValidateMatrixExp(this RealMatrix expMatrix, RealMatrix originalMatrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        try
        {
            // null inputs or mismatched shapes fail
            if (expMatrix is null || originalMatrix is null)
                return false;

            var n = originalMatrix.RowCount;
            if (originalMatrix.ColumnCount != n || expMatrix.RowCount != n || expMatrix.ColumnCount != n)
                return false;

            if (n == 0)
                return true;

            if (!AllFinite(expMatrix) || !AllFinite(originalMatrix))
                return false;

            // tolerance floor of 64ï뾽nï뾽ϯ뾽 against round-off in the products
            var relative = Math.Max(tolerance, 64.0 * n * MachineEpsilon);
            var aNorm = originalMatrix.FrobeniusNorm();
            var eNorm = expMatrix.FrobeniusNorm();

            // e^A is always invertible, so E = 0 cannot be a valid exponential (also rejects NaN)
            if (!(eNorm > 0.0))
                return false;

            // e^(−‖A‖F) ≤ ‖e^A‖⃯뾽 ≤ ‖E‖F ≤ √nï뾽e^(‖A‖F), compared in log space with a factor-1000 slack
            var logSlack = Math.Log(1000.0);
            var logE = Math.Log(eNorm);
            if (logE > aNorm + 0.5 * Math.Log(n) + logSlack || logE < -aNorm - logSlack)
                return false;

            // A commutes with e^A
            var commutatorError = (originalMatrix * expMatrix - expMatrix * originalMatrix).FrobeniusNorm();
            if (commutatorError > 100.0 * relative * aNorm * eNorm + double.Epsilon)
                return false;

            // Eï뾽e^(−A) must be I; rounding in the product scales with ‖E‖ï뾽‖e^(−A)‖, which is large for non-normal A
            var expNegative = ExpViaPade(-originalMatrix, new RealSchurReduction.Config { Tolerance = tolerance });
            var identityError = (expMatrix * expNegative - DenseMatrix.CreateIdentity(n)).FrobeniusNorm();
            var identityBound = 100.0 * relative * Math.Max(1.0, eNorm * expNegative.FrobeniusNorm());

            return identityError <= identityBound;
        }
        catch
        {
            // any failure (non-finite intermediate, solver error, ...) is a rejected candidate
            return false;
        }
    }


    /// <summary>
    /// f(M) for a general scalar function f by the real Schur form M = Qï뾽Tï뾽Qᵀ and Parlett's block recurrence over
    /// the elementary 1ï뾽1 / 2ï뾽2 blocks of T (<see cref="ComputeParlettRecurrence(RealMatrix, DiagonalBlockFunction, RealSchurReduction.Config)"/>):
    /// the delegate evaluates f on each diagonal block and the off-diagonal blocks follow from Sylvester equations, so
    /// f(M) = Qï뾽f(T)ï뾽Qᵀ. The recurrence divides by eigenvalue differences and is therefore accurate only for
    /// well-separated spectra; repeated eigenvalues are accepted when the coupling vanishes (e.g. normal matrices),
    /// otherwise an exception is thrown. Prefer the specialised exp / log / sqrt / power routines where available.
    /// </summary>
    /// <param name="M">Square real matrix.</param>
    /// <param name="blockFunc">Function on a diagonal block; receives 1ï뾽1 or 2ï뾽2 blocks and must return a block of the same size.</param>
    /// <param name="config">Schur configuration; null selects the default.</param>
    /// <returns>The matrix f(M).</returns>
    /// <exception cref="ArgumentNullException">M or blockFunc is null.</exception>
    /// <exception cref="InvalidOperationException">The Schur decomposition did not converge, or the Parlett recurrence breaks down at coupled repeated eigenvalues.</exception>
    public static RealMatrix MatrixFunction(this RealMatrix M, DiagonalBlockFunction blockFunc, RealSchurReduction.Config? config = null)
    {
        ArgumentNullException.ThrowIfNull(M);
        ArgumentNullException.ThrowIfNull(blockFunc);
        config ??= new RealSchurReduction.Config();

        // M = Qï뾽Tï뾽Qᵀ
        var schur = M.RealSchur(config);
        if (!schur.Success)
            throw new InvalidOperationException("The real Schur decomposition did not converge.");

        // f(T) block by block
        var fT = ComputeParlettRecurrence(schur.QuasiTriangularMatrix, blockFunc, config);

        // f(M) = Qï뾽f(T)ï뾽Qᵀ
        return schur.SchurVectors * fT.TransposeAndMultiply(schur.SchurVectors);
    }


    /// <summary>
    /// f(M) = Vï뾽f(ϯ뾽)ï뾽Vᵀ for a (numerically) symmetric M = Vï뾽ϯ뾽ï뾽Vᵀ, evaluated by
    /// <see cref="ComposeSymmetricFunction"/>: the eigenvector columns are scaled by f(ϯ뾽ⱼ) and multiplied by Vᵀ
    /// in one product, and the result is symmetrised.
    /// </summary>
    /// <param name="M">Symmetric matrix (asserted in debug builds).</param>
    /// <param name="f">Scalar function applied to the eigenvalues.</param>
    /// <param name="tolerance">Tolerance of the debug symmetry assertion.</param>
    /// <returns>The symmetric matrix f(M).</returns>
    /// <exception cref="ArgumentNullException">M or f is null.</exception>
    /// <exception cref="ArgumentException">M is not square.</exception>
    public static RealMatrix MatrixFunctionOfSymmetric(this RealMatrix M, Func<double, double> f, double tolerance = Float64Utils.DefaultTolerance)
    {
        ArgumentNullException.ThrowIfNull(M);
        ArgumentNullException.ThrowIfNull(f);

        var n = M.RowCount;
        if (M.ColumnCount != n)
            throw new ArgumentException("Matrix must be square.", nameof(M));

        if (n == 0)
            return DenseMatrix.Create(0, 0, 0.0);

        Debug.Assert(IsSymmetricWithin(M, Math.Max(tolerance, 64.0 * n * MachineEpsilon)));

        return ComposeSymmetricFunction(M.Evd(Symmetricity.Symmetric), f);
    }


    /// <summary>
    /// f(M) = (Vï뾽f(ϯ뾽))ï뾽Vᵀ from a symmetric eigendecomposition M = Vï뾽ϯ뾽ï뾽Vᵀ: column j of V is scaled by f(ϯ뾽ⱼ), the
    /// product with Vᵀ is formed once, and the strictly upper and lower triangles are averaged so the result is
    /// exactly symmetric.
    /// </summary>
    /// <param name="evd">Symmetric eigendecomposition with real eigenvalues.</param>
    /// <param name="f">Scalar function applied to each eigenvalue.</param>
    /// <returns>The symmetric dense matrix f(M).</returns>
    private static DenseMatrix ComposeSymmetricFunction(MathNet.Numerics.LinearAlgebra.Factorization.Evd<double> evd, Func<double, double> f)
    {
        var v = evd.EigenVectors;
        var n = v.RowCount;

        // W = Vï뾽f(ϯ뾽): scale eigenvector column j by f(ϯ뾽ⱼ)
        var w = DenseMatrix.OfMatrix(v);
        var wValues = w.Values;
        for (var j = 0; j < n; j++)
        {
            var fj = f(evd.EigenValues[j].Real);
            var column = wValues.AsSpan(j * n, n);
            for (var i = 0; i < n; i++)
                column[i] *= fj;
        }

        // f(M) = Wï뾽Vᵀ
        var result = DenseMatrix.OfMatrix(w.TransposeAndMultiply(v));

        // symmetrise: M[i, j] ⇯뾽 M[j, i] ⇯뾽 ï뾽(M[i, j] + M[j, i]) for i > j (column-major index cï뾽n + r)
        var r = result.Values;
        for (var j = 0; j < n; j++)
        for (var i = j + 1; i < n; i++)
        {
            var s = 0.5 * (r[j * n + i] + r[i * n + j]);
            r[j * n + i] = s;
            r[i * n + j] = s;
        }

        return result;
    }


    /// <summary>
    /// Smallest real part and largest absolute value of the eigenvalues of a symmetric eigendecomposition, used to
    /// decide positive (semi-)definiteness relative to the spectral scale.
    /// </summary>
    /// <param name="evd">Symmetric eigendecomposition.</param>
    /// <returns>(min ϯ뾽, max |ϯ뾽|).</returns>
    private static (double MinEigenValue, double MaxAbsEigenValue) EigenValueRange(MathNet.Numerics.LinearAlgebra.Factorization.Evd<double> evd)
    {
        // running extrema over the eigenvalues (real for a symmetric matrix)
        var min = double.PositiveInfinity;
        var maxAbs = 0.0;

        foreach (var eigenValue in evd.EigenValues)
        {
            var lambda = eigenValue.Real;
            min = Math.Min(min, lambda);
            maxAbs = Math.Max(maxAbs, Math.Abs(lambda));
        }

        return (min, maxAbs);
    }


    /// <summary>
    /// Frï뾽chet derivative of the exponential at a skew-symmetric A in direction E:
    /// L_exp(A, E) = ∫⃯뾽ï뾽 e^((1−s)A)ï뾽Eï뾽e^(sA) ds. With A = Qï뾽Tï뾽Qᵀ, T block diagonal with 2ï뾽2 blocks ϯ뾽ᵢï뾽J,
    /// J = [[0, 1], [−1, 0]] (and 1ï뾽1 zero blocks), e^(sT) is block diagonal with the rotations R(sϯ뾽ᵢ) = e^(sϯ뾽ᵢJ).
    /// For ữ뾽 = QᵀEQ, a 2ï뾽2 block X is split into X⃯뾽 = pï뾽I + rï뾽J (commuting with J) and X⃯뾽 = X − X⃯뾽 (anticommuting
    /// with J), and with sinc(x) = sin(x)/x and ∫⃯뾽ï뾽 R(ϯ뾽 + sϯ뾽) ds = sinc(ϯ뾽/2)ï뾽R(ϯ뾽 + ϯ뾽/2) the blocks of L̃ are
    /// 2ï뾽2/2ï뾽2: Y = X⃯뾽ï뾽sinc((ϯ뾽ⱼ − ϯ뾽ᵢ)/2)ï뾽R((ϯ뾽ᵢ + ϯ뾽ⱼ)/2) + X⃯뾽ï뾽sinc((ϯ뾽ᵢ + ϯ뾽ⱼ)/2)ï뾽R((ϯ뾽ⱼ − ϯ뾽ᵢ)/2);
    /// 2ï뾽2/1ï뾽1: Y = sinc(ϯ뾽ᵢ/2)ï뾽R(ϯ뾽ᵢ/2)ï뾽X; 1ï뾽1/2ï뾽2: Y = Xï뾽sinc(ϯ뾽ⱼ/2)ï뾽R(ϯ뾽ⱼ/2); 1ï뾽1/1ï뾽1: Y = X.
    /// The result is Qï뾽L̃ï뾽Qᵀ. If the Schur reduction fails, exp of the augmented [[A, E], [0, A]] is used instead.
    /// </summary>
    /// <param name="matrix">Skew-symmetric matrix A (symmetrized on a copy).</param>
    /// <param name="direction">Direction matrix E of the same size.</param>
    /// <param name="tolerance">Tolerance of the debug skew-symmetry assertion and of the Padï뾽 fallback.</param>
    /// <returns>The Frï뾽chet derivative L_exp(A, E).</returns>
    /// <exception cref="ArgumentNullException">matrix or direction is null.</exception>
    /// <exception cref="ArgumentException">Sizes mismatch or the input contains NaN or infinity.</exception>
    public static RealMatrix FrechetDerivativeExpOfSkewSymmetric(this RealMatrix matrix, RealMatrix direction, double tolerance = Float64Utils.DefaultTolerance)
    {
        ArgumentNullException.ThrowIfNull(matrix);
        ArgumentNullException.ThrowIfNull(direction);

        var n = matrix.RowCount;
        if (matrix.ColumnCount != n || direction.RowCount != n || direction.ColumnCount != n)
            throw new ArgumentException("Matrix and direction must be square and of the same size.");

        Debug.Assert(matrix.IsSkewSymmetric(tolerance));

        if (n == 0)
            return DenseMatrix.Create(0, 0, 0.0);

        // work on a dense copy with exact skew-symmetry enforced
        var a = DenseMatrix.OfMatrix(matrix);
        a.EnforceSkewSymmetryInPlace();

        var scale = a.FrobeniusNorm();
        if (!double.IsFinite(scale) || !AllFinite(direction))
            throw new ArgumentException("Input contains NaN or infinity.");

        // A = 0 ⇯뾽 L_exp(0, E) = E
        if (scale == 0.0)
            return DenseMatrix.OfMatrix(direction);

        var schur = a.RealSchur(MachineEpsilon * scale);
        if (!schur.Success)
        {
            // fallback: exp([[A, E], [0, A]]) = [[e^A, L_exp(A, E)], [0, e^A]]; take the upper-right block
            var augmented = DenseMatrix.Create(2 * n, 2 * n, 0.0);
            augmented.SetSubMatrix(0, n, 0, n, a);
            augmented.SetSubMatrix(0, n, n, n, direction);
            augmented.SetSubMatrix(n, n, n, n, a);

            return ExpViaPade(augmented, new RealSchurReduction.Config { Tolerance = tolerance }).SubMatrix(0, n, n, n);
        }

        var q = schur.SchurVectors;
        var t = schur.QuasiTriangularMatrix;

        // elementary blocks of the (block diagonal) Schur form and their rotation rates ϯ뾽ᵢ (0 for 1ï뾽1 blocks)
        var blockTolerance = 64.0 * MachineEpsilon * scale;
        var starts = new List<int>(n);
        var sizes = new List<int>(n);
        var omegas = new List<double>(n);

        for (var i = 0; i < n;)
        {
            starts.Add(i);
            if (i + 1 < n && Math.Abs(t[i + 1, i]) > blockTolerance)
            {
                sizes.Add(2);
                // skew block [[0, ϯ뾽], [−ϯ뾽, 0]]: ϯ뾽 = ï뾽(t⃯뾽⃯뾽 − t⃯뾽⃯뾽) averages round-off
                omegas.Add(0.5 * (t[i, i + 1] - t[i + 1, i]));
                i += 2;
            }
            else
            {
                sizes.Add(1);
                omegas.Add(0.0);
                i++;
            }
        }

        // ữ뾽 = Qᵀï뾽Eï뾽Q and L̃, both accessed through their column-major storage
        var eTilde = DenseMatrix.OfMatrix(q.TransposeThisAndMultiply(direction * q));
        var ev = eTilde.Values;

        var l = new DenseMatrix(n, n);
        var lv = l.Values;

        // every block pair (bi, bj) of ữ뾽 is transformed independently
        for (var bj = 0; bj < starts.Count; bj++)
        {
            var j0 = starts[bj];
            var qSize = sizes[bj];
            var wj = omegas[bj];

            for (var bi = 0; bi < starts.Count; bi++)
            {
                var i0 = starts[bi];
                var pSize = sizes[bi];
                var wi = omegas[bi];

                // 1ï뾽1 / 1ï뾽1: both blocks vanish in T, so Y = X
                if (pSize == 1 && qSize == 1)
                {
                    lv[j0 * n + i0] = ev[j0 * n + i0];
                }
                // 2ï뾽2 / 1ï뾽1: Y = sinc(ϯ뾽ᵢ/2)ï뾽R(ϯ뾽ᵢ/2)ï뾽X with X a 2ï뾽1 column
                else if (pSize == 2 && qSize == 1)
                {
                    WeightedRotation(0.5 * wi, Sinc(0.5 * wi), out var c, out var s);
                    var x0 = ev[j0 * n + i0];
                    var x1 = ev[j0 * n + i0 + 1];
                    lv[j0 * n + i0] = c * x0 + s * x1;
                    lv[j0 * n + i0 + 1] = -s * x0 + c * x1;
                }
                // 1ï뾽1 / 2ï뾽2: Y = Xï뾽sinc(ϯ뾽ⱼ/2)ï뾽R(ϯ뾽ⱼ/2) with X a 1ï뾽2 row
                else if (pSize == 1 && qSize == 2)
                {
                    WeightedRotation(0.5 * wj, Sinc(0.5 * wj), out var c, out var s);
                    var x0 = ev[j0 * n + i0];
                    var x1 = ev[(j0 + 1) * n + i0];
                    lv[j0 * n + i0] = x0 * c - x1 * s;
                    lv[(j0 + 1) * n + i0] = x0 * s + x1 * c;
                }
                // 2ï뾽2 / 2ï뾽2
                else
                {
                    var x00 = ev[j0 * n + i0];
                    var x10 = ev[j0 * n + i0 + 1];
                    var x01 = ev[(j0 + 1) * n + i0];
                    var x11 = ev[(j0 + 1) * n + i0 + 1];

                    // X⃯뾽 = [[p, r], [−r, p]] commutes with J, X⃯뾽 = X − X⃯뾽 anticommutes with J
                    var p = 0.5 * (x00 + x11);
                    var r = 0.5 * (x01 - x10);
                    var m00 = x00 - p;
                    var m01 = x01 - r;
                    var m10 = x10 + r;
                    var m11 = x11 - p;

                    // (cp, sp) = sinc((ϯ뾽ⱼ − ϯ뾽ᵢ)/2)ï뾽(cos, sin) of (ϯ뾽ᵢ + ϯ뾽ⱼ)/2; (cm, sm) = sinc((ϯ뾽ᵢ + ϯ뾽ⱼ)/2)ï뾽(cos, sin) of (ϯ뾽ⱼ − ϯ뾽ᵢ)/2
                    WeightedRotation(0.5 * (wi + wj), Sinc(0.5 * (wj - wi)), out var cp, out var sp);
                    WeightedRotation(0.5 * (wj - wi), Sinc(0.5 * (wi + wj)), out var cm, out var sm);

                    // Y = X⃯뾽ï뾽[[cp, sp], [−sp, cp]] + X⃯뾽ï뾽[[cm, sm], [−sm, cm]]
                    lv[j0 * n + i0] = p * cp - r * sp + m00 * cm - m01 * sm;
                    lv[(j0 + 1) * n + i0] = p * sp + r * cp + m00 * sm + m01 * cm;
                    lv[j0 * n + i0 + 1] = -r * cp - p * sp + m10 * cm - m11 * sm;
                    lv[(j0 + 1) * n + i0 + 1] = -r * sp + p * cp + m10 * sm + m11 * cm;
                }
            }
        }

        // L = Qï뾽L̃ï뾽Qᵀ
        return q * l.TransposeAndMultiply(q);

        /// <summary>
        /// Weighted rotation weightï뾽(cos angle, sin angle): the cos/sin pair of the integral ∫⃯뾽ï뾽 R(ϯ뾽 + sϯ뾽) ds
        /// with angle ϯ뾽 + ϯ뾽/2 and weight sinc(ϯ뾽/2).
        /// </summary>
        /// <param name="angle">Rotation angle.</param>
        /// <param name="weight">Scaling factor.</param>
        /// <param name="c">weightï뾽cos(angle).</param>
        /// <param name="s">weightï뾽sin(angle).</param>
        static void WeightedRotation(double angle, double weight, out double c, out double s)
        {
            c = weight * Math.Cos(angle);
            s = weight * Math.Sin(angle);
        }

        /// <summary>
        /// sinc(x) = sin(x)/x with the removable singularity at 0 replaced by the series 1 − xï뾽/6 + x⁴/120 for |x| &lt; 1e-4.
        /// </summary>
        /// <param name="x">Argument x.</param>
        /// <returns>sin(x)/x (exactly 1 at x = 0).</returns>
        static double Sinc(double x)
        {
            var ax = Math.Abs(x);
            // small |x|: the direct quotient loses accuracy; the Taylor polynomial is accurate to O(x⁶)
            if (ax < 1e-4)
            {
                var x2 = x * x;
                return 1.0 - x2 / 6.0 + x2 * x2 / 120.0;
            }

            return Math.Sin(x) / x;
        }
    }


    /// <summary>
    /// f(T) for an upper quasi-triangular T by Parlett's block recurrence over the elementary blocks (2ï뾽2 iff
    /// T[i+1, i] is non-negligible). Stage 1 places f(Tᵦᵦ) from <paramref name="computeDiagBlock"/> on the diagonal.
    /// Stage 2 fills block column jb = 1, 2, … and within it rows ib = jb − 1 down to 0 (bottom-up), solving
    /// Tᵢᵢï뾽Fᵢⱼ − Fᵢⱼï뾽Tⱼⱼ = ϯ뾽 F[i, m]ï뾽T[m, j] (m ∈ [i⃯뾽, j⃯뾽)) − ϯ뾽 T[i, m]ï뾽F[m, j] (m ∈ [i⃯뾽+p, j⃯뾽+q))
    /// (which is FᵢᵢTᵢⱼ − TᵢⱼFⱼⱼ + ϯ뾽⃯뾽(Fᵢ⃯뾽T⃯뾽ⱼ − Tᵢ⃯뾽F⃯뾽ⱼ)) with the stack-allocated Kronecker solve
    /// <see cref="SolveSmallSylvester(ReadOnlySpan{double}, int, ReadOnlySpan{double}, int, double, ReadOnlySpan{double}, Span{double})"/>.
    /// A singular system (repeated eigenvalues across blocks i and j) is tolerated only when the right-hand side
    /// is negligible relative to 1e-10ï뾽max|F|ï뾽max|T|, in which case Fᵢⱼ = 0.
    /// </summary>
    /// <param name="T">Upper quasi-triangular Schur factor.</param>
    /// <param name="computeDiagBlock">Function on a diagonal block; must return a block of the same size.</param>
    /// <param name="config">Passed to the diagonal block function.</param>
    /// <returns>The dense matrix f(T).</returns>
    /// <exception cref="InvalidOperationException">The block function returned a wrongly sized block, or the recurrence breaks down at coupled repeated eigenvalues.</exception>
    private static DenseMatrix ComputeParlettRecurrence(RealMatrix T, DiagonalBlockFunction computeDiagBlock, RealSchurReduction.Config config)
    {
        var n = T.RowCount;
        // column-major storage: t[cï뾽n + r] = T[r, c]
        var t = T is DenseMatrix denseT ? denseT.Values : T.ToColumnMajorArray();

        // elementary block structure
        var sizes = RealSchurReduction.GetElementaryBlockSizes(T);
        var blockCount = sizes.Count;
        var starts = new int[blockCount];
        for (int b = 0, start = 0; b < blockCount; start += sizes[b], b++)
            starts[b] = start;

        var f = new DenseMatrix(n, n);
        var fv = f.Values;

        // stage 1: diagonal blocks Fᵦᵦ = f(Tᵦᵦ)
        for (var b = 0; b < blockCount; b++)
        {
            var s0 = starts[b];
            var size = sizes[b];

            // copy the diagonal block out of t
            var block = DenseMatrix.Create(size, size, 0.0);
            for (var c = 0; c < size; c++)
                for (var r = 0; r < size; r++)
                    block[r, c] = t[(s0 + c) * n + s0 + r];

            // evaluate f on the block; the delegate must return a block of the same size
            var fBlock = computeDiagBlock(block, config);
            if (fBlock is null || fBlock.RowCount != size || fBlock.ColumnCount != size)
                throw new InvalidOperationException("The diagonal block function must return a matrix of the block's size.");

            // write f(Tᵦᵦ) back into the column-major storage
            for (var c = 0; c < size; c++)
                for (var r = 0; r < size; r++)
                    fv[(s0 + c) * n + s0 + r] = fBlock[r, c];
        }

        // a right-hand side below this level (relative to max|F|ï뾽max|T|) is treated as zero when the Sylvester system is singular
        var degenerateRhsTolerance = 1e-10 * Math.Max(MaxAbs(fv) * MaxAbs(t), double.Epsilon);

        // stack buffers for blocks of size ≤ 2 (pï뾽q ≤ 4 entries)
        Span<double> rhs = stackalloc double[4];
        Span<double> x = stackalloc double[4];
        Span<double> tii = stackalloc double[4];
        Span<double> tjj = stackalloc double[4];

        // stage 2: block columns left to right
        for (var jb = 1; jb < blockCount; jb++)
        {
            var j0 = starts[jb];
            var q = sizes[jb];
            LoadBlock(t, n, j0, q, tjj);

            // rows bottom-up, so that F[m, j] for i < m < j needed below is already known
            for (var ib = jb - 1; ib >= 0; ib--)
            {
                var i0 = starts[ib];
                var p = sizes[ib];
                var iEnd = i0 + p;
                LoadBlock(t, n, i0, p, tii);

                // right-hand side, column c of the block: ϯ뾽 F[row, m]ï뾽T[m, j⃯뾽+c] (m ∈ [i⃯뾽, j⃯뾽)) − ϯ뾽 T[row, m]ï뾽F[m, j⃯뾽+c] (m ∈ [iEnd, j⃯뾽+q))
                for (var c = 0; c < q; c++)
                {
                    var col = (j0 + c) * n;

                    for (var r = 0; r < p; r++)
                    {
                        var row = i0 + r;
                        var sum = 0.0;

                        // first sum covers Fᵢᵢï뾽Tᵢⱼ (m in block i) and Fᵢ⃯뾽ï뾽T⃯뾽ⱼ (m between i and j)
                        for (var m = i0; m < j0; m++)
                            sum += fv[m * n + row] * t[col + m];

                        // second sum covers Tᵢ⃯뾽ï뾽F⃯뾽ⱼ (m between i and j) and Tᵢⱼï뾽Fⱼⱼ (m in block j)
                        for (var m = iEnd; m < j0 + q; m++)
                            sum -= t[m * n + row] * fv[col + m];

                        rhs[r + c * p] = sum;
                    }
                }

                // Tᵢᵢï뾽X − Xï뾽Tⱼⱼ = rhs, i.e. Aï뾽X + ϯ뾽ï뾽Xï뾽B = C with ϯ뾽 = −1
                if (!SolveSmallSylvester(tii, p, tjj, q, -1.0, rhs, x))
                {
                    // singular: acceptable only with a negligible right-hand side (decoupled repeated eigenvalues)
                    if (MaxAbs(rhs.Slice(0, p * q)) > degenerateRhsTolerance)
                        throw new InvalidOperationException(
                            "Parlett recurrence breaks down: T has repeated eigenvalues with non-trivial coupling " +
                            "(use a specialised matrix function).");

                    // decoupled repeated eigenvalues: the homogeneous solution is taken as zero
                    x.Clear();
                }

                // store Fᵢⱼ
                for (var c = 0; c < q; c++)
                    for (var r = 0; r < p; r++)
                        fv[(j0 + c) * n + i0 + r] = x[r + c * p];
            }
        }

        return f;
    }


    /// <summary>
    /// Real square root U (Uï뾽 = T) of an upper quasi-triangular T by the Bjï뾽rck–Hammarling recurrence, written directly
    /// on the column-major storage of T. If <paramref name="q"/> is given, T and q may be reordered in place.
    /// Stage 0 (pairing): every negative 1ï뾽1 eigenvalue ϯ뾽 needs a later 1ï뾽1 eigenvalue ϯ뾽 equal to it within
    /// <see cref="NegativePairTolerance"/>ï뾽|ϯ뾽|; the partner is bubbled to the adjacent position by orthogonal block
    /// exchanges applied to T and q, and the pair becomes one 2ï뾽2 block (non-adjacent partners require q ≠ null).
    /// The coupling T[j, j+1] between the pair must vanish, otherwise the block is a Jordan block at a negative
    /// eigenvalue and no real square root exists.
    /// Stage 1 (diagonal blocks): √ϯ뾽 for ϯ뾽 ≥ 0 (0 for a slightly negative ϯ뾽 within round-off); for a negative pair
    /// the block rï뾽[[0, 1], [−1, 0]] with r = √|ϯ뾽|, whose square is ϯ뾽ï뾽I; for a 2ï뾽2 block with eigenvalues ϯ뾽 ï뾽 iϯ뾽
    /// (ϯ뾽 = (a + d)/2, disc = (a − d)ï뾽 + 4bc, ϯ뾽 = ï뾽√(−disc)) U = (B + |ϯ뾽|ï뾽I)/t with |ϯ뾽| = √(ϯ뾽ï뾽 + ϯ뾽ï뾽),
    /// tï뾽 = 2(ϯ뾽 + |ϯ뾽|), evaluated as 2ϯ뾽ï뾽/(|ϯ뾽| − ϯ뾽) when ϯ뾽 &lt; 0 to avoid cancellation.
    /// Stage 2 (off-diagonal blocks): Uᵢᵢï뾽X + Xï뾽Uⱼⱼ = Tᵢⱼ − ϯ뾽⃯뾽 Uᵢ⃯뾽ï뾽U⃯뾽ⱼ, block columns left to right and rows
    /// bottom-up, solved by <see cref="SolveSmallSylvester(ReadOnlySpan{double}, int, ReadOnlySpan{double}, int, double, ReadOnlySpan{double}, Span{double})"/>;
    /// a singular system (ϯ뾽ᵢ(Uᵢᵢ) + ϯ뾽ⱼ(Uⱼⱼ) = 0) is accepted only when the right-hand side is negligible relative to
    /// <see cref="NegativePairTolerance"/>ï뾽max|T|.
    /// </summary>
    /// <param name="T">Dense upper quasi-triangular matrix; its storage is updated in place by block exchanges.</param>
    /// <param name="q">Schur vectors Q updated in place with the block exchanges, or null when no exchange can be needed.</param>
    /// <returns>The dense matrix U with Uï뾽 = T.</returns>
    /// <exception cref="ArgumentException">No real square root exists (unpaired negative eigenvalue, Jordan block at a negative eigenvalue, negative real eigenvalues inside a 2ï뾽2 block), or a reorder is needed but q is null.</exception>
    private static DenseMatrix ComputeRealSquareRoot(DenseMatrix T, RealMatrix? q)
    {
        var n = T.RowCount;
        var t = T.Values;
        // t is the live column-major storage of T: block exchanges below modify it in place

        var scale = MaxAbs(t);
        // scale-relative round-off threshold below which an eigenvalue counts as zero
        var negligible = 64.0 * MachineEpsilon * scale;


        // Stage 0: block structure and pairing of negative real eigenvalues
        var sizes = RealSchurReduction.GetElementaryBlockSizes(T);
        var isNegativePair = new List<bool>(sizes.Count);
        for (var b = 0; b < sizes.Count; b++)
            isNegativePair.Add(false);

        for (int b = 0, start = 0; b < sizes.Count; start += sizes[b], b++)
        {
            if (sizes[b] != 1)
                continue;

            // only 1ï뾽1 blocks can carry a negative real eigenvalue; a negative 2ï뾽2 block is handled in stage 1
            var lambda = t[start * n + start];
            if (lambda >= -negligible)
                continue;

            // search later 1ï뾽1 blocks for an equal negative eigenvalue ϯ뾽 (relative to |ϯ뾽|)
            var match = -1;
            var matchStart = start + 1;
            for (var b2 = b + 1; b2 < sizes.Count; b2++)
            {
                if (sizes[b2] == 1)
                {
                    var mu = t[matchStart * n + matchStart];
                    if (mu < -negligible && Math.Abs(mu - lambda) <= NegativePairTolerance * Math.Abs(lambda))
                    {
                        match = b2;
                        break;
                    }
                }

                matchStart += sizes[b2];
            }

            if (match < 0)
                throw new ArgumentException(
                    $"Matrix has an unpaired negative real eigenvalue ({lambda:G6}); no real square root or real logarithm exists.");

            // partner found but not adjacent: move it next to block b
            if (match > b + 1)
            {
                if (q is null)
                    throw new ArgumentException(
                        "Paired negative real eigenvalues are not adjacent; the Schur vectors are required to reorder them.");


                // bubble the partner left: swap it with the block to its left until it follows block b directly
                var position = matchStart;
                for (var k = match; k > b + 1; k--)
                {
                    var previousSize = sizes[k - 1];
                    position -= previousSize;

                    RealSchurReduction.SwapAdjacentBlocks(T, q, position, previousSize, 1, MachineEpsilon * scale);

                    sizes[k - 1] = 1;
                    sizes[k] = previousSize;
                }
            }

            // T[start, start+1]: non-zero coupling between the two equal eigenvalues means a Jordan block
            var coupling = t[(start + 1) * n + start];
            if (Math.Abs(coupling) > NegativePairTolerance * Math.Abs(lambda))
                throw new ArgumentException(
                    $"Matrix has a Jordan block at the negative eigenvalue {lambda:G6}; no real square root or real logarithm exists.");

            // merge the pair into a single 2ï뾽2 block flagged as a negative pair
            sizes[b] = 2;
            sizes.RemoveAt(b + 1);
            isNegativePair[b] = true;
            isNegativePair.RemoveAt(b + 1);
        }

        var blockCount = sizes.Count;
        var starts = new int[blockCount];
        for (int b = 0, start = 0; b < blockCount; start += sizes[b], b++)
            starts[b] = start;


        // Stage 1: diagonal blocks
        var result = new DenseMatrix(n, n);
        var u = result.Values;

        for (var b = 0; b < blockCount; b++)
        {
            var s0 = starts[b];

            if (sizes[b] == 1)
            {
                var lambda = t[s0 * n + s0];
                // ϯ뾽 ∈ (−negligible, 0] is round-off on a zero eigenvalue: root 0
                u[s0 * n + s0] = lambda > 0.0 ? Math.Sqrt(lambda) : 0.0;
                continue;
            }

            // 2ï뾽2 block [[a, c], [bb, d]] read in column-major order (bb = B[1, 0], c = B[0, 1])
            var a = t[s0 * n + s0];
            var bb = t[(s0 + 1) * n + s0];
            var c = t[s0 * n + s0 + 1];
            var d = t[(s0 + 1) * n + s0 + 1];

            // negative pair (ϯ뾽, ϯ뾽): U = rï뾽[[0, 1], [−1, 0]] with r = √(−ï뾽(a + d)) = √|ϯ뾽|, since Jï뾽 = −I
            if (isNegativePair[b])
            {
                var r = Math.Sqrt(-0.5 * (a + d));
                u[(s0 + 1) * n + s0] = r;
                u[s0 * n + s0 + 1] = -r;
                continue;
            }

            var alpha = 0.5 * (a + d);
            var disc = (a - d) * (a - d) + 4.0 * bb * c;
            double root, tSquared;

            if (disc < 0.0)
            {
                var beta = 0.5 * Math.Sqrt(-disc);
                // |ϯ뾽| = √(ϯ뾽ï뾽 + ϯ뾽ï뾽); tï뾽 = 2(ϯ뾽 + |ϯ뾽|) written as 2ϯ뾽ï뾽/(|ϯ뾽| − ϯ뾽) for ϯ뾽 < 0 to avoid cancellation
                root = double.Hypot(alpha, beta);
                tSquared = alpha >= 0.0 ? 2.0 * (alpha + root) : 2.0 * beta * beta / (root - alpha);
            }
            else
            {

                // real eigenvalues inside a 2ï뾽2 block (not produced by a standardised Schur form): need det ≥ 0 and trace ≥ 0
                var det = a * d - bb * c;
                if (det < 0.0 || alpha < 0.0)
                    throw new ArgumentException("A 2ï뾽2 Schur block has negative real eigenvalues; no real square root exists.");

                root = Math.Sqrt(det);
                tSquared = a + d + 2.0 * root;
            }

            // tï뾽 ≤ 0 (or NaN): the block has no principal square root
            if (!(tSquared > 0.0))
                throw new ArgumentException("A 2ï뾽2 Schur block has no principal square root.");

            // U = (B + |ϯ뾽|ï뾽I)/t
            var invT = 1.0 / Math.Sqrt(tSquared);
            u[s0 * n + s0] = (a + root) * invT;
            u[(s0 + 1) * n + s0] = bb * invT;
            u[s0 * n + s0 + 1] = c * invT;
            u[(s0 + 1) * n + s0 + 1] = (d + root) * invT;
        }


        // Stage 2: off-diagonal blocks
        // right-hand sides below this level (relative to max|T|) are treated as zero when the Sylvester system is singular
        var degenerateRhsTolerance = NegativePairTolerance * Math.Max(scale, double.Epsilon);

        Span<double> rhs = stackalloc double[4];
        Span<double> x = stackalloc double[4];
        Span<double> uii = stackalloc double[4];
        Span<double> ujj = stackalloc double[4];

        // block columns left to right
        for (var jb = 1; jb < blockCount; jb++)
        {
            var j0 = starts[jb];
            var qSize = sizes[jb];
            LoadBlock(u, n, j0, qSize, ujj);

            // rows bottom-up so that U[m, j] for i < m < j is already known
            for (var ib = jb - 1; ib >= 0; ib--)
            {
                var i0 = starts[ib];
                var p = sizes[ib];
                var iEnd = i0 + p;
                LoadBlock(u, n, i0, p, uii);

                for (var cc = 0; cc < qSize; cc++)
                {
                    var col = (j0 + cc) * n;

                    for (var r = 0; r < p; r++)
                    {
                        var row = i0 + r;
                        // rhs[row, cc] = T[row, j⃯뾽+cc] − ϯ뾽⃯뾽 U[row, m]ï뾽U[m, j⃯뾽+cc] for i < m < j
                        var sum = t[col + row];

                        for (var m = iEnd; m < j0; m++)
                            sum -= u[m * n + row] * u[col + m];

                        rhs[r + cc * p] = sum;
                    }
                }

                // Uᵢᵢï뾽X + Xï뾽Uⱼⱼ = rhs, i.e. Aï뾽X + ϯ뾽ï뾽Xï뾽B = C with ϯ뾽 = +1
                if (!SolveSmallSylvester(uii, p, ujj, qSize, 1.0, rhs, x))
                {
                    // singular: acceptable only with a negligible right-hand side
                    if (MaxAbs(rhs.Slice(0, p * qSize)) > degenerateRhsTolerance)
                        throw new ArgumentException(
                            "Matrix has a non-trivially coupled repeated zero or negative eigenvalue; no real square root exists.");

                    // decoupled repeated eigenvalues: the homogeneous solution is taken as zero
                    x.Clear();
                }

                for (var cc = 0; cc < qSize; cc++)
                    for (var r = 0; r < p; r++)
                        u[(j0 + cc) * n + i0 + r] = x[r + cc * p];
            }
        }

        return result;
    }


    /// <summary>
    /// Solves the small Sylvester-type equation Aï뾽X + ϯ뾽ï뾽Xï뾽B = C for the pï뾽q matrix X with p, q ∈ {1, 2}. A (pï뾽p), B (qï뾽q),
    /// C and X are column-major. The Kronecker form (I_q ⋯뾽 A + ϯ뾽ï뾽Bᵀ ⋯뾽 I_p)ï뾽vec(X) = vec(C) is assembled as an mï뾽m
    /// matrix, m = pï뾽q ≤ 4, on the stack and solved by Gaussian elimination with partial pivoting. Returns false (X
    /// untouched) when a pivot is at or below 16ï뾽ϯ뾽ï뾽max|coefficient|, i.e. when the system is singular to working precision.
    /// </summary>
    /// <param name="a">Column-major coefficients of A (pï뾽p).</param>
    /// <param name="p">Row count of A and X (1 or 2).</param>
    /// <param name="b">Column-major coefficients of B (qï뾽q).</param>
    /// <param name="q">Column count of B and X (1 or 2).</param>
    /// <param name="sigma">Sign factor ϯ뾽 multiplying Xï뾽B (+1 or −1).</param>
    /// <param name="c">Column-major right-hand side C (pï뾽q).</param>
    /// <param name="x">Receives the column-major solution X when true is returned.</param>
    /// <returns>True if the system was solved; false if it is singular to working precision.</returns>
    private static bool SolveSmallSylvester(ReadOnlySpan<double> a, int p, ReadOnlySpan<double> b, int q, double sigma, ReadOnlySpan<double> c, Span<double> x)
    {
        var m = p * q;
        // k: row-major mï뾽m Kronecker matrix (at most 4ï뾽4), r: right-hand side vec(C)
        Span<double> k = stackalloc double[16];
        Span<double> r = stackalloc double[4];

        // assemble K and r entry by entry: vec index e = i + jï뾽p corresponds to X[i, j]
        var coefficientScale = 0.0;
        for (var j = 0; j < q; j++)
        for (var i = 0; i < p; i++)
        {
            var e = i + j * p;
            r[e] = c[e];

            for (var l = 0; l < q; l++)
            for (var kk = 0; kk < p; kk++)
            {
                var coefficient = 0.0;
                // I_q ⋯뾽 A contributes A[i, kk] when l = j; ϯ뾽ï뾽Bᵀ ⋯뾽 I_p contributes ϯ뾽ï뾽B[l, j] when kk = i
                if (l == j) coefficient += a[i + kk * p];
                if (kk == i) coefficient += sigma * b[l + j * q];

                k[e * m + kk + l * p] = coefficient;
                coefficientScale = Math.Max(coefficientScale, Math.Abs(coefficient));
            }
        }

        var pivotThreshold = 16.0 * MachineEpsilon * coefficientScale;
        // elimination with partial pivoting; a pivot below the threshold flags singularity

        for (var col = 0; col < m; col++)
        {
            var pivotRow = col;
            var pivotAbs = Math.Abs(k[col * m + col]);
            for (var i = col + 1; i < m; i++)
            {
                var value = Math.Abs(k[i * m + col]);
                if (value > pivotAbs)
                {
                    pivotAbs = value;
                    pivotRow = i;
                }
            }

            if (!(pivotAbs > pivotThreshold))
                return false;

            if (pivotRow != col)
            {
                for (var j = col; j < m; j++)
                    (k[col * m + j], k[pivotRow * m + j]) = (k[pivotRow * m + j], k[col * m + j]);

                (r[col], r[pivotRow]) = (r[pivotRow], r[col]);
            }

            var pivot = k[col * m + col];
            // eliminate below the pivot
            for (var i = col + 1; i < m; i++)
            {
                var factor = k[i * m + col] / pivot;
                if (factor == 0.0) continue;

                for (var j = col + 1; j < m; j++)
                    k[i * m + j] -= factor * k[col * m + j];

                r[i] -= factor * r[col];
            }
        }

        for (var i = m - 1; i >= 0; i--)
        {
            var sum = r[i];
            for (var j = i + 1; j < m; j++)
                sum -= k[i * m + j] * r[j];

            r[i] = sum / k[i * m + i];
        }

        r.Slice(0, m).CopyTo(x);
        return true;
    }


    /// <summary>
    /// Copies the sizeï뾽size diagonal block starting at index <paramref name="start"/> out of a column-major nï뾽n array into a
    /// column-major stack buffer.
    /// </summary>
    /// <param name="values">Column-major storage of the full matrix.</param>
    /// <param name="n">Dimension of the full matrix.</param>
    /// <param name="start">Top-left index of the block.</param>
    /// <param name="size">Block size (1 or 2).</param>
    /// <param name="block">Receives block[r + cï뾽size] = values[(start + c)ï뾽n + start + r].</param>
    private static void LoadBlock(double[] values, int n, int start, int size, Span<double> block)
    {
        for (var c = 0; c < size; c++)
            for (var r = 0; r < size; r++)
                block[r + c * size] = values[(start + c) * n + start + r];
    }


    /// <summary>
    /// ‖X − I‖⃯뾽 (maximum absolute column sum) computed without forming X − I.
    /// </summary>
    /// <param name="x">Square dense matrix.</param>
    /// <returns>The 1-norm of x − I.</returns>
    private static double OneNormOfDifferenceFromIdentity(DenseMatrix x)
    {
        var n = x.RowCount;
        var values = x.Values;
        var norm = 0.0;

        for (var j = 0; j < n; j++)
        {
            var sum = 0.0;
            for (var i = 0; i < n; i++)
                sum += Math.Abs(values[j * n + i] - (i == j ? 1.0 : 0.0));

                        // column sum with the diagonal corrected by −1
            norm = Math.Max(norm, sum);
        }

        return norm;
    }

    /// <summary>
    /// max |v| over a span of doubles (0 for an empty span).
    /// </summary>
    /// <param name="values">Values to scan.</param>
    /// <returns>The largest absolute value.</returns>
    private static double MaxAbs(ReadOnlySpan<double> values)
    {
        var max = 0.0;
        foreach (var value in values)
            max = Math.Max(max, Math.Abs(value));

        return max;
    }

    /// <summary>
    /// max |Mᵢⱼ| over all entries of a matrix; uses the raw storage for dense matrices.
    /// </summary>
    /// <param name="matrix">Matrix to scan.</param>
    /// <returns>The largest absolute entry (0 for an empty matrix).</returns>
    private static double MaxAbs(RealMatrix matrix)
    {
        if (matrix is DenseMatrix dense)
            return MaxAbs(dense.Values);

        var max = 0.0;
        for (var j = 0; j < matrix.ColumnCount; j++)
            for (var i = 0; i < matrix.RowCount; i++)
                max = Math.Max(max, Math.Abs(matrix[i, j]));

        return max;
    }

    /// <summary>
    /// Checks that no entry of the matrix is NaN or infinite.
    /// </summary>
    /// <param name="matrix">Matrix to scan.</param>
    /// <returns>True if every entry is finite; false otherwise.</returns>
    private static bool AllFinite(RealMatrix matrix)
    {
        if (matrix is DenseMatrix dense)
        {
            foreach (var value in dense.Values)
                if (!double.IsFinite(value))
                    return false;

            return true;
        }

        for (var j = 0; j < matrix.ColumnCount; j++)
            for (var i = 0; i < matrix.RowCount; i++)
                if (!double.IsFinite(matrix[i, j]))
                    return false;

        return true;
    }


    /// <summary>
    /// Tests whether the matrix is numerically diagonal: max|Mᵢⱼ| over i ≠ j ≤ toleranceï뾽max|Mᵢⱼ| (relative to the
    /// largest entry, hence independent of the scale of M).
    /// </summary>
    /// <param name="matrix">Square matrix.</param>
    /// <param name="tolerance">Relative threshold.</param>
    /// <returns>True if every off-diagonal entry is below the threshold.</returns>
    private static bool IsDiagonalWithin(RealMatrix matrix, double tolerance)
    {
        var threshold = tolerance * MaxAbs(matrix);
        var n = matrix.RowCount;

        for (var j = 0; j < n; j++)
            for (var i = 0; i < n; i++)
                if (i != j && Math.Abs(matrix[i, j]) > threshold)
                    return false;

        return true;
    }


    /// <summary>
    /// Tests whether the matrix is numerically symmetric: max|Mᵢⱼ − Mⱼᵢ| ≤ toleranceï뾽max|Mᵢⱼ|.
    /// </summary>
    /// <param name="matrix">Square matrix.</param>
    /// <param name="tolerance">Relative threshold.</param>
    /// <returns>True if all asymmetric differences are below the threshold.</returns>
    private static bool IsSymmetricWithin(RealMatrix matrix, double tolerance)
    {
        var threshold = tolerance * MaxAbs(matrix);
        var n = matrix.RowCount;

        for (var j = 0; j < n; j++)
            for (var i = j + 1; i < n; i++)
                if (Math.Abs(matrix[i, j] - matrix[j, i]) > threshold)
                    return false;

        return true;
    }


    /// <summary>
    /// Tests whether the matrix is numerically skew-symmetric: max|Mᵢⱼ + Mⱼᵢ| ≤ toleranceï뾽max|Mᵢⱼ| (diagonal included,
    /// so the diagonal must vanish).
    /// </summary>
    /// <param name="matrix">Square matrix.</param>
    /// <param name="tolerance">Relative threshold.</param>
    /// <returns>True if all symmetric sums are below the threshold.</returns>
    private static bool IsSkewSymmetricWithin(RealMatrix matrix, double tolerance)
    {
        var threshold = tolerance * MaxAbs(matrix);
        var n = matrix.RowCount;

        for (var j = 0; j < n; j++)
            for (var i = j; i < n; i++)
                if (Math.Abs(matrix[i, j] + matrix[j, i]) > threshold)
                    return false;

        return true;
    }
}
