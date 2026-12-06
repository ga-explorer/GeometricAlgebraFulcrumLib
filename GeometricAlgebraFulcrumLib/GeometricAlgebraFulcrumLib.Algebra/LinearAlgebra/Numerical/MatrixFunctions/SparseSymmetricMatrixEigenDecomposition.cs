
// =============================================================================================
// File 2: SparseSymmetricMatrixEigenDecomposition.cs
// =============================================================================================

using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using MathNet.Numerics.LinearAlgebra;
// ReSharper disable InconsistentNaming

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions;

using RealMatrix = Matrix<double>;
using RealDenseMatrix = MathNet.Numerics.LinearAlgebra.Double.DenseMatrix;

/// <summary>
/// Sparse eigenvalue decomposition for real symmetric matrices using a
/// Jacobi-like algorithm with Givens rotations.
///
/// For symmetric matrices, the Schur decomposition coincides with the
/// eigenvalue decomposition: A = Q · Λ · Qᵀ, where Λ is diagonal and Q is orthogonal.
///
/// Algorithm:
/// 1. Greedily select the largest off-diagonal element A[p,q].
/// 2. Compute the Jacobi rotation (c, s) that zeros A[p,q].
/// 3. Apply the similarity transform A' = Rᵀ · A · R.
/// 4. Accumulate rotations to form Q.
/// 5. Repeat until the off-diagonal norm is below tolerance.
///
/// Properties:
/// - Preserves symmetry exactly (orthogonal similarity transforms).
/// - Frobenius norm is preserved.
/// - Converges quadratically for well-separated eigenvalues.
/// - Eigenvalues are real; eigenvectors are orthonormal.
/// </summary>
public sealed class SparseSymmetricMatrixEigenDecomposition
{
    /// <summary>
    /// Options for sparse symmetric matrix eigenvalue decomposition.
    /// </summary>
    public sealed class Config
    {
        /// <summary>
        /// Base numerical tolerance. Scaled by the matrix norm internally.
        /// </summary>
        public double Tolerance { get; set; } = Float64Utils.DefaultTolerance;

        /// <summary>
        /// Maximum number of global sweeps.
        /// </summary>
        public int MaxSweeps { get; set; } = 100;

        /// <summary>
        /// Safety limit on the total number of Givens rotations.
        /// </summary>
        public int MaxRotations { get; set; } = 1_000_000;

        /// <summary>
        /// If > 0, only this many largest off-diagonal terms are processed per sweep.
        /// If 0, all off-diagonal terms are processed.
        /// </summary>
        public int MaxCandidatesPerSweep { get; set; } = 0;

        /// <summary>
        /// Minimum relative decrease in off-diagonal energy for a sweep to count as progress.
        /// </summary>
        public double MinRelativeImprovement { get; set; } = 1e-10;

        /// <summary>
        /// Number of stagnant sweeps before forcing a full re-scan.
        /// </summary>
        public int MaxStagnantSweeps { get; set; } = 5;

        /// <summary>
        /// Number of initial sweeps to use threshold-based skipping.
        /// </summary>
        public int ThresholdSweeps { get; set; } = 3;

        /// <summary>
        /// Threshold factor for the first few sweeps.
        /// </summary>
        public double ThresholdFactor { get; set; } = 0.2;

        /// <summary>
        /// Enables basic invariant validation.
        /// </summary>
        public bool Validate { get; set; } = true;

        /// <summary>
        /// If true, reconstructs the original matrix and compares against input.
        /// </summary>
        public bool ValidateRecovery { get; set; } = false;

        /// <summary>
        /// If true, failure throws. If false, failure returns a result with Success=false.
        /// </summary>
        public bool ThrowOnFailure { get; set; } = true;
    }

    /// <summary>
    /// Result of sparse symmetric matrix eigenvalue decomposition.
    /// </summary>
    public sealed class Result
    {
        public required bool Success { get; init; }

        public required int Dimension { get; init; }

        public required bool UsedFallback { get; init; }

        /// <summary>
        /// Original input matrix.
        /// </summary>
        public required SparseSymmetricMatrix Original { get; init; }

        /// <summary>
        /// Final diagonal matrix of eigenvalues in the transformed coordinate system.
        /// </summary>
        public required SparseSymmetricMatrix Diagonal { get; init; }

        /// <summary>
        /// Accumulated Givens rotations representing Q.
        /// The final transformed matrix is Qᵀ · A · Q = Λ.
        /// </summary>
        public required IReadOnlyList<GivensRotation> Rotations { get; init; }

        /// <summary>
        /// Sorted eigenvalue entries (by absolute value, descending).
        /// </summary>
        public required IReadOnlyList<(int Index, double Eigenvalue)> Eigenvalues { get; init; }

        public required double OffDiagonalError { get; init; }

        public required double NormPreservationError { get; init; }

