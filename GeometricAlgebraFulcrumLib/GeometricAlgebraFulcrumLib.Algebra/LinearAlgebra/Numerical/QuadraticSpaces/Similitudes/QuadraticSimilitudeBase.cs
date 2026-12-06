using System.Collections;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes
{
    using RealMatrix = Matrix<double>;
    using RealVector = Vector<double>;

    /// <summary>
    /// Metric-independent core of a similitude S = s·R₀R₁⋯R_{k−1}, a scalar multiple of a product of k reflections.
    /// It stores the reflection normals as the columns of a dense matrix and the scale s, and it exposes the
    /// sequence of normals as a read-only list. The metric-dependent operations are implemented in the derived
    /// <c>QuadraticSimilitude</c> class.
    /// </summary>
    public abstract class QuadraticSimilitudeBase(RealMatrix reflectionVectors, double scalingFactor) :
        IReadOnlyList<RealVector>
    {
        /// <summary>
        /// The reflection normals as a dense column-major matrix. The matrix is dense, because the numerical kernels read
        /// its column-major values directly. A sparse input is converted once, when the object is constructed.
        /// </summary>
        protected internal DenseMatrix ReflectionVectorsMatrix { get; } =
            DenseMatrix.OfMatrix(reflectionVectors ?? throw new ArgumentNullException(nameof(reflectionVectors)));

        /// <summary>
        /// The scale factor s of the similitude. It is checked once, when the object is constructed, and must be finite.
        /// </summary>
        public double ScalingFactor { get; } =
            double.IsFinite(scalingFactor)
                ? scalingFactor
                : throw new ArgumentException("Scaling factor must be finite.", nameof(scalingFactor));

        /// <summary>The numerical tolerance set of the space that owns this similitude.</summary>
        public abstract NumericalLinearAlgebraTolerances Tolerances { get; }

        /// <summary>The dimension n of the ambient space, which is the number of rows of the normal matrix.</summary>
        public int SpaceDimensions
            => ReflectionVectorsMatrix.RowCount;

        /// <summary>The number k of reflections, which is the number of normal vectors.</summary>
        public int Count
            => ReflectionVectorsMatrix.ColumnCount;

        /// <summary>
        /// True when the number of reflections k is even. Each reflection has determinant −1, so the isometry part
        /// then has determinant +1.
        /// </summary>
        public bool IsProperRotation
            => Count % 2 == 0;

        /// <summary>Returns the reflection normal nᵢ at the given index as a column of the normal matrix.</summary>
        /// <param name="index">The zero-based index of the normal.</param>
        public RealVector this[int index]
            => ReflectionVectorsMatrix.Column(index);

        /// <summary>Non-generic enumerator, which delegates to <see cref="GetEnumerator"/>.</summary>
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        /// <summary>
        /// Computes output ← scale·R₀R₁⋯R_{k−1}·input, with the last reflection applied first. The derived class
        /// implements the reflection kernel.
        /// </summary>
        /// <param name="input">The input vector.</param>
        /// <param name="output">The output vector.</param>
        /// <param name="scale">The scale to apply.</param>
        protected internal abstract void MapVectorCore(RealVector input, RealVector output, double scale);

        /// <summary>
        /// Computes output ← scale·R₀R₁⋯R_{k−1}·input for every column of the input matrix. The derived class implements the
        /// reflection kernel.
        /// </summary>
        /// <param name="input">The input matrix.</param>
        /// <param name="output">The output matrix.</param>
        /// <param name="scale">The scale to apply.</param>
        protected internal abstract void MapColumnVectorsCore(RealMatrix input, RealMatrix output, double scale);

        /// <summary>Returns a copy of the normal matrix, whose columns are the reflection normals.</summary>
        public RealMatrix GetReflectionVectorsMatrix()
        {
            return ReflectionVectorsMatrix.Clone();
        }

        /// <summary>Returns a copy of the reflection normal at the given index.</summary>
        /// <param name="index">The zero-based index of the normal.</param>
        public RealVector GetReflectionVector(int index)
        {
            return ReflectionVectorsMatrix.Column(index);
        }

        /// <summary>Enumerates the reflection normals as vectors, in index order.</summary>
        public IEnumerator<RealVector> GetEnumerator()
        {
            return ReflectionVectorsMatrix.EnumerateColumns().GetEnumerator();
        }

        /// <summary>Applies the similitude to a vector and returns a new vector holding the result.</summary>
        /// <param name="vector">The input vector.</param>
        public RealVector MapVector(RealVector vector)
        {
            var result = new DenseVector(vector.Count);
            MapVector(vector, result);
            return result;
        }

        /// <summary>Applies the similitude to a vector, writing the result into the output vector.</summary>
        /// <param name="input">The input vector.</param>
        /// <param name="output">The output vector; it may be the same instance as the input.</param>
        public void MapVector(RealVector input, RealVector output)
            => MapVectorCore(input, output, ScalingFactor);

        /// <summary>Applies the similitude to every column of a matrix and returns a new matrix holding the result.</summary>
        /// <param name="vector">The input matrix, whose columns are vectors.</param>
        public RealMatrix MapColumnVectors(RealMatrix vector)
        {
            var result = new DenseMatrix(vector.RowCount, vector.ColumnCount);
            MapColumnVectors(vector, result);
            return result;
        }

        /// <summary>Applies the similitude to every column of a matrix, writing the result into the output matrix.</summary>
        /// <param name="input">The input matrix, whose columns are vectors.</param>
        /// <param name="output">The output matrix, with the same shape as the input.</param>
        public void MapColumnVectors(RealMatrix input, RealMatrix output)
            => MapColumnVectorsCore(input, output, ScalingFactor);

        /// <summary>
        /// Returns the isometry part R = R₀R₁⋯R_{k−1}, which is the product of the reflections with the scale removed.
        /// It is defined for every scale, including zero. It is computed by applying the reflection kernel with scale one
        /// to the identity matrix.
        /// </summary>
        public RealMatrix GetIsometryMatrix()
        {
            var dim = SpaceDimensions;
            var result = new DenseMatrix(dim, dim);

            MapColumnVectorsCore(DenseMatrix.CreateIdentity(dim), result, 1.0);

            return result;
        }

        /// <summary>
        /// Returns the full similarity matrix S = s·R. The result equals the matrix obtained by applying the similitude
        /// with its own scale, bit for bit.
        /// </summary>
        public RealMatrix GetSimilarityMatrix()
        {
            var result = (DenseMatrix)GetIsometryMatrix();

            // Multiply each entry by s. The loop is skipped when s equals one.
            var scale = ScalingFactor;
            if (!scale.IsOne())
            {
                var values = result.Values;
                for (var i = 0; i < values.Length; i++)
                    values[i] *= scale;
            }

            return result;
        }

        /// <summary>
        /// True when the similitude is a rotation: its scale is one within tolerance, and its isometry part lies in the
        /// identity component. Both conditions are checked.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsRotation()
        {
            return ScalingFactor.IsNearOne(Tolerances.Zero) && IsScaledRotation();
        }

        /// <summary>
        /// True when the scale is positive and the isometry part is in the identity component. The derived class decides
        /// the precise test.
        /// </summary>
        public abstract bool IsScaledRotation();

        /// <summary>
        /// Returns the logarithm of the isometry part, as an isometry generator L with R = exp(L). Defined only for
        /// similitudes that are scaled rotations, and implemented by the derived class.
        /// </summary>
        public abstract RealMatrix GetLogarithmMatrix();
    }
}
