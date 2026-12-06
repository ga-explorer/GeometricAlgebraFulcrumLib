using System.Collections;
using System.Numerics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.BitManipulation;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;

using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;
using RealMatrix = Matrix<double>;

/// <summary>
/// A similitude S = s·R₀R₁⋯R_{k−1} in a Grassmann quadratic space, a scalar multiple of a product of k reflections.
/// Each reflection is the ordinary Householder reflection Rᵣ = I − 2·nᵣ·nᵣᵀ/‖nᵣ‖², because the metric is the identity.
/// Consequently every nonzero normal defines a reflection (there are no null directions), the co-normal M·nᵣ is the
/// normal itself, every reflection has determinant −1 with no negative-norm case, and the isometry part lies in the
/// identity component SO(n) exactly when the number of reflections is even.
/// The class stores the normals as the columns of a dense matrix, exposes them as a read-only list, and provides the
/// operations on vectors, subspaces, bivectors, the group operations, and the eigen-analysis of the isometry part.
/// </summary>
public sealed class GrassmannSimilitude : IReadOnlyList<RealVector>
{
    /// <summary>
    /// Validates the normals, then computes their rescaled form and their squared norms ‖u‖². For the identity metric
    /// a normal defines a reflection exactly when it is nonzero, so no null test is needed beyond the zero test.
    /// </summary>
    /// <param name="space">The Grassmann space that supplies the dimension.</param>
    /// <param name="normals">The normal matrix, one normal per column.</param>
    /// <returns>The rescaled normals and their squared norms.</returns>
    /// <exception cref="ArgumentException">The number of rows does not match the space dimension.</exception>
    /// <exception cref="InvalidOperationException">A normal contains NaN or infinity, or is zero.</exception>
    private static (double[] UnitNormals, double[] NormsSq) ValidateAndScaleNormals(GrassmannSpace space, DenseMatrix normals)
    {
        var dim = space.Dimensions;
        if (normals.RowCount != dim)
            throw new ArgumentException(
                $"Normal vectors matrix has {normals.RowCount} rows but the space has {dim} dimensions.",
                nameof(normals));

        var k = normals.ColumnCount;
        var values = normals.Values;

        // Reject any non-finite entry before doing any arithmetic on it.
        for (var i = 0; i < values.Length; i++)
            if (!double.IsFinite(values[i]))
                throw new InvalidOperationException($"Normal vector at index {i / dim} contains NaN/Infinity.");

        // Rescale each normal by a power of two, chosen so that its largest entry lies in [1, 2). The reflection
        // R = I − 2n·nᵀ/‖n‖² is invariant under n ↦ t·n for every t ≠ 0, so the rescaled normal defines the same map,
        // and the power-of-two factor is exact.
        var unit = new double[values.Length];
        var normsSq = new double[k];

        for (var r = 0; r < k; r++)
        {
            var offset = r * dim;

            var maxAbs = 0.0;
            for (var i = 0; i < dim; i++)
                maxAbs = Math.Max(maxAbs, Math.Abs(values[offset + i]));

            if (!(maxAbs > 0.0))
                throw new InvalidOperationException(
                    $"Normal vector at index {r} is zero. Reflections along zero vectors are undefined.");

            var exponent = Math.ILogB(maxAbs);
            for (var i = 0; i < dim; i++)
                unit[offset + i] = Math.ScaleB(values[offset + i], -exponent);

            // 1 ≤ ‖u‖² ≤ 4·dim, because the largest entry of u lies in [1, 2).
            var u = unit.AsSpan(offset, dim);
            normsSq[r] = SimilitudeAccuracy.CompensatedDot(u, u);
        }

        return (unit, normsSq);
    }

    /// <summary>Operator form of <see cref="Compose"/>: returns the product left · right.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GrassmannSimilitude operator *(GrassmannSimilitude left, GrassmannSimilitude right)
    {
        return left.Compose(right);
    }

    /// <summary>Returns left · right⁻¹, the quotient of two Grassmann similitudes.</summary>
    /// <exception cref="DivideByZeroException">The right operand has a zero scale and is not invertible.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GrassmannSimilitude operator /(GrassmannSimilitude left, GrassmannSimilitude right)
    {
        return left.Compose(right.GetInverse());
    }

    /// <summary>
    /// The normals, each rescaled by an exact power of two so that its largest entry lies in [1, 2). The column-major
    /// n×k array is read directly by the kernels. A reflection depends only on the direction of its normal, so the
    /// rescaling leaves every map unchanged.
    /// </summary>
    private readonly double[] _unitNormalValues;

    /// <summary>
    /// The squared norms ‖uᵣ‖² of the rescaled normals, with 1 ≤ ‖uᵣ‖² ≤ 4n. These values stay finite and bounded, even
    /// when the original normals have entries near 10⁻¹⁷⁰ or 10¹⁷⁰, where ‖nᵣ‖² would overflow or underflow.
    /// </summary>
    private readonly double[] _normsSq;

