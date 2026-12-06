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
/// A similitude S = s·R₀R₁⋯R_{k−1} in a quadratic space with metric M, where each reflection is
/// Rᵣ = I − 2·nᵣ·nᵣᵀM/⟨nᵣ, nᵣ⟩. The class holds the normals in a rescaled form, and it implements the reflection kernels,
/// the operations on vectors, subspaces, and bivectors, the group operations, and the eigen-analysis of the isometry part.
/// </summary>
/// <typeparam name="TSpace">The quadratic space type.</typeparam>
/// <typeparam name="TSubspace">The subspace type of that space.</typeparam>
/// <typeparam name="TBivector">The bivector type of that space.</typeparam>
/// <typeparam name="TSimilitude">The concrete similitude type, returned by operations that produce similitudes.</typeparam>
public abstract class QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude> :
    QuadraticSimilitudeBase
    where TSpace : QuadraticSpace<TSpace, TSubspace, TBivector, TSimilitude>
    where TSubspace : QuadraticSubspace<TSpace, TSubspace, TBivector, TSimilitude>
    where TBivector : QuadraticBivector<TSpace, TSubspace, TBivector, TSimilitude>
    where TSimilitude : QuadraticSimilitude<TSpace, TSubspace, TBivector, TSimilitude>
{
    /// <summary>
    /// Validates the normals, then computes their rescaled form, their co-normals M·u, and their squared norms ⟨u, u⟩.
    /// </summary>
    /// <param name="space">The quadratic space that supplies the metric and tolerances.</param>
    /// <param name="normals">The normal matrix, one normal per column.</param>
    /// <returns>The rescaled normals, the co-normals, and the squared norms.</returns>
    /// <exception cref="ArgumentException">The number of rows does not match the space dimension.</exception>
    /// <exception cref="InvalidOperationException">A normal contains NaN or infinity, or is zero, or is null or light-like.</exception>
    private static (double[] UnitNormals, double[] CoNormals, double[] NormsSq) ValidateAndWeightNormals(TSpace space, DenseMatrix normals)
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
        // R = I − 2n·nᵀM/⟨n,n⟩ is invariant under n ↦ t·n for every t ≠ 0, so the rescaled normal defines the same map.
        // Power-of-two scaling is exact for normal-range entries, so well-scaled inputs give bit-identical results.
        // Entries far below the largest one may flush to zero, which changes nothing at double precision.
        var unit = new double[values.Length];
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
        }

        var unitNormals = new DenseMatrix(dim, k, unit);

        // Co-normals M·uᵣ. For the Euclidean metric M = I, so the co-normals are the normals themselves.
        var coNormals = k == 0 || space.IsEuclidean
            ? unit
            : QuadraticSpacesUtils.ColumnMajorValuesOf(space.GetMetricWeightedColumnVectors(unitNormals));

        var normsSq = new double[k];
        var mu = space.MetricEntryScale;
        var zero = space.Tolerances.Zero;

        for (var r = 0; r < k; r++)
        {
            var offset = r * dim;
            var u = unit.AsSpan(offset, dim);

            // ⟨u,u⟩ is bounded, with 1 ≤ ‖u‖² ≤ 4·dim, because the largest entry of u lies in [1, 2).
            var normSq = SimilitudeAccuracy.CompensatedDot(u, coNormals.AsSpan(offset, dim));
            var euclideanNorm = QuadraticSpacesUtils.SafeNorm(u);

            // Non-null test: |⟨u,u⟩| > Zero·μ·‖u‖². Dividing by ‖u‖² on both sides keeps the ratio invariant under
            // rescaling, so this is the same test as on the original normal.
            if (!double.IsFinite(normSq) || !(Math.Abs(normSq) / euclideanNorm / euclideanNorm > zero * mu))
                throw new InvalidOperationException(
                    $"Normal vector at index {r} is null/light-like or zero. Reflections along null vectors are undefined.");

            normsSq[r] = normSq;
        }

        return (unit, coNormals, normsSq);
    }

    /// <summary>
    /// The normals, each rescaled by an exact power of two so that its largest entry lies in [1, 2). The column-major
    /// n×k array is read directly by the kernels. A reflection depends only on the direction of its normal, so the
    /// rescaling leaves every map unchanged.
    /// </summary>
    private readonly double[] _unitNormalValues;

    /// <summary>
    /// The co-normals M·uᵣ, as a column-major n×k array. When the metric is the identity this is the same array as
    /// the normals.
    /// </summary>
    private readonly double[] _coNormalValues;

    /// <summary>
    /// The squared norms ⟨uᵣ, uᵣ⟩ of the rescaled normals. These values stay finite and bounded, even when the original
    /// normals have entries near 10⁻¹⁷⁰ or 10¹⁷⁰, where ⟨nᵣ, nᵣ⟩ would overflow or underflow.
    /// </summary>
    private readonly double[] _normsSq;

    /// <summary>The rescaled normals, as a column-major array.</summary>
    private double[] NormalValues => _unitNormalValues;

    /// <summary>The quadratic space that owns this similitude and supplies its metric.</summary>
    public TSpace BaseSpace { get; }

    /// <summary>The numerical tolerances of the base space.</summary>
    public override NumericalLinearAlgebraTolerances Tolerances
        => BaseSpace.Tolerances;

    /// <summary>
    /// Creates a similitude S = s·R₀⋯R_{k−1} from a matrix of normals and a scale. Each normal must be finite and non-null:
    /// |⟨n, n⟩| must exceed Zero·μ·‖n‖², where μ = max|Mᵢⱼ|. This is the same test used for reflections in subspaces and
    /// bivectors. The test runs on a power-of-two rescaling of each normal, which is exact and leaves the map unchanged,
    /// so normals whose squared norm would overflow or underflow are still accepted. For a Euclidean metric every
    /// nonzero normal is accepted.
    /// </summary>
    /// <param name="spaceBase">The quadratic space that supplies the metric and the tolerances.</param>
    /// <param name="normalVectors">The reflection normals, one per column.</param>
    /// <param name="scalingFactor">The scale s, which must be finite.</param>
    protected QuadraticSimilitude(TSpace spaceBase, Matrix<double> normalVectors, double scalingFactor)
        : base(normalVectors, scalingFactor)
    {
        ArgumentNullException.ThrowIfNull(spaceBase);

        BaseSpace = spaceBase;
        (_unitNormalValues, _coNormalValues, _normsSq) = ValidateAndWeightNormals(spaceBase, ReflectionVectorsMatrix);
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
    /// basis vector of largest norm, and the seeds are deflated by Euclidean two-pass Gram–Schmidt. Invariance of
    /// span{x, A·x} does not depend on the metric. Each plane is checked against the geometric tolerance, and a
    /// non-semisimple (Jordan) eigenspace has no such splitting and throws.
    /// </summary>
    /// <param name="map">The isometry matrix A.</param>
    /// <param name="basis">The orthonormal basis of the eigenspace, with m columns.</param>
    /// <param name="planes">The list to which the planes are added.</param>
    /// <exception cref="InvalidOperationException">The basis is dependent, a plane is degenerate, or the eigenspace is not semisimple.</exception>
    private void SplitIntoInvariantPlanes(RealMatrix map, RealMatrix basis, List<TSubspace> planes)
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

    /// <summary>
    /// Applies the similitude to a vector, computing output ← scale·R₀⋯R_{k−1}·input with the last reflection applied
    /// first. The result is written into the output. When the output is a dense vector, the input is copied into it and
    /// the update runs in place. Otherwise the update runs on a temporary buffer, which is copied to the output afterwards.
    /// </summary>
    /// <param name="input">The input vector.</param>
    /// <param name="output">The output vector; it may be the same instance as the input.</param>
    /// <param name="scale">The scale to apply.</param>
    /// <exception cref="ArgumentException">The dimensions of the vectors do not match the space dimension.</exception>
    protected internal sealed override void MapVectorCore(RealVector input, RealVector output, double scale)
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

            SimilitudeAccuracy.ApplyVersorInPlace(denseOutput.Values.AsSpan(0, dim), err, NormalValues, _coNormalValues, _normsSq, scale);
            return;
        }

        // General path for vectors that are not dense: work on an array and copy the result back.
        var buffer = input.ToArray();
        SimilitudeAccuracy.ApplyVersorInPlace(buffer, err, NormalValues, _coNormalValues, _normsSq, scale);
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
    protected internal sealed override void MapColumnVectorsCore(RealMatrix input, RealMatrix output, double scale)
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
                SimilitudeAccuracy.ApplyVersorInPlace(values.AsSpan(j * n, n), err, normals, _coNormalValues, _normsSq, scale);

            return;
        }

        // General path: copy each column into a temporary array, transform it, and write it back.
        var column = new double[n];
        for (var j = 0; j < k; j++)
        {
            for (var i = 0; i < n; i++) column[i] = input[i, j];
            SimilitudeAccuracy.ApplyVersorInPlace(column, err, normals, _coNormalValues, _normsSq, scale);
            for (var i = 0; i < n; i++) output[i, j] = column[i];
        }
    }

    /// <summary>Counts the reflections whose normals have negative squared norm.</summary>
    protected int CountNegativeNormReflections()
    {
        var count = 0;
        foreach (var normSq in _normsSq)
            if (normSq < 0.0) count++;

        return count;
    }

    /// <summary>
    /// True when the scale is positive and finite, and the isometry part lies in the identity component. The identity
    /// component is characterised by an even number of reflections, with an even number of them along negative-norm
    /// normals.
    /// </summary>
    public sealed override bool IsScaledRotation()
    {
        var scale = ScalingFactor;
        return scale > 0.0 && double.IsFinite(scale) && IsInIdentityComponent();
    }

    /// <summary>
    /// True when the isometry part lies in the identity component of the orthogonal group. This holds when the number of
    /// reflections is even, and the number of reflections along negative-norm normals is also even.
    /// </summary>
    public bool IsInIdentityComponent()
    {
        return Count % 2 == 0 && CountNegativeNormReflections() % 2 == 0;
    }

    /// <summary>
    /// True when the isometry part has a real bivector logarithm, meaning that <see cref="GetLogarithmMatrix"/> succeeds.
    /// This is the same test the space uses, so the similitude and space paths agree. For a definite metric the answer is
    /// always true. Otherwise the logarithm is computed, exponentiated back, and compared with the original isometry.
    /// </summary>
    public bool HasBivectorLogarithm()
    {
        if (!IsScaledRotation())
            return false;

        if (BaseSpace.IsPositiveDefinite || BaseSpace.IsNegativeDefinite)
            return true;

        // Compute the logarithm, exponentiate it, and compare the result with the isometry within the geometric tolerance.
        var rotor = GetIsometryMatrix();
        try
        {
            var log = GetLogarithmMatrix();
            var back = BaseSpace.ExpOfIsometryGeneratorCore(log);
            var scale = Math.Max(1.0, rotor.FrobeniusNorm());
            return (back - rotor).FrobeniusNorm() <= Tolerances.Geometric * scale;
        }
        catch (InvalidOperationException) { return false; }
        catch (ArgumentException) { return false; }
    }

    /// <summary>
    /// Returns the logarithm L of the isometry part R, so that R = exp(L). The computation is delegated to the space,
    /// which uses one algorithm per metric. The method requires a scaled rotation, meaning a positive scale and an isometry
    /// part in the identity component.
    /// </summary>
    /// <exception cref="InvalidOperationException">The similitude is not a scaled rotation, so the real logarithm does not exist.</exception>
    public sealed override RealMatrix GetLogarithmMatrix()
    {
        if (!IsScaledRotation())
            throw new InvalidOperationException(
                "A real bivector logarithm needs a positive scaling factor and a transformation in the identity component.");

        return BaseSpace.BivectorIsometryGeneratorMatrixFromRotorMatrix(GetIsometryMatrix());
    }

    /// <summary>
    /// Returns the bivector whose isometry generator is the logarithm of the isometry part, so that exp(B) gives the
    /// rotor R. The logarithm is computed by <see cref="GetLogarithmMatrix"/>.
    /// </summary>
    public TBivector GetLogarithmBivector()
    {
        var bivectorMatrix = GetLogarithmMatrix();

        return BaseSpace.BivectorFromIsometryGeneratorMatrix(bivectorMatrix);
    }

    /// <summary>
    /// Returns the subspace that corresponds to the reflection hyperplane of the normal at the given index. The
    /// hyperplane is obtained from the normal as a subspace and then converted with the geometric-algebra undual.
    /// </summary>
    /// <param name="index">The zero-based index of the normal.</param>
    public TSubspace GetReflectionHyperplane(int index)
    {
        return BaseSpace.Subspace(ReflectionVectorsMatrix.Column(index).ToColumnMatrix()).GaUndual();
    }

    /// <summary>Returns the reflection hyperplanes of all normals, in index order.</summary>
    public TSubspace[] GetReflectionHyperplanes()
    {
        return Count.GetRange(i =>
            BaseSpace.Subspace(ReflectionVectorsMatrix.Column(i).ToColumnMatrix()).GaUndual()
        ).ToArray();
    }

    /// <summary>
    /// Returns a similitude with the same map and each normal scaled to unit magnitude, nᵣ / √|⟨nᵣ, nᵣ⟩|. The
    /// constructor guarantees that every normal is non-null, so the division is always defined. The map does not change,
    /// because each reflection depends only on the direction of its normal.
    /// </summary>
    public TSimilitude NormalizeReflections()
    {
        var dim = SpaceDimensions;
        var k = Count;

        var result = new DenseMatrix(dim, k);
        var dst = result.Values;
        var src = NormalValues;

        for (var r = 0; r < k; r++)
        {
            // Scale factor 1/√|⟨uᵣ,uᵣ⟩| for the rescaled normal, which is applied to every entry of the column.
            var factor = 1.0 / Math.Sqrt(Math.Abs(_normsSq[r]));
            var offset = r * dim;

            for (var i = 0; i < dim; i++)
                dst[offset + i] = src[offset + i] * factor;
        }

        return BaseSpace.Similitude(result, ScalingFactor);
    }

    /// <summary>
    /// Conjugates this similitude by the reflection in the hyperplane orthogonal to the given vector, computing
    /// R_m·S·R_m⁻¹. Each normal nⱼ is mapped to R_m·nⱼ, and the scale is unchanged. The result uses the same
    /// validation as the constructor and the same reflection kernel as <see cref="MapVector(RealVector, RealVector)"/>.
    /// </summary>
    /// <param name="normalVector">The normal m of the hyperplane.</param>
    /// <exception cref="ArgumentException">The vector's dimension does not match the space dimension.</exception>
    public TSimilitude ReflectInHyperplane(RealVector normalVector)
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
    /// the M-orthogonal projector onto A. Each normal nⱼ is mapped to R_A·nⱼ. The method uses the subspace's own
    /// reflection of column vectors, which relies on its cached M·Q and G⁺, so it is the same map as reflecting a vector
    /// in A. A null subspace, with a singular Gram matrix, has no reflection isometry and throws. When the subspace has
    /// dimension 0 or n, R_A is −I or I. Conjugation by ±I leaves S unchanged, and this method returns S.
    /// </summary>
    /// <param name="subspace">The subspace A.</param>
    /// <exception cref="ArgumentException">The subspace belongs to a different metric space.</exception>
    /// <exception cref="InvalidOperationException">The subspace is null (degenerate).</exception>
    public TSimilitude ReflectInSubspace(TSubspace subspace)
    {
        ArgumentNullException.ThrowIfNull(subspace);

        if (!BaseSpace.IsSameMetric(subspace.BaseSpace))
            throw new ArgumentException("Subspace must belong to the same metric space.", nameof(subspace));

        var k = subspace.SubspaceDimensions;
        if (k == 0 || k == SpaceDimensions)
            return BaseSpace.Similitude(ReflectionVectorsMatrix, ScalingFactor);

        if (subspace.IsNull())
            throw new InvalidOperationException("Reflection in a null (degenerate) subspace is not an isometry.");

        return BaseSpace.Similitude(subspace.ReflectColumnVectors(ReflectionVectorsMatrix), ScalingFactor);
    }

    /// <summary>Returns a similitude with the same normals and the given scale.</summary>
    /// <param name="scalingFactor">The new scale.</param>
    public TSimilitude WithScalingFactor(double scalingFactor)
        => BaseSpace.Similitude(ReflectionVectorsMatrix, scalingFactor);

    /// <summary>
    /// Returns the image of a subspace under this similitude. The image of a k-blade under an invertible map is again a
    /// k-blade. When the scale is zero and k ≥ 1, the image is the zero blade, as in the subspace's FromLinearImage.
    /// </summary>
    /// <param name="subspace">The subspace to map.</param>
    /// <exception cref="ArgumentException">The subspace belongs to a different metric space.</exception>
    public TSubspace MapSubspace(TSubspace subspace)
    {
        ArgumentNullException.ThrowIfNull(subspace);

        if (!BaseSpace.IsSameMetric(subspace.BaseSpace))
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
    public TBivector MapBivector(TBivector bivector)
    {
        ArgumentNullException.ThrowIfNull(bivector);

        if (!BaseSpace.IsSameMetric(bivector.BaseSpace))
            throw new ArgumentException("Bivector must belong to the same metric space.", nameof(bivector));

        // Copy the coefficients, update the copy in place with the reflection kernel, then wrap the result as a bivector.
        var result = DenseMatrix.OfMatrix(bivector.CoefficientsMatrix);
        SimilitudeAccuracy.MapBivectorInPlace(result.Values, SpaceDimensions, NormalValues, _coNormalValues, _normsSq, ScalingFactor);

        return BaseSpace.BivectorFromCoefficientsMatrix(result);
    }

    /// <summary>
    /// Conjugates the similitude given by the argument by this similitude. If this map is T and the argument is X, the
    /// result is T·X·T⁻¹ = s_X·(R_T·R_X·R_T⁻¹). That is, the normals of X are mapped by the isometry part of T, and the
    /// scale of X is kept. The conjugation fails when the scale of T is zero, since T is then not invertible.
    /// </summary>
    /// <param name="transformation">The similitude X to conjugate.</param>
    /// <exception cref="DivideByZeroException">The scale of this similitude is zero.</exception>
    public TSimilitude MapSimilitude(TSimilitude transformation)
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
    /// normals of the second, and the scales are multiplied. The composition is a matrix product, so the
    /// reflections of the first act last on any vector.
    /// </summary>
    /// <param name="other">The right-hand factor S₂ of the product S₁·S₂ (this object is S₁).</param>
    /// <exception cref="ArgumentException">The two similitudes belong to different metric spaces.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TSimilitude Compose(TSimilitude other)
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
    public TSimilitude GetInverse()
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
    public Dictionary<Complex, TSubspace> GetStandardEigenspaces()
    {
        return BaseSpace.GetStandardEigenspaces(GetIsometryMatrix());
    }

    /// <summary>
    /// Returns the generalised eigenspaces of the isometry part, keyed by eigenvalue. These include the Jordan chains
    /// of a non-diagonalisable map.
    /// </summary>
    public Dictionary<Complex, TSubspace> GetGeneralizedEigenspaces()
    {
        return BaseSpace.GetGeneralizedEigenspaces(GetIsometryMatrix());
    }

    /// <summary>
    /// Returns the one-dimensional invariant subspaces of the isometry part that belong to real eigenvalues. Each
    /// eigenspace of dimension greater than one is split into its basis vectors.
    /// </summary>
    public List<TSubspace> GetInvariantVectorSubspaces()
    {
        var vectors = new List<TSubspace>();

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
    public List<TSubspace> GetInvariantBivectorSubspaces()
    {
        var planes = new List<TSubspace>();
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
                var planes = new List<TSubspace>(subspaceBasis.ColumnCount / 2);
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
    public bool IsInvariantSubspace(TSubspace subspace)
    {
        ArgumentNullException.ThrowIfNull(subspace);

        if (!BaseSpace.IsSameMetric(subspace.BaseSpace))
            throw new ArgumentException("Subspace must belong to the same metric space.", nameof(subspace));

        var k = subspace.SubspaceDimensions;
        var n = SpaceDimensions;

        // The zero and whole spaces are always invariant.
        if (k == 0 || k == n)
            return true;

        // The basis is Euclidean-orthonormal. Map it, then measure how far the image lies outside the span.
        var q = subspace.BasisMatrix;

        var mappedQ = new DenseMatrix(n, k);
        MapColumnVectorsCore(q, mappedQ, 1.0);

        var rejection = mappedQ - q * q.TransposeThisAndMultiply(mappedQ);

        return rejection.FrobeniusNorm() <= Tolerances.Geometric * mappedQ.FrobeniusNorm();
    }
}