        public required double RecoveryError { get; init; }

        public required string? Message { get; init; }


        /// <summary>
        /// Returns the trace (sum of eigenvalues).
        /// </summary>
        public double GetTrace()
        {
            var sum = 0.0;
            foreach (var (_, lambda) in Eigenvalues)
                sum += lambda;
            return sum;
        }

        /// <summary>
        /// Returns the determinant (product of eigenvalues).
        /// </summary>
        public double GetDeterminant()
        {
            return Eigenvalues.Select(v => v.Eigenvalue).GetProductViaLog();
        }

        /// <summary>
        /// Returns the rank (number of non-zero eigenvalues).
        /// </summary>
        public int GetRank(double tolerance = Float64Utils.DefaultTolerance)
        {
            var count = 0;
            foreach (var (_, lambda) in Eigenvalues)
                if (Math.Abs(lambda) > tolerance)
                    count++;
            return count;
        }

        /// <summary>
        /// Returns whether the matrix is positive definite (all eigenvalues > 0).
        /// </summary>
        public bool IsPositiveDefinite(double tolerance = Float64Utils.DefaultTolerance)
        {
            foreach (var (_, lambda) in Eigenvalues)
                if (lambda <= tolerance)
                    return false;
            return true;
        }

        /// <summary>
        /// Returns whether the matrix is positive semi-definite (all eigenvalues ≥ 0).
        /// </summary>
        public bool IsPositiveSemiDefinite(double tolerance = Float64Utils.DefaultTolerance)
        {
            foreach (var (_, lambda) in Eigenvalues)
                if (lambda < -tolerance)
                    return false;
            return true;
        }

        /// <summary>
        /// Computes the eigenvector for the eigenvalue at the given diagonal position.
        /// The eigenvector is the i-th column of Q.
        /// </summary>
        public double[] GetEigenvector(int index)
        {
            if (index < 0 || index >= Dimension)
                throw new ArgumentOutOfRangeException(nameof(index));

            var v = new double[Dimension];
            v[index] = 1.0;

            return ApplyInverseToVector(v);
        }

        /// <summary>
        /// Computes the full eigenvector matrix Q (columns are eigenvectors).
        /// </summary>
        public RealDenseMatrix GetEigenvectorMatrix()
        {
            var Q = new RealDenseMatrix(Dimension, Dimension);

            for (int i = 0; i < Dimension; i++)
            {
                var eigenvector = GetEigenvector(i);
                for (int j = 0; j < Dimension; j++)
                    Q[j, i] = eigenvector[j];
            }

            return Q;
        }

        /// <summary>
        /// Applies Qᵀ to a vector, converting coordinates from the original basis
        /// to the eigenvalue basis.
        /// </summary>
        public double[] ApplyForwardToVector(double[] vector)
        {
            if (vector.Length != Dimension)
                throw new ArgumentException("Vector dimension mismatch.");

            var v = (double[])vector.Clone();

            foreach (var r in Rotations)
            {
                var x = v[r.RowIndex];
                var y = v[r.ColIndex];

                v[r.RowIndex] = r.AngleCos * x - r.AngleSin * y;
                v[r.ColIndex] = r.AngleSin * x + r.AngleCos * y;
            }

            return v;
        }

        /// <summary>
        /// Applies Q to a vector, converting coordinates from the eigenvalue basis
        /// back to the original basis.
        /// </summary>
        public double[] ApplyInverseToVector(double[] vector)
        {
            if (vector.Length != Dimension)
                throw new ArgumentException("Vector dimension mismatch.");

            var v = (double[])vector.Clone();

            for (var i = Rotations.Count - 1; i >= 0; i--)
            {
                var r = Rotations[i];

                var x = v[r.RowIndex];
                var y = v[r.ColIndex];

                v[r.RowIndex] = r.AngleCos * x + r.AngleSin * y;
                v[r.ColIndex] = -r.AngleSin * x + r.AngleCos * y;
            }

            return v;
        }

        /// <summary>
        /// Reconstructs an approximation of the original matrix from a diagonal
        /// matrix expressed in the transformed basis.
        /// </summary>
        public SparseSymmetricMatrix ReconstructOriginal(SparseSymmetricMatrix transformedDiagonal)
        {
            var result = transformedDiagonal.Clone();

            for (var i = Rotations.Count - 1; i >= 0; i--)
            {
                var r = Rotations[i];
                result.ApplyPlaneRotation(r.RowIndex, r.ColIndex, r.AngleCos, -r.AngleSin);
            }

            return result;
        }

        /// <summary>
        /// Computes the Matrix Exponential f(A) = exp(A).
        /// In the eigenbasis, this is diag(exp(λ_i)).
        /// </summary>
        public RealDenseMatrix GetExp()
        {
            var matrix = new RealDenseMatrix(Dimension);

            foreach (var (index, lambda) in Eigenvalues)
            {
                matrix[index, index] = Math.Exp(lambda);
            }

            return ApplyRotations(matrix, Rotations);
        }

