using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;

using RealMatrix = MathNet.Numerics.LinearAlgebra.Matrix<double>;
using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

/// <summary>
/// A positive-definite quadratic space whose metric matrix is the identity, M = I.
/// The inner product is the ordinary dot product ⟨u, v⟩ = uᵀv, no nonzero vector is null, the radical is trivial,
/// and the space is its own canonical form with every η equal to +1.
/// <para>
/// Every algorithm that does not depend on the concrete representation is delegated to the Grassmann space held
/// by the base class in its Grassmannian property, which has the same dimension and the same tolerance set as
/// this space: inner products, distances and norms, the exp-image test, eigenspace decompositions, the
/// factorisation of isometries into reflections, similitudes from bivectors and isometries, rotations and
/// reflections in planes and subspaces, the point-fitting routines, and the random generators. Only the members
/// that are tied to this space's own representation remain implemented here: the constructors and factories,
/// the constant metric data, the creation of Euclidean subspaces, bivectors and similitudes, the coefficient
/// conversions of bivectors, and the matrix exponential of a generator, for which the Grassmann class offers
/// no counterpart.
/// </para>
/// </summary>
public class EuclideanQuadraticSpace :
    QuadraticSpace<EuclideanQuadraticSpace, EuclideanSubspace, EuclideanBivector, EuclideanSimilitude>
{

    /// <summary>
    /// Creates a Euclidean space of the given dimension, using tolerances derived from the dimension.
    /// </summary>
    /// <param name="dimensions">The number of basis vectors. Negative values are rejected by the constructor.</param>
    /// <returns>A new space with metric matrix M = I.</returns>
    public static EuclideanQuadraticSpace Euclidean(int dimensions)
    {
        return new EuclideanQuadraticSpace(
            dimensions,
            NumericalLinearAlgebraTolerances.FromDimensions(dimensions)
        );
    }

    /// <summary>
    /// Creates a Euclidean space of the given dimension with a caller-chosen zero tolerance.
    /// </summary>
    /// <param name="dimensions">The number of basis vectors. Negative values are rejected by the constructor.</param>
    /// <param name="zeroTolerance">The threshold below which a quantity is treated as zero in numerical tests.</param>
    /// <returns>A new space with metric matrix M = I.</returns>
    public static EuclideanQuadraticSpace Euclidean(int dimensions, double zeroTolerance)
    {
        return new EuclideanQuadraticSpace(
            dimensions,
            NumericalLinearAlgebraTolerances.FromDimensions(dimensions, zeroTolerance)
        );
    }

    /// <summary>
    /// Creates a Euclidean space of the given dimension using a supplied tolerance set, adjusted to that dimension.
    /// </summary>
    /// <param name="dimensions">The number of basis vectors. Negative values are rejected by the constructor.</param>
    /// <param name="tolerances">The tolerance set. Its dimension is replaced with the supplied dimension.</param>
    /// <returns>A new space with metric matrix M = I.</returns>
    public static EuclideanQuadraticSpace Euclidean(int dimensions, NumericalLinearAlgebraTolerances tolerances)
    {
        return new EuclideanQuadraticSpace(
            dimensions,
            tolerances.SetDimensions(dimensions)
        );
    }

    /// <summary>
    /// Builds the space from a dimension and a finished tolerance set. Checks that the dimension is non-negative,
    /// sets the metric to the identity, and runs the validity check in debug builds.
    /// </summary>
    /// <param name="dimensions">The number of basis vectors. Must be ≥ 0.</param>
    /// <param name="tolerances">The tolerance set passed to the base class.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when dimensions is negative.</exception>
    private EuclideanQuadraticSpace(int dimensions, NumericalLinearAlgebraTolerances tolerances)
        : base(dimensions, tolerances)
    {
        if (dimensions < 0)
            throw new ArgumentOutOfRangeException(nameof(dimensions));

        // Metric matrix M = I, the identity of the given size
        MetricMatrix = RealMatrix.Build.DiagonalIdentity(dimensions);

        Debug.Assert(IsValid());
    }


    /// <summary>
    /// Wraps a similitude of the inner Grassmann space as a similitude of this space. The reflection normals and
    /// the scale are passed on unchanged, so the wrapped similitude has the same action.
    /// </summary>
    /// <param name="similitude">The Grassmann similitude.</param>
    /// <returns>The similitude with the same normals and scale, belonging to this space.</returns>
    /// <exception cref="ArgumentNullException">Thrown when similitude is null.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private EuclideanSimilitude FromGrassmannSimilitude(GrassmannSimilitude similitude)
    {
        ArgumentNullException.ThrowIfNull(similitude);

        return new EuclideanSimilitude(
            this,
            similitude.ReflectionVectorsMatrix,
            similitude.ScalingFactor
        );
    }

    /// <summary>
    /// Identifies this space as the Euclidean kind of metric matrix.
    /// </summary>
    public override QuadraticSpaceMetricMatrixKind MetricMatrixKind
        => QuadraticSpaceMetricMatrixKind.Euclidean;

    /// <summary>
    /// The metric matrix M = I, a diagonal identity of size Dimensions × Dimensions, fixed at construction.
    /// </summary>
    protected internal override RealMatrix MetricMatrix { get; }

    /// <summary>
    /// The inverse of the metric matrix. Because M = I, its inverse is also I, so this returns MetricMatrix.
    /// </summary>
    protected internal override RealMatrix MetricMatrixInverse
        => MetricMatrix;

    /// <summary>
    /// The determinant of the metric matrix, det M = 1.
    /// </summary>
    public override DeterminantData MetricMatrixDeterminant
        => DeterminantData.One;

    /// <summary>
    /// False in every case. The identity metric is non-singular, so the space has no
    /// radical, and the base rank test on M, which is a full factorisation of the
    /// identity, is never needed.
    /// </summary>
    public override bool IsDegenerate => false;

    /// <summary>
    /// True: the identity metric is positive definite.
    /// </summary>
    public override bool IsPositiveDefinite => true;

    /// <summary>
    /// False: the identity metric has positive, not negative, quadratic values.
    /// </summary>
    public override bool IsNegativeDefinite => false;

    /// <summary>
    /// True: the identity metric is definite.
    /// </summary>
    public override bool IsDefinite => true;

    /// <summary>
    /// True: the metric is Euclidean.
    /// </summary>
    public override bool IsEuclidean => true;

    /// <summary>
    /// False: this metric is not Galilean.
    /// </summary>
    public override bool IsGalilean => false;

    /// <summary>
    /// False: the metric is not Minkowski, since it has no negative entries.
    /// </summary>
    public override bool IsMinkowski => false;

    /// <summary>
    /// True: M is diagonal.
    /// </summary>
    public override bool IsDiagonal => true;

    /// <summary>
    /// True: a Euclidean metric is a special case of a pseudo-Euclidean metric.
    /// </summary>
    public override bool IsPseudoEuclidean => true;

    /// <summary>
    /// True: the identity metric is canonical, with every η equal to +1.
    /// </summary>
    public override bool IsCanonical => true;

    /// <summary>
    /// Reports whether the space is valid, by delegation to the inner Grassmann space.
    /// The identity metric is valid for every dimension, so this always returns true.
    /// </summary>
    /// <returns>Always true.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public sealed override bool IsValid()
    {
        return BaseGrassmannSpace.IsValid();
    }

    /// <summary>
    /// Tests whether another metric is the same as this one, by comparing this space's Grassmann space with the
    /// other space's Grassmann space. Two identity metrics are equal exactly when their dimensions match.
    /// </summary>
    /// <param name="metric">The other metric.</param>
    /// <returns>True when both spaces have the same number of dimensions.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool IsSameMetric(EuclideanQuadraticSpace metric)
    {
        return BaseGrassmannSpace.IsSameMetric(metric.BaseGrassmannSpace);
    }

    /// <summary>
    /// Returns the i-th diagonal entry of M, which is 1 for every valid index.
    /// </summary>
    /// <param name="i">The zero-based index of the diagonal entry.</param>
    /// <returns>The value 1.</returns>
    /// <exception cref="IndexOutOfRangeException">Thrown when i is negative or ≥ Dimensions.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override double MetricMatrixDiagonalItem(int i)
    {
        return i < 0 || i >= Dimensions
            ? throw new IndexOutOfRangeException()
            : 1;
    }

    /// <summary>
    /// Returns the diagonal of M as a vector, which is a vector of ones of length Dimensions.
    /// </summary>
    /// <returns>A new dense vector of ones.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override RealVector GetMetricMatrixDiagonal()
    {
        return RealVector.Build.Dense(Dimensions, 1d);
    }

    /// <summary>
    /// Returns the entry M_ij of the metric matrix, which is 1 on the diagonal and 0 elsewhere.
    /// </summary>
    /// <param name="i">The zero-based row index.</param>
    /// <param name="j">The zero-based column index.</param>
    /// <returns>1 when i equals j, otherwise 0.</returns>
    /// <exception cref="IndexOutOfRangeException">Thrown when i or j is outside 0 to Dimensions − 1.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override double MetricMatrixItem(int i, int j)
    {
        return i < 0 || i >= Dimensions || j < 0 || j >= Dimensions
            ? throw new IndexOutOfRangeException()
            : i == j ? 1 : 0;
    }

    /// <summary>
    /// Returns the transform from metric coordinates to ordinary coordinates. Because M = I, this is the identity matrix.
    /// </summary>
    /// <returns>A new identity matrix of size Dimensions.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected internal override RealMatrix? GetMetricCoordinateTransform()
    {
        return RealMatrix.Build.DiagonalIdentity(Dimensions);
    }

    /// <summary>
    /// Tests whether an isometry lies in the image of the exponential map, by delegation to the inner Grassmann
    /// space. SO(n) is connected, so a square matrix of this dimension is in the image exactly when its determinant
    /// is positive.
    /// </summary>
    /// <param name="isometry">A square matrix that is to be tested.</param>
    /// <returns>True when the isometry is in the exponential image.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected internal override bool IsIsometryInExpImage(RealMatrix isometry)
    {
        return BaseGrassmannSpace.IsIsometryInExpImage(isometry);
    }

    /// <summary>
    /// Computes the exponential of an isometry generator. The generator is projected onto the form used for a unit metric,
    /// and its matrix exponential is then taken. The Grassmann class computes exponentials only inside its similitude
    /// constructions, so this member keeps its direct implementation.
    /// </summary>
    /// <param name="generator">The generator matrix. Must not be null.</param>
    /// <returns>The isometry exp(L) of this space.</returns>
    /// <exception cref="ArgumentNullException">Thrown when generator is null.</exception>
    protected internal override RealMatrix ExpOfIsometryGeneratorCore(RealMatrix generator)
    {
        ArgumentNullException.ThrowIfNull(generator);

        // Copy the generator, then project the copy in place onto the form used for a unit metric
        var projected = DenseMatrix.OfMatrix(generator);
        GrassmannSpace.ProjectGeneratorInPlace(projected.Values, Dimensions);

        // Matrix exponential of the projected generator
        return GrassmannSpace.ExpOfProjectedGenerator(projected, Tolerances.Zero);
    }

    /// <summary>
    /// Computes the invariant eigenspaces of a linear map, keyed by complex eigenvalue, using generalised eigenspaces.
    /// The spectral analysis is delegated to the inner Grassmann space, and each resulting Grassmann subspace is
    /// wrapped as a subspace of this space.
    /// </summary>
    /// <param name="linearMap">A square linear map on this space.</param>
    /// <returns>A dictionary from each eigenvalue to the generalised eigenspace that it spans.</returns>
    /// <exception cref="ArgumentNullException">Thrown when linearMap is null.</exception>
    /// <exception cref="ArgumentException">Thrown when linearMap is not square.</exception>
    public override Dictionary<Complex, EuclideanSubspace> GetInvariantEigenspaces(RealMatrix linearMap)
    {
        // The Grassmann space runs the Schur-based spectral analysis and clustering
        var grassmannEigenspaces = 
            BaseGrassmannSpace.GetInvariantEigenspaces(linearMap);

        var result = new Dictionary<Complex, EuclideanSubspace>(grassmannEigenspaces.Count);

        foreach (var (eigenvalue, eigenspace) in grassmannEigenspaces)
            result[eigenvalue] = Subspace(eigenspace);

        return result;
    }

    /// <summary>
    /// Squared norm ‖v‖² = ⟨v, v⟩, delegated to the inner Grassmann space. For the identity metric this is the
    /// sum of squares of the coordinates.
    /// </summary>
    /// <param name="v">The vector.</param>
    /// <returns>The squared norm, which is non-negative and zero only for the zero vector.</returns>
    /// <exception cref="ArgumentNullException">Thrown when v is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the vector's length differs from Dimensions.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override double NormSquared(RealVector v)
    {
        return BaseGrassmannSpace.NormSquared(v);
    }

    /// <summary>
    /// Inner product ⟨u, v⟩ = uᵀv, the ordinary dot product of two vectors, delegated to the inner Grassmann space.
    /// </summary>
    /// <param name="u">The first vector.</param>
    /// <param name="v">The second vector. Must have the same length as u.</param>
    /// <returns>The dot product of u and v.</returns>
    /// <exception cref="ArgumentNullException">Thrown when u or v is null.</exception>
    /// <exception cref="ArgumentException">Thrown when either vector's length differs from Dimensions.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override double InnerProduct(RealVector u, RealVector v)
    {
        return BaseGrassmannSpace.InnerProduct(u, v);
    }

    /// <summary>
    /// Squared distance ‖u − v‖² between two points, delegated to the inner Grassmann space.
    /// </summary>
    /// <param name="u">The first point.</param>
    /// <param name="v">The second point. Must have the same length as u.</param>
    /// <returns>The squared Euclidean distance between u and v.</returns>
    /// <exception cref="ArgumentNullException">Thrown when u or v is null.</exception>
    /// <exception cref="ArgumentException">Thrown when either vector's length differs from Dimensions.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override double DistanceSquared(RealVector u, RealVector v)
    {
        return BaseGrassmannSpace.DistanceSquared(u, v);
    }

    /// <summary>
    /// Sign that the reversion of a grade-Dimensions element carries, delegated to the inner Grassmann space.
    /// </summary>
    /// <returns>−1 when that sign is negative, otherwise +1.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override double InversePseudoscalarWeight()
    {
        return BaseGrassmannSpace.InversePseudoscalarWeight();
    }

    /// <summary>
    /// Creates the grade-0 subspace (the scalars) with the given weight and no basis vectors.
    /// </summary>
    /// <param name="weight">The weight of the scalar subspace.</param>
    /// <returns>A subspace with a zero-column basis matrix of size Dimensions × 0.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override EuclideanSubspace Scalar(double weight = 1)
    {
        return new EuclideanSubspace(
            this,
            RealMatrix.Build.Dense(Dimensions, 0),
            weight,
            true
        );
    }

    /// <summary>
    /// Creates the grade-Dimensions subspace, which is the whole space, with the given weight.
    /// </summary>
    /// <param name="weight">The weight of the pseudoscalar.</param>
    /// <returns>A subspace whose basis is the identity matrix, marked as orthonormal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override EuclideanSubspace Pseudoscalar(double weight = 1)
    {
        return new EuclideanSubspace(
            this,
            SparseMatrix.CreateIdentity(Dimensions),
            weight,
            true
        );
    }

    /// <summary>
    /// Creates a subspace spanned by the columns of the given basis matrix.
    /// </summary>
    /// <param name="basisVectors">A Dimensions × k matrix whose columns are the basis vectors.</param>
    /// <param name="weight">The weight of the subspace.</param>
    /// <param name="assumeOrthonormal">True when the columns are already orthonormal, so the subspace need not re-orthonormalise them.</param>
    /// <returns>The subspace spanned by the columns of basisVectors.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override EuclideanSubspace Subspace(RealMatrix basisVectors, double weight = 1, bool assumeOrthonormal = false)
    {
        return new EuclideanSubspace(
            this, basisVectors, weight, assumeOrthonormal
        );
    }

    /// <summary>
    /// Fits a best-fit subspace of the given dimension through the origin to a set of points, without centring them.
    /// The singular value decomposition is delegated to the inner Grassmann space, and the resulting subspace is
    /// wrapped as a subspace of this space.
    /// </summary>
    /// <param name="points">The points, each of length Dimensions. They become the columns of the data matrix.</param>
    /// <param name="subspaceDimension">The dimension of the subspace to return. Must not exceed the rank bound of the data.</param>
    /// <param name="weight">The weight of the returned subspace.</param>
    /// <returns>The subspace spanned by the leading left singular vectors of the data matrix.</returns>
    /// <exception cref="ArgumentException">Thrown when subspaceDimension exceeds the number of left singular vectors.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace SubspaceFromPoints(IEnumerable<RealVector> points, int subspaceDimension, double weight = 1.0)
    {
        return Subspace(
            BaseGrassmannSpace.SubspaceFromPoints(points, subspaceDimension, weight)
        );
    }

    /// <summary>
    /// Fits an affine flat to a set of points, returning its direction subspace and its centroid.
    /// A single point gives the scalar subspace at that point. The computation is delegated to the inner
    /// Grassmann space.
    /// </summary>
    /// <param name="points">The points to fit. Must not be null or empty.</param>
    /// <returns>
    /// Subspace is the span of the points relative to their centroid, which is the direction of the flat.
    /// Center is the centroid, the mean of the points.
    /// </returns>
    /// <exception cref="ArgumentException">Thrown when points is null or empty.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public (EuclideanSubspace Subspace, RealVector Center) GetAffineFlatAttitudeCenter(IList<RealVector> points)
    {
        // The Grassmann space computes the centroid and the direction subspace of the flat
        var (subspace, center) = BaseGrassmannSpace.GetAffineFlatAttitudeCenter(points);

        return (Subspace(subspace), center);
    }

    /// <summary>
    /// Fits an affine flat to a set of points, then returns the normal space of the flat and the signed distance
    /// from the origin to the flat. The computation is delegated to the inner Grassmann space.
    /// </summary>
    /// <param name="points">The points to fit. Must not be null or empty.</param>
    /// <returns>
    /// NormalSubspace is the orthogonal complement of the flat's direction.
    /// SignedDistance is the distance from the origin to the flat, signed by the first normal basis vector.
    /// </returns>
    /// <exception cref="ArgumentException">Thrown when points is null or empty.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public (EuclideanSubspace NormalSubspace, double SignedDistance) GetAffineFlatNormalDistance(IList<RealVector> points)
    {
        // The Grassmann space computes the normal space and the signed distance of the flat
        var (normalSubspace, signedDistance) = BaseGrassmannSpace.GetAffineFlatNormalDistance(points);

        return (Subspace(normalSubspace), signedDistance);
    }

    /// <summary>
    /// Fits a sphere through a set of points. The centre is found by least squares, the radius is the distance
    /// from the centre to the first point, and the subspace is the span of the differences from the first point.
    /// The computation is delegated to the inner Grassmann space.
    /// </summary>
    /// <param name="points">The points to fit. Must not be null or empty.</param>
    /// <returns>
    /// Subspace is the span of the vectors pᵢ₊₁ − p₀, which is the affine hull of the points relative to p₀.
    /// Center is the fitted centre, and Radius is its distance from p₀.
    /// </returns>
    /// <exception cref="ArgumentException">Thrown when points is null or empty.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public (EuclideanSubspace Subspace, RealVector Center, double Radius) GetSubspaceSphere(IList<RealVector> points)
    {
        // The Grassmann space solves the least-squares sphere fit
        var (subspace, center, radius) = BaseGrassmannSpace.GetSubspaceSphere(points);

        return (Subspace(subspace), center, radius);
    }

    /// <summary>
    /// Returns the skew-symmetric matrix log(R) for an orthogonal matrix R, which for the identity metric is also
    /// the generator. The orthogonal logarithm and the skew-symmetry enforcement are delegated to the inner
    /// Grassmann space.
    /// </summary>
    /// <param name="rotor">An orthogonal matrix R. Must not be null.</param>
    /// <returns>The skew-symmetric logarithm of R, computed with zero tolerance.</returns>
    /// <exception cref="ArgumentNullException">Thrown when rotor is null.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override RealMatrix BivectorIsometryGeneratorMatrixFromRotorMatrix(RealMatrix rotor)
    {
        return BaseGrassmannSpace.BivectorMatrixFromRotorMatrix(rotor);
    }

    /// <summary>
    /// Returns the isometry generator for a bivector-coefficient matrix. Because M = I, the generator L = C·M equals C, so this returns a copy.
    /// </summary>
    /// <param name="bivector">The coefficient matrix C.</param>
    /// <returns>A copy of C.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override RealMatrix BivectorIsometryGeneratorFromCoefficientsMatrix(RealMatrix bivector)
    {
        return BaseGrassmannSpace.ValidateBivectorMatrix(bivector).ToExactSkewDense();
    }

    /// <summary>
    /// Returns the bivector-coefficient matrix ½(L − Lᵀ) for a generator L, which is the skew-symmetric part of L.
    /// The metric-symmetric part of a general generator is discarded, so a generator that carries a symmetric
    /// perturbation gives back the coefficients of its skew-symmetric part, exactly like the canonical, Sylvester
    /// and Witt representations of the same metric.
    /// </summary>
    /// <param name="bivector">The square generator matrix L. Must match the space size.</param>
    /// <returns>A new skew-symmetric matrix with zero diagonal.</returns>
    /// <exception cref="ArgumentNullException">Thrown when bivector is null.</exception>
    /// <exception cref="ArgumentException">Thrown when bivector is not square with the space's size.</exception>
    public override RealMatrix BivectorCoefficientsFromIsometryGeneratorMatrix(RealMatrix bivector)
    {
        ArgumentNullException.ThrowIfNull(bivector);

        var n = Dimensions;
        if (bivector.RowCount != n || bivector.ColumnCount != n)
            throw new ArgumentException("Matrix must be square and match the metric space dimensions.", nameof(bivector));

        // C = ½(L − Lᵀ): fill the strict lower triangle and mirror it with the opposite
        // sign, with the same arithmetic the other three representations use.
        var l = QuadraticSpacesUtils.ColumnMajorValuesOf(bivector);
        var result = new DenseMatrix(n, n);
        var c = result.Values;

        for (var j = 0; j < n; j++)
        {
            for (var i = 0; i < j; i++)
            {
                var cij = 0.5 * (l[j * n + i] - l[i * n + j]);
                c[j * n + i] = cij;
                c[i * n + j] = -cij;
            }
        }

        return result;
    }

    /// <summary>
    /// Wraps a coefficient matrix as a bivector of this space.
    /// </summary>
    /// <param name="coefficientMatrix">The coefficient matrix C.</param>
    /// <returns>A bivector with the given coefficients.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override EuclideanBivector BivectorFromCoefficientsMatrix(RealMatrix coefficientMatrix)
    {
        return new EuclideanBivector(this, coefficientMatrix);
    }

    /// <summary>
    /// Builds a similitude directly from reflection normals and a scale.
    /// </summary>
    /// <param name="normalVectors">The matrix whose columns are the reflection normals.</param>
    /// <param name="scalingFactor">The scale s of the similitude. Defaults to 1.</param>
    /// <returns>The similitude s·H(n₀)⋯H(n_{k−1}).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override EuclideanSimilitude Similitude(RealMatrix normalVectors, double scalingFactor = 1)
    {
        return new EuclideanSimilitude(this, normalVectors, scalingFactor);
    }

    /// <summary>
    /// Builds the similitude exp(C) from a bivector-coefficient matrix C, delegated to the inner Grassmann space.
    /// Because M = I, the coefficient matrix is also the generator, so the Grassmann space projects it onto exact
    /// skew symmetry, exponentiates it, and factorises the isometry into reflections with the shared kernel that
    /// the canonical, Sylvester and Witt representations of the same metric also use. The matrix must be near skew-symmetric.
    /// </summary>
    /// <param name="bivector">The coefficient matrix C, which is also the generator because M = I.</param>
    /// <returns>The similitude of exp(C).</returns>
    /// <exception cref="ArgumentNullException">Thrown when bivector is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the size is wrong or the matrix is not skew-symmetric.</exception>
    public override EuclideanSimilitude SimilitudeFromBivectorCoefficientsMatrix(RealMatrix bivector)
    {
        return FromGrassmannSimilitude(
            BaseGrassmannSpace.SimilitudeFromBivectorMatrix(bivector)
        );
    }

    /// <summary>
    /// Builds the similitude exp(L) from a metric-skew generator L, delegated to the inner Grassmann space.
    /// For the identity metric a metric-skew generator is an ordinary skew-symmetric matrix, which is also the
    /// bivector coefficient matrix, so the Grassmann space treats it exactly like the coefficient matrix.
    /// </summary>
    /// <param name="bivector">The generator L. Must be square with the space's size and metric-skew.</param>
    /// <returns>The similitude of exp(L).</returns>
    /// <exception cref="ArgumentNullException">Thrown when bivector is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the size is wrong or the matrix is not metric-skew.</exception>
    public override EuclideanSimilitude SimilitudeFromBivectorIsometryGeneratorMatrix(RealMatrix bivector)
    {
        return FromGrassmannSimilitude(
            BaseGrassmannSpace.SimilitudeFromBivectorMatrix(bivector)
        );
    }

    /// <summary>
    /// Builds the similitude whose normals reproduce a given isometry, with the given scale, delegated to the
    /// inner Grassmann space. The Grassmann space checks the size, the finiteness of the scale, and the
    /// orthogonality AᵀA ≈ I, and then factorises the matrix into reflection normals with a Householder sweep.
    /// </summary>
    /// <param name="matrix">A square matrix A with AᵀA ≈ I.</param>
    /// <param name="scale">The scale s of the similitude. Must be finite.</param>
    /// <returns>A similitude with the same action as A, scaled by s.</returns>
    /// <exception cref="ArgumentNullException">Thrown when matrix is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the matrix size differs from the space, the scale is not finite, or the matrix is not an isometry.</exception>
    public override EuclideanSimilitude SimilitudeFromIsometryMatrix(RealMatrix matrix, double scale)
    {
        return FromGrassmannSimilitude(
            BaseGrassmannSpace.SimilitudeFromIsometryMatrix(matrix, scale)
        );
    }

    /// <summary>
    /// Builds the rotation through an angle in a plane, delegated to the inner Grassmann space. The plane is
    /// presented to the Grassmann space, which weights its bivector by the negative of the angle and builds the
    /// similitude from that bivector with scale 1.
    /// </summary>
    /// <param name="plane">A grade-2 subspace of this space. Its basis is assumed orthonormal.</param>
    /// <param name="angle">The rotation angle.</param>
    /// <returns>The rotation in the plane.</returns>
    /// <exception cref="ArgumentNullException">Thrown when plane is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the plane is not grade 2 or its ambient dimension differs.</exception>
    public EuclideanSimilitude Rotation(EuclideanSubspace plane, LinFloat64PolarAngle angle)
    {
        ArgumentNullException.ThrowIfNull(plane);

        if (plane.SubspaceDimensions != 2)
            throw new ArgumentException($"Rotation requires a grade-2 subspace (a plane). Received grade-{plane.SubspaceDimensions}.", nameof(plane));

        if (plane.SpaceDimensions != Dimensions)
            throw new ArgumentException($"Plane space dimension ({plane.SpaceDimensions}) must match ambient space dimension ({Dimensions}).", nameof(plane));

        // The Grassmann space rotates the same plane through the same angle
        return FromGrassmannSimilitude(
            BaseGrassmannSpace.Rotation(plane.BaseGrassmannSubspace, angle)
        );
    }

    /// <summary>
    /// Builds the composite of rotations in the given planes, each with its own angle. The first pair is applied first.
    /// </summary>
    /// <param name="planeAnglePairs">The (plane, angle) pairs. Each plane must be a grade-2 subspace of this space.</param>
    /// <returns>The composite rotation.</returns>
    public EuclideanSimilitude CompositeRotation(params (EuclideanSubspace plane, LinFloat64PolarAngle angle)[] planeAnglePairs)
    {
        return CompositeRotation((IEnumerable<(EuclideanSubspace plane, LinFloat64PolarAngle angle)>)planeAnglePairs);
    }

    /// <summary>
    /// Builds the composite of rotations in the given planes, each with its own angle, delegated to the inner
    /// Grassmann space after each plane is presented to it. The first pair is applied first.
    /// </summary>
    /// <param name="planeAnglePairs">The (plane, angle) pairs. Must contain at least one pair, and each plane must be a grade-2 subspace of this space.</param>
    /// <returns>The composite rotation, a single similitude built from the individual rotations.</returns>
    /// <exception cref="ArgumentNullException">Thrown when planeAnglePairs is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the sequence is empty, a plane is not grade 2, or a plane's ambient dimension differs.</exception>
    public EuclideanSimilitude CompositeRotation(IEnumerable<(EuclideanSubspace plane, LinFloat64PolarAngle angle)> planeAnglePairs)
    {
        ArgumentNullException.ThrowIfNull(planeAnglePairs);

        // Present each plane to the Grassmann space, which validates and composes the rotations
        var grassmannPlaneAnglePairs = planeAnglePairs.Select(
            pair => (BaseSubspace: pair.plane.BaseGrassmannSubspace, pair.angle)
        );

        return FromGrassmannSimilitude(
            BaseGrassmannSpace.CompositeRotation(grassmannPlaneAnglePairs)
        );
    }

    /// <summary>
    /// Builds the reflection-type similitude that fixes the given subspace and negates its orthogonal complement,
    /// delegated to the inner Grassmann space after the subspace is presented to it. A full-dimensional subspace
    /// gives the identity, and a zero-dimensional subspace gives the reflection through the origin.
    /// </summary>
    /// <param name="subspaceBase">The subspace that is fixed. Must have the same ambient dimension as this space.</param>
    /// <returns>The similitude whose normals are the basis of the complement, with scale 1.</returns>
    /// <exception cref="ArgumentNullException">Thrown when subspaceBase is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the subspace's ambient dimension differs from this space.</exception>
    public EuclideanSimilitude Reflection(EuclideanSubspace subspaceBase)
    {
        ArgumentNullException.ThrowIfNull(subspaceBase);

        if (subspaceBase.SpaceDimensions != Dimensions)
            throw new ArgumentException($"Subspace dimension ({subspaceBase.SpaceDimensions}) must match ambient space dimension ({Dimensions}).", nameof(subspaceBase));

        // The Grassmann space reflects in the orthogonal complement of the presented subspace
        return FromGrassmannSimilitude(
            BaseGrassmannSpace.Reflection(subspaceBase.BaseGrassmannSubspace)
        );
    }

    /// <summary>
    /// Builds the composite of reflections in the given subspaces. The first subspace is applied first.
    /// </summary>
    /// <param name="subspaces">The subspaces to reflect in. Each must have this space's ambient dimension.</param>
    /// <returns>The composite reflection.</returns>
    public EuclideanSimilitude CompositeReflection(params EuclideanSubspace[] subspaces)
    {
        return CompositeReflection((IEnumerable<EuclideanSubspace>)subspaces);
    }

    /// <summary>
    /// Builds the composite of reflections in the given subspaces, delegated to the inner Grassmann space after
    /// each subspace is presented to it. The first subspace is applied first.
    /// </summary>
    /// <param name="subspaces">The subspaces to reflect in. Must contain at least one subspace, and each must have this space's ambient dimension.</param>
    /// <returns>The composite reflection, a single similitude built from the individual reflections.</returns>
    /// <exception cref="ArgumentNullException">Thrown when subspaces is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the sequence is empty or a subspace's ambient dimension differs.</exception>
    public EuclideanSimilitude CompositeReflection(IEnumerable<EuclideanSubspace> subspaces)
    {
        ArgumentNullException.ThrowIfNull(subspaces);

        // Present each subspace to the Grassmann space, which validates and composes the reflections
        var grassmannSubspaces = subspaces.Select(subspace => subspace.BaseGrassmannSubspace);

        return FromGrassmannSimilitude(
            BaseGrassmannSpace.CompositeReflection(grassmannSubspaces)
        );
    }

    /// <summary>
    /// Builds a random similitude as a product of an even number of reflections in random unit normals, with a
    /// given scale, delegated to the inner Grassmann space. The even count makes the product a proper rotation
    /// with determinant +1, times the scale.
    /// </summary>
    /// <param name="random">The random source for the normal directions.</param>
    /// <param name="reflectionCount">The number of reflections. Must be even.</param>
    /// <param name="scalingFactor">The scale s. Must be strictly positive.</param>
    /// <returns>The random similitude with the given scale.</returns>
    /// <exception cref="ArgumentException">Thrown when reflectionCount is odd or scalingFactor is not strictly positive.</exception>
    public EuclideanSimilitude RandomSimilitudeWithLog(Random random, int reflectionCount, double scalingFactor)
    {
        return FromGrassmannSimilitude(
            BaseGrassmannSpace.RandomSimilitudeWithLog(random, reflectionCount, scalingFactor)
        );
    }

    /// <summary>
    /// Generates a random skew-symmetric generator with entries in the given range, delegated to the inner
    /// Grassmann space. For the identity metric this is also a metric-skew generator.
    /// </summary>
    /// <param name="randomGenerator">The random source.</param>
    /// <param name="minValue">The lower bound of the entries.</param>
    /// <param name="maxValue">The upper bound of the entries.</param>
    /// <returns>A random skew-symmetric matrix of size Dimensions.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override RealMatrix RandomBivectorIsometryGeneratorMatrix(Random randomGenerator, double minValue = -1, double maxValue = 1)
    {
        return BaseGrassmannSpace.RandomBivectorMatrix(
            randomGenerator,
            minValue,
            maxValue
        );
    }

    /// <summary>
    /// Generates a random orthogonal matrix of size Dimensions, delegated to the inner Grassmann space, which
    /// uses the default random source of the numerical utilities.
    /// </summary>
    /// <returns>A random orthogonal matrix, which is an isometry of this space.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override RealMatrix RandomOrthonormalMatrix()
    {
        return BaseGrassmannSpace.RandomOrthonormalMatrix();
    }

    /// <summary>
    /// Generates a random orthogonal matrix of size Dimensions using the supplied random source, delegated to
    /// the inner Grassmann space.
    /// </summary>
    /// <param name="randomGenerator">The random source.</param>
    /// <param name="minValue">Accepted for signature compatibility. It is not used.</param>
    /// <param name="maxValue">Accepted for signature compatibility. It is not used.</param>
    /// <returns>A random orthogonal matrix of size Dimensions.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override RealMatrix RandomOrthonormalMatrix(Random randomGenerator, double minValue = -1, double maxValue = 1)
    {
        return BaseGrassmannSpace.RandomOrthonormalMatrix(
            randomGenerator,
            minValue,
            maxValue
        );
    }

    /// <summary>
    /// Returns the equivalent canonical space, delegated to the inner Grassmann space, which returns the
    /// Euclidean canonical space of the same dimension.
    /// </summary>
    /// <returns>A canonical space with metric matrix I.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalQuadraticSpace ToCanonicalSpace()
    {
        return BaseGrassmannSpace.ToCanonicalSpace();
    }

    /// <summary>
    /// Converts this space to a Sylvester space, delegated to the inner Grassmann space, using the supplied
    /// orthogonal matrix Q as the basis change. When Q is omitted, the identity is used.
    /// </summary>
    /// <param name="orthogonalMatrix">The orthogonal matrix Q, or null to use the identity.</param>
    /// <returns>A Sylvester space with metric matrix Q·Qᵀ.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override SylvesterQuadraticSpace ToSylvesterSpace(RealMatrix? orthogonalMatrix = null)
    {
        return BaseGrassmannSpace.ToSylvesterSpace(orthogonalMatrix);
    }

    /// <summary>
    /// Returns the metric-weighted form of a vector. Because M = I, Mv = v, so this returns a copy rather than the argument.
    /// </summary>
    /// <param name="vector">The vector.</param>
    /// <returns>A new copy of the vector.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override RealVector GetMetricWeightedVector(RealVector vector)
    {
        return vector.Clone();
    }

    /// <summary>
    /// Returns the metric-weighted form of a matrix of column vectors. Because M = I, this returns a copy of the matrix.
    /// </summary>
    /// <param name="columnVectorMatrix">A matrix whose columns are vectors of this space.</param>
    /// <returns>A new copy of the matrix.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override RealMatrix GetMetricWeightedColumnVectors(RealMatrix columnVectorMatrix)
    {
        return columnVectorMatrix.Clone();
    }
}
