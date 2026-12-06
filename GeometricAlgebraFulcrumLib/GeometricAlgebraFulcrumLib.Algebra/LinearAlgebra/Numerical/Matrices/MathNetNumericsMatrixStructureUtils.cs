using System.Buffers;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.ComplexAlgebra;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using MathNet.Numerics;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

// ReSharper disable InconsistentNaming

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;

using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;
using RealMatrix = Matrix<double>;

public static class MathNetNumericsMatrixStructureUtils
{
        
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsOrthogonalTo(this RealVector u, RealVector v, double tolerance = Float64Utils.DefaultTolerance)
    {
        return u.VectorDot(v).IsNearZero(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsOrthonormalWith(this RealVector u, RealVector v, double tolerance = Float64Utils.DefaultTolerance)
    {
        return u.DotProduct(v).IsNearZero(tolerance) &&
               u.L2Norm().IsNearOne(tolerance) &&
               v.L2Norm().IsNearOne(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsParallelTo(this RealVector u, RealVector v, double tolerance = Float64Utils.DefaultTolerance)
    {
        var cosAngle =
            u.DotProduct(v) / (u.L2NormSquared() * v.L2NormSquared()).Sqrt();

        return cosAngle.Abs().IsNearOne(tolerance);
    }

        
    /// <summary>
    /// Return the indices of items on the diagonal that are negative
    /// </summary>
    /// <param name="matrix"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IEnumerable<int> GetNegativeDiagonalItemIndices(this RealMatrix matrix)
    {
        var n = Math.Min(matrix.RowCount, matrix.ColumnCount);

        for (var i = 0; i < n; i++)
            if (matrix[i, i] < 0) yield return i;
    }

    /// <summary>
    /// Return the number of items on the diagonal that are negative
    /// </summary>
    /// <param name="matrix"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int GetNegativeDiagonalItemsCount(this RealMatrix matrix)
    {
        var n = Math.Min(matrix.RowCount, matrix.ColumnCount);

        var c = 0;
        for (var i = 0; i < n; i++)
            if (matrix[i, i] < 0) c++;
        return c;
    }


    /// <summary>
    /// Verify orthonormality of the columns of a square matrix
    /// </summary>
    /// <param name="matrix"></param>
    /// <param name="tolerance">Numerical tolerance</param>
    /// <returns>True if matrix is orthogonal</returns>
    public static bool IsSquareOrthogonal(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        return matrix.IsSquare() && matrix.IsIsometry(tolerance);
    }

    /// <summary>
    /// Verify orthonormality of the columns of a rectangular matrix
    /// </summary>
    /// <param name="matrix"></param>
    /// <param name="tolerance">Numerical tolerance</param>
    /// <returns>True if matrix is orthogonal</returns>
    public static bool IsIsometry(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        var cols = matrix.ColumnCount;

        // Check if product is identity matrix
        for (var i = 0; i < cols; i++)
        {
            if (!matrix.ColumnL2Norm(i).IsNearOne(tolerance))
                return false;

            for (var j = i + 1; j < cols; j++)
            {
                if (!matrix.ColumnDotProduct(i, j).IsNearZero(tolerance))
                    return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Verify a square matrix is a proper rotation (orthogonal without a reflection)
    /// </summary>
    /// <param name="matrix"></param>
    /// <param name="tolerance">Numerical tolerance</param>
    /// <returns>True if matrix is orthogonal</returns>
    public static bool IsProperRotation(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        return matrix.IsSquareOrthogonal(tolerance) && 
               matrix.GetSquareMatrixDeterminantData().IsNearOne(tolerance);
    }
        
    /// <summary>
    /// Verify a square matrix is an improper rotation (orthogonal with a reflection)
    /// </summary>
    /// <param name="matrix"></param>
    /// <param name="tolerance">Numerical tolerance</param>
    /// <returns>True if matrix is orthogonal</returns>
    public static bool IsImproperRotation(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        return matrix.IsSquareOrthogonal(tolerance) && matrix.Determinant().IsNearMinusOne(tolerance);
    }

    /// <summary>
    /// Verify orthonormality of the columns of a matrix
    /// </summary>
    /// <param name="matrix"></param>
    /// <param name="tolerance">Numerical tolerance</param>
    /// <returns>True if matrix is orthogonal</returns>
    public static bool IsRowOrthogonal(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        // Check if product is identity matrix
        for (var i = 0; i < matrix.RowCount; i++)
        {
            if (!matrix.RowL2Norm(i).IsNearOne(tolerance))
                return false;

            for (var j = i + 1; j < matrix.RowCount; j++)
            {
                if (!matrix.RowDotProduct(i, j).IsNearZero(tolerance))
                    return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Verify orthonormality of the columns of a matrix
    /// </summary>
    /// <param name="matrix"></param>
    /// <param name="tolerance">Numerical tolerance</param>
    /// <returns>True if matrix is orthogonal</returns>
    public static bool IsColumnOrthogonal(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        // Check if product is identity matrix
        for (var i = 0; i < matrix.ColumnCount; i++)
        {
            if (!matrix.ColumnL2Norm(i).IsNearOne(tolerance))
                return false;

            for (var j = i + 1; j < matrix.ColumnCount; j++)
            {
                if (!matrix.ColumnDotProduct(i, j).IsNearZero(tolerance))
                    return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Verifies that a matrix is orthogonal (Q^T * Q = I) using BLAS-optimized operations.
    /// </summary>
    public static (bool isOrthogonal, double maxError) VerifyOrthogonality(this RealMatrix matrix, double tolerance)
    {
        var n = matrix.RowCount;
        if (n != matrix.ColumnCount) return (false, double.MaxValue);

        // BLAS-optimized matrix multiplication
        var qtq = matrix.TransposeThisAndMultiply(matrix);

        // Subtract Identity
        for (var i = 0; i < n; i++) 
            qtq[i, i] -= 1.0;

        // The InfinityNorm (max absolute row sum) is highly sensitive to orthogonality drift
        var maxError = qtq.InfinityNorm();

        return (maxError <= tolerance, maxError);
    }

    /// <summary>
    /// Validates a matrix F for a metric linear space using relative tolerances
    /// to avoid issues with matrix scaling.
    /// </summary>
    public static bool IsValidSymmetricBilinearSpaceMetricMatrix(this RealMatrix matrix, bool validateConditionNumber, NumericalLinearAlgebraTolerances tolerances)
    {
        // 1. Basic Shape Check
        var rows = matrix.RowCount;
        if (rows != matrix.ColumnCount)
            return false;

        // 2. Fast, Allocation-Free Symmetry Check
        // We loop only through the strictly upper triangular part of the matrix.
        // This avoids O(N^2) memory allocations and short-circuits on the first failure.
        var relTol = tolerances.Equivalence;
        var absTol = tolerances.Zero;

        for (var i = 0; i < rows; i++)
        {
            // Start at i + 1 to check only above the diagonal against below the diagonal
            for (var j = i + 1; j < rows; j++)
            {
                var a = matrix[i, j];
                var b = matrix[j, i];

                if (a.IsNaNOrInfinite() || b.IsNaNOrInfinite()) 
                    return false;

                var diff = Math.Abs(a - b);

                // If the absolute difference is greater than the zero-tolerance, 
                // we must check the relative difference.
                if (diff > absTol)
                {
                    var maxMagnitude = Math.Max(Math.Abs(a), Math.Abs(b));

                    // The "Relative Trap" fix applied element-wise:
                    if (diff > maxMagnitude * relTol)
                        return false;
                }
            }
        }

        // 3. Positive Definiteness check (Cholesky) REMOVED.
        // A matrix defining a bilinear form does not need to be positive definite.

        // 4. Condition Number Check (Stability)
        // WARNING: If the matrix is truly degenerate, its condition number is Infinity, 
        // and this block WILL return false. Only set validateConditionNumber to true 
        // if you require a non-degenerate, well-conditioned matrix.
        if (validateConditionNumber)
        {
            // ConditionNumber() typically requires an SVD or LU decomposition, 
            // which is an O(N^3) operation.
            var conditionNumber = matrix.ConditionNumber();

            if (double.IsNaN(conditionNumber) || conditionNumber > (1.0 / tolerances.Rank))
                return false;
        }

        return true;
    }

    /// <summary>
    /// Validates a matrix F for a metric linear space using relative tolerances
    /// to avoid issues with matrix scaling.
    /// </summary>
    /// <summary>
    /// Validates a matrix F for a metric linear space using relative tolerances.
    /// Optimized for zero-allocation symmetry checking and faster norm calculations.
    /// </summary>
    public static bool IsSymmetricPositiveDefinite(this RealMatrix matrix, bool validateConditionNumber, NumericalLinearAlgebraTolerances tolerances)
    {
        var n = matrix.RowCount;
        var relTol = tolerances.Equivalence;
        var absTol = tolerances.Zero;

        // 1. Basic Shape Check
        if (n != matrix.ColumnCount)
            return false;

        // 2. Allocation-Free Symmetry & Zero Check
        // We use the Max Absolute Value norm (L_infinity) instead of Frobenius. 
        // It serves the same relative-scaling purpose but is much faster (no square roots).
        var maxAbs = 0.0;
        for (var i = 0; i < n; i++)
        {
            for (var j = 0; j < n; j++)
            {
                var val = Math.Abs(matrix[i, j]);
                if (val > maxAbs) maxAbs = val;
            }
        }

        // Handle the case of a zero matrix
        if (maxAbs < tolerances.Zero)
            return false;

        // Fast, zero-allocation symmetry check
        for (var i = 0; i < n; i++)
        {
            // Only check the upper triangle against the lower triangle
            for (var j = i + 1; j < n; j++)
            {
                var a = matrix[i, j];
                var b = matrix[j, i];

                if (a.IsNaNOrInfinite() || b.IsNaNOrInfinite()) return false;

                var diff = Math.Abs(a - b);

                // If the absolute difference is greater than the zero-tolerance, 
                // we must check the relative difference.
                if (diff > absTol)
                {
                    var maxMagnitude = Math.Max(Math.Abs(a), Math.Abs(b));

                    // The "Relative Trap" fix applied element-wise:
                    if (diff > maxMagnitude * relTol)
                        return false;
                }
            }
        }

        // 3. Robust Positive Definiteness Check
        // WARNING: If non-PD matrices are common, this try/catch will destroy performance.
        // If this is a hot path, consider writing a custom in-place Cholesky loop 
        // that returns false instead of throwing.
        try
        {
            // We just call it to ensure it doesn't throw.
            matrix.Cholesky();
        }
        catch (ArgumentException)
        {
            return false;
        }

        if (!validateConditionNumber)
            return true;

        // 4. Condition Number Check (Stability)
        // WARNING: matrix.ConditionNumber() calculates the SVD. This is incredibly slow.
        // If absolute precision isn't required, consider checking the ratio of the 
        // maximum to minimum diagonal elements of the Cholesky factor instead.
        var conditionNumber = matrix.ConditionNumber();
        return !double.IsInfinity(conditionNumber) &&
               !(conditionNumber > (1.0 / tolerances.Rank));
    }

    /// <summary>
    /// Computes the residual norm ||A - Q * T * Q^T||_F
    /// </summary>
    /// <param name="originalMatrix"></param>
    /// <param name="matrixQ"></param>
    /// <param name="matrixT"></param>
    /// <returns></returns>
    public static double ComputeResidualNorm(this RealMatrix originalMatrix, RealMatrix matrixQ, RealMatrix matrixT)
    {
        var residual = originalMatrix - matrixQ * matrixT * matrixQ.Transpose();
        
        return residual.FrobeniusNorm();
    }

    /// <summary>
    /// Computes the orthogonality error ||Q^T Q - I||_F
    /// </summary>
    public static double ComputeOrthogonalityError(this RealMatrix matrixQ)
    {
        var identity = RealMatrix.Build.DenseIdentity(matrixQ.RowCount);
        var error = matrixQ.Transpose() * matrixQ - identity;
        return error.FrobeniusNorm();
    }

        
        
    /// <summary>
    /// Creates an n x n sparse permutation matrix from a permutation array.
    /// The input p[i] specifies that row i has a 1 in column p[i].
    /// </summary>
    /// <param name="permutationArray">Array of unique integers from 0 to n-1 representing the permutation</param>
    /// <param name="assumeValidPermutationArray"></param>
    /// <returns>Sparse permutation matrix P where P[i, p[i]] = 1</returns>
    public static SparseMatrix ToSparsePermutationMatrix(this int[] permutationArray, bool assumeValidPermutationArray = false)
    {
        if (permutationArray == null)
            throw new ArgumentNullException(nameof(permutationArray));

        var n = permutationArray.Length;

        if (n == 0)
            return SparseMatrix.Create(0, 0, 0);

        if (!assumeValidPermutationArray)
        {
            // Validate input: all values in [0, n-1] and unique
            var seen = new bool[n];
            foreach (var value in permutationArray)
            {
                if (value < 0 || value >= n)
                    throw new ArgumentException($"Value {value} is out of range [0, {n - 1}].", nameof(permutationArray));

                if (seen[value])
                    throw new ArgumentException($"Duplicate value {value} detected. Permutation must be unique.", nameof(permutationArray));

                seen[value] = true;
            }
        }

        // We know there are exactly n non-zero entries (one per row)
        var matrix = SparseMatrix.Create(n, n, 0); // pre-allocate n non-zeros

        for (var rowIdx = 0; rowIdx < n; rowIdx++)
        {
            // Set P[i, p[i]] = 1
            var colIdx = permutationArray[rowIdx];
            matrix.At(rowIdx, colIdx, 1.0);
        }

        return matrix;
    }

    /// <summary>
    /// Creates an n x n permutation matrix from a permutation.
    /// The input p[i] specifies that row i has a 1 in column p[i].
    /// </summary>
    /// <param name="permutation">Array of unique integers from 0 to n-1 representing the permutation</param>
    /// <returns>Sparse permutation matrix P where P[i, p[i]] = 1</returns>
    public static double[,] ToArray(this Permutation permutation)
    {
        if (permutation == null)
            throw new ArgumentNullException(nameof(permutation));

        var n = permutation.Dimension;

        if (n == 0)
            return new double[0, 0];

        // We know there are exactly n non-zero entries (one per row)
        var matrix = new double[n, n];

        for (var rowIdx = 0; rowIdx < n; rowIdx++)
        {
            // Set P[i, p[i]] = 1
            var colIdx = permutation[rowIdx];
            matrix[rowIdx, colIdx] = 1.0;
        }

        return matrix;
    }

    /// <summary>
    /// Creates an n x n sparse permutation matrix from a permutation.
    /// The input p[i] specifies that row i has a 1 in column p[i].
    /// </summary>
    /// <param name="permutation">Array of unique integers from 0 to n-1 representing the permutation</param>
    /// <returns>Sparse permutation matrix P where P[i, p[i]] = 1</returns>
    public static SparseMatrix ToMatrix(this Permutation permutation)
    {
        if (permutation == null)
            throw new ArgumentNullException(nameof(permutation));

        var n = permutation.Dimension;

        if (n == 0)
            return SparseMatrix.Create(0, 0, 0);

        // We know there are exactly n non-zero entries (one per row)
        var matrix = SparseMatrix.Create(n, n, 0); // pre-allocate n non-zeros

        for (var rowIdx = 0; rowIdx < n; rowIdx++)
        {
            // Set P[i, p[i]] = 1
            var colIdx = permutation[rowIdx];
            matrix.At(rowIdx, colIdx, 1.0);
        }

        return matrix;
    }


    /// <summary>
    /// See the paper "Generalized Clarke Components for Poly-phase Networks", 1969
    /// </summary>
    /// <param name="size"></param>
    /// <returns></returns>
    private static double[,] ClarkeRotationArrayOdd(int size)
    {
        var clarkeArray = new double[size, size];

        var s = (2d / size).Sqrt();
        //$"Sqrt[2 / {m}]";

        // m is odd, fill all rows except the last
        var n = (size - 1) / 2;
        for (var k = 0; k < n; k++)
        {
            var rowIndex1 = 2 * k;
            var rowIndex2 = 2 * k + 1;

            clarkeArray[rowIndex1, 0] = s;
            clarkeArray[rowIndex2, 0] = 0d;

            for (var colIndex = 1; colIndex < size; colIndex++)
            {
                var angle = Math.Tau * (k + 1) * colIndex / size;
                // $"2 * Pi * {k + 1} * {i} / {m}";

                var cosAngle = s * Math.Cos(angle); // $"{s} * Cos[{angle}]";
                var sinAngle = s * Math.Sin(angle); // $"{s} * Sin[{angle}]";

                clarkeArray[rowIndex1, colIndex] = cosAngle;
                clarkeArray[rowIndex2, colIndex] = sinAngle;
            }
        }

        //Fill the last column
        var v = 1d / Math.Sqrt(size);
        // $"1 / Sqrt[{m}]";

        for (var colIndex = 0; colIndex < size; colIndex++)
            clarkeArray[size - 1, colIndex] = v;

        return clarkeArray;
    }

    /// <summary>
    /// See the paper "Generalized Clarke Components for Poly-phase Networks", 1969
    /// </summary>
    /// <param name="size"></param>
    /// <returns></returns>
    private static double[,] ClarkeRotationArrayEven(int size)
    {
        var clarkeArray = new double[size, size];

        var s = Math.Sqrt(2d / size);
        //$"Sqrt[2 / {m}]";

        //m is even, fill all rows except the last two
        var n = (size - 1) / 2;
        for (var k = 0; k < n; k++)
        {
            var rowIndex1 = 2 * k;
            var rowIndex2 = 2 * k + 1;

            clarkeArray[rowIndex1, 0] = s;
            clarkeArray[rowIndex2, 0] = 0d;

            for (var colIndex = 1; colIndex < size; colIndex++)
            {
                var angle = Math.Tau * (k + 1) * colIndex / size;
                // $"2 * Pi * {k + 1} * {i} / {m}";

                var cosAngle = s * Math.Cos(angle); // $"{s} * Cos[{angle}]";
                var sinAngle = s * Math.Sin(angle); // $"{s} * Sin[{angle}]";

                clarkeArray[rowIndex1, colIndex] = cosAngle;
                clarkeArray[rowIndex2, colIndex] = sinAngle;
            }
        }

        //Fill the last two rows
        var v0 = 1d / Math.Sqrt(size);
        // $"1 / Sqrt[{m}]";

        var v1 = -v0;
        // $"-1 / Sqrt[{m}]";

        for (var colIndex = 0; colIndex < size; colIndex++)
        {
            clarkeArray[size - 2, colIndex] = colIndex % 2 == 0 ? v0 : v1;
            clarkeArray[size - 1, colIndex] = v0;
        }

        return clarkeArray;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix ClarkeRotationMatrix(int size)
    {
        var clarkeArray = size % 2 == 0
            ? ClarkeRotationArrayEven(size)
            : ClarkeRotationArrayOdd(size);

        return clarkeArray.ToMathNetDenseMatrix();
    }


    public static DenseMatrix ToCirculantDenseColumnMatrix(this double[] column)
    {
        var n = column.Length;
        var array = new double[n, n];

        for (var j = 0; j < n; j++)
        for (var i = 0; i < n; i++)
            array[i, j] = column[(i - j).Mod(n)];

        return array.ToMathNetDenseMatrix();
    }

    public static DenseMatrix ToCirculantDenseColumnMatrix(this RealVector column)
    {
        var n = column.Count;
        var array = new double[n, n];

        for (var j = 0; j < n; j++)
        for (var i = 0; i < n; i++)
            array[i, j] = column[(i - j).Mod(n)];

        return array.ToMathNetDenseMatrix();
    }

    public static SparseMatrix ToCirculantSparseColumnMatrix(this RealVector column)
    {
        var n = column.Count;
        var array = new double[n, n];

        for (var j = 0; j < n; j++)
        for (var i = 0; i < n; i++)
            array[i, j] = column[(i - j).Mod(n)];

        return array.ToMathNetSparseMatrix();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix CreateDenseIdentityMatrix(this int size)
    {
        return RealMatrix.Build.DenseIdentity(size);
    }

    public static Matrix<Complex> UnitaryDftMatrix(this int size, bool inverse = false)
    {
        var nSqrtInv = 1d / Math.Sqrt(size);
        var array = new Complex[size, size];

        for (var i = 0; i < size; i++)
        for (var j = 0; j < size; j++)
        {
            var c = size.NthRootOfOne(i * j);

            array[i, j] = nSqrtInv * (inverse ? c.Conjugate() : c);
        }

        return array.ToMathNetDenseMatrix();
    }

        
    /// <summary>
    /// Computes the sign of the determinant (+1, -1, or 0) of a square matrix robustly,
    /// avoiding floating-point overflow in high dimensions.
    /// </summary>
    public static IntegerSign DeterminantSign(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        if (matrix.RowCount != matrix.ColumnCount)
            throw new ArgumentException("Matrix must be square to compute determinant sign.");

        if (matrix.RowCount == 0) 
            return IntegerSign.Zero;

        var lu = matrix.LU();
        var sign = IntegerSign.Positive;

        // 1. Tally the sign of the diagonal of U
        for (var i = 0; i < lu.U.RowCount; i++)
        {
            var diagonal = lu.U[i, i];

            if (Math.Abs(diagonal) <= tolerance)
                return IntegerSign.Zero; // The matrix is singular

            if (diagonal < 0)
                sign = sign.GetNegative();
        }

        // 2. Compute the parity of the row permutations (P matrix)
        // Math.NET's LU provides a 0-indexed permutation array.
        // The parity of the permutation indicates the number of row swaps.
        var p = lu.P;
        var visited = new bool[p.Dimension];
        var swapCount = 0;

        for (var i = 0; i < p.Dimension; i++)
        {
            if (visited[i] || p[i] == i)
                continue;

            var cycleLength = 0;
            var current = i;

            while (!visited[current])
            {
                visited[current] = true;
                current = p[current];
                cycleLength++;
            }

            // A cycle of length L requires L-1 swaps
            swapCount += (cycleLength - 1);
        }

        // If the number of row swaps is odd, it flips the determinant sign
        if (swapCount % 2 != 0) 
            sign = sign.GetNegative();

        return sign;
    }
        
    /// <summary>
    /// Computes the Logarithm of the Absolute Value of the Determinant.
    /// Prevents underflow to 0.0 in high-dimensional matrices.
    /// </summary>
    public static double DeterminantLogAbs(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        if (matrix.RowCount == 0) return 0.0;

        var lu = matrix.LU();
        var logDet = 0.0;

        for (var i = 0; i < lu.U.RowCount; i++)
        {
            var diagonal = lu.U[i, i];
            if (diagonal.IsNearZero(tolerance))
                return double.NegativeInfinity; // Singular matrix

            logDet += Math.Log(Math.Abs(diagonal));
        }

        return logDet;
    }
        
    /// <summary>
    /// Computes both the sign (+1, -1, or 0) and the logarithm of the absolute value 
    /// of the determinant of a diagonal matrix represented by a MathNet Vector. 
    /// </summary>
    /// <param name="diagonal">The MathNet vector representing the diagonal elements of the matrix.</param>
    /// <param name="tolerance">The tolerance under which a diagonal value is considered zero.</param>
    /// <returns>A tuple/struct containing the Sign and the LogAbsDeterminant.</returns>
    public static DeterminantData GetDiagonalMatrixDeterminantData(this RealVector diagonal, double tolerance = Float64Utils.DefaultTolerance)
    {
        // Conventionally, the determinant of a 0x0 matrix is 1. 
        // Log(1) is 0.0. 
        if (diagonal.Count == 0) 
            return DeterminantData.One;

        var sign = IntegerSign.Positive;
        var logDet = 0.0;

        // Iterate through the vector using its Count property
        for (var i = 0; i < diagonal.Count; i++)
        {
            var value = diagonal[i];

            // Singularity check: If any diagonal element is zero, the determinant is 0. 
            if (Math.Abs(value) <= tolerance)
                return DeterminantData.Zero;

            // Tally the sign
            if (value < 0) sign = sign.GetNegative();

            // Accumulate the logarithm of the absolute value
            logDet += Math.Log(Math.Abs(value));
        }

        return new DeterminantData(sign, logDet);
    }
        
    /// <summary>
    /// Computes both the sign (+1, -1, or 0) and the logarithm of the absolute value 
    /// of the determinant of a square matrix. This prevents floating-point overflow/underflow 
    /// in high dimensions and is heavily optimized to compute the LU decomposition only once.
    /// </summary>
    /// <param name="matrix">The square matrix to evaluate.</param>
    /// <param name="tolerance">The tolerance under which a diagonal value is considered zero.</param>
    /// <returns>A tuple containing the Sign and the LogAbsDeterminant.</returns>
    public static DeterminantData GetSquareMatrixDeterminantData(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        if (matrix.RowCount != matrix.ColumnCount)
            throw new ArgumentException("Matrix must be square to compute determinant properties.", nameof(matrix));

        // Conventionally, the determinant of a 0x0 matrix is 1. 
        // Log(1) is 0.0. 
        if (matrix.RowCount == 0) 
            return DeterminantData.One;

        // Compute LU decomposition exactly ONCE (O(n^3) operation)
        var lu = matrix.LU();

        var sign = IntegerSign.Positive;
        var logDet = 0.0;

        // 1. Tally the sign and accumulate the log from the diagonal of U (O(n) operation)
        for (var i = 0; i < lu.U.RowCount; i++)
        {
            var diagonal = lu.U[i, i];

            // Singularity check
            if (Math.Abs(diagonal) <= tolerance)
            {
                // If the matrix is singular, det is 0. Log(0) is mathematically -Infinity.
                return DeterminantData.Zero;
            }

            if (diagonal < 0)
                sign = sign.GetNegative();

            logDet += Math.Log(Math.Abs(diagonal));
        }

        // 2. Compute the parity of the row permutations (P matrix) (O(n) operation)
        // The parity of the permutation indicates the number of row swaps.
        var p = lu.P;
        var visited = new bool[p.Dimension];
        var swapCount = 0;

        for (var i = 0; i < p.Dimension; i++)
        {
            if (visited[i] || p[i] == i)
                continue;

            var cycleLength = 0;
            var current = i;

            while (!visited[current])
            {
                visited[current] = true;
                current = p[current];
                cycleLength++;
            }

            // A cycle of length L requires L-1 swaps
            swapCount += (cycleLength - 1);
        }

        // If the total number of row swaps is odd, flip the determinant sign
        if (swapCount % 2 != 0)
            sign = sign.GetNegative();

        return new DeterminantData(sign, logDet);
    }

    /// <summary>
    /// Computes both the sign (+1, -1, or 0) and the logarithm of the absolute value 
    /// of the Pfaffian of the skew-symmetric coefficient matrix. This prevents 
    /// floating-point overflow/underflow in high dimensions.
    /// </summary>
    /// <returns>A DeterminantData struct representing the Pfaffian's sign and log-magnitude.</returns>
    public static DeterminantData GetSkewSymmetricMatrixPfaffian(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        Debug.Assert(matrix.IsSkewSymmetric(tolerance));

        int dim = matrix.RowCount;
            
        // The Pfaffian of an odd-dimensional skew-symmetric matrix is strictly zero.
        if (dim % 2 != 0)
            return DeterminantData.Zero;

        // By convention, the Pfaffian of a 0x0 matrix is 1.
        if (dim == 0)
            return DeterminantData.One;

        var sign = IntegerSign.Positive;
        var logPfaffian = 0.0;

        // Use stackalloc for small matrices (<= 32x32) to avoid heap allocation.
        // Use ArrayPool for larger matrices to remain GC-friendly.
        bool useStackAlloc = dim <= 32;
        double[]? pooledArray = null;
            
        Span<double> matrixA = useStackAlloc 
            ? stackalloc double[dim * dim] 
            : (pooledArray = ArrayPool<double>.Shared.Rent(dim * dim)).AsSpan(0, dim * dim);

        try
        {
            // Populate the working span from the coefficient matrix.
            if (matrix is DenseMatrix denseMatrix)
            {
                var values = denseMatrix.Values;
                for (int j = 0; j < dim; j++)
                for (int i = 0; i < dim; i++)
                {
                    matrixA[i * dim + j] = values[j * dim + i];
                }
            }
            else
            {
                for (int i = 0; i < dim; i++)
                for (int j = 0; j < dim; j++)
                {
                    matrixA[i * dim + j] = matrix[i, j];
                }
            }

            // Compute the Pfaffian using Gaussian elimination specifically 
            // adapted for skew-symmetric matrices.
            for (int k = 0; k < dim; k += 2)
            {
                double maxVal = 0.0;
                int pivotI = k;
                int pivotJ = k + 1;

                // Partial pivoting: find the largest element in the remaining upper triangle
                for (int i = k; i < dim; i++)
                for (int j = i + 1; j < dim; j++)
                {
                    double absVal = Math.Abs(matrixA[i * dim + j]);
                    if (absVal > maxVal)
                    {
                        maxVal = absVal;
                        pivotI = i;
                        pivotJ = j;
                    }
                }

                // If the largest remaining element is practically zero, the matrix is singular.
                if (maxVal <= tolerance)
                    return DeterminantData.Zero;

                // Swap rows and columns to bring the pivot to the (k, k+1) position.
                // A simultaneous row and column swap preserves skew-symmetry but flips the sign of the Pfaffian.
                if (pivotI != k)
                {
                    for (int col = 0; col < dim; col++)
                        (matrixA[k * dim + col], matrixA[pivotI * dim + col]) = (matrixA[pivotI * dim + col], matrixA[k * dim + col]);
                        
                    for (int row = 0; row < dim; row++)
                        (matrixA[row * dim + k], matrixA[row * dim + pivotI]) = (matrixA[row * dim + pivotI], matrixA[row * dim + k]);
                        
                    sign = sign.GetNegative();
                }
                    
                if (pivotJ != k + 1)
                {
                    for (int col = 0; col < dim; col++)
                        (matrixA[(k + 1) * dim + col], matrixA[pivotJ * dim + col]) = (matrixA[pivotJ * dim + col], matrixA[(k + 1) * dim + col]);
                        
                    for (int row = 0; row < dim; row++)
                        (matrixA[row * dim + (k + 1)], matrixA[row * dim + pivotJ]) = (matrixA[row * dim + pivotJ], matrixA[row * dim + (k + 1)]);
                        
                    sign = sign.GetNegative();
                }

                double pivot = matrixA[k * dim + (k + 1)];
                    
                // The Pfaffian accumulates the product of the pivots.
                // If the pivot is negative, it flips the running sign.
                if (pivot < 0)
                    sign = sign.GetNegative();

                logPfaffian += Math.Log(Math.Abs(pivot));

                // Update the remaining unreduced submatrix using the Schur complement for skew-symmetric matrices.
                for (int i = k + 2; i < dim; i++)
                {
                    double factor1 = matrixA[i * dim + (k + 1)] / pivot;
                    double factor2 = matrixA[i * dim + k] / pivot;

                    // Start j from i + 1 to process strictly upper-triangular elements, 
                    // preventing double-updates and corruption.
                    for (int j = i + 1; j < dim; j++)
                    {
                        // Subtract the factored updates to correctly calculate the Schur complement.
                        matrixA[i * dim + j] -= factor1 * matrixA[k * dim + j] - factor2 * matrixA[(k + 1) * dim + j];
                            
                        // Maintain strict skew-symmetry in the working matrix.
                        matrixA[j * dim + i] = -matrixA[i * dim + j];
                    }
                }
            }

            return new DeterminantData(sign, logPfaffian);
        }
        finally
        {
            if (pooledArray != null)
            {
                ArrayPool<double>.Shared.Return(pooledArray);
            }
        }
    }

        
    /// <summary>
    /// Copies a square matrix and projects it onto exact skew-symmetry as C ← (C − Cᵀ)/2, storing the result
    /// column-major. The diagonal is set to zero.
    /// </summary>
    /// <exception cref="ArgumentException">The matrix is not square.</exception>
    public static DenseMatrix ToExactSkewDense(this RealMatrix matrix)
    {
        ArgumentNullException.ThrowIfNull(matrix);

        if (matrix.RowCount != matrix.ColumnCount)
            throw new ArgumentException("Bivector coefficient matrix must be square.", nameof(matrix));

        var result = DenseMatrix.OfMatrix(matrix);
        result.EnforceSkewSymmetryInPlace();

        return result;
    }
    
    public static void EnforceSymmetryInPlace(this RealMatrix matrix)
    {
        int dim = matrix.RowCount;

        // Fast Path: Zero-allocation direct memory access for Dense matrices
        if (matrix is DenseMatrix denseMatrix)
        {
            var values = denseMatrix.Values; // Accesses the underlying column-major 1D array
        
            for (int i = 0; i < dim; i++)
            for (int j = i + 1; j < dim; j++)
            {
                int indexUpper = j * dim + i; // Row i, Col j
                int indexLower = i * dim + j; // Row j, Col i
                
                double skewVal = (values[indexUpper] + values[indexLower]) * 0.5;
                values[indexUpper] = skewVal;
                values[indexLower] = skewVal;
            }
        }
        else
        {
            // Fallback Path: Standard indexing for SparseMatrix or other representations
            for (int i = 0; i < dim; i++)
            for (int j = i + 1; j < dim; j++)
            {
                double skewVal = (matrix[i, j] + matrix[j, i]) * 0.5;
                matrix[i, j] = skewVal;
                matrix[j, i] = skewVal;
            }
        }
    }

    public static void EnforceSkewSymmetryInPlace(this RealMatrix matrix)
    {
        int dim = matrix.RowCount;

        // Fast Path: Zero-allocation direct memory access for Dense matrices
        if (matrix is DenseMatrix denseMatrix)
        {
            var values = denseMatrix.Values; // Accesses the underlying column-major 1D array
        
            for (int i = 0; i < dim; i++)
            {
                // Explicitly zero the diagonal
                values[i * dim + i] = 0.0; 
            
                for (int j = i + 1; j < dim; j++)
                {
                    int indexUpper = j * dim + i; // Row i, Col j
                    int indexLower = i * dim + j; // Row j, Col i
                
                    double skewVal = (values[indexUpper] - values[indexLower]) * 0.5;
                    values[indexUpper] = skewVal;
                    values[indexLower] = -skewVal;
                }
            }
        }
        else
        {
            // Fallback Path: Standard indexing for SparseMatrix or other representations
            for (int i = 0; i < dim; i++)
            {
                matrix[i, i] = 0.0;
                for (int j = i + 1; j < dim; j++)
                {
                    double skewVal = (matrix[i, j] - matrix[j, i]) * 0.5;
                    matrix[i, j] = skewVal;
                    matrix[j, i] = -skewVal;
                }
            }
        }
    }
        
    /// <summary>
    /// Eliminates floating-point drift by projecting the matrix exactly onto 
    /// the metric skew-symmetric Lie algebra in O(N^2) time.
    /// </summary>
    public static void EnforceMetricSkewSymmetryInPlace(this RealMatrix matrix, RealVector metricDiagonal)
    {
        int n = matrix.RowCount;
        for (int i = 0; i < n; i++)
        {
            // Diagonal must strictly be 0 for a skew-symmetric generator
            matrix[i, i] = 0.0; 

            for (int j = i + 1; j < n; j++)
            {
                double mi = metricDiagonal[i];
                double mj = metricDiagonal[j];
            
                // Map to Euclidean metric L = A * M, where L must be strictly skew-symmetric
                double Lij = matrix[i, j] * mj;
                double Lji = matrix[j, i] * mi;
            
                // Extract the pure skew-symmetric part
                double skewL = 0.5 * (Lij - Lji);
            
                // Map back to the generic metric space gracefully
                matrix[i, j] = Math.Abs(mj) > 1e-15 ? skewL / mj : 0.0;
                matrix[j, i] = Math.Abs(mi) > 1e-15 ? -skewL / mi : 0.0;
            }
        }
    }
        
    /// <summary>
    /// Eliminates floating-point drift by projecting the matrix exactly onto 
    /// the dense metric skew-symmetric Lie algebra.
    /// </summary>
    public static void EnforceMetricSkewSymmetryInPlace(this RealMatrix matrix, RealVector metricDiagonal, RealMatrix V)
    {
        var aTilde = V.TransposeAndMultiply(matrix * V);
    
        // Apply O(N^2) exact algebraic correction in the diagonal space
        aTilde.EnforceMetricSkewSymmetryInPlace(metricDiagonal);
    
        var restoredA = V * aTilde * V.Transpose();
    
        // Write back to original matrix memory
        restoredA.CopyTo(matrix); 
    }

    /// <summary>
    /// Enforces orthonormality on the columns of a nearly-orthogonal matrix (m x n, where m >= n)
    /// using Newton-Raphson (Schulz) iteration: A = 0.5 * A * (3 * I - A^T * A).
    /// </summary>
    /// <param name="matrix">The matrix whose columns to orthonormalize in-place.</param>
    /// <param name="iterations">Number of refinement steps. Default is 1.</param>
    /// <exception cref="InvalidOperationException">Thrown if the matrix is too far from orthogonal to converge.</exception>
    public static void EnforceOrthogonalityInPlace(this RealMatrix matrix, int iterations = 1)
    {
        int rows = matrix.RowCount;
        int cols = matrix.ColumnCount;

        if (rows < cols)
            throw new ArgumentException("Row count must be greater than or equal to column count (m >= n).", nameof(matrix));

        if (iterations <= 0 || cols == 0) return;

        // Fast Path: Zero/Low-allocation direct memory access for Dense matrices
        if (matrix is DenseMatrix denseMatrix)
        {
            var values = denseMatrix.Values;
            int sSize = cols * cols;
            int aSize = rows * cols;

            double[]? rentedS = sSize > 256 ? ArrayPool<double>.Shared.Rent(sSize) : null;
            double[]? rentedA = aSize > 1024 ? ArrayPool<double>.Shared.Rent(aSize) : null;

            Span<double> s = rentedS != null ? rentedS.AsSpan(0, sSize) : stackalloc double[sSize];
            Span<double> tempA = rentedA != null ? rentedA.AsSpan(0, aSize) : stackalloc double[aSize];

            try
            {
                for (int iter = 0; iter < iterations; iter++)
                {
                    // 1. Compute S = A^T * A (n x n symmetric matrix)
                    for (int j = 0; j < cols; j++)
                    {
                        int colJStart = j * rows;
                        for (int i = j; i < cols; i++)
                        {
                            int colIStart = i * rows;
                            double dot = 0.0;

                            for (int k = 0; k < rows; k++)
                            {
                                // FMA prevents precision loss in accumulation for large matrices
                                dot = Math.FusedMultiplyAdd(values[colIStart + k], values[colJStart + k], dot);
                            }

                            // Robustness Check: First iteration only. Spectral norm approximation
                            // Divergence occurs if ||I - A^T A|| >= 1. We test the diagonals.
                            if (iter == 0 && i == j && Math.Abs(1.0 - dot) >= 1.0)
                                throw new InvalidOperationException("Matrix is too far from orthogonal. Schulz iteration will diverge.");

                            s[j * cols + i] = dot;
                            s[i * cols + j] = dot;
                        }
                    }

                    // 2. Compute M = 0.5 * (3 * I - S) in-place 
                    // OPTIMIZATION: Linearized loop avoids cache-misses from 2D jumping
                    for (int idx = 0; idx < sSize; idx++)
                    {
                        bool isDiagonal = (idx % (cols + 1) == 0);
                        s[idx] = isDiagonal ? 0.5 * (3.0 - s[idx]) : -0.5 * s[idx];
                    }

                    // 3. Compute tempA = A * M (m x n)
                    tempA.Clear();
                    for (int c = 0; c < cols; c++)
                    {
                        int targetColStart = c * rows;
                        for (int k = 0; k < cols; k++)
                        {
                            double weight = s[k * cols + c];
                            if (Math.Abs(weight) < 1e-14) continue; // Slightly softer zero-check due to floats

                            int srcColStart = k * rows;
                            for (int r = 0; r < rows; r++)
                            {
                                tempA[targetColStart + r] = Math.FusedMultiplyAdd(values[srcColStart + r], weight, tempA[targetColStart + r]);
                            }
                        }
                    }

                    // 4. Write back updated columns
                    tempA.CopyTo(values.AsSpan(0, aSize));
                }
            }
            finally
            {
                if (rentedS != null) ArrayPool<double>.Shared.Return(rentedS);
                if (rentedA != null) ArrayPool<double>.Shared.Return(rentedA);
            }
        }
        else
        {
            // Fallback Path
            double[,] s = new double[cols, cols];
            double[,] tempA = new double[rows, cols];

            for (int iter = 0; iter < iterations; iter++)
            {
                // 1. Compute S = A^T * A
                for (int j = 0; j < cols; j++)
                {
                    for (int i = j; i < cols; i++)
                    {
                        double dot = 0.0;
                        for (int k = 0; k < rows; k++)
                            dot = Math.FusedMultiplyAdd(matrix[k, i], matrix[k, j], dot);

                        s[i, j] = dot;
                        s[j, i] = dot;
                    }
                }

                // 2. Compute M = 0.5 * (3 * I - S)
                for (int i = 0; i < cols; i++)
                for (int j = 0; j < cols; j++)
                    s[i, j] = (i == j) ? 0.5 * (3.0 - s[i, j]) : -0.5 * s[i, j];

                // 3. Compute tempA = A * M
                // OPTIMIZATION: Cache-friendly loop interchange for C# row-major 2D arrays
                Array.Clear(tempA, 0, tempA.Length);
                for (int r = 0; r < rows; r++)
                {
                    for (int k = 0; k < cols; k++)
                    {
                        double ark = matrix[r, k];
                        for (int c = 0; c < cols; c++)
                            tempA[r, c] = Math.FusedMultiplyAdd(ark, s[k, c], tempA[r, c]);
                    }
                }

                // 4. Write back
                for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                    matrix[r, c] = tempA[r, c];
            }
        }
    }
        
    /// <summary>
    /// Applies a robust Newton-Schulz refinement to enforce metric orthogonality.
    /// Includes adaptive step-sizing to prevent divergence/oscillation in indefinite signatures,
    /// and exact zero-masking for degenerate metric axes.
    /// </summary>
    public static bool EnforceMetricOrthogonalityInPlace(this RealMatrix matrix, RealVector metricDiagonal, int maxIterations = 20, double tolerance = Float64Utils.DefaultTolerance)
    {
        var dim = matrix.RowCount;
        var mArr = matrix.AsColumnMajorArray();
        var dArr = metricDiagonal.AsArray();

        // Fallback safety (Schulz is generally only practical for dense matrices)
        if (mArr == null || dArr == null) 
            throw new NotSupportedException("Schulz refinement requires dense matrix array access.");

        // Allocate buffers exactly once
        var tempX = new double[dim * dim];
        var E = new double[dim * dim];

        double prevMaxError = double.MaxValue;
        double stepSize = 0.5;

        for (int iter = 0; iter < maxIterations; iter++)
        {
            double maxError = 0.0;

            // 1. Compute Error Matrix: E = D^2 - D X^T D X
            for (var c = 0; c < dim; c++)
            {
                for (var r = 0; r < dim; r++)
                {
                    double sum = 0.0;
                    for (var k = 0; k < dim; k++)
                    {
                        // X^T_{r,k} is X_{k,r}. We evaluate sum_k (X_{k,r} * D_k * X_{k,c})
                        sum += mArr[r * dim + k] * dArr[k] * mArr[c * dim + k];
                    }
                        
                    // Multiply by leading D_r to correctly mask degenerate dimensions
                    sum *= dArr[r];

                    // Target D^2 is 1 for non-degenerate (+1/-1) and 0 for degenerate
                    double target = (r == c) ? dArr[r] * dArr[r] : 0.0;
                    double err = target - sum;
                        
                    E[c * dim + r] = err;
                    maxError = Math.Max(maxError, Math.Abs(err));
                }
            }

            if (maxError <= tolerance) return true; // Successfully converged

            // 2. Oscillation Protection
            if (maxError > prevMaxError)
            {
                // If the error grows, the update overshot the manifold. 
                // Halve the step size to dampen oscillations in indefinite spaces.
                stepSize *= 0.5;
                    
                // Abandon if step size becomes negligible to prevent infinite stalls
                if (stepSize < 1e-5) return false; 
            }
            else
            {
                // Slowly recover step size if converging well, bounded to standard 0.5 Schulz step
                stepSize = Math.Min(0.5, stepSize * 1.2);
            }
                
            prevMaxError = maxError;

            // 3. Compute Update: X_new = X + stepSize * X * E
            for (var c = 0; c < dim; c++)
            {
                for (var r = 0; r < dim; r++)
                {
                    double sum = 0.0;
                    for (var k = 0; k < dim; k++)
                    {
                        // Evaluate sum_k (X_{r,k} * E_{k,c})
                        sum += mArr[k * dim + r] * E[c * dim + k];
                    }
                    tempX[c * dim + r] = mArr[c * dim + r] + stepSize * sum;
                }
            }

            // 4. Apply Update
            Array.Copy(tempX, mArr, dim * dim);
        }

        return false; // Iteration limit exceeded
    }
        
    /// <summary>
    /// Enforces metric-orthogonality (Q^T * M * Q = M) for a dense metric M = VDV^T
    /// using isomorphic diagonal Newton-Raphson (Schulz) iteration.
    /// </summary>
    public static void EnforceMetricOrthogonalityInPlace(this RealMatrix matrix, RealVector metricDiagonal, RealMatrix V, int maxIterations = 20, double tolerance = Float64Utils.DefaultTolerance)
    {
        if (maxIterations <= 0 || matrix.RowCount == 0) return;

        // 1. Map to the safe diagonal eigenvalue space
        var qTilde = V.TransposeAndMultiply(matrix * V);
    
        // 2. Execute the highly optimized diagonal Schulz iteration
        // (This calls the method generated in the previous step)
        qTilde.EnforceMetricOrthogonalityInPlace(metricDiagonal, maxIterations, tolerance);
    
        // 3. Map back to the dense metric space
        var restoredQ = V * qTilde * V.Transpose();
    
        // 4. Write back to original matrix memory
        restoredQ.CopyTo(matrix);
    }
        
        
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void NegateRows(this RealMatrix matrix, IEnumerable<int> rowIndexList)
    {
        foreach (var rowIdx in rowIndexList)
            for (var colIdx = 0; colIdx < matrix.ColumnCount; colIdx++)
                matrix[rowIdx, colIdx] = -matrix[rowIdx, colIdx];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void NegateRows(this Matrix<Complex> matrix, IEnumerable<int> rowIndexList)
    {
        foreach (var rowIdx in rowIndexList)
            for (var colIdx = 0; colIdx < matrix.ColumnCount; colIdx++)
                matrix[rowIdx, colIdx] = -matrix[rowIdx, colIdx];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void NegateColumns(this RealMatrix matrix, IEnumerable<int> colIndexList)
    {
        foreach (var colIdx in colIndexList)
            for (var rowIdx = 0; rowIdx < matrix.RowCount; rowIdx++)
                matrix[rowIdx, colIdx] = -matrix[rowIdx, colIdx];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void NegateColumns(this Matrix<Complex> matrix, IEnumerable<int> colIndexList)
    {
        foreach (var colIdx in colIndexList)
            for (var rowIdx = 0; rowIdx < matrix.RowCount; rowIdx++)
                matrix[rowIdx, colIdx] = -matrix[rowIdx, colIdx];
    }


    /// <summary>
    /// Create a symmetric matrix from a square matrix
    /// </summary>
    /// <param name="matrix">Matrix to validate</param>
    public static RealMatrix ToSymmetric(this RealMatrix matrix)
    {
        var n = matrix.Size();
        var result = new double[n, n];

        for (var i = 0; i < n; i++)
        {
            result[i, i] = matrix[i, i];

            for (var j = i + 1; j < n; j++)
            {
                var scalar = (matrix[i, j] + matrix[j, i]) / 2;
                result[i, j] = scalar;
                result[j, i] = scalar;
            }
        }

        return result.ToMatrix();
    }

    /// <summary>
    /// Create a skew-symmetric matrix from a square matrix
    /// </summary>
    /// <param name="matrix">Matrix to validate</param>
    public static RealMatrix ToSkewSymmetric(this RealMatrix matrix)
    {
        var n = matrix.Size();
        var result = new double[n, n];

        for (var i = 0; i < n; i++)
        {
            for (var j = i + 1; j < n; j++)
            {
                var scalar = (matrix[i, j] - matrix[j, i]) / 2;
                result[i, j] = scalar;
                result[j, i] = -scalar;
            }
        }

        return result.ToMatrix();
    }
        
        
        
    /// <summary>
    /// Validate that a matrix is identity
    /// </summary>
    /// <param name="matrix">Matrix to validate</param>
    /// <param name="tolerance"></param>
    public static bool IsNearIdentity(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        var n = matrix.RowCount;

        if (n == 0) return true;
            
        if (n != matrix.ColumnCount) return false;

        for (var i = 0; i < n; i++)
        {
            for (var j = 0; j < i; j++)
                if (!matrix[i, j].IsNearZero(tolerance)) return false;

            if (!matrix[i, i].IsNearOne(tolerance))
                return false;

            for (var j = i + 1; j < n; j++)
                if (!matrix[i, j].IsNearZero(tolerance)) return false;
        }

        return true;
    }

    /// <summary>
    /// Validate that a matrix is diagonal with ±1 scalars
    /// </summary>
    /// <param name="matrix">Matrix to validate</param>
    /// <param name="tolerance"></param>
    public static bool IsNearUnitDiagonal(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        var n = matrix.RowCount;
        if (n != matrix.ColumnCount)
            return false;

        for (var i = 0; i < n; i++)
        {
            for (var j = 0; j < i; j++)
            {
                if (!matrix[i, j].IsNearZero(tolerance))
                    return false;
            }

            if (!Math.Abs(matrix[i, i]).IsNearOne(tolerance))
                return false;

            for (var j = i + 1; j < n; j++)
            {
                if (!matrix[i, j].IsNearZero(tolerance))
                    return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Checks if a matrix is effectively diagonal.
    /// </summary>
    public static bool IsNearDiagonal(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        int n = matrix.RowCount;
        double maxDiagonal = 0.0;
        double maxOffDiagonal = 0.0;
        
        for (int i = 0; i < n; i++)
        {
            maxDiagonal = Math.Max(maxDiagonal, Math.Abs(matrix[i, i]));
            
            for (int j = 0; j < n; j++)
                if (i != j) maxOffDiagonal = Math.Max(maxOffDiagonal, Math.Abs(matrix[i, j]));
        }
        
        double matrixScale = Math.Max(maxDiagonal, 1.0);
        double strictTolerance = tolerance * matrixScale;
        
        double absoluteThreshold = Math.Max(strictTolerance, 1e-14);
        double relativeThreshold = maxDiagonal > 1e-10 ? tolerance * maxDiagonal : tolerance;
        
        return maxOffDiagonal <= Math.Max(absoluteThreshold, relativeThreshold);
    }

    /// <summary>
    /// Validate that a matrix is symmetric
    /// </summary>
    /// <param name="matrix">Matrix to validate</param>
    /// <param name="tolerance"></param>
    public static bool IsNearSymmetric(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        var n = matrix.RowCount;
        if (n != matrix.ColumnCount)
            return false;

        for (var i = 0; i < n; i++)
        for (var j = 0; j < n; j++)
        {
            if (Math.Abs(matrix[i, j] - matrix[j, i]) > tolerance)
                return false;
        }

        return true;
    }

    /// <summary>
    /// Validate that a matrix is symmetric
    /// </summary>
    /// <param name="matrix">Matrix to validate</param>
    /// <param name="tolerance"></param>
    public static bool IsNearSymmetric(this Matrix<Complex> matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        var n = matrix.RowCount;
        if (n != matrix.ColumnCount)
            return false;

        for (var i = 0; i < n; i++)
        for (var j = 0; j < n; j++)
        {
            if (Complex.Abs(matrix[i, j] - matrix[j, i]) > tolerance)
                return false;
        }

        return true;
    }

    /// <summary>
    /// Safely checks if a matrix is numerically degenerate or ill-conditioned, 
    /// avoiding the high-dimensional determinant scaling trap.
    /// </summary>
    public static bool IsNumericallyDegenerate(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        // Fast path for 1x1 matrices
        if (matrix.RowCount == 1 && matrix.ColumnCount == 1)
            return Math.Abs(matrix[0, 0]) <= tolerance;

        // Compute only the singular values (O(n^3) but with a tiny constant factor since computeVectors = false)
        var svd = matrix.Svd(computeVectors: false);

        var maxS = svd.S.First();
        var minS = svd.S.Last();

        // If the largest singular value is already practically zero, the matrix is a zero matrix.
        if (maxS <= tolerance) return true;

        // Reciprocal condition number: min / max.
        // If this ratio is less than the tolerance, the matrix is effectively singular.
        return (minS / maxS) <= tolerance;
    }
        
        
    /// <summary>
    /// Validate that a matrix is skew-symmetric
    /// </summary>
    /// <param name="matrix">Matrix to validate</param>
    /// <param name="tolerance"></param>
    public static bool IsSkewSymmetric(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
    {
        var n = matrix.RowCount;
        if (n != matrix.ColumnCount)
            return false;

        for (var i = 0; i < n; i++)
        {
            // Check diagonal is zero
            if (Math.Abs(matrix[i, i]) > tolerance)
                return false;

            // Check skew-symmetry
            for (var j = 0; j < n; j++)
            {
                if (Math.Abs(matrix[i, j] + matrix[j, i]) > tolerance)
                    return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Verifies if a matrix A belongs to the metric Lie algebra by satisfying 
    /// the metric skew-symmetry condition: A^T * M = -M * A
    /// </summary>
    public static bool IsMetricSkewSymmetric(this RealMatrix matrix, RealVector metricDiagonal, double tolerance = Float64Utils.DefaultTolerance)
    {
        int n = matrix.RowCount;
        for (int i = 0; i < n; i++)
        {
            for (int j = i; j < n; j++)
            {
                // Compute the weighted components: A_ij * m_j and A_ji * m_i
                double val1 = matrix[i, j] * metricDiagonal[j];
                double val2 = matrix[j, i] * metricDiagonal[i];
            
                if (Math.Abs(val1 + val2) > tolerance) 
                    return false;
            }
        }
        return true;
    }
        
    /// <summary>
    /// Verifies if A belongs to the dense metric Lie algebra: A^T * (VDV^T) = -(VDV^T) * A
    /// </summary>
    public static bool IsMetricSkewSymmetric(this RealMatrix matrix, RealVector metricDiagonal, RealMatrix V, double tolerance = Float64Utils.DefaultTolerance)
    {
        var aTilde = V.TransposeAndMultiply(matrix * V);
        return aTilde.IsMetricSkewSymmetric(metricDiagonal, tolerance);
    }

    /// <summary>
    /// Checks if the columns of the given matrix are all non-zero and 
    /// mutually orthogonal in the current metric space.
    /// Optimized for zero allocations via raw buffer access.
    /// </summary>
    /// <summary>
    /// Checks if the columns of the given matrix are all non-zero and 
    /// mutually orthogonal in the current metric space.
    /// Optimized for zero allocations via raw buffer access.
    /// </summary>
    public static bool IsMetricOrthogonal(this RealMatrix matrix, RealVector metricDiagonal, double tolerance = Float64Utils.DefaultTolerance)
    {
        var n = matrix.RowCount;
        var k = matrix.ColumnCount;

        if (metricDiagonal.Count != n)
            throw new ArgumentException($"Metric diagonal length ({metricDiagonal.Count}) must match matrix row count ({n}).", nameof(metricDiagonal));

        var dArr = metricDiagonal.AsArray() ?? metricDiagonal.ToArray();
        var tolSq = tolerance * tolerance;

        // Fast path: Zero-allocation raw buffer access for Dense matrices
        if (matrix is DenseMatrix denseMatrix)
        {
            var values = denseMatrix.Values;

            for (var i = 0; i < k; i++)
            {
                var offsetI = i * n;
                var l2NormSq = 0.0;

                // 1. Check if the column is structurally non-zero. 
                for (var r = 0; r < n; r++)
                {
                    var val = values[offsetI + r];
                    l2NormSq += val * val;
                }

                // Guard against NaNs and check against squared tolerance
                if (double.IsNaN(l2NormSq) || l2NormSq <= tolSq)
                    return false;

                // 2. Check metric orthogonality against all subsequent columns
                for (var j = i + 1; j < k; j++)
                {
                    var offsetJ = j * n;
                    var dot = 0.0;

                    for (var r = 0; r < n; r++)
                    {
                        dot += values[offsetI + r] * values[offsetJ + r] * dArr[r];
                    }

                    if (double.IsNaN(dot) || Math.Abs(dot) > 10 * tolerance)
                        return false;
                }
            }

            return true;
        }

        // Fallback for non-dense / sparse matrices
        // Pre-extract columns to avoid O(k^2) allocations
        var columns = new RealVector[k];
        for (var i = 0; i < k; i++)
        {
            columns[i] = matrix.Column(i);
        }

        for (var i = 0; i < k; i++)
        {
            var colI = columns[i];
            var l2NormSq = colI.L2NormSquared();

            if (double.IsNaN(l2NormSq) || l2NormSq <= tolSq)
                return false;

            for (var j = i + 1; j < k; j++)
            {
                var colJ = columns[j];
                var dot = colI.MetricInnerProduct(colJ, metricDiagonal);

                if (double.IsNaN(dot) || Math.Abs(dot) > tolerance)
                    return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Verifies if Q is an isometry in the dense metric space: Q^T * (VDV^T) * Q = VDV^T
    /// </summary>
    public static bool IsMetricOrthogonal(this RealMatrix matrix, RealVector metricDiagonal, RealMatrix V, double tolerance = Float64Utils.DefaultTolerance)
    {
        var qTilde = V.TransposeAndMultiply(matrix * V);
        return qTilde.IsMetricOrthogonal(metricDiagonal, tolerance);
    }

        
    /// <summary>
    /// Exception-free Cholesky decomposition. 
    /// Returns true if the matrix is Symmetric Positive Definite (SPD), alongside the lower triangular factor.
    /// </summary>
    public static bool TryComputeCholesky(this RealMatrix matrix, out RealMatrix? lowerTriangular, double tolerance = Float64Utils.DefaultTolerance)
    {
        var n = matrix.RowCount;
        lowerTriangular = RealMatrix.Build.Dense(n, n);

        for (var i = 0; i < n; i++)
        {
            for (var j = 0; j <= i; j++)
            {
                var sum = 0.0;

                // Dot product of the i-th and j-th row up to the j-th column
                for (var k = 0; k < j; k++)
                {
                    sum += lowerTriangular[i, k] * lowerTriangular[j, k];
                }

                if (i == j)
                {
                    var val = matrix[i, i] - sum;

                    // If the diagonal variance is not strictly positive, the matrix is NOT Positive Definite.
                    // We halt immediately without throwing an exception.
                    if (val <= tolerance)
                    {
                        lowerTriangular = null;
                        return false;
                    }

                    lowerTriangular[i, j] = Math.Sqrt(val);
                }
                else
                {
                    // Off-diagonal elements
                    lowerTriangular[i, j] = (matrix[i, j] - sum) / lowerTriangular[j, j];
                }
            }
        }

        return true;
    }

    /// <summary>
    /// Attempts a Cholesky decomposition on a symmetric matrix.
    /// Returns false immediately if the matrix is not positive definite, avoiding expensive exceptions.
    /// </summary>
    public static bool TryCholesky(double[,] matrix, out double[,] L)
    {
        var n = matrix.GetLength(0);
        L = new double[n, n];

        for (var i = 0; i < n; i++)
        {
            for (var j = 0; j <= i; j++)
            {
                var sum = 0.0;
                // Compute the dot product of the row and column up to j
                for (var k = 0; k < j; k++)
                    sum += L[i, k] * L[j, k];

                if (i == j)
                {
                    // Diagonal elements
                    var diagonal = matrix[i, i] - sum;

                    // The moment a diagonal element is <= 0, it is not positive definite.
                    if (diagonal <= 0.0) return false;

                    L[i, i] = Math.Sqrt(diagonal);
                }
                else
                {
                    // Off-diagonal elements
                    L[i, j] = (matrix[i, j] - sum) / L[j, j];
                }
            }
        }

        return true;
    }

}