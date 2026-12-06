using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.BitManipulation;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Random;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using MathNet.Numerics;
using MathNet.Numerics.Distributions;
using MathNet.Numerics.LinearAlgebra;

// ReSharper disable InconsistentNaming

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;

using RealDenseMatrix = MathNet.Numerics.LinearAlgebra.Double.DenseMatrix;
using RealMatrix = Matrix<double>;
using RealSparseMatrix = MathNet.Numerics.LinearAlgebra.Double.SparseMatrix;
using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

/// <summary>
/// Generates random ground-truth pairs (B, A) with A = exp(B) for testing matrix exponential algorithms.
/// 
/// Design principle: The ground truth is NEVER produced by running a matrix exponential algorithm on B. 
/// Instead, B and A are built simultaneously from a shared analytic factorization whose exponential is known in closed form.
/// </summary>
public static class MathNetNumericsRandomMatrixUtils
{
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double[] GetFloat64Array1D(this Random random, int size, double minValue = -1, double maxValue = 1)
    {
        var array = new double[size];

        for (var i = 0; i < size; i++)
            array[i] = random.GetFloat64(minValue, maxValue);

        return array;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double[,] GetFloat64Array2D(this Random random, int rowCount, int colCount, double minValue = -1, double maxValue = 1)
    {
        var array = new double[rowCount, colCount];

        for (var i = 0; i < rowCount; i++)
            for (var j = 0; j < colCount; j++)
                array[i, j] = random.GetFloat64(minValue, maxValue);

        return array;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Permutation GetMathNetPermutation(this Random random, int size)
    {
        return new Permutation(
            Enumerable.Range(0, size).Shuffled(random).ToArray()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double[,] GetPermutationArray2D(this Random random, int size)
    {
        return random.GetMathNetPermutation(size).ToArray();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealSparseMatrix GetMathNetPermutationMatrix(this Random random, int size)
    {
        return random.GetMathNetPermutation(size).ToMatrix();
    }


    /// <summary>
    /// Generates a random n-dimensional vector of normally distributed length uniformly distributed on
    /// the unit hypersphere.
    /// </summary>
    /// <param name="random"></param>
    /// <param name="size">The dimension of the space (e.g., 3 for a standard sphere).</param>
    /// <returns>A random vector of size n.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealVector GetMathNetRealVector(this Random random, int size)
    {
        if (random is null) throw new ArgumentNullException(nameof(random));
        if (size <= 0) throw new ArgumentOutOfRangeException(nameof(size));

        var v = RealVector.Build.Dense(size);
    
        // Use MathNet's Normal.Samples directly into the backing array
        // (zero-copy because AsArray() returns the internal storage)
        Normal.Samples(random, v.AsArray(), 0.0, 1.0);

        return v;
    }

    /// <summary>
    /// Generates a random n-dimensional vector of certain length uniformly distributed on
    /// the unit hypersphere.
    /// </summary>
    /// <param name="random"></param>
    /// <param name="size">The dimension of the space (e.g., 3 for a standard sphere).</param>
    /// <param name="length"></param>
    /// <returns>A random vector of size n.</returns>
    public static RealVector GetMathNetRealVector(this Random random, int size, double length)
    {
        if (random is null) throw new ArgumentNullException(nameof(random));
        if (size <= 0) throw new ArgumentOutOfRangeException(nameof(size));
        if (length.IsNaNOrInfinite()) throw new ArgumentOutOfRangeException(nameof(length));
        
        var v = RealVector.Build.Dense(size);
    
        // Use MathNet's Normal.Samples directly into the backing array
        // (zero-copy because AsArray() returns the internal storage)
        Normal.Samples(random, v.AsArray(), 0.0, 1.0);

        var norm = v.L2Norm();
        if (norm.IsNearZero())
        {
            v.Clear();
            v[0] = 1.0;
            return v;
        }

        // in-place, zero allocations
        var scalingFactor = length / norm;
        v.MapInplace(s => s * scalingFactor);   
        return v;
    }

    /// <summary>
    /// Generates a random vector that forms a given angle with input vector
    /// and having unit length. The output vector is sampled uniformly from
    /// the hyper-cone surface defined by input vector and angle.
    /// </summary>
    /// <param name="random"></param>
    /// <param name="vector">The fixed n-dimensional unit vector.</param>
    /// <param name="angle">The angle between u and v in radians.</param>
    /// <param name="length"></param>
    /// <returns>A new unit vector v.</returns>
    public static RealVector GetMathNetRealVectorWithAngle(this Random random, RealVector vector, ILinFloat64Angle angle, double length)
    {
        var n = vector.Count;
        if (n < 2) 
            throw new ArgumentException("Dimension must be at least 2.", nameof(vector));

        var vectorNorm = vector.L2Norm();

        if (vectorNorm.IsNearZero())
            throw new ArgumentException("Vector norm too small.", nameof(vector));

        if (angle.IsNearZero())
            return vector * length / vectorNorm;

        if (angle.IsStraight())
            return vector * -length / vectorNorm;

        var u = vector / vectorNorm;

        // 1. Generate a random vector r with standard normal (Gaussian) components.
        // Gaussian is used because it is rotationally invariant.
        var r = random.GetMathNetRealVector(n);
        
        // 2. Orthogonalize r with respect to u (Gram-Schmidt projection).
        // w_unnormalized = r - proj_u(r)
        // Since u is a unit vector, proj_u(r) = (r . u) * u
        var wUnnormalized = r - u * u.DotProduct(r);

        // Edge Case: If r happened to be exactly parallel to u, w is zero.
        // This is extremely unlikely with doubles, but good to handle.
        var wNorm = wUnnormalized.L2Norm();
        if (wNorm.IsNearZero())
        {
            // Retry or handle degenerate case. For simplicity, we just recurse once.
            return random.GetMathNetRealVectorWithAngle(u, angle, length);
        }

        // 3. Normalize to get unit vector w
        var w = wUnnormalized / wNorm;

        // 4. Combine components
        // v = u * cos(theta) + w * sin(theta)
        // This ensures |v| = 1 and angle(u, v) = theta
        return u * (angle.CosValue * length) + w * (angle.SinValue * length);
    }

    /// <summary>
    /// Generates a random vector that forms a given angle with input vector
    /// and having same length as input vector. The output vector is sampled
    /// uniformly from the hyper-cone surface defined by input vector and angle.
    /// </summary>
    /// <param name="random"></param>
    /// <param name="vector">The fixed n-dimensional unit vector (must be normalized).</param>
    /// <param name="angle">The angle between u and v in radians.</param>
    /// <returns>A new unit vector v.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealVector GetMathNetRealVectorWithAngle(this Random random, RealVector vector, ILinFloat64Angle angle)
    {
        var n = vector.Count;
        if (n < 2) 
            throw new ArgumentException("Dimension must be at least 2.", nameof(vector));

        var vectorNorm = vector.L2Norm();

        if (vectorNorm.IsNearZero())
            throw new ArgumentException("Vector norm too small.", nameof(vector));

        if (angle.IsNearZero())
            return vector;

        if (angle.IsStraight())
            return vector.Negate();

        var u = vector / vectorNorm;

        // 1. Generate a random vector r with standard normal (Gaussian) components.
        // Gaussian is used because it is rotationally invariant.
        var r = random.GetMathNetRealVector(n);
        
        // 2. Orthogonalize r with respect to u (Gram-Schmidt projection).
        // w_unnormalized = r - proj_u(r)
        // Since u is a unit vector, proj_u(r) = (r . u) * u
        var wUnnormalized = r - u * u.DotProduct(r);

        // Edge Case: If r happened to be exactly parallel to u, w is zero.
        // This is extremely unlikely with doubles, but good to handle.
        var wNorm = wUnnormalized.L2Norm();
        if (wNorm.IsNearZero())
        {
            // Retry or handle degenerate case. For simplicity, we just recurse once.
            return random.GetMathNetRealVectorWithAngle(u, angle);
        }

        // 3. Normalize to get unit vector w
        var w = wUnnormalized / wNorm;

        // 4. Combine components
        // v = u * cos(theta) + w * sin(theta)
        // This ensures |v| = 1 and angle(u, v) = theta
        return u * (angle.CosValue * vectorNorm) + w * (angle.SinValue * vectorNorm);
    }
    

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealDenseMatrix GetMathNetRealDenseMatrix(this Random random, int size, double minValue = -1, double maxValue = 1)
    {
        return RealDenseMatrix.Create(
            size,
            size,
            (_, _) => random.GetFloat64(minValue, maxValue)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealDenseMatrix GetMathNetRealDenseMatrix(this Random random, int rowCount, int colCount, double minValue = -1, double maxValue = 1)
    {
        return RealDenseMatrix.Create(
            rowCount,
            colCount,
            (_, _) => random.GetFloat64(minValue, maxValue)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealDenseMatrix GetMathNetRealDiagonalDenseMatrix(this Random random, int size, double minValue = -1, double maxValue = 1)
    {
        return RealDenseMatrix.Create(
            size,
            size,
            (i, j) => i == j ? random.GetFloat64(minValue, maxValue) : 0
        );
    }
    
    public static RealDenseMatrix GetMathNetRealSymmetricDenseMatrix(this Random random, int size, double minValue = -1, double maxValue = 1)
    {
        var matrix = RealDenseMatrix.Create(size, size, 0d);
        var values = matrix.Values;

        // Populate using MathNet's column-major layout: index = col * size + row
        for (var j = 0; j < size; j++)
        {
            var colOffset = j * size;
    
            for (var i = 0; i <= j; i++)
            {
                // Replace NextDouble() with a Gaussian sampler if Haar/GOE properties are required
                var val = random.GetFloat64(minValue, maxValue); 
        
                // Upper triangle element (row i, col j)
                values[colOffset + i] = val; 
        
                if (i != j) 
                    // Mirror to lower triangle element (row j, col i)
                    values[i * size + j] = val; 
            }
        }

        return matrix;
    }

    
    public static RealMatrix GetMathNetRealSkewSymmetricDenseMatrix(this Random random, int size, double minValue = -1, double maxValue = 1)
    {
        var matrix = RealDenseMatrix.Create(size, size, 0d);
        var values = matrix.Values;

        // Populate using MathNet's column-major layout: index = col * size + row
        for (var j = 0; j < size; j++)
        {
            var colOffset = j * size;
    
            // Main diagonal element must be exactly 0
            values[colOffset + j] = 0d; 

            for (var i = 0; i < j; i++)
            {
                var val = random.GetFloat64(minValue, maxValue); 
        
                values[colOffset + i] = val;  // Upper triangle element (row i, col j)
                values[i * size + j] = -val;  // Negated lower triangle element (row j, col i)
            }
        }

        return matrix;
    }
    
    public static RealMatrix GetMathNetRealMetricSkewSymmetricDenseMatrix(this Random random, RealVector metricDiagonal, double minValue = -1, double maxValue = 1)
    {
        var size = metricDiagonal.Count;
        var matrix = RealDenseMatrix.Create(size, size, 0d);
        var values = matrix.Values;

        for (var j = 0; j < size; j++)
        {
            var colOffset = j * size;
            var etaJ = metricDiagonal[j];

            // Main diagonal element must be zero
            values[colOffset + j] = 0d;

            for (var i = 0; i < j; i++)
            {
                var val = random.GetFloat64(minValue, maxValue);

                // B_ij =  S_ij * eta_j  (Upper triangle: row i, col j)
                values[colOffset + i] = val * etaJ;

                // B_ji = -S_ij * eta_i  (Lower triangle: row j, col i)
                values[i * size + j] = -val * metricDiagonal[i];
            }
        }

        return matrix;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix GetMathNetRealMetricSkewSymmetricDenseMatrix(this Random random, RealVector metricDiagonal, RealMatrix vMatrix, double minValue = -1, double maxValue = 1)
    {
        // 1. Generate the bivector for the diagonal metric D (using the previous answer's method)
        var bD = random.GetMathNetRealMetricSkewSymmetricDenseMatrix(metricDiagonal, minValue, maxValue);

        // 2. Transform it to the basis of G using B = V * B_D * V^T
        var vTranspose = vMatrix.Transpose();
        var bMatrix = vMatrix * bD * vTranspose;

        return (RealMatrix)bMatrix;
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealDenseMatrix GetMathNetCirculantDenseColumnMatrix(this Random random, int size, double minValue = -1d, double maxValue = 1d)
    {
        return random
            .GetFloat64Array1D(size, minValue, maxValue)
            .ToCirculantDenseColumnMatrix();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Pair<RealMatrix> GetMathNetInvertibleMatrixPair(this Random randomGenerator, int n, int maxOpCount = 10)
    {
        var arrayComposer = InvertibleRealMatrixComposer.Create(n);

        arrayComposer.ApplyRandomOperations(randomGenerator, maxOpCount);

        var matrix = arrayComposer.GetMatrix();
        var matrixInverse = arrayComposer.GetMatrixInverse();

        return new Pair<RealMatrix>(matrix, matrixInverse);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix GetMathNetRotationMatrix(this Random random, int size)
    {
        var rotMatrix = random.GetMathNetOrthogonalMatrix(size);
        
        // Ensure determinant is +1 (proper rotation)
        if (rotMatrix.DeterminantSign().IsNegative) 
        {
            // GC-Friendly: In-place column negation (O(n) operations, 0 allocations).
            // This avoids allocating an N x N identity matrix and doing O(n^3) multiplication.
            if (rotMatrix is RealDenseMatrix denseRot)
            {
                var values = denseRot.Values;
                for (var i = 0; i < size; i++) 
                    values[i] = -values[i]; // Flip the first column
            }
            else
            {
                // Fallback for sparse or abstract matrices
                for (var i = 0; i < size; i++) 
                    rotMatrix[i, 0] = -rotMatrix[i, 0];
            }
        }

        return rotMatrix;
    }

    
    // =========================================================================
    // GENERATE SQUARE METRIC-ORTHOGONAL MATRICES (Satisfying M^T * G * M = G)
    // =========================================================================

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix GetRandomOrthogonalMatrix(int size)
    {
        Debug.Assert(size > 0);

        var normalDist = new Normal(0.0, 1.0);
        var randomMatrix = RealMatrix.Build.Random(size, size, normalDist);
        return randomMatrix.QR().Q;
    }
    
    public static RealMatrix GetRandomMetricOrthogonalMatrix(RealVector metricDiagonal)
    {
        var size = metricDiagonal.Count;
        Debug.Assert(size > 0);

        // 1. Generate a random matrix using standard normal distribution
        var normalDist = new Normal(0.0, 1.0);
        var randomMatrix = RealMatrix.Build.Random(size, size, normalDist);

        // 2. Project to a standard Euclidean skew-symmetric matrix: S = A - A^T
        var sMatrix = randomMatrix.Subtract(randomMatrix.Transpose());

        // 3. Build the diagonal metric matrix D
        var dMatrix = RealDenseMatrix.Create(size, size, 0d);
        for (int i = 0; i < size; i++)
        {
            dMatrix[i, i] = metricDiagonal[i];
        }

        // 4. Map to the metric Lie algebra: B = S * D
        var bMatrix = sMatrix.Multiply(dMatrix);

        // 5. Cayley Transform: M = (I - 0.5*B)^(-1) * (I + 0.5*B)
        var identity = RealMatrix.Build.DenseIdentity(size);
        var halfB = bMatrix.Multiply(0.5);

        var a = identity.Subtract(halfB);
        var c = identity.Add(halfB);

        return a.Inverse().Multiply(c);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix GetRandomMetricOrthogonalMatrix(RealVector metricDiagonal, RealMatrix vMatrix)
    {
        // 1. Generate the D-orthogonal matrix for the diagonal metric
        var mD = GetRandomMetricOrthogonalMatrix(metricDiagonal);

        // 2. Change of basis to the general metric G = V * D * V^T: M_G = V * M_D * V^T
        var vTranspose = vMatrix.Transpose();

        return (RealMatrix)(vMatrix * mD * vTranspose);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix GetMathNetOrthogonalMatrix(this Random random, int size)
    {
        // 1. Generate Standard Normal (Gaussian) values to satisfy the Haar measure.
        var matrix = RealDenseMatrix.Create(size, size, 0d);
        Normal.Samples(random, matrix.Values, 0.0, 1.0);

        // 2. Compute QR Decomposition
        var qr = matrix.QR();
        var q = qr.Q;
        var r = qr.R;

        // 3. Haar Measure Correction: Multiply columns of Q by the sign of the diagonal of R
        if (q is RealDenseMatrix denseQ && r is RealDenseMatrix denseR)
        {
            var qValues = denseQ.Values;
            var rValues = denseR.Values;

            for (var j = 0; j < size; j++)
            {
                // R is column-major: R[j, j] is at index j * size + j
                if (rValues[j * size + j] < 0)
                {
                    var colOffset = j * size;
                    for (var i = 0; i < size; i++) 
                        qValues[colOffset + i] = -qValues[colOffset + i];
                }
            }
        }
        else
        {
            // Fallback for sparse or abstract matrices
            for (var j = 0; j < size; j++)
            {
                if (r[j, j] < 0)
                {
                    for (var i = 0; i < size; i++) 
                        q[i, j] = -q[i, j];
                }
            }
        }

        return q;
    }

    /// <summary>
    /// Generates a random square G-orthogonal matrix for a diagonal metric G = diag(eta).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix GetMathNetMetricOrthogonalMatrix(this Random random, RealVector metricDiagonal)
    {
        var size = metricDiagonal.Count;

        // 1. Generate random metric-skew matrix B in algebra so(D)
        var b = random.GetMathNetRealMetricSkewSymmetricDenseMatrix(metricDiagonal);

        // 2. Cayley Transform: M = (I - 0.5*B)^(-1) * (I + 0.5*B)
        var identity = RealMatrix.Build.DenseIdentity(size);
        var halfB = b.Multiply(0.5);

        var a = identity.Subtract(halfB);
        var c = identity.Add(halfB);

        return a.Inverse().Multiply(c);
    }

    /// <summary>
    /// Generates a random square G-orthogonal matrix for a general metric G = V * D * V^T.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix GetMathNetMetricOrthogonalMatrix(this Random random, RealVector metricDiagonal, RealMatrix vMatrix)
    {
        // 1. Generate D-orthogonal matrix
        var mD = random.GetMathNetMetricOrthogonalMatrix(metricDiagonal);

        // 2. Change of basis: M_G = V * M_D * V^T
        var vTranspose = vMatrix.Transpose();
        return (RealMatrix)(vMatrix * mD * vTranspose);
    }

    // =========================================================================
    // GENERATE RECTANGULAR METRIC-ORTHOGONAL MATRICES (rowCount x colCount)
    // =========================================================================

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix GetMathNetOrthogonalMatrix(this Random random, int rowCount, int colCount)
    {
        Debug.Assert(rowCount >= colCount);

        return random
            .GetFloat64Array2D(rowCount, colCount)
            .ToMatrix().QR().Q;
    }

    /// <summary>
    /// Generates a matrix of colCount D-orthonormal columns for G = diag(eta).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix GetMathNetMetricOrthogonalMatrix(this Random random, RealVector metricDiagonal, int colCount)
    {
        var size = metricDiagonal.Count;
        Debug.Assert(size >= colCount);

        var fullMatrix = random.GetMathNetMetricOrthogonalMatrix(metricDiagonal);
        return fullMatrix.SubMatrix(0, size, 0, colCount);
    }

    /// <summary>
    /// Generates a matrix of colCount G-orthonormal columns for G = V * D * V^T.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealMatrix GetMathNetMetricOrthogonalMatrix(this Random random, RealVector metricDiagonal, RealMatrix vMatrix, int colCount)
    {
        var size = metricDiagonal.Count;
        Debug.Assert(size >= colCount);

        // Basis vectors in metric space G transform as W_G = V * W_D
        var mD = random.GetMathNetMetricOrthogonalMatrix(metricDiagonal, colCount);
        return (RealMatrix)(vMatrix * mD);
    }

    // =========================================================================
    // GENERATE G-ORTHONORMAL VECTORS
    // =========================================================================

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IReadOnlyList<RealVector> GetMathNetOrthonormalVectors(this Random random, int size, int count)
    {
        var matrix = random.GetMathNetOrthogonalMatrix(size, count);

        return count.GetRange(matrix.Column).ToArray();
    }

    /// <summary>
    /// Generates 'count' G-orthonormal vectors for a diagonal metric G = diag(eta).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IReadOnlyList<RealVector> GetMathNetMetricOrthonormalVectors(this Random random, RealVector metricDiagonal, int count)
    {
        var matrix = random.GetMathNetMetricOrthogonalMatrix(metricDiagonal, count);
        return count.GetRange(matrix.Column).ToArray();
    }

    /// <summary>
    /// Generates 'count' G-orthonormal vectors for a general metric G = V * D * V^T.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IReadOnlyList<RealVector> GetMathNetMetricOrthonormalVectors(this Random random, RealVector metricDiagonal, RealMatrix vMatrix, int count)
    {
        var matrix = random.GetMathNetMetricOrthogonalMatrix(metricDiagonal, vMatrix, count);
        return count.GetRange(matrix.Column).ToArray();
    }
    
    
    /// <summary>
    /// Generates a real random symmetric matrix with the specified exact eigenvalues.
    /// </summary>
    /// <param name="eigenvalues">An array of eigenvalues (must be real or in conjugate pairs).</param>
    /// <param name="zeroTolerance"></param>
    /// <returns>A dense real matrix.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RealDenseMatrix GetRandomRealDenseMatrixFromEigenvalues(this double[] eigenvalues, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        int n = eigenvalues.Length;

        // 1. Build the eigenvalues diagonal matrix
        var D = RealMatrix.Build.DiagonalOfDiagonalArray(eigenvalues);

        // 2. Generate a random orthogonal matrix Q
        // We do this by generating a random standard normal matrix and taking its QR decomposition.
        var Q = GetRandomOrthogonalMatrix(n);

        // 3. Apply the similarity transformation: A = Q * D * Q^T
        // MathNet's BLAS handles this matrix multiplication extremely efficiently.
        return (RealDenseMatrix)(Q * D.TransposeAndMultiply(Q));
    }
    
    /// <summary>
    /// Generates a real random sparse square matrix with the specified exact eigenvalues.
    /// </summary>
    /// <param name="eigenvalues">An array of eigenvalues (must be real or in conjugate pairs).</param>
    /// <param name="targetNonZeros">The desired maximum number of non-zero terms.</param>
    /// <param name="zeroTolerance">Tolerance to cull floating-point dust and maintain true sparsity.</param>
    /// <returns>A Sparse Math.NET real matrix.</returns>
    public static RealSparseMatrix GetRandomRealSparseMatrixFromEigenvalues(this double[] eigenvalues, int targetNonZeros, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        if (eigenvalues == null) throw new ArgumentNullException(nameof(eigenvalues));
        
        int n = eigenvalues.Length;
        targetNonZeros = Math.Min(targetNonZeros, n * n); // Cap at maximum possible elements
        
        var composer = new SparseMatrixComposer(n, zeroTolerance);

        // 1. Build the eigenvalues diagonal matrix (Highly Sparse)
        for (int i = 0; i < n; i++)
        {
            if (eigenvalues[i].IsNearZero(zeroTolerance)) continue;
            
            composer.Set(i, i, eigenvalues[i]);
        }

        // 2. Apply random Givens rotations to increase non-zeros until threshold is hit
        var rnd = new Random();
        int maxIterations = n * n * 10; // Failsafe limit
        int iterations = 0;
        int stallCount = 0;

        // Reusable collections to guarantee ZERO allocations during the hot loop
        var k_rows = new HashSet<int>();
        var k_cols = new HashSet<int>();
        var row_updates = new List<(int k, double ni, double nj)>();
        var col_updates = new List<(int k, double ni, double nj)>();

        while (composer.NonZeroCount < targetNonZeros && iterations < maxIterations)
        {
            int lastNNZ = composer.NonZeroCount;

            int i = rnd.Next(n);
            int j = rnd.Next(n);
            while (i == j) j = rnd.Next(n);
            
            if (i > j) (i, j) = (j, i); // Ensure i < j

            double theta = rnd.NextDouble() * 2.0 * Math.PI;
            ApplyGivensRotation(composer, i, j, theta, k_rows, k_cols, row_updates, col_updates);

            if (composer.NonZeroCount <= lastNNZ) 
            {
                stallCount++;
                if (stallCount > 150) break; // Break if structural sparsity limit reached
            } 
            else 
            {
                stallCount = 0;
            }

            iterations++;
        }

        // 3. Output to Math.NET native sparse format efficiently
        return composer.ToMathNetSparseMatrix();
        
        // Applies a Givens rotation to planes i and j: A = G * A * G^T
        static void ApplyGivensRotation(
            SparseMatrixComposer builder, int i, int j, double theta, 
            HashSet<int> k_rows, HashSet<int> k_cols, 
            List<(int k, double ni, double nj)> row_updates, 
            List<(int k, double ni, double nj)> col_updates)
        {
            double c = Math.Cos(theta);
            double s = Math.Sin(theta);

            // Pre-read 2x2 intersection block
            double a_ii = builder.Get(i, i), a_ij = builder.Get(i, j);
            double a_ji = builder.Get(j, i), a_jj = builder.Get(j, j);

            // Calculate new values for 2x2 intersection block
            double n_ii = c * c * a_ii - c * s * a_ji - c * s * a_ij + s * s * a_jj;
            double n_ij = c * s * a_ii - s * s * a_ji + c * c * a_ij - c * s * a_jj;
            double n_ji = c * s * a_ii + c * c * a_ji - s * s * a_ij - c * s * a_jj;
            double n_jj = s * s * a_ii + c * s * a_ji + c * s * a_ij + c * c * a_jj;

            // Collect distinct indices outside the 2x2 block
            k_rows.Clear();
            k_rows.UnionWith(builder.Rows[i].Keys);
            k_rows.UnionWith(builder.Rows[j].Keys);
            k_rows.Remove(i); k_rows.Remove(j);

            k_cols.Clear();
            k_cols.UnionWith(builder.Cols[i].Keys);
            k_cols.UnionWith(builder.Cols[j].Keys);
            k_cols.Remove(i); k_cols.Remove(j);

            // Pre-calculate updates to prevent modifying state while reading
            row_updates.Clear();
            foreach (int k in k_rows)
            {
                double a_ik = builder.Get(i, k);
                double a_jk = builder.Get(j, k);
                row_updates.Add((k, c * a_ik - s * a_jk, s * a_ik + c * a_jk));
            }

            col_updates.Clear();
            foreach (int k in k_cols)
            {
                double a_ki = builder.Get(k, i);
                double a_kj = builder.Get(k, j);
                col_updates.Add((k, c * a_ki - s * a_kj, s * a_ki + c * a_kj));
            }

            // Apply all modifications
            builder.Set(i, i, n_ii); builder.Set(i, j, n_ij);
            builder.Set(j, i, n_ji); builder.Set(j, j, n_jj);

            foreach (var u in row_updates)
            {
                builder.Set(i, u.k, u.ni);
                builder.Set(j, u.k, u.nj);
            }

            foreach (var u in col_updates)
            {
                builder.Set(u.k, i, u.ni);
                builder.Set(u.k, j, u.nj);
            }
        }
    }
    
    /// <summary>
    /// Generates a real random square matrix with the specified exact eigenvalues.
    /// </summary>
    /// <param name="eigenvalues">An array of eigenvalues (must be real or in conjugate pairs).</param>
    /// <param name="zeroTolerance"></param>
    /// <returns>A dense real matrix.</returns>
    public static RealDenseMatrix GetRandomRealDenseMatrixFromEigenvalues(this Complex[] eigenvalues, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        int n = eigenvalues.Length;
        var D = RealMatrix.Build.Dense(n, n);
        bool[] processed = new bool[n];
        int idx = 0;

        // 1. Build the Real Schur block-diagonal matrix
        for (int i = 0; i < n; i++)
        {
            if (processed[i]) continue;

            // Purely real eigenvalue (allow for slight floating point noise)
            if (eigenvalues[i].Imaginary.IsNearZero(zeroTolerance))
            {
                D[idx, idx] = eigenvalues[i].Real;
                processed[i] = true;
                idx++;
            }
            // Complex eigenvalue (needs a 2x2 block and its conjugate pair)
            else
            {
                int conjIdx = -1;
                // Find the matching conjugate pair
                for (int j = i + 1; j < n; j++)
                {
                    if (!processed[j] &&
                        (eigenvalues[j].Real - eigenvalues[i].Real).IsNearZero(zeroTolerance) &&
                        (eigenvalues[j].Imaginary + eigenvalues[i].Imaginary).IsNearZero(zeroTolerance))
                    {
                        conjIdx = j;
                        break;
                    }
                }

                if (conjIdx == -1)
                    throw new ArgumentException($"Missing conjugate pair for {eigenvalues[i]}");

                double alpha = eigenvalues[i].Real;
                double beta = Math.Abs(eigenvalues[i].Imaginary);

                // Insert the 2x2 rotation block: 
                // [ alpha,  beta ]
                // [-beta,  alpha ]
                D[idx, idx] = alpha;
                D[idx, idx + 1] = beta;
                D[idx + 1, idx] = -beta;
                D[idx + 1, idx + 1] = alpha;

                processed[i] = true;
                processed[conjIdx] = true;
                idx += 2;
            }
        }

        // 2. Generate a random orthogonal matrix Q
        // We do this by generating a random standard normal matrix and taking its QR decomposition.
        var Q = GetRandomOrthogonalMatrix(n);

        // 3. Apply the similarity transformation: A = Q * D * Q^T
        // MathNet's BLAS handles this matrix multiplication extremely efficiently.
        return (RealDenseMatrix)(Q * D.TransposeAndMultiply(Q));
    }
    
    /// <summary>
    /// Generates a real random sparse square matrix with the specified exact eigenvalues.
    /// </summary>
    /// <param name="eigenvalues">An array of eigenvalues (must be real or in conjugate pairs).</param>
    /// <param name="targetNonZeros">The desired maximum number of non-zero terms.</param>
    /// <param name="zeroTolerance">Tolerance to cull floating-point dust and maintain true sparsity.</param>
    /// <returns>A Sparse Math.NET real matrix.</returns>
    public static RealSparseMatrix GetRandomRealSparseMatrixFromEigenvalues(this Complex[] eigenvalues, int targetNonZeros, double zeroTolerance = Float64Utils.DefaultTolerance)
    {
        if (eigenvalues == null) throw new ArgumentNullException(nameof(eigenvalues));
        
        int n = eigenvalues.Length;
        targetNonZeros = Math.Min(targetNonZeros, n * n); // Cap at maximum possible elements
        
        var composer = new SparseMatrixComposer(n, zeroTolerance);
        bool[] processed = new bool[n];
        int idx = 0;

        // 1. Build the Real Schur block-diagonal matrix (Highly Sparse)
        for (int i = 0; i < n; i++)
        {
            if (processed[i]) continue;

            if (Math.Abs(eigenvalues[i].Imaginary) <= zeroTolerance)
            {
                composer.Set(idx, idx, eigenvalues[i].Real);
                processed[i] = true;
                idx++;
            }
            else
            {
                int conjIdx = -1;
                for (int j = i + 1; j < n; j++)
                {
                    if (!processed[j] &&
                        Math.Abs(eigenvalues[j].Real - eigenvalues[i].Real) <= zeroTolerance &&
                        Math.Abs(eigenvalues[j].Imaginary + eigenvalues[i].Imaginary) <= zeroTolerance)
                    {
                        conjIdx = j;
                        break;
                    }
                }

                if (conjIdx == -1)
                    throw new ArgumentException($"Missing conjugate pair for {eigenvalues[i]}");

                double alpha = eigenvalues[i].Real;
                double beta = Math.Abs(eigenvalues[i].Imaginary);

                composer.Set(idx, idx, alpha);
                composer.Set(idx, idx + 1, beta);
                composer.Set(idx + 1, idx, -beta);
                composer.Set(idx + 1, idx + 1, alpha);

                processed[i] = true;
                processed[conjIdx] = true;
                idx += 2;
            }
        }

        // 2. Apply random Givens rotations to increase non-zeros until threshold is hit
        var rnd = new Random();
        int maxIterations = n * n * 10; // Failsafe limit
        int iterations = 0;
        int stallCount = 0;

        // Reusable collections to guarantee ZERO allocations during the hot loop
        var k_rows = new HashSet<int>();
        var k_cols = new HashSet<int>();
        var row_updates = new List<(int k, double ni, double nj)>();
        var col_updates = new List<(int k, double ni, double nj)>();

        while (composer.NonZeroCount < targetNonZeros && iterations < maxIterations)
        {
            int lastNNZ = composer.NonZeroCount;

            int i = rnd.Next(n);
            int j = rnd.Next(n);
            while (i == j) j = rnd.Next(n);
            
            if (i > j) (i, j) = (j, i); // Ensure i < j

            double theta = rnd.NextDouble() * 2.0 * Math.PI;
            ApplyGivensRotation(composer, i, j, theta, k_rows, k_cols, row_updates, col_updates);

            if (composer.NonZeroCount <= lastNNZ) 
            {
                stallCount++;
                if (stallCount > 150) break; // Break if structural sparsity limit reached
            } 
            else 
            {
                stallCount = 0;
            }

            iterations++;
        }

        // 3. Output to Math.NET native sparse format efficiently
        return composer.ToMathNetSparseMatrix();
        
        // Applies a Givens rotation to planes i and j: A = G * A * G^T
        static void ApplyGivensRotation(
            SparseMatrixComposer builder, int i, int j, double theta, 
            HashSet<int> k_rows, HashSet<int> k_cols, 
            List<(int k, double ni, double nj)> row_updates, 
            List<(int k, double ni, double nj)> col_updates)
        {
            double c = Math.Cos(theta);
            double s = Math.Sin(theta);

            // Pre-read 2x2 intersection block
            double a_ii = builder.Get(i, i), a_ij = builder.Get(i, j);
            double a_ji = builder.Get(j, i), a_jj = builder.Get(j, j);

            // Calculate new values for 2x2 intersection block
            double n_ii = c * c * a_ii - c * s * a_ji - c * s * a_ij + s * s * a_jj;
            double n_ij = c * s * a_ii - s * s * a_ji + c * c * a_ij - c * s * a_jj;
            double n_ji = c * s * a_ii + c * c * a_ji - s * s * a_ij - c * s * a_jj;
            double n_jj = s * s * a_ii + c * s * a_ji + c * s * a_ij + c * c * a_jj;

            // Collect distinct indices outside the 2x2 block
            k_rows.Clear();
            k_rows.UnionWith(builder.Rows[i].Keys);
            k_rows.UnionWith(builder.Rows[j].Keys);
            k_rows.Remove(i); k_rows.Remove(j);

            k_cols.Clear();
            k_cols.UnionWith(builder.Cols[i].Keys);
            k_cols.UnionWith(builder.Cols[j].Keys);
            k_cols.Remove(i); k_cols.Remove(j);

            // Pre-calculate updates to prevent modifying state while reading
            row_updates.Clear();
            foreach (int k in k_rows)
            {
                double a_ik = builder.Get(i, k);
                double a_jk = builder.Get(j, k);
                row_updates.Add((k, c * a_ik - s * a_jk, s * a_ik + c * a_jk));
            }

            col_updates.Clear();
            foreach (int k in k_cols)
            {
                double a_ki = builder.Get(k, i);
                double a_kj = builder.Get(k, j);
                col_updates.Add((k, c * a_ki - s * a_kj, s * a_ki + c * a_kj));
            }

            // Apply all modifications
            builder.Set(i, i, n_ii); builder.Set(i, j, n_ij);
            builder.Set(j, i, n_ji); builder.Set(j, j, n_jj);

            foreach (var u in row_updates)
            {
                builder.Set(i, u.k, u.ni);
                builder.Set(j, u.k, u.nj);
            }

            foreach (var u in col_updates)
            {
                builder.Set(u.k, i, u.ni);
                builder.Set(u.k, j, u.nj);
            }
        }
    }
    
    
    /// <summary>
    /// Dispatches to one of the structure-specific generators based on the requested algebraic property.
    /// </summary>
    public static (RealMatrix matrix, RealMatrix matrixExp) GetMatrixExpPair(this Random rand, MatrixStructureKind structure, int n)
    {
        return structure switch
        {
            MatrixStructureKind.Diagonal => rand.GetDiagonalMatrixExpPair(n),
            MatrixStructureKind.Symmetric => rand.GetSymmetricMatrixExpPair(n),
            MatrixStructureKind.SkewSymmetric => rand.GetSkewSymmetricMatrixExpPair(n),
            MatrixStructureKind.General => rand.GetGeneralMatrixExpPair(n),
            MatrixStructureKind.GeneralDefective => rand.GetGeneralDefectiveMatrixExpPair(n),
            _ => throw new ArgumentOutOfRangeException(nameof(structure), structure, null)
        };
    }

    /// <summary>
    /// B is diagonal, A = diag(exp(B_ii)).
    /// Exactness: The only floating-point error is the (≤ 1 ulp) rounding of Math.Exp.
    /// Uses strict MathNet Diagonal matrices to force O(n^2) exact scaling in subsequent operations.
    /// </summary>
    public static (RealMatrix matrix, RealMatrix matrixExp) GetDiagonalMatrixExpPair(this Random rand, int n, double min = -2.0, double max = 2.0)
    {
        ValidateDimension(n);
        var bDiag = new double[n];
        var aDiag = new double[n];

        for (int i = 0; i < n; i++)
        {
            double val = min + (rand.NextDouble() * (max - min));
            bDiag[i] = val;
            aDiag[i] = Math.Exp(val);
        }

        return (
            RealMatrix.Build.Diagonal(bDiag),
            RealMatrix.Build.Diagonal(aDiag)
        );
    }

    /// <summary>
    /// B = Q·D·Qᵀ symmetric with random eigenvalues in [min, max]; A = Q·exp(D)·Qᵀ.
    /// Exactness: A = exp(B) holds up to rounding of the similarity products (~1e-15).
    /// </summary>
    public static (RealMatrix matrix, RealMatrix matrixExp) GetSymmetricMatrixExpPair(this Random rand, int n, double min = -2.0, double max = 2.0)
    {
        var (dB, dA) = rand.GetDiagonalMatrixExpPair(n, min, max);
        var q = rand.GetHaarOrthogonalMatrix(n);

        // TransposeAndMultiply avoids allocating Q^T and executes Q * (D * Q^T)
        var matrix = q * dB.TransposeAndMultiply(q);
        var matrixExp = q * dA.TransposeAndMultiply(q);

        // Clean floating point drift to enforce perfect structural symmetry
        matrix.EnforceSymmetryInPlace();
        matrixExp.EnforceSymmetryInPlace();

        return (matrix, matrixExp);
    }

    /// <summary>
    /// B = Q·Σ·Qᵀ skew-symmetric; A = Q·exp(Σ)·Qᵀ is orthogonal.
    /// Exactness: exp is 1-Lipschitz on the skew-symmetric manifold, residual stays at rounding level (~1e-15).
    /// </summary>
    public static (RealMatrix matrix, RealMatrix matrixExp) GetSkewSymmetricMatrixExpPair(this Random rand, int n, double maxTheta = Math.PI)
    {
        ValidateDimension(n);
        var blockB = RealMatrix.Build.Dense(n, n, 0.0);
        var blockA = RealMatrix.Build.DenseIdentity(n);

        // Construct canonical 2x2 blocks for skew-symmetric matrices.
        // Odd dimensions implicitly leave the final diagonal element at 0 (for B) and 1 (for A).
        for (int i = 0; i < n - 1; i += 2)
        {
            double theta = (rand.NextDouble() * 2 - 1) * maxTheta;
            
            blockB[i, i + 1] = theta;
            blockB[i + 1, i] = -theta;

            double cosT = Math.Cos(theta);
            double sinT = Math.Sin(theta);
            
            blockA[i, i] = cosT;
            blockA[i, i + 1] = sinT;
            blockA[i + 1, i] = -sinT;
            blockA[i + 1, i + 1] = cosT;
        }

        var q = rand.GetHaarOrthogonalMatrix(n);
        
        var matrix = q * blockB.TransposeAndMultiply(q);
        var matrixExp = q * blockA.TransposeAndMultiply(q);

        // Wipe out similarity transform floating-point drift
        matrix.EnforceSkewSymmetryInPlace();
        matrixExp.EnforceOrthogonalityInPlace(2);

        return (matrix, matrixExp);
    }

    /// <summary>
    /// Generates a matrix B that is metric-skew-symmetric with respect to an arbitrary quadratic space 
    /// metric M = V * D * V^T, and its analytically exact exponential[cite: 3].
    /// 
    /// Exactness: Partitioning the generation into positive, negative, and zero metric signature subspaces 
    /// ensures the base skew-symmetric matrix S commutes with sign(D). The residual is purely floating point drift.
    /// </summary>
    public static (RealMatrix matrix, RealMatrix matrixExp) GetMetricSkewSymmetricMatrixExpPair(this Random rand, RealVector metricDiagonal, RealMatrix? V = null, double maxTheta = Math.PI)
    {
        int n = metricDiagonal.Count;
        ValidateDimension(n);

        var S = RealMatrix.Build.Dense(n, n, 0.0);
        var A = RealMatrix.Build.DenseIdentity(n);

        // 1. Group indices by metric sign to ensure the generator commutes with the signature
        var posIndices = new List<int>();
        var negIndices = new List<int>();
        var zeroIndices = new List<int>();

        for (int i = 0; i < n; i++)
        {
            if (metricDiagonal[i] > Float64Utils.DefaultTolerance) posIndices.Add(i);
            else if (metricDiagonal[i] < -Float64Utils.DefaultTolerance) negIndices.Add(i);
            else zeroIndices.Add(i);
        }

        FillBlock(posIndices);
        FillBlock(negIndices);
        FillBlock(zeroIndices);

        // 3. Scale by the absolute metric values to map the generator into the metric space
        var wValues = new double[n];
        var wInvValues = new double[n];

        for (int i = 0; i < n; i++)
        {
            double val = Math.Abs(metricDiagonal[i]);
            if (val > Float64Utils.DefaultTolerance)
            {
                wValues[i] = Math.Sqrt(val);
                wInvValues[i] = 1.0 / wValues[i];
            }
            else
            {
                wValues[i] = 1.0;
                wInvValues[i] = 1.0;
            }
        }

        var W = RealMatrix.Build.Diagonal(wValues);
        var WInv = RealMatrix.Build.Diagonal(wInvValues);

        var bTilde = WInv * S * W;
        var aTilde = WInv * A * W;

        // 4. Apply isometry V if a dense metric mapping is required
        if (V == null) return (bTilde, aTilde);
        
        if (V.IsSquareOrthogonal())
        {
            var matrix = V * bTilde.TransposeAndMultiply(V);
            var matrixExp = V * aTilde.TransposeAndMultiply(V);

            return (matrix, matrixExp);
        }
        else
        {
            var invV = V.Inverse();
            var matrix = V * bTilde * invV;
            var matrixExp = V * aTilde * invV;

            return (matrix, matrixExp);
        }

        // 2. Generate standard skew-symmetric blocks strictly isolated within each signature subspace
        void FillBlock(List<int> indices)
        {
            int m = indices.Count;
            if (m == 0) return;

            var (sBlock, aBlock) = rand.GetSkewSymmetricMatrixExpPair(m, maxTheta);
            for (int i = 0; i < m; i++)
            {
                for (int j = 0; j < m; j++)
                {
                    S[indices[i], indices[j]] = sBlock[i, j];
                    A[indices[i], indices[j]] = aBlock[i, j];
                }
            }
        }
    }
    
    /// <summary>
    /// General dense pair: B = Q·T·Qᵀ, A = Q·exp(T)·Qᵀ where T contains both 
    /// 1x1 real blocks and 2x2 complex-conjugate blocks.
    /// </summary>
    public static (RealMatrix matrix, RealMatrix matrixExp) GetGeneralMatrixExpPair(this Random rand, int n, double maxAbsRealPart = 1.5, double complexPairProbability = 0.3)
    {
        ValidateDimension(n);
        var T = RealMatrix.Build.Dense(n, n);
        var E = RealMatrix.Build.Dense(n, n);

        var i = 0;
        while (i < n)
        {
            if (i + 1 < n && rand.NextDouble() < complexPairProbability)
            {
                // Complex-conjugate pair a ± i·β with β = √(-b·c)
                var a = rand.NextUniform(-maxAbsRealPart, maxAbsRealPart);
                var b = rand.NextUniform(0.2, 2.0);
                var c = -rand.NextUniform(0.2, 2.0);

                T[i, i] = a;
                T[i, i + 1] = b;
                T[i + 1, i] = c;
                T[i + 1, i + 1] = a;

                var beta = Math.Sqrt(-b * c);
                var expA = Math.Exp(a);
                var cosBeta = Math.Cos(beta);
                var sinOverBeta = Math.Sin(beta) / beta;

                E[i, i] = expA * cosBeta;
                E[i, i + 1] = expA * sinOverBeta * b;
                E[i + 1, i] = expA * sinOverBeta * c;
                E[i + 1, i + 1] = expA * cosBeta;

                i += 2;
            }
            else
            {
                // Standard real eigenvalue
                var lambda = rand.NextUniform(-maxAbsRealPart, maxAbsRealPart);
                T[i, i] = lambda;
                E[i, i] = Math.Exp(lambda);
                i += 1;
            }
        }

        var q = rand.GetHaarOrthogonalMatrix(n);
        return (q * T.TransposeAndMultiply(q), q * E.TransposeAndMultiply(q));
    }

    /// <summary>
    /// General dense pair with defective (Jordan) eigenvalues. Coping with eigenvalue 
    /// differences that are exactly zero is the ultimate stress test for Parlett recurrences.
    /// </summary>
    public static (RealMatrix matrix, RealMatrix matrixExp) GetGeneralDefectiveMatrixExpPair(this Random rand, int n, double maxAbsEigenvalue = 1.0, int maxJordanSize = 3)
    {
        ValidateDimension(n);
        var groups = new List<int[]>();
        
        for (var start = 0; start < n; )
        {
            var size = Math.Min(1 + rand.Next(maxJordanSize), n - start);
            var indices = new int[size];
            for (var k = 0; k < size; k++) indices[k] = start + k;
            groups.Add(indices);
            start += size;
        }

        var groupCount = groups.Count;
        var binWidth = 2.0 * maxAbsEigenvalue / groupCount;

        var T = RealMatrix.Build.Dense(n, n);
        var E = RealMatrix.Build.Dense(n, n);

        for (var g = 0; g < groupCount; g++)
        {
            var indices = groups[g];
            var m = indices.Length;
            
            // Stratified eigenvalues to ensure separate Jordan blocks don't accidentally merge
            var lambda = -maxAbsEigenvalue + binWidth * (g + 0.5)
                       + rand.NextUniform(-0.25 * binWidth, 0.25 * binWidth);

            var N = RealMatrix.Build.Dense(m, m);
            for (var p = 0; p < m; p++)
            {
                T[indices[p], indices[p]] = lambda;
                for (var q = p + 1; q < m; q++)
                    N[p, q] = T[indices[p], indices[q]] = rand.NextUniform(-1.0, 1.0);
            }

            // Nilpotent Taylor expansion exp(N) = Σ (N^j / j!) which evaluates exactly in finite steps
            RealMatrix poly = RealMatrix.Build.DenseIdentity(m);
            RealMatrix term = RealMatrix.Build.DenseIdentity(m);
            for (var j = 1; j < m; j++)
            {
                term = term * N * (1.0 / j);
                poly = poly + term;
            }

            var expLambda = Math.Exp(lambda);
            for (var p = 0; p < m; p++)
                for (var q = 0; q < m; q++)
                    E[indices[p], indices[q]] = expLambda * poly[p, q];
        }

        {
            var q = rand.GetHaarOrthogonalMatrix(n);
            return (q * T.TransposeAndMultiply(q), q * E.TransposeAndMultiply(q));
        }
    }

    /// <summary>
    /// Generates a Haar-distributed random orthogonal matrix using QR factorization 
    /// of a Gaussian matrix, correcting column signs for a positive diagonal R.
    /// </summary>
    public static RealMatrix GetHaarOrthogonalMatrix(this Random rand, int n)
    {
        ValidateDimension(n);
        var G = RealMatrix.Build.Dense(n, n);
        
        for (var j = 0; j < n; j++)
            for (var i = 0; i < n; i++)
                G[i, j] = rand.NextGaussian();

        var qr = G.QR();
        var Q = qr.Q;
        var R = qr.R;

        // Sign correction enforces uniform (Haar) measure on O(n)
        for (var j = 0; j < n; j++)
        {
            if (R[j, j] >= 0.0) continue;
            
            for (var i = 0; i < n; i++)
                Q[i, j] = -Q[i, j];
        }

        return Q;
    }

    /// <summary>
    /// Independent reference sanity check for the generators: ‖exp(B) − A‖_F / ‖A‖_F.
    /// Evaluated via basic Scaling & Squaring.
    /// </summary>
    public static double RelativeExpResidual(RealMatrix B, RealMatrix A)
    {
        var expB = ExpByTaylorScalingAndSquaring(B);
        var denominator = Math.Max(A.FrobeniusNorm(), 1e-300);
        return (expB - A).FrobeniusNorm() / denominator;
        
        static RealMatrix ExpByTaylorScalingAndSquaring(RealMatrix M)
        {
            var n = M.RowCount;
            var norm = M.InfinityNorm();
            var s = norm > 0.5 ? (int)Math.Ceiling(Math.Log(norm / 0.5, 2.0)) : 0;
            var scaled = s > 0 ? M / Math.Pow(2.0, s) : M;

            RealMatrix result = RealMatrix.Build.DenseIdentity(n);
            RealMatrix term = RealMatrix.Build.DenseIdentity(n);

            for (var k = 1; k <= 50; k++)
            {
                term = term * scaled * (1.0 / k);
                result = result + term;
                if (term.FrobeniusNorm() < 1e-18) break;
            }

            for (var k = 0; k < s; k++) result = result * result;
            return result;
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ValidateDimension(int n)
    {
        if (n < 1) throw new ArgumentOutOfRangeException(nameof(n), "Dimension must be at least 1.");
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double NextUniform(this Random rand, double min, double max)
        => min + (max - min) * rand.NextDouble();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double NextGaussian(this Random rand)
    {
        double u;
        double s;
        do
        {
            u = 2.0 * rand.NextDouble() - 1.0;
            var v = 2.0 * rand.NextDouble() - 1.0;
            s = u * u + v * v;
        } while (s >= 1.0 || s <= 0.0);

        return u * Math.Sqrt(-2.0 * Math.Log(s) / s);
    }
}