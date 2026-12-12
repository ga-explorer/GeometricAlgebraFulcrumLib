using GeometricAlgebraFulcrumLib.Algebra.ComplexAlgebra;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.LinearMaps.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.LinearMaps.Space3D.Reflection;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.LinearMaps.Space3D.Rotation;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.LinearMaps.Space3D.Scaling;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.LinearMaps.Space4D.Reflection;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.LinearMaps.Space4D.Rotation;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.LinearMaps.Space4D.Scaling;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.LinearMaps.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.LinearMaps.SpaceND.Composers;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.LinearMaps.SpaceND.Reflection;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.LinearMaps.SpaceND.Scaling;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.SubSpaces.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.SubSpaces.Space4D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.SubSpaces.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space4D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.IndexSets;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using MathNet.Numerics.LinearAlgebra;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using MathNet.Numerics.LinearAlgebra.Factorization;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical
{
    using ComplexMatrix = Matrix<Complex>;
    using ComplexVector = MathNet.Numerics.LinearAlgebra.Vector<Complex>;
    using RealDenseMatrix = MathNet.Numerics.LinearAlgebra.Double.DenseMatrix;
    using RealDenseVector = MathNet.Numerics.LinearAlgebra.Double.DenseVector;
    using RealMatrix = Matrix<double>;
    using RealSparseMatrix = MathNet.Numerics.LinearAlgebra.Double.SparseMatrix;
    using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

    /// <summary>
    /// Static utilities for numerical linear algebra over Math.NET Numerics real/complex matrices and
    /// vectors, bridged to the library's geometric-algebra types: vector and matrix norms and inner
    /// products (Euclidean, diagonal-metric, full-metric and degenerate Witt metrics), matrix–vector
    /// products into GA vector types, eigendecomposition helpers and eigen-subspace decompositions of
    /// linear maps into GA sequences of rotations, reflections and directional scalings, conformal
    /// point embedding, exact hypersphere fitting through points, condition numbers, the principal
    /// matrix logarithm and square root, null-space bases, binary matrix powers, symmetric
    /// pseudo-inverses, Sylvester inertia transforms, and principal angles between subspaces.
    /// </summary>
    public static class NumericalLinearAlgebraUtils
    {
        /// <summary>
        /// Computes the Euclidean 2-norm ‖x‖₂ = √(∑ᵢ xᵢ²) over all elements of the sequence.
        /// </summary>
        /// <param name="vector">The vector components.</param>
        /// <returns>The norm ‖x‖₂.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double L2Norm(this IEnumerable<double> vector)
        {
            return vector.Sum(s => s * s).Sqrt();
        }

        /// <summary>
        /// Computes the Euclidean 2-norm ‖x‖₂ = √(∑ᵢ xᵢ²) over the stored (non-zero) values of a
        /// dictionary-encoded sparse vector.
        /// </summary>
        /// <param name="vector">The sparse vector's stored components.</param>
        /// <returns>The norm ‖x‖₂.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double L2Norm(this IReadOnlyDictionary<int, double> vector)
        {
            return vector.Values.Sum(s => s * s).Sqrt();
        }

        /// <summary>
        /// Computes the squared Euclidean 2-norm ‖x‖²₂ = ∑ᵢ xᵢ² over all elements of the sequence.
        /// </summary>
        /// <param name="vector">The vector components.</param>
        /// <returns>The squared norm ‖x‖²₂.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double L2NormSquared(this IEnumerable<double> vector)
        {
            return vector.Sum(s => s * s);
        }

        /// <summary>
        /// Computes the squared Euclidean 2-norm ‖x‖²₂ = ∑ᵢ xᵢ² over the stored (non-zero) values of
        /// a dictionary-encoded sparse vector.
        /// </summary>
        /// <param name="vector">The sparse vector's stored components.</param>
        /// <returns>The squared norm ‖x‖²₂.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double L2NormSquared(this IReadOnlyDictionary<int, double> vector)
        {
            return vector.Values.Sum(s => s * s);
        }

        /// <summary>
        /// Computes the squared Euclidean 2-norm ‖u‖²₂ = ∑ᵢ uᵢ² over the non-zero stored entries of
        /// the vector, in O(nnz).
        /// </summary>
        /// <param name="u">The vector.</param>
        /// <returns>The squared norm ‖u‖²₂.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double L2NormSquared(this RealVector u)
        {
            return u.Storage.EnumerateNonZero().Sum(s => s * s);
        }

        /// <summary>
        /// Computes the square of the spectral norm, ‖A‖²₂ = σ₁² with σ₁ the largest singular value,
        /// via the Math.NET L2Norm; note that this is generally different from the Frobenius norm.
        /// </summary>
        /// <param name="matrix">The matrix A.</param>
        /// <returns>The squared spectral norm σ₁².</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double L2NormSquared(this RealMatrix matrix)
        {
            return matrix.L2Norm().Square();
        }

        /// <summary>
        /// Computes the squared Frobenius norm ‖A‖²_F = ∑ᵢⱼ aᵢⱼ² over the non-zero stored entries of
        /// the matrix, in O(nnz).
        /// </summary>
        /// <param name="matrix">The matrix A.</param>
        /// <returns>The squared Frobenius norm ‖A‖²_F.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double FrobeniusNormSquared(this RealMatrix matrix)
        {
            return matrix.Storage.EnumerateNonZero().Sum(s => s * s);
        }


        /// <summary>
        /// Finds the position (row i, column j), with the row index strictly above the column index,
        /// of the largest-magnitude entry |aᵢⱼ| among the non-zero entries of the strict upper
        /// triangle of the matrix. Returns the pair (−1, −1) when the strict upper triangle contains
        /// no non-zero entries.
        /// </summary>
        /// <param name="matrix">The matrix A.</param>
        /// <returns>The pair (i, j) of the maximal strict-upper-triangle entry, or (−1, −1) if none.</returns>
        public static Pair<int> GetMaxMagnitudeItemPosition(this RealMatrix matrix)
        {
            var maxItemMag = double.NegativeInfinity;
            var maxItemRowIndex = -1;
            var maxItemColIndex = -1;
            
            // scan only the non-zero entries of the strict upper triangle (row index above column index)
            foreach (var (i, j, item) in matrix.Storage.EnumerateNonZeroIndexed())
            {
                if (i >= j) continue;

                var itemMag = Math.Abs(item);
                if (maxItemMag >= itemMag) continue;

                maxItemMag = itemMag;
                maxItemRowIndex = i;
                maxItemColIndex = j;
            }

            return new Pair<int>(maxItemRowIndex, maxItemColIndex);
        }

        
        /// <summary>
        /// Computes the Euclidean norm of a single matrix row: ‖A[i, ·]‖₂ = √(∑ⱼ aᵢⱼ²), in O(n).
        /// </summary>
        /// <param name="matrix">The matrix A.</param>
        /// <param name="rowIndex">The row index i.</param>
        /// <returns>The row norm ‖A[i, ·]‖₂.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double RowL2Norm(this RealMatrix matrix, int rowIndex)
        {
            var norm2 = 0d;

            for (var j = 0; j < matrix.ColumnCount; j++)
                norm2 += matrix[rowIndex, j].Square();

            return Math.Sqrt(norm2);
        }

        /// <summary>
        /// Computes the Euclidean norm of a single matrix column: ‖A[·, j]‖₂ = √(∑ᵢ aᵢⱼ²), in O(n).
        /// </summary>
        /// <param name="matrix">The matrix A.</param>
        /// <param name="colIndex">The column index j.</param>
        /// <returns>The column norm ‖A[·, j]‖₂.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double ColumnL2Norm(this RealMatrix matrix, int colIndex)
        {
            var norm2 = 0d;

            for (var i = 0; i < matrix.RowCount; i++)
                norm2 += matrix[i, colIndex].Square();

            return Math.Sqrt(norm2);
        }


        /// <summary>
        /// Computes the dot product of two matrix rows: ∑ⱼ A[i₁, j]·A[i₂, j], in O(n).
        /// </summary>
        /// <param name="matrix">The matrix A.</param>
        /// <param name="rowIndex1">The first row index i₁.</param>
        /// <param name="rowIndex2">The second row index i₂.</param>
        /// <returns>The dot product of the two rows.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double RowDotProduct(this RealMatrix matrix, int rowIndex1, int rowIndex2)
        {
            var dot = 0d;

            for (var j = 0; j < matrix.ColumnCount; j++)
                dot += matrix[rowIndex1, j] * matrix[rowIndex2, j];

            return dot;
        }

        /// <summary>
        /// Computes the dot product of two matrix columns: ∑ᵢ A[i, j₁]·A[i, j₂], in O(n).
        /// </summary>
        /// <param name="matrix">The matrix A.</param>
        /// <param name="colIndex1">The first column index j₁.</param>
        /// <param name="colIndex2">The second column index j₂.</param>
        /// <returns>The dot product of the two columns.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double ColumnDotProduct(this RealMatrix matrix, int colIndex1, int colIndex2)
        {
            var dot = 0d;

            for (var i = 0; i < matrix.RowCount; i++)
                dot += matrix[i, colIndex1] * matrix[i, colIndex2];

            return dot;
        }
        
        
        /// <summary>
        /// Produces a cheap heuristic estimate of the conditioning of a matrix with known structural
        /// properties, avoiding any factorization: symmetric or orthogonal input uses the norm bound
        /// √(‖A‖∞·‖A‖₁) ≥ σ₁, stochastic input uses ‖A‖∞, and anything else uses the crude growth
        /// bound exp(‖A‖_F). Larger values mean worse conditioning; the estimate is not a true
        /// condition number κ(A) = ‖A‖·‖A⁻¹‖.
        /// </summary>
        /// <param name="matrix">The matrix A.</param>
        /// <param name="properties">Known structural properties of the matrix.</param>
        /// <returns>A heuristic conditioning estimate.</returns>
        public static double EstimateConditionNumber(this RealMatrix matrix, MatrixProperties properties)
        {
            // symmetric or orthogonal: σ₁ ≤ √(‖A‖∞·‖A‖₁)
            if (properties.HasFlag(MatrixProperties.Symmetric) || properties.HasFlag(MatrixProperties.Orthogonal))
            {
                return matrix.SpectralNorm();
            }

            // stochastic: ‖A‖∞ is an exact norm of the map
            if (properties.HasFlag(MatrixProperties.Stochastic))
            {
                return matrix.InfinityNorm();
            }

            // generic fallback: exp(‖A‖_F) as a crude conditioning proxy
            var frobNorm = matrix.FrobeniusNorm();
            return Math.Exp(frobNorm);
        }

        /// <summary>
        /// Estimates the spectral norm σ₁ = ‖A‖₂ as the geometric mean √(‖A‖∞·‖A‖₁) of the maximum
        /// absolute row and column sums. The estimate is an upper bound, since σ₁² ≤ ‖A‖₁·‖A‖∞ always
        /// holds.
        /// </summary>
        /// <param name="matrix">The matrix A.</param>
        /// <returns>The spectral-norm estimate √(‖A‖∞·‖A‖₁) ≥ σ₁.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double SpectralNorm(this RealMatrix matrix)
        {
            return Math.Sqrt(matrix.InfinityNorm() * matrix.OneNorm());
        }

        /// <summary>
        /// Computes the induced matrix 1-norm ‖A‖₁ = maxⱼ ∑ᵢ |aᵢⱼ|, the maximum absolute column sum,
        /// in O(n²).
        /// </summary>
        /// <param name="matrix">The matrix A.</param>
        /// <returns>The 1-norm ‖A‖₁.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double OneNorm(this RealMatrix matrix)
        {
            double maxColSum = 0;
            for (var j = 0; j < matrix.ColumnCount; j++)
            {
                double colSum = 0;
                for (var i = 0; i < matrix.RowCount; i++) 
                    colSum += Math.Abs(matrix[i, j]);
                maxColSum = Math.Max(maxColSum, colSum);
            }
            return maxColSum;
        }

        /// <summary>
        /// Computes the induced matrix 1-norm ‖A‖₁ = maxⱼ ∑ᵢ |aᵢⱼ|, the maximum column sum of the
        /// complex moduli, in O(n²).
        /// </summary>
        /// <param name="matrix">The complex matrix A.</param>
        /// <returns>The 1-norm ‖A‖₁.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double OneNorm(this ComplexMatrix matrix)
        {
            double maxColSum = 0;
            for (var j = 0; j < matrix.ColumnCount; j++)
            {
                double colSum = 0;
                for (var i = 0; i < matrix.RowCount; i++) 
                    colSum += matrix[i, j].Magnitude;
                maxColSum = Math.Max(maxColSum, colSum);
            }
            return maxColSum;
        }


        /// <summary>
        /// Computes the matrix–vector product y = A·x for a 2D GA vector. The components of x are
        /// read through the blade-index indexer (blade index 2^j, i.e. the coefficient of the
        /// basis vector eⱼ), columns at or beyond colCount are skipped, and the scaled columns
        /// xⱼ·A[·, j] are accumulated into a 2D GA vector composer.
        /// </summary>
        /// <param name="matrix">The matrix A.</param>
        /// <param name="vector">The 2D GA vector x.</param>
        /// <returns>The product y = A·x as a 2D GA vector.</returns>
        public static LinFloat64Vector2D Multiply(this RealMatrix matrix, LinFloat64Vector2D vector)
        {
            var composer = LinFloat64Vector2DComposer.Create();

            var rowCount = matrix.RowCount;
            var colCount = matrix.ColumnCount;

            for (var colIndex = 0; colIndex < 2; colIndex++)
            {
                // coefficient of basis vector eⱼ, addressed through its blade index 1 << colIndex
                var scalar = vector[1 << colIndex];

                if (colIndex >= colCount)
                    continue;

                for (var rowIndex = 0; rowIndex < rowCount; rowIndex++)
                    composer.AddTerm(
                        rowIndex,
                        scalar * matrix[rowIndex, colIndex]
                    );
            }

            return composer.GetVector();
        }

        /// <summary>
        /// Computes the matrix–vector product y = A·x for a 3D GA vector. The components of x are
        /// read through the blade-index indexer (blade index 2^j, i.e. the coefficient of the
        /// basis vector eⱼ), columns at or beyond colCount are skipped, and the scaled columns
        /// xⱼ·A[·, j] are accumulated into a 3D GA vector composer.
        /// </summary>
        /// <param name="matrix">The matrix A.</param>
        /// <param name="vector">The 3D GA vector x.</param>
        /// <returns>The product y = A·x as a 3D GA vector.</returns>
        public static LinFloat64Vector3D Multiply(this RealMatrix matrix, LinFloat64Vector3D vector)
        {
            var composer = LinFloat64Vector3DComposer.Create();

            var rowCount = matrix.RowCount;
            var colCount = matrix.ColumnCount;

            for (var colIndex = 0; colIndex < 3; colIndex++)
            {
                // coefficient of basis vector eⱼ, addressed through its blade index 1 << colIndex
                var scalar = vector[1 << colIndex];

                if (colIndex >= colCount)
                    continue;

                for (var rowIndex = 0; rowIndex < rowCount; rowIndex++)
                    composer.AddTerm(
                        rowIndex,
                        scalar * matrix[rowIndex, colIndex]
                    );
            }

            return composer.GetVector();
        }

        /// <summary>
        /// Computes the matrix–vector product y = A·x for a 4D GA vector: the components of x are
        /// read coordinate-wise, columns at or beyond colCount are skipped, and the scaled columns
        /// xⱼ·A[·, j] are accumulated into a 4D GA vector composer.
        /// </summary>
        /// <param name="matrix">The matrix A.</param>
        /// <param name="vector">The 4D GA vector x.</param>
        /// <returns>The product y = A·x as a 4D GA vector.</returns>
        public static LinFloat64Vector4D Multiply(this RealMatrix matrix, LinFloat64Vector4D vector)
        {
            var composer = new LinFloat64Vector4DComposer();

            var rowCount = matrix.RowCount;
            var colCount = matrix.ColumnCount;

            for (var colIndex = 0; colIndex < 4; colIndex++)
            {
                // coordinate-wise component access of the 4D vector
                var scalar = vector[colIndex];

                if (colIndex >= colCount)
                    continue;

                for (var rowIndex = 0; rowIndex < rowCount; rowIndex++)
                    composer.AddTerm(
                        rowIndex,
                        scalar * matrix[rowIndex, colIndex]
                    );
            }

            return composer.GetVector();
        }

        /// <summary>
        /// Computes the matrix–vector product y = A·x for a sparse n-D GA vector: only the stored
        /// components of x are visited, stored indices at or beyond colCount are skipped, and the
        /// scaled columns xⱼ·A[·, j] are accumulated into an n-D GA vector composer.
        /// </summary>
        /// <param name="matrix">The matrix A.</param>
        /// <param name="vector">The sparse GA vector x.</param>
        /// <returns>The product y = A·x as a sparse GA vector.</returns>
        public static LinFloat64Vector Multiply(this RealMatrix matrix, LinFloat64Vector vector)
        {
            var composer = LinFloat64VectorComposer.Create();

            var rowCount = matrix.RowCount;
            var colCount = matrix.ColumnCount;

            // sparse update: visit only the stored components, skip indices beyond the matrix width
            foreach (var (colIndex, scalar) in vector)
            {
                if (colIndex >= colCount)
                    continue;

                for (var rowIndex = 0; rowIndex < rowCount; rowIndex++)
                    composer.AddTerm(
                        rowIndex,
                        scalar * matrix[rowIndex, colIndex]
                    );
            }

            return composer.GetVector();
        }

        /// <summary>
        /// Computes the matrix–vector product y = A·x from a scalar sequence: components are
        /// consumed in enumeration order and matched to columns 0, 1, 2, …; once all columns are
        /// consumed the product is returned immediately and any remaining components are ignored.
        /// </summary>
        /// <param name="matrix">The matrix A.</param>
        /// <param name="vector">The vector components as a sequence.</param>
        /// <returns>The product y = A·x as a sparse GA vector.</returns>
        public static LinFloat64Vector Multiply(this RealMatrix matrix, IEnumerable<double> vector)
        {
            var composer = LinFloat64VectorComposer.Create();

            var rowCount = matrix.RowCount;
            var colCount = matrix.ColumnCount;

            var colIndex = 0;
            foreach (var scalar in vector)
            {
                // all columns consumed: the remaining sequence components are irrelevant
                if (colIndex >= colCount)
                    return composer.GetVector();

                for (var rowIndex = 0; rowIndex < rowCount; rowIndex++)
                    composer.AddTerm(
                        rowIndex,
                        scalar * matrix[rowIndex, colIndex]
                    );

                colIndex++;
            }

            return composer.GetVector();
        }

        /// <summary>
        /// Computes the matrix–vector product y = A·x for a dictionary-encoded sparse vector: only
        /// the stored components are visited and stored indices at or beyond colCount are skipped.
        /// </summary>
        /// <param name="matrix">The matrix A.</param>
        /// <param name="vector">The dictionary-encoded sparse vector x.</param>
        /// <returns>The product y = A·x as a sparse GA vector.</returns>
        public static LinFloat64Vector Multiply(this RealMatrix matrix, IReadOnlyDictionary<int, double> vector)
        {
            var composer = LinFloat64VectorComposer.Create();

            var rowCount = matrix.RowCount;
            var colCount = matrix.ColumnCount;

            // sparse update: visit only the stored components, skip indices beyond the matrix width
            foreach (var (colIndex, scalar) in vector)
            {
                if (colIndex >= colCount)
                    continue;

                for (var rowIndex = 0; rowIndex < rowCount; rowIndex++)
                    composer.AddTerm(
                        rowIndex,
                        scalar * matrix[rowIndex, colIndex]
                    );
            }

            return composer.GetVector();
        }

        /// <summary>
        /// Computes the matrix–vector product y = A·x for an XGa vector whose basis blades are
        /// single indices: every stored basis index j of x selects column j of A, and the entry
        /// A[i, j] contributes xⱼ·A[i, j] to the output basis index i. The result is created by the
        /// same processor as x.
        /// </summary>
        /// <param name="matrix">The matrix A.</param>
        /// <param name="vector">The XGa vector x over single-index basis blades.</param>
        /// <returns>The product y = A·x as an XGa vector.</returns>
        public static XGaFloat64Vector Multiply(this RealMatrix matrix, XGaFloat64Vector vector)
        {
            var composer = vector.Processor.CreateVectorComposer();

            foreach (var (j, sc) in vector)
            {
                // column j of A contains the images of basis blade {j}
                var v = matrix.Column(j.FirstIndex).GetIndexScalarTuples();

                foreach (var (i, sr) in v)
                    composer.AddTerm(i.ToUnitIndexSet(), sc * sr);
            }

            return composer.GetVector();
        }


        /// <summary>
        /// Computes the matrix square A² = A·A.
        /// </summary>
        /// <param name="matrix">The matrix A.</param>
        /// <returns>The square A².</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static RealMatrix MatrixSquare(this RealMatrix matrix)
        {
            return matrix.Multiply(matrix);
        }

        
        /// <summary>
        /// Computes the first column of the inverse, A⁻¹·e₁ with e₁ = (1, 0, …, 0)ᵀ, by solving the
        /// linear system A·x = e₁ instead of forming the full inverse. Throws
        /// <see cref="ArgumentException"/> when the matrix is not square.
        /// </summary>
        /// <param name="matrix">The square matrix A.</param>
        /// <returns>The first column of A⁻¹.</returns>
        public static RealVector FirstColumnOfInverse(this RealMatrix matrix)
        {
            var n = matrix.RowCount;
            if (n != matrix.ColumnCount)
                throw new ArgumentException("Matrix must be square");

            // right-hand side e₁ of the system A·x = e₁
            var e1 = RealVector.Build.Dense(n, i => i == 0 ? 1.0 : 0.0);

            return matrix.Solve(e1);
        }

        /// <summary>
        /// Computes the eigendecomposition of a real square matrix over the complex numbers and
        /// splits every eigen pair (λⱼ, vⱼ) into real and imaginary parts:
        /// realPairs[j] = (Re λⱼ, Re vⱼ) and imagPairs[j] = (Im λⱼ, Im vⱼ).
        /// </summary>
        /// <param name="matrix">The square matrix to decompose.</param>
        /// <param name="realPairs">Output: per-eigenvalue real parts (Re λⱼ, Re vⱼ).</param>
        /// <param name="imagPairs">Output: per-eigenvalue imaginary parts (Im λⱼ, Im vⱼ).</param>
        /// <returns>The number of eigen pairs, equal to the matrix dimension.</returns>
        public static int MatrixEigenDecomposition(this RealMatrix matrix, out Tuple<double, double[]>[] realPairs, out Tuple<double, double[]>[] imagPairs)
        {
            // complex eigendecomposition
            var sysExpr = matrix.ToComplex().Evd();

            var count = sysExpr.EigenValues.Count;

            realPairs = new Tuple<double, double[]>[count];
            imagPairs = new Tuple<double, double[]>[count];


            for (var j = 0; j < count; j++)
            {
                var complexEigenValue = sysExpr.EigenValues[j];
                var complexEigenVector = sysExpr.EigenVectors.Column(j);

                realPairs[j] = new Tuple<double, double[]>(
                    complexEigenValue.Real,
                    complexEigenVector.Real().ToArray()
                );

                imagPairs[j] = new Tuple<double, double[]>(
                    complexEigenValue.Imaginary,
                    complexEigenVector.Imaginary().ToArray()
                );
            }

            return count;
        }


        /// <summary>
        /// Computes all eigen pairs (λⱼ, vⱼ) of the real matrix over the complex numbers (the matrix
        /// is promoted to complex entries first), returned in the order produced by the underlying
        /// eigendecomposition.
        /// </summary>
        /// <param name="matrix">The real square matrix.</param>
        /// <returns>The list of complex eigen pairs (λⱼ, vⱼ).</returns>
        public static IReadOnlyList<Tuple<Complex, ComplexVector>> GetComplexEigenPairs(this RealMatrix matrix)
        {
            var eigenPairList = new List<Tuple<Complex, ComplexVector>>(matrix.RowCount);

            // complex eigendecomposition of the promoted real matrix
            var sysExpr = matrix.ToComplex().Evd();
            var count = sysExpr.EigenValues.Count;

            for (var j = 0; j < count; j++)
            {
                var eigenValue = sysExpr.EigenValues[j];
                var eigenVector = sysExpr.EigenVectors.Column(j);

                eigenPairList.Add(new Tuple<Complex, ComplexVector>(
                    eigenValue,
                    eigenVector
                ));
            }

            return eigenPairList;
        }

        /// <summary>
        /// Computes all eigen pairs (λⱼ, vⱼ) of the complex matrix, returned in the order produced by
        /// the underlying eigendecomposition.
        /// </summary>
        /// <param name="matrix">The complex square matrix.</param>
        /// <returns>The list of complex eigen pairs (λⱼ, vⱼ).</returns>
        public static IReadOnlyList<Tuple<Complex, ComplexVector>> GetComplexEigenPairs(this ComplexMatrix matrix)
        {
            var eigenPairList = new List<Tuple<Complex, ComplexVector>>(matrix.RowCount);

            // complex eigendecomposition
            var sysExpr = matrix.Evd();
            var count = sysExpr.EigenValues.Count;

            for (var j = 0; j < count; j++)
            {
                var eigenValue = sysExpr.EigenValues[j];
                var eigenVector = sysExpr.EigenVectors.Column(j);

                eigenPairList.Add(new Tuple<Complex, ComplexVector>(
                    eigenValue,
                    eigenVector
                ));
            }

            return eigenPairList;
        }

        /// <summary>
        /// Extracts the rotational part of a 3D linear map as a planar rotation: among the simple
        /// eigen-subspaces it selects the unique 2-dimensional one — the rotation plane, whose complex
        /// eigenvalue pair λ = cos θ ± i·sin θ encodes the rotation angle θ. Returns the identity when
        /// no plane eigen-subspace exists (e.g. a pure scaling, a reflection, or the identity).
        /// </summary>
        /// <param name="matrix">The 3×3 matrix.</param>
        /// <returns>The planar rotation of the rotation plane, or the identity map.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64Rotation3D GetRotationPart(this SquareMatrix3 matrix)
        {
            var subspaceList =
                matrix
                    .GetSimpleEigenSubspaces()
                    .Where(s =>
                        s.SubspaceDimensions == 2
                    ).ToImmutableArray();

            if (subspaceList.Length == 0)
                return LinFloat64IdentityLinearMap3D.Instance;

            Debug.Assert(subspaceList.Length == 1);

            return subspaceList[0].GetPlanarRotation();
        }

        /// <summary>
        /// Returns the plane (2-dimensional) eigen-subspaces of the 3D matrix — the rotation planes of
        /// the map.
        /// </summary>
        /// <param name="matrix">The 3×3 matrix.</param>
        /// <returns>The plane eigen-subspaces.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IReadOnlyList<LinFloat64PlaneSubspace3D> GetPlaneEigenSubspaces(this SquareMatrix3 matrix)
        {
            return matrix
                .GetSimpleEigenSubspaces()
                .Where(s => s.Subspace is LinFloat64PlaneSubspace3D)
                .Select(s => (LinFloat64PlaneSubspace3D)s.Subspace)
                .ToArray();
        }

        /// <summary>
        /// Computes the simple eigen-subspaces of a 3×3 matrix: eigenvalues λ ≈ 1 are skipped (they
        /// span the fixed, identity part of the map, e.g. the rotation axis); each remaining
        /// eigenvector spans a simple eigen-subspace (a line for a real λ, a plane for a
        /// complex-conjugate pair); empty subspaces are dropped, the rest is ordered by decreasing
        /// subspace dimension, and any subspace nearly contained in an already-kept one is removed.
        /// </summary>
        /// <param name="matrix">The 3×3 matrix.</param>
        /// <returns>The simple eigen-subspaces, largest first.</returns>
        public static IReadOnlyList<LinFloat64SimpleEigenSubspace3D> GetSimpleEigenSubspaces(this SquareMatrix3 matrix)
        {
            var list1 = new List<LinFloat64SimpleEigenSubspace3D>();

            // complex eigendecomposition
            var sysExpr = matrix.GetComplexMatrix().Evd();
            var count = sysExpr.EigenValues.Count;

            for (var j = 0; j < count; j++)
            {
                var eigenValue = sysExpr.EigenValues[j];

                // skip λ ≈ 1: the fixed (identity) part of the map
                if (eigenValue.IsNearOne())
                    continue;

                var eigenVector = sysExpr.EigenVectors.Column(j);

                // eigen-subspace of λ: a line for real λ, a plane for a complex-conjugate pair
                var subspace = new LinFloat64SimpleEigenSubspace3D(
                    eigenValue,
                    eigenVector
                );

                // keep only non-empty subspaces
                if (subspace.VSpaceDimensions > 0)
                    list1.Add(subspace);
            }

            if (list1.Count == 0)
                return list1;

            // order by decreasing subspace dimension, largest first
            list1 = list1
                .OrderByDescending(s => s.SubspaceDimensions)
                .ToList();

            var subspaceList = new List<LinFloat64SimpleEigenSubspace3D>
        {
            list1[0]
        };

            // skip subspaces nearly contained in an already-kept one
            foreach (var subspace in list1.Skip(1))
            {
                if (subspaceList.Any(s => s.NearContains(subspace)))
                    continue;

                subspaceList.Add(subspace);
            }

            return subspaceList;
        }

        /// <summary>
        /// Returns the plane (2-dimensional) eigen-subspaces of the matrix.
        /// </summary>
        /// <param name="matrix">The matrix.</param>
        /// <returns>The plane eigen-subspaces.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IReadOnlyList<LinFloat64PlaneSubspace> GetPlaneEigenSubspaces(this RealMatrix matrix)
        {
            return matrix
                .GetSimpleEigenSubspaces()
                .Where(s => s.Subspace is LinFloat64PlaneSubspace)
                .Select(s => (LinFloat64PlaneSubspace)s.Subspace)
                .ToArray();
        }

        /// <summary>
        /// Decomposes the 3D matrix into a sequence of vector directional scaling maps obtained from
        /// its simple eigen-subspaces: a real eigenvalue λ with eigenvector v contributes the scaling
        /// by λ along span(v); eigenvalues near 1 are skipped as the identity part.
        /// </summary>
        /// <param name="matrix">The 3×3 matrix.</param>
        /// <returns>The sequence of directional scaling maps.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64VectorDirectionalScalingSequence3D GetVectorDirectionalScalingSequence3D(this SquareMatrix3 matrix)
        {
            var scaling = LinFloat64VectorDirectionalScalingSequence3D.Create();

            var mapList =
                matrix
                    .GetSimpleEigenSubspaces()
                    .SelectMany(s => s.GetVectorDirectionalScalingMaps());

            scaling.AppendMaps(mapList);

            return scaling;
        }

        /// <summary>
        /// Decomposes the 4D matrix into a sequence of vector directional scaling maps obtained from
        /// its simple eigen-subspaces: a real eigenvalue λ with eigenvector v contributes the scaling
        /// by λ along span(v); eigenvalues near 1 are skipped as the identity part.
        /// </summary>
        /// <param name="matrix">The 4×4 matrix.</param>
        /// <returns>The sequence of directional scaling maps.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64VectorDirectionalScalingSequence4D GetVectorDirectionalScalingSequence4D(this SquareMatrix4 matrix)
        {
            var scaling = LinFloat64VectorDirectionalScalingSequence4D.Create();

            var mapList =
                matrix
                    .GetSimpleEigenSubspaces()
                    .SelectMany(s => s.GetVectorDirectionalScalingMaps());

            scaling.AppendMaps(mapList);

            return scaling;
        }

        /// <summary>
        /// Decomposes the matrix into a sequence of vector directional scaling maps obtained from its
        /// simple eigen-subspaces: a real eigenvalue λ with eigenvector v contributes the scaling by
        /// λ along span(v); eigenvalues near 1 are skipped as the identity part. The sequence lives in
        /// the n-dimensional space of the matrix.
        /// </summary>
        /// <param name="matrix">The n×n matrix.</param>
        /// <returns>The sequence of directional scaling maps.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64VectorDirectionalScalingSequence GetVectorDirectionalScalingSequence(this RealMatrix matrix)
        {
            var scaling = LinFloat64VectorDirectionalScalingSequence.Create(matrix.RowCount);

            var mapList =
                matrix
                    .GetSimpleEigenSubspaces()
                    .SelectMany(s => s.GetVectorDirectionalScalingMaps());

            scaling.AppendMaps(mapList);

            return scaling;
        }

        /// <summary>
        /// Decomposes a 3D orthogonal matrix (|det A| ≈ 1, asserted) into a sequence of hyperplane-normal
        /// reflection maps obtained from its simple eigen-subspaces, so that their composition
        /// reproduces the action of the matrix (Cartan–Dieudonné): an eigenvalue −1 with eigenvector n
        /// gives the reflection in the hyperplane orthogonal to n, and a rotation plane contributes its
        /// pair of generating reflections. Eigenvalues near 1 are skipped as the fixed part.
        /// </summary>
        /// <param name="matrix">The 3×3 orthogonal matrix.</param>
        /// <returns>The sequence of hyperplane-normal reflections.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64HyperPlaneNormalReflectionSequence3D GetHyperPlaneNormalReflectionSequence(this SquareMatrix3 matrix)
        {
            Debug.Assert(
                matrix.Determinant.Abs().IsNearOne()
            );

            var reflection = LinFloat64HyperPlaneNormalReflectionSequence3D.Create();

            var mapList =
                matrix
                    .GetSimpleEigenSubspaces()
                    .SelectMany(s => s.GetHyperPlaneNormalReflectionMaps());

            reflection.AppendMaps(mapList);

            return reflection;
        }

        /// <summary>
        /// Decomposes a 4D orthogonal matrix (|det A| ≈ 1, asserted) into a sequence of hyperplane-normal
        /// reflection maps obtained from its simple eigen-subspaces, so that their composition
        /// reproduces the action of the matrix (Cartan–Dieudonné): an eigenvalue −1 with eigenvector n
        /// gives the reflection in the hyperplane orthogonal to n. Eigenvalues near 1 are skipped as
        /// the fixed part.
        /// </summary>
        /// <param name="matrix">The 4×4 orthogonal matrix.</param>
        /// <returns>The sequence of hyperplane-normal reflections.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64HyperPlaneNormalReflectionSequence4D GetHyperPlaneNormalReflectionSequence(this SquareMatrix4 matrix)
        {
            Debug.Assert(
                matrix.Determinant.Abs().IsNearOne()
            );

            var reflection = LinFloat64HyperPlaneNormalReflectionSequence4D.Create();

            var mapList =
                matrix
                    .GetSimpleEigenSubspaces()
                    .SelectMany(s => s.GetHyperPlaneNormalReflectionMaps());

            reflection.AppendMaps(mapList);

            return reflection;
        }

        /// <summary>
        /// Decomposes an n×n orthogonal matrix (|det A| ≈ 1, asserted) into a sequence of
        /// hyperplane-normal reflection maps obtained from its simple eigen-subspaces, so that their
        /// composition reproduces the action of the matrix (Cartan–Dieudonné): an eigenvalue −1 with
        /// eigenvector n gives the reflection in the hyperplane orthogonal to n. Eigenvalues near 1
        /// are skipped as the fixed part. The sequence lives in the n-dimensional space of the matrix.
        /// </summary>
        /// <param name="matrix">The n×n orthogonal matrix.</param>
        /// <returns>The sequence of hyperplane-normal reflections.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64HyperPlaneNormalReflectionSequence GetHyperPlaneNormalReflectionSequence(this RealMatrix matrix)
        {
            Debug.Assert(
                matrix.Determinant().Abs().IsNearOne()
            );

            var reflection = LinFloat64HyperPlaneNormalReflectionSequence.Create(matrix.RowCount);

            var mapList =
                matrix
                    .GetSimpleEigenSubspaces()
                    .SelectMany(s => s.GetHyperPlaneNormalReflectionMaps());

            reflection.AppendMaps(mapList);

            return reflection;
        }

        /// <summary>
        /// Returns the planar rotation defined by the first plane eigen-subspace of the 3D matrix, or
        /// the identity when no plane eigen-subspace exists. The rotation angle θ is encoded by the
        /// complex eigenvalue pair λ = cos θ ± i·sin θ of the plane.
        /// </summary>
        /// <param name="matrix">The 3×3 matrix.</param>
        /// <returns>The planar rotation of the first rotation plane, or the identity.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64PlanarRotation3D GetPlanarRotation3D(this SquareMatrix3 matrix)
        {
            var planarSubspace =
                matrix
                    .GetSimpleEigenSubspaces()
                    .FirstOrDefault(s =>
                        s.Subspace is LinFloat64PlaneSubspace3D
                    );

            return planarSubspace is null
                ? LinFloat64PlanarRotation3D.Identity
                : planarSubspace.GetPlanarRotation();
        }

        /// <summary>
        /// Decomposes a 4D rotation matrix (det A ≈ 1, asserted) into a sequence of vector-to-vector
        /// rotation maps obtained from its simple eigen-subspaces; eigenvalues near 1 are skipped as
        /// the fixed (identity) part.
        /// </summary>
        /// <param name="matrix">The 4×4 rotation matrix.</param>
        /// <returns>The sequence of vector-to-vector rotations.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64VectorToVectorRotationSequence4D GetVectorToVectorRotationSequence4D(this SquareMatrix4 matrix)
        {
            Debug.Assert(
                matrix.Determinant.IsNearOne()
            );

            var rotation = LinFloat64VectorToVectorRotationSequence4D.Create();

            var mapList =
                matrix
                    .GetSimpleEigenSubspaces()
                    .SelectMany(s => s.GetVectorToVectorRotationMaps());

            rotation.AppendMaps(mapList);

            return rotation;
        }

        /// <summary>
        /// Decomposes the matrix into a sequence of planar rotation maps obtained from its simple
        /// eigen-subspaces; eigenvalues near 1 are skipped as the fixed (identity) part.
        /// </summary>
        /// <param name="matrix">The matrix.</param>
        /// <returns>The sequence of planar rotations.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64PlanarRotationSequence GetVectorToVectorRotationSequence(this RealMatrix matrix)
        {
            var rotation = LinFloat64PlanarRotationSequence.Create(matrix.RowCount);

            var mapList =
                matrix
                    .GetSimpleEigenSubspaces()
                    .SelectMany(s => s.GetVectorToVectorRotationMaps());

            rotation.AppendMaps(mapList);

            return rotation;
        }
        
        /// <summary>
        /// Factorizes the matrix into a sequence of basic orthogonal linear maps whose composition
        /// reproduces the matrix (see LinFloat64OrthogonalLinearMapSequence.CreateFromMatrix).
        /// </summary>
        /// <param name="matrix">The matrix.</param>
        /// <returns>The sequence of basic orthogonal linear maps.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static LinFloat64OrthogonalLinearMapSequence GetBasicLinearMapSequence(this RealMatrix matrix)
        {
            return LinFloat64OrthogonalLinearMapSequence.CreateFromMatrix(matrix);
        }


        /// <summary>
        /// Computes the Euclidean inner product ⟨u, v⟩ = uᵀ·v = ∑ᵢ uᵢ·vᵢ.
        /// </summary>
        /// <param name="u">The first vector.</param>
        /// <param name="v">The second vector.</param>
        /// <returns>The inner product uᵀ·v.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double EuclideanInnerProduct(this RealVector u, RealVector v)
        {
            return u.DotProduct(v);
        }

        /// <summary>
        /// Computes the inner product in the degenerate Witt-basis metric with p = positive and
        /// q = negative signature dimensions: the first r = min(p, q) coordinate pairs are hyperbolic
        /// pairs (metric blocks [[0,1],[1,0]], so ⟨e₂ᵢ, e₂ᵢ₊₁⟩ = 1), and the remaining |p − q| tail
        /// coordinates carry the sign +1 when p ≥ q and −1 otherwise. Hence
        /// ⟨u, v⟩ = ∑ over the pairs (u₂ᵢ·v₂ᵢ₊₁ + u₂ᵢ₊₁·v₂ᵢ) + s·∑ over the tail (uᵢ·vᵢ).
        /// The total dimension is p + q. A dense fast path operates on the raw value arrays.
        /// </summary>
        /// <param name="u">The first vector.</param>
        /// <param name="v">The second vector.</param>
        /// <param name="positiveSignatureDimensions">Number p of positive signature dimensions.</param>
        /// <param name="negativeSignatureDimensions">Number q of negative signature dimensions.</param>
        /// <returns>The Witt-metric inner product ⟨u, v⟩.</returns>
        public static double WittMetricInnerProduct(this RealVector u, RealVector v, int positiveSignatureDimensions, int negativeSignatureDimensions)
        {
            var dim = positiveSignatureDimensions + negativeSignatureDimensions;
            // r = min(p, q) hyperbolic pairs occupy the first 2r coordinates
            var nullPairs = Math.Min(positiveSignatureDimensions, negativeSignatureDimensions);
            var twoR = 2 * nullPairs;
            // tail sign: +1 when p ≥ q, −1 otherwise
            var tailSign = positiveSignatureDimensions >= negativeSignatureDimensions ? 1.0 : -1.0;

            // accumulate the hyperbolic pairs, then the signed tail
            var sum = 0.0;
            if (u is RealDenseVector du && v is RealDenseVector dv)
            {
                var uVals = du.Values;
                var vVals = dv.Values;

                for (var i = 0; i < twoR; i += 2)
                    sum += uVals[i] * vVals[i + 1] + uVals[i + 1] * vVals[i];

                for (var i = twoR; i < dim; i++)
                    sum += tailSign * uVals[i] * vVals[i];
            }
            else
            {
                for (var i = 0; i < twoR; i += 2)
                    sum += u[i] * v[i + 1] + u[i + 1] * v[i];

                for (var i = twoR; i < dim; i++)
                    sum += tailSign * u[i] * v[i];
            }
            return sum;
        }

        /// <summary>
        /// Computes the diagonal-metric inner product ⟨u, v⟩_D = uᵀ·D·v = ∑ᵢ dᵢ·uᵢ·vᵢ for the diagonal
        /// metric D = diag(d₁, …, dₙ). Throws <see cref="ArgumentException"/> when the vector
        /// dimensions differ from the metric dimension. A dense fast path operates on the raw value
        /// arrays.
        /// </summary>
        /// <param name="u">The first vector.</param>
        /// <param name="v">The second vector.</param>
        /// <param name="metricDiagonal">The diagonal (d₁, …, dₙ) of the metric.</param>
        /// <returns>The inner product uᵀ·D·v.</returns>
        public static double MetricInnerProduct(this RealVector u, RealVector v, RealVector metricDiagonal)
        {
            var n = metricDiagonal.Count;
            if (u.Count != n || v.Count != n)
                throw new ArgumentException("Vector dimensions do not match metric dimensions.");

            var uArr = u.AsArray();
            var vArr = v.AsArray();
            var dArr = metricDiagonal.AsArray();

            // fast path over the contiguous backing arrays
            if (uArr != null && vArr != null && dArr != null)
            {
                var sum = 0d;
                for (var i = 0; i < uArr.Length; i++)
                    sum += uArr[i] * vArr[i] * dArr[i];
                return sum;
            }

            // fallback through the storage indexers
            var fallbackSum = 0d;
            for (var i = 0; i < n; i++)
            {
                fallbackSum += u[i] * v[i] * metricDiagonal[i];
            }
            return fallbackSum;
        }

        /// <summary>
        /// Computes the full-metric inner product ⟨u, v⟩_M = uᵀ·M·v for a symmetric metric matrix M.
        /// The dense fast path accumulates the diagonal terms and both off-diagonal halves
        /// M[r,c]·(u_r·v_c + u_c·v_r) in a single pass over the column-major values array; the generic
        /// path evaluates u·(M·v).
        /// </summary>
        /// <param name="u">The first vector.</param>
        /// <param name="v">The second vector.</param>
        /// <param name="metricMatrix">The symmetric metric matrix M.</param>
        /// <returns>The inner product uᵀ·M·v.</returns>
        public static double MetricInnerProduct(this RealVector u, RealVector v, RealMatrix metricMatrix)
        {
            // dense fast path exploiting the symmetry of M
            if (u is RealDenseVector denseU && v is RealDenseVector denseV && metricMatrix is RealDenseMatrix denseM)
            {
                var n = metricMatrix.Size();
                var uArr = denseU.Values;
                var vArr = denseV.Values;
                var mArr = denseM.Values;
                var sum = 0.0;

                for (var c = 0; c < n; c++)
                {
                    var colOffset = c * n;
                    var uc = uArr[c];
                    var vc = vArr[c];

                    // diagonal term M[c,c]·u_c·v_c
                    sum += mArr[colOffset + c] * uc * vc;

                    // off-diagonal pair: M[r,c]·(u_r·v_c + u_c·v_r)
                    for (var r = 0; r < c; r++)
                    {
                        sum += mArr[colOffset + r] * (uArr[r] * vc + uc * vArr[r]);
                    }
                }

                return sum;
            }

            // generic path: uᵀ·(M·v)
            return u.DotProduct(metricMatrix * v);
        }


        /// <summary>
        /// Computes the squared Euclidean norm ‖v‖² = ∑ᵢ vᵢ² over the non-zero stored entries of the
        /// vector.
        /// </summary>
        /// <param name="v">The vector.</param>
        /// <returns>The squared norm ‖v‖².</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double EuclideanNormSquared(this RealVector v)
        {
            return v.L2NormSquared();
        }

        /// <summary>
        /// Computes the squared norm of v in the degenerate Witt-basis metric with p = positive and
        /// q = negative signature dimensions: the first r = min(p, q) coordinate pairs are hyperbolic
        /// and the remaining |p − q| tail coordinates carry sign s = +1 when p ≥ q and −1 otherwise,
        /// so ‖v‖² = 2·∑ over the pairs (v₂ᵢ·v₂ᵢ₊₁) + s·∑ over the tail (vᵢ²). The result can be
        /// negative or zero for non-zero v, because the metric is indefinite and degenerate.
        /// </summary>
        /// <param name="v">The vector.</param>
        /// <param name="positiveSignatureDimensions">Number p of positive signature dimensions.</param>
        /// <param name="negativeSignatureDimensions">Number q of negative signature dimensions.</param>
        /// <returns>The squared Witt-metric norm ‖v‖².</returns>
        public static double WittMetricNormSquared(this RealVector v, int positiveSignatureDimensions, int negativeSignatureDimensions)
        {
            // r = min(p, q) hyperbolic pairs, then the |p − q| signed tail dimensions
            var nullPairs = Math.Min(positiveSignatureDimensions, negativeSignatureDimensions);
            var tailDim = Math.Abs(positiveSignatureDimensions - negativeSignatureDimensions);
            var tailSign = positiveSignatureDimensions >= negativeSignatureDimensions ? 1.0 : -1.0;

            // ‖v‖² = 2·∑ over the pairs (v₂ᵢ·v₂ᵢ₊₁) + s·∑ over the tail (vᵢ²)
            var sum = 0.0;
            if (v is RealDenseVector dv)
            {
                var vals = dv.Values;

                for (var i = 0; i < nullPairs; i++)
                    sum += 2.0 * vals[2 * i] * vals[2 * i + 1];

                var tailStart = 2 * nullPairs;
                for (var i = 0; i < tailDim; i++)
                {
                    var val = vals[tailStart + i];
                    sum += tailSign * val * val;
                }
            }
            else
            {
                for (var i = 0; i < nullPairs; i++)
                    sum += 2.0 * v[2 * i] * v[2 * i + 1];

                var tailStart = 2 * nullPairs;
                for (var i = 0; i < tailDim; i++)
                {
                    var val = v[tailStart + i];
                    sum += tailSign * val * val;
                }
            }
            return sum;
        }

        /// <summary>
        /// Computes the squared diagonal-metric norm ‖v‖²_D = vᵀ·D·v = ∑ᵢ dᵢ·vᵢ² for the diagonal
        /// metric D = diag(d₁, …, dₙ). Throws <see cref="ArgumentException"/> when the vector
        /// dimension differs from the metric dimension.
        /// </summary>
        /// <param name="v">The vector.</param>
        /// <param name="metricDiagonal">The diagonal (d₁, …, dₙ) of the metric.</param>
        /// <returns>The squared norm vᵀ·D·v.</returns>
        public static double MetricNormSquared(this RealVector v, RealVector metricDiagonal)
        {
            var n = metricDiagonal.Count;
            if (v.Count != n)
                throw new ArgumentException(
                    $"Vector dimension ({v.Count}) does not match metric dimensions ({n}).");

            var vArr = v.AsArray();
            var dArr = metricDiagonal.AsArray();

            // fast path over the contiguous backing arrays
            if (vArr != null && dArr != null)
            {
                double sum = 0.0;
                
                for (int i = 0; i < n; i++)
                {
                    sum += vArr[i] * vArr[i] * dArr[i];
                }
                return sum;
            }

            // fallback through the storage indexers
            double fallbackSum = 0.0;
            for (int i = 0; i < n; i++)
            {
                fallbackSum += v[i] * v[i] * metricDiagonal[i];
            }
            return fallbackSum;
        }

        /// <summary>
        /// Computes the squared full-metric norm ‖v‖²_M = vᵀ·M·v for a symmetric metric matrix M:
        /// the dense fast path accumulates the diagonal terms and both off-diagonal halves
        /// 2·M[r,c]·v_r·v_c in a single pass over the column-major values array; the generic path
        /// evaluates v·(M·v).
        /// </summary>
        /// <param name="v">The vector.</param>
        /// <param name="metricMatrix">The symmetric metric matrix M.</param>
        /// <returns>The squared norm vᵀ·M·v.</returns>
        public static double MetricNormSquared(this RealVector v, RealMatrix metricMatrix)
        {
            if (v is RealDenseVector denseV && metricMatrix is RealDenseMatrix denseM)
            {
                var n = metricMatrix.Size();
                var vArr = denseV.Values;
                var mArr = denseM.Values;
                var sum = 0.0;

                // vᵀ·M·v: diagonal terms plus both off-diagonal halves per column pair
                for (var c = 0; c < n; c++)
                {
                    var colOffset = c * n;
                    var vc = vArr[c];

                    sum += mArr[colOffset + c] * vc * vc;

                    for (var r = 0; r < c; r++)
                    {
                        sum += 2.0 * mArr[colOffset + r] * vArr[r] * vc;
                    }
                }

                return sum;
            }

            // generic path: vᵀ·(M·v)
            return v.DotProduct(metricMatrix * v);
        }


        /// <summary>
        /// Computes the Euclidean distance ‖u − v‖₂.
        /// </summary>
        /// <param name="u">The first vector.</param>
        /// <param name="v">The second vector.</param>
        /// <returns>The distance ‖u − v‖₂.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double EuclideanDistance(this RealVector u, RealVector v)
        {
            return Math.Sqrt(u.EuclideanDistanceSquared(v));
        }

        /// <summary>
        /// Computes the Witt-metric distance √|⟨u−v, u−v⟩|; the absolute value is required because
        /// the squared distance in the degenerate Witt metric can be negative.
        /// </summary>
        /// <param name="u">The first vector.</param>
        /// <param name="v">The second vector.</param>
        /// <param name="positiveSignatureDimensions">Number p of positive signature dimensions.</param>
        /// <param name="negativeSignatureDimensions">Number q of negative signature dimensions.</param>
        /// <returns>The Witt-metric distance.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double WittMetricDistance(this RealVector u, RealVector v, int positiveSignatureDimensions, int negativeSignatureDimensions)
        {
            return Math.Sqrt(Math.Abs(u.WittMetricDistanceSquared(v, positiveSignatureDimensions, negativeSignatureDimensions)));
        }

        /// <summary>
        /// Computes the diagonal-metric distance √|∑ᵢ dᵢ·(uᵢ − vᵢ)²|; the absolute value handles
        /// indefinite (negative) metrics.
        /// </summary>
        /// <param name="u">The first vector.</param>
        /// <param name="v">The second vector.</param>
        /// <param name="metricDiagonal">The diagonal (d₁, …, dₙ) of the metric.</param>
        /// <returns>The diagonal-metric distance.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double MetricDistance(this RealVector u, RealVector v, RealVector metricDiagonal)
        {
            return Math.Sqrt(Math.Abs(u.MetricDistanceSquared(v, metricDiagonal)));
        }

        /// <summary>
        /// Computes the full-metric distance √|(u−v)ᵀ·M·(u−v)| for a symmetric metric matrix M; the
        /// absolute value handles indefinite metrics.
        /// </summary>
        /// <param name="u">The first vector.</param>
        /// <param name="v">The second vector.</param>
        /// <param name="metricMatrix">The symmetric metric matrix M.</param>
        /// <returns>The full-metric distance.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double MetricDistance(this RealVector u, RealVector v, RealMatrix metricMatrix)
        {
            return Math.Sqrt(Math.Abs(u.MetricDistanceSquared(v, metricMatrix)));
        }

        
        /// <summary>
        /// Computes the squared Euclidean distance ‖u − v‖²₂ = ∑ᵢ (uᵢ − vᵢ)²; uses the contiguous
        /// backing arrays when available, otherwise falls back to (u − v).L2NormSquared().
        /// </summary>
        /// <param name="u">The first vector.</param>
        /// <param name="v">The second vector.</param>
        /// <returns>The squared distance ‖u − v‖²₂.</returns>
        public static double EuclideanDistanceSquared(this RealVector u, RealVector v)
        {
            var n = u.Count;
            var sumSq = 0.0;

            var uArr = u.AsArray();
            var vArr = v.AsArray();

            if (uArr == null || vArr == null) 
                return (u - v).L2NormSquared();
            
            // ∑ᵢ (uᵢ − vᵢ)² over the contiguous arrays
            for (var i = 0; i < n; i++)
            {
                var diff = uArr[i] - vArr[i];
                sumSq += diff * diff;
            }
            return sumSq;
        }

        /// <summary>
        /// Computes the squared Witt-metric distance between u and v, i.e. the squared norm of the
        /// difference d = u − v in the degenerate Witt metric with (p, q) signature:
        /// 2·∑ over the pairs (d₂ᵢ·d₂ᵢ₊₁) + s·∑ over the tail (dᵢ²).
        /// </summary>
        /// <param name="u">The first vector.</param>
        /// <param name="v">The second vector.</param>
        /// <param name="positiveSignatureDimensions">Number p of positive signature dimensions.</param>
        /// <param name="negativeSignatureDimensions">Number q of negative signature dimensions.</param>
        /// <returns>The squared Witt-metric distance.</returns>
        public static double WittMetricDistanceSquared(this RealVector u, RealVector v, int positiveSignatureDimensions, int negativeSignatureDimensions)
        {
            var nullPairs = Math.Min(positiveSignatureDimensions, negativeSignatureDimensions);
            var tailDim = Math.Abs(positiveSignatureDimensions - negativeSignatureDimensions);
            var tailSign = positiveSignatureDimensions >= negativeSignatureDimensions ? 1.0 : -1.0;

            // squared Witt norm of the difference d = u − v
            var sum = 0.0;
            if (u is RealDenseVector du && v is RealDenseVector dv)
            {
                var uVals = du.Values;
                var vVals = dv.Values;

                // hyperbolic pairs on the difference vector
                for (var i = 0; i < nullPairs; i++)
                {
                    var idx = 2 * i;
                    var d0 = uVals[idx] - vVals[idx];
                    var d1 = uVals[idx + 1] - vVals[idx + 1];
                    sum += 2.0 * d0 * d1;
                }

                var tailStart = 2 * nullPairs;
                for (var i = 0; i < tailDim; i++)
                {
                    var idx = tailStart + i;
                    var d = uVals[idx] - vVals[idx];
                    sum += tailSign * d * d;
                }
            }
            else
            {
                for (var i = 0; i < nullPairs; i++)
                {
                    var idx = 2 * i;
                    var d0 = u[idx] - v[idx];
                    var d1 = u[idx + 1] - v[idx + 1];
                    sum += 2.0 * d0 * d1;
                }

                var tailStart = 2 * nullPairs;
                for (var i = 0; i < tailDim; i++)
                {
                    var idx = tailStart + i;
                    var d = u[idx] - v[idx];
                    sum += tailSign * d * d;
                }
            }
            return sum;
        }

        /// <summary>
        /// Computes the squared diagonal-metric distance ∑ᵢ dᵢ·(uᵢ − vᵢ)² for the diagonal metric
        /// D = diag(d₁, …, dₙ). Throws <see cref="ArgumentException"/> when the vector dimensions
        /// differ from the metric dimension.
        /// </summary>
        /// <param name="u">The first vector.</param>
        /// <param name="v">The second vector.</param>
        /// <param name="metricDiagonal">The diagonal (d₁, …, dₙ) of the metric.</param>
        /// <returns>The squared diagonal-metric distance.</returns>
        public static double MetricDistanceSquared(this RealVector u, RealVector v, RealVector metricDiagonal)
        {
            var n = metricDiagonal.Count;
            if (u.Count != n || v.Count != n)
                throw new ArgumentException(
                    "Vector dimensions do not match metric dimensions.");
            
            var sumSq = 0.0;

            var uArr = u.AsArray();
            var vArr = v.AsArray();
            var dArr = metricDiagonal.AsArray();

            // fast path over the contiguous backing arrays: ∑ᵢ dᵢ·(uᵢ − vᵢ)²
            if (uArr != null && vArr != null && dArr != null)
            {
                for (var i = 0; i < n; i++)
                {
                    var diff = uArr[i] - vArr[i];
                    sumSq += dArr[i] * diff * diff;
                }
                return sumSq;
            }

            for (var i = 0; i < n; i++)
            {
                var diff = u[i] - v[i];
                sumSq += metricDiagonal[i] * diff * diff;
            }

            return sumSq;
        }

        /// <summary>
        /// Computes the squared full-metric distance (u−v)ᵀ·M·(u−v) for a symmetric metric matrix M:
        /// the dense fast path accumulates the diagonal terms and both off-diagonal halves
        /// 2·M[r,c]·d_r·d_c of the difference d = u − v; the generic path delegates to
        /// MetricNormSquared of the difference.
        /// </summary>
        /// <param name="u">The first vector.</param>
        /// <param name="v">The second vector.</param>
        /// <param name="metricMatrix">The symmetric metric matrix M.</param>
        /// <returns>The squared full-metric distance.</returns>
        public static double MetricDistanceSquared(this RealVector u, RealVector v, RealMatrix metricMatrix)
        {
            if (u is RealDenseVector denseU && v is RealDenseVector denseV && metricMatrix is RealDenseMatrix denseM)
            {
                var n = metricMatrix.Size();
                var uArr = denseU.Values;
                var vArr = denseV.Values;
                var mArr = denseM.Values;
                var sum = 0.0;

                // (u−v)ᵀ·M·(u−v): diagonal terms plus both off-diagonal halves per column pair
                for (var c = 0; c < n; c++)
                {
                    var colOffset = c * n;
                    var dc = uArr[c] - vArr[c];

                    sum += mArr[colOffset + c] * dc * dc;

                    for (var r = 0; r < c; r++)
                    {
                        var dr = uArr[r] - vArr[r];
                        sum += 2.0 * mArr[colOffset + r] * dr * dc;
                    }
                }

                return sum;
            }

            // generic path: squared metric norm of the difference
            var diff = u - v;
            return diff.MetricNormSquared(metricMatrix);
        }

        
        /// <summary>
        /// Computes the vector norm ‖v‖₂ = √(v·v) via the dot product.
        /// </summary>
        /// <param name="vector">The vector v.</param>
        /// <returns>The norm ‖v‖₂.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double GetVectorNorm(this RealVector vector)
        {
            return vector.DotProduct(vector).Sqrt();
        }

        /// <summary>
        /// Computes the squared vector norm v·v = ‖v‖²₂.
        /// </summary>
        /// <param name="vector">The vector v.</param>
        /// <returns>The squared norm v·v.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double GetVectorNormSquared(this RealVector vector)
        {
            return vector.DotProduct(vector);
        }

        /// <summary>
        /// Computes the dot product vector1·vector2 = ∑ᵢ vector1ᵢ·vector2ᵢ.
        /// </summary>
        /// <param name="vector1">The first vector.</param>
        /// <param name="vector2">The second vector.</param>
        /// <returns>The dot product vector1·vector2.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double VectorDot(this RealVector vector1, RealVector vector2)
        {
            return vector1.DotProduct(vector2);
        }

        /// <summary>
        /// Thin singular value decomposition of an n × k matrix with n ≥ k, computed through QR: X = QR and R = U_R Σ Vᵀ,
        /// so X = (Q·U_R)·Σ·Vᵀ. The cost is O(nk²).
        /// </summary>
        public static (RealMatrix U, RealVector S, RealMatrix VT) ThinSvd(this RealMatrix x)
        {
            var qr = x.QR(QRMethod.Thin);
            var svd = qr.R.Svd(computeVectors: true);
            return (qr.Q * svd.U, svd.S, svd.VT);
        }
        
        /// <summary>
        /// Thin singular value decomposition of an n × k matrix with n ≥ k, computed through QR: X = QR and R = U_R Σ Vᵀ,
        /// so X = (Q·U_R)·Σ·Vᵀ. The cost is O(nk²).
        /// </summary>
        public static (ComplexMatrix U, ComplexVector S, ComplexMatrix VT) ThinSvd(this ComplexMatrix x)
        {
            var qr = x.QR(QRMethod.Thin);
            var svd = qr.R.Svd(computeVectors: true);
            return (qr.Q * svd.U, svd.S, svd.VT);
        }

        /// <summary>
        /// Embeds a Euclidean point p ∈ ℝⁿ as a conformal-GA point vector q ∈ ℝⁿ⁺²:
        /// q = (p, ½·(‖p‖² − 1), ½·(‖p‖² + 1)). The two extra coordinates α, β satisfy
        /// α + β = ‖p‖² and β − α = 1, so that under the conformal metric (signature (n+1, 1) on the
        /// last two axes, α along the +1 and β along the −1 axis) q is a null vector:
        /// ‖q‖² = ‖p‖² + α² − β² = 0.
        /// </summary>
        /// <param name="euclideanPoint">The Euclidean point p ∈ ℝⁿ.</param>
        /// <returns>The conformal point vector q ∈ ℝⁿ⁺².</returns>
        public static RealVector ToCGaPointVector(this RealVector euclideanPoint)
        {
            var nVGa = euclideanPoint.Count;
            var nCGa = nVGa + 2;
            var vec = new RealDenseVector(nCGa);
            var qValues = vec.Values;
            var normSq = 0.0;
            
            // copy the Euclidean part and accumulate ‖p‖²
            if (euclideanPoint is RealDenseVector denseP)
            {
                var pVals = denseP.Values;
                Array.Copy(pVals, 0, qValues, 0, nVGa);
                for (var i = 0; i < nVGa; i++)
                {
                    var val = pVals[i];
                    normSq += val * val;
                }
            }
            else
            {
                for (var i = 0; i < nVGa; i++)
                {
                    var val = euclideanPoint[i];
                    qValues[i] = val;
                    normSq += val * val;
                }
            }

            // conformal coordinates α = ½(‖p‖² − 1), β = ½(‖p‖² + 1) with α² − β² = −‖p‖²
            qValues[nCGa - 2] = -0.5 + 0.5 * normSq;
            qValues[nCGa - 1] = 0.5 + 0.5 * normSq;

            return vec;
        }

        
        /// <summary>
        /// Fits the hypersphere passing exactly through a set of points: fixing p₀ as reference, every
        /// other point pᵢ must satisfy ‖pᵢ − c‖² = ‖p₀ − c‖², which linearizes to
        /// 2·(pᵢ − p₀)ᵀ·c = ‖pᵢ‖² − ‖p₀‖².
        /// The m − 1 equations obtained this way for the center c are handed to the Math.NET solver
        /// (least squares when more than n + 1 points are given), and the radius is ‖p₀ − c‖₂.
        /// </summary>
        /// <param name="points">At least n + 1 points in ℝⁿ; for an exact fit they must be cospherical.</param>
        /// <returns>The center c and radius r of the hypersphere.</returns>
        /// <exception cref="ArgumentException">Thrown when the point set is empty or has fewer than n + 1 points.</exception>
        public static (RealVector Center, double Radius) GetExactHyperSphere(this IList<RealVector> points)
        {
            if (points == null || points.Count == 0)
                throw new ArgumentException("Point set cannot be empty.");

            var dimensions = points[0].Count;
            var equationsCount = points.Count - 1;

            if (equationsCount < dimensions)
                throw new ArgumentException($"At least {dimensions + 1} points are required to define a {dimensions}-dimensional hypersphere.");

            var matrixA = RealMatrix.Build.Dense(equationsCount, dimensions);
            var vectorB = RealVector.Build.Dense(equationsCount);

            // reference point p₀ of the sphere
            var p0 = points[0];
            var p0NormSq = p0.DotProduct(p0);

            for (var i = 0; i < equationsCount; i++)
            {
                // equation i: 2·(pᵢ − p₀)ᵀ·c = ‖pᵢ‖² − ‖p₀‖²
                var pi = points[i + 1];
            
                for (var j = 0; j < dimensions; j++) 
                    matrixA[i, j] = 2.0 * (pi[j] - p0[j]);
            
                vectorB[i] = pi.DotProduct(pi) - p0NormSq;
            }

            // solve the linear system for the center (least squares when over-determined)
            var center = matrixA.Solve(vectorB);

            // radius from the reference point p₀
            var radius = (p0 - center).L2Norm();

            return (center, radius);
        }
        
        
        /// <summary>
        /// IEEE-754 double-precision machine epsilon ε = 2⁻⁵² ≈ 2.22·10⁻¹⁶, used as the base stopping
        /// level of the iterative algorithms of this class.
        /// </summary>
        private const double MachineEpsilon = 2.220446049250313e-16;

        /// <summary>
        /// Computes the 2-norm condition number κ₂(A) = σ₁/σₙ from the singular values of A. Returns
        /// +∞ when A is numerically singular: when the SVD yields no singular values, when σ₁ is
        /// non-finite or non-positive, when σₙ ≤ tolerance·σ₁ (a relative threshold, scaled by σ₁),
        /// or when the SVD fails to converge.
        /// </summary>
        /// <param name="matrix">The matrix A.</param>
        /// <param name="tolerance">Relative singularity threshold, multiplied by σ₁.</param>
        /// <returns>κ₂(A) = σ₁/σₙ, or +∞ for a numerically singular matrix.</returns>
        public static double ComputeConditionNumber(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
        {
            ArgumentNullException.ThrowIfNull(matrix);

            try
            {
                // singular values σ₁ ≥ ⋯ ≥ σₙ
                var s = matrix.Svd(false).S;
                if (s.Count == 0)
                    return double.PositiveInfinity;

                var maxSingular = s.Maximum();
                var minSingular = s.Minimum();

                // σₙ ≤ tolerance·σ₁ (relative), or non-finite / non-positive σ₁ ⇒ numerically singular
                if (!double.IsFinite(maxSingular) || !(maxSingular > 0.0) || minSingular <= tolerance * maxSingular)
                    return double.PositiveInfinity;

                // κ₂(A) = σ₁/σₙ
                return maxSingular / minSingular;
            }
            catch (MathNet.Numerics.NonConvergenceException)
            {
                return double.PositiveInfinity;
            }
        }

        /// <summary>
        /// Computes the principal matrix logarithm log(A) of a square matrix with no eigenvalues on the
        /// closed negative real axis, by inverse scaling-and-squaring: principal square roots are
        /// applied until ‖A − I‖₁ ≤ 0.25, then
        /// log(A) = 2^(s+1)·atanh(Z) with Z = (A − I)(A + I)⁻¹, ‖Z‖₁ ≤ 0.25,
        /// where atanh(Z) = Z + Z³/3 + Z⁵/5 + ⋯ is evaluated by its odd-power series (terms up to Z⁶¹,
        /// stopped once ‖term‖₁ ≤ ε·‖sum‖₁).
        /// </summary>
        /// <param name="rotor">The square matrix A.</param>
        /// <returns>The principal logarithm log(A).</returns>
        /// <exception cref="ArgumentException">Thrown when A is not square or contains non-finite entries.</exception>
        /// <exception cref="InvalidOperationException">Thrown when 64 square roots do not bring A near the identity, i.e. no principal logarithm exists.</exception>
        public static RealMatrix GetPrincipalMatrixLogarithm(this RealMatrix rotor)
        {
            ArgumentNullException.ThrowIfNull(rotor);

            var n = rotor.RowCount;
            if (rotor.ColumnCount != n)
                throw new ArgumentException("Matrix must be square.", nameof(rotor));

            if (n == 0)
                return new RealDenseMatrix(0, 0);

            const double squareRootThreshold = 0.25;
            const int maxSquareRoots = 64;

            var identity = RealDenseMatrix.CreateIdentity(n);
            RealMatrix a = RealDenseMatrix.OfMatrix(rotor);

            // reject non-finite entries
            foreach (var value in ((RealDenseMatrix)a).Values)
                if (!double.IsFinite(value))
                    throw new ArgumentException("Matrix contains NaN or infinity.", nameof(rotor));

            // scaling phase: principal square roots until ‖A − I‖₁ ≤ 0.25 (at most 64)
            var squareRoots = 0;
            while ((a - identity).L1Norm() > squareRootThreshold)
            {
                if (squareRoots == maxSquareRoots)
                    throw new InvalidOperationException(
                        "The matrix has no principal logarithm: repeated square roots do not approach the identity.");

                a = PrincipalSquareRoot(a, identity);
                squareRoots++;
            }

            // Z = (A − I)(A + I)⁻¹ of the scaled matrix, with ‖Z‖₁ ≤ 0.25
            var z = (a + identity).Solve(a - identity);
            var z2 = z * z;

            // atanh series: the running term goes Z, Z³, Z⁵, … (odd powers only)
            var term = z;
            var sum = z.Clone();

            for (var m = 3; m <= 61; m += 2)
            {
                term = term * z2;
                var scaledTerm = term.Divide(m);
                sum = sum + scaledTerm;

                // term at rounding level relative to the accumulated sum ⇒ series converged
                if (scaledTerm.L1Norm() <= MachineEpsilon * sum.L1Norm())
                    break;
            }

            // log(A) = 2^(s+1)·atanh(Z)
            return sum.Multiply(Math.ScaleB(1.0, squareRoots + 1));
        }

        /// <summary>
        /// Computes an orthonormal basis of the null space of the matrix from its SVD A = U·Σ·Vᵀ:
        /// singular values σᵢ ≤ 10·tolerance·max(1, σ₁) are treated as zero, the rank is the number of
        /// singular values above that threshold, and the null space is spanned by the corresponding
        /// right singular vectors (rows of Vᵀ from index rank on), returned as the columns of an
        /// n × nullity matrix. A full-rank matrix yields a 0-column result.
        /// </summary>
        /// <param name="matrix">The matrix A with n columns.</param>
        /// <param name="tolerance">Rank threshold factor; σᵢ ≤ 10·tolerance·max(1, σ₁) counts as zero.</param>
        /// <returns>The n × nullity matrix whose columns span the null space.</returns>
        public static RealMatrix GetNullSpaceBasis(this RealMatrix matrix, double tolerance = Float64Utils.DefaultTolerance)
        {
            ArgumentNullException.ThrowIfNull(matrix);

            var n = matrix.ColumnCount;
            if (n == 0)
                return new RealDenseMatrix(0, 0);

            var svd = matrix.Svd(computeVectors: true);
            var s = svd.S;

            var maxSingular = s.Count > 0 ? s[0] : 0.0;
            var threshold = 10.0 * tolerance * Math.Max(1.0, maxSingular);

            // rank = number of singular values above the threshold
            var rank = 0;
            while (rank < s.Count && s[rank] > threshold)
                rank++;

            var nullity = n - rank;
            var basis = new RealDenseMatrix(n, nullity);

            // null-space basis: right singular vectors of the zeroed singular values (rows rank … of Vᵀ)
            for (var i = 0; i < nullity; i++)
                basis.SetColumn(i, svd.VT.Row(rank + i));

            return basis;
        }

        /// <summary>
        /// Constructs a unit vector orthogonal to v: the seed is the standard basis vector eⱼ at the
        /// index j of the smallest |v̂ⱼ| of the unit vector v̂ = v/‖v‖₂ (the component direction
        /// farthest from v, which keeps the deflation well conditioned), then two successive
        /// deflations o ← o − (o·v̂)·v̂ are applied — the second pass removes the rounding residue of
        /// the first — and the result is normalized.
        /// </summary>
        /// <param name="v">A non-zero, finite vector of dimension at least 2.</param>
        /// <returns>A unit vector orthogonal to v.</returns>
        /// <exception cref="ArgumentException">Thrown when the dimension is below 2 or v is zero/non-finite.</exception>
        public static RealVector GetOrthogonalUnitVector(this RealVector v)
        {
            ArgumentNullException.ThrowIfNull(v);

            var n = v.Count;
            if (n < 2)
                throw new ArgumentException("A non-zero orthogonal vector exists only in dimension 2 or more.", nameof(v));

            var vNorm = v.L2Norm();
            if (!(vNorm > 0.0) || !double.IsFinite(vNorm))
                throw new ArgumentException("Vector must be non-zero and finite.", nameof(v));

            var unit = v.Divide(vNorm);

            // seed index: smallest |component| of v̂, the direction farthest from being parallel to v
            var minIndex = 0;
            var minVal = Math.Abs(unit[0]);
            for (var i = 1; i < n; i++)
            {
                var a = Math.Abs(unit[i]);
                if (a < minVal)
                {
                    minVal = a;
                    minIndex = i;
                }
            }

            var ortho = CreateVector.Dense<double>(n);
            ortho[minIndex] = 1.0;

            // two Gram–Schmidt deflation passes: the second cleans up the first pass's rounding error
            for (var pass = 0; pass < 2; pass++)
                ortho.Subtract(unit.Multiply(ortho.DotProduct(unit)), ortho);

            return ortho.Normalize(2);
        }

        /// <summary>
        /// Power iteration for the highest-weight singular-vector pair of a square matrix A: u is
        /// iterated by u⁺ ∝ Aᵀ·A·u and converges to the dominant right singular vector (the top
        /// eigenvector of Aᵀ·A), while v = A·u/‖A·u‖ is the corresponding left singular vector; the
        /// associated singular value σ₁ = ‖A·u‖ is the weight of the plane spanned by (u, v). The
        /// iteration starts from a fixed pseudo-random vector (seed 42) and stops once the sine of
        /// the angle between successive iterates, ‖u⁺ − (u·u⁺)·u‖, drops to ≤ tolerance. Returns the
        /// pair of zero vectors when the dimension is below 2, when A is the zero matrix, or when the
        /// iterate collapses (‖Aᵀ·A·u‖ ≤ ε·‖A‖²_F, or σ₁ ≤ n·ε·‖A‖_F after convergence).
        /// </summary>
        /// <param name="matrix">The square matrix A.</param>
        /// <param name="maxIterations">Maximum number of power iterations.</param>
        /// <param name="tolerance">Convergence threshold on the iterate sine.</param>
        /// <returns>The unit right and left singular vectors (u, v) of the dominant singular value.</returns>
        public static (RealVector u, RealVector v) ExtractHighestWeightPlane(this RealMatrix matrix, int maxIterations = 1000, double tolerance = Float64Utils.DefaultTolerance)
        {
            ArgumentNullException.ThrowIfNull(matrix);

            var dim = matrix.RowCount;
            var zeroVector = RealDenseVector.Build.Dense(dim);

            if (dim < 2)
                return (zeroVector, zeroVector);

            var scale = matrix.FrobeniusNorm();
            if (!double.IsFinite(scale))
                throw new ArgumentException("Matrix contains NaN or infinity.", nameof(matrix));

            if (scale == 0.0)
                return (zeroVector, zeroVector);

            var u = RealDenseVector.Build.Dense(dim);
            var uNext = RealDenseVector.Build.Dense(dim);
            var temp = RealDenseVector.Build.Dense(dim);

            // deterministic pseudo-random start vector, then normalized
            var rand = new Random(42);
            for (var i = 0; i < dim; i++)
                u[i] = rand.NextDouble() - 0.5;

            u.Divide(u.L2Norm(), u);

            var uValues = u.AsArray()!;
            var nextValues = uNext.AsArray()!;

            for (var iteration = 0; iteration < maxIterations; iteration++)
            {
                // one power step: u⁺ ∝ Aᵀ·(A·u)
                matrix.Multiply(u, temp);
                matrix.TransposeThisAndMultiply(temp, uNext);

                var norm = uNext.L2Norm();

                // iterate collapsed to a numerically zero singular value
                if (norm <= MachineEpsilon * scale * scale)
                    return (zeroVector, zeroVector);

                uNext.Divide(norm, uNext);

                // fix the sign so successive iterates do not flip
                var dot = u.DotProduct(uNext);
                if (dot < 0.0)
                {
                    uNext.Negate(uNext);
                    dot = -dot;
                }

                // sine of the angle between successive iterates
                var sineSq = 0.0;
                for (var i = 0; i < dim; i++)
                {
                    var d = nextValues[i] - dot * uValues[i];
                    sineSq += d * d;
                }

                uNext.CopyTo(u);

                if (Math.Sqrt(sineSq) <= tolerance)
                    break;
            }

            // converged u is the right singular vector; the left one is v = A·u/σ₁
            var v = RealDenseVector.Build.Dense(dim);
            matrix.Multiply(u, v);

            var weight = v.L2Norm();
            // σ₁ numerically zero relative to ‖A‖_F
            if (weight <= dim * MachineEpsilon * scale)
                return (zeroVector, zeroVector);

            v.Divide(weight, v);

            return (u, v);
        }
        
        
        
        /// <summary>
        /// Computes the integer matrix power A^p for p ≥ 0 by binary (square-and-multiply) powering:
        /// ⌊log₂ p⌋ matrix squarings and popcount(p) − 1 matrix products. A⁰ is the identity matrix,
        /// dense or sparse to match the storage of A.
        /// </summary>
        /// <param name="matrix">The square matrix A.</param>
        /// <param name="power">The non-negative exponent p.</param>
        /// <returns>The power A^p.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when p is negative.</exception>
        /// <exception cref="ArgumentException">Thrown when A is not square.</exception>
        public static RealMatrix MatrixPower(this RealMatrix matrix, int power)
        {
            ArgumentNullException.ThrowIfNull(matrix);

            if (power < 0)
                throw new ArgumentOutOfRangeException(nameof(power), power, "Negative powers are not supported here; use IntegerPowerOfMatrix.");

            var n = matrix.RowCount;
            if (matrix.ColumnCount != n)
                throw new ArgumentException("Matrix must be square.", nameof(matrix));

            // p = 0 ⇒ the identity, matching the storage kind of A
            if (power == 0)
                return matrix is RealDenseMatrix
                    ? RealDenseMatrix.CreateIdentity(n)
                    : RealSparseMatrix.CreateIdentity(n);

            RealMatrix? result = null;
            var baseMatrix = matrix;

            // process the bits of p from least to most significant
            while (true)
            {
                // current bit set: multiply the accumulated power of the base into the result
                if ((power & 1) == 1)
                    result = result is null ? baseMatrix.Clone() : result * baseMatrix;

                power >>= 1;
                if (power == 0)
                    break;

                // square the base for the next bit
                baseMatrix = baseMatrix * baseMatrix;
            }

            return result!;
        }

        /// <summary>
        /// Computes the Moore–Penrose pseudo-inverse of a symmetric matrix from its eigendecomposition
        /// A = V·Λ·Vᵀ as A⁺ = V·Λ⁺·Vᵀ: eigenvalues with |λ| ≤ max(tolerance, n·ε)·|λ|max are treated as
        /// zero (a relative threshold, so A⁺(c·A) = A⁺(A)/c holds for any scale c), the remaining
        /// columns of V are scaled by 1/λ, and the final product is re-symmetrized. Returns the zero
        /// matrix when all eigenvalues are numerically zero.
        /// </summary>
        /// <param name="symmetricMatrix">The symmetric matrix A.</param>
        /// <param name="tolerance">Relative zero threshold factor for the eigenvalues.</param>
        /// <returns>The pseudo-inverse A⁺.</returns>
        /// <exception cref="ArgumentException">Thrown when A is not square or contains non-finite entries.</exception>
        public static RealMatrix SymmetricPseudoInverse(this RealMatrix symmetricMatrix, double tolerance = Float64Utils.DefaultTolerance)
        {
            ArgumentNullException.ThrowIfNull(symmetricMatrix);

            var n = symmetricMatrix.RowCount;
            if (symmetricMatrix.ColumnCount != n)
                throw new ArgumentException("Matrix must be square.", nameof(symmetricMatrix));

            if (n == 0)
                return new RealDenseMatrix(0, 0);

            Debug.Assert(symmetricMatrix.IsNearSymmetric(tolerance));

            var evd = symmetricMatrix.Evd(Symmetricity.Symmetric);
            var v = evd.EigenVectors;
            var d = evd.EigenValues;

            // |λ|max over all eigenvalues
            var maxEigenValue = 0.0;
            for (var j = 0; j < n; j++)
                maxEigenValue = Math.Max(maxEigenValue, Math.Abs(d[j].Real));

            if (!double.IsFinite(maxEigenValue))
                throw new ArgumentException("Matrix contains NaN or infinity.", nameof(symmetricMatrix));

            if (maxEigenValue == 0.0)
                return new RealDenseMatrix(n, n);

            // relative rank threshold for the eigenvalues
            var threshold = Math.Max(tolerance, n * MachineEpsilon) * maxEigenValue;

            // W = V·Λ⁺: scale column j by 1/λⱼ, or clear it when λⱼ is numerically zero
            var w = RealDenseMatrix.OfMatrix(v);
            var wValues = w.Values;
            for (var j = 0; j < n; j++)
            {
                var lambda = d[j].Real;
                var scale = Math.Abs(lambda) > threshold ? 1.0 / lambda : 0.0;

                var column = wValues.AsSpan(j * n, n);
                if (scale == 0.0)
                    column.Clear();
                else
                    for (var i = 0; i < n; i++)
                        column[i] *= scale;
            }

            var result = RealDenseMatrix.OfMatrix(w.TransposeAndMultiply(v));

            // re-symmetrize: average the product with its transpose to remove rounding asymmetry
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
        /// Computes the simple eigen-subspaces of a 4×4 matrix: eigenvalues λ ≈ 1 are skipped (they
        /// span the fixed, identity part of the map); each remaining eigenvector spans a simple
        /// eigen-subspace (a line for a real λ, a plane for a complex-conjugate pair); empty
        /// subspaces are dropped, the rest is ordered by decreasing subspace dimension, and any
        /// subspace nearly contained in an already-kept one is removed.
        /// </summary>
        /// <param name="matrix">The 4×4 matrix.</param>
        /// <returns>The simple eigen-subspaces, largest first.</returns>
        public static IReadOnlyList<LinFloat64SimpleEigenSubspace4D> GetSimpleEigenSubspaces(this SquareMatrix4 matrix)
        {
            var list1 = new List<LinFloat64SimpleEigenSubspace4D>();

            // complex eigendecomposition
            var sysExpr = matrix.GetComplexMatrix().Evd();
            var count = sysExpr.EigenValues.Count;

            for (var j = 0; j < count; j++)
            {
                var eigenValue = sysExpr.EigenValues[j];

                // skip λ ≈ 1: the fixed (identity) part of the map
                if (eigenValue.IsNearOne())
                    continue;

                var eigenVector = sysExpr.EigenVectors.Column(j);

                // eigen-subspace of λ: a line for real λ, a plane for a complex-conjugate pair
                var subspace = new LinFloat64SimpleEigenSubspace4D(
                    eigenValue,
                    eigenVector
                );

                // keep only non-empty subspaces
                if (subspace.VSpaceDimensions > 0)
                    list1.Add(subspace);
            }

            if (list1.Count == 0)
                return list1;

            // order by decreasing subspace dimension, largest first
            list1 = list1
                .OrderByDescending(s => s.SubspaceDimensions)
                .ToList();

            var subspaceList = new List<LinFloat64SimpleEigenSubspace4D>
            {
                list1[0]
            };

            // skip subspaces nearly contained in an already-kept one
            foreach (var subspace in list1.Skip(1))
            {
                if (subspaceList.Any(s => s.NearContains(subspace)))
                    continue;

                subspaceList.Add(subspace);
            }

            return subspaceList;
        }

        /// <summary>
        /// Computes the simple eigen-subspaces of an n×n matrix: eigenvalues λ ≈ 1 are skipped (they
        /// span the fixed, identity part of the map); each remaining eigenvector spans a simple
        /// eigen-subspace (a line for a real λ, a plane for a complex-conjugate pair); empty
        /// subspaces are dropped, the rest is ordered by decreasing subspace dimension, and any
        /// subspace nearly contained in an already-kept one is removed.
        /// </summary>
        /// <param name="matrix">The n×n matrix.</param>
        /// <returns>The simple eigen-subspaces, largest first.</returns>
        public static IReadOnlyList<LinFloat64SimpleEigenSubspace> GetSimpleEigenSubspaces(this RealMatrix matrix)
        {
            var list1 = new List<LinFloat64SimpleEigenSubspace>(matrix.RowCount);

            // complex eigendecomposition
            var sysExpr = matrix.ToComplex().Evd();
            var count = sysExpr.EigenValues.Count;

            for (var j = 0; j < count; j++)
            {
                var eigenValue = sysExpr.EigenValues[j];

                // skip λ ≈ 1: the fixed (identity) part of the map
                if (eigenValue.IsNearOne())
                    continue;

                var eigenVector = sysExpr.EigenVectors.Column(j);

                // eigen-subspace of λ: a line for real λ, a plane for a complex-conjugate pair
                var subspace = new LinFloat64SimpleEigenSubspace(
                    eigenValue,
                    eigenVector
                );

                // keep only non-empty subspaces
                if (subspace.VSpaceDimensions > 0)
                    list1.Add(subspace);
            }

            if (list1.Count == 0)
                return list1;

            // order by decreasing subspace dimension, largest first
            list1 = list1
                .OrderByDescending(s => s.SubspaceDimensions)
                .ToList();

            var subspaceList = new List<LinFloat64SimpleEigenSubspace>
            {
                list1[0]
            };

            // skip subspaces nearly contained in an already-kept one
            foreach (var subspace in list1.Skip(1))
            {
                if (subspaceList.Any(s => s.NearContains(subspace)))
                    continue;

                subspaceList.Add(subspace);
            }

            return subspaceList;
        }

        /// <summary>
        /// Computes a Sylvester inertia (congruence) transform of a symmetric matrix M: from the
        /// eigendecomposition M = V·Λ·Vᵀ, each column j of the output P is the eigenvector vⱼ scaled
        /// by 1/√|λⱼ| when λⱼ is significant, and the unscaled orthonormal eigenvector when
        /// |λⱼ| ≤ zeroTolerance·|λ|max (a relative threshold). Then Pᵀ·M·P = D is diagonal with
        /// entries sign(λⱼ) ∈ {−1, 0, +1}, whose counts give the inertia (n₊, n₀, n₋) of M.
        /// </summary>
        /// <param name="matrixM">The symmetric input matrix M.</param>
        /// <param name="zeroTolerance">Relative zero threshold on the eigenvalues, scaled by |λ|max.</param>
        /// <returns>The congruence matrix P and the diagonal inertia D with entries in {−1, 0, +1}.</returns>
        /// <exception cref="ArgumentException">Thrown when M is not square or contains non-finite entries.</exception>
        public static (RealMatrix P, RealVector D) ComputeInertiaTransform(this RealMatrix matrixM, double zeroTolerance = Float64Utils.DefaultTolerance)
        {
            ArgumentNullException.ThrowIfNull(matrixM);

            if (matrixM.RowCount != matrixM.ColumnCount)
                throw new ArgumentException("Matrix must be square.", nameof(matrixM));

            Debug.Assert(matrixM.IsNearSymmetric(zeroTolerance));

            var n = matrixM.RowCount;

            var evd = matrixM.Evd(Symmetricity.Symmetric);
            var eigenvalues = evd.EigenValues.Real();

            // |λ|max over all eigenvalues
            var maxAbs = 0.0;
            for (var i = 0; i < n; i++)
                maxAbs = Math.Max(maxAbs, Math.Abs(eigenvalues[i]));

            if (!double.IsFinite(maxAbs))
                throw new ArgumentException("Matrix contains NaN or infinity.", nameof(matrixM));

            // relative zero threshold for the eigenvalues
            var threshold = zeroTolerance * maxAbs;

            var p = RealDenseMatrix.OfMatrix(evd.EigenVectors);
            var pValues = p.Values;
            var dDiagonal = new double[n];

            for (var j = 0; j < n; j++)
            {
                var lambda = eigenvalues[j];

                // λ ≈ 0: D entry is 0 and the orthonormal eigenvector is kept unscaled
                if (Math.Abs(lambda) <= threshold)
                {
                    dDiagonal[j] = 0.0;
                    continue;
                }

                // significant λ: D entry is sign(λ), and scaling the column by 1/√|λ| makes Pᵀ·M·P give ±1
                dDiagonal[j] = lambda > 0 ? 1.0 : -1.0;

                var scale = 1.0 / Math.Sqrt(Math.Abs(lambda));
                var column = pValues.AsSpan(j * n, n);
                for (var i = 0; i < n; i++)
                    column[i] *= scale;
            }

            return (p, RealVector.Build.Dense(dDiagonal));
        }

        /// <summary>
        /// Product-form Denman–Beavers iteration for the principal square root: starting from
        /// M₀ = Y₀ = A, the updates Y ← ½·Y·(I + M⁻¹), M ← ½·I + ¼·(M + M⁻¹) converge quadratically
        /// with Y → A^½ and M → I. The iteration is accepted when ‖M − I‖₁ ≤ 4·n·ε, or, once the
        /// residual stagnates at rounding level, when the previous residual is ≤ √ε ≈ 1.5·10⁻⁸ (the
        /// attainable accuracy for an ill-conditioned A); stagnation at a larger residual signals an
        /// eigenvalue on the closed negative real axis and throws.
        /// </summary>
        /// <param name="a">The matrix A, with no eigenvalues on the closed negative real axis.</param>
        /// <param name="identity">The identity matrix of the same size as A.</param>
        /// <returns>The principal square root A^½.</returns>
        private static RealMatrix PrincipalSquareRoot(RealMatrix a, RealMatrix identity)
        {
            const int maxIterations = 100;
            // residual level at which stagnation is accepted: √ε ≈ 1.5e-8
            var stagnationAcceptance = Math.Sqrt(MachineEpsilon);

            var n = a.RowCount;
            // convergence tolerance on ‖M − I‖₁
            var tolerance = 4.0 * n * MachineEpsilon;

            var y = a.Clone();
            var m = a.Clone();
            var previous = double.PositiveInfinity;

            for (var iteration = 0; iteration < maxIterations; iteration++)
            {
                // a singular M-iterate means no principal square root exists
                RealMatrix mInverse;
                try
                {
                    mInverse = m.Inverse();
                }
                catch (Exception e) when (e is not OutOfMemoryException)
                {
                    throw new InvalidOperationException(
                        "The matrix has no principal logarithm: a square-root iterate is singular.", e);
                }

                // product-form updates: Y ← ½·Y·(I + M⁻¹), M ← ½·I + ¼·(M + M⁻¹)
                var yNext = (y * (identity + mInverse)).Multiply(0.5);
                var mNext = identity.Multiply(0.5) + (m + mInverse).Multiply(0.25);

                var residual = (mNext - identity).L1Norm();
                if (!double.IsFinite(residual))
                    throw new InvalidOperationException(
                        "The matrix has no principal logarithm: a square-root iterate is singular.");

                if (residual <= tolerance)
                    return yNext;

                if (residual >= previous)
                {
                    // rounding level reached: the previous iterate is the more accurate one
                    if (previous <= stagnationAcceptance)
                        return y;

                    // Denman–Beavers decreases monotonically in the quadratic phase, so persistent
                    // stagnation means an eigenvalue on the closed negative real axis
                    if (iteration >= 20)
                        break;
                }

                y = yNext;
                m = mNext;
                previous = residual;
            }

            throw new InvalidOperationException(
                "The matrix has no principal logarithm: the square-root iteration did not converge " +
                "(eigenvalue on the closed negative real axis?).");
        }
        
        
        // <summary>
        // Upper bound on the singular-value noise that the residual computation can add to a
        // direction whose true principal sine is zero. The residual is a k_large-term product of
        // O(1) orthonormal entries followed by one subtraction, so each entry carries at most
        // ~(k_large + 1)/2 rounding units, and the spectral-norm perturbation of an n × k matrix
        // of such noise is bounded by (√n + √k)·(k_large + 1)/2·eps; the factor 8 absorbs
        // accumulation-order differences between BLAS back-ends. Measured on shared pairs:
        // ~5e-17 median, ~1.5e-16 worst for n ≤ 11 — two orders above the actual noise and three
        // orders below the smallest angle (1e-12) that the accuracy evaluator constructs.
        // </summary>
        private static double PrincipalSineNoiseFloor(int spaceDimensions, int angleCount, int largeBasisCount)
            => 8.0 * (Math.Sqrt(spaceDimensions) + 
                      Math.Sqrt(angleCount)) * (largeBasisCount + 1) * Float64Utils.MachineEpsilon;

        /// <summary>
        /// Computes the principal angles 0 ≤ θ₁ ≤ ⋯ ≤ θ_k ≤ π/2 between the subspaces spanned by two
        /// Euclidean-orthonormal bases (Knyazev–Argentati method): with (Q_small, Q_large) the bases
        /// ordered by column count and C = Q_largeᵀ·Q_small, the cosines are the singular values of C
        /// and the sines are the singular values of the residual Q_small − Q_large·C, refined by one
        /// more projection pass so that the rounding error of C and of the product Q_large·C (all of
        /// which lies inside span(Q_large)) is removed before the second SVD. A direction shared by
        /// the two subspaces — a computed sine at the rounding-noise floor — is reported as an angle
        /// of exactly zero, the same convention the indefinite metric branch already uses. Two lines
        /// take an exact half-angle shortcut, θ = 2·asin(‖b ∓ a‖/2), accurate to relative eps on all
        /// of [0, π/2]. Each angle is otherwise recovered from its sine (arcsin) when cos²θ ≥ ½ —
        /// the regime where the sine is the better conditioned quantity — and from its cosine
        /// (arccos) otherwise. The k = smaller column count angles are returned in ascending order;
        /// an empty basis yields an empty result. Cost O(n·k_large·k_small), about 5/3 of the old
        /// constant because of the refinement pass.
        /// </summary>
        /// <param name="qa">Matrix whose columns form the first orthonormal basis.</param>
        /// <param name="qb">Matrix whose columns form the second orthonormal basis.</param>
        /// <returns>The principal angles between span(Qa) and span(Qb), ascending.</returns>
        public static double[] EuclideanPrincipalAngles(this RealMatrix qa, RealMatrix qb)
        {
            // order the bases by column count, so k = min(k_a, k_b) angles are produced
            var (small, large) = qa.ColumnCount <= qb.ColumnCount ? (qa, qb) : (qb, qa);
            var k = small.ColumnCount;
            if (k == 0) return [];

            var n = small.RowCount;
            var kLarge = large.ColumnCount;

            // Two lines: ‖b ∓ a‖ is computed from the stored columns themselves (Sterbenz-exact
            // whenever the lines are close), and ‖b ∓ a‖ = 2·sin(θ/2) for unit vectors, so the
            // half-angle formula below carries full relative accuracy for every θ ∈ [0, π/2]
            // (its argument never exceeds sin(π/4) = √2/2, where arcsin is well conditioned).
            if (kLarge == 1)
            {
                var a = large.Column(0);
                var b = small.Column(0);
                var d = a.DotProduct(b) >= 0.0 ? b - a : b + a;
                return [2.0 * Math.Asin(Math.Min(1.0, d.L2Norm() / 2.0))];
            }

            // cosines of the principal angles: singular values of C = Q_largeᵀ·Q_small (descending)
            var cross = large.TransposeThisAndMultiply(small);
            var cosines = cross.Svd(false).S;

            // sines: singular values of the residual Q_small − Q_large·C (descending), after one
            // refinement pass. The first pass inherits the whole rounding error of the cross-Gram
            // through Q_large·C; that error — like the accumulation error of the product itself —
            // lies inside span(Q_large), and the second projection removes it, leaving only the
            // final entry-wise rounding of the subtraction (~eps per entry).
            var residual = small - large * cross;
            residual = residual - large * large.TransposeThisAndMultiply(residual);
            var sines = residual.Svd(false).S;

            var noise = PrincipalSineNoiseFloor(n, k, kLarge);
            var angles = new double[k];
            for (var i = 0; i < k; i++)
            {
                // i-th smallest angle: cosine at position i, sine at the mirrored position k−1−i
                var c = Math.Min(1.0, cosines[i]);
                var s = sines[k - 1 - i];

                // A direction shared by the two subspaces has sine 0; a computed singular value at
                // the noise floor is rounding junk, and reporting it as a ~1e-15 angle leaks noise
                // into gap, geodesic, chordal and Fréchet consumers (the indefinite metric branch
                // already zeroes exactly-shared directions; see GetPrincipalAngles).
                if (s <= noise) s = 0.0;
                else if (s > 1.0) s = 1.0;

                // cos²θ ≥ ½ ⇒ take θ from the sine; otherwise from the cosine
                angles[i] = c * c >= 0.5 ? Math.Asin(s) : Math.Acos(c);
            }

            return angles;
        }

        /// <summary>
        /// Computes sin θ_max, the sine of the largest principal angle between two subspaces of equal
        /// dimension given by Euclidean-orthonormal bases: it is the largest singular value of the
        /// residual Q_b − Q_a·(Q_aᵀ·Q_b), refined by one more projection pass (the refinement removes
        /// the rounding error of the projection coefficients, which lies inside span(Q_a)), clamped
        /// to at most 1. Two lines use the exact identity sin θ = ‖b ∓ a‖·√((1 + |a·b|)/2), accurate
        /// to relative eps even as θ → 0. When every direction is shared — the top singular value is
        /// at the rounding-noise floor — the result is exactly 0. sin θ_max = 1 exactly when some
        /// direction of one subspace is orthogonal to the entire other subspace (θ_max = π/2).
        /// </summary>
        /// <param name="qa">Matrix whose columns form the first orthonormal basis.</param>
        /// <param name="qb">Matrix whose columns form the second orthonormal basis.</param>
        /// <returns>The largest principal sine, in [0, 1].</returns>
        public static double LargestPrincipalSine(this RealMatrix qa, RealMatrix qb)
        {
            // Two lines: sin θ = ‖b ∓ a‖·√((1 + |a·b|)/2) is an exact identity for unit vectors and
            // is evaluated on the stored columns, so it stays accurate to relative eps as θ → 0.
            if (qa.ColumnCount == 1 && qb.ColumnCount == 1)
            {
                var a = qa.Column(0);
                var b = qb.Column(0);
                var s = a.DotProduct(b);
                var d = s >= 0.0 ? b - a : b + a;
                return Math.Min(1.0, d.L2Norm() * Math.Sqrt(0.5 * (1.0 + Math.Min(1.0, Math.Abs(s)))));
            }

            // residual of projecting Q_b off span(Q_a); its top singular value is sin θ_max
            var residual = qb - qa * qa.TransposeThisAndMultiply(qb);
            residual = residual - qa * qa.TransposeThisAndMultiply(residual);

            if (residual.ColumnCount == 0) return 0.0;

            var s1 = residual.Svd(false).S[0];

            // All directions shared: the top singular value is pure rounding noise ⇒ sin θ_max = 0.
            var noise = PrincipalSineNoiseFloor(qa.RowCount, Math.Min(qa.ColumnCount, qb.ColumnCount), qa.ColumnCount);
            return s1 <= noise ? 0.0 : Math.Min(1.0, s1);
        }
    }
}