        /// <summary>
        /// Computes the Matrix Square f(A) = A².
        /// The result is symmetric positive semi-definite.
        /// </summary>
        public RealDenseMatrix GetSquare()
        {
            var matrix = new RealDenseMatrix(Dimension);

            foreach (var (index, lambda) in Eigenvalues)
            {
                var sq = lambda * lambda;
                matrix[index, index] = sq;
            }

            return ApplyRotations(matrix, Rotations);
        }

        /// <summary>
        /// Computes the negative square f(A) = -A².
        /// The result is symmetric negative semi-definite.
        /// </summary>
        public RealDenseMatrix GetNegativeSquare()
        {
            var matrix = new RealDenseMatrix(Dimension);

            foreach (var (index, lambda) in Eigenvalues)
            {
                var sq = -(lambda * lambda);
                matrix[index, index] = sq;
            }

            return ApplyRotations(matrix, Rotations);
        }

        /// <summary>
        /// Computes an arbitrary integer power f(A) = A^k.
        /// </summary>
        public RealDenseMatrix GetPower(int power)
        {
            if (power == 0)
                return RealDenseMatrix.CreateIdentity(Dimension);

            var matrix = new RealDenseMatrix(Dimension);

            foreach (var (index, lambda) in Eigenvalues)
            {
                matrix[index, index] = Math.Pow(lambda, power);
            }

            return ApplyRotations(matrix, Rotations);
        }

        /// <summary>
        /// Computes the Principal Square Root f(A) = A^(1/2).
        /// Real-valued only if the matrix is positive semi-definite.
        /// Throws if any eigenvalue is negative.
        /// </summary>
        public RealDenseMatrix GetSquareRoot()
        {
            var matrix = new RealDenseMatrix(Dimension);

            foreach (var (index, lambda) in Eigenvalues)
            {
                if (lambda < 0.0)
                    throw new InvalidOperationException(
                        $"Matrix is not positive semi-definite (eigenvalue {lambda} < 0). " +
                        "Real square root does not exist.");

                matrix[index, index] = Math.Sqrt(lambda);
            }

            return ApplyRotations(matrix, Rotations);
        }

        /// <summary>
        /// Computes the Matrix Inverse f(A) = A⁻¹.
        /// Throws if the matrix is singular (any eigenvalue is zero).
        /// </summary>
        public RealDenseMatrix GetInverse()
        {
            var matrix = new RealDenseMatrix(Dimension);

            foreach (var (index, lambda) in Eigenvalues)
            {
                if (Math.Abs(lambda) <= 0.0)
                    throw new InvalidOperationException(
                        "Matrix is singular and cannot be inverted.");

                matrix[index, index] = 1.0 / lambda;
            }

            return ApplyRotations(matrix, Rotations);
        }

        /// <summary>
        /// Computes the Moore-Penrose Pseudo-Inverse of the symmetric matrix.
        /// Zero eigenvalues are mapped to zero in the pseudo-inverse.
        /// </summary>
        public RealDenseMatrix GetPseudoInverse(double tolerance = Float64Utils.DefaultTolerance)
        {
            var matrix = new RealDenseMatrix(Dimension);

            foreach (var (index, lambda) in Eigenvalues)
            {
                if (Math.Abs(lambda) > tolerance)
                    matrix[index, index] = 1.0 / lambda;
            }

            return ApplyRotations(matrix, Rotations);
        }

        /// <summary>
        /// Computes the Cayley Transform C = (I - A)(I + A)⁻¹.
        /// For symmetric A, the result is also symmetric.
        /// Undefined if any eigenvalue equals -1.
        /// </summary>
        public RealDenseMatrix GetCayleyTransform()
        {
            var matrix = new RealDenseMatrix(Dimension);

            foreach (var (index, lambda) in Eigenvalues)
            {
                var denom = 1.0 + lambda;
                if (Math.Abs(denom) < 1e-15)
                    throw new InvalidOperationException(
                        "Cayley transform undefined: eigenvalue equals -1.");

                matrix[index, index] = (1.0 - lambda) / denom;
            }

            return ApplyRotations(matrix, Rotations);
        }

        /// <summary>
        /// Computes the Absolute Value of the matrix |A| = (Aᵀ · A)^(1/2) = (A²)^(1/2).
        /// For symmetric A, this replaces each eigenvalue with its absolute value.
        /// The result is symmetric positive semi-definite.
        /// </summary>
        public RealDenseMatrix GetAbsoluteValue()
        {
            var matrix = new RealDenseMatrix(Dimension);

            foreach (var (index, lambda) in Eigenvalues)
            {
                matrix[index, index] = Math.Abs(lambda);
            }

            return ApplyRotations(matrix, Rotations);
        }

