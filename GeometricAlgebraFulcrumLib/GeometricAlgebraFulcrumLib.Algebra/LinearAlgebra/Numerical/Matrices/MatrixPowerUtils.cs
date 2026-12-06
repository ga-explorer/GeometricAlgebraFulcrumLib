using System.Numerics;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;

using ComplexMatrix = Matrix<Complex>;
using RealMatrix = Matrix<double>;

/// <summary>
/// Implementation of matrix power computation A^p.
/// Supports integer powers via binary exponentiation and real powers via Schur-Parlett algorithm.
/// </summary>
public static class MatrixPowerUtils
{
    
    /// <summary>
    /// Performs repeated squaring to compute matrixX^(2^s).
    /// </summary>
    public static RealMatrix RepeatedSquaring(this RealMatrix matrixX, int s)
    {
        var result = matrixX.Clone();
        for (var i = 0; i < s; i++) result *= result;
        return result;
    }

    /// <summary>
    /// Performs repeated squaring for complex matrices.
    /// </summary>
    public static ComplexMatrix RepeatedSquaring(this ComplexMatrix matrixX, int s)
    {
        var result = matrixX.Clone();
        for (var i = 0; i < s; i++) result *= result;
        return result;
    }

    /// <summary>
    /// Computes the integer power of a square matrix: A^k.
    /// Uses binary exponentiation (square-and-multiply) for O(log k) complexity.
    /// </summary>
    public static Matrix<double> Power(this Matrix<double> matrixA, int k)
    {
        ArgumentNullException.ThrowIfNull(matrixA);
        if (!matrixA.IsSquare())
            throw new ArgumentException("Matrix must be square", nameof(matrixA));

        var n = matrixA.RowCount;

        // Case k = 0: Identity
        if (k == 0)
            return Matrix<double>.Build.DenseIdentity(n);

        // Case k = 1: Return copy
        if (k == 1)
            return matrixA.Clone();

        // Case k < 0: Invert and compute positive power
        if (k < 0)
        {
            if (Math.Abs(matrixA.Determinant()) < 1e-12)
                throw new InvalidOperationException("Matrix is singular; cannot compute negative power.");
            
            var invA = matrixA.Inverse();
            return PowerPositive(invA, -k);
        }

        return PowerPositive(matrixA, k);
    }

    /// <summary>
    /// Computes exp(p * log(A)) = A^p for real p using the Schur-Parlett algorithm.
    /// Valid only if A^p is real (e.g., A has no negative real eigenvalues).
    /// </summary>
    public static Matrix<double> PowerViaSchur(this Matrix<double> matrixA, double p)
    {
        // For integer p, delegate to the faster integer method
        if (Math.Abs(p % 1) < 1e-9)
            return matrixA.Power((int)Math.Round(p));
            
        return ComputeFunctionSchur(matrixA, (m) => ComputeBlockPower(m, p));
    }
    
    // --- Private Helpers ---

    private static Matrix<double> PowerPositive(Matrix<double> baseMat, int exp)
    {
        var n = baseMat.RowCount;
        var result = Matrix<double>.Build.DenseIdentity(n);
        var currentBase = baseMat.Clone();

        while (exp > 0)
        {
            if ((exp & 1) == 1)
            {
                result = result * currentBase;
            }
            currentBase = currentBase * currentBase;
            exp >>= 1;
        }

        return result;
    }