    /// <summary>The rescaled normals, as a column-major array.</summary>
    private double[] NormalValues => _unitNormalValues;

    /// <summary>
    /// The reflection normals as a dense column-major matrix. The matrix is dense, because the numerical kernels read its
    /// column-major values directly. A sparse input is converted once, when the object is constructed.
    /// </summary>
    internal DenseMatrix ReflectionVectorsMatrix { get; }

    /// <summary>
    /// The scale factor s of the similitude. It is checked once, when the object is constructed, and must be finite.
    /// </summary>
    public double ScalingFactor { get; }

    /// <summary>The Grassmann quadratic space that owns this similitude.</summary>
    public GrassmannSpace BaseSpace { get; }

    /// <summary>The numerical tolerances of the base space.</summary>
    public NumericalLinearAlgebraTolerances Tolerances => BaseSpace.Tolerances;

    /// <summary>The dimension n of the ambient space, which is the number of rows of the normal matrix.</summary>
    public int SpaceDimensions => ReflectionVectorsMatrix.RowCount;

    /// <summary>The number k of reflections, which is the number of normal vectors.</summary>
    public int Count => ReflectionVectorsMatrix.ColumnCount;

    /// <summary>
    /// True when the number of reflections k is even. Each reflection has determinant −1, so the isometry part
    /// then has determinant +1.
    /// </summary>
    public bool IsProperRotation => Count % 2 == 0;

    /// <summary>Returns the reflection normal nᵢ at the given index as a column of the normal matrix.</summary>
    /// <param name="index">The zero-based index of the normal.</param>
    public RealVector this[int index] => ReflectionVectorsMatrix.Column(index);

    /// <summary>
    /// Creates a Grassmann similitude S = s·R₀⋯R_{k−1} from a matrix of normals and a scale. Each normal must be finite
    /// and nonzero. Only the space creates these objects, so the constructor is internal.
    /// </summary>
    /// <param name="spaceBase">The Grassmann space that owns the similitude.</param>
    /// <param name="normalVectors">The reflection normals, one per column.</param>
    /// <param name="scalingFactor">The scale s, which must be finite.</param>
    internal GrassmannSimilitude(GrassmannSpace spaceBase, RealMatrix normalVectors, double scalingFactor)
    {
        ReflectionVectorsMatrix = DenseMatrix.OfMatrix(normalVectors ?? throw new ArgumentNullException(nameof(normalVectors)));
        ScalingFactor = double.IsFinite(scalingFactor)
            ? scalingFactor
            : throw new ArgumentException("Scaling factor must be finite.", nameof(scalingFactor));

        ArgumentNullException.ThrowIfNull(spaceBase);

        BaseSpace = spaceBase;
        (_unitNormalValues, _normsSq) = ValidateAndScaleNormals(spaceBase, ReflectionVectorsMatrix);
    }