        /// <summary>
        /// Computes the Matrix Logarithm f(A) = log(A).
        /// Real-valued only if the matrix is positive definite (all eigenvalues > 0).
        /// </summary>
        public RealDenseMatrix GetLog()
        {
            var matrix = new RealDenseMatrix(Dimension);

            foreach (var (index, lambda) in Eigenvalues)
            {
                if (lambda <= 0.0)
                    throw new InvalidOperationException(
                        $"Matrix is not positive definite (eigenvalue {lambda} ≤ 0). " +
                        "Real logarithm does not exist.");

                matrix[index, index] = Math.Log(lambda);
            }

            return ApplyRotations(matrix, Rotations);
        }

        /// <summary>
        /// Computes the Matrix Sine f(A) = sin(A).
        /// </summary>
        public RealDenseMatrix GetSin()
        {
            var matrix = new RealDenseMatrix(Dimension);

            foreach (var (index, lambda) in Eigenvalues)
            {
                matrix[index, index] = Math.Sin(lambda);
            }

            return ApplyRotations(matrix, Rotations);
        }

        /// <summary>
        /// Computes the Matrix Cosine f(A) = cos(A).
        /// </summary>
        public RealDenseMatrix GetCos()
        {
            var matrix = new RealDenseMatrix(Dimension);

            foreach (var (index, lambda) in Eigenvalues)
            {
                matrix[index, index] = Math.Cos(lambda);
            }

            return ApplyRotations(matrix, Rotations);
        }

        /// <summary>
        /// Computes the Hyperbolic Sine f(A) = sinh(A).
        /// </summary>
        public RealDenseMatrix GetSinh()
        {
            var matrix = new RealDenseMatrix(Dimension);

            foreach (var (index, lambda) in Eigenvalues)
            {
                matrix[index, index] = Math.Sinh(lambda);
            }

            return ApplyRotations(matrix, Rotations);
        }

        /// <summary>
        /// Computes the Hyperbolic Cosine f(A) = cosh(A).
        /// </summary>
        public RealDenseMatrix GetCosh()
        {
            var matrix = new RealDenseMatrix(Dimension);

            foreach (var (index, lambda) in Eigenvalues)
            {
                matrix[index, index] = Math.Cosh(lambda);
            }

            return ApplyRotations(matrix, Rotations);
        }

        /// <summary>
        /// Computes the Sign function f(A) = sign(A).
        /// Maps positive eigenvalues to +1, negative to -1, zero to 0.
        /// </summary>
        public RealDenseMatrix GetSign()
        {
            var matrix = new RealDenseMatrix(Dimension);

            foreach (var (index, lambda) in Eigenvalues)
            {
                matrix[index, index] = Math.Sign(lambda);
            }

            return ApplyRotations(matrix, Rotations);
        }

        /// <summary>
        /// Computes the Sigmoid function f(A) = 1 / (1 + exp(-A)).
        /// Applied element-wise on eigenvalues.
        /// </summary>
        public RealDenseMatrix GetSigmoid()
        {
            var matrix = new RealDenseMatrix(Dimension);

            foreach (var (index, lambda) in Eigenvalues)
            {
                matrix[index, index] = 1.0 / (1.0 + Math.Exp(-lambda));
            }

            return ApplyRotations(matrix, Rotations);
        }

        /// <summary>
        /// Computes f(A) = A / (1 + A²). A rational approximation useful in
        /// filtering and regularization.
        /// </summary>
        public RealDenseMatrix GetRationalFilter()
        {
            var matrix = new RealDenseMatrix(Dimension);

            foreach (var (index, lambda) in Eigenvalues)
            {
                matrix[index, index] = lambda / (1.0 + lambda * lambda);
            }

            return ApplyRotations(matrix, Rotations);
        }

        /// <summary>
        /// Applies the accumulated Givens rotations to transform the function evaluated
        /// on the diagonal eigenvalue basis back to the original coordinate space.
        /// M_original = Q · M_diagonal · Qᵀ
        /// </summary>
        private static RealDenseMatrix ApplyRotations(RealDenseMatrix matrix, IReadOnlyList<GivensRotation> rotations)
        {
            var result = (RealDenseMatrix)matrix.Clone();
            var n = result.RowCount;
            var values = result.Values;

            for (var i = rotations.Count - 1; i >= 0; i--)
            {
                var (rIdx, cIdx, c, s) = rotations[i];

                // 1. Left multiplication by Rᵢᵀ (Row updates)
                for (int j = 0; j < n; j++)
                {
                    int colOffset = j * n;
                    int idxP = colOffset + rIdx;
                    int idxQ = colOffset + cIdx;

                    double mp = values[idxP];
                    double mq = values[idxQ];

                    values[idxP] = c * mp + s * mq;
                    values[idxQ] = -s * mp + c * mq;
                }

                // 2. Right multiplication by Rᵢ (Column updates)
                int pColOffset = rIdx * n;
                int qColOffset = cIdx * n;
                for (int j = 0; j < n; j++)
                {
                    int idxP = pColOffset + j;
                    int idxQ = qColOffset + j;

                    double mp = values[idxP];
                    double mq = values[idxQ];

                    values[idxP] = c * mp + s * mq;
                    values[idxQ] = -s * mp + c * mq;
                }
            }

            return result;
        }
    }