    /// <summary>
    /// Generic Schur-Parlett framework for matrix functions f(A).
    /// Adapted from your MatrixExpSchur logic but generalized.
    /// </summary>
    private static Matrix<double> ComputeFunctionSchur(Matrix<double> A, Func<Matrix<double>, Matrix<double>> atomicBlockFunc)
    {
        var n = A.RowCount;
        
        // 1. Schur Decomposition
        var schur = A.RealSchur(Float64Utils.DefaultTolerance * 100);
        if (!schur.Success) throw new InvalidOperationException("Schur decomposition failed.");

        var T = schur.QuasiTriangularMatrix;
        var Q = schur.SchurVectors;

        // 2. Compute f(T)
        var fT = Matrix<double>.Build.Dense(n, n);
        var blockSizes = GetBlockStructure(T, 1e-12); // Reusing your existing logic

        // Precompute block starts
        var blockStarts = new int[blockSizes.Count + 1];
        for (var i = 0; i < blockSizes.Count; i++)
            blockStarts[i + 1] = blockStarts[i] + blockSizes[i];

        // 2a. Diagonal Blocks
        for (var i = 0; i < blockSizes.Count; i++)
        {
            var size = blockSizes[i];
            var start = blockStarts[i];
            var block = ExtractBlock(T, start, start, size, size);
            
            var fBlock = atomicBlockFunc(block);
            PlaceBlock(fT, fBlock, start, start);
        }

        // 2b. Off-Diagonal Blocks (Parlett Recurrence)
        for (var level = 1; level < blockSizes.Count; level++)
        {
            for (var i = 0; i < blockSizes.Count - level; i++)
            {
                var j = i + level;
                var iStart = blockStarts[i];
                var jStart = blockStarts[j];
                var iSize = blockSizes[i];
                var jSize = blockSizes[j];

                var Tii = ExtractBlock(T, iStart, iStart, iSize, iSize);
                var Tjj = ExtractBlock(T, jStart, jStart, jSize, jSize);
                var Tij = ExtractBlock(T, iStart, jStart, iSize, jSize);

                // Compute Sum (F_ik * T_kj - T_ik * F_kj) ? 
                // Parlett Recurrence: T_ii * F_ij - F_ij * T_jj = F_ii * T_ij - T_ij * F_jj + Sum(...)
                // Standard form: T_ii X - X T_jj = RHS
                // RHS = f(T_ii) * T_ij - T_ij * f(T_jj) + Sum_{k=i+1}^{j-1} (F_ik * T_kj - T_ik * F_kj)
                
                var Fii = ExtractBlock(fT, iStart, iStart, iSize, iSize);
                var Fjj = ExtractBlock(fT, jStart, jStart, jSize, jSize);
                
                var rhs = Fii * Tij - Tij * Fjj;

                for (var k = i + 1; k < j; k++)
                {
                    var kStart = blockStarts[k];
                    var kSize = blockSizes[k];
                    var Fik = ExtractBlock(fT, iStart, kStart, iSize, kSize);
                    var Tkj = ExtractBlock(T, kStart, jStart, kSize, jSize);
                    var Tik = ExtractBlock(T, iStart, kStart, iSize, kSize);
                    var Fkj = ExtractBlock(fT, kStart, jStart, kSize, jSize);

                    rhs += Fik * Tkj - Tik * Fkj;
                }

                var Fij = SolveSylvesterRobust(Tii, Tjj, rhs);
                PlaceBlock(fT, Fij, iStart, jStart);
            }
        }

        // 3. Reconstruct A^p = Q * f(T) * Q^T
        return Q * fT * Q.Transpose();
    }

    /// <summary>
    /// Computes B^p for atomic blocks (1x1 or 2x2).
    /// </summary>
    private static Matrix<double> ComputeBlockPower(Matrix<double> block, double p)
    {
        if (block.RowCount == 1)
        {
            return Matrix<double>.Build.DenseOfArray(new[,] { { Math.Pow(block[0, 0], p) } });
        }
        
        // For 2x2 blocks, use Newton form of the interpolating polynomial
        // or simplest: f(A) via eigenvalue decomposition if diagonalizable, 
        // or Cayley-Hamilton. 
        // A robust way for 2x2:
        // If eigenvalues are lambda1, lambda2:
        // B^p = c1 * I + c2 * B
        
        var tr = block.Trace();
        var det = block.Determinant();
        var disc = tr * tr - 4 * det;

        if (disc >= 0)
        {
            // Real eigenvalues
            var sqrtDisc = Math.Sqrt(disc);
            var l1 = (tr + sqrtDisc) / 2.0;
            var l2 = (tr - sqrtDisc) / 2.0;

            var f1 = Math.Pow(l1, p);
            var f2 = Math.Pow(l2, p);

            if (Math.Abs(l1 - l2) < 1e-10)
            {
                // Repeated eigenvalue: f(A) = f(l)I + f'(l)(A - lI)
                // f'(x) = p * x^(p-1)
                var deriv = p * Math.Pow(l1, p - 1);
                var I = Matrix<double>.Build.DenseIdentity(2);
                return f1 * I + deriv * (block - l1 * I);
            }
            else
            {
                // Distinct: f(A) = f(l1) * (A - l2 I)/(l1-l2) + f(l2) * (A - l1 I)/(l2-l1)
                var I = Matrix<double>.Build.DenseIdentity(2);
                var term1 = (block - l2 * I).Multiply(f1 / (l1 - l2));
                var term2 = (block - l1 * I).Multiply(f2 / (l2 - l1));
                return term1 + term2;
            }
        }
        else
        {
            // Complex eigenvalues: a +/- bi
            // We need a way to compute B^p for complex eigenvalues while staying in Real arithmetic
            // Strategy: Convert to Polar form
            // lambda = r * e^(i*theta)
            // lambda^p = r^p * e^(i*p*theta)
            // Use the formula for 2x2 real matrix with complex eigs:
            // If T = [a b; c a] (Schur form usually has equal diagonals, or close)
            // Actually general 2x2:
            // f(A) = alpha * I + beta * A
            // Solved by linear system on eigenvalues.
            
            // Fallback for complex 2x2: Use general dense spectral decomposition
            // This is safe because it's only 2x2.
            var evd = block.Evd();
            var d = evd.D; // Complex diagonal
            var v = evd.EigenVectors; // Complex vectors
            
            // Compute power of diagonal D
            var dPow = Matrix<Complex>.Build.Dense(2, 2);
            dPow[0, 0] = Complex.Pow(d[0, 0], p);
            dPow[1, 1] = Complex.Pow(d[1, 1], p);
            
            return v.ToComplex()
                .Multiply(dPow)
                .Multiply(v.Inverse().ToComplex())
                .Real();
        }
    }

