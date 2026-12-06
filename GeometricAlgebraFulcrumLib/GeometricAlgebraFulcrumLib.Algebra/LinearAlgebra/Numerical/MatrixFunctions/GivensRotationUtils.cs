using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions
{
    /// <summary>
    /// Extension and utility methods for Givens rotations: zeroing an off-diagonal entry of a
    /// square matrix by a Jacobi similarity transform (in place and out of place), applying a
    /// sequence of rotations to a matrix from the left or right, and filtering trivial rotations.
    /// </summary>
    public static class GivensRotationUtils
    {
        /// <summary>
        /// Zeroes the off-diagonal entries (i, j) and (j, i) of a square matrix in place by the
        /// Jacobi similarity transform A ← Gᵀ·A·G, where G is the rotation in the (i, j) plane
        /// with G[i,i] = G[j,j] = cos θ, G[i,j] = −sin θ, G[j,i] = sin θ and θ chosen so the new
        /// A[i,j] vanishes: tan(2θ) = 2·A[i,j] / (A[i,i] − A[j,j]). The input is assumed
        /// symmetric, since (j, i) is zeroed by the same rotation only in that case.
        /// </summary>
        /// <param name="matrix">Square (symmetric) matrix to transform in place.</param>
        /// <param name="i">Row index of the entry to annihilate; must differ from j.</param>
        /// <param name="j">Column index of the entry to annihilate; must differ from i.</param>
        /// <exception cref="ArgumentException">Thrown when i = j or an index is negative or ≥ matrix.RowCount.</exception>
        public static void ZeroItemByRotation(this Matrix<double> matrix, int i, int j)
        {
            if (i == j) throw new ArgumentException("i and j must be different.");
            if (i < 0 || j < 0 || i >= matrix.RowCount || j >= matrix.RowCount)
                throw new ArgumentException("Index out of range.");

            // The diagonal entries and the off-diagonal entry determine the Jacobi angle θ.
            var aii = matrix[i, i];
            var ajj = matrix[j, j];
            var aij = matrix[i, j];

            // θ is chosen so that Gᵀ·A·G has a zero at position (i, j).
            var (c, s) = ComputeGivensRotationParameters();

            var n = matrix.RowCount;

            // temp is a snapshot of the original matrix; the column-mixing step below reads its
            // source values from temp so they are guaranteed to be the pre-rotation entries.
            var temp = new double[n, n];
            for (var p = 0; p < n; p++)
            for (var q = 0; q < n; q++)
                temp[p, q] = matrix[p, q];

            // Right multiplication A·G: only columns i and j change;
            // (a[k,i], a[k,j]) ← (c·a[k,i] + s·a[k,j], −s·a[k,i] + c·a[k,j]).
            for (var k = 0; k < n; k++)
            {
                var aki = temp[k, i];
                var akj = temp[k, j];
                matrix[k, i] = c * aki + s * akj;
                matrix[k, j] = -s * aki + c * akj;
            }

            // Left multiplication Gᵀ·(A·G) on the already column-updated matrix: only rows i and
            // j change; (a[i,k], a[j,k]) ← (c·a[i,k] + s·a[j,k], −s·a[i,k] + c·a[j,k]).
            for (var k = 0; k < n; k++)
            {
                var ik = matrix[i, k];
                var jk = matrix[j, k];
                matrix[i, k] = c * ik + s * jk;
                matrix[j, k] = -s * ik + c * jk;
            }

            // The rotation annihilates (i, j) by construction (and (j, i) for symmetric input);
            // the tiny rounding residuals are flushed to exact zero.
            matrix[i, j] = 0.0;
            matrix[j, i] = 0.0;

            return;

            /// <summary>
            /// Computes (cos θ, sin θ) of the Jacobi rotation that annihilates A[i,j]: the
            /// identity pair (1, 0) when |A[i,j]| is ~0; θ = π/4 when |A[i,i] − A[j,j]| is ~0;
            /// otherwise θ = 0.5·atan2(2·A[i,j], A[i,i] − A[j,j]).
            /// </summary>
            /// <returns>The pair (cos θ, sin θ).</returns>
            (double c, double s) ComputeGivensRotationParameters()
            {
                const double tolerance = 1e-25;

                // |A[i,j]| below the tolerance ⇒ already zero, no rotation needed.
                if (Math.Abs(aij) < tolerance)
                    return (1.0, 0.0);

                // tan(2θ) = 2·A[i,j] / (A[i,i] − A[j,j]); atan2 keeps θ well-defined when the
                // diagonal difference is ~0. Equal diagonals give θ = π/4.
                var diff = aii - ajj;
                var theta = (Math.Abs(diff) < tolerance)
                    ? Math.PI / 4
                    : 0.5 * Math.Atan2(2 * aij, diff);

                var cos = Math.Cos(theta);
                var sin = Math.Sin(theta);

                return (cos, sin);
            }
        }

        /// <summary>
        /// Out-of-place variant of <see cref="ZeroItemByRotation"/>: builds the sparse Jacobi
        /// rotation G in the (i, j) plane from the entries A[i,i], A[j,j], A[i,j] and returns the
        /// similarity product Gᵀ·A·G as a new matrix, leaving the input matrix unchanged.
        /// </summary>
        /// <param name="matrix">Square (symmetric) matrix to transform.</param>
        /// <param name="i">Row index of the entry to annihilate; must differ from j.</param>
        /// <param name="j">Column index of the entry to annihilate; must differ from i.</param>
        /// <param name="tolerance">Threshold below which |A[i,j]| and |A[i,i] − A[j,j]| are treated as zero.</param>
        /// <returns>The transformed matrix Gᵀ·A·G.</returns>
        /// <exception cref="ArgumentException">Thrown when i = j or an index is ≥ matrix.RowCount.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when an index is negative or out of range.</exception>
        public static Matrix<double> ZeroItemByRotationSlow(this Matrix<double> matrix, int i, int j, double tolerance = Float64Utils.DefaultTolerance)
        {
            var n = matrix.RowCount;

            var mii = matrix[i, i];
            var mjj = matrix[j, j];
            var mij = matrix[i, j];

            var matrixG = CreateGivensRotationSparseMatrix(n, i, j, mii, mjj, mij, tolerance);

            return matrixG.Transpose() * matrix * matrixG;

            /// <summary>
            /// Builds the sparse n×n Jacobi rotation G for the (i, j) plane: the identity except
            /// for G[i,i] = G[j,j] = cos θ, G[i,j] = −sin θ, G[j,i] = sin θ, with θ from the
            /// formula tan(2θ) = 2·aij / (aii − ajj).
            /// </summary>
            /// <param name="n">Dimension of the rotation matrix.</param>
            /// <param name="i">First plane index; must differ from j and be less than n.</param>
            /// <param name="j">Second plane index; must differ from i and be less than n.</param>
            /// <param name="aii">Diagonal entry A[i,i] used in the angle formula.</param>
            /// <param name="ajj">Diagonal entry A[j,j] used in the angle formula.</param>
            /// <param name="aij">Off-diagonal entry A[i,j] to annihilate.</param>
            /// <param name="tolerance">Threshold below which |aij| and |aii − ajj| are treated as zero.</param>
            /// <returns>The sparse rotation matrix G.</returns>
            /// <exception cref="ArgumentException">Thrown when i = j or an index is ≥ n.</exception>
            static SparseMatrix CreateGivensRotationSparseMatrix(int n, int i, int j, double aii, double ajj, double aij, double tolerance = 1e-25)
            {
                if (i == j)
                    throw new ArgumentException("Indices i and j must be different.");

                if (n <= Math.Max(i, j))
                    throw new ArgumentException("Indices out of range.");

                // Normalize the placement indices to i < j.
                var swap = i > j;
                if (swap)
                {
                    (i, j) = (j, i);
                }

                // θ = 0 when |aij| is below the tolerance; otherwise θ follows from
                // tan(2θ) = 2·aij / (aii − ajj), with θ = π/4 for equal diagonals.
                double theta;

                if (Math.Abs(aij) < tolerance)
                {
                    theta = 0.0;
                }
                else
                {
                    var diff = aii - ajj;
                    var ratio = (Math.Abs(diff) < tolerance)
                        ? Math.PI / 4
                        : 0.5 * Math.Atan2(2 * aij, diff);

                    theta = ratio;
                }

                // Identity with the 2×2 block [c −s; s c] placed at (i, j).
                var matrixG = SparseMatrix.CreateIdentity(n);

                var c = Math.Cos(theta);
                var s = Math.Sin(theta);

                matrixG.At(i, i, c);
                matrixG.At(i, j, -s);
                matrixG.At(j, i, s);
                matrixG.At(j, j, c);

                return matrixG;
            }
        }

        /// <summary>
        /// Applies each rotation of the sequence in enumeration order from the left, so the matrix
        /// ends up as Gₖ·…·G₁·A where G₁, …, Gₖ are the rotations in order.
        /// </summary>
        /// <param name="rotations">Sequence of rotations to apply.</param>
        /// <param name="matrix">Matrix to transform in place.</param>
        /// <exception cref="ArgumentNullException">Thrown when matrix is null.</exception>
        public static void ApplyLeft(this IEnumerable<GivensRotation> rotations, Matrix<double> matrix)
        {
            foreach (var rotation in rotations)
                rotation.ApplyLeft(matrix);
        }

        /// <summary>
        /// Applies each rotation of the sequence in enumeration order from the right, so the matrix
        /// ends up as A·G₁·…·Gₖ where G₁, …, Gₖ are the rotations in order.
        /// </summary>
        /// <param name="rotations">Sequence of rotations to apply.</param>
        /// <param name="matrix">Matrix to transform in place.</param>
        /// <exception cref="ArgumentNullException">Thrown when matrix is null.</exception>
        public static void ApplyRight(this IEnumerable<GivensRotation> rotations, Matrix<double> matrix)
        {
            foreach (var rotation in rotations)
                rotation.ApplyRight(matrix);
        }

        /// <summary>
        /// Filters a sequence of rotations, dropping those that are the identity within the default
        /// tolerance; the surviving rotations keep their original order.
        /// </summary>
        /// <param name="rotations">Input sequence of rotations.</param>
        /// <returns>The non-identity rotations in their original order.</returns>
        public static IReadOnlyList<GivensRotation> Optimize(this IEnumerable<GivensRotation> rotations)
        {
            var result = new List<GivensRotation>();
            var rotationList = rotations.ToList();

            // Keep only rotations with a non-trivial angle (cos θ ≉ 1 or sin θ ≉ 0).
            foreach (var rotation in rotationList)
            {
                if (!rotation.IsIdentity())
                    result.Add(rotation);
            }

            return result;
        }

    }
}