    public int Dimensions { get; }

    public Config Options { get; }


    public SparseSymmetricMatrixEigenDecomposition(int vSpaceDimensions, Config? options = null)
    {
        if (vSpaceDimensions < 1)
            throw new ArgumentException("Vector space dimension must be at least 1.");

        Dimensions = vSpaceDimensions;
        Options = options ?? new Config();
    }


    public Result Decompose(RealMatrix matrix)
    {
        var input = SparseSymmetricMatrix.FromMatrix(matrix, Options.Tolerance);
        return Decompose(input);
    }

    public Result Decompose(RealMatrix matrix, Config options)
    {
        var input = SparseSymmetricMatrix.FromMatrix(matrix, options.Tolerance);
        return Decompose(input, options);
    }

    public Result Decompose(SparseSymmetricMatrix input)
    {
        return Decompose(input, Options);
    }

    /// <summary>
    /// Core decomposition method using the classical Jacobi eigenvalue algorithm
    /// adapted for sparse symmetric matrices.
    ///
    /// Algorithm:
    /// 1. Greedily select the largest off-diagonal elements.
    /// 2. For each selected element A[p,q], compute the Jacobi rotation
    ///    (c, s) that zeros it:
    ///      τ = (A[q,q] - A[p,p]) / (2·A[p,q])
    ///      t = sign(τ) / (|τ| + √(τ² + 1))
    ///      c = 1 / √(1 + t²)
    ///      s = t · c
    /// 3. Apply the similarity transform A' = Rᵀ · A · R.
    /// 4. Record the rotation.
    /// 5. Repeat until the off-diagonal norm is below tolerance.
    ///
    /// Properties:
    /// - Preserves symmetry exactly.
    /// - Frobenius norm is preserved.
    /// - Eigenvalues are real; eigenvectors are orthonormal columns of Q.
    /// - Converges quadratically for well-separated eigenvalues.
    /// </summary>
    public Result Decompose(SparseSymmetricMatrix input, Config options)
    {
        if (input.Dimension != Dimensions)
            throw new ArgumentException("Matrix dimension does not match framework dimension.");

        var work = input.Clone();

        var initialNormSq = work.FrobeniusNormSquared();
        var normScale = Math.Max(1.0, Math.Sqrt(initialNormSq));
        var effectiveTolerance = options.Tolerance * normScale;
        var pruneTolerance = effectiveTolerance * 1e-3;

        work.RemoveSmallTerms(pruneTolerance);

        // Handle zero or diagonal matrix
        if (work.IsDiagonal(pruneTolerance))
            return CreateDiagonalResult(input, work, options);

        var rotations = new List<GivensRotation>();

        var success = TryRunJacobiIterations(
            work, rotations, options, effectiveTolerance, pruneTolerance,
            out var finalOffSq, out var message);

        // Extract eigenvalues from the diagonal
        var diagonal = new SparseSymmetricMatrix(Dimensions);
        var eigenvalues = new List<(int Index, double Eigenvalue)>();

        for (int i = 0; i < Dimensions; i++)
        {
            var lambda = work.GetDiagonal(i);

            if (Math.Abs(lambda) > pruneTolerance)
                diagonal.Set(i, i, lambda);

            eigenvalues.Add((i, lambda));
        }

        diagonal.RemoveSmallTerms(pruneTolerance);

        // Sort by absolute value descending
        eigenvalues.Sort((a, b) => Math.Abs(b.Eigenvalue).CompareTo(Math.Abs(a.Eigenvalue)));

        // Validation metrics
        var finalNormSq = work.FrobeniusNormSquared();

        var normPreservationError = Math.Abs(
            Math.Sqrt(Math.Max(0.0, finalNormSq)) -
            Math.Sqrt(Math.Max(0.0, initialNormSq))
        );

        var recoveryError = double.NaN;

        if (options.ValidateRecovery)
        {
            var recovered = diagonal.Clone();

            for (var i = rotations.Count - 1; i >= 0; i--)
            {
                var r = rotations[i];
                recovered.ApplyPlaneRotation(r.RowIndex, r.ColIndex, r.AngleCos, -r.AngleSin);
            }

            recoveryError = Math.Sqrt(recovered.DifferenceNormSquared(input));
        }

        if (options.Validate)
        {
            var validationTolerance = Math.Max(
                50.0 * effectiveTolerance,
                Float64Utils.DefaultTolerance
            );

            if (normPreservationError > validationTolerance)
            {
                success = false;
                message = $"Norm preservation failed: {normPreservationError:E3}.";
            }

            if (options.ValidateRecovery && recoveryError > validationTolerance)
            {
                success = false;
                message = $"Recovery validation failed: {recoveryError:E3}.";
            }
        }

        var result = new Result
        {
            Success = success,
            UsedFallback = false,
            Dimension = Dimensions,
            Original = input,
            Diagonal = diagonal,
            Rotations = rotations,
            Eigenvalues = eigenvalues,
            OffDiagonalError = Math.Sqrt(finalOffSq),
            NormPreservationError = normPreservationError,
            RecoveryError = recoveryError,
            Message = message
        };

        // Dense fallback (safety net)
        if (!success)
        {
            var denseInput = input.ToDenseMatrix();
            var evd = denseInput.Evd();

            if (evd != null)
            {
                diagonal = new SparseSymmetricMatrix(Dimensions);
                eigenvalues = [];

                var Q = evd.EigenVectors as RealDenseMatrix ?? RealDenseMatrix.OfMatrix(evd.EigenVectors);
                var (fallbackRotations, signatureD) = FactorizeOrthogonalMatrix(Q);
                rotations = fallbackRotations;

                for (int i = 0; i < Dimensions; i++)
                {
                    var lambda = evd.EigenValues[i].Real;

                    // Apply signature correction
                    lambda *= signatureD[i] * signatureD[i];

                    if (Math.Abs(lambda) > options.Tolerance)
                        diagonal.Set(i, i, lambda);

                    eigenvalues.Add((i, lambda));
                }

                diagonal.RemoveSmallTerms(options.Tolerance * 0.1);
                eigenvalues.Sort((a, b) => Math.Abs(b.Eigenvalue).CompareTo(Math.Abs(a.Eigenvalue)));

                finalOffSq = OffDiagonalSquared(diagonal);
                normPreservationError = Math.Abs(
                    Math.Sqrt(Math.Max(0.0, diagonal.FrobeniusNormSquared())) -
                    Math.Sqrt(Math.Max(0.0, initialNormSq))
                );

                recoveryError = double.NaN;
                if (options.ValidateRecovery)
                {
                    var reconstructed = Q * diagonal.ToDenseMatrix() * Q.Transpose();
                    recoveryError = (reconstructed - denseInput).FrobeniusNorm();
                }

                return new Result
                {
                    Success = true,
                    UsedFallback = true,
                    Dimension = Dimensions,
                    Original = input,
                    Diagonal = diagonal,
                    Rotations = rotations,
                    Eigenvalues = eigenvalues,
                    OffDiagonalError = Math.Sqrt(finalOffSq),
                    NormPreservationError = normPreservationError,
                    RecoveryError = recoveryError,
                    Message = "Computed via dense EVD fallback."
                };
            }

            if (options.ThrowOnFailure)
            {
                throw new InvalidOperationException(
                    message ?? "Sparse symmetric matrix eigenvalue decomposition failed."
                );
            }
        }

        return result;
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double Hypot(double a, double b)
    {
        a = Math.Abs(a);
        b = Math.Abs(b);
        if (a > b)
        {
            var t = b / a;
            return a * Math.Sqrt(1.0 + t * t);
        }
        if (b > 0.0)
        {
            var t = a / b;
            return b * Math.Sqrt(1.0 + t * t);
        }
        return 0.0;
    }

    /// <summary>
    /// Runs the main Jacobi iteration loop to reduce off-diagonal energy.
    /// </summary>
    private bool TryRunJacobiIterations(
        SparseSymmetricMatrix work,
        List<GivensRotation> rotations,
        Config options,
        double effectiveTolerance,
        double pruneTolerance,
        out double finalOffSq,
        out string? message)
    {
        message = null;
        var success = false;
        var targetOffSq = effectiveTolerance * effectiveTolerance;
        var stagnation = 0;
        var prevOffSq = double.MaxValue;

        for (var sweep = 0; sweep < options.MaxSweeps; sweep++)
        {
            if (rotations.Count >= options.MaxRotations)
            {
                message = "Maximum number of rotations exceeded.";
                break;
            }

            var offBefore = OffDiagonalSquared(work);

            if (offBefore <= targetOffSq)
            {
                success = true;
                break;
            }

            // Threshold strategy for early sweeps
            double threshold = 0.0;
            if (sweep < options.ThresholdSweeps)
            {
                var nPairs = (double)Dimensions * (Dimensions - 1) / 2.0;
                threshold = options.ThresholdFactor * Math.Sqrt(offBefore) / Math.Max(1.0, nPairs);
            }

            var sweepThreshold = Math.Max(pruneTolerance, threshold);
            var candidates = GetCandidates(work, sweepThreshold, options.MaxCandidatesPerSweep);

            foreach (var (p, q, apq) in candidates)
            {
                if (rotations.Count >= options.MaxRotations)
                    break;

                if (p == q)
                    continue;

                if (Math.Abs(apq) <= sweepThreshold)
                    continue;

                // Compute Jacobi rotation to zero A[p,q]
                var app = work.GetDiagonal(p);
                var aqq = work.GetDiagonal(q);

                // τ = (A[q,q] - A[p,p]) / (2·A[p,q])
                var tau = (aqq - app) / (2.0 * apq);

                double t;
                if (Math.Abs(tau) > 1e15)
                {
                    // Very small angle approximation
                    t = 1.0 / (2.0 * tau);
                }
                else
                {
                    // Stable formula: t = sign(τ) / (|τ| + √(τ² + 1))
                    var absTau = Math.Abs(tau);
                    var sign = tau >= 0.0 ? 1.0 : -1.0;
                    t = sign / (absTau + Math.Sqrt(absTau * absTau + 1.0));
                }

                var c = 1.0 / Math.Sqrt(t * t + 1.0);
                var s = t * c;

                // Apply rotation: A' = Rᵀ · A · R
                // ApplyPlaneRotation applies R · A · Rᵀ, so we pass (c, -s) for Rᵀ
                // Actually: our ApplyPlaneRotation applies R·A·Rᵀ where R=[c,-s;s,c].
                // The Jacobi rotation uses R^T·A·R, so we need (c, s) → (c, -s) swap.
                // Wait: R^T = [c, s; -s, c], and ApplyPlaneRotation with (c, s) applies
                // the transformation with R = [c, -s; s, c].
                //
                // The similarity A' = R^T · A · R corresponds to applying R^T on the left
                // and R on the right. In our ApplyPlaneRotation, the row update is
                // A'[p,k] = c·A[p,k] - s·A[q,k], which is R·A (not R^T·A).
                //
                // So ApplyPlaneRotation(p, q, c, s) computes R·A·R^T.
                // For the Jacobi method, we want R^T·A·R.
                // R^T·A·R = (R^T)·A·(R^T)^T, so applying ApplyPlaneRotation with
                // the rotation R^T = [c, s; -s, c] means passing (c, s) with s negated:
                // ApplyPlaneRotation(p, q, c, -s) applies R^T·A·R.
                //
                // But actually: let's verify. The Jacobi formulas give:
                // A'[p,k] = c·A[p,k] + s·A[q,k]  (for R^T·A)
                // A'[q,k] = -s·A[p,k] + c·A[q,k]
                //
                // ApplyPlaneRotation(p, q, c, s) gives:
                // A'[p,k] = c·A[p,k] - s·A[q,k]
                // A'[q,k] = s·A[p,k] + c·A[q,k]
                //
                // So to get R^T·A·R, we need ApplyPlaneRotation(p, q, c, -s):
                // A'[p,k] = c·A[p,k] - (-s)·A[q,k] = c·A[p,k] + s·A[q,k] ✓
                // A'[q,k] = (-s)·A[p,k] + c·A[q,k] = -s·A[p,k] + c·A[q,k] ✓

                ApplyRotation(work, rotations, p, q, c, -s);
            }

            work.RemoveSmallTerms(pruneTolerance);
            var offAfter = OffDiagonalSquared(work);

            if (offAfter <= targetOffSq)
            {
                success = true;
                break;
            }

            if (offAfter < prevOffSq * (1.0 - options.MinRelativeImprovement))
            {
                stagnation = 0;
            }
            else
            {
                stagnation++;
                if (stagnation >= options.MaxStagnantSweeps)
                {
                    // Force full re-scan by clearing threshold
                    stagnation = 0;
                }
            }

            prevOffSq = offAfter;
        }

        finalOffSq = OffDiagonalSquared(work);

        if (!success && finalOffSq <= targetOffSq)
            success = true;

        return success;
    }

    /// <summary>
    /// Applies a Givens rotation and records it.
    /// Ensures the stored rotation always has rowIndex &lt; colIndex.
    /// </summary>
    private static void ApplyRotation(
        SparseSymmetricMatrix work,
        List<GivensRotation> rotations,
        int i, int j,
        double c, double s)
    {
        if (i <= j)
        {
            work.ApplyPlaneRotation(i, j, c, s);
            rotations.Add(new GivensRotation(i, j, c, s));
        }
        else
        {
            work.ApplyPlaneRotation(j, i, c, -s);
            rotations.Add(new GivensRotation(j, i, c, -s));
        }
    }

    /// <summary>
    /// Decomposes a dense orthogonal matrix Q into Givens rotations and a
    /// residual diagonal signature.
    /// </summary>
    private static (List<GivensRotation> Rotations, double[] DiagonalSignature)
        FactorizeOrthogonalMatrix(RealMatrix QMatrix)
    {
        var n = QMatrix.RowCount;
        var denseQ = QMatrix as RealDenseMatrix ?? RealDenseMatrix.OfMatrix(QMatrix);
        var qValues = ((RealDenseMatrix)denseQ.Clone()).Values;
        var rotations = new List<GivensRotation>(n * (n - 1) / 2);

        for (var j = 0; j < n - 1; j++)
        {
            for (var i = n - 1; i > j; i--)
            {
                var a = qValues[j * n + (i - 1)];
                var b = qValues[j * n + i];

                if (Math.Abs(b) <= 1e-15)
                    continue;

                var r = Hypot(a, b);
                var c = a / r;
                var s = -b / r;

                for (var k = j; k < n; k++)
                {
                    int colOffset = k * n;
                    int idx1 = colOffset + (i - 1);
                    int idx2 = colOffset + i;

                    var q1 = qValues[idx1];
                    var q2 = qValues[idx2];

                    qValues[idx1] = c * q1 - s * q2;
                    qValues[idx2] = s * q1 + c * q2;
                }

                rotations.Add(new GivensRotation(i - 1, i, c, s));
            }
        }

        var signature = new double[n];
        for (var i = 0; i < n; i++)
        {
            signature[i] = qValues[i * n + i] < 0 ? -1.0 : 1.0;
        }

        return (rotations, signature);
    }

    private Result CreateDiagonalResult(
        SparseSymmetricMatrix input,
        SparseSymmetricMatrix diagonal,
        Config options)
    {
        var eigenvalues = new List<(int Index, double Eigenvalue)>();

        for (int i = 0; i < Dimensions; i++)
        {
            var lambda = diagonal.GetDiagonal(i);
            eigenvalues.Add(
                Math.Abs(lambda) > options.Tolerance 
                    ? (i, lambda) 
                    : (i, 0.0)
            );
        }

        eigenvalues.Sort((a, b) => Math.Abs(b.Eigenvalue).CompareTo(Math.Abs(a.Eigenvalue)));

        var initialNormSq = input.FrobeniusNormSquared();
        var finalNormSq = diagonal.FrobeniusNormSquared();

        var normPreservationError = Math.Abs(
            Math.Sqrt(Math.Max(0.0, finalNormSq)) -
            Math.Sqrt(Math.Max(0.0, initialNormSq))
        );

        return new Result
        {
            Success = true,
            UsedFallback = false,
            Dimension = Dimensions,
            Original = input,
            Diagonal = diagonal.Clone(),
            Rotations = [],
            Eigenvalues = eigenvalues,
            OffDiagonalError = 0.0,
            NormPreservationError = normPreservationError,
            RecoveryError = options.ValidateRecovery ? 0.0 : double.NaN,
            Message = "Input matrix is already diagonal."
        };
    }

    /// <summary>
    /// Computes the total squared magnitude of all off-diagonal elements.
    /// </summary>
    private static double OffDiagonalSquared(SparseSymmetricMatrix matrix)
    {
        var sum = 0.0;

        foreach (var (i, j, value) in matrix.EnumerateIndexed())
        {
            if (i != j)
                sum += value * value;
        }

        // Each off-diagonal (i,j) with i<j appears once in storage but contributes
        // twice to the Frobenius norm (once as (i,j) and once as (j,i))
        return 2.0 * sum;
    }

    /// <summary>
    /// Collects off-diagonal candidates sorted by magnitude in descending order.
    /// Optionally limits to maxCount candidates.
    /// </summary>
    private static List<(int I, int J, double Value)> GetCandidates(
        SparseSymmetricMatrix matrix,
        double threshold,
        int maxCount)
    {
        if (maxCount <= 0)
        {
            var allCandidates = new List<(int I, int J, double Value)>();

            foreach (var (i, j, value) in matrix.EnumerateOffDiagonal())
            {
                if (Math.Abs(value) > threshold)
                    allCandidates.Add((i, j, value));
            }

            allCandidates.Sort((a, b) => Math.Abs(b.Value).CompareTo(Math.Abs(a.Value)));
            return allCandidates;
        }

        var pq = new PriorityQueue<(int I, int J, double Value), double>(maxCount);

        foreach (var (i, j, value) in matrix.EnumerateOffDiagonal())
        {
            var absVal = Math.Abs(value);
            if (absVal <= threshold)
                continue;

            if (pq.Count < maxCount)
            {
                pq.Enqueue((i, j, value), absVal);
            }
            else if (pq.TryPeek(out _, out double minPriority) && absVal > minPriority)
            {
                pq.Dequeue();
                pq.Enqueue((i, j, value), absVal);
            }
        }

        var candidates = new List<(int I, int J, double Value)>(pq.Count);
        while (pq.Count > 0)
        {
            candidates.Add(pq.Dequeue());
        }

        candidates.Reverse();

        return candidates;
    }
}