    /// <summary>
    /// Applies the similitude to a vector, computing output ← scale·R₀⋯R_{k−1}·input with the last reflection applied
    /// first. When the output is a dense vector, the input is copied into it and the update runs in place. Otherwise the
    /// update runs on a temporary buffer, which is copied to the output afterwards.
    /// </summary>
    /// <param name="input">The input vector.</param>
    /// <param name="output">The output vector; it may be the same instance as the input.</param>
    /// <param name="scale">The scale to apply.</param>
    /// <exception cref="ArgumentException">The dimensions of the vectors do not match the space dimension.</exception>
    private void MapVectorCore(RealVector input, RealVector output, double scale)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);

        var dim = SpaceDimensions;
        if (input.Count != dim || output.Count != dim)
            throw new ArgumentException("Vector dimensions must match the space dimensions.");

        // Scratch buffer that carries the rounding errors. It is stack-allocated when the dimension is small.
        Span<double> err = dim <= SimilitudeAccuracy.MaxStackallocDoubles ? stackalloc double[dim] : new double[dim];

        if (output is DenseVector denseOutput)
        {
            // Copy the input into the output first, unless they are already the same instance.
            if (!ReferenceEquals(input, output))
                input.CopyTo(output);

            SimilitudeAccuracy.ApplyVersorInPlace(denseOutput.Values.AsSpan(0, dim), err, NormalValues, NormalValues, _normsSq, scale);
            return;
        }

        // General path for vectors that are not dense: work on an array and copy the result back.
        var buffer = input.ToArray();
        SimilitudeAccuracy.ApplyVersorInPlace(buffer, err, NormalValues, NormalValues, _normsSq, scale);
        for (var j = 0; j < dim; j++) output[j] = buffer[j];
    }

    /// <summary>
    /// Applies the similitude to every column of a matrix, computing output ← scale·R₀⋯R_{k−1}·input for each column.
    /// For a dense output the columns are updated in place. Otherwise each column is copied through a temporary buffer.
    /// </summary>
    /// <param name="input">The input matrix, whose columns are vectors.</param>
    /// <param name="output">The output matrix, with the same shape as the input.</param>
    /// <param name="scale">The scale to apply.</param>
    /// <exception cref="ArgumentException">The matrix dimensions do not match the space dimension.</exception>
    private void MapColumnVectorsCore(RealMatrix input, RealMatrix output, double scale)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);

        var n = SpaceDimensions;
        var k = input.ColumnCount;

        if (input.RowCount != n || output.RowCount != n || output.ColumnCount != k)
            throw new ArgumentException("Matrix dimensions must match the space dimensions.");

        Span<double> err = n <= SimilitudeAccuracy.MaxStackallocDoubles ? stackalloc double[n] : new double[n];
        var normals = NormalValues;

        if (output is DenseMatrix denseOutput)
        {
            // Copy the input into the output first, unless they are already the same instance.
            if (!ReferenceEquals(input, output))
                input.CopyTo(output);

            // Apply the versor to each column of the dense output, in place.
            var values = denseOutput.Values;
            for (var j = 0; j < k; j++)
                SimilitudeAccuracy.ApplyVersorInPlace(values.AsSpan(j * n, n), err, normals, NormalValues, _normsSq, scale);

            return;
        }

        // General path: copy each column into a temporary array, transform it, and write it back.
        var column = new double[n];
        for (var j = 0; j < k; j++)
        {
            for (var i = 0; i < n; i++) column[i] = input[i, j];
            SimilitudeAccuracy.ApplyVersorInPlace(column, err, normals, NormalValues, _normsSq, scale);
            for (var i = 0; i < n; i++) output[i, j] = column[i];
        }
    }

    /// <summary>Non-generic enumerator, which delegates to <see cref="GetEnumerator()"/>.</summary>
    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    /// <summary>
    /// True when the eigenvalue is real, meaning that |Im λ| ≤ Zero·max(1, |λ|).
    /// </summary>
    /// <param name="lambda">The eigenvalue to test.</param>
    private bool IsRealEigenvalue(Complex lambda)
        => Math.Abs(lambda.Imaginary) <= Tolerances.Zero * Math.Max(1.0, Complex.Abs(lambda));

    /// <summary>
    /// Splits an invariant subspace of complex eigenvalue pairs into invariant planes. The input is an orthonormal basis
    /// with m = 2p columns. The method forms p planes of the form span{x, A·x}, where each seed x is the remaining
    /// basis vector of largest norm, and the seeds are deflated by Grassmann two-pass Gram–Schmidt. Each plane is checked
    /// against the geometric tolerance, and a non-semisimple (Jordan) eigenspace has no such splitting and throws.
    /// </summary>
    /// <param name="map">The isometry matrix A.</param>
    /// <param name="basis">The orthonormal basis of the eigenspace, with m columns.</param>
    /// <param name="planes">The list to which the planes are added.</param>
    /// <exception cref="InvalidOperationException">The basis is dependent, a plane is degenerate, or the eigenspace is not semisimple.</exception>
    private void SplitIntoInvariantPlanes(RealMatrix map, RealMatrix basis, List<GrassmannSubspace> planes)
    {
        var n = basis.RowCount;
        var m = basis.ColumnCount;
        var seedTolerance = Math.Max(n * Float64Utils.MachineEpsilon, Tolerances.Rank);

        // Start with the basis columns as seeds.
        var seeds = new RealVector[m];
        for (var c = 0; c < m; c++)
            seeds[c] = basis.Column(c);

        var accepted = new List<RealVector>(m);

        for (var iteration = 0; iteration < m / 2; iteration++)
        {
            // Choose the seed x of largest norm among the remaining seeds, and normalise it to u₁.
            RealVector? x = null;
            var best = 0.0;
            foreach (var seed in seeds)
            {
                var norm = seed.L2Norm();
                if (norm > best)
                {
                    best = norm;
                    x = seed;
                }
            }

            if (x is null || !(best > seedTolerance))
                throw new InvalidOperationException("Could not split the eigenspace into invariant planes (dependent basis).");

            var u1 = x / best;
            var y = map * u1;
            var yNorm = y.L2Norm();

            // Orthogonalise y = A·u₁ against u₁ with two passes of Gram–Schmidt, which gives u₂.
            var u2 = y.Clone();
            for (var pass = 0; pass < 2; pass++)
                u2.Subtract(u1 * u1.DotProduct(u2), u2);

            // If u₂ is negligible compared with A·u₁, then x and A·x are parallel and the plane is degenerate.
            var u2Norm = u2.L2Norm();
            if (!(u2Norm > seedTolerance * yNorm))
                throw new InvalidOperationException("Degenerate invariant plane (x and Ax are parallel).");

            u2.Divide(u2Norm, u2);

            // Check that span{u₁, u₂} is invariant, meaning A·u₂ lies in span{u₁, u₂} to within the geometric tolerance.
            var au2 = map * u2;
            var residual = au2 - u1 * u1.DotProduct(au2) - u2 * u2.DotProduct(au2);
            if (!(residual.L2Norm() <= Tolerances.Geometric * Math.Max(au2.L2Norm(), yNorm)))
                throw new InvalidOperationException(
                    "The eigenspace is not semisimple; it has no splitting into invariant planes. " +
                    $"[m={m}, iteration={iteration}, residual={residual.L2Norm():E3}, " +
                    $"scale={Math.Max(au2.L2Norm(), yNorm):E3}, geometric={Tolerances.Geometric:E3}, " +
                    $"u2Norm={u2Norm:E3}, seedNorm={best:E3}]");

            // Record the plane as an orthonormal two-column basis, and mark u₁ and u₂ as accepted.
            var planeBasis = new DenseMatrix(n, 2);
            planeBasis.SetColumn(0, u1);
            planeBasis.SetColumn(1, u2);
            planes.Add(BaseSpace.Subspace(planeBasis, 1.0, assumeOrthonormal: true));

            accepted.Add(u1);
            accepted.Add(u2);

            // Remove the component along the new plane from every remaining seed, with two passes of Gram–Schmidt.
            for (var c = 0; c < m; c++)
            {
                var seed = seeds[c];
                for (var pass = 0; pass < 2; pass++)
                {
                    seed.Subtract(u1 * u1.DotProduct(seed), seed);
                    seed.Subtract(u2 * u2.DotProduct(seed), seed);
                }
            }
        }
    }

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
    /// True when the scale is positive and finite, and the isometry part lies in the identity component SO(n), that is,
    /// the number of reflections is even.
    /// </summary>
    public bool IsScaledRotation()
    {
        var scale = ScalingFactor;
        return scale > 0.0 && double.IsFinite(scale) && IsInIdentityComponent();
    }

    /// <summary>
    /// True when the isometry part lies in the identity component SO(n) of the orthogonal group. Every reflection of
    /// the identity metric has determinant −1, so this holds exactly when the number of reflections is even.
    /// </summary>
    public bool IsInIdentityComponent()
    {
        return Count % 2 == 0;
    }

    /// <summary>
    /// Returns the principal rotation angle θ of the isometry part, in [0, π]. The angle is computed from the skew and
    /// symmetric parts of the matrix, using atan2, for dimensions up to three. The angle has no cancellation for small
    /// values, and it avoids the O(√ε) error of the acos-of-trace formula near 0 and π. For larger dimensions the angle
    /// is the largest rotation rate in the logarithm.
    /// </summary>
    /// <returns>
    /// The angle in radians. The result is NaN when the number of reflections is odd, since an odd product is not a
    /// rotation. It is 0 for dimension 0 or 1.
    /// </returns>
    public double GetPrimaryRotationAngle()
    {
        // An odd number of reflections has determinant −1, so it is not a rotation and has no rotation angle.
        if (Count % 2 != 0) return double.NaN;

        var dim = SpaceDimensions;

        // In dimension 0 or 1 there is no nontrivial rotation.
        if (dim <= 1)
            return 0.0;

        if (dim <= 3)
        {
            var r = GetIsometryMatrix();

            // In dimension 2, R = [[c, −s], [s, c]], so sin θ and cos θ are read from the skew and symmetric parts.
            // The result is the absolute value, which lies in [0, π].
            if (dim == 2)
                return Math.Abs(Math.Atan2(0.5 * (r[1, 0] - r[0, 1]), 0.5 * (r[0, 0] + r[1, 1])));

            // In dimension 3, the skew part of R is sin θ times the unit axis, and the trace is 1 + 2 cos θ.
            // The sine is half the norm of the skew vector (sx, sy, sz), which is nonnegative.
            var sx = r[2, 1] - r[1, 2];
            var sy = r[0, 2] - r[2, 0];
            var sz = r[1, 0] - r[0, 1];
            var sin = 0.5 * Math.Sqrt(sx * sx + sy * sy + sz * sz);
            var cos = 0.5 * (r[0, 0] + r[1, 1] + r[2, 2] - 1.0);

            return Math.Atan2(sin, cos);
        }

        // In dimension four or more, the angle is the largest singular value of the logarithm, which is the
        // largest rotation rate among the planes. If the logarithm does not exist, the angle is taken to be π.
        try
        {
            var b = GetLogarithmMatrix();
            return b.Svd(false).S[0];
        }
        catch (InvalidOperationException)
        {
            return Math.PI;
        }
        catch (ArgumentException)
        {
            return Math.PI;
        }
    }

    /// <summary>
    /// True when the isometry part has a real bivector logarithm, meaning that <see cref="GetLogarithmMatrix"/> succeeds.
    /// The identity metric is definite and SO(n) is connected, so every scaled rotation has one.
    /// </summary>
    public bool HasBivectorLogarithm()
        => IsScaledRotation();

    /// <summary>
    /// Returns the logarithm L of the isometry part R, so that R = exp(L). The computation is delegated to the space,
    /// which uses one algorithm per metric. The method requires a scaled rotation, meaning a positive scale and an isometry
    /// part in the identity component.
    /// </summary>
    /// <exception cref="InvalidOperationException">The similitude is not a scaled rotation, so the real logarithm does not exist.</exception>
    public RealMatrix GetLogarithmMatrix()
    {
        if (!IsScaledRotation())
            throw new InvalidOperationException(
                "A real bivector logarithm needs a positive scaling factor and a transformation in the identity component.");

        return BaseSpace.BivectorMatrixFromRotorMatrix(GetIsometryMatrix());
    }

    /// <summary>
    /// Returns the bivector whose isometry generator is the logarithm of the isometry part, so that exp(B) gives the
    /// rotor R. The logarithm is computed by <see cref="GetLogarithmMatrix"/>.
    /// </summary>
    public GrassmannBivector GetLogarithmBivector()
    {
        var bivectorMatrix = GetLogarithmMatrix();

        return BaseSpace.Bivector(bivectorMatrix);
    }

    /// <summary>
    /// Returns the subspace that corresponds to the reflection hyperplane of the normal at the given index. The
    /// hyperplane is obtained from the normal as a subspace and then converted with the geometric-algebra undual.
    /// </summary>
    /// <param name="index">The zero-based index of the normal.</param>
    public GrassmannSubspace GetReflectionHyperplane(int index)
    {
        return BaseSpace.Subspace(ReflectionVectorsMatrix.Column(index).ToColumnMatrix()).GaUndual();
    }

    /// <summary>Returns the reflection hyperplanes of all normals, in index order.</summary>
    public GrassmannSubspace[] GetReflectionHyperplanes()
    {
        return Count.GetRange(i =>
            BaseSpace.Subspace(ReflectionVectorsMatrix.Column(i).ToColumnMatrix()).GaUndual()
        ).ToArray();
    }

    /// <summary>
    /// Returns a similitude with the same map and each normal scaled to unit length, nᵣ / ‖nᵣ‖. The
    /// constructor guarantees that every normal is nonzero, so the division is always defined. The map does not change,
    /// because each reflection depends only on the direction of its normal.
    /// </summary>
    public GrassmannSimilitude NormalizeReflections()
    {
        var dim = SpaceDimensions;
        var k = Count;

        var result = new DenseMatrix(dim, k);
        var dst = result.Values;
        var src = NormalValues;

        for (var r = 0; r < k; r++)
        {
            // Scale factor 1/‖uᵣ‖ for the rescaled normal, which is applied to every entry of the column.
            var factor = 1.0 / Math.Sqrt(_normsSq[r]);
            var offset = r * dim;

            for (var i = 0; i < dim; i++)
                dst[offset + i] = src[offset + i] * factor;
        }

        return BaseSpace.Similitude(result, ScalingFactor);
    }

    /// <summary>
    /// Conjugates this similitude by the reflection in the hyperplane orthogonal to the given vector, computing
    /// R_m·S·R_m⁻¹. Each normal nⱼ is mapped to R_m·nⱼ, and the scale is unchanged.
    /// </summary>
    /// <param name="normalVector">The normal m of the hyperplane.</param>
    /// <exception cref="ArgumentException">The vector's dimension does not match the space dimension.</exception>
    public GrassmannSimilitude ReflectInHyperplane(RealVector normalVector)
    {
        ArgumentNullException.ThrowIfNull(normalVector);

        var dim = SpaceDimensions;
        if (normalVector.Count != dim)
            throw new ArgumentException("Normal vector dimension must match the space dimension.", nameof(normalVector));

        // The reflection R_m is a one-normal similitude with scale one. It is applied to every normal of this similitude.
        var reflection = BaseSpace.Similitude(normalVector.ToColumnMatrix(), 1.0);

        var mapped = new DenseMatrix(dim, Count);
        reflection.MapColumnVectorsCore(ReflectionVectorsMatrix, mapped, 1.0);

        return BaseSpace.Similitude(mapped, ScalingFactor);
    }

    /// <summary>
    /// Conjugates this similitude by the reflection in a subspace A, computing R_A·S·R_A⁻¹ with R_A = 2P − I, where P is
    /// the orthogonal projector onto A. Each normal nⱼ is mapped to R_A·nⱼ. When the subspace has dimension 0 or n, R_A is
    /// −I or I, and this method returns S unchanged.
    /// </summary>
    /// <param name="subspace">The subspace A.</param>
    /// <exception cref="ArgumentException">The subspace belongs to a different metric space.</exception>
    public GrassmannSimilitude ReflectInSubspace(GrassmannSubspace subspace)
    {
        ArgumentNullException.ThrowIfNull(subspace);

        if (!BaseSpace.IsSameMetric(subspace.BaseGrassmannSpace))
            throw new ArgumentException("Subspace must belong to the same metric space.", nameof(subspace));

        var k = subspace.SubspaceDimensions;
        if (k == 0 || k == SpaceDimensions)
            return BaseSpace.Similitude(ReflectionVectorsMatrix, ScalingFactor);

        return BaseSpace.Similitude(subspace.ReflectColumnVectors(ReflectionVectorsMatrix), ScalingFactor);
    }

    /// <summary>Returns a similitude with the same normals and the given scale.</summary>
    /// <param name="scalingFactor">The new scale.</param>
    public GrassmannSimilitude WithScalingFactor(double scalingFactor)
        => BaseSpace.Similitude(ReflectionVectorsMatrix, scalingFactor);

    /// <summary>
    /// Returns the image of a subspace under this similitude. The image of a k-blade under an invertible map is again a
    /// k-blade. When the scale is zero and k ≥ 1, the image is the zero blade.
    /// </summary>
    /// <param name="subspace">The subspace to map.</param>
    /// <exception cref="ArgumentException">The subspace belongs to a different metric space.</exception>
    public GrassmannSubspace MapSubspace(GrassmannSubspace subspace)
    {
        ArgumentNullException.ThrowIfNull(subspace);

        if (!BaseSpace.IsSameMetric(subspace.BaseGrassmannSpace))
            throw new ArgumentException("Subspace must belong to the same metric space.", nameof(subspace));

        var basis = subspace.BasisMatrix;
        var k = basis.ColumnCount;

        // A nonempty subspace is sent to the zero blade by a zero scale.
        if (k > 0 && ScalingFactor == 0.0)
            return BaseSpace.ScalarZero();

        // Map the basis vectors, then build the subspace from the image with the original weight.
        var mapped = new DenseMatrix(SpaceDimensions, k);
        MapColumnVectors(basis, mapped);

        var result = BaseSpace.Subspace(mapped, subspace.Weight, assumeOrthonormal: false);

        // If the image has lost dimension, the subspace is degenerate, and the zero blade is returned.
        return result.SubspaceDimensions == k ? result : BaseSpace.ScalarZero();
    }

    /// <summary>
    /// Maps a bivector by the outermorphism of this similitude, computing C ← s²·R·C·Rᵀ, where S = s·R is the similitude.
    /// The result is a new bivector.
    /// </summary>
    /// <param name="bivector">The bivector to map.</param>
    /// <exception cref="ArgumentException">The bivector belongs to a different metric space.</exception>
    public GrassmannBivector MapBivector(GrassmannBivector bivector)
    {
        ArgumentNullException.ThrowIfNull(bivector);

        if (!BaseSpace.IsSameMetric(bivector.BaseSpace))
            throw new ArgumentException("Bivector must belong to the same metric space.", nameof(bivector));

        // Copy the coefficients, update the copy in place with the reflection kernel, then wrap the result as a bivector.
        var result = DenseMatrix.OfMatrix(bivector.CoefficientsMatrix);
        SimilitudeAccuracy.MapBivectorInPlace(result.Values, SpaceDimensions, NormalValues, NormalValues, _normsSq, ScalingFactor);

        return BaseSpace.Bivector(result);
    }

    /// <summary>
    /// Conjugates the similitude given by the argument by this similitude. If this map is T and the argument is X, the
    /// result is T·X·T⁻¹ = s_X·(R_T·R_X·R_T⁻¹). The conjugation fails when the scale of T is zero, since T is then not invertible.
    /// </summary>
    /// <param name="transformation">The similitude X to conjugate.</param>
    /// <exception cref="DivideByZeroException">The scale of this similitude is zero.</exception>
    public GrassmannSimilitude MapSimilitude(GrassmannSimilitude transformation)
    {
        ArgumentNullException.ThrowIfNull(transformation);

        if (!BaseSpace.IsSameMetric(transformation.BaseSpace))
            throw new ArgumentException("Different metrics", nameof(transformation));

        if (ScalingFactor == 0.0)
            throw new DivideByZeroException("The similitude has a zero scaling factor and is not invertible.");

        // Map the normals of X by the isometry part of T, using scale one.
        var inputNormals = transformation.ReflectionVectorsMatrix;
        var mappedNormals = new DenseMatrix(SpaceDimensions, inputNormals.ColumnCount);
        MapColumnVectorsCore(inputNormals, mappedNormals, 1.0);

        return BaseSpace.Similitude(mappedNormals, transformation.ScalingFactor);
    }

    /// <summary>
    /// Composes this similitude with another, returning the product S₁·S₂. The normals of the first are followed by the
    /// normals of the second, and the scales are multiplied. The reflections of the first act last on any vector.
    /// </summary>
    /// <param name="other">The right-hand factor S₂ of the product S₁·S₂ (this object is S₁).</param>
    /// <exception cref="ArgumentException">The two similitudes belong to different metric spaces.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSimilitude Compose(GrassmannSimilitude other)
    {
        if (!BaseSpace.IsSameMetric(other.BaseSpace))
            throw new ArgumentException("Cannot compose maps from different metric spaces.");

        return BaseSpace.Similitude(
            ReflectionVectorsMatrix.Append(other.ReflectionVectorsMatrix),
            ScalingFactor * other.ScalingFactor
        );
    }

    /// <summary>
    /// Returns the inverse similitude. Each reflection is its own inverse, so (R₀⋯R_{k−1})⁻¹ = R_{k−1}⋯R₀. The method
    /// reverses the order of the normals and takes the reciprocal of the scale. Only a zero scale is singular.
    /// </summary>
    /// <exception cref="DivideByZeroException">The scale is zero.</exception>
    public GrassmannSimilitude GetInverse()
    {
        var scale = ScalingFactor;
        if (scale == 0.0)
            throw new DivideByZeroException("The similitude has a zero scaling factor and is not invertible.");

        var k = Count;
        var dim = SpaceDimensions;
        var reversed = new DenseMatrix(dim, k);

        // Copy the columns in reverse order.
        var src = ReflectionVectorsMatrix.Values;
        var dst = reversed.Values;
        for (var c = 0; c < k; c++)
            Array.Copy(src, c * dim, dst, (k - 1 - c) * dim, dim);

        return BaseSpace.Similitude(reversed, 1.0 / scale);
    }

    /// <summary>
    /// Returns the standard eigenspaces of the isometry part, keyed by eigenvalue. These are the eigenspaces of the
    /// ordinary eigenvalue problem, computed by the space.
    /// </summary>
    public Dictionary<Complex, GrassmannSubspace> GetStandardEigenspaces()
    {
        return BaseSpace.GetStandardEigenspaces(GetIsometryMatrix());
    }

    /// <summary>
    /// Returns the generalised eigenspaces of the isometry part, keyed by eigenvalue. These include the Jordan chains
    /// of a non-diagonalisable map.
    /// </summary>
    public Dictionary<Complex, GrassmannSubspace> GetGeneralizedEigenspaces()
    {
        return BaseSpace.GetGeneralizedEigenspaces(GetIsometryMatrix());
    }

    /// <summary>
    /// Returns the one-dimensional invariant subspaces of the isometry part that belong to real eigenvalues. Each
    /// eigenspace of dimension greater than one is split into its basis vectors.
    /// </summary>
    public List<GrassmannSubspace> GetInvariantVectorSubspaces()
    {
        var vectors = new List<GrassmannSubspace>();

        foreach (var (lambda, subspace) in GetStandardEigenspaces())
        {
            if (!IsRealEigenvalue(lambda))
                continue;

            if (subspace.SubspaceDimensions > 1)
                vectors.AddRange(subspace.BasisVectorsAsSubspaces());
            else
                vectors.Add(subspace);
        }

        return vectors;
    }

    /// <summary>
    /// Returns the two-dimensional invariant planes of the isometry part that belong to complex eigenvalue pairs. An
    /// eigenspace of dimension two is taken directly as a plane, and a larger one is split into planes.
    /// </summary>
    public List<GrassmannSubspace> GetInvariantBivectorSubspaces()
    {
        var planes = new List<GrassmannSubspace>();
        var isometry = GetIsometryMatrix();

        foreach (var (lambda, subspace) in BaseSpace.GetStandardEigenspaces(isometry))
        {
            if (IsRealEigenvalue(lambda))
                continue;

            // A complex eigenspace comes in conjugate pairs, so its dimension must be even.
            var dim = subspace.SubspaceDimensions;
            if (dim % 2 != 0)
                throw new InvalidOperationException("Complex eigenvalue subspace must be even-dimensional.");

            if (dim == 2)
            {
                planes.Add(subspace);
                continue;
            }

            SplitIntoInvariantPlanes(isometry, subspace.BasisMatrix, planes);
        }

        return planes;
    }

    /// <summary>
    /// Returns eigenpairs of the isometry part, taken from the standard eigenspaces. Only genuine eigenvectors are
    /// returned, so a map that is not diagonalisable yields fewer than n vectors.
    /// <para>
    /// For a real eigenvalue, each basis vector of its eigenspace is returned. For a complex pair a ± ib with b &gt; 0 on
    /// an invariant plane, the restriction R of the map to the plane is a 2×2 matrix. Its eigenvector for a + ib is
    /// w = v_re + i·v_im, and the list holds the pairs (a + ib, v_re) and (a − ib, v_im). The value b is computed as
    /// b = √(−(h² + r₁₂r₂₁)) with h = ½(r₁₁ − r₂₂). This form avoids the cancellation in √(det − a²).
    /// </para>
    /// </summary>
    /// <exception cref="InvalidOperationException">A complex eigenspace has odd dimension.</exception>
    public List<(Complex eigenvalue, RealVector vector)> GetEigenvectors()
    {
        var result = new List<(Complex, RealVector)>();

        var matrix = GetIsometryMatrix();
        var subspaces = BaseSpace.GetStandardEigenspaces(matrix);

        foreach (var (lambda, subspace) in subspaces)
        {
            var subspaceBasis = subspace.BasisMatrix;

            // Real eigenvalue: each basis column is a real eigenvector.
            if (IsRealEigenvalue(lambda))
            {
                for (var i = 0; i < subspaceBasis.ColumnCount; i++)
                    result.Add((lambda, subspaceBasis.Column(i)));

                continue;
            }

            // Complex eigenvalue: the eigenspace must be even-dimensional, because it is made of invariant planes.
            if (subspaceBasis.ColumnCount % 2 != 0)
                throw new InvalidOperationException("Expected an even-dimensional subspace for complex eigenvalues.");

            IEnumerable<RealMatrix> planeBases;
            if (subspaceBasis.ColumnCount == 2)
            {
                planeBases = [subspaceBasis];
            }
            else
            {
                var planes = new List<GrassmannSubspace>(subspaceBasis.ColumnCount / 2);
                SplitIntoInvariantPlanes(matrix, subspaceBasis, planes);
                planeBases = planes.Select(p => p.BasisMatrix);
            }

            foreach (var localBasis in planeBases)
            {
                // Restriction R = Pᵀ·A·P of the map to the invariant plane, whose columns form an orthonormal basis.
                var matrixR = localBasis.TransposeThisAndMultiply(matrix) * localBasis;

                var r11 = matrixR[0, 0];
                var r12 = matrixR[0, 1];
                var r21 = matrixR[1, 0];
                var r22 = matrixR[1, 1];

                // The eigenvalues of R are a ± ib, where a is the mean of the diagonal and b comes from h = (r11 − r22)/2.
                var a = 0.5 * (r11 + r22);
                var h = 0.5 * (r11 - r22);
                var b = Math.Sqrt(Math.Max(0.0, -Math.FusedMultiplyAdd(h, h, r12 * r21)));

                // Eigenvector of R for a + ib. Use (r12, a + ib − r11) or (a + ib − r22, r21), whichever has the larger
                // off-diagonal entry, to avoid cancellation. Its real and imaginary parts are vRealLocal and vImagLocal.
                RealVector vRealLocal;
                RealVector vImagLocal;

                if (Math.Abs(r12) >= Math.Abs(r21))
                {
                    vRealLocal = DenseVector.Build.Dense([r12, -h]);          // a − r11 = −h
                    vImagLocal = DenseVector.Build.Dense([0.0, b]);
                }
                else
                {
                    vRealLocal = DenseVector.Build.Dense([h, r21]);           // a − r22 = h
                    vImagLocal = DenseVector.Build.Dense([b, 0.0]);
                }

                // Normalise the pair jointly, so that the combined norm of the real and imaginary parts is one.
                var norm = Math.Sqrt(vRealLocal.DotProduct(vRealLocal) + vImagLocal.DotProduct(vImagLocal));
                if (norm > 0)
                {
                    vRealLocal = vRealLocal / norm;
                    vImagLocal = vImagLocal / norm;
                }

                // Map the local vectors back to the ambient space through the plane basis.
                result.Add((new Complex(a, b), localBasis * vRealLocal));
                result.Add((new Complex(a, -b), localBasis * vImagLocal));
            }
        }

        return result;
    }

    /// <summary>
    /// True when the subspace is invariant under the isometry part. The test uses scale one, so the result does not depend
    /// on the scale. The subspace is invariant when the image of its orthonormal basis lies in the span of that basis, to
    /// within a relative threshold.
    /// </summary>
    /// <param name="subspace">The subspace to test.</param>
    /// <exception cref="ArgumentException">The subspace belongs to a different metric space.</exception>
    public bool IsInvariantSubspace(GrassmannSubspace subspace)
    {
        ArgumentNullException.ThrowIfNull(subspace);

        if (!BaseSpace.IsSameMetric(subspace.BaseGrassmannSpace))
            throw new ArgumentException("Subspace must belong to the same metric space.", nameof(subspace));

        var k = subspace.SubspaceDimensions;
        var n = SpaceDimensions;

        // The zero and whole spaces are always invariant.
        if (k == 0 || k == n)
            return true;

        // The basis is Grassmann-orthonormal. Map it, then measure how far the image lies outside the span.
        var q = subspace.BasisMatrix;

        var mappedQ = new DenseMatrix(n, k);
        MapColumnVectorsCore(q, mappedQ, 1.0);

        var rejection = mappedQ - q * q.TransposeThisAndMultiply(mappedQ);

        return rejection.FrobeniusNorm() <= Tolerances.Geometric * mappedQ.FrobeniusNorm();
    }
}