    /// <summary>
    /// Solves AX - XB = C using Kronecker product approach.
    /// Robust for any small matrices A, B (including 2x2 blocks).
    /// </summary>
    private static Matrix<double> SolveSylvesterRobust(Matrix<double> A, Matrix<double> B, Matrix<double> C)
    {
        var m = A.RowCount;
        var n = B.RowCount; // B is square in this context
        
        // For very small systems (m,n <= 2), we can construct the full linear system
        // (I_n (x) A - B^T (x) I_m) * vec(X) = vec(C)
        // Size is (mn) x (mn). Max 4x4.
        
        var dim = m * n;
        var sysMatrix = Matrix<double>.Build.Dense(dim, dim);
        var rhsVec = MathNet.Numerics.LinearAlgebra.Vector<double>.Build.Dense(dim);

        // Build RHS vector (vec(C)) - column major
        for (var j = 0; j < n; j++)
        {
            for (var i = 0; i < m; i++)
            {
                rhsVec[j * m + i] = C[i, j];
            }
        }

        // Build System Matrix
        // Entry (row_idx, col_idx) where row_idx corresponds to X_ij and col_idx to X_kl
        // Index mapping: k,l -> col = l*m + k
        // Index mapping: i,j -> row = j*m + i
        
        // Term 1: I_n (x) A -> A is repeated on diagonal blocks
        for (var j = 0; j < n; j++)
        {
            for (var i = 0; i < m; i++)
            {
                var row = j * m + i;
                // A * X contribution
                // (AX)_{ij} = sum_k A_ik X_kj
                // Affects X_kj for k=0..m-1. Columns are same (j).
                for (var k = 0; k < m; k++)
                {
                    var col = j * m + k;
                    sysMatrix[row, col] += A[i, k];
                }
                
                // -X * B contribution
                // (-XB)_{ij} = - sum_k X_ik B_kj
                // Affects X_ik for k=0..n-1. Rows are same (i).
                for (var k = 0; k < n; k++)
                {
                    var col = k * m + i;
                    sysMatrix[row, col] -= B[k, j]; // Note B indices
                }
            }
        }
        
        var solutionVec = sysMatrix.Solve(rhsVec);
        
        // Reshape solution back to matrix
        var X = Matrix<double>.Build.Dense(m, n);
        for (var j = 0; j < n; j++)
        {
            for (var i = 0; i < m; i++)
            {
                X[i, j] = solutionVec[j * m + i];
            }
        }
        
        return X;
    }

    // --- Helpers from original class (Duplication required unless shared) ---
    // Note: In production, move these to a "MatrixUtils" shared class.
    
    private static List<int> GetBlockStructure(Matrix<double> matrixT, double tolerance)
    {
        // ... (Same as in MatrixExpSchur) ...
        // Note: For Power, we really should cluster close eigenvalues, 
        // otherwise A^p might be unstable for non-integer p.
        var n = matrixT.RowCount;
        var blockSizes = new List<int>();
        var i = 0;
        while (i < n)
        {
            if (i + 1 < n && Math.Abs(matrixT[i + 1, i]) > tolerance)
            {
                blockSizes.Add(2);
                i += 2;
            }
            else
            {
                blockSizes.Add(1);
                i += 1;
            }
        }
        return blockSizes;
    }
    
    private static Matrix<double> ExtractBlock(Matrix<double> M, int r, int c, int nr, int nc)
    {
        return M.SubMatrix(r, nr, c, nc);
    }
    
    private static void PlaceBlock(Matrix<double> M, Matrix<double> block, int r, int c)
    {
        M.SetSubMatrix(r, c, block);
    }
}